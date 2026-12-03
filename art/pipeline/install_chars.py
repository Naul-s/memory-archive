# -*- coding: utf-8 -*-
"""캐릭터 그림을 정리해서 게임에 넣는다 (확정 흐름: 배경 지운 변환본 → 규칙 정리 + 진한 1px 외곽선, pixclean2 s2b).
사용: python art/pipeline/install_chars.py [캐릭터 ...]
  기준 그림 records/chars/final/base/{캐릭터}.png, 표정 records/chars/final/expr/{캐릭터}_{표정}.png,
  옷 records/chars/final/outfit/{캐릭터}_{의상}_{표정}.png (있으면)
  → game/Assets/Resources/Art/ch/{캐릭터}/{의상}/{표정}.png
"""
import glob, os, sys
import numpy as np
from PIL import Image

sys.path.insert(0, os.path.dirname(__file__))
from pixedge import face_box, key
from pixclean2 import adopt, outline
import fix_neck

ROOT = os.path.abspath(os.path.join(os.path.dirname(__file__), "..", ".."))
F = os.path.join(ROOT, "records", "chars", "final")
GAME = os.path.join(ROOT, "game", "Assets", "Resources", "Art", "ch")
BASE_EXPR = {"haru": "smile", "yeoreum": "smile", "gaeul": "neutral"}
# 화면에서 다른 히로인과 얼굴 크기를 맞추는 배율 (2026-11-30: 여름 얼굴 폭 32px → 하루 39·가을 38px에 맞춰 1.15배)
SCALE = {"yeoreum": 1.15}
# 키운 만큼 얼굴이 위로 올라가서 아래를 잘라 내린다 (얼굴 윗선: 하루 116·가을 119px, 여름은 키 165cm라 가을보다 2px 위인 121px)
DROP = {"yeoreum": 18}
# 원본 손질: 여름 목의 검붉은 점들 (fix_neck.py, 2026-11-30)
NECK_FIX = {"yeoreum"}


def _scale2x(k):
    """EPX(Scale2x): 색을 새로 만들지 않고 2배로, 대각선 계단만 매끈하게."""
    h, w = k.shape
    p = np.pad(k, 1, mode="edge")
    A, B, C, D = p[0:h, 1:w + 1], p[1:h + 1, 2:w + 2], p[1:h + 1, 0:w], p[2:h + 2, 1:w + 1]
    o = np.empty((h * 2, w * 2), k.dtype)
    o[0::2, 0::2] = np.where((C == A) & (C != D) & (A != B), A, k)
    o[0::2, 1::2] = np.where((A == B) & (A != C) & (B != D), B, k)
    o[1::2, 0::2] = np.where((D == C) & (D != B) & (C != A), C, k)
    o[1::2, 1::2] = np.where((B == D) & (B != A) & (D != C), D, k)
    return o


def rescale(a, k):
    """픽셀 그림을 k배로 (2026-11-30 고침). Scale2x를 두 번(4배) 한 뒤 칸마다 가운데 색 하나를 고른다.
    면적 평균(이전 방식)은 색이 섞였다가 팔레트로 되돌아가며 흐릿해져서 버렸다. 새 색이 생기지 않는다."""
    if k == 1:
        return a
    key4 = _scale2x(_scale2x(key(a)))
    H, W = key4.shape
    w, h = round(a.shape[1] * k / 2) * 2, round(a.shape[0] * k)
    ys = ((np.arange(h) + 0.5) * H / h).astype(int)
    xs = ((np.arange(w) + 0.5) * W / w).astype(int)
    kk = key4[ys][:, xs]
    out = np.stack([(kk >> 24) & 255, (kk >> 16) & 255, (kk >> 8) & 255, kk & 255], -1).astype(np.uint8)
    out[out[..., 3] == 0] = 0
    return out


def crop_bottom(a, n):
    """아래 n줄을 잘라 화면에서 인물이 그만큼 내려가게 한다 (그림은 바닥에 붙어 선다)."""
    return a[:a.shape[0] - n] if n else a


def clean(path, box, k=1, drop=0, neck=False):
    a = np.array(Image.open(path).convert("RGBA"))
    a[..., 3] = np.where(a[..., 3] >= 128, 255, 0)
    if neck:
        a = fix_neck.fix(a)[0]
    a = rescale(a, k)
    a[a[..., 3] == 0] = 0
    return crop_bottom(outline(adopt(a, box, keep_lines=45)), drop)


def install(ch):
    base = os.path.join(F, "base", ch + ".png")
    k = SCALE.get(ch, 1)
    b0 = np.array(Image.open(base).convert("RGBA"))
    b0[..., 3] = np.where(b0[..., 3] >= 128, 255, 0)
    box = face_box(rescale(b0, k))
    jobs = [("default", BASE_EXPR.get(ch, "neutral"), base)]
    for p in glob.glob(os.path.join(F, "expr", ch + "_*.png")):
        jobs.append(("default", os.path.basename(p)[len(ch) + 1:-4], p))
    for p in glob.glob(os.path.join(F, "outfit", ch + "_*.png")):
        outfit, expr = os.path.basename(p)[len(ch) + 1:-4].split("_", 1)
        jobs.append((outfit, expr, p))
    for outfit, expr, src in jobs:
        dst = os.path.join(GAME, ch, outfit, expr + ".png")
        os.makedirs(os.path.dirname(dst), exist_ok=True)
        Image.fromarray(clean(src, box, k, DROP.get(ch, 0), ch in NECK_FIX)).save(dst)
    print(ch, len(jobs), "장")


if __name__ == "__main__":
    for ch in sys.argv[1:] or ["haru", "yeoreum", "gaeul"]:
        install(ch)
