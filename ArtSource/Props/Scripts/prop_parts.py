# -*- coding: utf-8 -*-
# 가게 가구·소품과 아이템 (로우폴리). 색은 팔레트 그림 한 장, 면마다 단색
# 아이템 색 규칙: 가게가 갈색·베이지라서 아이템은 밝은 쇠·금·노랑 + 진한 포인트 색, 진열 받침은 짙은 청록 → 어디에 놓아도 묻히지 않게
# 좌표: 앞면(플레이어가 보는 쪽)이 -Y, z=0이 놓이는 바닥, 가로 가운데가 원점. 천장 등만 z=0이 매다는 자리. 단위 미터
import sys, os; sys.dont_write_bytecode = True
HERE = os.path.dirname(os.path.abspath(__file__)).replace('\\', '/'); SRC = os.path.normpath(HERE + '/..').replace('\\', '/')
sys.path[:0] = [HERE, os.path.normpath(HERE + '/../../Shop/Scripts'), os.path.normpath(HERE + '/../../Town/Scripts')]
from shop_parts import Mesh, UP, V, hex_rgb, SHADE
import bpy, bmesh, math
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
def cell(c, sh): return ((sh + 2.5) / 8, (IDX[c] + .5) / ROWS) if c in IDX else ((max(-1, min(1, sh)) + 6.5) / 8, (IDX2[c] + .5) / ROWS)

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
    m = bpy.data.materials.new('Props_Outline'); m.use_nodes = True; nt = m.node_tree; o = nt.nodes['Material Output']; nt.nodes.remove(nt.nodes['Principled BSDF']); g = nt.nodes.new('ShaderNodeNewGeometry'); e = nt.nodes.new('ShaderNodeEmission'); e.inputs[0].default_value = (.012, .008, .008, 1); tr = nt.nodes.new('ShaderNodeBsdfTransparent'); x = nt.nodes.new('ShaderNodeMixShader')
    for p, q in ((g.outputs['Backfacing'], x.inputs[0]), (e.outputs[0], x.inputs[1]), (tr.outputs[0], x.inputs[2]), (x.outputs[0], o.inputs[0])): nt.links.new(p, q)

class Prop(Mesh):
    def build(s, name):
        me = bpy.data.meshes.new(name); vs, fs, uv = [], [], []
        for f, (c, sh) in zip(s.f, s.c): fs.append(range(len(vs), len(vs) + len(f))); vs += f; uv += cell(c, sh) * len(f)
        me.from_pydata(vs, [], fs); me.uv_layers.new(name='UVMap').data.foreach_set('uv', uv); me.materials.append(bpy.data.materials['Props_LowPoly']); g = [c == 'glow' for c, _ in s.c]
        if any(g): me.materials.append(bpy.data.materials['Props_Glow'])
        me.polygons.foreach_set('material_index', [int(q) for q in g]); bm = bmesh.new(); bm.from_mesh(me); bmesh.ops.remove_doubles(bm, verts=bm.verts, dist=1e-5); bm.to_mesh(me); bm.free(); me.shade_flat(); me.update(); return me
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

# ---------------------------------------------------------------- 가구·소품
def cabinet(m, W, D, H, bays, th=.09):
    """나무 가구 몸통: 두꺼운 상판 + 기둥·가로대 + 안으로 들어간 판"""
    n = max(2, round(D / .34)); d = D / n; w, y = W / 2 - .06, D / 2 - .06
    for i in range(n): m.bar(-W / 2, -D / 2 + d * i + .003, H - th, W / 2, -D / 2 + d * (i + 1) - .003, H, 'top', .018, (0, 1, 0)[i % 3])
    m.bar(-w + .05, -y + .05, .02, w - .05, y - .05, H - th + .01, 'panel', .01); m.bar(-w - .02, -y - .02, 0, w + .02, y + .02, .09, 'plinth', .015)
    for i in range(bays + 1): x = -w + .065 + (2 * w - .13) * i / bays; [m.bar(x - .065, q - .035, .08, x + .065, q + .035, H - th, 'wood', .014) for q in (-y + .035, y - .035)]
    for z0, z1 in ((.09, .20), (H - th - .11, H - th)): [m.bar(-w + .01, q - .025, z0, w - .01, q + .025, z1, 'wood', .012) for q in (-y + .035, y - .035)]; [m.bar(q - .025, -y + .01, z0, q + .025, y - .01, z1, 'wood', .012) for q in (-w + .025, w - .025)]
def counter():
    m = Prop(1); cabinet(m, 3.0, 1.0, 1.0, 3)
    for x in (-1.5, 1.5):       # 상판 모서리의 쇠 장식
        s = 1 if x > 0 else -1; m.bar(x - s * .16, -.508, .902, x + s * .008, -.40, 1.004, 'iron', .012); m.bar(x - s * .16, .40, .902, x + s * .008, .508, 1.004, 'iron', .012)
    return m.build('Prop_Counter')
def display():
    m = Prop(2); cabinet(m, 2.5, .7, 1.0, 3)
    for x in (-.8, 0, .8):      # 자리마다 앞으로 늘어뜨린 천
        a, z = .25, 1.004; m.bar(x - a, -.36, z - .02, x + a, .33, z, 'cloth', .006); P = [(x - a, z), (x + a, z), (x + a, .72), (x, .60), (x - a, .72)]; m.plate(P, -.372, .014, 'cloth'); t = .035; Q = [(x - a, .72), (x, .60), (x + a, .72), (x + a, .72 + t), (x, .60 + t), (x - a, .72 + t)]
        for q in ([Q[0], Q[1], Q[4], Q[5]], [Q[1], Q[2], Q[3], Q[4]]): m.plate(q, -.378, .008, 'trim')
    return m.build('Prop_DisplayStand')
def pad():
    m = Prop(3); m.bar(-.3, -.3, 0, .3, .3, .022, 'trim', .008); m.bar(-.272, -.272, .012, .272, .272, .04, 'cloth', .012); return m.build('Prop_DisplayPad')
def lamp():
    m = Prop(4); k = 6; m.lathe([(0, -.0, 'iron', 0), (.022, -.0, 'iron', 0), (.022, -.09, 'iron', 0), (.06, -.10, 'iron', 1), (.19, -.20, 'iron', 0), (.19, -.225, 'iron', -1), (0, -.225, 'iron', -1)], k)
    m.lathe([(0, -.215, 'glow', 0), (.135, -.215, 'glow', 0), (.11, -.45, 'glow', 0), (0, -.45, 'glow', 0)], k); m.lathe([(0, -.44, 'iron', 1), (.145, -.44, 'iron', 1), (.145, -.475, 'iron', 0), (.05, -.50, 'iron', -1), (.02, -.54, 'iron', -1), (0, -.55, 'iron', -1)], k)
    for i in range(k): a = 2 * math.pi * i / k; d = V((math.cos(a), math.sin(a), 0)); m.sweep([d * .145 + UP * -.21, d * .12 + UP * -.455], d, .024, .024, 'iron')
    return m.build('Prop_Lamp')
def chain():
    """사슬 한 마디(0.26 m): 납작한 고리 두 개가 엇갈림. 필요한 길이만큼 위로 이어 붙임"""
    m = Prop(5)
    for i, z in enumerate((.05, .18)):
        d = V((1, 0, 0)) if i else V((0, 1, 0)); n = UP.cross(d); P = [d * x + UP * (z + y) for x, y in ((0, -.06), (.028, -.06), (.045, .018), (.028, .095), (-.028, .095), (-.045, .018), (-.028, -.06), (0, -.06))]; m.sweep(P, n, .016, .016, 'iron', caps=False)
    return m.build('Prop_LampChain')
def calendar():
    m = Prop(6); w, h = .43, .38; m.bar(-w - .03, -.005, -h - .03, w + .03, .02, h + .03, 'panel', .006); m.bar(-w, -.015, -h, w, 0, h, 'paper', .003); m.bar(-w, -.0225, .29, w, 0, h, 'red', .004); f = .035
    for a in ((-w - f, -h - f, w + f, -h), (-w - f, h, w + f, h + f), (-w - f, -h, -w, h), (w, -h, w + f, h)): m.bar(a[0], -.03, a[1], a[2], .02, a[3], 'top', .008)
    for x in (-.26, .26): m.bar(x - .012, -.04, .36, x + .012, -.01, .45, 'iron', .004)
    return m.build('Prop_Calendar')

def anvil():
    """바닥에 바로 놓는 큰 모루. 뿔이 +X, 무기는 z=0.92 윗면에 놓임"""
    m = Prop(11); m.box((0, 0, .10), 1.06, .68, .20, .05, 'anvil'); m.box((0, 0, .25), .78, .50, .14, .045, 'anvil'); m.box((0, 0, .44), .46, .34, .34, .03, 'anvil', -1); m.box((0, 0, .69), .98, .46, .26, .085, 'anvil'); m.box((0, 0, .86), 1.06, .50, .12, .02, 'anvil_top')
    m.box((-.64, 0, .845), .30, .34, .12, .022, 'anvil_top', -1); m.lathe([(0, 0, 'anvil', 0), (.17, 0, 'anvil', 0), (.15, .18, 'anvil', 0), (.095, .36, 'anvil', 0), (0, .52, 'anvil', 0)], 8, (.48, 0, .735), math.pi / 8, 'x'); return m.build('Prop_Anvil')
def barrel():
    """구석에 두는 나무통"""
    m = Prop(14); m.lathe([(0, 0, 'bark', 0), (.375, 0, 'bark', 0), (.345, .43, 'bark', 0), (.31, .44, 'log', 0), (0, .44, 'log', 0)], 10, rot=.3)
    for z, r0 in ((.07, .381), (.31, .364)): m.lathe([(r0 - .03, z, 'iron', 0), (r0, z, 'iron', 0), (r0 - .004, z + .055, 'iron', 0), (r0 - .03, z + .055, 'iron', 0)], 10, rot=.3)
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
    m = Prop(7); z = .032; blade(m, -.10, .40, .046, .017, z); m.box((-.115, 0, z), .045, .25, .055, .014, 'gold'); [m.box((-.115 + .012, s * .125, z), .055, .04, .062, .014, 'gold', 1) for s in (-1, 1)]
    m.lathe([(0, 0, 'grip_red', 0), (.026, 0, 'grip_red', 0), (.022, .07, 'grip_red', 0), (.026, .15, 'grip_red', 0), (0, .15, 'grip_red', 0)], 6, (-.285, 0, z), 0, 'x')
    for x in (-.25, -.205, -.16): m.lathe([(0, 0, 'gold', 0), (.029, 0, 'gold', 0), (.029, .012, 'gold', 0), (0, .012, 'gold', 0)], 6, (x, 0, z), 0, 'x')
    m.lathe([(0, 0, 'gold', 0), (.022, .0, 'gold', 0), (.038, .025, 'gold', 0), (.022, .055, 'gold', 0), (0, .055, 'gold', 0)], 6, (-.335, 0, z), 0, 'x'); return m.build('Item_Sword')
def dagger():
    m = Prop(8); z = .028; blade(m, -.03, .22, .034, .015, z, .35); m.box((-.042, 0, z), .034, .14, .048, .012, 'gold')
    m.lathe([(0, 0, 'grip_blue', 0), (.022, 0, 'grip_blue', 0), (.026, .05, 'grip_blue', 1), (.021, .11, 'grip_blue', 0), (0, .11, 'grip_blue', 0)], 6, (-.165, 0, z), 0, 'x'); m.lathe([(0, 0, 'gold', 0), (.018, 0, 'gold', 0), (.031, .02, 'gold', 0), (.018, .04, 'gold', 0), (0, .04, 'gold', 0)], 6, (-.2, 0, z), 0, 'x'); return m.build('Item_Dagger')
def candles():
    m = Prop(9); r = .036
    for i, (x, y, h) in enumerate(((0, 0, .30), (.072, .012, .24), (-.070, .020, .26), (.028, -.068, .21), (-.040, -.062, .25), (.0, .073, .23))):
        c = (x, y, 0); m.lathe([(0, 0, 'wax', -1), (r, 0, 'wax', -1), (r, h - .03, 'wax', 1), (r * .82, h, 'wax', 1), (0, h - .012, 'wax', 1)], 7, c, i * .5); m.lathe([(.007, h - .015, 'wick', 0), (.005, h + .028, 'wick', 0), (0, h + .03, 'wick', 0)], 4, c)
    R = .118; m.lathe([(R - .02, .085, 'ribbon', 0), (R, .085, 'ribbon', 0), (R, .135, 'ribbon', 0), (R - .02, .135, 'ribbon', 0)], 8, (0, 0, 0), math.pi / 8)
    y = -.125; m.plate([(0, .11), (.075, .16), (.085, .09)], y, .022, 'ribbon', 1); m.plate([(0, .11), (-.075, .16), (-.085, .09)], y, .022, 'ribbon', 1); m.plate([(0, .11), (.055, .03), (.02, .025)], y + .003, .016, 'ribbon'); m.plate([(0, .11), (-.055, .03), (-.02, .025)], y + .003, .016, 'ribbon'); m.box((0, y + .008, .11), .035, .036, .04, .01, 'ribbon', 1); return m.build('Item_Candles')
def rope():
    m = Prop(10); k, n = 6, 20
    def ring(R, z, r, ph):
        P = lambda i, j: V(((R + r * math.cos(2 * math.pi * j / k)) * math.cos(2 * math.pi * i / n), (R + r * math.cos(2 * math.pi * j / k)) * math.sin(2 * math.pi * i / n), z + r * math.sin(2 * math.pi * j / k)))
        for i in range(n):
            c = V((R * math.cos(2 * math.pi * (i + .5) / n), R * math.sin(2 * math.pi * (i + .5) / n), z))
            for j in range(k): q = [P(i, j), P(i + 1, j), P(i + 1, j + 1), P(i, j + 1)]; g = sum(q, V((0, 0, 0))) / 4; m.face(q, 'rope1' if (i + j + ph * 2) % 5 else 'rope2', 1 if j in (1,) else 0 if j in (0, 2) else -1, g - c)
    for z, R, ph in ((.036, .150, 0), (.098, .158, 1), (.160, .148, 2)): ring(R, z, .036, ph)
    for a in (math.radians(-90), math.radians(35), math.radians(155)):     # 묶은 끈
        d = V((math.cos(a), math.sin(a), 0)); P = [d * x + UP * z for x, z in ((.15, -.004), (.112, .006), (.098, .035), (.098, .165), (.115, .200), (.175, .205), (.204, .175), (.206, .035), (.188, .006), (.15, -.004))]; m.sweep(P, d.cross(UP), .012, .034, 'tie', caps=False)
    P = [V((.13, -.09, .19)), V((.20, -.13, .16)), V((.25, -.19, .07)), V((.27, -.25, .035))]; m.sweep(P, UP, .055, .055, 'rope1', .016); return m.build('Item_Rope')

def hammer():
    """손잡이 끝이 원점(돌아가는 축), 앞(-Y)으로 뻗음. 머리는 위아래로 길어서 내려치면 아래쪽 면이 닿음"""
    m = Prop(12); F = lambda a, b, w, h, c: m.sweep([(0, -a, 0), (0, -b, 0)], UP, w, h, c, .018); F(.0, 1.11, .062, .076, 'haft'); F(.04, .34, .078, .092, 'grip_red'); [F(y, y + .03, .090, .104, 'gold') for y in (.025, .33)]
    m.box((0, -1.0, 0), .21, .22, .28, .03, 'anvil'); [m.box((0, -1.0, s * .155), .25, .26, .10, .03, 'steel2', 1 if s > 0 else 0) for s in (-1, 1)]; return m.build('Item_Hammer')
def bow():
    m = Prop(13); z = .026
    for s in (-1, 1):
        m.sweep([(s * .05, .05, z), (s * .14, .044, z), (s * .25, .0, z)], UP, .046, .040, 'bow', .010); m.sweep([(s * .24, .005, z), (s * .335, -.066, z), (s * .385, -.122, z), (s * .425, -.128, z)], UP, .032, .030, 'bow', .007)
        m.sweep([(s * .235, .008, z), (s * .262, -.008, z)], UP, .056, .050, 'gold', .008); m.box((s * .428, -.128, z), .034, .040, .038, .008, 'gold'); m.sweep([(s * .065, .05, z), (s * .083, .049, z)], UP, .060, .052, 'gold', .008)
    m.sweep([(-.068, .05, z), (.068, .05, z)], UP, .054, .048, 'tie', .010); m.sweep([(-.40, -.124, z), (.40, -.124, z)], UP, .011, .011, 'string'); m.f = [[V((p.x * .86, p.y * .92 + .03, p.z)) for p in f] for f in m.f]; return m.build('Item_Bow')   # 진열 칸(간격 0.8 m)을 넘지 않는 길이

def quiver():
    """눕힌 화살통. 화살 깃이 +X"""
    m = Prop(32); z = .088; X = -.30
    m.lathe([(0, 0, 'grip_red', 0), (.050, 0, 'grip_red', 0), (.064, .03, 'grip_red', 0), (.084, .42, 'grip_red', 0), (.070, .42, 'gold', 0), (.066, .36, 'wick', 0), (0, .36, 'wick', 0)], 8, (X, 0, z), math.pi / 8, 'x')
    for x, r, w in ((.02, .068, .045), (.20, .077, .03), (.385, .087, .045)): m.lathe([(r - .02, x, 'gold', 0), (r, x, 'gold', 0), (r + .002, x + w, 'gold', 0), (r - .02, x + w, 'gold', 0)], 8, (X, 0, z), math.pi / 8, 'x')
    for i, (y, h, L) in enumerate(((0, .040, .345), (.036, .012, .300), (-.038, .014, .325), (.020, -.034, .290), (-.022, -.032, .315))):   # 화살 다섯 개
        a, b = V((.05, y * .8, z + h * .8)), V((L, y * 1.75, z + h * 1.5 + .004)); m.sweep([a, b], UP, .013, .013, 'haft'); d = (b - a).normalized(); s = d.cross(UP).normalized(); u = s.cross(d); c = ('pillow', 'tie', 'pillow', 'tie', 'pillow')[i]
        for n, sh in ((u, 1), (s, 0)): m.sweep([b - d * .105, b - d * .010], n, .056, .011, c, sh=sh)
    m.sweep([(-.24, -.055, z - .03), (-.20, -.125, .022), (-.05, -.165, .016), (.07, -.135, .022), (.11, -.075, z - .03)], UP, .032, .014, 'panel', .004); return m.build('Item_Quiver')
def shield():
    """눕힌 방패. 뾰족한 끝이 앞(-Y)"""
    m = Prop(33); P = [(-.215, .235), (0, .262), (.215, .235), (.222, .05), (.172, -.11), (.095, -.215), (0, -.285), (-.095, -.215), (-.172, -.11), (-.222, .05)]; n = len(P); R = lambda k, z: [V((x * k, .05 + (y - .05) * k, z)) for x, y in P]   # 십자 가운데(y=.05)로 모이게
    L = [(R(1, .0), 'steel2'), (R(1, .034), 'steel'), (R(.90, .048), 'steel2'), (R(.86, .038), None), (R(.45, .074), None), (R(0, .086), None)]; m.face(R(1, 0), 'panel', -1, (0, 0, -1))
    for (a, c, *_), (b, _c) in zip(L, L[1:]):
        for i in range(n):
            j = (i + 1) % n; q = [a[i], a[j], b[j], b[i]][:3 if (b[i] - b[j]).length < 1e-6 else 4]; g = sum(q, V((0, 0, 0))) / len(q); m.face(q, c or ('grip_blue' if g.x * (g.y - .05) < 0 else 'pillow'), 0 if c else 1 if g.y > .05 else 0, V((g.x, g.y, .02 if a[i].z == 0 else 1)))
    m.sweep([(0, .236, .046), (0, .140, .081), (0, -.098, .081), (0, -.242, .046)], UP, .042, .026, 'gold', .004); m.sweep([(-.194, .05, .046), (-.098, .05, .080), (.098, .05, .080), (.194, .05, .046)], UP, .042, .026, 'gold', .004)
    m.lathe([(.060, .075, 'steel2', 0), (.060, .100, 'steel2', 0), (.040, .122, 'steel', 0), (.0, .130, 'steel', 0)], 8, (0, .05, 0), math.pi / 8)
    for i in (0, 2, 4, 5, 7, 8): x, y = P[i]; m.box((x * .945, .05 + (y - .05) * .945, .046), .026, .026, .018, .005, 'gold', 1)
    return m.build('Item_Shield')

# ---------------------------------------------------------------- 잠자기·외출
def bed():
    """머리맡이 -X, 앞(-Y)에서 올라감. 2.0 × 1.0, 머리판 높이 0.9"""
    m = Prop(21); X, Y = 1.0, .5; p = .05
    for sx, h in ((-1, .84), (1, .54)):          # 기둥과 머리판·발판
        for sy in (-1, 1): x, y = sx * (X - p), sy * (Y - p); m.bar(x - p, y - p, 0, x + p, y + p, h, 'wood', .014); m.bar(x - p - .0, y - p - .0, h - .005, x + p + .0, y + p + .0, h + .06, 'top', .022)
        x = sx * (X - p); n = 4; w = (2 * Y - 4 * p) / n
        for i in range(n): m.bar(x - .022, -Y + 2 * p + w * i + .004, .20, x + .022, -Y + 2 * p + w * (i + 1) - .004, h - .10, 'top', .008, (0, 1, 0, -1)[i])
        m.bar(x - .038, -Y + 2 * p - .01, h - .13, x + .038, Y - 2 * p + .01, h - .02, 'wood', .014)
    for sy in (-1, 1): y = sy * (Y - p); m.bar(-X + 2 * p - .01, y - .03, .17, X - 2 * p + .01, y + .03, .35, 'wood', .014)
    m.bar(-X + .08, -Y + .07, .24, X - .08, Y - .07, .33, 'panel', .01); m.bar(-X + .105, -Y + .035, .33, X - .105, Y - .035, .53, 'linen', .045)
    # 베개: 가운데가 부푼 모양
    cx, a, b = -.68, .17, .32; G = lambda k, z: [V((cx + sx * a * k, sy * b * k2, z)) for sx, sy, k2 in ((-1, -1, k), (1, -1, k), (1, 1, k), (-1, 1, k))]; L = [G(.80, .515), G(1.0, .575), G(.92, .625), G(.55, .665)]
    for i, (q, r) in enumerate(zip(L, L[1:])):
        for j in range(4): k = (j + 1) % 4; m.face([q[j], q[k], r[k], r[j]], 'pillow', (-1, 0, 1)[i] - (1 if j == 0 and i < 2 else 0), (q[j] + q[k]) / 2 - V((cx, 0, .56)))
    m.face(L[-1], 'pillow', 1, UP)
    # 담요: 양옆으로 늘어지고 머리 쪽은 접어서 밝은 안감이 보임
    def cover(x0, x1, g, col, low, n=1, wave=0.):
        prof = [(-Y - g, low), (-Y - g + .004, .50 + g * .3), (-Y + .055, .535 + g), (Y - .055, .535 + g), (Y + g * .2 - .012, .50 + g * .3), (Y - .012, low)]; xs = [x0 + (x1 - x0) * i / n for i in range(n + 1)]
        R = [[V((x, y, z + (wave if i % 2 and j in (0, 5) else 0) + (.012 if n > 1 and 0 < i < n and j in (2, 3) else 0))) for j, (y, z) in enumerate(prof)] for i, x in enumerate(xs)]
        for r, q in zip(R, R[1:]):
            for j in range(5): m.face([r[j], q[j], q[j + 1], r[j + 1]], col, (0, 0, 1, 0, 0)[j], ((0, -1, .2), (0, -1, 1), (0, 0, 1), (0, 1, 1), (0, 1, .2))[j])
        for r, d in ((R[0], -1), (R[-1], 1)):    # 끝 두께
            I = [V((q.x, q.y * .94, max(low, q.z - .035))) for q in r]
            for j in range(5): m.face([r[j], r[j + 1], I[j + 1], I[j]], col, -1, (d, 0, 0))
    cover(-.17, .895, .012, 'blanket', .24, 4, .03); cover(-.40, -.14, .028, 'blanket2', .27)
    return m.build('Prop_Bed')
def casing(m, w, h, y0, y1, cw=.13):
    """벽 위에 덧댄 문틀 한쪽 면: 기둥 두 개 + 양끝이 조금 튀어나온 윗보 + 굽"""
    lo, hi = min(y0, y1), max(y0, y1); f = -1 if y1 < y0 else 1; e = .018 * f; a, b = min(y0, y1 + e), max(y0, y1 + e)
    for s in (-1, 1): x0, x1 = s * (w / 2 - .02), s * (w / 2 + cw); m.bar(x0, lo, .0, x1, hi, h + .01, 'top', .014); m.bar(s * (w / 2 - .021), a, 0, s * (w / 2 + cw + .02), b, .20, 'wood', .014)
    m.bar(-w / 2 - cw - .06, a, h - .02, w / 2 + cw + .06, b, h + .15, 'wood', .02)
def lining(m, w, h, y1, t=.035):
    """구멍 안쪽을 덮는 판과 문지방"""
    for s in (-1, 1): m.bar(s * (w / 2 - t), -.01, 0, s * (w / 2 + .005), y1 + .01, h, 'wood', .006, -1)
    m.bar(-w / 2, -.01, h - t, w / 2, y1 + .01, h + .005, 'wood', .006, -1); m.bar(-w / 2 + t, -.03, -.01, w / 2 - t, y1 + .03, .02, 'panel', .008)
def back_door():
    """y=0이 방 안쪽 벽면, 벽 두께 0.3은 +Y. 손잡이는 오른쪽"""
    m = Prop(22); W, H = 1.1, 2.1; casing(m, W, H, .01, -.045); lining(m, W, H, .3); w, h, y = W / 2 - .04, H - .04, .03; n = 4; d = 2 * w / n
    for i in range(n): m.bar(-w + d * i + .003, y, .024, -w + d * (i + 1) - .003, y + .05, h, 'top', .010, (-1, 0, -1, 0)[i])
    m.bar(-w - .012, y + .02, .01, w + .012, y + .04, h + .012, 'plinth', .002)
    for z in (.38, 1.70):         # 가로대와 쇠 경첩
        m.bar(-w + .01, y - .022, z - .075, w - .01, y + .01, z + .075, 'wood', .010); m.bar(-w - .01, y - .038, z - .032, w * .35, y - .015, z + .032, 'iron', .008); m.box((w * .35, y - .026, z), .085, .026, .085, .012, 'iron')
        for x in (-w + .10, -w + .42): m.box((x, y - .040, z), .032, .018, .032, .007, 'iron', 2)
    x, z = w - .12, 1.02; m.bar(x - .045, y - .018, z - .12, x + .045, y + .01, z + .12, 'iron', .010); m.lathe([(0, 0, 'trim', 0), (.020, 0, 'trim', 0), (.020, .035, 'trim', 0), (.045, .050, 'trim', 1), (.045, .080, 'trim', 0), (.025, .095, 'trim', 1), (0, .095, 'trim', 1)], 8, (0, 0, 0), math.pi / 8)
    k = len(m.f) - sum(1 for c, _ in m.c if c == 'trim'); m.f[k:] = [[V((p.x + x, y - .018 - p.z, p.y + z + .03)) for p in f] for f in m.f[k:]]
    return m.build('Prop_BackDoor')
def doorway():
    """가게와 침실 사이 문틀. y=0이 가게 쪽 벽면, y=0.3이 침실 쪽 벽면(돌이 튀어나와 있어 더 두껍게)"""
    m = Prop(23); W, H = 1.1, 2.2; casing(m, W, H, .01, -.045); casing(m, W, H, .29, .37); lining(m, W, H, .3); return m.build('Prop_Doorway')

# ---------------------------------------------------------------- 제작
def workbench():
    """작업대 1.6 × 0.9, 상판 높이 0.9. 뒤쪽(+Y)에 연장을 거는 판이 1.38까지 올라감"""
    m = Prop(31); W, D, H = .8, .45, .9; n = 3; d = 2 * D / n
    for i in range(n): m.bar(-W, -D + d * i + .003, H - .085, W, -D + d * (i + 1) - .003, H, 'top', .018, (0, 1, 0)[i])
    for sx in (-1, 1):
        for sy in (-1, 1): x, y = sx * (W - .13), sy * (D - .11); m.bar(x - .06, y - .06, 0, x + .06, y + .06, H - .08, 'wood', .018)
        x = sx * (W - .13); [m.bar(x - .035, -D + .16, z, x + .035, D - .16, z + .1, 'wood', .012, -1) for z in (.16, H - .2)]
    for sy in (-1, 1): y = sy * (D - .11); m.bar(-W + .18, y - .03, H - .21, W - .18, y + .03, H - .08, 'wood', .012); m.bar(-W + .18, y - .03, .15, W - .18, y + .03, .25, 'wood', .012)
    for i in range(3): y = -D + .13 + .213 * i; m.bar(-W + .10, y + .004, .25, W - .10, y + .209, .285, 'top', .010, (0, -1, 0)[i])
    # 선반: 널빤지 더미와 나무 상자
    for i, (x0, x1, y0, y1) in enumerate(((-.58, .06, -.24, .02), (-.55, .02, -.20, .06), (-.60, -.02, -.22, .0))): m.bar(x0, y0, .285 + .05 * i, x1, y1, .331 + .05 * i, 'log', .010, (0, 1, 0)[i])
    m.bar(.20, -.22, .285, .56, .16, .50, 'log', .012, -1); [m.bar(.185, -.235, z, .575, .175, z + .055, 'wood', .010) for z in (.30, .465)]; m.bar(.23, -.19, .515, .53, .13, .524, 'plinth', .002)
    # 연장 판: 기둥 둘과 널빤지 두 장
    y = D - .06
    for sx in (-1, 1): m.bar(sx * .70 - .04, y - .035, H - .02, sx * .70 + .04, y + .035, 1.36, 'wood', .012)
    m.bar(-.72, y, .99, .72, y + .015, 1.33, 'panel', .002); [m.bar(-.74, y - .02, z, .74, y + .02, z + .175, 'top', .010, i) for i, z in enumerate((.98, 1.162))]
    f = y - .034          # 톱, 망치, 끌 두 개
    m.plate([(-.56, 1.13), (-.14, 1.17), (-.14, 1.225), (-.56, 1.27)], f, .012, 'steel'); m.bar(-.64, f - .012, 1.12, -.54, f + .022, 1.28, 'grip_red', .016); m.bar(-.605, f - .016, 1.17, -.575, f + .02, 1.23, 'panel', .004)
    m.bar(.085, f - .014, 1.0, .125, f + .02, 1.24, 'haft', .010); m.bar(.02, f - .03, 1.22, .19, f + .026, 1.30, 'anvil', .014)
    for x, h in ((.34, .12), (.46, .15)): m.bar(x - .017, f - .008, 1.18 - h, x + .017, f + .008, 1.18, 'steel', .003); m.bar(x - .024, f - .018, 1.17, x + .024, f + .018, 1.295, 'grip_blue', .010)
    # 상판 위: 바이스에 물린 널빤지
    x, y = .50, -D; m.bar(x - .12, y + .02, H - .004, x + .12, y + .10, H + .10, 'anvil', .016); m.bar(x - .12, y - .075, H - .06, x + .12, y - .015, H + .10, 'anvil', .016); m.lathe([(0, 0, 'steel2', 0), (.022, 0, 'steel2', 0), (.022, .11, 'steel2', 0), (0, .11, 'steel2', 0)], 6, (0, 0, 0), 0)
    k = len(m.f) - 18; m.f[k:] = [[V((q.x + x, y - .06 - q.z, q.y + H - .005)) for q in g] for g in m.f[k:]]; m.bar(x - .085, y - .165, H - .017, x + .085, y - .145, H + .007, 'steel2', .004)
    m.bar(-.56, -.20, H, -.02, -.07, H + .035, 'log', .010, 1); m.sweep([(-.40, -.33, H + .025), (-.14, -.29, H + .025)], UP, .036, .036, 'haft', .008); m.box((-.42, -.333, H + .045), .10, .17, .09, .016, 'top', 1); return m.build('Prop_Workbench')

FURNITURE = [counter, display, pad, lamp, chain, calendar, anvil, barrel, bed, back_door, doorway, workbench]; ITEMS = [sword, dagger, candles, rope, hammer, bow, quiver, shield]
def outline(me, t):
    """면을 뒤집은 껍데기를 t만큼 부풀린 윤곽선"""
    o = me.copy(); o.name = me.name + '_Outline'; bm = bmesh.new(); bm.from_mesh(me); bm.normal_update(); N = [sum((f.normal for f in v.link_faces), V((0, 0, 0))) for v in bm.verts]
    for v, n in zip(bm.verts, N): v.co += (n.normalized() if n.length > 1e-6 else V((0, 0, 0))) * t
    bmesh.ops.reverse_faces(bm, faces=bm.faces); bm.to_mesh(o); bm.free(); o.materials.clear(); o.materials.append(bpy.data.materials['Props_Outline']); [setattr(p, 'material_index', 0) for p in o.polygons]; return o
