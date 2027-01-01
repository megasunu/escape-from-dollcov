using System;
using Dollcov.Core.Health;
using Dollcov.Core.Items;
using Dollcov.Core.Profile;

namespace Dollcov.Core.Progress
{
    /// <summary>처음 하는 사람이 한 번씩 해 보는 일. 번호는 저장 파일에 적히므로 바꾸지 않고 뒤에만 더한다.</summary>
    public enum FirstStep
    {
        /// <summary>창고의 총과 방어구를 몸에 갖추기</summary>
        Gear,
        /// <summary>지도를 골라 출격하기</summary>
        Deploy,
        Move,
        Aim,
        Loot,
        Map,
        Extract,
        Shoot,
        Heal,
    }

    /// <summary>다쳤을 때 지금 쓸 수 있는 치료.</summary>
    public enum FirstHeal { None, Bleed, Splint, Medkit }

    /// <summary>길잡이: 마친 단계 기록(프로필의 FirstStepsDone, 단계마다 한 비트)과 은신처에서 보일 단계.</summary>
    public static class FirstSteps
    {
        public const int Count = 9;
        public const int All = (1 << Count) - 1;
        /// <summary>몸이 이보다 덜 상했으면 구급상자를 권하지 않는다.</summary>
        public const float MedkitBelow = 0.85f;

        public static bool Has(int done, FirstStep s) => (done & (1 << (int)s)) != 0;

        /// <summary>단계를 마친 것으로 적는다. 이번에 처음 마쳤으면 true. 출격했다면 장비는 스스로 정한 것이므로 함께 마친다.</summary>
        public static bool Finish(PlayerProfile p, FirstStep s)
        {
            int was = p.FirstStepsDone;
            p.FirstStepsDone |= 1 << (int)s;
            if (s == FirstStep.Deploy) p.FirstStepsDone |= 1 << (int)FirstStep.Gear;
            return p.FirstStepsDone != was;
        }

        public static void Restart(PlayerProfile p) => p.FirstStepsDone = 0;

        /// <summary>저장에서 읽기. 기록이 없는 예전 저장(음수)은 한 번이라도 출격했으면 모두 마친 것으로 본다.</summary>
        public static int FromSave(int saved, int raids) => saved >= 0 ? saved & All : raids > 0 ? All : 0;

        /// <summary>갖출 것을 다 갖췄는가: 총이 있고, 빈 칸에 바로 낄 수 있는 총이나 방어구가 창고에 남아 있지 않다.</summary>
        public static bool GearReady(PlayerProfile p)
        {
            if (!p.Loadout.HasAnyGun) return false;
            return p.Stash.Find(i => (i.Def.Weapon != null || i.Def.Armor != null) && p.Loadout.FreeSlotFor(i.Def).HasValue) == null;
        }

        /// <summary>은신처에서 지금 보일 단계 (없으면 null).</summary>
        public static FirstStep? InHideout(PlayerProfile p)
        {
            if (!Has(p.FirstStepsDone, FirstStep.Gear)) return FirstStep.Gear;
            if (!Has(p.FirstStepsDone, FirstStep.Deploy)) return FirstStep.Deploy;
            return null;
        }

        /// <summary>지금 상처에 쓸 수 있고 지니고 있는 치료 (출혈 → 골절 → 체력 순서).</summary>
        public static FirstHeal HealNeed(HealthModel h, Func<Predicate<ItemInstance>, ItemInstance> find)
        {
            if (h == null || h.IsDead) return FirstHeal.None;
            if ((h.HasHeavyBleeding || MedicalLogic.HasLightBleeding(h)) && MedicalLogic.PickForBleeding(h, find) != null) return FirstHeal.Bleed;
            if (h.HasFixableFracture && find(i => i.Def.Medical != null && i.Def.Medical.FixesFracture) != null) return FirstHeal.Splint;
            if (h.Total < h.TotalMax * MedkitBelow && h.Healable > 0.5f
                && find(i => i.Def.Medical != null && i.Def.Medical.HealPool > 0 && i.Durability > 0) != null) return FirstHeal.Medkit;
            return FirstHeal.None;
        }
    }

    /// <summary>출격 중 길잡이가 살피는 지금 형편.</summary>
    public struct FirstStepsView
    {
        /// <summary>가방·지도·일시 정지처럼 길잡이를 잠시 감출 때.</summary>
        public bool Hidden;
        public bool HasGun;
        public bool EnemySeen;
        public bool CanHeal;
        public bool NearExit;
        public bool TimeShort;
    }

    /// <summary>
    /// 출격 중 어느 한 줄을 보일지 고른다. 적이 보이면 쏘기, 다치면 치료를 먼저 알리고, 나머지는 차례대로 보인다.
    /// 하지 않고 두면 다음 줄로 넘어가고, 한 판에 정해진 횟수만 보여 계속 붙어 있지 않게 한다.
    /// </summary>
    public sealed class FirstStepsGuide
    {
        /// <summary>차례로 보이는 한 줄이 기다리는 시간(초)과 한 판에 다시 나오는 횟수.</summary>
        public const float TurnSeconds = 40f;
        public const int MaxTurns = 2;
        /// <summary>단계를 마친 뒤 다음 줄까지 쉬는 시간, 급한 줄이 깜빡이지 않게 붙잡는 시간.</summary>
        public const float RestSeconds = 1.5f, HoldSeconds = 2.5f;

        static readonly FirstStep[] s_Order = { FirstStep.Move, FirstStep.Aim, FirstStep.Loot, FirstStep.Map, FirstStep.Extract };

        readonly int[] m_Turns = new int[FirstSteps.Count];
        float m_TurnTime, m_Rest = RestSeconds, m_Hold;

        public FirstStep? Current { get; private set; }

        public FirstStep? Tick(int done, in FirstStepsView v, float dt)
        {
            if (Current.HasValue && FirstSteps.Has(done, Current.Value))
            {
                Current = null;
                m_Rest = RestSeconds;
                m_TurnTime = m_Hold = 0f;
            }
            if (v.Hidden) return null;
            if (m_Rest > 0f) { m_Rest -= dt; return null; }

            var urgent = Urgent(done, v);
            if (urgent.HasValue)
            {
                if (urgent != Current && m_Hold > 0f && IsUrgentStep(Current)) { m_Hold -= dt; return Current; }
                if (urgent != Current) { Current = urgent; m_Hold = HoldSeconds; }
                else m_Hold -= dt;
                return Current;
            }
            // 적이 잠깐 가려져도 곧바로 바뀌지 않게 (치료는 상처가 나으면 바로 거둔다)
            if (Current == FirstStep.Shoot && v.HasGun && m_Hold > 0f) { m_Hold -= dt; return Current; }

            var next = InTurn(done, v);
            if (next != Current) Current = next;
            if (next.HasValue)
            {
                m_TurnTime += dt;
                if (m_TurnTime >= TurnSeconds) { m_Turns[(int)next.Value]++; m_TurnTime = 0f; }
            }
            return Current;
        }

        static bool IsUrgentStep(FirstStep? s) => s == FirstStep.Shoot || s == FirstStep.Heal;

        FirstStep? Urgent(int done, in FirstStepsView v)
        {
            if (v.EnemySeen && v.HasGun && !FirstSteps.Has(done, FirstStep.Shoot)) return FirstStep.Shoot;
            if (v.CanHeal && !FirstSteps.Has(done, FirstStep.Heal)) return FirstStep.Heal;
            if (!FirstSteps.Has(done, FirstStep.Extract)
                && (v.TimeShort || (v.NearExit && FirstSteps.Has(done, FirstStep.Move) && FirstSteps.Has(done, FirstStep.Loot)))) return FirstStep.Extract;
            return null;
        }

        /// <summary>아직 하지 않은 것 가운데 가장 적게 보인, 차례가 빠른 단계.</summary>
        FirstStep? InTurn(int done, in FirstStepsView v)
        {
            FirstStep? best = null;
            int fewest = MaxTurns;
            foreach (var s in s_Order)
            {
                if (FirstSteps.Has(done, s) || (s == FirstStep.Aim && !v.HasGun)) continue;
                if (m_Turns[(int)s] < fewest) { fewest = m_Turns[(int)s]; best = s; }
            }
            return best;
        }
    }
}
