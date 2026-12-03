# -*- coding: utf-8 -*-
"""진 루트 밑그림(art/cg/compose_true_v6.py)을 WAI img2img로 한 장면으로 녹인다 (2026-12-02). 타이틀 4차와 같은 0.40, 얼굴 보정 약하게(0.2)."""
import json, pathlib, importlib.util
HERE = pathlib.Path(__file__).parent
spec = importlib.util.spec_from_file_location("m", HERE / "make_cg_true_v6.py"); m = importlib.util.module_from_spec(spec); spec.loader.exec_module(m)
Q = "masterpiece, best quality, amazing quality, very aesthetic, absurdres, newest, general, 3girls, multiple girls, original, game cg, official art, "
FLAT = ", flat color, cel shading, thick outlines, clean lineart, simple coloring, two-tone shading"
W = {"h": "girl with black hair, very long straight hair, hime cut, blunt bangs, single side braid, blue eyes, star-shaped pupils",
     "y": "girl with brown hair, high ponytail, orange scrunchie, x hair ornament, brown eyes",
     "g": "girl with light purple hair, grey hair, hair over one eye, single braid over shoulder, half-closed eyes, purple eyes"}
S = {"wake": (f"pov, from below, three girls leaning over viewer, looking down at viewer, girl on left: {W['g']}, cream cardigan, girl in center: {W['h']}, serafuku, girl on right: {W['y']}, white track jacket, tears of joy, smile, blush, hospital ceiling, morning light", "1boy"),
     "together": (f"standing side by side behind wooden counter, holding paper forms, girl on left: {W['y']}, white track jacket, determined, girl in center: {W['h']}, serafuku, girl on right: {W['g']}, cream cardigan, lost and found room, cardboard boxes, evening sunlight, looking at viewer, upper body", "1boy"),
     "name": (f"reaching toward viewer, outstretched hands, calling out, tears, girl on left: {W['y']}, orange scarf, girl in center: {W['h']}, white scarf, girl on right: {W['g']}, light purple scarf, navy duffel coats, lost and found room at night, snow outside window, moonlight, upper body", "1boy"),
     "photo": (f"1boy, boy in center from behind, faceless male, white shirt, girls hugging boy's arms, girl on left: {W['g']}, cream cardigan, hands near mouth, laughing, girl hugging boy's left arm: {W['y']}, white shirt, laughing, girl hugging boy's right arm: {W['h']}, serafuku, smile, summer festival, night, paper lanterns, cowboy shot", "male face, boy looking at viewer")}
NEG = "bad quality, worst quality, worst detail, sketch, censor, nsfw, lowres, bad anatomy, bad hands, extra fingers, text, watermark, signature, multiple views, border, chibi, loli, child, glasses, 4girls, gradient, soft shading, glossy, (blue hair:1.2), red hair, orange hair, white hair, pink hair, dark skin, grey background, "
arms = {}
for k, (desc, nadd) in S.items():
    arms["true6_" + k] = {"model": "wai", "wh": [1344, 768], "steps": 28, "cfg": 6.0, "sampler": "euler_ancestral", "scheduler": "normal", "seeds": [11, 22],
        "loras": [["Eyes_for_Illustrious_Lora_Perfect_anime_eyes.safetensors", 0.5, 0.5]], "face": {"denoise": 0.2},
        "init": f"cgv6_{k}.png", "init_denoise": 0.40, "pos": Q + desc + FLAT, "neg": NEG + nadd, "desc": f"진 {k}: 밑그림 녹이기 0.40"}
(HERE / "cg_true_v6d.json").write_text(json.dumps({"round": "cg_true_v6d", "seed": 11, "out": "records/cg/v6/merge", "arms": arms}, ensure_ascii=False, indent=1), encoding="utf-8")
