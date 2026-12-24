# -*- coding: utf-8 -*-
# 건물 벽·문·창문·바닥의 '겉면 텍스처'를 만드는 곳. 3D 에셋이 아니라 이미지가 결과물
# 얕은 돋을새김으로 빚고 → 정면에서 찍어 → 색(PNG)과 굴곡(_Normal.png)으로 저장. 좌표는 (u=오른쪽, v=위, n=튀어나오는 쪽), 단위 미터
import sys, os; sys.dont_write_bytecode = True
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
from core import *
import numpy as np
from mathutils.geometry import delaunay_2d_cdt

COL = dict(PALETTE); COL.update({
    'timber': '#7D5739', 'timber_d': '#6A4A31', 'frame': '#936439', 'mortar': '#A8937A', 'dark': '#2A201C', 'iron': '#463C38', 'iron_l': '#5E514A',
    's_tau': '#97846D', 's_dark': '#836F5B', 's_och': '#AE9672', 's_grey': '#A3927B', 's_plum': '#846C59', 's_lt': '#AE9D84',
    'br1': '#A2795B', 'br2': '#AD8767', 'br3': '#956C50', 'br4': '#8D6F59',
    'dw1': '#A66E41', 'dw2': '#92623D', 'dw3': '#B08352', 'dw4': '#9A6743', 'dw5': '#85593B', 'dw6': '#A5784A',
    'glass': '#3F566C', 'glass_l': '#5B7890',
    'fl_tau': '#8F7A65', 'fl_tan': '#A58865', 'fl_dark': '#7C6957', 'fl_ter': '#A06A50', 'fl_mor': '#54453A',
    'mb1': '#DCCBAE', 'mb2': '#E4D6BD', 'mb3': '#D3C2A6', 'vein': '#A98F6D', 'vein_l': '#F5EBD8', 'mb_mor': '#7A6A57',
})
# 벽 색 6가지: 모두 갈색·베이지 계열, 밝기 차이도 작게
WALLS = {'Cream': '#E2D2B3', 'Wheat': '#CDAE7C', 'Brown': '#B48F69', 'Taupe': '#C5B499', 'Sand': '#D8C19C', 'Latte': '#C3A27F'}

def shade(sh): return float(np.interp(MID + sh, range(8), SHADE))
def col_lin(h, f=1., tilt=0.):
    r, g, b = hex_rgb(h); q = [min(1, r * f * (1 + tilt)), min(1, g * f), min(1, b * f * (1 - tilt))]; return [x / 12.92 if x <= .04045 else ((x + .055) / 1.055) ** 2.4 for x in q]

class TB(MB):
    """색은 꼭짓점 속성으로 넣음. 'P'는 벽 색을 나중에 입힐 회벽 (밝기만 저장)"""
    jit = 0.
    def build(s, name):
        me = bpy.data.meshes.new(name); vs = []; fs = []; k = 0; cols = []; tone = []; r = random.Random(5)
        for f, (c, sh) in zip(s.f, s.c):
            n = len(f); vs += f; fs.append(tuple(range(k, k + n))); k += n; q = shade(sh) * (1 + r.uniform(-s.jit, s.jit))
            if c == 'P': cols += [0, 0, 0, 1] * n; tone += [q ** 2.2] * n
            else: cols += [*col_lin(COL[c], q, sh * .012), 1] * n; tone += [0.] * n
        me.from_pydata(vs, [], fs); me.color_attributes.new('Col', 'FLOAT_COLOR', 'CORNER').data.foreach_set('color', cols); me.attributes.new('tone', 'FLOAT', 'CORNER').data.foreach_set('value', tone); me.shade_flat(); return me

# ================================================================ 재료
def half(poly, o, d, s):
    """볼록 다각형을 직선으로 잘라 한쪽만 남김"""
    out = []; nn = Vector((-d.y, d.x)) * s; k = len(poly)
    for i in range(k):
        a, b = poly[i], poly[(i + 1) % k]; x, y = (a - o).dot(nn), (b - o).dot(nn)
        if x >= 0: out.append(a)
        if x * y < 0: out.append(a + (b - a) * (x / (x - y)))
    return out
def flat(mb, u0, v0, u1, v1, n, col, sh=0): mb.face([(u0, v0, n), (u1, v0, n), (u1, v1, n), (u0, v1, n)], col, sh)
def inside(p, poly):
    c = False; j = len(poly) - 1
    for i in range(len(poly)):
        a, b = poly[i], poly[j]
        if (a[1] > p[1]) != (b[1] > p[1]) and p[0] < (b[0] - a[0]) * (p[1] - a[1]) / (b[1] - a[1]) + a[0]: c = not c
        j = i
    return c
BH = .13
def patch(v, sv, rows, rnd):
    """회벽이 벽돌 줄을 따라 계단꼴로 떨어진 자리. rows=(왼쪽, 오른쪽) 줄마다의 폭, v에서 sv(+위/-아래) 쪽으로 쌓음"""
    R, L = [], []; j = lambda x: x if x in (.04, .05, 2.95, 2.96) else x + rnd.uniform(-.016, .016)
    for i, (a, b) in enumerate(rows): lo, hi = v + sv * (BH * i + (rnd.uniform(0, .02) if i else 0)), v + sv * (BH * (i + 1) - rnd.uniform(0, .02)); R += [(j(b), lo), (j(b), hi)]; L += [(j(a), lo), (j(a), hi)]
    return R + L[::-1]
def behind(mb, holes, rnd):
    for h in holes: us, vs = [q[0] for q in h], [q[1] for q in h]; k = round((max(vs) - min(vs)) / BH); v0 = min(vs) if abs(min(vs) - h[0][1]) < 1e-6 else h[0][1] - k * BH; bricks(mb, min(us) - .12, v0, min(3, max(us) + .1), v0 + k * BH, rnd, bh=BH)

def plaster(mb, u0, v0, u1, v1, rnd, holes=(), cell=.64, amp=0., var=0.):
    """평평한 회벽. holes 자리는 회벽이 떨어져 안쪽이 보임"""
    nx, ny = max(1, round((u1 - u0) / cell)), max(1, round((v1 - v0) / cell)); du, dv = (u1 - u0) / nx, (v1 - v0) / ny; P = []; Z = []; E = []
    for j in range(ny + 1):
        for i in range(nx + 1):
            u = u0 + du * (i + (.5 if j % 2 and 0 < i < nx else 0) * (i < nx - 1) + (rnd.uniform(-.3, .3) if 0 < i < nx else 0)); v = v0 + dv * (j + (rnd.uniform(-.33, .33) if 0 < j < ny else 0)); u = min(u, u1)
            if any(inside((u, v), h) or min((Vector((u, v)) - Vector(q)).length for q in h) < .09 for h in holes): continue
            P.append(Vector((u, v))); Z.append(rnd.uniform(0, amp) if 0 < i < nx and 0 < j < ny else rnd.uniform(0, amp * .4))
    for h in holes:
        b = len(P); P += [Vector(q) for q in h]; Z += [0. for _ in h]; E += [(b + k, b + (k + 1) % len(h)) for k in range(len(h))]
    vs, _, fs, ov, *_ = delaunay_2d_cdt(P, E, [], 0, 1e-5); z = [Z[o[0]] if o else 0. for o in ov]
    for f in fs:
        c = sum((vs[i] for i in f), Vector((0, 0))) / len(f)
        if any(inside(c, h) for h in holes): continue
        q = [(vs[i].x, vs[i].y, z[i]) for i in f]; ar = sum(q[k][0] * q[(k + 1) % len(q)][1] - q[(k + 1) % len(q)][0] * q[k][1] for k in range(len(q))); mb.face(q if ar > 0 else q[::-1], 'P', rnd.uniform(-var, var))
    for h in holes:  # 떨어져 나간 가장자리: 회벽 두께가 밝게 보임
        c = ccw([Vector(q) for q in h]); n = len(c); inn = inset(c, .014)
        for k in range(n): a, b, d, e = c[k], c[(k + 1) % n], inn[(k + 1) % n], inn[k]; mb.face([(a.x, a.y, 0), (b.x, b.y, 0), (d.x, d.y, -.05), (e.x, e.y, -.05)], 'P', 1.6)

def bricks(mb, u0, v0, u1, v1, rnd, bw=.31, bh=.105, g=.016, n0=-.05, n1=-.006, cols=('br1', 'br1', 'br2', 'br3', 'br4'), bev=.018, crown=.006, skip=None, jit=.003, off=0.):
    r = 0; v = v0; last = None
    while v < v1 - .02:
        u = u0 - (bw / 2 if r % 2 else 0) + off
        while u < u1 - .01:
            a, b, t = max(u, u0) if off == 0 and skip is None else u, u + bw, min(v + bh, v1)
            if b - a > .05 and not (skip and skip((a + b) / 2, (v + t) / 2)): c = rnd.choice([x for x in cols if x != last] or cols); last = c; slab(mb, rough_outline(rect(a + g / 2, v + g / 2, b - g / 2, t - g / 2), rnd, jit, .016), n0, n1 + rnd.uniform(-.003, .003), c, rnd.choice((-1, 0, 0, 1)), bev=bev, crown=crown, rnd=rnd)
            u += bw
        v += bh; r += 1

def row(mb, u0, u1, v0, v1, rnd, wr, cols, n1=.075, bev=.036, crown=.018, jit=.007, cut=.045, g=.014, n0=-.05, last=None):
    """돌 한 줄"""
    ws = []; L = u1 - u0
    while sum(ws) < L - wr[0] * .5: ws.append(rnd.uniform(*wr))
    f = L / sum(ws); u = u0
    for w in ws: w *= f; c = rnd.choice([x for x in cols if x != last]); last = c; slab(mb, rough_outline(rect(u + g / 2, v0 + g / 2, u + w - g / 2, v1 - g / 2), rnd, jit, cut), n0, n1 + rnd.uniform(-.008, .008), c, rnd.choice((-1, 0, 0, 1)), bev=bev, crown=crown, rnd=rnd); u += w
    return last

STONE = ('s_tau', 's_tau', 's_dark', 's_och', 's_grey', 's_lt'); BEAM = dict(bev=.027, wob=.007, nw=.005, skew=.7)
GR = random.Random(7)
def grain(mb, a, b, hv, z, col, k, sh=-1.):
    """나무를 따라 그은 가는 결 몇 줄 (튀어나오지 않는 그림)"""
    a, b = Vector(a[:2]), Vector(b[:2]); d = b - a; L = d.length; d /= L; s = Vector((-d.y, d.x))
    for i in range(k):
        c = (i + .5) / k * 1.3 - .65 + GR.uniform(-.16, .16); t0 = GR.uniform(.03, .58); t1 = min(.97, t0 + GR.uniform(.2, .42)); w = GR.uniform(.0014, .0024); pr = None
        for j in range(6):
            x = a + d * (t0 + (t1 - t0) * j / 5) * L + s * hv * (c + GR.uniform(-.035, .035)); ww = w * (.2 if j in (0, 5) else 1); cur = (x - s * ww, x + s * ww)
            if pr: mb.face([(*pr[0], z), (*cur[0], z), (*cur[1], z), (*pr[1], z)], col, sh)
            pr = cur
def wood(mb, a, b, hv, hn, rnd, col='timber', sh=0, segs=4, **k):
    beam(mb, a, b, hv, hn, col, sh, segs, **{**BEAM, **k}, rnd=rnd); grain(mb, a, b, hv * .8, a[2] + hn + .0006, col, 3 if hv > .1 else 2 if hv > .07 else 1, sh - .9)

def bones(mb, rnd, ground):
    """모든 집이 함께 쓰는 나무 골조: 양 끝 기둥(칸 경계에 반씩), 층 사이 들보와 장선 머리"""
    if ground:
        wood(mb, (0, .36, .03), (0, 2.76, .035), .125, .065, rnd); slab(mb, rough_outline(rect(-.175, 0, .175, .4), rnd, .006, .03), -.05, .125, 's_dark', 0, bev=.042, crown=.02, rnd=rnd)
    else: wood(mb, (0, 0, .03), (0, 2.76, .035), .115, .060, rnd)
    wood(mb, (0, 2.875, .045), (3, 2.875, .060), .122, .085, rnd, segs=8)
    for u in (.42, 1.02, 1.98, 2.58): slab(mb, rough_outline(rect(u - .095, 2.545, u + .095, 2.765), rnd, .004, .018), -.03, .150, 'timber_d', rnd.choice((0, 1)), bev=.028, crown=.008, rnd=rnd)

def ground(mb, kind, rnd):
    """1층 벽 3×3 m. a·b=회벽(칠한 색), c=막돌, d=벽돌. 문이 왼쪽(u=0.9)·창이 오른쪽(u=2.1)인 집 기준이라, 문이 오른쪽이면 좌우로 뒤집어 씀"""
    flat(mb, -.3, -.1, 3.3, 3.1, -.052, 'mortar', -1); bones(mb, rnd, True)
    if kind in 'ab':
        if kind == 'a': holes = [patch(.3, 1, ((2.18, 2.95), (2.26, 2.95), (2.48, 2.95), (2.55, 2.95), (2.72, 2.95)), rnd), patch(2.78, -1, ((2.26, 2.95), (2.36, 2.95), (2.58, 2.95), (2.7, 2.95)), rnd)]; top = .33
        else: holes = [patch(.3, 1, ((1.75, 2.46), (1.83, 2.38), (1.98, 2.24)), rnd), patch(2.78, -1, ((1.76, 2.56), (1.82, 2.48), (2.04, 2.36), (2.1, 2.26)), rnd)]; top = .33
        plaster(mb, .05, .25, 2.95, 2.8, rnd, holes)
        behind(mb, holes, rnd)
        row(mb, .17, 2.83, 0, top, rnd, (.34, .6), STONE)
        if kind == 'b':  # 기둥 옆으로 번갈아 물린 귓돌
            for s, x in ((-1, 2.885),):
                v = top
                for i, h in enumerate((.25, .24, .26, .23, .25)): w = (.25, .16)[i % 2]; slab(mb, rough_outline(rect(min(x, x + s * w), v + .005, max(x, x + s * w), v + h - .005), rnd, .006, .024), -.02, .066, rnd.choice(STONE), rnd.choice((-1, 0, 1)), bev=.034, crown=.014, rnd=rnd); v += h
    elif kind == 'c':
        v = 0; last = None
        for i, h in enumerate((.4, .33, .3, .34, .29, .33, .31, .33)): h *= 2.76 / 2.63; last = row(mb, .1, 2.9, v, v + h, rnd, (.5, .8) if i == 0 else (.42, .72), STONE, n1=.066 if i else .082, last=last); v += h
    else:
        bricks(mb, .1, .3, 2.9, 2.8, rnd, bw=.40, bh=.178, n0=-.05, n1=.020, bev=.024, crown=.01, jit=.004); row(mb, .17, 2.83, 0, .33, rnd, (.34, .6), STONE)

def upper(mb, kind, rnd):
    """위층 벽 3×3 m (위로 되풀이됨)"""
    flat(mb, -.3, -.3, 3.3, 3.3, -.052, 'mortar', -1); bones(mb, rnd, False); holes = {1: [], 2: [patch(2.78, -1, ((2.24, 2.96), (2.34, 2.96), (2.58, 2.96), (2.7, 2.96)), rnd)], 3: [patch(-.02, 1, ((.04, .6), (.04, .52), (.04, .34), (.04, .26)), rnd)]}[kind]
    plaster(mb, .04, -.02, 2.96, 2.8, rnd, holes, cell=.6)
    behind(mb, holes, rnd); wood(mb, (1.5, 0, .024), (1.5, 2.76, .024), .095, .056, rnd); wood(mb, (.08, .9, .026), (2.92, .9, .026), .072, .052, rnd, segs=8, sh=-.3)
    if kind == 1:
        for a, b in (((.1, .02), (1.42, .86)), ((2.9, .02), (1.58, .86))): wood(mb, (*a, .008), (*b, .008), .066, .042, rnd, segs=3, sh=-.4)
    elif kind == 2:
        for x in (.1, 1.58):
            wood(mb, (x, .03, .006), (x + 1.32, .85, .012), .062, .042, rnd, segs=3, sh=-.4); wood(mb, (x, .85, .0), (x + 1.32, .03, .0), .062, .040, rnd, segs=3, sh=-.4)
    else:
        for x in (.78, 2.22): wood(mb, (x, 0, .008), (x, .86, .008), .062, .042, rnd, segs=2, sh=-.4)
        for a, b in (((.08, 2.18), (.62, 2.78)), ((2.92, 2.18), (2.38, 2.78))): wood(mb, (*a, .01), (*b, .01), .066, .044, rnd, segs=2, sh=-.4)

# ================================================================ 문 (문짝 + 돌 문틀 + 문턱)
def ring(mb, u, v, n, rnd, r=.080):
    slab(mb, [(u + .042 * math.cos(math.pi * i / 3 + .5), v + .042 * math.sin(math.pi * i / 3 + .5)) for i in range(6)], n, n + .034, 'iron', 0, bev=.012, crown=.004, rnd=rnd); c = v - r * .85
    tube(mb, [(u + r * math.cos(2 * math.pi * i / 10), c + r * math.sin(2 * math.pi * i / 10), n + .028) for i in range(10)], .0175, 'iron', 1, k=5, closed=True)
def hinge(mb, u, v, L, s, n, rnd, w=.042):
    p = [(0, -w), (L * .74, -w * .8), (L * .74, -w * 1.75), (L, 0), (L * .74, w * 1.75), (L * .74, w * .8), (0, w)]; q = [(u + s * a, v + b) for a, b in p]; body = [q[0], q[1], q[5], q[6]]; tip = [q[2], q[3], q[4]]
    slab(mb, body, n, n + .026, 'iron', 0, bev=.011, crown=.002, rnd=rnd); slab(mb, tip, n, n + .026, 'iron', 0, bev=.011, crown=.003, rnd=rnd); slab(mb, rect(*sorted((u - s * .03, u + s * .025)), 0, 0)[:0] or [(min(u - s * .032, u + s * .03), v - w * 1.5), (max(u - s * .032, u + s * .03), v - w * 1.5), (max(u - s * .032, u + s * .03), v + w * 1.5), (min(u - s * .032, u + s * .03), v + w * 1.5)], n, n + .040, 'iron', 0, bev=.014, crown=.002, rnd=rnd)
    for k in (.2, .47): stud(mb, u + s * L * k, v, n + .026, .019, .013, 'iron_l')

def planks(mb, u0, u1, v0, v1, m, col, rnd, n=0., t=.02):
    x = [u0 + (u1 - u0) * i / m + (rnd.uniform(-.012, .012) if 0 < i < m else 0) for i in range(m + 1)]
    for i in range(m): c, h, sh = (x[i] + x[i + 1]) / 2, (x[i + 1] - x[i]) / 2 - .003, (0, -1, 0, 0, -1)[(i + m) % 5]; beam(mb, (c, v0 + rnd.uniform(0, .008), n), (c, v1, n), h, t, col, sh, 4, .019, .004, .003, 1.6, 1, rnd); grain(mb, (c, v0), (c, v1), h * .8, n + t + .0006, col, 2, sh - .9)

def jamb(mb, s, hs, w, cols, rnd, v=0., last=None, n1=.110):
    for i, h in enumerate(hs):
        ww = w[i % len(w)]; c = cols[i % len(cols)]; a, b = sorted((s * .492, s * (.5 + ww))); slab(mb, rough_outline(rect(a, v + .004, b, v + h - .004), rnd, .006, .034), -.03, n1 + rnd.uniform(-.008, .008), c, rnd.choice((-1, 0, 0, 1)), bev=.038, crown=.016, rnd=rnd); v += h

def door(mb, kind, rnd):
    """문 6종. 크기·나무·쇠장식·돌 문틀은 같은 계열이고 짜임만 다름. 1.6×2.4 m"""
    H = 2.06; w = 'dw%d' % kind; arch = kind in (2, 3); flat(mb, -.5, 0, .5, 2.03 if arch else H + .02, -.022, 'dark')
    if kind == 5:  # 양문
        planks(mb, -.49, -.006, .03, H, 2, w, rnd); planks(mb, .006, .49, .03, H, 2, w, rnd)
        for s in (-1, 1):
            for v in (.42, 1.62): hinge(mb, s * .47, v, .36, -s, .02, rnd, .036)
            ring(mb, s * .098, 1.06, .02, rnd, .064)
    elif kind == 6:  # 조각 패널문
        flat(mb, -.49, .03, .49, H, .0, w, -2); W, h = .98, H - .03
        for x in (-.44, 0, .44): beam(mb, (x, .03, .012), (x, H, .012), .058, .032, w, 0, 4, .012, .003, .002, 1.2, 1, rnd)
        for v in (.12, .72, 1.34, H - .07): beam(mb, (-.4, v, .002), (.4, v, .010), .07 if v < .2 else .052, .032, w, 0, 3, .012, .003, .002, 1.2, 1, rnd)
        for x0, x1 in ((-.375, -.065), (.065, .375)):
            for v0, v1 in ((.2, .66), (.78, 1.28), (1.4, H - .13)):
                slab(mb, rect(x0 + .028, v0 + .028, x1 - .028, v1 - .028), 0, .034, w, .3, bev=.050, crown=0, rnd=rnd)
        ring(mb, .395, 1.03, .044, rnd)
    else:
        planks(mb, -.49, .49, .03, H, 5 if kind in (1, 2) else 4, w, rnd)
        if kind == 1:
            for v in (.42, 1.62): hinge(mb, -.47, v, .78, 1, .02, rnd)
            ring(mb, .36, 1.05, .02, rnd)
        elif kind == 2:  # 아치 징문
            for v in (.3, .78, 1.26, 1.72):
                for i in range(5): stud(mb, -.392 + .196 * i, v, .02, .028, .020, 'iron_l')
            for v in (.54, 1.49): hinge(mb, -.47, v, .5, 1, .02, rnd)
            ring(mb, .36, 1.03, .02, rnd)
        elif kind == 3:  # 쇠창살 창문
            for v in (.42, 1.06): hinge(mb, -.47, v, .7, 1, .02, rnd)
            flat(mb, -.17, 1.33, .17, 1.71, .026, 'dark')
            for a, b in (((-.2, 1.31), (.2, 1.31)), ((-.2, 1.73), (.2, 1.73)), ((-.185, 1.3), (-.185, 1.74)), ((.185, 1.3), (.185, 1.74))): beam(mb, (*a, .034), (*b, .034), .034, .026, 'iron', 0, 1, .007, .001, .001, 0, 1, rnd)
            for x in (-.09, 0, .09): tube(mb, [(x, 1.32, .034), (x, 1.72, .034)], .017, 'iron', 1, k=6)
            tube(mb, [(-.17, 1.52, .036), (.17, 1.52, .036)], .017, 'iron', 1, k=6); ring(mb, .37, .98, .02, rnd)
        else:  # Z자 보강문
            beam(mb, (-.40, .47, .03), (.40, 1.60, .036), .078, .024, w, .6, 3, .012, .003, .002, 1.2, 1, rnd)
            for v in (.36, 1.7): beam(mb, (-.47, v, .034), (.47, v, .042), .092, .028, w, .6, 4, .012, .003, .002, 1.2, 1, rnd); [stud(mb, x, v, .070, .023, .016, 'iron_l') for x in (-.4, .4)]
            ring(mb, .39, 1.05, .02, rnd)
    # 돌 문틀 (돌 사이 틈으로 벽이 비치지 않게 뒤를 줄눈색으로 막음)
    A, B, C, D, E = 's_plum', 's_och', 's_tau', 's_grey', 's_dark'; back = lambda q: mb.face([(*p, -.02) for p in q], 'mortar', -3)
    for x0, x1 in ((-.68, -.47), (.47, .68)): back(rect(x0, .0, x1, 1.6 if arch else H + .1))
    if arch: [back([(r0 * math.cos(t), 1.55 + r0 * math.sin(t)) for r0, t in ((.47, a), (.715, a), (.715, a + math.pi / 9), (.47, a + math.pi / 9))]) for a in [math.pi * i / 9 for i in range(9)]]
    else: back(rect(-.72, H - .02, .72, H + .22))
    if arch:
        sp = 1.55; cols = ((D, C, D, 's_lt'), (C, B, E, C))[kind - 2]
        for s in (-1, 1): jamb(mb, s, (.42, .37, .39, .37), (.25, .22), cols if s < 0 else cols[1:] + cols[:1], rnd)
        m = 9
        for i in range(m):
            a0, a1 = math.pi * i / m + .014, math.pi * (i + 1) / m - .014; key = i == m // 2; r0, r1 = .492, .775 if key else .742; q = [(r0 * math.cos(a0), sp + r0 * math.sin(a0)), (r1 * math.cos(a0), sp + r1 * math.sin(a0)), (r1 * math.cos(a1), sp + r1 * math.sin(a1)), (r0 * math.cos(a1), sp + r0 * math.sin(a1))]
            slab(mb, rough_outline(q, rnd, .004, .026), -.03, .135 if key else .108 + rnd.uniform(-.006, .006), B if key else cols[(i * 3 + 1) % 4], rnd.choice((-1, 0, 0, 1)), bev=.036, crown=.014, rnd=rnd)
    else:
        spec = {1: ((.5, .4, .42, .4, .34), (.25, .22), (A, B, C)), 4: ((.33, .3, .36, .33, .38, .36), (.28, .19), (C, 's_lt', D)), 5: ((.44, .41, .42, .40, .41), (.24, .20), (C, D, E, C)), 6: ((.46, .42, .4, .4, .38), (.23, .25), (E, C, B, C))}[kind]
        for s in (-1, 1): jamb(mb, s, [h * H / sum(spec[0]) for h in spec[0]], spec[1], spec[2] if s < 0 else spec[2][1:] + spec[2][:1], rnd)
        if kind in (4, 5): slab(mb, rough_outline(rect(-.78, H, .78, H + .28), rnd, .008, .05), -.03, .125, C, 0, bev=.042, crown=.02, rnd=rnd)
        else:
            for a, b, c in ((-.76, -.13, {1: A, 4: C, 6: E}[kind]), (.13, .76, {1: C, 4: D, 6: C}[kind])): slab(mb, rough_outline(rect(a + .004, H, b - .004, H + .255), rnd, .007, .028), -.03, .110, c, rnd.choice((-1, 0, 1)), bev=.040, crown=.018, rnd=rnd)
            slab(mb, rough_outline([(-.115, H - .035), (.115, H - .035), (.15, H + .3), (-.15, H + .3)], rnd, .004, .024), -.03, .140, B, 0, bev=.038, crown=.016, rnd=rnd)
    slab(mb, rough_outline(rect(-.49, 0, .49, .075), rnd, .003, .012), -.02, .09, 's_lt', 0, bev=.018, crown=.006, rnd=rnd)

# ================================================================ 창문 1.2×1.2 m
def glass(mb, poly, rnd, n=-.012):
    P = [inset(ccw([Vector(q) for q in poly]), -.03)]; c = sum(P[0], Vector((0, 0))) / len(P[0])
    for k in (-.09, .07): P = [h for q in P for h in (half(q, c + Vector((k, 0)), Vector((.5, 1)).normalized(), t) for t in (1, -1)) if len(h) > 2]  # 비스듬한 빛 반사 한 줄
    for q in P: m = sum(q, Vector((0, 0))) / len(q) - c; x = m.x - m.y * .5; mb.face([(v.x, v.y, n) for v in q], 'glass_l' if -.09 < x < .07 else 'glass', 0)
def lattice(mb, poly, d=.165, n=.0):
    for s in (1, -1):
        for k in range(-9, 10):
            c = clip_line(poly, Vector((k * d, 0)), Vector((s * .62, 1)).normalized())
            if c: beam(mb, (*c[0], n), (*c[1], n), .0125, .015, 'iron', 0, 1, .005, 0, 0, 0, 0)
def fr(mb, a, b, w, rnd, n=.02, t=.050, col='frame', sh=0): beam(mb, (*a, n), (*b, n), w, t, col, sh, 2, .022, .003, .003, .8, 1, rnd)
def window(mb, kind, rnd):
    if kind == 1:  # 마름모 격자창
        q = rect(-.27, -.36, .27, .38); glass(mb, q, rnd); lattice(mb, q)
        for x in (-.315, .315): fr(mb, (x, -.4), (x, .42), .068, rnd)
        fr(mb, (-.43, .43), (.43, .43), .066, rnd, .04); fr(mb, (-.45, -.43), (.45, -.43), .068, rnd, .060, .068, sh=.6)
    elif kind == 2:  # 덧창 달린 십자창
        q = rect(-.21, -.33, .21, .36); glass(mb, q, rnd); fr(mb, (0, -.34), (0, .36), .026, rnd, .004, .024); fr(mb, (-.22, .02), (.22, .02), .026, rnd, .004, .024)
        for x in (-.24, .24): fr(mb, (x, -.38), (x, .4), .042, rnd)
        fr(mb, (-.33, .42), (.33, .42), .058, rnd, .04); fr(mb, (-.36, -.41), (.36, -.41), .062, rnd, .060, .068, sh=.6)
        for s in (-1, 1):
            x0, x1 = sorted((s * .295, s * .565)); planks(mb, x0, x1, -.35, .37, 2, 'dw3', rnd, .012, .018)
            for v in (-.2, .22): beam(mb, (x0 + .008, v, .042), (x1 - .008, v, .042), .046, .024, 'dw6', 0, 2, .008, .002, .002, .5, 1, rnd)
    elif kind == 3:  # 둥근창
        m = 12; r0, r1 = .3, .47; ring12 = lambda r, o=0: [(r * math.cos(2 * math.pi * (i + .5 + o) / m), r * math.sin(2 * math.pi * (i + .5 + o) / m)) for i in range(m)]; e_ = .035; a2, b2 = ring12(r0, -e_), ring12(r1, -e_ * .7); a, b = ring12(r0), ring12(r1); glass(mb, a, rnd)
        fr(mb, (0, -.32), (0, .32), .028, rnd, .004, .026); fr(mb, (-.32, 0), (.32, 0), .028, rnd, .004, .026)
        [mb.face([(*a[i], -.03), (*b[i], -.03), (*b[(i + 1) % m], -.03), (*a[(i + 1) % m], -.03)], 'timber_d', -3) for i in range(m)]     # 조각 사이 틈으로 벽이 비치지 않게
        for i in range(m): j = (i + 1) % m; slab(mb, [ring12(r0, e_)[i], ring12(r1, e_ * .7)[i], b2[j], a2[j]], -.02, .085, 'frame', rnd.choice((-1, 0, 0, 1)), bev=.028, crown=.006, rnd=rnd)
    else:  # 아치창
        R = .27; sp = .1; arc = lambda r, m=8: [(r * math.cos(math.pi * i / m), sp + r * math.sin(math.pi * i / m)) for i in range(m + 1)]; q = [(-R, -.36), (R, -.36)] + arc(R); glass(mb, q, rnd); lattice(mb, q, .165, -.002); fr(mb, (-R, sp - .02), (R, sp - .02), .026, rnd, .006, .026)
        o, i_ = arc(R + .135, 7), arc(R - .012, 7)
        [mb.face([(*i_[k], -.03), (*o[k], -.03), (*o[k + 1], -.03), (*i_[k + 1], -.03)], 'timber_d', -3) for k in range(7)]
        for k in range(7): slab(mb, [Vector(i_[k]).lerp(Vector(i_[k + 1]), .04), Vector(o[k]).lerp(Vector(o[k + 1]), .03), Vector(o[k + 1]).lerp(Vector(o[k]), .03), Vector(i_[k + 1]).lerp(Vector(i_[k]), .04)], -.02, .085, 'frame', rnd.choice((-1, 0, 0, 1)), bev=.028, crown=.006, rnd=rnd)
        for x in (-.33, .33): fr(mb, (x, -.4), (x, sp - .008), .070, rnd)
        fr(mb, (-.45, -.43), (.45, -.43), .068, rnd, .060, .068, sh=.6)

# ================================================================ 바닥 3×3 m
def paver(mb, pts, n0, n1, col, sh, rnd, bev=.019, cuts=(0,), amp=.0):
    p = ccw([Vector(q) for q in pts]); n = len(p); t = inset(p, bev); zb = n1 - bev * .85
    for i in range(n):
        j = (i + 1) % n; o = (t[i] + t[j] - p[i] - p[j]); mb.face([(*p[i], n0), (*p[j], n0), (*p[j], zb), (*p[i], zb)], col, sh - 1.5); mb.face([(*p[i], zb), (*p[j], zb), (*t[j], n1), (*t[i], n1)], col, sh + (.9 if o.dot(Vector((.4, -1))) > 0 else -.9))
    P = [t]; c = sum(t, Vector((0, 0))) / n; w = max(q.x for q in t) - min(q.x for q in t); h = max(q.y for q in t) - min(q.y for q in t)
    for k in range(rnd.choice(cuts)):
        a = rnd.choice((.7, 1.0, 1.35, 1.8, 2.2, 2.5)) + rnd.uniform(-.2, .2); d = Vector((math.cos(a), math.sin(a))); o = c + Vector((rnd.uniform(-.36, .36) * w, rnd.uniform(-.25, .25) * h)); P = [q for x in P for q in (half(x, o, d, y) for y in (1, -1)) if len(q) > 2]
    gx, gy = rnd.uniform(-.02, .02), rnd.uniform(-.03, .03)
    for q in P: kx, ky = gx + rnd.uniform(-.02, .02), gy + rnd.uniform(-.03, .03); mb.face([(v.x, v.y, n1 + (v.x - c.x) * kx + (v.y - c.y) * ky) for v in q], col, sh + rnd.uniform(-amp, amp))
def floor_brick(mb, rnd, n=8, rows=16):
    """반 장씩 어긋나게 줄 맞춰 깐 벽돌"""
    bw, bh, g = 3 / n, 3 / rows, .015; flat(mb, -.4, -.4, 3.4, 3.4, -.03, 'fl_mor'); prev = {}
    for r in range(rows):
        for i in range(n):
            u, v = bw * (i - (.5 if r % 2 else 0)), bh * r; no = {prev.get((r, i - 1)), prev.get((r - 1, i)), prev.get((r - 1, i - 1 if r % 2 == 0 else i))}; pool = ['fl_tau'] * 5 + ['fl_tan'] * 4 + ['fl_dark'] * 3 + ['fl_ter'] * 3; c = rnd.choice([x for x in pool if x not in no] or pool); prev[(r, i)] = c
            paver(mb, rough_outline(rect(u + g / 2, v + g / 2, u + bw - g / 2, v + bh - g / 2), rnd, .0025, .022), -.03, rnd.uniform(-.003, .003), c, rnd.choice((-.8, -.3, 0, .3, .8)), rnd)

def marble(mb, pts, n1, rnd, col, bev=.024, n0=-.03):
    """대리석 판: 평평하게 갈린 면에 비스듬한 결 몇 줄"""
    p = ccw([Vector(q) for q in pts]); n = len(p); t = inset(p, bev); zb = n1 - bev * .8; sh = rnd.choice((-.35, 0, 0, .3))
    for i in range(n):
        j = (i + 1) % n; mb.face([(*p[i], n0), (*p[j], n0), (*p[j], zb), (*p[i], zb)], col, -2); mb.face([(*p[i], zb), (*p[j], zb), (*t[j], n1), (*t[i], n1)], col, sh + (.8 if (t[i] + t[j] - p[i] - p[j]).dot(Vector((.5, -1))) > 0 else -1.2))
    P = [t]; an = rnd.choice((.62, .75, 2.3, 2.5)) + rnd.uniform(-.15, .15); c = sum(p, Vector((0, 0))) / n; ext = max((q - c).length for q in p); cuts = []
    for k in range(rnd.choice((2, 3, 3))):
        a = an + rnd.uniform(-.3, .3); d = Vector((math.cos(a), math.sin(a))); o = c + Vector((-d.y, d.x)) * ext * rnd.uniform(-.62, .62); cuts.append((o, d)); Q = []
        for q in P:
            for s in (1, -1):
                h = half(q, o, d, s)
                if len(h) > 2: Q.append(h)
        P = Q
    for q in P: mb.face([(v.x, v.y, n1) for v in q], col, sh + rnd.choice((-.35, -.15, 0, .2, .3)) * rnd.uniform(.8, 1.1))
    for o, d in cuts[:2]:
        L = clip_line(t, o, d)
        if not L: continue
        a, b = L; m = 5; w = rnd.uniform(.007, .013); s = Vector((-d.y, d.x)); pr = None; c2 = rnd.choice(('vein', 'vein', 'vein_l'))
        for k in range(m + 1):
            x = a + (b - a) * k / m + s * (rnd.uniform(-.034, .034) if 0 < k < m else 0); ww = w * (rnd.uniform(.35, 1.5) if 0 < k < m else .35); cur = (x - s * ww, x + s * ww)
            if pr: mb.face([(*pr[0], n1 + .0006), (*cur[0], n1 + .0006), (*cur[1], n1 + .0006), (*pr[1], n1 + .0006)], c2, 0)
            if pr and k == 3 and rnd.random() < .75:  # 곁가지 결
                e = Matrix.Rotation(rnd.choice((-1, 1)) * rnd.uniform(.5, .9), 2) @ d; F = clip_line(t, x, e)
                if F: q = max(F, key=lambda y: (y - x).dot(e)); q = x + (q - x) * min(1, rnd.uniform(.16, .3) / max(.01, (q - x).length)); y = Vector((-e.y, e.x)) * w * .7; mb.face([(*(x - y), n1 + .0005), (*q, n1 + .0005), (*(x + y), n1 + .0005)], c2, 0)
            pr = cur
def floor_marble(mb, rnd, m=5):
    """0.6 m 대리석 판을 줄 맞춰 깐 것. 한 판씩 떼어 벽을 따라 두를 수 있음"""
    w, g = 3 / m, .013; flat(mb, -.4, -.4, 3.4, 3.4, -.03, 'mb_mor')
    for j in range(m):
        for i in range(m): marble(mb, rough_outline(rect(i * w + g / 2, j * w + g / 2, (i + 1) * w - g / 2, (j + 1) * w - g / 2), rnd, .001, .008), rnd.uniform(-.002, .002), rnd, ('mb1', 'mb2', 'mb1', 'mb3')[(i * 2 + j * 3 + rnd.randrange(2)) % 4])

# ================================================================ 찍기
def _mat(name, fill):
    m = bpy.data.materials.new(name); m.use_nodes = True; nt = m.node_tree; nt.nodes.clear(); o, e = nt.nodes.new('ShaderNodeOutputMaterial'), nt.nodes.new('ShaderNodeEmission'); nt.links.new(e.outputs[0], o.inputs[0]); fill(nt, e.inputs[0]); return m
def _mats(ao):
    def A(nt, o): t = nt.nodes.new('ShaderNodeAttribute'); t.attribute_name = 'Col'; nt.links.new(t.outputs['Color'], o)
    def N(nt, o):
        g, m = nt.nodes.new('ShaderNodeNewGeometry'), nt.nodes.new('ShaderNodeVectorMath'); m.operation = 'MULTIPLY_ADD'; m.inputs[1].default_value = m.inputs[2].default_value = (.5, .5, .5); nt.links.new(g.outputs['True Normal'], m.inputs[0]); nt.links.new(m.outputs[0], o)
    def C(nt, o):
        g, x, k, a, t, c = [nt.nodes.new('ShaderNode' + n) for n in ('NewGeometry', 'SeparateXYZ', 'Math', 'AmbientOcclusion', 'Attribute', 'CombineColor')]; k.operation = 'MULTIPLY_ADD'; k.inputs[1].default_value = 4; k.inputs[2].default_value = .4; a.inputs['Distance'].default_value = ao; a.samples = 8; t.attribute_name = 'tone'
        for p, q in ((g.outputs['Position'], x.inputs[0]), (x.outputs[2], k.inputs[0]), (k.outputs[0], c.inputs[0]), (a.outputs['AO'], c.inputs[1]), (t.outputs['Fac'], c.inputs[2]), (c.outputs[0], o)): nt.links.new(p, q)
    return _mat('Bake_Color', A), _mat('Bake_Normal', N), _mat('Bake_Height_AO', C)

def bake(mb, name, u0, v0, W, H, px, wrap=(0, 0), ao=.16, smp=(24, 24, 64), tmp=None):
    """정면에서 세 번 찍어 (색, 노말, 높이·그늘·회벽) 배열로 돌려줌"""
    from stage import use_gpu
    s = bpy.data.scenes.new('Bake'); bpy.context.window.scene = s; me = mb.build(name); r = s.render; r.engine = 'CYCLES'; use_gpu(); r.resolution_x, r.resolution_y = px, round(px * H / W); r.film_transparent = True; r.image_settings.file_format = 'OPEN_EXR'; r.image_settings.color_mode = 'RGBA'; r.image_settings.color_depth = '32'
    s.cycles.max_bounces = 0; s.cycles.use_denoising = False; s.cycles.use_adaptive_sampling = False; s.world = None; r.use_persistent_data = True
    for i in range(-wrap[0], wrap[0] + 1):
        for j in range(-wrap[1], wrap[1] + 1): o = bpy.data.objects.new(name, me); o.location = (i * W, j * H, 0); s.collection.objects.link(o)
    c = bpy.data.cameras.new('Front'); c.type = 'ORTHO'; c.ortho_scale = max(W, H); c.clip_end = 20; o = bpy.data.objects.new('Front', c); o.location = (u0 + W / 2, v0 + H / 2, 5); s.collection.objects.link(o); s.camera = o; out = []
    for m, n in zip(_mats(ao), smp):
        me.materials.clear(); me.materials.append(m); s.cycles.samples = n; r.filepath = '%s/_%s_%d.exr' % (tmp, name, len(out)); bpy.ops.render.render(write_still=True, scene=s.name)
        im = bpy.data.images.load(r.filepath); a = np.empty(im.size[0] * im.size[1] * 4, np.float32); im.pixels.foreach_get(a); out.append(a.reshape(im.size[1], im.size[0], 4)); bpy.data.images.remove(im); os.remove(r.filepath)
    bpy.data.scenes.remove(s); return out

def blur(a, r):
    for ax in (0, 1):
        k = np.cumsum(np.concatenate([np.take(a, range(-r - 1, 0), ax), a, np.take(a, range(r), ax)], ax), ax); n = a.shape[ax]; a = (np.take(k, range(2 * r + 1, n + 2 * r + 1), ax) - np.take(k, range(n), ax)) / (2 * r + 1)
    return a

def mottle(h, w, seed=3):
    """-1~1 사이의 부드러운 얼룩"""
    r = np.random.default_rng(seed); out = np.zeros((h, w), np.float32)
    for c, a in ((4, .65), (9, .35)):
        g = r.uniform(-1, 1, (c + 1, c + 1)); f = lambda n: (lambda t: (np.minimum(t.astype(int), c - 1), (lambda x: x * x * (3 - 2 * x))(t - np.minimum(t.astype(int), c - 1))))(np.linspace(0, c, n)); (i, y), (j, x) = f(h), f(w)
        top = g[i][:, j] * (1 - x) + g[i][:, j + 1] * x; bot = g[i + 1][:, j] * (1 - x) + g[i + 1][:, j + 1] * x; out += a * (top * (1 - y[:, None]) + bot * y[:, None])
    return out

def finish(P, name, out, ppm, wall=None, alpha=False, dirt=0., light=.50, aok=.85, cast=.42):
    """그늘·짧은 그림자·면마다의 밝기를 살짝 얹어 색 이미지로 저장"""
    A, N, C = P; al = np.clip(C[..., 3:4], 0, 1); d = np.maximum(al, 1e-4); col = A[..., :3] / d; n = N[..., :3] / d * 2 - 1; n /= np.maximum(np.linalg.norm(n, axis=2, keepdims=True), 1e-4); hgt, ao, tone = [np.where(al[..., 0] > .02, C[..., i] / d[..., 0], (.4, 1, 0)[i]) for i in range(3)]; hgt = (hgt - .4) / 4
    if wall: col = col + np.array(col_lin(WALLS[wall]), np.float32) * (tone * (1 + .035 * mottle(*tone.shape)))[..., None]
    L = np.array((-.42, .62, .66), np.float32); L /= np.linalg.norm(L); sh = 1 + light * ((n @ L) / L[2] - 1); sh = np.clip(sh, .55, 1.4)
    sd = np.zeros_like(hgt); m = max(1, round(.11 * ppm / 14))
    for k in range(1, 15): q = k * m; dx, dy = round(q * .56), round(q * .83); sd = np.maximum(sd, np.clip((np.roll(hgt, (-dy, dx), (0, 1)) - hgt) * ppm / q * 1.1 - .75, 0, 1))
    f = sh * (1 - cast * blur(sd, max(1, m // 2))); g = np.clip(ao, 0, 1) ** aok
    if dirt: y = np.linspace(0, 3, col.shape[0], dtype=np.float32)[:, None]; f = f * (1 - dirt * np.clip(1 - y / 1.1, 0, 1) ** 1.6)
    col = col * f[..., None] * np.stack([g ** .86, g, g ** 1.1], 2); col = np.clip(col, 0, 1); col = np.where(col <= .0031308, col * 12.92, 1.055 * col ** (1 / 2.4) - .055); nn = n * .5 + .5
    if alpha:  # 투명한 곳까지 테두리 색을 번지게 해 가장자리에 검은 줄이 안 생기게
        w = (al[..., 0] > .9).astype(np.float32); c2, n2, k2 = col * w[..., None], nn * w[..., None], w
        for r in (2, 4, 8, 16, 32): kb = blur(k2, r); cb = np.stack([blur(c2[..., i], r) for i in range(3)], 2); nb = np.stack([blur(n2[..., i], r) for i in range(3)], 2); e = (k2 < .5) & (kb > 1e-3); q = kb[..., None] + 1e-9; c2 = np.where(e[..., None], cb / q, c2); n2 = np.where(e[..., None], nb / q, n2); k2 = np.where(e, 1, k2)
        col = np.where((w > 0)[..., None], col, c2); nn = np.where((w > 0)[..., None], nn, np.where((k2 > 0)[..., None], n2, (.5, .5, 1)))
    save(col, al if alpha else None, '%s/%s' % (out, tex_rel(name)), 'sRGB'); return nn, al

def save(rgb, a, path, cs):
    os.makedirs(os.path.dirname(path), exist_ok=True); h, w = rgb.shape[:2]; im = bpy.data.images.new('save', w, h, alpha=a is not None); im.colorspace_settings.name = cs; px = np.ones((h, w, 4), np.float32); px[..., :3] = rgb
    if a is not None: px[..., 3:4] = a
    im.pixels.foreach_set(px.ravel()); im.filepath_raw = path; im.file_format = 'PNG'; im.save(); bpy.data.images.remove(im)

GROUND = {'a': 31, 'b': 42, 'c': 53, 'd': 64}; UPPER = {1: 11, 2: 22, 3: 35}
# 벽 색 → (1층 모양, 위층 모양). 색뿐 아니라 짜임도 조금씩 다르게
HOUSE = {'Cream': ('a', 1), 'Wheat': ('b', 2), 'Brown': ('a', 3), 'Taupe': ('b', 1), 'Sand': ('a', 2), 'Latte': ('b', 3)}

def make(job, out, tmp, q=1.):
    """job: G-a, U-1, D-3, W-2, F-Brick, F-Marble"""
    t, k = job.split('-'); mb = TB(); mb.jit = .012 if t == 'F' else 0.
    if t == 'G':
        ground(mb, k, random.Random(GROUND[k])); px = int(2048 * q); P = bake(mb, 'G' + k, 0, 0, 3, 3, px, (1, 0), tmp=tmp); names = [(c, 'Wall_%s_1F' % c) for c, v in HOUSE.items() if v[0] == k] or [(None, {'c': 'Wall_Stone_1F', 'd': 'Wall_Brick_1F'}[k])]
        for c, nm in names: nn, _ = finish(P, nm, out, px / 3, c, dirt=.2)
        save(nn, None, '%s/%s' % (out, tex_rel(GROUND_NRM[k])), 'Non-Color')
    elif t == 'U':
        k = int(k); upper(mb, k, random.Random(UPPER[k])); px = int(2048 * q); P = bake(mb, 'U%d' % k, 0, 0, 3, 3, px, (1, 1), tmp=tmp)
        for c in [c for c, v in HOUSE.items() if v[1] == k]: nn, _ = finish(P, 'Wall_%s_2F' % c, out, px / 3, c)
        save(nn, None, '%s/%s' % (out, tex_rel(UPPER_NRM[k])), 'Non-Color')
    elif t in 'DW':
        k = int(k); D = t == 'D'; (door if D else window)(mb, k, random.Random((80 if D else 90) + k)); W, H = (1.6, 2.4) if D else (1.2, 1.2); px = int((1024 if D else 768) * q); P = bake(mb, job, -W / 2, 0 if D else -H / 2, W, H, px, ao=.12, tmp=tmp); nm = (DOORS if D else WINDOWS)[k]
        nn, al = finish(P, nm, out, px / W, alpha=True); save(nn, al, '%s/%s' % (out, tex_rel(nm + '_Normal')), 'Non-Color')
    else:
        (floor_brick if k == 'Brick' else floor_marble)(mb, random.Random(15 if k == 'Brick' else 25)); px = int(2048 * q); P = bake(mb, job, 0, 0, 3, 3, px, (1, 1), ao=.05, tmp=tmp); nn, _ = finish(P, 'Floor_' + k, out, px / 3, light=.42, cast=.20); save(nn, None, '%s/%s' % (out, tex_rel('Floor_%s_Normal' % k)), 'Non-Color')
    return mb.tris()

ALL = ['G-a', 'G-b', 'G-c', 'G-d', 'U-1', 'U-2', 'U-3'] + ['D-%d' % i for i in range(1, 7)] + ['W-%d' % i for i in range(1, 5)] + ['F-Brick', 'F-Marble']
if __name__ == '__main__':  # blender -b --factory-startup -P textures.py -- <출력폴더 또는 GAME> <임시폴더> <배율> <작업,작업|ALL>
    import sys, time; a = sys.argv[sys.argv.index('--') + 1:]
    for j in ALL if a[3] == 'ALL' else a[3].split(','): t0 = time.time(); n = make(j, ART + '/Textures' if a[0] == 'GAME' else a[0], a[1], float(a[2])); print('TEX', j, '면', n, '%.1f초' % (time.time() - t0), flush=True)
