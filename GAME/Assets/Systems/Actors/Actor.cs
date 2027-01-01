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
        /// <summary>섬광에 눈이 먼 시각까지.</summary>
        public float BlindUntil;
        /// <summary>개발용 (화면 찍기 도구): 맞아도 피해를 받지 않는다 (효과는 그대로 보인다).</summary>
        public bool TestInvulnerable;
        public bool Blind => Time.time < BlindUntil;
        /// <summary>전술 손전등 빛에 눈이 부신 시각까지 (잘 맞히지 못한다).</summary>
        public float DazzleUntil;
        public bool Dazzled => Time.time < DazzleUntil;

        /// <summary>시야 판정에 쓰는 눈 높이 위치.</summary>
        public virtual Vector3 EyePosition => transform.position + Vector3.up * 1.47f;
        public virtual Vector3 ChestPosition => transform.position + Vector3.up * 1.1f;
        /// <summary>적에게 보이는 정도 (웅크리기·어둠). 1이 기본.</summary>
        public virtual float Visibility => 1f;

        /// <summary>지금 걸터앉은 의자의 충돌체. 몸이 그 네모 안에 들어가 있으므로 이 이를 쏜 총알은 막지 않는다.</summary>
        public Collider SitsOn { get; protected set; }

        /// <summary>탄을 갈아 넣는 중 (표정이 읽는다).</summary>
        public virtual bool IsReloadingGun => false;
        /// <summary>치료 도구를 쓰는 중 (표정이 읽는다). 인형이 치료 동작을 하면 이 값이 없어도 안다.</summary>
        public virtual bool IsTreating => false;

        public event Action<Actor, DamageResult> OnHurt;
        public event Action<Actor> OnKilled;

        /// <summary>마지막으로 이 존재를 공격한 상대.</summary>
        public Actor LastAttacker { get; private set; }

        protected virtual void OnEnable() => All.Add(this);
        protected virtual void OnDisable() => All.Remove(this);

        /// <summary>해당 부위를 보호하는 방어구. 없으면 null.</summary>
        protected abstract ItemInstance ArmorFor(BodyPartType part);

        protected static readonly System.Random s_Rng = new System.Random();
        protected static float Roll() => (float)s_Rng.NextDouble();

        public virtual DamageResult TakeHit(BodyPartType part, float damage, float penetration, Actor attacker, Vector3 hitPoint, Vector3 dir)
        {
            if (IsDead) return default;
            if (TestInvulnerable) damage = 0f;
            // 머리 방어구는 머리 맞음 피해에 배율을 곱하고, 몸통 방어구는 방호 등급·내구도로 막는다 (Core.Items.ArmorLogic)
            damage = ArmorLogic.Absorb(ArmorFor(part), part, damage, penetration, out float absorbed);

            LastAttacker = attacker;
            var r = Health.ApplyDamage(part, damage, Roll);
            r.ArmorAbsorbed = absorbed;
            Fx.ImpactDoll(hitPoint, dir, absorbed > 0f);
            Sfx.ImpactDoll(hitPoint, absorbed > 0f);
            if (Visual != null) Visual.Flinch(dir, damage / 40f);
            OnHurt?.Invoke(this, r);
            OnDamaged(r, attacker, hitPoint);
            if (r.Killed)
            {
                if (attacker is PlayerController killerPlayer && attacker != this) killerPlayer.RegisterKill(this);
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
                // 맞힌 뒤 피를 흘리다 죽어도 마지막으로 맞힌 플레이어의 처치로 센다
                if (LastAttacker is PlayerController killerPlayer && killerPlayer != this) killerPlayer.RegisterKill(this);
                // 멀리서 쉬느라 모습을 감춘 채 죽었으면 다시 보인다
                if (!Visual.gameObject.activeSelf) Visual.gameObject.SetActive(true);
                Visual.SetDead();
                Sfx.Play(Sfx.Death, transform.position, 0.8f);
                OnDeath(LastAttacker);
                OnKilled?.Invoke(this);
            }
        }
    }
}
