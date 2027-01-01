using System;

namespace Dollcov.Core.Appearance
{
    /// <summary>자세를 잇는 셈 (엔진과 무관한 순수 계산).</summary>
    public static class Poses
    {
        /// <summary>앉은 채 쓰러진 뒤 앉은 자세가 다 풀리는 시간(초). 몸이 땅에 닿기(0.62초) 전이어야 한다.</summary>
        public const float SitFade = 0.5f;

        /// <summary>쓰러지고 t 초가 지난 때 남은 앉은 자세의 세기. sitting 은 쓰러지던 순간의 세기(0~1).</summary>
        public static float SitLeft(float sitting, float t)
        {
            float k = Math.Max(0f, Math.Min(1f, t / SitFade));
            return Math.Max(0f, Math.Min(1f, sitting)) * (1f - k * k * (3f - 2f * k));
        }
    }
}
