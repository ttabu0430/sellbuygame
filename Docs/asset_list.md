# 필요한 에셋 목록

2026-12-23에 게임 장면과 코드를 조사해서 만든 목록. 지금 상자·단색 도형으로 보이는 것을 게임에서 만나는 순서대로 묶음.
끝낸 것은 `[x]`로 바꿈. 크기는 지금 게임에 놓인 상자의 크기 (너비 × 높이 × 깊이, m).

규칙: 모두 로우폴리(크고 단순한 모양, 면마다 단색). 인물(드워프·조수·손님·길드 사람들)은 만들지 않음.
게임 전체가 카툰 칠(두 단계 명암 + 밝고 선명한 색)이고, 검은 윤곽선은 아이템에만 넣어 배경에 묻히지 않게 함.
가구·건물의 새 재질은 셰이더 `Custom/WorldToon`을 씀 (가구는 이미 바뀐 `Furniture` 재질을 그대로 쓰면 됨).
새 아이템을 넣는 법: `ArtSource/Props/Scripts/prop_parts.py`에 모양 추가 → `export_unity.py`(`Assets/Objects`의 종류별 폴더에 저장) → `Resources/Items`에 프리팹(재질 `Item_Toon`, `Item_Outline`) → `ItemVisual.cs`의 `Models` 목록에 한 줄 → 유니티 메뉴 **Game2 > 아이템 그림 다시 찍기** (거래 창·인벤토리 그림이 `Resources/Icons`에 저장됨. 칸 크기가 1×1이 아니면 `ItemIconMaker.cs`의 `Cells`에도 한 줄).
무기 모양을 늘리는 법: `weapon_variants.py`(검은 `swords.py`)에 모양 추가 → `export_unity.py` → `Resources/Items`에 프리팹 → `ItemVisual.cs`의 `Looks` 목록 **맨 끝**에 이름 추가 → 아이템 그림 다시 찍기 (저장 기록이 순서 번호로 모양을 기억하므로 중간에 끼워 넣거나 순서를 바꾸지 않음).
모양은 색만 바꾸지 말고 윤곽부터 다르게, 서양 중세 판타지에 어울리는 것만 만듦.
레퍼런스는 색 없는 석고상 + 흰 바탕으로 뽑아 음영을 본 뒤 만듦 (`ArtSource/Props/References`). 날은 `shape_tools.py`의 `loft`·`edged`로 밝은 면·그늘 면·날 선 모서리를 나눠 칠함. 통(`tube`)은 x가 작은 쪽부터 적어야 면이 안 뒤집힘.

## 끝난 것
- [x] 골목: 벽·문·창문·바닥·지도 그림, 간판, 차양, 상자, 담 (`Assets/Art/Town`)
- [x] 내 가게 건물 (`Assets/Art/Shop`), 실내 벽: 흙손 자국 회벽(`Shop_Plain_Wall` 재질) + 나무 띠·기둥(`Shop_InsideTrim`)
- [x] 1번 묶음 9개, 2번 묶음 3개와 나무통, 3번 묶음 3개, 4번 묶음 3개, 5번 묶음 19개, 6번 묶음 4개, 7번 묶음 2개, 8번 묶음 18개 (`Assets/Objects`, 아이템 프리팹은 `Assets/Resources/Items`)
- [x] 무기 모양 50가지 (아래 '무기 모양')
- [x] 석고 레퍼런스로 다시 만들기 — 검 11개 (2026-12-24, `swords.py`와 `prop_parts.py`의 `sword`)
- [x] 석고 레퍼런스로 다시 만들기 — 나머지: 단검·방패·활·화살통, 생필품, 보물, 가구·도구, 가게 건물, 골목 (2026-12-24, 석고 레퍼런스 24장 P01~P24, 전후 비교는 `ArtSource/Props/Previews/Plaster_*.jpg`)

## 만들 모델: 41개 (가구·소품 11, 아이템 30) — 모두 끝남 (7번·8번 묶음 20개는 그 뒤에 더함)

### 1. 드워프와 만나는 장면 ~ 첫 장사 (9개)
- [x] 거래 카운터: 3.0 × 1.0 × 1.0
- [x] 진열대: 2.5 × 1.0 × 0.7
- [x] 진열 받침: 0.6 × 0.04 × 0.6 (한 개를 만들어 3자리에 씀)
- [x] 천장 등: 불빛만 있고 등이 없음 (가게·침실에 같이 씀)
- [x] 달력: 0.86 × 0.85 (날짜 글자는 게임이 씀, 판과 틀만)
- [x] 검 (시작 물건)
- [x] 단검 (시작 물건)
- [x] 양초 묶음 (시작 물건)
- [x] 밧줄 (시작 물건)

### 2. 첫날 저녁 활 강화 (3개)
모델은 다 만들어 `Assets/Objects`에 저장함 (모루 `Workshop/Anvil`, 망치 `Workshop/Hammer`, 활 `Weapons/Bow`, 구석 장식 나무통 `Workshop/Barrel`). 2026-12-23 게임에 넣음.
- [x] 모루: 1.8 × 0.92 × 0.68 (받침 없이 바닥에 놓음)
- [x] 망치: 손잡이 끝을 축으로 돌아감
- [x] 활 (시작 물건)

### 3. 잠자기·외출 (3개)
2026-12-23 게임에 넣음 (`Furniture/Bed`, `BackDoor`, `Doorway`). 씬의 `Shop_Furniture` 아래에 있고, E로 누르는 자리는 원래 있던 보이지 않는 상자(`Bed`, `BackDoor`)를 그대로 씀.
- [x] 침대: 2.0 × 0.9 × 1.0 (매트리스·베개·담요 포함)
- [x] 뒷문: 1.1 × 2.1 (문짝·손잡이·문틀)
- [x] 침실 통로 문틀: 1.1 × 2.2

### 4. 제작 (3개)
2026-12-23 게임에 넣음 (`Workshop/Workbench`, `Weapons/Quiver`, `Weapons/Shield`). 작업대도 E로 누르는 자리는 원래 있던 보이지 않는 상자(`Workbench`)를 그대로 씀.
- [x] 작업대: 1.6 × 0.9 × 0.9 (뒤쪽 공구판까지 높이 1.36)
- [x] 화살통
- [x] 방패
- 제외: ~~마법북~~ (2026-12-23 이 게임에서 뺌, 모델·그림 만들지 않음)

### 무기 모양 (5종 × 10가지, 41개와 따로 셈)
2026-12-23 게임에 넣음. 무기가 새로 생길 때 기본 모양과 10가지 가운데 하나로 정해지고 (`Item.look`), 사고팔거나 강화·저장해도 그대로 남음. 겉모습만 다르고 값·능력치는 같음 (능력치는 나중에 정함). 시작 물건은 기본 모양.
- [x] 검 `Weapons/Swords`: Gladius, Rapier, Executioner, Broken, Claymore, Flame, Falchion, Crystal, Demon, Wing
- [x] 단검 `Weapons/Daggers`: Rondel, Stiletto, Bat, Sickle, Wide, Breaker, Hunter, Key, Shard, Fang
- [x] 방패 `Weapons/Shields`: Round, Buckler, Kite, Tower, Hex, Spike, Moon, Wing, Crystal, Scale
- [x] 활 `Weapons/Bows`: Long, Scroll, Horn, Leaf, Wing, Bone, Bolt, Gear, Snake, Moon
- [x] 화살통 `Weapons/Quivers`: Leather, Twin, Fur, Birch, Leaf, Hip, Keg, Dragon, Basket, Royal

### 5. 생필품 (19개): 2026-12-23 게임에 넣음 (`ArtSource/Props/Scripts/goods.py`, `Blender/Props_Set5.blend`)
- 음식: [x] 호밀빵 [x] 치즈 덩이 [x] 와인 [x] 훈제 고기 [x] 말린 생선 (나머지 음식은 8번 묶음)
- 재료: [x] 소금 주머니 (나머지 재료는 8번 묶음)
- 생활용품: [x] 등불 [x] 무쇠 냄비 [x] 기름 [x] 장작 묶음
- 옷·천: [x] 양털 담요 [x] 리넨 천 [x] 가죽 장화 [x] 여행용 망토 [x] 털가죽
- 도구: [x] 도끼 [x] 낫 [x] 바늘과 실 [x] 부싯돌

### 6. 보물 (4개): 2026-12-23 게임에 넣음 (`ArtSource/Props/Scripts/treasures.py`, `Blender/Props_Set6.blend`)
- [x] 금 목걸이
- [x] 여신 석상
- [x] 기사단 문장
- [x] 은 훈장

### 7. 동전 (2개): 2026-12-24 만들어 거래 성사 순간에 연결함 (`Assets/Scripts/Shop/CoinPay.cs`, `ArtSource/Props/Scripts/coins.py`, `Blender/Props_Set7.blend`)
모양은 석고 레퍼런스 P36(무늬 없는 두꺼운 원판) 하나로 같고 색만 다름. 지름 0.11, 두께 0.026. 프리팹은 `Assets/Resources/Coins`, 모델은 `Assets/Objects/Coins`. 원점이 바닥이라 0.0265씩 올려 쌓으면 됨. 작은 물건이라 윤곽선이 다른 아이템보다 얇음.
- [x] 금화 `GoldCoin`
- [x] 은화 `SilverCoin`

### 8. 음식·음료·재료와 빈 병 상자 (18개): 2026-12-24 게임에 넣음 (`ArtSource/Props/Scripts/pantry.py`, `Blender/Props_Set8.blend`, 석고 레퍼런스 P46~P51)
같은 날 다시 만듦(P49·P50): 병은 모두 문양 없는 민무늬(사과주·와인·럼주·보드카·고급 와인), 우유는 유리병, 소금·설탕·후추·버터는 종이 위에 올린 모양, 호밀빵은 자르지 않은 통 빵. 와인과 호밀빵은 `goods.py`에 있음.
그다음 다시 만듦(P51): 설탕과 후추는 알갱이 없는 고운 가루 더미, 우유는 코르크 마개를 꽂은 유리병. 소금은 굵은 알갱이 그대로.
모델은 `Assets/Objects/Goods`, 상자는 `Assets/Objects/Furniture`. 사고파는 물건의 프리팹은 `Assets/Resources/Items`, 빈 병 기능에 쓰는 것은 `Assets/Resources/Bottles`.
- 음료: [x] 사과주 `Cider` [x] 빈 사과주 병 `CiderEmpty` [x] 럼주 `Rum` [x] 보드카 `Vodka` [x] 고급 와인 `FineWine` [x] 우유 `Milk`
- 음식: [x] 치즈 조각 `CheeseSlice` [x] 말린 고기 `DriedMeat` [x] 사과 `Apple` [x] 달걀 `Eggs`
- 재료: [x] 소금 `SaltPaper` [x] 밀가루 `Flour` [x] 후추 `Pepper` [x] 후추통 `PepperShaker` [x] 설탕 `Sugar` [x] 꿀 `Honey` [x] 버터 `Butter`
- 가구: [x] 빈 병 상자 `BottleCrate` (5 × 4칸, 달력 아래 구석)
- `CiderOpen`은 사과주에서 마개만 뺀 것. 병나발 손님이 들고 마시는 병이라 개수에 안 셈
- [x] 유리 재질: 속이 비치는 카툰 유리 `Item_Glass`(`ItemGlass` 셰이더)와 유리병용 윤곽선 `Item_GlassOutline`. 사과주·보드카·우유 병에 씀. 모델에서 색 이름 끝에 `*`를 붙인 면이 유리가 됨

## 모델을 새로 만들지 않는 작업
- [x] 마당 주변: 가게 앞을 넓은 광장으로 트고, 동쪽 길과 북쪽 골목을 냄. 집은 조금씩 어긋나게 놓음 (씬의 `Yard_Surround`, 바닥은 `Plaza_Floor`)
- [x] 하늘: 시간에 따라 변하는 하늘, 흘러가는 구름, 별과 달 (`SkyTime`, `Assets/Materials/Outside/Sky.mat`)
- [x] 손님 자리 표시: 가게 앞 초록 원판을 숨김 (씬의 `Outside/CustomerSpot`, 그림만 꺼서 다시 켤 수 있음)
- [x] 아이템 그림 30개: 무기 5종(모양 55가지)·생필품 21개·보물 4개, 모두 80장 (2026-12-23)

## 나중에 (장소 6곳, 아직 만들지 않기로 함)
모두 10 × 3 × 10 상자 방이고, 방마다 벽·바닥과 돌아가는 문이 있음. 그 밖의 가구:
- 일반 상점: 카운터, 선반 2개, 선반 위 물건
- 길드: 접수대, 게시판
- 암시장: 좌판
- 도박장: 주사위 탁자, 투기장 문
- 투기장: 접수 부스
- 경매장: 경매 탁자
