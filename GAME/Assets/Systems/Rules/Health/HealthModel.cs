using System;

namespace Dollcov.Core.Health
{
    public enum BodyPartType
    {
        Head,
        Chest,
        Stomach,
        LeftArm,
        RightArm,
        LeftLeg,
        RightLeg,
    }

    public enum BleedLevel
    {
        None,
        Light,
        Heavy,
    }

    public sealed class BodyPartState
    {
        public readonly BodyPartType Type;
        public readonly float Max;
        public float Current;
        public BleedLevel Bleeding;
        public bool Fractured;

        public BodyPartState(BodyPartType type, float max)
        {
            Type = type;
            Max = max;
            Current = max;
        }

        public bool Destroyed => Current <= 0f;
        public bool IsVital => Type == BodyPartType.Head || Type == BodyPartType.Chest;
        public bool IsLimb => Type >= BodyPartType.LeftArm;
        public bool IsLeg => Type == BodyPartType.LeftLeg || Type == BodyPartType.RightLeg;
        public bool IsArm => Type == BodyPartType.LeftArm || Type == BodyPartType.RightArm;
    }

    public struct DamageResult
    {
        public float Dealt;
        public bool Killed;
        public bool CausedBleeding;
        public bool CausedFracture;
        public float ArmorAbsorbed;
    }

    /// <summary>
    /// 부위별 체력 모델. 화면과 무관한 순수 규칙.
    /// </summary>
    public sealed class HealthModel
    {
        public static readonly string[] PartNames = { "머리", "가슴", "배", "왼팔", "오른팔", "왼다리", "오른다리" };

        public readonly BodyPartState[] Parts;
        public bool IsDead { get; private set; }
        public float PainkillerTime;

        public const float MaxEnergy = 100f, MaxHydration = 100f;
        /// <summary>배고픔·목마름을 따지는지 (플레이어만).</summary>
        public bool Metabolism;
        public float Energy = MaxEnergy;
        public float Hydration = MaxHydration;
        /// <summary>초당 소모량: 기력은 약 32분, 수분은 약 24분이면 바닥난다.</summary>
        public float EnergyDrain = MaxEnergy / (32f * 60f);
        public float HydrationDrain = MaxHydration / (24f * 60f);
        public bool Starving => Metabolism && Energy <= 0f;
        public bool Dehydrated => Metabolism && Hydration <= 0f;
        /// <summary>기력이나 수분이 거의 바닥이라 몸이 무거운지.</summary>
        public bool Weak => Metabolism && (Energy < 15f || Hydration < 15f);
        public event Action<DamageResult> Damaged;
        public event Action Died;

        const float LightBleedRate = 0.6f;
        const float HeavyBleedRate = 1.8f;
        const float SpreadFactor = 0.7f;

        public HealthModel(float scale = 1f)
        {
            Parts = new[]
            {
                new BodyPartState(BodyPartType.Head, 35 * scale),
                new BodyPartState(BodyPartType.Chest, 85 * scale),
                new BodyPartState(BodyPartType.Stomach, 70 * scale),
                new BodyPartState(BodyPartType.LeftArm, 60 * scale),
                new BodyPartState(BodyPartType.RightArm, 60 * scale),
                new BodyPartState(BodyPartType.LeftLeg, 65 * scale),
                new BodyPartState(BodyPartType.RightLeg, 65 * scale),
            };
        }

        public BodyPartState this[BodyPartType t] => Parts[(int)t];

        public float Total
        {
            get { float s = 0; foreach (var p in Parts) s += Math.Max(0, p.Current); return s; }
        }

        public float TotalMax
        {
            get { float s = 0; foreach (var p in Parts) s += p.Max; return s; }
        }

        public bool HasPainkiller => PainkillerTime > 0f;
        public bool IsBleeding
        {
            get { foreach (var p in Parts) if (p.Bleeding != BleedLevel.None) return true; return false; }
        }
        public bool HasHeavyBleeding
        {
            get { foreach (var p in Parts) if (p.Bleeding == BleedLevel.Heavy) return true; return false; }
        }
        public bool HasFracture
        {
            get { foreach (var p in Parts) if (p.Fractured) return true; return false; }
        }
        /// <summary>부목으로 고칠 수 있는 골절 (파괴된 부위는 수술이 먼저).</summary>
        public bool HasFixableFracture
        {
            get { foreach (var p in Parts) if (p.Fractured && !p.Destroyed) return true; return false; }
        }
        /// <summary>치료로 채울 수 있는 체력 (파괴된 부위 제외).</summary>
        public float Healable
        {
            get { float s = 0; foreach (var p in Parts) if (!p.Destroyed) s += Math.Max(0, p.Max - p.Current); return s; }
        }
        public bool HasDestroyedLimb
        {
            get { foreach (var p in Parts) if (p.IsLimb && p.Destroyed) return true; return false; }
        }

        /// <summary>이동 속도 배율. 다리 골절·파괴 시 느려진다.</summary>
        public float MovementMultiplier
        {
            get
            {
                if (HasPainkiller) return 0.95f;
                float m = 1f;
                foreach (var p in Parts)
                {
                    if (!p.IsLeg) continue;
                    if (p.Destroyed) m *= 0.6f;
                    else if (p.Fractured) m *= 0.75f;
                }
                return m;
            }
        }

        /// <summary>조준 흔들림 배율. 팔 골절·파괴 시 커진다.</summary>
        public float AimPenalty
        {
            get
            {
                if (HasPainkiller) return 1.1f;
                float m = 1f;
                foreach (var p in Parts)
                {
                    if (!p.IsArm) continue;
                    if (p.Destroyed) m *= 1.8f;
                    else if (p.Fractured) m *= 1.4f;
                }
                return m;
            }
        }

        public bool CanSprint => HasPainkiller || !(this[BodyPartType.LeftLeg].Fractured || this[BodyPartType.RightLeg].Fractured
                                                    || this[BodyPartType.LeftLeg].Destroyed || this[BodyPartType.RightLeg].Destroyed);

        /// <summary>
        /// 피해를 준다. roll01은 0~1 난수 공급자(출혈·골절 판정).
        /// </summary>
        public DamageResult ApplyDamage(BodyPartType type, float amount, Func<float> roll01, bool canCauseEffects = true)
        {
            var r = new DamageResult();
            if (IsDead || amount <= 0) return r;
            var part = this[type];

            if (part.Destroyed)
            {
                if (part.IsVital) { Kill(ref r); return r; }
                Spread(amount * SpreadFactor, part, ref r);
            }
            else
            {
                float before = part.Current;
                part.Current -= amount;
                r.Dealt += Math.Min(before, amount);
                if (part.Current <= 0)
                {
                    float overflow = -part.Current;
                    part.Current = 0;
                    if (part.IsVital) { Kill(ref r); return r; }
                    if (overflow > 0) Spread(overflow * SpreadFactor, part, ref r);
                }
            }

            if (canCauseEffects && !IsDead)
            {
                float bleedChance = Math.Min(0.6f, amount / 70f);
                float roll = roll01();
                if (roll < bleedChance * 0.25f) { part.Bleeding = BleedLevel.Heavy; r.CausedBleeding = true; }
                else if (roll < bleedChance && part.Bleeding == BleedLevel.None) { part.Bleeding = BleedLevel.Light; r.CausedBleeding = true; }

                if (part.IsLimb && amount >= 12 && !part.Fractured && roll01() < 0.18f)
                {
                    part.Fractured = true;
                    r.CausedFracture = true;
                }
            }

            Damaged?.Invoke(r);
            return r;
        }

        void Spread(float amount, BodyPartState source, ref DamageResult r)
        {
            int alive = 0;
            foreach (var p in Parts) if (p != source && !p.Destroyed) alive++;
            if (alive == 0) { Kill(ref r); return; }
            float each = amount / alive;
            foreach (var p in Parts)
            {
                if (p == source || p.Destroyed) continue;
                float before = p.Current;
                p.Current -= each;
                r.Dealt += Math.Min(before, each);
                if (p.Current <= 0)
                {
                    p.Current = 0;
                    if (p.IsVital) { Kill(ref r); return; }
                }
            }
        }

        void Kill(ref DamageResult r)
        {
            if (IsDead) return;
            IsDead = true;
            r.Killed = true;
            Damaged?.Invoke(r);
            Died?.Invoke();
        }

        public void Tick(float dt)
        {
            if (IsDead) return;
            if (PainkillerTime > 0) PainkillerTime = Math.Max(0, PainkillerTime - dt);
            if (Metabolism)
            {
                Energy = Math.Max(0f, Energy - EnergyDrain * dt);
                Hydration = Math.Max(0f, Hydration - HydrationDrain * dt);
                // 바닥나면 배가 서서히 상한다 (둘 다면 두 배)
                float starve = (Starving ? 0.35f : 0f) + (Dehydrated ? 0.5f : 0f);
                if (starve > 0f)
                {
                    ApplyDamage(BodyPartType.Stomach, starve * dt, () => 1f, false);
                    if (IsDead) return;
                }
            }
            foreach (var p in Parts)
            {
                if (p.Bleeding == BleedLevel.None) continue;
                float rate = p.Bleeding == BleedLevel.Heavy ? HeavyBleedRate : LightBleedRate;
                float dmg = rate * dt;
                if (p.Destroyed)
                {
                    var dummy = new DamageResult();
                    Spread(dmg * SpreadFactor, p, ref dummy);
                }
                else
                {
                    p.Current -= dmg;
                    if (p.Current <= 0)
                    {
                        p.Current = 0;
                        var dummy = new DamageResult();
                        if (p.IsVital) Kill(ref dummy);
                    }
                }
                if (IsDead) return;
            }
        }

        /// <summary>파괴되지 않은 부위들을 고르게 회복한다. 실제 회복량을 돌려준다.</summary>
        public float Heal(float amount)
        {
            float used = 0;
            // 가장 비율이 낮은 부위부터 조금씩
            for (int guard = 0; guard < 200 && amount - used > 0.01f; guard++)
            {
                BodyPartState worst = null;
                float worstRatio = 1f;
                foreach (var p in Parts)
                {
                    if (p.Destroyed || p.Current >= p.Max) continue;
                    float ratio = p.Current / p.Max;
                    if (ratio < worstRatio) { worstRatio = ratio; worst = p; }
                }
                if (worst == null) break;
                float step = Math.Min(Math.Min(5f, amount - used), worst.Max - worst.Current);
                worst.Current += step;
                used += step;
            }
            return used;
        }

        public bool StopBleeding(bool light, bool heavy)
        {
            // 심한 출혈 우선
            if (heavy)
                foreach (var p in Parts)
                    if (p.Bleeding == BleedLevel.Heavy) { p.Bleeding = BleedLevel.None; return true; }
            if (light)
                foreach (var p in Parts)
                    if (p.Bleeding == BleedLevel.Light) { p.Bleeding = BleedLevel.None; return true; }
            return false;
        }

        public bool FixFracture()
        {
            foreach (var p in Parts)
                if (p.Fractured && !p.Destroyed) { p.Fractured = false; return true; }
            return false;
        }

        /// <summary>파괴된 팔다리 하나를 1 체력으로 되살린다.</summary>
        public bool RestoreDestroyed()
        {
            foreach (var p in Parts)
                if (p.IsLimb && p.Destroyed)
                {
                    p.Current = Math.Max(1f, p.Max * 0.15f);
                    p.Fractured = false;
                    p.Bleeding = BleedLevel.None;
                    return true;
                }
            return false;
        }

        public void FullRestore()
        {
            IsDead = false;
            PainkillerTime = 0;
            Energy = MaxEnergy;
            Hydration = MaxHydration;
            foreach (var p in Parts)
            {
                p.Current = p.Max;
                p.Bleeding = BleedLevel.None;
                p.Fractured = false;
            }
        }
    }
}
