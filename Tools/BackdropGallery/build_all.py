# 배경 정리 페이지 (아티팩트 "Terminus 전투 배경"): python build_all.py slime lava ...  ->  Temp/BackdropGallery/index.html + img/*.webp + files.json
# 테마 추가 = <테마>.json 만들고 인자에 이름 추가
import json, os, sys, shutil
from PIL import Image

ROOT = "C:/Unity_Projects/Terminus/"
ART = ROOT + "Assets/Terminus/Art/Backgrounds/"
PRE = os.path.join(os.path.dirname(os.path.abspath(__file__)), "previews") + "/"   # 전투 화면 미리보기 (BackdropPreview.Render 로 그려 webp 로 저장, 커밋함. Temp 는 Unity 재시작 때 지워짐)
HERE = os.path.dirname(os.path.abspath(__file__))
OUT = ROOT + "Temp/BackdropGallery"   # 게시용 결과 (커밋 안 함)
shutil.rmtree(OUT + "/img", ignore_errors=True)
os.makedirs(OUT + "/img", exist_ok=True)

def esc(s):
    return s.replace("&", "&amp;").replace("<", "&lt;").replace('"', "&quot;")

def img(src, name):
    im = Image.open(src)
    if getattr(im, "n_frames", 1) > 1:   # 움직이는 webp 는 그대로 복사
        shutil.copy(src, f"{OUT}/img/{name}.webp")
        return f"img/{name}.webp", im.width, im.height
    im = im.convert("RGBA")
    im.save(f"{OUT}/img/{name}.webp", lossless=True, quality=100)
    return f"img/{name}.webp", im.width, im.height

def path(s):
    return PRE + os.path.splitext(s[4:])[0] + ".webp" if s.startswith("pre:") else ART + s

tabs, panels = [], []
for theme in sys.argv[1:]:
    cfg = json.load(open(os.path.join(HERE, theme + ".json"), encoding="utf-8"))
    secs = []
    for sec in cfg["sections"]:
        sid = f"{theme}-{sec['id']}"
        body = []
        if sec.get("note"):
            body.append(f'<p class="note">{esc(sec["note"])}</p>')
        if sec.get("scenes"):
            cards = []
            for i, s in enumerate(sec["scenes"]):
                p, w, h = img(path(s["src"]), f"{sid}_s{i}")
                tag = f'<span class="tag">{esc(s["tag"])}</span>' if s.get("tag") else ""
                cards.append(f'<figure class="scene"><img src="{p}" width="{w}" height="{h}" alt="{esc(s["label"])}" loading="lazy">'
                             f'<figcaption>{tag}<b>{esc(s["label"])}</b><span>{esc(s.get("desc", ""))}</span></figcaption></figure>')
            body.append('<div class="scenes">' + "".join(cards) + "</div>")
        if sec.get("objects"):
            tiles = []
            for i, o in enumerate(sec["objects"]):
                p, w, h = img(path(o["src"]), f"{sid}_o{i}")
                tag = f'<span class="tag {o.get("tagclass", "")}">{esc(o["tag"])}</span>' if o.get("tag") else ""
                tiles.append(f'<figure class="obj"><div class="well"><img src="{p}" width="{w*2}" height="{h*2}" alt="{esc(o["label"])}" loading="lazy"></div>'
                             f'<figcaption>{tag}<b>{esc(o["label"])}</b><code>{esc(o.get("file", ""))} · {w}×{h}</code><span>{esc(o.get("desc", ""))}</span></figcaption></figure>')
            body.append('<div class="objs">' + "".join(tiles) + "</div>")
        secs.append(f'<section id="{sid}"><header><h3>{esc(sec["title"])}</h3><p class="sub">{esc(sec.get("sub", ""))}</p></header>{"".join(body)}</section>')
    jump = "".join(f'<button type="button" data-jump="{theme}-{s["id"]}">{esc(s["nav"])}</button>' for s in cfg["sections"])
    tabs.append(f'<a class="tab" href="#{theme}" data-theme-tab="{theme}">{esc(cfg["name"])}</a>')
    panels.append(f'<div class="panel" data-theme-panel="{theme}"><div class="phead"><h2>{esc(cfg["name"])}</h2>'
                  f'<p class="lead">{esc(cfg["lead"])}</p><p class="meta">{esc(cfg["meta"])}</p>'
                  f'<div class="jump">{jump}</div></div>{"".join(secs)}</div>')

html = open(os.path.join(HERE, "template_all.html"), encoding="utf-8").read()
html = html.replace("{{TABS}}", "".join(tabs)).replace("{{PANELS}}", "\n".join(panels)).replace("{{FIRST}}", sys.argv[1])
open(OUT + "/index.html", "w", encoding="utf-8").write(html)
files = {f"img/{f}": f"img/{f}" for f in sorted(os.listdir(OUT + "/img"))}
json.dump(files, open(OUT + "/files.json", "w"))
print(len(files), "images", round(sum(os.path.getsize(f"{OUT}/img/{f}") for f in os.listdir(OUT + "/img")) / 1e6, 2), "MB")
