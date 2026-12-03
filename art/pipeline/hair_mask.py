"""머리 인페인트용 준비: ④ 결과의 배경을 지우고 4의 배수 캔버스에 올린 뒤, 머리 가장자리만 다시 그리는 마스크를 만든다.

python art/pipeline/hair_mask.py <④ 결과.png> <출력 폴더> [--grow 3]
출력: <이름>_src.png (투명 배경, 4의 배수 크기), <이름>_mask.png (흰색=다시 그림, 검정=그대로), <이름>_maskview.png (확인용)

마스크 규칙
  - 다시 그림: 머리 덩어리와 그 둘레 grow 픽셀 (실루엣이 바뀔 수 있게 바깥 투명 영역 포함), 덩어리 근처의 잔가닥. 옷의 어두운 외곽선은 제외
  - 그대로 둠: 얼굴(가장 큰 피부 덩어리의 둘레 상자 + 여유 2px)과 그 위 정수리·앞머리. 마음에 든 얼굴과 윤기는 건드리지 않음
"""
import argparse, pathlib, sys
import numpy as np
from PIL import Image
from scipy import ndimage
sys.path.insert(0, str(pathlib.Path(__file__).parent))
from pixclean import in_set, HAIR, flood_bg

SKIN = ["#FFF3E9", "#FBDDCB", "#EFBFA8", "#D79C88", "#F4A59C"]


def main():
    ap = argparse.ArgumentParser()
    ap.add_argument("src"); ap.add_argument("out")
    ap.add_argument("--grow", type=int, default=3)
    a = ap.parse_args()
    rgba = np.asarray(Image.open(a.src).convert("RGBA")).copy()
    rgba, _, _ = flood_bg(rgba)
    rgba[rgba[..., 3] == 0] = 0
    h, w = rgba.shape[:2]
    H4, W4 = -(-h // 4) * 4, -(-w // 4) * 4
    canvas = np.zeros((H4, W4, 4), np.uint8)
    canvas[:h, :w] = rgba
    op = canvas[..., 3] > 0
    hair = in_set(canvas[..., :3], HAIR) & op
    skin = in_set(canvas[..., :3], SKIN) & op
    lab, n = ndimage.label(skin)
    sizes = ndimage.sum(skin, lab, range(1, n + 1))
    # 얼굴 = 위쪽 절반에 있는 가장 큰 피부 덩어리
    cy = ndimage.center_of_mass(skin, lab, range(1, n + 1))
    cand = [i for i in range(n) if cy[i][0] < H4 * 0.5]
    face = lab == (max(cand, key=lambda i: sizes[i]) + 1)
    ys, xs = np.where(face)
    x0, x1, y1 = xs.min() - 2, xs.max() + 3, ys.max() + 3
    protect = np.zeros_like(op)
    protect[:y1, max(x0, 0):x1] = True          # 얼굴과 그 위(앞머리·정수리)
    # 옷의 외곽선(같은 어두운 색 1px 선)은 빼고 머리 덩어리만: 2×2로 덮이는 굵은 부분 중 큰 덩어리
    core = ndimage.binary_dilation(ndimage.binary_erosion(hair, structure=np.ones((2, 2))), structure=np.ones((2, 2)))
    lab_c, nc = ndimage.label(core)
    if nc:
        sz = ndimage.sum(core, lab_c, range(1, nc + 1))
        core = np.isin(lab_c, np.where(sz >= 40)[0] + 1)
    mask = ndimage.binary_dilation(core, iterations=a.grow)
    # 덩어리에서 조금 떨어진 잔가닥: 투명과 맞닿은 가는 머리 픽셀 (덩어리에서 8px 안)
    edge = hair & ~core & ndimage.binary_dilation(~op, iterations=2) & ndimage.binary_dilation(core, iterations=8)
    mask |= ndimage.binary_dilation(edge, iterations=1)
    mask &= ~protect
    out = pathlib.Path(a.out); out.mkdir(parents=True, exist_ok=True)
    stem = pathlib.Path(a.src).stem
    Image.fromarray(canvas, "RGBA").save(out / f"{stem}_src.png")
    Image.fromarray(np.where(mask[..., None], 255, 0).astype(np.uint8).repeat(3, 2), "RGB").save(out / f"{stem}_mask.png")
    view = canvas.copy(); view[~op] = (150, 170, 190, 255)
    view[mask] = (view[mask] * 0.5 + np.array([255, 0, 255, 255]) * 0.5).astype(np.uint8)
    Image.fromarray(view, "RGBA").resize((W4 * 4, H4 * 4), Image.NEAREST).save(out / f"{stem}_maskview.png")
    print(stem, (W4, H4), f"마스크 {mask.mean() * 100:.0f}%")


if __name__ == "__main__":
    main()
