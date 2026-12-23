# -*- coding: utf-8 -*-
# 둘째 묶음(모루·망치·활) 블렌더 파일과 미리보기. 실행: blender -b --factory-startup -P build_set2.py -- <save|-> [<사진폴더> <폭> <높이> <샘플> <장면:카메라,...>]
import sys, os; sys.dont_write_bytecode = True
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
from prop_parts import *
import shop_parts as Shop, stage as St
a = sys.argv[sys.argv.index('--') + 1:]; St.wipe(); first = bpy.context.scene; materials(); LINE = .0045; I = {}
F = {m.name: m for m in (anvil(), barrel(), display(), pad(), counter())}
for m in (hammer(), bow(), sword()): c = m.copy(); c.name = m.name + '_Toon'; c.materials[0] = bpy.data.materials['Props_Toon']; I[m.name] = (c, outline(m, LINE))
for m in [F['Prop_Anvil'], F['Prop_Barrel'], I['Item_Hammer'][0], I['Item_Bow'][0]]: print('PART', m.name, sum(len(p.vertices) - 2 for p in m.polygons), 'tris', [round(max(v.co[i] for v in m.vertices) - min(v.co[i] for v in m.vertices), 3) for i in range(3)])
def scene(name): s = bpy.data.scenes.new(name); bpy.context.window.scene = s; St.setup(s); c = bpy.data.collections.new(name); s.collection.children.link(c); return s, c
def put(c, me, p, rz=0, rx=0):
    o = bpy.data.objects.new(me.name, me); o.location = p; o.rotation_euler = (math.radians(rx), 0, math.radians(rz)); return St.link_obj(o, c)
def item(c, n, p, rz=0, rx=0): put(c, I[n][0], p, rz, rx); put(c, I[n][1], p, rz, rx).visible_shadow = False
s, c = scene('Catalog'); s.world = St.world((.93, .93, .94), .7, 'World_Studio'); St.sun((.42, .6, -.8), 2.4, coll=c, name='Sun_C'); St.cyclorama('#B9B4AB', 60, -20, 8, 20, 3, c)
put(c, F['Prop_Anvil'], (-.85, .1, 0), -18); put(c, F['Prop_Barrel'], (1.05, .55, 0)); item(c, 'Item_Hammer', (.10, -.55, .13), 82, 0); item(c, 'Item_Bow', (-.55, -.95, 0), 8); St.cam((.0, -4.0, 2.0), (.0, -.1, .38), 32, 'Cam_Set', c)
s, c = scene('InShop'); s.world = St.sky(1.0, 'World_Day'); St.sun((.45, .62, -.75), 2.5, coll=c, name='Sun_S'); [put(c, m, (0, 0, 0)) for m in Shop.parts()]
AX, AY, TOP = 1.9, 8.6, .92; put(c, F['Prop_Anvil'], (AX, AY, 0)); put(c, F['Prop_Barrel'], (4.08, 8.32, 0))
me = bpy.data.meshes.new('AlchemyPot_Now'); bm = bmesh.new(); bmesh.ops.create_cube(bm, size=1, matrix=__import__('mathutils').Matrix.Translation((3.8, 9.0, 1.0)) @ __import__('mathutils').Matrix.Diagonal((1.4, .5, 2.0, 1))); bm.to_mesh(me); me.materials.append(St.flat_mat('Pot_Now', '#4A3A30', .9)); put(c, me, (0, 0, 0))   # 지금 게임에 있는 연금술 항아리 상자; put(c, F['Prop_DisplayStand'], (2.25, .65, 0), 180); [put(c, F['Prop_DisplayPad'], (x, .65, 1.0)) for x in (1.45, 2.25, 3.05)]; put(c, F['Prop_Counter'], (-1, .7, 0), 180)
item(c, 'Item_Bow', (AX, AY, TOP), 15); item(c, 'Item_Hammer', (AX - 1, AY, TOP + .36), 90, -65); item(c, 'Item_Bow', (2.25, .65, 1.04), 195); item(c, 'Item_Sword', (3.05, .65, 1.04), 195); item(c, 'Item_Bow', (-1.2, .8, 1.004), 190)
l = bpy.data.lights.new('Room_Light', 'POINT'); l.energy = 420; l.color = (1, .92, .8); l.shadow_soft_size = .15; St.link_obj(bpy.data.objects.new(l.name, l), c).location = (0, 4.75, 2.3)
St.cam((AX, AY - 2.6, 1.6), (AX, AY, TOP + .2), 60, 'Cam_Anvil', c); St.cam((AX - 1.5, AY - 2.6, 1.6), (AX + .35, AY, .85), 62, 'Cam_AnvilNear', c); St.cam((1.9, 2.6, 1.72), (2.35, .6, 1.02), 46, 'Cam_Display', c)
s, c = scene('Hit'); s.world = St.world((.93, .93, .94), .7, 'World_Studio'); St.sun((.42, .6, -.8), 2.4, coll=c, name='Sun_H'); St.cyclorama('#B9B4AB', 60, -20, 8, 20, 3, c)
put(c, F['Prop_Anvil'], (0, 0, 0)); item(c, 'Item_Sword', (0, 0, .92), 15); item(c, 'Item_Hammer', (-1, 0, 1.28), 90, 5); St.cam((0, -2.9, 1.6), (0, 0, .75), 38, 'Cam_Hit', c)
s, c = scene('Contrast'); s.world = St.world((.93, .93, .94), .7, 'World_Studio'); St.sun((.3, .5, -.8), 2.4, coll=c, name='Sun_T')
for j, (lab, h) in enumerate((('회벽', '#DCCAA8'), ('돌벽', '#AB9474'), ('나무 상판', '#94653E'), ('마당 벽돌', '#9A6048'), ('진열 받침', '#23505C'), ('모루 윗면', '#7F8998'))):
    y = -.46 * j; me = bpy.data.meshes.new('Tile'); me.from_pydata([(-1.35, y - .23, 0), (1.25, y - .23, 0), (1.25, y + .23, 0), (-1.35, y + .23, 0)], [], [(0, 1, 2, 3)]); me.materials.append(St.flat_mat('Tile_%d' % j, h, .9)); put(c, me, (0, 0, 0)); item(c, 'Item_Bow', (-.48, y + .03, 0), 5); item(c, 'Item_Hammer', (.02, y - .03, .13), 94); St.label(lab, (-1.14, y, .012), .075, '#FFFFFF' if j else '#4A443E', (0, 0, 0), c)
St.cam((-.05, -4.9, 5.4), (-.05, -1.22, 0), 22, 'Cam_Tiles', c)
bpy.data.scenes.remove(first)
for s in bpy.data.scenes: s.camera = next(o for o in s.objects if o.type == 'CAMERA')
bpy.context.window.scene = bpy.data.scenes['InShop']
if a[0] == 'save':
    out = SRC + '/Blender/Props_Set2.blend'; bpy.ops.outliner.orphans_purge(do_recursive=True); bpy.context.preferences.filepaths.save_version = 0; bpy.ops.wm.save_as_mainfile(filepath=out)
    for i in bpy.data.images:
        if i.source == 'FILE': i.filepath = bpy.path.relpath(i.filepath)
    bpy.ops.wm.save_mainfile(compress=True); print('SAVED', out)
if len(a) > 5:
    St.use_gpu()
    for q in a[5].split(','): n, k = q.split(':'); s = bpy.data.scenes[n]; bpy.context.window.scene = s; s.cycles.samples = int(a[4]); St.shot('%s/%s.png' % (a[1], k[4:]), bpy.data.objects[k], s, w=int(a[2]), h=int(a[3])); print('DONE', k)
