# 배경 규격 검사: python check_base.py <베이스.png> [BaseGroundLine=243]
# -> 같은 폴더 Logs/base_check_<이름>.png (발 줄·플레이어 칸·화면 범위 표시) + 문제 목록 출력
# 규격: Docs/art-direction-backgrounds.md "배경 규격". 문제가 하나라도 나오면 넣지 않는다.
import sys, os
import numpy as np
from PIL import Image, ImageDraw

W, H = 688, 384
PLAYER_X = [0.07, 0.165, 0.26, 0.355]          # AreaView.PlayerSlots (화면 비율)
MONSTER_X = [0.62, 0.75, 0.88]                   # 대략 몬스터 칸


def check(path, gl=243):
    im = Image.open(path).convert("RGB")
    a = np.asarray(im).astype(float)
    g = a.mean(2)
    bad = []
    if im.size != (W, H):
        bad.append(f"크기 {im.size} != {W}x{H}")
        return bad, im
    feet = gl + 7
    top, bottom = feet - 234, feet + 126          # 화면에 보이는 줄 (640x360, 발 줄 = 화면 65%)
    if top < 0 or bottom > H:
        bad.append(f"BaseGroundLine {gl}: 화면이 그림 밖으로 나감 (보이는 줄 {top}~{bottom})")
    off = (W - 640) // 2
    xs = lambda v: int(v * 640) + off

    # 1) 발 줄 아래가 '바닥'인지: 발 줄 ~ +40줄의 각 줄 밝기가 너무 어둡거나(절벽 그림자) 단색이면 안 됨
    under = g[feet:feet + 40]
    if under.mean() < 18:
        bad.append(f"발 줄 아래 40줄이 너무 어두움 (평균 {under.mean():.0f}) -> 바닥 면이 안 보임")
    # 2) 화면 아래 끝까지 바닥: 보이는 아래 끝에서 위로 이어지는 '거의 검은 단색' 줄이 8줄 넘으면 안 됨
    run = 0
    for r in range(min(bottom, H) - 1, feet, -1):
        if g[r].std() < 6 and g[r].mean() < 25: run += 1
        else: break
    if run > 8:
        bad.append(f"화면 아래 {run}줄이 까만 단색 -> 바닥이 끊겨 보임")
    # 3) 바닥 뒷가장자리(발 줄 위 8~12줄)는 숫자로 못 잼 -> 검사 그림의 진한 초록 줄(발 줄 -12)~초록 줄 사이가 바닥 윗면인지 눈으로 확인
    # 4) 플레이어 칸 뒤에 앞쪽 큰 줄기/기둥: 칸 가운데 ±10px, 발 위 100줄이 세로로 거의 같은 어두운 색이면
    for i, v in enumerate(PLAYER_X):
        x = xs(v)
        col = g[feet - 100:feet - 5, x - 10:x + 10]
        if col.mean() < g[feet - 100:feet - 5].mean() * 0.7 and col.mean(1).std() < 8:
            bad.append(f"플레이어 {i + 1}번 칸(x {x}) 뒤에 큰 줄기/기둥일 수 있음 (그림으로 확인)")

    d = ImageDraw.Draw(im)
    d.rectangle([off, top, off + 639, bottom - 1], outline=(255, 255, 0))
    d.line([(0, feet), (W, feet)], fill=(0, 255, 0))
    d.line([(0, feet - 12), (W, feet - 12)], fill=(0, 120, 0))
    for v in PLAYER_X:
        d.rectangle([xs(v) - 10, feet - 40, xs(v) + 10, feet], outline=(255, 0, 255))
    for v in MONSTER_X:
        d.rectangle([xs(v) - 16, feet - 40, xs(v) + 16, feet], outline=(0, 200, 255))
    return bad, im


if __name__ == "__main__":
    p = sys.argv[1]
    gl = int(sys.argv[2]) if len(sys.argv) > 2 else 243
    bad, im = check(p, gl)
    os.makedirs("Logs", exist_ok=True)
    out = os.path.join("Logs", "base_check_" + os.path.splitext(os.path.basename(p))[0] + ".png")
    im.save(out)
    print(out)
    print("OK" if not bad else "\n".join("문제: " + b for b in bad))
    sys.exit(1 if bad else 0)
