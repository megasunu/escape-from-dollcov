namespace Dollcov.Core.Items
{
    public enum ItemCategory
    {
        Weapon,
        Ammo,
        Medical,
        Armor,
        Backpack,
        Valuable,
        Material,
        Throwable,
        Helmet,
        Attachment,
        Food,
        Key,
        /// <summary>가구와 장식: 은신처 방에 놓는다</summary>
        Furniture,
        /// <summary>신발 방어구 (발 자리)</summary>
        Boots,
    }

    /// <summary>은신처 방에 놓는 가구의 성질.</summary>
    public sealed class DecorStats
    {
        /// <summary>아늑함 점수.</summary>
        public int Comfort;
        /// <summary>주제 묶음 이름표 (DwellingDatabase.Themes).</summary>
        public string Theme;
    }

    public enum AttachmentSlot
    {
        Muzzle,
        Optic,
        Magazine,
    }

    /// <summary>
    /// 물건 등급. 1등급이 가장 낮고, 숫자가 클수록 좋다. 지금은 3등급까지 쓴다 (나중에 4등급 이상을 더할 수 있다).
    /// </summary>
    public enum ItemTier
    {
        T1 = 1,
        T2 = 2,
        T3 = 3,
    }

    public static class ItemTiers
    {
        /// <summary>지금 쓰는 가장 높은 등급.</summary>
        public const ItemTier Highest = ItemTier.T3;

        /// <summary>0부터 세는 순번 (1등급 = 0). 배율·크기 계산용.</summary>
        public static int Index(ItemTier t) => (int)t < 1 ? 0 : (int)t - 1;

        /// <summary>화면에 쓰는 이름. 예) "2등급"</summary>
        public static string Name(ItemTier t) => (int)t + "등급";

        /// <summary>
        /// 글자를 등급으로 읽는다. "2", "T2", "2등급" 모두 된다.
        /// 예전 모드 파일의 희귀도 값도 받아 준다 (일반 → 1등급, 고급 → 2등급, 희귀·전설 → 3등급).
        /// </summary>
        public static bool TryParse(string s, out ItemTier tier)
        {
            tier = ItemTier.T1;
            if (s == null) return false;
            string x = s.Trim();
            if (x.EndsWith("등급")) x = x.Substring(0, x.Length - 2).Trim();
            if (x.StartsWith("T") || x.StartsWith("t")) x = x.Substring(1);
            if (int.TryParse(x, out int n))
            {
                if (n < 1) return false;
                tier = (ItemTier)n;
                return true;
            }
            switch (s.Trim().ToLowerInvariant())
            {
                case "common": tier = ItemTier.T1; return true;
                case "uncommon": tier = ItemTier.T2; return true;
                case "rare":
                case "legendary": tier = ItemTier.T3; return true;
            }
            return false;
        }
    }

    /// <summary>
    /// 총기 분류. 하위 분류(회전식 권총, 이중 총열 산탄총 등)는 분류로 두지 않고 따로 구현한다.
    /// 값을 정하지 않은 총은 첫 값(권총)이 된다.
    /// </summary>
    public enum WeaponClass
    {
        /// <summary>권총</summary>
        HG,
        /// <summary>기관단총</summary>
        SMG,
        /// <summary>기관총</summary>
        MG,
        /// <summary>돌격소총</summary>
        AR,
        /// <summary>소총</summary>
        RF,
        /// <summary>저격소총</summary>
        SR,
        /// <summary>지정사수소총</summary>
        DMR,
        /// <summary>산탄총</summary>
        SG,
    }

    public static class WeaponClasses
    {
        /// <summary>화면에 쓰는 분류 이름.</summary>
        public static string Name(WeaponClass c)
        {
            switch (c)
            {
                case WeaponClass.HG: return "권총";
                case WeaponClass.SMG: return "기관단총";
                case WeaponClass.MG: return "기관총";
                case WeaponClass.AR: return "돌격소총";
                case WeaponClass.RF: return "소총";
                case WeaponClass.SR: return "저격소총";
                case WeaponClass.DMR: return "지정사수소총";
                case WeaponClass.SG: return "산탄총";
                default: return c.ToString();
            }
        }
    }

    public sealed class WeaponStats
    {
        /// <summary>총기 분류.</summary>
        public WeaponClass Class;
        public float Damage;
        /// <summary>발사 간격(초).</summary>
        public float FireInterval;
        public int MagazineSize;
        public float ReloadTime;
        /// <summary>탄 퍼짐(도).</summary>
        public float Spread;
        public float Range = 80f;
        public bool Automatic;
        public int Pellets = 1;
        /// <summary>방어구 관통력 0~1.</summary>
        public float Penetration;
        /// <summary>총소리가 들리는 거리(미터).</summary>
        public float NoiseRadius = 55f;
        public string AmmoId;
    }

    /// <summary>방어구가 끼워지는 자리. 방어구는 성능만 맡고 겉모습은 의상(Appearance.Outfit)이 맡는다.</summary>
    public enum ArmorSlot
    {
        /// <summary>몸통: 방탄복 (방호 등급·내구도로 가슴과 배를 막는다)</summary>
        Body,
        /// <summary>머리: 머리 맞음 피해 배율을 낮춘다</summary>
        Head,
        /// <summary>신발: 이동 속도와 발소리(적이 듣는 거리)를 정한다</summary>
        Feet,
    }

    public static class ArmorSlots
    {
        public static string Name(ArmorSlot s)
        {
            switch (s)
            {
                case ArmorSlot.Head: return "머리";
                case ArmorSlot.Feet: return "신발";
                default: return "몸통";
            }
        }
    }

    /// <summary>
    /// 방어구 성능. 자리(Slot)마다 쓰는 칸이 다르고, 그 자리가 쓰지 않는 칸은 기본값(효과 없음)으로 둔다.
    /// 부가 효과는 칸을 더해 넣는다 (기본값이 '효과 없음'이면 예전 방어구와 모드는 그대로 동작한다).
    /// </summary>
    public sealed class ArmorStats
    {
        public ArmorSlot Slot = ArmorSlot.Body;

        // ── 몸통 ──
        /// <summary>방호 등급 1~6.</summary>
        public int ArmorClass;
        public float MaxDurability;

        // ── 머리 ──
        /// <summary>머리에 맞은 피해에 곱하는 값 (1 = 그대로, 0.6 = 40% 줄임).</summary>
        public float HeadDamageMul = 1f;

        // ── 신발 ──
        /// <summary>이동 속도 배율 (1 = 그대로).</summary>
        public float MoveSpeedMul = 1f;
        /// <summary>발소리 배율: 적이 발소리를 듣는 거리와 들리는 크기 (1 = 그대로, 작을수록 조용).</summary>
        public float StepNoiseMul = 1f;
    }

    public sealed class ThrowableStats
    {
        public float Damage = 120f;
        public float Radius = 6f;
        public float Fuse = 2.6f;
        public float ThrowRange = 18f;
        /// <summary>터지면 피해 대신 연막을 퍼뜨린다.</summary>
        public bool Smoke;
        /// <summary>터지면 피해 대신 주변을 눈멀게 한다.</summary>
        public bool Flash;
        public float SmokeDuration = 25f;
    }

    /// <summary>탄 종류별 성능. 같은 구경이면 같은 총에 들어간다.</summary>
    public sealed class AmmoStats
    {
        public string Caliber;
        public float DamageMul = 1f;
        /// <summary>0 이상이면 총의 관통력 대신 쓴다.</summary>
        public float Penetration = -1f;
        /// <summary>0보다 크면 산탄 수를 바꾼다 (예: 슬러그 1발).</summary>
        public int Pellets;
        public float SpreadMul = 1f;
    }

    public sealed class AttachmentStats
    {
        public AttachmentSlot Slot;
        public float SpreadMul = 1f;
        public float NoiseMul = 1f;
        public float DamageMul = 1f;
        public float RangeMul = 1f;
        public float MagazineMul = 1f;
        public float ReloadMul = 1f;
    }

    public sealed class BackpackStats
    {
        public int GridWidth;
        public int GridHeight;
    }

    public sealed class MedicalStats
    {
        /// <summary>총 치료량. 0이면 치료 기능 없음.</summary>
        public float HealPool;
        public float HealPerSecond = 30f;
        public bool StopsLightBleeding;
        public bool StopsHeavyBleeding;
        public bool FixesFracture;
        /// <summary>파괴된 팔다리를 되살린다.</summary>
        public bool RestoresDestroyed;
        /// <summary>진통 효과 지속 시간(초).</summary>
        public float PainkillerDuration;
        public float UseTime = 2f;
        /// <summary>사용 가능 횟수. 치료량 방식이면 무시.</summary>
        public int Uses = 1;
        /// <summary>먹으면 채워지는 기력 (음식).</summary>
        public float Energy;
        /// <summary>마시면 채워지는 수분 (음료).</summary>
        public float Hydration;
    }

    public sealed class ItemDefinition
    {
        public string Id;
        public string Name;
        public string ShortName;
        public string Description;
        public ItemCategory Category;
        /// <summary>등급 (1등급이 가장 낮다).</summary>
        public ItemTier Tier = ItemTier.T1;
        public int Width = 1;
        public int Height = 1;
        public int MaxStack = 1;
        public int BasePrice;
        /// <summary>전리품 표에서 뽑힐 가중치.</summary>
        public int LootWeight = 10;

        public WeaponStats Weapon;
        public ArmorStats Armor;
        public BackpackStats Backpack;
        public MedicalStats Medical;
        public ThrowableStats Throwable;
        public AttachmentStats Attachment;
        public AmmoStats Ammo;
        /// <summary>방어구라면 끼워지는 자리. 방어구가 아니면 null.</summary>
        public ArmorSlot? ArmorSlotOf => Armor?.Slot;

        /// <summary>표시용 색상 (0xRRGGBB).</summary>
        public int Color = 0x808080;

        public bool IsStackable => MaxStack > 1;

        /// <summary>한 개(묶음이면 한 발·한 개)의 무게(킬로그램). 0이면 종류와 크기로 정한다.</summary>
        public float Weight;

        /// <summary>인간 시대 유물의 기록 (연구실에서 해독하면 읽힌다). 비어 있으면 유물이 아니다.</summary>
        public string Lore;
        /// <summary>가구라면 아늑함과 주제.</summary>
        public DecorStats Decor;
        public bool IsRelic => !string.IsNullOrEmpty(Lore);
        /// <summary>유물을 해독하는 데 필요한 연구실 단계. 0이면 등급과 같다.</summary>
        public int StudyLevel;
    }
}
