# -*- coding: utf-8 -*-
# 게임으로 내보내기: 소품 10개 → Assets/Art/Town/Models/*.fbx, 색표 → Textures/Props, 골목 배치표 → town_layout.txt
# 실행: blender -b --factory-startup -P export_unity.py [-- layout]   (layout = 배치표만)
import sys, os; sys.dont_write_bytecode = True
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
from build_town import *

def split(me):
    """꼭짓점이 5개 이상인 면을 미리 삼각형으로 나눔 (유니티가 살짝 뒤틀린 면을 겹쳤다고 보고 버리는 일 막기)"""
    bm = bmesh.new(); bm.from_mesh(me); bmesh.ops.triangulate(bm, faces=[f for f in bm.faces if len(f.verts) > 4], ngon_method="EAR_CLIP"); bm.to_mesh(me); bm.free(); me.shade_flat()

def export(name, me):
    """앞면이 -Y인 블렌더 모양 → 유니티에서 앞면이 +Z. 회전·크기는 0·1로 깔끔하게"""
    p = model(name); os.makedirs(os.path.dirname(p), exist_ok=True); o = bpy.data.objects.new(name, me); bpy.context.scene.collection.objects.link(o)
    bpy.ops.object.select_all(action='DESELECT'); o.select_set(True); bpy.context.view_layer.objects.active = o
    split(me)
    bpy.ops.export_scene.fbx(filepath=p, use_selection=True, object_types={'MESH'}, apply_scale_options='FBX_SCALE_ALL', axis_forward='-Z', axis_up='Y', bake_space_transform=True, mesh_smooth_type='FACE', use_mesh_modifiers=False, bake_anim=False, path_mode='STRIP')
    bpy.data.objects.remove(o); return os.path.getsize(p)

def layout_text(P):
    """한 줄에 하나씩, 칸은 탭. H=집(x z 높이 색 1층 | 면:방향x,방향z,좌우뒤집기), C=문·창문(칸 이름 x y z 방향 크기), P=소품(이름 x y z 방향), F=바닥 칸(x z 대리석25칸)"""
    n = lambda v: '%.4f' % v; L = []
    for h in P['houses']: L.append(['H', n(h['x']), n(h['z']), n(h['h']), h['color'], h['ground'], ';'.join('%d,%d,%d' % (q['dx'], q['dz'], q['flip']) for q in h['sides'])])
    for c in P['cards']: L.append(['C', c['slot'], c['name'], n(c['x']), n(c['y']), n(c['z']), '%d' % c['yaw'], n(c['scale'])])
    for o in P['props']: L.append(['P', o['name'], n(o['x']), n(o['y']), n(o['z']), '%d' % o['yaw']])
    for f in P['floor']: L.append(['F', n(f['x']), n(f['z']), f['marble']])
    return '\n'.join('\t'.join(q) for q in L) + '\n'

if __name__ == '__main__':
    if sys.argv[-1] != 'layout':
        wipe(); make_palette(write=True)
        for n, (me, tris) in build().items(): b = [[f(v.co[i] for v in me.vertices) for f in (min, max)] for i in range(3)]; print('FBX %-22s 삼각형 %5d  %4d KB  크기 %s' % (n, tris, export(n, me) // 1024, ' x '.join('%.2f' % (q[1] - q[0]) for q in b)))
    P = layout(); f = os.path.join(HERE, 'town_layout.txt'); open(f, 'w', encoding='utf-8', newline='\n').write(layout_text(P)); print('LAYOUT', {k: len(v) for k, v in P.items()}, os.path.getsize(f) // 1024, 'KB')
