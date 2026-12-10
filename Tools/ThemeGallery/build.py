# 던전 테마 도감 (아티팩트 "Terminus 던전 테마"): python build.py  ->  Temp/ThemeGallery/index.html + img/*.webp
# 몬스터·스킬·유물은 DT_*.csv 에서, 테마 설명과 초안 테마(메카 도시)는 themes.json 에서 읽음
import csv, json, os, shutil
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

def anim(folder, act):
    d = f"{MON}{folder}/{act}"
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
            "skills": sk, "sprite": visual.get(r["RowName"]) if os.path.isdir(MON + visual.get(r["RowName"], "-")) else None}

monsters = table("DT_Monster.csv")
tabs, panels, rows = [], [], []
for t in cfg["themes"]:
    if t.get("draft"):
        mons = [dict(m, skills=[tuple(s) for s in m["skills"]], passives=[("테마 특성", "고대 합금", "전투 시작 시 강철(받는 피해 1 고정)을 1사이클 동안 부여")] + ([("고유 패시브", *m["passive"])] if m.get("passive") else [])) for m in cfg[t["id"]]]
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
    tabs.append(f'<a class="tab" href="#{t["id"]}" data-theme-tab="{t["id"]}"><small>{t["tier"]}</small>{esc(t["name"])}</a>')
    panels.append(f'<div class="panel" data-theme-panel="{t["id"]}" hidden><div class="phead"><figure class="hero">{pic}</figure><div class="info">'
                  f'<p class="tier">{t["tier"]} · {t["floors"]} {draft}</p><h2>{esc(t["name"])}</h2><p class="lead">{esc(t["lead"])}</p>'
                  f'<p class="mood"><b>분위기</b> {esc(t["mood"])}</p><ul class="keys">{keys}</ul>{bal}'
                  f'<div class="jump">' + "".join(f'<button type="button" data-jump="{t["id"]}-{c.lower()}">{CAT[c]}</button>' for c, g in groups if g) + '</div></div></div>'
                  f'{secs}</div>')

html = open(os.path.join(HERE, "template.html"), encoding="utf-8").read()
html = html.replace("{{TABS}}", "".join(tabs)).replace("{{PANELS}}", "\n".join(panels)).replace("{{ROWS}}", "".join(rows))
open(OUT + "/index.html", "w", encoding="utf-8").write(html)
n = len(os.listdir(OUT + "/img"))
print(n, "images", round(sum(os.path.getsize(f"{OUT}/img/{f}") for f in os.listdir(OUT + "/img")) / 1e6, 2), "MB")
