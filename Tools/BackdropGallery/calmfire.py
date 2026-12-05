# calmfire.py (배경 불 애니메이션, 문서 7.9 "불꽃") : PixelLab 불 프레임을 차분하게
#  1) 시간으로 부드럽게 (앞뒤 장면 0.25 / 자신 0.5) -> 확 튀는 불티·조각이 옅어짐
#  2) 끝 4장을 처음 4장에 섞어 12장 반복 -> 중간 장면 넣어 24장
#  3) 불꽃 둘레(원래 불꽃 + 위로 넉넉히)만 생성 결과, 나머지(배경·후광·받침)는 원래 그림
#  4) fixh: 프레임마다 불꽃 몸통 높이를 원래 높이로 맞춤 (생성 결과가 세로로 늘었다 줄었다 하면 눈이 아픔) - 속의 혀 움직임만 남음
import sys
import numpy as np
from PIL import Image, ImageFilter

def feather(im, w=6):   # 가장자리 w px 를 투명도로 베이스와 섞기 (상자 경계 안 보이게)
    a = np.array(im); h, ww = a.shape[:2]
    y, x = np.mgrid[0:h, 0:ww]
    d = np.minimum(np.minimum(x, ww - 1 - x), np.minimum(y, h - 1 - y)).astype(np.float32)
    a[..., 3] = (np.clip(d / w, 0, 1) * 255).astype(np.uint8)
    return Image.fromarray(a)

def flame(a):
    r, g, b = a[..., 0].astype(int), a[..., 1].astype(int), a[..., 2].astype(int)
    warm = ((r > 170) & (r - b > 80) & (g > 70)) | ((r > 210) & (g > 170))
    green = (g > 150) & (g - r > 50) & (g - b > 30)
    violet = (r > 150) & (b > 150) & (g < r - 50)
    return warm | green | violet

def body(m):
    """가장 큰 이어진 불꽃 덩어리 (떨어진 불티·조각, 받침의 작은 빛 뺌)"""
    seen = np.zeros_like(m); best = np.zeros_like(m); bestn = 0
    for y0, x0 in zip(*np.nonzero(m)):
        if seen[y0, x0]: continue
        comp = [(y0, x0)]; seen[y0, x0] = True; i = 0
        while i < len(comp):
            y, x = comp[i]; i += 1
            for yy, xx in ((y - 1, x), (y + 1, x), (y, x - 1), (y, x + 1)):
                if 0 <= yy < m.shape[0] and 0 <= xx < m.shape[1] and m[yy, xx] and not seen[yy, xx]:
                    seen[yy, xx] = True; comp.append((yy, xx))
        if len(comp) > bestn:
            bestn = len(comp); best = np.zeros_like(m)
            for y, x in comp: best[y, x] = True
    return best

def fix_height(f, top0, base, ymax=None, xr=None):
    m = flame(f)
    if ymax is not None: m[ymax + 1:] = False
    if xr is not None: m[:, :xr[0]] = False; m[:, xr[1]:] = False
    b = body(m)
    ys = np.nonzero(b)[0]
    if len(ys) == 0: return f
    topf = ys.min()
    if base - topf < 2: return f
    o = f.copy()
    k = (base - topf) / max(base - top0, 1)
    for y in range(base + 1):
        sy = int(round(base - (base - y) * k))
        o[y] = f[min(max(sy, 0), f.shape[0] - 1)]
    return o

def calm(frames, src, up=10, side=4, smooth=False, fixh=True, ymax=None, xr=None):
    """frames: animate_image 결과 16장 경로 (입력 그림 index 0 은 빼고), src: 원래 베이스에서 자른 조각"""
    s = np.array(Image.open(src).convert("RGB")).astype(float)
    fr = [np.array(Image.open(p).convert("RGB")).astype(float) for p in frames]
    m0 = flame(s)
    if ymax is not None: m0[ymax + 1:] = False
    if xr is not None: m0[:, :xr[0]] = False; m0[:, xr[1]:] = False
    ys = np.nonzero(body(m0))[0]; top0, base = ys.min(), ys.max()
    if ymax is None: ymax = base   # 불꽃 밑동 줄. 그 아래(그릇·제단·횃대)는 늘 원래 그림 그대로 (안 그러면 받침이 같이 움직임)
    if fixh:
        fr = [fix_height(f, top0, base, ymax, xr) for f in fr]
    if smooth:   # 쓰지 않음: 정적이고 렉 걸린 것처럼 보임 (사용자)
        fr = [0.25 * fr[i - 1] + 0.5 * fr[i] + 0.25 * fr[(i + 1) % 16] for i in range(16)]
    loop = [fr[i + 12] * (1 - (i + 1) / 5) + fr[i] * ((i + 1) / 5) if i < 4 else fr[i] for i in range(12)]
    dbl = []
    for i in range(12): dbl += [loop[i], (loop[i] + loop[(i + 1) % 12]) / 2]
    # 둘레: 원래 불꽃을 위로 up, 옆으로 side 만큼 넓힘 (불꽃은 위로 타오르니까), 경계 흐리게
    m = m0.copy()
    for _ in range(side): m[:, 1:] |= m[:, :-1].copy(); m[:, :-1] |= m[:, 1:].copy()
    for _ in range(up): m[:-1] |= m[1:].copy()
    m[ymax + 1:] = False
    k = np.array(Image.fromarray((m * 255).astype(np.uint8)).filter(ImageFilter.GaussianBlur(1.5))).astype(float)[..., None] / 255
    k[ymax + 1:] = 0   # 흐림이 받침으로 번지지 않게
    return [feather(Image.fromarray((s * (1 - k) + d * k).clip(0, 255).astype(np.uint8)).convert("RGBA")) for d in dbl]
