# -*- coding: utf-8 -*-
"""회차 기록(game/Logs/transcripts/*.txt)을 읽어 연출·형식 문제를 찾는다. 글의 질은 사람이 읽고 판단한다.
사용: python tools/qa/transcript_qa.py  → 화면에 요약, game/Logs/transcripts/_qa.txt 에 자세히
찾는 것
 A 말하는 사람이 무대에 없음 (히로인·조연이 대사를 하는데 #show 되지 않음)
 B 장소가 바뀌었는데 앞 장소의 캐릭터가 남아 있음 (#bg 장소가 달라졌는데 hide 없음)
 C 한 무대에 넷 이상
 D 대사창에 비해 너무 긴 줄 (글자 수 기준)
 E 진엔딩 이름 공개 전 주인공 이름 노출
 F 형식: 겹친 공백, 짝 안 맞는 따옴표·괄호, 같은 줄 연속 반복
"""
import glob, os, re, collections

D = os.path.join(os.path.dirname(__file__), "..", "..", "game", "Logs", "transcripts")
NAME = "한결"
SPEAKER = {"하루": "haru", "여름": "yeoreum", "가을": "gaeul", "보리": "bori", "최 선생님": "teacher", "어머니": "mom", "할머니": "grandma"}
LONG = 110


def place(bg):
    return bg.split("_")[0] if bg else ""


def check(path):
    out = collections.defaultdict(list)
    stage, bg, revealed = set(), "", False
    prev = None
    lines = open(path, encoding="utf-8").read().splitlines()
    for no, raw in enumerate(lines, 1):
        s = raw.strip()
        m = re.match(r"〔(.*)〕$", s)
        if m:
            tags = [t.strip() for t in m.group(1).split("·")]
            hides = {t.split(":")[1] for t in tags if t.startswith("hide:")}
            newbg = next((t.split(":")[1] for t in tags if t.startswith("bg:")), None)
            if newbg is not None and newbg != bg:
                carried = stage - hides
                if bg and place(newbg) != place(bg) and carried and newbg not in ("black", "white"):
                    out["B"].append((no, "%s → %s, 남은: %s" % (bg, newbg, ",".join(sorted(carried)))))
                bg = newbg
            for t in tags:
                p = t.split(":")
                if p[0] == "show": stage.add(p[1])
                elif p[0] == "hide": stage.discard(p[1])
                elif p[0] == "name" and len(p) > 1 and p[1] == "reveal": revealed = True
            if len(stage) >= 4:
                out["C"].append((no, ",".join(sorted(stage))))
            continue
        if not s or s.startswith(("┌", "│", "└", "(", "=", "-", "갈림길")):
            continue
        m = re.match(r"^(.+?)「(.*)」$", s)
        if m:
            who, text = m.group(1), m.group(2)
            ch = SPEAKER.get(who)
            if ch and ch not in stage:
                out["A"].append((no, "%s: %s" % (who, text[:40])))
        else:
            text = s
        if len(text) > LONG:
            out["D"].append((no, "%d자: %s…" % (len(text), text[:40])))
        if NAME in s and not revealed:
            out["E"].append((no, s[:60]))
        if "  " in text or text.count("「") != text.count("」") or text.count("(") != text.count(")") or text.count("\"") % 2:
            out["F"].append((no, "형식: " + text[:60]))
        if prev == s:
            out["F"].append((no, "같은 줄 반복: " + s[:50]))
        prev = s
    return out


def main():
    report = []
    total = collections.Counter()
    for p in sorted(glob.glob(os.path.join(D, "[0-9]*.txt"))):
        r = check(p)
        report.append("## " + os.path.basename(p))
        for k in sorted(r):
            total[k] += len(r[k])
            for no, msg in r[k]:
                report.append("%s %5d  %s" % (k, no, msg))
    open(os.path.join(D, "_qa.txt"), "w", encoding="utf-8").write("\n".join(report))
    print(dict(total))


if __name__ == "__main__":
    main()
