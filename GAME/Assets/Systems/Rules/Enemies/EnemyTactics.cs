using System;

namespace Dollcov.Core.Enemies
{
    /// <summary>교전 중 적이 고르는 행동.</summary>
    public enum Tactic
    {
        /// <summary>엄폐물이 없으면 옆걸음으로 움직이며 쏜다.</summary>
        Fight,
        /// <summary>엄폐물 뒤에서 몸을 숨겼다 드러내며 쏜다.</summary>
        Cover,
        /// <summary>엄폐물 뒤로 물러나 재장전한다.</summary>
        Reload,
        /// <summary>크게 다쳐 상대에게서 멀어지거나 숨는다.</summary>
        Retreat,
        /// <summary>안전한 자리에서 응급 처치를 한다.</summary>
        Heal,
        /// <summary>옆으로 돌아 들어간다 (분대가 여럿일 때 일부만).</summary>
        Flank,
        /// <summary>상대에게 곧장 달려든다 (가위·폭탄 인형).</summary>
        Rush,
    }

    /// <summary>행동을 고르는 데 쓰는 지금 상황.</summary>
    public struct TacticInput
    {
        /// <summary>남은 체력 비율 (0~1).</summary>
        public float Health;
        /// <summary>탄창에 남은 탄 비율 (0~1).</summary>
        public float Ammo;
        public bool Reloading;
        /// <summary>가까이에 쓸 만한 엄폐물이 있는지 (이미 차지한 것 포함).</summary>
        public bool CoverNear;
        /// <summary>지금 엄폐물 뒤에 있는지.</summary>
        public bool InCover;
        public bool TargetVisible;
        /// <summary>남은 응급 처치 도구 수.</summary>
        public int Meds;
        /// <summary>마지막으로 맞은 뒤 지난 시간(초).</summary>
        public float SinceHurt;
        /// <summary>분대 안에서 옆으로 돌 차례인지 (<see cref="EnemyTactics.FlankSide"/> 가 0 이 아님).</summary>
        public bool Flanker;
        /// <summary>근접·자폭 인형.</summary>
        public bool Melee;
        /// <summary>이번 교전에서 물러나 숨어 있던 시간 합(초). 치료 도구 없이 너무 오래 숨으면 다시 싸운다.</summary>
        public float RetreatedFor;
    }

    /// <summary>
    /// 적의 판단 규칙 (엔진과 무관한 순수 계산이라 규칙 검사로 확인한다).
    /// 실제 길찾기·시야 판정은 게임 쪽(EnemyAI)이 하고, 여기서는 무엇을 할지만 정한다.
    /// </summary>
    public static class EnemyTactics
    {
        /// <summary>이 체력 비율 아래면 물러난다.</summary>
        public const float RetreatHealth = 0.32f;
        /// <summary>이 체력 비율 아래면 엄폐를 우선한다.</summary>
        public const float CautiousHealth = 0.6f;
        /// <summary>응급 처치 한 번에 되찾는 체력 비율.</summary>
        public const float HealAmount = 0.35f;
        /// <summary>응급 처치에 걸리는 시간(초).</summary>
        public const float HealTime = 3.2f;
        /// <summary>치료 도구 없이 물러나 숨어 있는 최대 시간(초).</summary>
        public const float MaxRetreat = 6f;
        /// <summary>엄폐 자리 겹침이 이만큼이면 그 자리는 이미 찼다고 본다.</summary>
        public const float MaxCrowd = 0.6f;

        /// <summary>적이 지니고 쓰는 응급 처치 도구의 물건 번호 (쓰러지면 남은 만큼 잔해에 들어간다).</summary>
        public const string MedItem = "med_kit";

        /// <summary>
        /// 쓰러진 적의 잔해에 남는 응급 처치 도구 수. 치료하던 중에 쓰러지면 뜯은 도구 하나는 못 쓰게 되어 빠진다.
        /// </summary>
        public static int CorpseMeds(int carried, bool healing)
        {
            int n = carried - (healing ? 1 : 0);
            return n > 0 ? n : 0;
        }

        /// <summary>지금 상황에서 할 행동을 고른다.</summary>
        public static Tactic Choose(in TacticInput s)
        {
            if (s.Melee) return Tactic.Rush;
            // 크게 다쳤을 때: 안전하면 치료, 아니면 물러난다
            if (s.Health < RetreatHealth)
            {
                if (s.Meds > 0 && (s.InCover || !s.TargetVisible) && s.SinceHurt > 1.2f) return Tactic.Heal;
                if (s.RetreatedFor < MaxRetreat || s.SinceHurt < 2f) return Tactic.Retreat;
                // 치료할 수 없고 충분히 숨었으면 궁지에 몰려 엄폐물 뒤에서 버틴다 (옆돌기는 하지 않음)
                if (s.Reloading || s.Ammo <= 0f) return s.CoverNear ? Tactic.Reload : Tactic.Fight;
                return s.CoverNear ? Tactic.Cover : Tactic.Fight;
            }
            // 탄이 떨어졌거나 갈고 있으면 숨어서 간다 (숨을 데가 없으면 움직이며 간다)
            if (s.Reloading || s.Ammo <= 0f) return s.CoverNear ? Tactic.Reload : Tactic.Fight;
            // 다친 상태로 숨어 있고 상대가 안 보이면 틈을 봐서 치료
            if (s.Health < CautiousHealth && s.Meds > 0 && s.InCover && !s.TargetVisible && s.SinceHurt > 2.5f) return Tactic.Heal;
            if (s.Flanker) return Tactic.Flank;
            return s.CoverNear ? Tactic.Cover : Tactic.Fight;
        }

        /// <summary>
        /// 같은 상대와 싸우는 분대(count 명) 안에서 상대와 가까운 순서가 rank(0부터)인 적이 옆으로 돌지 정한다.
        /// 0: 돌지 않음, -1: 왼쪽, +1: 오른쪽. 가장 가까운 하나는 정면에서 붙잡아 두고, 그다음 몇이 좌우로 번갈아 돈다.
        /// </summary>
        public static int FlankSide(int rank, int count)
        {
            if (count < 2 || rank <= 0 || rank >= count) return 0;
            int flankers = count <= 3 ? 1 : count <= 6 ? 2 : 3;
            if (rank > flankers) return 0;
            return rank % 2 == 1 ? 1 : -1;
        }

        /// <summary>
        /// 엄폐 자리 점수 (작을수록 좋다, 쓸 수 없으면 <see cref="float.MaxValue"/>).
        /// fromSelf: 지금 자리에서 거리, toThreat: 상대와의 거리, preferred: 이 총으로 싸우기 좋은 거리,
        /// hidesStanding: 서도 가려지는지 (높은 엄폐), canFire: 그 자리(또는 옆으로 한 걸음)에서 상대를 쏠 수 있는지,
        /// wantHide: 쏘기보다 숨기가 목적인지 (재장전·후퇴·치료), crowd: 다른 적이 이미 차지한 자리와 겹치는 정도의 합
        /// (한 명이 바로 그 자리면 1). <see cref="MaxCrowd"/> 이상이면 쓰지 않는다 (작은 상자 하나에 여럿이 몰리지 않게).
        /// </summary>
        public static float CoverScore(float fromSelf, float toThreat, float preferred, bool hidesStanding, bool canFire, bool wantHide, float crowd)
        {
            if (fromSelf > 14f || toThreat < 3.5f) return float.MaxValue;
            if (!wantHide && !canFire) return float.MaxValue;
            if (crowd >= MaxCrowd) return float.MaxValue;
            float score = fromSelf;
            if (wantHide)
            {
                // 멀수록, 높을수록 안전하다
                score += Math.Max(0f, 14f - toThreat) * 0.6f;
                if (!hidesStanding) score += 2f;
            }
            else
            {
                // 싸우기 좋은 거리에 가깝게. 상대 쪽으로 너무 다가가는 자리는 싫다
                score += Math.Abs(toThreat - preferred) * 0.35f;
                if (toThreat < 6f) score += (6f - toThreat) * 1.5f;
            }
            score += crowd * 12f;
            return score;
        }

        /// <summary>
        /// 상대를 처음 보고 쏘기 시작할 때까지 걸리는 시간(초). skill: 사격 실력, difficulty: 난이도 배수
        /// (쉬움 1.5, 보통 1, 어려움 0.75), roll: 0~1 무작위 값, alerted: 이미 교전 중이었는지 (다시 보이면 더 빠르다).
        /// </summary>
        public static float ReactionTime(float skill, float difficulty, float roll, bool alerted)
        {
            roll = Clamp01(roll);
            float baseT = alerted ? 0.2f + 0.25f * roll : 0.45f + 0.5f * roll;
            return baseT / Math.Max(0.5f, skill) * difficulty;
        }

        /// <summary>
        /// 조준 오차(도). sightTime: 상대를 계속 본 시간(초), 길게 볼수록 정확해진다. sniper 는 오래 보면 훨씬 정확하다.
        /// difficulty: 난이도 배수 (쉬움 1.35, 보통 1, 어려움 0.8). moving: 쏘는 쪽이 움직이는 중이면 더 빗나간다.
        /// </summary>
        public static float AimError(float sightTime, float skill, bool sniper, float difficulty, bool moving)
        {
            float err = Lerp(8f, 1.8f, Clamp01(sightTime / 2.5f)) / Math.Max(0.4f, skill);
            if (sniper) err *= Lerp(1.2f, 0.35f, Clamp01(sightTime / 3f));
            if (moving) err *= 1.25f;
            return err * difficulty;
        }

        /// <summary>소리가 들렸을 때 그쪽을 살피러 가기 전에 멈춰 귀 기울이는 시간(초). 총소리처럼 큰 소리일수록 빨리 움직인다.</summary>
        public static float ListenPause(float noiseRadius, float roll)
        {
            float loud = Clamp01((noiseRadius - 6f) / 30f);
            return Lerp(1.4f, 0.35f, loud) * (0.75f + 0.5f * Clamp01(roll));
        }

        /// <summary>들은 소리 자리를 얼마나 잘못 짐작하는지 (미터). 멀수록, 작은 소리일수록 크다.</summary>
        public static float HearingError(float distance, float noiseRadius)
        {
            if (noiseRadius <= 0f) return 0f;
            float far = Clamp01(distance / noiseRadius);
            return 1f + far * 5f;
        }

        /// <summary>총구 불꽃이 작으면(소염기) 소리로 짐작한 자리가 더 빗나간다. 불꽃 40%면 오차 1.6배.</summary>
        public static float FlashGuessMul(float flashMul) => 1f + (1f - Clamp01(flashMul));

        static float Clamp01(float v) => v < 0f ? 0f : v > 1f ? 1f : v;
        static float Lerp(float a, float b, float t) => a + (b - a) * t;
    }
}
