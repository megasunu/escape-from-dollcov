using System;

namespace Dollcov.Core.Progress
{
    /// <summary>
    /// 들리는 소리의 공간감 규칙: 소리가 뒤쪽에서 났는지, 건물 안이라 울리는지, 방이 얼마나 큰지.
    /// 사람 귀에 들려주는 방법일 뿐이고, 적이 소리를 듣는 규칙(소음 반경)과는 상관없다.
    /// </summary>
    public static class SoundSpace
    {
        /// <summary>이보다 가까우면 앞뒤를 가르지 않는다 (발밑 소리가 한 걸음마다 바뀌지 않게).</summary>
        public const float NearSide = 1.5f;
        /// <summary>옆(90도)보다 조금 더 뒤로 넘어가야 뒤로 친다 (약 101도).</summary>
        const float BackCos = -0.2f;

        /// <summary>듣는 이 기준 오른쪽 x, 앞(화면 위쪽) z 만큼 떨어진 소리가 뒤쪽 소리인지.</summary>
        public static bool Behind(float x, float z)
        {
            float h = (float)Math.Sqrt(x * x + z * z);
            return h >= NearSide && z < BackCos * h;
        }

        /// <summary>
        /// 울림 크기(0~1). 소리 난 자리가 건물 안일 때만 울린다. 듣는 이가 같은 건물 안이면 그대로,
        /// 밖이나 다른 건물이면 문틈으로 새어 나온 만큼 작다. pitch 는 울림의 높낮이로, 작은 방은 짧고 높게 큰 창고는 길고 낮게 울린다.
        /// </summary>
        public static float Echo(MapPlan plan, float x, float z, float earX, float earZ, out float pitch)
        {
            pitch = 1f;
            // 대부분의 소리는 밖에서 난다. 칸으로 찾는 Indoors 로 먼저 거른다
            if (plan == null || !plan.Indoors(x, z, 0f)) return 0f;
            float area = 0f;
            bool same = false;
            foreach (var b in plan.Buildings)
            {
                if (!In(b, x, z)) continue;
                area = Math.Max(area, (b.X1 - b.X0) * (b.Z1 - b.Z0));
                same |= In(b, earX, earZ);
            }
            pitch = PitchOf(area);
            return same ? 1f : 0.45f;
        }

        static bool In(PlanBuilding b, float x, float z) => x > b.X0 && x < b.X1 && z > b.Z0 && z < b.Z1;

        /// <summary>건물 넓이(제곱미터) → 울림 높낮이: 한 변 6m 이하 1.15, 30m 이상 0.82.</summary>
        public static float PitchOf(float area)
        {
            float k = ((float)Math.Sqrt(Math.Max(0f, area)) - 6f) / 24f;
            return 1.15f - 0.33f * Math.Max(0f, Math.Min(1f, k));
        }
    }
}
