# 전투 이펙트를 pixelfx 로 다시 그려 Assets/Terminus/Art/Effects/<이름>[_S|_L|_XL]/frame_N.png 로 내보냄.
# 몬스터 크기 단계마다 같은 모양을 그 크기로 새로 그림 (그림을 늘리지 않음: 1px 선·점은 굵기만 정수로).
# 게임은 배율 1 로 띄움 (640x360 도트 격자). 단계 고르기는 AreaView.SizeSuffix (그림 캔버스 긴 변 40/56/88/112 경계).
#   python Tools/EffectGen/export_effects.py [이름...]     (pixelfx 클론: ../pixelfx, painter 확대 패치 필요)
import json, os, subprocess, sys, glob
from PIL import Image

ROOT = os.path.dirname(os.path.dirname(os.path.dirname(os.path.abspath(__file__))))
PFX = os.path.join(os.path.dirname(ROOT), "pixelfx")
OUT = os.path.join(ROOT, "Assets", "Terminus", "Art", "Effects")

# 크기 기준 = 몬스터 규격 몸 px (Tools/ThemeGallery/monsters.json, Docs/monster-art-guide.md). 확인받은 모습:
# 예전 슬라임(몸 54px x 화면 0.75 = 40.5px)에 타격 0.6, 발밑 이펙트 1.01 -> 몸 1px 당 타격 0.0148, 발밑 0.025.
# 단계마다 대표 몸 px 로 그림. 접미사 없음 = 큼 (플레이어 몸 57px 도 여기).
PER_PX = {"hit": 0.6 / 40.5, "self": 0.75 * 64 / 38 * 0.8 / 40.5}
TIERS = {"_S": 28, "_M": 41, "": 58, "_XL": 93, "_XXL": 115}   # 몸 <=32 / 33~49 / 50~79 / 80~100 / 101~120
GREEN = ["#08200c", "#145a20", "#2a9a3a", "#5cd860", "#a8f8a0", "#eaffe8"]
RED = ["#2a0808", "#5c0f12", "#a51d1d", "#e2401f", "#ff8a5a", "#ffd0b0", "#ffffff"]
P = "terminus/status-pop"
# 이름, pixelfx id, 옵션, 추가 인자, 종류(hit=대상 가운데·잘라냄 / self=발밑), 몬스터 크기 단계 여부
E = [
    ("FistKi", "impacts/crit-hit", {}, ["--max", "8", "--hit", "84,80"], "hit", True),
    ("EngineerBlast", "explosions/plasma-explosion", {}, ["--max", "13", "--fadeout"], "hit", True),
    ("PaladinSlash", "melee/double-slash", {"palette": ["#2a1a08", "#6a4410", "#b07a1a", "#e8b030", "#ffe066", "#fff6c4", "#ffffff"]}, [], "hit", True),
    ("AssassinStab", "melee/dagger-flurry", {"palette": ["#140a24", "#2e1650", "#5a2e90", "#8a5ad0", "#c0a0f0", "#f0e8ff", "#ffffff"]}, [], "hit", True),
    ("ArcaneWave", "arcane/mana-burst", {}, ["--max", "14", "--fadeout"], "hit", True),
    ("CounterHit", "melee/sword-slash", {"palette": RED}, [], "hit", True),
    ("MonsterSlash", "melee/sword-slash", {"palette": ["#141a24", "#2c3a50", "#56708e", "#8eaac4", "#c8dcec", "#f0f8ff", "#ffffff"]}, [], "hit", False),
    ("MonsterClaw", "melee/claw-swipe", {}, [], "hit", False),
    ("MonsterImpact", "impacts/blunt-hit", {}, [], "hit", False),
    ("FighterGuard", "arcane/rune-circle", {"palette": ["#1a0a04", "#4a1e08", "#8a3e10", "#c8701e", "#f0a838", "#ffd878", "#fff4cc", "#ffffff"]}, ["--max", "11", "--fade"], "self", False),
    ("EngineerShield", "scifi/force-field", {"shots": False}, ["--max", "11", "--fade"], "self", False),
    ("PaladinShield", "holy/blessing", {}, ["--max", "11", "--fade"], "self", False),
    ("AssassinSmoke", "spawn/poof", {"palette": ["#0c0814", "#22183a", "#3e2e60", "#62508a", "#9484b8", "#d4ccec"]}, [], "self", False),
    ("MonsterHarden", "holy/divine-shield", {"palette": ["#0c120c", "#1e2e1c", "#36502e", "#567a44", "#86a870", "#c4dcb0", "#f4fff0"]}, ["--max", "11", "--fade"], "self", True),
    ("Heal", P, {"icon": "cross", "debuff": False, "palette": GREEN}, [], "self", True),
]
STATUS = [
    ("Poison", "bubbles", True, ["#0a1a0c", "#1c4a20", "#2f8a32", "#5cc84a", "#a8f070", "#eaffc8"]),
    ("Ice", "snow", True, ["#06142a", "#12386a", "#2a72b8", "#5cb8f0", "#a8e4ff", "#ffffff"]),
    ("Lava", "flame", True, ["#2a0a04", "#6a1a08", "#c03a10", "#f07a1a", "#ffc040", "#fff0a0"]),
    ("InternalInjury", "heart", True, ["#1e0408", "#5a0a14", "#9a1424", "#d8303a", "#ff7a70", "#ffd0c8"]),
    ("Fear", "skull", True, ["#0e0816", "#2a1a3e", "#55407a", "#9a88c0", "#d0c4ec", "#ffffff"]),
    ("Mark", "crosshair", True, ["#200404", "#5a0a0a", "#a01818", "#ea3a2a", "#ff8a6a", "#ffe0d0"]),
    ("Brave", "sword", False, ["#2a1004", "#6a2a08", "#c05a10", "#f09a2a", "#ffd060", "#fff4c0"]),
    ("Evasion", "dash", False, ["#041a1a", "#0a4a48", "#168a80", "#3ac8b4", "#90f0dc", "#e8fff8"]),
    ("Absorption", "spiral", False, ["#0a0a24", "#1e2a6a", "#3a5ab0", "#5aa0e8", "#a0e0ff", "#f0ffff"]),
    ("Flooding", "drop", True, ["#040c24", "#0a2260", "#1446a8", "#2a7ae0", "#70b8ff", "#d8f0ff"]),
    ("Acid", "ooze", True, ["#141a04", "#3a4a08", "#6a8a10", "#b0d020", "#e0f860", "#fbffd0"]),
    ("Fusion", "trio", True, ["#100818", "#2e1a48", "#6a4aa0", "#b08ae0", "#e4d0ff", "#ffffff"]),
    ("Counter", "swords", False, ["#2a1a08", "#6a4410", "#b07a1a", "#e8b030", "#ffe066", "#fff6c4"]),
    ("Solid", "shield", False, ["#241404", "#5a3a10", "#a06a20", "#d8a040", "#f8d878", "#fff4d0"]),
    ("Protection", "halo", False, ["#2a2208", "#6a5a18", "#b8a030", "#f0d850", "#fff0a0", "#ffffff"]),
    ("IronWall", "gate", False, ["#0c1014", "#2a3640", "#4a5e6e", "#7a92a4", "#b4c8d6", "#eef6fa"]),
    ("Metal", "ingot", False, ["#101418", "#343c48", "#5a6674", "#8c98a8", "#c4ced8", "#ffffff"]),
    ("Indomitable", "star", False, ["#2a1004", "#7a3a08", "#d07a10", "#ffb830", "#ffe48a", "#ffffff"]),
    ("Blindness", "eye", False, ["#1a1a10", "#4a4a30", "#8a8a5a", "#d8d8a0", "#f8f8d8", "#ffffff"]),
    ("Dark", "moon", True, ["#0c0612", "#2a1040", "#4a2070", "#7a40b0", "#b080f0", "#e8d0ff"]),
    ("Contrarywind", "wind", True, ["#0c1418", "#2a4450", "#4a7888", "#86b4c4", "#c8e8f0", "#ffffff"]),
]
for n, icon, debuff, pal in STATUS:
    o = {"icon": icon, "debuff": debuff, "palette": pal}
    if n == "Fusion": o["accents"] = ["#f0502a", "#3a8ae8", "#4ac860"]
    E.append(("Status_" + n, P, o, [], "self", True))


def crop(d):
    # 그려진 부분의 합집합으로 잘라 타격이 그림 가운데 오게
    fs = sorted(glob.glob(os.path.join(d, "frame_*.png")), key=lambda p: int(os.path.basename(p)[6:-4]))
    ims = [Image.open(p).convert("RGBA") for p in fs]
    box = None
    for im in ims:
        b = im.getbbox()
        if b: box = b if box is None else (min(box[0], b[0]), min(box[1], b[1]), max(box[2], b[2]), max(box[3], b[3]))
    for p, im in zip(fs, ims): im.crop(box).save(p)


only = set(sys.argv[1:])
for name, fid, opts, extra, kind, tiered in E:
    if only and name not in only: continue
    for suffix, body in (TIERS.items() if tiered else [("", TIERS[""])]):
        d = os.path.join(OUT, name + suffix)
        o = dict(opts, scale=round(PER_PX[kind] * body, 3))
        r = subprocess.run(["node", "tools/export-frames.mjs", fid, d, "--fps", "12", *extra, "--opts", json.dumps(o)], cwd=PFX, capture_output=True, text=True)
        if r.returncode: sys.exit(r.stderr)
        if kind == "hit": crop(d)
        w, h = Image.open(os.path.join(d, "frame_0.png")).size
        print(f"{name + suffix:28} x{o['scale']:<6} {w}x{h}")
