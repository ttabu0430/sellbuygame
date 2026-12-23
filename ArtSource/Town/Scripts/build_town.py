# -*- coding: utf-8 -*-
# 골목 장면: 게임 골목의 배치(alley_layout.json)에 벽·문·창문·바닥 그림과 소품을 입힘
# layout()이 '어디에 무엇을 놓는지'의 표. 블렌더 장면과 게임(export_unity.py)이 같은 표를 씀
import sys, os, json; sys.dont_write_bytecode = True
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
from build_props import *
HOUSE = {'Cream': ('a', 1), 'Wheat': ('b', 2), 'Brown': ('a', 3), 'Taupe': ('b', 1), 'Sand': ('a', 2), 'Latte': ('b', 3)}  # 벽 색 → (1층 짜임, 위층 짜임). textures.py와 같음
WIN_S = {1: 1.12, 2: .96, 3: 1.06, 4: 1.1}; WIN_UP = .93  # 창문 크기, 위층 창문은 조금 작게
WIN_OUT = .12  # 1층 창문은 문틀 돌과 겹치지 않게 문 반대쪽으로 12 cm 더 뗌
GAME_AWN = {0: 2, 1: 3, 2: 1, 3: 4}  # 처음 게임에 있던 차양 색 순서 → 차양 번호
AWN_Y, SIGN_Y = 2.88, 3.78  # 차양·간판을 벽에 다는 높이

def yaw_dir(y): return {90: (1, 0), 0: (0, 1), 180: (0, -1), -90: (-1, 0)}[int(round(y))]

# ================================================================ 배치 정하기
CLASH = {2: ('Brown', 'Latte'), 3: ('Taupe',), 1: ('Sand',), 4: ('Wheat',)}  # 이 차양 옆에는 이 벽 색을 피함
def plan(L, seed=5):
    """집마다 벽 색·1층·문·창문을 고름: 이웃과 색이 겹치지 않고, 같은 조합이 두 번 나오지 않음"""
    rnd = random.Random(seed); snap = lambda v, o: round(round((v - o) / 3) * 3 + o, 1); body = {(round(l[1], 1), round(l[3], 1)): l[6] for l in L if l[0] == 'Body'}; side = {}
    for l in L:
        if l[0] in ('Door', 'Window', 'Window2', 'Awning', 'Sign'): d = yaw_dir(l[4]); b = (snap(l[1] - d[0] * 1.5, 9.5), snap(l[3] - d[1] * 1.5, -43.5)); side.setdefault((b, d), {}).setdefault(l[0], []).append(l)
    front = {}; [front.setdefault(b, []).append(d) for b, d in side]; look = {}; use = {c: 0 for c in HOUSE}; near = lambda b, r: [q for q in look if q != b and abs(q[0] - b[0]) <= r and abs(q[1] - b[1]) <= r]
    for b in sorted(body, key=lambda b: (b not in front, b[1], b[0])):
        aw = [GAME_AWN[a[8]] for d in front.get(b, []) for a in side[b, d].get('Awning', [])]
        def cost(c): return use[c] * 1.1 + sum((60 if abs(q[0] - b[0]) + abs(q[1] - b[1]) < 3.5 else 9) for q in near(b, 3.1) if look[q][0] == c) + sum(5 for q in near(b, 6.1) if look[q][0] == c) + sum(14 for a in aw if c in CLASH[a]) + rnd.random()
        c = min(HOUSE, key=cost); use[c] += 1; g = 'Plaster'
        if rnd.random() < .27 and not any(look[q][1] != 'Plaster' for q in near(b, 3.1)): g = rnd.choice(('Stone', 'Brick') if c != 'Brown' else ('Stone',))
        look[b] = (c, g)
    seen = set(); mods = {}; dn = {k: 0 for k in DOORS}
    for b, d in sorted(side, key=lambda k: (k[0][1], k[0][0])):
        nb = [mods[k] for k in mods if abs(k[0][0] - b[0]) <= 6.1 and abs(k[0][1] - b[1]) <= 6.1]; best = None
        for k in DOORS:
            for w in WINDOWS:
                for u in WINDOWS:
                    if (look[b], k, w, u) in seen: continue
                    s = dn[k] * 1.5 + sum((k == m[0]) * 4 + (w == m[1]) * 1.2 + (u == m[2]) * 1.2 for m in nb) + (w == 3) * 1.5 + rnd.random()
                    if best is None or s < best[0]: best = (s, k, w, u)
        _, k, w, u = best; seen.add((look[b], k, w, u)); mods[b, d] = (k, w, u); dn[k] += 1
    return body, side, look, mods

def layout(seed=5):
    """게임 좌표(x, 높이 y, z, 바라보는 방향 yaw)로 적은 배치표"""
    L = json.load(open(os.path.join(HERE, 'alley_layout.json'))); body, side, look, mods = plan(L, seed); xs, ys = [b[0] for b in body], [b[1] for b in body]; R = dict(houses=[], cards=[], props=[], floor=[])
    yaw = {(1, 0): 90, (0, 1): 0, (0, -1): 180, (-1, 0): -90}
    for b, H in body.items():
        S = []; fl = []
        for d in ((1, 0), (-1, 0), (0, 1), (0, -1)):  # 옆집보다 높거나 트인 쪽만 보임
            q = (round(b[0] + 3 * d[0], 1), round(b[1] + 3 * d[1], 1)); h = body.get(q, 0 if min(xs) <= q[0] <= max(xs) and min(ys) <= q[1] <= max(ys) else 99)
            if h < H: S.append((d, h))
        for d, _ in S:  # 벽 그림은 '문이 왼쪽' 기준이라, 문이 오른쪽인 면은 좌우로 뒤집음
            it = side.get((b, d))
            if ((it['Door'][0][1] - b[0]) * -d[1] + (it['Door'][0][3] - b[1]) * d[0] > 0 if it else round(b[0] + b[1]) % 2): fl.append(d)
        R['houses'].append(dict(x=b[0], z=b[1], h=H, color=look[b][0], ground=look[b][1], sides=[dict(dx=d[0], dz=d[1], start=h, flip=d in fl) for d, h in S]))
    for (b, d), it in side.items():
        k, w, u = mods[b, d]; on = lambda l: Vector((l[1] if d[0] == 0 else b[0] + d[0] * 1.5, l[3] if d[1] == 0 else b[1] + d[1] * 1.5)); q = on(it['Door'][0]); card = lambda slot, name, p, y, s: R['cards'].append(dict(slot=slot, name=name, x=p.x, y=y, z=p.y, yaw=yaw[d], scale=s))
        card('Door', DOORS[k], q, 0., 1.)
        for l in it.get('Window', []): p = on(l); card('Window', WINDOWS[w], p + (p - q).normalized() * WIN_OUT, l[2], WIN_S[w])
        for l in it.get('Window2', []): card('Window2', WINDOWS[u], on(l), l[2], WIN_S[u] * WIN_UP)
    n = 0; prop = lambda name, x, y, z, a: R['props'].append(dict(name=name, x=x, y=y, z=z, yaw=a))
    for name, x, y, z, a, sx, sy, sz, aw in L:
        if name == 'AlleyWall': prop(END_WALL, x, 0., z, 180); prop(CRATE, x - .85, 0., z - .82, 166)
        elif name in ('Awning', 'Sign'):
            d = yaw_dir(a)
            if name == 'Awning': prop(AWNINGS[GAME_AWN[aw]], x - d[0] * .45, AWN_Y, z - d[1] * .45, a)
            else: n += 1; prop(SIGNS[((int(x // 3) + 2 * int(z // 3) + n // 9) % 4) + 1], x - d[0] * .04, SIGN_Y, z - d[1] * .04, a)
    solid = set(body) | {(21.5, -7.5)}; grid = lambda v: [min(v) + 3 * i for i in range(round((max(v) - min(v)) / 3) + 1)]
    for cx in grid(xs):  # 빈 칸을 0.6 m씩 25개로 나눠, 벽에 닿는 줄은 대리석(1), 나머지는 벽돌(0)
        for cy in grid(ys):
            if (round(cx, 1), round(cy, 1)) in body: continue
            S = lambda i, j: (round(cx + 3 * i, 1), round(cy + 3 * j, 1)) in solid; g = ''
            for j in range(5):
                for i in range(5): e, f = (i == 4) - (i == 0), (j == 4) - (j == 0); g += '1' if (e and S(e, 0)) or (f and S(0, f)) or (e and f and S(e, f)) else '0'
            R['floor'].append(dict(x=cx, z=cy, marble=g))
    return R

# ================================================================ 재질과 판
def tmat(col, nrm=None, alpha=False, rough=.88):
    m = bpy.data.materials.get(col)
    if m: return m
    m = flat_mat(col, '#FFFFFF', rough); nt = m.node_tree; b = nt.nodes['Principled BSDF']; t = nt.nodes.new('ShaderNodeTexImage'); t.image = bpy.data.images.load(tex(col), check_existing=True); nt.links.new(t.outputs[0], b.inputs['Base Color'])
    if alpha: nt.links.new(t.outputs[1], b.inputs['Alpha'])
    q = nt.nodes.new('ShaderNodeTexImage'); q.image = bpy.data.images.load(tex(nrm or col + '_Normal'), check_existing=True); q.image.colorspace_settings.name = 'Non-Color'; k = nt.nodes.new('ShaderNodeNormalMap'); nt.links.new(q.outputs[0], k.inputs['Color']); nt.links.new(k.outputs[0], b.inputs['Normal']); return m
def wall1(g, c): return tmat('Wall_%s_1F' % g) if g in ('Stone', 'Brick') else tmat('Wall_%s_1F' % c, GROUND_NRM[HOUSE[c][0]])
def wall2(c): return tmat('Wall_%s_2F' % c, UPPER_NRM[HOUSE[c][1]])

class Cards:
    """이미지를 입힌 네모 판들을 재질별로 모아 메시 하나로 만듦"""
    def __init__(s): s.v = []; s.f = []; s.uv = []; s.m = []; s.mats = []
    def add(s, pts, uvs, mat):
        if mat not in s.mats: s.mats.append(mat)
        k = len(s.v); s.v += [tuple(p) for p in pts]; s.f.append((k, k + 1, k + 2, k + 3)); s.uv += uvs; s.m.append(s.mats.index(mat))
    def wall(s, c, r, w, z0, z1, mat, u0, v0, u1, v1): a, b = Vector(c) - r * w / 2, Vector(c) + r * w / 2; s.add([(a.x, a.y, z0), (b.x, b.y, z0), (b.x, b.y, z1), (a.x, a.y, z1)], [(u0, v0), (u1, v0), (u1, v1), (u0, v1)], mat)
    def obj(s, name, coll):
        me = bpy.data.meshes.new(name); me.from_pydata(s.v, [], s.f); uv = me.uv_layers.new(name='UVMap'); uv.data.foreach_set('uv', [x for q in s.uv for x in q]); [me.materials.append(m) for m in s.mats]; me.polygons.foreach_set('material_index', s.m); me.update(); o = bpy.data.objects.new(name, me); coll.objects.link(o); return o

def house(K, x, y, H, look, sides):
    """look=(색, 1층 종류). sides: [(방향, 가려진 높이, 좌우로 뒤집기)]. 3 m 칸 상자의 겉면만 만듦"""
    c, g = look
    for (dx, dy), h0, flip in sides:
        n = Vector((dx, dy, 0)); r = Vector((-dy, dx, 0)); p = Vector((x, y, 0)) + n * 1.5; a, b = (1, 0) if flip else (0, 1)
        if h0 < 3: K.wall(p, r, 3, h0, 3, wall1(g, c), a, h0 / 3, b, 1)
        if H > max(3, h0): z = max(3, h0); K.wall(p, r, 3, z, H, wall2(c), a, (z - 3) / 3, b, (H - 3) / 3)
    d = flat_mat('Eave_Wood', '#5E4229'); a = 1.6
    for dx, dy in ((1, 0), (-1, 0), (0, 1), (0, -1)): K.wall(Vector((x, y, 0)) + Vector((dx, dy, 0)) * a, Vector((-dy, dx, 0)), 3.2, H, H + .2, wall2(c), 0, .921, 1, .996)
    for z, s in ((H, -1), (H + .2, 1)): q = [(x - a, y - a, z), (x + a, y - a, z), (x + a, y + a, z), (x - a, y + a, z)]; K.add(q if s > 0 else q[::-1], [(0, 0)] * 4, d)

def deco(K, x, y, d, name, z=0., s=1., off=.018):
    """문·창문 판. (x,y)는 벽면 위 점, d는 바깥 방향"""
    door = name.startswith('Door'); n = Vector((*d, 0)); r = Vector((-d[1], d[0], 0)); p = Vector((x, y, 0)) + n * off; w, h = (1.6, 2.4) if door else (1.2 * s, 1.2 * s); K.wall(p, r, w, z if door else z - h / 2, z + h if door else z + h / 2, tmat(name, alpha=True), 0, 0, 1, 1)

def ground_cells(K, cells, z=0.):
    B, M = tmat('Floor_Brick', rough=.85), tmat('Floor_Marble', rough=.5); uv = lambda a, b: ((a - 8) / 3, (b + 45) / 3)
    for c in cells:
        for j in range(5):  # 같은 재료는 가로로 이어 붙여 면 수를 줄임
            i = 0; g = c['marble'][j * 5:j * 5 + 5]
            while i < 5:
                k = i
                while k < 4 and g[k + 1] == g[i]: k += 1
                x0, x1, y0, y1 = c['x'] - 1.5 + i * .6, c['x'] - 1.5 + (k + 1) * .6, c['z'] - 1.5 + j * .6, c['z'] - .9 + j * .6; K.add([(x0, y0, z), (x1, y0, z), (x1, y1, z), (x0, y1, z)], [uv(x0, y0), uv(x1, y0), uv(x1, y1), uv(x0, y1)], M if g[i] == '1' else B); i = k + 1

# ================================================================ 장면
def town_scene(R, seed=5):
    s = bpy.data.scenes.new('Town_Alley'); bpy.context.window.scene = s; root = s.collection; A, B, G = coll('Props', root), coll('Houses_And_Floor', root), coll('Lights_Cameras', root); setup(s, samples=96); sky(2.6, 'World_Alley'); sun(energy=2.0, coll=G, name='Sun_Alley')
    P = layout(seed); K, D, F = Cards(), Cards(), Cards(); fwd = lambda a: yaw_dir(a)
    for h in P['houses']: house(K, h['x'], h['z'], h['h'], (h['color'], h['ground']), [((q['dx'], q['dz']), q['start'], q['flip']) for q in h['sides']])
    for c in P['cards']: deco(D, c['x'], c['z'], fwd(c['yaw']), c['name'], c['y'], c['scale'], .026 if c['slot'] == 'Window' else .018)
    ground_cells(F, P['floor']); K.obj('Houses', B); D.obj('Doors_Windows', B); F.obj('Floor', B)
    for p in P['props']: put(p['name'], R[p['name']][0], T(p['x'], p['z'], p['y']) @ RZ(180 - p['yaw']), A)
    for nm, p, t in (('Cam_1_Entrance', (30.5, -22.5, 1.6), (24.5, -22.3, 1.9)), ('Cam_2_Alley', (24.35, -19.6, 1.6), (24.55, -12.5, 2.65)), ('Cam_3_Corner', (24.9, -13.5, 1.6), (17, -13.4, 2.0)), ('Cam_4_End', (22.9, -13.9, 1.6), (21.3, -9.6, 1.35)), ('Cam_5_Floor', (24.5, -21.4, 1.6), (24.5, -18.7, .15))): cam(p, t, 60, nm, G)
    s.camera = bpy.data.objects['Cam_2_Alley']; return P

ROW = [('Cream', 5.9, 1, 1, 4), ('Brown', 6.3, 3, 4, 1), ('Taupe', 5.5, 2, 2, 3), ('Wheat', 6.1, 5, 1, 2), ('Sand', 5.6, 4, 3, 4), ('Latte', 6.4, 6, 2, 1)]  # 색, 높이, 문, 1층 창, 2층 창
def row_scene():
    """집 6채를 나란히 세운 정면"""
    s = bpy.data.scenes.new('House_Row'); bpy.context.window.scene = s; root = s.collection; B, G = coll('Row_Houses', root), coll('Row_Lights_Cameras', root); setup(s, samples=96); sky(.8, 'World_Row'); sun((-.42, .62, -.66), 1.7, (1, .95, .87), 4, 'Sun_Row', G); K, D, F = Cards(), Cards(), Cards(); sol = set()
    for i, (c, H, k, w, u) in enumerate(ROW):
        x = 9.5 + 3 * i; m = -1 if i % 2 else 1; sol.add(x); house(K, x, -4.5, H, (c, 'Plaster'), [((0, -1), 0, m > 0), ((1, 0), 0, False), ((-1, 0), 0, False)]); deco(D, x + .6 * m, -6, (0, -1), DOORS[k]); deco(D, x - (.6 + WIN_OUT) * m, -6, (0, -1), WINDOWS[w], 1.4, WIN_S[w], .026)
        for e in (-.71, .71): deco(D, x + e, -6, (0, -1), WINDOWS[u], 4.5, WIN_S[u] * WIN_UP)
        label('Wall_' + c, (x, -6.15, H + .5), .27, coll=G)
    cells = []
    for i in range(-3, 9):
        for y in (-7.5, -10.5, -13.5): x = 9.5 + 3 * i; cells.append(dict(x=x, z=y, marble=''.join('1' if y == -7.5 and j == 4 and (x in sol or (q == 0 and x - 3 in sol) or (q == 4 and x + 3 in sol)) else '0' for j in range(5) for q in range(5))))
    ground_cells(F, cells); K.obj('Row_Walls', B); D.obj('Row_Doors_Windows', B); F.obj('Row_Floor', B); s.camera = cam((17, -27.5, 3.3), (17, -6, 3.05), 23.6, 'Cam_House_Row', G); return s

def parts_scene():
    """문 6종과 창문 4종 가까이"""
    s = bpy.data.scenes.new('Doors_And_Windows'); bpy.context.window.scene = s; root = s.collection; B, G = coll('Samples', root), coll('Sample_Lights_Cameras', root); setup(s, samples=96); world(strength=.62); sun((-.42, .62, -.66), 2.2, (1, .95, .87), 6, 'Sun_Samples', G); K = Cards(); cs = ['Cream', 'Taupe', 'Latte', 'Sand', 'Wheat', 'Brown']; W = 1.86; g = .12
    for i in range(6):
        x, z = (i % 3) * (W + g), -(i // 3) * 3.12; c = cs[i]; K.wall((x, 0, 0), Vector((1, 0, 0)), W, z, z + 2.58, wall1('Plaster', c), .046, 0, .575, 2.58 / 3); q = Cards(); deco(q, x, 0, (0, -1), DOORS[i + 1]); q.v = [(a, b, h + z) for a, b, h in q.v]; q.obj(DOORS[i + 1], B); label(DOORS[i + 1], (x, -.02, z - .2), .15, coll=G)
    for i in range(4):
        x, z = 3 * (W + g) + (i % 2) * (1.42 + g) - .2, -(i // 2) * 3.12; c = ('Wheat', 'Cream', 'Sand', 'Latte')[i]; K.wall((x, 0, 0), Vector((1, 0, 0)), 1.42, z + .5, z + 2.1, wall2(c), .035, 1.02 / 3, .465, 2.62 / 3); q = Cards(); deco(q, x, 0, (0, -1), WINDOWS[i + 1], z + 1.3, WIN_S[i + 1]); q.obj(WINDOWS[i + 1], B); label(WINDOWS[i + 1], (x, -.02, z + .3), .125, coll=G)
    K.obj('Sample_Walls', B); box('Sample_Backdrop', -4, .02, -5, 14, .1, 5, flat_mat('Backdrop', '#CFCAC2'), G); s.camera = cam((3.52, -30, -.4), (3.52, 0, -.4), 12.6, 'Cam_Doors_Windows', G); return s

def sky_light(v):
    """골목 하늘빛 세기: 블렌더 화면(간이 조명)에서 볼 땐 1.0, 사진 찍을 땐 2.6"""
    next(n for n in bpy.data.worlds['World_Alley'].node_tree.nodes if n.type == 'BACKGROUND' and not n.inputs[0].is_linked).inputs[1].default_value = v

def build_town():
    make_palette(); R = build(); row_scene(); parts_scene(); P = town_scene(R); show_colors(); bpy.context.window.scene = bpy.data.scenes['Town_Alley']; return P
