# -*- coding: utf-8 -*-
# 게임으로 내보내기: 가게 파츠 8개 → Assets/Art/Shop/Models/*.fbx, 색표 → Assets/Art/Shop/Textures/Shop_Palette.png
# 실행: blender -b --factory-startup -P export_unity.py
import sys, os, shutil; sys.dont_write_bytecode = True
sys.path[:0] = [os.path.dirname(os.path.abspath(__file__)), os.path.normpath(os.path.join(os.path.dirname(os.path.abspath(__file__)), '../../Town/Scripts'))]
from shop_parts import *
import stage as St
OUT = os.path.normpath(SRC + '/../../Assets/Art/Shop').replace('\\', '/')
St.wipe(); [os.makedirs(OUT + d, exist_ok=True) for d in ('/Models', '/Textures')]
for me in parts():   # 앞면이 -Y인 블렌더 모양 → 유니티에서 앞면이 +Z
    o = bpy.data.objects.new(me.name, me); bpy.context.scene.collection.objects.link(o); bpy.ops.object.select_all(action='DESELECT'); o.select_set(True); bpy.context.view_layer.objects.active = o; p = '%s/Models/%s.fbx' % (OUT, me.name)
    bpy.ops.export_scene.fbx(filepath=p, use_selection=True, object_types={'MESH'}, apply_scale_options='FBX_SCALE_ALL', axis_forward='-Z', axis_up='Y', bake_space_transform=True, mesh_smooth_type='FACE', use_mesh_modifiers=False, bake_anim=False, path_mode='STRIP')
    print('FBX %-20s %5d tris %4d KB' % (me.name, sum(len(q.vertices) - 2 for q in me.polygons), os.path.getsize(p) // 1024))
shutil.copyfile(PAL_PATH, OUT + '/Textures/Shop_Palette.png')
