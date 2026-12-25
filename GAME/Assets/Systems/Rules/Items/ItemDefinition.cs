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
        /// <summary>근접 무기 (칼·둔기·대검·주먹)</summary>
        Melee,
    }

    /// <summary>은신처 방에 놓는 가구의 성질.</summary>
    public sealed class DecorStats
    {
        /// <summary>아늑함 점수.</summary>
        public int Comfort;
        /// <summary>주제 묶음 이름표 (DwellingDatabase.Themes).</summary>
        public string Theme;
    }

    /// <summary>
    /// 총의 부착물 자리 열한 개. 저장 파일에는 자리 번호(ItemSave.slot)가 적히므로 새 자리는 맨 뒤에 더한다.
    /// 부착물 1~4(Rail1~Rail4)는 총열 아래·왼쪽·오른쪽·위에 있고, 몇 개가 열리는지는 총열 덮개가 정한다 (AttachmentSlots.RailCount).
    /// 총열 덮개는 부착물 1~4보다 먼저 와야 한다 (저장을 읽을 때 자리 순서대로 다시 붙인다).
    /// </summary>
    public enum AttachmentSlot
    {
        /// <summary>조준경</summary>
        Optic,
        /// <summary>개머리판</summary>
        Stock,
        /// <summary>탄창</summary>
        Magazine,
        /// <summary>손잡이 (권총 손잡이)</summary>
        Grip,
        /// <summary>총열</summary>
        Barrel,
        /// <summary>총구</summary>
        Muzzle,
        /// <summary>총열 덮개: 부착물 1~4 가운데 몇 개가 열리는지 정한다</summary>
        Handguard,
        /// <summary>부착물 1: 총열 아래</summary>
        Rail1,
        /// <summary>부착물 2: 총열 왼쪽</summary>
        Rail2,
        /// <summary>부착물 3: 총열 오른쪽</summary>
        Rail3,
        /// <summary>부착물 4: 총열 위</summary>
        Rail4,
    }

    /// <summary>부착물 1~4가 붙는 위치. 부착물마다 붙을 수 있는 위치를 여럿 고른다.</summary>
    [System.Flags]
    public enum RailMount
    {
        None = 0,
        /// <summary>아래 (부착물 1)</summary>
        Under = 1,
        /// <summary>왼쪽 (부착물 2)</summary>
        Left = 2,
        /// <summary>오른쪽 (부착물 3)</summary>
        Right = 4,
        /// <summary>위 (부착물 4)</summary>
        Top = 8,
        /// <summary>옆 둘과 위</summary>
        SidesTop = Left | Right | Top,
        /// <summary>어디든</summary>
        Any = Under | Left | Right | Top,
    }

    /// <summary>부착물의 종류. 충돌 규칙과 같은 종류 겹치기 금지에 쓴다.</summary>
    public enum AttachmentKind
    {
        None,
        Suppressor,
        Compensator,
        RedDot,
        Scope,
        Magazine,
        Stock,
        PistolGrip,
        ShortBarrel,
        LongBarrel,
        Handguard,
        Foregrip,
        Bipod,
        Laser,
        Flashlight,
        GrenadeLauncher,
        UnderShotgun,
        /// <summary>총검 (부착물이 아니라 근접 무기를 끼운 것)</summary>
        Bayonet,
        /// <summary>소염기: 총구 불꽃을 줄인다</summary>
        FlashHider,
        /// <summary>초크: 산탄을 좁게 모은다 (산탄총 전용)</summary>
        Choke,
        /// <summary>덕빌: 산탄을 좌우로 넓고 위아래로 좁게 퍼뜨린다 (산탄총 전용)</summary>
        Duckbill,
        /// <summary>홀로그램 조준기 (무배율)</summary>
        Holo,
        /// <summary>기계식 조준기: 가늠구멍과 가늠쇠 (무배율)</summary>
        IronSight,
    }

    public static class AttachmentSlots
    {
        /// <summary>부착물 자리 수.</summary>
        public const int Count = 11;
        /// <summary>부착물 1~4 자리 수.</summary>
        public const int RailMax = 4;

        public static string Name(AttachmentSlot s)
        {
            switch (s)
            {
                case AttachmentSlot.Optic: return "조준경";
                case AttachmentSlot.Stock: return "개머리판";
                case AttachmentSlot.Magazine: return "탄창";
                case AttachmentSlot.Grip: return "손잡이";
                case AttachmentSlot.Barrel: return "총열";
                case AttachmentSlot.Muzzle: return "총구";
                case AttachmentSlot.Handguard: return "총열 덮개";
                case AttachmentSlot.Rail1: return "부착물 1 (아래)";
                case AttachmentSlot.Rail2: return "부착물 2 (왼쪽)";
                case AttachmentSlot.Rail3: return "부착물 3 (오른쪽)";
                case AttachmentSlot.Rail4: return "부착물 4 (위)";
                default: return s.ToString();
            }
        }

        public static bool IsRail(AttachmentSlot s) => s >= AttachmentSlot.Rail1 && s <= AttachmentSlot.Rail4;

        /// <summary>부착물 자리의 위치 (부착물 1~4가 아니면 None).</summary>
        public static RailMount MountOf(AttachmentSlot s)
        {
            switch (s)
            {
                case AttachmentSlot.Rail1: return RailMount.Under;
                case AttachmentSlot.Rail2: return RailMount.Left;
                case AttachmentSlot.Rail3: return RailMount.Right;
                case AttachmentSlot.Rail4: return RailMount.Top;
                default: return RailMount.None;
            }
        }

        /// <summary>위치 이름. 예) "아래·왼쪽"</summary>
        public static string MountNames(RailMount m)
        {
            var parts = new System.Collections.Generic.List<string>();
            if ((m & RailMount.Under) != 0) parts.Add("아래");
            if ((m & RailMount.Left) != 0) parts.Add("왼쪽");
            if ((m & RailMount.Right) != 0) parts.Add("오른쪽");
            if ((m & RailMount.Top) != 0) parts.Add("위");
            return string.Join("·", parts);
        }

        /// <summary>
        /// 부착물 1~4로 쓸 수 있는 근접 무기(총검)는 아래 자리에만 붙는다.
        /// </summary>
        public const RailMount BayonetMounts = RailMount.Under;
    }

    /// <summary>
    /// 무기의 성격: 주무기인지 보조무기인지. 총과 근접 무기 모두 하나씩 가진다.
    /// 무기 칸은 1·2번 주무기 칸(둘 다 낄 수 있음)과 3번 근접 무기 칸뿐이다. 성격은 보조무기 근접 무기를 3번 칸에서 바로 휘두르는 규칙과
    /// 총검 자리 기본값(주무기 총에만 있음)에 쓰인다.
    /// </summary>
    public enum WeaponRole
    {
        /// <summary>주무기</summary>
        Primary,
        /// <summary>보조무기</summary>
        Secondary,
    }

    public static class WeaponRoles
    {
        public static string Name(WeaponRole r) => r == WeaponRole.Secondary ? "보조무기" : "주무기";

        /// <summary>글자를 성격으로 읽는다. "주무기"/"보조무기", "primary"/"secondary", "1"/"2" 모두 된다.</summary>
        public static bool TryParse(string s, out WeaponRole role)
        {
            role = WeaponRole.Primary;
            if (s == null) return false;
            switch (s.Trim().ToLowerInvariant())
            {
                case "주무기": case "주": case "primary": case "main": case "1": case "0":
                    role = WeaponRole.Primary; return true;
                case "보조무기": case "보조": case "secondary": case "sidearm": case "side": case "2":
                    role = WeaponRole.Secondary; return true;
            }
            return false;
        }
    }

    /// <summary>근접 무기의 성격 (휘두르는 모양·효과·겉모습이 다르다).</summary>
    public enum MeleeKind
    {
        /// <summary>칼: 출혈을 잘 일으킨다</summary>
        Blade,
        /// <summary>둔기: 팔다리를 잘 부러뜨린다</summary>
        Blunt,
        /// <summary>대검: 느리지만 길고 무겁다. 출혈과 골절을 함께 일으킨다</summary>
        Greatsword,
        /// <summary>주먹: 짧고 매우 빠르다</summary>
        Fist,
    }

    public static class MeleeKinds
    {
        public static string Name(MeleeKind k)
        {
            switch (k)
            {
                case MeleeKind.Blunt: return "둔기";
                case MeleeKind.Greatsword: return "대검";
                case MeleeKind.Fist: return "주먹";
                default: return "칼";
            }
        }
    }

    /// <summary>근접 무기 성능.</summary>
    public sealed class MeleeStats
    {
        /// <summary>주무기 / 보조무기.</summary>
        public WeaponRole Role = WeaponRole.Secondary;
        public MeleeKind Kind = MeleeKind.Blade;
        /// <summary>한 번 맞혔을 때 피해.</summary>
        public float Damage = 25f;
        /// <summary>공격 간격(초).</summary>
        public float AttackInterval = 0.6f;
        /// <summary>닿는 거리(미터, 몸 중심에서).</summary>
        public float Range = 1.3f;
        /// <summary>방어구 관통력 0~1.</summary>
        public float Penetration;
        /// <summary>맞혔을 때 더해지는 출혈 확률 0~1 (피해로 정해지는 기본 확률 위에 더한다).</summary>
        public float BleedChance;
        /// <summary>팔다리를 맞혔을 때 더해지는 골절 확률 0~1.</summary>
        public float FractureChance;
        /// <summary>휘두를 때 쓰는 달리기 체력.</summary>
        public float StaminaCost = 6f;
        /// <summary>휘두르는 소리가 들리는 거리(미터).</summary>
        public float NoiseRadius = 6f;
        /// <summary>총검으로 총에 끼울 수 있는가.</summary>
        public bool Bayonet;
        /// <summary>겉모습 길이(미터). 0이면 성격으로 정한다.</summary>
        public float Length;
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
        public WeaponStats Copy() => (WeaponStats)MemberwiseClone();

        /// <summary>총기 분류.</summary>
        public WeaponClass Class;
        /// <summary>
        /// 주무기 / 보조무기. 분류가 아니라 총마다 정한다 (null 이면 분류로 정한 기본값, WeaponRules.DefaultRole).
        /// </summary>
        public WeaponRole? Role;
        /// <summary>
        /// 총검 자리가 있는가. 총마다 정한다 (null 이면 기본: 주무기 총에는 있고 보조무기 총에는 없다).
        /// </summary>
        public bool? BayonetMount;
        /// <summary>실제 성격 (Role 이 비면 분류 기본값).</summary>
        public WeaponRole RoleOf => Role ?? WeaponRules.DefaultRole(Class);
        /// <summary>실제 총검 자리 (BayonetMount 가 비면 주무기 총에만 있다).</summary>
        public bool HasBayonetMount => BayonetMount ?? RoleOf == WeaponRole.Primary;
        public float Damage;
        /// <summary>발사 간격(초).</summary>
        public float FireInterval;
        public int MagazineSize;
        public float ReloadTime;
        /// <summary>
        /// 명중률: 총 자체의 고정 수치 (대략 0~100, 높을수록 정확). 총열과 조준경이 점수를 더하고 빼며,
        /// 명중보정(%)이 이 값을 늘리고 줄인다. 퍼짐은 명중률에서 계산한다 (WeaponRules.SpreadOf: 15점마다 퍼짐 절반).
        /// 0이면 Spread 에 적힌 퍼짐을 명중률로 바꿔 쓴다 (예전 모드 총).
        /// </summary>
        public float Accuracy;
        /// <summary>
        /// 탄 퍼짐(도). 정의에서는 명중률(Accuracy)이 없을 때만 쓰고, 실제 성능(ItemInstance.Weapon)에서는 최종 명중률로 계산한 값이 들어간다.
        /// 하부 무기는 이 값을 그대로 쓴다.
        /// </summary>
        public float Spread;
        public float Range = 80f;
        public bool Automatic;
        public int Pellets = 1;
        /// <summary>방어구 관통력 0~1.</summary>
        public float Penetration;
        /// <summary>총소리가 들리는 거리(미터).</summary>
        public float NoiseRadius = 55f;
        public string AmmoId;
        /// <summary>
        /// 총열 덮개 없이 열린 부착물 1~4 자리 수 (null 이면 1: 아래 자리만).
        /// </summary>
        public int? BaseRails;

        // ── 손맛: 부착물과 무게를 반영한 값 (ItemInstance.Weapon 이 채운다. 정의에 적힌 총은 기본값) ──
        /// <summary>총과 부착물을 합친 무게(킬로그램).</summary>
        public float TotalWeight;
        /// <summary>정조준에 들어가는 시간(초).</summary>
        public float AimTime = 0.25f;
        /// <summary>정조준 중 이동 속도 배율.</summary>
        public float AimMoveMul = 0.65f;
        /// <summary>가장 빨리 움직일 때 퍼짐 배율.</summary>
        public float MoveSpreadMax = 1.7f;
        public float RecoilMul = 1f;
        public float HipSpreadMul = 1f;
        public float VisibilityMul = 1f;
        /// <summary>총구 불꽃 크기. 작을수록 소리를 들은 적이 쏜 자리를 잘못 짐작한다 (EnemyTactics.FlashGuessMul).</summary>
        public float FlashMul = 1f;
        /// <summary>산탄의 좌우·위아래 퍼짐 배율. 한 발짜리 탄(슬러그)이면 늘 1.</summary>
        public float PelletSpreadH = 1f, PelletSpreadV = 1f;
        /// <summary>정조준(1인칭) 때 확대 배율. 1이면 무배율.</summary>
        public float Zoom = 1f;
        public float BipodSpreadMul = 1f;
        public float BipodRecoilMul = 1f;
        public bool HasBipod;
        public bool HasLight;
        public bool HasLaser;

        // ── 명중 (ItemInstance.Weapon 이 채운다) ──
        /// <summary>총열·조준경까지 더한 명중률 (명중보정 전).</summary>
        public float AccuracyPoints;
        /// <summary>명중보정 합(%). 예) 12 이면 명중률 +12%.</summary>
        public float AccuracyBonus;
        /// <summary>최종 명중률 = 명중률 × (1 + 명중보정/100). 과열은 쏠 때 따로 깎는다 (GunHeat).</summary>
        public float FinalAccuracy;

        // ── 과열 ──
        /// <summary>한 발에 오르는 열 (0이면 총기 분류로 정한 기본값, GunHeat.DefaultHeatPerShot).</summary>
        public float HeatPerShot;
        /// <summary>열이 오르는 빠르기 배율 (총열과 탄이 바꾼다).</summary>
        public float HeatMul = 1f;
        /// <summary>넣은 탄이 예광탄이라 빛나는 궤적을 남긴다.</summary>
        public bool Tracer;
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

    /// <summary>탄 종류. 화면 설명과 탄 고르기에 쓴다.</summary>
    public enum AmmoKind
    {
        /// <summary>일반탄 (2등급, 총의 성능 그대로)</summary>
        Standard,
        /// <summary>고철탄 (1등급, 저성능)</summary>
        Scrap,
        /// <summary>철갑탄 (3등급)</summary>
        ArmorPiercing,
        /// <summary>관통탄: 관통력이 크게 오른다</summary>
        Piercing,
        /// <summary>예광탄: 명중률이 오르고 빛나는 궤적을 남긴다</summary>
        Tracer,
        /// <summary>작열탄: 큰 피해, 총기 과열이 빠르다</summary>
        Incendiary,
        /// <summary>냉각탄: 적은 피해, 총기 과열이 느리다</summary>
        Cooling,
        /// <summary>산탄 (12구경)</summary>
        Buckshot,
        /// <summary>슬러그탄 (12구경 한 알)</summary>
        Slug,
        /// <summary>유탄 (40밀리)</summary>
        Grenade,
    }

    public static class AmmoKinds
    {
        public static string Name(AmmoKind k)
        {
            switch (k)
            {
                case AmmoKind.Scrap: return "고철탄";
                case AmmoKind.ArmorPiercing: return "철갑탄";
                case AmmoKind.Piercing: return "관통탄";
                case AmmoKind.Tracer: return "예광탄";
                case AmmoKind.Incendiary: return "작열탄";
                case AmmoKind.Cooling: return "냉각탄";
                case AmmoKind.Buckshot: return "산탄";
                case AmmoKind.Slug: return "슬러그탄";
                case AmmoKind.Grenade: return "유탄";
                default: return "일반탄";
            }
        }

        /// <summary>특수 효과가 있는 탄인가 (관통탄·예광탄·작열탄·냉각탄).</summary>
        public static bool IsSpecial(AmmoKind k) => k == AmmoKind.Piercing || k == AmmoKind.Tracer || k == AmmoKind.Incendiary || k == AmmoKind.Cooling;
    }

    /// <summary>탄 종류별 성능. 같은 구경이면 같은 총에 들어간다.</summary>
    public sealed class AmmoStats
    {
        public string Caliber;
        public AmmoKind Kind;
        public float DamageMul = 1f;
        /// <summary>0 이상이면 총의 관통력 대신 쓴다.</summary>
        public float Penetration = -1f;
        /// <summary>총의 관통력에 더한다 (관통탄 +, 고철탄 -). 0~1 안으로 자른다.</summary>
        public float PenetrationAdd;
        /// <summary>명중률(고정 수치)에 더한다 (예광탄 +, 고철탄 -).</summary>
        public float AccuracyFlat;
        /// <summary>총기 과열 빠르기 배율 (작열탄 +, 냉각탄 -).</summary>
        public float HeatMul = 1f;
        /// <summary>빛나는 궤적을 남긴다 (예광탄). 쏘면 둘레의 적이 쏜 자리를 정확히 안다.</summary>
        public bool Tracer;
        /// <summary>0보다 크면 산탄 수를 바꾼다 (예: 슬러그 1발).</summary>
        public int Pellets;
        public float SpreadMul = 1f;
    }

    /// <summary>
    /// 부착물 성능. 부착물에는 등급이 없고 장점과 단점으로 서로 다르다. 배율은 1이면 그대로다.
    /// 무게(ItemDefinition.Weight)는 총 무게에 더해져 조준 속도·조준 중 이동 속도·움직이며 쏠 때의 퍼짐을 바꾼다 (WeaponRules.ApplyWeight).
    /// </summary>
    public sealed class AttachmentStats
    {
        /// <summary>끼워지는 자리. 부착물 1~4에 붙는 것은 Rail1 로 두고 붙는 위치를 Mounts 로 고른다.</summary>
        public AttachmentSlot Slot;
        /// <summary>종류 (충돌 규칙과 같은 종류 겹치기 금지에 쓴다).</summary>
        public AttachmentKind Kind;
        /// <summary>부착물 1~4에 붙을 때 붙을 수 있는 위치.</summary>
        public RailMount Mounts;
        /// <summary>붙일 수 있는 총기 분류. 비어 있으면 모든 총 (모드에서는 쉼표로 나눠 적는다. 예: "AR, DMR").</summary>
        public System.Collections.Generic.List<WeaponClass> Classes;

        /// <summary>명중률(고정 수치)에 더하는 점수. 총열이 맡고, 조준경이 조금 맡는다.</summary>
        public float AccuracyFlat;
        /// <summary>명중보정(%): 명중률을 이만큼 늘리고 줄인다. 손잡이·개머리판·조준경·총구 등이 맡는다.</summary>
        public float AccuracyBonus;
        /// <summary>열이 오르는 빠르기 배율 (총열).</summary>
        public float HeatMul = 1f;
        /// <summary>퍼짐 배율 (예전 모드용. 기본 부착물은 쓰지 않고 명중률·명중보정을 쓴다).</summary>
        public float SpreadMul = 1f;
        public float NoiseMul = 1f;
        public float DamageMul = 1f;
        public float RangeMul = 1f;
        public float MagazineMul = 1f;
        public float ReloadMul = 1f;
        /// <summary>반동 (연사로 벌어지는 조준과 화면 흔들림).</summary>
        public float RecoilMul = 1f;
        /// <summary>정조준에 들어가는 시간.</summary>
        public float AimTimeMul = 1f;
        /// <summary>정조준하지 않고 쏠 때의 퍼짐.</summary>
        public float HipSpreadMul = 1f;
        /// <summary>적에게 보이는 정도 (레이저 빛, 켠 손전등).</summary>
        public float VisibilityMul = 1f;
        /// <summary>총구 불꽃 크기 (소염기). 작을수록 소리를 들은 적이 쏜 자리를 잘못 짐작한다.</summary>
        public float FlashMul = 1f;
        /// <summary>산탄의 좌우 퍼짐 배율 (초크·덕빌). 한 발짜리 탄(슬러그)에는 듣지 않는다.</summary>
        public float PelletSpreadH = 1f;
        /// <summary>산탄의 위아래 퍼짐 배율.</summary>
        public float PelletSpreadV = 1f;
        /// <summary>조준경 배율 (1 = 무배율). 정조준하면 1인칭으로 바뀌며 이만큼 확대된다. 배율을 적지 않은 Scope 는 4배로 본다.</summary>
        public float Zoom = 1f;

        /// <summary>총열 덮개: 열리는 부착물 1~4 자리 수 (1~4).</summary>
        public int RailSlots;
        /// <summary>위(부착물 4) 자리를 가린다 (긴 배율 조준경).</summary>
        public bool BlocksTop;

        /// <summary>양각대: 앉아서 멈춰 있으면 펼쳐져 퍼짐과 반동을 크게 줄인다.</summary>
        public float BipodSpreadMul = 1f;
        public float BipodRecoilMul = 1f;

        /// <summary>전술 손전등: 손전등 키로 켜면 멀리 비추고 가까운 적의 눈을 부시게 한다.</summary>
        public bool Light;
        /// <summary>레이저: 총구에서 조준점까지 빛줄기를 비춘다.</summary>
        public bool Laser;

        /// <summary>
        /// 하부 무기(유탄발사기·산탄총): 부착 무기 키로 바꿔 쏘는 둘째 총. 탄은 부착물 물건(ItemInstance.LoadedAmmo)에 들어간다.
        /// </summary>
        public WeaponStats Under;
        /// <summary>하부 무기가 맞은 곳에서 터지는 유탄을 쏜다 (Under.Damage 는 폭발 피해, BlastRadius 는 반경).</summary>
        public bool Launcher;
        public float BlastRadius = 5f;
        /// <summary>유탄이 이 거리(미터)보다 가까이에서 맞으면 터지지 않는다.</summary>
        public float ArmDistance = 6f;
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
        /// <summary>근접 무기라면 그 성능. 근접 무기가 아니면 null.</summary>
        public MeleeStats Melee;
        /// <summary>총이나 근접 무기인가 (무기 칸에 끼울 수 있는 물건).</summary>
        public bool IsWeapon => Weapon != null || Melee != null;
        /// <summary>무기라면 주무기·보조무기 성격. 무기가 아니면 null.</summary>
        public WeaponRole? RoleOf => Weapon != null ? Weapon.RoleOf : Melee != null ? Melee.Role : (WeaponRole?)null;
        /// <summary>총에 끼우면 들어가는 부착물 자리 (부착물 또는 총검이 되는 근접 무기). 끼울 수 없으면 null.</summary>
        /// <summary>부착물 1~4에 붙는 물건이면 Rail1 이다 (실제 자리는 위치에 따라 고른다).</summary>
        public AttachmentSlot? AttachSlotOf => Attachment != null ? (Attachment.Mounts != RailMount.None ? AttachmentSlot.Rail1 : Attachment.Slot)
            : Melee != null && Melee.Bayonet ? AttachmentSlot.Rail1 : (AttachmentSlot?)null;
        /// <summary>부착물 1~4에 붙는 위치 (총검은 아래). 부착물 1~4에 붙지 않으면 None.</summary>
        public RailMount RailMountsOf => Attachment != null ? Attachment.Mounts
            : Melee != null && Melee.Bayonet ? AttachmentSlots.BayonetMounts : RailMount.None;
        /// <summary>부착물 종류 (총검이 되는 근접 무기는 Bayonet).</summary>
        public AttachmentKind AttachKindOf => Attachment != null ? Attachment.Kind
            : Melee != null && Melee.Bayonet ? AttachmentKind.Bayonet : AttachmentKind.None;
        /// <summary>등급을 보이는 물건인가 (부착물은 등급이 없다).</summary>
        public bool HasTier => Category != ItemCategory.Attachment;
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
