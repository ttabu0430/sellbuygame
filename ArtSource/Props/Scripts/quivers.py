# -*- coding: utf-8 -*-
# 화살통 10가지 (기본 화살통은 prop_parts.quiver). 석고 레퍼런스 ArtSource/Props/References/P09, P10의 면 꺾임을 로우폴리로 옮김
# 눕혀 놓음: 화살 깃이 +X, 멜빵·고리는 뒤(+Y)
from prop_parts import *

def around(x, r, a, h=0.):
    ''"X축 둘레 a도 방향 표면 위의 점과 바깥 방향''"
    t = math.radians(a); d = V((0, math.cos(t), math.sin(t))); return V((x, 0, 0)) + d * (r + h), d
def scaleleaf(m, x0, x1, r0, r1, a, w, col, col2, bulge=.010, lift=.012, tip=-1):
    ''"통 겉에 붙은 접힌 비늘·잎 한 장: x0 뿌리에서 x1 끝으로''"
    p, d = around(x0, r0, a); q, _ = around((x0 + x1) / 2, (r0 + r1) / 2, a, bulge); e, _ = around(x1, r1, a, lift); s = d.cross(V((1, 0, 0))) * w; dn = d * .012; mid = p.lerp(e, .55); l, r = mid + s + d * bulge * .2, mid - s + d * bulge * .2; pl, pr = p + s * .72, p - s * .72
    for A, c, o in (([p, pl, l, e, q], col, 1), ([p, pr, r, e, q], col2, -1)): n = d + s.normalized() * .55 * o; m.face([A[0], A[1], A[2], A[4]], c, lit(n, 0, .2), n); m.face([A[2], A[3], A[4]], c, lit(n, 0, .2), n); m.face([A[2], A[3], A[3] - dn, A[2] - dn], c, -1, s * o + (e - p)); m.face([A[1], A[2], A[2] - dn, A[1] - dn], c, -1, s * o)

def quiver_leather():
    m = Prop(141); tube(m, [(-.31, 0), (-.31, .050), (-.294, .062), (-.27, .064), (.03, .080), (.03, .06), (-.03, .06), (-.03, 0)], 10, lambda i, j: 'wick' if i > 4 else 'leather'); tubering(m, -.268, .066, .026, 'leather2')
    k = 10; R = lambda x, r, f: [(x + f * max(0, math.sin(2 * PI * j / k - .9)) , r * math.cos(2 * PI * j / k + PI / k), r * math.sin(2 * PI * j / k + PI / k)) for j in range(k)]; hull(m, [R(.012, .080, 0), R(.022, .094, 0), R(.052, .100, .012), R(.082, .112, .030), R(.076, .092, .030), R(.03, .070, 0)], 'leather2')      # 접힌 목
    m.box((-.115, -.006, .070), .140, .104, .058, .016, 'leather2'); chunk(m, [(-.190, .050), (-.190, -.004), (-.115, -.034), (-.040, -.004), (-.040, .050)], .080, .108, 'leather', .008); stud(m, -.115, -.012, .106, .014, .012, 'gold', 8); arrows(m, .0, FIVE, 'haft', ('crimson', 'white')); strap(m, -.24, .02, .058, .010, 'leather2', .10); return done(m, 'Quiver_Leather')
def quiver_twin():
    m = Prop(142)
    for y, x0, c, fl, A in ((.066, -.31, 'grip_blue', ('flame', 'white'), [(.022, .016, .315), (-.018, .022, .345), (.0, -.026, .325)]), (-.066, -.27, 'sky', ('white', 'flame'), [(.020, .018, .315), (-.022, .010, .285), (.002, -.026, .30)])):
        tube(m, [(x0, 0), (x0, .046), (x0 + .016, .058), (.05, .062), (.05, .048), (0, .046), (0, 0)], 8, lambda i, j: 'wick' if i > 3 else c, y=y); n = len(m.f); arrows(m, .0, A, 'haft', fl, .027, 1.3); m.f[n:] = [[p + V((0, y, 0)) for p in q] for q in m.f[n:]]; tubering(m, .030, .062, .026, 'gold', 8, y)
    for x in (-.205, -.030):       # 두 통을 함께 묶은 넓은 띠
        P = [(.138, 0), (.120, .050), (.082, .074), (-.082, .074), (-.120, .050), (-.138, 0), (-.120, -.050), (-.082, -.074), (.082, -.074), (.120, -.050)]; hull(m, [[(x + dx, y * g, z * g) for y, z in P] for dx, g in ((-.022, .92), (-.022, .98), (-.014, 1.02), (.014, 1.02), (.022, .98), (.022, .92))], 'gold')
    m.sweep([(-.19, 0, .036), (-.04, 0, .036)], UP, .020, .020, 'flame', .005); q = [(0, .050), (-.040, 0), (0, -.050), (.040, 0)]; hull(m, [[(-.117 + a * k, b * k, z) for a, b in q] for k, z in ((1.25, .040), (1.25, .056), (1., .064))], 'gold', None, 'gold'); hull(m, [[(-.117 + a * k, b * k, z) for a, b in q] for k, z in ((.86, .062), (.36, .094))], lambda i, j: ('rose', 'white', 'crimson', 'grip_red')[j], None, 'rose'); strap(m, -.195, -.02, .125, .010, 'leather2', .085); return done(m, 'Quiver_Twin')
def quiver_fur():
    m = Prop(143); C = [(-.10, .0, .052), (-.15, .008, .080), (-.21, .022, .092), (-.265, .020, .086), (-.312, -.010, .070), (-.338, -.055, .046), (-.334, -.110, 0)]; limb(m, [(x, y, 0, r) for x, y, r in C], lambda i, j: 'white' if i > 3 else 'orange', 9, .9)
    for i, (x, y, r) in enumerate(C[1:6]):       # 꼬리에 겹겹이 난 털 다발
        d = V((C[i + 2][0] - x, C[i + 2][1] - y, 0)).normalized(); s = V((-d.y, d.x, 0))
        for j in range(5):
            a = PI * (j + .5 * (i % 2)) / 4.5 - .02; n = s * math.cos(a) + UP * math.sin(a) * .9; b = V((x, y, 0)) + n * r * .93; w = d.cross(n) * r * .52; t = b + d * .085 + n * r * .10; k = b + n * r * .14 + d * .016; c = 'fur' if i > 2 else 'orange'; m.face([b + w, k, t], c, 1, n + w.normalized() * .4); m.face([b - w, k, t], c, -1, n - w.normalized() * .4); m.face([b + w, k, b - w], c, 0, n - d * .4)
    tube(m, [(-.11, .052), (-.02, .066)], 9, 'leather2'); tubering(m, -.088, .070, .034, 'gold', 9); tube(m, [(-.03, .070), (.0, .090), (.045, .092), (.060, .076), (.050, .060), (.0, 0)], 9, lambda i, j: 'wick' if i > 3 else 'fur2'); [tufts(m, x, .084, .066 - .010 * i, 10, 'white', 'fur2', 1.10, .5 * i, 1.0, .20, low=-.9) for i, x in enumerate((-.045, -.012, .022))]; tubering(m, .066, .070, .016, 'leather', 9); arrows(m, .0, [(y, z, L + .015) for y, z, L in FIVE], 'haft', ('sky', 'white')); strap(m, -.16, .02, .066, .010, 'leather2', .11); return done(m, 'Quiver_Fur')
def quiver_birch():
    m = Prop(144); X = [-.29 + .056 * i for i in range(7)]; tube(m, [(x, (.076, .070, .074, .069, .074, .070, .078)[i]) for i, x in enumerate(X)], 9, 'fur'); tube(m, [(X[-1], .078), (.052, .078), (.052, .058), (.0, .056), (.0, 0)], 9, lambda i, j: 'log' if i < 2 else 'wick')
    tube(m, [(-.302, 0), (-.302, .022), (-.299, .024), (-.299, .046), (-.302, .048), (-.302, .066), (-.29, .076)], 9, lambda i, j: ('log', 'haft', 'haft', 'haft', 'log', 'bark')[i])
    for x, a, w in ((-.245, 78, .062), (-.200, 40, .046), (-.165, 112, .056), (-.105, 66, .070), (-.055, 122, .050), (-.010, 84, .060), (-.125, 18, .046), (.022, 44, .044), (-.235, 134, .046)): c, d = around(x, .066, a); s = d.cross(V((1, 0, 0))); [m.face([c + s * w * .5 + d * .002, c + d * .017 + V((.010 * k, 0, 0)), c - s * w * .5 + d * .002, c + d * .009], ('black2', 'black')[k > 0], 0, d + V((k * .8, 0, 0))) for k in (-1, 1)]
    limb(m, [(-.195, .050, .024, .020), (-.185, .092, .034, .016), (-.200, .124, .036, .012)], 'log', 6); limb(m, [(-.187, .088, .034, .011), (-.158, .118, .036, .008)], 'log', 5); [leafy(m, [a, b, c], .026, 'leaf', 'leaf2', 'lime', .030, .012, 6) for a, b, c in (((-.200, .120), (-.230, .140), (-.250, .196)), ((-.160, .116), (-.150, .160), (-.108, .186)))]
    arrows(m, .0, FIVE, 'log', ('orange', 'bone')); strap(m, -.13, .03, .062, .006, 'leather2', .085); return done(m, 'Quiver_Birch')
def quiver_leaf():
    m = Prop(145); r = lambda x: prof_(((-.30, .022), (-.20, .048), (-.08, .070), (.06, .082)), x); tube(m, [(-.30, 0), (-.30, .022), (-.20, .048), (-.08, .070), (.05, .080), (.05, .060), (.0, .056), (0, 0)], 9, lambda i, j: 'wick' if i > 4 else 'leaf2')
    for i, (x0, x1, n, w) in enumerate(((-.05, .100, 7, .040), (-.15, .010, 7, .040), (-.25, -.080, 6, .036), (-.305, -.165, 5, .030))):       # 입구 쪽 잎을 아래에, 꼭지 쪽 잎이 그 위로 겹침
        for j in range(n):
            a = 360 * (j + .5 * (i % 2)) / n + 90; c, d = (('leaf', 'leaf2'), ('lime', 'leaf'))[(i + j) % 2] if j < n - 1 or n % 2 == 0 else ('leaf', 'leaf2'); scaleleaf(m, x0, x1, r(x0) + .003 * i, r(min(x1, .06)) + .002 * i, a, w, c, d, .013, .016 if i else .020); p, q = around(x0, r(x0) + .003 * i, a, .002)[0], around((x0 + x1) / 2, (r(x0) + r(min(x1, .06))) / 2 + .003 * i, a, .014)[0]; limb(m, [(*p, .004), (*q, .0035), (*around(x1, r(min(x1, .06)) + .002 * i, a, .014)[0], .001)], 'mint', 4)
    rod(m, [(-.285, 0, 0), (-.320, .004, 0), (-.352, -.018, 0), (-.352, -.056, 0), (-.322, -.064, 0), (-.314, -.044, 0)], (.022, .017, .014, .012, .009, .004), 'leaf2', 2, 6); arrows(m, .0, [(y, z, L + .02) for y, z, L in FIVE], 'haft', ('rose', 'white')); strap(m, -.20, .0, .066, .010, 'leather2', .10); return done(m, 'Quiver_Leaf')
def quiver_hip():
    m = Prop(146); P = [(.04, .118), (-.10, .104), (-.215, .092), (-.268, .066), (-.290, .022), (-.290, -.022), (-.268, -.066), (-.215, -.092), (-.10, -.104), (.04, -.118)]; hull(m, [[(-.12 + (x + .12) * a, y * b, z) for x, y in P] for a, b, z in ((.86, .80, -.036), (1, 1, -.012), (1, 1, .010), (.94, .88, .034), (.80, .66, .046))], 'amethyst', 'plum', None)
    I = [(-.12 + (x + .12) * .80, y * .66) for x, y in P]; g = .066; f = lambda x, y: 0
    for i in range(-4, 5):       # 마름모 누빔: 칸마다 가운데가 볼록
        for j in range(-3, 4):
            if (i + j) % 2: continue
            c = (-.125 + g * i, g * .62 * j); q = [(c[0] - g, c[1]), (c[0], c[1] - g * .62), (c[0] + g, c[1]), (c[0], c[1] + g * .62)]
            for a, b, k, nn in ((1, 0, None, None),):
                e = ccw2(q)
                for u in range(len(I)):
                    A, B = ccw2(I)[u], ccw2(I)[(u + 1) % len(I)]; d = (B - A).normalized(); e = clip(e, d.y, -d.x, d.y * A.x - d.x * A.y) if len(e) > 2 else e
                if len(e) > 2 and area2(e) > 2e-4: chunk(m, e, .040, .054, 'amethyst2' if (i // 2 + j) % 2 else 'amethyst', .007)
    n = len(m.f); S = [(.128, -.040), (.128, .040), (.118, .050), (-.118, .050), (-.128, .040), (-.128, -.040), (-.118, -.050), (.118, -.050)]; hull(m, [[(x, y * k, z * k) for y, z in S] for x, k in ((.010, .94), (.010, 1.06), (.018, 1.12), (.062, 1.12), (.070, 1.06), (.070, .94), (.05, .84))], 'plum', None, 'wick'); [stud(m, .040, y, .054, .017, .016, 'gold', 8) for y in (-.096, -.032, .032, .096)]
    arrows(m, .04, [(-.098, 0, .27), (-.060, .012, .305), (-.020, -.004, .335), (.020, .014, .325), (.060, 0, .305), (.098, .010, .275)], 'haft', ('amethyst2', 'white'), .027, 1.45); rod(m, [(-.055, .095, 0), (-.060, .140, 0), (-.030, .168, 0), (.010, .160, 0), (.022, .120, 0)], (.011, .011, .011), 'gold', 2, 7); return done(m, 'Quiver_Hip')
def quiver_keg():
    m = Prop(147); X = (-.27, -.19, -.10, -.01, .06); R = (.090, .112, .120, .112, .094); k = 12; tube(m, [(-.262, 0), (-.262, .074), (-.278, .078), (-.278, .090)] + list(zip(X, R)) + [(.075, .092), (.075, .074), (.02, .072), (.02, 0)], k, lambda i, j: 'wick' if i > 9 else 'leather2' if i < 1 else ('leather', 'orange', 'bow')[j % 3])
    for x, r, d in ((-.262, .095, .008), (-.165, .117, .002), (-.052, .118, -.003), (.036, .103, -.007)): tube(m, [(x, r - .016), (x, r + .003), (x + .006, r + .009), (x + .030, r + .009 + d), (x + .036, r + .003 + d), (x + .036, r - .016 + d)], k, lambda i, j: 'black2' if i != 2 else 'steel2' if j == 3 else 'black2')
    limb(m, [(-.10, .095, 0, .024), (-.10, .134, 0, .022), (-.10, .136, 0, .029), (-.10, .152, 0, .027)], 'gold', 8); limb(m, [(-.262, -.040, .020, .019), (-.312, -.040, .020, .017)], 'gold', 7); limb(m, [(-.306, -.020, .020, .017), (-.306, -.066, .020, .017), (-.306, -.070, .020, .012), (-.306, -.100, .020, .013)], 'gold', 7)
    arrows(m, .03, [(0, .054, .32), (.048, .024, .29), (-.048, .028, .305), (.050, -.028, .31), (-.050, -.024, .28), (0, -.054, .295), (0, .0, .345)], 'haft', ('crimson', 'white'), .028, 1.5); return done(m, 'Quiver_Keg')
def quiver_scale():
    m = Prop(148); r = lambda x: prof_(((-.27, .026), (-.21, .058), (-.12, .074), (.04, .080)), x); tube(m, [(-.27, 0), (-.27, .026), (-.21, .058), (-.12, .074), (.05, .080), (.05, .06), (0, .056), (0, 0)], 9, lambda i, j: 'wick' if i > 4 else 'red'); K = (('crimson', 'grip_red'), ('ember', 'crimson'), ('crimson', 'red'))
    for i in range(7):      # 꼬리 쪽부터 겹쳐 나오는 비늘
        x = -.205 + .038 * i; n = 9 if i > 1 else 7; [scaleleaf(m, x + .030, x - .036, r(x + .03), r(max(x - .036, -.27)), 360 * (j + .5 * (i % 2)) / n - 20, PI * r(x) / n * 1.06, *K[(i + j) % 3], .012, .017) for j in range(n)]
    tubering(m, .024, .088, .036, 'gold', 10); both(lambda s: batwing(m, (-.075, s * .066), (-.020, s * .172), [(-.120, s * .238), (-.170, s * .186), (-.180, s * .128)], 'ember', 'flame', 'crimson', .012, .0095)); both(lambda s: limb(m, [(-.022, s * .168, .024, .010), (-.004, s * .194, .022, 0)], 'bone', 5)); limb(m, [(-.262, 0, 0, .026), (-.300, .006, 0, .017)], 'crimson', 7); hull(m, [[(x, .006 + y * k, z * k) for y, z in ((1, 0), (0, .55), (-1, 0), (0, -.55))] for x, k in ((-.290, .012), (-.300, .046), (-.350, .0005))], lambda i, j: ('ember', 'crimson', 'grip_red', 'crimson')[j], 'red'); arrows(m, .0, FIVE, 'black2', ('flame', 'black2')); return done(m, 'Quiver_Dragon')
def quiver_basket():
    m = Prop(149); n = 14; X = [-.27 + .040 * i for i in range(8)]; R = (.070, .082, .090, .094, .094, .090, .086, .084); tube(m, [(-.27, 0), (-.27, .066)] + [(x, r - .010) for x, r in zip(X, R)], n, 'leather2')
    for i in range(7):       # 한 칸씩 번갈아 위로 올라오는 짚 띠
        x0, x1, r0, r1 = X[i] + .003, X[i + 1] - .003, R[i], R[i + 1]
        for j in range(n):
            up = (i + j) % 2; a0, a1 = [360 * (j + t) / n for t in ((-.10, 1.10) if up else (.06, .94))]; h = .009 if up else -.001; A = [around(x0, r0, a0, h - .007)[0], around(x1, r1, a0, h - .007)[0], around(x1, r1, (a0 + a1) / 2, h)[0], around(x0, r0, (a0 + a1) / 2, h)[0], around(x0, r0, a1, h - .007)[0], around(x1, r1, a1, h - .007)[0]]; o = around(0, 1, (a0 + a1) / 2)[1]; c = 'rope1' if up else 'rope2'; m.face([A[0], A[1], A[2], A[3]], c, lit(around(0, 1, a0)[1], 0, .2), o); m.face([A[3], A[2], A[5], A[4]], c, lit(around(0, 1, a1)[1], 0, .2), o)
            if up: [m.face([around(x, rr, a, g)[0] for a, g in ((a0, h - .007), ((a0 + a1) / 2, h), (a1, h - .007), (a1, -.012), (a0, -.012))], 'rope2', -1, V((e, 0, 0))) for x, rr, e in ((x0, r0, -1), (x1, r1, 1))]
    tubering(m, -.284, .070, .030, 'leather', 12); tube(m, [(.006, .076), (.004, .094), (.014, .102), (.034, .102), (.044, .094), (.040, .074), (-.01, .070), (-.01, 0)], 12, lambda i, j: 'leather' if i < 5 else 'wick'); rod(m, [(.020, .092, 0), (.010, .150, 0), (-.050, .186, 0), (-.120, .180, 0), (-.165, .140, 0), (-.172, .080, 0)], (.013, .013, .013), 'leather', 2, 7); [ball(m, p, .019, 'leather2', 7) for p in ((.020, .094, .004), (-.172, .084, .004))]
    leafy(m, [(-.100, -.020), (-.130, -.030), (-.160, -.070)], .024, 'leaf', 'leaf2', 'lime', .096, .010, 6); leafy(m, [(-.090, -.020), (-.080, -.050), (-.100, -.090)], .020, 'leaf2', 'leaf', 'lime', .092, .010, 6); flower(m, -.120, .020, .104, .048, 'rose', 'crimson', 'flame', 5, .3); flower(m, -.055, -.022, .106, .048, 'white', 'fur', 'flame', 5, .8); arrows(m, -.01, FIVE, 'haft', ('lime', 'white')); return done(m, 'Quiver_Basket')
def quiver_royal():
    m = Prop(150); tube(m, [(-.350, 0), (-.292, .040), (-.280, .040), (-.268, .028), (-.262, .028), (-.255, .038), (-.245, .038)], 8, 'gold'); tube(m, [(-.250, .034), (-.02, .070), (.030, .078), (.02, .050), (.02, 0)], 8, lambda i, j: 'wick' if i > 1 else 'white')
    for g, L, c, d, ph in ((8, .135, 'white', 'silver', 0), (8, .115, 'gold', 'bronze', .5)):       # 나팔처럼 벌어진 꽃잎 입
        for j in range(g):
            a = 360 * (j + ph) / g + 22.5; P = [around(x, r, a, .006)[0] for x, r in ((-.005, .066), (.045, .084), (.045 + L * .45, .106), (.045 + L * .72, .142))]; s = around(0, 1, a)[1].cross(V((1, 0, 0))); W = (.024, .036, .034, 0); o = around(0, 1, a)[1]
            for i in range(3):
                for k, e in ((1, c), (-1, d)): q = [P[i], P[i + 1], P[i + 1] + s * W[i + 1] * k - o * .010, P[i] + s * W[i] * k - o * .010]; q = [v for z, v in enumerate(q) if (v - q[z - 1]).length > .011]; N = o + s * k * .5; m.face(q, e, lit(N, 0, .2), N); m.face([v - o * .010 for v in q], d, -1, -N)
    for x, r, c in ((-.200, .044, 'crimson'), (-.125, .056, 'sky'), (-.050, .068, 'crimson')): tubering(m, x - .011, r, .022, 'gold', 8); q = [(0, .034), (-.019, 0), (0, -.034), (.019, 0)]; hull(m, [[(x + a * k, b * k, r + z) for a, b in q] for k, z in ((1.3, -.004), (1.3, .008), (1.05, .013))], 'flame', None, 'flame'); hull(m, [[(x + a * k, b * k, r + z) for a, b in q] for k, z in ((.95, .012), (.30, .032))], lambda i, j, c=c: ((c, 'white', c, 'navy' if c == 'sky' else 'grip_red')[j]), None, 'white')
    rod(m, [(-.165, .050, 0), (-.160, .110, 0), (-.110, .142, 0), (-.055, .124, 0), (-.045, .070, 0)], (.010, .011, .010), 'gold', 2, 7); arrows(m, .02, [(y, z, L + .025) for y, z, L in FIVE], 'gold', ('jade', 'sky')); return done(m, 'Quiver_Royal')
