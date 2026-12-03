"""모델별 생성 실행기 (WAI·Anima·MOSS 등). 프롬프트 규칙은 .claude/skills/image-prompt/SKILL.md.

사용:
  python art/pipeline/gen.py art/pipeline/recipes/<레시피>.json [--arms 이름 ...]

레시피 형식:
{"round": "haru_v3", "seed": 777, "out": "records/haru_ref/v3",
 "arms": {"wai_a": {"model": "wai", "pos": "...", "neg": "...", "wh": [832, 1216],
                    "steps": 28, "cfg": 6.0, "sampler": "euler_ancestral", "scheduler": "normal",
                    "seeds": [1, 2, 3],                                   # 생략하면 레시피 seed 하나
                    "loras": [["파일.safetensors", 0.6, 0.6]],
                    "slg": false,                                         # MOSS용 SkipLayerGuidance
                    "hires": {"scale": 1.5, "denoise": 0.4, "steps": 20, "mode": "model"},
                    "face": {"denoise": 0.35},
                    "init": "파일.png", "init_denoise": 0.55,             # img2img: records/comfy/input/ 안의 그림에서 시작 (구도 유지)
                    "mask": "마스크.png"}}}                                 # init과 함께: 흰 곳만 다시 그림 (SetLatentNoiseMask)
최종 결과(얼굴 보정 > hires > base 순서로 마지막 단계)를 out/<arm>_s<seed>.png로 복사하고 out/log.jsonl에 남긴다.
그래프 구성은 Live2D-Automation/poc/gen/vt_iter.py(사용자 프로젝트)의 검증된 설정을 옮긴 것이다.
"""
from __future__ import annotations

import json, sys, time, shutil, pathlib, urllib.request

HOST = "http://127.0.0.1:8188"
ROOT = pathlib.Path(__file__).resolve().parents[2]
COMFY_OUT = ROOT / "records" / "comfy"

MODEL = {
    "wai": dict(ckpt="WAI-Nsfw-Illustrious-17.safetensors", latent="EmptyLatentImage"),
    "anima": dict(unet="anima-aesthetic-v1.1.safetensors", clip=("qwen_3_06b_base.safetensors", "stable_diffusion"),
                  vae="qwen_image_vae.safetensors", latent="EmptyLatentImage"),
    "moss": dict(unet="moss_image_sft_bf16.safetensors", clip=("qwen3.5_9b_bf16.safetensors", "moss_image"),
                 vae="flux2-vae_small.safetensors", latent="EmptyFlux2LatentImage"),
    "qwen2512": dict(unet="qwen_image_2512_fp8_e4m3fn.safetensors", clip=("qwen_2.5_vl_7b_fp8_scaled.safetensors", "qwen_image"),
                     vae="qwen_image_vae.safetensors", latent="EmptySD3LatentImage", shift=3.1),
}
# 상업 출시 금지 모델 (09 문서 2-3절): 레시피에 쓰면 멈춘다
BANNED = {"NoobAI-XL-v1.1.safetensors", "NovaAnimeILV190.safetensors", "qwen_image_2.1_int8_convrot.safetensors"}


class G:
    def __init__(self):
        self.g, self.n = {}, 0

    def add(self, cls, **inputs):
        self.n += 1
        self.g[str(self.n)] = {"class_type": cls, "inputs": inputs}
        return str(self.n)


def api(path, data=None, timeout=60):
    req = urllib.request.Request(HOST + path, data=None if data is None else json.dumps(data).encode(),
                                 headers={"Content-Type": "application/json"})
    with urllib.request.urlopen(req, timeout=timeout) as r:
        return json.loads(r.read())


def r16(x):
    return int(round(x / 16)) * 16


def build(prefix, a, seed):
    m = MODEL[a["model"]]
    for f in [m.get("ckpt"), m.get("unet")] + [l[0] for l in a.get("loras", [])]:
        if f in BANNED:
            raise SystemExit(f"상업 출시 금지 모델: {f}")
    g = G()
    if "ckpt" in m:
        ck = g.add("CheckpointLoaderSimple", ckpt_name=m["ckpt"])
        unet, clip, vae = [ck, 0], [ck, 1], [ck, 2]
    else:
        unet = [g.add("UNETLoader", unet_name=m["unet"], weight_dtype="default"), 0]
        clip = [g.add("CLIPLoader", clip_name=m["clip"][0], type=m["clip"][1], device="default"), 0]
        vae = [g.add("VAELoader", vae_name=m["vae"]), 0]
    for ln, sm, sc in a.get("loras", []):
        if "ckpt" in m:
            lo = g.add("LoraLoader", model=unet, clip=clip, lora_name=ln, strength_model=sm, strength_clip=sc)
            unet, clip = [lo, 0], [lo, 1]
        else:
            unet = [g.add("LoraLoaderModelOnly", model=unet, lora_name=ln, strength_model=sm), 0]
    if a.get("clip_skip"):
        clip = [g.add("CLIPSetLastLayer", clip=clip, stop_at_clip_layer=-a["clip_skip"]), 0]
    model = unet
    if m.get("shift"):
        model = [g.add("ModelSamplingAuraFlow", model=model, shift=m["shift"]), 0]
    if a.get("slg"):
        model = [g.add("SkipLayerGuidanceDiTSimple", model=model, double_layers="", single_layers="22",
                       start_percent=0.0, end_percent=0.5), 0]
    pos = [g.add("CLIPTextEncode", clip=clip, text=a["pos"]), 0]
    neg = [g.add("CLIPTextEncode", clip=clip, text=a.get("neg", "")), 0]
    W, H = a["wh"]
    lat = g.add(m["latent"], width=W, height=H, batch_size=1)

    def ks(latent, steps, denoise):
        return g.add("KSampler", model=model, seed=seed, steps=steps, cfg=a["cfg"], sampler_name=a["sampler"],
                     scheduler=a["scheduler"], positive=pos, negative=neg, latent_image=[latent, 0], denoise=denoise)

    if a.get("init"):
        li = g.add("LoadImage", image=a["init"])
        sc0 = g.add("ImageScale", image=[li, 0], upscale_method="lanczos", width=W, height=H, crop="center")
        lat = g.add("VAEEncode", pixels=[sc0, 0], vae=vae)
        if a.get("mask"):   # 부분 다시 그리기: 흰색=다시 그림 (records/comfy/input/ 안의 흑백 그림)
            lm = g.add("LoadImage", image=a["mask"])
            ms = g.add("ImageScale", image=[lm, 0], upscale_method="nearest-exact", width=W, height=H, crop="center")
            mk = g.add("ImageToMask", image=[ms, 0], channel="red")
            lat = g.add("SetLatentNoiseMask", samples=[lat, 0], mask=[mk, 0])
        k1 = ks(lat, a["steps"], a.get("init_denoise", 0.55))
    else:
        k1 = ks(lat, a["steps"], 1.0)
    img = [g.add("VAEDecode", samples=[k1, 0], vae=vae), 0]
    last = g.add("SaveImage", images=img, filename_prefix=f"{prefix}_base")
    h = a.get("hires")
    if h:
        W2, H2 = r16(W * h["scale"]), r16(H * h["scale"])
        if h.get("mode", "model") == "latent":
            ul = g.add("LatentUpscale", samples=[k1, 0], upscale_method="nearest-exact", width=W2, height=H2, crop="disabled")
        else:
            um = g.add("UpscaleModelLoader", model_name="RealESRGAN_x4plus_anime_6B.pth")
            up = g.add("ImageUpscaleWithModel", upscale_model=[um, 0], image=img)
            sc = g.add("ImageScale", image=[up, 0], upscale_method="lanczos", width=W2, height=H2, crop="disabled")
            ul = g.add("VAEEncode", pixels=[sc, 0], vae=vae)
        k2 = ks(ul, h.get("steps", a["steps"]), h["denoise"])
        img = [g.add("VAEDecode", samples=[k2, 0], vae=vae), 0]
        last = g.add("SaveImage", images=img, filename_prefix=f"{prefix}_hires")
    f = a.get("face")
    if f:
        det = g.add("UltralyticsDetectorProvider", model_name="bbox/face_yolov8m.pt")
        fd = g.add("FaceDetailer", image=img, model=model, clip=clip, vae=vae, positive=pos, negative=neg,
                   bbox_detector=[det, 0], guide_size=f.get("guide", 1024), guide_size_for=True, max_size=f.get("guide", 1024),
                   seed=seed, steps=f.get("steps", a["steps"]), cfg=a["cfg"], sampler_name=a["sampler"],
                   scheduler=a["scheduler"], denoise=f["denoise"], feather=8, noise_mask=True, force_inpaint=True,
                   bbox_threshold=0.5, bbox_dilation=10, bbox_crop_factor=f.get("crop", 2.5), sam_detection_hint="center-1",
                   sam_dilation=0, sam_threshold=0.93, sam_bbox_expansion=0, sam_mask_hint_threshold=0.7,
                   sam_mask_hint_use_negative="False", drop_size=10, wildcard="", cycle=1)
        last = g.add("SaveImage", images=[fd, 0], filename_prefix=f"{prefix}_face")
    return g.g, last


def run(graph, last, timeout=1800):
    pid = api("/prompt", {"prompt": graph})["prompt_id"]
    t0 = time.time()
    while time.time() - t0 < timeout:
        h = api(f"/history/{pid}")
        if pid in h:
            st = h[pid].get("status", {})
            if st.get("completed") or st.get("status_str") in ("success", "error"):
                return h[pid], time.time() - t0
        time.sleep(2)
    raise TimeoutError(pid)


def main():
    R = json.loads(pathlib.Path(sys.argv[1]).read_text(encoding="utf-8"))
    only = sys.argv[sys.argv.index("--arms") + 1:] if "--arms" in sys.argv else None
    out = ROOT / R["out"]
    out.mkdir(parents=True, exist_ok=True)
    for name, a in R["arms"].items():
        if only and name not in only:
            continue
        for seed in a.get("seeds", [R["seed"]]):
            prefix = f"pixelvn/{R['round']}/{name}_s{seed}"
            graph, last = build(prefix, a, seed)
            rec = {"round": R["round"], "arm": name, "seed": seed, "recipe": a}
            try:
                hist, sec = run(graph, last)
                st = hist.get("status", {}).get("status_str")
                imgs = hist["outputs"].get(last, {}).get("images", [])
                if imgs:
                    src = COMFY_OUT / imgs[0].get("subfolder", "") / imgs[0]["filename"]
                    shutil.copy(src, out / f"{name}_s{seed}.png")
                rec.update(status=st, sec=round(sec), file=f"{name}_s{seed}.png" if imgs else None,
                           error=None if st == "success" else hist.get("status", {}).get("messages", [])[-1:])
            except Exception as e:  # noqa: BLE001
                rec.update(status="error", error=repr(e))
            with open(out / "log.jsonl", "a", encoding="utf-8") as fh:
                fh.write(json.dumps(rec, ensure_ascii=False) + "\n")
            print(name, seed, rec["status"], rec.get("sec"), rec.get("error") or "", flush=True)


if __name__ == "__main__":
    main()
