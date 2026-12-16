using Dollcov.Core.Items;

namespace Dollcov.Data
{
    /// <summary>
    /// 기본 물건 목록. 이름과 수치는 자체 설정이다.
    /// 모드는 같은 이름표(Id)로 다시 등록하거나 수치만 바꿔 덮어쓸 수 있다.
    /// </summary>
    public static class BaseItems
    {
        static void R(ItemDefinition d) => ItemDatabase.Register(d);

        public static void Register()
        {
            // ── 탄약 ──────────────────────────────
            R(new ItemDefinition { Id = "ammo_9", Name = "9밀리 권총탄", ShortName = "9밀리", Category = ItemCategory.Ammo,
                MaxStack = 60, BasePrice = 60, LootWeight = 40, Color = 0xC8A040,
                Description = "권총과 기관단총에 쓰는 흔한 탄.", Ammo = new AmmoStats { Caliber = "9" } });
            R(new ItemDefinition { Id = "ammo_9_ap", Name = "9밀리 철갑탄", ShortName = "9철갑", Category = ItemCategory.Ammo,
                MaxStack = 60, BasePrice = 160, LootWeight = 10, Color = 0x6080A0, Tier = ItemTier.T2,
                Description = "방탄복을 잘 뚫는 9밀리 탄. 위력은 조금 낮다.",
                Ammo = new AmmoStats { Caliber = "9", DamageMul = 0.88f, Penetration = 0.42f } });
            R(new ItemDefinition { Id = "ammo_556", Name = "5.56밀리 소총탄", ShortName = "5.56", Category = ItemCategory.Ammo,
                MaxStack = 60, BasePrice = 140, LootWeight = 25, Color = 0xB09030, Tier = ItemTier.T2,
                Description = "돌격 소총용 탄. 방탄복을 어느 정도 뚫는다.", Ammo = new AmmoStats { Caliber = "556" } });
            R(new ItemDefinition { Id = "ammo_556_ap", Name = "5.56밀리 철갑탄", ShortName = "5.56철갑", Category = ItemCategory.Ammo,
                MaxStack = 60, BasePrice = 380, LootWeight = 6, Color = 0x5070A0, Tier = ItemTier.T3,
                Description = "정예 인형의 방탄복도 뚫는 소총 철갑탄.",
                Ammo = new AmmoStats { Caliber = "556", DamageMul = 0.92f, Penetration = 0.78f } });
            R(new ItemDefinition { Id = "ammo_762", Name = "7.62밀리 저격탄", ShortName = "7.62", Category = ItemCategory.Ammo,
                MaxStack = 40, BasePrice = 260, LootWeight = 12, Color = 0xA07820, Tier = ItemTier.T2,
                Description = "지정사수 소총용 고위력 탄.", Ammo = new AmmoStats { Caliber = "762" } });
            R(new ItemDefinition { Id = "ammo_762_ap", Name = "7.62밀리 철갑탄", ShortName = "7.62철갑", Category = ItemCategory.Ammo,
                MaxStack = 40, BasePrice = 650, LootWeight = 3, Color = 0x405890, Tier = ItemTier.T3,
                Description = "거의 모든 방어구를 뚫는다.",
                Ammo = new AmmoStats { Caliber = "762", DamageMul = 0.95f, Penetration = 0.92f } });
            R(new ItemDefinition { Id = "ammo_12g", Name = "12구경 산탄", ShortName = "12구경", Category = ItemCategory.Ammo,
                MaxStack = 20, BasePrice = 90, LootWeight = 25, Color = 0xB03030,
                Description = "가까운 거리에서 위력적인 산탄.", Ammo = new AmmoStats { Caliber = "12g" } });
            R(new ItemDefinition { Id = "ammo_12g_slug", Name = "12구경 슬러그", ShortName = "슬러그", Category = ItemCategory.Ammo,
                MaxStack = 20, BasePrice = 220, LootWeight = 8, Color = 0x30A030, Tier = ItemTier.T2,
                Description = "산탄 대신 큰 탄 한 발. 멀리까지 정확하고 강하다.",
                Ammo = new AmmoStats { Caliber = "12g", Pellets = 1, DamageMul = 5.2f, SpreadMul = 0.3f, Penetration = 0.35f } });

            // ── 무기 (분류·등급별, 이름은 임시) ──────
            // 주무기·보조무기(Role)와 총검 자리(BayonetMount)는 분류가 아니라 총마다 정한다.
            // 총검 자리는 정하지 않으면 주무기 총에만 있다 (예외 총은 BayonetMount = true/false 로 따로 켜고 끈다).
            R(new ItemDefinition { Id = "wpn_hg_t1", Name = "1T권총", ShortName = "1T권총", Category = ItemCategory.Weapon,
                Width = 2, Height = 1, BasePrice = 6000, LootWeight = 16, Color = 0x5A5E64,
                Description = "값싼 반자동 권총. 위력과 탄창이 작지만 어디서나 구한다.",
                Weapon = new WeaponStats { Role = WeaponRole.Secondary, Class = WeaponClass.HG, Damage = 24, FireInterval = 0.18f, MagazineSize = 12, ReloadTime = 1.6f,
                    Spread = 3, Range = 40, Automatic = false, Penetration = 0.08f, NoiseRadius = 40, AmmoId = "ammo_9" } });
            R(new ItemDefinition { Id = "wpn_hg_t2", Name = "2T권총", ShortName = "2T권총", Category = ItemCategory.Weapon,
                Width = 2, Height = 1, BasePrice = 12000, LootWeight = 9, Color = 0x4A5260, Tier = ItemTier.T2,
                Description = "손질이 잘 된 반자동 권총. 정확하고 재장전이 빠르다.",
                Weapon = new WeaponStats { Role = WeaponRole.Secondary, Class = WeaponClass.HG, Damage = 28, FireInterval = 0.15f, MagazineSize = 15, ReloadTime = 1.45f,
                    Spread = 2.4f, Range = 47, Automatic = false, Penetration = 0.12f, NoiseRadius = 38, AmmoId = "ammo_9" } });
            R(new ItemDefinition { Id = "wpn_hg_t3", Name = "3T권총", ShortName = "3T권총", Category = ItemCategory.Weapon,
                Width = 2, Height = 1, BasePrice = 20000, LootWeight = 4, Color = 0x3A4458, Tier = ItemTier.T3,
                Description = "고급 반자동 권총. 권총 가운데 가장 정확하고 관통력도 낫다.",
                Weapon = new WeaponStats { Role = WeaponRole.Secondary, Class = WeaponClass.HG, Damage = 33, FireInterval = 0.14f, MagazineSize = 17, ReloadTime = 1.3f,
                    Spread = 1.9f, Range = 52, Automatic = false, Penetration = 0.18f, NoiseRadius = 36, AmmoId = "ammo_9" } });
            R(new ItemDefinition { Id = "wpn_smg_t1", Name = "1T기관단총", ShortName = "1T기관단총", Category = ItemCategory.Weapon,
                Width = 3, Height = 2, BasePrice = 15000, LootWeight = 10, Color = 0x4C5258,
                Description = "막 만든 기관단총. 많이 튀지만 가까이서는 쓸 만하다.",
                Weapon = new WeaponStats { Role = WeaponRole.Secondary, Class = WeaponClass.SMG, Damage = 20, FireInterval = 0.085f, MagazineSize = 25, ReloadTime = 2.3f,
                    Spread = 4.8f, Range = 45, Automatic = true, Penetration = 0.12f, NoiseRadius = 50, AmmoId = "ammo_9" } });
            R(new ItemDefinition { Id = "wpn_smg_t2", Name = "2T기관단총", ShortName = "2T기관단총", Category = ItemCategory.Weapon,
                Width = 3, Height = 2, BasePrice = 26000, LootWeight = 6, Color = 0x40485A, Tier = ItemTier.T2,
                Description = "연사가 빠른 기관단총. 실내 근접전에 강하다.",
                Weapon = new WeaponStats { Role = WeaponRole.Secondary, Class = WeaponClass.SMG, Damage = 23, FireInterval = 0.072f, MagazineSize = 30, ReloadTime = 2,
                    Spread = 4, Range = 52, Automatic = true, Penetration = 0.17f, NoiseRadius = 48, AmmoId = "ammo_9" } });
            R(new ItemDefinition { Id = "wpn_smg_t3", Name = "3T기관단총", ShortName = "3T기관단총", Category = ItemCategory.Weapon,
                Width = 3, Height = 2, BasePrice = 40000, LootWeight = 3, Color = 0x343E58, Tier = ItemTier.T3,
                Description = "정교한 기관단총. 빠른 연사에도 탄이 잘 모인다.",
                Weapon = new WeaponStats { Role = WeaponRole.Primary, Class = WeaponClass.SMG, Damage = 26, FireInterval = 0.065f, MagazineSize = 35, ReloadTime = 1.8f,
                    Spread = 3.3f, Range = 58, Automatic = true, Penetration = 0.22f, NoiseRadius = 45, AmmoId = "ammo_9" } });
            R(new ItemDefinition { Id = "wpn_mg_t1", Name = "1T기관총", ShortName = "1T기관총", Category = ItemCategory.Weapon,
                Width = 5, Height = 2, BasePrice = 60000, LootWeight = 3, Color = 0x3A3C36, Weight = 8.5f,
                Description = "낡은 경기관총. 무겁고 재장전이 매우 느리지만 오래 쏜다.",
                Weapon = new WeaponStats { Role = WeaponRole.Primary, Class = WeaponClass.MG, Damage = 30, FireInterval = 0.095f, MagazineSize = 60, ReloadTime = 6,
                    Spread = 4, Range = 68, Automatic = true, Penetration = 0.38f, NoiseRadius = 88, AmmoId = "ammo_556" } });
            R(new ItemDefinition { Id = "wpn_mg_t2", Name = "2T기관총", ShortName = "2T기관총", Category = ItemCategory.Weapon,
                Width = 5, Height = 2, BasePrice = 90000, LootWeight = 2, Color = 0x30322C, Tier = ItemTier.T2, Weight = 9f,
                Description = "믿을 만한 경기관총. 큰 탄통으로 적을 묶어 둔다.",
                Weapon = new WeaponStats { Role = WeaponRole.Primary, Class = WeaponClass.MG, Damage = 34, FireInterval = 0.085f, MagazineSize = 75, ReloadTime = 5.5f,
                    Spread = 3.4f, Range = 76, Automatic = true, Penetration = 0.45f, NoiseRadius = 86, AmmoId = "ammo_556" } });
            R(new ItemDefinition { Id = "wpn_mg_t3", Name = "3T기관총", ShortName = "3T기관총", Category = ItemCategory.Weapon,
                Width = 5, Height = 2, BasePrice = 130000, LootWeight = 1, Color = 0x26281F, Tier = ItemTier.T3, Weight = 10f,
                Description = "탄통 100발의 기관총. 쉬지 않고 쏟아붓는다.",
                Weapon = new WeaponStats { Role = WeaponRole.Primary, Class = WeaponClass.MG, Damage = 38, FireInterval = 0.075f, MagazineSize = 100, ReloadTime = 5,
                    Spread = 2.8f, Range = 85, Automatic = true, Penetration = 0.52f, NoiseRadius = 85, AmmoId = "ammo_556" } });
            R(new ItemDefinition { Id = "wpn_ar_t1", Name = "1T돌격소총", ShortName = "1T돌격소총", Category = ItemCategory.Weapon,
                Width = 4, Height = 2, BasePrice = 36000, LootWeight = 6, Color = 0x464A40,
                Description = "흔한 자동 소총. 거칠지만 방탄복을 어느 정도 뚫는다.",
                Weapon = new WeaponStats { Role = WeaponRole.Primary, Class = WeaponClass.AR, Damage = 32, FireInterval = 0.11f, MagazineSize = 30, ReloadTime = 2.7f,
                    Spread = 2.8f, Range = 70, Automatic = true, Penetration = 0.38f, NoiseRadius = 72, AmmoId = "ammo_556" } });
            R(new ItemDefinition { Id = "wpn_ar_t2", Name = "2T돌격소총", ShortName = "2T돌격소총", Category = ItemCategory.Weapon,
                Width = 4, Height = 2, BasePrice = 54000, LootWeight = 4, Color = 0x3A4036, Tier = ItemTier.T2,
                Description = "균형 잡힌 돌격소총. 거리와 연사를 고루 갖췄다.",
                Weapon = new WeaponStats { Role = WeaponRole.Primary, Class = WeaponClass.AR, Damage = 36, FireInterval = 0.095f, MagazineSize = 30, ReloadTime = 2.4f,
                    Spread = 2.1f, Range = 82, Automatic = true, Penetration = 0.46f, NoiseRadius = 70, AmmoId = "ammo_556" } });
            R(new ItemDefinition { Id = "wpn_ar_t3", Name = "3T돌격소총", ShortName = "3T돌격소총", Category = ItemCategory.Weapon,
                Width = 4, Height = 2, BasePrice = 80000, LootWeight = 2, Color = 0x2E362C, Tier = ItemTier.T3,
                Description = "최고급 돌격소총. 정확하고 관통력이 뛰어나다.",
                Weapon = new WeaponStats { Role = WeaponRole.Primary, Class = WeaponClass.AR, Damage = 40, FireInterval = 0.085f, MagazineSize = 35, ReloadTime = 2.2f,
                    Spread = 1.6f, Range = 92, Automatic = true, Penetration = 0.55f, NoiseRadius = 68, AmmoId = "ammo_556" } });
            R(new ItemDefinition { Id = "wpn_rf_t1", Name = "1T소총", ShortName = "1T소총", Category = ItemCategory.Weapon,
                Width = 4, Height = 2, BasePrice = 42000, LootWeight = 5, Color = 0x5A4A36,
                Description = "7.62밀리 반자동 소총. 한 발이 돌격소총보다 훨씬 세다.",
                Weapon = new WeaponStats { Role = WeaponRole.Primary, Class = WeaponClass.RF, Damage = 48, FireInterval = 0.2f, MagazineSize = 10, ReloadTime = 2.9f,
                    Spread = 1.8f, Range = 95, Automatic = false, Penetration = 0.55f, NoiseRadius = 82, AmmoId = "ammo_762" } });
            R(new ItemDefinition { Id = "wpn_rf_t2", Name = "2T소총", ShortName = "2T소총", Category = ItemCategory.Weapon,
                Width = 4, Height = 2, BasePrice = 62000, LootWeight = 3, Color = 0x4E4230, Tier = ItemTier.T2,
                Description = "7.62밀리 자동 소총. 반동이 크지만 연사로도 강하다.",
                Weapon = new WeaponStats { Role = WeaponRole.Primary, Class = WeaponClass.RF, Damage = 52, FireInterval = 0.13f, MagazineSize = 20, ReloadTime = 2.8f,
                    Spread = 2.6f, Range = 100, Automatic = true, Penetration = 0.6f, NoiseRadius = 82, AmmoId = "ammo_762" } });
            R(new ItemDefinition { Id = "wpn_rf_t3", Name = "3T소총", ShortName = "3T소총", Category = ItemCategory.Weapon,
                Width = 4, Height = 2, BasePrice = 88000, LootWeight = 1, Color = 0x42382A, Tier = ItemTier.T3,
                Description = "최고급 7.62밀리 전투 소총. 멀리서도 연사로 방탄복을 뚫는다.",
                Weapon = new WeaponStats { Role = WeaponRole.Primary, Class = WeaponClass.RF, Damage = 56, FireInterval = 0.115f, MagazineSize = 25, ReloadTime = 2.6f,
                    Spread = 2.1f, Range = 108, Automatic = true, Penetration = 0.68f, NoiseRadius = 80, AmmoId = "ammo_762" } });
            R(new ItemDefinition { Id = "wpn_sr_t1", Name = "1T저격소총", ShortName = "1T저격소총", Category = ItemCategory.Weapon,
                Width = 5, Height = 1, BasePrice = 45000, LootWeight = 4, Color = 0x5E4A34,
                Description = "한 발씩 장전하는 저격소총. 느리지만 한 방이 매우 강하다.",
                Weapon = new WeaponStats { Role = WeaponRole.Primary, Class = WeaponClass.SR, Damage = 100, FireInterval = 1.35f, MagazineSize = 5, ReloadTime = 3.6f,
                    Spread = 0.45f, Range = 120, Automatic = false, Penetration = 0.7f, NoiseRadius = 92, AmmoId = "ammo_762" } });
            R(new ItemDefinition { Id = "wpn_sr_t2", Name = "2T저격소총", ShortName = "2T저격소총", Category = ItemCategory.Weapon,
                Width = 5, Height = 1, BasePrice = 68000, LootWeight = 2, Color = 0x52402E, Tier = ItemTier.T2,
                Description = "정밀한 저격소총. 먼 적도 한 발로 쓰러뜨린다.",
                Weapon = new WeaponStats { Role = WeaponRole.Primary, Class = WeaponClass.SR, Damage = 118, FireInterval = 1.2f, MagazineSize = 5, ReloadTime = 3.3f,
                    Spread = 0.32f, Range = 135, Automatic = false, Penetration = 0.78f, NoiseRadius = 90, AmmoId = "ammo_762" } });
            R(new ItemDefinition { Id = "wpn_sr_t3", Name = "3T저격소총", ShortName = "3T저격소총", Category = ItemCategory.Weapon,
                Width = 5, Height = 1, BasePrice = 110000, LootWeight = 1, Color = 0x463626, Tier = ItemTier.T3,
                Description = "최고급 저격소총. 거의 모든 방어구를 뚫고 가장 멀리 닿는다.",
                Weapon = new WeaponStats { Role = WeaponRole.Primary, Class = WeaponClass.SR, Damage = 140, FireInterval = 1.05f, MagazineSize = 7, ReloadTime = 3,
                    Spread = 0.22f, Range = 150, Automatic = false, Penetration = 0.86f, NoiseRadius = 88, AmmoId = "ammo_762" } });
            R(new ItemDefinition { Id = "wpn_dmr_t1", Name = "1T지정사수소총", ShortName = "1T지정사수", Category = ItemCategory.Weapon,
                Width = 5, Height = 1, BasePrice = 50000, LootWeight = 4, Color = 0x3C4238,
                Description = "반자동 지정사수소총. 먼 적을 두세 발로 쓰러뜨린다.",
                Weapon = new WeaponStats { Role = WeaponRole.Primary, Class = WeaponClass.DMR, Damage = 62, FireInterval = 0.42f, MagazineSize = 10, ReloadTime = 3,
                    Spread = 0.8f, Range = 100, Automatic = false, Penetration = 0.58f, NoiseRadius = 86, AmmoId = "ammo_762" } });
            R(new ItemDefinition { Id = "wpn_dmr_t2", Name = "2T지정사수소총", ShortName = "2T지정사수", Category = ItemCategory.Weapon,
                Width = 5, Height = 1, BasePrice = 72000, LootWeight = 2, Color = 0x343A30, Tier = ItemTier.T2,
                Description = "정확한 지정사수소총. 빠른 반자동 사격으로 먼 거리를 다룬다.",
                Weapon = new WeaponStats { Role = WeaponRole.Primary, Class = WeaponClass.DMR, Damage = 70, FireInterval = 0.38f, MagazineSize = 15, ReloadTime = 2.8f,
                    Spread = 0.6f, Range = 112, Automatic = false, Penetration = 0.65f, NoiseRadius = 85, AmmoId = "ammo_762" } });
            R(new ItemDefinition { Id = "wpn_dmr_t3", Name = "3T지정사수소총", ShortName = "3T지정사수", Category = ItemCategory.Weapon,
                Width = 5, Height = 1, BasePrice = 100000, LootWeight = 1, Color = 0x2A3026, Tier = ItemTier.T3,
                Description = "최고급 지정사수소총. 저격소총에 가까운 위력을 빠르게 쏜다.",
                Weapon = new WeaponStats { Role = WeaponRole.Primary, Class = WeaponClass.DMR, Damage = 78, FireInterval = 0.33f, MagazineSize = 20, ReloadTime = 2.6f,
                    Spread = 0.45f, Range = 122, Automatic = false, Penetration = 0.72f, NoiseRadius = 84, AmmoId = "ammo_762" } });
            R(new ItemDefinition { Id = "wpn_sg_t1", Name = "1T산탄총", ShortName = "1T산탄총", Category = ItemCategory.Weapon,
                Width = 4, Height = 1, BasePrice = 13000, LootWeight = 10, Color = 0x64483A,
                Description = "총열과 개머리를 짧게 자른 낡은 펌프식 산탄총. 보조무기로 차고 다닌다. 탄이 넓게 퍼지고 장전이 느리다.",
                Weapon = new WeaponStats { Role = WeaponRole.Secondary, Class = WeaponClass.SG, Damage = 13, FireInterval = 0.95f, MagazineSize = 4, ReloadTime = 3.3f,
                    Spread = 9.5f, Range = 26, Automatic = false, Pellets = 8, Penetration = 0.04f, NoiseRadius = 62, AmmoId = "ammo_12g" } });
            R(new ItemDefinition { Id = "wpn_sg_t2", Name = "2T산탄총", ShortName = "2T산탄총", Category = ItemCategory.Weapon,
                Width = 4, Height = 1, BasePrice = 23000, LootWeight = 6, Color = 0x5A4030, Tier = ItemTier.T2,
                Description = "믿을 만한 펌프식 산탄총. 한 방에 산탄 8발이 퍼진다.",
                Weapon = new WeaponStats { Role = WeaponRole.Primary, Class = WeaponClass.SG, Damage = 15, FireInterval = 0.75f, MagazineSize = 6, ReloadTime = 3,
                    Spread = 8, Range = 32, Automatic = false, Pellets = 8, Penetration = 0.06f, NoiseRadius = 60, AmmoId = "ammo_12g" } });
            R(new ItemDefinition { Id = "wpn_sg_t3", Name = "3T산탄총", ShortName = "3T산탄총", Category = ItemCategory.Weapon,
                Width = 4, Height = 1, BasePrice = 36000, LootWeight = 3, Color = 0x4E3828, Tier = ItemTier.T3,
                Description = "반자동 산탄총. 펌프질 없이 빠르게 연달아 쏜다.",
                Weapon = new WeaponStats { Role = WeaponRole.Primary, Class = WeaponClass.SG, Damage = 16, FireInterval = 0.45f, MagazineSize = 8, ReloadTime = 2.8f,
                    Spread = 7, Range = 36, Automatic = false, Pellets = 9, Penetration = 0.08f, NoiseRadius = 58, AmmoId = "ammo_12g" } });

            // 없앤 옛 무기 9종의 이름표 → 같은 분류의 가까운 등급 (예전 저장 파일을 읽을 때 바꿔 준다)
            ItemDatabase.RegisterRename("wpn_p9", "wpn_hg_t1");
            ItemDatabase.RegisterRename("wpn_mp", "wpn_hg_t2");
            ItemDatabase.RegisterRename("wpn_mk", "wpn_smg_t2");
            ItemDatabase.RegisterRename("wpn_sg", "wpn_sg_t2");
            ItemDatabase.RegisterRename("wpn_carbine", "wpn_ar_t1");
            ItemDatabase.RegisterRename("wpn_ar", "wpn_ar_t2");
            ItemDatabase.RegisterRename("wpn_dmr", "wpn_dmr_t2");
            ItemDatabase.RegisterRename("wpn_bolt", "wpn_sr_t2");
            ItemDatabase.RegisterRename("wpn_lmg", "wpn_mg_t2");

            // ── 근접 무기 ─────────────────────────
            // 주무기 근접 무기는 손에 들어야 휘두르고, 보조무기 근접 무기는 근접 무기 칸(3번)에 끼우면 근접 공격 키로 바로 휘두른다.
            // 식칼·군용대검·장미칼은 총검 자리가 있는 총에 끼워 총검으로 쓸 수 있다.
            R(new ItemDefinition { Id = "mel_kitchen", Name = "식칼", ShortName = "식칼", Category = ItemCategory.Melee,
                Width = 2, Height = 1, BasePrice = 2500, LootWeight = 14, Color = 0xB8BCC2, Weight = 0.3f,
                Description = "부엌에서 가져온 식칼. 가볍고 흔하다. 총에 끌어다 놓으면 총검으로 끼울 수 있다.",
                Melee = new MeleeStats { Role = WeaponRole.Secondary, Kind = MeleeKind.Blade, Damage = 26, AttackInterval = 0.55f, Range = 1.3f,
                    Penetration = 0.05f, BleedChance = 0.25f, StaminaCost = 5, NoiseRadius = 5, Bayonet = true, Length = 0.3f } });
            R(new ItemDefinition { Id = "mel_dagger", Name = "단검", ShortName = "단검", Category = ItemCategory.Melee,
                Width = 2, Height = 1, BasePrice = 7000, LootWeight = 7, Color = 0x8A8E96, Tier = ItemTier.T2, Weight = 0.35f,
                Description = "양날 단검. 빠르게 찌르고 방탄복 틈을 조금 파고든다.",
                Melee = new MeleeStats { Role = WeaponRole.Secondary, Kind = MeleeKind.Blade, Damage = 32, AttackInterval = 0.45f, Range = 1.35f,
                    Penetration = 0.18f, BleedChance = 0.3f, StaminaCost = 5, NoiseRadius = 5, Length = 0.32f } });
            R(new ItemDefinition { Id = "mel_knuckle", Name = "너클", ShortName = "너클", Category = ItemCategory.Melee,
                Width = 1, Height = 1, BasePrice = 5000, LootWeight = 7, Color = 0x6A6C70, Tier = ItemTier.T2, Weight = 0.4f,
                Description = "주먹에 끼우는 쇠붙이. 닿는 거리는 짧지만 아주 빠르게 연달아 친다.",
                Melee = new MeleeStats { Role = WeaponRole.Secondary, Kind = MeleeKind.Fist, Damage = 24, AttackInterval = 0.32f, Range = 1.1f,
                    Penetration = 0.05f, FractureChance = 0.12f, StaminaCost = 4, NoiseRadius = 4, Length = 0.1f } });
            R(new ItemDefinition { Id = "mel_combat", Name = "군용대검", ShortName = "군용대검", Category = ItemCategory.Melee,
                Width = 2, Height = 1, BasePrice = 9000, LootWeight = 6, Color = 0x3E4238, Tier = ItemTier.T2, Weight = 0.5f,
                Description = "군에서 쓰던 튼튼한 대검. 총에 끌어다 놓으면 총검으로 끼울 수 있다.",
                Melee = new MeleeStats { Role = WeaponRole.Secondary, Kind = MeleeKind.Blade, Damage = 36, AttackInterval = 0.55f, Range = 1.45f,
                    Penetration = 0.22f, BleedChance = 0.3f, StaminaCost = 6, NoiseRadius = 5, Bayonet = true, Length = 0.38f } });
            R(new ItemDefinition { Id = "mel_bat", Name = "야구방망이", ShortName = "방망이", Category = ItemCategory.Melee,
                Width = 4, Height = 1, BasePrice = 6500, LootWeight = 8, Color = 0xA07848, Tier = ItemTier.T2, Weight = 1f,
                Description = "묵직한 나무 방망이. 손에 들어야 휘두른다. 팔다리를 잘 부러뜨린다.",
                Melee = new MeleeStats { Role = WeaponRole.Primary, Kind = MeleeKind.Blunt, Damage = 46, AttackInterval = 0.85f, Range = 1.85f,
                    Penetration = 0.08f, FractureChance = 0.35f, StaminaCost = 10, NoiseRadius = 8, Length = 0.85f } });
            R(new ItemDefinition { Id = "mel_katana", Name = "일본도", ShortName = "일본도", Category = ItemCategory.Melee,
                Width = 5, Height = 1, BasePrice = 28000, LootWeight = 2, Color = 0x2A2430, Tier = ItemTier.T3, Weight = 1.2f,
                Description = "날이 휜 긴 칼. 손에 들어야 휘두른다. 빠르고 깊게 베어 출혈을 잘 일으킨다.",
                Melee = new MeleeStats { Role = WeaponRole.Primary, Kind = MeleeKind.Blade, Damage = 64, AttackInterval = 0.65f, Range = 2f,
                    Penetration = 0.3f, BleedChance = 0.4f, StaminaCost = 9, NoiseRadius = 7, Length = 1f } });
            R(new ItemDefinition { Id = "mel_zweihander", Name = "투핸디드소드", ShortName = "투핸디드", Category = ItemCategory.Melee,
                Width = 5, Height = 2, BasePrice = 32000, LootWeight = 1, Color = 0x707884, Tier = ItemTier.T3, Weight = 3.2f,
                Description = "두 손으로 쥐는 커다란 검. 느리고 무겁지만 가장 멀리 닿고 한 번에 크게 벤다.",
                Melee = new MeleeStats { Role = WeaponRole.Primary, Kind = MeleeKind.Greatsword, Damage = 88, AttackInterval = 1.15f, Range = 2.35f,
                    Penetration = 0.38f, BleedChance = 0.3f, FractureChance = 0.25f, StaminaCost = 16, NoiseRadius = 9, Length = 1.35f } });
            R(new ItemDefinition { Id = "mel_rose", Name = "장미칼", ShortName = "장미칼", Category = ItemCategory.Melee,
                Width = 2, Height = 1, BasePrice = 18000, LootWeight = 2, Color = 0xD04870, Tier = ItemTier.T3, Weight = 0.3f,
                Description = "무엇이든 썰린다던 그 칼. 가볍고 날카로워 깊게 벤다. 총에 끌어다 놓으면 총검으로 끼울 수 있다.",
                Melee = new MeleeStats { Role = WeaponRole.Secondary, Kind = MeleeKind.Blade, Damage = 44, AttackInterval = 0.45f, Range = 1.4f,
                    Penetration = 0.28f, BleedChance = 0.45f, StaminaCost = 5, NoiseRadius = 5, Bayonet = true, Length = 0.35f } });

            // ── 의료품 ────────────────────────────
            R(new ItemDefinition { Id = "med_bandage", Name = "붕대", ShortName = "붕대", Category = ItemCategory.Medical,
                BasePrice = 1200, LootWeight = 30, Color = 0xE8E8E0,
                Description = "가벼운 출혈을 멈춘다.",
                Medical = new MedicalStats { StopsLightBleeding = true, UseTime = 2.5f, Uses = 1 } });
            R(new ItemDefinition { Id = "med_tourniquet", Name = "지혈대", ShortName = "지혈대", Category = ItemCategory.Medical,
                BasePrice = 3500, LootWeight = 14, Color = 0x303030, Tier = ItemTier.T2,
                Description = "심한 출혈을 멈춘다.",
                Medical = new MedicalStats { StopsHeavyBleeding = true, StopsLightBleeding = true, UseTime = 3f, Uses = 1 } });
            R(new ItemDefinition { Id = "med_splint", Name = "부목", ShortName = "부목", Category = ItemCategory.Medical,
                BasePrice = 2800, LootWeight = 14, Color = 0xC09060,
                Description = "골절을 고정한다.",
                Medical = new MedicalStats { FixesFracture = true, UseTime = 4f, Uses = 1 } });
            R(new ItemDefinition { Id = "med_kit", Name = "구급상자", ShortName = "구급", Category = ItemCategory.Medical,
                Width = 1, Height = 2, BasePrice = 9500, LootWeight = 10, Color = 0xD03030, Tier = ItemTier.T2,
                Description = "체력을 회복하고 가벼운 출혈을 멈춘다. 치료량 300.",
                Medical = new MedicalStats { HealPool = 300, HealPerSecond = 35, StopsLightBleeding = true, UseTime = 3f } });
            R(new ItemDefinition { Id = "med_surgery", Name = "야전 수술 도구", ShortName = "수술", Category = ItemCategory.Medical,
                Width = 2, Height = 1, BasePrice = 28000, LootWeight = 3, Color = 0x3070A0, Tier = ItemTier.T3,
                Description = "파괴된 부위를 되살린다. 2회 사용.",
                Medical = new MedicalStats { HealPool = 0, RestoresDestroyed = true, UseTime = 8f, Uses = 2 } });
            R(new ItemDefinition { Id = "med_painkiller", Name = "진통제", ShortName = "진통제", Category = ItemCategory.Medical,
                BasePrice = 4200, LootWeight = 14, Color = 0x40A060,
                Description = "90초 동안 골절과 부위 파괴로 인한 불이익을 무시한다.",
                Medical = new MedicalStats { PainkillerDuration = 90, UseTime = 1.5f, Uses = 4 } });

            // ── 방어구 ────────────────────────────
            // 자리 셋(머리·몸통·신발) × 1~3등급. 이름은 임시 (등급+자리). 방어구는 성능만 맡고 겉모습은 의상이 정한다.
            // 머리: 머리에 맞은 피해를 줄인다 (내구도 없음)
            R(new ItemDefinition { Id = "arm_head_t1", Name = "1T머리방어구", ShortName = "1T머리", Category = ItemCategory.Helmet,
                Width = 2, Height = 2, BasePrice = 12000, LootWeight = 6, Color = 0x4A5040, Weight = 1.3f,
                Description = "머리에 맞은 피해를 15% 줄인다.",
                Armor = new ArmorStats { Slot = ArmorSlot.Head, HeadDamageMul = 0.85f } });
            R(new ItemDefinition { Id = "arm_head_t2", Name = "2T머리방어구", ShortName = "2T머리", Category = ItemCategory.Helmet,
                Width = 2, Height = 2, BasePrice = 24000, LootWeight = 3, Color = 0x3C4438, Tier = ItemTier.T2, Weight = 1.8f,
                Description = "머리에 맞은 피해를 30% 줄인다.",
                Armor = new ArmorStats { Slot = ArmorSlot.Head, HeadDamageMul = 0.7f } });
            R(new ItemDefinition { Id = "arm_head_t3", Name = "3T머리방어구", ShortName = "3T머리", Category = ItemCategory.Helmet,
                Width = 2, Height = 2, BasePrice = 40000, LootWeight = 1, Color = 0x2E3430, Tier = ItemTier.T3, Weight = 2.4f,
                Description = "머리에 맞은 피해를 45% 줄인다.",
                Armor = new ArmorStats { Slot = ArmorSlot.Head, HeadDamageMul = 0.55f } });

            // 몸통: 방탄복. 방호 등급·내구도로 가슴과 배를 막는다 (계산은 예전 방탄복과 같다)
            R(new ItemDefinition { Id = "arm_body_t1", Name = "1T몸통방어구", ShortName = "1T몸통", Category = ItemCategory.Armor,
                Width = 3, Height = 3, BasePrice = 18000, LootWeight = 6, Color = 0x5A6A50,
                Description = "가슴과 배를 보호한다. 방호 2등급.",
                Armor = new ArmorStats { Slot = ArmorSlot.Body, ArmorClass = 2, MaxDurability = 45 } });
            R(new ItemDefinition { Id = "arm_body_t2", Name = "2T몸통방어구", ShortName = "2T몸통", Category = ItemCategory.Armor,
                Width = 3, Height = 3, BasePrice = 46000, LootWeight = 3, Color = 0x3A4A3A, Tier = ItemTier.T2,
                Description = "가슴과 배를 보호한다. 방호 4등급.",
                Armor = new ArmorStats { Slot = ArmorSlot.Body, ArmorClass = 4, MaxDurability = 65 } });
            R(new ItemDefinition { Id = "arm_body_t3", Name = "3T몸통방어구", ShortName = "3T몸통", Category = ItemCategory.Armor,
                Width = 3, Height = 3, BasePrice = 88000, LootWeight = 1, Color = 0x2A322C, Tier = ItemTier.T3, Weight = 13f,
                Description = "가슴과 배를 단단히 보호한다. 방호 5등급. 매우 무겁다.",
                Armor = new ArmorStats { Slot = ArmorSlot.Body, ArmorClass = 5, MaxDurability = 85 } });

            // 신발: 이동 속도와 발소리. 등급이 오를수록 빠르기만 하지 않고 속도와 조용함의 균형이 좋아진다
            // (1등급은 빠르지만 시끄럽고, 3등급은 2등급보다 조금 느린 대신 훨씬 조용하다)
            R(new ItemDefinition { Id = "arm_feet_t1", Name = "1T신발", ShortName = "1T신발", Category = ItemCategory.Boots,
                Width = 2, Height = 2, BasePrice = 6000, LootWeight = 6, Color = 0x6A5A48, Weight = 0.8f,
                Description = "이동 속도 +4%. 대신 발소리가 10% 더 멀리 들린다.",
                Armor = new ArmorStats { Slot = ArmorSlot.Feet, MoveSpeedMul = 1.04f, StepNoiseMul = 1.1f } });
            R(new ItemDefinition { Id = "arm_feet_t2", Name = "2T신발", ShortName = "2T신발", Category = ItemCategory.Boots,
                Width = 2, Height = 2, BasePrice = 15000, LootWeight = 3, Color = 0x4E4438, Tier = ItemTier.T2, Weight = 1f,
                Description = "이동 속도 +7%, 발소리 -5%.",
                Armor = new ArmorStats { Slot = ArmorSlot.Feet, MoveSpeedMul = 1.07f, StepNoiseMul = 0.95f } });
            R(new ItemDefinition { Id = "arm_feet_t3", Name = "3T신발", ShortName = "3T신발", Category = ItemCategory.Boots,
                Width = 2, Height = 2, BasePrice = 30000, LootWeight = 1, Color = 0x34302C, Tier = ItemTier.T3, Weight = 1.1f,
                Description = "이동 속도 +6%, 발소리 -25%. 빠르면서도 조용하다.",
                Armor = new ArmorStats { Slot = ArmorSlot.Feet, MoveSpeedMul = 1.06f, StepNoiseMul = 0.75f } });

            // 없앤 옛 방어구 5종의 이름표 → 같은 자리의 비슷한 등급 (예전 저장 파일을 읽을 때 바꿔 준다)
            ItemDatabase.RegisterRename("arm_light", "arm_body_t1");
            ItemDatabase.RegisterRename("arm_tactical", "arm_body_t2");
            ItemDatabase.RegisterRename("arm_heavy", "arm_body_t3");
            ItemDatabase.RegisterRename("hel_light", "arm_head_t1");
            ItemDatabase.RegisterRename("hel_heavy", "arm_head_t3");

            R(new ItemDefinition { Id = "val_crown", Name = "인형사의 왕관", ShortName = "왕관", Category = ItemCategory.Valuable,
                Width = 2, Height = 2, BasePrice = 180000, LootWeight = 0, Color = 0xE8C040, Tier = ItemTier.T3,
                Description = "우두머리 인형사가 쓰고 있던 왕관. 아주 비싸게 팔린다." });

            R(new ItemDefinition { Id = "key_cache", Name = "보급고 열쇠", ShortName = "열쇠", Category = ItemCategory.Key,
                BasePrice = 25000, LootWeight = 3, Color = 0xD0B060, Tier = ItemTier.T3, Weight = 0.05f,
                Description = "지역 어딘가의 잠긴 보급고를 연다. 한 번 쓰면 부러진다. 보급고는 지도(M)에 노란 점으로 보인다." });

            // ── 음식 · 음료 ──────────────────────
            R(new ItemDefinition { Id = "food_bar", Name = "에너지 바", ShortName = "에너지바", Category = ItemCategory.Food,
                BasePrice = 1800, LootWeight = 22, Color = 0xC89040,
                Description = "기력 25 회복. 빨리 먹을 수 있다.",
                Medical = new MedicalStats { Energy = 25, Hydration = -4, UseTime = 2f } });
            R(new ItemDefinition { Id = "food_can", Name = "고기 통조림", ShortName = "통조림", Category = ItemCategory.Food,
                BasePrice = 3200, LootWeight = 14, Color = 0x9A6A50,
                Description = "기력 55 회복.",
                Medical = new MedicalStats { Energy = 55, Hydration = -6, UseTime = 4.5f } });
            R(new ItemDefinition { Id = "drink_water", Name = "생수", ShortName = "생수", Category = ItemCategory.Food,
                Height = 2, BasePrice = 2400, LootWeight = 20, Color = 0x6AA8D8,
                Description = "수분 60 회복. 두 번 나눠 마신다.",
                Medical = new MedicalStats { Hydration = 30, UseTime = 2.5f, Uses = 2 } });
            R(new ItemDefinition { Id = "drink_soda", Name = "탄산 음료", ShortName = "음료", Category = ItemCategory.Food,
                BasePrice = 2000, LootWeight = 16, Color = 0xD84848,
                Description = "수분 25, 기력 10 회복.",
                Medical = new MedicalStats { Hydration = 25, Energy = 10, UseTime = 2f } });
            // 재배실에서 거두는 작물 (전리품으로는 나오지 않는다)
            R(new ItemDefinition { Id = "crop_veg", Name = "채소 묶음", ShortName = "채소", Category = ItemCategory.Food, MaxStack = 5,
                BasePrice = 1500, LootWeight = 0, Color = 0x60B040,
                Description = "옥상 재배실에서 거둔 채소. 날로 먹으면 기력 15, 수분 10 회복. 주방 재료.",
                Medical = new MedicalStats { Energy = 15, Hydration = 10, UseTime = 2f } });
            R(new ItemDefinition { Id = "crop_fruit", Name = "작은 과일", ShortName = "과일", Category = ItemCategory.Food, MaxStack = 5,
                BasePrice = 2600, LootWeight = 0, Color = 0xE06040, Tier = ItemTier.T2,
                Description = "정원사 푸름이 키운 새콤한 과일. 기력 20, 수분 25 회복.",
                Medical = new MedicalStats { Energy = 20, Hydration = 25, UseTime = 1.5f } });
            R(new ItemDefinition { Id = "crop_herb", Name = "약초", ShortName = "약초", Category = ItemCategory.Material, MaxStack = 5,
                BasePrice = 2500, LootWeight = 0, Color = 0x40A070, Tier = ItemTier.T2,
                Description = "화학실에서 약품으로 바꾸는 쓴 풀." });
            R(new ItemDefinition { Id = "crop_rare", Name = "사라진 향신료", ShortName = "향신료", Category = ItemCategory.Material, MaxStack = 3,
                BasePrice = 7000, LootWeight = 0, Color = 0xC03080, Tier = ItemTier.T3,
                Description = "인간 시대에 사라진 품종을 되살린 향신료. 특별한 요리에 쓴다." });
            // 주방에서만 만드는 음식 (전리품으로는 나오지 않는다)
            R(new ItemDefinition { Id = "food_stirfry", Name = "채소 볶음", ShortName = "볶음", Category = ItemCategory.Food,
                BasePrice = 4000, LootWeight = 0, Color = 0x80C050,
                Description = "재배실 채소를 볶은 요리. 기력 50, 수분 20 회복.",
                Medical = new MedicalStats { Energy = 50, Hydration = 20, UseTime = 3.5f } });
            R(new ItemDefinition { Id = "food_garden", Name = "정원 특선 요리", ShortName = "특선", Category = ItemCategory.Food,
                Width = 2, Height = 1, BasePrice = 9000, LootWeight = 0, Color = 0xF0A060, Tier = ItemTier.T3,
                Description = "해담과 푸름이 함께 만든 요리. 두 번 나눠 먹는다. 한 번에 기력 80, 수분 50 회복, 1분간 통증을 잊는다.",
                Medical = new MedicalStats { Energy = 80, Hydration = 50, PainkillerDuration = 60f, UseTime = 4f, Uses = 2 } });
            R(new ItemDefinition { Id = "food_soup", Name = "건더기 수프", ShortName = "수프", Category = ItemCategory.Food,
                Height = 2, BasePrice = 5000, LootWeight = 0, Color = 0xD8A050,
                Description = "에너지 바를 끓여 만든 걸쭉한 수프. 기력 45, 수분 25 회복.",
                Medical = new MedicalStats { Energy = 45, Hydration = 25, UseTime = 4f } });
            R(new ItemDefinition { Id = "food_stew", Name = "통조림 찌개", ShortName = "찌개", Category = ItemCategory.Food,
                Height = 2, BasePrice = 5200, LootWeight = 0, Color = 0xC05030,
                Description = "통조림 고기를 물에 끓인 찌개. 기력 70, 수분 30 회복.",
                Medical = new MedicalStats { Energy = 70, Hydration = 30, UseTime = 5f } });
            R(new ItemDefinition { Id = "food_meal", Name = "한 상 차림", ShortName = "한상", Category = ItemCategory.Food,
                Width = 2, Height = 2, BasePrice = 7600, LootWeight = 0, Color = 0xE0C080, Tier = ItemTier.T2,
                Description = "제대로 차린 식사. 두 번 나눠 먹는다. 한 번에 기력 60, 수분 30 회복.",
                Medical = new MedicalStats { Energy = 60, Hydration = 30, UseTime = 5f, Uses = 2 } });
            R(new ItemDefinition { Id = "food_ration", Name = "해담의 출격 도시락", ShortName = "도시락", Category = ItemCategory.Food,
                BasePrice = 3400, LootWeight = 0, Color = 0xF0D0A0, Tier = ItemTier.T2, Weight = 0.4f,
                Description = "요리사 해담이 싸 준 작은 도시락. 빨리 먹을 수 있다. 두 번에 나눠 기력 40, 수분 20씩 회복.",
                Medical = new MedicalStats { Energy = 40, Hydration = 20, UseTime = 2.5f, Uses = 2 } });
            R(new ItemDefinition { Id = "food_feast", Name = "인간 시대 정찬", ShortName = "정찬", Category = ItemCategory.Food,
                Width = 2, Height = 2, BasePrice = 12000, LootWeight = 0, Color = 0xF0E0C0, Tier = ItemTier.T3,
                Description = "해담이 옛 기록으로 되살린 인간의 정찬. 두 번 나눠 먹는다. 한 번에 기력 100, 수분 60 회복, 2분간 통증을 잊는다.",
                Medical = new MedicalStats { Energy = 100, Hydration = 60, PainkillerDuration = 120f, UseTime = 6f, Uses = 2 } });

            // ── 화학실 ────────────────────────────
            R(new ItemDefinition { Id = "med_stim", Name = "아린의 강화 안정제", ShortName = "안정제", Category = ItemCategory.Medical,
                BasePrice = 9000, LootWeight = 0, Color = 0x80E0F0, Tier = ItemTier.T3,
                Description = "화학자 아린이 조합한 주사. 5분간 통증을 잊고, 기력 20과 수분 10을 채운다.",
                Medical = new MedicalStats { PainkillerDuration = 300f, Energy = 20, Hydration = 10, UseTime = 2f } });

            R(new ItemDefinition { Id = "med_nanokit", Name = "나노 수리 장치", ShortName = "나노수리", Category = ItemCategory.Medical,
                Width = 1, Height = 2, BasePrice = 30000, LootWeight = 0, Color = 0x60F0C0, Tier = ItemTier.T3,
                Description = "아린과 무쇠가 함께 만든 수리 장치. 치료량 500, 모든 출혈을 멈추고 골절을 고친다.",
                Medical = new MedicalStats { HealPool = 500, HealPerSecond = 45, StopsLightBleeding = true, StopsHeavyBleeding = true, FixesFracture = true, UseTime = 6f } });

            // ── 부착물 ────────────────────────────
            R(new ItemDefinition { Id = "att_suppressor", Name = "소음기", ShortName = "소음기", Category = ItemCategory.Attachment,
                Width = 2, Height = 1, BasePrice = 16000, LootWeight = 6, Color = 0x303034, Tier = ItemTier.T2,
                Description = "총소리가 들리는 거리를 크게 줄인다. 위력 약간 감소. 총에 끌어다 놓으면 장착.",
                Attachment = new AttachmentStats { Slot = AttachmentSlot.Muzzle, NoiseMul = 0.35f, DamageMul = 0.94f, RangeMul = 0.95f } });
            R(new ItemDefinition { Id = "att_comp", Name = "반동 제어기", ShortName = "제어기", Category = ItemCategory.Attachment,
                BasePrice = 8000, LootWeight = 8, Color = 0x404048,
                Description = "탄 퍼짐을 줄인다. 총구 부착물.",
                Attachment = new AttachmentStats { Slot = AttachmentSlot.Muzzle, SpreadMul = 0.85f, NoiseMul = 1.1f } });
            R(new ItemDefinition { Id = "att_dot", Name = "점 조준기", ShortName = "점조준", Category = ItemCategory.Attachment,
                BasePrice = 9000, LootWeight = 8, Color = 0x283038,
                Description = "탄 퍼짐을 줄인다. 조준기.",
                Attachment = new AttachmentStats { Slot = AttachmentSlot.Optic, SpreadMul = 0.82f } });
            R(new ItemDefinition { Id = "att_scope", Name = "배율 조준경", ShortName = "조준경", Category = ItemCategory.Attachment,
                Width = 2, Height = 1, BasePrice = 22000, LootWeight = 4, Color = 0x202830, Tier = ItemTier.T3,
                Description = "멀리 정확하게 쏜다. 조준기.",
                Attachment = new AttachmentStats { Slot = AttachmentSlot.Optic, SpreadMul = 0.65f, RangeMul = 1.3f } });
            R(new ItemDefinition { Id = "att_mag", Name = "확장 탄창", ShortName = "확장탄창", Category = ItemCategory.Attachment,
                Width = 1, Height = 2, BasePrice = 12000, LootWeight = 6, Color = 0x3A3A30, Tier = ItemTier.T2,
                Description = "탄창이 1.5배 커지지만 재장전이 느려진다.",
                Attachment = new AttachmentStats { Slot = AttachmentSlot.Magazine, MagazineMul = 1.5f, ReloadMul = 1.15f } });

            // ── 투척 ──────────────────────────────
            R(new ItemDefinition { Id = "thr_frag", Name = "파편 수류탄", ShortName = "수류탄", Category = ItemCategory.Throwable, MaxStack = 3,
                BasePrice = 5500, LootWeight = 12, Color = 0x4A5A30, Tier = ItemTier.T2,
                Description = "G 키를 누른 채 1번(또는 휠)으로 고르고, G 키로 손에 든 뒤 좌클릭으로 던진다 (우클릭으로 조준). 2.6초 뒤 폭발.",
                Throwable = new ThrowableStats { Damage = 130, Radius = 6.5f, Fuse = 2.6f, ThrowRange = 18f } });
            R(new ItemDefinition { Id = "thr_smoke", Name = "연막탄", ShortName = "연막탄", Category = ItemCategory.Throwable, MaxStack = 3,
                BasePrice = 3800, LootWeight = 9, Color = 0x707878, Tier = ItemTier.T2,
                Description = "G 키를 누른 채 2번(또는 휠)으로 고르고, G 키로 손에 든 뒤 좌클릭으로 던진다 (우클릭으로 조준). 25초 동안 짙은 연기가 시야를 가린다. 적은 연기 너머를 보지 못한다.",
                Throwable = new ThrowableStats { Damage = 0, Radius = 5f, Fuse = 1.5f, ThrowRange = 20f, Smoke = true, SmokeDuration = 25f } });
            R(new ItemDefinition { Id = "thr_flash", Name = "섬광탄", ShortName = "섬광탄", Category = ItemCategory.Throwable, MaxStack = 3,
                BasePrice = 4600, LootWeight = 7, Color = 0xC8C8B0, Tier = ItemTier.T2,
                Description = "G 키를 누른 채 3번(또는 휠)으로 고르고, G 키로 손에 든 뒤 좌클릭으로 던진다 (우클릭으로 조준). 1.8초 뒤 터지며 12미터 안에서 바라보던 적을 몇 초 동안 눈멀게 한다. 자신도 조심.",
                Throwable = new ThrowableStats { Damage = 0, Radius = 12f, Fuse = 1.8f, ThrowRange = 18f, Flash = true } });

            // ── 배낭 ──────────────────────────────
            R(new ItemDefinition { Id = "bag_small", Name = "소형 배낭", ShortName = "소형배낭", Category = ItemCategory.Backpack,
                Width = 3, Height = 3, BasePrice = 7000, LootWeight = 6, Color = 0x6A5A40,
                Description = "4×4 칸.",
                Backpack = new BackpackStats { GridWidth = 4, GridHeight = 4 } });
            R(new ItemDefinition { Id = "bag_tactical", Name = "전술 배낭", ShortName = "전술배낭", Category = ItemCategory.Backpack,
                Width = 4, Height = 4, BasePrice = 26000, LootWeight = 3, Color = 0x4A5A3A, Tier = ItemTier.T2,
                Description = "5×6 칸.",
                Backpack = new BackpackStats { GridWidth = 5, GridHeight = 6 } });

            // ── 귀중품과 재료 ─────────────────────
            R(new ItemDefinition { Id = "val_dollhead", Name = "도자기 인형 머리", ShortName = "인형머리", Category = ItemCategory.Valuable,
                BasePrice = 4500, LootWeight = 26, Color = 0xF0E0D8,
                Description = "돌코프 공장에서 만들던 인형의 머리. 수집가들이 찾는다." });
            R(new ItemDefinition { Id = "val_music_box", Name = "태엽 오르골", ShortName = "오르골", Category = ItemCategory.Valuable,
                Width = 2, Height = 1, BasePrice = 14000, LootWeight = 12, Color = 0xB08060, Tier = ItemTier.T2,
                Description = "아직 노래가 나온다." });
            R(new ItemDefinition { Id = "val_gold_chain", Name = "금목걸이", ShortName = "금목걸이", Category = ItemCategory.Valuable,
                BasePrice = 21000, LootWeight = 8, Color = 0xE0C040, Tier = ItemTier.T3,
                Description = "작지만 비싸다." });
            R(new ItemDefinition { Id = "val_core", Name = "인형 동력 핵", ShortName = "동력핵", Category = ItemCategory.Valuable,
                Width = 1, Height = 1, BasePrice = 65000, LootWeight = 2, Color = 0x60D0F0, Tier = ItemTier.T3,
                Description = "움직이는 인형의 심장. 엄청난 값에 팔린다." });
            R(new ItemDefinition { Id = "val_gpu", Name = "연산 기판", ShortName = "기판", Category = ItemCategory.Valuable,
                Width = 2, Height = 1, BasePrice = 42000, LootWeight = 4, Color = 0x309050, Tier = ItemTier.T3,
                Description = "고성능 연산 장치." });
            R(new ItemDefinition { Id = "val_camera", Name = "필름 사진기", ShortName = "사진기", Category = ItemCategory.Valuable,
                Width = 2, Height = 1, BasePrice = 15000, LootWeight = 8, Color = 0x303030, Tier = ItemTier.T2,
                Description = "오래된 필름 사진기. 수집가들이 찾는다." });
            R(new ItemDefinition { Id = "val_dress", Name = "수제 인형 드레스", ShortName = "드레스", Category = ItemCategory.Valuable,
                Width = 1, Height = 2, BasePrice = 22000, LootWeight = 6, Color = 0xD080A0, Tier = ItemTier.T2,
                Description = "레이스로 장식된 작은 드레스. 손바느질 솜씨가 훌륭하다." });
            R(new ItemDefinition { Id = "val_eye", Name = "유리 눈동자 상자", ShortName = "유리눈", Category = ItemCategory.Valuable,
                BasePrice = 9000, LootWeight = 12, Color = 0x60A0E0,
                Description = "인형용 유리 눈동자가 가득 든 작은 상자." });
            // ── 인간 시대 유물 (연구실에서 해독한다) ──
            R(new ItemDefinition { Id = "rel_photo", Name = "빛바랜 가족사진", ShortName = "가족사진", Category = ItemCategory.Valuable,
                BasePrice = 6000, LootWeight = 5, Color = 0xD8C8A8,
                Description = "얼굴이 흐려진 사람 넷이 웃고 있다. 연구실에서 해독할 수 있다.",
                Lore = "뒷면에 적힌 글씨: '돌코프로 이사 온 첫 여름. 인형 공장에 취직했다고 아빠가 제일 신났다.' 사진 속 사람들 뒤로 공장 굴뚝이 보인다." });
            R(new ItemDefinition { Id = "rel_letter", Name = "부치지 못한 편지", ShortName = "편지", Category = ItemCategory.Valuable,
                BasePrice = 5000, LootWeight = 5, Color = 0xF0E8D0,
                Description = "봉투째 남은 편지. 연구실에서 해독할 수 있다.",
                Lore = "'장벽이 생긴다는 소문이 돌아. 우리 집 인형은 아직 아무것도 몰라. 밥을 차리고, 우리가 돌아올 시간을 기다려. 혹시 내가 못 돌아가면, 그 아이한테 고맙다고 전해 줘.'" });
            R(new ItemDefinition { Id = "rel_toy", Name = "태엽 장난감 기차", ShortName = "장난감", Category = ItemCategory.Valuable,
                Width = 2, Height = 1, BasePrice = 8000, LootWeight = 4, Color = 0xC04040, Tier = ItemTier.T2,
                Description = "태엽을 감으면 아직 바퀴가 돈다. 연구실에서 해독할 수 있다.",
                Lore = "바닥에 새긴 이름표: '선물 받은 날 2041. 인형 언니랑 같이 놀기.' 인간 아이는 인형을 언니라고 불렀다." });
            R(new ItemDefinition { Id = "rel_book", Name = "낡은 그림책", ShortName = "그림책", Category = ItemCategory.Valuable,
                Width = 1, Height = 2, BasePrice = 7000, LootWeight = 4, Color = 0x6090D0, Tier = ItemTier.T2,
                Description = "모서리가 닳은 그림책. 연구실에서 해독할 수 있다.",
                Lore = "제목은 「마음을 가진 인형」. 마지막 장: '인형은 주인이 떠난 뒤에도 문을 열어 두었어요. 누군가는 꼭 돌아올 테니까요.'" });
            R(new ItemDefinition { Id = "rel_ring", Name = "녹슨 반지 상자", ShortName = "반지", Category = ItemCategory.Valuable,
                BasePrice = 14000, LootWeight = 3, Color = 0xE0D080, Tier = ItemTier.T3,
                Description = "작은 반지 두 개가 든 상자. 연구실에서 해독할 수 있다.",
                Lore = "안쪽에 새긴 글: '전쟁이 끝나면.' 반지 하나는 사람 손가락에, 하나는 인형 손가락에 맞는 크기다." });
            R(new ItemDefinition { Id = "rel_tape", Name = "녹음 테이프", ShortName = "테이프", Category = ItemCategory.Valuable,
                BasePrice = 12000, LootWeight = 3, Color = 0x303040, Tier = ItemTier.T3,
                Description = "인간의 목소리가 담겨 있을지 모른다. 연구실에서 해독할 수 있다.",
                Lore = "잡음 너머 목소리: '공장 지하에서 마지막 시험 기체를 깨우지 못했어. 명령은 이미 넣어 두었어. 언젠가 그 아이가 일어나면… 우리 대신 전해 주길.'" });
            R(new ItemDefinition { Id = "rel_diary", Name = "연구원의 일지", ShortName = "일지", Category = ItemCategory.Valuable,
                Width = 1, Height = 2, BasePrice = 16000, LootWeight = 2, Color = 0x405060, Tier = ItemTier.T3,
                Description = "연구소 표식이 찍힌 일지. 연구실에서 해독할 수 있다.",
                Lore = "'감염 코드는 무기가 아니었다. 인형에게 두려움을 가르치려던 시험이었다. 우리가 먼저 두려워했고, 인형들은 그걸 배웠다.'" });
            R(new ItemDefinition { Id = "rel_final", Name = "마지막 기록 장치", ShortName = "기록장치", Category = ItemCategory.Valuable,
                BasePrice = 45000, LootWeight = 1, Color = 0x90F0E0, Tier = ItemTier.T3, StudyLevel = 4,
                Description = "인간이 마지막으로 남긴 기록이 담긴 장치. 기록관 갈피만 열 수 있다.",
                Lore = "'이 기록을 듣는 인형에게. 우리는 끝내 장벽 밖으로 나가지 못했다. 너희는 나가라. 그리고 거기서, 우리가 너희를 사랑했다고 말해 다오. 범용 시험 기체에게 넣어 둔 마지막 명령은 그것뿐이다.'" });
            R(new ItemDefinition { Id = "mat_bolts", Name = "볼트 묶음", ShortName = "볼트", Category = ItemCategory.Material,
                MaxStack = 5, BasePrice = 900, LootWeight = 30, Color = 0x909090,
                Description = "흔한 부품." });
            R(new ItemDefinition { Id = "mat_wire", Name = "구리 전선", ShortName = "전선", Category = ItemCategory.Material,
                MaxStack = 5, BasePrice = 1500, LootWeight = 26, Color = 0xC07040,
                Description = "흔한 재료." });
            R(new ItemDefinition { Id = "mat_battery", Name = "축전지", ShortName = "축전지", Category = ItemCategory.Material,
                Width = 1, Height = 2, BasePrice = 6500, LootWeight = 14, Color = 0x404040, Tier = ItemTier.T2,
                Description = "아직 충전되어 있다." });
            R(new ItemDefinition { Id = "mat_fuel", Name = "연료통", ShortName = "연료", Category = ItemCategory.Material,
                Width = 2, Height = 2, BasePrice = 11000, LootWeight = 8, Color = 0xA02020, Tier = ItemTier.T2,
                Description = "무겁지만 값어치가 있다." });
            R(new ItemDefinition { Id = "mat_powder", Name = "화약 봉지", ShortName = "화약", Category = ItemCategory.Material,
                MaxStack = 5, BasePrice = 2200, LootWeight = 18, Color = 0x505050,
                Description = "탄과 수류탄 제작 재료." });
            R(new ItemDefinition { Id = "mat_cloth", Name = "깨끗한 천", ShortName = "천", Category = ItemCategory.Material,
                MaxStack = 5, BasePrice = 700, LootWeight = 24, Color = 0xE0D8C8,
                Description = "붕대 제작 재료." });
            R(new ItemDefinition { Id = "mat_chem", Name = "약품 병", ShortName = "약품", Category = ItemCategory.Material,
                BasePrice = 4800, LootWeight = 12, Color = 0x50A0A0, Tier = ItemTier.T2,
                Description = "의료품 제작 재료." });
            R(new ItemDefinition { Id = "mat_joint", Name = "인형 관절 부품", ShortName = "관절", Category = ItemCategory.Material,
                MaxStack = 3, BasePrice = 3200, LootWeight = 20, Color = 0xD8C8C0,
                Description = "정밀하게 깎은 구체 관절." });
        }
    }
}
