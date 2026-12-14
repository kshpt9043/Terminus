# 움직이는 미리보기: anim_export.txt (베이스 조각 / 오브젝트 프레임 목록) -> previews/anim_<이름>.webp (무손실 움직이는 webp)
#  - 베이스: 그 베이스에 붙는 조각을 모두 얹어 방 전체 (가장자리는 프레임 PNG 의 투명도로 이미 섞여 있음)
#  - 오브젝트: 프레임 그대로
import os
from collections import defaultdict
from PIL import Image

HERE = os.path.dirname(os.path.abspath(__file__))
ART = os.path.join(HERE, "../../Assets/Terminus/Art/Backgrounds/")
OUT = os.path.join(HERE, "previews")
ov, props = defaultdict(list), []
for line in open(os.path.join(HERE, "anim_export.txt"), encoding="utf-8").read().splitlines():
    c = line.split("|")
    if c[0] == "O": ov[c[2]].append(((int(c[3]), int(c[4])), float(c[5]), c[6].split(";")))
    elif c[0] == "P": props.append((c[1], float(c[2]), c[3].split(";")))

def save(frames, ms, name):
    frames[0].save(os.path.join(OUT, f"anim_{name}.webp"), save_all=True, append_images=frames[1:], duration=ms, loop=0, lossless=True)

for base, items in ov.items():
    b = Image.open(ART + base + ".png").convert("RGBA")
    seqs = [(xy, [Image.open(ART + f).convert("RGBA") for f in fr], fps) for xy, fps, fr in items]
    n = max(len(s) for _, s, _ in seqs); fps = max(f for _, _, f in seqs)
    frames = []
    for i in range(n):
        im = b.copy()
        for xy, s, _ in seqs: im.alpha_composite(s[i % len(s)], xy)
        frames.append(im)
    save(frames, int(1000 / fps), base.split("/")[1] if not base.startswith("lizard") else base.replace("/", "_"))   # lizard_tribe/base 가 lava_temple/base 와 이름이 겹쳐서
for name, fps, fr in props:
    save([Image.open(ART + f).convert("RGBA") for f in fr], int(1000 / fps), name)
print(len(ov), "rooms,", len(props), "props")
