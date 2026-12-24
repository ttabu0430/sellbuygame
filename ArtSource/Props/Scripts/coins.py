# -*- coding: utf-8 -*-
# 동전 (로우폴리): 금화·은화. 석고 레퍼런스 ArtSource/Props/References/P36(금화 7번): 두꺼운 원판, 깎은 모서리, 넓은 테두리, 한 단 낮은 민무늬 가운데
# 두 동전은 같은 모양이고 색만 다름 (사용자 결정). 눕힌 모습, 원점은 바닥 가운데, 앞뒤가 같음. 단위 미터
from prop_parts import *
R, H = .055, .026          # 반지름, 두께
COIN_LINE = .0024          # 작은 물건이라 윤곽선을 다른 아이템(.0045)보다 얇게
def coin(name, rim, field, step, side, fs=0):
    m = Prop(400); b, w, d = .0045, .0080, .0032   # 모서리 깎은 폭, 테두리 폭, 가운데가 들어간 깊이
    i = R - b - w; half = [(R, H - b, rim, 0), (R - b, H, rim, 0), (i, H, step, -1), (i - .0016, H - d, field, fs), (0, H - d, field, 0)]
    m.lathe([(0, d, field, fs), (i - .0016, d, step, 0), (i, 0, rim, 0), (R - b, 0, side, 0), (R, b, side, 0)] + half, 20, rot=PI / 20)
    return m.build('Item_' + name)
def gold_coin(): return coin('GoldCoin', 'flame', 'gold', 'bronze', 'gold')
def silver_coin(): return coin('SilverCoin', 'steel', 'silver', 'steel2', 'steel2', -1)
COINS = [(gold_coin, '금화'), (silver_coin, '은화')]
