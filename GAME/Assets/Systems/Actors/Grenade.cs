using Dollcov.Core.Health;
using Dollcov.Core.Items;
using UnityEngine;

namespace Dollcov.Game
{
    /// <summary>던진 수류탄. 시간이 지나면 터져 주변에 피해를 준다.</summary>
    public class Grenade : MonoBehaviour
    {
        Actor m_Owner;
        ThrowableStats m_Stats;
        float m_ExplodeAt;
        bool m_Done;

        public static Vector3 Position(Grenade g) => g.transform.position;
        public static readonly System.Collections.Generic.List<Grenade> Live = new System.Collections.Generic.List<Grenade>();

        public static Grenade Throw(Actor owner, Vector3 from, Vector3 target, ThrowableStats stats)
        {
            var go = new GameObject("수류탄");
            go.AddComponent<SphereCollider>().radius = 0.07f;
            go.layer = Layers.IgnoreRaycast;
            go.transform.position = from;
            int kind = Core.Gear.HandShape.ThrowKind(stats);
            GearView.Put(go.transform, "모양", GearView.Throwable(kind, true), true).transform.localScale = Vector3.one * 1.3f;
            if (RaidWorld.Current != null) go.transform.SetParent(RaidWorld.Current.transform, true);
            var rb = go.AddComponent<Rigidbody>();
            rb.mass = 0.4f;
            // 날아가는 동안은 공기 저항이 없어야 조준 때 보인 자리(Predict)에 떨어진다. 처음 부딪히면 저항을 준다
            rb.linearDamping = 0f;
            rb.angularDamping = 1f;
            rb.collisionDetectionMode = CollisionDetectionMode.Continuous;

            rb.linearVelocity = LaunchVelocity(from, target, stats.ThrowRange, owner.transform.forward);
            rb.angularVelocity = Random.insideUnitSphere * 8f;

            var gr = go.AddComponent<Grenade>();
            gr.m_Owner = owner;
            gr.m_Stats = stats;
            gr.m_ExplodeAt = Time.time + stats.Fuse;
            Live.Add(gr);
            Sfx.Play(Sfx.Throw, from, 0.7f);
            return gr;
        }

        /// <summary>목표 지점까지 35도 포물선으로 던질 속도 (사거리 제한).</summary>
        public static Vector3 LaunchVelocity(Vector3 from, Vector3 target, float range, Vector3 fallbackForward)
        {
            Vector3 to = target - from;
            Vector3 flat = new Vector3(to.x, 0, to.z);
            float dist = Mathf.Min(flat.magnitude, range);
            if (flat.sqrMagnitude < 0.01f) flat = fallbackForward;
            flat.y = 0;
            flat = flat.normalized;
            float angle = 35f * Mathf.Deg2Rad;
            float g = -Physics.gravity.y;
            float h = to.y;
            float denom = 2f * Mathf.Cos(angle) * Mathf.Cos(angle) * (dist * Mathf.Tan(angle) - h);
            float speed = denom > 0.01f ? Mathf.Sqrt(g * dist * dist / denom) : 9f;
            speed = Mathf.Clamp(speed, 3f, 18f);
            return (flat * Mathf.Cos(angle) + Vector3.up * Mathf.Sin(angle)) * speed;
        }

        /// <summary>날아갈 길을 미리 계산한다 (조준 표시용). 마지막 점이 떨어지는 곳.</summary>
        public static int Predict(Vector3 from, Vector3 velocity, Vector3[] points)
        {
            float dt = 0.04f;
            Vector3 p = from, v = velocity;
            points[0] = p;
            int n = 1;
            for (; n < points.Length; n++)
            {
                Vector3 next = p + v * dt;
                v += Physics.gravity * dt;
                if (Physics.Linecast(p, next, out var hit, Layers.ShotMask, QueryTriggerInteraction.Ignore))
                {
                    points[n] = hit.point;
                    return n + 1;
                }
                p = next;
                points[n] = p;
            }
            return n;
        }

        void OnDestroy() => Live.Remove(this);

        void OnCollisionEnter(Collision c)
        {
            if (TryGetComponent<Rigidbody>(out var rb)) rb.linearDamping = 0.2f;
        }

        void Update()
        {
            if (m_Done || Time.time < m_ExplodeAt) return;
            m_Done = true;
            Explode();
            Destroy(gameObject);
        }

        void Explode()
        {
            Vector3 c = transform.position + Vector3.up * 0.2f;
            if (m_Stats.Smoke)
            {
                SmokeCloud.Create(transform.position, m_Stats.Radius, m_Stats.SmokeDuration);
                Noise.Emit(c, 12f, m_Owner);
                return;
            }
            if (m_Stats.Flash)
            {
                Sfx.Blast(c, true);
                Noise.Emit(c, 55f, m_Owner);
                Fx.FlashBang(c);
                TopDownCamera.ShakeAt(c, 0.35f, 14f);
                foreach (var a in Actor.All.ToArray())
                {
                    if (a == null || a.IsDead) continue;
                    float d = Vector3.Distance(c, a.EyePosition);
                    if (d > m_Stats.Radius || !Ballistics.ClearLine(c, a.EyePosition)) continue;
                    if (SmokeCloud.Blocks(c, a.EyePosition)) continue;
                    Vector3 to = c - a.EyePosition; to.y = 0;
                    bool facing = Vector3.Angle(a.transform.forward, to) < 75f;
                    float dur = Mathf.Lerp(5.5f, 1.5f, d / m_Stats.Radius) * (facing ? 1f : 0.35f);
                    a.BlindUntil = Mathf.Max(a.BlindUntil, Time.time + dur);
                }
                return;
            }
            Blast(m_Owner, c, m_Stats.Damage, m_Stats.Radius);
        }

        /// <summary>폭발: 소리, 효과, 반경 안 대상에게 파편 피해.</summary>
        public static void Blast(Actor owner, Vector3 c, float damage, float radius)
        {
            Sfx.Blast(c, false);
            Noise.Emit(c, 70f, owner);
            Fx.Explosion(c, radius, RaidImpacts.Scorches(c));
            RaidImpacts.Blast(c, radius);
            TopDownCamera.ShakeAt(c, 1f, radius * 4f);

            foreach (var a in Actor.All.ToArray())
            {
                if (a == null || a.IsDead) continue;
                float d = Vector3.Distance(c, a.ChestPosition);
                if (d > radius) continue;
                if (!Ballistics.ClearLine(c, a.ChestPosition) && !Ballistics.ClearLine(c, a.transform.position + Vector3.up * 0.4f)) continue;
                float dmg = damage * (1f - d / radius) + 8f;
                // 파편이 여러 부위에 나뉘어 박힌다
                BodyPartType[] parts = { BodyPartType.Chest, BodyPartType.Stomach, BodyPartType.LeftLeg, BodyPartType.RightLeg, BodyPartType.LeftArm, BodyPartType.RightArm };
                for (int i = 0; i < 3 && !a.IsDead; i++)
                {
                    var part = parts[Random.Range(0, parts.Length)];
                    a.TakeHit(part, dmg / 3f, 0.2f, owner, a.ChestPosition, (a.ChestPosition - c).normalized);
                }
            }
        }
    }
}
