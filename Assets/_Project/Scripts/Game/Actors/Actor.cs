using System;
using System.Collections.Generic;
using Dollcov.Core.Health;
using Dollcov.Core.Items;
using UnityEngine;

namespace Dollcov.Game
{
    public enum Team
    {
        Player,
        Enemy,
    }

    /// <summary>
    /// 체력을 가진 모든 존재(플레이어, 적)의 공통 부분.
    /// </summary>
    public abstract class Actor : MonoBehaviour
    {
        public static readonly List<Actor> All = new List<Actor>();

        public Team Team;
        public HealthModel Health { get; protected set; }
        public DollVisual Visual { get; protected set; }
        public bool IsDead => Health == null || Health.IsDead;

        /// <summary>시야 판정에 쓰는 눈 높이 위치.</summary>
        public Vector3 EyePosition => transform.position + Vector3.up * 1.47f;
        public Vector3 ChestPosition => transform.position + Vector3.up * 1.1f;

        public event Action<Actor, DamageResult> OnHurt;
        public event Action<Actor> OnKilled;

        /// <summary>마지막으로 이 존재를 공격한 상대.</summary>
        public Actor LastAttacker { get; private set; }

        protected virtual void OnEnable() => All.Add(this);
        protected virtual void OnDisable() => All.Remove(this);

        /// <summary>몸통 방어구. 없으면 null.</summary>
        protected abstract ItemInstance ArmorItem { get; }

        protected static readonly System.Random s_Rng = new System.Random();
        protected static float Roll() => (float)s_Rng.NextDouble();

        public virtual DamageResult TakeHit(BodyPartType part, float damage, float penetration, Actor attacker, Vector3 hitPoint, Vector3 dir)
        {
            if (IsDead) return default;
            float absorbed = 0f;
            var armor = ArmorItem;
            if (armor != null && armor.Def.Armor != null && armor.Durability > 0f &&
                (part == BodyPartType.Chest || part == BodyPartType.Stomach))
            {
                float strength = armor.Def.Armor.ArmorClass * 0.16f * Mathf.Sqrt(armor.Durability / armor.Def.Armor.MaxDurability);
                float block = Mathf.Clamp(strength - penetration * 0.7f, 0.05f, 0.85f);
                absorbed = damage * block;
                armor.Durability = Mathf.Max(0f, armor.Durability - damage * 0.3f * (1f - penetration * 0.4f));
                damage -= absorbed;
            }

            LastAttacker = attacker;
            var r = Health.ApplyDamage(part, damage, Roll);
            r.ArmorAbsorbed = absorbed;
            Fx.Impact(hitPoint, -dir, new Color(0.95f, 0.85f, 0.8f));
            Sfx.Play(Sfx.Hit, hitPoint, 0.7f);
            OnHurt?.Invoke(this, r);
            OnDamaged(r, attacker, hitPoint);
            if (r.Killed)
            {
                Visual.SetDead();
                Sfx.Play(Sfx.Death, transform.position, 0.8f);
                OnDeath(attacker);
                OnKilled?.Invoke(this);
            }
            return r;
        }

        protected virtual void OnDamaged(DamageResult r, Actor attacker, Vector3 hitPoint) { }
        protected abstract void OnDeath(Actor killer);

        /// <summary>출혈 등 시간 경과로 죽었을 때 호출.</summary>
        protected void CheckDeathFromTick()
        {
            if (Health.IsDead && Visual != null)
            {
                Visual.SetDead();
                Sfx.Play(Sfx.Death, transform.position, 0.8f);
                OnDeath(LastAttacker);
                OnKilled?.Invoke(this);
            }
        }
    }
}
