using Dollcov.Core.Items;
using Dollcov.Core.Progress;
using UnityEngine;

namespace Dollcov.Game
{
    /// <summary>
    /// 걸어 다니는 은신처의 시설과 유물 모형. 가구와 같은 질감 그물(PropKit)로 그리고, 시설은 단계가 오를수록 물건이 늘어난다.
    /// 충돌체는 cols 에 상자로 따로 둔다 (모형이 바뀌어도 걸어 다니는 자리는 그대로).
    /// </summary>
    public static partial class HideoutProps
    {
        static readonly Color SWood = new Color(0.52f, 0.37f, 0.24f);
        static readonly Color SSteel = new Color(0.52f, 0.54f, 0.57f);
        static readonly Color SBlack = new Color(0.13f, 0.13f, 0.14f);
        static readonly Color SBrass = new Color(0.82f, 0.66f, 0.3f);
        static readonly Color SRed = new Color(0.72f, 0.2f, 0.17f);
        static readonly Color SPaper = new Color(0.9f, 0.87f, 0.78f);
        static readonly Color SGlow = new Color(1f, 0.85f, 0.45f);

        /// <summary>앞(-z)을 바라보는 납작한 원판 (바퀴·문자판·화면 손잡이).</summary>
        static void Disc(PropKit k, Frame f, float x, float y, float z, float dia, float thick, Color c, Surf s, int sides = 14)
            => k.Cyl(f.P(x, y, z), f.Rot * Quaternion.Euler(90f, 0, 0), thick, dia * 0.5f, dia * 0.5f, sides, c, s, 0.2f, null, true);

        /// <summary>가로로 누운 막대 (너비 방향).</summary>
        static void Rod(PropKit k, Frame f, float x, float y, float z, float len, float dia, Color c, Surf s, int sides = 8)
            => k.Cyl(f.P(x, y, z), f.Rot * Quaternion.Euler(0, 0, 90f), len, dia * 0.5f, dia * 0.5f, sides, c, s, 0.3f, null, true);

        /// <summary>병: 몸통, 목, 마개.</summary>
        static void Bottle(PropKit k, Frame f, float x, float y, float z, float dia, float h, Color c)
        {
            KC(k, f, x, y, z, dia, h * 0.65f, c, Surf.Plaster, 0f, 10);
            KC(k, f, x, y + h * 0.65f, z, dia * 0.4f, h * 0.25f, Shade(c, 1.15f), Surf.Plaster, 0f, 8);
            KC(k, f, x, y + h * 0.9f, z, dia * 0.46f, h * 0.1f, new Color(0.45f, 0.32f, 0.2f), Surf.Wood, 0f, 8);
        }

        /// <summary>탁자: 상판, 밑 띠, 네 다리.</summary>
        static void Desk(PropKit k, Frame f, float x, float z, float w, float d, float h, Color c)
        {
            KB(k, f, x, h - 0.06f, z, w, 0.06f, d, c, Surf.Wood);
            KB(k, f, x, h - 0.15f, z, w - 0.12f, 0.09f, d - 0.12f, Shade(c, 0.78f), Surf.Wood, 0.6f);
            foreach (var sx in new[] { -1f, 1f })
                foreach (var sz in new[] { -1f, 1f })
                    KB(k, f, x + sx * (w * 0.5f - 0.06f), 0, z + sz * (d * 0.5f - 0.06f), 0.08f, h - 0.06f, 0.08f, Shade(c, 0.62f), Surf.Wood);
        }

        /// <summary>책 한 줄.</summary>
        static void Books(PropKit k, Frame f, System.Random rng, float x0, float x1, float y, float z, float depth, float maxH)
        {
            Color[] cols = { new Color(0.5f, 0.2f, 0.18f), new Color(0.2f, 0.3f, 0.45f), new Color(0.3f, 0.4f, 0.25f), new Color(0.6f, 0.5f, 0.3f), new Color(0.35f, 0.25f, 0.35f) };
            for (float x = x0; x < x1 - 0.03f;)
            {
                float w = 0.03f + (float)rng.NextDouble() * 0.03f, h = maxH * (0.7f + 0.3f * (float)rng.NextDouble());
                KB(k, f, x + w * 0.5f, y, z, w, h, depth, cols[rng.Next(cols.Length)], Surf.Plaster, 0.15f);
                x += w + 0.003f;
            }
        }

        // ── 유물 ──────────────────────────────

        /// <summary>유물: 받침대 위의 물건. 전시 방에서는 돌 받침대와 유리 덮개 틀, 귀함 색 이름판이 붙는다.</summary>
        public static void Relic(PropKit k, MeshBatch cols, ItemDefinition d, Frame f, bool display)
        {
            var main = d.Color != 0 ? Mats.Hex(d.Color) : UiStyle.TierColor(d.Tier);
            var stand = display ? new Color(0.86f, 0.84f, 0.8f) : new Color(0.46f, 0.33f, 0.23f);
            var surf = display ? Surf.Concrete : Surf.Wood;
            float top = display ? 1.0f : 0.8f;
            KB(k, f, 0, 0, 0, 0.6f, 0.06f, 0.6f, Shade(stand, 0.78f), surf, 0.5f);
            KB(k, f, 0, 0.06f, 0, 0.5f, 0.05f, 0.5f, Shade(stand, 0.9f), surf, 0.5f);
            KB(k, f, 0, 0.11f, 0, 0.4f, top - 0.21f, 0.4f, stand, surf, 0.6f);
            KB(k, f, 0, top - 0.1f, 0, 0.5f, 0.04f, 0.5f, Shade(stand, 0.9f), surf, 0.5f);
            KB(k, f, 0, top - 0.06f, 0, 0.58f, 0.06f, 0.58f, Shade(stand, 0.82f), surf, 0.5f);
            // 유물 밑 깔개 천
            KB(k, f, 0, top, 0, 0.44f, 0.008f, 0.44f, new Color(0.36f, 0.12f, 0.16f), Surf.Plaster, 0.4f);
            Col(cols, f, 0, 0, 0, 0.5f, top, 0.5f);

            RelicBody(k, d, f, top + 0.008f, main);
            if (!display) return;

            // 유리 덮개 틀과 귀함 색 이름판
            var rim = new Color(0.72f, 0.6f, 0.34f);
            foreach (var sx in new[] { -1f, 1f })
                foreach (var sz in new[] { -1f, 1f })
                    KB(k, f, sx * 0.245f, top, sz * 0.245f, 0.018f, 0.56f, 0.018f, rim, Surf.Metal, 0.2f);
            foreach (var s in new[] { -1f, 1f })
            {
                KB(k, f, 0, top + 0.55f, s * 0.245f, 0.508f, 0.018f, 0.018f, rim, Surf.Metal, 0.2f);
                KB(k, f, s * 0.245f, top + 0.55f, 0, 0.018f, 0.018f, 0.508f, rim, Surf.Metal, 0.2f);
            }
            KB(k, f, 0, top - 0.34f, -0.206f, 0.28f, 0.1f, 0.012f, rim, Surf.Metal, 0.2f);
            KB(k, f, 0, top - 0.325f, -0.213f, 0.24f, 0.07f, 0.006f, UiStyle.TierColor(d.Tier), Surf.Plaster, 0f);
        }

        static void RelicBody(PropKit k, ItemDefinition d, Frame f, float y, Color main)
        {
            string id = d.Id ?? "";
            if (id.Contains("photo"))
            {
                // 받침에 기대 세운 사진 액자: 빛바랜 배경, 네 사람, 공장 굴뚝
                var t = f; t.Origin = f.P(0, y, 0.02f); t.Rot = f.Rot * Quaternion.Euler(12f, 0, 0);
                KB(k, t, 0, 0, 0, 0.36f, 0.28f, 0.025f, new Color(0.4f, 0.27f, 0.17f), Surf.Wood, 0.4f);
                KB(k, t, 0, 0.03f, -0.014f, 0.3f, 0.22f, 0.004f, main, Surf.Plaster, 0f);
                KB(k, t, 0.09f, 0.1f, -0.017f, 0.025f, 0.13f, 0.003f, new Color(0.6f, 0.5f, 0.42f), Surf.Plaster, 0f);
                for (int i = 0; i < 4; i++)
                {
                    float px = -0.1f + i * 0.055f, ph = i == 3 ? 0.06f : 0.09f;
                    KB(k, t, px, 0.035f, -0.018f, 0.035f, ph, 0.004f, i % 2 == 0 ? new Color(0.45f, 0.38f, 0.33f) : new Color(0.58f, 0.46f, 0.38f), Surf.Plaster, 0f);
                    Disc(k, t, px, 0.035f + ph + 0.012f, -0.018f, 0.028f, 0.004f, new Color(0.8f, 0.68f, 0.55f), Surf.Plaster, 8);
                }
                return;
            }
            if (id.Contains("letter"))
            {
                KB(k, f, 0.03f, y, 0.03f, 0.26f, 0.006f, 0.32f, Shade(main, 0.95f), Surf.Plaster, 0f, 14f);
                for (int i = 0; i < 6; i++) KB(k, f, 0.03f - 0.008f * i, y + 0.006f, 0.13f - i * 0.035f, 0.19f, 0.001f, 0.006f, new Color(0.35f, 0.32f, 0.4f), Surf.Plaster, 0f, 14f);
                KB(k, f, -0.06f, y + 0.007f, -0.1f, 0.24f, 0.012f, 0.15f, new Color(0.84f, 0.76f, 0.6f), Surf.Plaster, 0f, -12f);
                KC(k, f, -0.06f, y + 0.019f, -0.1f, 0.045f, 0.008f, SRed, Surf.Plaster, 0f, 10);
                return;
            }
            if (id.Contains("toy"))
            {
                // 태엽 기차: 기관차와 화차, 바퀴, 태엽 손잡이
                foreach (var sz in new[] { -1f, 1f }) KB(k, f, 0, y, sz * 0.045f, 0.5f, 0.008f, 0.01f, SSteel, Surf.Metal, 0f);
                for (int i = 0; i < 7; i++) KB(k, f, -0.21f + i * 0.07f, y, 0, 0.02f, 0.005f, 0.13f, SWood, Surf.Wood, 0.3f);
                float b = y + 0.03f;
                KB(k, f, 0.09f, b, 0, 0.22f, 0.03f, 0.09f, SBlack, Surf.Metal, 0.1f);
                Rod(k, f, 0.12f, b + 0.07f, 0, 0.15f, 0.085f, main, Surf.Metal, 12);
                KB(k, f, 0.02f, b + 0.03f, 0, 0.08f, 0.12f, 0.1f, Shade(main, 0.85f), Surf.Metal, 0.1f);
                KB(k, f, 0.02f, b + 0.15f, 0, 0.1f, 0.015f, 0.12f, SBlack, Surf.Metal, 0f);
                KC(k, f, 0.16f, b + 0.1f, 0, 0.03f, 0.06f, SBrass, Surf.Metal, 0f, 8);
                KB(k, f, -0.13f, b, 0, 0.16f, 0.08f, 0.09f, new Color(0.25f, 0.4f, 0.6f), Surf.Metal, 0.1f);
                for (int i = 0; i < 4; i++) foreach (var sz in new[] { -1f, 1f }) Disc(k, f, -0.17f + i * 0.11f, y + 0.028f, sz * 0.052f, 0.045f, 0.012f, SBrass, Surf.Metal, 10);
                KB(k, f, 0.05f, b + 0.06f, -0.075f, 0.012f, 0.012f, 0.06f, SBrass, Surf.Metal, 0f);
                KB(k, f, 0.05f, b + 0.045f, -0.105f, 0.05f, 0.04f, 0.008f, SBrass, Surf.Metal, 0f);
                return;
            }
            if (id.Contains("book") || id.Contains("diary"))
            {
                // 책받침에 비스듬히 펼쳐 둔 책
                bool diary = id.Contains("diary");
                KB(k, f, 0, y, 0.09f, 0.3f, 0.16f, 0.03f, new Color(0.3f, 0.2f, 0.14f), Surf.Wood, 0.4f);
                KB(k, f, 0, y, -0.06f, 0.3f, 0.03f, 0.05f, new Color(0.3f, 0.2f, 0.14f), Surf.Wood, 0.4f);
                var t = f; t.Origin = f.P(0, y + 0.03f, -0.05f); t.Rot = f.Rot * Quaternion.Euler(40f, 0, 0);
                foreach (var sx in new[] { -1f, 1f })
                {
                    KB(k, t, sx * 0.095f, 0, 0, 0.19f, 0.25f, 0.012f, main, Surf.Plaster, 0.2f);
                    KB(k, t, sx * 0.09f, 0.012f, -0.013f, 0.165f, 0.226f, 0.016f, SPaper, Surf.Plaster, 0f);
                    for (int i = 0; i < 5; i++)
                        if (diary || sx > 0) KB(k, t, sx * 0.09f, 0.05f + i * 0.036f, -0.022f, 0.12f, 0.005f, 0.002f, new Color(0.35f, 0.33f, 0.38f), Surf.Plaster, 0f);
                }
                if (diary) KB(k, t, -0.09f, 0.15f, -0.0225f, 0.05f, 0.05f, 0.002f, new Color(0.3f, 0.55f, 0.6f), Surf.Plaster, 0f);
                else
                {
                    // 그림 쪽: 붉은 치마를 입은 인형과 해
                    KB(k, t, -0.1f, 0.05f, -0.023f, 0.06f, 0.06f, 0.002f, SRed, Surf.Plaster, 0f);
                    Disc(k, t, -0.1f, 0.135f, -0.023f, 0.045f, 0.002f, new Color(0.95f, 0.8f, 0.68f), Surf.Plaster, 12);
                    Disc(k, t, -0.04f, 0.2f, -0.023f, 0.035f, 0.002f, new Color(0.95f, 0.75f, 0.25f), Surf.Plaster, 12);
                }
                KB(k, t, 0.02f, -0.05f, -0.024f, 0.012f, 0.12f, 0.002f, SRed, Surf.Plaster, 0f);
                return;
            }
            if (id.Contains("ring"))
            {
                KB(k, f, 0, y, 0, 0.2f, 0.07f, 0.15f, new Color(0.42f, 0.24f, 0.16f), Surf.Metal, 0.2f);
                KB(k, f, 0, y + 0.07f, 0, 0.17f, 0.012f, 0.12f, new Color(0.5f, 0.12f, 0.2f), Surf.Plaster, 0.2f);
                var lid = f; lid.Origin = f.P(0, y + 0.07f, 0.075f); lid.Rot = f.Rot * Quaternion.Euler(-14f, 0, 0);
                KB(k, lid, 0, 0, 0.01f, 0.2f, 0.14f, 0.03f, new Color(0.42f, 0.24f, 0.16f), Surf.Metal, 0.2f);
                KB(k, lid, 0, 0.012f, -0.006f, 0.17f, 0.115f, 0.004f, new Color(0.5f, 0.12f, 0.2f), Surf.Plaster, 0.2f);
                // 반지 둘 (사람 손가락과 인형 손가락 크기): 여덟 토막 고리
                for (int r = 0; r < 2; r++)
                {
                    float rad = r == 0 ? 0.03f : 0.022f, cx = r == 0 ? -0.04f : 0.04f;
                    for (int i = 0; i < 8; i++)
                    {
                        float a = i * Mathf.PI / 4f;
                        k.Box(f.P(cx + Mathf.Cos(a) * rad, y + 0.085f + rad + Mathf.Sin(a) * rad, 0), new Vector3(rad * 0.85f, 0.008f, 0.012f),
                            f.Rot * Quaternion.Euler(0, 0, i * 45f + 90f), main, Surf.Metal, 0f);
                    }
                    KS(k, f, cx, y + 0.085f + rad * 2f + 0.008f, 0, Vector3.one * 0.018f, r == 0 ? new Color(0.75f, 0.9f, 1f) : new Color(1f, 0.6f, 0.7f), Surf.Plaster, 3, 0f, 0f);
                }
                return;
            }
            if (id.Contains("tape"))
            {
                // 휴대 녹음기와 테이프
                KB(k, f, 0.03f, y, 0.05f, 0.32f, 0.2f, 0.09f, new Color(0.34f, 0.35f, 0.38f), Surf.Metal, 0.2f);
                KB(k, f, -0.02f, y + 0.05f, 0.002f, 0.19f, 0.12f, 0.008f, main, Surf.Plaster, 0f);
                foreach (var sx in new[] { -0.06f, 0.02f }) Disc(k, f, sx, y + 0.11f, -0.004f, 0.05f, 0.008f, SPaper, Surf.Plaster, 12);
                for (int i = 0; i < 4; i++) KB(k, f, -0.07f + i * 0.045f, y + 0.2f, 0.03f, 0.035f, 0.015f, 0.03f, i == 0 ? SRed : SSteel, Surf.Metal, 0f);
                Disc(k, f, 0.135f, y + 0.12f, 0, 0.07f, 0.012f, SBlack, Surf.Metal, 12);
                KB(k, f, -0.1f, y, -0.11f, 0.13f, 0.018f, 0.085f, main, Surf.Plaster, 0f, 18f);
                KB(k, f, -0.1f, y + 0.018f, -0.11f, 0.1f, 0.002f, 0.035f, SPaper, Surf.Plaster, 0f, 18f);
                return;
            }
            if (id.Contains("final"))
            {
                // 빛나는 핵을 품은 기록 장치: 여섯모 받침, 세 기둥, 위 고리
                KC(k, f, 0, y, 0, 0.3f, 0.05f, new Color(0.2f, 0.24f, 0.28f), Surf.Metal, 0.3f, 6);
                KC(k, f, 0, y + 0.05f, 0, 0.22f, 0.03f, new Color(0.32f, 0.38f, 0.42f), Surf.Metal, 0.3f, 6);
                for (int i = 0; i < 3; i++)
                {
                    float a = (i * 120f + 30f) * Mathf.Deg2Rad;
                    KC(k, f, Mathf.Cos(a) * 0.09f, y + 0.08f, Mathf.Sin(a) * 0.09f, 0.022f, 0.24f, SSteel, Surf.Metal, 0.2f, 6);
                }
                KC(k, f, 0, y + 0.08f, 0, 0.085f, 0.24f, main, Surf.Plaster, 0f, 6);
                KC(k, f, 0, y + 0.32f, 0, 0.24f, 0.035f, new Color(0.2f, 0.24f, 0.28f), Surf.Metal, 0.3f, 6);
                KS(k, f, 0, y + 0.4f, 0, Vector3.one * 0.08f, Shade(main, 1.2f), Surf.Plaster, 4, 0f, 0f);
                for (int i = 0; i < 3; i++) KB(k, f, -0.05f + i * 0.05f, y + 0.015f, -0.132f, 0.025f, 0.02f, 0.01f, i == 1 ? SGlow : main, Surf.Plaster, 0f);
                return;
            }
            // 모르는 유물 (모드): 크기 모양대로 띠 두른 함·목 있는 항아리·받침 위 구슬. 전시 덮개(안쪽 0.47m) 안에 들어간다
            float s = Mathf.Min(0.28f, 0.16f + 0.04f * (RelicLogic.RequiredStudyLevel(d) - 1));
            if (d.Width > d.Height)
            {
                float w = s * 1.4f, h = s * 0.55f, dp = s * 0.8f;
                KB(k, f, 0, y, 0, w, h, dp, main, Surf.Wood, 0.4f, 12f);
                KB(k, f, 0, y + h, 0, w + 0.012f, s * 0.2f, dp + 0.012f, Shade(main, 0.82f), Surf.Wood, 0.4f, 12f);
                var t = f; t.Rot = f.Rot * Quaternion.Euler(0, 12f, 0);
                foreach (var sx in new[] { -0.3f, 0.3f }) KB(k, t, sx * w, y, 0, 0.022f, h + s * 0.2f + 0.004f, dp + 0.022f, SBrass, Surf.Metal, 0.1f);
                KB(k, t, 0, y + h - 0.02f, -dp * 0.5f - 0.008f, 0.04f, 0.05f, 0.014f, SBrass, Surf.Metal, 0f);
            }
            else if (d.Height > d.Width)
            {
                KC(k, f, 0, y, 0, s * 0.55f, s * 0.12f, Shade(main, 0.7f), Surf.Metal, 0.2f, 12);
                k.Cyl(f.P(0, y + s * 0.42f, 0), f.Rot, s * 0.6f, s * 0.26f, s * 0.45f, 14, main, Surf.Plaster, 0.3f);
                k.Cyl(f.P(0, y + s * 0.92f, 0), f.Rot, s * 0.4f, s * 0.45f, s * 0.2f, 14, main, Surf.Plaster, 0.3f);
                KC(k, f, 0, y + s * 0.68f, 0, s * 0.93f, s * 0.08f, SBrass, Surf.Metal, 0.1f, 14);
                KC(k, f, 0, y + s * 1.12f, 0, s * 0.36f, s * 0.3f, Shade(main, 0.85f), Surf.Plaster, 0.2f, 12);
                KC(k, f, 0, y + s * 1.42f, 0, s * 0.5f, s * 0.08f, SBrass, Surf.Metal, 0.1f, 12, SBlack);
            }
            else
            {
                KC(k, f, 0, y, 0, s * 0.9f, 0.02f, SWood, Surf.Wood, 0.4f, 14);
                KC(k, f, 0, y + 0.02f, 0, s * 0.5f, s * 0.18f, SBrass, Surf.Metal, 0.1f, 12);
                KS(k, f, 0, y + 0.02f + s * 0.6f, 0, Vector3.one * s, main, Surf.Plaster, 5, 0.3f, 0f);
                KC(k, f, 0, y + 0.01f + s * 0.6f, 0, s * 1.03f, 0.02f, SBrass, Surf.Metal, 0.1f, 16);
            }
        }

        // ── 시설 ──────────────────────────────

        /// <summary>시설 자리. 단계가 0 이면 천으로 덮인 짐, 단계가 오를수록 물건과 불빛이 늘어난다.</summary>
        public static void Station(PropKit k, MeshBatch cols, StationType t, int level, Frame f)
        {
            var rng = new System.Random((int)t * 977 + 5);
            if (level <= 0) { EmptyStation(k, cols, f); return; }
            switch (t)
            {
                case StationType.Workbench: Workbench(k, cols, level, f); break;
                case StationType.Storage: Storage(k, cols, level, f, rng); break;
                case StationType.Infirmary: Infirmary(k, cols, level, f); break;
                case StationType.Training: Training(k, cols, level, f); break;
                case StationType.Generator: Generator(k, cols, level, f); break;
                case StationType.Kitchen: Kitchen(k, cols, level, f); break;
                case StationType.Garden: Garden(k, cols, level, f, rng); break;
                case StationType.Exchange: Exchange(k, cols, level, f); break;
                case StationType.Tailor: Tailor(k, cols, level, f, rng); break;
                case StationType.Lab: Lab(k, cols, level, f); break;
                case StationType.Study: Study(k, cols, level, f, rng); break;
                default:
                    KB(k, f, 0, 0, 0, 1.4f, 1.0f, 0.9f, SSteel, Surf.Metal);
                    Col(cols, f, 0, 0, 0, 1.4f, 1.0f, 0.9f);
                    break;
            }
            // 단계 표시: 바닥 쇠판에 박힌 등 다섯 개 가운데 단계만큼 켜진다
            KB(k, f, 0, 0, -0.78f, 1.0f, 0.02f, 0.14f, new Color(0.2f, 0.21f, 0.23f), Surf.Metal, 0.4f);
            for (int i = 0; i < 5; i++)
                KC(k, f, -0.4f + i * 0.2f, 0.02f, -0.78f, 0.08f, i < level ? 0.02f : 0.008f, i < level ? SGlow : new Color(0.3f, 0.3f, 0.31f), Surf.Plaster, 0f, 10);
        }

        static void EmptyStation(PropKit k, MeshBatch cols, Frame f)
        {
            // 짐을 덮은 천: 윗면과 주름진 앞자락, 묶은 끈, 옆의 빈 상자
            var cloth = new Color(0.5f, 0.46f, 0.36f);
            KB(k, f, 0, 0, 0.05f, 1.3f, 0.6f, 0.9f, new Color(0.33f, 0.26f, 0.2f), Surf.Wood);
            KB(k, f, 0, 0.6f, 0.05f, 1.4f, 0.05f, 1.0f, cloth, Surf.Plaster, 0.6f);
            KS(k, f, -0.25f, 0.64f, 0.1f, new Vector3(0.6f, 0.3f, 0.6f), cloth, Surf.Plaster, 21, 0.6f, 0.12f);
            KS(k, f, 0.35f, 0.62f, 0.05f, new Vector3(0.5f, 0.2f, 0.7f), Shade(cloth, 0.95f), Surf.Plaster, 22, 0.6f, 0.12f);
            for (int i = 0; i < 9; i++)
                KB(k, f, -0.62f + i * 0.155f, 0.18f + (i % 3) * 0.05f, -0.42f - (i % 2) * 0.025f, 0.165f, 0.44f - (i % 3) * 0.05f, 0.03f, Shade(cloth, i % 2 == 0 ? 0.95f : 0.82f), Surf.Plaster, 0.5f);
            foreach (var sx in new[] { -0.3f, 0.35f }) KB(k, f, sx, 0.2f, -0.465f, 0.025f, 0.45f, 0.012f, new Color(0.35f, 0.24f, 0.14f), Surf.Wood, 0.2f);
            Col(cols, f, 0, 0, 0, 1.4f, 0.6f, 1.0f);
            KB(k, f, 0.45f, 0, -0.68f, 0.34f, 0.26f, 0.26f, new Color(0.55f, 0.42f, 0.28f), Surf.Plaster, 0.4f, 14f);
            KB(k, f, 0.45f, 0.12f, -0.68f, 0.344f, 0.04f, 0.264f, new Color(0.72f, 0.62f, 0.42f), Surf.Plaster, 0f, 14f);
        }

        static void Workbench(PropKit k, MeshBatch cols, int lv, Frame f)
        {
            Desk(k, f, 0, 0, 1.8f, 0.86f, 0.9f, SWood);
            KB(k, f, 0, 0.2f, 0, 1.6f, 0.03f, 0.7f, Shade(SWood, 0.62f), Surf.Wood);
            Col(cols, f, 0, 0, 0, 1.8f, 0.9f, 0.9f);
            // 뒤 공구판과 걸린 공구
            KB(k, f, 0, 0.9f, 0.45f, 1.8f, 0.9f, 0.04f, Shade(SWood, 0.85f), Surf.Wood, 0.6f);
            KB(k, f, 0, 1.78f, 0.45f, 1.86f, 0.05f, 0.07f, Shade(SWood, 0.6f), Surf.Wood);
            for (int i = 0; i < 6; i++)
            {
                float x = -0.72f + i * 0.2f, y = 1.28f;
                if (i % 3 == 0) { KB(k, f, x, y, 0.41f, 0.035f, 0.32f, 0.03f, new Color(0.5f, 0.32f, 0.2f), Surf.Wood, 0.3f); KB(k, f, x, y + 0.3f, 0.41f, 0.13f, 0.055f, 0.045f, SSteel, Surf.Metal, 0.2f); }
                else if (i % 3 == 1) { KB(k, f, x, y + 0.02f, 0.415f, 0.03f, 0.3f, 0.018f, SSteel, Surf.Metal, 0.2f); Disc(k, f, x, y + 0.34f, 0.415f, 0.08f, 0.02f, SSteel, Surf.Metal, 8); }
                else { KC(k, f, x, y, 0.41f, 0.045f, 0.14f, SRed, Surf.Plaster, 0f, 8); KC(k, f, x, y + 0.14f, 0.41f, 0.016f, 0.2f, SSteel, Surf.Metal, 0f, 6); }
            }
            // 바이스: 몸통, 두 턱, 손잡이
            var vise = new Color(0.22f, 0.36f, 0.46f);
            KC(k, f, -0.62f, 0.9f, -0.22f, 0.18f, 0.04f, vise, Surf.Metal, 0.2f, 12);
            KB(k, f, -0.62f, 0.94f, -0.18f, 0.12f, 0.1f, 0.16f, vise, Surf.Metal, 0.2f);
            KB(k, f, -0.62f, 0.99f, -0.12f, 0.2f, 0.09f, 0.04f, Shade(vise, 0.85f), Surf.Metal, 0.2f);
            KB(k, f, -0.62f, 0.99f, -0.25f, 0.2f, 0.09f, 0.04f, Shade(vise, 0.85f), Surf.Metal, 0.2f);
            Rod(k, f, -0.62f, 0.98f, -0.38f, 0.2f, 0.018f, SSteel, Surf.Metal, 6);
            KB(k, f, -0.62f, 0.97f, -0.31f, 0.025f, 0.025f, 0.14f, SSteel, Surf.Metal, 0f);
            // 고치던 총: 총몸·총열·개머리판, 흩어진 나사
            KB(k, f, 0.12f, 0.9f, -0.12f, 0.34f, 0.05f, 0.06f, SBlack, Surf.Metal, 0.2f, 6f);
            KB(k, f, 0.42f, 0.915f, -0.15f, 0.3f, 0.022f, 0.022f, SSteel, Surf.Metal, 0f, 6f);
            KB(k, f, -0.16f, 0.9f, -0.09f, 0.22f, 0.06f, 0.05f, new Color(0.42f, 0.27f, 0.17f), Surf.Wood, 0.3f, 6f);
            for (int i = 0; i < 6; i++) KC(k, f, 0.05f + (i * 37 % 50) * 0.01f, 0.9f, -0.32f + (i % 3) * 0.04f, 0.018f, 0.012f, SBrass, Surf.Metal, 0f, 6);
            if (lv >= 2)
            {
                // 화약통과 탄 상자
                KB(k, f, 0.66f, 0.9f, 0.2f, 0.3f, 0.2f, 0.18f, new Color(0.32f, 0.37f, 0.23f), Surf.Metal, 0.2f, -5f);
                KB(k, f, 0.66f, 0.97f, 0.105f, 0.2f, 0.06f, 0.006f, SBrass, Surf.Plaster, 0f, -5f);
                KB(k, f, 0.45f, 0.23f, 0, 0.5f, 0.26f, 0.4f, new Color(0.32f, 0.37f, 0.23f), Surf.Metal, 0.3f);
            }
            if (lv >= 3)
            {
                // 탄 누르는 기계
                KB(k, f, 0.7f, 0.9f, -0.2f, 0.16f, 0.03f, 0.2f, SBlack, Surf.Metal, 0.2f);
                KC(k, f, 0.7f, 0.93f, -0.14f, 0.05f, 0.4f, SSteel, Surf.Metal, 0.2f, 8);
                KB(k, f, 0.7f, 1.26f, -0.2f, 0.12f, 0.07f, 0.2f, SRed, Surf.Metal, 0.2f);
                KB(k, f, 0.8f, 1.28f, -0.28f, 0.2f, 0.02f, 0.02f, SSteel, Surf.Metal, 0f, 0f, 25f);
                KC(k, f, 0.7f, 0.93f, -0.24f, 0.03f, 0.09f, SBrass, Surf.Metal, 0f, 8);
            }
            if (lv >= 4)
            {
                // 작업등: 꺾인 팔과 켜진 갓
                KB(k, f, -0.25f, 0.9f, 0.34f, 0.12f, 0.02f, 0.12f, SBlack, Surf.Metal, 0f);
                KB(k, f, -0.25f, 0.92f, 0.34f, 0.02f, 0.38f, 0.02f, SSteel, Surf.Metal, 0f);
                KB(k, f, -0.25f, 1.29f, 0.2f, 0.02f, 0.02f, 0.3f, SSteel, Surf.Metal, 0f);
                k.Cyl(f.P(-0.25f, 1.25f, 0.05f), f.Rot, 0.1f, 0.09f, 0.035f, 12, new Color(0.25f, 0.45f, 0.35f), Surf.Metal, 0f);
                KC(k, f, -0.25f, 1.185f, 0.05f, 0.13f, 0.015f, SGlow, Surf.Plaster, 0f, 12);
            }
            if (lv >= 5)
            {
                // 설계도 두루마리와 벽에 붙인 도면
                KB(k, f, 0.6f, 1.2f, 0.42f, 0.46f, 0.34f, 0.006f, new Color(0.2f, 0.36f, 0.6f), Surf.Plaster, 0f);
                KB(k, f, 0.6f, 1.36f, 0.415f, 0.32f, 0.012f, 0.004f, Color.white, Surf.Plaster, 0f);
                KB(k, f, 0.5f, 1.28f, 0.415f, 0.012f, 0.14f, 0.004f, Color.white, Surf.Plaster, 0f);
                KB(k, f, 0.66f, 1.28f, 0.415f, 0.12f, 0.1f, 0.004f, new Color(0.75f, 0.85f, 1f), Surf.Plaster, 0f);
                for (int i = 0; i < 3; i++) Rod(k, f, -0.4f, 0.26f + (i == 2 ? 0.07f : 0f), -0.05f + i * 0.08f, 0.6f, 0.07f, SPaper, Surf.Plaster, 10);
            }
        }

        static void Storage(PropKit k, MeshBatch cols, int lv, Frame f, System.Random rng)
        {
            // 쇠 선반 4단: 단계가 오르면 칸이 차오른다
            const float W = 1.8f, D = 0.6f, Z = 0.2f;
            var steel = new Color(0.36f, 0.4f, 0.42f);
            foreach (var sx in new[] { -1f, 1f }) foreach (var sz in new[] { -1f, 1f }) KB(k, f, sx * (W * 0.5f - 0.025f), 0, Z + sz * (D * 0.5f - 0.025f), 0.05f, 2.0f, 0.05f, steel, Surf.Metal, 0.4f);
            Col(cols, f, 0, 0, Z, W, 2f, D);
            int filled = 3 + lv * 2; // 5~13 칸 가운데 12
            Color[] box = { new Color(0.45f, 0.48f, 0.3f), new Color(0.6f, 0.45f, 0.27f), new Color(0.35f, 0.42f, 0.5f), new Color(0.55f, 0.52f, 0.45f) };
            for (int r = 0; r < 4; r++)
            {
                float y = 0.1f + r * 0.5f;
                KB(k, f, 0, y, Z, W, 0.035f, D, Shade(steel, 1.15f), Surf.Metal, 0.5f);
                KB(k, f, 0, y - 0.025f, Z - D * 0.5f, W, 0.06f, 0.02f, Shade(steel, 0.85f), Surf.Metal, 0.3f);
                for (int i = 0; i < 3; i++)
                {
                    if (r * 3 + i >= filled) continue;
                    float x = -0.57f + i * 0.57f, bh = 0.24f + (float)rng.NextDouble() * 0.12f, bw = 0.4f + (float)rng.NextDouble() * 0.1f;
                    var c = Vary(rng, box[rng.Next(box.Length)], 0.08f);
                    int kind = rng.Next(3);
                    if (kind == 0)
                    {
                        // 뚜껑 달린 군용 상자
                        KB(k, f, x, y + 0.035f, Z, bw, bh, 0.44f, c, Surf.Metal, 0.3f);
                        KB(k, f, x, y + 0.035f + bh - 0.06f, Z, bw + 0.02f, 0.06f, 0.46f, Shade(c, 0.85f), Surf.Metal, 0.3f);
                        foreach (var sx in new[] { -0.12f, 0.12f }) KB(k, f, x + sx, y + 0.035f + bh - 0.11f, Z - 0.232f, 0.04f, 0.08f, 0.012f, SSteel, Surf.Metal, 0f);
                    }
                    else if (kind == 1)
                    {
                        // 나무 궤짝
                        KB(k, f, x, y + 0.035f, Z, bw, bh, 0.44f, new Color(0.58f, 0.43f, 0.27f), Surf.Wood, 0.8f);
                        for (int e = -1; e <= 1; e += 2) KB(k, f, x + e * (bw * 0.5f - 0.02f), y + 0.035f, Z - 0.222f, 0.04f, bh, 0.012f, new Color(0.4f, 0.29f, 0.18f), Surf.Wood);
                        KB(k, f, x, y + 0.035f + bh * 0.4f, Z - 0.222f, bw * 0.5f, bh * 0.3f, 0.006f, SPaper, Surf.Plaster, 0f);
                    }
                    else
                    {
                        // 말아 둔 담요와 통
                        Rod(k, f, x, y + 0.125f, Z - 0.1f, bw * 0.95f, 0.18f, c, Surf.Plaster, 12);
                        Rod(k, f, x, y + 0.125f, Z + 0.1f, bw * 0.95f, 0.18f, Shade(c, 0.8f), Surf.Plaster, 12);
                        KC(k, f, x + 0.05f, y + 0.21f, Z, 0.16f, 0.17f, new Color(0.62f, 0.24f, 0.2f), Surf.Metal, 0.2f, 12);
                    }
                }
            }
            if (lv >= 3)
            {
                // 손수레
                KB(k, f, 0.55f, 0.1f, -0.42f, 0.5f, 0.03f, 0.34f, SRed, Surf.Metal, 0.3f);
                KB(k, f, 0.55f, 0.13f, -0.42f, 0.4f, 0.26f, 0.28f, new Color(0.6f, 0.47f, 0.32f), Surf.Plaster, 0.4f, 5f);
                foreach (var sx in new[] { -0.2f, 0.2f }) foreach (var sz in new[] { -0.13f, 0.13f }) Disc(k, f, 0.55f + sx, 0.05f, -0.42f + sz, 0.1f, 0.04f, SBlack, Surf.Plaster, 10);
            }
            if (lv >= 5)
            {
                // 맨 위 칸의 금고
                KB(k, f, -0.55f, 2.0f, Z, 0.5f, 0.02f, 0.5f, steel, Surf.Metal);
                KB(k, f, -0.55f, 0.0f, -0.32f, 0.5f, 0.5f, 0.36f, new Color(0.26f, 0.3f, 0.34f), Surf.Metal, 0.3f);
                KB(k, f, -0.55f, 0.05f, -0.505f, 0.4f, 0.4f, 0.012f, new Color(0.34f, 0.39f, 0.44f), Surf.Metal, 0.3f);
                Disc(k, f, -0.5f, 0.27f, -0.52f, 0.12f, 0.03f, SBrass, Surf.Metal, 14);
                KB(k, f, -0.66f, 0.2f, -0.52f, 0.03f, 0.13f, 0.03f, SBrass, Surf.Metal, 0f);
            }
        }

        static void Infirmary(PropKit k, MeshBatch cols, int lv, Frame f)
        {
            var white = new Color(0.88f, 0.89f, 0.9f);
            var teal = new Color(0.4f, 0.62f, 0.62f);
            // 진찰 침대: 쇠 다리, 등받이가 올라간 요, 베개, 담요
            foreach (var sx in new[] { -0.85f, 0.6f }) foreach (var sz in new[] { -0.32f, 0.32f }) KC(k, f, sx, 0, sz, 0.045f, 0.5f, SSteel, Surf.Metal, 0.2f, 8);
            KB(k, f, -0.12f, 0.45f, 0, 1.6f, 0.05f, 0.76f, SSteel, Surf.Metal, 0.3f);
            KB(k, f, 0.12f, 0.5f, 0, 1.12f, 0.12f, 0.72f, white, Surf.Plaster, 0.3f);
            KB(k, f, -0.68f, 0.56f, 0, 0.52f, 0.12f, 0.72f, white, Surf.Plaster, 0.3f, 0f, -22f);
            KS(k, f, -0.72f, 0.76f, 0, new Vector3(0.3f, 0.12f, 0.5f), Color.white, Surf.Plaster, 31, 0.2f, 0.05f);
            KB(k, f, 0.36f, 0.61f, 0, 0.6f, 0.04f, 0.74f, teal, Surf.Plaster, 0.4f);
            KB(k, f, 0.08f, 0.62f, 0, 0.1f, 0.045f, 0.745f, Shade(teal, 1.2f), Surf.Plaster, 0.4f);
            Col(cols, f, 0, 0, 0, 1.9f, 0.62f, 0.8f);
            // 약장: 흰 몸통, 붉은 십자, 손잡이
            KB(k, f, 0.95f, 0, 0.6f, 0.42f, 1.1f, 0.4f, white, Surf.Metal, 0.3f);
            KB(k, f, 0.95f, 1.1f, 0.6f, 0.46f, 0.03f, 0.44f, Shade(white, 0.85f), Surf.Metal, 0.3f);
            foreach (var sx in new[] { -0.1f, 0.1f }) KB(k, f, 0.95f + sx, 0.06f, 0.395f, 0.185f, 0.98f, 0.012f, Shade(white, 1.05f), Surf.Metal, 0.3f);
            KB(k, f, 0.95f, 0.72f, 0.386f, 0.2f, 0.065f, 0.008f, SRed, Surf.Plaster, 0f);
            KB(k, f, 0.95f, 0.6525f, 0.386f, 0.065f, 0.2f, 0.008f, SRed, Surf.Plaster, 0f);
            Col(cols, f, 0.95f, 0, 0.6f, 0.4f, 1.1f, 0.4f);
            for (int i = 0; i < 3; i++) Bottle(k, f, 0.83f + i * 0.12f, 1.13f, 0.58f + (i % 2) * 0.06f, 0.08f, 0.17f, i == 1 ? new Color(0.55f, 0.32f, 0.16f) : new Color(0.7f, 0.85f, 0.88f));
            if (lv >= 2)
            {
                // 링거 대
                for (int i = 0; i < 4; i++) KB(k, f, -0.95f, 0.02f, 0.55f, 0.36f, 0.025f, 0.03f, SSteel, Surf.Metal, 0f, i * 45f);
                KC(k, f, -0.95f, 0.02f, 0.55f, 0.025f, 1.65f, SSteel, Surf.Metal, 0.2f, 8);
                Rod(k, f, -0.95f, 1.66f, 0.55f, 0.3f, 0.02f, SSteel, Surf.Metal, 6);
                KB(k, f, -0.83f, 1.38f, 0.55f, 0.12f, 0.24f, 0.05f, new Color(0.75f, 0.88f, 0.95f), Surf.Plaster, 0f);
                KB(k, f, -0.83f, 1.38f, 0.522f, 0.08f, 0.1f, 0.004f, Color.white, Surf.Plaster, 0f);
                KC(k, f, -0.83f, 0.85f, 0.55f, 0.01f, 0.53f, new Color(0.85f, 0.9f, 0.92f), Surf.Plaster, 0f, 5);
            }
            if (lv >= 3)
            {
                // 도구 쟁반
                KC(k, f, 0.86f, 0, -0.3f, 0.3f, 0.03f, SSteel, Surf.Metal, 0.2f, 12);
                KC(k, f, 0.86f, 0.03f, -0.3f, 0.03f, 0.75f, SSteel, Surf.Metal, 0.2f, 8);
                KB(k, f, 0.86f, 0.78f, -0.3f, 0.34f, 0.02f, 0.26f, Shade(SSteel, 1.3f), Surf.Metal, 0.2f);
                for (int i = 0; i < 4; i++) KB(k, f, 0.75f + i * 0.06f, 0.8f, -0.3f, 0.012f, 0.01f, 0.17f, i == 2 ? SBrass : new Color(0.8f, 0.82f, 0.85f), Surf.Metal, 0f, i * 4f);
                KB(k, f, 0.97f, 0.8f, -0.28f, 0.08f, 0.05f, 0.1f, white, Surf.Plaster, 0f);
            }
            if (lv >= 4)
            {
                // 침대 위 진료등
                KB(k, f, -0.2f, 1.95f, 0.5f, 0.05f, 0.05f, 0.1f, SSteel, Surf.Metal, 0f);
                KB(k, f, -0.2f, 0.62f, 0.52f, 0.04f, 1.36f, 0.04f, SSteel, Surf.Metal, 0.3f);
                KB(k, f, -0.2f, 1.95f, 0.26f, 0.03f, 0.03f, 0.48f, SSteel, Surf.Metal, 0f);
                KC(k, f, -0.2f, 1.86f, 0.05f, 0.36f, 0.08f, white, Surf.Metal, 0.2f, 16);
                KC(k, f, -0.2f, 1.845f, 0.05f, 0.28f, 0.015f, SGlow, Surf.Plaster, 0f, 16);
            }
            if (lv >= 5)
            {
                // 맥박 화면
                KB(k, f, 0.45f, 1.05f, 0.5f, 0.42f, 0.3f, 0.1f, white, Surf.Metal, 0.2f);
                KB(k, f, 0.45f, 0.62f, 0.52f, 0.05f, 0.45f, 0.05f, SSteel, Surf.Metal, 0.2f);
                KB(k, f, 0.45f, 1.09f, 0.446f, 0.34f, 0.22f, 0.008f, new Color(0.05f, 0.12f, 0.1f), Surf.Plaster, 0f);
                float[] beat = { 0f, 0f, 0.05f, -0.04f, 0.09f, -0.02f, 0f, 0f };
                for (int i = 0; i < beat.Length; i++) KB(k, f, 0.31f + i * 0.04f, 1.185f + beat[i], 0.44f, 0.036f, 0.012f, 0.004f, new Color(0.35f, 1f, 0.55f), Surf.Plaster, 0f);
            }
        }

        static void Training(PropKit k, MeshBatch cols, int lv, Frame f)
        {
            var mat = new Color(0.24f, 0.34f, 0.52f);
            // 이어 붙인 깔개
            for (int i = 0; i < 3; i++) KB(k, f, -0.6f + i * 0.6f, 0, 0, 0.59f, 0.04f, 1.4f, i % 2 == 0 ? mat : Shade(mat, 0.85f), Surf.Plaster, 0.5f);
            // 짚 몸통 연습 인형: 받침, 기둥, 팔 막대, 끈, 과녁
            var straw = new Color(0.78f, 0.66f, 0.43f);
            foreach (var y in new[] { 0f, 90f }) KB(k, f, 0.4f, 0.04f, 0.2f, 0.6f, 0.06f, 0.09f, SWood, Surf.Wood, 1f, y);
            KC(k, f, 0.4f, 0.04f, 0.2f, 0.09f, 1.6f, SWood, Surf.Wood, 0.6f, 8);
            Rod(k, f, 0.4f, 1.38f, 0.2f, 0.85f, 0.06f, SWood, Surf.Wood);
            KS(k, f, 0.4f, 1.2f, 0.2f, new Vector3(0.42f, 0.62f, 0.32f), straw, Surf.Bark, 41, 0.5f, 0.05f);
            KS(k, f, 0.4f, 1.68f, 0.2f, new Vector3(0.25f, 0.28f, 0.25f), straw, Surf.Bark, 42, 0.5f, 0.05f);
            foreach (var y in new[] { 1.0f, 1.36f }) KC(k, f, 0.4f, y, 0.2f, 0.405f, 0.03f, new Color(0.35f, 0.24f, 0.15f), Surf.Bark, 0.2f, 12);
            Disc(k, f, 0.4f, 1.2f, 0.035f, 0.24f, 0.012f, Color.white, Surf.Plaster, 16);
            Disc(k, f, 0.4f, 1.2f, 0.027f, 0.16f, 0.012f, SRed, Surf.Plaster, 16);
            Disc(k, f, 0.4f, 1.2f, 0.019f, 0.07f, 0.012f, Color.white, Surf.Plaster, 12);
            Col(cols, f, 0.4f, 0, 0.2f, 0.3f, 1.8f, 0.3f);
            // 아령
            for (int i = 0; i < 2; i++)
            {
                float z = -0.42f + i * 0.2f;
                Rod(k, f, -0.55f, 0.11f, z, 0.32f, 0.03f, SSteel, Surf.Metal);
                foreach (var sx in new[] { -0.12f, 0.12f }) Rod(k, f, -0.55f + sx, 0.11f, z, 0.07f, 0.14f, SBlack, Surf.Metal, 8);
            }
            if (lv >= 2)
            {
                // 역기대: 의자와 걸린 역기
                KB(k, f, -0.55f, 0.36f, 0.3f, 0.3f, 0.08f, 0.85f, new Color(0.5f, 0.16f, 0.16f), Surf.Plaster, 0.3f);
                foreach (var z in new[] { 0f, 0.6f }) KB(k, f, -0.55f, 0.04f, z, 0.07f, 0.32f, 0.07f, SBlack, Surf.Metal, 0.2f);
                foreach (var sx in new[] { -0.26f, 0.26f }) KB(k, f, -0.55f + sx, 0.04f, 0.6f, 0.06f, 0.95f, 0.06f, SBlack, Surf.Metal, 0.3f);
                Rod(k, f, -0.55f, 1.0f, 0.58f, 1.0f, 0.03f, SSteel, Surf.Metal);
                for (int i = 0; i < Mathf.Min(3, lv - 1); i++)
                    foreach (var sx in new[] { -1f, 1f }) Rod(k, f, -0.55f + sx * (0.36f + i * 0.05f), 1.0f, 0.58f, 0.04f, 0.34f - i * 0.06f, i % 2 == 0 ? SBlack : SRed, Surf.Metal, 14);
                Col(cols, f, -0.55f, 0, 0.35f, 0.6f, 0.95f, 0.7f);
            }
            if (lv >= 4)
            {
                // 벽 과녁판과 총알 자국
                KB(k, f, 0.1f, 1.67f, 0.62f, 0.7f, 0.7f, 0.04f, new Color(0.75f, 0.68f, 0.52f), Surf.Wood, 0.6f);
                for (int i = 0; i < 4; i++) Disc(k, f, 0.1f, 2.02f, 0.597f - i * 0.004f, 0.6f - i * 0.16f, 0.006f, i % 2 == 0 ? SBlack : SPaper, Surf.Plaster, 20);
                for (int i = 0; i < 5; i++) Disc(k, f, 0.1f + Mathf.Cos(i * 2.4f) * 0.05f * i, 2.02f + Mathf.Sin(i * 2.4f) * 0.05f * i, 0.578f, 0.025f, 0.004f, SRed, Surf.Plaster, 6);
            }
            if (lv >= 5)
            {
                // 우승컵 선반
                KB(k, f, 0.85f, 1.5f, 0.55f, 0.4f, 0.03f, 0.2f, SWood, Surf.Wood);
                k.Cyl(f.P(0.85f, 1.66f, 0.55f), f.Rot, 0.13f, 0.03f, 0.075f, 12, SBrass, Surf.Metal, 0f);
                KC(k, f, 0.85f, 1.53f, 0.55f, 0.1f, 0.03f, SBlack, Surf.Metal, 0f, 10);
                KC(k, f, 0.85f, 1.56f, 0.55f, 0.03f, 0.05f, SBrass, Surf.Metal, 0f, 8);
            }
        }

        static void Generator(PropKit k, MeshBatch cols, int lv, Frame f)
        {
            var body = new Color(0.34f, 0.42f, 0.33f);
            // 받침틀, 몸통, 방열판, 배기관, 연료통
            foreach (var sz in new[] { -0.36f, 0.36f }) KB(k, f, 0, 0, sz, 1.5f, 0.1f, 0.08f, SBlack, Surf.Metal, 0.3f);
            KB(k, f, 0.1f, 0.1f, 0, 1.15f, 0.72f, 0.8f, body, Surf.Metal, 0.5f);
            KB(k, f, 0.1f, 0.82f, 0, 1.2f, 0.05f, 0.85f, Shade(body, 0.8f), Surf.Metal, 0.4f);
            Col(cols, f, 0, 0, 0, 1.4f, 0.9f, 0.9f);
            for (int i = 0; i < 7; i++) KB(k, f, -0.32f + i * 0.055f, 0.3f, -0.405f, 0.028f, 0.36f, 0.02f, Shade(body, 0.55f), Surf.Metal, 0f);
            Rod(k, f, -0.62f, 0.46f, 0, 0.26f, 0.56f, SSteel, Surf.Metal, 16);
            Rod(k, f, -0.76f, 0.46f, 0, 0.03f, 0.3f, SBlack, Surf.Metal, 14);
            KC(k, f, 0.5f, 0.87f, 0.25f, 0.1f, 0.62f, new Color(0.35f, 0.3f, 0.27f), Surf.Metal, 0.3f, 10);
            KC(k, f, 0.5f, 1.49f, 0.25f, 0.15f, 0.05f, SBlack, Surf.Metal, 0.2f, 10);
            // 위험 표시 띠
            for (int i = 0; i < 10; i++) KB(k, f, -0.42f + i * 0.115f, 0.14f, -0.405f, 0.115f, 0.08f, 0.012f, i % 2 == 0 ? new Color(0.92f, 0.76f, 0.16f) : SBlack, Surf.Plaster, 0f);
            // 계기판: 바늘 계기 둘과 상태 등, 차단기 손잡이
            KB(k, f, 0.4f, 0.34f, -0.41f, 0.46f, 0.38f, 0.02f, Shade(SSteel, 0.7f), Surf.Metal, 0.3f);
            foreach (var sx in new[] { 0.29f, 0.48f })
            {
                Disc(k, f, sx, 0.6f, -0.425f, 0.14f, 0.016f, SPaper, Surf.Plaster, 14);
                KB(k, f, sx + 0.015f, 0.6f, -0.436f, 0.01f, 0.055f, 0.004f, SRed, Surf.Plaster, 0f, 0f, -30f);
            }
            for (int i = 0; i < 5; i++) Disc(k, f, 0.24f + i * 0.08f, 0.43f, -0.425f, 0.035f, 0.015f, i < lv ? new Color(0.35f, 1f, 0.45f) : new Color(0.35f, 0.12f, 0.1f), Surf.Plaster, 8);
            if (lv >= 2)
            {
                // 연료통 둘과 전선
                for (int i = 0; i < 2; i++)
                {
                    KB(k, f, -0.2f + i * 0.2f, 0.87f, 0.15f, 0.16f, 0.36f, 0.3f, SRed, Surf.Metal, 0.2f);
                    KB(k, f, -0.2f + i * 0.2f, 1.23f, 0.15f, 0.03f, 0.05f, 0.18f, Shade(SRed, 0.7f), Surf.Metal, 0f);
                    KC(k, f, -0.2f + i * 0.2f, 1.23f, 0.03f, 0.05f, 0.04f, SBlack, Surf.Metal, 0f, 8);
                }
                KB(k, f, 0.85f, 0.0f, -0.1f, 0.3f, 0.03f, 0.03f, SBlack, Surf.Plaster, 0f, 20f);
                KB(k, f, 0.95f, 0.0f, 0.2f, 0.03f, 0.03f, 0.6f, SBlack, Surf.Plaster, 0f);
            }
            if (lv >= 3)
            {
                // 인형 핵 관: 쇠 테 사이로 빛나는 기둥
                KC(k, f, 0.88f, 0, 0.45f, 0.34f, 0.14f, SBlack, Surf.Metal, 0.3f, 12);
                KC(k, f, 0.88f, 0.14f, 0.45f, 0.22f, 0.9f, new Color(0.45f, 0.9f, 1f), Surf.Plaster, 0f, 12);
                for (int i = 0; i < 4; i++) KC(k, f, 0.88f, 0.3f + i * 0.2f, 0.45f, 0.26f, 0.03f, SSteel, Surf.Metal, 0.2f, 12);
                KC(k, f, 0.88f, 1.04f, 0.45f, 0.34f, 0.12f, SBlack, Surf.Metal, 0.3f, 12);
                Rod(k, f, 0.66f, 1.1f, 0.45f, 0.4f, 0.06f, SBrass, Surf.Metal);
                Col(cols, f, 0.88f, 0, 0.45f, 0.34f, 1.16f, 0.34f);
            }
            if (lv >= 4)
            {
                // 벽 배전함과 굵은 전선
                KB(k, f, -0.35f, 1.35f, 0.55f, 0.6f, 0.55f, 0.12f, Shade(SSteel, 0.9f), Surf.Metal, 0.3f);
                for (int i = 0; i < 4; i++) { KB(k, f, -0.56f + i * 0.14f, 1.55f, 0.485f, 0.07f, 0.16f, 0.02f, SBlack, Surf.Metal, 0f); KB(k, f, -0.56f + i * 0.14f, 1.63f, 0.47f, 0.03f, 0.06f, 0.03f, i < lv - 1 ? SRed : SSteel, Surf.Plaster, 0f); }
                KC(k, f, -0.35f, 0.85f, 0.5f, 0.06f, 0.5f, SBlack, Surf.Plaster, 0f, 8);
            }
            if (lv >= 5)
                foreach (var sx in new[] { -0.14f, 0.12f })
                {
                    // 꼭대기 방전 구슬
                    KC(k, f, sx - 0.36f, 1.9f, 0.52f, 0.05f, 0.22f, SBrass, Surf.Metal, 0.1f, 8);
                    KS(k, f, sx - 0.36f, 2.16f, 0.52f, Vector3.one * 0.12f, new Color(0.7f, 0.95f, 1f), Surf.Plaster, 7, 0f, 0f);
                }
        }

        static void Kitchen(PropKit k, MeshBatch cols, int lv, Frame f)
        {
            var cab = new Color(0.55f, 0.66f, 0.62f);
            var white = new Color(0.86f, 0.85f, 0.8f);
            // 조리대: 문짝 셋, 상판, 화덕과 오븐
            KB(k, f, 0, 0.06f, 0.12f, 1.9f, 0.8f, 0.66f, cab, Surf.Wood, 0.6f);
            KB(k, f, 0, 0, 0.15f, 1.84f, 0.06f, 0.58f, SBlack, Surf.Wood);
            KB(k, f, 0, 0.86f, 0.1f, 1.94f, 0.05f, 0.74f, new Color(0.62f, 0.6f, 0.57f), Surf.Concrete, 0.3f);
            Col(cols, f, 0, 0, 0.1f, 1.9f, 0.92f, 0.7f);
            foreach (var x in new[] { -0.72f, 0.3f, 0.72f })
            {
                KB(k, f, x, 0.12f, -0.218f, 0.38f, 0.68f, 0.018f, Shade(cab, 1.12f), Surf.Wood, 0.6f);
                KB(k, f, x + 0.13f, 0.62f, -0.236f, 0.02f, 0.1f, 0.02f, SBrass, Surf.Metal, 0f);
            }
            KB(k, f, -0.22f, 0.06f, -0.222f, 0.58f, 0.78f, 0.02f, SBlack, Surf.Metal, 0.3f);
            KB(k, f, -0.22f, 0.2f, -0.236f, 0.42f, 0.28f, 0.01f, new Color(1f, 0.55f, 0.2f), Surf.Plaster, 0f);
            Rod(k, f, -0.22f, 0.58f, -0.26f, 0.46f, 0.025f, SSteel, Surf.Metal);
            for (int i = 0; i < 4; i++) Disc(k, f, -0.42f + i * 0.13f, 0.74f, -0.24f, 0.055f, 0.03f, SSteel, Surf.Metal, 10);
            foreach (var x in new[] { -0.36f, -0.08f }) KC(k, f, x, 0.91f, 0.08f, 0.24f, 0.012f, SBlack, Surf.Metal, 0f, 14);
            // 김 오르는 냄비와 프라이팬
            KC(k, f, -0.36f, 0.922f, 0.08f, 0.26f, 0.2f, SSteel, Surf.Metal, 0.2f, 16, new Color(0.8f, 0.5f, 0.25f));
            foreach (var sx in new[] { -0.15f, 0.15f }) KB(k, f, -0.36f + sx, 1.06f, 0.08f, 0.06f, 0.02f, 0.08f, SBlack, Surf.Metal, 0f);
            KC(k, f, -0.08f, 0.922f, 0.08f, 0.24f, 0.04f, SBlack, Surf.Metal, 0f, 16);
            KB(k, f, -0.08f, 0.94f, -0.14f, 0.03f, 0.02f, 0.22f, SBlack, Surf.Metal, 0f);
            // 도마와 채소, 칼
            KB(k, f, 0.4f, 0.91f, 0f, 0.36f, 0.025f, 0.24f, new Color(0.72f, 0.54f, 0.34f), Surf.Wood, 0.5f, 8f);
            for (int i = 0; i < 3; i++) KS(k, f, 0.32f + i * 0.07f, 0.96f, 0.03f, new Vector3(0.07f, 0.06f, 0.07f), i == 1 ? new Color(0.85f, 0.35f, 0.2f) : new Color(0.4f, 0.62f, 0.3f), Surf.Leaf, 50 + i, 0.2f);
            KB(k, f, 0.5f, 0.935f, -0.05f, 0.02f, 0.012f, 0.2f, SSteel, Surf.Metal, 0f, 30f);
            if (lv >= 2)
            {
                // 개수대와 수도
                KB(k, f, 0.76f, 0.905f, 0.1f, 0.3f, 0.012f, 0.38f, SSteel, Surf.Metal, 0.2f);
                KB(k, f, 0.76f, 0.916f, 0.08f, 0.24f, 0.003f, 0.28f, Shade(SSteel, 0.45f), Surf.Metal, 0.2f);
                KC(k, f, 0.76f, 0.91f, 0.32f, 0.03f, 0.26f, SSteel, Surf.Metal, 0f, 8);
                KB(k, f, 0.76f, 1.15f, 0.24f, 0.03f, 0.03f, 0.18f, SSteel, Surf.Metal, 0f);
            }
            if (lv >= 3)
            {
                // 벽 선반: 접시와 통조림·양념병
                KB(k, f, 0.2f, 1.5f, 0.42f, 1.4f, 0.03f, 0.22f, SWood, Surf.Wood);
                for (int i = 0; i < 4; i++) Disc(k, f, -0.36f + i * 0.14f, 1.62f, 0.48f, 0.18f, 0.015f, i % 2 == 0 ? white : new Color(0.55f, 0.68f, 0.8f), Surf.Plaster, 14);
                for (int i = 0; i < 4; i++) KC(k, f, 0.3f + i * 0.12f, 1.53f, 0.42f, 0.085f, 0.12f, i % 2 == 0 ? SRed : new Color(0.75f, 0.6f, 0.25f), Surf.Metal, 0f, 10, SSteel);
                Bottle(k, f, 0.8f, 1.53f, 0.42f, 0.08f, 0.22f, new Color(0.3f, 0.42f, 0.22f));
            }
            if (lv >= 4)
            {
                // 화덕 위 환풍 덮개
                k.Cyl(f.P(-0.22f, 1.72f, 0.2f), f.Rot * Quaternion.Euler(0, 45f, 0), 0.24f, 0.44f, 0.16f, 4, SSteel, Surf.Metal, 0.3f, null, true);
                KB(k, f, -0.22f, 1.84f, 0.25f, 0.22f, 0.5f, 0.22f, Shade(SSteel, 0.9f), Surf.Metal, 0.3f);
            }
            if (lv >= 5)
            {
                // 걸어 둔 구리 냄비 셋과 정찬 접시
                Rod(k, f, 0.45f, 1.42f, 0.34f, 0.9f, 0.02f, SBlack, Surf.Metal, 6);
                for (int i = 0; i < 3; i++) { KB(k, f, 0.15f + i * 0.3f, 1.25f, 0.34f, 0.02f, 0.17f, 0.015f, SBlack, Surf.Metal, 0f); Disc(k, f, 0.15f + i * 0.3f, 1.2f - i * 0.01f, 0.34f, 0.2f - i * 0.03f, 0.05f, new Color(0.78f, 0.42f, 0.24f), Surf.Metal, 16); }
                KC(k, f, 0.1f, 0.91f, -0.12f, 0.24f, 0.012f, white, Surf.Plaster, 0f, 16);
                KS(k, f, 0.1f, 0.95f, -0.12f, new Vector3(0.15f, 0.08f, 0.13f), new Color(0.6f, 0.34f, 0.18f), Surf.Bark, 57, 0.2f, 0.08f);
            }
        }

        static void Garden(PropKit k, MeshBatch cols, int lv, Frame f, System.Random rng)
        {
            var plank = new Color(0.5f, 0.36f, 0.23f);
            var soil = new Color(0.27f, 0.19f, 0.13f);
            for (int b = 0; b < 2; b++)
            {
                float cx = (b - 0.5f) * 0.92f;
                // 판자 두 단으로 짠 텃밭 상자와 모서리 기둥
                for (int r = 0; r < 2; r++)
                {
                    var c = Vary(rng, plank, 0.1f);
                    foreach (var sz in new[] { -0.48f, 0.48f }) KB(k, f, cx, r * 0.2f, sz, 0.82f, 0.19f, 0.04f, c, Surf.Wood);
                    foreach (var sx in new[] { -0.39f, 0.39f }) KB(k, f, cx + sx, r * 0.2f, 0, 0.04f, 0.19f, 0.92f, Shade(c, 0.9f), Surf.Wood);
                }
                foreach (var sx in new[] { -0.4f, 0.4f }) foreach (var sz in new[] { -0.49f, 0.49f }) KB(k, f, cx + sx, 0, sz, 0.06f, 0.43f, 0.06f, Shade(plank, 0.7f), Surf.Wood);
                KB(k, f, cx, 0.02f, 0, 0.76f, 0.34f, 0.92f, soil, Surf.Dirt, 0.6f);
                Col(cols, f, cx, 0, 0, 0.8f, 0.42f, 1.0f);
                for (int i = 0; i < 3; i++) KB(k, f, cx - 0.25f + i * 0.25f, 0.35f, 0, 0.12f, 0.03f, 0.86f, Shade(soil, 1.25f), Surf.Dirt, 0.6f);
                // 심은 것: 왼쪽은 채소, 오른쪽은 약초와 과일 (2·3단계부터)
                for (int i = 0; i < 3; i++)
                    for (int j = 0; j < 4; j++)
                    {
                        float x = cx - 0.25f + i * 0.25f, z = -0.33f + j * 0.22f;
                        int seed = b * 100 + i * 10 + j;
                        if (b == 0)
                        {
                            KS(k, f, x, 0.44f, z, new Vector3(0.18f, 0.13f, 0.18f), Vary(rng, new Color(0.38f, 0.62f, 0.28f), 0.12f), Surf.Leaf, seed, 0.3f, 0.14f);
                            KS(k, f, x, 0.49f, z, new Vector3(0.09f, 0.09f, 0.09f), new Color(0.6f, 0.78f, 0.42f), Surf.Leaf, seed + 1, 0.2f, 0.1f);
                        }
                        else if (lv >= 3 && i == 2)
                        {
                            KS(k, f, x, 0.52f, z, new Vector3(0.2f, 0.3f, 0.2f), Vary(rng, new Color(0.25f, 0.48f, 0.24f), 0.1f), Surf.Leaf, seed, 0.3f, 0.12f);
                            for (int q = 0; q < 3; q++) KS(k, f, x + Mathf.Cos(q * 2.1f + j) * 0.09f, 0.5f + q * 0.05f, z + Mathf.Sin(q * 2.1f + j) * 0.09f, Vector3.one * 0.05f, new Color(0.88f, 0.25f, 0.2f), Surf.Plaster, q, 0f, 0f);
                        }
                        else if (lv >= 2)
                        {
                            KS(k, f, x, 0.46f, z, new Vector3(0.12f, 0.2f, 0.12f), Vary(rng, new Color(0.45f, 0.6f, 0.45f), 0.1f), Surf.Leaf, seed, 0.2f, 0.16f);
                            KS(k, f, x, 0.57f, z, Vector3.one * 0.05f, new Color(0.7f, 0.55f, 0.85f), Surf.Leaf, seed + 1, 0f, 0.05f);
                        }
                        else if ((i + j) % 2 == 0) KS(k, f, x, 0.4f, z, new Vector3(0.06f, 0.08f, 0.06f), new Color(0.5f, 0.75f, 0.35f), Surf.Leaf, seed, 0f, 0.1f);
                    }
            }
            // 물뿌리개
            KC(k, f, 0, 0, -0.62f, 0.2f, 0.2f, new Color(0.35f, 0.55f, 0.6f), Surf.Metal, 0.2f, 12);
            KB(k, f, 0.15f, 0.12f, -0.62f, 0.2f, 0.025f, 0.025f, new Color(0.35f, 0.55f, 0.6f), Surf.Metal, 0f, 0f, 35f);
            KB(k, f, -0.12f, 0.06f, -0.62f, 0.02f, 0.15f, 0.03f, new Color(0.3f, 0.48f, 0.52f), Surf.Metal, 0f);
            if (lv >= 4)
            {
                // 재배등 틀: 기둥 둘과 분홍빛 등 막대
                foreach (var sx in new[] { -0.95f, 0.95f }) KB(k, f, sx, 0, 0.45f, 0.05f, 1.75f, 0.05f, SSteel, Surf.Metal, 0.3f);
                Rod(k, f, 0, 1.75f, 0.45f, 1.95f, 0.04f, SSteel, Surf.Metal);
                foreach (var sx in new[] { -0.46f, 0.46f })
                {
                    KB(k, f, sx, 1.68f, 0.2f, 0.7f, 0.05f, 0.16f, new Color(0.25f, 0.26f, 0.28f), Surf.Metal, 0.2f);
                    KB(k, f, sx, 1.665f, 0.2f, 0.64f, 0.015f, 0.11f, new Color(1f, 0.62f, 0.9f), Surf.Plaster, 0f);
                    KB(k, f, sx, 1.73f, 0.33f, 0.03f, 0.03f, 0.26f, SSteel, Surf.Metal, 0f);
                }
            }
            if (lv >= 5)
                // 되살린 향신료: 화분 셋
                for (int i = 0; i < 3; i++)
                {
                    float x = -0.35f + i * 0.35f;
                    k.Cyl(f.P(x, 0.09f, 0.6f), f.Rot, 0.18f, 0.07f, 0.1f, 10, new Color(0.68f, 0.38f, 0.25f), Surf.Plaster, 0.2f, soil);
                    KC(k, f, x, 0.18f, 0.6f, 0.02f, 0.5f, new Color(0.35f, 0.5f, 0.25f), Surf.Bark, 0f, 6);
                    KS(k, f, x, 0.72f, 0.6f, new Vector3(0.24f, 0.26f, 0.2f), new Color(0.95f, 0.66f, 0.2f), Surf.Leaf, 90 + i, 0.2f, 0.16f);
                }
        }

        static void Exchange(PropKit k, MeshBatch cols, int lv, Frame f)
        {
            // 계산대: 판벽 앞면, 두툼한 상판
            KB(k, f, 0, 0.05f, 0, 1.8f, 0.92f, 0.56f, SWood, Surf.Wood);
            KB(k, f, 0, 0, 0, 1.84f, 0.08f, 0.6f, Shade(SWood, 0.6f), Surf.Wood);
            KB(k, f, 0, 0.97f, 0, 1.92f, 0.06f, 0.68f, new Color(0.32f, 0.22f, 0.15f), Surf.Wood, 0.8f);
            Col(cols, f, 0, 0, 0, 1.85f, 1.03f, 0.65f);
            for (int i = 0; i < 4; i++)
            {
                KB(k, f, -0.66f + i * 0.44f, 0.18f, -0.285f, 0.36f, 0.66f, 0.016f, Shade(SWood, 1.15f), Surf.Wood, 0.7f);
                KB(k, f, -0.66f + i * 0.44f, 0.26f, -0.294f, 0.24f, 0.5f, 0.012f, Shade(SWood, 0.85f), Surf.Wood, 0.7f);
            }
            // 저울: 기둥, 가로대, 접시 둘
            KC(k, f, -0.5f, 1.03f, 0, 0.2f, 0.03f, SBrass, Surf.Metal, 0.1f, 14);
            KC(k, f, -0.5f, 1.06f, 0, 0.045f, 0.38f, SBrass, Surf.Metal, 0f, 8);
            KB(k, f, -0.5f, 1.39f, 0, 0.44f, 0.028f, 0.028f, SBrass, Surf.Metal, 0f, 0f, 6f);
            foreach (var sx in new[] { -1f, 1f })
            {
                float py = 1.16f + sx * 0.02f;
                KC(k, f, -0.5f + sx * 0.21f, py, 0, 0.016f, 0.24f, SBrass, Surf.Metal, 0f, 4);
                k.Cyl(f.P(-0.5f + sx * 0.21f, py, 0), f.Rot, 0.03f, 0.04f, 0.08f, 12, Shade(SBrass, 1.1f), Surf.Metal, 0f);
            }
            // 동전 더미와 장부
            for (int i = 0; i < 2 + lv; i++) KC(k, f, 0.0f + (i % 4) * 0.075f, 1.03f, 0.08f - (i / 4) * 0.08f, 0.06f, 0.02f + (i * 7 % 5) * 0.018f, i % 3 == 2 ? new Color(0.78f, 0.8f, 0.82f) : new Color(0.92f, 0.76f, 0.32f), Surf.Metal, 0f, 12);
            KB(k, f, 0.1f, 1.03f, -0.18f, 0.32f, 0.02f, 0.22f, new Color(0.3f, 0.16f, 0.14f), Surf.Plaster, 0.2f, -8f);
            KB(k, f, 0.1f, 1.05f, -0.18f, 0.29f, 0.01f, 0.19f, SPaper, Surf.Plaster, 0f, -8f);
            for (int i = 0; i < 4; i++) KB(k, f, 0.1f, 1.06f, -0.24f + i * 0.04f, 0.22f, 0.001f, 0.006f, new Color(0.35f, 0.32f, 0.35f), Surf.Plaster, 0f, -8f);
            if (lv >= 2)
            {
                // 금전 등록기
                KB(k, f, 0.62f, 1.03f, 0.04f, 0.38f, 0.14f, 0.36f, new Color(0.45f, 0.18f, 0.16f), Surf.Metal, 0.2f);
                KB(k, f, 0.62f, 1.17f, 0.13f, 0.34f, 0.2f, 0.16f, new Color(0.45f, 0.18f, 0.16f), Surf.Metal, 0.2f);
                KB(k, f, 0.62f, 1.28f, 0.046f, 0.26f, 0.07f, 0.01f, new Color(0.1f, 0.14f, 0.1f), Surf.Plaster, 0f);
                KB(k, f, 0.66f, 1.3f, 0.04f, 0.14f, 0.03f, 0.004f, new Color(0.5f, 1f, 0.6f), Surf.Plaster, 0f);
                for (int i = 0; i < 9; i++) KB(k, f, 0.53f + (i % 3) * 0.09f, 1.17f, -0.1f + (i / 3) * 0.06f, 0.05f, 0.025f, 0.035f, SPaper, Surf.Plaster, 0f);
                KB(k, f, 0.62f, 1.08f, -0.145f, 0.1f, 0.02f, 0.02f, SBrass, Surf.Metal, 0f);
            }
            if (lv >= 3)
            {
                // 뒤 시세판
                KB(k, f, 0, 1.35f, 0.56f, 1.5f, 0.75f, 0.04f, new Color(0.14f, 0.22f, 0.19f), Surf.Plaster, 0.4f);
                foreach (var y in new[] { 1.33f, 2.08f }) KB(k, f, 0, y, 0.55f, 1.58f, 0.05f, 0.06f, SWood, Surf.Wood);
                foreach (var sx in new[] { -0.77f, 0.77f }) KB(k, f, sx, 1.35f, 0.55f, 0.05f, 0.75f, 0.06f, SWood, Surf.Wood);
                for (int i = 0; i < 4; i++)
                {
                    KB(k, f, -0.42f, 1.92f - i * 0.15f, 0.535f, 0.42f - (i % 2) * 0.1f, 0.025f, 0.004f, SPaper, Surf.Plaster, 0f);
                    KB(k, f, 0.42f, 1.92f - i * 0.15f, 0.535f, 0.2f + (i % 3) * 0.05f, 0.025f, 0.004f, i % 2 == 0 ? new Color(0.5f, 0.9f, 0.55f) : new Color(1f, 0.6f, 0.5f), Surf.Plaster, 0f);
                }
            }
            if (lv >= 4)
            {
                // 줄무늬 차양
                for (int i = 0; i < 8; i++)
                {
                    var t = f; t.Origin = f.P(-0.84f + i * 0.24f, 2.18f, 0.3f); t.Rot = f.Rot * Quaternion.Euler(-24f, 0, 0);
                    KB(k, t, 0, 0, 0, 0.24f, 0.02f, 0.66f, i % 2 == 0 ? SRed : SPaper, Surf.Plaster, 0.4f);
                }
            }
            if (lv >= 5)
            {
                // 금괴 더미
                for (int i = 0; i < 6; i++)
                    KB(k, f, -0.14f + (i < 3 ? i : i < 5 ? i - 2.5f : 1f) * 0.1f, 1.03f + (i < 3 ? 0 : i < 5 ? 0.05f : 0.1f), 0.24f, 0.09f, 0.048f, 0.16f, new Color(0.98f, 0.8f, 0.3f), Surf.Metal, 0f);
            }
        }

        static void Tailor(PropKit k, MeshBatch cols, int lv, Frame f, System.Random rng)
        {
            Desk(k, f, -0.3f, 0, 1.2f, 0.7f, 0.8f, SWood);
            Col(cols, f, -0.3f, 0, 0, 1.2f, 0.8f, 0.7f);
            // 재봉틀: 받침, 기둥, 팔, 머리, 손바퀴, 실패, 금빛 띠
            KB(k, f, -0.45f, 0.8f, 0, 0.44f, 0.04f, 0.2f, SBlack, Surf.Metal, 0.2f);
            KB(k, f, -0.29f, 0.84f, 0, 0.09f, 0.2f, 0.1f, SBlack, Surf.Metal, 0.2f);
            KB(k, f, -0.44f, 1.02f, 0, 0.4f, 0.09f, 0.1f, SBlack, Surf.Metal, 0.2f);
            KB(k, f, -0.61f, 0.9f, 0, 0.08f, 0.16f, 0.09f, SBlack, Surf.Metal, 0.2f);
            KC(k, f, -0.61f, 0.84f, 0, 0.012f, 0.08f, SSteel, Surf.Metal, 0f, 5);
            Rod(k, f, -0.215f, 1.06f, 0, 0.03f, 0.16f, SBrass, Surf.Metal, 14);
            KB(k, f, -0.44f, 1.05f, -0.052f, 0.28f, 0.012f, 0.004f, SBrass, Surf.Metal, 0f);
            KC(k, f, -0.4f, 1.11f, 0, 0.05f, 0.07f, SRed, Surf.Plaster, 0f, 10);
            // 박던 천과 가위
            KB(k, f, -0.62f, 0.84f, -0.08f, 0.32f, 0.008f, 0.4f, new Color(0.45f, 0.5f, 0.72f), Surf.Plaster, 0.3f, 10f);
            KB(k, f, -0.62f, 0.5f, -0.355f, 0.3f, 0.33f, 0.012f, new Color(0.42f, 0.47f, 0.68f), Surf.Plaster, 0.3f);
            foreach (var a in new[] { -14f, 14f }) KB(k, f, 0.08f, 0.8f, -0.12f, 0.018f, 0.01f, 0.2f, SSteel, Surf.Metal, 0f, a);
            // 발판
            KB(k, f, -0.45f, 0.08f, -0.1f, 0.34f, 0.03f, 0.24f, SBlack, Surf.Metal, 0.2f);
            // 옷본 인형: 받침, 몸통, 줄자
            KC(k, f, 0.7f, 0, 0, 0.32f, 0.04f, Shade(SWood, 0.6f), Surf.Wood, 0.6f, 14);
            KC(k, f, 0.7f, 0.04f, 0, 0.04f, 0.8f, Shade(SWood, 0.8f), Surf.Wood, 0.4f, 8);
            var dress = new Color(0.78f, 0.45f, 0.55f);
            KS(k, f, 0.7f, 1.28f, 0, new Vector3(0.36f, 0.34f, 0.26f), dress, Surf.Plaster, 61, 0.3f, 0.02f);
            KS(k, f, 0.7f, 1.07f, 0, new Vector3(0.27f, 0.3f, 0.21f), dress, Surf.Plaster, 62, 0.3f, 0.02f);
            k.Cyl(f.P(0.7f, 0.83f, 0), f.Rot, 0.4f, 0.27f, 0.12f, 14, Shade(dress, 0.9f), Surf.Plaster, 0.3f);
            KC(k, f, 0.7f, 1.42f, 0, 0.09f, 0.08f, new Color(0.88f, 0.8f, 0.7f), Surf.Plaster, 0.2f, 10);
            KB(k, f, 0.6f, 0.95f, -0.15f, 0.025f, 0.45f, 0.006f, new Color(0.95f, 0.85f, 0.35f), Surf.Plaster, 0f);
            Col(cols, f, 0.7f, 0, 0, 0.4f, 1.45f, 0.4f);
            if (lv >= 2)
                // 천 두루마리 꽂이
                for (int i = 0; i < 3 + lv; i++)
                {
                    Color[] cc = { new Color(0.65f, 0.28f, 0.26f), new Color(0.3f, 0.42f, 0.6f), new Color(0.42f, 0.5f, 0.32f), new Color(0.85f, 0.8f, 0.68f), new Color(0.5f, 0.35f, 0.5f) };
                    float x = -0.82f + (i % 5) * 0.14f, z = 0.44f + (i / 5) * 0.13f;
                    KC(k, f, x, 0.02f, z, 0.12f, 0.85f + (float)rng.NextDouble() * 0.3f, cc[i % 5], Surf.Plaster, 0.3f, 10, SPaper);
                }
            if (lv >= 3)
            {
                // 벽 실패판
                KB(k, f, -0.35f, 1.4f, 0.56f, 0.9f, 0.55f, 0.03f, Shade(SWood, 0.85f), Surf.Wood, 0.6f);
                for (int i = 0; i < 18; i++) k.Cyl(f.P(-0.71f + (i % 6) * 0.145f, 1.51f + (i / 6) * 0.17f, 0.52f), f.Rot, 0.09f, 0.03f, 0.03f, 8, Color.HSVToRGB(i / 18f, 0.55f, 0.8f), Surf.Plaster, 0f, SPaper);
            }
            if (lv >= 4)
            {
                // 다 만든 배낭
                KB(k, f, 0.12f, 0.8f, 0.14f, 0.26f, 0.32f, 0.16f, new Color(0.36f, 0.4f, 0.27f), Surf.Plaster, 0.3f, 8f);
                KB(k, f, 0.12f, 0.84f, 0.04f, 0.18f, 0.14f, 0.05f, new Color(0.32f, 0.36f, 0.24f), Surf.Plaster, 0.3f, 8f);
                KB(k, f, 0.12f, 1.03f, 0.05f, 0.24f, 0.04f, 0.02f, SBrass, Surf.Plaster, 0f, 8f);
            }
            if (lv >= 5)
            {
                // 옷본 인형에 걸친 방탄복
                var vest = new Color(0.28f, 0.33f, 0.26f);
                KB(k, f, 0.7f, 1.05f, -0.14f, 0.32f, 0.36f, 0.05f, vest, Surf.Plaster, 0.3f);
                KB(k, f, 0.7f, 1.05f, 0.14f, 0.32f, 0.36f, 0.05f, vest, Surf.Plaster, 0.3f);
                for (int i = 0; i < 3; i++) KB(k, f, 0.6f + i * 0.1f, 1.07f, -0.18f, 0.085f, 0.13f, 0.04f, Shade(vest, 1.25f), Surf.Plaster, 0.2f);
                foreach (var sx in new[] { -0.11f, 0.11f }) KB(k, f, 0.7f + sx, 1.4f, 0, 0.06f, 0.03f, 0.3f, Shade(vest, 0.8f), Surf.Plaster, 0.2f);
            }
        }

        static void Lab(PropKit k, MeshBatch cols, int lv, Frame f)
        {
            var body = new Color(0.74f, 0.78f, 0.8f);
            KB(k, f, 0, 0.06f, 0.07f, 1.8f, 0.8f, 0.66f, body, Surf.Metal, 0.5f);
            KB(k, f, 0, 0, 0.1f, 1.74f, 0.06f, 0.58f, SBlack, Surf.Metal);
            KB(k, f, 0, 0.86f, 0.05f, 1.86f, 0.05f, 0.74f, new Color(0.2f, 0.22f, 0.24f), Surf.Concrete, 0.3f);
            Col(cols, f, 0, 0, 0.05f, 1.8f, 0.92f, 0.7f);
            for (int i = 0; i < 4; i++)
                for (int r = 0; r < 2; r++)
                {
                    KB(k, f, -0.66f + i * 0.44f, 0.12f + r * 0.38f, -0.268f, 0.4f, 0.34f, 0.016f, Shade(body, 1.08f), Surf.Metal, 0.4f);
                    KB(k, f, -0.66f + i * 0.44f, 0.36f + r * 0.38f, -0.284f, 0.14f, 0.02f, 0.02f, SSteel, Surf.Metal, 0f);
                }
            // 플라스크: 넓은 밑, 목, 담긴 약 색
            Color[] liq = { new Color(0.35f, 0.9f, 0.45f), new Color(0.4f, 0.65f, 1f), new Color(1f, 0.55f, 0.3f), new Color(0.9f, 0.45f, 0.9f) };
            for (int i = 0; i < 3; i++)
            {
                float x = -0.74f + i * 0.2f, z = -0.05f + (i % 2) * 0.12f;
                k.Cyl(f.P(x, 0.985f, z), f.Rot, 0.15f, 0.08f, 0.03f, 12, liq[i], Surf.Plaster, 0f);
                KC(k, f, x, 1.06f, z, 0.045f, 0.09f, new Color(0.85f, 0.93f, 0.96f), Surf.Plaster, 0f, 8);
                KC(k, f, x, 1.14f, z, 0.06f, 0.012f, new Color(0.9f, 0.96f, 0.98f), Surf.Plaster, 0f, 8);
            }
            // 시험관 꽂이
            KB(k, f, 0.0f, 0.91f, -0.12f, 0.34f, 0.02f, 0.09f, SWood, Surf.Wood, 0.3f);
            KB(k, f, 0.0f, 1.01f, -0.12f, 0.34f, 0.015f, 0.09f, SWood, Surf.Wood, 0.3f);
            foreach (var sx in new[] { -0.16f, 0.16f }) KB(k, f, sx, 0.91f, -0.12f, 0.02f, 0.11f, 0.09f, SWood, Surf.Wood, 0.3f);
            for (int i = 0; i < 5; i++) { KC(k, f, -0.11f + i * 0.055f, 0.93f, -0.12f, 0.028f, 0.1f, liq[(i + 1) % 4], Surf.Plaster, 0f, 8); KC(k, f, -0.11f + i * 0.055f, 1.03f, -0.12f, 0.028f, 0.05f, new Color(0.88f, 0.94f, 0.96f), Surf.Plaster, 0f, 8); }
            if (lv >= 2)
            {
                // 현미경
                KB(k, f, 0.4f, 0.91f, 0.02f, 0.16f, 0.025f, 0.22f, SBlack, Surf.Metal, 0f);
                KB(k, f, 0.4f, 0.93f, 0.1f, 0.05f, 0.24f, 0.04f, SPaper, Surf.Metal, 0f);
                KB(k, f, 0.4f, 1.03f, 0.0f, 0.13f, 0.015f, 0.13f, SBlack, Surf.Metal, 0f);
                k.Cyl(f.P(0.4f, 1.19f, 0.0f), f.Rot * Quaternion.Euler(-28f, 0, 0), 0.24f, 0.025f, 0.03f, 10, SPaper, Surf.Metal, 0f, SBlack);
            }
            if (lv >= 3)
            {
                // 증류 장치: 버너 위 둥근 병, 대, 이어진 관, 받는 병
                KC(k, f, 0.68f, 0.91f, 0.1f, 0.08f, 0.09f, SBrass, Surf.Metal, 0f, 10);
                KS(k, f, 0.68f, 1.03f, 0.1f, new Vector3(0.04f, 0.09f, 0.04f), new Color(1f, 0.6f, 0.2f), Surf.Plaster, 71, 0f, 0f);
                KS(k, f, 0.68f, 1.17f, 0.1f, Vector3.one * 0.17f, liq[3], Surf.Plaster, 72, 0f, 0f);
                KC(k, f, 0.68f, 1.24f, 0.1f, 0.04f, 0.14f, new Color(0.88f, 0.94f, 0.96f), Surf.Plaster, 0f, 8);
                KB(k, f, 0.58f, 1.31f, 0.1f, 0.24f, 0.025f, 0.025f, new Color(0.88f, 0.94f, 0.96f), Surf.Plaster, 0f, 0f, 18f);
                KC(k, f, 0.8f, 0.91f, 0.18f, 0.02f, 0.5f, SSteel, Surf.Metal, 0f, 6);
                KB(k, f, 0.74f, 1.2f, 0.14f, 0.14f, 0.015f, 0.015f, SSteel, Surf.Metal, 0f, 30f);
            }
            if (lv >= 4)
            {
                // 벽 약장: 칸마다 병
                KB(k, f, -0.35f, 1.35f, 0.52f, 1.0f, 0.62f, 0.03f, Shade(body, 0.7f), Surf.Metal, 0.3f);
                foreach (var sx in new[] { -0.84f, 0.14f }) KB(k, f, sx, 1.35f, 0.43f, 0.025f, 0.62f, 0.2f, body, Surf.Metal, 0.3f);
                for (int r = 0; r < 3; r++)
                {
                    KB(k, f, -0.35f, 1.35f + r * 0.3f, 0.43f, 1.0f, 0.02f, 0.2f, body, Surf.Metal, 0.3f);
                    if (r < 2) for (int i = 0; i < 6; i++) Bottle(k, f, -0.74f + i * 0.155f, 1.37f + r * 0.3f, 0.43f, 0.09f, 0.16f + (i * 3 % 4) * 0.025f, i % 2 == 0 ? new Color(0.52f, 0.3f, 0.15f) : liq[(i + r) % 4]);
                }
            }
            if (lv >= 5)
            {
                // 배양 통
                KC(k, f, 0.62f, 1.55f, 0.42f, 0.3f, 0.06f, SSteel, Surf.Metal, 0.2f, 14);
                KC(k, f, 0.62f, 1.61f, 0.42f, 0.24f, 0.42f, new Color(0.45f, 1f, 0.75f), Surf.Plaster, 0f, 14);
                KC(k, f, 0.62f, 2.03f, 0.42f, 0.3f, 0.06f, SSteel, Surf.Metal, 0.2f, 14);
                KB(k, f, 0.62f, 1.5f, 0.45f, 0.4f, 0.04f, 0.3f, body, Surf.Metal, 0.3f);
                for (int i = 0; i < 4; i++) KS(k, f, 0.62f + Mathf.Cos(i * 1.9f) * 0.09f, 1.68f + i * 0.08f, 0.42f - 0.09f, Vector3.one * 0.03f, Color.white, Surf.Plaster, i, 0f, 0f);
            }
        }

        static void Study(PropKit k, MeshBatch cols, int lv, Frame f, System.Random rng)
        {
            var dark = Shade(SWood, 0.75f);
            Desk(k, f, 0, -0.1f, 1.5f, 0.7f, 0.8f, dark);
            KB(k, f, 0.48f, 0.12f, -0.1f, 0.42f, 0.56f, 0.6f, dark, Surf.Wood, 0.7f);
            for (int i = 0; i < 3; i++) { KB(k, f, 0.48f, 0.15f + i * 0.18f, -0.407f, 0.36f, 0.15f, 0.014f, Shade(dark, 1.25f), Surf.Wood, 0.6f); KB(k, f, 0.48f, 0.22f + i * 0.18f, -0.42f, 0.08f, 0.018f, 0.018f, SBrass, Surf.Metal, 0f); }
            Col(cols, f, 0, 0, -0.1f, 1.5f, 0.8f, 0.7f);
            // 칠판: 나무 틀, 분필 글씨, 받침 턱
            KB(k, f, 0, 1.05f, 0.42f, 1.7f, 0.95f, 0.03f, new Color(0.15f, 0.26f, 0.21f), Surf.Plaster, 0.5f);
            foreach (var y in new[] { 1.02f, 1.98f }) KB(k, f, 0, y, 0.41f, 1.8f, 0.05f, 0.06f, SWood, Surf.Wood);
            foreach (var sx in new[] { -0.875f, 0.875f }) KB(k, f, sx, 1.02f, 0.41f, 0.05f, 1.0f, 0.06f, SWood, Surf.Wood);
            foreach (var sx in new[] { -0.8f, 0.8f }) KB(k, f, sx, 0, 0.42f, 0.05f, 1.02f, 0.05f, SWood, Surf.Wood);
            for (int i = 0; i < 5; i++) KB(k, f, -0.42f + (i % 2) * 0.03f, 1.82f - i * 0.12f, 0.402f, 0.55f - (i * 5 % 3) * 0.12f, 0.014f, 0.003f, SPaper, Surf.Plaster, 0f);
            Disc(k, f, 0.42f, 1.6f, 0.402f, 0.4f, 0.003f, SPaper, Surf.Plaster, 20);
            Disc(k, f, 0.42f, 1.6f, 0.4f, 0.375f, 0.003f, new Color(0.15f, 0.26f, 0.21f), Surf.Plaster, 20);
            KB(k, f, 0.42f, 1.42f, 0.398f, 0.012f, 0.36f, 0.003f, new Color(1f, 0.8f, 0.5f), Surf.Plaster, 0f, 0f, 30f);
            // 펼친 책, 돋보기, 쌓은 책
            KB(k, f, -0.1f, 0.8f, -0.2f, 0.4f, 0.015f, 0.28f, new Color(0.35f, 0.18f, 0.14f), Surf.Plaster, 0.2f, 6f);
            foreach (var sx in new[] { -0.095f, 0.095f }) KB(k, f, -0.1f + sx, 0.815f, -0.2f, 0.18f, 0.018f, 0.25f, SPaper, Surf.Plaster, 0f, 6f);
            for (int i = 0; i < 5; i++) KB(k, f, -0.2f, 0.834f, -0.28f + i * 0.04f, 0.13f, 0.001f, 0.007f, new Color(0.3f, 0.28f, 0.32f), Surf.Plaster, 0f, 6f);
            KC(k, f, 0.2f, 0.81f, -0.24f, 0.11f, 0.012f, SBrass, Surf.Metal, 0f, 14, new Color(0.8f, 0.93f, 1f));
            KB(k, f, 0.27f, 0.805f, -0.32f, 0.02f, 0.015f, 0.13f, SBlack, Surf.Wood, 0f, -40f);
            for (int i = 0; i < 2 + lv; i++) KB(k, f, -0.55f, 0.8f + i * 0.045f, 0f, 0.24f - (i % 3) * 0.02f, 0.043f, 0.17f, new[] { new Color(0.55f, 0.2f, 0.18f), new Color(0.22f, 0.32f, 0.5f), new Color(0.32f, 0.42f, 0.27f) }[i % 3], Surf.Plaster, 0.15f, (i * 37 % 20) - 10f);
            if (lv >= 2)
            {
                // 초록 갓 책상 등
                KC(k, f, 0.55f, 0.8f, 0.08f, 0.15f, 0.02f, SBrass, Surf.Metal, 0f, 12);
                KC(k, f, 0.55f, 0.82f, 0.08f, 0.02f, 0.28f, SBrass, Surf.Metal, 0f, 8);
                KB(k, f, 0.55f, 1.09f, 0.04f, 0.32f, 0.08f, 0.13f, new Color(0.2f, 0.52f, 0.36f), Surf.Plaster, 0f);
                KB(k, f, 0.55f, 1.08f, 0.04f, 0.28f, 0.012f, 0.1f, SGlow, Surf.Plaster, 0f);
            }
            if (lv >= 3)
            {
                // 옆 책장
                KB(k, f, -0.98f, 0, 0.35f, 0.04f, 1.5f, 0.32f, dark, Surf.Wood);
                KB(k, f, -0.56f, 0, 0.35f, 0.04f, 0.98f, 0.1f, dark, Surf.Wood);
                for (int r = 0; r < 3; r++)
                {
                    KB(k, f, -0.77f, 0.06f + r * 0.32f, 0.35f, 0.42f, 0.03f, 0.3f, dark, Surf.Wood);
                    Books(k, f, rng, -0.95f, -0.6f, 0.09f + r * 0.32f, 0.36f, 0.2f, 0.25f);
                }
            }
            if (lv >= 4)
            {
                // 테이프 재생기
                KB(k, f, 0.36f, 0.8f, 0.1f, 0.18f, 0.2f, 0.12f, new Color(0.35f, 0.36f, 0.4f), Surf.Metal, 0.2f);
                foreach (var sy in new[] { 0.05f, 0.14f }) Disc(k, f, 0.36f, 0.8f + sy, 0.035f, 0.075f, 0.012f, SPaper, Surf.Plaster, 12);
            }
            if (lv >= 5)
            {
                // 떠 있는 옛 도시 지도: 청록 화면
                KB(k, f, -0.1f, 0.8f, 0.14f, 0.36f, 0.03f, 0.1f, SBlack, Surf.Metal, 0f);
                KB(k, f, -0.1f, 0.87f, 0.14f, 0.36f, 0.24f, 0.006f, new Color(0.3f, 0.75f, 0.8f), Surf.Plaster, 0f);
                for (int i = 0; i < 7; i++) KB(k, f, -0.25f + i * 0.05f, 0.88f, 0.134f, 0.03f, 0.05f + (i * 5 % 4) * 0.04f, 0.004f, new Color(0.8f, 1f, 1f), Surf.Plaster, 0f);
            }
        }
    }
}
