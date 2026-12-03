# 사용: python art/bg/jobs_add.py id=job id=job ...  → records/bg/v1/jobs.json 에 더함
import json, os, sys
p = os.path.join(os.path.dirname(__file__), "..", "..", "records", "bg", "v1", "jobs.json")
j = json.load(open(p)) if os.path.exists(p) else {}
for a in sys.argv[1:]:
    k, v = a.split("=", 1); j[k] = v
json.dump(j, open(p, "w"), indent=1, sort_keys=True)
print(len(j), "jobs")
