# -*- coding: utf-8 -*-
# 렌더용 조명·카메라·배경 (에셋이 아니라 스크린샷용)
from core import *

def link_obj(o, coll=None): (coll or bpy.context.scene.collection).objects.link(o); return o

def world(col=(.75, .8, .88), strength=.6, name='World_Studio'):
    w = bpy.data.worlds.get(name) or bpy.data.worlds.new(name); w.use_nodes = True; nt = w.node_tree; nt.nodes.clear()
    o = nt.nodes.new('ShaderNodeOutputWorld'); b = nt.nodes.new('ShaderNodeBackground'); b.inputs[0].default_value = (*col, 1); b.inputs[1].default_value = strength
    nt.links.new(b.outputs[0], o.inputs[0]); bpy.context.scene.world = w; return w

def sky(light=1.7, name='World_Day'):
    """보이는 하늘은 푸르게, 비추는 빛은 게임처럼 그늘이 너무 어둡지 않게"""
    w = world(col=(.86, .87, .88), strength=light, name=name); nt = w.node_tree; amb = [n for n in nt.nodes if n.type == 'BACKGROUND'][0]; o = [n for n in nt.nodes if n.type == 'OUTPUT_WORLD'][0]; N = nt.nodes.new
    tc, sx, r, b, lp, mx = N('ShaderNodeTexCoord'), N('ShaderNodeSeparateXYZ'), N('ShaderNodeValToRGB'), N('ShaderNodeBackground'), N('ShaderNodeLightPath'), N('ShaderNodeMixShader')
    for a, c in ((tc.outputs['Generated'], sx.inputs[0]), (sx.outputs['Z'], r.inputs[0]), (r.outputs[0], b.inputs[0]), (lp.outputs['Is Camera Ray'], mx.inputs[0]), (amb.outputs[0], mx.inputs[1]), (b.outputs[0], mx.inputs[2]), (mx.outputs[0], o.inputs[0])): nt.links.new(a, c)
    e = r.color_ramp.elements; e[0].position = 0; e[0].color = (.80, .84, .84, 1); e[1].position = .8; e[1].color = (.16, .38, .74, 1); m = e.new(.22); m.color = (.46, .68, .88, 1); return w

def sun(d=(-.321, .557, -.766), energy=3.0, col=(1.0, .93, .82), angle=2., name='Sun', coll=None):
    l = bpy.data.lights.new(name, 'SUN'); l.energy = energy; l.color = col; l.angle = math.radians(angle); o = bpy.data.objects.new(name, l)
    o.rotation_euler = Vector(d).to_track_quat('-Z', 'Y').to_euler(); return link_obj(o, coll)

def cam(pos, target, vfov=60, name='Camera', coll=None):
    c = bpy.data.cameras.new(name); o = bpy.data.objects.new(name, c); o.location = pos; o.rotation_euler = (Vector(target) - Vector(pos)).to_track_quat('-Z', 'Y').to_euler()
    c.clip_start = .05; c.clip_end = 500; c.sensor_fit = 'VERTICAL'; c.angle_y = math.radians(vfov); return link_obj(o, coll)

def flat_mat(name, hexcol, rough=1.):
    m = bpy.data.materials.get(name) or bpy.data.materials.new(name); m.use_nodes = True; b = m.node_tree.nodes['Principled BSDF']; b.inputs['Base Color'].default_value = (*hex_lin(hexcol), 1); b.inputs['Roughness'].default_value = rough; b.inputs['Specular IOR Level'].default_value = .1; return m

def cyclorama(col='#CFCAC2', w=40, front=-14, back=3.2, h=14, r=2.2, coll=None, name='Backdrop'):
    """바닥과 벽이 둥글게 이어지는 촬영 배경"""
    prof = [(front, 0), (back - r, 0)] + [(back - r + r * math.sin(a), r - r * math.cos(a)) for a in [math.pi / 2 * i / 12 for i in range(1, 13)]] + [(back, h)]
    vs = [(x, y, z) for y, z in prof for x in (-w / 2, w / 2)]; fs = [(2 * i, 2 * i + 1, 2 * i + 3, 2 * i + 2) for i in range(len(prof) - 1)]
    me = bpy.data.meshes.new(name); me.from_pydata(vs, [], fs); me.shade_smooth(); me.materials.append(flat_mat('Backdrop', col)); return link_obj(bpy.data.objects.new(name, me), coll)

def label(text, pos, size=.12, col='#4A443E', rot=(90, 0, 0), coll=None, bold=True, align='CENTER'):
    path = 'C:/Windows/Fonts/malgunbd.ttf' if bold else 'C:/Windows/Fonts/malgun.ttf'
    f = next((x for x in bpy.data.fonts if x.filepath == path), None) or bpy.data.fonts.load(path); c = bpy.data.curves.new('Label', 'FONT'); c.body = text; c.font = f; c.size = size; c.align_x = align; c.align_y = 'CENTER'
    m = flat_mat('Label_' + col[1:], col); c.materials.append(m); o = bpy.data.objects.new('Label ' + text, c); o.location = pos; o.rotation_euler = [math.radians(a) for a in rot]; o.visible_shadow = False; return link_obj(o, coll)

def setup(scene=None, w=1600, h=900, samples=64):
    s = scene or bpy.context.scene; r = s.render; r.resolution_x, r.resolution_y, r.resolution_percentage = w, h, 100; r.image_settings.file_format = 'PNG'; r.engine = 'CYCLES'
    v = s.view_settings; v.view_transform = 'Standard'; v.look = 'None'; v.exposure = 0; v.gamma = 1; s.unit_settings.system = 'METRIC'
    c = s.cycles; c.samples = samples; c.use_denoising = True; c.max_bounces = 5; c.diffuse_bounces = 3; c.use_adaptive_sampling = True

def use_gpu():
    """배경에서 따로 띄운 블렌더에서만 부름 (사용자 블렌더 설정은 건드리지 않음)"""
    assert bpy.app.background; p = bpy.context.preferences.addons['cycles'].preferences
    for t in ('OPTIX', 'CUDA'):
        try:
            p.compute_device_type = t; p.get_devices()
            if any(d.type == t for d in p.devices): break
        except Exception: pass
    for d in p.devices: d.use = d.type != 'CPU'
    for s in bpy.data.scenes: s.cycles.device = 'GPU'

def shot(path, camera, scene=None, **res):
    s = scene or bpy.context.scene; s.camera = camera
    if res: s.render.resolution_x, s.render.resolution_y = res['w'], res['h']
    s.render.filepath = path; bpy.ops.render.render(write_still=True, scene=s.name)

def wipe():
    for c in (bpy.data.objects, bpy.data.meshes, bpy.data.cameras, bpy.data.lights, bpy.data.curves):
        for d in list(c): c.remove(d)
    for c in list(bpy.data.collections): bpy.data.collections.remove(c)
