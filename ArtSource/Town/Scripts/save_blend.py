# -*- coding: utf-8 -*-
# 블렌더 파일 저장(ArtSource/Town/Blender)과 미리보기 사진
# 실행: blender -b --factory-startup -P save_blend.py -- <Town_Alley|Town_Props> <save|-> [<사진폴더> <폭> <높이> <샘플> <장면:카메라,...>]
import sys, os; sys.dont_write_bytecode = True
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
from build_town import *
a = sys.argv[sys.argv.index('--') + 1:]; wipe(); first = bpy.context.scene; town = a[0] == 'Town_Alley'; build_town() if town else build_props(); bpy.data.scenes.remove(first)
if a[1] == 'save':
    if town: sky_light(1.0)
    out = '%s/Blender/%s.blend' % (SRC, a[0]); bpy.ops.outliner.orphans_purge(do_recursive=True); bpy.context.preferences.filepaths.save_version = 0; bpy.ops.wm.save_as_mainfile(filepath=out)
    for i in bpy.data.images:  # 그림은 게임이 쓰는 파일을 그대로 연결 (파일 하나만 고치면 둘 다 바뀜)
        if i.source == 'FILE': i.filepath = bpy.path.relpath(i.filepath)
    bpy.ops.wm.save_mainfile(compress=True); print('SAVED', out, os.path.getsize(out) // 1024, 'KB')
    if town: sky_light(2.6)
if len(a) > 6:
    use_gpu()
    for sc in a[6].split(','): n, c = sc.split(':'); s = bpy.data.scenes[n]; bpy.context.window.scene = s; s.cycles.samples = int(a[5]); shot('%s/%s.png' % (a[2], c), bpy.data.objects[c], s, w=int(a[3]), h=int(a[4])); print('DONE', c)
