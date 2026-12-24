# -*- coding: utf-8 -*-
# 뒤집힌 면 찾기: 바깥 여러 방향에서 봤을 때 뒷면이 먼저 보이는 면이 있으면 알려 줌 (유니티에서는 그 자리가 검게 보임)
# 실행: blender -b --factory-startup -P check_faces.py
import sys, os; sys.dont_write_bytecode = True
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
from treasures import *
from pantry import *
from mathutils.bvhtree import BVHTree
import stage as St
St.wipe(); materials(); D = [V((math.cos(a) * math.cos(e), math.sin(a) * math.cos(e), math.sin(e))) for e in (.15, .6, 1.1, 1.5) for a in [2 * PI * i / 12 + .1 for i in range(12)]]; bad = 0
for f in ITEMS + [f for _, _, L in SETS for f, _ in L] + [f for _, L in GOODS + PANTRY for f, _ in L] + [f for f, _ in TREASURES] + [bottle_crate]:
    me = f(); T = BVHTree.FromPolygons([v.co for v in me.vertices], [list(p.vertices) for p in me.polygons]); hit = {}
    for p in me.polygons:
        if p.area < 2e-5: continue
        for d in D:
            if p.normal.dot(d) > -.15: continue        # 뒷면이 d 쪽에서 보이는 경우만
            _, _, i, _ = T.ray_cast(p.center + d * 3, -d, 4)
            if i == p.index: hit[i] = hit.get(i, 0) + 1
    h = [i for i, n in hit.items() if n > 1]; bad += len(h) > 0
    if h: print('FLIPPED %-22s %3d면 (전체 %d) 높이 %s' % (me.name, len(h), len(me.polygons), sorted({round(me.polygons[i].center.z, 2) for i in h})[:6]))
print('CHECKED, 문제 있는 모델', bad)
