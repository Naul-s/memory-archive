# 표정 작업 번호 기록·받기. 사용:
#   python art/pipeline/expr_jobs.py add haru/neutral=JOB ...
#   python art/pipeline/expr_jobs.py fetch   → records/chars/final/expr/{캐릭터}_{표정}.png
import json, os, sys, time, urllib.request
ROOT = os.path.join(os.path.dirname(__file__), "..", "..")
P = os.path.join(ROOT, "records", "chars", "final", "expr_jobs.json")
OUT = os.path.join(ROOT, "records", "chars", "final", "expr")
j = json.load(open(P)) if os.path.exists(P) else {}
if sys.argv[1] == "add":
    for a in sys.argv[2:]:
        k, v = a.split("=", 1); j[k] = v
    json.dump(j, open(P, "w"), indent=1, sort_keys=True); print(len(j), "jobs")
else:
    os.makedirs(OUT, exist_ok=True)
    for k, v in j.items():
        dst = os.path.join(OUT, k.replace("/", "_") + ".png")
        if os.path.exists(dst): continue
        for _ in range(10):
            try:
                open(dst, "wb").write(urllib.request.urlopen("https://api.pixellab.ai/mcp/images/%s/download" % v, timeout=60).read()); break
            except Exception: time.sleep(5)
    print("fetched", len(os.listdir(OUT)))
