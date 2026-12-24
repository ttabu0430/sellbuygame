# -*- coding: utf-8 -*-
# 무기 모양 모음: 검·단검·방패·활·화살통 각 10가지 (로우폴리). 색만 바꾼 것은 만들지 않음: 윤곽만 봐도 서로 달라야 함
# 배경은 서양 중세 판타지: 동양에서 온 무기 모양(쿠나이·일본도·사이·쿠크리·크리스·잠비야·초승달칼 등)은 만들지 않음
# 눕혀 놓는 물건: 긴 쪽이 X, 앞이 -Y, 바닥이 z=0. 만든 뒤 자동으로 가운데와 바닥에 맞춤. 길이는 0.76 m 이하(진열 칸 간격 0.8 m)
from prop_parts import *

from swords import *
from daggers import *
from shields import *
from bows import *
from quivers import *

SETS = [('Sword', '검', [(sword_gladius, '넓은 짧은 검'), (sword_rapier, '찌르는 가는 검'), (sword_executioner, '끝이 뭉툭한 처형검'), (sword_broken, '부러진 옛 검'), (sword_claymore, '큰 양손검'), (sword_flame, '불꽃 검'), (sword_cleaver, '넓은 외날검'), (sword_crystal, '갈라진 얼음 검'), (sword_demon, '가시 마검'), (sword_wing, '날개 성검')]),
        ('Dagger', '단검', [(dagger_rondel, '원판 기사 단검'), (dagger_stiletto, '송곳 단검'), (dagger_bat, '박쥐 날개 단검'), (dagger_sickle, '드루이드 낫칼'), (dagger_wide, '넓은 세모 단검'), (dagger_breaker, '빗살 막이 단검'), (dagger_hunter, '톱날 사냥칼'), (dagger_key, '열쇠 단검'), (dagger_shard, '자수정 단검'), (dagger_fang, '송곳니 단검')]),
        ('Shield', '방패', [(shield_round, '둥근 널빤지 방패'), (shield_buckler, '작은 손방패'), (shield_kite, '긴 물방울 방패'), (shield_tower, '네모 큰 방패'), (shield_hex, '육각 망치 방패'), (shield_spike, '가시 방패'), (shield_moon, '초승달 방패'), (shield_wing, '날개 방패'), (shield_crystal, '얼음 수정 방패'), (shield_scale, '용 비늘 방패')]),
        ('Bow', '활', [(bow_long, '긴 나무 활'), (bow_recurve, '소용돌이 활'), (bow_horn, '큰 뿔 활'), (bow_leaf, '큰 잎사귀 활'), (bow_wing, '날개 활'), (bow_bone, '등뼈 활'), (bow_bolt, '번개 활'), (bow_gear, '톱니바퀴 활'), (bow_snake, '뱀 활'), (bow_moon, '초승달 활')]),
        ('Quiver', '화살통', [(quiver_leather, '주머니 가죽통'), (quiver_twin, '쌍둥이 통'), (quiver_fur, '여우 꼬리 통'), (quiver_birch, '자작나무 통'), (quiver_leaf, '나뭇잎 통'), (quiver_hip, '납작한 허리통'), (quiver_keg, '술통 모양 통'), (quiver_scale, '용 날개 통'), (quiver_basket, '꽃바구니 통'), (quiver_royal, '왕실 나팔통')])]
