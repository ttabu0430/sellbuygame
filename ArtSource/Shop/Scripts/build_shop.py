# -*- coding: utf-8 -*-
# 블렌더 파일(조립·분해 두 장면)과 미리보기 사진. 실행: blender -b --factory-startup -P build_shop.py -- <save|-> [<사진폴더> <폭> <높이> <샘플> <장면:카메라,...>]
import sys, os; sys.dont_write_bytecode = True
sys.path[:0] = [os.path.dirname(os.path.abspath(__file__)), os.path.normpath(os.path.join(os.path.dirname(os.path.abspath(__file__)), '../../Town/Scripts'))]
from shop_parts import *
import stage as St
EXPLODE = {'Shop_Base': 0, 'Shop_Walls': 1.5, 'Shop_Window_Counter': (0, -1.2, 4.9), 'Shop_Window_Display': (0, -1.2, 4.9), 'Shop_CenterPost': (0, -1.2, 4.9), 'Shop_Window_Side': (-1.2, 0, 4.9), 'Shop_RoofFrame': 5.7, 'Shop_Roof': 8.7, 'Shop_InsideTrim': 1.5}
a = sys.argv[sys.argv.index('--') + 1:]; St.wipe(); first = bpy.context.scene; M = parts(); tot = 0
for me in M: t = sum(len(p.vertices) - 2 for p in me.polygons); tot += t; print('PART', me.name, t, 'tris')
print('TOTAL', tot)
def scene(name):
    s = bpy.data.scenes.new(name); bpy.context.window.scene = s; St.setup(s); c = bpy.data.collections.new(name + '_Parts'); s.collection.children.link(c); g = bpy.data.collections.new(name + '_Stage'); s.collection.children.link(g); return s, c, g
s, c, g = scene('Shop_Assembled'); St.sky(1.0, 'World_Day'); St.sun((.45, .62, -.75), 2.5, coll=g, name='Sun_A')
for me in M: St.link_obj(bpy.data.objects.new(me.name, me), c)
gm = bpy.data.materials.new('Ground_Brick'); gm.use_nodes = True; nt = gm.node_tree; tx = nt.nodes.new('ShaderNodeTexImage'); p = os.path.normpath(SRC + '/../../Assets/Art/Town/Textures/Floors/Floor_Brick.png').replace('\\', '/'); tx.image = bpy.data.images.load(p); nt.links.new(tx.outputs[0], nt.nodes['Principled BSDF'].inputs['Base Color']); nt.nodes['Principled BSDF'].inputs['Roughness'].default_value = .9
me = bpy.data.meshes.new('Ground'); me.from_pydata([(-40, -40, GROUND), (40, -40, GROUND), (40, 40, GROUND), (-40, 40, GROUND)], [], [(0, 1, 2, 3)]); uv = me.uv_layers.new(); [setattr(uv.data[i], 'uv', q) for i, q in enumerate(((0, 0), (27, 0), (27, 27), (0, 27)))]; me.materials.append(gm); St.link_obj(bpy.data.objects.new('Ground', me), g)
l = bpy.data.lights.new('Inside_Fill', 'AREA'); l.energy = 260; l.size = 5; l.color = (1, .9, .78); o = St.link_obj(bpy.data.objects.new('Inside_Fill', l), g); o.location = (0, 4.8, 3.6); o.visible_camera = False
St.cam((-6.2, -11.5, 1.7), (-.1, 1.5, 2.75), 40, 'Cam_Front34', g); St.cam((0, -14.5, 1.7), (0, 0, 2.9), 36, 'Cam_Front', g); St.cam((1.4, -4.4, 1.6), (.2, 0, 2.0), 60, 'Cam_Close', g); St.cam((9.5, -12., 9.), (0, 4, 2.6), 40, 'Cam_High', g); St.cam((-3.4, 8.8, 1.7), (1.5, .4, 2.1), 70, 'Cam_Inside', g); St.cam((9.5, 19., 3.), (0, 5, 2.6), 40, 'Cam_Back', g)
s, c, g = scene('Shop_Exploded'); s.world = St.world((.93, .93, .94), .75, 'World_Studio'); St.sun((.42, .6, -.8), 2.6, (1, .97, .92), 6, 'Sun_E', g); St.cyclorama('#A9A8A6', 120, -60, 26, 60, 10, g); g.objects['Backdrop'].location.z = -.18
for me in M: o = St.link_obj(bpy.data.objects.new(me.name + '_Exploded', me), c); e = EXPLODE[me.name]; o.location = e if isinstance(e, tuple) else (0, 0, e)
St.cam((-15.5, -33., 12.5), (.0, 3.4, 7.0), 27, 'Cam_Exploded', g)
bpy.data.scenes.remove(first); bpy.context.window.scene = bpy.data.scenes['Shop_Assembled']; bpy.data.scenes['Shop_Assembled'].camera = bpy.data.objects['Cam_Front34']; bpy.data.scenes['Shop_Exploded'].camera = bpy.data.objects['Cam_Exploded']
if a[0] == 'save':
    out = SRC + '/Blender/Shop_CurvedRoof.blend'; bpy.ops.outliner.orphans_purge(do_recursive=True); bpy.context.preferences.filepaths.save_version = 0; bpy.ops.wm.save_as_mainfile(filepath=out)
    for i in bpy.data.images:
        if i.source == 'FILE': i.filepath = bpy.path.relpath(i.filepath)
    bpy.ops.wm.save_mainfile(compress=True); print('SAVED', out, os.path.getsize(out) // 1024, 'KB')
if len(a) > 5:
    St.use_gpu()
    for sc in a[5].split(','): n, k = sc.split(':'); s = bpy.data.scenes[n]; bpy.context.window.scene = s; s.cycles.samples = int(a[4]); St.shot('%s/%s_%s.png' % (a[1], n, k), bpy.data.objects[k], s, w=int(a[2]), h=int(a[3])); print('DONE', k)
