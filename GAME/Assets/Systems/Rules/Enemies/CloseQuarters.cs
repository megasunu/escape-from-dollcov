using System;

namespace Dollcov.Core.Enemies
{
    /// <summary>코앞에서 맞설 때의 거리: 총을 든 적이 어디까지 다가오고, 너무 가까우면 어느 쪽으로 물러나는지.</summary>
    public static class CloseQuarters
    {
        /// <summary>총을 든 적이 스스로 더 들어오지 않는 거리 (미터).</summary>
        public const float GunHold = 2.2f;
        /// <summary>아직 알아차리지 못한 적이 지나가다 비켜 가는 거리.</summary>
        public const float PassGap = 0.9f;
        /// <summary>물러나는 걸음의 빠르기 (걷는 정도).</summary>
        public const float StepSpeed = 1.9f;
        /// <summary>물러날 쪽마다 재어 볼 길이.</summary>
        public const float Probe = 1.2f;
        /// <summary>이보다 좁은 쪽으로는 물러나지 않는다.</summary>
        public const float MinRoom = 0.35f;

        /// <summary>물러날 쪽들 (상대 반대쪽에서 잰 각도). 모두 상대에게서 멀어지는 쪽이다.</summary>
        static readonly float[] s_Angles = { 0f, 35f, -35f, 75f, -75f };
        public static int Ways => s_Angles.Length;

        /// <summary>지킬 거리. 총검이나 칼을 쓸 수 있으면 (meleeRange 가 0 보다 크면) 그 공격이 닿는 데까지는 들어온다.</summary>
        public static float Hold(float meleeRange) => meleeRange <= 0f ? GunHold : Math.Max(1.1f, Math.Min(GunHold, meleeRange));

        /// <summary>물러나는 중인지. 시작과 끝의 거리를 달리해 경계에서 떨지 않는다.</summary>
        public static bool Backing(bool was, float dist, float hold) => dist < hold + (was ? 0.15f : -0.1f);

        /// <summary>지킬 거리 안에서는 상대 쪽으로 가는 빠르기만 없앤다 (옆과 뒤로는 그대로 간다). toward 는 길이 1.</summary>
        public static Flat Block(Flat velocity, Flat toward, float dist, float hold)
        {
            float inward = Flat.Dot(velocity, toward);
            return dist > hold || inward <= 0f ? velocity : velocity - toward * inward;
        }

        /// <summary>물러날 쪽 (길이 1). away 는 상대 반대쪽.</summary>
        public static Flat Way(Flat away, int way)
        {
            double a = s_Angles[way] * Math.PI / 180.0;
            float c = (float)Math.Cos(a), s = (float)Math.Sin(a);
            return new Flat(away.X * c - away.Z * s, away.X * s + away.Z * c);
        }

        /// <summary>
        /// 쪽마다 빈 길이(room)를 보고 물러날 쪽을 고른다. 갈 데가 없으면 -1 (제자리에서 맞선다).
        /// last 는 이번에 물러나며 앞서 고른 쪽 (-1 이면 처음): 되도록 그대로 가고, 벽을 따라 왔다 갔다 하지 않게 반대 옆으로는 돌아서지 않는다.
        /// </summary>
        public static int PickWay(float[] room, int last)
        {
            int best = -1;
            float bestScore = 0f;
            for (int i = 0; i < s_Angles.Length; i++)
            {
                if (room[i] < MinRoom) continue;
                if (last >= 0 && s_Angles[i] * s_Angles[last] < 0f) continue;
                float score = Math.Min(room[i], Probe) * ((float)Math.Cos(s_Angles[i] * Math.PI / 180.0) + 0.25f);
                if (i == last) score *= 1.3f;
                if (score > bestScore) { bestScore = score; best = i; }
            }
            return best;
        }
    }
}
