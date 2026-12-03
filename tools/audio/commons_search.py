# 위키미디어 공용에서 CC0·퍼블릭 도메인 소리 파일 찾기. 사용: commons_search.py "검색어" ...
import json, sys, urllib.parse, urllib.request

API = "https://commons.wikimedia.org/w/api.php"
UA = {"User-Agent": "pixel-vn-asset-search/0.1 (personal game project)"}

def call(params):
    params["format"] = "json"
    u = API + "?" + urllib.parse.urlencode(params)
    return json.load(urllib.request.urlopen(urllib.request.Request(u, headers=UA)))

OK = ("cc0", "public domain", "pd", "cc-zero")
for q in sys.argv[1:]:
    r = call({"action": "query", "generator": "search", "gsrsearch": q + " filetype:audio", "gsrnamespace": 6, "gsrlimit": 30,
              "prop": "imageinfo", "iiprop": "url|size|extmetadata|mediatype", "iiextmetadatafilter": "LicenseShortName|Artist"})
    pages = (r.get("query") or {}).get("pages", {})
    print("==", q, len(pages))
    for p in pages.values():
        ii = (p.get("imageinfo") or [{}])[0]
        lic = ii.get("extmetadata", {}).get("LicenseShortName", {}).get("value", "")
        if not any(k in lic.lower() for k in OK):
            continue
        dur = ii.get("duration")
        print("  %-70s | %s | %s | %s" % (p["title"][5:75], lic, ii.get("size"), ii.get("url")))
