using System;

namespace Dollcov.Core.Enemies
{
    /// <summary>싸우기 전의 적이 제자리에서 하는 일.</summary>
    public enum LifeAct
    {
        None,
        /// <summary>둘레를 조금 걷는다.</summary>
        Roam,
        /// <summary>멈춰 서서 둘레를 둘러본다.</summary>
        Look,
        /// <summary>곁의 동료와 마주 서서 이야기한다.</summary>
        Talk,
        /// <summary>모닥불에 손을 쬔다.</summary>
        Warm,
        /// <summary>긴 의자나 소파, 침대에 걸터앉아 쉰다.</summary>
        Sit,
        /// <summary>책상이나 기계 앞에서 무언가를 만진다.</summary>
        Work,
        /// <summary>상자를 살핀다 (물건은 꺼내지 않는다).</summary>
        Check,
        /// <summary>지붕 밑으로 비를 피한다.</summary>
        Shelter,
    }

    /// <summary>할 일을 고르는 데 쓰는 지금 상황. 자리들은 모두 갈 만한 거리에 비어 있는 것만 참이다.</summary>
    public struct LifeInput
    {
        public EnemyKind Kind;
        public bool Night;
        /// <summary>비나 눈보라.</summary>
        public bool Wet;
        /// <summary>지금 지붕 밑에 있다.</summary>
        public bool Covered;
        /// <summary>방금까지 누군가를 찾았다: 아직 쉬지 않는다.</summary>
        public bool Wary;
        /// <summary>둘레에 있는 것: 모닥불, 밤에 켜진 모닥불, 앉을 자리, 켜진 불 곁의 앉을 자리, 만질 것, 상자, 지붕, 한가한 동료.</summary>
        public bool Fire, LitFire, Seat, FireSeat, Desk, Crate, Roof, Mate;
        /// <summary>바로 앞에 한 일 (되풀이를 줄인다).</summary>
        public LifeAct Last;
    }

    /// <summary>
    /// 싸우기 전과 놓친 뒤의 적이 하는 행동의 규칙 (엔진과 무관한 순수 계산). 자리를 찾고 걷는 일은 EnemyAI.Life.cs 가 한다.
    /// 보고 듣는 거리와 싸움의 수치는 여기서 건드리지 않는다.
    /// </summary>
    public static class EnemyLife
    {
        static readonly LifeAct[] s_Acts = (LifeAct[])Enum.GetValues(typeof(LifeAct));

        /// <summary>그 종류의 적이 할 줄 아는 일인지. 저격수는 자리를 지키고, 가위·폭탄 인형은 서성이며 불만 쬔다.</summary>
        public static bool Knows(EnemyKind kind, LifeAct act)
        {
            switch (kind)
            {
                case EnemyKind.Sniper: return act == LifeAct.Look;
                case EnemyKind.Rusher:
                case EnemyKind.Bomber: return act == LifeAct.Roam || act == LifeAct.Look || act == LifeAct.Warm || act == LifeAct.Shelter;
                case EnemyKind.Boss: return act != LifeAct.None && act != LifeAct.Sit;
                default: return act != LifeAct.None;
            }
        }

        /// <summary>그 일을 고를 무게 (0 이면 고르지 않는다).</summary>
        public static float Weight(in LifeInput s, LifeAct act)
        {
            if (!Knows(s.Kind, act)) return 0f;
            if (s.Wary) return act == LifeAct.Look ? 60f : act == LifeAct.Roam ? 40f : 0f;
            bool caught = s.Wet && !s.Covered; // 비를 맞는 중
            if (caught && s.Roof) return act == LifeAct.Shelter ? 90f : act == LifeAct.Roam ? 10f : 0f;
            float w;
            switch (act)
            {
                case LifeAct.Roam: w = s.Wet && s.Covered ? 6f : s.Night && s.LitFire ? 12f : 30f; break; // 비를 피했으면 좀처럼 나가지 않는다
                case LifeAct.Look: w = 16f; break;
                case LifeAct.Talk: w = s.Mate ? 20f : 0f; break;
                case LifeAct.Warm: w = s.Night && s.LitFire ? 60f : s.Fire ? 9f : 0f; break;
                case LifeAct.Sit: w = s.Night && s.FireSeat ? 40f : s.Seat ? 16f : 0f; break;
                case LifeAct.Work: w = s.Desk ? 14f : 0f; break;
                case LifeAct.Check: w = s.Crate ? 9f : 0f; break;
                default: w = 0f; break;
            }
            // 같은 일을 이어 하지 않게. 밤의 불 곁은 오래 머문다
            if (act == s.Last && act != LifeAct.Roam) w *= act == LifeAct.Warm && s.Night && s.LitFire ? 0.7f : 0.3f;
            return w;
        }

        /// <summary>할 일을 고른다. roll 은 0~1 무작위 값.</summary>
        public static LifeAct Choose(in LifeInput s, float roll)
        {
            float sum = 0f;
            foreach (var a in s_Acts) sum += Weight(s, a);
            if (sum <= 0f) return LifeAct.Look;
            float at = Clamp01(roll) * sum;
            var last = LifeAct.Look;
            foreach (var a in s_Acts)
            {
                float w = Weight(s, a);
                if (w <= 0f) continue;
                last = a;
                at -= w;
                if (at < 0f) return a;
            }
            return last;
        }

        /// <summary>그 일을 하는 시간(초).</summary>
        public static float Duration(LifeAct act, bool night, float roll)
        {
            roll = Clamp01(roll);
            switch (act)
            {
                case LifeAct.Look: return 4f + 5f * roll;
                case LifeAct.Talk: return 10f + 12f * roll;
                case LifeAct.Warm: return (18f + 24f * roll) * (night ? 1.6f : 1f);
                case LifeAct.Sit: return 25f + 35f * roll;
                case LifeAct.Work: return 10f + 15f * roll;
                case LifeAct.Check: return 5f + 3f * roll;
                case LifeAct.Shelter: return 12f + 18f * roll;
                default: return 0f;
            }
        }

        /// <summary>제자리에서 이만큼까지만 가서 그 일을 한다 (m). 정예와 우두머리는 지키는 곳에서 멀리 가지 않는다.</summary>
        public static float Reach(EnemyKind kind, LifeAct act, bool night)
        {
            if (kind == EnemyKind.Elite || kind == EnemyKind.Boss) return 8f;
            return act == LifeAct.Shelter || (night && act == LifeAct.Warm) ? 24f : 14f;
        }

        // ── 수상할 때 ─────────────────────────────

        /// <summary>총소리나 폭발처럼 커서 모두가 달려가는 소리인지. 발소리 같은 작은 소리는 한 명만 보러 간다.</summary>
        public static bool AllGo(float noiseRadius) => noiseRadius >= 20f;

        /// <summary>
        /// 소리를 들은 분대 가운데 보러 갈 하나의 번호. already 는 이미 보러 간 이의 번호(없으면 음수).
        /// dist 는 소리까지의 거리, fit 은 보러 갈 만한지 (저격수와 우두머리는 남이 있으면 가지 않는다).
        /// </summary>
        public static int Scout(float[] dist, bool[] fit, int count, int already)
        {
            if (already >= 0 && already < count) return already;
            int best = -1;
            for (int pass = 0; pass < 2 && best < 0; pass++)
                for (int i = 0; i < count; i++)
                    if ((pass == 1 || fit[i]) && (best < 0 || dist[i] < dist[best])) best = i;
            return best;
        }

        /// <summary>남은 이들이 자리를 지키며 소리 난 쪽을 겨누는 시간(초)과, 보러 간 이를 기다리는 가장 긴 시간.</summary>
        public static float GuardTime(float roll) => 9f + 6f * Clamp01(roll);
        public const float GuardMost = 28f;
        /// <summary>한참 못 찾고 돌아온 뒤 경계를 늦추지 않는 시간(초).</summary>
        public static float WaryTime(float roll) => 25f + 20f * Clamp01(roll);
        /// <summary>쓰러진 동료를 보고 놀라 멈칫하는 시간(초)과 곁에 앉아 살피는 시간.</summary>
        public static float Startle(float roll) => 0.6f + 0.6f * Clamp01(roll);
        public static float BodyCheck(float roll) => 2.2f + 1.2f * Clamp01(roll);

        /// <summary>쓰러진 동료를 알아보는 거리 (m). 살아 있는 상대를 알아보는 거리와는 따로다.</summary>
        public static float BodySight(float weather, bool night) => 14f * weather * (night ? 0.7f : 1f);

        static float Clamp01(float v) => v < 0f ? 0f : v > 1f ? 1f : v;
    }
}
