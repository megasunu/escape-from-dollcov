using System;
using System.Collections.Generic;
using System.Numerics;

namespace Dollcov.Core.Gear
{
    /// <summary>
    /// 몸에 걸친 장비의 모양: 배낭, 몸통 방어구, 머리 방어구, 신발. 몸의 치수(<see cref="WornFit"/>)에 맞춰 만들고 관절마다 그물 하나로 나눠 준다.
    /// 그물의 점은 붙는 관절에서 잰 자리다. 겉모습만 만들며 성능과 충돌체와는 상관없다.
    /// 이 파일: 차례와 나눠 쓰는 것. 배낭은 WornShape.Packs.cs, 방어구는 .Vests.cs, 머리는 .Helmets.cs, 신발은 .Boots.cs.
    /// </summary>
    public sealed partial class WornShape
    {
        public readonly List<(WornJoint Joint, GearMesh Mesh)> Parts = new List<(WornJoint, GearMesh)>();
        public readonly WornSet Set;
        public readonly WornFit Fit;

        /// <summary>가슴 앞에 걸친 것의 두께. 든 총을 이만큼 앞에 둔다.</summary>
        public float ChestDepth;
        /// <summary>등에서 배낭의 가장 뒤까지의 z (음수), 배낭의 윗면 높이, 반너비 (모델 기준). 긴 머리카락을 그 위로 넘기는 데 쓴다.</summary>
        public float PackBackZ, PackTopY, PackHalf;
        /// <summary>머리 방어구의 안쪽 반지름과 테 높이 (머리 관절 기준).</summary>
        public float ShellR, ShellRim;

        public int Faces { get { int n = 0; foreach (var p in Parts) n += p.Mesh.Faces; return n; } }

        readonly bool m_Fine;
        float m_VestLift;

        static readonly Finish s_Web = new Finish(0x2E2C28), s_Dark = new Finish(0x1E1E20), s_Buckle = new Finish(0x202022, 0.5f), s_Steel = new Finish(0x8A8C8E, 0.6f, 0.6f);

        public WornShape(in WornSet set, WornFit fit, bool fine = true)
        {
            Set = set; Fit = fit; m_Fine = fine;
            m_VestLift = set.Vest == 0 ? 0f : VestThick(set.Vest);
            if (set.Vest > 0) BuildVest();
            if (set.HasPack) BuildPack();
            if (set.Helmet > 0) BuildHelmet();
            if (set.Boots > 0) { BuildBoot(-1); BuildBoot(1); }
            foreach (var p in Parts) p.Mesh.Seal();
        }

        GearMesh New(WornJoint j)
        {
            var g = new GearMesh(m_Fine);
            Parts.Add((j, g));
            return g;
        }

        static Finish Cloth(int rgb) => new Finish(rgb, 0f, 0f, 0f, 0.25f);

        /// <summary>낡은 천의 밝기: 큰 얼룩과 아래쪽의 흙때.</summary>
        static Func<Vector3, float> Aged(float amount, float low = -9f, float high = -8f) => p =>
        {
            float k = 1f + (GearMesh.Mottle(p + new Vector3(5f, 5f, 5f), 17f) - 0.5f) * amount;
            float d = Math.Clamp((high - p.Y) / MathF.Max(0.001f, high - low), 0f, 1f);
            return k * (1f - 0.22f * d * d);
        };

        /// <summary>판 위에 한 줄로 난 실밥.</summary>
        static void Stitch(GearMesh g, Vector3 a, Vector3 b, Vector3 n, int count, in Finish f)
        {
            if (!g.Fine) return;
            var t = (b - a) / count;
            var w = Vector3.Normalize(Vector3.Cross(t, n)) * 0.0011f;
            n = Vector3.Normalize(n);
            for (int i = 0; i < count; i++)
            {
                var p = a + t * (i + 0.2f) + n * 0.0006f;
                var q = p + t * 0.6f;
                g.Quad(p - w, q - w, q + w, p + w, n, f);
            }
        }

        /// <summary>가운데가 뚫린 네모 버클. 지금 자리의 +z 가 겉이다.</summary>
        static void Buckle(GearMesh g, Vector3 c, float w, float h, in Finish f)
        {
            const float T = 0.0055f;
            g.Box(c.X, c.Y + h * 0.5f, c.Z, w, T, T, f, 0.4f);
            g.Box(c.X, c.Y - h * 0.5f, c.Z, w, T, T, f, 0.4f);
            g.Box(c.X - w * 0.5f, c.Y, c.Z, T, h + T, T, f, 0.4f);
            g.Box(c.X + w * 0.5f, c.Y, c.Z, T, h + T, T, f, 0.4f);
            g.Box(c.X, c.Y, c.Z + T * 0.3f, w, T * 0.7f, T, f, 0.3f);
        }
    }
}
