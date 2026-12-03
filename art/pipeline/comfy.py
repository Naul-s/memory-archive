"""ComfyUI API로 워크플로를 실행하고 결과 PNG를 모은다.

사용:
  python art/pipeline/comfy.py <레시피.json>

레시피 형식:
  {"workflow": "workflows/wai_sdxl.json", "out": "records/haru_ref/v1",
   "jobs": [{"name": "wai_s1", "pos": "...", "neg": "...", "w": 832, "h": 1216, "seed": 1}, ...]}
워크플로 JSON 안의 "__POS__", "__NEG__", "__W__", "__H__", "__SEED__", "__PREFIX__"를 job 값으로 바꾼다.
생성 기록(레시피 사본, 프롬프트 ID)은 out 폴더의 log.json에 남긴다 (09 문서 5절).
"""
import json, sys, time, shutil, urllib.request, pathlib

HOST = "http://127.0.0.1:8188"
ROOT = pathlib.Path(__file__).resolve().parents[2]          # pixel-vn
COMFY_OUT = ROOT / "records" / "comfy"


def call(path, data=None):
    req = urllib.request.Request(HOST + path, data=json.dumps(data).encode() if data else None,
                                 headers={"Content-Type": "application/json"})
    with urllib.request.urlopen(req, timeout=60) as r:
        return json.loads(r.read())


def fill(node, job):
    if isinstance(node, dict):
        return {k: fill(v, job) for k, v in node.items()}
    if isinstance(node, list):
        return [fill(v, job) for v in node]
    if isinstance(node, str):
        table = {"__POS__": job["pos"], "__NEG__": job.get("neg", ""), "__W__": job["w"], "__H__": job["h"],
                 "__SEED__": job["seed"], "__PREFIX__": "pixelvn/" + job["name"]}
        if node in table:
            return table[node]
    return node


def main(recipe_path):
    recipe_path = pathlib.Path(recipe_path)
    recipe = json.loads(recipe_path.read_text(encoding="utf-8"))
    wf_path = pathlib.Path(__file__).parent / recipe["workflow"]
    wf = json.loads(wf_path.read_text(encoding="utf-8"))
    wf = {k: v for k, v in wf.items() if not k.startswith("_")}
    out = ROOT / recipe["out"]
    out.mkdir(parents=True, exist_ok=True)
    log = {"recipe": recipe, "workflow": recipe["workflow"], "results": []}

    for job in recipe["jobs"]:
        t0 = time.time()
        pid = call("/prompt", {"prompt": fill(wf, job)})["prompt_id"]
        while True:
            hist = call(f"/history/{pid}")
            if pid in hist and hist[pid].get("status", {}).get("completed"):
                break
            if pid in hist and hist[pid].get("status", {}).get("status_str") == "error":
                raise SystemExit(f"{job['name']}: 실패 {hist[pid]['status']}")
            time.sleep(1.5)
        files = []
        for node_out in hist[pid]["outputs"].values():
            for img in node_out.get("images", []):
                src = COMFY_OUT / img.get("subfolder", "") / img["filename"]
                dst = out / f"{job['name']}.png"
                shutil.copy(src, dst)
                files.append(dst.name)
        dt = time.time() - t0
        print(f"{job['name']}: {files} ({dt:.0f}s)", flush=True)
        log["results"].append({"name": job["name"], "prompt_id": pid, "files": files, "sec": round(dt)})

    (out / "log.json").write_text(json.dumps(log, ensure_ascii=False, indent=2), encoding="utf-8")


if __name__ == "__main__":
    main(sys.argv[1])
