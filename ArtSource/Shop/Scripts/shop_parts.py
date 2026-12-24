# -*- coding: utf-8 -*-
# 내 가게(4A 곡선 너와지붕) 로우폴리 파츠: 받침, 돌벽, 창틀 3개, 가운데 기둥, 지붕 뼈대, 너와지붕
# 색은 팔레트 그림 한 장(면마다 단색), 재질은 팔레트와 유리 두 개. 결·얼룩·굴곡 그림은 쓰지 않음
# 좌표: x=거리에서 본 오른쪽, y=안쪽(앞면은 y=0), z=위, z=0이 가게 바닥. 단위 미터. 게임 방(9×9 m, 천장 3 m)과 창 자리에 맞춤
import bpy, bmesh, math, random, os
from mathutils import Vector as V, geometry
from core import inset, ccw, hex_rgb
HERE = os.path.dirname(os.path.abspath(__file__)).replace('\\', '/'); SRC = os.path.normpath(HERE + '/..').replace('\\', '/'); PAL_PATH = SRC + '/Textures/Shop_Palette.png'
HW, D, TH, WALL_H = 4.8, 9.6, .3, 3.0   # 바깥 반폭, 깊이, 벽 두께, 벽 높이
WIN = dict(z0=1.0, z1=1.92, z2=2.52)                         # 창 세 개가 모두 같은 높이: 창턱, 아치 시작, 꼭대기
COUNTER = dict(cx=-1.0, w=3.1, **WIN)    # 거래 창구: 폭, 창턱, 아치 시작, 꼭대기
DISPLAY = dict(cx=2.3, w=2.6, **WIN)      # 진열창
SIDE = dict(cx=3.3, w=.9, **WIN)       # 왼쪽 벽의 작은 창 (cx는 앞면에서 안쪽으로)
BACK_DOOR = (-2.5, 1.1, 2.1); BED_DOOR = (7.3, 1.1, 2.2)    # 게임에 이미 있는 뒷문·침실 통로 (자리, 폭, 높이)
POST_X = .77; UP = V((0, 0, 1))

# ---------------------------------------------------------------- 팔레트
PALETTE = [('stone1', '#B49D7C'), ('stone2', '#AB9474'), ('stone3', '#BCA686'), ('stone4', '#A48D70'), ('mortar', '#8E7A60'), ('plaster', '#DCCAA8'), ('inside', '#CDBB9B'), ('floor1', '#A8977E'),
           ('floor2', '#B0A088'), ('floor3', '#A08F77'), ('wood', '#7D5739'), ('frame', '#93633A'), ('deck', '#6A4A31'), ('roof1', '#A05A3C'), ('roof2', '#985337'), ('roof3', '#A86243')]
IDX = {k: i for i, (k, _) in enumerate(PALETTE)}; SHADE = (.78, .89, 1., 1.09, 1.17); STONES = ('stone1', 'stone2', 'stone3', 'stone4'); FLOORS = ('floor1', 'floor2', 'floor3'); ROOFS = ('roof1', 'roof1', 'roof2', 'roof3')
def materials():
    W, H, c = 128, 256, 16; px = [.5, .5, .5, 1.] * (W * H)
    for i, (_, h) in enumerate(PALETTE):
        for s in range(8):
            q = [min(1, x * SHADE[min(s, 4)]) for x in hex_rgb(h)] + [1.]
            for y in range(i * c, i * c + c):
                for x in range(s * c, s * c + c): k = (y * W + x) * 4; px[k:k + 4] = q
    im = bpy.data.images.new('Shop_Palette', W, H, alpha=False); im.pixels = px; os.makedirs(os.path.dirname(PAL_PATH), exist_ok=True); im.filepath_raw = PAL_PATH; im.file_format = 'PNG'; im.save(); bpy.data.images.remove(im)
    m = bpy.data.materials.new('Shop_LowPoly'); m.use_nodes = True; nt = m.node_tree; b = nt.nodes['Principled BSDF']; b.inputs['Roughness'].default_value = .9; b.inputs['Specular IOR Level'].default_value = .15; t = nt.nodes.new('ShaderNodeTexImage'); t.image = bpy.data.images.load(PAL_PATH); t.interpolation = 'Closest'; t.location = (-320, 0); nt.links.new(t.outputs[0], b.inputs['Base Color'])
    m.copy().name = 'Shop_Inside'      # 실내 벽: 게임에서 회벽 질감을 따로 입힘
    g = bpy.data.materials.new('Shop_Glass'); g.use_nodes = True; b = g.node_tree.nodes['Principled BSDF']; b.inputs['Base Color'].default_value = (.30, .42, .46, 1); b.inputs['Alpha'].default_value = .16; b.inputs['Roughness'].default_value = .1; g.surface_render_method = 'BLENDED'

# ---------------------------------------------------------------- 메시
class Mesh:
    def __init__(s, seed=1): s.f = []; s.c = []; s.r = random.Random(seed)
    def face(s, p, col, sh=0, out=None):
        p = [V(q) for q in p]
        if out is not None:
            n = sum(((p[i] - p[0]).cross(p[i + 1] - p[0]) for i in range(1, len(p) - 1)), V((0, 0, 0)))
            if n.dot(V(out)) < 0: p.reverse()
        s.f.append(p); s.c.append((col, max(-2, min(2, sh))))
    def build(s, name):
        me = bpy.data.meshes.new(name); vs, fs, uv = [], [], []
        for f, (c, sh) in zip(s.f, s.c): fs.append(range(len(vs), len(vs) + len(f))); vs += f; uv += ([(sh + 2.5) / 8, (IDX[c] + .5) / 16] if c != 'glass' else [.5, .5]) * len(f)
        me.from_pydata(vs, [], fs); me.uv_layers.new(name='UVMap').data.foreach_set('uv', uv); g = 'glass' if any(c == 'glass' for c, _ in s.c) else 'inside'; h = any(c == g for c, _ in s.c)
        for k in ('Shop_LowPoly',) + (({'glass': 'Shop_Glass', 'inside': 'Shop_Inside'}[g],) if h else ()): me.materials.append(bpy.data.materials[k])
        me.polygons.foreach_set('material_index', [int(c == g) for c, _ in s.c]); bm = bmesh.new(); bm.from_mesh(me); bmesh.ops.remove_doubles(bm, verts=bm.verts, dist=1e-4); bm.to_mesh(me); bm.free(); me.shade_flat(); me.update(); return me
    def sweep(s, pts, up, w, h, col='wood', bev=0., caps=True, sh=0):
        """pts를 지나는 각재. up=위쪽(벡터 또는 점마다의 목록), w=폭, h=두께, bev>0이면 모서리를 깎음"""
        P = [V(p) for p in pts]; n = len(P); ups = [V(u) for u in up] if isinstance(up, list) else [V(up)] * n; b = min(bev, w * .3, h * .3); w /= 2; h /= 2; R = []
        sec = [(-w + b, h), (w - b, h), (w, h - b), (w, -h + b), (w - b, -h), (-w + b, -h), (-w, -h + b), (-w, h - b)] if b else [(-w, h), (w, h), (w, -h), (-w, -h)]; tone = (1, 1, 0, -1, -1, -1, 0, 1) if b else (1, 0, -1, 0); m = len(sec)
        for i in range(n):
            a = (P[min(i + 1, n - 1)] - P[i]); c = (P[i] - P[max(i - 1, 0)]); a = a.normalized() if a.length > 1e-6 else c.normalized(); c = c.normalized() if c.length > 1e-6 else a; t = (a + c).normalized(); sd = t.cross(ups[i]).normalized(); u = sd.cross(t); R.append([P[i] + sd * x + u * y / max(.6, t.dot(a)) for x, y in sec])
        for i in range(n - 1):
            for j in range(m): k = (j + 1) % m; s.face([R[i][j], R[i][k], R[i + 1][k], R[i + 1][j]], col, sh + tone[j], (R[i][j] + R[i][k] + R[i + 1][j] + R[i + 1][k]) / 4 - (P[i] + P[i + 1]) / 2)
        if caps: s.face(R[0], col, sh, P[0] - P[1]); s.face(R[-1], col, sh, P[-1] - P[-2])
    def box(s, c, sx, sy, sz, bev, col, sh=0):
        """모든 모서리를 한 번 깎은 돌덩이"""
        c = V(c); H = (sx / 2, sy / 2, sz / 2); I = [h - bev for h in H]; P = lambda ax, g: c + V([g[i] * (H[i] if i == ax else I[i]) for i in range(3)])
        for a in range(3):
            b, d = (a + 1) % 3, (a + 2) % 3
            for g in (-1, 1):
                q = []; o = V((0, 0, 0)); o[a] = g
                for x, y in ((-1, -1), (1, -1), (1, 1), (-1, 1)): e = [0, 0, 0]; e[a] = g; e[b] = x; e[d] = y; q.append(P(a, e))
                s.face(q, col, sh + (g if a == 2 else 0), o)
                for k in (-1, 1): e0, e1 = [0, 0, 0], [0, 0, 0]; e0[a] = e1[a] = g; e0[b] = e1[b] = k; e0[d] = -1; e1[d] = 1; o = V((0, 0, 0)); o[a] = g; o[b] = k; s.face([P(a, e0), P(a, e1), P(b, e1), P(b, e0)], col, sh + (1 if o.z > 0 else -1 if o.z < 0 else 0), o)
        for g in ((x, y, z) for x in (-1, 1) for y in (-1, 1) for z in (-1, 1)): s.face([P(0, g), P(1, g), P(2, g)], col, sh + g[2], g)
    def stone(s, poly, W, out, n1, bev, col, sh=0):
        """납작한 돌: 앞면 한 장 + 비스듬한 가장자리"""
        p = ccw([V(q) for q in poly]); t = inset(p, bev); n = len(p); s.face([W(q.x, q.y, n1) for q in t], col, sh, out); c = sum(p, V((0, 0))) / n
        for i in range(n): j = (i + 1) % n; m = (p[i] + p[j]) / 2 - c; s.face([W(p[i].x, p[i].y, 0), W(p[j].x, p[j].y, 0), W(t[j].x, t[j].y, n1), W(t[i].x, t[i].y, n1)], col, sh + (1 if m.y > abs(m.x) * .4 else -1), V(out) + W(m.x, m.y, 0) - W(0, 0, 0))
    def block(s, x0, y0, x1, y1, z0, z1, bev, col, frame=None):
        """윗면 가장자리를 깎은 판돌. frame=(원점, x축, y축)"""
        o, ax, ay = frame or (V((0, 0, 0)), V((1, 0, 0)), V((0, 1, 0))); q = [(x0, y0), (x1, y0), (x1, y1), (x0, y1)]; t = [(x0 + bev, y0 + bev), (x1 - bev, y0 + bev), (x1 - bev, y1 - bev), (x0 + bev, y1 - bev)]; W = lambda a, z: o + ax * a[0] + ay * a[1] + UP * z; s.face([W(a, z1) for a in t], col, 0, UP)
        for i, d in enumerate((-ay, ax, ay, -ax)): k = (i + 1) % 4; s.face([W(q[i], z1 - bev), W(q[k], z1 - bev), W(t[k], z1), W(t[i], z1)], col, 1, d + UP); s.face([W(q[i], z0), W(q[k], z0), W(q[k], z1 - bev), W(q[i], z1 - bev)], col, -1, d)

# ---------------------------------------------------------------- 지붕 곡면
OV = .65; EZ, EB = 3.24, .42; RZ, RB = 4.8, 1.65; RL = 3.55; A = HW + OV; YC = D / 2; B = D / 2 + OV; HX = .6  # 처마 높이·솟음, 용마루 높이·솟음, 용마루 반길이, 솟은 자리
def bell(x, l, r): d = (x - HX); q = max(-1., min(1., d / (l if d < 0 else r))); return (.5 + .5 * math.cos(math.pi * q)) ** .85
def ridge(x): return RZ + RB * bell(x, RL + HX, RL - HX)
def prof(t): return t - .085 * math.sin(2 * math.pi * t) + .03 * math.sin(math.pi * t)
def surf(side, s, t):
    """side: F앞 B뒤 L왼쪽 R오른쪽. s=처마를 따라 0~1, t=처마 0 → 용마루 1"""
    if side in 'FB': x0, x1 = -A + 2 * A * s, -RL + 2 * RL * s; e = EZ + EB * bell(x0, A + HX, A - HX); return V((x0 + (x1 - x0) * t, YC + (-B if side == 'F' else B) * (1 - t), e + (ridge(x1) - e) * prof(t)))
    sg = -1 if side == 'L' else 1; return V((sg * (A + (RL - A) * t), YC + (-B + 2 * B * s) * (1 - t), EZ + (ridge(sg * RL) - EZ) * prof(t)))
def nrm(side, s, t):
    h = 1e-3; s0, t0 = min(max(s, h), 1 - h), min(max(t, h), 1 - 2 * h); a = surf(side, s0 + h, t0) - surf(side, s0 - h, t0); b = surf(side, s0, t0 + h) - surf(side, s0, t0 - h); n = a.cross(b).normalized(); return n if n.z > 0 else -n
def under(side, s, t, d): return surf(side, s, t) - nrm(side, s, t) * d

# ---------------------------------------------------------------- 파츠
def arch(o, grow=0., seg=8):
    """창 모양: 왼쪽 아래 → 위 → 오른쪽 아래. grow만큼 바깥으로"""
    a = o['w'] / 2 + grow; h = o['z2'] - o['z1'] + grow; n = 2.4; P = [(o['cx'] - a, o['z0'])]
    for i in range(seg + 1): t = math.pi * (1 - i / seg); c, k = math.cos(t), math.sin(t); P.append((o['cx'] + math.copysign(abs(c) ** (2 / n), c) * a, o['z1'] + max(0, k) ** (2 / n) * h))
    return P + [(o['cx'] + a, o['z0'])]
def area(p): return abs(sum(p[i][0] * p[(i + 1) % len(p)][1] - p[(i + 1) % len(p)][0] * p[i][1] for i in range(len(p)))) / 2
def cut(poly, a, b, keep):
    """직선 a→b로 잘라 keep(+1 왼쪽, -1 오른쪽)만 남김"""
    out = []; d = lambda p: ((b[0] - a[0]) * (p[1] - a[1]) - (b[1] - a[1]) * (p[0] - a[0])) * keep
    for i in range(len(poly)):
        p, q = poly[i], poly[(i + 1) % len(poly)]; x, y = d(p), d(q)
        if x >= 0: out.append(p)
        if x * y < 0: k = x / (x - y); out.append((p[0] + (q[0] - p[0]) * k, p[1] + (q[1] - p[1]) * k))
    return out
def avoid(poly, hole):
    """돌이 구멍에 걸리면 구멍 변 하나를 따라 잘라 가장 큰 쪽을 남김"""
    h = [tuple(q) for q in ccw([V(p) for p in hole])]; c = poly
    for i in range(len(h)): c = cut(c, h[i], h[(i + 1) % len(h)], 1) if len(c) > 2 else []
    if len(c) < 3 or area(c) < 1e-4: return poly
    return max((cut(poly, h[i], h[(i + 1) % len(h)], -1) for i in range(len(h))), key=lambda p: area(p) if len(p) > 2 else 0)

def chip(p, r):
    """돌 귀퉁이를 조금씩 깎음"""
    p = [V(q) for q in p]; o = []
    for i in range(len(p)):
        a, b, c = p[i - 1], p[i], p[(i + 1) % len(p)]
        for q in (a, c): d = q - b; o.append(b + d.normalized() * min(r.uniform(.05, .09), d.length * .3))
    return o

GROUND, ANNEX = -.01, 3.6  # 게임 마당의 높이, 오른쪽 벽에서 침실이 붙기 시작하는 자리(앞면에서 안쪽으로)
def base():
    """방 바닥(벽 두께 가운데까지) + 둘레 디딤돌 한 줄(마당보다 조금 높게). 침실이 붙는 자리에는 디딤돌이 없음"""
    m = Mesh(3); e = HW - .1; y0, y1 = .1, D - .1; m.block(-e + .02, y0 + .02, e - .02, y1 - .02, -.16, -.03, .005, 'mortar'); n = 7; sx = 2 * e / n; sy = (y1 - y0) / n; last = None
    for j in range(n):
        xs = [-e] + [-e + sx * (i + (.5 if j % 2 else 1)) for i in range(n if j % 2 else n - 1)] + [e]
        for a, b in zip(xs, xs[1:]): last = m.r.choice([c for c in FLOORS if c != last]); m.block(a + .012, y0 + sy * j + .012, b - .012, y0 + sy * (j + 1) - .012, -.05, 0, .018, last)
    w = .5; X, Y0, Y1 = HW, 0, D
    for o, ax, ay, L in ((V((-X - w, Y0, 0)), V((1, 0, 0)), V((0, -1, 0)), 2 * X + w), (V((X, Y0 - w, 0)), V((0, 1, 0)), V((1, 0, 0)), ANNEX + w), (V((X, Y1, 0)), V((-1, 0, 0)), V((0, 1, 0)), 2 * X), (V((-X, Y1 + w, 0)), V((0, -1, 0)), V((-1, 0, 0)), Y1 - Y0 + w)):
        c = round(L / .85); ws = [m.r.uniform(.85, 1.15) for _ in range(c)]; f = L / sum(ws); u = 0
        for q in ws: last = m.r.choice([c for c in FLOORS if c != last]); m.block(u + .012, -.05, u + q * f - .012, w - .012, -.17, GROUND + .035, .040, last, (o, ax, ay)); u += q * f
    return m.build('Shop_Base')

LOW, BAND = 2, .935        # 아래 돌벽: 줄 수와 높이(창턱 바로 밑까지)
COURSES = LOW + 5
# 회벽에 드문드문 드러난 돌: 벽마다 (줄, 가로 시작, 돌 너비들). 가로는 거리에서 본 왼쪽 끝부터, 'S'·'E'는 왼쪽·오른쪽 모서리돌에 붙임
ACCENT = {0: ((2, 'S', (.62, .55)), (3, 'S', (.50,)), (5, 1.02, (.52, .58)), (4, 1.30, (.60,)), (6, 3.05, (.55, .70)), (6, 6.75, (.62, .5)), (5, 'E', (.52,))),
          1: ((2, 'S', (.60, .5)), (3, 'S', (.6,)), (5, 2.2, (.62, .5)), (4, 2.5, (.6,)), (2, 4.4, (.58, .66)), (3, 4.75, (.6,)), (6, 5.3, (.6, .55)), (5, 'E', (.55,))),
          2: ((2, 'S', (.6, .5)), (5, 1.7, (.55, .62)), (2, 3.5, (.55, .6, .5)), (3, 3.8, (.6, .5)), (5, 4.9, (.6, .5)), (4, 5.2, (.58,)), (2, 'E', (.55, .6)), (3, 'E', (.55,))),
          3: ((2, 'S', (.58, .5)), (5, 1.5, (.6, .52)), (4, 1.85, (.58,)), (2, 3.5, (.6, .55)), (3, 3.8, (.58,)), (6, 4.2, (.55, .62)), (2, 'E', (.55, .62)), (3, 'E', (.55,)))}
ROOM = 3.7      # 오른쪽 벽에서 여기부터는 침실 안쪽 벽: 돌 없이 매끈한 회벽 (침실 벽 두께 가운데)
def walls():
    """아래는 큰 돌을 쌓은 벽, 위는 돌이 드문드문 드러난 회벽, 모서리는 엇갈려 쌓은 돌. 방 안에서 보이는 면에는 돌이 없음"""
    m = Mesh(5); rect = lambda c, w, h: [(c - w / 2, 0), (c - w / 2, h), (c + w / 2, h), (c + w / 2, 0)]; Z = [BAND * i / LOW for i in range(LOW)] + [BAND + (WALL_H - BAND) * i / (COURSES - LOW) for i in range(COURSES - LOW + 1)]
    sides = [  # 원점(바깥 왼쪽 아래), 가로 방향, 안쪽 방향, 길이, 구멍
        (V((-HW, 0, 0)), V((1, 0, 0)), V((0, 1, 0)), 2 * HW, [[(x + HW, z) for x, z in arch(COUNTER)], [(x + HW, z) for x, z in arch(DISPLAY)]]), (V((HW, 0, 0)), V((0, 1, 0)), V((-1, 0, 0)), D, [rect(*BED_DOOR)]),
        (V((HW, D, 0)), V((-1, 0, 0)), V((0, -1, 0)), 2 * HW, [rect(HW - BACK_DOOR[0], *BACK_DOOR[1:])]), (V((-HW, D, 0)), V((0, -1, 0)), V((1, 0, 0)), D, [[(D - y, z) for y, z in arch(SIDE)][::-1]])]
    LONG, SHORT, PR, G = .74, .34, .075, .012
    def lay(si, q, W, inn, n1, col):
        """돌 한 장. 침실에 걸리면 그 부분을 잘라 냄 (다른 벽의 돌 모양이 바뀌지 않게 난수는 그대로 씀)"""
        k = len(m.f); m.stone(chip(q, m.r), W, -inn, n1, .046, col)
        if si != 1 or max(x for x, _ in q) <= ROOM: return
        del m.f[k:], m.c[k:]; st = m.r.getstate(); q = cut(q, (ROOM, 0), (ROOM, 1), 1)
        if len(q) > 2 and area(q) > .035: m.stone(chip(q, m.r), W, -inn, n1, .046, col)
        m.r.setstate(st)
    for si, (o, ax, inn, L, holes) in enumerate(sides):
        P = lambda u, z, d=0.: o + ax * u + inn * d + UP * z; W = lambda u, z, n: P(u, z, -n)
        for d, col, a, b, out in ((0., 'plaster', 0., L, -inn), (TH, 'inside', TH, L - TH, inn)):
            outer = [(a, 0.)]; inner = []   # 문은 바닥까지 뚫리므로 바깥 외곽선에, 창은 안쪽 구멍으로
            for h in holes:
                if h[0][1] < 1e-6: outer += h
                else: inner.append(h)
            outer += [(b, 0.), (b, WALL_H), (a, WALL_H)]; polys = [outer] + inner; flat = [q for p in polys for q in p]
            for t in geometry.tessellate_polygon([[V((x, z, 0)) for x, z in p] for p in polys]): 
                tri = [flat[i] for i in t]
                if si == 1 and col == 'plaster':
                    room = cut(tri, (ROOM, 0), (ROOM, 1), -1); tri = cut(tri, (ROOM, 0), (ROOM, 1), 1)
                    if len(room) > 2 and area(room) > 1e-6: m.face([P(*q, d) for q in room], 'inside', 0, out)
                    if len(tri) < 3: continue
                for part, c_ in ((tri, col),) if col == 'inside' else ((cut(tri, (0, BAND), (1, BAND), -1), 'mortar'), (cut(tri, (0, BAND), (1, BAND), 1), col)):
                    if len(part) > 2 and area(part) > 1e-6: m.face([P(*q, d) for q in part], c_, 0, out)
        for h in holes:
            c = sum(x for x, _ in h) / len(h), sum(z for _, z in h) / len(h)
            for i in range(len(h) if h[0][1] > 1e-6 else len(h) - 1): p, q = h[i], h[(i + 1) % len(h)]; math.dist(p, q) > 1e-6 and m.face([P(*p, -.0), P(*q, -.0), P(*q, TH), P(*p, TH)], 'inside', -1, P(*c) - P((p[0] + q[0]) / 2, (p[1] + q[1]) / 2))
        m.face([P(0, WALL_H), P(L, WALL_H), P(L - TH, WALL_H, TH), P(TH, WALL_H, TH)], 'mortar', 0, UP); last = None
        for k in range(LOW):
            a = (LONG if (k + si) % 2 else SHORT) - PR; b = L - ((LONG if (k + si + 1) % 2 == 0 else SHORT) - PR); n = max(1, round((b - a) / .82)); ws = [m.r.uniform(.72, 1.28) for _ in range(n)]; u = a; fw = (b - a) / sum(ws)
            for w in ws:
                q = [(u + G, Z[k] + G), (u + w * fw - G, Z[k] + G), (u + w * fw - G, Z[k + 1] - G), (u + G, Z[k + 1] - G)]; u += w * fw
                for h in holes: q = avoid(q, h) if len(q) > 2 else q
                if len(q) < 3 or area(q) < .035 or max(x for x, _ in q) - min(x for x, _ in q) < .1: continue
                last = m.r.choice([c for c in STONES if c != last]); lay(si, q, W, inn, .058, last)
        for k, u, ws in ACCENT[si]:
            if u == 'S': u = (LONG if (k + si) % 2 else SHORT) - PR
            elif u == 'E': u = L - ((LONG if (k + si + 1) % 2 == 0 else SHORT) - PR) - sum(ws)
            for w in ws:
                q = [(u + G, Z[k] + G), (u + w - G, Z[k] + G), (u + w - G, Z[k + 1] - G), (u + G, Z[k + 1] - G)]; u += w
                for h in holes: q = avoid(q, h) if len(q) > 2 else q
                if len(q) > 2 and area(q) > .07: last = m.r.choice([c for c in STONES if c != last]); lay(si, q, W, inn, .052, last)
    for ci, (sx, sy) in enumerate(((-1, 0), (1, 0), (1, 1), (-1, 1))):  # 모서리에 엇갈려 쌓은 돌. x방향 벽은 앞(si 0)·뒤(si 2)
        for k in range(COURSES):
            xl = {0: (k + 0) % 2 == 1, 1: (k + 0 + 1) % 2 == 0, 2: (k + 2) % 2 == 1, 3: (k + 2 + 1) % 2 == 0}[ci]; lx = LONG if xl else SHORT; ly = {0: LONG if (k + 3 + 1) % 2 == 0 else SHORT, 1: LONG if (k + 1) % 2 else SHORT, 2: LONG if (k + 1 + 1) % 2 == 0 else SHORT, 3: LONG if (k + 3) % 2 else SHORT}[ci]
            x0, x1 = HW + PR - lx, HW - .005 if ci == 2 else HW + PR     # 침실 쪽 모서리는 벽 밖으로 나오지 않게
            m.box((sx * (x0 + x1) / 2, (-PR + ly / 2) if sy == 0 else (D + PR - ly / 2), (Z[k] + Z[k + 1]) / 2), x1 - x0, ly, Z[k + 1] - Z[k] - .022, .058, m.r.choice(('stone1', 'stone3') if k % 2 else ('stone2', 'stone4')))
    return m.build('Shop_Walls')

def corbel(m, W, w, prof, col, bev=.018):
    """벽에서 나온 받침돌: 옆모습 prof=(앞으로 나온 길이, 높이)를 폭 w만큼 밀어냄. W(가로, 앞으로, 높이) → 자리"""
    n = len(prof); a, z = [sum(p[i] for p in prof) / n for i in (0, 1)]; I = [(p[0] + math.copysign(min(bev, abs(a - p[0]) * .5), a - p[0]) if p[0] > .001 else p[0], p[1] + math.copysign(min(bev, abs(z - p[1]) * .5), z - p[1])) for p in prof]; c = W(0, a, z); h = w / 2
    for s in (-1, 1):
        m.face([W(s * h, *p) for p in I], col, 0, W(s, a, z) - c)
        for i in range(n): j = (i + 1) % n; q = [W(s * h, *I[i]), W(s * h, *I[j]), W(s * (h - bev), *prof[j]), W(s * (h - bev), *prof[i])]; o = sum(q, V((0, 0, 0))) / 4 - c; m.face(q, col, 1 if o.z > 0 else -1, o)
    for i in range(n): j = (i + 1) % n; q = [W(-h + bev, *prof[i]), W(h - bev, *prof[i]), W(h - bev, *prof[j]), W(-h + bev, *prof[j])]; o = sum(q, V((0, 0, 0))) / 4 - c; m.face(q, col, 1 if o.z > abs(o.x + o.y) else -1 if o.z < -.02 else 0, o)

def window(o, name, sill, glass, side=False, w=.20, bars=()):
    """아치 창틀(조각조각 이은 아치 + 이맛돌 + 굽 달린 기둥) + 두꺼운 창턱 + 곡선 받침. sill=(앞으로 나온 길이, 두께)"""
    m = Mesh(); P = (lambda x, z, d: V((-HW + d, x, z))) if side else (lambda x, z, d: V((x, d, z))); fw = V((-1, 0, 0)) if side else V((0, -1, 0)); d0, d1 = -.11, TH + .02; big = o['w'] > 1; dm = (d0 + d1) / 2
    A = arch(o, -w / 2 + .07, 24); C = [P(x, z, dm) for x, z in A]; J, R = 5 if big else 3, 26; g = .012; bv = .035 if big else .025
    ln = [0.]; Q = A[1:-1]
    for a, b in zip(Q, Q[1:]): ln.append(ln[-1] + math.dist(a, b))
    def at(l):
        i = max(0, next((i for i in range(len(Q) - 1) if ln[i + 1] >= l - 1e-9), len(Q) - 2)); k = (l - ln[i]) / max(1e-6, ln[i + 1] - ln[i]); return tuple(Q[i][q] + (Q[i + 1][q] - Q[i][q]) * k for q in (0, 1))
    m.sweep(C, fw, w - .07, d1 - d0 - .07, 'wood')      # 조각 사이 틈으로 바깥이 비치지 않게 채우는 심
    k0 = .17 if big else .09; L = ln[-1]; half = L / 2 - k0 / 2
    for s in (0, 1):                      # 이맛돌 양옆의 아치 조각
        for i in range(J // 2): a, b = half * i / (J // 2) + g / 2, half * (i + 1) / (J // 2) - g / 2; pt = [at(a + (b - a) * t / 5) for t in range(6)]; pt = [(2 * o['cx'] - x, z) for x, z in pt] if s else pt; m.sweep([P(x, z, dm) for x, z in pt], fw, w, d1 - d0, 'frame', bv)
    x, z = at(L / 2); t, r = k0 * .40, k0 * .62; h = w / 2; K = [(-t, z - h - .02), (t, z - h - .02), (r, z + h + (.05 if big else .03)), (-r, z + h + (.05 if big else .03))]; f0, f1 = d0 - .035, d1; e = .022; I = [(-t + e, K[0][1] + e), (t - e, K[0][1] + e), (r - e, K[2][1] - e), (-r + e, K[2][1] - e)]
    m.face([P(x + a, b, f0) for a, b in I], 'frame', 1, fw); m.face([P(x + a, b, f1) for a, b in K], 'frame', 0, -fw)
    for i in range(4): j = (i + 1) % 4; mid = P(x + (K[i][0] + K[j][0]) / 2, (K[i][1] + K[j][1]) / 2, 0) - P(x, z, 0); m.face([P(x + I[i][0], I[i][1], f0), P(x + I[j][0], I[j][1], f0), P(x + K[j][0], K[j][1], f0 + e), P(x + K[i][0], K[i][1], f0 + e)], 'frame', (-1, 0, 1, 0)[i], fw * .05 + mid); m.face([P(x + K[i][0], K[i][1], f0 + e), P(x + K[j][0], K[j][1], f0 + e), P(x + K[j][0], K[j][1], f1), P(x + K[i][0], K[i][1], f1)], 'frame', (-1, 0, 1, 0)[i], mid)
    for a, b in ((A[0], A[1]), (A[-1], A[-2])): m.sweep([P(*a, dm), P(b[0], b[1] - g, dm)], fw, w, d1 - d0, 'frame', bv)
    hw = o['w'] / 2 + (.20 if big else .15); so, sh = sill; a, b = -so, TH + .06; m.sweep([P(o['cx'] - hw, o['z0'], (a + b) / 2), P(o['cx'] + hw, o['z0'], (a + b) / 2)], UP, b - a, sh, 'frame', .035)
    if big:
        for x in (o['cx'] - hw + .32, o['cx'] + hw - .32): corbel(m, lambda u, f, z, x=x: P(x + u, z, -f), .17, [(.0, o['z0'] - sh / 2 + .01), (so - .05, o['z0'] - sh / 2 + .01), (so - .05, o['z0'] - sh / 2 - .10), (so - .11, o['z0'] - sh / 2 - .13), (so - .17, o['z0'] - sh / 2 - .20), (.10, o['z0'] - sh / 2 - .30), (.0, o['z0'] - sh / 2 - .33)], 'wood', .022)
    if glass: m.face([P(x, z, .1) for x, z in arch(o, -w + .08)], 'glass', 0, fw)
    for k in bars:
        if k[0] == 'v': x = o['cx'] + k[1]; m.sweep([P(x, o['z0'], .1), P(x, o['z2'] - .1, .1)], fw, .06, .07, 'frame', .014)
        else: m.sweep([P(o['cx'] - o['w'] / 2 + .08, k[1], .1), P(o['cx'] + o['w'] / 2 - .08, k[1], .1)], fw, .06, .065, 'frame', .014)
    return m.build(name)

def post():
    """가운데 기둥: 두 단으로 벌어진 머리와 발"""
    m = Mesh(); x, y = POST_X, -.075; m.sweep([(x, y, 0), (x, y, 2.98)], V((0, -1, 0)), .26, .22, 'wood', .032)
    def ring(L, col):          # L=(높이, 반폭, 반두께): 여러 높이의 사각 단면을 이어 붙임
        c = lambda i: [V((x + sx * L[i][1], y + sy * L[i][2], L[i][0])) for sx, sy in ((-1, -1), (1, -1), (1, 1), (-1, 1))]; S = [c(i) for i in range(len(L))]; m.face(S[0], col, -1, -UP); m.face(S[-1], col, 1, UP)
        for i in range(len(L) - 1):
            d = L[i][1] - L[i + 1][1]; sh = 1 if d > .004 else -1 if d < -.004 else 0
            for k in range(4): q = (k + 1) % 4; f = [S[i][k], S[i][q], S[i + 1][q], S[i + 1][k]]; o = sum(f, V((0, 0, 0))) / 4 - V((x, y, 0)); o.z = 0; m.face(f, col, sh, o.normalized() + UP * (1 if d > .004 else -1 if d < -.004 else 0) * .5)
    ring(((0, .215, .185), (.20, .215, .185), (.235, .19, .16), (.30, .178, .15), (.335, .145, .125)), 'wood'); ring(((2.60, .145, .125), (2.64, .175, .15), (2.72, .185, .16), (2.755, .215, .185), (2.87, .215, .185), (2.90, .195, .165)), 'wood'); return m.build('Shop_CenterPost')

def roof_frame():
    m = Mesh(11); T = lambda a, b, k: [a + (b - a) * i / k for i in range(k + 1)]; DK = .09
    for p, q in (((-HW - .02, TH / 2), (HW + .02, TH / 2)), ((-HW - .02, D - TH / 2), (HW + .02, D - TH / 2)), ((-HW + TH / 2, 0), (-HW + TH / 2, D)), ((HW - TH / 2, 0), (HW - TH / 2, D))): m.sweep([(*p, WALL_H + .09), (*q, WALL_H + .09)], UP, .3, .18, 'wood')
    tb = .22 / B; ta = .22 / (A - RL)     # 처마 들보: 처마 끝에서 조금 안쪽, 곡선을 따라감
    for sd, t, k in (('F', tb, 12), ('B', tb, 12), ('L', ta, 2), ('R', ta, 2)): m.sweep([under(sd, s, t, DK + .20) for s in T(.022, .978, k)], UP, .18, .17, 'wood', .025)
    m.sweep([V((x, YC, ridge(x) - DK - .13)) for x in T(-RL, RL, 10)], UP, .18, .22, 'wood')
    for sd in 'FB':
        for i in range(1, 8): s = i / 8; t_ = T(.015, .985, 6); m.sweep([under(sd, s, t, DK + .065) for t in t_], [nrm(sd, s, t) for t in t_], .13, .13, 'wood')
        for i in range(4):                # 엇갈린 살
            for q in (1, -1): a = .2 + .2 * i; f = [(a + q * .25 * j / 6, t) for j, t in enumerate(T(.07, .9, 6))]; f = [(s, t) for s, t in f if .02 < s < .98]; m.sweep([under(sd, s, t, DK + .165) for s, t in f], [nrm(sd, s, t) for s, t in f], .10, .08, 'deck', sh=1)
    for sd in 'LR':
        for s in (.25, .5, .75): t_ = T(.02, .93, 4); m.sweep([under(sd, s, t, DK + .065) for t in t_], [nrm(sd, s, t) for t in t_], .13, .13, 'wood')
    for sd, s in (('F', 0), ('F', 1), ('B', 0), ('B', 1)): m.sweep([surf(sd, s, t) - UP * (DK + .10) for t in T(.035, .985, 6)], UP, .16, .17, 'wood')
    for sd, y, o in (('F', .1, -1), ('B', D - .1, 1)):   # 벽과 솟은 처마 사이를 막는 판
        t = (OV + .1) / B; X = T(-HW + .1, HW - .1, 12); top = lambda x: under(sd, (x / (A + (RL - A) * t) + 1) / 2, t, DK).z + .05
        for a, b in zip(X, X[1:]):
            for yy, oo in ((y + .03 * o, o), (y - .03 * o, -o)): m.face([(a, yy, WALL_H + .1), (b, yy, WALL_H + .1), (b, yy, top(b)), (a, yy, top(a))], 'deck', 1, (0, oo, 0))
            m.face([(a, y - .03, top(a)), (b, y - .03, top(b)), (b, y + .03, top(b)), (a, y + .03, top(a))], 'deck', 1, UP)
    def bracket(o, d, big=True):          # 처마 받침대: 벽에 붙은 짧은 기둥 + 팔 + 버팀
        o, d = V(o), V(d); t = (OV - .43) / B if abs(d.y) > .5 else (OV - .43) / (A - RL); top = {(0, -1): 'F', (0, 1): 'B', (-1, 0): 'L', (1, 0): 'R'}[(round(d.x), round(d.y))]; s = (o.x / A + 1) / 2 if top in 'FB' else (o.y - YC) / (2 * B) + .5
        z = under(top, min(.98, max(.02, s)), t, DK + .28).z - .06; w = .18 if big else .15; lo = z - (.62 if big else .4); m.sweep([o + d * .07 + UP * lo, o + d * .07 + UP * (z + .05)], d, w, .16, 'wood', .025); m.sweep([o + d * -.02 + UP * z, o + d * .54 + UP * z], UP, w, .14, 'wood', .025)
        if big: m.sweep([o + d * .10 + UP * (lo + .1), o + d * .19 + UP * (lo + .32), o + d * .44 + UP * (z - .04)], [d, (d - UP).normalized(), -UP], w * .7, .09, 'wood')
    e = HW - .16
    for x in (-e, e): bracket((x, -.03, 0), (0, -1, 0)); bracket((x, D + .03, 0), (0, 1, 0))
    for y in (.16, D - .16): bracket((-HW - .03, y, 0), (-1, 0, 0)); bracket((HW + .03, y, 0), (1, 0, 0))
    for x in (-2.88, POST_X, 3.9): bracket((x, -.09 if x == POST_X else -.02, 0), (0, -1, 0), False)
    return m.build('Shop_RoofFrame')

def roof():
    m = Mesh(21); r = m.r; last = None
    def shing(a, b, c, d, N, col, th=.10, dip=.20):
        """a=왼쪽위 b=오른쪽위 c=오른쪽아래 d=왼쪽아래. 두툼한 너와 한 장: 단색 윗면 + 끝이 둥근 밝은 모서리 + 그늘진 두께"""
        w = c - d; ex = w.normalized(); dn = ((d - a) + (c - b)).normalized(); q = min(dip, w.length * .22); bv = .034; K = [(0, 1.), (.07, .52), (.22, .15), (.5, 0), (.78, .15), (.93, .52), (1, 1.)]; e = [a] + [d + w * u - dn * q * v for u, v in K] + [b]; ctr = (a + b + c + d) / 4; I = [a] + [p + (-ex if u > .5 else ex if u < .5 else V((0, 0, 0))) * bv * (.9 if 0 < i < 6 and i != 3 else .75) * (v > .1) - dn * bv * (.6 if v > .5 else 1) for i, (p, (u, v)) in enumerate(zip(e[1:-1], K))] + [b]; rim = [p - N * bv for p in e]; bot = [p - N * (th if 0 < i < len(e) - 1 else .012) for i, p in enumerate(e)]; n = len(e)
        I[0] = a + ex * bv * .7; I[-1] = b - ex * bv * .7; m.face(I, col, 0, N)
        for k in range(n - 1):
            o = (e[k] + e[k + 1]) / 2 - ctr; m.face([rim[k], rim[k + 1], I[k + 1], I[k]], col, 1, N * .6 + o.normalized()); m.face([bot[k], bot[k + 1], rim[k + 1], rim[k]], col, -1, o)
        m.face(bot, col, -2, -N)
    for sd, rows in (("F", 6), ("B", 6), ("L", 3), ("R", 3)):
        dt = 1 / rows
        for k in range(-1, rows):          # -1 = 처마 끝에 한 겹 더
            t0 = max(-.012, k * dt - .004) if k >= 0 else -.022; t1 = min(.995, t0 + dt * 1.42) if k >= 0 else dt * .7; tt = max(t0, 0); L = sum((surf(sd, (i + 1) / 12, tt) - surf(sd, i / 12, tt)).length for i in range(12)); c = max(1, round(L / 1.12)); ws = [r.uniform(.8, 1.2) for _ in range(c)]; tot = sum(ws); s = 0
            for w in ws:
                s0, s1 = s / tot, (s + w) / tot; s += w; g = .008 / max(L, .3); ta = max(-.012, t0 + (r.uniform(-.05, .02) * dt if k > 0 else 0)); hi, lo = (.09 if k == rows - 1 else .0), (.155 if k >= 0 else .075); N = nrm(sd, (s0 + s1) / 2, max(0, (ta + t1) / 2))
                last = r.choice([x for x in ROOFS if x != last]); at = lambda u, v: surf(sd, s0 + (s1 - s0) * u, max(-.022, ta) + (t1 - ta) * v)
                bow = max(0, max((at(u, v) - ((at(0, 0) * (1 - u) + at(1, 0) * u) * (1 - v) + (at(0, 1) * (1 - u) + at(1, 1) * u) * v)).dot(N) for u in (.2, .5, .8) for v in (.25, .5, .75))); hi += bow * .55; lo += bow * .8     # 볼록한 자리는 띄움
                a, b, c_, d = surf(sd, s0 + g, t1) + N * hi, surf(sd, s1 - g, t1) + N * hi, surf(sd, s1 - g, ta) + N * lo, surf(sd, s0 + g, ta) + N * lo; shing(a, b, c_, d, N, last, dip=.20 if k >= 0 else .05)
    for sd in 'FBLR':                      # 너와 밑의 판 (아래에서 올려다볼 때 보임)
        ns, nt = (16, 7) if sd in 'FB' else (4, 4); S_ = [i / ns for i in range(ns + 1)]; T_ = [i / nt * .999 for i in range(nt + 1)]; o = {'F': (0, -1, 0), 'B': (0, 1, 0), 'L': (-1, 0, 0), 'R': (1, 0, 0)}[sd]
        for i in range(ns):
            for j in range(nt): q = [(S_[i], T_[j]), (S_[i + 1], T_[j]), (S_[i + 1], T_[j + 1]), (S_[i], T_[j + 1])]; N = nrm(sd, (S_[i] + S_[i + 1]) / 2, (T_[j] + T_[j + 1]) / 2); m.face([surf(sd, *p) - UP * .085 for p in q], 'deck', 0, N); m.face([surf(sd, *p) - UP * .10 for p in q], 'deck', 0, -N)
            p, q = surf(sd, S_[i], 0), surf(sd, S_[i + 1], 0); m.face([p - UP * .10, q - UP * .10, q + UP * .03, p + UP * .03], 'wood', 0, o)
    def caps(path, da, db, w=.29):         # 용마루·귀마루를 덮는 꺾인 너와
        n = 60; pts = [path(i / n) for i in range(n + 1)]; ln = [0.]
        for i in range(n): ln.append(ln[-1] + (pts[i + 1] - pts[i]).length)
        def at(l): l = max(0, min(ln[-1], l)); i = next((i for i in range(n) if ln[i + 1] >= l), n - 1); return (i + (l - ln[i]) / max(1e-6, ln[i + 1] - ln[i])) / n
        c = max(2, round(ln[-1] / .62)); st = ln[-1] / c
        for i in range(c):
            f0, f1 = at(i * st - .03), at((i + 1) * st + .10); p0, p1 = path(f0), path(f1); ax = (p1 - p0).normalized(); fm = min(.98, max(.02, (f0 + f1) / 2)); u_ = (UP - ax * UP.dot(ax)).normalized(); col = ROOFS[1 + i % 3]; th = .06
            for dv in (da(fm), db(fm)):
                dv = (dv - ax * dv.dot(ax)).normalized(); N = ax.cross(dv).normalized(); N = N if N.dot(u_) > 0 else -N; lo, hi = .205, .15; K0, K1 = p0 + u_ * lo, p1 + u_ * hi; E0, E1 = p0 + dv * w + N * (lo - .03), p1 + dv * w + N * (hi - .03); top = [K0, E0, E1, K1]; m.face(top, col, 1, N); m.face([q - N * th for q in top], col, -2, -N)
                for a_, b_, o, sh in ((K0, E0, -ax, 0), (E0, E1, dv, -1), (E1, K1, ax, -1)): m.face([a_ - N * th, b_ - N * th, b_, a_], col, sh, o)
    h = .02
    for sd, sf, s0 in (('L', 'F', 0), ('R', 'F', 1), ('L', 'B', 0), ('R', 'B', 1)): e = h if s0 == 0 else 1 - h; ls = h if sf == 'F' else 1 - h; caps(lambda t: surf(sf, s0, t * .99), lambda t: surf(sf, e, t) - surf(sf, s0, t), lambda t: surf(sd, ls, t) - surf(sd, round(ls), t))
    pk = (HX + RL) / (2 * RL); top = lambda q: V((-RL + 2 * RL * q, YC, ridge(-RL + 2 * RL * q))); cl = lambda q: min(1, max(0, q))
    for a, b in ((-.012, pk), (1.012, pk)): caps(lambda q: top(a + (b - a) * q), lambda q: surf('F', cl(a + (b - a) * q), .97) - surf('F', cl(a + (b - a) * q), 1), lambda q: surf('B', cl(a + (b - a) * q), .97) - surf('B', cl(a + (b - a) * q), 1), .28)
    return m.build('Shop_Roof')

RAIL = (.84, .93)      # 허리 높이 나무 띠 (아래, 위). 띠 아래 회벽은 셰이더에서 더 진하게 (_LowHeight = 가운데)
def inside_trim():
    """가게와 침실 안쪽 벽의 바닥 몰딩, 허리 띠, 모서리 기둥. 문 자리는 비움"""
    m = Mesh(17); door = .69; I = HW - TH
    def run(a, b, inn, gaps=(), top=0):
        """a→b 벽을 따라 몰딩과 띠. inn=방 안쪽 방향, gaps=[(문 가운데까지 거리, 반폭)]"""
        a, b, inn = V((*a, 0)), V((*b, 0)), V((*inn, 0)); L = (b - a).length; d = (b - a) / L; u = [0.]
        for c, w in gaps: u += [c - w, c + w]
        for s, e in zip(u[::2], u[1::2] + [L]):
            for z0, z1, t, col, bev in (((WALL_H - .15, WALL_H + .01, .050, 'wood', .014),) if top else ((-.01, .15, .042, 'wood', .012), (RAIL[0], RAIL[1] - .02, .030, 'wood', .008), (RAIL[1] - .025, RAIL[1], .043, 'frame', .008))):
                c = a + d * ((s + e) / 2) + inn * ((t - .02) / 2) + UP * ((z0 + z1) / 2); q = abs(d.x) > .5; m.box(c, e - s if q else t + .02, t + .02 if q else e - s, z1 - z0, bev, col)
    def room(x0, x1, y0, y1, top, gaps):
        run((x0, y0), (x1, y0), (0, 1), gaps.get('front', ())); run((x0, y1), (x1, y1), (0, -1), gaps.get('back', ())); run((x0, y0), (x0, y1), (1, 0), gaps.get('left', ())); run((x1, y0), (x1, y1), (-1, 0), gaps.get('right', ()))
        for x, sx in ((x0, 1), (x1, -1)):
            for y, sy in ((y0, 1), (y1, -1)): m.box((x + sx * .06, y + sy * .06, top / 2), .16, .16, top + .02, .02, 'wood'); m.box((x + sx * .068, y + sy * .068, .09), .19, .19, .2, .018, 'wood', -1)
    room(-I, I, TH, D - TH, WALL_H, {'back': ((BACK_DOOR[0] + I, door),), 'right': ((BED_DOOR[0] - TH, door),)})
    run((-I, TH), (I, TH), (0, 1), top=1); run((-I, D - TH), (I, D - TH), (0, -1), top=1); run((-I, TH), (-I, D - TH), (1, 0), top=1); run((I, TH), (I, D - TH), (-1, 0), top=1)      # 천장 밑의 나무 띠
    room(HW, 9.5, 3.75, 9.25, 2.95, {'left': ((BED_DOOR[0] - 3.75, door),)}); return m.build('Shop_InsideTrim')

def parts():
    materials(); return [base(), walls(), window(COUNTER, 'Shop_Window_Counter', (.34, .13), False), window(DISPLAY, 'Shop_Window_Display', (.34, .13), True), post(), window(SIDE, 'Shop_Window_Side', (.16, .1), True, True, .13, (('v', 0), ('h', 1.5), ('h', 1.98))), roof_frame(), roof(), inside_trim()]
