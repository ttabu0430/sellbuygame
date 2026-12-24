# -*- coding: utf-8 -*-
# 게임으로 내보내기: Assets/Objects/<종류>/<이름>.fbx, 색표는 Assets/Objects/Materials/Palette.png
# 새 모델은 아래 FOLDER에서 알맞은 종류에 이름을 추가 (파일 이름 = 앞의 Item_/Prop_를 뺀 이름)
# 아이템은 두 부분: 0번 재질 = 몸통(카툰 칠), 1번 재질 = 뒤집은 껍데기(검은 윤곽선)
# 유리가 있는 아이템(사과주·보드카·우유)은 세 부분: 0번 몸통, 1번 유리(Item_Glass), 2번 윤곽선(Item_GlassOutline)
# 생필품(goods.py, pantry.py)은 Goods에, 보물(treasures.py)은 Treasures에, 동전(coins.py)은 Coins에, 무기 모양 모음(weapon_variants.py)은 Weapons/Swords, Daggers, Shields, Bows, Quivers에 저장
# 실행: blender -b --factory-startup -P export_unity.py [-- 이름 이름 ...]  (이름을 적으면 그 글자로 시작하는 모델만 내보냄. 예: Workbench Sword_)
import sys, os, shutil; sys.dont_write_bytecode = True
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
from prop_parts import *
from weapon_variants import SETS
from goods import GOODS
from treasures import TREASURES
from coins import COINS, COIN_LINE
from pantry import PANTRY, bottle_crate
import stage as St
LINE = .0045   # 윤곽선 두께 (미터)
OUT = os.path.normpath(SRC + '/../../Assets/Objects').replace('\\', '/')
FOLDER = {'Weapons': 'Sword Dagger Bow Quiver Shield', 'Goods': 'Candles Rope', 'Furniture': 'Counter DisplayStand DisplayPad Lamp LampChain Calendar Bed BackDoor Doorway BottleCrate', 'Workshop': 'Anvil Hammer Barrel Workbench'}
WHERE = {n: f for f, v in FOLDER.items() for n in v.split()}
St.wipe(); materials(); [os.makedirs(OUT + '/' + d, exist_ok=True) for d in [*FOLDER, 'Materials']]
def split(me):
    """꼭짓점이 5개 이상인 면을 미리 삼각형으로 나눔 (유니티가 살짝 뒤틀린 면을 겹쳤다고 보고 버리는 일 막기)"""
    bm = bmesh.new(); bm.from_mesh(me); bmesh.ops.triangulate(bm, faces=[f for f in bm.faces if len(f.verts) > 4], ngon_method="EAR_CLIP"); bm.to_mesh(me); bm.free(); me.shade_flat()

def with_line(me, t=LINE):
    line = outline(me, t); bm = bmesh.new(); bm.from_mesh(me); n = len(bm.faces); k = len(me.materials); bm.from_mesh(line); bm.faces.ensure_lookup_table()
    for f in bm.faces[n:]: f.material_index = k
    bm.to_mesh(me); bm.free(); me.materials.append(bpy.data.materials['Props_Outline']); me.shade_flat(); return me
VAR = [(f(), 'Weapons/%ss' % k) for k, _, L in SETS for f, _n in L]; WHERE.update({m.name.split('_', 1)[1]: d for m, d in VAR}); [os.makedirs(OUT + '/Weapons/%ss' % k, exist_ok=True) for k, _, _L in SETS]
GDS = [f() for _, L in GOODS + PANTRY for f, _n in L]; WHERE.update({m.name.split('_', 1)[1]: 'Goods' for m in GDS})
TRS = [f() for f, _n in TREASURES]; WHERE.update({m.name.split('_', 1)[1]: 'Treasures' for m in TRS}); os.makedirs(OUT + '/Treasures', exist_ok=True)
CNS = [f() for f, _n in COINS]; WHERE.update({m.name.split('_', 1)[1]: 'Coins' for m in CNS}); os.makedirs(OUT + '/Coins', exist_ok=True)   # 동전은 윤곽선이 더 얇음
ONLY = tuple(sys.argv[sys.argv.index('--') + 1:]) if '--' in sys.argv else ('',); want = lambda me: me.name.split('_', 1)[1].startswith(ONLY)
for me in [m for m in (f() for f in FURNITURE + [bottle_crate]) if want(m)] + [with_line(m) for m in [f() for f in ITEMS] + [m for m, _ in VAR] + GDS + TRS if want(m)] + [with_line(m, COIN_LINE) for m in CNS if want(m)]:   # 앞면이 -Y인 블렌더 모양 → 유니티에서 앞면이 +Z
    o = bpy.data.objects.new(me.name, me); bpy.context.scene.collection.objects.link(o); bpy.ops.object.select_all(action='DESELECT'); o.select_set(True); bpy.context.view_layer.objects.active = o; n = me.name.split('_', 1)[1]; p = '%s/%s/%s.fbx' % (OUT, WHERE[n], n)
    split(me)
    bpy.ops.export_scene.fbx(filepath=p, use_selection=True, object_types={'MESH'}, apply_scale_options='FBX_SCALE_ALL', axis_forward='-Z', axis_up='Y', bake_space_transform=True, mesh_smooth_type='FACE', use_mesh_modifiers=False, bake_anim=False, path_mode='STRIP')
    print('FBX %-20s %5d tris %d mats' % (me.name, sum(len(q.vertices) - 2 for q in me.polygons), len(me.materials)))
shutil.copyfile(PAL_PATH, OUT + '/Materials/Palette.png')
