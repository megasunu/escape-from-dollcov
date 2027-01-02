using System;
using System.Numerics;

namespace Dollcov.Core.Progress
{
    /// <summary>
    /// 주인공을 가리는 것에 뚫는 점무늬 구멍. 카메라에서 주인공을 잇는 줄 둘레만 성기게 비치고, 먼 부분과 밑동은 그대로 선다.
    /// 셰이더(DollcovVeil.cginc)가 화소마다 같은 셈을 하고, 여기 셈은 탄흔처럼 그물이 아닌 것을 함께 숨길 때와 규칙 검사에 쓴다.
    /// </summary>
    public static class SeeThrough
    {
        /// <summary>주인공 자리에서 잰 구멍의 안쪽 반지름(다 비침)과 바깥 반지름(비치지 않음) (m). 카메라에 가까운 것은 화면에서 같은 크기가 되게 줄여 잰다.</summary>
        public const float Inner = 1.9f, Outer = 3.3f;
        /// <summary>구멍 한가운데에서도 열여섯 점 가운데 셋은 남겨, 무엇이 서 있는지 알아보게 한다.</summary>
        public const float Most = 0.8f;
        /// <summary>발밑에서 이 높이까지는 비치지 않고, 그 위로 서서히 비친다 (밑동이 남는다).</summary>
        public const float FootLow = 0.35f, FootHigh = 0.9f;
        /// <summary>구멍을 재는 가운데의 높이: 주인공의 가슴.</summary>
        public const float Chest = 1f;
        /// <summary>열리고 닫히는 시간 (초). 기둥 사이를 지날 때 깜박이지 않게 닫힐 때가 더 느리다.</summary>
        public const float OpenTime = 0.18f, CloseTime = 0.3f;
        /// <summary>바깥벽에서 이만큼 나오고 이 높이 위에 있는 것(현관 지붕, 차양)은 지붕이 걷힐 때 함께 걷힌다.</summary>
        public const float JutOut = 0.28f, JutUp = 2f;

        /// <summary>네 칸 네모에 고르게 흩은 점의 차례. 이 차례대로 사라진다.</summary>
        static readonly int[] s_Order = { 0, 8, 2, 10, 12, 4, 14, 6, 3, 11, 1, 9, 15, 7, 13, 5 };

        public static float Smooth(float a, float b, float x) { x = Math.Clamp((x - a) / (b - a), 0f, 1f); return x * x * (3f - 2f * x); }

        /// <summary>at 의 겉면이 비치는 정도 0~1. chest 는 주인공의 가슴, strength 는 구멍이 열린 정도.</summary>
        public static float Cut(Vector3 cam, Vector3 chest, float strength, Vector3 at)
        {
            if (strength <= 0f) return 0f;
            Vector3 to = chest - cam, v = at - cam;
            float len = to.Length();
            if (len < 0.01f) return 0f;
            to /= len;
            float t = Vector3.Dot(v, to);
            if (t <= 0f) return 0f;
            float ring = 1f - Smooth(Inner, Outer, (v - to * t).Length() * len / t);
            // 주인공보다 카메라 쪽에 있는 것만 가린다: 등 뒤의 벽과 나무는 비치지 않는다
            var flat = new Vector2(to.X, to.Z);
            flat /= Math.Max(flat.Length(), 0.001f);
            float ahead = (chest.X - at.X) * flat.X + (chest.Z - at.Z) * flat.Y;
            float front = Smooth(0f, 0.3f, ahead), foot = Smooth(FootLow, FootHigh, at.Y - chest.Y + Chest);
            return ring * front * foot * Most * strength;
        }

        /// <summary>그 화소의 점이 사라지는지.</summary>
        public static bool Gone(float cut, int x, int y) => cut > (s_Order[(y & 3) * 4 + (x & 3)] + 0.5f) / 16f;

        /// <summary>한 장면만큼 열거나 닫는다.</summary>
        public static float Step(float now, bool open, float dt)
            => open ? Math.Min(1f, now + dt / OpenTime) : Math.Max(0f, now - dt / CloseTime);

        /// <summary>어느 시점에서 구멍을 뚫는지: 정조준과 눈높이 시점에서는 뚫지 않는다.</summary>
        public static bool Allowed(float zoom, bool eye) => !eye && zoom >= EyeZoom;
        /// <summary>이보다 당기면 어깨 너머로 보는 눈높이 시점이다.</summary>
        public const float EyeZoom = 0.3f;

        /// <summary>안에 들어선 건물의 지붕을 걷을지. 눈높이 시점에서는 카메라가 천장 위로 나갔을 때만 걷는다 (ceiling 은 천장 높이).</summary>
        public static bool Lift(bool inside, float zoom, bool eye, float camY, float ceiling)
            => inside && !eye && (zoom >= EyeZoom || camY > ceiling - 0.2f);

        /// <summary>벽의 겉(건물 네모에서 바깥으로 잰 거리와 높이)이 지붕과 함께 걷히는 부분인지.</summary>
        public static bool Juts(float outside, float y) => outside > JutOut && y > JutUp;
    }
}
