# -*- coding: utf-8 -*-
"""배경 후처리.
  crop   : records/bg/v1/src/{id}_s22.png → 16:9(1344×756)로 잘라 records/bg/v1/crop/{id}.png
  upload <업로드 URL> : crop 폴더를 PixelLab에 올리고 ref를 records/bg/v1/refs.json 에 적음
  fetch  : records/bg/v1/jobs.json({id: job_id})의 결과를 받아 records/bg/v1/pix/{id}.png(320×180)와
           game/Assets/Resources/Art/bg/{id}.png(2배, 640×360)로 저장
  sheet  : 결과를 한 장의 대조표로 (records/bg/v1/_sheet_*.png)
"""
import glob, json, os, subprocess, sys, time, urllib.request
from PIL import Image

ROOT = os.path.abspath(os.path.join(os.path.dirname(__file__), "..", ".."))
V = os.path.join(ROOT, "records", "bg", "v1")
GAME_BG = os.path.join(ROOT, "game", "Assets", "Resources", "Art", "bg")


def crop():
    os.makedirs(os.path.join(V, "crop"), exist_ok=True)
    for f in sorted(glob.glob(os.path.join(V, "src", "*_s*.png"))):
        bid = os.path.basename(f).rsplit("_s", 1)[0]
        im = Image.open(f).convert("RGB")
        w, h = im.size
        nh = round(w * 9 / 16)
        top = (h - nh) // 2
        im.crop((0, top, w, top + nh)).save(os.path.join(V, "crop", bid + ".png"))
    print("crop", len(os.listdir(os.path.join(V, "crop"))))


def upload(url, only=None):
    refs_path = os.path.join(V, "refs.json")
    refs = json.load(open(refs_path)) if os.path.exists(refs_path) else {}
    for f in sorted(glob.glob(os.path.join(V, "crop", "*.png"))):
        bid = os.path.basename(f)[:-4]
        if only and bid not in only:
            continue
        if bid in refs and not only:
            continue
        out = subprocess.run(["curl", "-sS", "-F", "file=@" + f, url], capture_output=True, text=True).stdout
        refs[bid] = json.loads(out)["ref"]
        json.dump(refs, open(refs_path, "w"), indent=1)
    print("refs", len(refs))


def fetch():
    jobs = json.load(open(os.path.join(V, "jobs.json")))
    os.makedirs(os.path.join(V, "pix"), exist_ok=True)
    os.makedirs(GAME_BG, exist_ok=True)
    for bid, job in jobs.items():
        dst = os.path.join(V, "pix", bid + ".png")
        for attempt in range(20):
            try:
                data = urllib.request.urlopen("https://api.pixellab.ai/mcp/images/%s/download" % job, timeout=60).read()
                open(dst, "wb").write(data)
                break
            except Exception as e:
                time.sleep(5)
        else:
            print("!! 못 받음", bid)
            continue
        im = Image.open(dst).convert("RGB")
        if im.size != (320, 180):
            im = im.resize((320, 180), Image.NEAREST)
        im.resize((640, 360), Image.NEAREST).save(os.path.join(GAME_BG, bid + ".png"))
    print("fetched", len(jobs))


def sheet():
    fs = sorted(glob.glob(os.path.join(V, "pix", "*.png")))
    per = 12
    for p in range(0, len(fs), per):
        part = fs[p:p + per]
        cols = 3
        rows = (len(part) + cols - 1) // cols
        c = Image.new("RGB", (cols * 330, rows * 200), (0, 0, 0))
        from PIL import ImageDraw
        d = ImageDraw.Draw(c)
        for i, f in enumerate(part):
            x, y = (i % cols) * 330, (i // cols) * 200
            c.paste(Image.open(f).convert("RGB"), (x, y))
            d.text((x + 3, y + 182), os.path.basename(f)[:-4], fill=(255, 255, 0))
        c.save(os.path.join(V, "_sheet_%02d.png" % (p // per)))
    print("sheets", (len(fs) + per - 1) // per)


if __name__ == "__main__":
    cmd = sys.argv[1]
    if cmd == "crop": crop()
    elif cmd == "upload": upload(sys.argv[2], set(sys.argv[3:]) or None)
    elif cmd == "fetch": fetch()
    elif cmd == "sheet": sheet()
