# -*- coding: utf-8 -*-
# 여덟째 묶음(음식·음료·재료 17개, 빈 병 상자) 블렌더 파일과 미리보기. 실행: blender -b --factory-startup -P build_set8.py -- <save|-> [<사진폴더> <폭> <높이> <샘플>]
# 유리병은 블렌더에서 윤곽선을 그리면 병 속이 검게 보여서 뺌 (게임에서는 Item_GlassOutline 재질이 그림)
import sys, os; sys.dont_write_bytecode = True
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
from pantry import *
import stage as St
a = sys.argv[sys.argv.index('--') + 1:]; St.wipe(); first = bpy.context.scene; materials(); T = bpy.data.materials['Props_Toon']; I = {}
L = [q for _, g in PANTRY for q in g if q[1] != '마시는 사과주']
for f, k in L:
    c = f(); glass = any(m.name == 'Props_Glass' for m in c.materials); c.materials[0] = T; I[k] = (c, None if glass else outline(c, .0045)); d = [round(max(v.co[i] for v in c.vertices) - min(v.co[i] for v in c.vertices), 2) for i in range(3)]; print('PART', c.name, sum(len(p.vertices) - 2 for p in c.polygons), d, '' if d[0] <= .6 and d[1] <= .5 else 'TOO BIG')
crate = bottle_crate(); print('PART', crate.name, sum(len(p.vertices) - 2 for p in crate.polygons)); s = bpy.data.scenes.new('Pantry'); bpy.context.window.scene = s; St.setup(s); C = bpy.data.collections.new('Pantry'); s.collection.children.link(C); bpy.data.scenes.remove(first)
def put(me, p, rz=0, sc=1.): o = bpy.data.objects.new(me.name, me); o.location = p; o.rotation_euler = (0, 0, math.radians(rz)); o.scale = (sc,) * 3; return St.link_obj(o, C)
s.world = St.world((.93, .93, .94), .7, 'World_Studio'); St.sun((.42, .6, -.8), 2.4, coll=C, name='Sun'); St.cyclorama('#B9B4AB', 60, -20, 8, 20, 3, C)
for i, (_, k) in enumerate(L):
    r = i // 6; x, y = (i % 6 - 2.5) * .46, -r * .84; put(I[k][0], (x, y, 0)); St.label(k, (x, y - .26, .004), .046, '#3A332C', (0, 0, 0), C)
    if I[k][1]: put(I[k][1], (x, y, 0)).visible_shadow = False
put(crate, (0, -2.72, 0), 20); [put(I['빈 사과주 병'][0], tuple(V((math.cos(math.radians(20)) * u - math.sin(math.radians(20)) * v, -2.72 + math.sin(math.radians(20)) * u + math.cos(math.radians(20)) * v, .030))), i * 67, .6) for i in range(11) for u, v in [((i % 5 - 2) * CRATE_CELL, (1.5 - i // 5) * CRATE_CELL)]]
St.cam((0, -6.2, 5.0), (0, -1.36, .06), 27, 'Cam_Pantry', C); s.camera = bpy.data.objects['Cam_Pantry']
if a[0] == 'save':
    out = SRC + '/Blender/Props_Set8.blend'; bpy.ops.outliner.orphans_purge(do_recursive=True); bpy.context.preferences.filepaths.save_version = 0; bpy.ops.wm.save_as_mainfile(filepath=out)
    for i in bpy.data.images:
        if i.source == 'FILE': i.filepath = bpy.path.relpath(i.filepath)
    bpy.ops.wm.save_mainfile(compress=True); print('SAVED', out)
if len(a) > 4: St.use_gpu(); s.cycles.samples = int(a[4]); s.cycles.transparent_max_bounces = 24; St.shot(a[1] + '/Set8_Pantry.png', s.camera, s, w=int(a[2]), h=int(a[3])); print('DONE')
