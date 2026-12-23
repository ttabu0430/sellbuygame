# -*- coding: utf-8 -*-
# 골목 에셋의 이름표와 저장 위치. 다른 스크립트는 모두 여기서 이름을 가져감 (게임에 쓰는 파일 이름과 같음)
import os
HERE = os.path.dirname(os.path.abspath(__file__)).replace('\\', '/')
PROJECT = os.path.normpath(os.path.join(HERE, '../../..')).replace('\\', '/')  # 유니티 프로젝트 폴더
ART = PROJECT + '/Assets/Art/Town'  # 게임이 쓰는 파일
SRC = PROJECT + '/ArtSource/Town'   # 블렌더 원본·미리보기·스크립트

COLORS = ('Cream', 'Sand', 'Taupe', 'Wheat', 'Latte', 'Brown')  # 크림, 모래색, 회갈색, 밀색, 라떼, 연갈색
DOORS = {1: 'Door_01_Plank', 2: 'Door_02_ArchStudded', 3: 'Door_03_ArchGrille', 4: 'Door_04_ZBrace', 5: 'Door_05_Double', 6: 'Door_06_Panel'}  # 띠쇠 판자문, 아치 징문, 쇠창살문, Z자 보강문, 양문, 조각 패널문
WINDOWS = {1: 'Window_01_Lattice', 2: 'Window_02_Shutter', 3: 'Window_03_Round', 4: 'Window_04_Arch'}  # 격자창, 덧창, 둥근창, 아치창
SIGNS = {1: 'Sign_01_Plank', 2: 'Sign_02_Shield', 3: 'Sign_03_Round', 4: 'Sign_04_Arch'}  # 통판자, 방패, 둥근 판, 아치
AWNINGS = {1: 'Awning_01_BlueOrange', 2: 'Awning_02_RedCream', 3: 'Awning_03_GreenCream', 4: 'Awning_04_BrownOchre'}
CRATE, END_WALL, PALETTE_NAME, PROPS_MAT = 'Crate', 'AlleyEndWall', 'Town_Props_Palette', 'Town_Props'
GROUND_NRM = {'a': 'Wall_1F_A_Normal', 'b': 'Wall_1F_B_Normal', 'c': 'Wall_Stone_1F_Normal', 'd': 'Wall_Brick_1F_Normal'}  # 1층 짜임 → 굴곡 그림
UPPER_NRM = {1: 'Wall_2F_A_Normal', 2: 'Wall_2F_B_Normal', 3: 'Wall_2F_C_Normal'}  # 위층 짜임 → 굴곡 그림

_TEX = {'Wall': 'Walls', 'Door': 'Doors', 'Window': 'Windows', 'Floor': 'Floors', 'Town': 'Props'}
_MODEL = {'Sign': 'Signs', 'Awning': 'Awnings'}
def tex_rel(name): return '%s/%s.png' % (_TEX[name.split('_')[0]], name)
def tex(name): return '%s/Textures/%s' % (ART, tex_rel(name))
def model(name): return '%s/Models/%s/%s.fbx' % (ART, _MODEL.get(name.split('_')[0], 'Props'), name)
