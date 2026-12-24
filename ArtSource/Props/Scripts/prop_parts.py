# -*- coding: utf-8 -*-
# 가게 가구·소품과 아이템 (로우폴리). 색은 팔레트 그림 한 장, 면마다 단색
# 아이템 색 규칙: 가게가 갈색·베이지라서 아이템은 밝은 쇠·금·노랑 + 진한 포인트 색, 진열 받침은 짙은 청록 → 어디에 놓아도 묻히지 않게
# 좌표: 앞면(플레이어가 보는 쪽)이 -Y, z=0이 놓이는 바닥, 가로 가운데가 원점. 천장 등만 z=0이 매다는 자리. 단위 미터
import sys, os; sys.dont_write_bytecode = True
HERE = os.path.dirname(os.path.abspath(__file__)).replace('\\', '/'); SRC = os.path.normpath(HERE + '/..').replace('\\', '/')
sys.path[:0] = [HERE, os.path.normpath(HERE + '/../../Shop/Scripts'), os.path.normpath(HERE + '/../../Town/Scripts')]
from shop_parts import Mesh, UP, V, hex_rgb, SHADE
import bpy, bmesh, math
from shape_tools import *
PAL_PATH = SRC + '/Textures/Props_Palette.png'; ROWS = 32
PALETTE = [('wood', '#7D5739'), ('top', '#94653E'), ('panel', '#5F4229'), ('plinth', '#4A3322'), ('iron', '#3E3F47'), ('cloth', '#23505C'), ('trim', '#E0AC3E'), ('paper', '#F3E9CF'), ('red', '#B23A2E'), ('glow', '#FFD98A'),
           ('steel', '#E4EDF3'), ('steel2', '#A3B6C6'), ('gold', '#F0B437'), ('grip_red', '#A32B2B'), ('grip_blue', '#2D62B3'), ('wax', '#FFEDB0'), ('wick', '#3A2C26'), ('ribbon', '#D23B30'), ('rope1', '#F2CB72'), ('rope2', '#D9A347'), ('tie', '#2F8F6A'),
           ('anvil', '#4B515E'), ('anvil_top', '#7F8998'), ('bark', '#5E412B'), ('log', '#B98B5A'), ('haft', '#C08E57'), ('bow', '#E08A3C'), ('string', '#F6F1E4'),
           ('linen', '#EADFC6'), ('pillow', '#FBF4E3'), ('blanket', '#2F7482'), ('blanket2', '#F0E3C4')]
IDX = {k: i for i, (k, _) in enumerate(PALETTE)}
# 추가 색: 색표에서 비어 있던 오른쪽 세 칸(어둡게·보통·밝게)을 씀 → 먼저 만든 모델의 색 자리는 그대로
PALETTE2 = [('leather', '#D98E4A'), ('leather2', '#8A4B2C'), ('black', '#33313D'), ('black2', '#55525F'), ('crimson', '#E23B3B'), ('ember', '#FF7A2B'), ('flame', '#FFC73D'), ('ice', '#9FE6F5'), ('ice2', '#4FB7E0'), ('ice3', '#E3FAFF'), ('amethyst', '#8E4FC9'),
            ('amethyst2', '#C58BEF'), ('leaf', '#5FBF4A'), ('leaf2', '#2F8A3E'), ('mint', '#8FE0B0'), ('bone', '#F4E8C8'), ('bone2', '#D8C08E'), ('sky', '#4E9BE8'), ('navy', '#27408B'), ('rose', '#E86A8E'), ('bronze', '#D07F3A'), ('bronze2', '#9C5527'),
            ('white', '#FFFFFF'), ('fur', '#F7F1E6'), ('fur2', '#D9CDBB'), ('lime', '#B6E04A'), ('scale', '#2FA36B'), ('scale2', '#1E7A55'), ('jade', '#3CC9A0'), ('silver', '#C9D6E2'), ('plum', '#5B2A6E'), ('orange', '#F2922F')]
IDX2 = {k: i for i, (k, _) in enumerate(PALETTE2)}
def cell(c, sh): c = c.rstrip('*'); return ((sh + 2.5) / 8, (IDX[c] + .5) / ROWS) if c in IDX else ((max(-1, min(1, sh)) + 6.5) / 8, (IDX2[c] + .5) / ROWS)

def materials():
    W, H, c = 128, ROWS * 8, 8; px = [.5, .5, .5, 1.] * (W * H)
    for i, (_, h) in enumerate(PALETTE):
        for s in range(8):
            q = [min(1, x * SHADE[s if s < 5 else s - 4]) for x in hex_rgb(h if s < 5 else PALETTE2[i][1])] + [1.]
            for y in range(i * c, i * c + c):
                for x in range(s * 16, s * 16 + 16): k = (y * W + x) * 4; px[k:k + 4] = q
    im = bpy.data.images.new('Props_Palette', W, H, alpha=False); im.pixels = px; os.makedirs(os.path.dirname(PAL_PATH), exist_ok=True); im.filepath_raw = PAL_PATH; im.file_format = 'PNG'; im.save(); bpy.data.images.remove(im); img = bpy.data.images.load(PAL_PATH)
    def tex(m): t = m.node_tree.nodes.new('ShaderNodeTexImage'); t.image = img; t.interpolation = 'Closest'; t.location = (-320, 0); return t
    m = bpy.data.materials.new('Props_LowPoly'); m.use_nodes = True; b = m.node_tree.nodes['Principled BSDF']; b.inputs['Roughness'].default_value = .85; b.inputs['Specular IOR Level'].default_value = .15; m.node_tree.links.new(tex(m).outputs[0], b.inputs['Base Color'])
    m = bpy.data.materials.new('Props_Glow'); m.use_nodes = True; b = m.node_tree.nodes['Principled BSDF']; t = tex(m); m.node_tree.links.new(t.outputs[0], b.inputs['Base Color']); m.node_tree.links.new(t.outputs[0], b.inputs['Emission Color']); b.inputs['Emission Strength'].default_value = 1.
    # 카툰 느낌: 빛과 그늘이 두 단계로 딱 나뉘는 칠 + 뒤집은 껍데기로 그리는 윤곽선
    m = bpy.data.materials.new('Props_Toon'); m.use_nodes = True; nt = m.node_tree; o = nt.nodes['Material Output']; nt.nodes.remove(nt.nodes['Principled BSDF']); t = tex(m); d = nt.nodes.new('ShaderNodeBsdfToon'); d.inputs['Size'].default_value = .8; d.inputs['Smooth'].default_value = .04; e = nt.nodes.new('ShaderNodeEmission'); e.inputs[1].default_value = .42; a = nt.nodes.new('ShaderNodeAddShader')
    for p, q in ((t.outputs[0], d.inputs['Color']), (t.outputs[0], e.inputs[0]), (d.outputs[0], a.inputs[0]), (e.outputs[0], a.inputs[1]), (a.outputs[0], o.inputs[0])): nt.links.new(p, q)
    m = bpy.data.materials.new('Props_Glass'); m.use_nodes = True; nt = m.node_tree; o = nt.nodes['Material Output']; nt.nodes.remove(nt.nodes['Principled BSDF']); t = tex(m); e = nt.nodes.new('ShaderNodeEmission'); tr = nt.nodes.new('ShaderNodeBsdfTransparent'); x = nt.nodes.new('ShaderNodeMixShader'); x.inputs[0].default_value = .4
    for p, q in ((t.outputs[0], e.inputs[0]), (tr.outputs[0], x.inputs[1]), (e.outputs[0], x.inputs[2]), (x.outputs[0], o.inputs[0])): nt.links.new(p, q)
    m = bpy.data.materials.new('Props_Outline'); m.use_nodes = True; nt = m.node_tree; o = nt.nodes['Material Output']; nt.nodes.remove(nt.nodes['Principled BSDF']); g = nt.nodes.new('ShaderNodeNewGeometry'); e = nt.nodes.new('ShaderNodeEmission'); e.inputs[0].default_value = (.012, .008, .008, 1); tr = nt.nodes.new('ShaderNodeBsdfTransparent'); x = nt.nodes.new('ShaderNodeMixShader')
    for p, q in ((g.outputs['Backfacing'], x.inputs[0]), (e.outputs[0], x.inputs[1]), (tr.outputs[0], x.inputs[2]), (x.outputs[0], o.inputs[0])): nt.links.new(p, q)

SEE = [V((math.cos(t) * math.cos(e), math.sin(t) * math.cos(e), math.sin(e))) for e in (.1, .5, 1.0, 1.45, -.3) for t in [2 * PI * i / 14 + .07 for i in range(14)]]
def outward(bm):
    """바깥 여러 방향에서 봤을 때 뒷면이 더 많이 보이는 면을 뒤집음 (유니티에서 뚫려 보이는 일 막기)"""
    from mathutils.bvhtree import BVHTree
    bm.faces.ensure_lookup_table(); bm.normal_update(); T = BVHTree.FromBMesh(bm); n = {}
    for f in bm.faces:
        c = f.calc_center_median(); P = [c] + [c.lerp(v.co, .7) for v in f.verts[:3]]
        for d in SEE:
            k = f.normal.dot(d)
            if abs(k) < .08: continue
            for p in P: i = T.ray_cast(p + d * 6, -d, 12)[2]; i == f.index and n.__setitem__(i, n.get(i, 0) + (1 if k > 0 else -1))
    bmesh.ops.reverse_faces(bm, faces=[bm.faces[i] for i, v in n.items() if v < 0]); bm.normal_update()

class Prop(Mesh):
    def build(s, name):
        me = bpy.data.meshes.new(name); vs, fs, uv = [], [], []
        for f, (c, sh) in zip(s.f, s.c): fs.append(range(len(vs), len(vs) + len(f))); vs += f; uv += cell(c, sh) * len(f)
        me.from_pydata(vs, [], fs); me.uv_layers.new(name='UVMap').data.foreach_set('uv', uv); me.materials.append(bpy.data.materials['Props_LowPoly']); g = [c == 'glow' for c, _ in s.c]
        if any(g): me.materials.append(bpy.data.materials['Props_Glow'])
        if any(c[-1] == '*' for c, _ in s.c): me.materials.append(bpy.data.materials['Props_Glass']); g = [c[-1] == '*' for c, _ in s.c]      # 색 이름 끝의 * = 유리
        me.polygons.foreach_set('material_index', [int(q) for q in g]); bm = bmesh.new(); bm.from_mesh(me); bmesh.ops.remove_doubles(bm, verts=bm.verts, dist=1e-5); outward(bm); bm.to_mesh(me); bm.free(); me.shade_flat(); me.update(); return me
    def bar(s, x0, y0, z0, x1, y1, z1, col, bev=.015, sh=0): s.box(((x0 + x1) / 2, (y0 + y1) / 2, (z0 + z1) / 2), abs(x1 - x0), abs(y1 - y0), abs(z1 - z0), bev, col, sh)
    def lathe(s, prof, k, c=(0, 0, 0), rot=0., ax='z'):
        """prof=[(반지름, 높이, 색, 명암)]를 돌려 만든 각기둥. 색은 그 점에서 다음 점까지의 옆면"""
        c = V(c); A = {'z': (V((1, 0, 0)), V((0, 1, 0)), UP), 'x': (V((0, 1, 0)), UP, V((1, 0, 0)))}[ax]; P = lambda r, h, i: c + (A[0] * math.cos(rot + 2 * math.pi * i / k) + A[1] * math.sin(rot + 2 * math.pi * i / k)) * r + A[2] * h
        for (r0, h0, col, sh), (r1, h1, *_) in zip(prof, prof[1:]):
            for i in range(k):
                q = [P(r0, h0, i), P(r0, h0, i + 1), P(r1, h1, i + 1), P(r1, h1, i)]; q = [p for j, p in enumerate(q) if (p - q[j - 1]).length > 1e-6]
                if len(q) < 3: continue
                m = 2 * math.pi * (i + .5) / k + rot; o = (A[0] * math.cos(m) + A[1] * math.sin(m)) * (h1 - h0) + A[2] * (r0 - r1); s.face(q, col, sh + (1 if o.normalized().z > .5 else -1 if o.normalized().z < -.5 else 0), o)
    def plate(s, pts, y, t, col, sh=0):
        """세로로 선 판 (x,z 꼭짓점), 앞면이 y, 두께 t"""
        F = [V((x, y, z)) for x, z in pts]; B = [p + V((0, t, 0)) for p in F]; c = sum(F, V((0, 0, 0))) / len(F); s.face(F, col, sh, (0, -1, 0)); s.face(B, col, sh - 1, (0, 1, 0))
        for i in range(len(F)): j = (i + 1) % len(F); s.face([F[i], F[j], B[j], B[i]], col, sh - 1, (F[i] + F[j]) / 2 - c)

# ---------------------------------------------------------------- 가구·소품 (석고 레퍼런스 P16, P17: 안으로 꺾여 들어간 판, 굽 받침, 비스듬히 깎은 모서리)
def block(m, x, y, z0, z1, a, b, col, col2=None, bev=.02, sh=0):
    """아래가 넓은 굽 받침: 아래 반폭 a → 위 반폭 b"""
    S = lambda r, z: [(x + r, y + r, z), (x - r, y + r, z), (x - r, y - r, z), (x + r, y - r, z)]; hull(m, [S(a, z0), S(a - (a - b) * .7, z1 - bev), S(b - bev, z1)], col, None, col2 or col, sh)
def recess(m, x0, z0, x1, z1, y, rz=0, d=.030, s=.032, frame='wood', col='panel'):
    """안으로 들어간 판: 둘레가 비스듬히 꺾여 빛·그늘이 갈림. 앞(-Y)을 보고 y에 놓임. rz로 돌려 옆면에도 씀"""
    n = len(m.f); O, I = [[(x0 + e, z0 + e), (x1 - e, z0 + e), (x1 - e, z1 - e), (x0 + e, z1 - e)] for e in (0, s)]
    for i in range(4):
        j = (i + 1) % 4; q = [V((*O[i], 0)), V((*O[j], 0)), V((*I[j], -d)), V((*I[i], -d))]; e = q[1] - q[0]; w = V((-e.y, e.x, 0)).normalized() + UP; m.face(q, frame, lit(w, 0, .5), w)
    m.face([V((*p, -d)) for p in I], col, 0, UP); K = [(p[0] + (.016 if p[0] < (x0 + x1) / 2 else -.016), p[1] + (.016 if p[1] < (z0 + z1) / 2 else -.016)) for p in I]; chunk(m, K, -d - .002, -d + .010, col, .010); turn(m, n, rx=90, t=(0, y, 0)); turn(m, n, rz=rz)
def cabinet(m, W, D, H, bays, th=.09):
    """나무 가구 몸통: 세 쪽 상판 + 굽 달린 기둥 + 안으로 꺾여 들어간 판"""
    n = max(2, round(D / .34)); d = D / n; w, y = W / 2 - .05, D / 2 - .05; p = .13; t = H - th
    for i in range(n): m.bar(-W / 2, -D / 2 + d * i + .003, H - th, W / 2, -D / 2 + d * (i + 1) - .003, H, 'top', .022, (0, 1, 0)[i % 3])
    m.bar(-w + .06, -y + .06, .05, w - .06, y - .06, t, 'panel', .002); m.bar(-w - .012, -y - .012, .03, w + .012, y + .012, .13, 'wood', .020)
    for sx in (-1, 1):
        for sy in (-1, 1): x, q = sx * (w - p / 2), sy * (y - p / 2); m.bar(x - p / 2, q - p / 2, .10, x + p / 2, q + p / 2, t, 'wood', .016); block(m, sx * (w - p / 2 + .012), sy * (y - p / 2 + .012), 0, .17, p / 2 + .022, p / 2 + .010, 'top', None, .018)
    g = 2 * w - 2 * p; b = (g - .10 * (bays - 1)) / bays
    for rz in (0, 180):
        k = len(m.f); [recess(m, -w + p + (b + .10) * i, .13, -w + p + (b + .10) * i + b, t - .085, -y + .020) for i in range(bays)]; [m.bar(-w + p + b + (b + .10) * i, -y + .008, .12, -w + p + b + (b + .10) * i + .10, -y + .07, t, 'wood', .012) for i in range(bays - 1)]; m.bar(-w + p - .01, -y + .004, t - .095, w - p + .01, -y + .07, t, 'wood', .012); turn(m, k, rz=rz)
    for rz in (90, -90): k = len(m.f); u = y - p; recess(m, -u, .13, u, t - .085, -w + .020); m.bar(-u - .01, -w + .004, t - .095, u + .01, -w + .07, t, 'wood', .012); turn(m, k, rz=rz)
def counter():
    m = Prop(1); cabinet(m, 3.0, 1.0, 1.0, 3)
    for sx in (-1, 1):          # 모서리마다 각뿔로 깎은 쇠 장식
        for sy in (-1, 1): x, y = sx * 1.425, sy * .425; m.bar(x - .083, y - .083, .888, x + .083, y + .083, 1.004, 'iron', .014); S = lambda r, z: [(x + r, y + r, z), (x - r, y + r, z), (x - r, y - r, z), (x + r, y - r, z)]; hull(m, [S(.064, 1.002), S(.064, 1.006), S(.002, 1.030)], 'iron', None, 'iron', 1)
    return m.build('Prop_Counter')
def display():
    m = Prop(2); cabinet(m, 2.5, .7, 1.0, 3); z = 1.004
    for x in (-.8, 0, .8):      # 자리마다 앞뒤로 늘어뜨린 천: 테두리가 도드라진 뾰족한 자락
        a = .25; m.bar(x - a, -.372, z - .014, x + a, .372, z, 'cloth', .006)
        for s in (-1, 1): m.bar(x + s * (a - .034) - .010, -.366, z - .004, x + s * (a - .034) + .010, .366, z + .004, 'trim', .003)
        for rz in (0, 180):
            k = len(m.f); u = x if rz == 0 else -x; front(m, [(u - a, .730), (u, .590), (u + a, .730), (u + a, z), (u - a, z)], -.355, -.386, 'cloth', .008); e, f = .024, .046; O = [(u - a + e, z - .02), (u - a + e, .744), (u, .620), (u + a - e, .744), (u + a - e, z - .02)]; I = [(u - a + f, z - .02), (u - a + f, .757), (u, .648), (u + a - f, .757), (u + a - f, z - .02)]
            for i in range(4): front(m, [O[i], O[i + 1], I[i + 1], I[i]], -.38, -.393, 'trim', .003)
            turn(m, k, rz=rz)
    return m.build('Prop_DisplayStand')
def pad():
    m = Prop(3); S = lambda r: [(-r, -r), (r, -r), (r, r), (-r, r)]; dish(m, S(.3), [(0, 0, 'trim'), (0, .018, 'trim'), (.010, .028, 'trim'), (.030, .028, 'trim'), (.036, .018, 'cloth'), (.060, .036, 'cloth'), (.085, .040, 'cloth')]); return m.build('Prop_DisplayPad')
def lamp():
    """육각 등: 처마가 벌어진 지붕, 기둥 사이의 밝은 유리, 뾰족한 꼬리"""
    m = Prop(4); k = 6; R = lambda r, z: [(r * math.cos(2 * PI * i / k), r * math.sin(2 * PI * i / k), z) for i in range(k)]; hull(m, [R(.018, 0), R(.018, -.030), R(.034, -.036), R(.034, -.052), R(.050, -.062), R(.092, -.110), R(.205, -.182), R(.212, -.190), R(.206, -.212), R(.150, -.216)], 'iron', 'iron', 'iron')
    hull(m, [R(.128, -.214), R(.106, -.432)], 'glow'); hull(m, [R(.134, -.425), R(.150, -.432), R(.150, -.456), R(.110, -.476), R(.040, -.496), R(.034, -.504), R(.050, -.516), R(.0004, -.550)], 'iron', 'iron')
    for i in range(k): a = 2 * PI * i / k; d = V((math.cos(a), math.sin(a), 0)); m.sweep([d * .134 + UP * -.21, d * .112 + UP * -.44], d, .026, .024, 'iron', .005)
    for z, r in ((-.232, .124), (-.418, .110)): m.lathe([(r, z - .010, 'iron', 0), (r + .012, z - .010, 'iron', 0), (r + .012, z + .010, 'iron', 0), (r, z + .010, 'iron', 0)], k)
    return m.build('Prop_Lamp')
def chain():
    """사슬 한 마디(0.26 m): 둥근 고리 두 개가 엇갈림. 필요한 길이만큼 위로 이어 붙임"""
    m = Prop(5)
    for i, z in enumerate((.0675, .1975)):
        d = V((1, 0, 0)) if i else V((0, 1, 0)); n = UP.cross(d); P = [(math.cos(2 * PI * j / 10) * .030, math.sin(2 * PI * j / 10) * .030 + math.copysign(.038, math.sin(2 * PI * j / 10 + 1e-6))) for j in range(11)]; hull(m, [[d * (x * (1 + g / .030)) + UP * (z + y + g * (y / .068)) + n * h for g, h in ((-.009, 0), (0, .009), (.009, 0), (0, -.009))] for x, y in P], 'iron')
    return m.build('Prop_LampChain')
def calendar():
    m = Prop(6); w, h = .43, .38; m.bar(-w - .02, -.002, -h - .02, w + .02, .02, h + .02, 'panel', .004); m.bar(-w, -.015, -h, w, 0, h, 'paper', .003); m.bar(-w, -.0225, .29, w, 0, h, 'red', .004); f = .046
    for s in (-1, 1): m.bar(s * w, -.040, -h - .035, s * (w + f), .02, h + .035, 'top', .010); m.bar(s * (w - .006), -.048, -h - .058, s * (w + f + .010), .02, -h - .020, 'wood', .010); m.bar(s * (w - .006), -.048, h + .020, s * (w + f + .010), .02, h + .058, 'wood', .010)
    for z in (-h - f + .006, h - .006): m.bar(-w - .004, -.034, z, w + .004, .02, z + f, 'top', .010)
    for x in (-.26, .26): hull(m, [[(x + g_, -.020 + (.026 + g) * math.cos(2 * PI * i / 10), h + .062 + (.026 + g) * math.sin(2 * PI * i / 10)) for g, g_ in ((-.007, 0), (0, .007), (.007, 0), (0, -.007))] for i in range(11)], 'iron')
    return m.build('Prop_Calendar')

def anvil():
    """바닥에 바로 놓는 큰 모루: 두 단 굽, 잘록한 허리, 길게 뻗은 뿔. 뿔이 +X, 무기는 z=0.92 윗면에 놓임"""
    m = Prop(11); O = lambda z, x, y, c=.05: [(a, b, z) for a, b in ((x, -y + c), (x, y - c), (x - c, y), (-x + c, y), (-x, y - c), (-x, -y + c), (-x + c, -y), (x - c, -y))]
    hull(m, [O(0, .53, .34), O(.085, .53, .34), O(.125, .48, .30), O(.135, .42, .265), O(.195, .42, .265), O(.225, .385, .240), O(.235, .33, .215), O(.300, .27, .185), O(.390, .235, .165), O(.480, .250, .170), O(.560, .330, .190), O(.635, .440, .215), O(.690, .500, .235), O(.720, .510, .240)], 'anvil', 'anvil'); m.bar(-.53, -.25, .715, .50, .25, .92, 'anvil_top', .026)
    H = lambda x, y, z0, z1: [(x, -y * .55, z1), (x, y * .55, z1), (x, y, z1 - (z1 - z0) * .28), (x, y * .72, z0 + (z1 - z0) * .30), (x, 0, z0), (x, -y * .72, z0 + (z1 - z0) * .30), (x, -y, z1 - (z1 - z0) * .28)]; hull(m, [H(.44, .215, .640, .898), H(.56, .205, .665, .896), H(.70, .165, .705, .892), H(.84, .105, .765, .888), H(.94, .050, .820, .886), H(1.0, .0005, .8655, .866)], lambda i, j: 'anvil_top' if j in (0, 1, 6) else 'anvil')
    hull(m, [[(x, y, z) for y, z in ((-.17, z0), (.17, z0), (.17, .905), (-.17, .905))] for x, z0 in ((-.79, .820), (-.77, .800), (-.62, .770), (-.50, .700))], 'anvil_top', 'anvil_top'); return m.build('Prop_Anvil')
def barrel():
    """구석에 두는 나무통: 배가 부른 널과 쇠테 두 줄"""
    m = Prop(14); k = 12; R = lambda r, z, g: [((r if e else r - g) * math.cos(a), (r if e else r - g) * math.sin(a), z) for j in range(k) for e, a in ((1, 2 * PI * (j - .40) / k), (1, 2 * PI * (j + .40) / k), (0, 2 * PI * (j + .5) / k))]; hull(m, [R(.318, 0, .010), R(.350, .08, .012), R(.374, .22, .012), R(.350, .36, .012), R(.322, .44, .010)], lambda i, j: 'plinth' if j % 3 else ('bark', 'wood')[(j // 3) % 3 == 0], 'plinth'); m.lathe([(.316, .440, 'top', 0), (.270, .440, 'top', 0), (.266, .405, 'log', 0), (0, .405, 'log', 0)], 24)
    for z, r0, r1 in ((.062, .352, .362), (.318, .370, .358)): m.lathe([(r0 - .03, z, 'iron', 0), (r0, z, 'iron', 0), (r0 + .010, z + .012, 'iron', 0), (r1 + .010, z + .050, 'iron', 0), (r1, z + .062, 'iron', 0), (r1 - .03, z + .062, 'iron', 0)], 16)
    return m.build('Prop_Barrel')

# ---------------------------------------------------------------- 아이템 (눕힌 것은 X축으로 길게)
def blade(m, x0, x1, hw, th, z, leaf=0., n=4):
    """가운데가 솟은 날: 위쪽 절반은 밝게, 아래쪽 절반은 어둡게 칠해서 쇠로 읽히게"""
    X = [x0 + (x1 - x0) * i / n * .8 for i in range(n + 1)] + [x1]; W = [hw * (1 - .16 * i / n + leaf * math.sin(math.pi * i / n)) for i in range(n + 1)] + [0]
    for i in range(n + 1):
        a, b = X[i], X[i + 1]; p, q = W[i], W[i + 1]
        for sg, sh in ((1, 1), (-1, -1)):
            for t in (1, -1): f = [(a, 0, z + th * t), (b, 0, z + (th * t if q else 0)), (b, sg * q, z), (a, sg * p, z)]; m.face(f if q else f[:2] + f[3:], 'steel' if sg > 0 else 'steel2', 0, (0, sg * .3, t))
    m.face([(x0, hw, z), (x0, 0, z + th), (x0, -hw, z), (x0, 0, z - th)], 'steel', -1, (-1, 0, 0))
def sword():
    """기사 장검: 능선에서 밝은 면과 어두운 면이 갈리고, 날 뿌리는 경사면으로 시작함"""
    m = Prop(7); loft(m, [(0, 0, edged(.048, .008)), (.035, 0, edged(.046, .020)), (.36, 0, edged(.040, .018)), (.47, 0, None)], *STEEL)
    m.box((-.014, 0, 0), .036, .20, .052, .012, 'gold'); both(lambda s: m.box((-.012, s * .115, 0), .058, .050, .064, .015, 'gold', 1)); grip(m, .15, .026, 4, 'grip_red', 'gold'); knob(m, -.15, .046, 'gold'); return done(m, 'Sword')
def dagger():
    """기사 단검: 능선에서 갈리는 짧은 날, 끝이 동그란 휜 가드, 불룩한 손잡이"""
    m = Prop(8); loft(m, [(0, 0, edged(.040, .009)), (.022, 0, edged(.040, .020)), (.180, 0, edged(.031, .016)), (.270, 0, None)], *STEEL); limb(m, [(.018, .090, 0, .013), (.000, .058, 0, .015), (-.014, 0, 0, .024), (.000, -.058, 0, .015), (.018, -.090, 0, .013)], 'gold', 8); both(lambda s: ball(m, (.022, s * .098, 0), .021, 'gold', 8))
    tube(m, [(-.140, 0), (-.140, .021), (-.110, .026), (-.075, .032), (-.040, .024), (-.022, .020), (-.022, 0)], 8, 'grip_blue'); [band(m, x, r, .008, 'gold', 8) for x, r in ((-.112, .030), (-.052, .031))]; knob(m, -.136, .038, 'gold'); return done(m, 'Dagger')
def candles():
    """초 다섯 자루 묶음: 흘러내린 밀랍, 굽은 심지, 묶은 리본"""
    m = Prop(9); k = 8
    for i, (x, y, r, h) in enumerate(((.012, .050, .046, .335), (-.066, .012, .043, .275), (.076, .010, .042, .265), (.020, -.050, .040, .215), (-.050, -.066, .034, .165))):
        m.lathe([(0, 0, 'wax', -1), (r, 0, 'wax', -1), (r, h - .034, 'wax', 0), (r * 1.10, h - .026, 'wax', 1), (r * 1.10, h - .008, 'wax', 1), (r * .88, h, 'wax', 1), (r * .60, h - .001, 'wax', 1), (0, h - .012, 'wax', 0)], k, (x, y, 0), i * .5); limb(m, [(x, y, h - .014, .0065), (x + .003, y, h + .016, .0055), (x + .011, y - .002, h + .036, .004)], 'wick', 5)
        for a, L in ((-100, .085), (-55, .050), (-150, .062), (-15, .075), (-200, .045)): t = math.radians(a + 13 * i); c, s = math.cos(t), math.sin(t); q = lambda e, z, w: (x + c * (r + e), y + s * (r + e), z, w); limb(m, [q(.000, h - .010, .010), q(.002, h - .026 - L * .5, .0085), q(.003, h - .020 - L * .9, .011), q(.001, h - .034 - L * .9, .004)], 'wax', 5, sh=1, up=(c, s, 0))
    O = [(-.112, .036), (-.100, -.010), (-.070, -.098), (-.030, -.108), (.040, -.100), (.098, -.040), (.126, .010), (.112, .050), (.040, .102), (-.020, .100), (-.080, .062)]; hull(m, [[(x * g, y * g, z) for x, y in O] for z, g in ((.076, .96), (.076, 1.0), (.084, 1.03), (.118, 1.03), (.126, 1.0), (.126, .96))], 'ribbon'); bowknot(m, (.000, -.100, .102), 1.12, 'ribbon', 'grip_red', True); return done(m, 'Candles')
def rope():
    """꼬인 밧줄 네 바퀴 + 묶은 끈 셋 + 풀린 끝"""
    m = Prop(10); k, n = 6, 26
    def coil(R, z, r, ph):
        P = [[((R + r * (1 if j % 2 else .80) * math.cos(b)) * math.cos(t), (R + r * (1 if j % 2 else .80) * math.cos(b)) * math.sin(t), z + r * (1 if j % 2 else .80) * math.sin(b)) for j in range(k) for b in [2 * PI * j / k + ph + i * 2 * PI * 3 / n]] for i in range(n + 1) for t in [2 * PI * i / n]]; hull(m, P, lambda i, j: 'rope1' if j % 2 else 'rope2')
    for i, (z, R) in enumerate(((.034, .150), (.092, .157), (.150, .152), (.208, .144))): coil(R, z, .036, i * .5)
    for a in (-62, 58, 178):     # 묶은 끈
        a = math.radians(a); d = V((math.cos(a), math.sin(a), 0)); P = [d * x + UP * z for x, z in ((.15, -.004), (.108, .004), (.092, .030), (.090, .205), (.105, .246), (.148, .256), (.188, .244), (.202, .205), (.206, .030), (.190, .004), (.15, -.004))]; m.sweep(P, d.cross(UP), .014, .052, 'tie', .004, caps=False)
    Q = along([(.175, .020, .040), (.215, -.060, .036), (.240, -.130, .034), (.215, -.195, .034), (.150, -.225, .034), (.085, -.235, .034)], 3); L = len(Q); R = []
    for i, c in enumerate(Q): t = (Q[min(i + 1, L - 1)] - Q[max(i - 1, 0)]).normalized(); s = UP.cross(t).normalized(); u = t.cross(s); R.append([c + (s * math.cos(b) + u * math.sin(b)) * .034 * (1 if j % 2 else .80) for j in range(k) for b in [2 * PI * j / k + i * .55]])
    hull(m, R, lambda i, j: 'rope1' if j % 2 else 'rope2', 'rope2', 'wax'); return done(m, 'Rope')
def hammer():
    """손잡이 끝이 원점(돌아가는 축), 앞(-Y)으로 뻗음. 머리는 위아래로 길어서 내려치면 아래쪽 면이 닿음"""
    m = Prop(12); tube(m, [(0, 0), (0, .034), (.014, .044), (.040, .044), (.050, .037)], 8, 'gold'); wrap(m, .045, .350, .043, 8, 'grip_red', 'crimson', 8); tube(m, [(.345, .038), (.345, .050), (.353, .055), (.382, .055), (.390, .050), (.390, .036)], 8, 'gold'); tube(m, [(.38, .036), (.62, .033), (.80, .034), (1.0, .034)], 8, 'haft'); tube(m, [(.822, .034), (.822, .050), (.830, .056), (.866, .056), (.874, .050), (.874, .034)], 8, 'gold'); tube(m, [(1.0, .030), (1.116, .030), (1.126, .022), (1.126, 0)], 8, 'haft')
    O = lambda x, y, c: [(1.0 + a, b) for a, b in ((x, -y + c), (x, y - c), (x - c, y), (-x + c, y), (-x, y - c), (-x, -y + c), (-x + c, -y), (x - c, -y))]; hull(m, [[(a, b, z) for a, b in O(x, y, c)] for z, x, y, c in ((-.205, .072, .066, .022), (-.166, .116, .110, .034), (-.090, .116, .110, .034), (-.078, .104, .098, .030), (.078, .104, .098, .030), (.090, .116, .110, .034), (.166, .116, .110, .034), (.205, .072, .066, .022))], lambda i, j: 'anvil' if i == 3 else ('steel2', 'silver')[j % 2] if i in (0, 6) else 'steel2', 'silver', 'silver'); turn(m, 0, rz=-90); return m.build('Item_Hammer')
def bow():
    m = Prop(13)
    def L(s): rod(m, [(s * .05, .055), (s * .13, .030), (s * .22, -.030), (s * .30, -.052), (s * .352, -.020), (s * .350, .022), (s * .318, .030), (s * .306, .008)], (.026, .025, .024, .020, .017, .014, .010, .006), lambda i, j: ('bow', 'orange')[j % 2], 2, 7); [ringat(m, s * x, y, a, r, .024, 'gold') for x, y, a, r in ((.175, .002, s * -38, .032),)]; knot(m, s * .334, -.060); m.sweep([(s * .334, -.05, 0), (s * .334, -.085, 0)], UP, .012, .012, 'string')
    both(L); wrap(m, -.066, .066, .033, 5, 'tie', 'gold', 8, 0, .055); cord(m, .338, -.082); return done(m, 'Bow')
def quiver():
    """기사 화살통: 띠 세 줄, 모서리를 깎은 밑, 뒤로 넘긴 멜빵"""
    m = Prop(32); tube(m, [(-.31, 0), (-.31, .052), (-.292, .066), (-.27, .068), (.05, .084), (.05, .066), (-.02, .062), (-.02, 0)], 10, lambda i, j: 'wick' if i > 4 else 'grip_red'); [tubering(m, x, r, w, 'gold') for x, r, w in ((-.262, .071, .034), (-.105, .079, .030), (.030, .086, .038))]; arrows(m, -.0, FIVE, 'haft', ('white', 'jade')); strap(m, -.215, .045, .062, .010, 'panel'); return done(m, 'Quiver')
def shield():
    """기사 방패: 못 박은 테두리, 네 칸으로 나뉜 바닥, 모서리를 깎은 십자 띠, 가운데 쇠혹"""
    P = [(0, .262), (.100, .240), (.215, .238), (.222, .050), (.176, -.100), (.100, -.205), (0, -.288), (-.100, -.205), (-.176, -.100), (-.222, .050), (-.215, .238), (-.100, .240)]; m = Prop(33); dish(m, P, [(0, 0, 'steel2'), (0, .032, 'steel2'), (.008, .042, 'steel'), (.028, .042, 'steel2'), (.034, .026, 'panel')]); I = inset2(ccw2(P), .034); Y = .050; w = .026
    for sx in (1, -1):
        for sy in (1, -1): chunk(m, clip(clip(I, -sx, 0, 0), 0, -sy, -sy * Y), .020, .029, 'grip_blue' if sx * sy < 0 else 'pillow', .001)
    chunk(m, clip(clip(I, 1, 0, w), -1, 0, w), .024, .042, 'gold', .007); chunk(m, clip(clip(I, 0, 1, Y + w), 0, -1, w - Y), .024, .0425, 'gold', .007); boss(m, 0, Y, .040, .046, .044, 'steel', 10, 'steel2', 1.45, 8, 'gold'); Q = inset2(ccw2(P), .018); Q += [(a + b) / 2 for a, b in ((Q[i], Q[(i + 1) % 12]) for i in range(12) if (Q[(i + 1) % 12] - Q[i]).length > .115)]
    [stud(m, q.x, q.y, .040, .013, .011, 'gold') for q in Q]; return done(m, 'Shield')

# ---------------------------------------------------------------- 잠자기·외출
def bed():
    """머리맡이 -X, 앞(-Y)에서 올라감. 2.0 × 1.0, 머리판 높이 0.9. 둥근 공 기둥, 아치 머리판, 폭신한 베개와 접힌 담요"""
    m = Prop(21); X, Y = 1.0, .5; p = .05
    for sx, h in ((-1, .80), (1, .46)):
        for sy in (-1, 1): x, y = sx * (X - p), sy * (Y - p); m.bar(x - p, y - p, .08, x + p, y + p, h, 'wood', .014); block(m, x, y, 0, .15, p + .020, p + .010, 'top'); m.lathe([(0, h - .004, 'top', 0), (p * 1.15, h - .004, 'top', 0), (p * 1.15, h + .014, 'top', 0), (p * .6, h + .026, 'top', 0), (p * .6, h + .034, 'top', 0)], 8, (x, y, 0), PI / 8); ball(m, (x, y, h + .074), .054, 'top', 8)
        x = sx * (X - p); n = 5; w = (2 * Y - 4 * p) / n; A = lambda t: (.70 + .12 * (1 - (t / .40) ** 2)) if sx < 0 else .36
        for i in range(n): a = -Y + 2 * p + w * i + .004; b = a + w - .008; k = len(m.f); front(m, [(a, .20), (b, .20), (b, A(b)), (a, A(a))], .020, -.020, 'top', .007, (0, 1, 0, 1, 0)[i]); turn(m, k, rz=90); m.f[k:] = [[q + V((x, 0, 0)) for q in f] for f in m.f[k:]]
        P = [(-.41 + .82 * i / 6) for i in range(7)]; m.sweep([(x, t, A(t) + .02) for t in P], UP, .080, .060, 'wood', .014)
    for sy in (-1, 1): y = sy * (Y - p); m.bar(-X + 2 * p - .01, y - .03, .17, X - 2 * p + .01, y + .03, .33, 'wood', .016)
    m.bar(-X + .08, -Y + .07, .24, X - .08, Y - .07, .33, 'panel', .01); m.bar(-X + .105, -Y + .035, .33, X - .105, Y - .035, .53, 'linen', .045)
    B = lambda k, q, z: [(-.70 + .175 * k * a, .33 * q * b, z + .010 * e) for a, b, e in ((-1, -1, 1), (0, -.92, 0), (1, -1, 1), (1.04, 0, 0), (1, 1, 1), (0, .92, 0), (-1, 1, 1), (-1.04, 0, 0))]; hull(m, [B(.74, .84, .520), B(1.0, 1.0, .575), B(.94, .96, .610), B(.66, .74, .655), B(.24, .34, .672)], 'pillow', None, 'pillow', 1)      # 네 귀가 솟고 가운데가 부푼 베개
    # 담요: 양옆으로 늘어지고 머리 쪽은 두툼하게 접혀 밝은 안감이 보임
    def cover(x0, x1, g, col, low, n=1, wave=0.):
        prof = [(-Y - g - .018, low), (-Y - g - .004, .42), (-Y - g + .012, .505 + g * .3), (-Y + .055, .538 + g), (0, .550 + g), (Y - .055, .538 + g), (Y + g - .012, .505 + g * .3), (Y + g + .004, .42), (Y + g + .018, low)]; J = len(prof); xs = [x0 + (x1 - x0) * i / n for i in range(n + 1)]
        R = [[V((x, y + (math.copysign(.016, y) if wave and i % 2 and j in (0, 8) else 0), z + (wave if i % 2 and j in (0, 8) else 0))) for j, (y, z) in enumerate(prof)] for i, x in enumerate(xs)]
        for i, (r, q) in enumerate(zip(R, R[1:])):
            for j in range(J - 1): f = [r[j], q[j], q[j + 1], r[j + 1]]; N = (f[1] - f[0]).cross(f[3] - f[0]); o = (f[0] + f[2]) / 2 - V(((f[0].x + f[2].x) / 2, 0, .3)); N = N if N.dot(o) > 0 else -N; m.face(f, col, lit(N, 0, .12) if j not in (0, 1, 6, 7) else (0, -1)[i % 2], N)
        for r, d in ((R[0], -1), (R[-1], 1)):    # 끝 두께
            I = [V((q.x, q.y * .93, max(low, q.z - .040))) for q in r]; [m.face([r[j], r[j + 1], I[j + 1], I[j]], col, -1, (d, 0, 0)) for j in range(J - 1)]
    cover(-.17, .895, .012, 'blanket', .22, 6, .03); cover(-.42, -.13, .036, 'blanket2', .26); return m.build('Prop_Bed')
def casing(m, w, h, y0, y1, cw=.13):
    """벽 위에 덧댄 문틀 한쪽 면: 굽 달린 기둥 두 개 + 양끝이 튀어나온 두꺼운 윗보"""
    lo, hi = min(y0, y1), max(y0, y1); f = -1 if y1 < y0 else 1; e = .024 * f; a, b = min(y0, y1 + e), max(y0, y1 + e)
    for s in (-1, 1):
        x0, x1 = s * (w / 2 - .02), s * (w / 2 + cw); m.bar(x0, lo, .0, x1, hi, h + .01, 'top', .020); c = (x0 + x1) / 2; L = lambda r, z, t: [(c + r, lo - (t if f < 0 else 0), z), (c + r, hi + (t if f > 0 else 0), z), (c - r, hi + (t if f > 0 else 0), z), (c - r, lo - (t if f < 0 else 0), z)]; r = abs(x1 - x0) / 2; hull(m, [L(r + .028, 0, .042), L(r + .016, .200, .028), L(r + .002, .222, .008)], 'wood', None, 'wood')
    m.bar(-w / 2 - cw - .075, a - .008, h - .015, w / 2 + cw + .075, b + .008, h + .165, 'wood', .028)
def lining(m, w, h, y1, t=.035):
    """구멍 안쪽을 덮는 판과 문지방"""
    for s in (-1, 1): m.bar(s * (w / 2 - t), -.01, 0, s * (w / 2 + .005), y1 + .01, h, 'wood', .006, -1)
    m.bar(-w / 2, -.01, h - t, w / 2, y1 + .01, h + .005, 'wood', .006, -1); m.bar(-w / 2 + t, -.03, -.01, w / 2 - t, y1 + .03, .025, 'panel', .010)
def back_door():
    """y=0이 방 안쪽 벽면, 벽 두께 0.3은 +Y. 손잡이는 오른쪽. 모서리를 깎은 널, 못 박은 띠 경첩, 둥근 손잡이"""
    m = Prop(22); W, H = 1.1, 2.1; casing(m, W, H, .01, -.045); lining(m, W, H, .3); w, h, y = W / 2 - .04, H - .04, .03; n = 5; d = 2 * w / n
    for i in range(n): m.bar(-w + d * i + .002, y, .026, -w + d * (i + 1) - .002, y + .05, h, 'top', .016, (0, 1, 0, 1, 0)[i])
    m.bar(-w - .012, y + .02, .01, w + .012, y + .04, h + .012, 'plinth', .002)
    for z in (.42, 1.66):         # 쇠 경첩: 끝이 둥근 띠 + 못 + 축
        front(m, [(-w - .005, z - .050), (w * .28, z - .042), (w * .40, z - .030), (w * .45, z), (w * .40, z + .030), (w * .28, z + .042), (-w - .005, z + .050)], y + .004, y - .024, 'iron', .010)
        for x in (-w + .12, -w + .36, w * .28): k = len(m.f); stud(m, 0, 0, 0, .021, .016, 'steel2', 8); turn(m, k, rx=90, t=(x, y - .022, z))
        m.lathe([(0, -.080, 'iron', 0), (.024, -.080, 'iron', 0), (.024, -.028, 'iron', 0), (.018, -.026, 'plinth', 0), (.018, -.022, 'plinth', 0), (.024, -.020, 'iron', 0), (.024, .080, 'iron', 0), (0, .080, 'iron', 0)], 8, (-w + .010, y - .022, z), PI / 8)
    x, z = w - .12, 1.02; front(m, [(x - .050, z - .13), (x + .050, z - .13), (x + .050, z + .13), (x - .050, z + .13)], y + .005, y - .020, 'iron', .010); k = len(m.f); m.lathe([(.022, 0, 'trim', 0), (.022, .034, 'trim', 0), (.044, .046, 'trim', 0), (.052, .064, 'trim', 0), (.044, .084, 'trim', 0), (.022, .096, 'trim', 0), (0, .098, 'trim', 0)], 8, rot=PI / 8); turn(m, k, rx=90, t=(x, y - .018, z + .02)); return m.build('Prop_BackDoor')
def doorway():
    """가게와 침실 사이 문틀. y=0이 가게 쪽 벽면, y=0.3이 침실 쪽 벽면(돌이 튀어나와 있어 더 두껍게). 윗모서리에 버팀목"""
    m = Prop(23); W, H = 1.1, 2.2; casing(m, W, H, .01, -.045); casing(m, W, H, .29, .37); lining(m, W, H, .3)
    for s in (-1, 1): [front(m, [(s * (W / 2 - .02), H - .26), (s * (W / 2 - .02), H - .17), (s * (W / 2 - .19), H - .01), (s * (W / 2 - .28), H - .01)], y0 + .05, y0, 'wood', .012) for y0 in (-.030, .280)]
    return m.build('Prop_Doorway')

# ---------------------------------------------------------------- 제작
def workbench():
    """작업대 1.6 × 0.9, 상판 높이 0.9. 뒤쪽(+Y)에 연장을 거는 판이 1.38까지 올라감"""
    m = Prop(31); W, D, H = .8, .45, .9; n = 3; d = 2 * D / n
    for i in range(n): m.bar(-W, -D + d * i + .003, H - .095, W, -D + d * (i + 1) - .003, H, 'top', .022, (0, 1, 0)[i])
    for sx in (-1, 1):
        for sy in (-1, 1): x, y = sx * (W - .13), sy * (D - .11); m.bar(x - .065, y - .065, .08, x + .065, y + .065, H - .09, 'wood', .018); block(m, x, y, 0, .16, .095, .078, 'wood', None, .020)
        x = sx * (W - .13); [m.bar(x - .035, -D + .16, z, x + .035, D - .16, z + .1, 'wood', .012, -1) for z in (.18, H - .2)]
    for sy in (-1, 1): y = sy * (D - .11); m.bar(-W + .18, y - .03, H - .21, W - .18, y + .03, H - .08, 'wood', .014); m.bar(-W + .18, y - .03, .17, W - .18, y + .03, .27, 'wood', .014)
    for i in range(3): y = -D + .13 + .213 * i; m.bar(-W + .10, y + .004, .27, W - .10, y + .209, .310, 'top', .012, (0, -1, 0)[i])
    for i, (x0, x1, y0, y1) in enumerate(((-.58, .06, -.24, .02), (-.55, .02, -.20, .06), (-.60, -.02, -.22, .0))): m.bar(x0, y0, .312 + .05 * i, x1, y1, .358 + .05 * i, 'log', .012, (0, 1, 0)[i])
    S = [(.18, -.24), (.58, -.24), (.58, .16), (.18, .16)]; dish(m, S, [(0, .312, 'log'), (0, .390, 'log'), (.006, .396, 'panel'), (.006, .404, 'panel'), (0, .410, 'log'), (0, .500, 'log'), (.008, .508, 'log'), (.030, .508, 'log'), (.034, .500, 'plinth'), (.034, .350, 'plinth')])      # 두 단 나무 상자
    y = D - .06
    for sx in (-1, 1): m.bar(sx * .70 - .055, y - .045, H - .02, sx * .70 + .055, y + .045, 1.36, 'wood', .018); m.bar(sx * .70 - .062, y - .052, 1.24, sx * .70 + .062, y + .052, 1.27, 'plinth', .006)
    [m.bar(-.70, y - .02, z, .70, y + .02, z + .165, 'top', .014, i) for i, z in enumerate((.98, 1.15))]; f = y - .020
    T = [(-.52, 1.10)]; [T.extend([(-.52 + .040 * i + .032, 1.083 + .003 * i), (-.52 + .040 * i + .040, 1.103 + .003 * i)]) for i in range(10)]; front(m, T + [(-.112, 1.195), (-.52, 1.235)], f, f - .014, 'steel', .003, 0, 'white'); front(m, [(-.655, 1.09), (-.60, 1.065), (-.535, 1.085), (-.515, 1.13), (-.515, 1.21), (-.54, 1.255), (-.61, 1.265), (-.66, 1.23)], f, f - .034, 'grip_red', .010); front(m, [(-.620, 1.125), (-.565, 1.125), (-.565, 1.205), (-.620, 1.205)], f, f - .0355, 'panel', .001)      # 톱
    front(m, [(.085, .99), (.127, .99), (.122, 1.23), (.090, 1.23)], f, f - .034, 'haft', .009); front(m, [(.020, 1.205), (.190, 1.205), (.196, 1.225), (.190, 1.29), (.050, 1.295), (.006, 1.262)], f, f - .058, 'anvil_top', .012)      # 망치
    for x, h in ((.34, .12), (.46, .15)): front(m, [(x - .017, 1.18 - h), (x + .017, 1.195 - h), (x + .015, 1.18), (x - .015, 1.18)], f, f - .016, 'steel', .004); front(m, [(x - .018, 1.17), (x + .018, 1.17), (x + .027, 1.21), (x + .024, 1.295), (x - .024, 1.295), (x - .027, 1.21)], f, f - .038, 'grip_blue', .010)
    x, y = .50, -D; m.bar(x - .12, y + .02, H - .004, x + .12, y + .10, H + .10, 'anvil', .018); m.bar(x - .13, y - .085, H - .08, x + .13, y - .015, H + .10, 'anvil', .018); m.bar(x - .10, y - .02, H + .085, x + .10, y + .03, H + .108, 'steel2', .005); limb(m, [(x, y - .08, H - .005, .036), (x, y - .10, H - .005, .036), (x, y - .10, H - .005, .024), (x, y - .165, H - .005, .024)], 'steel2', 8); limb(m, [(x - .120, y - .150, H - .005, .011), (x + .120, y - .150, H - .005, .011)], 'steel2', 6); [ball(m, (x + s * .124, y - .150, H - .005), .020, 'steel2', 7) for s in (-1, 1)]      # 바이스
    m.bar(-.60, -.10, H, -.10, .04, H + .034, 'log', .012, 1); limb(m, [(-.46, -.34, H + .036, .018), (-.34, -.31, H + .036, .020), (-.12, -.25, H + .036, .022)], 'haft', 7); k = len(m.f); limb(m, [(0, -.085, 0, .046), (0, -.070, 0, .056), (0, .070, 0, .056), (0, .085, 0, .046)], 'top', 8); turn(m, k, rz=15, t=(-.44, -.335, H + .055)); [chunk(m, [(a, -.30), (a + .030, -.295), (a + .012, -.16), (a - .006, -.16)], H, H + .016, 'steel', .004) for a in (.10, .17)]; return m.build('Prop_Workbench')

FURNITURE = [counter, display, pad, lamp, chain, calendar, anvil, barrel, bed, back_door, doorway, workbench]; ITEMS = [sword, dagger, candles, rope, hammer, bow, quiver, shield]
def outline(me, t):
    """면을 뒤집은 껍데기를 t만큼 부풀린 윤곽선"""
    o = me.copy(); o.name = me.name + '_Outline'; bm = bmesh.new(); bm.from_mesh(me); bm.normal_update(); N = [sum((f.normal for f in v.link_faces), V((0, 0, 0))) for v in bm.verts]
    for v, n in zip(bm.verts, N): v.co += (n.normalized() if n.length > 1e-6 else V((0, 0, 0))) * t
    bmesh.ops.reverse_faces(bm, faces=bm.faces); bm.to_mesh(o); bm.free(); o.materials.clear(); o.materials.append(bpy.data.materials['Props_Outline']); [setattr(p, 'material_index', 0) for p in o.polygons]; return o
