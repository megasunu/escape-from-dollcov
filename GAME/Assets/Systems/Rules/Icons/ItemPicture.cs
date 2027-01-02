using System;
using System.Collections.Generic;
using System.Numerics;
using System.Text;
using Dollcov.Core.Gear;
using Dollcov.Core.Items;

namespace Dollcov.Core.Icons
{
    /// <summary>
    /// 칸에 보이는 물건 그림. 어떤 그림을 쓸지 고르고(<see cref="NameOf"/>) 엔진 없이 점을 찍는다(<see cref="Make"/>).
    /// 총·근접 무기·수류탄은 손에 드는 그물을 옆에서 본 모습이고, 나머지는 여기서 그린다.
    /// 고르는 차례: 기본 물건의 이름표 → 성능(구경, 치료 효과, 부착물 종류, 방어구 자리) → 이름에 든 낱말.
    /// 셋 다 아니면 null 이고, 화면은 갈래의 흰 그림을 쓴다. 그래서 모드로 더한 물건도 갈래와 성능만 맞으면 알맞은 그림이 나온다.
    /// </summary>
    public static partial class ItemPicture
    {
        /// <summary>그림 단위 하나의 점 수. 1×1 칸의 그림이 높이 50 점쯤이라, 기준 화면에서는 절반으로 줄여 그린다.</summary>
        public const float Scale = 1f;

        /// <summary>같은 그림인지 가리는 글. 그림이 없는 물건이면 null. inst 를 주면 총에 단 부착물까지 본다.</summary>
        public static string KeyOf(ItemDefinition def, ItemInstance inst = null)
        {
            string name = NameOf(def);
            if (name == null) return null;
            var sb = new StringBuilder(name, 64);
            sb.Append('|').Append(def.Color.ToString("X6")).Append('|').Append((int)def.Tier);
            if (name == "gun")
            {
                sb.Append('|').Append((int)GunShape.FormOf(def)).Append('|').Append((int)def.Weapon.Class).Append('|').Append(def.Weapon.FireInterval >= GunMotion.PumpInterval ? 'p' : 'a').Append('|').Append(def.Weapon.MagazineSize)
                    .Append('|').Append(Math.Min(5, def.Width)).Append(def.Height <= 1 ? 'f' : 't'); // 그림의 크기
                if (inst?.Attachments != null)
                    for (int i = 0; i < inst.Attachments.Length; i++)
                        if (inst.Attachments[i] != null) sb.Append('+').Append(i).Append(inst.Attachments[i].Def.Id);
            }
            else if (name == "melee") sb.Append('|').Append(def.Id).Append('|').Append(HandShape.LengthOf(def.Melee));
            else if (name == "throw") sb.Append('|').Append(HandShape.ThrowKind(def.Throwable));
            else if (name.StartsWith("scope")) sb.Append('|').Append(def.Attachment.Zoom);
            return sb.ToString();
        }

        /// <summary>그림을 만든다. 그림이 없는 물건이면 null.</summary>
        public static IconImage Make(ItemDefinition def, ItemInstance inst = null, float scale = Scale)
        {
            string name = NameOf(def);
            if (name == null) return null;
            IconCanvas c;
            switch (name)
            {
                case "gun":
                {
                    // 칸 하나가 46 이고 이름 띠를 뺀 자리에 맞춘다. 줄여 그릴 것을 생각해 조금 크게 굽는다
                    bool flat = def.Height <= 1;
                    c = GearPicture.Gun(GunShape.Build(def, inst, true), def.Weapon.FireInterval, MathF.Min(5, def.Width) * 46f * (flat ? 0.9f : 1.15f), flat ? 64f : 100f, scale);
                    break;
                }
                case "melee":
                {
                    var m = HandShape.Melee(def);
                    bool fist = def.Melee.Kind == MeleeKind.Fist;
                    c = fist ? GearPicture.Bake(m, m.V, m.N, Vector3.UnitX, Vector3.UnitY, 74f, 50f, scale, 0.6f)
                        : GearPicture.Bake(m, m.V, m.N, -Vector3.UnitY, Vector3.UnitX, Math.Max(2, Math.Min(5, def.Width)) * 46f, 50f, scale, 0.6f);
                    break;
                }
                case "throw":
                {
                    var m = HandShape.Throwable(HandShape.ThrowKind(def.Throwable), false);
                    c = GearPicture.Bake(m, m.V, m.N, Vector3.UnitZ, Vector3.UnitY, 74f, 52f, scale, 0.8f);
                    break;
                }
                default:
                    c = Draw(name, def, scale);
                    break;
            }
            return c?.Finish();
        }

        // ── 고르기 ─────────────────────────────

        static readonly Dictionary<string, string> s_ById = new Dictionary<string, string>
        {
            { "med_nanokit", "nano" }, { "med_stim", "syringe" },
            { "food_bar", "bar" }, { "food_can", "can" }, { "drink_water", "water" }, { "drink_soda", "soda" },
            { "crop_veg", "veg" }, { "crop_fruit", "fruit" }, { "crop_herb", "herb" }, { "crop_rare", "spice" },
            { "food_stirfry", "stirfry" }, { "food_garden", "garden" }, { "food_soup", "soup" }, { "food_stew", "stew" },
            { "food_meal", "meal" }, { "food_ration", "lunch" }, { "food_feast", "feast" },
            { "val_crown", "crown" }, { "val_dollhead", "dollhead" }, { "val_music_box", "musicbox" }, { "val_gold_chain", "necklace" },
            { "val_core", "core" }, { "val_gpu", "board" }, { "val_camera", "camera" }, { "val_dress", "dress" }, { "val_eye", "eyebox" },
            { "rel_photo", "photo" }, { "rel_letter", "letter" }, { "rel_toy", "train" }, { "rel_book", "picturebook" }, { "rel_ring", "ringbox" },
            { "rel_tape", "tape" }, { "rel_diary", "diary" }, { "rel_final", "recorder" },
            { "mat_bolts", "bolts" }, { "mat_wire", "wire" }, { "mat_battery", "battery" }, { "mat_fuel", "fuel" }, { "mat_powder", "powder" },
            { "mat_cloth", "cloth" }, { "mat_chem", "flask" }, { "mat_joint", "joint" }, { "key_cache", "key" },
            { "deco_home_table", "table" }, { "deco_home_sofa", "sofa" }, { "deco_home_clock", "clock" }, { "deco_bar_cot", "cot" },
            { "deco_bar_crate", "ammocrate" }, { "deco_bar_flag", "flag" }, { "deco_shop_bench", "bench" }, { "deco_shop_tools", "tools" },
            { "deco_shop_lamp", "lamp" }, { "deco_doll_case", "showcase" }, { "deco_doll_mannequin", "mannequin" }, { "deco_doll_curtain", "curtain" },
            { "deco_cabin_stove", "stove" }, { "deco_cabin_rug", "rug" }, { "deco_cabin_wood", "firewood" }, { "deco_garden_pot", "plant" },
            { "deco_garden_arch", "arch" }, { "deco_garden_cage", "cage" }, { "deco_lib_shelf", "bookshelf" }, { "deco_lib_chair", "armchair" },
            { "deco_lib_globe", "globe" },
        };

        /// <summary>모드 물건의 이름에서 찾는 낱말. 앞의 것이 먼저다. 갈래가 맞을 때만 본다.</summary>
        static readonly (ItemCategory Cat, string Word, string Picture)[] s_Words =
        {
            (ItemCategory.Food, "빵", "bread"), (ItemCategory.Food, "통조림", "can"), (ItemCategory.Food, "과자", "bar"), (ItemCategory.Food, "초코", "bar"),
            (ItemCategory.Food, "에너지 바", "bar"), (ItemCategory.Food, "탄산", "soda"), (ItemCategory.Food, "콜라", "soda"), (ItemCategory.Food, "생수", "water"), (ItemCategory.Food, "물병", "water"),
            (ItemCategory.Food, "수프", "soup"), (ItemCategory.Food, "국", "soup"), (ItemCategory.Food, "찌개", "stew"), (ItemCategory.Food, "도시락", "lunch"),
            (ItemCategory.Food, "과일", "fruit"), (ItemCategory.Food, "사과", "fruit"), (ItemCategory.Food, "채소", "veg"),
            (ItemCategory.Medical, "주사", "syringe"), (ItemCategory.Medical, "붕대", "bandage"),
            (ItemCategory.Valuable, "왕관", "crown"), (ItemCategory.Valuable, "목걸이", "necklace"), (ItemCategory.Valuable, "반지", "ringbox"), (ItemCategory.Valuable, "사진기", "camera"),
            (ItemCategory.Valuable, "카메라", "camera"), (ItemCategory.Valuable, "사진", "photo"), (ItemCategory.Valuable, "편지", "letter"), (ItemCategory.Valuable, "기판", "board"),
            (ItemCategory.Valuable, "테이프", "tape"), (ItemCategory.Valuable, "일지", "diary"), (ItemCategory.Valuable, "일기", "diary"), (ItemCategory.Valuable, "책", "picturebook"),
            (ItemCategory.Valuable, "오르골", "musicbox"), (ItemCategory.Valuable, "인형", "dollhead"),
            (ItemCategory.Material, "볼트", "bolts"), (ItemCategory.Material, "나사", "bolts"), (ItemCategory.Material, "전선", "wire"), (ItemCategory.Material, "전지", "battery"),
            (ItemCategory.Material, "배터리", "battery"), (ItemCategory.Material, "연료", "fuel"), (ItemCategory.Material, "기름", "fuel"), (ItemCategory.Material, "화약", "powder"),
            (ItemCategory.Material, "천", "cloth"), (ItemCategory.Material, "약품", "flask"), (ItemCategory.Material, "관절", "joint"), (ItemCategory.Material, "약초", "herb"), (ItemCategory.Material, "향신료", "spice"),
            (ItemCategory.Furniture, "소파", "sofa"), (ItemCategory.Furniture, "침대", "cot"), (ItemCategory.Furniture, "시계", "clock"), (ItemCategory.Furniture, "깃발", "flag"),
            (ItemCategory.Furniture, "작업대", "bench"), (ItemCategory.Furniture, "책장", "bookshelf"), (ItemCategory.Furniture, "의자", "armchair"), (ItemCategory.Furniture, "화분", "plant"),
            (ItemCategory.Furniture, "난로", "stove"), (ItemCategory.Furniture, "깔개", "rug"), (ItemCategory.Furniture, "등", "lamp"), (ItemCategory.Furniture, "탁", "table"), (ItemCategory.Furniture, "책상", "table"),
        };

        /// <summary>이 물건에 쓸 그림의 이름. 없으면 null (갈래의 흰 그림을 쓴다).</summary>
        public static string NameOf(ItemDefinition def)
        {
            if (def.Id != null && s_ById.TryGetValue(def.Id, out var own)) return own;
            if (def.Id != null && def.Id.StartsWith("rescue_")) return "heart:" + def.Id.Substring(7); // 동료의 핵심 장치: 그 동료의 머리 빛깔
            switch (def.Category)
            {
                case ItemCategory.Weapon: return def.Weapon != null ? "gun" : null;
                case ItemCategory.Melee: return def.Melee != null ? "melee" : null;
                case ItemCategory.Throwable: return def.Throwable != null ? "throw" : null;
                case ItemCategory.Ammo: return AmmoName(def.Ammo);
                case ItemCategory.Attachment: return def.Attachment != null ? AttachmentName(def) : null;
                case ItemCategory.Helmet: return "helmet" + Level(def);
                case ItemCategory.Armor: return "vest" + Level(def);
                case ItemCategory.Boots: return "boots" + Level(def);
                case ItemCategory.Backpack: return def.Backpack != null && def.Backpack.GridWidth * def.Backpack.GridHeight > 20 ? "bagbig" : "bagsmall";
                case ItemCategory.Key: return "key";
            }
            if (def.Name != null)
                foreach (var w in s_Words)
                    if (w.Cat == def.Category && def.Name.Contains(w.Word)) return w.Picture;
            var m = def.Medical;
            if (m == null) return null;
            if (def.Category == ItemCategory.Medical)
            {
                if (m.RestoresDestroyed) return "surgery";
                if (m.HealPool > 0f) return "medkit";
                if (m.FixesFracture) return "splint";
                if (m.PainkillerDuration > 0f) return "pills";
                if (m.StopsHeavyBleeding) return "tourniquet";
                if (m.StopsLightBleeding) return "bandage";
            }
            if (def.Category == ItemCategory.Food) return m.Hydration > m.Energy ? "water" : m.Energy > 0f ? "can" : null;
            return null;
        }

        static int Level(ItemDefinition def) => Math.Max(1, Math.Min(3, (int)def.Tier));

        static string AmmoName(AmmoStats a)
        {
            if (a == null) return null;
            switch (a.Kind)
            {
                case AmmoKind.Buckshot: return "shell";
                case AmmoKind.Slug: return "slug";
                case AmmoKind.Grenade: return "grenade40";
            }
            string cal = a.Caliber ?? "";
            if (cal.EndsWith("g")) return a.Pellets == 1 ? "slug" : "shell";
            // 모르는 구경은 글자에 든 수의 크기로 가늠한다: 세 자리면 소총탄, 한두 자리면 권총탄, 서른이 넘으면 유탄
            int n = 0, digits = 0;
            foreach (char ch in cal) if (ch >= '0' && ch <= '9' && digits < 4) { n = n * 10 + ch - '0'; digits++; }
            if (digits == 2 && n >= 30 && n != 45) return "grenade40";
            string size = digits == 0 || n >= 700 ? "762" : digits >= 3 ? "556" : "9";
            return "round" + size + ":" + a.Kind;
        }

        static string AttachmentName(ItemDefinition def)
        {
            var a = def.Attachment;
            switch (a.Kind)
            {
                case AttachmentKind.IronSight: return "iron";
                case AttachmentKind.RedDot: return "reddot";
                case AttachmentKind.Holo: return "holo";
                case AttachmentKind.Scope: return a.Zoom >= 12f ? "scope16" : a.Zoom >= 6f ? "scope8" : a.Zoom >= 3f || a.Zoom <= 1f ? "scope4" : "scope2";
                case AttachmentKind.Stock: return def.Width <= 1 ? "stockfold" : a.HipSpreadMul > 1f ? "stockcheek" : "stockfixed";
                case AttachmentKind.Magazine: return def.Width >= 2 ? "magdrum" : def.Height <= 1 ? "magquick" : "maglong";
                case AttachmentKind.PistolGrip: return a.AimTimeMul < 1f ? "gripslim" : "griprubber";
                case AttachmentKind.ShortBarrel: return "barrelshort";
                case AttachmentKind.LongBarrel: return "barrellong";
                case AttachmentKind.Suppressor: return "suppressor";
                case AttachmentKind.Compensator: return "comp";
                case AttachmentKind.FlashHider: return "flashhider";
                case AttachmentKind.Choke: return "choke";
                case AttachmentKind.Duckbill: return "duckbill";
                case AttachmentKind.Handguard: return def.Width >= 3 ? "guardlong" : a.RailSlots <= 2 ? "guardshort" : "guard";
                case AttachmentKind.Foregrip: return def.Height >= 2 ? "gripvert" : "gripangle";
                case AttachmentKind.Bipod: return "bipod";
                case AttachmentKind.Laser: return "laser";
                case AttachmentKind.Flashlight: return "light";
                case AttachmentKind.GrenadeLauncher: return "launcher";
                case AttachmentKind.UnderShotgun: return "undershotgun";
            }
            switch (a.Slot) // 종류를 적지 않은 모드 부착물은 자리로 고른다
            {
                case AttachmentSlot.Optic: return a.Zoom > 1f ? "scope4" : "reddot";
                case AttachmentSlot.Stock: return "stockfixed";
                case AttachmentSlot.Magazine: return "maglong";
                case AttachmentSlot.Grip: return "griprubber";
                case AttachmentSlot.Barrel: return "barrellong";
                case AttachmentSlot.Muzzle: return a.NoiseMul < 0.6f ? "suppressor" : "comp";
                case AttachmentSlot.Handguard: return "guard";
            }
            return null;
        }
    }
}
