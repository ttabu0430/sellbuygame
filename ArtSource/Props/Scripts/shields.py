# -*- coding: utf-8 -*-
# 방패 10가지 (기본 방패는 prop_parts.shield). 석고 레퍼런스 ArtSource/Props/References/P05, P06의 면 꺾임을 로우폴리로 옮김
# 눕혀 놓음: 위쪽이 +Y, 뾰족한 끝이 앞(-Y), 앞면이 위(+Z)
from prop_parts import *

def rim_studs(m, P, d, z, r, col, idx=None, mid=False):
    """테두리 가운데를 따라 박은 둥근 못"""
    Q = inset2(ccw2(P), d); Q = Q + [(a + b) / 2 for a, b in zip(Q, Q[1:] + Q[:1])] if mid else Q; [stud(m, q.x, q.y, z, r, r * .75, col) for i, q in enumerate(Q) if idx is None or i in idx]
def smooth(P, n=1):
    """꼭짓점을 둥글려서 부드러운 윤곽으로"""
    P = [V(p) for p in P]
    for _ in range(n): P = [q for i in range(len(P)) for q in (P[i] * .75 + P[(i + 1) % len(P)] * .25, P[i] * .25 + P[(i + 1) % len(P)] * .75)]
    return [(p.x, p.y) for p in P]

def shield_round():
    m = Prop(121); n = 16; P = ngon(n, .275, PI / n); I = inset2(ccw2(P), .040); w = .076; dish(m, P, [(0, 0, 'black2'), (0, .036, 'black2'), (.008, .046, 'black2'), (.034, .046, 'black2'), (.040, .030, 'panel')])
    for i in range(7):       # 세로 널빤지: 사이가 벌어지고 모서리가 깎임
        x = (i - 3) * w; q = clip(clip(I, 1, 0, x + w / 2 - .003), -1, 0, -(x - w / 2 + .003)); len(q) > 2 and chunk(m, q, .024, .040, ('crimson', 'bone')[i % 2], .006)
    [stud(m, *p, .044, .015, .012, 'silver') for p in ngon(10, .256, PI / 10)]; boss(m, 0, 0, .038, .066, .066, 'steel', 12, 'black2', 1.42, 8, 'silver'); return done(m, 'Shield_Round')
def shield_buckler():
    m = Prop(122); K = [(0, 0, 'gold'), (.190, 0, 'gold'), (.190, .018, 'flame'), (.180, .028, 'gold'), (.158, .032, 'steel2'), (.154, .024, 'steel'), (.126, .032, 'flame'), (.118, .044, 'gold'), (.104, .046, 'steel2'), (.099, .036, 'steel'), (.082, .040, 'gold'), (.076, .056, 'flame'), (.060, .078, 'gold')]
    R = lambda r, z: [(r * math.cos(2 * PI * j / 16 + PI / 16), r * math.sin(2 * PI * j / 16 + PI / 16), z) for j in range(16)]; hull(m, [R(max(r, 1e-5), z) for r, z, _ in K], lambda i, j: K[i][2])
    for i in range(16):        # 뾰족한 원뿔 혹
        a, b = [2 * PI * (i + t) / 16 + PI / 16 for t in (0, 1)]; p, q = V((.060 * math.cos(a), .060 * math.sin(a), .078)), V((.060 * math.cos(b), .060 * math.sin(b), .078)); o = p + q; o.z = .10; m.face([p, q, V((0, 0, .150))], 'gold', lit(o, 0, .2), o)
    return done(m, 'Shield_Buckler')
def shield_kite():
    P = [(0, .290), (.080, .268), (.142, .222), (.172, .150), (.168, .060), (.135, -.060), (.075, -.190), (0, -.310), (-.075, -.190), (-.135, -.060), (-.168, .060), (-.172, .150), (-.142, .222), (-.080, .268)]; m = Prop(123); dish(m, P, [(0, 0, 'gold'), (0, .028, 'gold'), (.008, .038, 'gold'), (.022, .038, 'flame'), (.028, .026, 'leaf2')]); I = inset2(ccw2(P), .028); f = lambda x, y: .018 * max(0, 1 - abs(x) / .150)
    for s in (1, -1):       # 가운데 등뼈에서 양쪽으로 기울어진 판 + 갈매기 무늬
        h = clip(I, -s, 0, 0); chunk(m, h, .016, .028, 'leaf2' if s > 0 else 'leaf', .001, 0 if s < 0 else -1, zf=f)
        for y in (.130, .035, -.060): q = clip(clip(h, s * -.62, -1, -(y - .001)), s * .62, 1, y + .046); len(q) > 2 and chunk(m, q, .024, .040, 'lime', .006, 0 if s < 0 else -1, zf=f)
    m.sweep([(0, .262, .050), (0, -.262, .050)], UP, .018, .014, 'flame', .005); return done(m, 'Shield_Kite')
def shield_tower():
    m = Prop(124); W, n = .182, 8; H = lambda x: .070 * (1 - (x / W) ** 2); X = [-W + 2 * W * i / n for i in range(n + 1)]
    def curve(xs, y0, y1, z0, z1, col, b=.006):
        """둥글게 휜 판에 붙은 가로 띠"""
        for a, c in zip(xs, xs[1:]):
            A = lambda x, y, z: V((x, y, z + H(x))); o = V((-(H(c) - H(a)), 0, c - a)); m.face([A(a, y0 + b, z1), A(c, y0 + b, z1), A(c, y1 - b, z1), A(a, y1 - b, z1)], col, lit(o, 0, .62), o)
            for y, yb, d in ((y1, y1 - b, 1), (y0, y0 + b, -1)): m.face([A(a, y, z1 - b), A(c, y, z1 - b), A(c, yb, z1), A(a, yb, z1)], col, 1 if d > 0 else -1, V((0, d, 1))); m.face([A(a, y, z0), A(c, y, z0), A(c, y, z1 - b), A(a, y, z1 - b)], col, 0 if d > 0 else -1, V((0, d, 0)))
            m.face([A(a, y0, z0), A(c, y0, z0), A(c, y1, z0), A(a, y1, z0)], 'panel', -1, -UP)
        for x, d in ((xs[0], -1), (xs[-1], 1)): m.face([V((x, y0, z0 + H(x))), V((x, y1, z0 + H(x))), V((x, y1 - b, z1 + H(x))), V((x, y0 + b, z1 + H(x)))], col, 0 if d < 0 else -1, V((d, 0, 0)))
    curve(X, -.270, .270, .0, .018, 'red', .001); [curve(X, y - .024, y + .024, .008, .036, 'gold') for y in (.272, -.272)]; [curve([s * W, s * (W - .028)][::s * -1], -.252, .252, .008, .030, 'gold') for s in (1, -1)]; curve([-.026, 0, .026], -.252, .252, .008, .030, 'gold')
    for s in (1, -1):
        for t in (1, -1): L = [(.030 + .124 * i / 4, .045 + .200 * i / 4) for i in range(5)]; m.sweep([(s * x, t * y, H(x) + .020) for x, y in L], UP, .024, .014, 'flame', .005)
    dish(m, ngon(4, .092, PI / 4), [(0, .070, 'black2'), (0, .102, 'black2'), (.008, .110, 'black2'), (.018, .110, 'steel2'), (.022, .104, 'steel2')]); q = ngon(4, .060, PI / 4)
    for i in range(4): a, b = q[i], q[(i + 1) % 4]; o = V((a[0] + b[0], a[1] + b[1], .10)); m.face([V((*a, .104)), V((*b, .104)), V((0, 0, .150))], ('white', 'steel', 'steel2', 'silver')[i], lit(o), o)
    return done(m, 'Shield_Tower')
def shield_hex():
    m = Prop(125); P = ngon(6, .285, PI / 6); dish(m, P, [(0, 0, 'steel2'), (0, .038, 'steel2'), (.010, .050, 'steel'), (.040, .050, 'steel2'), (.050, .032, 'orange')]); [stud(m, *p, .048, .020, .015, 'black2', 8) for p in ngon(6, .256, PI / 6)]
    chunk(m, [(-.024, .02), (-.030, -.135), (-.024, -.150), (.024, -.150), (.030, -.135), (.024, .02)], .030, .060, 'bone', .010); chunk(m, [(-.028, .100), (-.024, .118), (.024, .118), (.028, .100)], .030, .058, 'bone', .008); chunk(m, [(-.122, .016), (-.122, .084), (-.106, .100), (.106, .100), (.122, .084), (.122, .016), (.106, 0), (-.106, 0)], .030, .088, 'black2', .014, 0, 'steel2', 'black2'); return done(m, 'Shield_Hex')
def shield_spike():
    m = Prop(126); n = 16; P = ngon(n, .222, PI / n); dish(m, P, [(0, 0, 'black2'), (0, .030, 'black2'), (.010, .040, 'black2'), (.034, .040, 'black2'), (.040, .034, 'black'), (.050, .034, 'black2'), (.056, .048, 'black2'), (.068, .048, 'black2'), (.076, .030, 'crimson')])
    for i in range(8): a = PI / 4 * i; d = V((math.cos(a), math.sin(a), 0)); limb(m, [(*(d * .148 + UP * .038), .026), (*(d * .170 + UP * .042), .040), (*(d * .315 + UP * .026), 0)], lambda i, j: ('steel', 'white', 'steel2', 'silver')[j % 4], 4, .8, rot=0)
    q = ngon(4, .074, 0)
    for i in range(4): a, b = q[i], q[(i + 1) % 4]; o = V((a[0] + b[0], a[1] + b[1], .10)); m.face([V((*a, .030)), V((*b, .030)), V((0, 0, .118))], ('steel', 'white', 'steel2', 'silver')[i], lit(o), o)
    return done(m, 'Shield_Spike')
def shield_moon():
    m = Prop(127); n = 16; T = [math.radians(124 + 292 * i / n) for i in range(n + 1)]; W = lambda i: .150 * math.sin(PI * min(max(i / n, .02), .98)) ** .72; S = lambda w: [(0, .010), (-.010, .036), (-min(.026, w * .3), .036), (-min(.034, w * .38), .026), (-w * .60, .050), (-max(w - .016, w * .82), .030), (-w, .012)]
    R = [[V((.285 * math.cos(t), .285 * math.sin(t), 0)) * ((.285 + a) / .285) + UP * h for a, h in S(W(i))] for i, t in enumerate(T)]
    for i, (A, B) in enumerate(zip(R, R[1:])):
        for j, c in enumerate(('gold', 'flame', 'gold', 'grip_blue', 'sky', 'ice')):
            q = [A[j], A[j + 1], B[j + 1], B[j]]; N = (q[1] - q[0]).cross(q[3] - q[0]); N = N if N.z > 0 else -N; m.face(q, c, lit(N, 0, .30), UP)
        o = (A[0] + B[0]); m.face([A[0], B[0], B[0] + V((0, 0, -B[0].z)), A[0] + V((0, 0, -A[0].z))], 'gold', -1, V((o.x, o.y, 0))); m.face([A[-1], B[-1], B[-1] + V((0, 0, -B[-1].z)), A[-1] + V((0, 0, -A[-1].z))], 'grip_blue', -1, -V((o.x, o.y, 0))); m.face([V((p.x, p.y, 0)) for p in (A[0], B[0], B[-1], A[-1])], 'navy', -1, -UP)
    for A, t, s in ((R[0], T[0], -1), (R[-1], T[-1], 1)): c = V((.262 * math.cos(t + s * .16), .262 * math.sin(t + s * .16), .006)); [m.face([A[j], A[j + 1], c], ('gold', 'flame', 'gold', 'grip_blue', 'sky', 'ice')[j], 0, UP) for j in range(6)]; m.face([A[0], c, V((A[0].x, A[0].y, 0))], 'gold', -1, V((A[0].x, A[0].y, 0))); m.face([A[-1], c, V((A[-1].x, A[-1].y, 0))], 'grip_blue', -1, -V((A[-1].x, A[-1].y, 0)))
    m.sweep([(0, -.245, .042), (0, -.185, .056), (0, .020, .044)], UP, .034, .040, 'gold', .010); boss(m, 0, .058, .012, .050, .062, 'ice', 10, 'gold', 1.36); return done(m, 'Shield_Moon')
def shield_wing():
    m = Prop(128); P = [(0, .235), (.060, .205), (.118, .195), (.118, .060), (.098, -.080), (.056, -.190), (0, -.280), (-.056, -.190), (-.098, -.080), (-.118, .060), (-.118, .195), (-.060, .205)]
    both(lambda s: [plume(m, [(s * .070, y0), (s * (.080 + x1) * .56, y0 - .024 + b), (s * x1, y1)], w, *((u, v) if s < 0 else (v, u)), z=.012 + .007 * i, th=.017) for i, (y0, x1, y1, w, b) in enumerate(((-.060, .172, -.130, .024, 0), (-.012, .212, -.070, .027, 0), (.040, .246, .010, .030, 0), (.092, .270, .110, .032, -.004), (.142, .282, .226, .034, -.010))) for u, v in [(('white', 'silver'), ('fur', 'fur2'))[i % 2]]])
    dish(m, P, [(0, 0, 'gold'), (0, .052, 'gold'), (.008, .064, 'flame'), (.020, .064, 'gold'), (.026, .052, 'sky')]); I = inset2(ccw2(P), .026); f = lambda x, y: .012 * max(0, 1 - abs(x) / .095)
    for s in (1, -1):
        h = clip(I, -s, 0, 0); chunk(m, h, .044, .053, 'sky' if s < 0 else 'grip_blue', .001, 0, zf=f)
        for y in (.030, -.055): q = clip(clip(h, s * .62, -1, -(y - .001)), s * -.62, 1, y + .040); len(q) > 2 and chunk(m, q, .050, .068, 'white' if s < 0 else 'silver', .006, 0, zf=f)
    boss(m, 0, .135, .058, .032, .034, 'flame', 10, 'gold', 1.42); return done(m, 'Shield_Wing')
def shield_crystal():
    m = Prop(129)
    for x, y, a, L, w, h, z, c in ((-.075, -.02, 104, .262, .066, .042, 0, 1), (.082, -.02, 76, .245, .064, .042, 0, 2), (-.085, .06, -78, .260, .060, .040, 0, 2), (.080, .06, -104, .275, .062, .040, 0, 1), (-.118, .02, 118, .150, .044, .036, 0, 0), (.122, .0, 60, .150, .044, .036, 0, 1), (0, -.06, 90, .345, .078, .058, .004, 0), (.0, .08, -90, .370, .074, .054, .003, 0)): crystal(m, x, y, a, L, w, h, (('ice3', 'ice', 'ice2'), ('ice', 'ice3', 'ice2'), ('ice3', 'ice2', 'sky'))[c], z + .004, .04, .66)
    both(lambda s: m.sweep([(-s * .185, -.095, .010), (-s * .150, -.075, .048), (-s * .060, -.030, .070), (0, 0, .076), (s * .060, .030, .070), (s * .150, .075, .048), (s * .185, .095, .010)], UP, .040, .018, 'navy', .006)); boss(m, 0, 0, .070, .048, .046, 'sky', 10, 'gold', 1.30); return done(m, 'Shield_Crystal')
def shield_scale():
    P = [(0, .250), (.105, .218), (.205, .200), (.210, .060), (.178, -.070), (.110, -.185), (0, -.285), (-.110, -.185), (-.178, -.070), (-.210, .060), (-.205, .200), (-.105, .218)]; m = Prop(130); dish(m, P, [(0, 0, 'gold'), (0, .044, 'gold'), (.009, .056, 'flame'), (.022, .056, 'gold'), (.030, .030, 'scale2')]); I = inset2(ccw2(P), .026); q, d = .039, .036; ED = [((b - a).normalized(), V((-(b - a).normalized().y, (b - a).normalized().x)).dot(a) - .020) for a, b in zip(I, I[1:] + I[:1])]
    for r in range(7):       # 아래줄부터 위로: 가운데가 접힌 뾰족한 비늘이 겹침
        y = -.190 + .056 * r
        for i in range(-6, 7):
            x = 2 * q * (i + .5 * (r % 2)); S = [(x, y + .058), (x - q, y + .050), (x - q, y), (x, y - d), (x + q, y), (x + q, y + .050)]
            if any(e.x * (b_ := V((-g.y, g.x))).x + e.y * b_.y < g2 for e in [V(p) for p in ((x - q * .9, y), (x + q * .9, y), (x, y - d * .9), (x - q * .5, y + .045), (x + q * .5, y + .045))] for g, g2 in ED): continue
            a, b = ('jade', 'scale') if (i + r) % 3 else ('mint', 'jade'); z = lambda p, e: V((*p, e)); T, Bm = .034 + .002 * (r % 2), .048
            m.face([z(S[0], T), z(S[1], T - .004), z(S[2], Bm - .008), z(S[3], Bm)], a, 0, UP); m.face([z(S[0], T), z(S[3], Bm), z(S[4], Bm - .008), z(S[5], T - .004)], b, -1, UP)
            for u, v in ((2, 3), (3, 4)): m.face([z(S[u], Bm - (.008 if u == 2 else 0)), z(S[v], Bm - (0 if v == 3 else .008)), z(S[v], .026), z(S[u], .026)], 'scale2', -1, V(((S[u][0] + S[v][0]) / 2 - x, -1, 0)))
    both(lambda s: limb(m, [(s * .172, .190, .026, .034), (s * .200, .232, .028, .032), (s * .222, .272, .030, .024), (s * .216, .312, .030, .013), (s * .196, .338, .030, 0)], 'bone', 7)); E = lambda w, h: [(-w, .165), (-w * .62, .165 + h * .62), (0, .165 + h), (w * .62, .165 + h * .62), (w, .165), (w * .62, .165 - h * .62), (0, .165 - h), (-w * .62, .165 - h * .62)]
    chunk(m, E(.112, .060), .036, .070, 'gold', .010, 0, 'flame'); boss(m, 0, .165, .064, .044, .030, 'flame', 12); chunk(m, [(0, .203), (-.010, .165), (0, .127), (.010, .165)], .074, .098, 'black', .002); return done(m, 'Shield_Scale')
