# -*- coding: utf-8 -*-
# 실내 회벽 질감: 벽 색에 곱하는 그림 (128 = 그대로, 어두우면 어둡게). 큰 흙손 자국만 있고 잔무늬는 없음
# 이어 붙여도 이음매가 없음. 2048칸 = 8 m. 실행: python plaster.py ../../../Assets/Art/Shop/Textures
import sys, zlib, struct, numpy as np
N, M = 2048, 8.0; PX = N / M
def step(x, e, w): t = np.clip((x - e) / w + .5, 0, 1); return t * t * (3 - 2 * t)
def trowel(seed=5, n=620):
    """흙손으로 넓게 바른 결. 살짝 휜 넓은 자국을 겹쳐 칠함"""
    r = np.random.default_rng(seed); v = np.zeros((N, N))
    for i in range(n):
        L, W = r.uniform(.55, 1.35) * PX, r.uniform(.13, .30) * PX; a = r.normal(.0, .55) + (np.pi / 2 if r.random() < .22 else 0); bend = r.uniform(-.35, .35) / L; cx, cy = r.uniform(0, N, 2); R = int(L * .62 + W); y, x = np.mgrid[-R:R, -R:R].astype(np.float32); c, s = np.cos(a), np.sin(a)
        p = x * c + y * s; q = -x * s + y * c + bend * p * p; k = np.interp(q, np.linspace(-W, W, 15), r.uniform(-1, 1, 15)); m = step(L / 2 - np.abs(p) + k * L * .07, 0, .05 * PX) * step(W / 2 - np.abs(q), 0, .035 * PX)
        t = r.normal(0, .046); lip = step(q, W * .36, .05 * PX) * .022; X = (np.arange(-R, R) + int(cx)) % N; Y = (np.arange(-R, R) + int(cy)) % N; I = np.ix_(Y, X); b = v[I]; v[I] = b + (t + lip - b) * m * .8
    return 1 + v - v.mean()
def save(path, v):
    b = np.clip(v * 128, 0, 255).round().astype(np.uint8); raw = np.hstack([np.zeros((N, 1), np.uint8), b[::-1]]).tobytes(); ch = lambda t, d: struct.pack('>I', len(d)) + t + d + struct.pack('>I', zlib.crc32(t + d))
    open(path, 'wb').write(b'\x89PNG\r\n\x1a\n' + ch(b'IHDR', struct.pack('>IIBBBBB', N, N, 8, 0, 0, 0, 0)) + ch(b'IDAT', zlib.compress(raw, 9)) + ch(b'IEND', b'')); print(path, 'min %.3f max %.3f std %.4f' % (v.min(), v.max(), v.std()))
if __name__ == '__main__': save(sys.argv[1] + '/Plaster_Trowel.png', trowel())
