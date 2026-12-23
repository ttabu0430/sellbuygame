# -*- coding: utf-8 -*-
# 무기 모양 모음 블렌더 파일과 미리보기. 실행: blender -b --factory-startup -P build_variants.py -- <save|-> [<사진폴더> <폭> <높이> <샘플> <장면:카메라,...>]
# 장면: Sword·Dagger·Shield·Bow·Quiver(모음), Shape(색을 뺀 윤곽 비교), InShop1~5(진열대에 올린 모습)
import sys, os; sys.dont_write_bytecode = True
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
from weapon_variants import *
import shop_parts as Shop, stage as St
a = sys.argv[sys.argv.index('--') + 1:]; St.wipe(); first = bpy.context.scene; materials(); Shop.materials(); LINE = .0045; I = {}; T = bpy.data.materials['Props_Toon']; F = {m.name: m for m in (display(), pad())}
for _, _, L in SETS:
    for f, _k in L:
        c = f(); c.materials[0] = T; I[f] = (c, outline(c, LINE)); d = [round(max(v.co[i] for v in c.vertices) - min(v.co[i] for v in c.vertices), 2) for i in range(3)]; print('PART', c.name, sum(len(p.vertices) - 2 for p in c.polygons), d, '' if d[0] <= .76 and d[1] <= .60 else 'TOO BIG')
def scene(name): s = bpy.data.scenes.new(name); bpy.context.window.scene = s; St.setup(s); c = bpy.data.collections.new(name); s.collection.children.link(c); return s, c
def put(c, me, p, rz=0): o = bpy.data.objects.new(me.name, me); o.location = p; o.rotation_euler = (0, 0, math.radians(rz)); return St.link_obj(o, c)
def item(c, f, p, rz=0): put(c, I[f][0], p, rz); put(c, I[f][1], p, rz).visible_shadow = False
for n, ko, L in SETS:
    s, c = scene(n); s.world = St.world((.93, .93, .94), .7, 'World_Studio'); St.sun((.42, .6, -.8), 2.4, coll=c, name='Sun_' + n); St.cyclorama('#B9B4AB', 60, -20, 8, 20, 3, c); dx, dy, cam = {'Dagger': (.56, .50, 34), 'Shield': (.70, .80, 40), 'Bow': (.86, .58, 48), 'Quiver': (.84, .60, 47)}.get(n, (.84, .56, 46))
    for i, (f, k) in enumerate(L): x, y = (i % 5 - 2) * dx, -(i // 5) * dy; item(c, f, (x, y, 0)); St.label('%d. %s' % (i + 1, k), (x, y - dy * .5 + .035, .004), .046 if n != 'Dagger' else .034, '#3A332C', (0, 0, 0), c)
    w = 5 * dx + .05; St.cam((0, -dy / 2 - w * 1.0, w * 1.75), (0, -dy / 2 - .02, 0), 15.6 if n == 'Shield' else 11.8, 'Cam_' + n, c)
s, c = scene('Shape'); s.world = St.world((1, 1, 1), 1., 'World_White'); blk = St.flat_mat('Shape_Black', '#17151A', 1.); me = bpy.data.meshes.new('Paper'); me.from_pydata([(-9, -9, -.01), (9, -9, -.01), (9, 9, -.01), (-9, 9, -.01)], [], [(0, 1, 2, 3)]); me.materials.append(St.flat_mat('Paper', '#F2EBDC', 1.)); put(c, me, (0, 0, 0))
for j, (n, ko, L) in enumerate(SETS):
    for i, (f, k) in enumerate(L): b = I[f][0].copy(); b.materials.clear(); b.materials.append(blk); [setattr(p, 'material_index', 0) for p in b.polygons]; put(c, b, ((i - 4.5) * .80, (2 - j) * .62, 0))
St.cam((0, -.01, 24), (0, 0, 0), 10.6, 'Cam_Shape', c)
for j, (n, ko, L) in enumerate(SETS):
    s, c = scene('InShop%d' % (j + 1)); s.world = St.sky(1.0, 'World_Day'); St.sun((.45, .62, -.75), 2.5, coll=c, name='Sun_S%d' % j); [put(c, m, (0, 0, 0)) for m in Shop.parts()] if j == 0 else [St.link_obj(bpy.data.objects.new(o.data.name, o.data), c) for o in bpy.data.scenes['InShop1'].objects if o.type == 'MESH' and o.data.name.startswith('Shop_')]
    put(c, F['Prop_DisplayStand'], (2.25, .65, 0), 180); [(put(c, F['Prop_DisplayPad'], (x, .65, 1.0)), item(c, L[q][0], (x, .65, 1.04), 195)) for x, q in zip((3.05, 2.25, 1.45), ((3, 7, 9), (5, 6, 9), (0, 6, 7), (4, 5, 7), (4, 7, 2))[j])]; l = bpy.data.lights.new('Room_Light%d' % j, 'POINT'); l.energy = 420; l.color = (1, .92, .8); l.shadow_soft_size = .15; St.link_obj(bpy.data.objects.new(l.name, l), c).location = (0, 4.75, 2.3)
    St.cam((2.25, 2.35, 1.72), (2.25, .6, .98), 50, 'Cam_Shop%d' % (j + 1), c)
bpy.data.scenes.remove(first)
for s in bpy.data.scenes: s.camera = next(o for o in s.objects if o.type == 'CAMERA')
bpy.context.window.scene = bpy.data.scenes['Sword']
if a[0] == 'save':
    out = SRC + '/Blender/Weapon_Variants.blend'; bpy.ops.outliner.orphans_purge(do_recursive=True); bpy.context.preferences.filepaths.save_version = 0; bpy.ops.wm.save_as_mainfile(filepath=out)
    for i in bpy.data.images:
        if i.source == 'FILE': i.filepath = bpy.path.relpath(i.filepath)
    bpy.ops.wm.save_mainfile(compress=True); print('SAVED', out)
if len(a) > 5:
    St.use_gpu()
    for q in a[5].split(','): n, k = q.split(':'); s = bpy.data.scenes[n]; bpy.context.window.scene = s; s.cycles.samples = int(a[4]); St.shot('%s/%s.png' % (a[1], k[4:]), bpy.data.objects[k], s, w=int(a[2]), h=int(a[3])); print('DONE', k)
