# -*- coding: utf-8 -*-
# 음식·음료·재료 17가지와 빈 병 상자 (로우폴리). 석고 레퍼런스 ArtSource/Props/References/P46~P51의 면 꺾임을 옮김
# 좌표는 prop_parts.py와 같음: 앞이 -Y, 바닥이 z=0. 색 이름 끝에 *를 붙이면 속이 비치는 유리(Props_Glass)
from prop_parts import *

def torus(m, z, R, r, col, col2=None, k=14, c=(0, 0), wob=0.):
    """감은 끈 한 바퀴. 두 색을 주면 꼬인 밧줄"""
    hull(m, [[(c[0] + (R + r * math.cos(b)) * math.cos(a), c[1] + (R + r * math.cos(b)) * math.sin(a), z + wob * math.sin(a * 2) + r * math.sin(b)) for b in [2 * PI * j / 4 + (i * .8 if col2 else 0) for j in range(4)]] for i in range(k + 1) for a in [2 * PI * i / k]], (lambda i, j: (col, col2)[j % 2]) if col2 else col)
def bump(k, n, e): return [1 + e * math.cos(n * 2 * PI * j / k) for j in range(k)]
def octa(z, w, c): return [(a, b, z) for a, b in ((w, -w + c), (w, w - c), (w - c, w), (-w + c, w), (-w, w - c), (-w, -w + c), (-w + c, -w), (w - c, -w))]
def shine(m, prof, a, w, e=.0012):
    """유리에 비친 밝은 줄: 병 옆면을 따라가는 가는 띠"""
    P = lambda r, z, t: V((r * math.cos(math.radians(t)), r * math.sin(math.radians(t)), z)); [m.face([P(r0 + e, z0, a - w), P(r0 + e, z0, a + w), P(r1 + e, z1, a + w), P(r1 + e, z1, a - w)], 'white*', 0, P(1, 0, a)) for (r0, z0), (r1, z1) in zip(prof, prof[1:])]

# ---------------------------------------------------------------- 음료
def cider(name='Cider', full=True, cork=True):
    """배가 둥근 사과주 병 (유리, 민무늬). 가득 찬 병·빈 병·마개만 뺀 병이 모두 같은 병"""
    m = Prop(301); k = 12; q = -PI / 2 - PI / k; g = 'mint*'
    m.lathe([(r, z, g, 0) for r, z in ((0, 0), (.062, 0), (.094, .016), (.116, .056), (.121, .098), (.110, .146), (.084, .194), (.058, .238), (.044, .276), (.040, .300), (.054, .303), (.060, .316), (.054, .329), (.041, .332), (.044, .358), (.036, .362), (.029, .358), (.028, .300))], k, rot=q)
    if full: m.lathe([(r, z, c, 0) for r, z, c in ((0, .010, 'gold'), (.058, .010, 'gold'), (.085, .025, 'gold'), (.105, .060, 'flame'), (.110, .098, 'flame'), (.099, .143, 'flame'), (.074, .190, 'flame'), (.049, .232, 'flame'), (.037, .262, 'wax'), (0, .262, 'wax'))], k, rot=q)
    c = math.cos(PI / k); shine(m, [(.1165 * c, .060), (.121 * c, .098), (.110 * c, .144)], -120, 6); shine(m, [(.106 * c, .154), (.086 * c, .190)], -120, 6)
    if cork:
        m.lathe([(0, .318, 'haft', 0), (.026, .318, 'haft', 0), (.027, .366, 'haft', 0), (.050, .370, 'haft', 0), (.058, .388, 'haft', 0), (.050, .408, 'log', 0), (.024, .420, 'log', 0), (0, .422, 'log', 0)], k, rot=q); torus(m, .344, .047, .0075, 'rope1', 'rope2'); torus(m, .362, .046, .0065, 'rope1', 'rope2')
        ball(m, (.030, -.046, .346), .013, 'rope1', 6); [limb(m, [(.030, -.048, .344, .007), (.030 + s * .012, -.064, .318, .007), (.030 + s * .020, -.070, .288, .008)], 'rope1', 5, up=(0, 1, 0)) for s in (-1, 1)]
    return done(m, name)
def cider_empty(): return cider('CiderEmpty', False, False)
def cider_open(): return cider('CiderOpen', True, False)
def rum():
    """낮고 아주 넓은 팔각 병 (민무늬): 길게 기운 어깨, 목에 감은 굵은 밧줄 세 바퀴, 넓은 마개"""
    m = Prop(302); m.lathe([(r, z, c, 0) for r, z, c in ((0, 0, 'ember'), (.118, 0, 'ember'), (.142, .022, 'ember'), (.142, .142, 'ember'), (.050, .224, 'orange'), (.044, .238, 'ember'), (.042, .302, 'ember'))], 8, rot=PI / 8)
    for z, r in ((.240, .057), (.262, .055), (.284, .054)): torus(m, z, r, .0130, 'rope1', 'rope2', 16)
    m.lathe([(0, .290, 'haft', 0), (.038, .290, 'haft', 0), (.054, .352, 'log', 0), (.047, .362, 'log', 0), (0, .362, 'log', 0)], 8, rot=PI / 8); turn(m, 0, rz=-12); return done(m, 'Rum')
def vodka():
    """키 큰 네모 유리병 (민무늬): 넓게 깎은 모서리, 두 단 어깨, 목 고리, 다이아몬드 모양 유리 마개"""
    m = Prop(303); g = 'ice*'; hull(m, [octa(0, .060, .026), octa(.010, .068, .030), octa(.236, .072, .031), octa(.246, .066, .028), octa(.248, .056, .024), octa(.264, .054, .023), octa(.268, .044, .018), octa(.280, .042, .017), octa(.284, .026, .011), octa(.316, .024, .010)], g, g)
    hull(m, [octa(.010, .056, .024), octa(.230, .061, .026), octa(.236, .056, .024)], lambda i, j: 'ice3', 'ice', 'white'); hull(m, [octa(.310, .030, .012), octa(.314, .038, .016), octa(.328, .038, .016), octa(.332, .028, .012)], 'silver', 'silver', 'silver')
    k = 6; hull(m, [[(r * math.cos(2 * PI * (j + .5) / k), r * math.sin(2 * PI * (j + .5) / k), z) for j in range(k)] for r, z in ((.016, .328), (.053, .392), (.036, .420), (.0006, .438))], lambda i, j: ('ice2', 'ice', 'ice3')[i] if j % 2 else ('ice', 'ice3', 'white')[i], 'ice2')
    y = lambda z: -(.068 + .004 * (z - .010) / .226) - .0012; [m.face([V((x0, y(z0), z0)), V((x1, y(z0), z0)), V((x1, y(z1), z1)), V((x0, y(z1), z1))], 'white*', 0, (0, -1, 0)) for x0, x1, z0, z1 in ((-.033, -.021, .060, .214), (-.033, -.021, .036, .050))]; turn(m, 0, rz=-22); return done(m, 'Vodka')
def fine_wine():
    """세로 골이 팬 날씬한 병 (민무늬): 나팔 굽, 긴 목, 목에 맨 리본, 둥근 금 마개"""
    m = Prop(304); k = 20; F = lambda r, z, e: [(r * (1 + e * (1 if j % 2 else -1)) * math.cos(2 * PI * j / k - PI / 2), r * (1 + e * (1 if j % 2 else -1)) * math.sin(2 * PI * j / k - PI / 2), z) for j in range(k)]
    m.lathe([(r, z, 'gold', 0) for r, z in ((0, 0), (.066, 0), (.070, .010), (.062, .020), (.038, .032), (.028, .046), (.036, .054), (.036, .062), (.026, .066))], 12); hull(m, [F(.026, .062, .04), F(.042, .096, .09), F(.066, .160, .09), F(.082, .222, .08), F(.080, .262, .08), F(.058, .300, .08), F(.032, .324, .04), F(.025, .346, 0), F(.024, .392, 0)], lambda i, j: 'amethyst')
    m.lathe([(r, z, 'gold', 0) for r, z in ((0, .384), (.034, .384), (.038, .392), (.036, .402), (.020, .406), (0, .406))], 12); m.lathe([(r, z, 'gold', 0) for r, z in ((0, .398), (.020, .402), (.034, .416), (.039, .436), (.034, .456), (.019, .469), (0, .473))], 10)
    torus(m, .350, .030, .009, 'crimson'); n = len(m.f); bowknot(m, (0, -.038, .350), .72, 'crimson', 'grip_red', True); turn(m, 0, rz=-10); return done(m, 'FineWine')
def milk():
    """코르크 마개가 꽂힌 우유 유리병 (민무늬): 두꺼운 둥근 테, 어깨까지 하얀 우유"""
    m = Prop(305); k = 12; q = -PI / 2 - PI / k; g = 'ice*'; m.lathe([(r, z, g, 0) for r, z in ((0, 0), (.080, 0), (.094, .012), (.096, .030), (.096, .176), (.088, .206), (.068, .236), (.060, .252), (.060, .272))], k, rot=q)
    m.lathe([(r, z, 'white', 0) for r, z in ((0, .008), (.076, .008), (.086, .020), (.087, .176), (.080, .201), (.061, .230), (.052, .248), (0, .249))], k, rot=q)
    m.lathe([(r, z, 'ice', 0) for r, z in ((.052, .268), (.063, .268), (.074, .273), (.079, .283), (.074, .295), (.062, .299), (.050, .296))], k, rot=q)
    m.lathe([(r, z, c, 0) for r, z, c in ((0, .254, 'haft'), (.045, .254, 'haft'), (.052, .296, 'haft'), (.063, .356, 'haft'), (.057, .366, 'log'), (0, .366, 'log'))], k, rot=q); return done(m, 'Milk')

# ---------------------------------------------------------------- 음식
def cheese_slice():
    """세모 한 조각: 둥근 껍질이 뒤, 움푹 팬 구멍"""
    m = Prop(306); r, h, b = .290, .150, .018; A = [math.radians(a) for a in (-21, -7, 7, 21)]; P = lambda a, q, z: V((q * math.cos(a), q * math.sin(a), z))
    for i, (a, c) in enumerate(zip(A, A[1:])):
        o = P((a + c) / 2, 1, 0); m.face([P(a, r - .008, 0), P(c, r - .008, 0), P(c, r, .012), P(a, r, .012)], 'ember', -1, o - UP); m.face([P(a, r, .012), P(c, r, .012), P(c, r, h - b), P(a, r, h - b)], 'ember', (0, 1, 0)[i] - 1, o); m.face([P(a, r, h - b), P(c, r, h - b), P(c, r - b, h), P(a, r - b, h)], 'orange', 1, o + UP); m.face([P(a, r - b, h), P(c, r - b, h), P(c, r - b - .012, h + .0004), P(a, r - b - .012, h + .0004)], 'orange', 0, UP); m.face([P(a, r - b - .012, h), P(c, r - b - .012, h), P(c, .012, h), P(a, .012, h)], 'flame', 0, UP); m.face([P(a, r - .008, 0), P(c, r - .008, 0), P(c, .012, 0), P(a, .012, 0)], 'orange', -1, -UP)
    for a, s in ((A[0], -1), (A[-1], 1)):
        o = V((-math.sin(a), math.cos(a), 0)) * s; m.face([P(a, .012, 0), P(a, r - .008, 0), P(a, r, .012), P(a, r, h - b), P(a, r - b, h), P(a, .012, h)], 'wax', 0 if s < 0 else -1, o)
        for q, z, e in ((.085, .042, .016), (.128, .104, .019), (.170, .050, .024), (.226, .098, .018), (.236, .036, .012), (.066, .108, .012)): [m.face([P(a, q + dx + g * math.cos(t * PI / 4), z + dz + g * math.sin(t * PI / 4)) + o * d for t in range(8)], c, sh, o) for g, dx, dz, d, c, sh in ((e, 0, 0, .0016, 'gold', -1), (e * .74, e * .14, -e * .18, .0028, 'gold', 1))]
    m.face([P(A[0], .012, 0), P(A[-1], .012, 0), P(A[-1], .012, h), P(A[0], .012, h)], 'wax', 0, (-1, 0, 0))
    for x, y, e in ((.150, -.018, .017), (.225, .030, .014)): [m.face([V((x + dx + g * math.cos(t * PI / 4), y + dx + g * math.sin(t * PI / 4), h + d)) for t in range(8)], 'gold', sh, UP) for g, dx, d, sh in ((e, 0, .0016, -1), (e * .74, .003, .0028, 1))]
    turn(m, 0, rz=28); return done(m, 'CheeseSlice')
def dried_meat():
    """물결치는 육포 여러 장을 끈으로 묶음"""
    m = Prop(307)
    for i, (y, z, a, L, p) in enumerate(((-.052, .000, 5, .172, 0), (.004, .002, -3, .178, 2), (.056, .000, -8, .166, 4), (-.032, .036, -5, .180, 1), (.028, .038, 4, .174, 3), (-.004, .072, -1, .182, 5))):
        n = len(m.f); X = [-1, -.72, -.44, -.16, .16, .44, .72, 1]; c, c2 = (('grip_red', 'crimson'), ('leather2', 'grip_red'))[i % 2]
        S = lambda j: [(X[j] * L, u * (.030 + .004 * math.sin(j * 2.1 + p)) + .005 * math.sin(j * 1.7 + p), z + .012 + v + .009 * math.sin(j * 1.9 + p) * (abs(X[j]) > .3)) for u, v in ((-1, .004), (-.9, -.011), (.9, -.011), (1, .004), (.55, .014), (-.55, .014))]
        hull(m, [S(j) for j in range(8)], lambda q, j, c=c, c2=c2: 'rose' if j in (0, 2, 3, 5) and (q + j) % 3 == 0 else c2 if j == 4 and q % 2 else c, 'rose', 'rose'); turn(m, n, rz=a, t=(0, y, 0))
    O = [(-.092, .010), (-.096, .030), (-.070, .074), (-.034, .110), (.026, .112), (.062, .080), (.094, .036), (.092, .010), (.070, -.006), (-.070, -.006)]
    for x in (-.017, .003, .023): hull(m, [[(x + q * .010, y * (1 + w * .11), .046 + (z - .046) * (1 + w * .11)) for y, z in O] for q, w in ((-1, 0), (0, 1), (1, 0))], 'rope1')
    turn(m, 0, rz=-24); return done(m, 'DriedMeat')
def apple():
    """다섯 갈래로 볼록한 큰 사과, 휜 꼭지, 잎 한 장"""
    m = Prop(308); k = 15; E = lambda r, z, e: [(r * f * math.cos(2 * PI * j / k), r * f * math.sin(2 * PI * j / k), z) for j, f in enumerate(bump(k, 5, e))]
    hull(m, [E(.034, .006, .10), E(.062, 0, .10), E(.098, .034, .07), E(.126, .092, .05), (E(.134, .140, .05)), E(.118, .184, .06), E(.076, .208, .09), E(.040, .200, .10), E(.0006, .172, 0)], lambda i, j: 'ember' if i in (4, 5) and j in (8, 9) else 'crimson', 'grip_red')
    limb(m, [(0, 0, .168, .008), (.004, 0, .205, .008), (.016, 0, .242, .011)], 'bark', 6, up=(0, 1, 0)); n = len(m.f); leafy(m, ((0, 0), (.045, .018), (.110, 0)), .034, 'leaf', 'leaf2', 'lime', 0, .012, 6); turn(m, n, ry=-22, rz=195, t=(.006, 0, .212)); return done(m, 'Apple')
def eggs():
    """지푸라기 둥지에 담긴 달걀 세 알"""
    m = Prop(309); import random as rnd; r = rnd.Random(7); k = 14; J = [1 + .05 * math.sin(j * 2.6) for j in range(k)]; N = lambda R, z: [(R * J[j] * math.cos(2 * PI * j / k), R * J[j] * math.sin(2 * PI * j / k), z) for j in range(k)]
    hull(m, [N(.100, 0), N(.142, .018), N(.162, .056), N(.152, .084), N(.124, .088), N(.104, .056), N(.060, .030), N(.0006, .026)], lambda i, j: ('rope1', 'rope2', 'haft')[(i + j) % 3] if i < 4 else 'haft', 'haft')
    for i in range(30):       # 삐져나온 지푸라기
        a = 2 * PI * i / 30 + r.uniform(-.08, .08); z = (.022, .050, .078)[i % 3]; R = (.150, .166, .150)[i % 3]; d = r.uniform(.45, .62) * (1 if i % 2 else -1); q = r.uniform(-.016, .016); limb(m, [(R * 1.03 * math.cos(a - d / 2), R * 1.03 * math.sin(a - d / 2), z - q, .0062), (R * 1.05 * math.cos(a), R * 1.05 * math.sin(a), z, .0068), (R * 1.16 * math.cos(a + d / 2), R * 1.16 * math.sin(a + d / 2), z + q + .006, .0052)], ('rope1', 'wax', 'rope2')[i % 3], 4)
    for x, y, rx, rz, c in ((-.058, -.034, 62, 28, 'white'), (.060, -.030, 62, -30, 'bone'), (.002, .058, 14, 0, 'white')):
        n = len(m.f); hull(m, [[(q * math.cos(2 * PI * j / 11), q * math.sin(2 * PI * j / 11), z) for j in range(11)] for q, z in ((.0006, -.058), (.028, -.052), (.046, -.032), (.054, -.004), (.049, .028), (.034, .056), (.016, .072), (.0006, .077))], c); turn(m, n, rx=rx, rz=rz, t=(x, y, .098 if rx > 50 else .104), s=(1.18, 1.18, 1.18))
    return done(m, 'Eggs')

# ---------------------------------------------------------------- 재료
def paper(m, P, col, cut=(), t=.005):
    """접힌 자국이 있는 종이 한 장: P[i][j]는 윗면 점. 모서리 칸은 모서리가 접히는 쪽으로 나눔. cut의 점이 든 삼각형은 뺌(접어 넘긴 귀퉁이)"""
    n, k = len(P) - 1, len(P[0]) - 1; T = []; E = {}
    for i in range(n):
        for j in range(k): a, b, c, d = (i, j), (i + 1, j), (i + 1, j + 1), (i, j + 1); T += [(a, b, d), (b, c, d)] if (i + .5 < n / 2) == (j + .5 < k / 2) else [(a, b, c), (a, c, d)]
    T = [q for q in T if not set(q) & set(cut)]; A = lambda p: V(P[p[0]][p[1]])
    for q in T:
        N = (A(q[1]) - A(q[0])).cross(A(q[2]) - A(q[0])); N = N if N.z > 0 else -N; m.face([A(p) for p in q], col, lit(N), N); m.face([A(p) - UP * t for p in q], col, -1, -N)
        for e in zip(q, q[1:] + q[:1]): E.setdefault(frozenset(e), []).append((e, q))
    for L in E.values():
        if len(L) == 1: (a, b), q = L[0]; o = (A(a) + A(b)) / 2 - sum((A(p) for p in q), V((0, 0, 0))) / 3; m.face([A(a), A(b), A(b) - UP * t, A(a) - UP * t], col, 1, o)
def salt_paper():
    """네 귀퉁이가 살짝 들린 종이 가운데에 뾰족하게 모은 굵은 소금"""
    m = Prop(310); import random as rnd; r = rnd.Random(4); U = (-1, -.52, 0, .52, 1); z = lambda i, j: {4: .052, 3: .016, 2: .006}.get(abs(i - 2) + abs(j - 2), .006) + (.010 if (i, j) in ((0, 2), (4, 2)) else 0) - (.0 if (i, j) != (2, 2) else 0)
    paper(m, [[(.180 * U[i] * (.95 if abs(i - 2) + abs(j - 2) == 4 else 1), .180 * U[j] * (.95 if abs(i - 2) + abs(j - 2) == 4 else 1), z(i, j)) for j in range(5)] for i in range(5)], 'rope2')
    X = lambda s, c: m.lathe([(0, -s * .34, c, 0), (s * .50, -s * .22, c, 0), (s * .58, s * .10, c, 0), (s * .24, s * .50, c, 0), (0, s * .56, c, 0)], 5)      # 소금 결정 한 알 (각설탕과 달리 다섯 모로 깨진 모양)
    k = 9; F = lambda q, h, s: [(q * (1 + .10 * math.sin(j * 2.3 + s)) * math.cos(2 * PI * j / k), q * (1 + .10 * math.sin(j * 2.3 + s)) * math.sin(2 * PI * j / k), h) for j in range(k)]; hull(m, [F(.104, .005, 0), F(.084, .034, 1), F(.052, .080, 2), F(.022, .118, 3), F(.0006, .130, 0)], lambda i, j: 'white' if (i + j) % 3 else 'ice3')
    for q, h, c, s0 in ((.094, .016, 9, .034), (.062, .052, 7, .038), (.032, .092, 4, .038), (0, .132, 1, .042)):
        for j in range(c): a = 2 * PI * (j + q * 9) / c + r.uniform(-.15, .15); s = s0 * r.uniform(.85, 1.12); n = len(m.f); X(s * 1.12, 'white' if j % 3 else 'ice3'); turn(m, n, rx=r.uniform(-35, 35), ry=r.uniform(-35, 35), rz=r.uniform(0, 90), t=(q * math.cos(a), q * math.sin(a), h + .006))
    for x, y, s in ((-.128, -.058, .022), (.112, -.094, .024), (.020, -.138, .020), (-.060, -.122, .017)): n = len(m.f); X(s * 1.1, 'white'); turn(m, n, rx=12, rz=x * 400, t=(x, y, .018))
    turn(m, 0, rz=14); return done(m, 'SaltPaper')
def flour():
    """목을 묶은 통통한 밀가루 자루, 주름진 입, 밀 이삭 문양"""
    m = Prop(311); k = 16; F = lambda r, z, e, d=1.: [(r * (1 + e * (-1) ** j) * math.cos(2 * PI * j / k + .1), r * d * (1 + e * (-1) ** j) * math.sin(2 * PI * j / k + .1), z + (.010 * math.sin(j * 1.9) if z > .33 else 0)) for j in range(k)]
    hull(m, [F(.112, 0, .01), F(.136, .014, .015), F(.142, .070, .01, .92), F(.132, .150, .012, .92), F(.108, .222, .03), F(.074, .270, .08), F(.046, .292, .10), F(.054, .310, .13), F(.094, .352, .13), F(.106, .372, .12), F(.092, .372, .12), F(.040, .316, .10), F(.0006, .306, 0)], lambda i, j: 'fur2' if i > 8 else 'bone' if i < 5 or j % 2 else 'fur2', 'bone2')
    torus(m, .290, .056, .011, 'crimson', None, 16); torus(m, .304, .056, .010, 'crimson', None, 16); ball(m, (.030, -.058, .298), .017, 'crimson', 6); [limb(m, [(.032, -.060, .296, .009), (.044 + s * .012, -.088, .262, .009), (.048 + s * .026, -.112, .218, .010)], 'crimson', 5, up=(0, 1, 0)) for s in (-1, 1)]
    n = len(m.f); limb(m, [(0, -.004, -.070, .0055), (0, -.004, .040, .005)], 'gold', 5, up=(0, 1, 0))      # 밀 이삭
    for i in range(4): z = -.012 + .026 * i; both(lambda s: front(m, [(s * .003, z), (s * .024, z + .014), (s * .026, z + .034), (s * .008, z + .022)], .004, -.012, 'gold', .004, 0, 'flame'))
    front(m, [(-.010, .090), (0, .082), (.010, .090), (0, .122)], .004, -.012, 'flame', .004); turn(m, n, rx=-7, ry=14, t=(-.014, -.139, .112)); return done(m, 'Flour')
def specks(m, T, n, r, cols, seed, e=.0010):
    """가루에 섞인 아주 작은 알갱이: 면 위에 붙인 작은 세모. T는 [(위치, 바깥 방향)]을 주는 함수"""
    import random as rnd; q = rnd.Random(seed)
    for i in range(n):
        p, o = T(q); o = o.normalized(); a = o.cross(V((0, 1, .01))).normalized(); b = o.cross(a); t = q.uniform(0, 6); s = r * q.uniform(.7, 1.2); m.face([p + o * e + a * (s * math.cos(t + d)) + b * (s * math.sin(t + d)) for d in (0, 2.1, 4.2)], cols[i % len(cols)], 0, o)
def pepper():
    """마름모로 놓고 뒤 귀퉁이를 접어 넘긴 종이 가운데에 소복하게 쌓은 고운 후춧가루"""
    m = Prop(312); U = (-1, -.52, 0, .46, 1); L = {(0, 0): .026, (0, 4): .040, (4, 0): .040, (2, 0): .010, (0, 2): .012, (4, 2): .010, (2, 4): .010}
    G = [[(.165 * U[i], .165 * U[j], L.get((i, j), .006)) for j in range(5)] for i in range(5)]; paper(m, G, 'bone', ((4, 4),)); A, B = V(G[4][3]), V(G[3][4]); C = V((.165 * .40, .165 * .40, .050)); up = V((.003, .003, .006))
    [m.face(q, 'bone2', s, o) for q, s, o in (([A + up, B + up, C + up], 0, UP), ([A, B, C], -1, -UP), ([A, B, B + up, A + up], 1, (1, 1, 0)), ([B, C, C + up, B + up], -1, (-1, 0, 0)), ([C, A, A + up, C + up], -1, (0, -1, 0)))]
    k, c = 14, -.018; R = ((.126, .006), (.112, .012), (.088, .030), (.060, .060), (.034, .090), (.014, .106), (.0004, .110)); W = lambda i, a: 1 + (.09, .08, .06, .04, .03, 0, 0)[i] * math.sin(3 * a + .8) + (.05, .04, .03, 0, 0, 0, 0)[i] * math.sin(5 * a)
    P = lambda i, a: V((c + R[i][0] * W(i, a) * math.cos(a), c + R[i][0] * W(i, a) * math.sin(a), R[i][1])); hull(m, [[P(i, 2 * PI * j / k) for j in range(k)] for i in range(7)], 'black2')
    def on(q): i = q.randrange(1, 4); j = q.randrange(k); a, b = 2 * PI * j / k, 2 * PI * (j + 1) / k; u, v = q.uniform(.2, .8), q.uniform(.2, .8); lo = P(i, a).lerp(P(i, b), u); hi = P(i + 1, a).lerp(P(i + 1, b), u); return lo.lerp(hi, v), (P(i, b) - P(i, a)).cross(hi - lo)
    def off(q): a = q.uniform(0, 2 * PI); d = q.uniform(.128, .146); return V((c + d * math.cos(a), c + d * math.sin(a), .0068)), UP
    specks(m, on, 34, .0042, ('bone2', 'black', 'bone', 'black'), 3, .0016); specks(m, off, 16, .0036, ('black2', 'black'), 5); turn(m, 0, rz=45); return done(m, 'Pepper')
def pepper_shaker():
    """돌려 깎은 후추통: 굽, 잘록한 허리, 둥근 몸통, 구멍 난 돔 뚜껑"""
    m = Prop(313); k = 12; W = 'leather2'; m.lathe([(0, 0, W, 0), (.086, 0, W, 0), (.092, .012, W, 0), (.088, .030, W, 0), (.066, .042, 'gold', 0), (.066, .054, W, 0), (.060, .066, W, 0), (.084, .100, W, 0), (.092, .134, W, 0), (.084, .172, W, 0), (.062, .214, W, 0), (.060, .240, 'gold', 0), (.076, .246, 'gold', 0), (.080, .258, 'gold', 0), (.076, .268, 'gold', 0), (.066, .272, 'gold', 0), (.074, .280, 'flame', 0), (.072, .300, 'flame', 0), (.056, .326, 'flame', 0), (.028, .342, 'flame', 0), (0, .346, 'flame', 0)], k, rot=PI / k); ball(m, (0, 0, .357), .018, 'gold', 8)
    for i in range(k): a = 2 * PI * (i + .0) / k; n = len(m.f); m.face([V((.0065 * math.cos(t * PI / 3), .0065 * math.sin(t * PI / 3), .0)) for t in range(6)], 'black', 0, UP); d = V((.026, 0, .016)).normalized(); turn(m, n, ry=math.degrees(math.atan2(.026, .016)), t=(.0632 * math.cos(PI / k), 0, .3142)); turn(m, n, rz=math.degrees(a))
    m.lathe([(.0915 * 1.0, .126, 'gold', 0), (.096, .128, 'gold', 0), (.096, .140, 'gold', 0), (.0905, .142, 'gold', 0)], k, rot=PI / k); return done(m, 'PepperShaker')
def sugar():
    """양옆을 배처럼 접어 올린 파란 종이에 높고 부드럽게 쌓은 고운 설탕 가루"""
    m = Prop(314); X = (-.186, -.158, -.122, 0, .122, .158, .186); H = (.074, .040, .006, .006, .006, .040, .074); Y = (-1, -.5, 0, .5, 1); paper(m, [[(X[i], .150 * Y[j] * (.94 if i in (0, 6) else 1), H[i] + (.016 if i in (0, 6) and abs(j - 2) == 2 else -.012 if i in (0, 6) and j == 2 else .014 if i == 3 and abs(j - 2) == 2 else 0)) for j in range(5)] for i in range(7)], 'sky')
    k = 14; R = ((.132, .005, 0), (.128, .018, 0), (.106, .052, .3), (.078, .096, .8), (.050, .134, 1), (.024, .158, .5), (.0004, .165, 0)); W = lambda a, w: 1 + w * (.09 * math.cos(2 * a + .5) + .08 * math.sin(3 * a + 1.2))      # 부드러운 산등성이
    hull(m, [[(r * W(a, w) * math.cos(a), r * W(a, w) * .94 * math.sin(a) - (.010 * w if math.sin(a) < -.6 else 0), z) for a in [2 * PI * j / k + .1 for j in range(k)]] for r, z, w in R], 'white'); turn(m, 0, rz=10); return done(m, 'Sugar')
def honey():
    """배가 둥근 꿀단지: 테두리로 흘러내리는 꿀과 골이 팬 꿀 막대"""
    m = Prop(315); m.lathe([(0, 0, 'fur', 0), (.078, 0, 'fur', 0), (.092, .008, 'fur', 0), (.128, .056, 'sky', 0), (.137, .078, 'fur', 0), (.138, .112, 'fur', 0), (.120, .156, 'fur', 0), (.092, .184, 'fur', 0), (.090, .194, 'fur', 0), (.108, .200, 'fur', 0), (.112, .214, 'fur', 0), (.104, .226, 'fur', 0), (.088, .226, 'fur', 0), (.082, .206, 'gold', 0), (0, .206, 'gold', 0)], 12, rot=PI / 12)
    m.lathe([(.084, .210, 'flame', 0), (.088, .231, 'flame', 0), (.104, .232, 'flame', 0), (.116, .220, 'flame', 0), (.116, .206, 'flame', 0), (.106, .200, 'flame', 0)], 12, rot=PI / 12)
    R = lambda z: prof_([(-.226, .108), (-.200, .112), (-.184, .100), (-.156, .124), (-.112, .141), (-.078, .140)], -z)
    for a, z in ((-122, .148), (-96, .100), (-72, .160), (-46, .126), (-150, .168), (-14, .172), (60, .150), (150, .140)):
        t = math.radians(a); c, s = math.cos(t), math.sin(t); Z = [.212, (.212 + z) / 2, z + .010, z - .004, z - .016]; limb(m, [(c * R(q), s * R(q), q, w) for q, w in zip(Z, (.017, .013, .014, .019, .008))], 'flame', 6, up=(c, s, 0))
    limb(m, [(-.010, .012, .196, .012), (.036, .024, .262, .011), (.070, .034, .312, .013), (.088, .039, .340, .018), (.096, .042, .352, .014)], 'haft', 7); d = (V((.036, .024, .262)) - V((-.010, .012, .196))).normalized()
    for i in range(3): p = V((-.012, .012, .205)) + d * (.022 * i); limb(m, [(*(p - d * .009), .022), (*(p - d * .004), .032), (*(p + d * .004), .032), (*(p + d * .009), .022)], ('flame', 'haft', 'haft')[i], 8)
    return done(m, 'Honey')
def butter():
    """펼친 포장 종이 위에 바로 놓인 네모난 버터, 옆에 기대어 놓은 한 조각"""
    m = Prop(316); import random as rnd; r = rnd.Random(12); U = (-1, -.66, -.22, .22, .66, 1); I = lambda i: i in (0, 5)
    paper(m, [[(.215 * U[i] + r.uniform(-.008, .008), .170 * U[j] + r.uniform(-.008, .008), .058 if I(i) and I(j) else r.uniform(.012, .034) if I(i) or I(j) else .006) for j in range(6)] for i in range(6)], 'fur')
    m.box((-.026, .022, .065), .222, .144, .118, .014, 'flame'); m.box((-.026, .022, .1235), .194, .116, .006, .002, 'wax'); n = len(m.f); m.box((0, 0, .058), .038, .136, .112, .011, 'flame'); m.box((.0185, 0, .058), .004, .112, .088, .001, 'wax'); turn(m, n, ry=-26, rz=-14, t=(.144, -.012, .010)); turn(m, 0, rz=-18); return done(m, 'Butter')

# ---------------------------------------------------------------- 가구 (윤곽선 없음)
CRATE_CELL = .155     # 병 한 칸 (Assets/Scripts/Shop/EmptyBottles.cs의 Cell과 같게)
def bottle_crate():
    """빈 병 상자: 5 × 4칸, 널 두 장씩 두른 옆면, 모서리 기둥, 양 끝 손잡이 구멍. 칸막이보다 병이 위로 솟아 보임"""
    m = Prop(317); X, Y, H = CRATE_CELL * 2.5, CRATE_CELL * 2, .20; t = .022; m.bar(-X - t, -Y - t, .012, X + t, Y + t, .030, 'panel', .002)
    for i, (z0, z1) in enumerate(((.012, .098), (.106, H))):
        for s in (-1, 1): m.bar(-X - t, s * Y, z0, X + t, s * (Y + t), z1, ('wood', 'top')[i], .006)
    for s in (-1, 1):
        x0, x1 = s * X, s * (X + t); m.bar(x0, -Y, .012, x1, Y, .098, 'wood', .006); m.bar(x0, -Y, .106, x1, -.062, H, 'top', .006); m.bar(x0, .062, .106, x1, Y, H, 'top', .006); m.bar(x0, -.064, .106, x1, .064, .128, 'top', .004); m.bar(x0, -.064, .166, x1, .064, H, 'top', .006)
    for sx in (-1, 1):
        for sy in (-1, 1): x, y = sx * (X + .012), sy * (Y + .012); m.bar(x - .030, y - .030, 0, x + .030, y + .030, H + .022, 'log', .008)
    for i in range(1, 5): x = -X + CRATE_CELL * i; m.bar(x - .006, -Y, .028, x + .006, Y, .150, 'haft', .002)
    for i in range(1, 4): y = -Y + CRATE_CELL * i; m.bar(-X, y - .006, .028, X, y + .006, .150, 'haft', .002)
    return m.build('Prop_BottleCrate')

PANTRY = [('음료', [(cider, '사과주'), (cider_empty, '빈 사과주 병'), (rum, '럼주'), (vodka, '보드카'), (fine_wine, '고급 와인'), (milk, '우유')]), ('음식', [(cheese_slice, '치즈 조각'), (dried_meat, '말린 고기'), (apple, '사과'), (eggs, '달걀')]),
          ('재료', [(salt_paper, '소금'), (flour, '밀가루'), (pepper, '후추'), (pepper_shaker, '후추통'), (sugar, '설탕'), (honey, '꿀'), (butter, '버터')]), ('손님', [(cider_open, '마시는 사과주')])]
