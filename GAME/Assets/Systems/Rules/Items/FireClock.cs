namespace Dollcov.Core.Items
{
    /// <summary>
    /// 연사 간격 셈. 쏠 수 있게 된 때는 거의 언제나 두 장면 사이에 있다. 쏜 장면부터 다시 재면 그 자투리만큼 늘 늦어져
    /// 화면이 느릴수록 연사가 느려지므로, 이어 쏘는 동안에는 쏠 수 있게 된 때부터 잰다.
    /// </summary>
    public static class FireClock
    {
        /// <summary>
        /// 지금(now) 쏘았을 때 다음에 쏠 수 있는 시각. due: 이번 발을 쏠 수 있게 된 시각, frame: 한 장면의 길이(초).
        /// 한 장면 넘게 쉬었다 쏘면 지금부터 잰다 (쉰 시간을 모아 몰아 쏘지 않는다).
        /// </summary>
        public static float Next(float due, float now, float frame, float interval)
        {
            float late = now - due;
            return (late >= 0f && late <= frame ? due : now) + interval;
        }
    }
}
