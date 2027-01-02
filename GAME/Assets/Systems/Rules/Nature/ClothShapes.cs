using System;
using System.Numerics;
using Dollcov.Core.Progress;

namespace Dollcov.Core.Nature
{
    /// <summary>바람에 나부끼는 천: 빨래, 깃발, 천막 자락, 가게 차양의 술, 벽에 건 천, 풍향 자루. 물건 기준 좌표로 만들며 겉모습뿐이다.</summary>
    public static class ClothShapes
    {
        static Vector3 C(float r, float g, float b) => new Vector3(r, g, b);
        static readonly Vector3 s_Linen = C(0.82f, 0.79f, 0.72f), s_Brass = C(0.72f, 0.58f, 0.3f);
        static readonly Vector3[] s_Paint = { C(0.62f, 0.24f, 0.2f), C(0.24f, 0.42f, 0.52f), C(0.7f, 0.58f, 0.26f), C(0.32f, 0.46f, 0.34f) };

        /// <summary>빨랫줄에 걸린 빨래. 총알이 스치는 자리(RaidImpacts.s_Laundry)와 같은 네모다.</summary>
        public static StirMesh Laundry(int v)
        {
            var m = new StirMesh();
            var dye = v % 3 == 0 ? C(0.62f, 0.36f, 0.38f) : v % 3 == 1 ? C(0.36f, 0.48f, 0.6f) : C(0.66f, 0.58f, 0.36f);
            void Cloth(float x0, float x1, float high, int nx, Func<float, float, Vector3> tone, float phase, Func<float, float> foot = null)
                => m.Hang(new Vector3(x0, 1.815f, 0f), new Vector3(x1, 1.815f, 0f), -Vector3.UnitZ, high, nx, 5, tone, phase + v, 1f, foot);
            // 홑이불: 접힌 금과 가장자리 줄
            Cloth(-1.65f, -0.55f, 1f, 8, (u, w) => s_Linen * (w > 0.85f && w < 0.95f ? 0.86f : 1f) * (MathF.Abs(u - 0.5f) < 0.07f ? 0.95f : 1f), 0f);
            // 웃옷: 어깨에서 소매가 벌어진다
            Cloth(-0.25f, 0.35f, 0.62f, 6, (u, w) => dye * (u < 0.18f || u > 0.82f ? 0.84f : 1f), 1.3f, u => u < 0.1f || u > 0.9f ? 0.5f : 1f);
            Cloth(0.55f, 1.05f, 0.78f, 4, (u, w) => C(0.42f, 0.5f, 0.42f) * (w > 0.7f && w < 0.82f ? 1.35f : 1f), 2.2f);
            Cloth(1.25f, 1.55f, 0.38f, 3, (u, w) => s_Linen * 0.97f, 3.4f);
            return m;
        }

        /// <summary>깃대의 깃발. along 은 바람이 부는 쪽(물건 기준). look 은 지도마다 다른 무늬다.</summary>
        public static StirMesh Flag(int v, Vector3 along, MapLayout look)
        {
            var m = new StirMesh();
            var c = s_Paint[v % 4];
            bool torn = look == MapLayout.Hospital || look == MapLayout.Downtown || look == MapLayout.Woods;
            Vector3 Tone(float u, float w)
            {
                // 가운데의 밝은 표지와 아래위 띠. 습지와 숲의 깃발은 비바람에 바랬다
                float du = (u - 0.42f) * 1.5f, dw = w - 0.5f;
                var k = du * du + dw * dw < 0.05f ? s_Linen : look == MapLayout.Resort && MathF.Abs(dw) > 0.3f ? s_Linen * 0.95f : look == MapLayout.Port && u < 0.3f ? C(0.16f, 0.22f, 0.34f) : c;
                return look == MapLayout.Marsh || look == MapLayout.Woods ? Vector3.Lerp(k, C(0.52f, 0.5f, 0.42f), 0.35f) : k;
            }
            m.Flag(new Vector3(0f, 7.62f, 0f) + along * 0.04f, along, look == MapLayout.Resort ? 1.7f : 1.35f, 0.82f, 12, 7, Tone, v * 1.7f, torn ? u => 1f - 0.35f * u * (0.6f + 0.4f * MathF.Sin(u * 19f + v)) : look == MapLayout.Resort ? u => 1f - 0.8f * u : (Func<float, float>)null);
            return m;
        }

        /// <summary>눈밭 비행장의 깃대 끝에 단 풍향 자루.</summary>
        public static StirMesh Windsock(Vector3 mast, Vector3 along, float scale, float phase)
        {
            var m = new StirMesh();
            var mouth = mast + along * (0.16f * scale);
            m.Rod(mast, mouth, 0.02f * scale, C(0.3f, 0.3f, 0.32f));
            m.Sock(mouth, along, 1.9f * scale, 0.24f * scale, 0.11f * scale, phase);
            return m;
        }

        /// <summary>천막의 나부끼는 자락: 양옆 밑단과 용마루 끝의 끈.</summary>
        public static void Tent(StirMesh m, Vector3 at, float yaw, int v)
        {
            var dye = v % 4 == 0 ? C(0.5f, 0.38f, 0.24f) : v % 4 == 1 ? C(0.36f, 0.42f, 0.3f) : v % 4 == 2 ? C(0.32f, 0.42f, 0.5f) : C(0.56f, 0.5f, 0.38f);
            float a = yaw * MathF.PI / 180f, cs = MathF.Cos(a), sn = MathF.Sin(a);
            Vector3 D(float x, float y, float z) => new Vector3(x * cs + z * sn, y, -x * sn + z * cs);
            foreach (float s in new[] { -1f, 1f })
            {
                // 비탈 끝에서 바깥으로 살짝 들린 밑단
                var down = StirMesh.Unit(D(s * 0.8f, -0.75f, 0f));
                m.Hang(at + D(s * 1.03f, 0.34f, -1.6f), at + D(s * 1.03f, 0.34f, 1.6f), D(s, 0f, 0f), 0.34f, 9, 2, (u, w) => dye * (0.82f + 0.1f * w), v + s, 0.8f, u => 0.75f + 0.25f * MathF.Sin(u * 23f + v), down);
                for (int k = 0; k < 2; k++) m.Hang(at + D(-0.03f + k * 0.06f, 1.64f, s * 1.79f), at + D(0.02f + k * 0.06f, 1.64f, s * 1.79f), D(0f, 0f, s), 0.5f + k * 0.16f, 1, 5, (u, w) => dye * 1.25f, v + k * 2f + s, 1f);
            }
        }

        /// <summary>노점 차양의 앞뒤로 늘어진 물결 모양 술.</summary>
        public static StirMesh Valance(int v, MapLayout look)
        {
            var m = new StirMesh();
            var dye = v % 4 == 0 ? C(0.66f, 0.26f, 0.22f) : v % 4 == 1 ? C(0.28f, 0.46f, 0.5f) : v % 4 == 2 ? C(0.42f, 0.5f, 0.28f) : C(0.72f, 0.56f, 0.26f);
            foreach (var (z, y, s) in new[] { (-1.135f, 2.56f, -1f), (0.935f, 2.12f, 1f) })
                m.Hang(new Vector3(-1.56f, y, z), new Vector3(1.56f, y, z), new Vector3(0, 0, s), look == MapLayout.Downtown ? 0.34f : 0.27f, 24, 2, (u, w) => (int)(u * 5.99f) % 2 == 0 ? dye : s_Linen, v + s, 0.75f, u => 0.72f + 0.28f * MathF.Abs(MathF.Sin(u * MathF.PI * 6f)));
            return m;
        }

        /// <summary>곡마단 천막의 처마에 늘어진 자락 (반지름 9.15m).</summary>
        public static StirMesh Hem(int v)
        {
            var m = new StirMesh();
            Vector3 red = v % 2 == 0 ? C(0.66f, 0.24f, 0.21f) : C(0.26f, 0.38f, 0.56f), cream = C(0.84f, 0.79f, 0.67f);
            for (int k = 0; k < 16; k++)
            {
                float a = k * MathF.PI / 8f, b = (k + 1) * MathF.PI / 8f, mid = (a + b) * 0.5f;
                Vector3 P(float t) => new Vector3(MathF.Cos(t) * 9.16f, 2.86f, MathF.Sin(t) * 9.16f);
                var tone = k % 2 == 0 ? cream : red;
                m.Hang(P(a), P(b), new Vector3(MathF.Cos(mid), 0f, MathF.Sin(mid)), 0.62f, 8, 3, (u, w) => tone * (w > 0.8f ? 0.8f : 1f), k * 0.7f, 0.7f, u => 0.5f + 0.5f * MathF.Sin(u * MathF.PI));
            }
            return m;
        }

        /// <summary>벽에 건 세로 천 (FacadeKind.Banner). 벽 기준의 점을 at 이 그물 좌표로 바꾸고, face 는 벽의 바깥쪽이다.</summary>
        public static void Banner(StirMesh m, FacadeMark b, Func<WallPoint, Vector3> at, Vector3 face)
        {
            const float Half = 0.28f, Off = 0.09f;
            float top = b.Y + b.H * 0.5f - 0.05f, high = b.H - 0.08f;
            var dye = s_Paint[b.Seed % 4] * 0.92f;
            bool torn = b.Seed % 3 == 0;
            Vector3 Tone(float u, float w)
            {
                // 양옆의 금빛 테와 가로띠 둘 (눈금이 성겨 둥근 표지는 그리지 않는다)
                return u < 0.01f || u > 0.99f || w > 0.2f && w < 0.25f || w > 0.42f && w < 0.48f ? s_Brass : dye;
            }
            // 제비꼬리. 벽 속으로 파고들지 않게 덜 나부낀다
            m.Hang(at(new WallPoint(b.U - Half, top, Off)), at(new WallPoint(b.U + Half, top, Off)), face, high, 8, 9, Tone, b.Seed % 17, 0.32f, u => 1f - 0.16f * (1f - MathF.Abs(u - 0.5f) * 2f) - (torn && u > 0.7f ? 0.2f : 0f));
        }
    }
}
