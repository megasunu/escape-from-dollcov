using Dollcov.Core.Health;
using Dollcov.Core.Items;
using UnityEngine;

namespace Dollcov.Game
{
    /// <summary>
    /// 근접 공격 판정 (플레이어와 적이 함께 쓴다). 앞쪽 부채꼴 안에서 닿는 거리에 있는 가장 가까운 상대 하나를 맞힌다.
    /// 무엇으로 얼마나 세게 어디까지 닿는지는 규칙 쪽 <see cref="MeleeLogic"/> 이 정한다.
    /// </summary>
    public static class MeleeStrike
    {
        /// <summary>부채꼴 반각(도).</summary>
        const float HalfAngle = 55f;
        /// <summary>몸 두께만큼 닿는 거리를 늘린다 (몸 중심끼리 잰다).</summary>
        const float BodyRadius = 0.3f;

        /// <summary>
        /// 휘두른다. 맞혔으면 true 와 결과를 돌려준다.
        /// forward 는 휘두르는 쪽 (수평), damageMul 은 공격자의 피해 배율, prefer 가 닿으면 그 상대를 먼저 맞힌다.
        /// </summary>
        public static bool Swing(Actor attacker, Vector3 forward, MeleeAttack atk, float damageMul, Actor prefer, out ShotHit hit)
        {
            hit = default;
            var st = atk.Stats;
            Vector3 from = attacker.transform.position;
            Sfx.Play(Sfx.Swish, from, st.Kind == MeleeKind.Greatsword || st.Kind == MeleeKind.Blunt ? 1f : 0.8f);
            Noise.Emit(from, st.NoiseRadius, attacker);

            forward.y = 0f;
            if (forward.sqrMagnitude < 1e-4f) forward = attacker.transform.forward;
            forward.Normalize();
            float reach = atk.Range + BodyRadius;
            Actor best = null;
            float bestD = float.MaxValue;
            foreach (var a in Actor.All)
            {
                if (a == null || a == attacker || a.IsDead || a.Team == attacker.Team) continue;
                Vector3 to = a.transform.position - from;
                to.y = 0f;
                float d = to.magnitude;
                if (d > reach || Mathf.Abs(a.transform.position.y - from.y) > 1.2f) continue;
                if (d > 0.2f && Vector3.Angle(forward, to) > HalfAngle) continue;
                if (!Ballistics.ClearLine(attacker.ChestPosition, a.ChestPosition)) continue; // 벽 너머는 못 친다
                if (a == prefer) d -= 0.5f;
                if (d < bestD) { bestD = d; best = a; }
            }
            if (best == null) return false;

            var part = MeleeLogic.PickPart(Random.value);
            Vector3 dir = best.transform.position - from;
            dir.y = 0f;
            if (dir.sqrMagnitude < 1e-4f) dir = forward;
            dir.Normalize();
            Vector3 point = best.ChestPosition - dir * 0.15f;
            float dmg = atk.Damage * damageMul;
            var r = best.TakeHit(part, dmg, st.Penetration, attacker, point, dir);
            if (!r.Killed) MeleeLogic.ApplyEffects(best.Health, part, st, () => Random.value, ref r);
            hit = new ShotHit { Victim = best, Killed = r.Killed, Headshot = part == BodyPartType.Head, Point = point, Damage = r.Dealt, Armored = r.ArmorAbsorbed > 0f };
            return true;
        }
    }
}
