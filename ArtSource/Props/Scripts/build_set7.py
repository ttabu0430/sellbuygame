# -*- coding: utf-8 -*-
# 일곱째 묶음(금화·은화) 블렌더 파일과 미리보기. 실행: blender -b --factory-startup -P build_set7.py -- <save|-> [<사진폴더> <폭> <높이> <샘플>]
import sys, os, random; sys.dont_write_bytecode = True
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
from coins import *
import stage as St
a = sys.argv[sys.argv.index('--') + 1:]; St.wipe(); first = bpy.context.scene; materials(); T = bpy.data.materials['Props_Toon']; I = {}
for f, k in COINS: c = f(); c.materials[0] = T; I[k] = (c, outline(c, COIN_LINE)); print('PART', c.name, sum(len(p.vertices) - 2 for p in c.polygons), [round(x, 3) for x in (max(v.co.x for v in c.vertices) * 2, max(v.co.z for v in c.vertices))])
s = bpy.data.scenes.new('Coins'); bpy.context.window.scene = s; St.setup(s); C = bpy.data.collections.new('Coins'); s.collection.children.link(C); bpy.data.scenes.remove(first)
def put(k, p, r=(0, 0, 0)):
    for i, me in enumerate(I[k]): o = bpy.data.objects.new(me.name, me); o.location = p; o.rotation_euler = [math.radians(x) for x in r]; St.link_obj(o, C); o.visible_shadow = i == 0
s.world = St.world((.93, .93, .94), .7, 'World_Studio'); St.sun((.42, .6, -.8), 2.4, coll=C, name='Sun'); St.cyclorama('#B9B4AB', 60, -20, 8, 20, 3, C); random.seed(4)
for x, k in ((-.21, '금화'), (.21, '은화')):   # 레퍼런스와 같은 네 가지 모습: 앞면, 비스듬히, 옆으로 세움, 쌓음
    put(k, (x - .10, .20, R + .001), (90, 0, 0)); put(k, (x + .06, .22, .030), (32, 14, 0)); put(k, (x - .10, -.04, R + .001), (90, 0, 78))
    for i in range(5): put(k, (x + .06 + random.uniform(-.004, .004), -.05 + random.uniform(-.004, .004), i * (H + .001)), (0, 0, random.uniform(0, 60)))
St.cam((0, -1.7, 1.25), (0, .07, .045), 22, 'Cam_Coins', C); s.camera = bpy.data.objects['Cam_Coins']
if a[0] == 'save':
    out = SRC + '/Blender/Props_Set7.blend'; bpy.ops.outliner.orphans_purge(do_recursive=True); bpy.context.preferences.filepaths.save_version = 0; bpy.ops.wm.save_as_mainfile(filepath=out)
    for i in bpy.data.images:
        if i.source == 'FILE': i.filepath = bpy.path.relpath(i.filepath)
    bpy.ops.wm.save_mainfile(compress=True); print('SAVED', out)
if len(a) > 4: St.use_gpu(); s.cycles.samples = int(a[4]); St.shot(a[1] + '/Set7_1_Coins.png', s.camera, s, w=int(a[2]), h=int(a[3])); print('DONE')
