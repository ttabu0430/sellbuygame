# -*- coding: utf-8 -*-
# 모든 에셋을 파일 이름과 함께 한 장에 모은 그림. 실행: blender -b --factory-startup -P catalog.py -- <저장할 PNG>
import sys, os; sys.dont_write_bytecode = True
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
from build_town import *

def glow(name, img=None, col='#FFFFFF'):
    """조명과 상관없이 그림 색 그대로 보이는 재질"""
    m = bpy.data.materials.new('View_' + name); m.use_nodes = True; nt = m.node_tree; nt.nodes.clear(); N, C = nt.nodes.new, nt.links.new; o, e = N('ShaderNodeOutputMaterial'), N('ShaderNodeEmission')
    if not img: e.inputs[0].default_value = (*hex_lin(col), 1); C(e.outputs[0], o.inputs[0]); return m
    t, p, x = N('ShaderNodeTexImage'), N('ShaderNodeBsdfTransparent'), N('ShaderNodeMixShader'); t.image = bpy.data.images.load(tex(img), check_existing=True); C(t.outputs[0], e.inputs[0]); C(t.outputs[1], x.inputs[0]); C(p.outputs[0], x.inputs[1]); C(e.outputs[0], x.inputs[2]); C(x.outputs[0], o.inputs[0]); return m

wipe(); make_palette(); R = build(); s = bpy.context.scene; G = s.collection; K = Cards(); setup(s, samples=64); world(strength=.75); sun((-.42, .62, -.66), 2.0, (1, .96, .9), 6, 'Sun', G); PW = 2.6
ink = glow('Ink', col='#3F3A35'); soft = glow('Soft', col='#8A7F72')
def text(t, x, z, size, align='CENTER', m=ink): o = label(t, (x, -1.6, z), size, coll=G, align=align); o.data.materials.clear(); o.data.materials.append(m)
def title(t, x, z): text(t, x, z, .3, 'LEFT', soft)
def pic(name, x, z, w, h): K.add([(x - w / 2, 0, z - h), (x + w / 2, 0, z - h), (x + w / 2, 0, z), (x - w / 2, 0, z)], [(0, 0), (1, 0), (1, 1), (0, 1)], glow(name, name)); text(name, x, z - h - .2, .135)
def thing(name, x, z, M, ly): o = bpy.data.objects.new(name, R[name][0]); G.objects.link(o); o.matrix_world = T(x, 0, z) @ M; text(name, x if not name.startswith('Sign') else x + .55, ly, .135)
X = lambda i: PW * (i + .5)
title('WALLS  1F', .12, -.25); [pic('Wall_%s_1F' % c, X(i), -.55, 2.36, 2.36) for i, c in enumerate(COLORS + ('Stone', 'Brick'))]
title('WALLS  2F', .12, -3.75); [pic('Wall_%s_2F' % c, X(i), -4.05, 2.36, 2.36) for i, c in enumerate(COLORS)]
title('FLOORS', PW * 6 + .12, -3.75); [pic(n, X(6 + i), -4.05, 2.36, 2.36) for i, n in enumerate(('Floor_Brick', 'Floor_Marble'))]
title('DOORS', .12, -7.25); [pic(n, X(i), -7.5, 1.6, 2.4) for i, n in enumerate(DOORS.values())]
title('WINDOWS', PW * 6 + .12, -7.25); [pic(n, X(6 + i % 2), -7.55 - (i // 2) * 1.62, 1.2, 1.2) for i, n in enumerate(WINDOWS.values())]
title('SIGNS', .12, -11.05); [thing(n, X(i) * .82 - .55, -11.75, RZ(76), -12.95) for i, n in enumerate(SIGNS.values())]
title('PROPS', PW * 4 + .12, -11.05); thing(CRATE, PW * 4 + 1.0, -12.55, RX(14) @ RZ(28), -12.95); thing(END_WALL, PW * 6.3, -12.72, T(0, 0, 0) @ S(.55, .55, .55) @ RX(8) @ RZ(-12), -12.95)
title('AWNINGS', .12, -13.55); [thing(n, 1.72 + i * 3.35, -14.05, RX(22), -15.75) for i, n in enumerate(AWNINGS.values())]
K.obj('Pictures', G); W, H = PW * 8, 16.1; b = Cards(); b.add([(-1, 2.5, -H - 1), (W + 1, 2.5, -H - 1), (W + 1, 2.5, 1), (-1, 2.5, 1)], [(0, 0)] * 4, glow('Paper', col='#EFEAE1')); b.obj('Paper', G)
c = bpy.data.cameras.new('Cam'); c.type = 'ORTHO'; c.sensor_fit = 'HORIZONTAL'; c.ortho_scale = W; o = bpy.data.objects.new('Cam', c); o.location = (W / 2, -20, -H / 2); o.rotation_euler = (math.pi / 2, 0, 0); G.objects.link(o)
use_gpu(); s.cycles.use_denoising = False; s.cycles.transparent_max_bounces = 16; shot(sys.argv[-1], o, s, w=2600, h=round(2600 * H / W)); print('CATALOG ok')
