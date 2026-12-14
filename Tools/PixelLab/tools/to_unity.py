"""build_slime 결과(왼쪽을 보는 프레임)를 유니티 몬스터 그림 폴더로 복사하고 DT_MonsterVisual.csv 에 행을 넣는다.

    python -I Tools/PixelLab/tools/to_unity.py <폴더 이름> <DT_Monster 행 이름>

예) python -I Tools/PixelLab/tools/to_unity.py lava_ash_wraith mon_ash_wraith

- Tools/PixelLab/<폴더>/<폴더>_<동작>/frame_N.png -> Assets/Terminus/Art/Monsters/<폴더>/<동작>/frame_N.png
  (이미 있던 frame_*.png 는 지우고 다시 씀. .meta 는 유니티가 만듦)
- 행이 이미 있으면 Source 만 맞춤. 없으면 끝에 `RowName,,,,,,,PixelLab/<폴더>` 를 붙임
- 그다음 유니티 메뉴 Terminus/Art/Build Monster Visuals 로 플립북을 만든다
"""
import os
import shutil
import sys

ROOT = os.path.dirname(os.path.dirname(os.path.abspath(__file__)))          # Tools/PixelLab
REPO = os.path.dirname(os.path.dirname(ROOT))                               # 유니티 프로젝트
ANIMS = ("idle", "attack", "hit", "defend", "special", "death")
CSV = os.path.join(REPO, "Assets", "Terminus", "Resources", "Data", "DT_MonsterVisual.csv")


def main():
    name, row = sys.argv[1], sys.argv[2]
    src = os.path.join(ROOT, name)
    dst = os.path.join(REPO, "Assets", "Terminus", "Art", "Monsters", name)
    for anim in ANIMS:
        sd = os.path.join(src, f"{name}_{anim}")
        frames = sorted((p for p in os.listdir(sd) if p.startswith("frame_") and p.endswith(".png")),
                        key=lambda p: int(p[6:-4]))
        dd = os.path.join(dst, anim)
        os.makedirs(dd, exist_ok=True)
        for old in os.listdir(dd):
            if old.startswith("frame_"):
                os.remove(os.path.join(dd, old))
        for p in frames:
            shutil.copyfile(os.path.join(sd, p), os.path.join(dd, p))
        print(anim, len(frames))

    text = open(CSV, encoding="utf-8-sig").read().splitlines()
    source = f"PixelLab/{name}"
    for i, line in enumerate(text):
        if line.split(",", 1)[0] == row:
            cols = line.split(",")
            cols[-1] = source
            text[i] = ",".join(cols)
            break
    else:
        text.append(f"{row},,,,,,,{source}")
    with open(CSV, "w", encoding="utf-8-sig", newline="\n") as f:
        f.write("\n".join(text) + "\n")
    print("row", row, "->", source)


if __name__ == "__main__":
    main()
