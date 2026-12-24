using System.Collections.Generic;
using UnityEngine;

// 아이템 겉모습 만들기: 진열대·모루 위에 올렸을 때
// 모델이 있는 아이템은 Resources/Items의 모델을, 아직 없는 아이템은 임시 도형을 씀
public static class ItemVisual
{
    // 새 모델을 만들면 여기에 한 줄 추가 (아이템 이름 → Resources/Items 안의 파일 이름)
    static readonly Dictionary<string, string> Models = new Dictionary<string, string>
    {
        { "검",        "Sword" },
        { "단검",      "Dagger" },
        { "활",        "Bow" },
        { "양초 묶음", "Candles" },
        { "밧줄",      "Rope" },
        { "화살통",    "Quiver" },
        { "방패",      "Shield" },
        // 생필품
        { "호밀빵",      "RyeBread" },
        { "소금 주머니", "Salt" },
        { "치즈 덩이",   "Cheese" },
        { "와인",        "Wine" },
        { "훈제 고기",   "SmokedMeat" },
        { "말린 생선",   "DriedFish" },
        { "등불",        "Lantern" },
        { "무쇠 냄비",   "IronPot" },
        { "기름",        "Oil" },
        { "장작 묶음",   "Firewood" },
        { "양털 담요",   "WoolBlanket" },
        { "리넨 천",     "Linen" },
        { "가죽 장화",   "LeatherBoots" },
        { "여행용 망토", "TravelCloak" },
        { "털가죽",      "FurPelt" },
        { "도끼",        "Axe" },
        { "낫",          "Sickle" },
        { "바늘과 실",   "NeedleThread" },
        { "부싯돌",      "Flint" },
        { "사과주",      "Cider" },
        { "럼주",        "Rum" },
        { "보드카",      "Vodka" },
        { "고급 와인",   "FineWine" },
        { "우유",        "Milk" },
        { "치즈 조각",   "CheeseSlice" },
        { "말린 고기",   "DriedMeat" },
        { "사과",        "Apple" },
        { "달걀",        "Eggs" },
        { "소금",        "SaltPaper" },
        { "밀가루",      "Flour" },
        { "후추",        "Pepper" },
        { "후추통",      "PepperShaker" },
        { "설탕",        "Sugar" },
        { "꿀",          "Honey" },
        { "버터",        "Butter" },
        // 보물
        { "금 목걸이",   "GoldNecklace" },
        { "여신 석상",   "GoddessStatue" },
        { "기사단 문장", "KnightEmblem" },
        { "은 훈장",     "SilverMedal" },
    };

    // 무기 겉모양: 같은 무기라도 하나하나 생김새가 다름. 파일은 Resources/Items/<기본 이름>_<모양>
    // Item.look = 0이면 위의 기본 모양, 1부터 이 목록의 순서. 저장 기록이 번호를 쓰므로 새 모양은 맨 뒤에 추가
    static readonly Dictionary<string, string[]> Looks = new Dictionary<string, string[]>
    {
        { "검",     new[] { "Gladius", "Rapier", "Executioner", "Broken", "Claymore", "Flame", "Falchion", "Crystal", "Demon", "Wing" } },
        { "단검",   new[] { "Rondel", "Stiletto", "Bat", "Sickle", "Wide", "Breaker", "Hunter", "Key", "Shard", "Fang" } },
        { "방패",   new[] { "Round", "Buckler", "Kite", "Tower", "Hex", "Spike", "Moon", "Wing", "Crystal", "Scale" } },
        { "활",     new[] { "Long", "Scroll", "Horn", "Leaf", "Wing", "Bone", "Bolt", "Gear", "Snake", "Moon" } },
        { "화살통", new[] { "Leather", "Twin", "Fur", "Birch", "Leaf", "Hip", "Keg", "Dragon", "Basket", "Royal" } },
    };

    // 새로 생긴 물건의 겉모양 뽑기 (기본 모양 포함, 모두 같은 확률). 모양이 하나뿐인 물건은 0
    public static int RandomLook(string name) => Looks.TryGetValue(name, out var l) ? Random.Range(0, l.Length + 1) : 0;

    // 물건의 모델 파일 이름 (모델이 없으면 null)
    public static string FileOf(Item item)
    {
        if (!Models.TryGetValue(item.recipe.name, out var file)) return null;
        return Looks.TryGetValue(item.recipe.name, out var l) && item.look > 0 && item.look <= l.Length ? $"{file}_{l[item.look - 1]}" : file;
    }

    // 거래 창·인벤토리에 쓰는 그림 (Resources/Icons, 메뉴 Game2 > 아이템 그림 다시 찍기). 모델이 없는 물건은 null
    static readonly Dictionary<string, Texture2D> icons = new Dictionary<string, Texture2D>();
    public static Texture2D IconOf(Item item)
    {
        var file = FileOf(item);
        if (file == null) return null;
        if (!icons.TryGetValue(file, out var icon)) icons[file] = icon = Resources.Load<Texture2D>("Icons/" + file);
        return icon;
    }

    // 그림 바탕색: 진열 받침 천과 같은 청록. 은색 날도 나무도 묻히지 않음
    public static readonly Color IconBack = new Color(0.16f, 0.36f, 0.4f);

    // 칸 안에 그림 그리기 (OnGUI). turned = 물건을 돌려 놓은 칸이라 그림도 90도 돌림
    public static void DrawIcon(Rect r, Texture2D icon, float alpha = 1, bool turned = false)
    {
        var old = GUI.matrix;
        if (turned)
        {
            var c = r.center;
            GUI.matrix = old * Matrix4x4.Translate(c) * Matrix4x4.Rotate(Quaternion.Euler(0, 0, 90)) * Matrix4x4.Translate(-c);
            r = new Rect(c.x - r.height / 2, c.y - r.width / 2, r.height, r.width);
        }
        GUI.color = new Color(1, 1, 1, alpha);
        GUI.DrawTexture(r, icon, ScaleMode.ScaleToFit);
        GUI.color = Color.white;
        GUI.matrix = old;
    }

    // 스테이션 위에 올려놓은 모습
    public static GameObject PlaceOn(Item item, Transform station)
    {
        // 앞면이 방 가운데를 보고(진열대·카운터는 동쪽 벽, 모루는 서쪽 벽), 긴 물건은 살짝 비스듬하게
        return PlaceAt(item, station.position + Vector3.up * (station.lossyScale.y / 2), station.position.x > 0 ? 285 : 75);
    }

    // top = 물건 바닥이 놓일 자리
    public static GameObject PlaceAt(Item item, Vector3 top, float yaw)
    {
        var file = FileOf(item);
        if (file != null)
        {
            var model = item.quality != 0 ? Resources.Load<GameObject>("Items/" + file + GoodsQuality.ModelTag(item)) : null; // 뒤나 밑에 흔적이 있는 모델
            if (model == null) model = Resources.Load<GameObject>("Items/" + file);
            if (model != null)
            {
                var placed = Object.Instantiate(model, top, Quaternion.Euler(0, yaw, 0)); // 원점이 바닥이라 윗면에 그대로 놓음
                placed.name = item.Name;
                return placed;
            }
        }

        var go = CreateShape(item, 2f);
        // 세로로 긴 물건(활 등)은 눕혀서 올려놓기
        var s = item.recipe.modelScale;
        if (s.y > s.x && s.y > s.z && item.recipe.modelRotation == Vector3.zero)
            go.transform.eulerAngles = new Vector3(90, 0, 0);
        go.transform.position = top + Vector3.up * 0.15f;
        return go;
    }

    static GameObject CreateShape(Item item, float size)
    {
        var go = GameObject.CreatePrimitive(item.recipe.shape);
        Object.Destroy(go.GetComponent<Collider>());
        go.name = item.Name;
        go.transform.localScale = item.recipe.modelScale * size;
        go.transform.localEulerAngles = item.recipe.modelRotation;
        Paint.Set(go, item.recipe.color);
        return go;
    }
}
