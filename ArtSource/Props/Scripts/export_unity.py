# -*- coding: utf-8 -*-
# 게임으로 내보내기: Assets/Objects/<종류>/<이름>.fbx, 색표는 Assets/Objects/Materials/Palette.png
# 새 모델은 아래 FOLDER에서 알맞은 종류에 이름을 추가 (파일 이름 = 앞의 Item_/Prop_를 뺀 이름)
# 아이템은 두 부분: 0번 재질 = 몸통(카툰 칠), 1번 재질 = 뒤집은 껍데기(검은 윤곽선)
# 실행: blender -b --factory-startup -P export_unity.py
import sys, os, shutil; sys.dont_write_bytecode = True
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
from prop_parts import *
import stage as St
LINE = .0045   # 윤곽선 두께 (미터)
OUT = os.path.normpath(SRC + '/../../Assets/Objects').replace('\\', '/')
FOLDER = {'Weapons': 'Sword Dagger Bow', 'Goods': 'Candles Rope', 'Furniture': 'Counter DisplayStand DisplayPad Lamp LampChain Calendar Bed BackDoor Doorway', 'Workshop': 'Anvil Hammer Barrel'}
WHERE = {n: f for f, v in FOLDER.items() for n in v.split()}
St.wipe(); materials(); [os.makedirs(OUT + '/' + d, exist_ok=True) for d in [*FOLDER, 'Materials']]
def with_line(me):
    line = outline(me, LINE); bm = bmesh.new(); bm.from_mesh(me); n = len(bm.faces); bm.from_mesh(line); bm.faces.ensure_lookup_table()
    for f in bm.faces[n:]: f.material_index = 1
    bm.to_mesh(me); bm.free(); me.materials.append(bpy.data.materials['Props_Outline']); me.shade_flat(); return me
for me in [f() for f in FURNITURE] + [with_line(f()) for f in ITEMS]:   # 앞면이 -Y인 블렌더 모양 → 유니티에서 앞면이 +Z
    o = bpy.data.objects.new(me.name, me); bpy.context.scene.collection.objects.link(o); bpy.ops.object.select_all(action='DESELECT'); o.select_set(True); bpy.context.view_layer.objects.active = o; n = me.name.split('_', 1)[1]; p = '%s/%s/%s.fbx' % (OUT, WHERE[n], n)
    bpy.ops.export_scene.fbx(filepath=p, use_selection=True, object_types={'MESH'}, apply_scale_options='FBX_SCALE_ALL', axis_forward='-Z', axis_up='Y', bake_space_transform=True, mesh_smooth_type='FACE', use_mesh_modifiers=False, bake_anim=False, path_mode='STRIP')
    print('FBX %-20s %5d tris %d mats' % (me.name, sum(len(q.vertices) - 2 for q in me.polygons), len(me.materials)))
shutil.copyfile(PAL_PATH, OUT + '/Materials/Palette.png')
