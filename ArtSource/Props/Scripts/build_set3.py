# -*- coding: utf-8 -*-
# 셋째 묶음(침대·뒷문·침실 문틀) 블렌더 파일과 미리보기. 실행: blender -b --factory-startup -P build_set3.py -- <save|-> [<사진폴더> <폭> <높이> <샘플> <장면:카메라,...>]
import sys, os; sys.dont_write_bytecode = True
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
from prop_parts import *
import shop_parts as Shop, stage as St
a = sys.argv[sys.argv.index('--') + 1:]; St.wipe(); first = bpy.context.scene; materials(); Shop.materials()
F = {m.name: m for m in (bed(), back_door(), doorway(), anvil(), barrel())}
for m in list(F.values())[:3]: print('PART', m.name, sum(len(p.vertices) - 2 for p in m.polygons), 'tris', [[round(f(v.co[i] for v in m.vertices), 3) for f in (min, max)] for i in range(3)])
def scene(name): s = bpy.data.scenes.new(name); bpy.context.window.scene = s; St.setup(s); c = bpy.data.collections.new(name); s.collection.children.link(c); return s, c
def put(c, me, p, rz=0): o = bpy.data.objects.new(me.name, me); o.location = p; o.rotation_euler = (0, 0, math.radians(rz)); return St.link_obj(o, c)
def quad(c, name, pts, col): me = bpy.data.meshes.new(name); me.from_pydata(pts, [], [(0, 1, 2, 3)]); me.materials.append(St.flat_mat(name, col, .9)); put(c, me, (0, 0, 0))
s, c = scene('Catalog'); s.world = St.world((.93, .93, .94), .7, 'World_Studio'); St.sun((.42, .6, -.8), 2.4, coll=c, name='Sun_C'); St.cyclorama('#B9B4AB', 60, -20, 8, 20, 3, c)
put(c, F['Prop_Bed'], (-1.75, -.2, 0), 24); put(c, F['Prop_BackDoor'], (.55, .3, 0), 8); put(c, F['Prop_Doorway'], (2.35, .3, 0), -12); St.cam((.0, -7.2, 2.1), (.0, 0, 1.0), 30, 'Cam_Set', c); St.cam((-.2, -3.0, 1.75), (-1.75, -.2, .42), 36, 'Cam_Bed', c)
# 가게와 침실: 가게 좌표에서 침실은 x 4.8~9.5, y 3.7~9.3
s, c = scene('InShop'); s.world = St.sky(1.0, 'World_Day'); St.sun((.45, .62, -.75), 2.5, coll=c, name='Sun_S'); [put(c, m, (0, 0, 0)) for m in Shop.parts()]
X0, X1, Y0, Y1, H = 4.8, 9.5, 3.7, 9.3, 3.0; W = '#CDBB9B'
quad(c, 'Room_Floor', [(X0, Y0, 0), (X1, Y0, 0), (X1, Y1, 0), (X0, Y1, 0)], '#A8977E'); quad(c, 'Room_Top', [(X0, Y0, H), (X1, Y0, H), (X1, Y1, H), (X0, Y1, H)], W); quad(c, 'Room_N', [(X1, Y0, 0), (X1, Y1, 0), (X1, Y1, H), (X1, Y0, H)], W)
for n, y in (('Room_W', Y1), ('Room_E', Y0)): quad(c, n, [(X0, y, 0), (X1, y, 0), (X1, y, H), (X0, y, H)], W)
put(c, F['Prop_BackDoor'], (-2.5, 9.3, 0)); put(c, F['Prop_Doorway'], (4.5, 7.3, 0), -90); put(c, F['Prop_Bed'], (9.0, 7.8, 0), -90); put(c, F['Prop_Anvil'], (1.9, 8.6, 0)); put(c, F['Prop_Barrel'], (4.08, 8.32, 0))
for n, p, e in (('Room_Light', (0, 4.75, 2.3), 420), ('Bed_Light', (7.0, 6.2, 2.5), 170)): l = bpy.data.lights.new(n, 'POINT'); l.energy = e; l.color = (1, .92, .8); l.shadow_soft_size = .15; St.link_obj(bpy.data.objects.new(n, l), c).location = p
St.cam((6.3, 5.2, 1.65), (8.8, 7.7, .55), 58, 'Cam_Bedroom', c); St.cam((-1.0, 6.3, 1.65), (-2.4, 9.3, 1.08), 58, 'Cam_BackDoor', c); St.cam((1.9, 5.4, 1.65), (4.5, 7.35, 1.15), 60, 'Cam_ShopSide', c); St.cam((8.3, 6.3, 1.65), (4.8, 7.2, 1.15), 58, 'Cam_BedSide', c)
bpy.data.scenes.remove(first)
for s in bpy.data.scenes: s.camera = next(o for o in s.objects if o.type == 'CAMERA')
if a[0] == 'save':
    out = SRC + '/Blender/Props_Set3.blend'; bpy.ops.outliner.orphans_purge(do_recursive=True); bpy.context.preferences.filepaths.save_version = 0; bpy.ops.wm.save_as_mainfile(filepath=out)
    for i in bpy.data.images:
        if i.source == 'FILE': i.filepath = bpy.path.relpath(i.filepath)
    bpy.ops.wm.save_mainfile(compress=True); print('SAVED', out)
if len(a) > 5:
    St.use_gpu()
    for q in a[5].split(','): n, k = q.split(':'); s = bpy.data.scenes[n]; bpy.context.window.scene = s; s.cycles.samples = int(a[4]); St.shot('%s/%s.png' % (a[1], k[4:]), bpy.data.objects[k], s, w=int(a[2]), h=int(a[3])); print('DONE', k)
