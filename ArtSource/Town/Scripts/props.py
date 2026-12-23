# -*- coding: utf-8 -*-
# 골목 소품: 간판(07b) 4종, 차양(06) 4색, 나무 상자(09b), 골목 끝 담(09a)
from core import *

# ================================================================ 간판
def link(mb, u, v, side, hl=.034, hw=.0195, r=.0102, col='iron'):
    q = [(0, -hl), (hw, -hl * .5), (hw, hl * .5), (0, hl), (-hw, hl * .5), (-hw, -hl * .5)]
    q = [(-hw * .55, -hl), (hw * .55, -hl), (hw, -hl * .45), (hw, hl * .45), (hw * .55, hl), (-hw * .55, hl), (-hw, hl * .45), (-hw, -hl * .45)]
    tube(mb, [(u, v + b, a) if side else (u + a, v + b, 0) for a, b in q], r, col, 1, k=4, closed=True, hint=(1, 0, 0) if side else (0, 0, 1))

def both_sides(mb, fn):
    mb.push(Matrix.Identity(4)); fn(1); mb.pop(); mb.push(frame((0, 0, 0), (-1, 0, 0), (0, 1, 0), (0, 0, -1))); fn(-1); mb.pop()

def sign(mb, kind, rnd):
    """u=벽에서 바깥, v=위, n=판 두께. 원점은 벽에 붙는 철판 가운데"""
    # 벽에 붙는 철판 (위아래가 뾰족함)
    mb.push(frame((0, 0, 0), (0, 0, -1), (0, 1, 0), (1, 0, 0)))
    slab(mb, [(-.055, -.235), (0, -.3), (.055, -.235), (.055, .235), (0, .3), (-.055, .235)], 0, .072, 'iron', 0, bev=.016, crown=.002, rnd=rnd)
    for v in (-.17, .2): stud(mb, 0, v, .07, .02, .016)
    mb.pop()
    for s in (1, -1):  # 옆에서 볼 때 보이는 구리 못
        mb.push(frame((0, 0, 0), (s, 0, 0), (0, 1, 0), (0, 0, s)))
        for v in (-.17, .2): stud(mb, .036 * s, v, .053, .017, .014)
        mb.pop()
    # 가로 봉 + 끝 장식
    y = .115; tube(mb, [(.06, y, 0), (.3, y + .006, 0), (.6, y - .002, 0), (.88, y + .004, 0)], [.037, .032, .031, .033], 'iron', 0, k=6, rot=0, hint=(0, 1, 0), var=1, rnd=rnd)
    tube(mb, [(.87, y + .004, 0), (.89, y + .004, 0), (.945, y + .004, 0), (.965, y + .004, 0)], [.036, .044, .044, .034], 'iron', 0, k=6, rot=0, hint=(0, 1, 0), var=1, rnd=rnd)
    tube(mb, [(.955, y + .004, 0), (1.015, y + .004, 0), (1.15, y + .002, 0)], [.03, .066, .002], 'iron_l', 0, k=4, rot=0, hint=(0, 1, 0))
    # 말린 쇠 버팀
    strap(mb, [(.37, .1), (.27, .06), (.175, -.005), (.118, -.085), (.112, -.16), (.15, -.215), (.215, -.232), (.272, -.2), (.29, -.142), (.262, -.095), (.212, -.09), (.19, -.128), (.212, -.155)], .04, .026, 'iron', 0, .8)
    cx = {1: .24, 2: .235, 3: .185, 4: .2}[kind]; cm = .555; c0, c1 = cm - cx, cm + cx; top = -.17
    both_sides(mb, lambda s: [slab(mb, [(s * (x - .034), y - .02), (s * (x - .018), y - .058), (s * (x + .018), y - .058), (s * (x + .034), y - .02)], 0, .02, 'iron', 0, bev=.006, crown=0, rnd=rnd) for x in (c0, c1)])
    def hang(x, t):  # 봉에서 판 윗변(t)까지 사슬 + 판을 무는 쇠고리
        a, b = y - .05, t + .022; k = max(3, round((a - b) / .0535)); p = (a - b) / k
        for i in range(k): link(mb, x, a - p * (i + .5), i % 2 == 0, hl=p * .5 + .0085)
        both_sides(mb, lambda s: slab(mb, [(s * (x - .042), t - .045), (s * (x - .022), t + .034), (s * (x + .022), t + .034), (s * (x + .042), t - .045)], 0, .05 if kind != 1 else .043, 'iron', 0, bev=.01, crown=0, rnd=rnd))
    if kind == 1:  # 통판자 넉 장
        w, hs = .88, [.142, .148, .138, .152]; v = top
        for x in (c0, c1): hang(x, top)
        mb.push(T(cm, 0, 0)); q = rect(-w / 2 + .03, top - .55, w / 2 - .03, top - .03)
        for z in (1, -1): mb.face([(*p, .012 * z) for p in q[::z]], 'groove')
        for i in range(4): a, b = q[i], q[(i + 1) % 4]; mb.face([(*a, .012), (*a, -.012), (*b, -.012), (*b, .012)], 'groove')
        for i, h in enumerate(hs):
            e0, e1 = rnd.uniform(-.013, .013), rnd.uniform(-.013, .013); tl = rnd.uniform(-.004, .004)
            beam(mb, (-w / 2 + e0, v - h / 2 - tl, 0), (w / 2 + e1, v - h / 2 + tl, 0), h / 2 - .0015, .038, 'sign', (0, 0, -1, 0)[i], 3, .017, .004, .003, 2.2, .5, rnd); v -= h
        mb.pop(); return
    if kind == 2: out = [(-.31, .0), (-.31, -.3), (-.225, -.46), (0, -.6), (.225, -.46), (.31, -.3), (.31, .0), (0, .05)]
    elif kind == 3: out = [(.325 * math.cos(2 * math.pi * (i + .5) / 10), -.3 + .325 * math.sin(2 * math.pi * (i + .5) / 10)) for i in range(10)]
    else: out = [(-.33, -.55), (.33, -.55), (.33, -.2)] + [(.33 * math.cos(math.pi * i / 6), -.2 + .235 * math.sin(math.pi * i / 6)) for i in range(1, 6)] + [(-.33, -.2)]
    o = ccw([Vector(q) for q in out]); inn = inset(o, .06); n = len(o); xs0, xs1 = min(q.x for q in inn), max(q.x for q in inn); m = 4
    edge = lambda x: max((a.y + (b.y - a.y) * (x - a.x) / (b.x - a.x)) for a, b in ((o[i], o[(i + 1) % n]) for i in range(n)) if abs(b.x - a.x) > 1e-5 and min(a.x, b.x) - 1e-6 <= x <= max(a.x, b.x) + 1e-6)
    for x in (c0, c1): hang(x, top + edge(x - cm))
    mb.push(T(cm, top, 0))
    def side(s):
        A = [Vector((s * q.x, q.y)) for q in o]; B = [Vector((s * q.x, q.y)) for q in inn]
        for i in range(n): j = (i + 1) % n; slab(mb, [A[i], A[j], B[j], B[i]], 0, .044, 'beam_d', rnd.choice((0, 0, 1)), bev=.01, crown=.002, rnd=rnd)
        pol = ccw(B); mb.face([(q.x, q.y, .008) for q in pol], 'groove')
        for i in range(m):
            a, b = xs0 + (xs1 - xs0) * i / m + .004, xs0 + (xs1 - xs0) * (i + 1) / m - .004; pts = []
            for x in (a, (a + b) / 2, b):
                c = clip_line(pol, Vector((x, 0)), Vector((0, 1)))
                if c: pts.append((x, *sorted((c[0].y, c[1].y))))
            if len(pts) == 3: slab(mb, [(p[0], p[1]) for p in pts] + [(p[0], p[2]) for p in pts[::-1]], 0, .026, 'sign_l' if i % 2 else 'sign', rnd.choice((-1, 0, 0)), bev=.007, crown=.004, rnd=rnd)
    both_sides(mb, side); mb.pop()

# ================================================================ 차양
AWN = {1: ('fb_blue', 'fb_terra'), 2: ('fb_red', 'fb_cream'), 3: ('fb_green', 'fb_cream'), 4: ('fb_brown', 'fb_ochre')}
def awning(mb, kind, rnd, W=2.58, n=7):
    """벽에 붙는 천막. 원점은 뒤쪽 들보 뒷면 가운데"""
    A, B = AWN[kind]; prof = [(.115, -.012), (.33, -.205), (.62, -.365), (.955, -.465)]; th = .014
    beam(mb, (-W / 2 - .07, 0, .064), (W / 2 + .07, rnd.uniform(-.012, .012), .064), .082, .064, 'beam', 0, 4, .022, .013, .005, .9, 1, rnd)
    # 천: 줄마다 가운데가 살짝 처짐
    us = []; sag = []
    for i in range(n * 2 + 1): us.append(-W / 2 + W * i / (n * 2)); sag.append([(-.0165 if i % 2 else rnd.uniform(-.003, .005)) * k * (not OPT['flat']) for k in (.2, 1, 1, .45)])
    G = [[(u * (1 + (z - .1) * .03), v + sag[i][j], z) for j, (z, v) in enumerate(prof)] for i, u in enumerate(us)]; lo = lambda p: (p[0], p[1] - th, p[2] - th * .35)
    tone = [[rnd.choice((-1, 0)), rnd.choice((0, 0, 1)), rnd.choice((0, 1))] for _ in range(n)]
    if OPT['flat']: tone = [[0, 0, 0]] * n
    for i in range(n * 2):
        c = A if (i // 2) % 2 == 0 else B
        for j in range(3):
            a, b, d, e = G[i][j + 1], G[i + 1][j + 1], G[i + 1][j], G[i][j]; s = tone[i // 2][j]
            if i % 2: mb.face([a, b, d], c, s); mb.face([a, d, e], c, s)
            else: mb.face([a, b, e], c, s); mb.face([b, d, e], c, s)
            mb.face([lo(e), lo(d), lo(b), lo(a)], c, -1)
    for i, c in ((0, A), (n * 2, A if (n - 1) % 2 == 0 else B)):
        for j in range(3): q = [G[i][j], G[i][j + 1], lo(G[i][j + 1]), lo(G[i][j])]; mb.face(q if i else q[::-1], c, -1)
    # 앞자락: 여덟모로 깎인 물결
    for i in range(n):
        c = A if i % 2 == 0 else B; L, M, R = G[i * 2][3], G[i * 2 + 1][3], G[i * 2 + 2][3]; w = R[0] - L[0]; d = .185 + rnd.uniform(-.008, .008); z = L[2]
        out = [(L[0], L[1]), (L[0] + .003, L[1] - d * .56), (L[0] + w * .25, L[1] - d), (R[0] - w * .25, R[1] - d), (R[0] - .003, R[1] - d * .56), (R[0], R[1]), (M[0], M[1])]
        tops = {(L[0], L[1]), (R[0], R[1]), (M[0], M[1])}; f = lambda p, o: (p[0], p[1], z + (0 if p in tops else (L[1] - p[1]) * .11) - o); k = len(out); mb.face([f(p, 0) for p in out], c, rnd.choice((-1, 0))); mb.face([f(p, th) for p in out[::-1]], c, -1)
        for a in range(k):
            b = (a + 1) % k
            if a < 5: mb.face([f(out[a], th), f(out[b], th), f(out[b], 0), f(out[a], 0)], c, -2)
    # 앞 봉, 버팀대, 벽 받침
    fv = prof[3][1] - .05; tube(mb, [(-W / 2 + .03, fv, .9), (0, fv - .008, .9), (W / 2 - .03, fv, .9)], .027, 'beam', 0, k=6, hint=(0, 1, 0), rot=0, var=1, rnd=rnd)
    for s in (-1, 1):
        x = s * (W / 2 - .085); beam(mb, (x, -.99, .035), (x + rnd.uniform(-.01, .01), fv + .005, .895), .036, .036, 'beam_d', 0, 2, .012, .006, .005, .5, 1, rnd)
        slab(mb, rough_outline(rect(x - .062, -1.12, x + .062, -.86), rnd, .006, .018), 0, .055, 'beam', -1, bev=.014, crown=.004, rnd=rnd)

# ================================================================ 나무 상자
def crate(mb, rnd, s=.7):
    """두꺼운 테두리 + X자 버팀목 + 번갈아 색이 다른 판. 원점은 바닥 가운데"""
    h = s / 2; b = s * .032; fw = s * .14; dep = s * .075; mid = {}
    for e in range(3):
        for i in (-1, 1):
            for j in (-1, 1): mid[e, i, j] = (0, 0) if OPT['flat'] else (rnd.uniform(-.25, .25) * h, rnd.uniform(-.002, .009) * s)
    mb.push(T(0, 0, h)); O = (0, 0, 0)
    def corner(a, g): p = [g[i] * (h - b) for i in range(3)]; p[a] = g[a] * h; return p
    def emid(a, e, g):
        o = 3 - a - e; t, d = mid[(e, g[min(a, o)], g[max(a, o)])]; p = [0, 0, 0]; p[e] = t; p[a] = g[a] * (h + d); p[o] = g[o] * (h - b + d); return p
    for a in range(3):
        for sa in (-1, 1):
            e1, e2 = [i for i in range(3) if i != a]; G = lambda x, y: [sa if i == a else x if i == e1 else y for i in range(3)]
            outer = [corner(a, G(-1, -1)), emid(a, e1, G(0, -1)), corner(a, G(1, -1)), emid(a, e2, G(1, 0)), corner(a, G(1, 1)), emid(a, e1, G(0, 1)), corner(a, G(-1, 1)), emid(a, e2, G(-1, 0))]
            k = h - fw; J = lambda: rnd.uniform(-.02, .012) * s * (not OPT['flat'])
            def P(x, y, z): p = [0, 0, 0]; p[a] = sa * z; p[e1] = x; p[e2] = y; return p
            ins = [(-k, -k), (J() * 3, -k + J()), (k, -k), (k + J(), J() * 3), (k, k), (J() * 3, k + J()), (-k, k), (-k + J(), J() * 3)]
            for i in range(8):
                j = (i + 1) % 8; mb.face([outer[i], outer[j], P(*ins[j], h), P(*ins[i], h)], 'crate', rnd.choice((0, 0, 1)), out=O)
                q = [P(*ins[i], h), P(*ins[j], h), P(*ins[j], h - dep), P(*ins[i], h - dep)]; c = [sum(p[t] for p in q) / 4 for t in range(3)]; mb.face(q, 'crate', -2, out=[c[t] * 1.6 if t != a else c[t] for t in range(3)])
            m = 5; w = 2 * k / m
            for i in range(m):
                x = -k + w * i; lv = h - dep + (.008 if i % 2 else 0); xa, xb = x - (.03 if i == 0 else 0), x + w + (.03 if i == m - 1 else 0); mb.face([P(xa, -k - .03, lv), P(xb, -k - .03, lv), P(xb, k + .03, lv), P(xa, k + .03, lv)], 'crate_o' if i % 2 else 'crate', -1, out=O)
                if i % 2:
                    for xx, d in ((x, -1), (x + w, 1)): mb.face([P(xx, -k - .03, lv), P(xx, k + .03, lv), P(xx, k + .03, lv - .01), P(xx, -k - .03, lv - .01)], 'crate_o', -2, out=P(xx - d, 0, lv))
            M = frame((0, 0, 0), P(1, 0, 0), P(0, 1, 0) if Vector(P(1, 0, 0)).cross(Vector(P(0, 1, 0))).dot(Vector(P(0, 0, 1))) > 0 else P(0, -1, 0), P(0, 0, 1)); mb.push(M); g = k + .02
            for t, d in enumerate((1, -1)):
                hw, z0, z1, bv = fw * .47, h - dep, h - dep * .30 + t * .003, .012; ax = Vector((1, d)).normalized(); sd = Vector((-ax.y, ax.x)); p0, p1 = Vector((-g, -g * d)), Vector((g, g * d))
                sec = [(hw, z0), (hw, z1 - bv), (hw - bv, z1), (-hw + bv, z1), (-hw, z1 - bv), (-hw, z0)]; QA = [(p0.x + sd.x * y - ax.x * abs(y) * 0, p0.y + sd.y * y, z) for y, z in sec]; QB = [(p1.x + sd.x * y, p1.y + sd.y * y, z) for y, z in sec]
                for i, sh in enumerate((-1, 1, rnd.choice((0, 1)), 0, -1)): mb.face([QA[i], QB[i], QB[i + 1], QA[i + 1]], 'crate_o', sh, out=((p0.x + p1.x) / 2, (p0.y + p1.y) / 2, z0 - .05))
            mb.pop()
    for e in range(3):  # 모서리 깎기
        o1, o2 = [i for i in range(3) if i != e]
        for i in (-1, 1):
            for j in (-1, 1):
                g = [0, 0, 0]; g[o1] = i; g[o2] = j; g0, g1 = list(g), list(g); g0[e], g1[e] = -1, 1
                for ga in (g0, g1): mb.face([corner(o1, ga), emid(o1, e, g), emid(o2, e, g), corner(o2, ga)], 'crate', 1, out=O)
    for x in (-1, 1):
        for y in (-1, 1):
            for z in (-1, 1): mb.face([corner(a, (x, y, z)) for a in range(3)], 'crate', 2, out=O)
    mb.pop()

# ================================================================ 골목 끝 담
def alley_wall(mb, rnd, W=3.1, H=2.5, D=.36):
    """통돌을 쌓은 담. 앞뒤가 모두 있고, 흙벽이 드러난 곳과 아래쪽 이끼가 있음. 원점은 바닥 가운데"""
    cols = ['st_och'] * 4 + ['st_red'] * 4 + ['st_tau'] * 3 + ['st_plum'] * 2 + ['st_org']
    for side in (0, 180): mb.push(RZ(side) @ T(0, -D / 2 + .085, 0) @ WALL); facets(mb, -W / 2 + .035, 0, W / 2 - .035, H - .13, 0, 'plaster', -1, .5, .03, 1, rnd); mb.pop()
    x, y, z = W / 2 - .035, D / 2 - .085, H - .13  # 흙벽의 옆면과 윗면
    for s in (-1, 1): mb.face([(s * x, -y, 0), (s * x, y, 0), (s * x, y, z), (s * x, -y, z)], 'plaster', -3, out=(0, 0, z / 2))
    mb.face([(-x, -y, z), (x, -y, z), (x, y, z), (-x, y, z)], 'plaster', -3, out=(0, 0, 0))
    rows = [.42, .29, .25, .27, .31, .28, .31, .24]; k = (H - .03) / sum(rows); v = 0; last = None; base = []; under = []
    for r, h in enumerate(rows):
        h *= k; top = r == len(rows) - 1; ws = []
        while sum(ws) < W - .15: ws.append(rnd.uniform(.58, .86) if r == 0 else rnd.uniform(.3, .68))
        f = W / sum(ws); u = -W / 2; here = []
        for i, w in enumerate(ws):
            w *= f; m = (u + w / 2, v + h / 2); hole = ((m[0] - .15) / .72) ** 2 + ((m[1] - 1.42) / .43) ** 2 < 1
            if not hole:
                no = {last} | {q for a, b, q in under if min(b, u + w) - max(a, u) > .09}; c = rnd.choice([x for x in cols if x not in no] or [x for x in cols if x != last]) if r else ('st_tau', 'st_och', 'st_plum', 'st_och', 'st_tau', 'st_plum')[i % 6]; last = c; here.append((u, u + w, c))
                vh = h + (rnd.uniform(-.05, .035) if top else 0); g = .008
                pts = rough_outline(rect(u + g, v + g, u + w - g, v + vh - g), rnd, .012, .045); sh = rnd.choice((-1, 0, 0, 1)); half = D / 2 + rnd.uniform(-.028, .02) + (.03 if r == 0 else 0)
                for side in (1, -1):
                    mb.push(RZ(0 if side == 1 else 180) @ WALL); slab(mb, [(side * p.x, p.y) for p in pts], 0, half, c, sh, bev=.045, crown=.035, var=1, rnd=rnd); mb.pop()
                if r < 2: base.append((u, w, v, vh, half))
            u += w
        v += h; under = here
    for side in (1, -1):  # 이끼: 밑돌과 그 윗줄을 덮는 납작하고 들쭉날쭉한 조각
        for u, w, v0, h, half in base:
            if rnd.random() > (.95 if v0 == 0 else .5): continue
            r = rnd.uniform(.15, .22) if v0 == 0 else rnd.uniform(.11, .16); cx = u + w * rnd.uniform(.28, .72); cy = v0 + (h * rnd.choice((.12, .3, .95)) if v0 == 0 else h * rnd.uniform(.05, .3)); a0 = rnd.uniform(0, 1); m = 8; dent = rnd.randrange(m)
            pts = []
            for i in range(m):
                q = r * (.6 if i == dent else rnd.uniform(.84, 1.12)); a = a0 + 2 * math.pi * i / m; pts.append((side * cx + q * math.cos(a), max(.0, cy + q * .68 * math.sin(a))))
            c = rnd.choice(('moss', 'moss', 'moss_d')); mb.push(RZ(0 if side == 1 else 180) @ WALL); ce = (side * cx, max(.02, cy)); z = half + .034; p = ccw([Vector(q) for q in pts]); zs = [half + rnd.uniform(.012, .026) for _ in p]
            for i in range(m):
                j = (i + 1) % m; mb.face([(p[i].x, p[i].y, zs[i]), (p[j].x, p[j].y, zs[j]), (*ce, z)], c, rnd.choice((-1, 0, 0, 1)) + (p[i].y + p[j].y > 2 * ce[1])); mb.face([(p[i].x, p[i].y, half - .035), (p[j].x, p[j].y, half - .035), (p[j].x, p[j].y, zs[j]), (p[i].x, p[i].y, zs[i])], c, -1)
            mb.pop()

# ---------------------------------------------------------------- 목록
ASSETS = [(SIGNS[k], (lambda m, r, k=k: sign(m, k, r)), 70 + k) for k in (1, 2, 3, 4)] + [(AWNINGS[k], (lambda m, r, k=k: awning(m, k, r)), 60 + k) for k in (1, 2, 3, 4)] + [(CRATE, crate, 9), (END_WALL, alley_wall, 97)]
def build(names=None):
    """에셋 메시를 만들어 {이름: (메시, 삼각형 수)}로 돌려줌"""
    out = {}
    for name, fn, seed in ASSETS:
        if names and name not in names: continue
        mb = MB(); wall = name not in (CRATE, END_WALL)
        if name.startswith('Sign'): mb.push(frame((0, 0, 0), (0, -1, 0), (0, 0, 1), (-1, 0, 0)))  # 벽(+Y 쪽)에서 길(-Y)로 뻗음
        elif wall: mb.push(WALL)
        fn(mb, random.Random(seed))
        if wall: mb.pop()
        out[name] = (mb.mesh(name), mb.tris())
    return out
