# -*- coding: utf-8 -*-
# 로우폴리 공용 도구: 팔레트(텍스처 1장 + 재질 1개), 깎은 돌, 휜 판자, 쇠 띠, 각진 관
# 모양은 (u=오른쪽, v=위, n=벽에서 튀어나오는 쪽)으로 만들고 WALL 행렬로 세움. 단위는 미터
import bpy, bmesh, math, random, os
from names import *
from mathutils import Matrix, Vector

# ---------------------------------------------------------------- 팔레트
PALETTE = [
    ('beam', '#AC7E47'), ('beam_d', '#83582F'), ('sign', '#A45F31'), ('sign_l', '#B5753F'), ('groove', '#4A2A19'), ('dark', '#2A201C'),
    ('iron', '#50423A'), ('iron_l', '#6F5C50'), ('copper', '#A8694C'),
    ('fb_blue', '#66809A'), ('fb_terra', '#D57F5B'), ('fb_red', '#BC4636'), ('fb_cream', '#EDDFBA'), ('fb_green', '#86A87C'), ('fb_ochre', '#DFA045'), ('fb_brown', '#8A5A31'),
    ('crate', '#786C4F'), ('crate_o', '#A96836'),
    ('st_och', '#AE9672'), ('st_tau', '#97846D'), ('st_red', '#A08A6C'), ('st_plum', '#8C7963'), ('st_org', '#AB9271'), ('plaster', '#C3AA83'),
    ('moss', '#6F8140'), ('moss_d', '#5A6A36'),
]
PIDX = {k: i for i, (k, _) in enumerate(PALETTE)}
SHADE = [0.66, 0.79, 0.88, 0.945, 1.0, 1.055, 1.115, 1.19]  # 4번이 기본색
MID, CELL, COLS, ROWS = 4, 16, 16, 16
OPT = {'flat': True}  # True면 면을 삼각형으로 쪼개지 않고 한 장으로 평평하게 (돌 배치·크기는 그대로)
PAL_IMG, PAL_MAT = PALETTE_NAME, PROPS_MAT

def hex_rgb(h): return [int(h[i:i + 2], 16) / 255 for i in (1, 3, 5)]
def hex_lin(h): return [x / 12.92 if x <= .04045 else ((x + .055) / 1.055) ** 2.4 for x in hex_rgb(h)]

def make_palette(write=False):
    """색표 그림(게임과 같은 파일)을 재질에 연결. PALETTE 색을 바꿨으면 write=True로 다시 저장"""
    W, H = COLS * CELL, ROWS * CELL; path = tex(PAL_IMG)
    old = bpy.data.images.get(PAL_IMG)
    if old: bpy.data.images.remove(old)
    img = bpy.data.images.new('palette_draft', W, H, alpha=False); px = [0.5, 0.5, 0.5, 1.0] * (W * H)
    for i, (_, h) in enumerate(PALETTE):
        base = hex_rgb(h); row = i // 2; c0 = (i % 2) * 8
        for s, f in enumerate(SHADE):
            t = (s - MID) * 0.012  # 밝은 면은 조금 따뜻하게, 어두운 면은 조금 차갑게
            col = [min(1, base[0] * f * (1 + t)), min(1, base[1] * f), min(1, base[2] * f * (1 - t))]
            for y in range(row * CELL, (row + 1) * CELL):
                for x in range((c0 + s) * CELL, (c0 + s + 1) * CELL): k = (y * W + x) * 4; px[k:k + 4] = col + [1.0]
    img.pixels = px
    if write or not os.path.exists(path): os.makedirs(os.path.dirname(path), exist_ok=True); img.filepath_raw = path; img.file_format = 'PNG'; img.save()
    bpy.data.images.remove(img); img = bpy.data.images.load(path, check_existing=True); img.name = PAL_IMG
    mat = bpy.data.materials.get(PAL_MAT) or bpy.data.materials.new(PAL_MAT); mat.use_nodes = True
    nt = mat.node_tree; nt.nodes.clear()
    out = nt.nodes.new('ShaderNodeOutputMaterial'); out.location = (300, 0)
    bs = nt.nodes.new('ShaderNodeBsdfPrincipled'); tx = nt.nodes.new('ShaderNodeTexImage'); tx.location = (-320, 0)
    tx.image = img; tx.interpolation = 'Closest'
    bs.inputs['Roughness'].default_value = .85; bs.inputs['Specular IOR Level'].default_value = .2
    nt.links.new(tx.outputs['Color'], bs.inputs['Base Color']); nt.links.new(bs.outputs['BSDF'], out.inputs['Surface'])
    return mat

def pal_uv(col, sh):
    i = PIDX[col]; s = max(0, min(7, MID + sh)); return (((i % 2) * 8 + s + .5) / COLS, (i // 2 + .5) / ROWS)

# ---------------------------------------------------------------- 메시 만들기
WALL = Matrix(((1, 0, 0, 0), (0, 0, -1, 0), (0, 1, 0, 0), (0, 0, 0, 1)))  # (u,v,n) → (x, -n, z=v): 앞면이 -Y
def T(x=0, y=0, z=0): return Matrix.Translation((x, y, z))
def RX(d): return Matrix.Rotation(math.radians(d), 4, 'X')
def RY(d): return Matrix.Rotation(math.radians(d), 4, 'Y')
def RZ(d): return Matrix.Rotation(math.radians(d), 4, 'Z')
def S(x=1, y=1, z=1): return Matrix.Diagonal((x, y, z, 1))
def frame(o, u, v, n):
    o, u, v, n = Vector(o), Vector(u), Vector(v), Vector(n)
    return Matrix(((u.x, v.x, n.x, o.x), (u.y, v.y, n.y, o.y), (u.z, v.z, n.z, o.z), (0, 0, 0, 1)))

class MB:
    def __init__(s): s.f = []; s.c = []; s.M = Matrix.Identity(4); s.st = []
    def push(s, M): s.st.append(s.M); s.M = s.M @ M; return s
    def pop(s): s.M = s.st.pop(); return s
    def face(s, pts, col, sh=0, out=None):
        """out을 주면 그 점의 반대쪽(바깥)을 보도록 면을 뒤집음"""
        q = [s.M @ Vector(p) for p in pts]
        if s.M.determinant() < 0: q.reverse()
        a = Vector((0, 0, 0))
        for i in range(1, len(q) - 1): a += (q[i] - q[0]).cross(q[i + 1] - q[0])
        if a.length < 1e-7: return
        if out is not None and a.dot(sum(q, Vector((0, 0, 0))) / len(q) - s.M @ Vector(out)) < 0: q.reverse()
        s.f.append([tuple(p) for p in q]); s.c.append((col, sh))
    def tris(s): return sum(len(f) - 2 for f in s.f)
    def mesh(s, name):
        me = bpy.data.meshes.new(name); vs = []; fs = []; k = 0
        for f in s.f: vs += f; fs.append(tuple(range(k, k + len(f)))); k += len(f)
        me.from_pydata(vs, [], fs); uv = me.uv_layers.new(name='UVMap'); data = []
        for f, (c, sh) in zip(s.f, s.c): data += list(pal_uv(c, sh)) * len(f)
        uv.data.foreach_set('uv', data); me.materials.append(bpy.data.materials[PAL_MAT])
        bm = bmesh.new(); bm.from_mesh(me); bmesh.ops.remove_doubles(bm, verts=bm.verts, dist=1e-4); bm.to_mesh(me); bm.free()
        me.shade_flat(); me.update(); return me

# ---------------------------------------------------------------- 기본 모양
def ccw(p):
    a = sum(p[i].x * p[(i + 1) % len(p)].y - p[(i + 1) % len(p)].x * p[i].y for i in range(len(p))); return p if a > 0 else p[::-1]

def inset(pts, d):
    n = len(pts); L = []; out = []
    for i in range(n):
        e = pts[(i + 1) % n] - pts[i]; e = e / max(e.length, 1e-6); L.append((pts[i] + Vector((-e.y, e.x)) * d, e))
    for i in range(n):
        p1, d1 = L[i - 1]; p2, d2 = L[i]; cr = d1.x * d2.y - d1.y * d2.x
        if abs(cr) < .08: q = (p2 + p1 + d1 * (pts[i] - pts[i - 1]).length) / 2
        else: q = p1 + d1 * (((p2 - p1).x * d2.y - (p2 - p1).y * d2.x) / cr)
        if (q - pts[i]).length > 3.2 * abs(d): q = pts[i] + (q - pts[i]).normalized() * 3.2 * abs(d)
        out.append(q)
    return out

def rect(u0, v0, u1, v1): return [(u0, v0), (u1, v0), (u1, v1), (u0, v1)]

def rough_outline(pts, rnd, jit=0., cut=0.):
    """외곽을 살짝 비틀고 귀퉁이를 잘라 손으로 깎은 느낌으로"""
    p = ccw([Vector(q[:2]) for q in pts])
    if jit: p = [q + Vector((rnd.uniform(-jit, jit), rnd.uniform(-jit, jit))) for q in p]
    if cut:
        q = []
        for i in range(len(p)):
            a, b, c = p[i - 1], p[i], p[(i + 1) % len(p)]; k = cut * rnd.uniform(.5, 1.4)
            q += [b + (a - b).normalized() * min(k, (a - b).length * .35), b + (c - b).normalized() * min(k, (c - b).length * .35)]
        p = q
    return p

def slab(mb, pts, n0, n1, col, sh=0, bev=.022, crown=.01, var=1, rnd=random, edge=1):
    """외곽(pts)을 n0→n1로 세우고, 모서리를 깎고, 앞면을 비스듬한 면 몇 개로 나눈 덩어리"""
    p = ccw([Vector(q[:2]) for q in pts]); n = len(p); bev = min(bev, (n1 - n0) * .8); top = inset(p, bev * rnd.uniform(.85, 1.15))
    zt = [n1 + rnd.uniform(-.3, .3) * bev for _ in p]; zb = [n1 - bev * rnd.uniform(.75, 1.2) for _ in p]; P = lambda q, z: (q.x, q.y, z)
    if OPT['flat']: zt, zb = [n1] * n, [n1 - bev] * n
    for i in range(n):  # 깎다가 뒤집힌 짧은 모서리는 한 점으로 모음
        j = (i + 1) % n
        if (top[j] - top[i]).dot(p[j] - p[i]) <= 1e-7: top[i] = top[j] = (top[i] + top[j]) / 2; zt[i] = zt[j]
    for i in range(n):
        j = (i + 1) % n
        mb.face([P(p[i], n0), P(p[j], n0), P(p[j], zb[j]), P(p[i], zb[i])], col, sh - 1)
        mb.face([P(p[i], zb[i]), P(p[j], zb[j]), P(top[j], zt[j]), P(top[i], zt[i])], col, sh + (((1 if (top[i] + top[j] - p[i] - p[j]).dot(Vector((.4, -1))) > 0 else -1) if rnd.random() < 2 else 0) if OPT['flat'] else edge if rnd.random() < .75 else 0))
    m = sum(top, Vector((0, 0))) / n; ext = max((q - m).length for q in top); c = m + Vector((rnd.uniform(-.3, .3), rnd.uniform(-.3, .3))) * ext * .6; zc = n1 + crown * rnd.uniform(.35, 1.0)
    E = [(top[i], (top[(i + 1) % n] - top[i])) for i in range(n) if (top[(i + 1) % n] - top[i]).length > 1e-6]; far = lambda q: min((e.x * (q.y - a.y) - e.y * (q.x - a.x)) / e.length for a, e in E); need = far(m) * .45
    for _ in range(12):  # 앞면 꼭짓점이 좁은 판 밖으로 나가지 않게 가운데로 당김
        if far(c) >= need: break
        c = c.lerp(m, .3)
    if OPT['flat']: [rnd.randint(-var, var) for _ in p]; mb.face([P(q, n1) for i, q in enumerate(top) if (q - top[i - 1]).length > 1e-6], col, sh); return
    for i in range(n): j = (i + 1) % n; mb.face([P(top[i], zt[i]), P(top[j], zt[j]), P(c, zc)], col, sh + rnd.randint(-var, var))

def beam(mb, a, b, hv, hn, col, sh=0, segs=3, bev=.014, wob=.008, nw=.004, skew=.6, var=1, rnd=random, hv2=None):
    """a→b를 잇는 휜 통나무 각재. 여덟모 단면이라 앞·뒤·옆이 모두 막혀 있음. a,b는 (u,v,n), hv/hn은 반폭/반두께"""
    a, b = Vector(a), Vector(b); ax = b - a; L = ax.length; ax = ax / L
    nn = Vector((0, 0, 1)); nn = (nn - ax * nn.dot(ax))
    if nn.length < .05: nn = Vector((0, 1, 0)); nn = nn - ax * nn.dot(ax)
    nn.normalize(); vv = nn.cross(ax); e = min(bev * 1.2, L * .2); R = []
    ts = [0, e / L] + [i / segs + rnd.uniform(-.2, .2) / segs for i in range(1, segs)] + [1 - e / L, 1]
    for i, t in enumerate(ts):
        end = i in (0, len(ts) - 1); h = hv + ((hv2 if hv2 is not None else hv) - hv) * t; k = bev if end else 0; inner = 1 < i < len(ts) - 2
        up, dn, fr, bk = h - k + rnd.uniform(-wob, wob), h - k + rnd.uniform(-wob, wob), hn - k + rnd.uniform(-nw, nw), hn - k + rnd.uniform(-nw, nw)
        B = min(bev, h * .5, hn * .7) * (.6 if end else 1); sk = rnd.uniform(-1, 1) * skew * h if inner else 0
        if OPT['flat']: fr = bk = hn - k; sk = 0
        c = a + ax * L * t
        q = [(up - B, fr), (up, fr - B), (up, -bk + B), (up - B, -bk), (-dn + B, -bk), (-dn, -bk + B), (-dn, fr - B), (-dn + B, fr)]
        R.append([c + vv * y + nn * z + ax * (sk * (1 if y > 0 else -1)) for y, z in q])
    tone = [1, 0, 0, -1, -1, -1, -1, 0]  # 윗모서리 밝게, 아래쪽 어둡게
    last = 0
    for i in range(len(R) - 1):
        A, C = R[i], R[i + 1]
        for j in range(8):
            jj = (j + 1) % 8; q = [A[j], C[j], C[jj], A[jj]]; s0 = sh + tone[j]
            if j in (7, 3) and 0 < i < len(R) - 2 and var:  # 넓은 앞뒤 면은 비스듬한 두 면으로
                k1, k2 = [rnd.randint(-1, 1) if var >= 1 else rnd.choice((0, 0, -1)) for _ in (0, 1)]
                if OPT['flat']: rnd.random(); mb.face(q, col, s0)
                elif rnd.random() < .5: mb.face([q[0], q[1], q[2]], col, sh + k1); mb.face([q[0], q[2], q[3]], col, sh + k2)
                else: mb.face([q[0], q[1], q[3]], col, sh + k1); mb.face([q[1], q[2], q[3]], col, sh + k2)
            else: mb.face(q, col, s0)
    mb.face(R[0], col, sh); mb.face(R[-1][::-1], col, sh)

def strap(mb, pts, w, t, col, sh=0, taper=1.0):
    """(u,v) 평면에서 휘는 쇠 띠. w=n방향 폭, t=두께"""
    P = [Vector(p) for p in pts]; n = len(P); R = []
    for i in range(n):
        d = (P[min(i + 1, n - 1)] - P[max(i - 1, 0)]).normalized(); s = Vector((-d.y, d.x)); k = 1 + (taper - 1) * i / (n - 1); a, b = t / 2 * k, w / 2 * k
        R.append([(P[i].x + s.x * x, P[i].y + s.y * x, z) for x, z in ((a, b), (a, -b), (-a, -b), (-a, b))])
    for i in range(n - 1):
        for j in range(4): jj = (j + 1) % 4; mb.face([R[i][j], R[i + 1][j], R[i + 1][jj], R[i][jj]], col, sh + (1, 0, -1, 0)[j] + (0 if OPT['flat'] else i % 2))
    mb.face(R[0], col, sh); mb.face(R[-1][::-1], col, sh)

def tube(mb, pts, r, col, sh=0, k=4, closed=False, rot=.785, hint=(0, 0, 1), var=0, rnd=random):
    """점들을 따라가는 각진 관 (봉, 사슬 고리, 창끝 장식)"""
    P = [Vector(p) for p in pts]; n = len(P); r = r if isinstance(r, (list, tuple)) else [r] * n; rings = []; prev = None
    for i in range(n):
        t = (P[(i + 1) % n] - P[i - 1]) if closed else (P[min(i + 1, n - 1)] - P[max(i - 1, 0)]); t.normalize(); h = Vector(hint) if prev is None else prev; x = h - t * h.dot(t)
        if x.length < .05: h = Vector((1, 0, 0)); x = h - t * h.dot(t)
        x.normalize(); prev = x; y = t.cross(x)
        rings.append([P[i] + (x * math.cos(rot + 2 * math.pi * j / k) + y * math.sin(rot + 2 * math.pi * j / k)) * r[i] for j in range(k)])
    for i in range(n if closed else n - 1):
        A, B = rings[i], rings[(i + 1) % n]
        for j in range(k):
            jj = (j + 1) % k; mid = (A[j] + A[jj]) / 2 - P[i]; mb.face([A[j], A[jj], B[jj], B[j]], col, sh + (1 if mid.y > r[i] * .35 else -1 if mid.y < -r[i] * .35 else 0) + ((rnd.randint(-var, var) if var else 0) * (not OPT['flat'])))
    if not closed: mb.face(rings[0][::-1], col, sh); mb.face(rings[-1], col, sh)

def stud(mb, u, v, n, r=.018, h=.012, col='copper', sh=0, k=6):
    ring = lambda q: [(u + q * math.cos(2 * math.pi * i / k + .3), v + q * math.sin(2 * math.pi * i / k + .3)) for i in range(k)]
    A, B = ring(r), ring(r * .55)
    for i in range(k): j = (i + 1) % k; mb.face([(*A[i], n), (*A[j], n), (*B[j], n + h), (*B[i], n + h)], col, sh + (1 if i < k / 2 else -1))
    mb.face([(*q, n + h) for q in B], col, sh + 1)

def facets(mb, u0, v0, u1, v1, n, col, sh=0, cell=.55, amp=.018, var=1, rnd=random):
    """큰 삼각 면으로 나뉜 흙벽"""
    nx, ny = max(1, round((u1 - u0) / cell)), max(1, round((v1 - v0) / cell)); du, dv = (u1 - u0) / nx, (v1 - v0) / ny; G = []
    for j in range(ny + 1):
        G.append([(u0 + du * (i + (rnd.uniform(-.3, .3) if 0 < i < nx else 0)), v0 + dv * (j + (rnd.uniform(-.3, .3) if 0 < j < ny else 0)), n + (rnd.uniform(0, amp) if 0 < i < nx and 0 < j < ny else 0)) for i in range(nx + 1)])
    for j in range(ny):
        for i in range(nx):
            a, b, c, d = G[j][i], G[j][i + 1], G[j + 1][i + 1], G[j + 1][i]
            for q in (([a, b, c], [a, c, d]) if rnd.random() < .5 else ([a, b, d], [b, c, d])): mb.face([(x, y, n) for x, y, _ in q] if OPT['flat'] else q, col, sh + rnd.randint(-var, var) * (not OPT['flat']))

def clip_line(poly, o, d):
    """볼록 다각형 안에 들어오는 직선 구간"""
    t0, t1 = -1e9, 1e9; p = ccw([Vector(q[:2]) for q in poly])
    for i in range(len(p)):
        a, e = p[i], p[(i + 1) % len(p)] - p[i]; nn = Vector((-e.y, e.x)); den = nn.dot(d); num = nn.dot(a - o)
        if abs(den) < 1e-9:
            if num > 0: return None
            continue
        t = num / den
        if den > 0: t0 = max(t0, t)
        else: t1 = min(t1, t)
    return (o + d * t0, o + d * t1) if t1 - t0 > .02 else None
