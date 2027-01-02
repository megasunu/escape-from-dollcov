using System;
using System.Collections.Generic;

namespace Dollcov.Core.Progress
{
    /// <summary>
    /// 싸움이 지나간 자리(<see cref="ScarRules"/>)의 모양: 탄피와 탄창, 구덩이와 그을음, 재, 끌린 자국, 인형의 조각, 모자와 배낭, 모래주머니,
    /// 그리고 지도마다 다른 부스러기. 바닥의 것은 길과 바닥의 그물에, 벽의 것은 벽의 그물에 담겨 그리는 횟수가 거의 늘지 않는다.
    /// 바닥에서 <see cref="Low"/> 넘게 솟는 것은 벽이나 물건에 바짝 붙은 자리에만 둔다.
    /// </summary>
    public sealed class ScarPaint
    {
        /// <summary>트인 바닥에서 솟는 가장 큰 높이와, 더 높은 것이 벽이나 물건에서 떨어져도 되는 거리 (m).</summary>
        public const float Low = 0.05f, Hug = 0.45f;
        /// <summary>깔리는 것의 바탕 높이: 맨땅, 길, 포장. 앞서 깔린 꾸밈(<see cref="GroundPaint"/>)의 바로 위다.</summary>
        public const float GrassY = 0.0470f, BareY = 0.0520f, PavedY = 0.0624f;
        const float Step = 0.0024f, Hair = 0.0003f;
        const float LeanX = 0.473f, LeanY = 0.263f, LeanZ = 0.841f;

        static Tint T(float r, float g, float b) => new Tint(r, g, b);
        static readonly Tint Soot = T(0.075f, 0.07f, 0.068f), Ash = T(0.56f, 0.55f, 0.53f), Brass = T(0.8f, 0.6f, 0.24f), Dull = T(0.4f, 0.34f, 0.24f), Steel = T(0.2f, 0.21f, 0.23f), Stuffing = T(0.9f, 0.88f, 0.82f), China = T(0.9f, 0.82f, 0.76f),
            Sack = T(0.55f, 0.47f, 0.33f), Oil = T(0.05f, 0.048f, 0.055f), Rust = T(0.45f, 0.27f, 0.17f), Glass = T(0.6f, 0.76f, 0.78f), Bark = T(0.34f, 0.25f, 0.18f), Split = T(0.74f, 0.6f, 0.4f), SnowTone = T(0.82f, 0.86f, 0.92f);
        static readonly Tint[] s_Cloth = { T(0.62f, 0.25f, 0.24f), T(0.25f, 0.4f, 0.52f), T(0.7f, 0.56f, 0.28f), T(0.36f, 0.46f, 0.32f), T(0.5f, 0.34f, 0.5f), T(0.76f, 0.56f, 0.56f) };
        static readonly Tint[] s_Kit = { T(0.34f, 0.37f, 0.24f), T(0.42f, 0.34f, 0.24f), T(0.27f, 0.31f, 0.35f) };

        readonly MapPlan m_Plan;
        readonly ScarRules m_Rules;
        readonly GroundTints m_C;
        readonly bool m_Snow;
        IGroundPen m_Pen;
        GroundSurf m_Into;
        ScarSite m;
        float m_Base, m_Sin, m_Cos;
        int m_Layer;
        uint m_R;
        /// <summary>눈에 덮이지 않고 제 빛깔을 보이는지 (눈 지도에서 오래된 물건은 눈을 뒤집어쓴다).</summary>
        bool m_Bare;

        public ScarPaint(MapPlan plan, ScarRules rules, GroundTints tints, bool snow) { m_Plan = plan; m_Rules = rules; m_C = tints; m_Snow = snow; }

        /// <summary>가운데가 이 칸에 드는 자리를 그린다. into 는 담을 그물의 갈래: 그 칸에 이미 있는 것을 고르면 그리는 횟수가 늘지 않는다.</summary>
        public IEnumerable<int> Draw(IGroundPen pen, GroundSurf into, float x0, float z0, float x1, float z1)
        {
            m_Pen = pen; m_Into = into;
            foreach (var s in m_Rules.Sites)
            {
                if (s.X < x0 || s.X >= x1 || s.Z < z0 || s.Z >= z1) continue;
                m = s; m_R = (uint)s.Seed | 1u; m_Sin = Sin(s.Yaw); m_Cos = Cos(s.Yaw); m_Layer = 0; m_Bare = true;
                for (int i = 0; i < 4; i++) Next();
                m_Base = GrassY;
                for (int i = 0; i < 17; i++)
                {
                    float a = i * 0.785f, r = i == 16 ? 0f : i < 8 ? 1.6f : 4f;
                    var k = Top(s.X + Cos(a) * r, s.Z + Sin(a) * r);
                    m_Base = Math.Max(m_Base, k == GroundPaint.Top.Slab || k == GroundPaint.Top.Paved ? PavedY : k == GroundPaint.Top.Asphalt || k == GroundPaint.Top.Dirt ? BareY : GrassY);
                }
                Story();
                yield return 1;
            }
        }

        // ── 이야기 ───────────────────────────────

        bool Old => m.Age > 0.4f;

        void Story()
        {
            switch (m.Kind)
            {
                case ScarKind.Stand:
                    // 엄폐물 뒤에서 버티다 끌려 나갔다. 앞에는 그를 노린 폭발
                    Scuff(0f, 0f, F(0.7f, 1f));
                    Brasses(F(-0.9f, 0.9f), F(-0.3f, 0.1f), Old ? N(12, 20) : N(24, 40), 0.3f);
                    Brasses(0f, -0.4f, 10, 1.1f);
                    Mags(0f, -0.1f, N(2, 5), 0.9f);
                    if (C(0.6f)) { float a = F(-2f, 2f); if (C(0.5f)) Remains(Trail(0.2f, -0.5f, 3.1416f + F(-0.7f, 0.7f), N(7, 12)), 0.7f); else Remains(a, -1.2f, 0.7f); }
                    if (C(0.55f)) Bags(F(-0.5f, 0.5f), 0.75f - 0.16f, true);
                    else if (C(0.5f)) Pack(F(-0.6f, 0.6f), 0.75f - 0.14f);
                    if (C(0.55f)) Crater(F(-0.8f, 0.8f), m.Cover * 2f + F(2.9f, 3.6f), F(0.45f, 0.65f));
                    Waste(F(-1.5f, 1.5f), -0.3f, 0.6f, 1.3f);
                    Hat(F(-1.4f, 1.4f), F(-1.5f, -0.4f), 0.5f);
                    break;
                case ScarKind.Breach:
                    // 문으로 들이치고, 쓰러진 이를 밖으로 끌어냈다
                    Scuff(0f, 0.2f, F(0.7f, 1.1f));
                    Brasses(F(-1.4f, -0.7f), F(0.1f, 0.9f), N(14, 26), 0.35f);
                    Brasses(F(0.5f, 1.5f), F(0f, 1f), N(8, 16), 0.5f);
                    Mags(0f, 0.5f, N(1, 4), 1.1f);
                    Remains(Trail(0f, -0.7f, F(-0.5f, 0.5f), N(7, 11)), 0.6f);
                    if (!HouseRules.Small(m.House))
                    {
                        float s = C(0.5f) ? 1f : -1f;
                        if (C(0.7f)) Bags(s * 2.5f, -1.7f + 0.15f + 0.16f, false);
                        if (C(0.5f)) Pack(-s * 2.3f, -1.7f + 0.15f + 0.14f);
                    }
                    Waste(0f, 0f, 1f, 1.5f);
                    Hat(F(-1.6f, 1.6f), F(0.6f, 2f), 0.4f);
                    break;
                case ScarKind.Corner:
                    // 떨어져 나간 모서리의 부스러기와, 고개만 내밀고 쏜 이의 탄피
                    Rubble(-0.1f, -0.2f, N(12, 20), 0.55f, Masonry());
                    Brasses(F(-0.5f, 0.5f), F(-0.1f, 0.4f), N(16, 28), 0.35f);
                    Mags(0.2f, 0.3f, N(1, 4), 0.7f);
                    if (C(0.5f)) Remains(F(-1f, 1f), F(0.5f, 1.4f), 0.5f);
                    Waste(0f, 0.2f, 0.7f, 1.2f);
                    Hat(F(-1f, 1f), F(0.3f, 1.2f), 0.3f);
                    break;
                case ScarKind.Blast:
                    Crater(0f, 0f, F(0.75f, 1.2f));
                    if (C(0.5f)) Crater(F(-2.6f, 2.6f), F(2.6f, 3.4f), F(0.4f, 0.6f));
                    Waste(0f, 0f, 1.2f, 2.4f);
                    if (C(0.6f)) Remains(F(-2.4f, 2.4f), F(-2.6f, -1.6f), 0.9f);
                    Brasses(F(-3f, 3f), F(-3f, -2f), N(6, 14), 0.5f);
                    Hat(F(-2.5f, 2.5f), F(-3f, -1.8f), 0.45f);
                    break;
                default:
                    Fire(0f, 0f, F(0.95f, 1.4f));
                    Waste(0f, 0f, 0.8f, 1.9f);
                    if (C(0.5f)) Remains(F(-1.8f, 1.8f), F(-2.2f, -1.4f), 0.6f);
                    Brasses(F(-2f, 2f), F(-2f, -1f), N(5, 12), 0.5f);
                    break;
            }
            if (m_Snow) { Steps(F(-0.5f, 0.5f), -0.4f, 3.1416f + F(-1f, 1f), N(7, 11)); if (C(0.6f)) Steps(F(-1f, 1f), 0.6f, F(-0.9f, 0.9f), N(6, 9)); }
            else if (m.Place == MapLayout.Marsh) Steps(0f, -0.3f, 3.1416f + F(-1f, 1f), N(6, 9));
            if (Old && m_Snow) for (int k = N(2, 5); k > 0; k--) { float r = F(0.2f, 0.45f); Rag(F(-1.2f, 1.2f), F(-1.2f, 1.2f), r, r * F(0.5f, 0.8f), F(0f, 3f), 9, 0.25f, 6, SnowTone * F(0.94f, 1.02f), 0.5f); }
            else if (Old && m.Place != MapLayout.Downtown) for (int k = N(3, 7); k > 0; k--) { float r = F(0.07f, 0.18f); Rag(F(-1.5f, 1.5f), F(-1.5f, 1.5f), r, r * F(0.5f, 0.9f), F(0f, 3f), 7, 0.3f, 6, T(0.27f, 0.35f, 0.17f) * F(0.85f, 1.15f), 1f); }
        }

        /// <summary>지도마다 다른 부스러기.</summary>
        void Waste(float a, float b, float much, float wide)
        {
            int Some(int n) => (int)(n * much * (Old ? 0.7f : 1f));
            switch (m.Place)
            {
                case MapLayout.Port: case MapLayout.Factory:
                    // 기름때와 쇠 파편
                    float r = F(0.35f, 0.7f), ox = a + F(-wide, wide) * 0.6f, oz = b + F(-wide, wide) * 0.6f;
                    Rag(ox, oz, r, r * F(0.55f, 0.85f), F(0f, 3f), 13, 0.2f, 3, Worn(Oil, 0.3f), 0.15f);
                    Rag(ox + r * 0.2f, oz + r * 0.1f, r * 0.4f, r * 0.16f, F(0f, 3f), 8, 0.2f, 4, T(0.17f, 0.17f, 0.24f), 0f);
                    for (int i = 0; i < 4; i++) { float s = F(0.03f, 0.09f); Rag(ox + F(-r, r) * 1.7f, oz + F(-r, r) * 1.7f, s, s, 0f, 6, 0.2f, 3, Oil, 0.1f); }
                    for (int i = Some(16); i > 0; i--) Splinter(a + F(-wide, wide), b + F(-wide, wide), F(0.07f, 0.24f), F(0.02f, 0.05f), C(0.5f) ? Rust : T(0.45f, 0.47f, 0.5f));
                    break;
                case MapLayout.Downtown:
                    // 유리와 콘크리트 부스러기
                    for (int i = Some(26); i > 0; i--) Shard(a + F(-wide, wide), b + F(-wide, wide), F(0.03f, 0.11f), Glass * F(0.75f, 1.2f));
                    Rubble(a, b, Some(14), wide, T(0.58f, 0.57f, 0.54f));
                    break;
                case MapLayout.Residential: case MapLayout.Hospital:
                    for (int i = Some(12); i > 0; i--) Shard(a + F(-wide, wide), b + F(-wide, wide), F(0.03f, 0.08f), Glass * F(0.8f, 1.15f));
                    Rubble(a, b, Some(14), wide, T(0.56f, 0.33f, 0.26f));
                    break;
                case MapLayout.Resort:
                    for (int i = Some(7); i > 0; i--) Stick(a + F(-wide, wide), b + F(-wide, wide), F(0.3f, 0.75f), F(0.02f, 0.03f), T(0.72f, 0.6f, 0.42f) * F(0.8f, 1.1f), Split);
                    Rubble(a, b, Some(9), wide, T(0.66f, 0.6f, 0.5f));
                    break;
                case MapLayout.Snow:
                    for (int i = Some(8); i > 0; i--) { float s = F(0.05f, 0.16f); Rag(a + F(-wide, wide), b + F(-wide, wide), s, s * F(0.4f, 0.9f), F(0f, 3f), 6, 0.35f, 3, Worn(Soot, 0.4f), 0.2f); }
                    for (int i = Some(9); i > 0; i--) Splinter(a + F(-wide, wide), b + F(-wide, wide), F(0.07f, 0.2f), F(0.02f, 0.045f), Steel * F(1f, 2f));
                    break;
                default:
                    // 부러진 가지와 패인 흙
                    for (int i = Some(5); i > 0; i--) { float s = F(0.12f, 0.3f); Rag(a + F(-wide, wide), b + F(-wide, wide), s, s * F(0.4f, 0.7f), F(0f, 3f), 8, 0.3f, 2, m_C.Dirt * F(0.5f, 0.75f), 1f); }
                    for (int i = Some(8); i > 0; i--) Stick(a + F(-wide, wide), b + F(-wide, wide), F(0.3f, 0.95f), F(0.015f, 0.03f), Bark * F(0.8f, 1.2f), Split);
                    Clods(a, b, Some(10), wide);
                    break;
            }
        }

        Tint Masonry()
        {
            var l = m.House.Look;
            return l == PlanLook.Brick || l == PlanLook.Factory || l == PlanLook.Shop || l == PlanLook.Manor ? T(0.56f, 0.33f, 0.26f) : l == PlanLook.Cabin ? T(0.6f, 0.47f, 0.32f) : T(0.62f, 0.6f, 0.56f);
        }

        // ── 조각들 (a 는 오른쪽, b 는 적이 온 쪽) ─────────────────────

        /// <summary>발로 헤집은 바닥.</summary>
        void Scuff(float a, float b, float r)
        {
            Rag(a, b, r, r * 0.6f, F(-0.3f, 0.3f), 13, 0.28f, 0, Worn(m_Snow ? T(0.6f, 0.63f, 0.69f) : Under(a, b) * 0.74f, 0f), 0.8f);
            for (int i = 0; i < 4; i++) { float s = F(0.1f, 0.24f); Rag(a + F(-r, r), b + F(-r, r) * 0.8f, s, s * 0.5f, F(0f, 3f), 7, 0.3f, 1, m_C.Dirt * F(0.55f, 0.85f), 1f); }
        }

        /// <summary>쏟아진 탄피. 가운데로 갈수록 쌓여 있다.</summary>
        void Brasses(float a, float b, int n, float wide)
        {
            m_Bare = !Old;
            for (; n > 0; n--)
            {
                float d = Next() * Next() * wide * 1.6f, t = F(0f, 6.28f), x = a + Cos(t) * d, z = b + Sin(t) * d;
                if (!At(x, z, 0.03f, out float px, out float pz)) continue;
                float yaw = F(0f, 6.28f), l = F(0.044f, 0.056f), w = 0.016f, h = 0.023f, y = Level(5) + (d < wide * 0.25f ? F(0f, 0.012f) : 0f), dx = Cos(yaw), dz = Sin(yaw);
                var c = Worn(Old ? Dull : Brass, 0f) * F(0.8f, 1.2f);
                P p0 = new P(px - dx * l, y + h, pz - dz * l), p1 = new P(px + dx * l, y + h, pz + dz * l);
                foreach (float s in new[] { -1f, 1f })
                {
                    P q0 = new P(p0.X - dz * w * s, y, p0.Z + dx * w * s), q1 = new P(p1.X - dz * w * s, y, p1.Z + dx * w * s);
                    Quad(p0, p1, q1, q0, new P(-dz * s, 0.6f, dx * s), c * (s > 0f ? 1.15f : 0.8f), 0.1f);
                }
                Tri(p1, new P(p1.X - dz * w, y, p1.Z + dx * w), new P(p1.X + dz * w, y, p1.Z - dx * w), new P(dx, 0.2f, dz), T(0.16f, 0.13f, 0.09f), 0f);
            }
            m_Bare = true;
        }

        void Mags(float a, float b, int n, float wide)
        {
            m_Bare = !Old;
            for (; n > 0; n--)
            {
                float x = a + F(-wide, wide), z = b + F(-wide, wide) * 0.6f, yaw = F(0f, 6.28f);
                if (!At(x, z, 0.12f, out float px, out float pz)) continue;
                var c = Steel * F(0.8f, 1.5f);
                float y = Level(5), ca = Cos(yaw), sa = Sin(yaw);
                // 살짝 꺾인 두 토막과 비어 있는 입
                Brick(px, pz, yaw, 0.065f, 0.045f, y, 0.032f, c);
                Brick(px + ca * 0.105f - sa * 0.008f, pz + sa * 0.105f + ca * 0.008f, yaw + 0.22f, 0.05f, 0.044f, y, 0.03f, c * 0.85f);
                Flat(px - ca * 0.05f, pz - sa * 0.05f, yaw, 0.012f, 0.03f, y + 0.0335f, Dull);
            }
            m_Bare = true;
        }

        /// <summary>구덩이: 흩어진 흙, 그을음과 뻗어 나간 줄기, 낮게 솟은 둘레와 어두운 바닥.</summary>
        void Crater(float a, float b, float r)
        {
            if (!At(a, b, r, out float x, out float z)) return;
            for (int i = 0; i < 8; i++) if (!Open(x + Cos(i * 0.785f) * r * 1.1f, z + Sin(i * 0.785f) * r * 1.1f, 0.05f)) return;
            bool hard = Top(x, z) != GroundPaint.Top.Bare && Top(x, z) != GroundPaint.Top.Dirt;
            Tint soil = m_C.Dirt * 0.8f, dark = Worn(Soot, 0.35f);
            Rag(a, b, r * 1.9f, r * 1.6f, F(0f, 3f), 19, 0.3f, 0, Worn(Tint.Mix(soil, Under(a, b), 0.35f), 0.1f), 1f);
            Rag(a, b, r * 1.5f, r * 1.35f, F(0f, 3f), 21, 0.26f, 1, Tint.Mix(dark, soil, Old ? 0.55f : 0.3f), 0.6f);
            for (int i = N(9, 14); i > 0; i--) Ray(a, b, F(0f, 6.28f), r * 1.05f, r * F(1.7f, 2.7f), r * F(0.12f, 0.26f), 2, Tint.Mix(dark, soil, F(0.1f, 0.5f)));
            const int Sides = 14;
            var h = new float[Sides]; var k = new float[Sides];
            for (int i = 0; i < Sides; i++) { h[i] = C(0.2f) ? 0.006f : F(0.016f, 0.033f); k[i] = F(0.78f, 1.18f); }
            float y = Level(3);
            P On(int i, float f, float up) { i %= Sides; float t = i * 6.2832f / Sides; return new P(x + Cos(t) * r * f * k[i], y + up * h[i], z + Sin(t) * r * f * k[i]); }
            var lip = hard ? Tint.Mix(Under(a, b), soil, 0.35f) * 0.95f : soil * 1.12f;
            for (int i = 0; i < Sides; i++)
            {
                float t = (i + 0.5f) * 6.2832f / Sides, cx = Cos(t), cz = Sin(t);
                Quad(On(i, 1.05f, 0f), On(i + 1, 1.05f, 0f), On(i + 1, 0.84f, 1f), On(i, 0.84f, 1f), new P(cx * 0.45f, 1f, cz * 0.45f), Tint.Mix(lip, dark, F(0f, 0.6f)), 1f);
                Quad(On(i, 0.84f, 1f), On(i + 1, 0.84f, 1f), On(i + 1, 0.5f, 0.1f), On(i, 0.5f, 0.1f), new P(-cx * 0.9f, 0.8f, -cz * 0.9f), Tint.Mix(soil, dark, 0.45f) * 0.8f, 1f);
                Tri(new P(x, y + 0.001f, z), On(i, 0.5f, 0.1f), On(i + 1, 0.5f, 0.1f), new P(0f, 1f, 0f), Tint.Mix(soil, dark, 0.8f) * 0.7f, 0.6f);
            }
            if (hard) Rubble(a, b, N(8, 14), r * 1.9f, Under(a, b) * 1.15f);
            Clods(a, b, N(8, 15), r * 2.1f);
        }

        /// <summary>불탄 자리: 숯이 된 바닥과 가운데의 재, 타다 남은 나무와 천.</summary>
        void Fire(float a, float b, float r)
        {
            var dark = Worn(Soot, 0.3f);
            Rag(a, b, r * 1.5f, r * 1.2f, F(0f, 3f), 21, 0.3f, 0, Tint.Mix(dark, Under(a, b), 0.5f), 0.7f);
            Rag(a, b, r * 1.1f, r * 0.9f, F(0f, 3f), 19, 0.25f, 1, dark, 0.5f);
            for (int i = N(6, 10); i > 0; i--) Ray(a, b, F(0f, 6.28f), r * 0.9f, r * F(1.5f, 2f), r * F(0.12f, 0.25f), 2, Tint.Mix(dark, Under(a, b), F(0.1f, 0.5f)));
            Rag(a + F(-0.1f, 0.1f), b + F(-0.1f, 0.1f), r * 0.62f, r * 0.48f, F(0f, 3f), 15, 0.3f, 3, Ash * (Old ? 0.72f : 0.9f), 0.8f);
            for (int i = N(6, 11); i > 0; i--) { float s = F(0.06f, 0.2f), t = F(0f, 6.28f), d = r * F(0.3f, 1f); Rag(a + Cos(t) * d, b + Sin(t) * d, s, s * F(0.4f, 0.9f), F(0f, 3f), 7, 0.35f, 4, (C(0.5f) ? Ash : Soot) * F(0.8f, 1.2f), 0.4f); }
            for (int i = N(6, 10); i > 0; i--) Stick(a + F(-r, r) * 0.7f, b + F(-r, r) * 0.7f, F(0.25f, 0.8f), F(0.018f, 0.032f), T(0.1f, 0.09f, 0.085f) * F(0.8f, 1.5f), Ash);
            for (int i = 0; i < 3; i++) Cloth(a + F(-r, r), b + F(-r, r), F(0.1f, 0.18f), Tint.Mix(s_Cloth[N(0, s_Cloth.Length)], Soot, 0.6f));
        }

        void Ray(float a, float b, float t, float from, float to, float wide, int layer, Tint c)
        {
            float bx = a + Cos(t) * from, bz = b + Sin(t) * from, ex = a + Cos(t) * to, ez = b + Sin(t) * to;
            if (!At(bx, bz, 0f, out float x0, out float z0) || !At(ex, ez, 0f, out float x1, out float z1)) return;
            float dx = x1 - x0, dz = z1 - z0, l = (float)Math.Sqrt(dx * dx + dz * dz), y = Level(layer), k = wide * 0.5f / l;
            // 끝은 뭉툭하고 그 앞에 몇 점이 더 튄다
            float e = F(0.25f, 0.6f), mx = (x0 + x1) * 0.5f + dz * k * F(-0.6f, 0.6f), mz = (z0 + z1) * 0.5f - dx * k * F(-0.6f, 0.6f), q = F(0.7f, 1.15f);
            P up = new P(0f, 1f, 0f), m0 = new P(mx - dz * k * q, y, mz + dx * k * q), m1 = new P(mx + dz * k * q, y, mz - dx * k * q);
            Quad(new P(x0 - dz * k, y, z0 + dx * k), m0, m1, new P(x0 + dz * k, y, z0 - dx * k), up, c, 0.5f);
            Quad(m0, new P(x1 - dz * k * e, y, z1 + dx * k * e), new P(x1 + dz * k * e, y, z1 - dx * k * e), m1, up, c, 0.5f);
            if (C(0.5f)) { float s = F(0.03f, 0.07f), o = to * F(1.08f, 1.3f); Rag(a + Cos(t) * o, b + Sin(t) * o, s, s * 0.7f, t, 6, 0.3f, layer, c, 0.5f); }
        }

        /// <summary>끌린 자국. 끝나는 자리를 돌려준다.</summary>
        (float a, float b) Trail(float a, float b, float yaw, int parts)
        {
            float bend = F(-0.12f, 0.12f), wide = F(0.3f, 0.42f);
            var c = Worn(m_Snow ? T(0.55f, 0.6f, 0.68f) : Tint.Mix(Under(a, b) * 0.62f, m_C.Dirt * 0.6f, 0.45f), 0.1f);
            for (; parts > 0; parts--)
            {
                float na = a + Sin(yaw) * 0.42f, nb = b + Cos(yaw) * 0.42f;
                if (!At(na, nb, 0.25f, out float x1, out float z1) || !At(a, b, 0f, out float x0, out float z0)) break;
                float dx = (x1 - x0) / 0.42f, dz = (z1 - z0) / 0.42f, y = Level(4);
                // 굽은 데가 벌어지지 않게 조금 겹친다
                x0 -= dx * 0.03f; z0 -= dz * 0.03f; x1 += dx * 0.03f; z1 += dz * 0.03f;
                void Smear(float off, float w, float up, Tint t)
                    => Quad(new P(x0 - dz * (off - w), y + up, z0 + dx * (off - w)), new P(x1 - dz * (off - w), y + up, z1 + dx * (off - w)), new P(x1 - dz * (off + w), y + up, z1 + dx * (off + w)), new P(x0 - dz * (off + w), y + up, z0 + dx * (off + w)), new P(0f, 1f, 0f), t, 0.6f);
                if (!C(0.04f)) Smear(0f, wide * F(0.4f, 0.55f), 0f, c * F(0.94f, 1.06f));
                // 두 뒤꿈치가 더 깊이 긁었다
                foreach (float s in new[] { -0.09f, 0.1f }) if (!C(0.18f)) Smear(s + F(-0.015f, 0.015f), 0.022f, 0.0026f, c * 0.66f);
                if (C(0.16f)) Puff(a + F(-0.3f, 0.3f), b + F(-0.3f, 0.3f), F(0.03f, 0.05f));
                a = na; b = nb; yaw += bend + F(-0.08f, 0.08f);
            }
            return (a, b);
        }

        void Steps(float a, float b, float yaw, int n)
        {
            var c = m_Snow ? T(0.5f, 0.56f, 0.66f) : m_C.Dirt * 0.5f;
            float bend = F(-0.1f, 0.1f);
            for (int i = 0; i < n; i++, yaw += bend)
            {
                float s = i % 2 == 0 ? 0.11f : -0.11f;
                a += Sin(yaw) * 0.5f; b += Cos(yaw) * 0.5f;
                if (!At(a, b, 0.2f, out _, out _)) return;
                if (Top(a, b, out var k) && !m_Snow && k != GroundPaint.Top.Bare && k != GroundPaint.Top.Dirt) continue;
                float t = 1.5708f - yaw, fa = a + Cos(yaw) * s, fb = b - Sin(yaw) * s;
                Rag(fa, fb, 0.095f, 0.05f, t, 8, 0.06f, 5, c, 0.2f);
                Rag(fa - Sin(yaw) * 0.13f, fb - Cos(yaw) * 0.13f, 0.045f, 0.042f, t, 7, 0.06f, 5, c * 0.95f, 0.2f);
            }
        }

        void Remains((float a, float b) at, float wide) => Remains(at.a, at.b, wide);

        /// <summary>쓰러진 인형이 남긴 것: 솜, 단추, 천 조각, 금 간 도자기. 인형 자체는 없다.</summary>
        void Remains(float a, float b, float wide)
        {
            var cloth = s_Cloth[N(0, s_Cloth.Length)];
            for (int i = N(5, 9); i > 0; i--) Puff(a + F(-wide, wide) * 0.8f, b + F(-wide, wide) * 0.8f, F(0.04f, 0.1f));
            for (int i = N(2, 5); i > 0; i--) Cloth(a + F(-wide, wide), b + F(-wide, wide), F(0.07f, 0.17f), cloth * F(0.85f, 1.1f));
            for (int i = N(2, 5); i > 0; i--) Button(a + F(-wide, wide), b + F(-wide, wide), C(0.5f) ? T(0.16f, 0.14f, 0.15f) : s_Cloth[N(0, s_Cloth.Length)] * 1.2f);
            for (int i = N(3, 6); i > 0; i--) Porcelain(a + F(-wide, wide) * 0.7f, b + F(-wide, wide) * 0.7f, F(0.04f, 0.09f));
            // 풀려 나온 실
            float x = a, z = b, yaw = F(0f, 6.28f);
            for (int i = 0; i < 7; i++)
            {
                float nx = x + Cos(yaw) * 0.09f, nz = z + Sin(yaw) * 0.09f;
                if (!At(x, z, 0f, out float x0, out float z0) || !At(nx, nz, 0f, out float x1, out float z1)) break;
                Line(x0, z0, x1, z1, 0.008f, Level(6), cloth * 1.25f);
                x = nx; z = nz; yaw += F(-1f, 1f);
            }
        }

        void Puff(float a, float b, float r)
        {
            if (!At(a, b, 0.02f, out float x, out float z)) return;
            Dome(x, z, r, r * F(0.7f, 1f), F(0f, 3f), 7, Level(5), Math.Min(0.03f, r * 0.55f), Worn(Stuffing, 0f) * (Old ? 0.72f : F(0.92f, 1.05f)));
        }

        void Cloth(float a, float b, float r, Tint c)
        {
            float yaw = F(0f, 3f);
            if (!Rag(a, b, r, r * F(0.5f, 0.8f), yaw, 7, 0.34f, 5, Worn(c, 0.1f), 0.3f)) return;
            // 시침질 한 줄
            if (!At(a, b, 0f, out float x, out float z)) return;
            float y = Level(6);
            for (int i = -1; i <= 1; i++) Flat(x + Cos(yaw) * i * r * 0.36f, z + Sin(yaw) * i * r * 0.36f, yaw, r * 0.1f, 0.005f, y, Stuffing);
        }

        void Button(float a, float b, Tint c)
        {
            if (!At(a, b, 0.03f, out float x, out float z)) return;
            float y = Level(5), r = F(0.028f, 0.04f), yaw = F(0f, 3f);
            Disc(x, z, r, 8, y, 0.011f, c);
            foreach (float s in new[] { -1f, 1f }) Flat(x + Cos(yaw) * s * r * 0.3f, z + Sin(yaw) * s * r * 0.3f, yaw, r * 0.13f, r * 0.13f, y + 0.012f, c * 0.3f);
        }

        /// <summary>금 간 도자기 한 조각.</summary>
        void Porcelain(float a, float b, float r)
        {
            if (!At(a, b, 0.05f, out float x, out float z)) return;
            float y = Level(5), yaw = F(0f, 6.28f);
            int n = N(4, 7);
            var p = new P[n];
            for (int i = 0; i < n; i++) { float t = yaw + i * 6.2832f / n, k = r * F(0.6f, 1.1f); p[i] = new P(x + Cos(t) * k, y + 0.014f, z + Sin(t) * k); }
            var c = China * (Old ? 0.85f : 1.05f);
            for (int i = 0; i < n; i++)
            {
                P q = p[i], o = p[(i + 1) % n];
                Tri(new P(x, y + 0.014f, z), q, o, new P(0f, 1f, 0f), c, 0f);
                Quad(q, o, new P(o.X, y, o.Z), new P(q.X, y, q.Z), new P(q.X + o.X - 2f * x, 0f, q.Z + o.Z - 2f * z), c * 0.7f, 0f);
            }
            for (int i = 0; i < n; i += 2) Line(x, z, x + (p[i].X - x) * 0.85f, z + (p[i].Z - z) * 0.85f, 0.006f, y + 0.0148f, T(0.3f, 0.22f, 0.2f));
        }

        /// <summary>밟혀 납작해진 모자.</summary>
        void Hat(float a, float b, float chance)
        {
            if (!C(chance) || !At(a, b, 0.2f, out float x, out float z)) return;
            m_Bare = !Old;
            var c = Worn(s_Kit[N(0, s_Kit.Length)], 0f);
            float y = Level(5);
            Disc(x, z, 0.15f, 11, y, 0.008f, c * 0.8f);
            Disc(x, z, 0.1f, 10, y + 0.008f, 0.02f, c * 1.15f, 0.085f);
            for (int i = 0; i < 8; i++) { float t = i * 0.785f; Flat(x + Cos(t) * 0.118f, z + Sin(t) * 0.118f, t, 0.006f, 0.04f, y + 0.0095f, c * 0.5f); }
            m_Bare = true;
        }

        /// <summary>급히 쌓은 모래주머니 몇 개. 벽이나 물건에 바짝 붙인다.</summary>
        void Bags(float a, float b, bool item)
        {
            int n = item ? 3 : 4;
            var spots = new List<(float a, float y)>();
            for (int i = 0; i < n; i++) spots.Add(((i - (n - 1) * 0.5f) * 0.47f + F(-0.03f, 0.03f), 0f));
            for (int i = 0; i < n - 1; i++) if (!C(0.2f)) spots.Add(((i - (n - 2) * 0.5f) * 0.47f + F(-0.05f, 0.05f), 0.15f));
            foreach (float e in new[] { -0.5f, 0f, 0.5f }) if (!Backed(a + e * n * 0.47f, b)) return;
            m_Bare = !Old;
            foreach (var (o, up) in spots)
            {
                World(a + o, b, out float x, out float z);
                Sandbag(x, z, -m.Yaw + F(-0.08f, 0.08f), m_Base + up, Worn(Sack, 0.1f) * F(0.82f, 1.1f));
            }
            // 터져서 흘러나온 모래
            m_Bare = true;
            Rag(a + F(-0.6f, 0.6f), b + (item ? -0.34f : 0.34f), F(0.2f, 0.32f), F(0.1f, 0.16f), 0f, 11, 0.25f, 3, T(0.7f, 0.6f, 0.42f) * 0.95f, 1f);
        }

        void Sandbag(float x, float z, float yaw, float y, Tint c)
        {
            const int Sides = 8;
            float ca = Cos(yaw), sa = Sin(yaw);
            P On(int i, float k, float up) { float t = (i % Sides + 0.5f) * 6.2832f / Sides, px = Cos(t) * 0.245f * k, pz = Sin(t) * 0.14f * k; return new P(x + px * ca - pz * sa, y + up, z + px * sa + pz * ca); }
            for (int i = 0; i < Sides; i++)
            {
                P mid = On(i, 1f, 0f), to = On(i + 1, 1f, 0f); var n = new P(mid.X + to.X - 2f * x, 0f, mid.Z + to.Z - 2f * z);
                float l = (float)Math.Sqrt(n.X * n.X + n.Z * n.Z); n = new P(n.X / l, 0f, n.Z / l);
                Quad(On(i, 0.94f, 0f), On(i + 1, 0.94f, 0f), On(i + 1, 1f, 0.08f), On(i, 1f, 0.08f), new P(n.X, -0.1f, n.Z), c * 0.72f, 1f);
                Quad(On(i, 1f, 0.08f), On(i + 1, 1f, 0.08f), On(i + 1, 0.72f, 0.155f), On(i, 0.72f, 0.155f), new P(n.X, 1.1f, n.Z), c, 1f);
                Tri(new P(x, y + 0.165f, z), On(i, 0.72f, 0.155f), On(i + 1, 0.72f, 0.155f), new P(0f, 1f, 0f), c * 1.1f, 1f);
            }
        }

        /// <summary>벗어 두고 간 배낭: 등판을 벽이나 물건에 기댔다.</summary>
        void Pack(float a, float b)
        {
            if (!Backed(a, b)) return;
            m_Bare = !Old;
            World(a, b, out float x, out float z);
            var c = s_Kit[N(0, s_Kit.Length)] * F(0.9f, 1.15f);
            float yaw = -m.Yaw, face = m.Kind == ScarKind.Stand ? -1f : 1f, y = m_Base;
            P Off(float u, float v) { World(a + u, b + v * face, out float px, out float pz); return new P(px, 0f, pz); }
            Brick(x, z, yaw, 0.15f, 0.08f, y, 0.33f, c);
            Brick(x, z, yaw, 0.16f, 0.09f, y + 0.27f, 0.09f, c * 0.78f);
            var q = Off(0f, 0.1f); Brick(q.X, q.Z, yaw, 0.1f, 0.035f, y + 0.03f, 0.16f, c * 1.12f);
            foreach (float s in new[] { -0.07f, 0.07f }) { q = Off(s, 0.086f); Brick(q.X, q.Z, yaw, 0.012f, 0.01f, y + 0.2f, 0.12f, Bark); }
            q = Off(0f, 0f); Brick(q.X, q.Z, yaw, 0.17f, 0.05f, y + 0.36f, 0.08f, T(0.5f, 0.45f, 0.36f));
            m_Bare = true;
        }

        /// <summary>높은 것을 두어도 되는지: 벽이나 물건에 붙었고, 문 앞도 상자 곁도 아니다.</summary>
        bool Backed(float a, float b)
        {
            World(a, b, out float x, out float z);
            bool wall = m.House != null && m.Kind != ScarKind.Stand;
            if (Top(x, z) == GroundPaint.Top.Other || !m_Rules.Clear(x, z, 0.3f) || m_Plan.Indoors(x, z, -0.05f)) return false;
            return wall ? m_Plan.HitsWall(x, z, 0.2f) && !m_Plan.HitsItem(x, z, 0.3f) : m_Plan.HitsItem(x, z, 0.24f) && !m_Plan.HitsItem(x, z, 0.06f) && !m_Plan.HitsWall(x, z, 0.3f);
        }

        void Rubble(float a, float b, int n, float wide, Tint c)
        {
            m_Bare = !Old;
            for (; n > 0; n--)
            {
                float s = F(0.03f, 0.1f), x = a + F(-wide, wide), z = b + F(-wide, wide), t = F(0f, 1.57f);
                if (!At(x, z, 0.03f, out float px, out float pz)) continue;
                if (C(0.4f)) Brick(px, pz, t, s * 0.8f, s * 0.5f, Level(5), Math.Min(0.032f, s * 0.6f), c * F(0.75f, 1.12f));
                else Dome(px, pz, s * 0.75f, s * 0.6f, t, 4, Level(5), Math.Min(0.032f, s * 0.6f), c * F(0.75f, 1.12f));
            }
            m_Bare = true;
        }

        void Clods(float a, float b, int n, float wide)
        {
            for (; n > 0; n--)
            {
                float s = F(0.03f, 0.08f);
                if (At(a + F(-wide, wide), b + F(-wide, wide), 0.03f, out float x, out float z)) Dome(x, z, s, s * 0.8f, F(0f, 3f), 5, Level(5), Math.Min(0.032f, s * 0.6f), m_C.Dirt * F(0.5f, 0.9f));
            }
        }

        void Shard(float a, float b, float s, Tint c)
        {
            if (!At(a, b, 0.02f, out float x, out float z)) return;
            float t = F(0f, 6.28f), y = Level(5);
            P On(float d, float k) => new P(x + Cos(t + d) * s * k, y, z + Sin(t + d) * s * k);
            Tri(On(0f, 1f), On(F(1.9f, 2.4f), F(0.4f, 0.8f)), On(F(3.8f, 4.4f), F(0.4f, 0.8f)), new P(0f, 1f, 0f), c, 0f);
        }

        void Splinter(float a, float b, float l, float w, Tint c)
        {
            if (!At(a, b, 0.03f, out float x, out float z)) return;
            m_Bare = !Old;
            float t = F(0f, 6.28f), y = Level(5), dx = Cos(t), dz = Sin(t), up = F(0.008f, 0.028f);
            P p0 = new P(x - dx * l * 0.5f, y, z - dz * l * 0.5f), p1 = new P(x + dx * l * 0.5f, y + up * 0.4f, z + dz * l * 0.5f);
            P q = new P(x - dz * w, y, z + dx * w), o = new P(x + dz * w * 0.8f, y + up, z - dx * w * 0.8f);
            Tri(p0, o, q, new P(-dz * 0.4f, 1f, dx * 0.4f), c * F(0.9f, 1.1f), 0.2f);
            Tri(o, p1, q, new P(-dz * 0.4f, 1f, dx * 0.4f), c * F(0.65f, 0.9f), 0.2f);
            m_Bare = true;
        }

        /// <summary>부러진 나무 막대 (속살이 드러난 끝).</summary>
        void Stick(float a, float b, float l, float r, Tint c, Tint end)
        {
            float t = F(0f, 6.28f);
            if (!At(a, b, 0.05f, out float x, out float z)) return;
            if (!Open(x + Cos(t) * l * 0.5f, z + Sin(t) * l * 0.5f, 0.02f) || !Open(x - Cos(t) * l * 0.5f, z - Sin(t) * l * 0.5f, 0.02f)) return;
            m_Bare = !Old;
            float y = Level(5), dx = Cos(t), dz = Sin(t), h = Math.Min(0.032f, r * 1.5f);
            P On(float s, float off, float up) => new P(x + dx * s - dz * off, y + up, z + dz * s + dx * off);
            float e = l * 0.5f, cut = e - Math.Min(0.07f, l * 0.2f);
            foreach (float s in new[] { -1f, 1f })
            {
                var n = new P(-dz * s, 0.7f, dx * s);
                Quad(On(-e, s * r, 0f), On(cut, s * r * 0.8f, 0f), On(cut, 0f, h * 0.85f), On(-e, 0f, h), n, c * (s > 0f ? 1.1f : 0.75f), 0.5f);
                Tri(On(cut, s * r * 0.8f, 0f), On(e, 0f, 0.004f), On(cut, 0f, h * 0.85f), n, end * (s > 0f ? 1f : 0.8f), 0.3f);
            }
            m_Bare = true;
        }

        // ── 바탕 ───────────────────────────────

        void World(float a, float b, out float x, out float z) { x = m.X + a * m_Cos + b * m_Sin; z = m.Z - a * m_Sin + b * m_Cos; }
        GroundPaint.Top Top(float x, float z) => m_Rules.Ground.TopAt(x, z);
        bool Top(float a, float b, out GroundPaint.Top k) { World(a, b, out float x, out float z); k = Top(x, z); return true; }
        bool Open(float x, float z, float r) => Top(x, z) != GroundPaint.Top.Other && !m_Plan.HitsItem(x, z, r) && !m_Plan.HitsWall(x, z, r) && m_Rules.Clear(x, z, r * 0.5f);
        /// <summary>자리 기준의 점이 무엇을 놓을 만한 트인 바닥이면 그 지도 좌표.</summary>
        bool At(float a, float b, float r, out float x, out float z)
        {
            World(a, b, out x, out z);
            float dx = x - m.X, dz = z - m.Z;
            return dx * dx + dz * dz < (ScarRules.Reach - 0.7f) * (ScarRules.Reach - 0.7f) && Open(x, z, r);
        }

        Tint Under(float a, float b)
        {
            World(a, b, out float x, out float z);
            switch (Top(x, z))
            {
                case GroundPaint.Top.Asphalt: return m_C.Asphalt;
                case GroundPaint.Top.Slab: case GroundPaint.Top.Paved: return m_C.Pier;
                case GroundPaint.Top.Dirt: return m_C.Dirt;
                default: return m_Snow ? SnowTone : m_C.Grass;
            }
        }

        /// <summary>오래된 것은 바닥 빛깔로 바랜다.</summary>
        Tint Worn(Tint c, float more) => Old ? Tint.Mix(c, Under(0f, 0f) * 0.8f, 0.22f + more * m.Age) : c;

        /// <summary>겹치는 차례의 높이. 같은 켜끼리도 조금씩 달라 번쩍이지 않는다.</summary>
        float Level(int layer) => m_Base + layer * Step + m_Layer++ % 8 * Hair;

        readonly struct P { public readonly float X, Y, Z; public P(float x, float y, float z) { X = x; Y = y; Z = z; } }

        void Tri(P a, P b, P c, P n, Tint col, float tex)
        {
            float ux = b.X - a.X, uy = b.Y - a.Y, uz = b.Z - a.Z, vx = c.X - a.X, vy = c.Y - a.Y, vz = c.Z - a.Z;
            float cx = uy * vz - uz * vy, cy = uz * vx - ux * vz, cz = ux * vy - uy * vx;
            if (cx * n.X + cy * n.Y + cz * n.Z < 0f) (b, c) = (c, b);
            float l = (float)Math.Sqrt(n.X * n.X + n.Y * n.Y + n.Z * n.Z), nx = n.X / l, ny = n.Y / l, nz = n.Z / l;
            // 눈 지도에서는 위를 보는 면이 눈에 덮이므로, 제 빛깔을 보일 것은 법선을 눕힌다
            if (m_Snow && m_Bare && ny > LeanY) { nx = LeanX; ny = LeanY; nz = LeanZ; }
            int i = m_Pen.Vert(m_Into, a.X, a.Y, a.Z, nx, ny, nz, col, tex);
            m_Pen.Vert(m_Into, b.X, b.Y, b.Z, nx, ny, nz, col, tex);
            m_Pen.Vert(m_Into, c.X, c.Y, c.Z, nx, ny, nz, col, tex);
            m_Pen.Face(m_Into, i, i + 1, i + 2);
        }
        void Quad(P a, P b, P c, P d, P n, Tint col, float tex) { Tri(a, b, c, n, col, tex); Tri(a, c, d, n, col, tex); }

        void Flat(float x, float z, float yaw, float hx, float hz, float y, Tint c)
        {
            float ca = Cos(yaw), sa = Sin(yaw);
            P On(float a, float b) => new P(x + a * ca - b * sa, y, z + a * sa + b * ca);
            Quad(On(-hx, -hz), On(hx, -hz), On(hx, hz), On(-hx, hz), new P(0f, 1f, 0f), c, 0.1f);
        }
        void Line(float x0, float z0, float x1, float z1, float wide, float y, Tint c)
        {
            float dx = x1 - x0, dz = z1 - z0;
            Flat((x0 + x1) * 0.5f, (z0 + z1) * 0.5f, (float)Math.Atan2(dz, dx), (float)Math.Sqrt(dx * dx + dz * dz) * 0.5f, wide * 0.5f, y, c);
        }

        /// <summary>밑면이 없는 상자.</summary>
        void Brick(float x, float z, float yaw, float hx, float hz, float y, float h, Tint c)
        {
            float ca = Cos(yaw), sa = Sin(yaw);
            P On(float a, float b, float up) => new P(x + a * ca - b * sa, y + up, z + a * sa + b * ca);
            Quad(On(-hx, -hz, h), On(hx, -hz, h), On(hx, hz, h), On(-hx, hz, h), new P(0f, 1f, 0f), c * 1.1f, 0.3f);
            foreach (float s in new[] { -1f, 1f })
            {
                Quad(On(s * hx, -hz, 0f), On(s * hx, hz, 0f), On(s * hx, hz, h), On(s * hx, -hz, h), new P(s * ca, 0f, s * sa), c * 0.78f, 0.3f);
                Quad(On(-hx, s * hz, 0f), On(hx, s * hz, 0f), On(hx, s * hz, h), On(-hx, s * hz, h), new P(-s * sa, 0f, s * ca), c * 0.9f, 0.3f);
            }
        }

        void Dome(float x, float z, float rx, float rz, float yaw, int sides, float y, float h, Tint c)
        {
            float ca = Cos(yaw), sa = Sin(yaw);
            P On(int i) { float t = i % sides * 6.2832f / sides, px = Cos(t) * rx, pz = Sin(t) * rz; return new P(x + px * ca - pz * sa, y, z + px * sa + pz * ca); }
            var top = new P(x, y + h, z);
            for (int i = 0; i < sides; i++) { P p = On(i), q = On(i + 1); Tri(top, p, q, new P((p.X + q.X) * 0.5f - x, rx * 0.7f, (p.Z + q.Z) * 0.5f - z), c * (0.8f + 0.25f * (i % 3) * 0.5f), 0.3f); }
        }

        void Disc(float x, float z, float r, int sides, float y, float h, Tint c, float top = 0f)
        {
            if (top == 0f) top = r * 0.92f;
            P On(int i, float k, float up) { float t = i % sides * 6.2832f / sides; return new P(x + Cos(t) * k, y + up, z + Sin(t) * k); }
            for (int i = 0; i < sides; i++)
            {
                float t = (i + 0.5f) * 6.2832f / sides;
                Tri(new P(x, y + h, z), On(i, top, h), On(i + 1, top, h), new P(0f, 1f, 0f), c, 0.2f);
                Quad(On(i, r, 0f), On(i + 1, r, 0f), On(i + 1, top, h), On(i, top, h), new P(Cos(t), 0.3f, Sin(t)), c * 0.75f, 0.2f);
            }
        }

        /// <summary>가장자리가 너덜한 얼룩. 벽·물·물건에 닿는 쪽은 그 앞에서 멈춘다. 가운데가 막혔으면 그리지 않는다.</summary>
        bool Rag(float a, float b, float rx, float rz, float yaw, int sides, float rough, int layer, Tint c, float tex)
        {
            if (!At(a, b, 0f, out float x, out float z)) return false;
            float ca = Cos(yaw), sa = Sin(yaw), y = Level(layer);
            var rim = new P[sides];
            for (int i = 0; i < sides; i++)
            {
                float t = i * 6.2832f / sides, k = 1f + F(-rough, rough), px = Cos(t) * rx * k, pz = Sin(t) * rz * k, dx = px * ca - pz * sa, dz = px * sa + pz * ca;
                int cut = 0;
                while (cut < 4 && Top(x + dx, z + dz) == GroundPaint.Top.Other) { dx *= 0.6f; dz *= 0.6f; cut++; }
                if (cut == 4) { dx = dz = 0f; }
                rim[i] = new P(x + dx, y, z + dz);
            }
            for (int i = 0; i < sides; i++) Tri(new P(x, y, z), rim[i], rim[(i + 1) % sides], new P(0f, 1f, 0f), c, tex);
            return true;
        }

        float Next() { m_R ^= m_R << 13; m_R ^= m_R >> 17; m_R ^= m_R << 5; return (m_R & 0xffffff) / 16777216f; }
        float F(float a, float b) => a + (b - a) * Next();
        bool C(float p) => Next() < p;
        int N(int a, int b) => a + (int)(Next() * (b - a));
        static float Sin(float a) => (float)Math.Sin(a);
        static float Cos(float a) => (float)Math.Cos(a);

        // ── 벽 ───────────────────────────────

        static readonly WallPoint s_Out = new WallPoint(0f, 0f, 1f);
        /// <summary>벽 아래 띠(3cm)보다 앞, 벽에서 나오는 가장 먼 거리.</summary>
        public const float WallSkin = 0.0365f, WallDeep = 0.06f;
        /// <summary>떨어져 나간 모서리가 벽 토막의 끝을 지나 건물의 귀퉁이까지 나가는 만큼: 꺾인 두 벽의 것이 귀퉁이에서 만난다.</summary>
        public const float Wrap = PlanBuilding.WallThickness * 0.5f + WallSkin;

        /// <summary>벽의 흔적을 그린다. body 는 벽의 칠, core 는 그 속의 빛깔.</summary>
        public static void Wall(IFacadePen pen, List<ScarMark> marks, Tint body, PlanLook look)
        {
            var core = look == PlanLook.Metal ? Steel * 1.3f : look == PlanLook.Cabin ? Split : look == PlanLook.Brick || look == PlanLook.Factory || look == PlanLook.Shop || FacadeRules.Homely(look) ? T(0.55f, 0.33f, 0.26f) : T(0.5f, 0.49f, 0.47f);
            foreach (var k in marks)
            {
                var r = new Random(k.Seed);
                float Rnd(float a, float b) => a + (float)r.NextDouble() * (b - a);
                void Skew(float u, float y, float w, float h, float turn, float o, Tint c)
                {
                    float ca = Cos(turn), sa = Sin(turn);
                    WallPoint On(float a, float b) => new WallPoint(u + a * ca - b * sa, y + a * sa + b * ca, o);
                    pen.Quad(On(-w, -h), On(-w, h), On(w, h), On(w, -h), s_Out, c, 0.5f);
                }
                float hw = k.W * 0.5f, hh = k.H * 0.5f;
                switch (k.Kind)
                {
                    case ScarMarkKind.Hole:
                        // 떨어져 나간 칠 두 겹과 구멍. 돌려도 네모 밖으로 나가지 않게 줄인다
                        var chip = Tint.Mix(Tint.Mix(body, look == PlanLook.Metal ? T(0.62f, 0.64f, 0.65f) : look == PlanLook.Cabin ? Split : T(0.8f, 0.77f, 0.7f), 0.6f), body, k.Age * 0.4f);
                        float turn = Rnd(0f, 1.57f), s = hw * 0.69f;
                        Skew(k.U, k.Y, s, s * Rnd(0.6f, 1f), turn, WallSkin, chip);
                        Skew(k.U, k.Y, s, s * Rnd(0.5f, 0.9f), turn + 0.8f, WallSkin + 0.002f, chip * 0.92f);
                        Skew(k.U, k.Y, s * 0.42f, s * 0.42f, turn + 0.4f, WallSkin + 0.004f, Tint.Mix(Soot, body, k.Age * 0.3f));
                        break;
                    case ScarMarkKind.Soot:
                        // 위로 갈수록 좁아지고 옅어지는 그을음 세 겹
                        for (int i = 0; i < 3; i++)
                        {
                            float w0 = hw * (1f - i * 0.22f), w1 = w0 * Rnd(0.35f, 0.7f), top = k.Y - hh + k.H * (1f - i * 0.27f), lean = Rnd(-0.2f, 0.2f) * (hw - w1), o = WallSkin + 0.005f + i * 0.002f;
                            pen.Quad(new WallPoint(k.U - w0, k.Y - hh, o), new WallPoint(k.U + lean - w1, top, o), new WallPoint(k.U + lean + w1, top, o), new WallPoint(k.U + w0, k.Y - hh, o), s_Out, Tint.Mix(body, Soot, (0.3f + i * 0.22f) * (1f - k.Age * 0.4f)), 0.6f);
                        }
                        break;
                    default:
                        // 떨어져 나간 모서리: 들쭉날쭉한 속살과 그 안의 그늘, 벽돌 몇 장, 뻗어 나간 금
                        float edge = k.U > 0f ? 1f : -1f, e = k.U + edge * (hw + Wrap), last = Rnd(0.3f, 0.6f);
                        const int Rows = 6;
                        for (int i = 0; i < Rows; i++)
                        {
                            float next = i == Rows - 1 ? 0.15f : Rnd(0.45f, 1f), y0 = k.Y - hh + k.H * i / Rows, y1 = y0 + k.H / Rows, a = last * k.W + Wrap, b = next * k.W + Wrap;
                            pen.Quad(new WallPoint(e, y0, WallSkin), new WallPoint(e, y1, WallSkin), new WallPoint(e - edge * b, y1, WallSkin), new WallPoint(e - edge * a, y0, WallSkin), s_Out, Tint.Mix(core, body, 0.25f + k.Age * 0.2f) * 1.1f, 1f);
                            pen.Quad(new WallPoint(e, y0, WallSkin + 0.002f), new WallPoint(e, y1, WallSkin + 0.002f), new WallPoint(e - edge * b * 0.66f, y1, WallSkin + 0.002f), new WallPoint(e - edge * a * 0.66f, y0, WallSkin + 0.002f), s_Out, core * Rnd(0.5f, 0.72f), 1f);
                            if (i > 0 && i < Rows - 1) { float w = Math.Min(a, b) * 0.4f; pen.Box(new WallPoint(e - edge * (w * 0.5f + 0.01f), (y0 + y1) * 0.5f, WallSkin + 0.007f), w, k.H / Rows * 0.55f, 0.014f, core * Rnd(0.85f, 1.15f), 0.8f); }
                            last = next;
                        }
                        break;
                }
            }
        }
    }
}
