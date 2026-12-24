# -*- coding: utf-8 -*-
# 물건 모양을 만드는 도구 모음 (prop_parts가 불러서 모든 물건 파일에서 씀)
from shop_parts import UP, V
from mathutils.bvhtree import BVHTree
import math
Z = V((0, 0, 0)); PI = math.pi

# ---------------------------------------------------------------- 도구
VIEW = [V((math.cos(a) * math.cos(e), math.sin(a) * math.cos(e), math.sin(e))) for e in (.15, .6, 1.1, 1.5) for a in [2 * PI * i / 12 + .1 for i in range(12)]]
def faces_out(m):
    """뒤집힌 면 고치기: 뒷면만 보이는 면은 뒤집고, 양쪽이 다 보이는 얇은 면은 안쪽 면을 하나 더 붙임 (유니티는 뒷면을 안 그려서 검게 보임)"""
    vs = [p for q in m.f for p in q]; n = 0; ids = []
    for q in m.f: ids.append(list(range(n, n + len(q)))); n += len(q)
    T = BVHTree.FromPolygons(vs, ids); add = []
    for i, q in enumerate(m.f):
        o = sum(((q[k] - q[0]).cross(q[k + 1] - q[0]) for k in range(1, len(q) - 1)), V((0, 0, 0)))
        if o.length < 4e-5: continue
        o.normalize(); c = sum(q, V((0, 0, 0))) / len(q); see = [0, 0]
        for d in VIEW:
            if abs(o.dot(d)) > .15 and T.ray_cast(c + d * 3, -d, 4)[2] == i: see[o.dot(d) < 0] += 1
        if see[1] > 1 and not see[0]: q.reverse()
        elif see[1] > 1: add.append(([p - o * .002 for p in reversed(q)], m.c[i]))
    for q, c in add: m.f.append(q); m.c.append(c)
def done(m, name):
    m.f = [[V(p) for p in q] for q in m.f]; faces_out(m); faces_out(m); A = [[f(p[i] for q in m.f for p in q) for f in (min, max)] for i in range(3)]; o = V(((A[0][0] + A[0][1]) / 2, (A[1][0] + A[1][1]) / 2, A[2][0])); g = min(1, .74 / (A[0][1] - A[0][0])); m.f = [[(V(p) - o) * g for p in q] for q in m.f]; return m.build('Item_' + name)
def rib(m, pts, th, cu, cl, z=0., ridge=0., sh=0):
    """가운데가 솟은 납작한 띠: pts=[(x, y, 왼쪽 폭, 오른쪽 폭)]. 날·깃털·잎·활대에 씀. 폭이 0이면 뾰족한 끝"""
    P = [V((p[0], p[1], 0)) for p in pts]; n = len(P); R = []
    for i in range(n):
        t = (P[min(i + 1, n - 1)] - P[max(i - 1, 0)]).normalized(); k = V((-t.y, t.x, 0)); a, b = pts[i][2:]; h = th if a + b > 1e-6 else 0; c = P[i] + k * ((a if ridge > 0 else b) * ridge); R.append((P[i] + k * a + UP * z, c + UP * z, P[i] - k * b + UP * z, h, k))
    for (a, c, b, h, k), (a2, c2, b2, h2, k2) in zip(R, R[1:]):
        for s in (1, -1):
            for e, e2, col, d in ((a, a2, cu, k), (b, b2, cl, -k)):
                q = [c + UP * h * s, c2 + UP * h2 * s, e2, e]; q = [p for j, p in enumerate(q) if (p - q[j - 1]).length > 1e-6]
                if len(q) > 2: m.face(q, col, sh + (0 if s > 0 else -1), d * .3 + UP * s)
    for r, d in ((R[0], P[0] - P[1]), (R[-1], P[-1] - P[-2])):
        if r[3]: m.face([r[0], r[1] + UP * r[3], r[2], r[1] - UP * r[3]], cu, sh - 1, d)
def slab(m, P, z0, z1, col, sh=0, k=1., side=None):
    """눕힌 판: 위에서 본 꼭짓점 P=[(x, y)], k<1이면 윗면이 좁아져 모서리가 깎임"""
    c = V((sum(p[0] for p in P) / len(P), sum(p[1] for p in P) / len(P), 0)); B = [V((x, y, z0)) for x, y in P]; T = [c + (V((x, y, 0)) - c) * k + UP * z1 for x, y in P]; a = sum(P[i][0] * P[(i + 1) % len(P)][1] - P[(i + 1) % len(P)][0] * P[i][1] for i in range(len(P)))
    m.face(T, col, sh + 1, UP); m.face(B, col, sh - 1, -UP)
    for i in range(len(P)): j = (i + 1) % len(P); e = B[j] - B[i]; m.face([B[i], B[j], T[j], T[i]], side or col, sh, V((e.y, -e.x, 0)) * (1 if a > 0 else -1))
def ngon(n, r, rot=0., c=(0, 0), ry=None): return [(c[0] + r * math.cos(rot + 2 * PI * i / n), c[1] + (ry or r) * math.sin(rot + 2 * PI * i / n)) for i in range(n)]
def ball(m, c, r, col, k=6, sq=1.): m.lathe([(0, -r * sq, col, 0), (r * .8, -r * .6 * sq, col, 0), (r, 0, col, 0), (r * .7, r * .7 * sq, col, 0), (0, r * sq, col, 0)], k, c, PI / k)
def gem(m, c, r, col, k=6, h=.6): m.lathe([(0, -r * h, col, 0), (r, 0, col, 0), (r * .55, r * h, col, 0), (0, r * h, col, 1)], k, c, PI / k)
def ring(m, c, r, w, h, col, k=8, col2=None):
    """눕힌 고리"""
    x, y, z = c; I, O = ngon(k, r - w, PI / k, (x, y)), ngon(k, r, PI / k, (x, y))
    for i in range(k):
        j = (i + 1) % k; o = V((O[i][0] + O[j][0] - 2 * x, O[i][1] + O[j][1] - 2 * y, 0)); q = col2 if col2 and i % 2 else col; F = lambda A, i, s: V((*A[i], z + s * h / 2))
        for s in (1, -1): m.face([F(I, i, s), F(I, j, s), F(O, j, s), F(O, i, s)], q, s, UP * s)
        m.face([F(O, i, 1), F(O, j, 1), F(O, j, -1), F(O, i, -1)], q, 0, o); m.face([F(I, i, 1), F(I, j, 1), F(I, j, -1), F(I, i, -1)], q, -1, -o)
def tube(m, prof, k=8, col='leather', z=0., rot=None, y=0.):
    """X축으로 누운 통. prof=[(x, 반지름)], col은 색 이름 또는 (칸 i, 옆면 j) → 색"""
    rot = PI / k if rot is None else rot; P = lambda x, r, j: V((x, y + r * math.cos(rot + 2 * PI * j / k), z + r * math.sin(rot + 2 * PI * j / k)))
    for i, ((x0, r0), (x1, r1)) in enumerate(zip(prof, prof[1:])):
        for j in range(k):
            q = [P(x0, r0, j), P(x0, r0, j + 1), P(x1, r1, j + 1), P(x1, r1, j)]; q = [p for a, p in enumerate(q) if (p - q[a - 1]).length > 1e-6]
            if len(q) < 3: continue
            a = rot + 2 * PI * (j + .5) / k; o = V((r0 - r1, math.cos(a) * (x1 - x0), math.sin(a) * (x1 - x0))); m.face(q, col(i, j) if callable(col) else col, 1 if o.normalized().z > .6 else -1 if o.normalized().z < -.3 else 0, o)
def band(m, x, r, w, col, k=8, z=0., rot=None): tube(m, [(x, r - .015), (x, r), (x + w, r), (x + w, r - .015)], k, col, z, rot)
def hilt(m, L, r, col, bcol, nb, pr, pcol):
    """손잡이: 날이 시작되는 x=0에서 -X로 L만큼"""
    tube(m, [(-L, 0), (-L, r), (-L / 2, r * 1.12), (0, r), (0, 0)], 6, col); [band(m, -L + L * (i + .5) / nb - .005, r * 1.28, .011, bcol, 6) for i in range(nb)]
    if pr: tube(m, [(-L - pr * 1.6, 0), (-L - pr * 1.4, pr * .6), (-L - pr * .8, pr), (-L - .1 * pr, pr * .6), (-L, 0)], 6, pcol)
def arc(x0, x1, f, n): return [(x0 + (x1 - x0) * i / n, f(i / n)) for i in range(n + 1)]
def both(fn): fn(1); fn(-1)


# ---------------------------------------------------------------- 석고 레퍼런스의 음영을 옮기는 도구 (2026-12-24): 빛을 받는 면 / 그늘진 면 / 날 선 모서리를 따로 칠함
def edged(w, th, lo=None, e=.80, h=.52):
    """날의 단면: 날 선 모서리 - 넓은 면 - 능선 - 넓은 면 - 날 선 모서리. lo=아래쪽 폭"""
    b = w if lo is None else lo; return [(w, 0), (w * e, th * h), (0, th), (-b * e, th * h), (-b, 0)]
STEEL = (('white', 'steel', 'steel2', 'silver'), (0, 0, -2, -1))   # edged 단면의 네 면 색과 명암 (위에서 빛)
def loft(m, secs, cols, shs=None, z=0., bend=False):
    """길게 이은 단면. secs=[(x, y, 단면 또는 None(뾰족한 끝))], 단면=[(가로, 높이)] 위에서 아래로. cols=면마다 색, 또는 (칸, 면) → 색. 아랫면은 거울처럼. bend=True면 단면이 길을 따라 돌아감(굽은 날·뿔)"""
    n = len(next(p for _, _, p in secs if p)); C = cols if callable(cols) else lambda i, j: cols[j]; S = shs or (0,) * n
    Q = [V((x, y, 0)) for x, y, _ in secs]; T = [(Q[min(i + 1, len(Q) - 1)] - Q[max(i - 1, 0)]).normalized() if bend else V((1, 0, 0)) for i in range(len(Q))]; K = [V((-t.y, t.x, 0)) for t in T]
    R = [[c + k * a + UP * b for a, b in p] if p else [c] * n for c, k, (_, _, p) in zip(Q, K, secs)]
    def quad(q, col, sh, o):
        q = [V(p) + UP * z for k, p in enumerate(q) if (V(p) - V(q[k - 1])).length > 1e-6]
        if len(q) > 2: m.face(q, col, sh, o)
    F = lambda p: V((p.x, p.y, -p.z))
    for i, (A, B) in enumerate(zip(R, R[1:])):
        for j in range(n - 1): q = [A[j], A[j + 1], B[j + 1], B[j]]; quad(q, C(i, j), S[j], UP); quad([F(p) for p in q], C(i, j), S[j] - 1, -UP)
        for j, d in ((0, 1), (n - 1, -1)):
            if max(A[j].z, B[j].z) > 1e-6: quad([A[j], B[j], F(B[j]), F(A[j])], C(i, min(j, n - 2)), S[min(j, n - 2)] - (d < 0), (K[i] + K[i + 1]) * d)
    for A, i, d in ((R[0], 0, -1), (R[-1], len(R) - 2, 1)):
        if (A[0] - A[-1]).length > 1e-6: [quad([A[j], A[j + 1], F(A[j + 1]), F(A[j])], C(i, j), -1, T[0 if d < 0 else -1] * d) for j in range(n - 1)]
def grip(m, L, r, n, col, gap, k=8, x0=-.034):
    """손잡이: 불룩한 마디 n개와 그 사이의 좁은 홈. 가드 뒤(x0)에서 x=-L까지"""
    d = (L + x0) / n; P = [(-L, 0)]
    for i in range(n): x = -L + d * i; P += [(x, r * .80), (x + d * .16, r * .80), (x + d * .26, r), (x + d * .90, r * 1.02)]
    tube(m, P + [(x0, r * .70), (0, r * .70), (0, 0)], k, lambda i, j: gap if i % 4 in (1, 2) and 0 < i < 4 * n + 1 else col)
def knob(m, x, r, col, k=8):
    """손잡이 끝의 깎은 공. x에서 -X로 붙음"""
    tube(m, [(x - r * 1.95, 0), (x - r * 1.85, r * .48), (x - r * 1.35, r * .92), (x - r * .75, r), (x - r * .20, r * .68), (x + .004, r * .42), (x + .004, 0)], k, col)
def jewel(m, c, r, col, light, k=4, h=.8, rot=0.):
    """깎은 보석: 바깥 경사면 + 밝은 윗면"""
    m.lathe([(0, -.002, col, 0), (r, 0, col, -1), (r * .52, r * h, light, 0), (0, r * h, light, 0)], k, c, rot)
def shard(m, x, y, ang, L, w, th, cu, cl, z=0.):
    """마름모 수정 조각 하나 (각도는 도)"""
    a = math.radians(ang); d = V((math.cos(a), math.sin(a), 0)); rib(m, [(x + d.x * L * t, y + d.y * L * t, q, q) for t, q in ((0, w * .55), (.42, w), (1, 0))], th, cu, cl, z)

# ---------------------------------------------------------------- 석고 도구 2 (전체 다시 만들기): 석고처럼 왼쪽 위에서 빛이 온다고 보고 면마다 명암을 정함
LIGHT = V((-.42, .52, .74)).normalized()
def lit(n, sh=0, lo=.38): k = n.normalized().dot(LIGHT) if n.length > 1e-9 else .5; return sh + (1 if k > .80 else 0 if k > lo else -1)
def ccw2(P): P = [V((p[0], p[1])) for p in P]; return P if sum(P[i - 1].x * P[i].y - P[i].x * P[i - 1].y for i in range(len(P))) > 0 else P[::-1]
def inset2(P, b):
    """다각형을 b만큼 안으로 (변마다 같은 폭)"""
    n = len(P); O = []
    for i in range(n):
        e, f = (P[i] - P[i - 1]).normalized(), (P[(i + 1) % n] - P[i]).normalized(); u, v = V((-e.y, e.x)), V((-f.y, f.x)); O.append(P[i] + (u + v) * (b / max(.35, 1 + u.dot(v))))
    return O
def clip(P, a, b, c):
    """a*x + b*y <= c 인 쪽만 남김"""
    O = []; D = lambda p: a * p[0] + b * p[1] - c
    for i in range(len(P)):
        p, q = P[i], P[(i + 1) % len(P)]; x, y = D(p), D(q)
        if x <= 0: O.append((p[0], p[1]))
        if x * y < 0: k = x / (x - y); O.append((p[0] + (q[0] - p[0]) * k, p[1] + (q[1] - p[1]) * k))
    return O
def chunk(m, P, z0, z1, col, b=.006, sh=0, bev=None, side=None, zf=None):
    """모서리를 같은 폭으로 깎은 판: 윗면 + 빛 받는/그늘진 경사면 + 옆면. zf(x, y)를 주면 그만큼 높아짐(볼록한 면 위에 얹을 때)"""
    P = ccw2(P)
    if len(P) < 3: return
    I = inset2(P, b); n = len(P); f = zf or (lambda x, y: 0); A = lambda p, z: V((p.x, p.y, z + f(p.x, p.y))); m.face([A(p, z1) for p in I], col, sh, UP); m.face([A(p, z0) for p in P], col, sh - 1, -UP)
    for i in range(n):
        j = (i + 1) % n; e = P[j] - P[i]; o = V((e.y, -e.x, 0)).normalized(); m.face([A(P[i], z1 - b), A(P[j], z1 - b), A(I[j], z1), A(I[i], z1)], bev or col, lit(o + UP, sh), o + UP); z1 - b > z0 + 1e-6 and m.face([A(P[i], z0), A(P[j], z0), A(P[j], z1 - b), A(P[i], z1 - b)], side or bev or col, lit(o, sh), o)
def dish(m, P, L, sh=0):
    """둘레를 따라 계단지는 판(방패 테두리·접시): L=[(안으로 들어간 폭, 높이, 색)] 바깥에서 안으로. 마지막은 바닥판"""
    P = ccw2(P); n = len(P); R = [[V((p.x, p.y, z)) for p in inset2(P, d)] for d, z, _ in L]; m.face(R[0], L[0][2], -1, -UP)
    for (a, (d0, z0, c)), (b, (d1, z1, _)) in zip(zip(R, L), zip(R[1:], L[1:])):
        for i in range(n): j = (i + 1) % n; e = P[j] - P[i]; o = V((e.y, -e.x, 0)).normalized() * (z1 - z0) + UP * (d1 - d0); m.face([a[i], a[j], b[j], b[i]], c, lit(o), o)
    m.face(R[-1], L[-1][2], sh, UP)
def hull(m, R, col, c0=None, c1=None, sh=0):
    """점 개수가 같은 고리들을 이어 만든 둥근 덩어리. col은 색 이름 또는 (칸 i, 옆면 j) → 색. c0·c1은 양 끝 마개 색"""
    R = [[V(p) for p in r] for r in R]; C = [sum(r, V((0, 0, 0))) / len(r) for r in R]
    for i, (a, b) in enumerate(zip(R, R[1:])):
        for j in range(len(a)):
            k = (j + 1) % len(a); q = [a[j], a[k], b[k], b[j]]; q = [p for n, p in enumerate(q) if (p - q[n - 1]).length > 1e-6]
            if len(q) > 2: g = sum(q, V((0, 0, 0))) / len(q); o = g - (C[i] + C[i + 1]) / 2; N = sum(((q[t] - q[0]).cross(q[t + 1] - q[0]) for t in range(1, len(q) - 1)), V((0, 0, 0))); N = N if N.dot(o) >= 0 else -N; m.face(q, col(i, j) if callable(col) else col, lit(N if N.length > 1e-9 else o, sh, .12), o)
    for r, c, o in ((R[0], c0, C[0] - C[1]), (R[-1], c1, C[-1] - C[-2])):
        if c: m.face(r, c, lit(o, sh), o)
def limb(m, pts, col, k=6, flat=1., sh=0, rot=None, c0=None, c1=None, up=UP):
    """굽은 길을 따라가는 둥근 막대: pts=[(x, y, z, 반지름)]. 뿔·가지·꼬리·손잡이. 반지름 0이면 뾰족한 끝"""
    P = [V(p[:3]) for p in pts]; n = len(P); rot = PI / k if rot is None else rot; R = []
    for i in range(n):
        t = (P[min(i + 1, n - 1)] - P[max(i - 1, 0)]).normalized(); s = V(up).cross(t); s = s.normalized() if s.length > 1e-4 else V((0, 1, 0)); u = t.cross(s); r = pts[i][3]; R.append([P[i] + (s * math.cos(rot + 2 * PI * j / k) + u * math.sin(rot + 2 * PI * j / k) * flat) * r for j in range(k)])
    g = col(0, 0) if callable(col) else col; e = col(n - 2, 0) if callable(col) else col; hull(m, R, col, c0 or (g if pts[0][3] > 1e-6 else None), c1 or (e if pts[-1][3] > 1e-6 else None), sh)
def bez(P, n):
    """점 세 개로 만든 곡선 위의 점 n+1개"""
    a, b, c = [V((*p, 0))[:3] if len(p) == 2 else p for p in P]; a, b, c = V(a), V(b), V(c); return [a * (1 - t) ** 2 + b * 2 * t * (1 - t) + c * t * t for t in [i / n for i in range(n + 1)]]
def prof_(T, t):
    for (a, x), (b, y) in zip(T, T[1:]):
        if t <= b: return x + (y - x) * (t - a) / (b - a)
    return T[-1][1]
def plume(m, P, w, cu, cl, z=0., th=.012, n=7, sh=0):
    """끝이 둥근 깃 한 장: 가운데가 솟고 왼쪽(cu)·오른쪽(cl) 색이 다름"""
    W = ((0, .42), (.25, .80), (.55, 1.), (.80, .95), (.93, .66), (1, 0)); T = [0, .2, .45, .7, .86, .95, 1]; Q = bez(P, 60); loft(m, [(Q[round(t * 60)].x, Q[round(t * 60)].y, None if t == 1 else [(w * prof_(W, t), .002), (w * .06, th), (-w * prof_(W, t), .002)]) for t in T], (cu, cl), (sh + 1, sh), z, True)
def leafy(m, P, w, c1, c2, vein, z=0., th=.016, n=8, W=((0, .14), (.18, .62), (.42, 1.), (.66, .84), (.86, .44), (1, 0))):
    """잎맥이 보이는 잎: 가운데 줄기 + 칸마다 밝고 어두운 면"""
    Q = bez(P, n); loft(m, [(q.x, q.y, None if i == n else [(w * prof_(W, i / n), .002), (0, th), (-w * prof_(W, i / n), .002)]) for i, q in enumerate(Q)], lambda i, j: c1 if (i + j) % 2 else c2, (1, 0), z, True)
    vein and limb(m, [(q.x, q.y, z + th * (.9 if i < n - 1 else .5), max(.0018, w * .09 * (1 - .7 * i / n))) for i, q in enumerate(Q[:-1])], vein, 4)
def fan(m, A, P, cols, th=.006):
    """한 점 A에서 부챗살처럼 펼친 얇은 막 (박쥐 날개·꽃잎): P=[(x, y, z)], 칸마다 색을 돌려 씀"""
    A = V(A); P = [V(p) for p in P]; D = UP * th
    for i, (a, b) in enumerate(zip(P, P[1:])):
        N = (a - A).cross(b - A); N = N if N.z > 0 else -N; c = cols[i % len(cols)]; m.face([A, a, b], c, lit(N), UP); m.face([A - D, a - D, b - D], c, -1, -UP); o = (a + b) / 2 - A; e = b - a; q = V((e.y, -e.x, 0)); m.face([a, b, b - D, a - D], c, -1, q if q.dot(o) > 0 else -q)
    for a, b in ((P[0], P[1]), (P[-1], P[-2])): e = a - A; q = V((e.y, -e.x, 0)); m.face([A, a, a - D, A - D], cols[0], -1, q if q.dot(b - a) < 0 else -q)
def batwing(m, root, wrist, tips, mem, mem2, bone, z=0., r=.008):
    """박쥐·용 날개: 팔뼈 + 손가락뼈 + 뼈 사이가 오목한 막"""
    F = lambda p, h: V((p[0], p[1], z + h)); w = F(wrist, .012); E = [F(tips[0], .008)]
    for a, b in zip(tips, tips[1:]): c = [(p + q) / 2 * .86 + s * .14 for p, q, s in zip(a, b, wrist)]; E += [F(c, -.004), F(b, .008)]
    c = [(p + q) / 2 * .9 + s * .1 for p, q, s in zip(tips[-1], root, wrist)]; E += [F(c, -.004), F(root, .004)]; fan(m, w, E, (mem, mem2)); limb(m, [(*F(root, .006), r * 1.3), (*w, r * 1.1)], bone, 5); [limb(m, [(*w, r), (*(w.lerp(F(t, .010), .55)), r * .8), (*F(t, .008), r * .25)], bone, 4) for t in tips]
def twist(m, x0, x1, r, col, col2, turns=1., k=6, lo=.72, n=10, z=0.):
    """꼬인 손잡이"""
    hull(m, [[(x0 + (x1 - x0) * i / n, q * math.cos(a), z + q * math.sin(a)) for j in range(k) for a, q in [(2 * PI * (j / k + turns * i / n), r * (1 if j % 2 == 0 else lo) * (.86 + .22 * math.sin(PI * i / n)))]] for i in range(n + 1)], lambda i, j: col if j % 2 else col2, col, col)
def wrap(m, x0, x1, r, n, col, gap, k=8, z=0., y=0.):
    """천·가죽을 겹쳐 감은 손잡이: 감을 때마다 턱이 생김. x0 < x1"""
    d = (x1 - x0) / n; P = [(x0, 0)]; [P.extend([(x0 + d * i, r * .86), (x0 + d * (i + .90), r * 1.08)]) for i in range(n)]; tube(m, P + [(x1, r * .86), (x1, 0)], k, lambda i, j: gap if i and i % 2 == 0 and i < 2 * n else col, z, None, y)
def tufts(m, x, r, L, n, c1, c2, grow=1.15, ph=0., wide=1.05, up=.22, yz=(0, 0), low=-.6):
    """X축 둘레에 난 뾰족한 털 다발. L이 음수면 뒤로 누움"""
    for j in range(n):
        a = 2 * PI * (j + ph) / n; d = V((0, math.cos(a), math.sin(a)))
        if d.z < low: continue
        o = V((x, *yz)); s = d.cross(V((1, 0, 0))) * (PI * r / n * wide); b = o + d * r; t = o + V((L, 0, 0)) + d * r * grow; q = b + d * r * up + V((L * .30, 0, 0)); m.face([b + s, q, t], c1, lit(d + s.normalized() * .5, 0, .2), d + s.normalized() * .5); m.face([b - s, q, t], c2, lit(d - s.normalized() * .5, 0, .2), d - s.normalized() * .5); m.face([b + s, b - s, q], c1, 0, d - V((L, 0, 0)).normalized())
def boss(m, x, y, z, r, h, col, k=10, fl=None, fr=1.38, nst=0, scol=None):
    """가운데 쇠혹: 넓은 받침(fl) + 둥근 혹"""
    if fl: m.lathe([(r * fr, 0, fl, 0), (r * fr, h * .16, fl, 0), (r * fr * .90, h * .26, fl, 0), (0, h * .26, fl, 0)], k, (x, y, z), PI / k); [stud(m, *p, z + h * .24, r * .13, r * .12, scol or col) for p in (ngon(nst, r * fr * .86, PI / nst, (x, y)) if nst else ())]
    hull(m, [[(x + q * math.cos(2 * PI * (j + .5) / k), y + q * math.sin(2 * PI * (j + .5) / k), z + h * t) for j in range(k)] for q, t in ((r, .1), (r * .98, .42), (r * .78, .74), (r * .42, .94), (.0004, 1.))], col)
def stud(m, x, y, z, r, h, col, k=6): hull(m, [[(x + q * math.cos(2 * PI * (j + .5) / k), y + q * math.sin(2 * PI * (j + .5) / k), z + h * t) for j in range(k)] for q, t in ((r, -.1), (r, .35), (r * .55, .95))], col, None, col)
def flower(m, x, y, z, r, col, col2, cc, n=5, rot=.3):
    for i in range(n): a = rot + 2 * PI * i / n; F = lambda b, q, h: (x + q * math.cos(b), y + q * math.sin(b), z + h); fan(m, F(a, .001, .004), [F(a - .52, r * .62, .006), F(a - .26, r, .010), F(a, r * .92, .003), F(a + .26, r, .010), F(a + .52, r * .62, .006)], (col, col2), .004)
    stud(m, x, y, z + .006, r * .30, r * .34, cc)
def star5(m, x, y, z, r, h, c1, c2, rot=PI / 2, n=5, inner=.46, e=.006):
    """면이 갈라진 별: 가운데가 h만큼 솟음"""
    P = [V((x + q * math.cos(rot + PI * i / n), y + q * math.sin(rot + PI * i / n), z + e)) for i in range(2 * n) for q in [r if i % 2 == 0 else r * inner]]; c = V((x, y, z + e + h)); m.face([p - UP * e for p in P], c2, -1, -UP)
    for i in range(2 * n): a, b = P[i], P[(i + 1) % (2 * n)]; o = (a + b) / 2 - V((x, y, z + e)); m.face([a, b, c], c1 if i % 2 else c2, 0, UP); m.face([a, b, b - UP * e, a - UP * e], c2, -1, o)
def crystal(m, x, y, ang, L, w, h, cols, z=0., t0=.10, t1=.70):
    """육각 수정 기둥: 밝은 면 - 윗면 - 그늘 면"""
    a = math.radians(ang); S = lambda k: [(w * k, .001), (w * .34 * k, h * k), (-w * .42 * k, h * k), (-w * k, .001)]; loft(m, [(x + L * t * math.cos(a), y + L * t * math.sin(a), S(k) if k else None) for t, k in ((0, .62), (t0, 1), (t1, .92), (1, 0))], cols, (1, 0, -1), z, True)
def thin(m, Q, n, t, col, sh=0):
    """공중의 얇은 판 (화살 깃·천)"""
    Q = [V(q) for q in Q]; n = V(n).normalized() * (t / 2); m.face([q + n for q in Q], col, sh, n); m.face([q - n for q in Q], col, sh, -n); c = sum(Q, Z) / len(Q)
    for i in range(len(Q)): j = (i + 1) % len(Q); m.face([Q[i] + n, Q[j] + n, Q[j] - n, Q[i] - n], col, sh - 1, (Q[i] + Q[j]) / 2 - c)

def cord(m, x, y, col='string', x2=None): a = -x if x2 is None else x2; m.sweep([(a, y, 0), (x, y, 0)], UP, .010, .010, col)
def knot(m, x, y, r=.013, col='string'): ball(m, (x, y, 0), r, col, 6)
def along(P, n):
    """점들을 부드럽게 지나는 곡선"""
    P = [V((*p, 0)) if len(p) == 2 else V(p) for p in P]; O = []
    for i in range(len(P) - 1):
        a, b, c, d = P[max(i - 1, 0)], P[i], P[i + 1], P[min(i + 2, len(P) - 1)]
        for k in range(n): t = k / n; O.append((b * 2 + (c - a) * t + (a * 2 - b * 5 + c * 4 - d) * t * t + (b * 3 - a - c * 3 + d) * t ** 3) / 2)
    return O + [P[-1]]
def rod(m, P, R, col, n=2, k=6, flat=1., sh=0):
    """점들을 지나는 막대. R = 처음부터 끝까지의 굵기"""
    Q = along(P, n); limb(m, [(q.x, q.y, q.z, prof_([(i / (len(R) - 1), r) for i, r in enumerate(R)], i / (len(Q) - 1))) for i, q in enumerate(Q)], col, k, flat, sh)
def ringat(m, x, y, a, r, w, col, k=8):
    """막대를 감싼 고리. a = 막대 방향(도)"""
    t = math.radians(a); d = V((math.cos(t), math.sin(t), 0)); c = V((x, y, 0)); limb(m, [(*(c - d * w / 2), r * .88), (*(c - d * w * .3), r), (*(c + d * w * .3), r), (*(c + d * w / 2), r * .88)], col, k)

# ---------------------------------------------------------------- 화살·멜빵
def arrows(m, x0, A, shaft, fl, w=.030, fan=1.6, L=.115):
    """A=[(y, z, 끝 x)]. 깃은 가운데 대가 솟고 옆이 톱니처럼 갈라진 잎 모양 두 겹(누운 것 + 선 것)"""
    for i, (y, h, X) in enumerate(A):
        a, b = V((x0, y, h)), V((X, y * fan, h * 1.35)); d = (b - a).normalized(); limb(m, [(*a, .0075), (*(b - d * .012), .0075)], shaft, 5); s = d.cross(UP).normalized(); u = s.cross(d); c = fl[i % len(fl)]
        for n, k, sh in ((u, w * .72, 0), (-u, w * .60, -1), (s, w, 0), (-s, w, -1)):
            for t0, t1, r0, r1 in ((0, .42, .55, 1.), (.34, .74, .80, .95), (.66, 1.06, .72, .50)): p = b - d * L * (1 - t0); q = b - d * L * (1 - t1); e = n.cross(d); thin(m, [p, p + n * k * r0, q + n * k * r1, q - d * L * .10], e if e.z >= 0 else -e, .006, c, sh)
def strap(m, x0, x1, y, z, col, rise=.105, buckle='gold', w=.032):
    """뒤로 휘어 오르는 멜빵 + 버클"""
    P = along([(x0, y, z), (x0 + (x1 - x0) * .12, y + rise * .68, z * .6), (x0 + (x1 - x0) * .42, y + rise, z * .4), (x0 + (x1 - x0) * .82, y + rise * .55, z * .5), (x1, y, z)], 2); m.sweep([tuple(p) for p in P], UP, w, .014, col, .004)
    if buckle: p, q = P[6], P[7]; c = (p + q) / 2; d = (q - p).normalized(); s = V((-d.y, d.x, 0)); m.sweep([tuple(c - d * .022), tuple(c + d * .022)], UP, .050, .024, buckle, .004); m.sweep([tuple(c - d * .010 + UP * .003), tuple(c + d * .010 + UP * .003)], UP, .030, .026, col, .003)
FIVE = [(0, .040, .345), (.038, .008, .305), (-.038, .014, .325), (.020, -.032, .295), (-.022, -.030, .31)]
def tubering(m, x, r, w, col, k=10, y=0., z=0.): tube(m, [(x, r - .014), (x, r), (x + w * .22, r + .006), (x + w * .78, r + .006), (x + w, r), (x + w, r - .014)], k, col, z, None, y)
def area2(P): return abs(sum(P[i - 1][0] * P[i][1] - P[i][0] * P[i - 1][1] for i in range(len(P)))) / 2

# ---------------------------------------------------------------- 세워 놓는 물건
from mathutils import Matrix
def turn(m, n0, rx=0, ry=0, rz=0, t=(0, 0, 0), s=(1, 1, 1)):
    """n0번째 면부터 크기(양수만) → 돌리기(도) → 옮기기"""
    M = Matrix.Translation(t) @ Matrix.Rotation(math.radians(rz), 4, 'Z') @ Matrix.Rotation(math.radians(ry), 4, 'Y') @ Matrix.Rotation(math.radians(rx), 4, 'X') @ Matrix.Diagonal((*s, 1)); m.f[n0:] = [[M @ p for p in q] for q in m.f[n0:]]
def front(m, P, y0, y1, col, b=.006, sh=0, bev=None, side=None):
    """앞(-Y)을 보고 선 판: P=[(x, z)], 뒷면 y0에서 앞면 y1까지 (y1이 더 앞)"""
    n = len(m.f); chunk(m, P, -y0, -y1, col, b, sh, bev, side); turn(m, n, rx=90)
def bowknot(m, c, s, col, dark=None, up=False):
    """리본 매듭: 고리 두 개 + 꼬리 두 개 + 가운데 매듭. up이면 앞을 보고 섬"""
    n = len(m.f); D = dark or 'wick'
    for e in (1, -1): chunk(m, [(0, .008), (e * .040, .038), (e * .078, .040), (e * .090, .014), (e * .080, -.014), (e * .040, -.012), (0, -.008)], 0, .026, col, .007); chunk(m, [(e * .040, .014), (e * .066, .024), (e * .076, .012), (e * .066, .000), (e * .042, .002)], .010, .0268, D, .001, -1); chunk(m, [(e * .002, -.004), (e * .022, .000), (e * .066, -.078), (e * .048, -.074), (e * .034, -.090)], -.004, .014, col, .004, -1 if e > 0 else 0)
    chunk(m, [(-.017, -.017), (.017, -.017), (.019, .017), (-.019, .017)], 0, .036, col, .009); turn(m, n, rx=90 if up else 0, t=c, s=(s, s, s))
