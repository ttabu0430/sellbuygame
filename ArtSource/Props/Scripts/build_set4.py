# -*- coding: utf-8 -*-
# 넷째 묶음(작업대·화살통·방패) 블렌더 파일과 미리보기. 실행: blender -b --factory-startup -P build_set4.py -- <save|-> [<사진폴더> <폭> <높이> <샘플> <장면:카메라,...>]
import sys, os; sys.dont_write_bytecode = True
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
from prop_parts import *
import shop_parts as Shop, stage as St
a = sys.argv[sys.argv.index('--') + 1:]; St.wipe(); first = bpy.context.scene; materials(); Shop.materials(); LINE = .0045; I = {}
F = {m.name: m for m in (workbench(), anvil(), barrel(), display(), pad(), counter(), back_door())}
for m in (quiver(), shield(), sword(), bow()): c = m.copy(); c.name = m.name + '_Toon'; c.materials[0] = bpy.data.materials['Props_Toon']; I[m.name] = (c, outline(m, LINE))
for m in (F['Prop_Workbench'], I['Item_Quiver'][0], I['Item_Shield'][0]): print('PART', m.name, sum(len(p.vertices) - 2 for p in m.polygons), 'tris', [[round(f(v.co[i] for v in m.vertices), 3) for f in (min, max)] for i in range(3)])
def scene(name): s = bpy.data.scenes.new(name); bpy.context.window.scene = s; St.setup(s); c = bpy.data.collections.new(name); s.collection.children.link(c); return s, c
def put(c, me, p, rz=0, rx=0):
    o = bpy.data.objects.new(me.name, me); o.location = p; o.rotation_euler = (math.radians(rx), 0, math.radians(rz)); return St.link_obj(o, c)
def item(c, n, p, rz=0, rx=0): put(c, I[n][0], p, rz, rx); put(c, I[n][1], p, rz, rx).visible_shadow = False
s, c = scene('Catalog'); s.world = St.world((.93, .93, .94), .7, 'World_Studio'); St.sun((.42, .6, -.8), 2.4, coll=c, name='Sun_C'); St.cyclorama('#B9B4AB', 60, -20, 8, 20, 3, c)
put(c, F['Prop_Workbench'], (0, 0, 0), 20); St.cam((.0, -4.0, 2.0), (.0, 0, .62), 32, 'Cam_Bench', c)
item(c, 'Item_Quiver', (-.42, -8, 0), 15); item(c, 'Item_Shield', (.40, -8, 0), 15); St.cam((0, -9.4, 1.5), (0, -8.03, .03), 32, 'Cam_Items', c)
# 가게 안 (게임과 같은 자리)
s, c = scene('InShop'); s.world = St.sky(1.0, 'World_Day'); St.sun((.45, .62, -.75), 2.5, coll=c, name='Sun_S'); [put(c, m, (0, 0, 0)) for m in Shop.parts()]
put(c, F['Prop_Workbench'], (-3.95, 7.9, 0), 90); put(c, F['Prop_BackDoor'], (-2.5, 9.3, 0)); put(c, F['Prop_Anvil'], (1.6, 8.6, 0)); put(c, F['Prop_Barrel'], (4.08, 8.32, 0)); put(c, F['Prop_Counter'], (-1.0, .7, 0), 180); put(c, F['Prop_DisplayStand'], (2.25, .65, 0), 180); [put(c, F['Prop_DisplayPad'], (x, .65, 1.0)) for x in (1.45, 2.25, 3.05)]
item(c, 'Item_Quiver', (1.45, .65, 1.04), 195); item(c, 'Item_Shield', (2.25, .65, 1.04), 195); item(c, 'Item_Sword', (3.05, .65, 1.04), 195); item(c, 'Item_Shield', (1.6, 8.6, .92), 15)
l = bpy.data.lights.new('Room_Light', 'POINT'); l.energy = 420; l.color = (1, .92, .8); l.shadow_soft_size = .15; St.link_obj(bpy.data.objects.new(l.name, l), c).location = (0, 4.75, 2.3)
St.cam((-1.6, 7.2, 1.65), (-4.0, 7.95, .8), 56, 'Cam_BenchShop', c); St.cam((1.4, 3.2, 1.65), (-3.2, 9.0, 1.0), 62, 'Cam_Corner', c); St.cam((2.0, 2.5, 1.72), (2.2, .6, 1.02), 48, 'Cam_Display', c); St.cam((1.6, 6.3, 1.65), (1.6, 8.6, .95), 48, 'Cam_Anvil', c)
s, c = scene('Contrast'); s.world = St.world((.93, .93, .94), .7, 'World_Studio'); St.sun((.3, .5, -.8), 2.4, coll=c, name='Sun_T')
for j, (lab, h) in enumerate((('회벽', '#DCCAA8'), ('돌벽', '#AB9474'), ('나무 상판', '#94653E'), ('마당 벽돌', '#9A6048'), ('진열 받침', '#23505C'), ('모루 윗면', '#7F8998'))):
    y = -.62 * (j // 2); x = 1.9 * (j % 2); me = bpy.data.meshes.new('Tile'); me.from_pydata([(x - .94, y - .305, 0), (x + .94, y - .305, 0), (x + .94, y + .305, 0), (x - .94, y + .305, 0)], [], [(0, 1, 2, 3)]); me.materials.append(St.flat_mat('Tile_%d' % j, h, .9)); put(c, me, (0, 0, 0)); item(c, 'Item_Quiver', (x - .22, y, 0), 8); item(c, 'Item_Shield', (x + .55, y + .015, 0), 8); St.label(lab, (x - .77, y, .012), .075, '#FFFFFF' if j else '#4A443E', (0, 0, 0), c)
St.cam((.95, -4.3, 4.6), (.95, -.62, 0), 24, 'Cam_Tiles', c)
bpy.data.scenes.remove(first)
for s in bpy.data.scenes: s.camera = next(o for o in s.objects if o.type == 'CAMERA')
bpy.context.window.scene = bpy.data.scenes['InShop']
if a[0] == 'save':
    out = SRC + '/Blender/Props_Set4.blend'; bpy.ops.outliner.orphans_purge(do_recursive=True); bpy.context.preferences.filepaths.save_version = 0; bpy.ops.wm.save_as_mainfile(filepath=out)
    for i in bpy.data.images:
        if i.source == 'FILE': i.filepath = bpy.path.relpath(i.filepath)
    bpy.ops.wm.save_mainfile(compress=True); print('SAVED', out)
if len(a) > 5:
    St.use_gpu()
    for q in a[5].split(','): n, k = q.split(':'); s = bpy.data.scenes[n]; bpy.context.window.scene = s; s.cycles.samples = int(a[4]); St.shot('%s/%s.png' % (a[1], k[4:]), bpy.data.objects[k], s, w=int(a[2]), h=int(a[3])); print('DONE', k)
