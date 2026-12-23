# -*- coding: utf-8 -*-
# 블렌더 파일(모음·가게 안·바탕색 시험 장면)과 미리보기. 실행: blender -b --factory-startup -P build_props.py -- <save|-> [<사진폴더> <폭> <높이> <샘플> <장면:카메라,...>]
# 장면 이름 끝의 _Toon은 아이템에 카툰 느낌(윤곽선 + 두 단계 명암)을 넣은 것. 가구는 두 장면이 같음
import sys, os; sys.dont_write_bytecode = True
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
from prop_parts import *
import shop_parts as Shop, stage as St
a = sys.argv[sys.argv.index('--') + 1:]; St.wipe(); first = bpy.context.scene; materials(); F = {m.name: m for m in (f() for f in FURNITURE)}; I = {m.name: m for m in (f() for f in ITEMS)}; tot = 0
for m in list(F.values()) + list(I.values()): t = sum(len(p.vertices) - 2 for p in m.polygons); tot += t; print('PART', m.name, t, 'tris')
print('TOTAL', tot); LINE = .0045; TOON = {}; SHOP = Shop.parts()
for n, m in I.items(): c = m.copy(); c.name = n + '_Toon'; c.materials[0] = bpy.data.materials['Props_Toon']; TOON[n] = (c, outline(m, LINE))
def scene(name): s = bpy.data.scenes.new(name); bpy.context.window.scene = s; St.setup(s); c = bpy.data.collections.new(name); s.collection.children.link(c); return s, c
def put(c, me, p, rz=0, rx=0):
    o = bpy.data.objects.new(me.name, me); o.location = p; o.rotation_euler = (math.radians(rx), 0, math.radians(rz)); return St.link_obj(o, c)
def item(c, n, p, rz=0, toon=False, rx=0):
    if not toon: return put(c, I[n], p, rz, rx)
    put(c, TOON[n][0], p, rz, rx); o = put(c, TOON[n][1], p, rz, rx); o.visible_shadow = False
def dates(c, p, rz):
    """달력 글자는 게임이 쓰므로 여기서는 보기용"""
    R = lambda x, z: (p[0] + (-x if rz else x), p[1] + (.032 if rz else -.032), p[2] + z); rot = (90, 0, rz); St.label('1년 10월', R(0, .335), .055, '#F6EEDC', rot, c); [St.label('일월화수목금토'[i], R(-.345 + .115 * i, .235), .042, '#5A4636', rot, c) for i in range(7)]; [St.label(str(d), R(-.345 + .115 * ((d - 1) % 7), .145 - .09 * ((d - 1) // 7)), .04, '#B23A2E' if d % 7 == 1 else '#5A4636', rot, c) for d in range(1, 32)]
for toon in (False, True):
    k = '_Toon' if toon else ''
    # 1) 모음
    s, c = scene('Catalog' + k); s.world = St.world((.93, .93, .94), .7, 'World_Studio'); St.sun((.42, .6, -.8), 2.4, coll=c, name='Sun_C' + k); St.cyclorama('#B9B4AB', 60, -20, 8, 20, 3, c)
    if not toon:
        put(c, F['Prop_Counter'], (-1.75, 0, 0)); put(c, F['Prop_DisplayStand'], (1.45, 0, 0)); [put(c, F['Prop_DisplayPad'], (1.45 + x, 0, 1.0)) for x in (-.8, 0, .8)]; put(c, F['Prop_Lamp'], (.0, -.2, 2.35)); put(c, F['Prop_LampChain'], (.0, -.2, 2.35)); put(c, F['Prop_Calendar'], (-1.75, 0, 1.85)); dates(c, (-1.75, 0, 1.85), 0); St.cam((-.27, -7.0, 2.1), (-.27, 0, 1.2), 32, 'Cam_Furniture', c)
    for (n, _), (x, r) in zip(I.items(), ((-.80, 22), (-.08, 22), (.45, 0), (.95, 0))): item(c, n, (x, -8, 0), r, toon)
    St.cam((.06, -9.95, 1.45), (.06, -8, .03), 34, 'Cam_Items' + k, c)
    # 2) 가게 안 (게임과 같은 자리)
    s, c = scene('InShop' + k); s.world = St.sky(1.0, 'World_Day'); St.sun((.45, .62, -.75), 2.5, coll=c, name='Sun_S' + k); [put(c, m, (0, 0, 0)) for m in SHOP]
    put(c, F['Prop_Counter'], (-1.0, .7, 0), 180); put(c, F['Prop_DisplayStand'], (2.25, .65, 0), 180); [put(c, F['Prop_DisplayPad'], (x, .65, 1.0)) for x in (1.45, 2.25, 3.05)]; put(c, F['Prop_Calendar'], (-3.4, .32, 1.54), 180); dates(c, (-3.4, .32, 1.54), 180)
    L = [put(c, F['Prop_Lamp'], (0, 4.75, 2.95))] + [put(c, F['Prop_LampChain'], (0, 4.75, 2.95 + .26 * i)) for i in range(12)]
    for n, p, r in (('Item_Sword', (3.05, .65, 1.04), 205), ('Item_Candles', (2.25, .65, 1.04), 180), ('Item_Rope', (1.45, .65, 1.04), 170), ('Item_Dagger', (-.55, .80, 1.004), 200), ('Item_Sword', (-1.35, .80, 1.004), 195)): item(c, n, p, r, toon)
    l = bpy.data.lights.new('Room_Light' + k, 'POINT'); l.energy = 420; l.color = (1, .92, .8); l.shadow_soft_size = .15; lo = St.link_obj(bpy.data.objects.new(l.name, l), c); lo.location = (0, 4.75, 2.3); q = bpy.data.collections.new('Lamp_NoLight' + k); lo.light_linking.receiver_collection = q   # 등 자신은 자기 불빛에 하얗게 날아가지 않게
    for o in L: o.visible_shadow = False; q.objects.link(o)
    for x in q.collection_objects: x.light_linking.link_state = 'EXCLUDE'
    St.cam((1.5, 2.7, 1.72), (2.25, .6, 1.04), 48, 'Cam_Display' + k, c); St.cam((-1.0, 2.35, 1.72), (-1.0, .5, 1.12), 52, 'Cam_Counter' + k, c); St.cam((-.6, 7.6, 1.6), (.0, .5, 1.6), 62, 'Cam_Room' + k, c); St.cam((1.5, -2.2, 1.6), (2.35, .7, 1.15), 50, 'Cam_Outside' + k, c)
    # 3) 바탕색 시험: 벽 회반죽, 돌벽, 나무 상판, 바닥 벽돌, 진열 받침
    s, c = scene('Contrast' + k); s.world = St.world((.93, .93, .94), .7, 'World_Studio'); St.sun((.3, .5, -.8), 2.4, coll=c, name='Sun_T' + k)
    for j, (lab, h) in enumerate((('회벽', '#DCCAA8'), ('돌벽', '#AB9474'), ('나무 상판', '#94653E'), ('마당 벽돌', '#9A6048'), ('진열 받침', '#23505C'))):
        y = -.62 * j; me = bpy.data.meshes.new('Tile'); me.from_pydata([(-1.5, y - .31, 0), (1.45, y - .31, 0), (1.45, y + .31, 0), (-1.5, y + .31, 0)], [], [(0, 1, 2, 3)]); me.materials.append(St.flat_mat('Tile_%d' % j, h, .9)); put(c, me, (0, 0, 0))
        for n, x, r in (('Item_Sword', -.72, 12), ('Item_Dagger', -.02, 12), ('Item_Candles', .47, 0), ('Item_Rope', .98, 0)): item(c, n, (x, y - .05, 0), r, toon)
        St.label(lab, (-1.29, y, .012), .085, '#FFFFFF' if j else '#4A443E', (0, 0, 0), c)
    o = St.cam((-.02, -5.1, 5.9), (-.02, -1.31, 0), 24.5, 'Cam_Tiles' + k, c)
bpy.data.scenes.remove(first)
for s in bpy.data.scenes: s.camera = next(o for o in s.objects if o.type == 'CAMERA')
bpy.context.window.scene = bpy.data.scenes['InShop_Toon']
if a[0] == 'save':
    out = SRC + '/Blender/Props_Set1.blend'; os.makedirs(os.path.dirname(out), exist_ok=True); bpy.ops.outliner.orphans_purge(do_recursive=True); bpy.context.preferences.filepaths.save_version = 0; bpy.ops.wm.save_as_mainfile(filepath=out)
    for i in bpy.data.images:
        if i.source == 'FILE': i.filepath = bpy.path.relpath(i.filepath)
    bpy.ops.wm.save_mainfile(compress=True); print('SAVED', out, os.path.getsize(out) // 1024, 'KB')
if len(a) > 5:
    St.use_gpu()
    for q in a[5].split(','): n, k = q.split(':'); s = bpy.data.scenes[n]; bpy.context.window.scene = s; s.cycles.samples = int(a[4]); St.shot('%s/%s.png' % (a[1], k[4:]), bpy.data.objects[k], s, w=int(a[2]), h=int(a[3])); print('DONE', k)
