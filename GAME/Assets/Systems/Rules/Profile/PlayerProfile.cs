using System;
using System.Collections.Generic;
using Dollcov.Core.Items;
using Dollcov.Core.Progress;

namespace Dollcov.Core.Profile
{
    /// <summary>
    /// 장비 칸. 저장 파일은 순서 번호로 기억한다.
    /// 무기 칸 셋: Primary1(1번 주무기), Primary2(2번 주무기), Melee(3번 근접 무기).
    /// 예전 Primary·Secondary(0·1번)는 1·2번 주무기 칸이 그대로 이어 받는다.
    /// 방어구 자리 셋: Helmet(머리), Armor(몸통), Boots(신발).
    /// 저장 판 1(무기 칸 넷이던 때)에는 6번이 보조무기 칸, 7번이 근접 무기 칸이었다 (ProfileSerializer 가 옮겨 읽는다).
    /// </summary>
    public enum EquipSlot
    {
        /// <summary>1번 무기 칸: 주무기 칸 (주무기·보조무기 모두 낄 수 있다). 예전 '주무기' 칸.</summary>
        Primary1,
        /// <summary>2번 무기 칸: 주무기 칸 (주무기·보조무기 모두 낄 수 있다). 예전 '보조무기' 칸.</summary>
        Primary2,
        /// <summary>몸통 방어구 (방탄복)</summary>
        Armor,
        Backpack,
        /// <summary>머리 방어구</summary>
        Helmet,
        /// <summary>신발 방어구</summary>
        Boots,
        /// <summary>3번 무기 칸: 근접 무기만 (주무기·보조무기 근접 무기 모두)</summary>
        Melee,
    }

    public static class EquipSlots
    {
        /// <summary>무기 칸 셋 (1·2·3번 순서).</summary>
        public static readonly EquipSlot[] Weapons = { EquipSlot.Primary1, EquipSlot.Primary2, EquipSlot.Melee };
        /// <summary>화면·메뉴에 보이는 순서 (무기 1·2·3번, 머리·몸통·신발, 배낭).</summary>
        public static readonly EquipSlot[] DisplayOrder =
        {
            EquipSlot.Primary1, EquipSlot.Primary2, EquipSlot.Melee,
            EquipSlot.Helmet, EquipSlot.Armor, EquipSlot.Boots, EquipSlot.Backpack,
        };

        public static bool IsWeapon(EquipSlot s)
            => s == EquipSlot.Primary1 || s == EquipSlot.Primary2 || s == EquipSlot.Melee;

        /// <summary>무기 칸 번호 (1~3). 무기 칸이 아니면 0.</summary>
        public static int Number(EquipSlot s)
        {
            switch (s)
            {
                case EquipSlot.Primary1: return 1;
                case EquipSlot.Primary2: return 2;
                case EquipSlot.Melee: return 3;
                default: return 0;
            }
        }

        /// <summary>번호(1~3)로 무기 칸을 찾는다.</summary>
        public static EquipSlot WeaponByNumber(int n) => Weapons[Math.Max(1, Math.Min(Weapons.Length, n)) - 1];
    }

    /// <summary>
    /// 몸에 지닌 장비. 출격 시 함께 들어가고, 사망 시 보안 상자 안의 것만 남고 모두 잃는다.
    /// </summary>
    public sealed class Loadout
    {
        /// <summary>장비 칸 수 (EquipSlot 값 수).</summary>
        public const int SlotCount = 7;
        public readonly ItemInstance[] Slots = new ItemInstance[SlotCount];
        public readonly GridInventory Pockets = new GridInventory(4, 1, "주머니");
        /// <summary>보안 상자: 죽어도 잃지 않는 작은 칸.</summary>
        public readonly GridInventory Secure = new GridInventory(2, 2, "보안 상자") { Accept = it => it.Contents == null };

        public ItemInstance Get(EquipSlot s) => Slots[(int)s];

        public GridInventory BackpackGrid => Get(EquipSlot.Backpack)?.Contents;

        /// <summary>
        /// 이 칸에 이 물건을 낄 수 있는가.
        /// - 1·2번(주무기 칸): 총이든 근접 무기든 무기면 모두 (주무기·보조무기 모두).
        /// - 3번(근접 무기 칸): 근접 무기만 (주무기·보조무기 모두).
        /// </summary>
        public static bool Accepts(EquipSlot slot, ItemDefinition def)
        {
            if (def == null) return false;
            switch (slot)
            {
                case EquipSlot.Primary1:
                case EquipSlot.Primary2: return def.IsWeapon;
                case EquipSlot.Melee: return def.Melee != null;
                case EquipSlot.Armor: return def.ArmorSlotOf == ArmorSlot.Body;
                case EquipSlot.Helmet: return def.ArmorSlotOf == ArmorSlot.Head;
                case EquipSlot.Boots: return def.ArmorSlotOf == ArmorSlot.Feet;
                case EquipSlot.Backpack: return def.Backpack != null;
                default: return false;
            }
        }

        /// <summary>무기 칸 가운데 하나라도 무기가 있는가.</summary>
        public bool HasAnyWeapon
        {
            get { foreach (var s in EquipSlots.Weapons) if (Get(s) != null) return true; return false; }
        }

        /// <summary>총이 하나라도 있는가 (근접 무기만 있으면 false).</summary>
        public bool HasAnyGun
        {
            get { foreach (var s in EquipSlots.Weapons) if (Get(s)?.Def.Weapon != null) return true; return false; }
        }

        /// <summary>처음 손에 들 무기 칸: 1·2·3번 순서로 처음 차 있는 칸. 모두 비면 1번.</summary>
        public EquipSlot FirstWeaponSlot()
        {
            foreach (var s in EquipSlots.Weapons) if (Get(s) != null) return s;
            return EquipSlot.Primary1;
        }

        /// <summary>물건이 들어갈 빈 장비 칸 (무기는 FreeWeaponSlotFor, 나머지는 맞는 칸). 없으면 null.</summary>
        public EquipSlot? FreeSlotFor(ItemDefinition def)
        {
            if (def == null) return null;
            if (def.IsWeapon) return FreeWeaponSlotFor(def);
            foreach (var s in EquipSlots.DisplayOrder)
                if (Get(s) == null && Accepts(s, def)) return s;
            return null;
        }

        /// <summary>장착 메뉴에 처음 보일 칸: 빈 칸이 있으면 그 칸, 없으면 보이는 순서로 처음 맞는 칸. 끼울 수 없으면 null.</summary>
        public EquipSlot? PreferredSlotFor(ItemDefinition def)
        {
            var free = FreeSlotFor(def);
            if (free.HasValue) return free;
            if (def?.Melee != null) return EquipSlot.Melee;
            foreach (var s in EquipSlots.DisplayOrder) if (Accepts(s, def)) return s;
            return null;
        }

        /// <summary>물건이 들어갈 수 있는 빈 무기 칸 (1·2·3번 가운데 그 물건에 맞는 칸, 근접 무기는 3번 먼저). 없으면 null.</summary>
        public EquipSlot? FreeWeaponSlotFor(ItemDefinition def)
        {
            if (def == null || !def.IsWeapon) return null;
            if (def.Melee != null && Get(EquipSlot.Melee) == null) return EquipSlot.Melee;
            foreach (var s in EquipSlots.Weapons)
                if (Get(s) == null && Accepts(s, def)) return s;
            return null;
        }

        /// <summary>슬롯에 넣는다. 원래 들어 있던 물건을 돌려준다(없으면 null).</summary>
        public ItemInstance Equip(EquipSlot slot, ItemInstance item)
        {
            if (item != null && !Accepts(slot, item.Def)) throw new InvalidOperationException("이 칸에 넣을 수 없는 물건입니다.");
            var old = Slots[(int)slot];
            if (old == item) return null; // 이미 그 칸에 있다
            item?.Owner?.Remove(item);
            // 다른 장비 칸에 끼워져 있던 물건이면 그 칸을 비운다 (한 물건이 두 칸에 동시에 있지 않게)
            if (item != null)
                for (int i = 0; i < Slots.Length; i++)
                    if (Slots[i] == item) Slots[i] = null;
            Slots[(int)slot] = item;
            return old;
        }

        /// <summary>방어구 자리에 맞는 장비 칸.</summary>
        public static EquipSlot SlotFor(ArmorSlot a)
            => a == ArmorSlot.Head ? EquipSlot.Helmet : a == ArmorSlot.Feet ? EquipSlot.Boots : EquipSlot.Armor;

        /// <summary>그 부위를 막는 방어구 (머리 → 머리 방어구, 가슴·배 → 몸통 방어구). 없으면 null.</summary>
        public ItemInstance ArmorFor(Dollcov.Core.Health.BodyPartType part)
        {
            var a = ArmorLogic.SlotFor(part);
            return a.HasValue ? Get(SlotFor(a.Value)) : null;
        }

        /// <summary>신발이 정하는 이동 속도 배율 (신발이 없으면 1).</summary>
        public float MoveSpeedMul => Get(EquipSlot.Boots)?.Def.Armor?.MoveSpeedMul ?? 1f;

        /// <summary>신발이 정하는 발소리 배율 (신발이 없으면 1).</summary>
        public float StepNoiseMul => Get(EquipSlot.Boots)?.Def.Armor?.StepNoiseMul ?? 1f;

        public ItemInstance Unequip(EquipSlot slot)
        {
            var old = Slots[(int)slot];
            Slots[(int)slot] = null;
            return old;
        }

        public EquipSlot? SlotOf(ItemInstance item)
        {
            for (int i = 0; i < Slots.Length; i++) if (Slots[i] == item) return (EquipSlot)i;
            return null;
        }

        /// <summary>주머니와 배낭에서 탄을 센다.</summary>
        public int CountCarried(string defId)
        {
            int n = Pockets.CountOf(defId) + Secure.CountOf(defId);
            if (BackpackGrid != null) n += BackpackGrid.CountOf(defId);
            return n;
        }

        public int ConsumeCarried(string defId, int amount)
        {
            int got = Pockets.Consume(defId, amount);
            if (got < amount && BackpackGrid != null) got += BackpackGrid.Consume(defId, amount - got);
            if (got < amount) got += Secure.Consume(defId, amount - got);
            return got;
        }

        /// <summary>주머니 → 배낭 순서로 넣는다.</summary>
        public bool TryAddCarried(ItemInstance item)
        {
            if (Pockets.TryAdd(item)) return true;
            return BackpackGrid != null && BackpackGrid.TryAdd(item);
        }

        public ItemInstance FindCarried(Predicate<ItemInstance> match)
        {
            var it = Pockets.Find(match);
            if (it == null && BackpackGrid != null) it = BackpackGrid.Find(match);
            if (it == null) it = Secure.Find(match);
            return it;
        }

        /// <summary>들고 있는 무게. 이 무게를 넘으면 느려진다.</summary>
        public const float LightLimit = 22f;
        /// <summary>이 무게를 넘으면 달릴 수 없고 아주 느려진다.</summary>
        public const float HeavyLimit = 40f;

        public float TotalWeight()
        {
            float w = 0f;
            foreach (var it in Pockets.Items) w += it.Weight;
            foreach (var it in Secure.Items) w += it.Weight;
            foreach (var s in Slots) if (s != null) w += s.Weight;
            return w;
        }

        /// <summary>무게에 따른 이동 속도 배율 (1 = 정상).</summary>
        public static float WeightSpeedFactor(float kg)
        {
            if (kg <= LightLimit) return 1f;
            if (kg <= HeavyLimit) return 1f - 0.25f * (kg - LightLimit) / (HeavyLimit - LightLimit);
            return Math.Max(0.45f, 0.75f - 0.02f * (kg - HeavyLimit));
        }

        public int TotalValue()
        {
            int v = Pockets.TotalValue() + Secure.TotalValue();
            foreach (var s in Slots) if (s != null) v += s.Value;
            return v;
        }

        public IEnumerable<ItemInstance> AllTopLevel()
        {
            foreach (var s in Slots) if (s != null) yield return s;
            foreach (var it in Pockets.Items) yield return it;
            foreach (var it in Secure.Items) yield return it;
        }

        public void Clear()
        {
            for (int i = 0; i < Slots.Length; i++) Slots[i] = null;
            Pockets.Clear();
        }

        /// <summary>사망: 보안 상자 안의 것만 남기고 모두 잃는다.</summary>
        public void LoseOnDeath() => Clear();
    }

    public sealed class ProfileStats
    {
        public int Raids;
        public int Survived;
        public int Deaths;
        public int Kills;
        public long TotalEarned;
        public int EliteKills;
        public int BossKills;
        /// <summary>한 번의 출격에서 가장 많이 번 금액.</summary>
        public long BestHaul;
        public int OperatorEscapes;
        /// <summary>살아서 탈출해 본 지역들.</summary>
        public readonly HashSet<string> EscapedMaps = new HashSet<string>();
    }

    public sealed class PlayerProfile
    {
        public const int StashWidth = 10;
        public const int StashHeight = 28;

        public string Name = "대원";
        public long Money;
        public GridInventory Stash { get; private set; } = new GridInventory(StashWidth, StashHeight, "창고");
        public long Experience;
        /// <summary>임시 대원으로 다시 나갈 수 있는 시각 (유닉스 초).</summary>
        public long OperatorReadyAt;
        /// <summary>출격 지역의 시각 (0~24). 판이 끝난 때에서 이어진다.</summary>
        public float WorldHour = DayClock.FirstHour;
        public readonly List<QuestState> Quests = new List<QuestState>();
        public readonly int[] StationLevels = new int[HideoutLogic.StationCount];
        /// <summary>동료 인형들의 합류·신뢰도 상태.</summary>
        public readonly List<CompanionState> Companions = new List<CompanionState>();
        /// <summary>재배실이 마지막으로 수확한 출격 번호 (-1이면 아직 짓지 않음).</summary>
        public int GardenSince = -1;
        /// <summary>동료 대화 사건: 마지막으로 들은 출격 번호, 들은 횟수.</summary>
        public readonly Dictionary<string, int> PairRaid = new Dictionary<string, int>();
        public readonly Dictionary<string, int> PairCount = new Dictionary<string, int>();
        /// <summary>해독한 인간 시대 유물.</summary>
        public readonly HashSet<string> ReadRelics = new HashSet<string>();
        /// <summary>전장에서 읽은 쪽지.</summary>
        public readonly HashSet<string> ReadNotes = new HashSet<string>();
        /// <summary>되찾은 방, 방마다 놓인 가구, 동료의 개인 방(방 → 동료), 특화 가지.</summary>
        public readonly HashSet<string> RestoredRooms = new HashSet<string>();
        public readonly Dictionary<string, GridInventory> RoomItems = new Dictionary<string, GridInventory>();
        public readonly Dictionary<string, string> RoomOwner = new Dictionary<string, string>();
        public int Branch;
        /// <summary>플레이어가 고른 출격 지원 동료 (비면 신뢰도 순으로 자동).</summary>
        public readonly List<string> SupportPicks = new List<string>();
        /// <summary>발전기에서 마지막으로 돈을 거둔 시각 (0이면 아직 가동 전).</summary>
        public long GeneratorSince;
        /// <summary>상인별 누적 구매액 (신뢰도 계산용).</summary>
        public readonly Dictionary<string, long> TraderSpent = new Dictionary<string, long>();
        /// <summary>능력치 경험치 (Skills 참고).</summary>
        public readonly int[] SkillXp = new int[4];
        /// <summary>지난 출격 장비 목록 (다시 사기용).</summary>
        public readonly List<KitEntry> LastKit = new List<KitEntry>();
        /// <summary>이룬 업적 이름표.</summary>
        public readonly HashSet<string> Achievements = new HashSet<string>();
        /// <summary>일일 의뢰: 날짜, 그날의 등급, 진행, 보상 받음.</summary>
        public int DailyDay = -1;
        public int DailyLevel = 1;
        public readonly int[] DailyProgress = new int[Dailies.PerDay];
        public readonly bool[] DailyClaimed = new bool[Dailies.PerDay];
        /// <summary>길잡이에서 마친 단계 (FirstStep 번호마다 한 비트). 새 프로필은 0 부터.</summary>
        public int FirstStepsDone;
        /// <summary>상인 재고: 이번 재입고 동안 산 수, 다음 재입고 시각.</summary>
        public readonly Dictionary<string, int> StockBought = new Dictionary<string, int>();
        public long RestockAt;

        /// <summary>경험치로 계산한 등급 (1부터).</summary>
        public int Level => LevelForXp(Experience);

        public static long XpForLevel(int level)
        {
            // 2등급 1000, 3등급 2500, 4등급 4500 … (점점 늘어남)
            long total = 0;
            for (int l = 2; l <= level; l++) total += 500 + 500L * (l - 1);
            return total;
        }

        public static int LevelForXp(long xp)
        {
            int lv = 1;
            while (lv < 30 && xp >= XpForLevel(lv + 1)) lv++;
            return lv;
        }

        /// <summary>경험치를 더하고, 등급이 올랐으면 true.</summary>
        public bool AddXp(long amount)
        {
            int before = Level;
            Experience += System.Math.Max(0, amount);
            return Level > before;
        }

        /// <summary>창고 시설 단계에 맞춰 창고 크기를 바꾼다. 물건 위치는 그대로 둔다.</summary>
        public void ApplyStashSize()
        {
            int h = StashHeight + HideoutLogic.ExtraStashRows(StationLevels[(int)StationType.Storage]);
            if (h == Stash.Height) return;
            var old = Stash;
            var grid = new GridInventory(StashWidth, h, "창고");
            var items = new List<ItemInstance>(old.Items);
            old.Clear();
            var overflow = new List<ItemInstance>();
            foreach (var it in items)
                if (!grid.TryPlace(it, it.X, it.Y, it.Rotated)) overflow.Add(it);
            foreach (var it in overflow) grid.TryAdd(it);
            Stash = grid;
        }
        /// <summary>지금은 없는(모드를 꺼 둔) 물건과 임무 기록. 읽은 그대로 맡아 두었다가 다시 저장하고, 모드를 켜면 되살린다.</summary>
        public readonly List<ItemSave> MissingItems = new List<ItemSave>();
        public readonly List<QuestSave> MissingQuests = new List<QuestSave>();
        public readonly Loadout Loadout = new Loadout();
        public readonly ProfileStats Stats = new ProfileStats();
        /// <summary>옷 색 번호 (LookSlot.Outfit). 색을 따르는 의상 조각(상의·하의·소매)이 이 색을 쓴다.</summary>
        public int OutfitColorIndex;
        /// <summary>입은 의상 (자리 10개). 겉모습만 정하고 방어구와 상관없다.</summary>
        public Dollcov.Core.Appearance.Outfit Wear = Dollcov.Core.Appearance.Outfit.Default();
        /// <summary>예전 저장 파일의 머리색·머리 모양·눈 색 번호. 처음 불러올 때 Body 로 옮긴다.</summary>
        public int HairColorIndex;
        public int HairStyleIndex;
        public int EyeColorIndex;
        /// <summary>육체 (머리, 상체, 하체, 피부·체형, 손톱).</summary>
        public Dollcov.Core.Appearance.BodyPreset Body = Dollcov.Core.Appearance.BodyPreset.PlayerDefault();
        /// <summary>육체 저장 칸 3개 (BodyPreset.ToText). 비면 빈 칸.</summary>
        public readonly string[] BodySlots = new string[3];

        public static PlayerProfile CreateNew()
        {
            var p = new PlayerProfile { Money = 60000 };
            p.Loadout.Equip(EquipSlot.Primary2, ItemDatabase.Create("wpn_hg_t1"));
            p.Loadout.Equip(EquipSlot.Melee, ItemDatabase.Create("mel_kitchen"));
            p.Loadout.Equip(EquipSlot.Backpack, ItemDatabase.Create("bag_small"));
            p.Loadout.Pockets.TryAdd(ItemDatabase.Create("ammo_9", 45));
            p.Loadout.Pockets.TryAdd(ItemDatabase.Create("med_bandage"));
            p.Loadout.Pockets.TryAdd(ItemDatabase.Create("med_kit"));

            p.Stash.TryAdd(ItemDatabase.Create("wpn_smg_t2"));
            p.Stash.TryAdd(ItemDatabase.Create("ammo_9", 60));
            p.Stash.TryAdd(ItemDatabase.Create("ammo_9", 60));
            p.Stash.TryAdd(ItemDatabase.Create("arm_body_t1"));
            p.Stash.TryAdd(ItemDatabase.Create("drink_water"));
            p.Stash.TryAdd(ItemDatabase.Create("food_bar"));
            p.Stash.TryAdd(ItemDatabase.Create("key_cache"));
            p.Stash.TryAdd(ItemDatabase.Create("med_bandage"));
            p.Stash.TryAdd(ItemDatabase.Create("med_splint"));
            p.Stash.TryAdd(ItemDatabase.Create("med_painkiller"));
            p.Stash.TryAdd(ItemDatabase.Create("thr_frag"));
            p.Stash.TryAdd(ItemDatabase.Create("mat_cloth", 3));
            QuestLogic.Refresh(p);
            return p;
        }

        /// <summary>파산 방지: 무기가 하나도 없고 돈도 부족하면 구호 물자를 준다.</summary>
        public bool GrantReliefIfBroke()
        {
            // 근접 무기만으로는 출격하기 어려우므로 총이 있는지 본다
            bool hasWeapon = Loadout.HasAnyGun || Stash.Find(i => i.Def.Weapon != null) != null || Loadout.FindCarried(i => i.Def.Weapon != null) != null;
            if (hasWeapon || Money >= 15000) return false;
            // 창고가 가득 찼으면 몸에 지닌다
            var gun = ItemDatabase.Create("wpn_hg_t1");
            if (gun != null && !Stash.TryAdd(gun))
            {
                var slot = Loadout.FreeWeaponSlotFor(gun.Def);
                if (slot.HasValue) Loadout.Equip(slot.Value, gun);
            }
            foreach (var it in new[] { ItemDatabase.Create("ammo_9", 60), ItemDatabase.Create("med_bandage") })
                if (!Stash.TryAdd(it)) Loadout.TryAddCarried(it);
            return true;
        }
    }
}
