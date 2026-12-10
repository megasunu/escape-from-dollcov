using Dollcov.Core.Enemies;

namespace Dollcov.Data
{
    /// <summary>기본 적 수치와 들고 나오는 총.</summary>
    public static class BaseEnemies
    {
        static WeaponChance W(string id, int weight) => new WeaponChance { ItemId = id, Weight = weight };

        public static void Register()
        {
            EnemyDatabase.Register(new EnemyDefinition
            {
                Kind = EnemyKind.Soldier, Name = "인형 병사", CorpseName = "인형 잔해",
                Health = 0.75f, ViewRange = 36f, DamageMul = 0.65f, Skill = 0.55f, SkillRandom = 0.25f, CombatSpeed = 3.2f,
                Weapons = { W("wpn_p9", 32), W("wpn_mp", 12), W("wpn_mk", 20), W("wpn_sg", 16), W("wpn_carbine", 10), W("wpn_ar", 10) },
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
                Weapons = { W("wpn_dmr", 60), W("wpn_bolt", 40) },
            });
            EnemyDatabase.Register(new EnemyDefinition
            {
                Kind = EnemyKind.Elite, Name = "정예 인형", CorpseName = "정예 인형 잔해",
                Health = 1.25f, ViewRange = 46f, DamageMul = 0.85f, Skill = 1f, CombatSpeed = 3.2f, Grenades = 2, LootRichness = 2f,
                Weapons = { W("wpn_ar", 55), W("wpn_dmr", 25), W("wpn_lmg", 20) },
            });
            EnemyDatabase.Register(new EnemyDefinition
            {
                Kind = EnemyKind.Boss, Name = "인형사", CorpseName = "인형사의 잔해",
                Health = 2.4f, ViewRange = 50f, DamageMul = 0.9f, Skill = 1.1f, CombatSpeed = 3.0f, Grenades = 3, LootRichness = 3f,
                Weapons = { W("wpn_ar", 70), W("wpn_sg", 30) },
            });
            EnemyDatabase.Register(new EnemyDefinition
            {
                Kind = EnemyKind.Bomber, Name = "폭탄 인형", CorpseName = "폭탄 인형 잔해",
                Health = 0.5f, ViewRange = 32f, DamageMul = 1f, Skill = 0.8f, CombatSpeed = 4.4f,
            });
        }
    }
}
