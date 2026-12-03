# itch.io 무료(또는 이름값 0원) 파일 받기. 사용: itch_dl.py <게임 페이지 URL> <파일 이름 일부> <저장 경로>
import http.cookiejar, json, re, sys, urllib.parse, urllib.request

page, want, out = sys.argv[1], sys.argv[2], sys.argv[3]
cj = http.cookiejar.CookieJar()
op = urllib.request.build_opener(urllib.request.HTTPCookieProcessor(cj))
op.addheaders = [("User-Agent", "Mozilla/5.0"), ("X-Requested-With", "XMLHttpRequest")]

def get(u):
    return op.open(u).read().decode("utf-8", "replace")

def post(u, data):
    return op.open(u, urllib.parse.urlencode(data).encode()).read().decode("utf-8", "replace")

html = get(page)
csrf = re.search(r'name="csrf_token" value="([^"]+)"', html).group(1)
uploads = re.findall(r'data-upload_id="(\d+)"', html)
if not uploads:
    # 이름값(name your own price): "No thanks" → 다운로드 페이지
    r = json.loads(post(page.rstrip("/") + "/download_url", {"csrf_token": csrf}))
    dl = r["url"]
    html = get(dl)
    csrf = re.search(r'name="csrf_token" value="([^"]+)"', html).group(1)
    base = dl
else:
    base = page
# 파일 이름과 upload id 짝
pairs = re.findall(r'data-upload_id="(\d+)".{0,800}?title="([^"]+)"', html, re.S)
print("files:", pairs)
uid = next(u for u, t in pairs if want.lower() in t.lower())
m = re.match(r"(https://[^/]+/[^/]+)", page)
key = re.search(r"/download/([^/?#]+)", base)
url = m.group(1) + "/file/" + uid + "?source=game_download" + ("&key=" + urllib.parse.quote(key.group(1), safe="") if key else "") + "&as_props=1&after_download_lightbox=true"
print("POST", url)
raw = post(url, {"csrf_token": csrf}); print(raw[:300]); r = json.loads(raw)
data = urllib.request.urlopen(urllib.request.Request(r["url"], headers={"User-Agent": "Mozilla/5.0"})).read()
open(out, "wb").write(data)
print("saved", out, len(data))
