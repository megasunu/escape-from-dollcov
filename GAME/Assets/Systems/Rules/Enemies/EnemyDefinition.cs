using System.Collections.Generic;
using Dollcov.Core.Appearance;

namespace Dollcov.Core.Enemies
{
    /// <summary>적 행동 방식. 새 방식은 코드가 필요하지만, 수치는 자료(EnemyDefinition)로 바꿀 수 있다.</summary>
    public enum EnemyKind
    {
        /// <summary>총을 든 일반 인형 병사</summary>
        Soldier,
        /// <summary>큰 가위를 들고 돌진하는 인형</summary>
        Rusher,
        /// <summary>멀리서 쏘는 저격 인형</summary>
        Sniper,
        /// <summary>방탄 장비를 갖춘 정예 인형 (수류탄 사용)</summary>
        Elite,
        /// <summary>우두머리 "인형사". 정예 호위를 거느린다.</summary>
        Boss,
        /// <summary>등에 폭탄을 메고 달려와 터지는 인형. 쓰러뜨려도 터진다.</summary>
        Bomber,
    }

    public sealed class WeaponChance
    {
        public string ItemId;
        public int Weight;
    }

    /// <summary>적 한 종류의 수치.</summary>
    public sealed class EnemyDefinition
    {
        public EnemyKind Kind;
        public string Name;
        /// <summary>쓰러진 뒤 뒤질 수 있는 잔해의 이름.</summary>
        public string CorpseName;
        /// <summary>체력 배수 (1 = 플레이어와 같음).</summary>
        public float Health = 0.75f;
        public float ViewRange = 36f;
        public float DamageMul = 0.65f;
        /// <summary>사격 실력. SkillRandom 만큼 무작위로 더해진다.</summary>
        public float Skill = 0.55f;
        public float SkillRandom;
        public float CombatSpeed = 3.2f;
        public int Grenades;
        /// <summary>잔해에서 나오는 물건 양 배수.</summary>
        public float LootRichness = 1f;
        /// <summary>들고 나오는 총과 그 가중치. 비우면 맨손(근접·자폭).</summary>
        public List<WeaponChance> Weapons = new List<WeaponChance>();
        /// <summary>근접 무기 칸(3번)에 차고 나올 확률(0~100).</summary>
        public int MeleeChance;
        /// <summary>차고 나오는 근접 무기와 그 가중치. 보조무기 근접 무기면 가까이 붙었을 때 바로 휘두른다.</summary>
        public List<WeaponChance> MeleeWeapons = new List<WeaponChance>();
        /// <summary>근접 무기가 총검이 될 수 있고 총에 총검 자리가 있으면, 총검으로 끼워 나올 확률(0~100).</summary>
        public int BayonetChance;
        /// <summary>육체를 뽑는 규칙 (종류를 구분하는 모습은 고정, 나머지는 무작위).</summary>
        public BodyRule Body = new BodyRule();

        /// <summary>0~99 사이 값으로 총을 고른다.</summary>
        public string PickWeapon(int roll100) => Pick(Weapons, roll100);

        /// <summary>0~99 사이 값으로 근접 무기를 고른다 (차고 나올지는 MeleeChance 로 따로 정한다).</summary>
        public string PickMelee(int roll100) => Pick(MeleeWeapons, roll100);

        static string Pick(List<WeaponChance> list, int roll100)
        {
            int total = 0;
            foreach (var w in list) total += w.Weight;
            if (total <= 0) return null;
            int r = roll100 * total / 100;
            foreach (var w in list)
            {
                if (r < w.Weight) return w.ItemId;
                r -= w.Weight;
            }
            return list[list.Count - 1].ItemId;
        }
    }

    /// <summary>적 수치 등록부. 목록은 Data/Enemies 에 있다.</summary>
    public static class EnemyDatabase
    {
        static readonly List<EnemyDefinition> s_All = new List<EnemyDefinition>();
        static readonly EnemyDefinition s_Fallback = new EnemyDefinition { Name = "인형", CorpseName = "인형 잔해" };

        public static IReadOnlyList<EnemyDefinition> All => s_All;

        public static EnemyDefinition Get(EnemyKind k)
        {
            foreach (var e in s_All) if (e.Kind == k) return e;
            return s_Fallback;
        }

        public static void Register(EnemyDefinition e) => Registry.Put(s_All, e, x => x.Kind.ToString());
        public static void Clear() => s_All.Clear();
    }
}
