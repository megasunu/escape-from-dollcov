using Dollcov.Core.Enemies;
using UnityEngine;

namespace Dollcov.Game
{
    /// <summary>개발용 (화면 찍기 도구): 이 지도의 차림새를 갈래마다 한 명씩 보여 준다.</summary>
    public partial class EnemyAI
    {
        /// <summary>주인공 앞에 병사 셋과 나머지 갈래를 두 줄로 늘어세운다. 모두 주인공 쪽을 보고 한동안 서 있는다.</summary>
        static void TestLineup(Vector3 me)
        {
            EnemyKind[] row = { EnemyKind.Soldier, EnemyKind.Soldier, EnemyKind.Soldier, EnemyKind.Rusher, EnemyKind.Sniper, EnemyKind.Elite, EnemyKind.Boss, EnemyKind.Bomber };
            for (int i = 0; i < row.Length; i++)
            {
                var at = me + new Vector3((i % 4 - 1.5f) * 1.5f, 0f, 2.6f + i / 4 * 2.2f);
                var e = Spawn(RaidWorld.Current.transform, at, new System.Random(), row[i]);
                if (e == null) continue;
                RaidWorld.Current.Enemies.Add(e);
                e.transform.rotation = Quaternion.LookRotation(Vector3.back);
                e.m_WaitUntil = Time.time + 60f;
            }
        }
    }
}
