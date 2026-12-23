# -*- coding: utf-8 -*-
# 다섯째 묶음(생필품 19개) 블렌더 파일과 미리보기. 실행: blender -b --factory-startup -P build_set5.py -- <save|-> [<사진폴더> <폭> <높이> <샘플> <장면:카메라,...>]
# 장면: Food(음식·생활용품 10개), Cloth(옷·천·도구 9개), InShop1~3(진열대에 올린 모습)
import sys, os; sys.dont_write_bytecode = True
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
from goods import *
import shop_parts as Shop, stage as St
a = sys.argv[sys.argv.index('--') + 1:]; St.wipe(); first = bpy.context.scene; materials(); Shop.materials(); LINE = .0045; I = {}; T = bpy.data.materials['Props_Toon']; F = {m.name: m for m in (display(), pad())}
L = [q for _, g in GOODS for q in g]
for f, k in L:
    c = f(); c.materials[0] = T; I[k] = (c, outline(c, LINE)); d = [round(max(v.co[i] for v in c.vertices) - min(v.co[i] for v in c.vertices), 2) for i in range(3)]; print('PART', c.name, sum(len(p.vertices) - 2 for p in c.polygons), d, '' if d[0] <= .76 and d[1] <= .62 else 'TOO BIG')
def scene(name): s = bpy.data.scenes.new(name); bpy.context.window.scene = s; St.setup(s); c = bpy.data.collections.new(name); s.collection.children.link(c); return s, c
def put(c, me, p, rz=0): o = bpy.data.objects.new(me.name, me); o.location = p; o.rotation_euler = (0, 0, math.radians(rz)); return St.link_obj(o, c)
def item(c, k, p, rz=0): put(c, I[k][0], p, rz); put(c, I[k][1], p, rz).visible_shadow = False
for n, q in (('Food', L[:10]), ('Cloth', L[10:])):
    s, c = scene(n); s.world = St.world((.93, .93, .94), .7, 'World_Studio'); St.sun((.42, .6, -.8), 2.4, coll=c, name='Sun_' + n); St.cyclorama('#B9B4AB', 60, -20, 8, 20, 3, c); dx, dy = .74, 1.04
    for i, (_, k) in enumerate(q): r = i // 5; w = min(5, len(q) - r * 5); x, y = (i % 5 - (w - 1) / 2) * dx, -r * dy; item(c, k, (x, y, 0)); St.label(k, (x, y - .40, .004), .060, '#3A332C', (0, 0, 0), c)
    St.cam((0, -5.6, 4.5), (0, -dy / 2 - .02, .06), 18.6, 'Cam_' + n, c)
for j, ks in enumerate((('포도주 병', '치즈 덩이', '훈제 고기'), ('도끼', '등불', '무쇠 냄비'), ('가죽 장화', '여행용 망토', '털가죽'))):
    s, c = scene('InShop%d' % (j + 1)); s.world = St.sky(1.0, 'World_Day'); St.sun((.45, .62, -.75), 2.5, coll=c, name='Sun_S%d' % j); [put(c, m, (0, 0, 0)) for m in Shop.parts()] if j == 0 else [St.link_obj(bpy.data.objects.new(o.data.name, o.data), c) for o in bpy.data.scenes['InShop1'].objects if o.type == 'MESH' and o.data.name.startswith('Shop_')]
    put(c, F['Prop_DisplayStand'], (2.25, .65, 0), 180); [(put(c, F['Prop_DisplayPad'], (x, .65, 1.0)), item(c, k, (x, .65, 1.04), 195)) for x, k in zip((3.05, 2.25, 1.45), ks)]; l = bpy.data.lights.new('Room_Light%d' % j, 'POINT'); l.energy = 420; l.color = (1, .92, .8); l.shadow_soft_size = .15; St.link_obj(bpy.data.objects.new(l.name, l), c).location = (0, 4.75, 2.3)
    St.cam((2.25, 2.35, 1.72), (2.25, .6, 1.06), 50, 'Cam_Shop%d' % (j + 1), c)
bpy.data.scenes.remove(first)
for s in bpy.data.scenes: s.camera = next(o for o in s.objects if o.type == 'CAMERA')
bpy.context.window.scene = bpy.data.scenes['Food']
if a[0] == 'save':
    out = SRC + '/Blender/Props_Set5.blend'; bpy.ops.outliner.orphans_purge(do_recursive=True); bpy.context.preferences.filepaths.save_version = 0; bpy.ops.wm.save_as_mainfile(filepath=out)
    for i in bpy.data.images:
        if i.source == 'FILE': i.filepath = bpy.path.relpath(i.filepath)
    bpy.ops.wm.save_mainfile(compress=True); print('SAVED', out)
if len(a) > 5:
    St.use_gpu()
    for q in a[5].split(','): n, k = q.split(':'); s = bpy.data.scenes[n]; bpy.context.window.scene = s; s.cycles.samples = int(a[4]); St.shot('%s/%s.png' % (a[1], k[4:]), bpy.data.objects[k], s, w=int(a[2]), h=int(a[3])); print('DONE', k)
