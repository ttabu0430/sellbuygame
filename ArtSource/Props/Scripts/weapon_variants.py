# -*- coding: utf-8 -*-
# 무기 모양 모음: 검·단검·방패·활·화살통 각 10가지 (로우폴리). 색만 바꾼 것은 만들지 않음: 윤곽만 봐도 서로 달라야 함
# 배경은 서양 중세 판타지: 동양에서 온 무기 모양(쿠나이·일본도·사이·쿠크리·크리스·잠비야·초승달칼 등)은 만들지 않음
# 눕혀 놓는 물건: 긴 쪽이 X, 앞이 -Y, 바닥이 z=0. 만든 뒤 자동으로 가운데와 바닥에 맞춤. 길이는 0.76 m 이하(진열 칸 간격 0.8 m)
from prop_parts import *
from mathutils.bvhtree import BVHTree
Z = V((0, 0, 0)); PI = math.pi

# ---------------------------------------------------------------- 도구
VIEW = [V((math.cos(a) * math.cos(e), math.sin(a) * math.cos(e), math.sin(e))) for e in (.15, .6, 1.1, 1.5) for a in [2 * PI * i / 12 + .1 for i in range(12)]]
def faces_out(m):
    """뒤집힌 면 고치기: 뒷면만 보이는 면은 뒤집고, 양쪽이 다 보이는 얇은 면은 안쪽 면을 하나 더 붙임 (유니티는 뒷면을 안 그려서 검게 보임)"""
    vs = [p for q in m.f for p in q]; n = 0; ids = []
    for q in m.f: ids.append(list(range(n, n + len(q)))); n += len(q)
    T = BVHTree.FromPolygons(vs, ids); add = []
    for i, q in enumerate(m.f):
        o = sum(((q[k] - q[0]).cross(q[k + 1] - q[0]) for k in range(1, len(q) - 1)), V((0, 0, 0)))
        if o.length < 4e-5: continue
        o.normalize(); c = sum(q, V((0, 0, 0))) / len(q); see = [0, 0]
        for d in VIEW:
            if abs(o.dot(d)) > .15 and T.ray_cast(c + d * 3, -d, 4)[2] == i: see[o.dot(d) < 0] += 1
        if see[1] > 1 and not see[0]: q.reverse()
        elif see[1] > 1: add.append(([p - o * .002 for p in reversed(q)], m.c[i]))
    for q, c in add: m.f.append(q); m.c.append(c)
def done(m, name):
    m.f = [[V(p) for p in q] for q in m.f]; faces_out(m); faces_out(m); A = [[f(p[i] for q in m.f for p in q) for f in (min, max)] for i in range(3)]; o = V(((A[0][0] + A[0][1]) / 2, (A[1][0] + A[1][1]) / 2, A[2][0])); g = min(1, .74 / (A[0][1] - A[0][0])); m.f = [[(V(p) - o) * g for p in q] for q in m.f]; return m.build('Item_' + name)
def rib(m, pts, th, cu, cl, z=0., ridge=0., sh=0):
    """가운데가 솟은 납작한 띠: pts=[(x, y, 왼쪽 폭, 오른쪽 폭)]. 날·깃털·잎·활대에 씀. 폭이 0이면 뾰족한 끝"""
    P = [V((p[0], p[1], 0)) for p in pts]; n = len(P); R = []
    for i in range(n):
        t = (P[min(i + 1, n - 1)] - P[max(i - 1, 0)]).normalized(); k = V((-t.y, t.x, 0)); a, b = pts[i][2:]; h = th if a + b > 1e-6 else 0; c = P[i] + k * ((a if ridge > 0 else b) * ridge); R.append((P[i] + k * a + UP * z, c + UP * z, P[i] - k * b + UP * z, h, k))
    for (a, c, b, h, k), (a2, c2, b2, h2, k2) in zip(R, R[1:]):
        for s in (1, -1):
            for e, e2, col, d in ((a, a2, cu, k), (b, b2, cl, -k)):
                q = [c + UP * h * s, c2 + UP * h2 * s, e2, e]; q = [p for j, p in enumerate(q) if (p - q[j - 1]).length > 1e-6]
                if len(q) > 2: m.face(q, col, sh + (0 if s > 0 else -1), d * .3 + UP * s)
    for r, d in ((R[0], P[0] - P[1]), (R[-1], P[-1] - P[-2])):
        if r[3]: m.face([r[0], r[1] + UP * r[3], r[2], r[1] - UP * r[3]], cu, sh - 1, d)
def slab(m, P, z0, z1, col, sh=0, k=1., side=None):
    """눕힌 판: 위에서 본 꼭짓점 P=[(x, y)], k<1이면 윗면이 좁아져 모서리가 깎임"""
    c = V((sum(p[0] for p in P) / len(P), sum(p[1] for p in P) / len(P), 0)); B = [V((x, y, z0)) for x, y in P]; T = [c + (V((x, y, 0)) - c) * k + UP * z1 for x, y in P]; a = sum(P[i][0] * P[(i + 1) % len(P)][1] - P[(i + 1) % len(P)][0] * P[i][1] for i in range(len(P)))
    m.face(T, col, sh + 1, UP); m.face(B, col, sh - 1, -UP)
    for i in range(len(P)): j = (i + 1) % len(P); e = B[j] - B[i]; m.face([B[i], B[j], T[j], T[i]], side or col, sh, V((e.y, -e.x, 0)) * (1 if a > 0 else -1))
def ngon(n, r, rot=0., c=(0, 0), ry=None): return [(c[0] + r * math.cos(rot + 2 * PI * i / n), c[1] + (ry or r) * math.sin(rot + 2 * PI * i / n)) for i in range(n)]
def ball(m, c, r, col, k=6, sq=1.): m.lathe([(0, -r * sq, col, 0), (r * .8, -r * .6 * sq, col, 0), (r, 0, col, 0), (r * .7, r * .7 * sq, col, 0), (0, r * sq, col, 0)], k, c, PI / k)
def gem(m, c, r, col, k=6, h=.6): m.lathe([(0, -r * h, col, 0), (r, 0, col, 0), (r * .55, r * h, col, 0), (0, r * h, col, 1)], k, c, PI / k)
def ring(m, c, r, w, h, col, k=8, col2=None):
    """눕힌 고리"""
    x, y, z = c; I, O = ngon(k, r - w, PI / k, (x, y)), ngon(k, r, PI / k, (x, y))
    for i in range(k):
        j = (i + 1) % k; o = V((O[i][0] + O[j][0] - 2 * x, O[i][1] + O[j][1] - 2 * y, 0)); q = col2 if col2 and i % 2 else col; F = lambda A, i, s: V((*A[i], z + s * h / 2))
        for s in (1, -1): m.face([F(I, i, s), F(I, j, s), F(O, j, s), F(O, i, s)], q, s, UP * s)
        m.face([F(O, i, 1), F(O, j, 1), F(O, j, -1), F(O, i, -1)], q, 0, o); m.face([F(I, i, 1), F(I, j, 1), F(I, j, -1), F(I, i, -1)], q, -1, -o)
def tube(m, prof, k=8, col='leather', z=0., rot=None, y=0.):
    """X축으로 누운 통. prof=[(x, 반지름)], col은 색 이름 또는 (칸 i, 옆면 j) → 색"""
    rot = PI / k if rot is None else rot; P = lambda x, r, j: V((x, y + r * math.cos(rot + 2 * PI * j / k), z + r * math.sin(rot + 2 * PI * j / k)))
    for i, ((x0, r0), (x1, r1)) in enumerate(zip(prof, prof[1:])):
        for j in range(k):
            q = [P(x0, r0, j), P(x0, r0, j + 1), P(x1, r1, j + 1), P(x1, r1, j)]; q = [p for a, p in enumerate(q) if (p - q[a - 1]).length > 1e-6]
            if len(q) < 3: continue
            a = rot + 2 * PI * (j + .5) / k; o = V((r0 - r1, math.cos(a) * (x1 - x0), math.sin(a) * (x1 - x0))); m.face(q, col(i, j) if callable(col) else col, 1 if o.normalized().z > .6 else -1 if o.normalized().z < -.3 else 0, o)
def band(m, x, r, w, col, k=8, z=0., rot=None): tube(m, [(x, r - .015), (x, r), (x + w, r), (x + w, r - .015)], k, col, z, rot)
def hilt(m, L, r, col, bcol, nb, pr, pcol):
    """손잡이: 날이 시작되는 x=0에서 -X로 L만큼"""
    tube(m, [(-L, 0), (-L, r), (-L / 2, r * 1.12), (0, r), (0, 0)], 6, col); [band(m, -L + L * (i + .5) / nb - .005, r * 1.28, .011, bcol, 6) for i in range(nb)]
    if pr: tube(m, [(-L - pr * 1.6, 0), (-L - pr * 1.4, pr * .6), (-L - pr * .8, pr), (-L - .1 * pr, pr * .6), (-L, 0)], 6, pcol)
def arc(x0, x1, f, n): return [(x0 + (x1 - x0) * i / n, f(i / n)) for i in range(n + 1)]
def both(fn): fn(1); fn(-1)

# ---------------------------------------------------------------- 검
def sword_gladius():
    m = Prop(101); rib(m, [(0, 0, .05, .05), (.08, 0, .042, .042), (.20, 0, .050, .050), (.32, 0, .066, .066), (.40, 0, .05, .05), (.50, 0, 0, 0)], .018, 'steel', 'steel2'); m.box((-.012, 0, 0), .055, .17, .075, .02, 'bronze'); hilt(m, .15, .024, 'bone', 'bone2', 3, .046, 'bronze'); return done(m, 'Sword_Gladius')
def sword_rapier():
    m = Prop(102); rib(m, [(0, 0, .017, .017), (.40, 0, .012, .012), (.54, 0, 0, 0)], .012, 'steel', 'steel2'); tube(m, [(.055, .018), (.045, .062), (.01, .088), (-.018, .092), (-.018, .08), (.0, .0)], 8, 'gold')
    both(lambda s: (m.sweep([(-.015, 0, 0), (-.015, s * .135, 0)], UP, .016, .016, 'gold'), ball(m, (-.015, s * .145, 0), .019, 'gold'))); m.sweep([(-.01, -.088, 0), (-.06, -.098, 0), (-.13, -.075, 0), (-.175, -.015, 0)], UP, .016, .016, 'gold'); hilt(m, .17, .019, 'navy', 'steel2', 3, .028, 'gold'); return done(m, 'Sword_Rapier')
def sword_executioner():
    m = Prop(103); rib(m, [(0, 0, .052, .052), (.44, 0, .052, .052), (.47, 0, .034, .034)], .015, 'steel', 'steel2'); m.sweep([(.0, 0, .015), (.26, 0, .015)], UP, .016, .010, 'black2'); [m.lathe([(.014, .008, 'black', 0), (.014, .0185, 'black', 0), (0, .0185, 'black', 0)], 8, (x, y, 0)) for x, y in ((.33, 0), (.39, .022), (.39, -.022))]
    m.box((-.014, 0, 0), .034, .235, .038, .009, 'black2'); hilt(m, .185, .023, 'crimson', 'black', 4, 0, 'gold'); tube(m, [(-.25, 0), (-.25, .030), (-.225, .042), (-.185, .022), (-.18, 0)], 6, 'gold'); return done(m, 'Sword_Executioner')
def sword_broken():
    m = Prop(104); rib(m, [(0, 0, .046, .046), (.12, 0, .045, .045), (.21, 0, .044, .044)], .017, 'steel2', 'silver'); [rib(m, [(.205, y0, w, w), (x, y1, 0, 0)], .013, a, b) for y0, w, x, y1, a, b in ((.026, .018, .345, .036, 'steel2', 'silver'), (-.001, .015, .255, .002, 'silver', 'steel2'), (-.028, .016, .30, -.038, 'steel2', 'silver'))]
    [slab(m, [(x + dx * r, y + dy * r) for dx, dy in ((-1, -.3), (-.2, -.9), (.9, -.5), (.7, .6), (-.4, .8))], .004, .0185, 'bronze2') for x, y, r in ((.06, .018, .020), (.15, -.020, .024))]
    m.sweep([(.030, -.115, 0), (-.012, -.055, 0), (-.012, .055, 0), (-.045, .105, 0)], UP, .034, .036, 'bronze', .008); hilt(m, .17, .023, 'leather2', 'bone2', 4, .038, 'bronze2'); m.sweep([(-.06, -.02, .0), (-.075, -.075, -.012), (-.055, -.125, -.018), (-.085, -.16, -.018)], UP, .034, .010, 'bone'); return done(m, 'Sword_Broken')
def sword_claymore():
    m = Prop(105); rib(m, [(0, 0, .042, .042), (.40, 0, .034, .034), (.48, 0, 0, 0)], .018, 'steel', 'steel2'); m.sweep([(.0, 0, .018), (.30, 0, .018)], UP, .014, .010, 'sky')
    def arm(s):
        m.sweep([(-.02, 0, 0), (.085, s * .15, 0)], UP, .034, .036, 'black2', .006)
        for a in range(4): t = a * PI / 2 + .97 * s; ring(m, (.105 + .024 * math.cos(t), s * .178 + .024 * math.sin(t), 0), .023, .012, .026, 'gold', 6)
    both(arm); hilt(m, .215, .021, 'grip_blue', 'gold', 2, .036, 'black2'); return done(m, 'Sword_Claymore')
def sword_flame():
    m = Prop(106); n = 13; rib(m, [(.035 * i, .020 * math.sin(i * PI / 2), .040 - .0012 * i, .040 - .0012 * i) for i in range(n)] + [(.48, 0, 0, 0)], .018, 'flame', 'ember'); ring(m, (-.02, 0, 0), .098, .026, .036, 'crimson', 10); ball(m, (-.02, 0, 0), .040, 'flame', 6, .8); m.sweep([(-.02, -.08, 0), (-.02, .08, 0)], UP, .022, .022, 'crimson', .005)
    hilt(m, .17, .022, 'black', 'ember', 3, 0, 'crimson'); rib(m, [(-.16, 0, .02, .02), (-.19, .008, .034, .034), (-.225, -.004, .018, .018), (-.26, .012, 0, 0)], .026, 'ember', 'crimson'); return done(m, 'Sword_Flame')
def sword_cleaver():
    m = Prop(107); P = [(.0, .030), (.26, .040), (.345, .072), (.395, .062), (.46, -.045), (.40, -.105), (.27, -.092), (.05, -.046), (0, -.040)]; slab(m, P, -.013, .013, 'steel2'); E = [(.05, -.046), (.27, -.092), (.40, -.105), (.46, -.045), (.432, -.040), (.385, -.074), (.27, -.062), (.05, -.024)]; slab(m, E, .010, .016, 'steel'); slab(m, E, -.016, -.010, 'steel'); m.sweep([(.02, .012, .013), (.27, .008, .013)], UP, .014, .008, 'black2')
    m.sweep([(.040, -.120, 0), (-.012, -.085, 0), (-.012, .085, 0), (-.060, .120, 0)], UP, .030, .036, 'bronze', .008); hilt(m, .165, .023, 'leather2', 'gold', 3, 0, 'bronze'); m.lathe([(.0, -.022, 'bronze', 0), (.044, -.022, 'bronze', 0), (.044, .022, 'bronze', 0), (.022, .026, 'gold', 0), (0, .032, 'gold', 0)], 10, (-.20, 0, 0)); return done(m, 'Sword_Falchion')
def sword_crystal():
    m = Prop(108); both(lambda s: (rib(m, [(.02, s * .030, .030, .030), (.12, s * .052, .034, .034), (.30, s * .060, .026, .026), (.46 if s > 0 else .38, s * .040, 0, 0)], .026, *(('ice3', 'ice') if s > 0 else ('ice', 'ice2'))), rib(m, [(-.005, s * .03, .018, .018), (.02, s * .09, .026, .026), (.075, s * .155, 0, 0)], .022, 'ice2', 'ice2')))
    gem(m, (.02, 0, .008), .052, 'sky', 6, .7); rib(m, [(.10, 0, 0, 0), (.15, 0, .012, .012), (.22, 0, 0, 0)], .014, 'white', 'white'); hilt(m, .15, .021, 'navy', 'silver', 3, 0, 'ice'); rib(m, [(-.145, 0, .015, .015), (-.175, 0, .036, .036), (-.225, 0, 0, 0)], .030, 'ice3', 'ice2'); return done(m, 'Sword_Crystal')
def sword_demon():
    m = Prop(109); rib(m, [(0, 0, .040, .040), (.40, 0, .034, .034), (.49, 0, 0, 0)], .016, 'black2', 'black'); rib(m, [(.03, 0, .012, .012), (.36, 0, .010, .010), (.42, 0, 0, 0)], .024, 'crimson', 'crimson')
    both(lambda s: [rib(m, [(x - .05, s * .024, .014, .014), (x, s * .05, .016, .016), (x + h * .2, s * (.05 + h), 0, 0)], .012, 'black2', 'black2') for x, h in ((.12, .055), (.23, .045), (.33, .035))])
    both(lambda s: rib(m, [(-.012, 0, .032, .032), (-.02, s * .07, .028, .028), (.02, s * .125, .020, .020), (.09, s * .135, 0, 0)], .026, 'crimson', 'crimson')); gem(m, (0, 0, .012), .034, 'flame', 6, .8); hilt(m, .16, .022, 'black', 'crimson', 3, 0, 'black'); both(lambda s: rib(m, [(-.155, 0, .018, .018), (-.19, s * .025, .014, .014), (-.215, s * .06, 0, 0)], .022, 'crimson', 'crimson')); return done(m, 'Sword_Demon')
def sword_wing():
    m = Prop(110); rib(m, [(0, 0, .034, .034), (.36, 0, .040, .040), (.41, 0, .030, .030), (.48, 0, 0, 0)], .017, 'white', 'silver'); rib(m, [(.0, 0, .013, .013), (.30, 0, .009, .009), (.36, 0, 0, 0)], .023, 'gold', 'gold')
    both(lambda s: [rib(m, [(-.01, s * .02, .018, .018), (x * .5, s * (y * .55 + .01), .026, .026), (x, s * y, 0, 0)], t, c, c) for x, y, t, c in ((.13, .15, .014, 'white'), (.06, .175, .018, 'bone'), (-.02, .165, .022, 'gold'))]); gem(m, (0, 0, .012), .040, 'sky', 6, .7); hilt(m, .16, .020, 'white', 'gold', 3, .034, 'gold'); return done(m, 'Sword_Wing')

# ---------------------------------------------------------------- 단검
def dagger_rondel():
    m = Prop(111); rib(m, [(0, 0, .024, .024), (.27, 0, 0, 0)], .020, 'steel', 'steel2')
    for x in (-.010, -.145): tube(m, [(x - .010, 0), (x - .010, .060), (x + .010, .060), (x + .010, 0)], 10, 'gold')
    tube(m, [(-.135, .020), (-.10, .027), (-.05, .024), (-.02, .020)], 6, 'plum'); band(m, -.082, .032, .012, 'gold', 6); ball(m, (-.165, 0, 0), .018, 'crimson'); return done(m, 'Dagger_Rondel')
def dagger_stiletto():
    m = Prop(112); rib(m, [(0, 0, .016, .016), (.28, 0, 0, 0)], .016, 'steel', 'steel2'); m.sweep([(0, -.085, 0), (0, .085, 0)], UP, .018, .020, 'silver', .004); both(lambda s: ball(m, (0, s * .092, 0), .020, 'silver')); tube(m, [(-.13, 0), (-.13, .014), (-.09, .024), (-.05, .014), (-.02, .022), (0, .012)], 6, 'amethyst'); ball(m, (-.15, 0, 0), .027, 'silver'); return done(m, 'Dagger_Stiletto')
def dagger_bat():
    m = Prop(113); rib(m, [(0, 0, .022, .022), (.05, 0, .034, .034), (.17, 0, .024, .024), (.25, 0, 0, 0)], .017, 'steel', 'steel2'); m.sweep([(.01, 0, .015), (.15, 0, .014)], UP, .012, .010, 'crimson')
    def wing(s):
        slab(m, [(x, s * y) for x, y in ((-.020, .010), (-.050, .075), (-.038, .100), (.030, .165), (.004, .112), (.062, .118), (.022, .076), (.070, .068), (.026, .042), (.030, .012))], -.008, .009, 'amethyst')
        m.sweep([(-.012, s * .010, .010), (-.046, s * .080, .010), (.030, s * .165, .004)], UP, .015, .016, 'plum', .003); [m.sweep([(-.040, s * .082, .010), (x, s * y, .006)], UP, .009, .010, 'plum') for x, y in ((.062, .118), (.070, .068))]; rib(m, [(-.040, s * .082, .008, .008), (-.078, s * .102, 0, 0)], .012, 'bone', 'bone')
    both(wing); m.box((-.010, 0, 0), .040, .036, .046, .010, 'plum'); both(lambda s: rib(m, [(.004, s * .010, .008, .008), (.036, s * .020, 0, 0)], .010, 'plum', 'plum', z=.014)); [m.lathe([(.006, .018, 'flame', 0), (.005, .028, 'flame', 0), (0, .029, 'flame', 0)], 5, (-.004, y, 0)) for y in (-.010, .010)]
    hilt(m, .135, .019, 'black2', 'crimson', 3, 0, 'plum'); gem(m, (-.150, 0, -.004), .028, 'crimson', 6, .8); return done(m, 'Dagger_Bat')
def dagger_sickle():
    m = Prop(114); C = lambda a, R=.098: (R * math.sin(a), R - R * math.cos(a)); rib(m, [(*C(a), w * .45, w) for a, w in ((-.05, .018), (.5, .030), (1.1, .036), (1.75, .034), (2.4, .026), (3.0, .016))] + [(*C(3.75), 0, 0)], .014, 'gold', 'flame', ridge=.4)
    m.sweep([(.0, 0, 0), (-.10, 0, 0), (-.185, -.012, 0)], UP, .036, .034, 'log', .009); band(m, -.022, .028, .024, 'bronze', 6); band(m, -.150, .028, .014, 'bronze', 6); [rib(m, [(-.045, -.010, .004, .004), (-.045 + dx * .5, -.010 + dy * .5, .017, .017), (-.045 + dx, -.010 + dy, 0, 0)], .008, 'leaf', 'leaf2', z=.016) for dx, dy in ((-.055, -.055), (.012, -.075), (-.075, .035))]; [ball(m, p, .011, 'white', 5) for p in ((-.050, -.018, .026), (-.036, -.012, .026), (-.045, .002, .026))]; return done(m, 'Dagger_Sickle')
def dagger_wide():
    m = Prop(115); rib(m, [(0, 0, .088, .088), (.10, 0, .062, .062), (.20, 0, .030, .030), (.255, 0, 0, 0)], .014, 'steel', 'steel2'); [m.sweep([(.012, y, .013 - abs(y) * .10), (L, y * .55, .013 - abs(y) * .06)], UP, .010, .009, 'gold') for y, L in ((-.045, .10), (0, .17), (.045, .10))]
    m.sweep([(.030, -.112, 0), (-.008, -.075, 0), (-.008, .075, 0), (.030, .112, 0)], UP, .028, .034, 'gold', .007); slab(m, [(-.015, .024), (-.045, .016), (-.075, .026), (-.105, .016), (-.130, .040), (-.158, .030), (-.170, 0), (-.158, -.030), (-.130, -.040), (-.105, -.016), (-.075, -.026), (-.045, -.016), (-.015, -.024)], -.018, .018, 'bone', 0, .94); [m.lathe([(.009, .015, 'crimson', 0), (.009, .024, 'crimson', 0), (0, .024, 'crimson', 0)], 6, (x, 0, 0)) for x in (-.045, -.090, -.140)]; return done(m, 'Dagger_Wide')
def dagger_breaker():
    m = Prop(116); T = [(0, .012)]
    for i in range(6): x = .022 + .032 * i; T += [(x, .012), (x + .002, .054 - .002 * i), (x + .018, .058 - .002 * i), (x + .018, .012)]
    slab(m, T + [(.235, .012), (.275, -.012), (.235, -.030), (0, -.034)], -.012, .012, 'steel2'); [slab(m, [(0, -.034), (.235, -.030), (.275, -.012), (.235, -.014), (0, -.016)], a, b, 'steel') for a, b in ((.010, .015), (-.015, -.010))]
    m.sweep([(.035, -.110, 0), (-.008, -.080, 0), (-.008, .080, 0), (.035, .110, 0)], UP, .022, .026, 'gold', .005); both(lambda s: ball(m, (.038, s * .113, 0), .016, 'gold')); hilt(m, .125, .019, 'navy', 'silver', 3, .028, 'gold'); return done(m, 'Dagger_Breaker')
def dagger_hunter():
    m = Prop(117); slab(m, [(0, .026), (.03, .026), (.04, .016), (.052, .028), (.064, .016), (.076, .028), (.088, .016), (.10, .028), (.15, .028), (.20, .0), (.225, -.004), (.19, -.026), (.14, -.036), (0, -.030)], -.011, .011, 'steel2'); [slab(m, [(.0, -.030), (.14, -.036), (.19, -.026), (.225, -.004), (.18, -.012), (.13, -.018), (0, -.014)], a, b, 'steel') for a, b in ((.009, .014), (-.014, -.009))]
    slab(m, [(0, .034), (-.018, .034), (-.03, .022), (-.13, .026), (-.15, .010), (-.15, -.030), (-.12, -.030), (-.105, -.018), (-.085, -.028), (-.065, -.018), (-.045, -.028), (-.02, -.040), (0, -.040)], -.020, .020, 'orange', 0, .94); [m.lathe([(.008, .015, 'steel2', 0), (.008, .024, 'steel2', 0), (0, .024, 'steel2', 0)], 6, (x, .003, 0)) for x in (-.04, -.115)]; return done(m, 'Dagger_Hunter')
def dagger_key():
    m = Prop(118); rib(m, [(0, 0, .015, .015), (.20, 0, .015, .015), (.265, 0, 0, 0)], .015, 'gold', 'bronze'); [slab(m, [(x, -.010), (x, -.010 - h), (x + .020, -.010 - h), (x + .020, -.010)], -.009, .009, 'gold') for x, h in ((.095, .042), (.130, .060), (.165, .042))]; tube(m, [(-.035, 0), (-.035, .030), (-.020, .036), (.005, .026), (.005, 0)], 8, 'silver'); tube(m, [(-.090, .017), (-.030, .017)], 6, 'bronze'); band(m, -.068, .026, .014, 'silver', 6)
    [ring(m, (-.135 + dx, dy, 0), .040, .015, .026, 'gold', 8) for dx, dy in ((0, .042), (0, -.042), (-.058, 0))]; gem(m, (-.128, 0, .010), .026, 'crimson', 6, .7); return done(m, 'Dagger_Key')
def dagger_shard():
    m = Prop(119); rib(m, [(0, .0, .022, .022), (.06, .004, .048, .036), (.15, -.004, .028, .034), (.25, .006, 0, 0)], .030, 'amethyst2', 'amethyst', ridge=.3)
    for x, y, a, L, w in ((.02, .02, 62, .10, .018), (.02, -.02, -50, .12, .020), (.0, .015, 118, .07, .016), (.0, -.015, -125, .065, .015)): d = (math.cos(math.radians(a)), math.sin(math.radians(a))); rib(m, [(x, y, w * .6, w * .6), (x + d[0] * L * .4, y + d[1] * L * .4, w, w), (x + d[0] * L, y + d[1] * L, 0, 0)], w, 'amethyst2', 'amethyst')
    m.sweep([(0, 0, 0), (-.06, .006, 0), (-.13, -.004, 0)], UP, .034, .032, 'bone', .008); [m.sweep([(x, y - .02, 0), (x + .02, y + .02, 0)], UP, .010, .040, 'plum') for x, y in ((-.04, .003), (-.07, .005), (-.10, .0))]; rib(m, [(-.12, -.003, .014, .014), (-.145, -.004, .026, .026), (-.18, -.004, 0, 0)], .022, 'amethyst2', 'amethyst'); return done(m, 'Dagger_Shard')
def dagger_fang():
    m = Prop(120); rib(m, [(-.01, 0, .042, .042), (.06, .0, .038, .038), (.13, -.014, .028, .028), (.19, -.045, .016, .016), (.225, -.085, 0, 0)], .026, 'bone', 'bone2'); r = lambda i: .046 if i % 2 else .034; tube(m, [(-.045, .02), (-.04, .046), (-.015, .052), (.012, .036), (.0, .02)], 9, lambda i, j: 'fur' if (i + j) % 2 else 'fur2')
    [rib(m, [(.0, y, .010, .010), (.035 + .008 * (i % 2), y * 1.12, 0, 0)], .012, 'fur', 'fur2', z=.018) for i, y in enumerate((-.036, -.012, .014, .038))]; tube(m, [(-.13, 0), (-.13, .024), (-.04, .021)], 6, 'leather'); [band(m, x, .028, .010, 'leather2', 6) for x in (-.115, -.09, -.065)]; ball(m, (-.145, 0, 0), .028, 'bone')
    for a, L, c in ((-150, .11, 'crimson'), (-125, .09, 'sky')): d = (math.cos(math.radians(a)), math.sin(math.radians(a))); rib(m, [(-.13, -.015, .004, .004), (-.13 + d[0] * L * .55, -.015 + d[1] * L * .55, .018, .018), (-.13 + d[0] * L, -.015 + d[1] * L, 0, 0)], .007, c, c, z=-.012)
    return done(m, 'Dagger_Fang')

# ---------------------------------------------------------------- 방패
def shell(m, P, L, ctr=(0, 0)):
    """볼록한 방패: L=[(배율, 높이, 색 또는 면 번호→색)] 바깥에서 안으로"""
    n = len(P); C = V((*ctr, 0)); R = lambda k, z: [C + (V((x, y, 0)) - C) * k + UP * z for x, y in P]; m.face(R(L[0][0], L[0][1]), 'panel', -1, -UP)
    for (k0, z0, c), (k1, z1, _) in zip(L, L[1:]):
        a, b = R(k0, z0), R(k1, z1)
        for i in range(n):
            j = (i + 1) % n; q = [a[i], a[j], b[j], b[i]]; q = [p for t, p in enumerate(q) if (p - q[t - 1]).length > 1e-6]
            if len(q) > 2: g = sum(q, Z) / len(q) - C; m.face(q, c(i) if callable(c) else c, 0 if g.y < 0 else 1, V((g.x, g.y, 0)) * (1 if z1 >= z0 else -1) * (.2 if k0 != k1 else 1) + UP * (1 if k0 != k1 else 0))
def shield_round():
    m = Prop(121); r = .275; n = 16; h = .034
    for i in range(6):       # 널빤지
        y0, y1 = -.264 + .088 * i, -.264 + .088 * (i + 1); a, b = [math.sqrt(max(0, .264 ** 2 - y * y)) for y in (y0, y1)]; P = [(-a, y0 + .002), (a, y0 + .002), (b, y1 - .002), (-b, y1 - .002)]; P = [p for j, p in enumerate(P) if math.dist(p, P[j - 1]) > .01]; slab(m, P, 0, h, ('crimson', 'bone')[i % 2])
    ring(m, (0, 0, .022), r, .028, .044, 'black2', n); m.lathe([(.085, .02, 'black2', 0), (.085, .046, 'steel', 0), (.062, .078, 'steel', 0), (0, .094, 'steel', 0)], 8, (0, 0, 0), PI / 8); [m.lathe([(.013, .04, 'steel', 0), (.009, .054, 'steel', 0), (0, .056, 'steel', 0)], 5, (*p, 0)) for p in ngon(8, .261, PI / 8)]; return done(m, 'Shield_Round')
def shield_buckler():
    m = Prop(122); shell(m, ngon(10, .175), [(1, 0, 'gold'), (1, .024, 'gold'), (.88, .034, 'steel2'), (.86, .026, 'steel'), (.60, .052, 'gold'), (.56, .060, 'gold'), (.46, .060, 'steel2'), (.44, .050, 'steel'), (.22, .066, 'gold'), (.18, .095, 'gold'), (0, .165, 'gold')]); return done(m, 'Shield_Buckler')
def shield_kite():
    m = Prop(123); P = [(0, .28), (.10, .265), (.165, .20), (.17, .11), (.115, -.06), (0, -.30), (-.115, -.06), (-.17, .11), (-.165, .20), (-.10, .265)]; shell(m, P, [(1, 0, 'gold'), (1, .030, 'gold'), (.90, .040, 'gold'), (.87, .032, 'leaf2'), (0, .044, 'leaf2')], (0, .05))
    for y in (.13, .02, -.09): w = .118 if y > .1 else .088 if y > 0 else .042; slab(m, [(-w, y - w * .55), (0, y), (w, y - w * .55), (w, y - w * .55 + .045), (0, y + .045), (-w, y - w * .55 + .045)], .03, .054, 'lime')
    return done(m, 'Shield_Kite')
def shield_tower():
    m = Prop(124); X = (-.18, -.115, -.04, .04, .115, .18); H = (.0, .040, .062, .062, .040, .0); y0, y1 = -.285, .285; t = .024
    for i in range(5):
        a, b = X[i], X[i + 1]; za, zb = H[i], H[i + 1]; F = lambda x, y, z: V((x, y, z)); c = 'gold' if i == 2 else 'red'
        m.face([F(a, y0, za + t), F(b, y0, zb + t), F(b, y1, zb + t), F(a, y1, za + t)], c, (1, 1, 0, 0, -1)[i], UP); m.face([F(a, y0, za), F(b, y0, zb), F(b, y1, zb), F(a, y1, za)], 'panel', -1, -UP)
        for y, d in ((y0, -1), (y1, 1)): m.face([F(a, y, za), F(b, y, zb), F(b, y, zb + t), F(a, y, za + t)], c, 0, (0, d, 0))
    for y in (y0 + .018, y1 - .018): m.sweep([(x, y, z + t) for x, z in zip(X, H)], UP, .044, .026, 'gold', .005)
    both(lambda s: m.sweep([(s * .18, y0, .012), (s * .18, y1, .012)], UP, .030, .036, 'gold', .005)); m.box((0, 0, .095), .13, .16, .05, .022, 'steel'); both(lambda s: [m.sweep([(s * .055, y, .092), (s * .115, y * 1.5, .070), (s * .165, y * 1.9, .040)], UP, .024, .016, 'flame') for y in (-.10, .10)]); return done(m, 'Shield_Tower')
def shield_hex():
    m = Prop(125); shell(m, ngon(6, .27, PI / 6), [(1, 0, 'steel2'), (1, .050, 'steel2'), (.88, .064, 'steel2'), (.80, .064, 'steel2'), (.76, .046, 'orange'), (0, .046, 'orange')]); slab(m, [(-.105, .03), (.105, .03), (.125, .055), (.125, .115), (-.125, .115), (-.125, .055)], .04, .078, 'black2', 0, .93); slab(m, [(-.024, .032), (-.024, -.15), (.024, -.15), (.024, .032)], .04, .068, 'bone', 0, .95)
    [m.lathe([(.030, .055, 'black2', 0), (.024, .084, 'black2', 0), (0, .084, 'black2', 0)], 6, (*p, 0)) for p in ngon(6, .225, PI / 6)]; return done(m, 'Shield_Hex')
def shield_spike():
    m = Prop(126)
    for i in range(8): a = PI / 4 * i; d = (math.cos(a), math.sin(a)); rib(m, [(d[0] * .16, d[1] * .16, .035, .035), (d[0] * .20, d[1] * .20, .032, .032), (d[0] * .295, d[1] * .295, 0, 0)], .022, 'steel', 'steel2', z=.022)
    shell(m, ngon(8, .205, PI / 8), [(1, 0, 'black2'), (1, .032, 'black2'), (.86, .046, 'crimson'), (.62, .062, 'black2'), (.30, .078, 'steel2'), (.26, .090, 'steel'), (0, .185, 'steel')]); return done(m, 'Shield_Spike')
def shield_moon():
    m = Prop(127); n = 14; A = [math.radians(125 + 290 * i / n) for i in range(n + 1)]; O = [V((.27 * math.cos(a), .27 * math.sin(a), 0)) for a in A]; W = [.150 * math.sin(PI * i / n) ** .7 for i in range(n + 1)]; I = [p * (1 - w / .27) for p, w in zip(O, W)]; t = .036
    for i in range(n):
        a, b, c, d = O[i], O[i + 1], I[i + 1], I[i]; M = lambda p, q, k: p + (q - p) * k; o = a + b
        for p0, p1, q0, q1, z0, z1, col in ((a, b, M(a, d, .16), M(b, c, .16), t, t + .010, 'gold'), (M(a, d, .16), M(b, c, .16), M(a, d, .5), M(b, c, .5), t + .002, t + .030, 'grip_blue'), (M(a, d, .5), M(b, c, .5), d, c, t + .030, t, 'sky')):
            q = [p0 + UP * z0, p1 + UP * z0, q1 + UP * z1, q0 + UP * z1]; q = [v for j, v in enumerate(q) if (v - q[j - 1]).length > 1e-3]; len(q) > 2 and m.face(q, col, 1 if o.y > 0 else 0, UP)
        q = [a, b, c, d]; q = [v for j, v in enumerate(q) if (v - q[j - 1]).length > 1e-3]; m.face(q, 'navy', -1, -UP); m.face([a, b, b + UP * t, a + UP * t], 'gold', 0, o); (c - d).length > 1e-3 and m.face([d, c, c + UP * t, d + UP * t], 'gold', -1, -o)
    m.lathe([(.050, .0, 'gold', 0), (.072, .020, 'gold', 0), (.072, .042, 'gold', 0), (.056, .048, 'ice', 0), (.040, .080, 'ice3', 0), (0, .094, 'ice3', 0)], 8, (0, .055, 0), PI / 8); m.sweep([(0, .0, .018), (0, -.14, .018)], UP, .05, .026, 'gold', .006); [gem(m, (x, y, t + .024), .020, 'flame', 6, .6) for x, y in ((-.17, -.085), (.17, -.085), (0, -.19))]; return done(m, 'Shield_Moon')
def shield_wing():
    m = Prop(128); P = [(0, .20), (.10, .17), (.13, .08), (.10, -.10), (0, -.26), (-.10, -.10), (-.13, .08), (-.10, .17)]
    both(lambda s: [rib(m, [(s * .05, y0, .030, .030), (s * (x1 + .05) * .55, (y0 + y1) / 2 + .02, .038, .038), (s * x1, y1, 0, 0)], .016, c, c, z=z) for y0, x1, y1, z, c in ((-.06, .19, -.12, .018, 'silver'), (.0, .255, -.03, .026, 'white'), (.06, .285, .10, .034, 'silver'), (.11, .27, .24, .042, 'white'))]); shell(m, P, [(1, .0, 'gold'), (1, .056, 'gold'), (.86, .068, 'gold'), (.82, .060, 'sky'), (0, .086, 'sky')])
    both(lambda s: [slab(m, [(0, y), (s * .066, y + .070), (s * .066, y + .105), (0, y + .038)], .06, .096, 'white') for y in (-.155, -.085)]); gem(m, (0, .055, .076), .048, 'gold', 6, .6); return done(m, 'Shield_Wing')
def shield_crystal():
    m = Prop(129); P = [(-.04, .285), (.09, .235), (.20, .12), (.165, -.06), (.07, -.27), (-.06, -.22), (-.19, -.09), (-.17, .12)]; c = ('ice3', 'ice', 'ice2', 'ice', 'ice2', 'ice3', 'ice', 'ice3'); shell(m, P, [(1, 0, 'ice2'), (.97, .034, lambda i: c[i]), (.48, .085, lambda i: c[(i + 3) % 8]), (0, .100, 'ice3')], (.0, .02))
    both(lambda s: [m.sweep([(s * .215, y, .02), (s * .155, y + .005, .062), (s * .07, y * .55 + .01, .095)], UP, .030, .022, 'navy', .005) for y in (.09, -.055)]); ring(m, (0, .02, .096), .082, .022, .024, 'navy', 8); gem(m, (0, .02, .098), .052, 'sky', 6, .5); return done(m, 'Shield_Crystal')
def shield_scale():
    m = Prop(130); P = [(-.20, .20), (-.235, .275), (-.11, .225), (0, .25), (.11, .225), (.235, .275), (.20, .20), (.225, .06), (.17, -.12), (.0, -.28), (-.17, -.12), (-.225, .06)]; slab(m, P, 0, .026, 'gold', 0, .97); w = .088
    for r in range(6):       # 아래줄부터 위로 겹치는 비늘
        y = -.165 + .068 * r; half = .175 if y > -.02 else .175 + (y + .02) * .85; k = max(1, round(2 * half / w)); k += (k + r) % 2 * 0
        for i in range(k): x = (i - (k - 1) / 2) * (2 * half / k); q = half / k; slab(m, [(x - q, y + .052), (x - q, y + .005), (x, y - .045), (x + q, y + .005), (x + q, y + .052)], .02, .040 + .005 * (r % 2) + .003 * r, ('scale', 'jade', 'scale2')[(i + r) % 3], 0, .90)
    slab(m, [(-.10, .155), (-.055, .205), (.055, .205), (.10, .155), (.055, .105), (-.055, .105)], .05, .078, 'gold', 0, .94); slab(m, [(-.075, .155), (-.04, .190), (.04, .190), (.075, .155), (.04, .120), (-.04, .120)], .07, .094, 'flame', 0, .85); slab(m, [(0, .190), (-.014, .155), (0, .120), (.014, .155)], .09, .104, 'black'); return done(m, 'Shield_Scale')

# ---------------------------------------------------------------- 활 (시위가 앞, 등이 뒤로 휨)
def limbs(m, pts, th, cu, cl, z=0.):
    for s in (1, -1): rib(m, [(s * x, y, *((a, b) if s > 0 else (b, a))) for x, y, a, b in pts], th, *((cu, cl) if s > 0 else (cl, cu)), z=z)
def cord(m, x, y, col='string'): m.sweep([(-x, y, 0), (x, y, 0)], UP, .010, .010, col)
def bow_long():
    m = Prop(131); f = lambda t: .16 * (1 - t * t); m.sweep([(x, f(x / .37), 0) for x in (-.37, -.30, -.20, -.10, 0, .10, .20, .30, .37)], UP, .034, .034, 'leather', .009); m.sweep([(-.055, .157, 0), (.055, .157, 0)], UP, .050, .046, 'grip_blue', .010); both(lambda s: (m.sweep([(s * .345, .021, 0), (s * .378, -.008, 0)], UP, .042, .042, 'bone', .009), m.sweep([(s * .175, .124, 0), (s * .195, .1155, 0)], UP, .046, .046, 'grip_blue', .008))); cord(m, .368, .004); return done(m, 'Bow_Long')
def bow_recurve():
    m = Prop(132)
    def L(s): P = [(.03, .022), (.10, .062), (.17, .066), (.235, .030), (.285, -.030), (.325, -.078), (.368, -.080), (.388, -.045), (.366, -.014), (.336, -.028), (.342, -.050)]; m.sweep([(s * x, y, 0) for x, y in P], UP, .026, .030, 'silver', .006); [rib(m, [(s * x, y, .006, .006), (s * (x + dx * .5), y + dy * .5, .018, .018), (s * (x + dx), y + dy, 0, 0)], .012, 'jade', 'jade') for x, y, dx, dy in ((.17, .070, .055, .055), (.245, .020, .070, .022))]; m.sweep([(s * .085, .055, 0), (s * .108, .064, 0)], UP, .042, .042, 'gold', .006)
    both(L); m.sweep([(-.062, .040, 0), (0, .012, 0), (.062, .040, 0)], UP, .042, .044, 'scale2', .010); gem(m, (0, .014, .020), .018, 'gold', 6, .7); cord(m, .322, -.072); return done(m, 'Bow_Scroll')
def bow_horn():
    m = Prop(133); both(lambda s: rib(m, [(s * .05, .0, .030, .030), (s * .14, .035, .036, .036), (s * .24, .030, .030, .030), (s * .32, -.02, .022, .022), (s * .355, -.09, .014, .014), (s * .335, -.165, 0, 0)], .026, 'bone', 'bone2')); both(lambda s: [m.sweep([(s * x, y - .033, 0), (s * x, y + .033, 0)], UP, .012, .056, 'leather2', .004) for x, y in ((.115, .028), (.155, .036), (.195, .035))]); m.box((0, -.002, 0), .15, .060, .060, .016, 'leather2'); both(lambda s: m.box((s * .072, .003, 0), .022, .082, .068, .010, 'bronze')); cord(m, .343, -.075, 'crimson'); return done(m, 'Bow_Horn')
def bow_leaf():
    m = Prop(134)
    def L(s):
        rib(m, [(s * .045, .045, .012, .012), (s * .12, .075, .052, .052), (s * .20, .055, .066, .066), (s * .29, -.010, .042, .042), (s * .37, -.115, 0, 0)], .020, *(('leaf', 'leaf2') if s > 0 else ('leaf2', 'leaf'))); m.sweep([(s * .05, .045, .018), (s * .13, .074, .021), (s * .20, .055, .020), (s * .29, -.010, .018), (s * .335, -.07, .010)], UP, .010, .012, 'lime')
        [m.sweep([(s * x, y, .020), (s * (x + .035), y + d, .006)], UP, .008, .010, 'lime') for x, y, d in ((.13, .074, .042), (.19, .058, .040), (.14, .072, -.040), (.20, .055, -.052), (.25, .025, .035))]; m.sweep([(s * .05, .05, 0), (s * .055, .10, 0), (s * .085, .125, 0), (s * .10, .105, 0)], UP, .010, .012, 'leaf2')
    both(L); m.sweep([(-.06, .042, 0), (0, .034, 0), (.06, .042, 0)], UP, .044, .046, 'leather', .009); [rib(m, [(0, .034, .008, .008), (.026 * math.cos(a), .034 + .026 * math.sin(a), .013, .013), (.048 * math.cos(a), .034 + .048 * math.sin(a), 0, 0)], .008, 'rose', 'rose', z=.028) for a in [2 * PI * i / 5 + .3 for i in range(5)]]; ball(m, (0, .034, .034), .014, 'flame'); cord(m, .352, -.092); return done(m, 'Bow_Leaf')
def bow_wing():
    m = Prop(135)
    def L(s):
        for i, (x0, y0, x1, y1, w) in enumerate(((.05, .03, .15, .175, .026), (.09, .03, .235, .165, .030), (.14, .015, .315, .115, .032), (.19, -.01, .365, .040, .030))): rib(m, [(s * x0, y0, .014, .014), (s * (x0 + (x1 - x0) * .6), y0 + (y1 - y0) * .5, w, w), (s * x1, y1, 0, 0)], .012, ('white', 'silver')[i % 2], ('white', 'silver')[i % 2], z=.004 * i - .006)
    both(L); limbs(m, [(.03, .02, .020, .020), (.12, .025, .022, .022), (.22, -.012, .019, .019), (.30, -.075, .015, .015), (.345, -.135, 0, 0)], .024, 'gold', 'gold'); m.box((0, .018, 0), .10, .052, .052, .014, 'sky'); cord(m, .315, -.097, 'flame'); return done(m, 'Bow_Wing')
def bow_bone():
    m = Prop(136); C = [(.045, .055), (.09, .058), (.135, .050), (.18, .033), (.222, .008), (.262, -.024), (.298, -.062)]
    def L(s):
        for i, (x, y) in enumerate(C): r = .030 - .0018 * i; ball(m, (s * x, y, 0), r, 'bone' if i % 2 == 0 else 'bone2', 6, .9); a = math.radians(85 - 16 * i); rib(m, [(s * x, y, .012, .012), (s * (x + math.cos(a) * .075), y + math.sin(a) * .075, 0, 0)], .010, 'bone', 'bone2')
        rib(m, [(s * .305, -.07, .014, .014), (s * .335, -.115, .012, .012), (s * .34, -.165, 0, 0)], .014, 'bone', 'bone2')
    both(L); m.box((0, .058, .0), .085, .080, .066, .022, 'bone', 1); slab(m, [(-.024, .012), (.024, .012), (.018, .032), (-.018, .032)], -.02, .026, 'bone2'); both(lambda s: m.lathe([(.013, .025, 'black', 0), (.013, .037, 'black', 0), (0, .037, 'black', 0)], 6, (s * .020, .062, 0))); cord(m, .327, -.105, 'crimson'); return done(m, 'Bow_Bone')
def bow_bolt():
    m = Prop(137)
    def Lz(s):
        P = [(.03, .040), (.150, .115), (.140, .055), (.265, .070), (.255, .005), (.370, -.125), (.215, -.012), (.222, .030), (.095, .010), (.105, .052), (.03, .000)]; slab(m, [(s * x, y) for x, y in P], -.018, .018, 'flame', 0, .97, 'gold'); slab(m, [(s * x, y) for x, y in ((.06, .038), (.125, .080), (.113, .030), (.240, .050), (.236, .002), (.31, -.065), (.232, -.004), (.235, .040), (.106, .021), (.114, .066))], .016, .024, 'white')
    both(Lz); m.box((0, .020, 0), .105, .066, .056, .014, 'navy'); both(lambda s: m.box((s * .052, .020, 0), .018, .078, .064, .008, 'silver')); cord(m, .350, -.106, 'ice'); return done(m, 'Bow_Bolt')
def bow_gear():
    m = Prop(138)
    def L(s):
        for o in (.017, -.017): m.sweep([(s * .07, .055 + o, 0), (s * .20, .050 + o, 0), (s * .30, -.02 + o, 0)], UP, .016, .034, 'silver', .004)
        c = (s * .312, -.040); P = []
        for i in range(10): a = 2 * PI * i / 10; P += [(c[0] + r * math.cos(a + d), c[1] + r * math.sin(a + d)) for r, d in ((.046, -.16), (.062, -.10), (.062, .10), (.046, .16))]
        slab(m, P, -.016, .016, 'gold', 0, .97); m.lathe([(.024, .010, 'black2', 0), (.020, .028, 'black2', 0), (0, .028, 'black2', 0)], 8, (*c, 0)); m.box((s * .20, .050, 0), .024, .066, .044, .007, 'black2')
    both(L); m.box((0, .055, 0), .16, .085, .050, .014, 'black2'); m.box((0, .045, 0), .075, .10, .058, .012, 'orange'); m.sweep([(0, .09, 0), (0, .135, 0)], UP, .012, .012, 'gold'); ring(m, (0, .152, 0), .026, .009, .016, 'gold', 8); cord(m, .30, -.092); cord(m, .30, -.016, 'silver'); return done(m, 'Bow_Gear')
def bow_snake():
    m = Prop(139); X = [-.33 + .055 * i for i in range(12)]; Y = [.055 * math.sin(i * PI / 2.6 + .4) + .075 - 1.1 * x * x for i, x in enumerate(X)]; W = [.010, .016, .021, .024, .026, .027, .027, .027, .026, .025, .023, .021]; rib(m, [(-.375, -.10, 0, 0)] + [(x, y, w, w) for x, y, w in zip(X, Y, W)], .024, 'scale', 'jade')
    [m.sweep([(X[i], Y[i] - W[i] * .8, .012), (X[i], Y[i] + W[i] * .8, .012)], UP, .014, .032, 'lime', .004) for i in (2, 4, 7, 9)]; x, y = X[-1], Y[-1]; slab(m, [(x - .02, y + .02), (x + .015, y + .048), (x + .055, y + .034), (x + .085, y - .012), (x + .072, y - .038), (x + .03, y - .044), (x - .015, y - .022)], -.022, .030, 'scale', 0, .82)
    [m.lathe([(.011, .016, 'flame', 0), (.009, .036, 'flame', 0), (0, .038, 'flame', 0)], 6, (*p, 0)) for p in ((x + .030, y + .024, 0)[:2], (x + .048, y - .022))]; both(lambda s: m.sweep([(x + .075, y - .026, 0), (x + .098, y - .052 + s * .006, 0), (x + .102 + s * .016, y - .078, 0)], UP, .008, .008, 'crimson')); m.box((X[5] + .025, (Y[5] + Y[6]) / 2, 0), .085, .064, .060, .014, 'bronze2'); m.sweep([(-.36, -.085, 0), (.335, -.085, 0)], UP, .010, .010, 'string'); m.sweep([(.335, -.085, 0), (x + .01, y - .02, 0)], UP, .010, .010, 'string'); return done(m, 'Bow_Snake')
def bow_moon():
    m = Prop(140); n = 12; T = [math.radians(-74 + 148 * i / n) for i in range(n + 1)]; O = [(.36 * math.sin(t) / math.sin(math.radians(74)), .36 * math.cos(t) - .25) for t in T]; W = [.115 * math.cos(PI * (i / n - .5)) ** 1.1 for i in range(n + 1)]
    for i in range(n):
        a, b = V((*O[i], 0)), V((*O[i + 1], 0)); N = lambda t: V((math.sin(t), math.cos(t), 0)); c, d = b - N(T[i + 1]) * W[i + 1], a - N(T[i]) * W[i]; o = N((T[i] + T[i + 1]) / 2); M = lambda p, q, k: p + (q - p) * k; h = .016
        for p0, p1, q0, q1, z0, z1, col in ((a, b, M(a, d, .45), M(b, c, .45), .006, .022, 'amethyst2'), (M(a, d, .45), M(b, c, .45), d, c, .022, .006, 'amethyst')):
            for s in (1, -1): q = [p0 + UP * z0 * s, p1 + UP * z0 * s, q1 + UP * z1 * s, q0 + UP * z1 * s]; q = [v for j, v in enumerate(q) if (v - q[j - 1]).length > 2e-3]; len(q) > 2 and m.face(q, col, 0 if s > 0 else -1, UP * s)
        m.face([a + UP * .006, b + UP * .006, b - UP * .006, a - UP * .006], 'amethyst2', 0, o); (c - d).length > 1e-3 and m.face([d + UP * .006, c + UP * .006, c - UP * .006, d - UP * .006], 'plum', -1, -o)
    star = lambda x, y, r, z, c: slab(m, [(x + (r if i % 2 == 0 else r * .45) * math.sin(PI * i / 5), y + (r if i % 2 == 0 else r * .45) * math.cos(PI * i / 5)) for i in range(10)], z, z + .014, c, 0, .8); star(0, .050, .052, .016, 'flame'); both(lambda s: (star(s * .15, .042, .030, .012, 'white'), m.sweep([(s * .25, -.085, 0), (s * .25, -.118, 0)], UP, .007, .007, 'gold'), star(s * .25, -.142, .028, -.007, 'flame'))); cord(m, .345, -.140 + .055, 'silver'); return done(m, 'Bow_Moon')

# ---------------------------------------------------------------- 화살통 (화살 깃이 +X)
def arrows(m, x0, A, shaft, fl, w=.050, fan=1.6):
    """A=[(y, z, 끝 x)]"""
    for i, (y, h, L) in enumerate(A):
        a, b = V((x0, y, h)), V((L, y * fan, h * 1.35)); m.sweep([a, b], UP, .013, .013, shaft); d = (b - a).normalized(); s = d.cross(UP).normalized(); u = s.cross(d); c = fl[i % len(fl)]
        for n, sh in ((u, 1), (s, 0)): m.sweep([b - d * .095, b - d * .010], n, w, .011, c, sh=sh)
def strap(m, x0, x1, y, col, drop=.10, z=-.05): m.sweep([(x0, -y, z * .4), (x0 + .04, -y - drop * .7, z), (( x0 + x1) / 2, -y - drop, z), (x1 - .04, -y - drop * .7, z), (x1, -y, z * .4)], UP, .030, .014, col, .004)
FIVE = [(0, .040, .335), (.036, .010, .295), (-.036, .014, .315), (.020, -.032, .285), (-.022, -.030, .30)]
def quiver_leather():
    m = Prop(141); tube(m, [(-.30, 0), (-.30, .046), (-.27, .060), (.06, .080), (.06, .062), (.0, .058), (.0, 0)], 8, lambda i, j: 'wick' if i > 3 else 'leather'); tube(m, [(.0, .075), (.0, .090), (.075, .094), (.075, .070)], 8, 'leather2'); m.box((-.12, -.012, .073), .13, .095, .05, .016, 'leather2'); m.box((-.12, -.012, .098), .14, .060, .022, .008, 'leather'); m.box((-.12, -.040, .106), .026, .022, .022, .006, 'gold')
    m.sweep([(-.265, 0, .062), (-.20, 0, .068)], UP, .012, .012, 'bone'); arrows(m, .02, FIVE, 'haft', ('crimson', 'white')); strap(m, -.24, .03, .055, 'leather2'); return done(m, 'Quiver_Leather')
def quiver_twin():
    m = Prop(142)
    for y, x0, c, fl, A in ((.068, -.30, 'grip_blue', ('flame', 'white'), [(.022, .016, .30), (-.018, .022, .335), (.0, -.026, .315)]), (-.068, -.22, 'sky', ('white', 'flame'), [(.020, .018, .29), (-.022, .010, .26), (.002, -.026, .275)])):
        tube(m, [(x0 - .02, 0), (x0 - .02, .030), (x0 + .01, .052), (.06, .060), (.06, .048), (0, .046), (0, 0)], 6, lambda i, j: 'wick' if i > 3 else c, y=y)
        for x in (x0 + .01, .035): tube(m, [(x, .05), (x, .066), (x + .026, .067), (x + .026, .05)], 6, 'gold', y=y)
        for i, (yy, z, L) in enumerate(A): m.sweep([(.0, y + yy, z), (L, y + yy * 1.4, z * 1.4)], UP, .013, .013, 'haft'); [m.sweep([(L - .095, y + yy * 1.4, z * 1.4), (L - .01, y + yy * 1.4, z * 1.4)], u, .046, .011, fl[i % 2]) for u in (UP, (0, 1, 0))]
    for x in (-.17, -.03): m.box((x, 0, .035), .040, .15, .036, .008, 'gold')
    gem(m, (-.10, 0, .030), .038, 'crimson', 6, .7); m.sweep([(-.16, .12, 0), (-.13, .19, -.03), (-.04, .19, -.03), (.0, .125, 0)], UP, .026, .014, 'leather2', .004); return done(m, 'Quiver_Twin')
def quiver_fur():
    m = Prop(143); tube(m, [(-.16, 0), (-.16, .050), (.05, .066)], 8, 'leather2'); n = 9; x, R, L = -.02, .090, .12; tube(m, [(x, R * .75), (x + L * .15, R), (x + L * .55, R * 1.12), (x + L * .9, R * .98), (x + L, R * .7)], n, lambda i, j: 'fur' if (i + j) % 3 else 'fur2')
    for j in range(n): a = 2 * PI * (j + .5) / n + PI / n; d = V((0, math.cos(a), math.sin(a))); p = V((x + L * .3, 0, 0)) + d * R * .95; q = V((x - L * .36, 0, 0)) + d * R * 1.05; s = d.cross(V((1, 0, 0))) * R * .30; t = d * R * .18; m.face([p + s + t, p - s + t, q], 'fur', 0, d + V((-.2, 0, 0))); m.face([p + s + t, q, p + s - t], 'fur2', 0, s); m.face([p - s + t, q, p - s - t], 'fur2', 0, -s)
    C = [(-.13, 0, .050), (-.18, .010, .076), (-.24, .045, .084), (-.285, .105, .074), (-.295, .165, .050), (-.275, .215, 0)]; K = 7     # 말린 여우 꼬리
    P = [V((a, b, .0)) for a, b, _ in C]; R_ = []
    for i, p in enumerate(P): t = (P[min(i + 1, 5)] - P[max(i - 1, 0)]).normalized(); s = UP.cross(t); R_.append([p + (s * math.cos(2 * PI * j / K) + UP * math.sin(2 * PI * j / K) * .8) * C[i][2] for j in range(K)])
    for i in range(5):
        for j in range(K): k = (j + 1) % K; q = [R_[i][j], R_[i][k], R_[i + 1][k], R_[i + 1][j]]; q = [v for u, v in enumerate(q) if (v - q[u - 1]).length > 1e-5]; g = sum(q, Z) / len(q); o = g - (P[i] + P[i + 1]) / 2; m.face(q, 'white' if i > 2 else 'orange', 1 if o.normalized().z > .6 else 0 if o.normalized().z > -.3 else -1, o)
    band(m, -.135, .066, .030, 'gold'); arrows(m, .03, FIVE, 'haft', ('sky', 'white')); return done(m, 'Quiver_Fur')
def quiver_birch():
    m = Prop(144); mark = {(0, 1), (1, 3), (2, 2), (3, 1), (4, 3), (5, 2), (2, 5), (4, 6), (1, 7), (3, 4)}; X = [-.28 + .058 * i for i in range(7)]; tube(m, [(x, (.070, .075, .070, .074, .069, .075, .072)[i]) for i, x in enumerate(X)], 7, 'fur'); tube(m, [(.068, .072), (.068, .056), (.0, .056), (.0, 0)], 7, 'log'); tube(m, [(-.28, 0), (-.28, .070)], 7, 'log')
    for x, a, w in ((-.24, 80, .05), (-.19, 45, .04), (-.15, 110, .05), (-.09, 70, .06), (-.04, 125, .04), (.0, 60, .05), (-.12, 20, .04), (.03, 95, .04)): t = math.radians(a); d = V((0, math.cos(t), math.sin(t))); s = d.cross(V((1, 0, 0))); c = V((x, 0, 0)) + d * .069; m.sweep([c - s * w / 2, c + s * w / 2], d, .012, .012, 'black')
    m.sweep([(-.20, .06, .02), (-.17, .115, .03), (-.13, .15, .035)], UP, .026, .026, 'log', .006); [rib(m, [(-.14, .145, .004, .004), (-.14 + dx * .5, .145 + dy * .5, .022, .022), (-.14 + dx, .145 + dy, 0, 0)], .008, 'leaf', 'leaf2', z=.035) for dx, dy in ((.09, .035), (.015, .085), (-.07, .05))]; arrows(m, .02, FIVE, 'log', ('orange', 'bone')); return done(m, 'Quiver_Birch')
def quiver_leaf():
    m = Prop(145); tube(m, [(-.24, 0), (-.24, .030), (-.12, .062), (.05, .070), (.05, .056), (0, .05), (0, 0)], 6, lambda i, j: 'wick' if i > 3 else 'leaf2')
    def big(a, L, w, c, x0=-.30):
        t = math.radians(a); d = V((0, math.cos(t), math.sin(t))); s = d.cross(V((1, 0, 0))); g = 1 if math.sin(t) > -.1 else .55; R = [(0, .030, 0), (.25, .058, .55), (.6, .070 + .006 * g, .95), (.82, .070 + .018 * g, .7), (1, .072 + .053 * g * (g == 1), 0)]; P = [(V((x0 + L * u, 0, 0)) + d * r, w * k) for u, r, k in R]
        for (p, k), (q, l) in zip(P, P[1:]):
            for g, sh in ((1, 1), (-1, -1)): f = [p + d * .014, q + d * .014, q + s * g * l - d * .010, p + s * g * k - d * .010]; f = [v for i, v in enumerate(f) if (v - f[i - 1]).length > .012]; (len(f) > 2) and (m.face(f, c, sh, d), m.face([v - d * .010 for v in f], c, -1, -d))
    for a, L, w, c in ((-30, .42, .06, 'leaf'), (30, .40, .06, 'lime'), (90, .46, .068, 'leaf'), (150, .40, .06, 'lime'), (210, .42, .06, 'leaf'), (270, .36, .05, 'leaf2')): big(a, L, w, c)
    m.sweep([(-.28, 0, 0), (-.32, .012, 0), (-.345, .045, 0)], UP, .022, .022, 'leaf2', .005); band(m, -.02, .084, .022, 'bone', 8); arrows(m, .02, FIVE, 'haft', ('rose', 'white')); return done(m, 'Quiver_Leaf')
def quiver_hip():
    m = Prop(146); slab(m, [(-.24, -.075), (-.27, -.04), (-.27, .04), (-.24, .075), (.06, .135), (.06, -.135)], -.034, .034, 'amethyst', 0, .95); slab(m, [(-.06, -.128), (-.06, .128), (.075, .150), (.075, -.150)], -.041, .041, 'plum', 0, .97); [m.box((-.0, y, .042), .030, .030, .018, .007, 'gold') for y in (-.10, -.035, .035, .10)]; slab(m, [(-.21, 0), (-.16, -.035), (-.11, 0), (-.16, .035)], .02, .044, 'amethyst2')
    arrows(m, .04, [(-.100, 0, .27), (-.060, .006, .30), (-.020, 0, .325), (.020, .006, .31), (.060, 0, .295), (.100, .006, .265)], 'haft', ('amethyst2', 'white'), .046, 1.55); m.sweep([(.0, .13, 0), (.02, .19, 0), (-.03, .235, 0), (-.12, .235, 0)], UP, .034, .016, 'leather2', .004); m.box((-.135, .235, 0), .045, .055, .026, .008, 'gold'); return done(m, 'Quiver_Hip')
def quiver_keg():
    m = Prop(147); X = (-.20, -.13, -.05, .03, .09); R = (.095, .122, .130, .122, .100); k = 10; tube(m, [(-.20, 0)] + list(zip(X, R)) + [(.09, .080), (.05, .080), (.05, 0)], k, lambda i, j: 'wick' if i > 5 else ('leather', 'orange')[j % 2]); [tube(m, [(x, r - .02), (x - .002, r), (x + .026, r + d), (x + .026, r - .02)], k, 'black2') for x, r, d in ((-.195, .106, .012), (-.135, .130, .006), (.012, .134, -.004), (.062, .120, -.010))]
    m.lathe([(.034, .0, 'gold', 0), (.034, .150, 'gold', 0), (.018, .165, 'gold', 0), (0, .165, 'gold', 0)], 8, (-.055, 0, 0)); tube(m, [(-.27, 0), (-.27, .020), (-.19, .020)], 6, 'steel2'); m.sweep([(-.255, -.050, 0), (-.255, .050, 0)], UP, .018, .018, 'steel2', .004)
    arrows(m, .05, [(0, .052, .31), (.046, .024, .275), (-.046, .028, .295), (.050, -.026, .30), (-.050, -.022, .265), (0, -.052, .28), (0, .0, .335)], 'haft', ('crimson', 'white'), .044, 1.5); return done(m, 'Quiver_Keg')
def quiver_scale():
    m = Prop(148); k = 8; tube(m, [(-.29, 0), (-.29, .030), (-.2, .055), (.06, .072), (.06, .058), (0, .055), (0, 0)], k, lambda i, j: 'wick' if i > 2 else 'red')
    for r in range(6):
        x = .045 - .058 * r; R = .074 - .0065 * r
        for j in range(k):
            a = 2 * PI * (j + .5 * (r % 2)) / k; d = V((0, math.cos(a), math.sin(a))); s = d.cross(V((1, 0, 0))) * (PI * R / k * 1.02); p = lambda u, w, h: V((x + u, 0, 0)) + d * (R + h) + s * w; c = ('crimson', 'ember', 'red')[(j + r) % 3]; T = [p(.02, -1, 0), p(.02, 1, 0), p(-.025, 1, .013), p(-.062, 0, .018), p(-.025, -1, .013)]; m.face(T, c, 1 if d.z > .5 else 0 if d.z > -.3 else -1, d)
            for u, v in ((2, 3), (3, 4)): m.face([T[u], T[v], T[v] - d * .018, T[u] - d * .014], c, -1, V((-1, 0, 0)) + d * .1)
    def wing(s):       # 펼친 날개
        A, tips = (-.03, s * .055), [(.02, s * .235), (-.09, s * .235), (-.175, s * .195), (-.21, s * .13)]; m.sweep([(*A, .01), (-.005, s * .15, .014), (*tips[0], .010)], UP, .022, .022, 'bone', .005)
        for a, b in zip(tips, tips[1:]): c = ((a[0] + b[0]) / 2 * .8 + A[0] * .2, (a[1] + b[1]) / 2 * .80 + A[1] * .2); slab(m, [A, a, c, b], -.006, .008, 'ember'); m.sweep([(*A, .010), (*b, .006)], UP, .012, .014, 'crimson')
        slab(m, [A, tips[-1], (-.13, s * .05)], -.006, .008, 'ember')
    both(wing); rib(m, [(-.28, 0, .024, .024), (-.32, .012, .018, .018), (-.35, .045, .012, .012), (-.345, .075, 0, 0)], .020, 'crimson', 'red'); arrows(m, .02, FIVE, 'black2', ('flame', 'black2')); return done(m, 'Quiver_Dragon')
def quiver_basket():
    m = Prop(149); X = [-.24 + .046 * i for i in range(7)]; R = (.066, .082, .090, .092, .088, .082, .080); tube(m, [(-.24, 0)] + list(zip(X, R)), 10, lambda i, j: 'rope1' if (i + j) % 2 else 'rope2'); ring_ = lambda x, r: tube(m, [(x, r - .018), (x - .004, r), (x + .012, r + .010), (x + .028, r), (x + .024, r - .018)], 10, 'leather'); ring_(.026, .092); ring_(-.252, .074); tube(m, [(.035, .078), (-.02, .070), (-.02, 0)], 10, 'wick')
    m.sweep([(.01, .085, .02), (.03, .15, .02), (-.03, .185, .015), (-.13, .185, .01), (-.19, .15, .01), (-.19, .080, .01)], UP, .022, .022, 'leather', .005)
    for y, z, c in ((-.045, .082, 'rose'), (.02, .100, 'white')): d = V((0, y, z)).normalized(); s = d.cross(V((1, 0, 0))); q = V((-.03, 0, 0)) + d * .098; F = lambda a, r, h=0: q + V((1, 0, 0)) * math.cos(a) * r + s * math.sin(a) * r + d * h; [m.face([F(a - .5, .018, .004), F(a, .042, .010), F(a + .5, .018, .004), F(0, 0, .012)], c, 0, d) for a in [2 * PI * i / 5 for i in range(5)]]; m.box(q + d * .014, .020, .020, .020, .005, 'flame')
    arrows(m, .0, FIVE, 'haft', ('lime', 'white')); return done(m, 'Quiver_Basket')
def quiver_royal():
    m = Prop(150); tube(m, [(-.34, 0), (-.30, .022), (-.26, .030)], 6, 'gold'); tube(m, [(-.27, .034), (-.18, .056), (-.02, .050), (.05, .066)], 6, 'white'); tube(m, [(.03, .062), (.045, .080), (.115, .112), (.115, .094), (.04, .055), (.04, 0)], 6, lambda i, j: 'gold' if i < 3 else 'wick'); [band(m, x, r, .022, 'gold', 6) for x, r in ((-.275, .046), (-.19, .068), (-.04, .062))]
    for a in range(6): t = PI / 3 * a; d = V((0, math.cos(t), math.sin(t))); b = V((.112, 0, 0)) + d * .100; e = V((.165, 0, 0)) + d * .128; s = d.cross(V((1, 0, 0))) * .034; [m.face(q, 'gold', sh, o) for q, sh, o in (([b + s, b - s, e], 1, d), ([b + s - d * .012, b - s - d * .012, e], -1, -d))]
    [gem(m, (x, 0, z), r, c, 6, .6) for x, z, r, c in ((-.115, .050, .030, 'sky'), (-.18, .062, .016, 'crimson'), (-.03, .057, .016, 'crimson'))]; m.sweep([(-.17, -.055, 0), (-.15, -.12, -.03), (-.10, -.12, -.03), (-.03, -.052, 0)], UP, .012, .012, 'gold'); arrows(m, .05, [(y, z, L + .02) for y, z, L in FIVE], 'gold', ('jade', 'sky')); return done(m, 'Quiver_Royal')

SETS = [('Sword', '검', [(sword_gladius, '넓은 짧은 검'), (sword_rapier, '찌르는 가는 검'), (sword_executioner, '끝이 뭉툭한 처형검'), (sword_broken, '부러진 옛 검'), (sword_claymore, '큰 양손검'), (sword_flame, '불꽃 검'), (sword_cleaver, '넓은 외날검'), (sword_crystal, '갈라진 얼음 검'), (sword_demon, '가시 마검'), (sword_wing, '날개 성검')]),
        ('Dagger', '단검', [(dagger_rondel, '원판 기사 단검'), (dagger_stiletto, '송곳 단검'), (dagger_bat, '박쥐 날개 단검'), (dagger_sickle, '드루이드 낫칼'), (dagger_wide, '넓은 세모 단검'), (dagger_breaker, '빗살 막이 단검'), (dagger_hunter, '톱날 사냥칼'), (dagger_key, '열쇠 단검'), (dagger_shard, '자수정 단검'), (dagger_fang, '송곳니 단검')]),
        ('Shield', '방패', [(shield_round, '둥근 널빤지 방패'), (shield_buckler, '작은 손방패'), (shield_kite, '긴 물방울 방패'), (shield_tower, '네모 큰 방패'), (shield_hex, '육각 망치 방패'), (shield_spike, '가시 방패'), (shield_moon, '초승달 방패'), (shield_wing, '날개 방패'), (shield_crystal, '얼음 수정 방패'), (shield_scale, '용 비늘 방패')]),
        ('Bow', '활', [(bow_long, '긴 나무 활'), (bow_recurve, '소용돌이 활'), (bow_horn, '큰 뿔 활'), (bow_leaf, '큰 잎사귀 활'), (bow_wing, '날개 활'), (bow_bone, '등뼈 활'), (bow_bolt, '번개 활'), (bow_gear, '톱니바퀴 활'), (bow_snake, '뱀 활'), (bow_moon, '초승달 활')]),
        ('Quiver', '화살통', [(quiver_leather, '주머니 가죽통'), (quiver_twin, '쌍둥이 통'), (quiver_fur, '여우 꼬리 통'), (quiver_birch, '자작나무 통'), (quiver_leaf, '나뭇잎 통'), (quiver_hip, '납작한 허리통'), (quiver_keg, '술통 모양 통'), (quiver_scale, '용 날개 통'), (quiver_basket, '꽃바구니 통'), (quiver_royal, '왕실 나팔통')])]
