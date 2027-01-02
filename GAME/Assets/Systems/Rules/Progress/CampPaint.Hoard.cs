namespace Dollcov.Core.Progress
{
    /// <summary>진지의 살림 가운데 그 지도에서만 보이는 것과, 정예가 모아 둔 물건.</summary>
    public sealed partial class CampPaint
    {
        // ── 그 지도의 것 ───────────────────────────

        void NetPatch(float x, float y, float z, float w, float d)
        {
            for (int i = 0; i <= 5; i++) { float t = i / 5f * 2f - 1f; Band(x + t * w, z - d, x + t * w * 0.9f, z + d, 0.009f, y + 0.001f, Net); Band(x - w, z + t * d, x + w, z + t * d * 0.9f, 0.009f, y + 0.002f, Net * 1.15f); }
        }

        void LocalA()
        {
            float w = p.Hx, d = p.Hz;
            if (Port)
            {
                // 사려 둔 어망과 뜨개, 기름통
                Puff(-0.14f, 0f, 0f, 0.3f, 0.1f, 0.28f, Net * 0.75f); Puff(-0.16f, 0.08f, -0.02f, 0.2f, 0.07f, 0.18f, Net * 0.9f);
                NetPatch(-0.14f, 0.153f, 0f, 0.1f, 0.1f);
                for (int i = 0; i < 5; i++) Ball(-0.14f + Cos(i * 1.3f) * 0.26f, 0.06f, Sin(i * 1.3f) * 0.24f, 0.045f, i % 2 == 0 ? T(0.82f, 0.42f, 0.2f) : Cream);
                for (int i = 0; i < 2; i++)
                {
                    float x = 0.34f, z = -0.2f + i * 0.26f; var c = i == 0 ? Red * 0.9f : T(0.28f, 0.38f, 0.5f);
                    Slab(x, 0f, z, 0.1f, 0.17f, 0.07f, c); Cyl(x + 0.06f, 0.17f, z, 0.018f, 0.018f, 0.02f, 6, Steel, Steel); Block(x - 0.03f, 0.185f, z, 0.045f, 0.012f, 0.012f, c * 0.8f);
                    Face(x, 0.09f, z + 0.072f, 0.06f, 0.035f, Cream);
                }
            }
            else if (Town)
            {
                // 가게에서 가져온 것: 바구니, 상표가 달린 신, 종이 가방
                var c = s_Gay[N(0, 2)];
                Slab(-0.26f, 0f, -0.08f, 0.19f, 0.02f, 0.14f, c);
                foreach (float s in s_Two) { Block(-0.26f + s * 0.19f, 0.02f, -0.08f, 0.008f, 0.1f, 0.14f, c); Block(-0.26f, 0.02f, -0.08f + s * 0.14f, 0.19f, 0.1f, 0.008f, c * 0.9f); }
                for (int i = 0; i < 5; i++) Puff(-0.38f + i * 0.06f, 0.02f, -0.08f + F(-0.06f, 0.06f), 0.035f, F(0.07f, 0.13f), 0.05f, s_Gay[i]);
                for (int i = 0; i < 2; i++) { float z = -0.2f + i * 0.13f; Slab(0.12f, 0f, z, 0.1f, 0.025f, 0.035f, Cream); Puff(0.09f, 0.025f, z, 0.07f, 0.05f, 0.032f, s_Gay[3]); Flat(0.16f, 0.028f, z, 0.02f, 0.012f, Paper); }
                for (int i = 0; i < 2; i++) { Slab(0.36f, 0f, -0.2f + i * 0.2f, 0.07f, 0.2f, 0.05f, i == 0 ? Paper : s_Gay[5]); Face(0.36f, 0.11f, -0.148f + i * 0.2f, 0.04f, 0.03f, m_Arm); }
                for (int i = 0; i < 3; i++) Flat(F(-0.3f, 0.4f), 0.004f + i * 0.001f, d * 0.72f, 0.05f, 0.03f, Paper * 0.95f, F(0f, 3f));
            }
            else if (Woods)
            {
                // 활과 화살통, 올무
                float px = -w * 0.9f, pz = -0.2f;
                for (int i = 1; i <= 8; i++) { float t = i / 8f, x = -w * 0.9f + t * w * 1.8f, z = -0.2f + Sin(t * 3.1416f) * 0.17f; Beam(px, 0.02f, pz, x, 0.02f, z, 0.013f, i == 4 || i == 5 ? m_Coat : Wood); px = x; pz = z; }
                Band(-w * 0.9f, -0.2f, w * 0.9f, -0.2f, 0.005f, 0.02f, Cream);
                Beam(-0.36f, 0.05f, 0.24f, 0.02f, 0.05f, 0.2f, 0.045f, T(0.42f, 0.28f, 0.17f));
                for (int i = 0; i < 4; i++) { float o = (i - 1.5f) * 0.018f; Beam(0.02f, 0.05f + o * 0.5f, 0.2f + o, 0.17f, 0.05f + o, 0.18f + o * 2f, 0.004f, Plank); Block(0.18f, 0.045f + o, 0.18f + o * 2f, 0.025f, 0.02f, 0.003f, i % 2 == 0 ? Red : Cream); }
                Ropes(0.34f, 0.2f, 0.11f, T(0.66f, 0.56f, 0.38f));
            }
            else if (Resort)
            {
                // 은쟁반과 덮개, 주전자, 접시와 수저
                Cyl(-0.22f, 0f, 0f, 0.23f, 0.25f, 0.016f, 12, Silver, Silver * 0.94f);
                Cyl(-0.22f, 0.016f, 0f, 0.16f, 0.13f, 0.07f, 10, Silver * 1.05f, Silver); Cyl(-0.22f, 0.086f, 0f, 0.13f, 0.05f, 0.04f, 10, Silver * 1.15f, Silver); Ball(-0.22f, 0.145f, 0f, 0.02f, Gold);
                Cyl(0.2f, 0f, -0.18f, 0.06f, 0.075f, 0.06f, 9, Silver, Silver); Cyl(0.2f, 0.06f, -0.18f, 0.075f, 0.04f, 0.07f, 9, Silver * 1.1f, Silver); Ball(0.2f, 0.145f, -0.18f, 0.014f, Gold); Beam(0.26f, 0.05f, -0.18f, 0.34f, 0.12f, -0.18f, 0.01f, Silver);
                for (int i = 0; i < 2; i++) { float x = 0.2f + i * 0.16f, z = 0.08f + i * 0.12f; Cyl(x, 0f, z, 0.07f, 0.09f, 0.014f, 10, Cream, Cream); Disc(x, 0.0165f, z, 0.055f, Gold * 1.05f, 10); Disc(x, 0.0185f, z, 0.048f, Cream, 10); }
                for (int i = 0; i < 3; i++) Beam(0.02f + i * 0.026f, 0.008f, 0.16f, 0.02f + i * 0.026f, 0.008f, 0.32f, 0.006f, Silver);
            }
            else if (Field)
            {
                // 낙하산을 깔고 늘어놓은 보급품: 납작한 꾸러미와 끈
                for (int i = 0; i < 9; i++) { float a = i * 0.698f; Tri(new P(0f, 0.012f, 0f), new P(Cos(a) * w * 0.98f, 0.005f, Sin(a) * d * 0.96f), new P(Cos(a + 0.698f) * w * 0.98f, 0.005f, Sin(a + 0.698f) * d * 0.96f), new P(0f, 1f, 0f), i % 3 == 0 ? T(0.8f, 0.42f, 0.22f) : Snow); }
                for (int i = 0; i < 4; i++)
                {
                    float x = -0.24f + i % 2 * 0.3f, z = -0.13f + i / 2 * 0.22f; var c = i % 2 == 0 ? T(0.42f, 0.46f, 0.34f) : T(0.56f, 0.5f, 0.38f);
                    Slab(x, 0f, z, 0.12f, 0.07f + i * 0.012f, 0.075f, c); Slab(x, 0f, z, 0.014f, 0.073f + i * 0.012f, 0.078f, Cream); Flat(x + 0.07f, 0.075f + i * 0.012f, z, 0.03f, 0.022f, m_Arm);
                }
                Ropes(0.3f, 0.14f, 0.09f, Cream * 0.9f);
            }
            else if (Marsh)
            {
                // 갈대 깔개와 통발, 감아 둔 갈대
                for (int i = 0; i < 9; i++) Slab(-w + w * 2f * (i + 0.5f) / 9f, 0f, 0f, w / 9f, 0.012f + i % 2 * 0.005f, d, Reed * F(0.75f, 1.05f));
                for (int i = 0; i < 4; i++) { Cyl(-0.2f, 0.016f + i * 0.045f, -0.06f, 0.15f - i * 0.022f, 0.14f - i * 0.022f, 0.014f, 9, Reed * 0.65f, Bark); }
                for (int i = 0; i < 7; i++) { float a = i * 0.9f; Beam(-0.2f + Cos(a) * 0.145f, 0.02f, -0.06f + Sin(a) * 0.145f, -0.2f + Cos(a) * 0.07f, 0.175f, -0.06f + Sin(a) * 0.07f, 0.006f, Reed * 0.9f); }
                for (int i = 0; i < 3; i++) Beam(0.06f, 0.06f + (i == 2 ? 0.07f : 0f), -0.1f + i * 0.1f - (i == 2 ? 0.15f : 0f), w * 0.9f, 0.06f + (i == 2 ? 0.07f : 0f), -0.1f + i * 0.1f - (i == 2 ? 0.15f : 0f), 0.038f, Reed * F(0.85f, 1.1f));
            }
            else
            {
                // 이웃집에서 모아 온 살림: 냄비, 그릇, 갠 담요
                Cyl(-0.26f, 0f, 0f, 0.13f, 0.14f, 0.12f, 10, T(0.34f, 0.42f, 0.5f), T(0.2f, 0.18f, 0.17f)); foreach (float s in s_Two) Block(-0.26f + s * 0.16f, 0.085f, 0f, 0.025f, 0.012f, 0.03f, Steel);
                for (int i = 0; i < 3; i++) Cyl(0.02f, i * 0.02f, 0.18f, 0.06f, 0.09f, 0.03f, 9, s_Gay[i + 1], Cream);
                for (int i = 0; i < 3; i++) Puff(0.28f, i * 0.055f, -0.1f, 0.17f, 0.06f, 0.14f, s_Gay[(i * 2 + 3) % 6]);
            }
        }

        /// <summary>동그랗게 사려 둔 줄.</summary>
        void Ropes(float x, float z, float r, Tint c)
        {
            for (int k = 0; k < 2; k++)
                for (int i = 0; i < 9; i++) { float a = i * 0.698f, b = a + 0.698f, q = r - k * 0.022f; Beam(x + Cos(a) * q, 0.012f + k * 0.014f, z + Sin(a) * q, x + Cos(b) * q, 0.012f + k * 0.014f, z + Sin(b) * q, 0.009f, c * (k == 0 ? 0.9f : 1.05f)); }
        }

        void LocalB()
        {
            if (Port)
            {
                // 옆으로 뉜 작은 기름통과 깔때기, 번진 기름, 갈고리
                Disc(0.05f, 0.003f, 0.05f, 0.24f, T(0.08f, 0.078f, 0.085f), 11); Disc(0.1f, 0.0045f, 0.08f, 0.1f, T(0.18f, 0.18f, 0.25f), 8);
                Beam(-0.24f, 0.085f, -0.1f, 0.12f, 0.085f, -0.1f, 0.083f, T(0.24f, 0.42f, 0.46f)); foreach (float x in new[] { -0.2f, -0.06f, 0.08f }) Beam(x - 0.008f, 0.085f, -0.1f, x + 0.008f, 0.085f, -0.1f, 0.087f, T(0.18f, 0.3f, 0.33f));
                Cyl(0.28f, 0f, 0.02f, 0.018f, 0.018f, 0.05f, 6, Tin, Tin); Cyl(0.28f, 0.05f, 0.02f, 0.02f, 0.075f, 0.07f, 9, Tin, Steel);
                Beam(-0.32f, 0.012f, 0.2f, 0.1f, 0.012f, 0.24f, 0.011f, Wood); Beam(0.1f, 0.012f, 0.24f, 0.17f, 0.012f, 0.2f, 0.01f, Steel); Beam(0.17f, 0.012f, 0.2f, 0.14f, 0.012f, 0.15f, 0.008f, Steel);
            }
            else if (Town)
            {
                // 진열장에서 가져온 시계와 모자, 돈통 서랍
                Slab(-0.2f, 0f, -0.08f, 0.15f, 0.04f, 0.12f, Steel * 1.4f); for (int i = 0; i < 4; i++) { Flat(-0.305f + i * 0.07f, 0.0425f, -0.08f, 0.028f, 0.1f, Ink); for (int k = 0; k < 2; k++) Cyl(-0.305f + i * 0.07f, 0.043f, -0.13f + k * 0.08f, 0.016f, 0.016f, 0.01f, 6, i % 2 == 0 ? Brass : Silver, i % 2 == 0 ? Brass : Silver); }
                Cyl(0.15f, 0f, -0.1f, 0.14f, 0.14f, 0.01f, 11, m_Coat, m_Coat); Cyl(0.15f, 0.01f, -0.1f, 0.085f, 0.072f, 0.09f, 10, m_Coat * 1.1f, m_Coat); Ring(0.15f, 0.012f, -0.1f, 0.087f, 0.025f, 10, m_Arm);
                Cyl(0.24f, 0f, 0.17f, 0.085f, 0.085f, 0.03f, 10, Gold, Cream); Band(0.24f, 0.17f, 0.24f, 0.225f, 0.008f, 0.034f, Ink); Band(0.24f, 0.17f, 0.28f, 0.17f, 0.01f, 0.0355f, Ink);
                Slab(-0.18f, 0f, 0.18f, 0.13f, 0.02f, 0.06f, s_Gay[0]); Flat(-0.18f, 0.023f, 0.18f, 0.1f, 0.03f, Cream);
            }
            else if (Woods)
            {
                // 손도끼가 박힌 나무토막, 깎다 만 말뚝, 대팻밥
                Cyl(-0.16f, 0f, -0.06f, 0.15f, 0.14f, 0.09f, 9, Bark, Plank); Disc(-0.16f, 0.0925f, -0.06f, 0.08f, Plank * 0.85f, 9); Beam(-0.14f, 0.1f, -0.06f, 0.1f, 0.19f, 0.02f, 0.012f, Wood); Block(-0.15f, 0.085f, -0.06f, 0.05f, 0.05f, 0.012f, Tin);
                for (int i = 0; i < 4; i++) { float z = -0.02f + i * 0.07f; Beam(0.1f, 0.015f, z, 0.32f, 0.015f, z + 0.02f, 0.014f, Plank * F(0.85f, 1.1f)); Beam(0.32f, 0.015f, z + 0.02f, 0.37f, 0.015f, z + 0.025f, 0.007f, Cream * 0.9f); }
                for (int i = 0; i < 12; i++) Flat(F(-0.3f, 0.3f), 0.004f + i * 0.0008f, F(0.05f, 0.27f), 0.022f, 0.008f, Plank * F(0.95f, 1.3f), F(0f, 3f));
            }
            else if (Resort)
            {
                // 갠 수건과 실내화, 방 열쇠
                for (int i = 0; i < 3; i++) Puff(-0.2f, i * 0.05f, -0.08f, 0.16f, 0.055f, 0.12f, i == 1 ? Gold : Cream);
                foreach (float s in s_Two) { Slab(0.14f + s * 0.055f, 0f, -0.05f, 0.042f, 0.018f, 0.12f, Cream); Puff(0.14f + s * 0.055f, 0.018f, 0.02f, 0.042f, 0.035f, 0.05f, T(0.56f, 0.22f, 0.24f)); }
                for (int i = 0; i < 3; i++) { float x = -0.25f + i * 0.2f; Slab(x, 0f, 0.2f, 0.022f, 0.012f, 0.05f, T(0.56f, 0.22f, 0.24f)); Beam(x, 0.008f, 0.14f, x, 0.008f, 0.09f, 0.006f, Gold); Flat(x, 0.0145f, 0.2f, 0.012f, 0.02f, Gold); }
            }
            else if (Field)
            {
                // 작은 휴대 난로와 주전자, 눈신
                Slab(-0.22f, 0f, -0.06f, 0.13f, 0.06f, 0.11f, T(0.44f, 0.46f, 0.36f)); Cyl(-0.22f, 0.06f, -0.06f, 0.07f, 0.07f, 0.02f, 8, Steel, T(0.3f, 0.3f, 0.34f)); Cyl(-0.22f, 0.08f, -0.06f, 0.075f, 0.055f, 0.08f, 9, Tin, Tin); Beam(-0.155f, 0.1f, -0.06f, -0.09f, 0.15f, -0.06f, 0.01f, Tin);
                foreach (float s in s_Two)
                {
                    float x = 0.2f + s * 0.09f, ax = x + 0.075f, az = 0f;
                    for (int i = 1; i <= 8; i++) { float a = i * 0.7854f, nx = x + Cos(a) * 0.075f, nz = Sin(a) * 0.22f; Beam(ax, 0.014f, az, nx, 0.014f, nz, 0.009f, Wood); ax = nx; az = nz; }
                    for (int i = -2; i <= 2; i++) Band(x - 0.065f, i * 0.07f, x + 0.065f, i * 0.07f, 0.008f, 0.014f, Cream * 0.8f);
                }
            }
            else if (Marsh)
            {
                // 등잔 둘과 긴 장화 자국 마르는 깔판, 낚싯대
                Lantern(-0.26f, -0.1f); Lantern(-0.06f, 0.06f);
                Beam(-0.36f, 0.012f, 0.22f, 0.38f, 0.02f, 0.25f, 0.009f, Reed * 0.8f); Cyl(-0.2f, 0f, 0.18f, 0.03f, 0.03f, 0.03f, 7, Steel, Brass);
                Slab(0.22f, 0f, -0.06f, 0.14f, 0.015f, 0.13f, Plank * 0.7f);
                foreach (float s in s_Two) { Puff(0.22f + s * 0.06f, 0.015f, -0.01f, 0.042f, 0.05f, 0.1f, T(0.24f, 0.36f, 0.3f)); Cyl(0.22f + s * 0.06f, 0.05f, -0.075f, 0.042f, 0.046f, 0.1f, 8, T(0.24f, 0.36f, 0.3f), Ink); }
            }
            else
            {
                // 소리통과 놀이패
                Slab(-0.16f, 0f, -0.1f, 0.16f, 0.13f, 0.05f, T(0.5f, 0.3f, 0.28f)); foreach (float s in s_Two) Face(-0.16f + s * 0.095f, 0.06f, -0.048f, 0.045f, 0.045f, Ink); Face(-0.16f, 0.1f, -0.0475f, 0.04f, 0.014f, Cream);
                for (int i = 0; i < 9; i++) Flat(F(-0.2f, 0.34f), 0.004f + i * 0.0015f, F(0.05f, 0.24f), 0.028f, 0.04f, i % 3 == 0 ? Red : Paper, F(0f, 3f));
                Ball(0.28f, 0.06f, -0.14f, 0.06f, s_Gay[1], 8);
            }
        }

        // ── 정예가 모은 것 ───────────────────────────

        /// <summary>낡은 천 위에 나란히 앉힌, 고쳐 준 인형들.</summary>
        void Dolls()
        {
            Slab(0f, 0f, 0f, p.Hx, 0.01f, p.Hz, T(0.5f, 0.36f, 0.44f));
            foreach (float s in s_Two) Flat(0f, 0.013f, s * (p.Hz - 0.03f), p.Hx, 0.012f, Gold);
            int first = N(0, 6);
            for (int i = 0; i < 4; i++)
            {
                float x = -p.Hx + p.Hx * 2f * (i + 0.5f) / 4f, z = -0.08f + F(-0.015f, 0.02f), k = F(0.88f, 1f);
                Tint dress = s_Gay[(first + i * 2 + i / 3) % 6], hair = s_Hair[(first + i) % 5];
                Side(x, 0.01f, z, 0.068f * k, 0.03f * k, 0.085f * k, 7, dress);
                float hy = 0.01f + 0.13f * k;
                Ball(x, hy, z, 0.043f * k, Skin, 6);
                // 머리카락은 뒤로 조금 물려 씌운다
                Ball(x, hy + 0.012f, z - 0.012f, 0.044f * k, hair, 6);
                foreach (float s in s_Two) { Face(x + s * 0.014f, hy - 0.002f, z + 0.0405f * k, 0.005f, 0.006f, Ink); Beam(x + s * 0.027f, 0.024f, z + 0.05f, x + s * 0.034f, 0.024f, z + 0.15f, 0.011f, Skin); Slab(x + s * 0.034f, 0.01f, z + 0.16f, 0.012f, 0.03f, 0.016f, s_Gay[(first + i) % 6] * 0.7f); Beam(x + s * 0.03f, 0.08f * k, z, x + s * 0.066f, 0.035f, z + 0.03f, 0.009f, i == 2 && s > 0f ? Tin : Skin); }
                // 기운 자리와 리본
                Quad(new P(x - 0.02f, 0.03f, z + 0.065f * k), new P(x + 0.016f, 0.03f, z + 0.065f * k), new P(x + 0.016f, 0.056f, z + 0.056f * k), new P(x - 0.02f, 0.056f, z + 0.056f * k), new P(0f, 0.3f, 1f), m_Arm);
                Block(x + 0.02f, hy + 0.043f, z - 0.01f, 0.02f, 0.014f, 0.01f, m_Arm);
            }
            // 고치던 실과 바늘
            Cyl(0.0f, 0.01f, 0.17f, 0.018f, 0.018f, 0.035f, 7, Red, Plank); Beam(0.05f, 0.014f, 0.16f, 0.13f, 0.014f, 0.19f, 0.002f, Silver);
        }

        /// <summary>납작한 쟁반에 모은 태엽과 열쇠.</summary>
        void Springs()
        {
            float w = p.Hx, d = p.Hz;
            Slab(0f, 0f, 0f, w * 0.96f, 0.012f, d * 0.94f, T(0.3f, 0.34f, 0.32f));
            foreach (float s in s_Two) { Slab(s * w * 0.95f, 0f, 0f, 0.012f, 0.03f, d * 0.94f, Wood); Slab(0f, 0f, s * d * 0.93f, w * 0.96f, 0.03f, 0.012f, Wood); }
            for (int i = 0; i < 5; i++)
            {
                // 감긴 용수철: 세운 고리 여러 겹
                float x = -w * 0.7f + i * w * 0.34f, z = -d * 0.48f, h = F(0.05f, 0.12f), r = F(0.022f, 0.036f);
                int n = (int)(h / 0.024f);
                for (int k = 0; k < n; k++) Cyl(x, 0.012f + k * 0.024f, z, r, r * 0.9f, 0.012f, 6, i % 2 == 0 ? Brass : Tin, (i % 2 == 0 ? Brass : Tin) * 0.7f);
            }
            for (int i = 0; i < 6; i++)
            {
                // 태엽 열쇠: 날개 둘과 대
                float x = -w * 0.66f + i % 3 * w * 0.62f, z = d * (i < 3 ? 0.08f : 0.58f); var c = i % 3 == 0 ? Gold : i % 3 == 1 ? Silver : Brass * 0.85f;
                float a = F(-0.5f, 0.5f), sx = Sin(a), cx = Cos(a);
                Beam(x, 0.02f, z, x + sx * 0.07f, 0.02f, z - cx * 0.07f, 0.006f, c);
                foreach (float s in s_Two) { Disc(x + s * 0.022f * cx, 0.022f, z + s * 0.022f * sx + 0.01f, 0.021f, c, 6); Flat(x + s * 0.022f * cx, 0.0235f, z + s * 0.022f * sx + 0.01f, 0.008f, 0.008f, T(0.3f, 0.34f, 0.32f)); }
            }
        }

        /// <summary>빛깔대로 나눠 담은 단추 병과 쏟아진 단추.</summary>
        void Buttons()
        {
            for (int i = 0; i < 4; i++)
            {
                float x = -p.Hx + 0.08f + i * 0.155f, z = -0.1f + i % 2 * 0.07f, h = F(0.1f, 0.14f), r = 0.055f; var c = s_Gay[(i + (int)(m.Seed % 6)) % 6];
                // 속이 비치는 병 대신, 담긴 단추의 빛깔 위에 단추 무늬를 붙인다
                Side(x, 0f, z, r, r, h, 8, Tint.Mix(c, Glass, 0.25f));
                Side(x, h, z, r, r * 0.84f, 0.018f, 8, Glass); Cyl(x, h + 0.018f, z, r * 0.85f, r * 0.85f, 0.022f, 7, i % 2 == 0 ? Cream : m_Arm, i % 2 == 0 ? Cream : m_Arm);
                for (int k = 0; k < 9; k++)
                {
                    float a = (k % 3 + 0.5f + k / 3 * 3) * 0.698f, y = 0.02f + (k * 5 % 9) / 9f * (h - 0.03f), q = r * 0.99f, s = 0.011f, ca = Cos(a), sa = Sin(a);
                    Quad(new P(x + ca * q - sa * s, y - s, z + sa * q + ca * s), new P(x + ca * q + sa * s, y - s, z + sa * q - ca * s), new P(x + ca * q + sa * s, y + s, z + sa * q - ca * s), new P(x + ca * q - sa * s, y + s, z + sa * q + ca * s), new P(ca, 0f, sa), (k % 2 == 0 ? c : Cream) * 1.15f);
                }
            }
            for (int i = 0; i < 14; i++)
            {
                float x = F(-p.Hx, p.Hx) * 0.88f, z = F(0.08f, p.Hz * 0.88f), r = F(0.012f, 0.022f); var c = s_Gay[N(0, 6)];
                Disc(x, 0.006f + i * 0.0006f, z, r, c, 6); foreach (float s in s_Two) Flat(x + s * r * 0.35f, 0.0085f + i * 0.0006f, z, r * 0.14f, r * 0.14f, Ink);
            }
        }

        /// <summary>별난 장식: 눈 내리는 유리알, 소리 상자, 유리 구슬, 종이 왕관, 작은 회전목마.</summary>
        void Oddities()
        {
            float w = p.Hx;
            Slab(0f, 0f, 0f, w, 0.01f, p.Hz, T(0.28f, 0.24f, 0.36f));
            for (int i = 0; i < 7; i++) Flat(-w + w * 2f * (i + 0.5f) / 7f, 0.013f, p.Hz - 0.03f, 0.018f, 0.018f, Gold, 0.785f);
            // 유리알
            Cyl(-w * 0.72f, 0.01f, -0.08f, 0.06f, 0.048f, 0.035f, 9, Wood, Wood); Ball(-w * 0.72f, 0.1f, -0.08f, 0.058f, Glass * 1.1f, 9);
            for (int i = 0; i < 6; i++) { float a = i * 1.1f, y = 0.08f + i * 0.008f; Flat(-w * 0.72f + Cos(a) * 0.052f, y + 0.02f, -0.08f + Sin(a) * 0.052f, 0.004f, 0.004f, Snow); }
            // 뚜껑을 연 소리 상자와 그 위의 춤추는 인형
            Slab(-w * 0.18f, 0.01f, -0.07f, 0.075f, 0.055f, 0.055f, T(0.55f, 0.26f, 0.3f)); Flat(-w * 0.18f, 0.0665f, -0.07f, 0.062f, 0.042f, T(0.3f, 0.16f, 0.2f));
            Sheet(-w * 0.18f - 0.075f, 0.065f, -0.125f, -w * 0.18f + 0.075f, 0.065f, -0.125f, -w * 0.18f + 0.075f, 0.155f, -0.16f, -w * 0.18f - 0.075f, 0.155f, -0.16f, T(0.6f, 0.3f, 0.34f));
            Cyl(-w * 0.18f, 0.067f, -0.07f, 0.03f, 0.008f, 0.04f, 7, Cream, Cream); Ball(-w * 0.18f, 0.118f, -0.07f, 0.013f, Skin, 6); Beam(-w * 0.18f + 0.08f, 0.04f, -0.07f, -w * 0.18f + 0.105f, 0.04f, -0.07f, 0.005f, Brass);
            // 회전목마
            float x0 = w * 0.34f, z0 = -0.07f;
            Cyl(x0, 0.01f, z0, 0.085f, 0.085f, 0.018f, 10, m_Arm, Cream); Beam(x0, 0.028f, z0, x0, 0.13f, z0, 0.007f, Gold);
            for (int i = 0; i < 4; i++) { float a = i * 1.5708f + 0.5f, x = x0 + Cos(a) * 0.058f, z = z0 + Sin(a) * 0.058f; Beam(x, 0.028f, z, x, 0.13f, z, 0.003f, Gold); Block(x, 0.055f + i % 2 * 0.012f, z, 0.018f, 0.018f, 0.008f, s_Gay[i]); Block(x + 0.014f, 0.07f + i % 2 * 0.012f, z, 0.007f, 0.017f, 0.006f, s_Gay[i]); }
            Side(x0, 0.128f, z0, 0.09f, 0.008f, 0.045f, 10, Red);
            // 종이 왕관
            float cx = w * 0.78f;
            for (int i = 0; i < 7; i++)
            {
                float a = i * 0.8976f, b = a + 0.8976f, r = 0.055f, mx = cx + Cos((a + b) * 0.5f) * r, mz = 0.05f + Sin((a + b) * 0.5f) * r;
                P q0 = new P(cx + Cos(a) * r, 0.012f, 0.05f + Sin(a) * r), q1 = new P(cx + Cos(b) * r, 0.012f, 0.05f + Sin(b) * r), q2 = new P(mx, 0.085f, mz);
                var n = new P(Cos((a + b) * 0.5f), 0f, Sin((a + b) * 0.5f));
                Tri(q0, q1, q2, n, Gold); Tri(q0, q1, q2, new P(-n.X, 0f, -n.Z), Gold * 0.7f);
            }
            // 유리 구슬
            for (int i = 0; i < 6; i++) Ball(-w * 0.75f + i * w * 0.2f, 0.022f, 0.09f + F(0f, 0.08f), 0.012f, s_Gay[i % 6] * 1.1f, 6);
        }
    }
}
