"""하루 비교 시트: 안 A(자체 픽셀화) vs PixelLab 방식별 결과를 나란히 놓는다.

python art/pipeline/compare_sheet.py
출력: records/pixellab/compare/haru_compare_sheet.png (전신, 2배), haru_compare_face.png (얼굴, 4배)
표시용으로만 모서리에 이어진 단색 배경을 지운다. 원본 결과 파일은 건드리지 않는다.
"""
import pathlib
import numpy as np
from PIL import Image, ImageDraw, ImageFont
from scipy import ndimage

ROOT = pathlib.Path(__file__).resolve().parents[2]
REC = ROOT / "records"
OUT = REC / "pixellab" / "compare"
REFS = ["d1_galge_s11", "d1_galge_s22", "d2_modern_s11", "d2_modern_s22"]
COLS = [
    ("안 A: 자체 픽셀화", lambda n: REC / "haru_pix" / "mood" / f"{n}_1x.png"),
    ("① 변환 (faithful)", lambda n: REC / "pixellab" / "output" / "1_img2pix_faithful" / f"{n}.png"),
    ("② Pixflux + 참조 init", lambda n: REC / "pixellab" / "output" / "2_pixflux_init" / f"{n}.png"),
    ("③ ②+팔레트 강제", lambda n: REC / "pixellab" / "output" / "3_pixflux_init_palette" / f"{n}.png"),
    ("④ Pro Flash 변환+팔레트", lambda n: REC / "pixellab" / "output" / "4_proflash_palette" / f"{n}.png"),
    ("⑤ Pro 생성+참조+팔레트", lambda n: REC / "pixellab" / "output" / "5_pro_ref_palette" / f"{n}.png"),
]
BG = (228, 228, 222, 255)
FONT = "C:/Windows/Fonts/malgun.ttf"


def strip_bg(im, tol=14):
    a = np.asarray(im.convert("RGBA")).copy()
    if (a[..., 3] == 0).any():
        return Image.fromarray(a), None
    rgb = a[..., :3].astype(int)
    corner = np.median(np.array([rgb[0, 0], rgb[0, -1], rgb[-1, 0], rgb[-1, -1]]), axis=0)
    near = np.abs(rgb - corner).sum(axis=2) <= tol
    lab, _ = ndimage.label(near)
    border = set(np.unique(np.concatenate([lab[0], lab[:, 0], lab[:, -1]]))) - {0}  # 아래 가장자리는 몸통(흰 셔츠)이 닿아 있어 제외
    a[np.isin(lab, list(border)), 3] = 0
    return Image.fromarray(a), tuple(int(v) for v in corner)


def n_colors(im):
    a = np.asarray(im.convert("RGBA")).reshape(-1, 4)
    a = a[a[:, 3] > 0]
    return len(np.unique(a, axis=0))


def face_box(n, w, h):
    # 얼굴 영역 (원본 300px 높이 기준 대략값). 크기가 다르면 비율로 맞춘다
    x0, y0, x1, y1 = {"d1_galge_s11": (50, 45, 170, 145), "d2_modern_s22": (40, 50, 160, 150)}[n]
    s = h / 300
    return (int(x0 * s), int(y0 * s), int(x1 * s), int(y1 * s))


def main():
    OUT.mkdir(parents=True, exist_ok=True)
    f_head = ImageFont.truetype(FONT, 26)
    f_small = ImageFont.truetype(FONT, 18)
    scale, cw, rh, top = 2, 480, 640, 50
    sheet = Image.new("RGBA", (cw * len(COLS) + 160, top + rh * len(REFS)), BG)
    d = ImageDraw.Draw(sheet)
    for ci, (label, _) in enumerate(COLS):
        d.text((160 + ci * cw + 8, 10), label, font=f_head, fill=(20, 20, 30))
    for ri, n in enumerate(REFS):
        y = top + ri * rh
        d.text((8, y + 8), n.replace("_", "\n", 1), font=f_small, fill=(20, 20, 30))
        for ci, (label, path) in enumerate(COLS):
            p = path(n)
            x = 160 + ci * cw
            if not p.exists():
                d.text((x + 20, y + 280), "(시험 안 함)", font=f_small, fill=(140, 140, 140))
                continue
            raw = Image.open(p)
            im, _ = strip_bg(raw)
            sheet.alpha_composite(im.resize((im.width * scale, im.height * scale), Image.NEAREST), (x + 8, y + 8))
            d.text((x + 8, y + rh - 32), f"{raw.width}×{raw.height}px · {n_colors(im)}색", font=f_small, fill=(60, 60, 70))
    sheet.convert("RGB").save(OUT / "haru_compare_sheet.png")

    # 얼굴 확대 (4배): 대표 2장
    fs, fw = 4, 120 * 4 + 20
    reps = ["d1_galge_s11", "d2_modern_s22"]
    face = Image.new("RGBA", (fw * len(COLS) + 160, top + (100 * fs + 50) * len(reps)), BG)
    d = ImageDraw.Draw(face)
    for ci, (label, _) in enumerate(COLS):
        d.text((160 + ci * fw + 8, 10), label, font=f_head, fill=(20, 20, 30))
    for ri, n in enumerate(reps):
        y = top + ri * (100 * fs + 50)
        d.text((8, y + 8), n.replace("_", "\n", 1), font=f_small, fill=(20, 20, 30))
        for ci, (label, path) in enumerate(COLS):
            p = path(n)
            if not p.exists():
                continue
            im, _ = strip_bg(Image.open(p))
            b = face_box(n, im.width, im.height)
            c = im.crop(b)
            k = fs * 300 // im.height  # 작은 결과도 같은 화면 크기로 보이게 (확대 배율 표기)
            c = c.resize((c.width * k, c.height * k), Image.NEAREST)
            face.alpha_composite(c, (160 + ci * fw + 8, y + 8))
            if k != fs:
                d.text((160 + ci * fw + 8, y + 100 * fs + 12), f"(실제 크기가 작아 {k}배로 확대)", font=f_small, fill=(160, 40, 40))
    face.convert("RGB").save(OUT / "haru_compare_face.png")
    print("saved", OUT)


if __name__ == "__main__":
    main()
