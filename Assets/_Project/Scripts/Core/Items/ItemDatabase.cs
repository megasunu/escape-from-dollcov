using System.Collections.Generic;

namespace Dollcov.Core.Items
{
    /// <summary>
    /// 게임에 등장하는 모든 물건의 정의. 이름과 수치는 원작 게임과 무관한 자체 설정이다.
    /// </summary>
    public static class ItemDatabase
    {
        static readonly Dictionary<string, ItemDefinition> s_Items = new Dictionary<string, ItemDefinition>();
        static bool s_Built;

        public static IEnumerable<ItemDefinition> All
        {
            get { EnsureBuilt(); return s_Items.Values; }
        }

        public static ItemDefinition Get(string id)
        {
            EnsureBuilt();
            return s_Items.TryGetValue(id, out var d) ? d : null;
        }

        public static ItemInstance Create(string id, int count = 1)
        {
            var def = Get(id);
            if (def == null) return null;
            var it = new ItemInstance(def, count);
            if (def.Weapon != null) it.LoadedAmmo = def.Weapon.MagazineSize;
            return it;
        }

        static void Add(ItemDefinition d)
        {
            if (d.Weight <= 0f) d.Weight = DefaultWeight(d);
            s_Items[d.Id] = d;
        }

        /// <summary>무게를 따로 적지 않은 물건의 기본 무게.</summary>
        static float DefaultWeight(ItemDefinition d)
        {
            int cells = d.Width * d.Height;
            switch (d.Category)
            {
                case ItemCategory.Ammo:
                    {
                        string cal = d.Ammo?.Caliber;
                        return cal == "12g" ? 0.045f : cal == "762" ? 0.025f : 0.012f;
                    }
                case ItemCategory.Weapon: return 0.7f + cells * 0.45f;
                case ItemCategory.Armor: return d.Armor != null && d.Armor.ArmorClass >= 4 ? 9f : 4.5f;
                case ItemCategory.Helmet: return d.Armor != null && d.Armor.ArmorClass >= 4 ? 2.4f : 1.3f;
                case ItemCategory.Backpack: return 0.6f + cells * 0.1f;
                case ItemCategory.Throwable: return 0.4f;
                case ItemCategory.Attachment: return 0.25f * cells;
                case ItemCategory.Food: return 0.3f * cells;
                case ItemCategory.Medical: return 0.15f * cells;
                default: return 0.3f * cells;
            }
        }

        static void EnsureBuilt()
        {
            if (s_Built) return;
            s_Built = true;

            // ── 탄약 ──────────────────────────────
            Add(new ItemDefinition { Id = "ammo_9", Name = "9밀리 권총탄", ShortName = "9밀리", Category = ItemCategory.Ammo,
                MaxStack = 60, BasePrice = 60, LootWeight = 40, Color = 0xC8A040,
                Description = "권총과 기관단총에 쓰는 흔한 탄.", Ammo = new AmmoStats { Caliber = "9" } });
            Add(new ItemDefinition { Id = "ammo_9_ap", Name = "9밀리 철갑탄", ShortName = "9철갑", Category = ItemCategory.Ammo,
                MaxStack = 60, BasePrice = 160, LootWeight = 10, Color = 0x6080A0, Rarity = ItemRarity.Uncommon,
                Description = "방탄복을 잘 뚫는 9밀리 탄. 위력은 조금 낮다.",
                Ammo = new AmmoStats { Caliber = "9", DamageMul = 0.88f, Penetration = 0.42f } });
            Add(new ItemDefinition { Id = "ammo_556", Name = "5.56밀리 소총탄", ShortName = "5.56", Category = ItemCategory.Ammo,
                MaxStack = 60, BasePrice = 140, LootWeight = 25, Color = 0xB09030, Rarity = ItemRarity.Uncommon,
                Description = "돌격 소총용 탄. 방탄복을 어느 정도 뚫는다.", Ammo = new AmmoStats { Caliber = "556" } });
            Add(new ItemDefinition { Id = "ammo_556_ap", Name = "5.56밀리 철갑탄", ShortName = "5.56철갑", Category = ItemCategory.Ammo,
                MaxStack = 60, BasePrice = 380, LootWeight = 6, Color = 0x5070A0, Rarity = ItemRarity.Rare,
                Description = "정예 인형의 방탄복도 뚫는 소총 철갑탄.",
                Ammo = new AmmoStats { Caliber = "556", DamageMul = 0.92f, Penetration = 0.78f } });
            Add(new ItemDefinition { Id = "ammo_762", Name = "7.62밀리 저격탄", ShortName = "7.62", Category = ItemCategory.Ammo,
                MaxStack = 40, BasePrice = 260, LootWeight = 12, Color = 0xA07820, Rarity = ItemRarity.Rare,
                Description = "지정사수 소총용 고위력 탄.", Ammo = new AmmoStats { Caliber = "762" } });
            Add(new ItemDefinition { Id = "ammo_762_ap", Name = "7.62밀리 철갑탄", ShortName = "7.62철갑", Category = ItemCategory.Ammo,
                MaxStack = 40, BasePrice = 650, LootWeight = 3, Color = 0x405890, Rarity = ItemRarity.Legendary,
                Description = "거의 모든 방어구를 뚫는다.",
                Ammo = new AmmoStats { Caliber = "762", DamageMul = 0.95f, Penetration = 0.92f } });
            Add(new ItemDefinition { Id = "ammo_12g", Name = "12구경 산탄", ShortName = "12구경", Category = ItemCategory.Ammo,
                MaxStack = 20, BasePrice = 90, LootWeight = 25, Color = 0xB03030,
                Description = "가까운 거리에서 위력적인 산탄.", Ammo = new AmmoStats { Caliber = "12g" } });
            Add(new ItemDefinition { Id = "ammo_12g_slug", Name = "12구경 슬러그", ShortName = "슬러그", Category = ItemCategory.Ammo,
                MaxStack = 20, BasePrice = 220, LootWeight = 8, Color = 0x30A030, Rarity = ItemRarity.Uncommon,
                Description = "산탄 대신 큰 탄 한 발. 멀리까지 정확하고 강하다.",
                Ammo = new AmmoStats { Caliber = "12g", Pellets = 1, DamageMul = 5.2f, SpreadMul = 0.3f, Penetration = 0.35f } });

            // ── 무기 ──────────────────────────────
            Add(new ItemDefinition { Id = "wpn_p9", Name = "P9 권총", ShortName = "P9", Category = ItemCategory.Weapon,
                Width = 2, Height = 1, BasePrice = 9000, LootWeight = 14, Color = 0x505860,
                Description = "가볍고 믿을 만한 반자동 권총.",
                Weapon = new WeaponStats { Damage = 26, FireInterval = 0.16f, MagazineSize = 15, ReloadTime = 1.5f,
                    Spread = 2.6f, Range = 45, Automatic = false, Penetration = 0.1f, NoiseRadius = 40, AmmoId = "ammo_9" } });
            Add(new ItemDefinition { Id = "wpn_mk", Name = "MK 기관단총", ShortName = "MK", Category = ItemCategory.Weapon,
                Width = 3, Height = 2, BasePrice = 24000, LootWeight = 8, Color = 0x404850, Rarity = ItemRarity.Uncommon,
                Description = "연사력이 높은 기관단총. 근거리 실내전에 강하다.",
                Weapon = new WeaponStats { Damage = 22, FireInterval = 0.075f, MagazineSize = 30, ReloadTime = 2.1f,
                    Spread = 4.2f, Range = 50, Automatic = true, Penetration = 0.15f, NoiseRadius = 50, AmmoId = "ammo_9" } });
            Add(new ItemDefinition { Id = "wpn_sg", Name = "브루저 산탄총", ShortName = "브루저", Category = ItemCategory.Weapon,
                Width = 4, Height = 1, BasePrice = 21000, LootWeight = 8, Color = 0x5A4030, Rarity = ItemRarity.Uncommon,
                Description = "펌프식 산탄총. 한 방에 산탄 8발이 퍼진다.",
                Weapon = new WeaponStats { Damage = 15, FireInterval = 0.8f, MagazineSize = 6, ReloadTime = 3.0f,
                    Spread = 8.5f, Range = 30, Automatic = false, Pellets = 8, Penetration = 0.05f, NoiseRadius = 60, AmmoId = "ammo_12g" } });
            Add(new ItemDefinition { Id = "wpn_ar", Name = "AR-7 돌격소총", ShortName = "AR-7", Category = ItemCategory.Weapon,
                Width = 4, Height = 2, BasePrice = 52000, LootWeight = 4, Color = 0x3A4038, Rarity = ItemRarity.Rare,
                Description = "균형 잡힌 자동 소총. 관통력이 좋다.",
                Weapon = new WeaponStats { Damage = 36, FireInterval = 0.1f, MagazineSize = 30, ReloadTime = 2.5f,
                    Spread = 2.2f, Range = 80, Automatic = true, Penetration = 0.45f, NoiseRadius = 70, AmmoId = "ammo_556" } });
            Add(new ItemDefinition { Id = "wpn_dmr", Name = "롱보우 지정사수소총", ShortName = "롱보우", Category = ItemCategory.Weapon,
                Width = 5, Height = 1, BasePrice = 78000, LootWeight = 2, Color = 0x30362E, Rarity = ItemRarity.Legendary,
                Description = "멀리 있는 적을 한두 발로 쓰러뜨리는 반자동 소총.",
                Weapon = new WeaponStats { Damage = 72, FireInterval = 0.38f, MagazineSize = 10, ReloadTime = 2.8f,
                    Spread = 0.6f, Range = 110, Automatic = false, Penetration = 0.65f, NoiseRadius = 85, AmmoId = "ammo_762" } });
            Add(new ItemDefinition { Id = "wpn_mp", Name = "스팅어 기관권총", ShortName = "스팅어", Category = ItemCategory.Weapon,
                Width = 2, Height = 1, BasePrice = 16000, LootWeight = 9, Color = 0x484C58, Rarity = ItemRarity.Uncommon,
                Description = "권총만 한 크기에 자동 사격이 된다. 빠르지만 많이 튄다.",
                Weapon = new WeaponStats { Damage = 20, FireInterval = 0.06f, MagazineSize = 20, ReloadTime = 1.7f,
                    Spread = 4.8f, Range = 35, Automatic = true, Penetration = 0.1f, NoiseRadius = 45, AmmoId = "ammo_9" } });
            Add(new ItemDefinition { Id = "wpn_carbine", Name = "K-5 카빈", ShortName = "K-5", Category = ItemCategory.Weapon,
                Width = 3, Height = 2, BasePrice = 38000, LootWeight = 6, Color = 0x46483E, Rarity = ItemRarity.Uncommon,
                Description = "짧고 가벼운 자동 소총. 돌격소총보다 덜 정확하지만 다루기 쉽다.",
                Weapon = new WeaponStats { Damage = 32, FireInterval = 0.09f, MagazineSize = 30, ReloadTime = 2.2f,
                    Spread = 2.9f, Range = 65, Automatic = true, Penetration = 0.4f, NoiseRadius = 65, AmmoId = "ammo_556" } });
            Add(new ItemDefinition { Id = "wpn_bolt", Name = "사냥꾼 볼트액션", ShortName = "사냥꾼", Category = ItemCategory.Weapon,
                Width = 5, Height = 1, BasePrice = 64000, LootWeight = 3, Color = 0x5A4430, Rarity = ItemRarity.Rare,
                Description = "한 발씩 장전하는 저격총. 느리지만 한 방이 매우 강하다.",
                Weapon = new WeaponStats { Damage = 115, FireInterval = 1.2f, MagazineSize = 5, ReloadTime = 3.4f,
                    Spread = 0.35f, Range = 130, Automatic = false, Penetration = 0.75f, NoiseRadius = 90, AmmoId = "ammo_762" } });
            Add(new ItemDefinition { Id = "wpn_lmg", Name = "망치 경기관총", ShortName = "망치", Category = ItemCategory.Weapon,
                Width = 5, Height = 2, BasePrice = 96000, LootWeight = 1, Color = 0x2E302C, Rarity = ItemRarity.Legendary, Weight = 9f,
                Description = "탄창 75발의 경기관총. 무겁고 재장전이 느리지만 쉬지 않고 쏟아붓는다.",
                Weapon = new WeaponStats { Damage = 34, FireInterval = 0.085f, MagazineSize = 75, ReloadTime = 5.5f,
                    Spread = 3.4f, Range = 75, Automatic = true, Penetration = 0.45f, NoiseRadius = 85, AmmoId = "ammo_556" } });

            // ── 의료품 ────────────────────────────
            Add(new ItemDefinition { Id = "med_bandage", Name = "붕대", ShortName = "붕대", Category = ItemCategory.Medical,
                BasePrice = 1200, LootWeight = 30, Color = 0xE8E8E0,
                Description = "가벼운 출혈을 멈춘다.",
                Medical = new MedicalStats { StopsLightBleeding = true, UseTime = 2.5f, Uses = 1 } });
            Add(new ItemDefinition { Id = "med_tourniquet", Name = "지혈대", ShortName = "지혈대", Category = ItemCategory.Medical,
                BasePrice = 3500, LootWeight = 14, Color = 0x303030, Rarity = ItemRarity.Uncommon,
                Description = "심한 출혈을 멈춘다.",
                Medical = new MedicalStats { StopsHeavyBleeding = true, StopsLightBleeding = true, UseTime = 3f, Uses = 1 } });
            Add(new ItemDefinition { Id = "med_splint", Name = "부목", ShortName = "부목", Category = ItemCategory.Medical,
                BasePrice = 2800, LootWeight = 14, Color = 0xC09060,
                Description = "골절을 고정한다.",
                Medical = new MedicalStats { FixesFracture = true, UseTime = 4f, Uses = 1 } });
            Add(new ItemDefinition { Id = "med_kit", Name = "구급상자", ShortName = "구급", Category = ItemCategory.Medical,
                Width = 1, Height = 2, BasePrice = 9500, LootWeight = 10, Color = 0xD03030, Rarity = ItemRarity.Uncommon,
                Description = "체력을 회복하고 가벼운 출혈을 멈춘다. 치료량 300.",
                Medical = new MedicalStats { HealPool = 300, HealPerSecond = 35, StopsLightBleeding = true, UseTime = 3f } });
            Add(new ItemDefinition { Id = "med_surgery", Name = "야전 수술 도구", ShortName = "수술", Category = ItemCategory.Medical,
                Width = 2, Height = 1, BasePrice = 28000, LootWeight = 3, Color = 0x3070A0, Rarity = ItemRarity.Rare,
                Description = "파괴된 부위를 되살린다. 2회 사용.",
                Medical = new MedicalStats { HealPool = 0, RestoresDestroyed = true, UseTime = 8f, Uses = 2 } });
            Add(new ItemDefinition { Id = "med_painkiller", Name = "진통제", ShortName = "진통제", Category = ItemCategory.Medical,
                BasePrice = 4200, LootWeight = 14, Color = 0x40A060,
                Description = "90초 동안 골절과 부위 파괴로 인한 불이익을 무시한다.",
                Medical = new MedicalStats { PainkillerDuration = 90, UseTime = 1.5f, Uses = 4 } });

            // ── 방어구 ────────────────────────────
            Add(new ItemDefinition { Id = "arm_light", Name = "경량 방탄조끼", ShortName = "경량조끼", Category = ItemCategory.Armor,
                Width = 3, Height = 3, BasePrice = 18000, LootWeight = 6, Color = 0x5A6A50,
                Description = "가슴과 배를 보호한다. 방호 2등급.",
                Armor = new ArmorStats { ArmorClass = 2, MaxDurability = 45 } });
            Add(new ItemDefinition { Id = "arm_tactical", Name = "전술 방탄복", ShortName = "전술복", Category = ItemCategory.Armor,
                Width = 3, Height = 3, BasePrice = 46000, LootWeight = 3, Color = 0x3A4A3A, Rarity = ItemRarity.Rare,
                Description = "가슴과 배를 보호한다. 방호 4등급.",
                Armor = new ArmorStats { ArmorClass = 4, MaxDurability = 65 } });
            Add(new ItemDefinition { Id = "arm_heavy", Name = "중장 방탄복", ShortName = "중장복", Category = ItemCategory.Armor,
                Width = 3, Height = 3, BasePrice = 88000, LootWeight = 1, Color = 0x2A322C, Rarity = ItemRarity.Legendary, Weight = 13f,
                Description = "가슴과 배를 단단히 보호한다. 방호 5등급. 매우 무겁다.",
                Armor = new ArmorStats { ArmorClass = 5, MaxDurability = 85 } });

            Add(new ItemDefinition { Id = "hel_light", Name = "경량 방탄모", ShortName = "경량모", Category = ItemCategory.Helmet,
                Width = 2, Height = 2, BasePrice = 12000, LootWeight = 6, Color = 0x4A5040, ProtectsHead = true,
                Description = "머리를 보호한다. 방호 2등급.",
                Armor = new ArmorStats { ArmorClass = 2, MaxDurability = 25 } });
            Add(new ItemDefinition { Id = "hel_heavy", Name = "중장 방탄모", ShortName = "중장모", Category = ItemCategory.Helmet,
                Width = 2, Height = 2, BasePrice = 34000, LootWeight = 2, Color = 0x2E3430, Rarity = ItemRarity.Rare, ProtectsHead = true,
                Description = "머리를 단단히 보호한다. 방호 4등급.",
                Armor = new ArmorStats { ArmorClass = 4, MaxDurability = 40 } });

            Add(new ItemDefinition { Id = "val_crown", Name = "인형사의 왕관", ShortName = "왕관", Category = ItemCategory.Valuable,
                Width = 2, Height = 2, BasePrice = 180000, LootWeight = 0, Color = 0xE8C040, Rarity = ItemRarity.Legendary,
                Description = "우두머리 인형사가 쓰고 있던 왕관. 아주 비싸게 팔린다." });

            Add(new ItemDefinition { Id = "key_cache", Name = "보급고 열쇠", ShortName = "열쇠", Category = ItemCategory.Key,
                BasePrice = 25000, LootWeight = 3, Color = 0xD0B060, Rarity = ItemRarity.Rare, Weight = 0.05f,
                Description = "지역 어딘가의 잠긴 보급고를 연다. 한 번 쓰면 부러진다. 보급고는 지도(M)에 노란 점으로 보인다." });

            // ── 음식 · 음료 ──────────────────────
            Add(new ItemDefinition { Id = "food_bar", Name = "에너지 바", ShortName = "에너지바", Category = ItemCategory.Food,
                BasePrice = 1800, LootWeight = 22, Color = 0xC89040,
                Description = "기력 25 회복. 빨리 먹을 수 있다.",
                Medical = new MedicalStats { Energy = 25, Hydration = -4, UseTime = 2f } });
            Add(new ItemDefinition { Id = "food_can", Name = "고기 통조림", ShortName = "통조림", Category = ItemCategory.Food,
                BasePrice = 3200, LootWeight = 14, Color = 0x9A6A50,
                Description = "기력 55 회복.",
                Medical = new MedicalStats { Energy = 55, Hydration = -6, UseTime = 4.5f } });
            Add(new ItemDefinition { Id = "drink_water", Name = "생수", ShortName = "생수", Category = ItemCategory.Food,
                Height = 2, BasePrice = 2400, LootWeight = 20, Color = 0x6AA8D8,
                Description = "수분 60 회복. 두 번 나눠 마신다.",
                Medical = new MedicalStats { Hydration = 30, UseTime = 2.5f, Uses = 2 } });
            Add(new ItemDefinition { Id = "drink_soda", Name = "탄산 음료", ShortName = "음료", Category = ItemCategory.Food,
                BasePrice = 2000, LootWeight = 16, Color = 0xD84848,
                Description = "수분 25, 기력 10 회복.",
                Medical = new MedicalStats { Hydration = 25, Energy = 10, UseTime = 2f } });

            // ── 부착물 ────────────────────────────
            Add(new ItemDefinition { Id = "att_suppressor", Name = "소음기", ShortName = "소음기", Category = ItemCategory.Attachment,
                Width = 2, Height = 1, BasePrice = 16000, LootWeight = 6, Color = 0x303034, Rarity = ItemRarity.Uncommon,
                Description = "총소리가 들리는 거리를 크게 줄인다. 위력 약간 감소. 총에 끌어다 놓으면 장착.",
                Attachment = new AttachmentStats { Slot = AttachmentSlot.Muzzle, NoiseMul = 0.35f, DamageMul = 0.94f, RangeMul = 0.95f } });
            Add(new ItemDefinition { Id = "att_comp", Name = "반동 제어기", ShortName = "제어기", Category = ItemCategory.Attachment,
                BasePrice = 8000, LootWeight = 8, Color = 0x404048,
                Description = "탄 퍼짐을 줄인다. 총구 부착물.",
                Attachment = new AttachmentStats { Slot = AttachmentSlot.Muzzle, SpreadMul = 0.85f, NoiseMul = 1.1f } });
            Add(new ItemDefinition { Id = "att_dot", Name = "점 조준기", ShortName = "점조준", Category = ItemCategory.Attachment,
                BasePrice = 9000, LootWeight = 8, Color = 0x283038,
                Description = "탄 퍼짐을 줄인다. 조준기.",
                Attachment = new AttachmentStats { Slot = AttachmentSlot.Optic, SpreadMul = 0.82f } });
            Add(new ItemDefinition { Id = "att_scope", Name = "배율 조준경", ShortName = "조준경", Category = ItemCategory.Attachment,
                Width = 2, Height = 1, BasePrice = 22000, LootWeight = 4, Color = 0x202830, Rarity = ItemRarity.Rare,
                Description = "멀리 정확하게 쏜다. 조준기.",
                Attachment = new AttachmentStats { Slot = AttachmentSlot.Optic, SpreadMul = 0.65f, RangeMul = 1.3f } });
            Add(new ItemDefinition { Id = "att_mag", Name = "확장 탄창", ShortName = "확장탄창", Category = ItemCategory.Attachment,
                Width = 1, Height = 2, BasePrice = 12000, LootWeight = 6, Color = 0x3A3A30, Rarity = ItemRarity.Uncommon,
                Description = "탄창이 1.5배 커지지만 재장전이 느려진다.",
                Attachment = new AttachmentStats { Slot = AttachmentSlot.Magazine, MagazineMul = 1.5f, ReloadMul = 1.15f } });

            // ── 투척 ──────────────────────────────
            Add(new ItemDefinition { Id = "thr_frag", Name = "파편 수류탄", ShortName = "수류탄", Category = ItemCategory.Throwable, MaxStack = 3,
                BasePrice = 5500, LootWeight = 12, Color = 0x4A5A30, Rarity = ItemRarity.Uncommon,
                Description = "G 키를 누른 채 1번(또는 휠)으로 고르고, G 키로 손에 든 뒤 좌클릭으로 던진다 (우클릭으로 조준). 2.6초 뒤 폭발.",
                Throwable = new ThrowableStats { Damage = 130, Radius = 6.5f, Fuse = 2.6f, ThrowRange = 18f } });
            Add(new ItemDefinition { Id = "thr_smoke", Name = "연막탄", ShortName = "연막탄", Category = ItemCategory.Throwable, MaxStack = 3,
                BasePrice = 3800, LootWeight = 9, Color = 0x707878, Rarity = ItemRarity.Uncommon,
                Description = "G 키를 누른 채 2번(또는 휠)으로 고르고, G 키로 손에 든 뒤 좌클릭으로 던진다 (우클릭으로 조준). 25초 동안 짙은 연기가 시야를 가린다. 적은 연기 너머를 보지 못한다.",
                Throwable = new ThrowableStats { Damage = 0, Radius = 5f, Fuse = 1.5f, ThrowRange = 20f, Smoke = true, SmokeDuration = 25f } });
            Add(new ItemDefinition { Id = "thr_flash", Name = "섬광탄", ShortName = "섬광탄", Category = ItemCategory.Throwable, MaxStack = 3,
                BasePrice = 4600, LootWeight = 7, Color = 0xC8C8B0, Rarity = ItemRarity.Uncommon,
                Description = "G 키를 누른 채 3번(또는 휠)으로 고르고, G 키로 손에 든 뒤 좌클릭으로 던진다 (우클릭으로 조준). 1.8초 뒤 터지며 12미터 안에서 바라보던 적을 몇 초 동안 눈멀게 한다. 자신도 조심.",
                Throwable = new ThrowableStats { Damage = 0, Radius = 12f, Fuse = 1.8f, ThrowRange = 18f, Flash = true } });

            // ── 배낭 ──────────────────────────────
            Add(new ItemDefinition { Id = "bag_small", Name = "소형 배낭", ShortName = "소형배낭", Category = ItemCategory.Backpack,
                Width = 3, Height = 3, BasePrice = 7000, LootWeight = 6, Color = 0x6A5A40,
                Description = "4×4 칸.",
                Backpack = new BackpackStats { GridWidth = 4, GridHeight = 4 } });
            Add(new ItemDefinition { Id = "bag_tactical", Name = "전술 배낭", ShortName = "전술배낭", Category = ItemCategory.Backpack,
                Width = 4, Height = 4, BasePrice = 26000, LootWeight = 3, Color = 0x4A5A3A, Rarity = ItemRarity.Uncommon,
                Description = "5×6 칸.",
                Backpack = new BackpackStats { GridWidth = 5, GridHeight = 6 } });

            // ── 귀중품과 재료 ─────────────────────
            Add(new ItemDefinition { Id = "val_dollhead", Name = "도자기 인형 머리", ShortName = "인형머리", Category = ItemCategory.Valuable,
                BasePrice = 4500, LootWeight = 26, Color = 0xF0E0D8,
                Description = "돌코프 공장에서 만들던 인형의 머리. 수집가들이 찾는다." });
            Add(new ItemDefinition { Id = "val_music_box", Name = "태엽 오르골", ShortName = "오르골", Category = ItemCategory.Valuable,
                Width = 2, Height = 1, BasePrice = 14000, LootWeight = 12, Color = 0xB08060, Rarity = ItemRarity.Uncommon,
                Description = "아직 노래가 나온다." });
            Add(new ItemDefinition { Id = "val_gold_chain", Name = "금목걸이", ShortName = "금목걸이", Category = ItemCategory.Valuable,
                BasePrice = 21000, LootWeight = 8, Color = 0xE0C040, Rarity = ItemRarity.Rare,
                Description = "작지만 비싸다." });
            Add(new ItemDefinition { Id = "val_core", Name = "인형 동력 핵", ShortName = "동력핵", Category = ItemCategory.Valuable,
                Width = 1, Height = 1, BasePrice = 65000, LootWeight = 2, Color = 0x60D0F0, Rarity = ItemRarity.Legendary,
                Description = "움직이는 인형의 심장. 엄청난 값에 팔린다." });
            Add(new ItemDefinition { Id = "val_gpu", Name = "연산 기판", ShortName = "기판", Category = ItemCategory.Valuable,
                Width = 2, Height = 1, BasePrice = 42000, LootWeight = 4, Color = 0x309050, Rarity = ItemRarity.Rare,
                Description = "고성능 연산 장치." });
            Add(new ItemDefinition { Id = "val_camera", Name = "필름 사진기", ShortName = "사진기", Category = ItemCategory.Valuable,
                Width = 2, Height = 1, BasePrice = 15000, LootWeight = 8, Color = 0x303030, Rarity = ItemRarity.Uncommon,
                Description = "오래된 필름 사진기. 수집가들이 찾는다." });
            Add(new ItemDefinition { Id = "val_dress", Name = "수제 인형 드레스", ShortName = "드레스", Category = ItemCategory.Valuable,
                Width = 1, Height = 2, BasePrice = 22000, LootWeight = 6, Color = 0xD080A0, Rarity = ItemRarity.Uncommon,
                Description = "레이스로 장식된 작은 드레스. 손바느질 솜씨가 훌륭하다." });
            Add(new ItemDefinition { Id = "val_eye", Name = "유리 눈동자 상자", ShortName = "유리눈", Category = ItemCategory.Valuable,
                BasePrice = 9000, LootWeight = 12, Color = 0x60A0E0,
                Description = "인형용 유리 눈동자가 가득 든 작은 상자." });
            Add(new ItemDefinition { Id = "mat_bolts", Name = "볼트 묶음", ShortName = "볼트", Category = ItemCategory.Material,
                MaxStack = 5, BasePrice = 900, LootWeight = 30, Color = 0x909090,
                Description = "흔한 부품." });
            Add(new ItemDefinition { Id = "mat_wire", Name = "구리 전선", ShortName = "전선", Category = ItemCategory.Material,
                MaxStack = 5, BasePrice = 1500, LootWeight = 26, Color = 0xC07040,
                Description = "흔한 재료." });
            Add(new ItemDefinition { Id = "mat_battery", Name = "축전지", ShortName = "축전지", Category = ItemCategory.Material,
                Width = 1, Height = 2, BasePrice = 6500, LootWeight = 14, Color = 0x404040, Rarity = ItemRarity.Uncommon,
                Description = "아직 충전되어 있다." });
            Add(new ItemDefinition { Id = "mat_fuel", Name = "연료통", ShortName = "연료", Category = ItemCategory.Material,
                Width = 2, Height = 2, BasePrice = 11000, LootWeight = 8, Color = 0xA02020, Rarity = ItemRarity.Uncommon,
                Description = "무겁지만 값어치가 있다." });
            Add(new ItemDefinition { Id = "mat_powder", Name = "화약 봉지", ShortName = "화약", Category = ItemCategory.Material,
                MaxStack = 5, BasePrice = 2200, LootWeight = 18, Color = 0x505050,
                Description = "탄과 수류탄 제작 재료." });
            Add(new ItemDefinition { Id = "mat_cloth", Name = "깨끗한 천", ShortName = "천", Category = ItemCategory.Material,
                MaxStack = 5, BasePrice = 700, LootWeight = 24, Color = 0xE0D8C8,
                Description = "붕대 제작 재료." });
            Add(new ItemDefinition { Id = "mat_chem", Name = "약품 병", ShortName = "약품", Category = ItemCategory.Material,
                BasePrice = 4800, LootWeight = 12, Color = 0x50A0A0, Rarity = ItemRarity.Uncommon,
                Description = "의료품 제작 재료." });
            Add(new ItemDefinition { Id = "mat_joint", Name = "인형 관절 부품", ShortName = "관절", Category = ItemCategory.Material,
                MaxStack = 3, BasePrice = 3200, LootWeight = 20, Color = 0xD8C8C0,
                Description = "정밀하게 깎은 구체 관절." });
        }
    }
}
