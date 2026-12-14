# 몬스터 그림 생성 가이드: python guide.py [추가 그림 폴더...]  ->  Docs/monster-art-guide.md (팀원용, 커밋) + Temp/MonsterGuide/index.html (아티팩트 "Terminus 몬스터 생성 가이드")
# 규격은 monsters.json, 지금 그림 크기는 Assets/Terminus/Art/Monsters (+ 인자로 준 폴더) 의 대기 첫 장에서 잼
import csv, json, os, sys
from html import escape as esc
from PIL import Image

ROOT = "C:/Unity_Projects/Terminus/"
DATA = ROOT + "Assets/Terminus/Resources/Data/"
HERE = os.path.dirname(os.path.abspath(__file__))
OUT = ROOT + "Temp/MonsterGuide"
CAT = {"Normal": "일반", "Guardian": "가디언", "Boss": "보스"}

def table(name):
    return list(csv.DictReader(open(DATA + name, encoding="utf-8-sig")))

spec = json.load(open(os.path.join(HERE, "monsters.json"), encoding="utf-8"))
visual = {r["RowName"]: r["Source"].split("/")[-1] for r in table("DT_MonsterVisual.csv") if r.get("Source")}
folders = [ROOT + "Assets/Terminus/Art/Monsters"] + sys.argv[1:]

def now(row):  # 지금 그림 (캔버스, 몸 긴 쪽) 또는 None
    f = visual.get(row) or {"mon_ash_wraith": "lava_ash_wraith", "mon_volcano_salamander": "lava_volcano_salamander",
                            "mon_vulcanus": "lava_vulcanus", "mon_weakened_ignis": "lava_weakened_ignis"}.get(row)
    for base in folders:
        p = f"{base}/{f}/idle/frame_0.png"
        if f and os.path.exists(p):
            im = Image.open(p); bb = im.getbbox()
            return im.width, max(bb[2] - bb[0], bb[3] - bb[1])
    return None

themes, order = {}, []
for r in table("DT_Monster.csv"):
    t = r["Theme_KR"]
    if t not in themes: themes[t] = []; order.append(t)
    themes[t].append(r)

def status(s, n):
    if not n: return "new", "새로 만들기"
    return ("ok", "그대로") if abs(n[1] - s[1]) <= 2 else ("redo", "다시 만들기")

counts = {"new": 0, "redo": 0, "ok": 0}
secs, toc, md = [], [], []
for i, t in enumerate(order):
    rows = []
    for r in themes[t]:
        s, n = spec[r["RowName"]], now(r["RowName"])
        k, label = status(s, n); counts[k] += 1
        cur = f'{n[0]} / {n[1]}' if n else "-"
        md.append(f'| {r["DisplayName_KR"]} `{r["RowName"]}` | {CAT[r["MonsterCategory"]]} | {s[0]} | **{s[1]}** | {cur} | {label} | {s[2]} | {s[3]} |')
        rows.append(f'<tr><td><b>{esc(r["DisplayName_KR"])}</b><br><code>{r["RowName"]}</code></td><td>{CAT[r["MonsterCategory"]]}</td>'
                    f'<td class="n">{s[0]}</td><td class="n big">{s[1]}</td><td class="n">{cur}</td><td><span class="st {k}">{label}</span></td>'
                    f'<td>{esc(s[2])}</td><td class="lore">{esc(s[3])}</td></tr>')
    md.insert(len(md) - len(rows), f"\n## {t} ({len(rows)})\n\n| 몬스터 | 등급 | 캔버스 px | 몸 px | 지금 그림 캔버스 / 몸 | 할 일 | 설정 키 | 외형·설정 |\n|---|---|---|---|---|---|---|---|")
    toc.append(f'<a href="#t{i}">{esc(t)}</a>')
    secs.append(f'<section id="t{i}"><h2>{esc(t)} <small>{len(rows)}</small></h2><div class="wrap"><table><thead><tr><th>몬스터</th><th>등급</th>'
                f'<th>캔버스 px</th><th>몸 px</th><th>지금 그림<br>캔버스 / 몸</th><th>할 일</th><th>설정 키</th><th>외형·설정</th></tr></thead><tbody>{"".join(rows)}</tbody></table></div></section>')

html = f'''<!DOCTYPE html>
<html lang="ko"><head><meta charset="utf-8"><meta name="viewport" content="width=device-width, initial-scale=1">
<title>Terminus 몬스터 생성 가이드</title>
<style>
:root {{ --bg:#121117; --panel:#1b1a22; --well:#26242f; --line:#2f2d3a; --fg:#e8e5ef; --muted:#a29fb0; --accent:#f0a55a;
  --ok:#7fd4b0; --redo:#f0a55a; --new:#8fb4ff; --f-mono: ui-monospace, Consolas, monospace; }}
* {{ box-sizing: border-box; }}
body {{ margin:0; background:var(--bg); color:var(--fg); font: 15px/1.6 "Pretendard","Malgun Gothic",system-ui,sans-serif; }}
main {{ max-width: 1180px; margin: 0 auto; padding: 32px 20px 80px; }}
h1 {{ font-size: 28px; margin: 0 0 6px; }} h2 {{ font-size: 20px; margin: 40px 0 12px; }} h2 small {{ color: var(--muted); font-weight: 400; }}
p.sub {{ color: var(--muted); margin: 0 0 24px; }}
.rules {{ background: var(--panel); border: 1px solid var(--line); border-radius: 8px; padding: 18px 22px; }}
.rules h3 {{ margin: 0 0 8px; font-size: 16px; color: var(--accent); }} .rules ol, .rules ul {{ margin: 0 0 12px; padding-left: 20px; }} .rules li {{ margin: 4px 0; }}
.sum {{ display: flex; gap: 12px; flex-wrap: wrap; margin: 16px 0; }} .sum div {{ background: var(--panel); border: 1px solid var(--line); border-radius: 8px; padding: 10px 16px; }}
.sum b {{ font-size: 22px; font-family: var(--f-mono); display: block; }}
nav {{ display: flex; gap: 8px; flex-wrap: wrap; margin: 20px 0 0; }} nav a {{ color: var(--fg); background: var(--well); padding: 6px 12px; border-radius: 6px; text-decoration: none; }}
nav a:focus-visible, nav a:hover {{ outline: 2px solid var(--accent); }}
.wrap {{ overflow-x: auto; }}
table {{ border-collapse: collapse; width: 100%; font-size: 14px; }}
th, td {{ text-align: left; padding: 8px 10px; border-bottom: 1px solid var(--line); vertical-align: top; }}
th {{ color: var(--muted); font-weight: 500; white-space: nowrap; }}
td.n {{ font-family: var(--f-mono); white-space: nowrap; }} td.big {{ font-size: 17px; font-weight: 700; color: var(--accent); }}
td.lore {{ color: var(--muted); min-width: 280px; }} code {{ font-family: var(--f-mono); font-size: 12px; color: var(--muted); }}
.st {{ white-space: nowrap; font-size: 13px; padding: 2px 8px; border-radius: 10px; border: 1px solid currentColor; }}
.st.ok {{ color: var(--ok); }} .st.redo {{ color: var(--redo); }} .st.new {{ color: var(--new); }}
</style></head><body><main>
<h1>몬스터 생성 가이드</h1>
<p class="sub">몬스터 그림은 아래 규격 크기에 맞춰 생성합니다. 숫자는 Tools/ThemeGallery/monsters.json 에서 나옵니다. 설정과 외형 설명은 테마 도감 페이지와 같은 내용입니다.</p>
<div class="rules">
<h3>규칙</h3>
<ol>
<li><b>화면 배율은 모든 캐릭터가 1입니다.</b> 직업과 몬스터 모두 그림 1픽셀이 화면 도트 격자(640×360) 1칸입니다. 그래서 몬스터마다 배율을 따로 주지 않고, <b>크기 차이는 그림 속 몸 픽셀로만</b> 냅니다.</li>
<li><b>몸 px</b>는 대기 첫 장에서 투명하지 않은 부분의 긴 쪽(가로나 세로 중 큰 값)입니다. 이 숫자에 ±2px 안으로 맞춥니다.</li>
<li><b>캔버스 px</b>로 생성합니다. PixelLab <code>size</code> 에 이 값을 넣습니다(16~256 모두 가능). 캔버스는 몸이 90% 안에 들어가는 8의 배수입니다.</li>
<li><b>만든 뒤에 늘리거나 줄이지 않습니다.</b> 기계로 줄이면 외곽선과 눈이 깨집니다. 크기가 안 맞으면 다시 생성합니다.</li>
<li>보스는 등급과 상관없이 설정대로 크게도 작게도 그립니다(볼카누스·아틀라스 크게, 므네모시네·약화된 이그니스 작게).</li>
<li>직업 그림은 몬스터보다 1.5배 크다는 기존 규칙을 유지한 숫자입니다(예전 0.75 화면 기준 크기에 2/3 을 곱함).</li>
<li>나머지 절차(6개 동작, 방향, 내보내기)는 기존 <code>Tools/PixelLab/PIPELINE.md</code> 를 따릅니다. 게임 프레임은 왼쪽을 봅니다.</li>
</ol>
<h3>확인 방법</h3>
<ul><li>대기 첫 장을 열어 투명하지 않은 영역의 긴 쪽 픽셀을 잽니다(파이썬 <code>Image.open(p).getbbox()</code>). 표의 몸 px 와 비교합니다.</li>
<li>설정 키(cm·m)는 게임 도감에 보여 줄 숫자입니다. 그림 크기는 몸 px 를 따르고, 키는 분위기 참고용입니다.</li></ul>
</div>
<div class="sum"><div><b>{counts["new"]}</b>새로 만들기 (그림 없음)</div><div><b>{counts["redo"]}</b>다시 만들기 (규격과 다름)</div><div><b>{counts["ok"]}</b>그대로</div></div>
<nav aria-label="테마">{"".join(toc)}</nav>
{"".join(secs)}
</main></body></html>'''
RULES = """1. **화면 배율은 모든 캐릭터가 1이다.** 직업과 몬스터 모두 그림 1픽셀 = 화면 도트 격자(640x360) 1칸. 몬스터마다 배율을 따로 주지 않고, **크기 차이는 그림 속 몸 픽셀로만** 낸다.
2. **몸 px** = 대기 첫 장에서 투명하지 않은 부분의 긴 쪽(가로·세로 중 큰 값). 이 숫자에 ±2px 안으로 맞춘다.
3. **캔버스 px** 로 생성한다. PixelLab `size` 에 이 값(16~256). 캔버스는 몸이 90% 안에 들어가는 8의 배수.
4. **만든 뒤에 늘리거나 줄이지 않는다.** 기계로 줄이면 외곽선과 눈이 깨진다. 크기가 안 맞으면 다시 생성한다.
5. 보스는 등급과 상관없이 설정대로 크게도 작게도 그린다 (볼카누스·아틀라스 크게, 므네모시네·약화된 이그니스 작게).
6. 직업 그림이 몬스터보다 1.5배 크다는 기존 규칙을 유지한 숫자다 (예전 0.75 화면 기준 크기 x 2/3).
7. 나머지 절차(6개 동작, 방향, 내보내기)는 `Tools/PixelLab/PIPELINE.md`. 게임 프레임은 왼쪽을 본다.

**확인:** 대기 첫 장의 `Image.open(p).getbbox()` 긴 쪽을 표의 몸 px 와 비교. 설정 키(cm·m)는 게임 도감에 보여 줄 숫자이고 그림 크기는 몸 px 를 따른다."""
open(ROOT + "Docs/monster-art-guide.md", "w", encoding="utf-8", newline="\n").write(
    "# 몬스터 그림 생성 가이드\n\n> 자동 생성 파일: `python Tools/ThemeGallery/guide.py` 로 다시 만든다. 규격 원본은 `Tools/ThemeGallery/monsters.json` ([캔버스, 몸 px, 키, 설명]). 직접 고치지 말고 json 을 고칠 것.\n\n"
    "## 몬스터 그림 담당 팀원(과 그 Claude)에게: 확인 요청\n\n"
    "12-15 부터 전투 화면 배율이 직업·몬스터 모두 1 (640x360 도트 격자, 커밋 f893d04e) 로 바뀌었습니다. 예전에는 몬스터를 0.75 배로 그려서 "
    "64/96/128px 그림이 작게 보였지만, 이제 그림 크기가 그대로 화면 크기라 지금 그림들이 직업보다 커 보입니다. "
    "몬스터마다 배율을 따로 주면 도트 크기가 들쭉날쭉해져서, 크기는 그림 속 몸 픽셀로만 맞추기로 했습니다.\n\n"
    "- 아래 규칙과 표를 확인하고, 몬스터를 새로 만들거나 다시 만들 때 표의 **캔버스 px / 몸 px** 에 맞춰 주세요.\n"
    "- 리자드의 늪·침묵의 숲(`_build.json` 만 있는 것)은 아직 그림이 저장소에 없어서 '새로 만들기'로 나옵니다. 이미 만들었다면 이 규격과 비교해 주세요.\n"
    "- 규격이 이상하거나 PixelLab 에서 안 맞는 크기가 있으면 이 파일 아래 '의견' 에 적거나 기획 담당(LJH)에게 알려 주세요. 숫자는 `monsters.json` 에서 고칩니다.\n\n"
    "## 규칙\n\n" + RULES + f"\n\n## 할 일\n\n- 새로 만들기 {counts['new']} (그림 없음)\n- 다시 만들기 {counts['redo']} (지금 그림이 규격과 다름)\n- 그대로 {counts['ok']}\n"
    + "\n".join(md) + "\n\n## 의견\n\n(팀원 확인 후 여기에)\n")
os.makedirs(OUT, exist_ok=True)
open(OUT + "/index.html", "w", encoding="utf-8").write(html)
print(counts)
