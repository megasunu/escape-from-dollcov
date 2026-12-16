using System.Collections.Generic;
using Dollcov.Core.Appearance;
using Dollcov.Core.Enemies;

namespace Dollcov.Data
{
    /// <summary>기본 적 수치와 들고 나오는 총·근접 무기.</summary>
    public static class BaseEnemies
    {
        static WeaponChance W(string id, int weight) => new WeaponChance { ItemId = id, Weight = weight };

        public static void Register()
        {
            EnemyDatabase.Register(new EnemyDefinition
            {
                Kind = EnemyKind.Soldier, Name = "인형 병사", CorpseName = "인형 잔해",
                Health = 0.75f, ViewRange = 36f, DamageMul = 0.65f, Skill = 0.55f, SkillRandom = 0.25f, CombatSpeed = 3.2f,
                Weapons = { W("wpn_hg_t1", 32), W("wpn_hg_t2", 12), W("wpn_smg_t2", 20), W("wpn_sg_t2", 16), W("wpn_ar_t1", 10), W("wpn_ar_t2", 10) },
                MeleeChance = 30, BayonetChance = 15,
                MeleeWeapons = { W("mel_kitchen", 45), W("mel_dagger", 20), W("mel_knuckle", 20), W("mel_bat", 15) },
            });
            EnemyDatabase.Register(new EnemyDefinition
            {
                Kind = EnemyKind.Rusher, Name = "가위 인형", CorpseName = "가위 인형 잔해",
                Health = 0.6f, ViewRange = 30f, DamageMul = 1f, Skill = 0.8f, CombatSpeed = 4.9f,
            });
            EnemyDatabase.Register(new EnemyDefinition
            {
                Kind = EnemyKind.Sniper, Name = "저격 인형", CorpseName = "저격 인형 잔해",
                Health = 0.7f, ViewRange = 62f, DamageMul = 0.75f, Skill = 0.9f, CombatSpeed = 2.4f, LootRichness = 1.3f,
                Weapons = { W("wpn_dmr_t2", 60), W("wpn_sr_t2", 40) },
                MeleeChance = 25,
                MeleeWeapons = { W("mel_kitchen", 50), W("mel_dagger", 50) },
            });
            EnemyDatabase.Register(new EnemyDefinition
            {
                Kind = EnemyKind.Elite, Name = "정예 인형", CorpseName = "정예 인형 잔해",
                Health = 1.25f, ViewRange = 46f, DamageMul = 0.85f, Skill = 1f, CombatSpeed = 3.2f, Grenades = 2, LootRichness = 2f,
                Weapons = { W("wpn_ar_t2", 55), W("wpn_dmr_t2", 25), W("wpn_mg_t2", 20) },
                MeleeChance = 70, BayonetChance = 40,
                MeleeWeapons = { W("mel_combat", 60), W("mel_dagger", 25), W("mel_katana", 15) },
            });
            EnemyDatabase.Register(new EnemyDefinition
            {
                Kind = EnemyKind.Boss, Name = "인형사", CorpseName = "인형사의 잔해",
                Health = 2.4f, ViewRange = 50f, DamageMul = 0.9f, Skill = 1.1f, CombatSpeed = 3.0f, Grenades = 3, LootRichness = 3f,
                Weapons = { W("wpn_ar_t2", 70), W("wpn_sg_t2", 30) },
                MeleeChance = 100, BayonetChance = 30,
                MeleeWeapons = { W("mel_rose", 50), W("mel_katana", 30), W("mel_zweihander", 20) },
            });
            EnemyDatabase.Register(new EnemyDefinition
            {
                Kind = EnemyKind.Bomber, Name = "폭탄 인형", CorpseName = "폭탄 인형 잔해",
                Health = 0.5f, ViewRange = 32f, DamageMul = 1f, Skill = 0.8f, CombatSpeed = 4.4f,
            });
            RegisterBodies();
        }

        const string DollHair = "#3F3236, #5A3A34, #6E5148, #44404A, #7A6A5E";
        const string Porcelain = "#E8E6EA, #DEDAD6, #F0ECE8, #D8D4DC";
        const string RedEye = "#FF2619";

        /// <summary>적 인형의 공통 몸: 도자기 피부, 구체 관절, 붉게 빛나는 눈.</summary>
        static BodyRule Doll(Dictionary<string, string> fix = null, Dictionary<string, string> pools = null, Dictionary<string, string> colors = null)
        {
            var r = new BodyRule();
            r.Fixed[BodyRegions.SkinMat] = "porcelain";
            r.Fixed[BodyRegions.Joints] = "ball";
            r.Fixed[BodyRegions.Iris] = "glow";
            r.Pools[BodyRegions.HairBack] = "twin:3, bob:3, pony:2, long:2";
            r.Pools[BodyRegions.HairFront] = "front_straight:3, front_swept:2, front_parted:2";
            r.Pools[BodyRegions.HairSide] = "side_short:3, side_ear:2, side_none:1";
            r.Pools[BodyRegions.Face] = "face_round:2, face_slim:2, face_square:1";
            r.Pools[BodyRegions.Eyes] = "eyes_round:2, eyes_sharp:2, eyes_half:1, eyes_glass:2";
            r.Pools[BodyRegions.Mouth] = "mouth_small:3, mouth_seam:2";
            r.Pools[BodyRegions.Expression] = "expr_neutral:4, expr_pout:1";
            r.ColorPools[BodyColors.Skin] = Porcelain;
            r.ColorPools[BodyColors.Hair] = DollHair;
            r.ColorPools[BodyColors.Iris] = RedEye;
            r.ColorPools[BodyColors.Lips] = "#B05060, #8E4A58";
            r.ParamPools["body.height"] = "0.96~1.04";
            r.ParamPools["eyes.size"] = "0.95~1.1";
            if (fix != null) foreach (var kv in fix) r.Fixed[kv.Key] = kv.Value;
            if (pools != null) foreach (var kv in pools) r.Pools[kv.Key] = kv.Value;
            if (colors != null) foreach (var kv in colors) r.ColorPools[kv.Key] = kv.Value;
            return r;
        }

        static void RegisterBodies()
        {
            EnemyDatabase.Get(EnemyKind.Soldier).Body = Doll();
            EnemyDatabase.Get(EnemyKind.Rusher).Body = Doll(
                new Dictionary<string, string> { [BodyRegions.Mouth] = "mouth_fang", [BodyRegions.Eyes] = "eyes_round", [BodyRegions.Expression] = "expr_smile" },
                null, new Dictionary<string, string> { [BodyColors.Hair] = "#2A2228, #F2E09E, #FAA8C7" });
            EnemyDatabase.Get(EnemyKind.Rusher).Body.ParamPools["eyes.size"] = "1.12~1.2";
            var sniper = Doll(new Dictionary<string, string> { [BodyRegions.Eyes] = "eyes_half" });
            sniper.RightIris = "#FF2619,#400000,mech";
            EnemyDatabase.Get(EnemyKind.Sniper).Body = sniper;
            EnemyDatabase.Get(EnemyKind.Elite).Body = Doll(
                new Dictionary<string, string> { [BodyRegions.Build] = "build_fit", [BodyRegions.Marks] = "crack", [BodyRegions.Eyes] = "eyes_sharp" },
                new Dictionary<string, string> { [BodyRegions.HairBack] = "long:2, pony:2, bob:1" },
                new Dictionary<string, string> { [BodyColors.Hair] = "#E6E6EB, #F2F2F5" });
            EnemyDatabase.Get(EnemyKind.Bomber).Body = Doll(
                new Dictionary<string, string>
                {
                    [BodyRegions.SkinMat] = "cloth", [BodyRegions.Joints] = "stitch", [BodyRegions.HairBack] = "bob",
                    [BodyRegions.HairSide] = "side_none", [BodyRegions.Mouth] = "mouth_seam",
                },
                null, new Dictionary<string, string> { [BodyColors.Skin] = "#E3D2BC, #D9C6AE", [BodyColors.Hair] = "#8A5A3A, #C46A3A" });
            // 인형사는 모두 고정
            var boss = new BodyRule();
            boss.Fixed[BodyRegions.HairBack] = "buns";
            boss.Fixed[BodyRegions.HairFront] = "front_parted";
            boss.Fixed[BodyRegions.HairSide] = "side_long";
            boss.Fixed[BodyRegions.Eyes] = "eyes_glass";
            boss.Fixed[BodyRegions.Iris] = "ring";
            boss.Fixed[BodyRegions.Lashes] = "lash_long";
            boss.Fixed[BodyRegions.Face] = "face_slim";
            boss.Fixed[BodyRegions.SkinMat] = "porcelain";
            boss.Fixed[BodyRegions.Joints] = "ball";
            boss.Fixed[BodyRegions.Expression] = "expr_smile";
            boss.ColorPools[BodyColors.Skin] = "#F2EEEC";
            boss.ColorPools[BodyColors.Hair] = "#F2CC59";
            boss.ColorPools[BodyColors.Iris] = "#BF4DFF";
            boss.ColorPools[BodyColors.Iris2] = "#F2CC59";
            boss.ColorPools[BodyColors.Lips] = "#7A2F4F";
            EnemyDatabase.Get(EnemyKind.Boss).Body = boss;
        }
    }
}
