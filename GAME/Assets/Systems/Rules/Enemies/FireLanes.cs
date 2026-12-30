using System;

namespace Dollcov.Core.Enemies
{
    /// <summary>
    /// 사선(쏘는 이와 상대를 잇는 선)과 옆돌기 규칙. 동료가 내 사선에 있으면 쏘지 않고,
    /// 옆으로 돌 때는 동료가 쏘는 선을 가로막지 않는 쪽을 고른다.
    /// </summary>
    public static class FireLanes
    {
        /// <summary>사선에서 이만큼 안이면 가로막은 것으로 본다 (몸 반지름에 빗나감 여유를 더한 값).</summary>
        public const float Width = 0.5f;
        /// <summary>한 교전에서 이어서 도는 횟수의 끝.</summary>
        public const int MaxLegs = 3;
        /// <summary>한 교전에서 도는 각도 합의 끝 (상대 등 뒤까지는 가지 않는다).</summary>
        public const float MaxTurn = 150f;
        /// <summary>정면을 붙잡은 동료와 이만큼은 벌어져야 옆으로 돈 것이다.</summary>
        public const float GoodAngle = 45f;

        /// <summary>
        /// mate 가 shooter 에서 target 으로 쏘는 선을 가로막는지. 상대 너머와 쏘는 이 등 뒤는 아니다.
        /// along: 선 위 어디쯤인지 (0 쏘는 이, 1 상대). 층이 다른지는 게임 쪽이 이것으로 확인한다.
        /// </summary>
        public static bool Blocked(Flat shooter, Flat target, Flat mate, out float along)
        {
            var d = target - shooter;
            float len2 = Flat.Dot(d, d);
            along = len2 < 1e-4f ? 0f : Flat.Dot(mate - shooter, d) / len2;
            if (along <= 0f || along >= 1f) return false;
            return Flat.Distance(mate, shooter + d * along) < Width;
        }

        public static bool Blocked(Flat shooter, Flat target, Flat mate) => Blocked(shooter, target, mate, out _);

        /// <summary>두 선분이 서로 가로지르는지.</summary>
        public static bool Crosses(Flat a, Flat b, Flat c, Flat d)
        {
            float s1 = Flat.Cross(b - a, c - a), s2 = Flat.Cross(b - a, d - a);
            float s3 = Flat.Cross(d - c, a - c), s4 = Flat.Cross(d - c, b - c);
            return s1 * s2 < 0f && s3 * s4 < 0f;
        }

        /// <summary>
        /// 길(path 의 앞 n 점)이 동료들(mates 의 앞 m 명)의 사선과 얼마나 부딪치는지. 0 이면 깨끗하다.
        /// 지나가며 가로지르면 1, 멈춰 설 끝자리가 사선 위거나 끝자리에서 내 사선을 동료가 막으면 3 씩.
        /// 길을 떠날 때 이미 사선 위에 있던 것은 세지 않는다 (벗어나는 것이 맞으므로).
        /// </summary>
        public static float PathCost(Flat[] path, int n, Flat target, Flat[] mates, int m)
        {
            if (n <= 0) return 0f;
            float cost = 0f;
            var end = path[n - 1];
            for (int i = 0; i < m; i++)
            {
                for (int k = 0; k + 1 < n; k++)
                    if (Crosses(path[k], path[k + 1], mates[i], target)) { cost += 1f; break; }
                if (Blocked(mates[i], target, end) || Blocked(end, target, mates[i])) cost += 3f;
            }
            return cost;
        }

        /// <summary>사선을 막은 동료에게서 비켜설 방향. 상대를 볼 때 +1 오른쪽, -1 왼쪽.</summary>
        public static int SideAwayFrom(Flat shooter, Flat target, Flat mate)
            => Flat.Cross(target - shooter, mate - shooter) > 0f ? 1 : -1;

        /// <summary>상대를 가운데 두고 a 와 b 가 벌어진 각도(도).</summary>
        public static float AngleBetween(Flat target, Flat a, Flat b)
        {
            var u = a - target; var v = b - target;
            return (float)(Math.Atan2(Math.Abs(Flat.Cross(u, v)), Flat.Dot(u, v)) * 180.0 / Math.PI);
        }

        /// <summary>
        /// 한 번 돈 뒤 이어서 더 돌지. legs: 돈 횟수, turned: 돈 각도 합, visible: 상대가 보이는지,
        /// holderAngle: 정면을 붙잡은 동료와 벌어진 각도 (동료가 없으면 180).
        /// </summary>
        public static bool KeepFlanking(int legs, float turned, bool visible, float holderAngle, float dist, float health)
        {
            if (legs >= MaxLegs || turned > MaxTurn - 30f) return false;
            if (dist < 8f || health < EnemyTactics.CautiousHealth) return false;
            return !visible || holderAngle < GoodAngle;
        }

        /// <summary>옆돌기 후보: 각도(도), 상대와의 거리, 방향(-1 왼쪽, +1 오른쪽).</summary>
        public struct FlankMove
        {
            public Flat Pos;
            public float Angle, Cost;
            public int Side;
        }

        static readonly float[] s_Angles = { 80f, 60f, 100f };

        /// <summary>
        /// 옆으로 돌 자리를 좋은 순서로 넣는다. 동료 사선을 덜 건드리는 곳이 먼저이고, 같으면 예전처럼 80, 60, 100도 순서다.
        /// 가까운 거리로 돌면 동료 앞을 가로지르게 될 때는 동료 등 뒤로 넓게 도는 자리도 본다.
        /// 첫 번째 돌 때만 반대쪽도 본다 (이어 돌 때 되돌아가지 않게).
        /// </summary>
        public static int FlankMoves(Flat self, Flat target, int side, float turned, bool first, Flat[] mates, int m, FlankMove[] moves)
        {
            var d = self - target;
            float len = d.Length;
            var u = len < 0.1f ? new Flat(0f, 1f) : d.Unit;
            float r = Math.Max(9f, Math.Min(16f, len));
            float wide = r;
            for (int i = 0; i < m; i++) wide = Math.Max(wide, Math.Min(20f, Flat.Distance(mates[i], target) + 3f));
            int n = 0;
            var path = new Flat[2];
            path[0] = self;
            for (int s = 0; s < (first ? 2 : 1); s++)
            for (int w = 0; w < (wide > r + 1.5f ? 2 : 1); w++)
            for (int i = 0; i < s_Angles.Length; i++)
            {
                float ang = s_Angles[i];
                if (turned + ang > MaxTurn) continue;
                int dir = s == 0 ? side : -side;
                path[1] = target + Turn(u, dir * ang) * (w == 0 ? r : wide);
                float cost = PathCost(path, 2, target, mates, m) + i * 0.1f + w * 0.35f + s * 0.4f;
                var move = new FlankMove { Pos = path[1], Angle = ang, Cost = cost, Side = dir };
                int j = n;
                if (n == moves.Length) { if (cost >= moves[n - 1].Cost) continue; j--; } else n++;
                for (; j > 0 && moves[j - 1].Cost > cost; j--) moves[j] = moves[j - 1];
                moves[j] = move;
            }
            return n;
        }

        /// <summary>위에서 볼 때 시계 방향으로 돌린다 (유니티의 y축 돌리기와 같다).</summary>
        static Flat Turn(Flat v, float deg)
        {
            double a = deg * Math.PI / 180.0;
            float c = (float)Math.Cos(a), s = (float)Math.Sin(a);
            return new Flat(v.X * c + v.Z * s, v.Z * c - v.X * s);
        }
    }
}
