# -*- coding: utf-8 -*-
# 골목 소품 10개(간판 4, 차양 4, 상자, 골목 끝 담)를 한눈에 보게 늘어놓은 장면 'Town_Props'
import sys, os; sys.dont_write_bytecode = True
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
from props import *; from stage import *

def coll(name, parent): c = bpy.data.collections.new(name); parent.children.link(c); return c
def put(name, me, M, c): o = bpy.data.objects.new(name, me); c.objects.link(o); o.matrix_world = M; return o
def box(name, x0, y0, z0, x1, y1, z1, mat, c):
    v = [(x, y, z) for z in (z0, z1) for y in (y0, y1) for x in (x0, x1)]; f = [(0, 2, 3, 1), (4, 5, 7, 6), (0, 1, 5, 4), (2, 6, 7, 3), (0, 4, 6, 2), (1, 3, 7, 5)]
    me = bpy.data.meshes.new(name); me.from_pydata(v, [], f); me.materials.append(mat); o = bpy.data.objects.new(name, me); c.objects.link(o); return o

def props_scene(R):
    s = bpy.data.scenes.new('Town_Props'); bpy.context.window.scene = s; root = s.collection
    A, G = coll('Assets', root), coll('Studio', root); wallm = flat_mat('Backing', '#BDB6AB')
    setup(s, samples=96); world(strength=.52); sun((-.45, .62, -.75), 2.35, (1, .95, .87), 11, 'Sun_Studio', G); cyclorama(w=70, coll=G)
    # 간판 (x=-14 부근): 벽 조각에 달아 옆에서 본 모습
    for k, n in SIGNS.items():
        x, z = -14 + ((k - 1) % 2) * 2.35 - 1.68, 2.66 - ((k - 1) // 2) * 1.5; m = T(x, 0, z) @ RZ(68)
        put(n, R[n][0], m, A); o = box('Backing', -.21, 0, -.84, .21, .1, .42, wallm, G); o.matrix_world = m; label(n, (x + .5, -.7, z - .95), .092, coll=G)
    cam((-14, -7.0, 2.1), (-13.97, 0, 1.6), 27.6, 'Cam_Signs', G)
    # 차양 (x=0 부근): 벽에 붙인 모습
    for k, n in AWNINGS.items():
        x, z = ((k - 1) % 2) * 3.35 - 1.675, 3.35 - ((k - 1) // 2) * 1.85; put(n, R[n][0], T(x, 1.0, z), A); label(n, (x, .985, z + .24), .125, coll=G)
    box('Backing', -6.2, 1.0, 0, 6.2, 1.12, 6, wallm, G); cam((-1.5, -8.6, 3.3), (0, .7, 2.0), 27, 'Cam_Awnings', G)
    # 상자와 담 (x=14 부근)
    put(END_WALL, R[END_WALL][0], T(14.85, 0, 0) @ RZ(-20), A); put(CRATE, R[CRATE][0], T(12.5, -.75, 0) @ RZ(26), A)
    label(END_WALL, (14.5, -2.1, .11), .14, coll=G); label(CRATE, (12.5, -2.1, .11), .14, coll=G)
    s.camera = cam((13.9, -8.4, 2.1), (13.95, 0, 1.12), 24, 'Cam_Crate_Wall', G); return s

def show_colors():
    """파일을 열었을 때 색이 바로 보이게"""
    for sc in bpy.data.screens:
        for ar in sc.areas:
            for sp in ar.spaces:
                if sp.type == 'VIEW_3D': sp.shading.type = 'MATERIAL'; sp.shading.use_scene_lights = True; sp.shading.use_scene_world = True; sp.overlay.show_floor = sp.overlay.show_axis_x = sp.overlay.show_axis_y = False

def build_props():
    make_palette(); R = build(); s = props_scene(R); show_colors(); bpy.context.window.scene = s; return {k: v[1] for k, v in R.items()}
