"""Tools/AudioGen/credits/*.json → Assets/Dramon/Audio/CREDITS.md

각 생성 스크립트(sfx_recipes.py 등)가 credits/ 폴더에 남긴 기록을 모아 표로 만든다.
    python3 Tools/AudioGen/build_credits.py
"""
import glob
import json
import os
import sys

sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
from sfxkit import ROOT, HERE, read_sources  # noqa: E402

OUT = os.path.join(ROOT, "Assets", "Dramon", "Audio", "CREDITS.md")
COMMON = "앞뒤 무음 자름, 크기 맞춤(최대 -1 dBFS), 44.1kHz 16bit 모노 wav"


def uniq(seq):
    out = []
    for s in seq:
        if s not in out:
            out.append(s)
    return out


def esc(s):
    return str(s).replace("|", "\\|")


def main():
    entries = {}
    for p in sorted(glob.glob(os.path.join(HERE, "credits", "*.json"))):
        with open(p, encoding="utf-8") as f:
            entries.update(json.load(f))

    src = read_sources()
    used_ids = []
    rows = []
    for name in sorted(entries, key=lambda n: entries[n]["file"]):
        e = entries[name]
        files = [f"{s['file']} ({s['title']})" for s in e["sources"]]
        if e.get("synth"):
            files.append("합성: " + ", ".join(e["synth"]))
        if e.get("how"):
            files.append(e["how"])
        urls = uniq(s["page"] for s in e["sources"]) or ["–"]
        authors = uniq(s["author"] for s in e["sources"])
        if e.get("synth"):
            authors.append("직접 제작(합성 레이어)")
        if not e["sources"] and not e.get("synth"):
            authors.append("직접 제작")
        lic = uniq(s["license"] for s in e["sources"])
        if e.get("synth") or not lic:
            lic.append("직접 제작")
        mods = e["mods"]
        if e["method"] != "합성" and e["file"].endswith(".wav"):
            mods = f"{mods}; {COMMON}" if mods else COMMON
        used_ids += [s["id"] for s in e["sources"]]
        rows.append("| " + " | ".join(esc(c) for c in [
            os.path.basename(e["file"]), e["method"], "<br>".join(files), "<br>".join(urls),
            ", ".join(authors), ", ".join(lic), mods]) + " |")

    used_ids = uniq(sorted(used_ids))
    ccby = [src[i] for i in used_ids if src[i]["license"].upper().startswith("CC-BY") or src[i]["license"].upper().startswith("CC BY")]

    lines = [
        "# Dramon 사운드 크레딧",
        "",
        "이 폴더의 소리 파일마다 어디서 가져왔는지, 어떻게 만들었는지 적은 표야.",
        "- 가져옴: 원본을 거의 그대로 씀 (자르기·변환·크기만 맞춤)",
        "- 가공: 원본 여러 개를 겹치고 피치·필터·에코 등을 바꿔 새 소리로 만듦",
        "- 합성: 스크립트로 파형을 직접 만듦",
        "",
        "다시 만들기: `Tools/AudioGen/sfx_recipes.py` (효과음), `Tools/AudioGen/bgm_songs.py` (배경음악·징글), 이 표: `Tools/AudioGen/build_credits.py`",
        "원본 파일: `_AudioRaw/src/` (git에 안 올라감), 출처 목록: `_AudioRaw/sources.tsv`",
        "",
        "## 파일별 기록",
        "",
        "| 파일 이름 | 방식 | 원본 / 제작 방법 | 출처 URL | 제작자 | 라이선스 | 수정 내용 |",
        "|---|---|---|---|---|---|---|",
        *rows,
        "",
        "## 사용한 원본 출처",
        "",
        "| 원본 | 제작자 | 라이선스 | 페이지 |",
        "|---|---|---|---|",
        *[f"| {esc(src[i]['title'])} | {esc(src[i]['author'])} | {src[i]['license']} | {src[i]['page']} |" for i in used_ids],
        "",
        "## 게임 크레딧 화면에 넣을 문구 (CC-BY)",
        "",
    ]
    if ccby:
        for s in ccby:
            lines.append(f"- \"{s['title']}\" by {s['author']}, {s['license']}, {s['page']}")
    else:
        lines.append("- 현재 CC-BY 소리는 없음 (모두 CC0 또는 직접 제작). 표기 의무는 없지만 넣고 싶다면 위 출처 표를 참고.")
    lines.append("")
    with open(OUT, "w", encoding="utf-8", newline="\n") as f:
        f.write("\n".join(lines))
    print(f"CREDITS.md: {len(rows)}줄, 원본 {len(used_ids)}개, CC-BY {len(ccby)}개")


if __name__ == "__main__":
    main()
