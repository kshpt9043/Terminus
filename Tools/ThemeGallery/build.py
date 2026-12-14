# 던전 테마 도감 (아티팩트 "Terminus 던전 테마"): python build.py  ->  Temp/ThemeGallery/index.html + img/*.webp
# 몬스터·스킬·유물은 DT_*.csv 에서, 테마 설명과 초안 테마(메카 도시)는 themes.json 에서 읽음
import csv, json, os, shutil, sys
from html import escape as esc
from PIL import Image

ROOT = "C:/Unity_Projects/Terminus/"
DATA = ROOT + "Assets/Terminus/Resources/Data/"
MON = ROOT + "Assets/Terminus/Art/Monsters/"
PRE = ROOT + "Tools/BackdropGallery/previews/"
HERE = os.path.dirname(os.path.abspath(__file__))
OUT = ROOT + "Temp/ThemeGallery"
ACTS = [("idle", "대기"), ("attack", "공격"), ("hit", "피격"), ("defend", "방어"), ("special", "스페셜"), ("death", "사망")]
CAT = {"Normal": "일반", "Guardian": "가디언", "Boss": "보스"}
TYPE = {"Attack": "공격", "Defense": "방어", "Special": "특수"}

shutil.rmtree(OUT, ignore_errors=True)
os.makedirs(OUT + "/img")

def table(name):
    return list(csv.DictReader(open(DATA + name, encoding="utf-8-sig")))

skills = {r["RowName"]: r for r in table("DT_Skill.csv")}
relics = {r["RowName"]: r for r in table("DT_Relic.csv")}
visual = {r["RowName"]: r["Source"].split("/")[-1] for r in table("DT_MonsterVisual.csv") if r.get("Source")}
cfg = json.load(open(os.path.join(HERE, "themes.json"), encoding="utf-8"))
quest_rows = table("DT_Quest.csv")

def reward_text(kind, target, value):
    if kind == "GiveRelic": return f'유물 [{relics[target]["RelicName"]}] (봉인 → 완료 시 해방)' if target in relics else f"유물 {target}"
    if kind == "GiveCurrency": return f"골드 {int(value):,} (정산 때)" if target == "Gold" else f"던전 재화 {value} (봉인된 상자 → 완료 시 열림)"
    if kind == "GiveSkill": return f"스킬 {target}"
    if kind == "UpgradeSkill": return f"스킬 강화 {value}"
    return ""

def quests_of(theme):  # DT_Quest 행 -> 카드 모양 (의뢰서 본문은 QuestStory, '\\n— 서명' 으로 끝남)
    out = []
    for r in quest_rows:
        if r["Theme"] != theme: continue
        body, _, sender = r.get("QuestStory", "").partition("\\n— ")
        rew = reward_text(r["ClearRewardType"], r["ClearRewardTargetID"], r["ClearRewardValue"])
        if r["AcceptRewardType"] != "None":
            rew = "수락 시 " + reward_text(r["AcceptRewardType"], r["AcceptRewardTargetID"], r["AcceptRewardValue"]).split(" (")[0] + " · 완료 시 " + rew
        out.append(dict(id=r["RowName"], name=r["QuestName"], force=r["Force"], goal=r["QuestDesc"], reward=rew,
                        room=r["SpecialRoomID"] if r["bInjectSpecialRoom"] == "True" else "", letter=body, sender=sender))
    return out

def quest_section(sid, title, qs):
    return (f'<section id="{sid}"><h3>{title} <small>{len(qs)}</small></h3><div class="quests">' + "".join(
        f'<article class="letter"><p class="qf">{esc(q["force"])} · {q["id"]}</p><h4>{esc(q["name"])}</h4><p class="qb">{esc(q["letter"])}</p>'
        f'<p class="qs">— {esc(q["sender"])}</p><dl><dt>목표</dt><dd>{esc(q["goal"])}</dd><dt>보상</dt><dd>{esc(q["reward"])}</dd>'
        + (f'<dt>특수 방</dt><dd>{esc(q["room"])}</dd>' if q["room"] else "") + '</dl></article>' for q in qs) + '</div></section>')

# 아직 이 브랜치에 없는 그림: 팀 브랜치(unity)의 _build.json 으로 다시 만든 프레임 폴더. 인자 없으면 안 씀
#   python build.py <PixelLab 출력 폴더> <몬스터 그림 폴더>   (출력: <폴더>/<폴더>_<동작>/frame_N.png, 그림: <폴더>/<동작>/frame_N.png)
EXTRA = {}
LIZ = {"raider": "lizardharrier", "shaman": "lizardpowwow", "guardian": "lizardguard"}
for base in sys.argv[1:]:
    for f in os.listdir(base):
        if f.startswith(("lizard_", "forest_", "lava_")) and os.path.isdir(f"{base}/{f}"):
            kind, rest = f.split("_", 1)
            row = "mon_lizard" + LIZ.get(rest, rest) if kind == "lizard" else "mon_" + rest
            sub = f"{base}/{f}/{f}_" if os.path.isdir(f"{base}/{f}/{f}_idle") else f"{base}/{f}/"
            if os.path.isdir(sub + "idle") and row not in visual.values(): EXTRA[row] = (f, sub)
lore = json.load(open(os.path.join(HERE, "monsters.json"), encoding="utf-8"))

def anim(folder, act):
    d = EXTRA[folder][1] + act if folder in EXTRA else f"{MON}{folder}/{act}"
    folder = EXTRA[folder][0] if folder in EXTRA else folder
    names = sorted((f for f in os.listdir(d) if f.endswith(".png")), key=lambda f: int(f.split("_")[1].split(".")[0]))
    frames = [Image.open(f"{d}/{f}").convert("RGBA") for f in names]
    out = f"img/{folder}_{act}.webp"
    frames[0].save(f"{OUT}/{out}", save_all=True, append_images=frames[1:], duration=100, loop=0, lossless=True)
    return out, frames[0].width

def hero(src):
    if not src:
        return ""
    shutil.copy(PRE + src, f"{OUT}/img/hero_{src}")
    return f"img/hero_{src}"

def now_px(m):  # 지금 그림의 몸 크기 (대기 첫 장에서 투명 아닌 부분의 긴 쪽)
    if not m.get("sprite"): return " · 그림 없음"
    f = m["sprite"]; d = (EXTRA[f][1] if f in EXTRA else f"{MON}{f}/") + "idle/frame_0.png"
    im = Image.open(d); bb = im.getbbox()
    return f" · 지금 그림 캔버스 {im.width}px · 몸 {max(bb[2] - bb[0], bb[3] - bb[1])}px"

def card(m):
    # m: name, cat, floor, hp, atk, def, concept, notes, passives[(kind, name, desc)], skills[(name, type, weight, desc)], sprite(folder) or None
    well = '<div class="well empty"><span>그림 없음</span></div>'
    if m.get("sprite"):
        srcs = {a: anim(m["sprite"], a) for a, _ in ACTS}
        w = srcs["idle"][1] * 3
        btns = "".join(f'<button type="button" data-src="{srcs[a][0]}" aria-pressed="{str(a == "idle").lower()}">{k}</button>' for a, k in ACTS)
        well = f'<div class="well"><img src="{srcs["idle"][0]}" width="{w}" height="{w}" alt="{esc(m["name"])}" loading="lazy"></div><div class="acts" role="group" aria-label="동작">{btns}</div>'
    total = sum(s[2] for s in m["skills"]) or 1
    sk = "".join(f'<li><span class="st {s[1].lower()}">{TYPE.get(s[1], s[1])}</span><b>{esc(s[0])}</b><span class="w">{round(100 * s[2] / total)}%</span><p>{esc(s[3])}</p></li>' for s in m["skills"])
    pas = "".join(f'<p class="pas"><b>{esc(k)} · {esc(n)}</b> {esc(d)}</p>' for k, n, d in m.get("passives", []))
    notes = f'<p class="nt">{esc(m["notes"])}</p>' if m.get("notes") else ""
    floor = f' · {esc(m["floor"])}' if m.get("floor") else ""
    return (f'<article class="mon">{well}<div class="body"><header><h4>{esc(m["name"])}</h4><span class="cat {m["cat"].lower()}">{CAT[m["cat"]]}{floor}</span></header>'
            f'<dl class="stat"><div><dt>체력</dt><dd>{m["hp"]}</dd></div><div><dt>공격</dt><dd>{m["atk"]}</dd></div><div><dt>방어</dt><dd>{m["def"]}</dd></div></dl>'
            + (f'<div class="dex"><p><b>크기</b> {esc(m["lore"][2])}</p><p>{esc(m["lore"][3])}</p>'
               f'<p class="spec">그림 규격 (작업용) 캔버스 {m["lore"][0]}px · 몸 {m["lore"][1]}px{now_px(m)}</p></div>' if m.get("lore") else "") +
            f'<p class="cc">{esc(m["concept"])}</p>{pas}{notes}<ul class="sk">{sk}</ul></div></article>')

def from_csv(r):
    sk = []
    for i in (1, 2, 3):
        sid, wt = r[f"Skill{i}_ID"], r[f"Skill{i}_Weight"]
        if sid and sid in skills:
            s = skills[sid]
            sk.append((s["DisplayName_KR"], s["SkillType"], int(wt or 0), s["Description_KR"]))
    floor = r["AppearFloor"] if r["MonsterCategory"] == "Boss" and r["AppearFloor"].endswith("층") and r["AppearFloor"][0].isdigit() else ""
    return {"name": r["DisplayName_KR"], "cat": r["MonsterCategory"], "floor": floor, "hp": int(r["BaseHP"]), "atk": int(r["BaseATK"]), "def": int(r["BaseDEF"]),
            "concept": r["Concept_KR"].replace("\n", " "), "notes": r["SpecialMechanic_Notes"], "passives": [("패시브", relics[i]["RelicName"], relics[i]["RelicDesc"]) for i in r["PassiveID"].split(";") if i.strip() in relics],
            "skills": sk, "lore": lore.get(r["RowName"]),
            "sprite": visual.get(r["RowName"]) if os.path.isdir(MON + visual.get(r["RowName"], "-")) else (r["RowName"] if r["RowName"] in EXTRA else None)}

monsters = table("DT_Monster.csv")
tabs, panels, rows = [], [], []
for t in cfg["themes"]:
    if t.get("draft"):
        mons = [dict(m, skills=[tuple(s) for s in m["skills"]], passives=([("테마 특성", "고대 합금", "전투 시작 시 강철(받는 피해 1 고정)을 1사이클 동안 부여")] if m["cat"] != "Normal" else []) + ([("고유 패시브", *m["passive"])] if m.get("passive") else [])) for m in cfg[t["id"]]]
        for m in mons: m["lore"] = next((lore[r["RowName"]] for r in monsters if r["DisplayName_KR"] == m["name"] and r["RowName"] in lore), None)
    else:
        mons = [from_csv(r) for r in monsters if r["Theme_KR"] == t["name"]]
    groups = [(c, [m for m in mons if m["cat"] == c]) for c in CAT]
    rng = lambda ms: f'{min(m["hp"] for m in ms)}~{max(m["hp"] for m in ms)}' if ms else "-"
    drawn = sum(1 for m in mons if m.get("sprite"))
    rows.append(f'<tr><td><a href="#{t["id"]}">{esc(t["name"])}</a>{" <span class=dr>초안</span>" if t.get("draft") else ""}</td><td>{t["tier"]}</td>'
                + "".join(f'<td class="n">{rng(g)}</td>' for _, g in groups) + f'<td class="n">{drawn}/{len(mons)}</td><td>{esc(t["backdrop"])}</td></tr>')
    h = hero(t.get("hero"))
    pic = f'<img src="{h}" alt="{esc(t["name"])} 전투 화면" loading="lazy">' if h else f'<div class="nohero t-{t["id"]}"><span>배경 {esc(t["backdrop"])}</span></div>'
    keys = "".join(f"<li>{esc(k)}</li>" for k in t["keys"])
    bal = f'<p class="bal"><b>난이도 초안</b> {esc(t["balance"])}</p>' if t.get("balance") else ""
    draft = '<span class="dr">초안 · 데이터 없음</span>' if t.get("draft") else ""
    secs = "".join(f'<section id="{t["id"]}-{c.lower()}"><h3>{CAT[c]} <small>{len(g)}</small></h3><div class="mons">{"".join(card(m) for m in g)}</div></section>' for c, g in groups if g)
    qs = cfg.get(t["id"] + "_quests", []) or quests_of(t["name"])
    if qs:
        secs += quest_section(f'{t["id"]}-quest', "퀘스트 초안" if t.get("draft") else "퀘스트", qs)
    common = quests_of(t["tier"])   # 같은 계층 테마 어디서나 나오는 공용 퀘스트
    if common:
        secs += quest_section(f'{t["id"]}-common', f'{t["tier"]} 공용 퀘스트', common)
    tabs.append(f'<a class="tab" href="#{t["id"]}" data-theme-tab="{t["id"]}"><small>{t["tier"]}</small>{esc(t["name"])}</a>')
    panels.append(f'<div class="panel" data-theme-panel="{t["id"]}" hidden><div class="phead"><figure class="hero">{pic}</figure><div class="info">'
                  f'<p class="tier">{t["tier"]} · {t["floors"]} {draft}</p><h2>{esc(t["name"])}</h2><p class="lead">{esc(t["lead"])}</p>'
                  f'<p class="bal trait"><b>테마 특성</b> {esc(t["trait"])}</p><p class="mood"><b>분위기</b> {esc(t["mood"])}</p><ul class="keys">{keys}</ul>{bal}'
                  f'<div class="jump">' + "".join(f'<button type="button" data-jump="{t["id"]}-{c.lower()}">{CAT[c]}</button>' for c, g in groups if g) + ('<button type="button" data-jump="' + t["id"] + '-quest">퀘스트</button>' if qs else '') + ('<button type="button" data-jump="' + t["id"] + '-common">공용 퀘스트</button>' if common else '') + '</div></div></div>'
                  f'{secs}</div>')

html = open(os.path.join(HERE, "template.html"), encoding="utf-8").read()
html = html.replace("{{TABS}}", "".join(tabs)).replace("{{PANELS}}", "\n".join(panels)).replace("{{ROWS}}", "".join(rows))
open(OUT + "/index.html", "w", encoding="utf-8").write(html)
n = len(os.listdir(OUT + "/img"))
print(n, "images", round(sum(os.path.getsize(f"{OUT}/img/{f}") for f in os.listdir(OUT + "/img")) / 1e6, 2), "MB")
