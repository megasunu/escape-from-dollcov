using Dollcov.Core.Items;
using Dollcov.Core.Progress;
using UnityEngine;

namespace Dollcov.Game
{
    /// <summary>
    /// 은신처 가구·유물·시설을 기본 도형 조합으로 만든다 (외부 그림 자료 없음).
    /// 모양은 가구 이름표와 이름에서 고르고, 모르는 가구는 주제 색의 상자로 둔다.
    /// 모든 모양은 바닥 가운데를 기준으로, 앞(fwd)이 문 쪽을 바라본다. 모양 좌표에서 -z 가 앞, +z 가 뒤.
    /// </summary>
    public static class HideoutProps
    {
        /// <summary>한 물건을 놓는 틀: 바닥 가운데, 앞 방향, 차지하는 너비(좌우)·깊이(앞뒤).</summary>
        public struct Frame
        {
            public Vector3 Origin;
            public Quaternion Rot;
            public float Width, Depth;

            public Vector3 P(float x, float y, float z) => Origin + Rot * new Vector3(x, y, z);
        }

        public static Frame MakeFrame(Vector3 center, Vector3 fwd, float sizeX, float sizeZ)
        {
            var f = new Frame { Origin = center };
            // 앞 방향이 x 축이면 너비와 깊이를 바꿔 쓴다
            bool alongX = Mathf.Abs(fwd.x) > Mathf.Abs(fwd.z);
            // 모양 안에서 +z 는 뒤쪽(벽 쪽), -z 는 앞쪽(바라보는 쪽)
            f.Rot = Quaternion.LookRotation(-fwd, Vector3.up);
            f.Width = alongX ? sizeZ : sizeX;
            f.Depth = alongX ? sizeX : sizeZ;
            return f;
        }

        static void B(MeshBatch b, Frame f, float x, float y, float z, float w, float h, float d, Color c, bool col = false)
            => b.Box(f.P(x, y + h * 0.5f, z), new Vector3(w, h, d), f.Rot, c, col);

        static void C(MeshBatch b, Frame f, float x, float y, float z, float dia, float h, Color c, bool col = false)
            => b.Cyl(f.P(x, y + h * 0.5f, z), new Vector3(dia, h, dia), f.Rot, c, col);

        static void S(MeshBatch b, Frame f, float x, float y, float z, float dia, Color c)
            => b.Ball(f.P(x, y, z), Vector3.one * dia, c);

        static Color Shade(Color c, float k) => new Color(Mathf.Clamp01(c.r * k), Mathf.Clamp01(c.g * k), Mathf.Clamp01(c.b * k));

        static bool Has(ItemDefinition d, params string[] words)
        {
            string id = d.Id ?? "", name = (d.Name ?? "") + (d.ShortName ?? "");
            foreach (var w in words) if (id.Contains(w) || name.Contains(w)) return true;
            return false;
        }

        public static Color ThemeColor(string theme)
        {
            switch (theme)
            {
                case "home": return new Color(0.69f, 0.5f, 0.31f);
                case "barracks": return new Color(0.42f, 0.44f, 0.27f);
                case "workshop": return new Color(0.5f, 0.48f, 0.45f);
                case "dollshop": return new Color(0.92f, 0.72f, 0.8f);
                case "cabin": return new Color(0.45f, 0.32f, 0.24f);
                case "garden": return new Color(0.35f, 0.6f, 0.32f);
                case "library": return new Color(0.42f, 0.28f, 0.2f);
                default: return new Color(0.6f, 0.55f, 0.5f);
            }
        }

        /// <summary>가구 하나. 충돌체는 바닥 상자 하나로 둔다.</summary>
        public static void Furniture(MeshBatch b, ItemDefinition d, Frame f)
        {
            var main = d.Color != 0 ? Mats.Hex(d.Color) : ThemeColor(d.Decor?.Theme);
            var accent = ThemeColor(d.Decor?.Theme);
            var dark = Shade(main, 0.6f);
            float w = f.Width - 0.12f, dp = f.Depth - 0.12f;
            float hw = w * 0.5f, hd = dp * 0.5f;

            if (Has(d, "rug", "깔개"))
            {
                B(b, f, 0, 0.005f, 0, w, 0.03f, dp, main);
                B(b, f, 0, 0.02f, 0, w * 0.7f, 0.02f, dp * 0.7f, Shade(main, 1.15f));
                return; // 밟고 지나간다
            }
            if (Has(d, "table", "crate", "bench", "식탁", "탁자", "작업대"))
            {
                bool crate = Has(d, "crate", "상자");
                if (crate)
                {
                    B(b, f, 0, 0, 0, w * 0.9f, 0.55f, dp * 0.9f, main, true);
                    B(b, f, 0, 0.18f, -hd * 0.9f - 0.005f, w * 0.7f, 0.06f, 0.01f, Shade(main, 1.3f));
                    return;
                }
                float h = Has(d, "bench", "작업대") ? 0.9f : 0.76f;
                B(b, f, 0, h - 0.07f, 0, w, 0.07f, dp, main, false);
                foreach (var sx in new[] { -1f, 1f })
                    foreach (var sz in new[] { -1f, 1f })
                        B(b, f, sx * (hw - 0.08f), 0, sz * (hd - 0.08f), 0.08f, h - 0.07f, 0.08f, dark);
                b.Solid(f.P(0, h * 0.5f, 0), Abs(f.Rot * new Vector3(w, h, dp)));
                if (Has(d, "bench", "작업대"))
                {
                    B(b, f, -hw * 0.5f, h, 0, 0.3f, 0.12f, 0.2f, new Color(0.35f, 0.35f, 0.38f));
                    B(b, f, hw * 0.4f, h, hd * 0.3f, 0.4f, 0.03f, 0.08f, new Color(0.8f, 0.7f, 0.3f));
                }
                else
                {
                    C(b, f, 0, h, 0, 0.18f, 0.2f, new Color(0.9f, 0.9f, 0.95f));
                    S(b, f, 0, h + 0.28f, 0, 0.16f, new Color(0.9f, 0.4f, 0.4f));
                }
                return;
            }
            if (Has(d, "sofa", "chair", "소파", "의자"))
            {
                bool sofa = Has(d, "sofa", "소파");
                B(b, f, 0, 0, 0, w, 0.42f, dp, main, true);
                B(b, f, 0, 0.42f, hd - 0.12f, w, sofa ? 0.5f : 0.6f, 0.24f, Shade(main, 0.85f));
                B(b, f, -hw + 0.09f, 0.42f, 0, 0.18f, 0.22f, dp, Shade(main, 0.9f));
                B(b, f, hw - 0.09f, 0.42f, 0, 0.18f, 0.22f, dp, Shade(main, 0.9f));
                if (sofa) for (int i = 0; i < 2; i++) B(b, f, (i - 0.5f) * w * 0.45f, 0.42f, -0.05f, w * 0.4f, 0.08f, dp * 0.6f, Shade(main, 1.15f));
                return;
            }
            if (Has(d, "cot", "bed", "침대"))
            {
                B(b, f, 0, 0, 0, w, 0.32f, dp, dark, true);
                B(b, f, 0, 0.32f, 0, w * 0.96f, 0.12f, dp * 0.92f, main);
                bool longX = w >= dp;
                if (longX) B(b, f, -hw + 0.28f, 0.44f, 0, 0.4f, 0.1f, dp * 0.7f, new Color(0.92f, 0.9f, 0.86f));
                else B(b, f, 0, 0.44f, hd - 0.28f, w * 0.7f, 0.1f, 0.4f, new Color(0.92f, 0.9f, 0.86f));
                return;
            }
            if (Has(d, "clock", "시계"))
            {
                B(b, f, 0, 0, 0, 0.45f, 1.8f, 0.32f, main, true);
                C(b, f, 0, 1.35f, -0.17f, 0.34f, 0.02f, new Color(0.95f, 0.93f, 0.85f));
                B(b, f, 0, 0.5f, -0.165f, 0.06f, 0.5f, 0.01f, new Color(0.8f, 0.65f, 0.25f));
                return;
            }
            if (Has(d, "flag", "깃발"))
            {
                C(b, f, 0, 0, 0, 0.3f, 0.06f, dark, true);
                C(b, f, 0, 0, 0, 0.05f, 2.1f, new Color(0.6f, 0.6f, 0.6f));
                B(b, f, 0.35f, 1.35f, 0, 0.7f, 0.7f, 0.02f, main);
                B(b, f, 0.35f, 1.62f, -0.012f, 0.7f, 0.08f, 0.01f, new Color(0.9f, 0.85f, 0.5f));
                b.Solid(f.P(0, 1f, 0), new Vector3(0.3f, 2f, 0.3f));
                return;
            }
            if (Has(d, "tools", "공구"))
            {
                B(b, f, 0, 0, hd - 0.08f, w, 1.7f, 0.08f, dark, true);
                B(b, f, 0, 0.9f, hd - 0.13f, w * 0.9f, 0.7f, 0.02f, main);
                for (int i = 0; i < 5; i++)
                    B(b, f, (i - 2) * w * 0.17f, 1.0f + (i % 2) * 0.12f, hd - 0.17f, 0.05f, 0.35f, 0.04f, i % 2 == 0 ? new Color(0.75f, 0.2f, 0.2f) : new Color(0.7f, 0.7f, 0.72f));
                return;
            }
            if (Has(d, "lamp", "등"))
            {
                C(b, f, 0, 0, 0, 0.36f, 0.06f, dark, true);
                C(b, f, 0, 0.06f, 0, 0.05f, 1.3f, new Color(0.25f, 0.25f, 0.25f));
                C(b, f, 0, 1.3f, 0, 0.4f, 0.24f, main);
                S(b, f, 0, 1.32f, 0, 0.16f, new Color(1f, 0.95f, 0.7f));
                b.Solid(f.P(0, 0.7f, 0), new Vector3(0.3f, 1.4f, 0.3f));
                return;
            }
            if (Has(d, "case", "shelf", "진열장", "책장"))
            {
                bool glass = Has(d, "case", "진열장");
                float h = glass ? 1.6f : 2f;
                B(b, f, 0, 0, hd * 0.3f, w, h, dp * 0.6f, glass ? new Color(0.85f, 0.85f, 0.88f) : main, true);
                int rows = glass ? 3 : 4;
                for (int i = 0; i < rows; i++)
                {
                    float y = 0.15f + i * (h - 0.25f) / rows;
                    if (glass)
                    {
                        B(b, f, 0, y, -hd * 0.0f, w * 0.9f, 0.03f, dp * 0.5f, new Color(0.75f, 0.9f, 1f));
                        S(b, f, -w * 0.2f, y + 0.12f, 0, 0.14f, new Color(0.95f, 0.75f, 0.85f));
                        S(b, f, w * 0.2f, y + 0.12f, 0, 0.12f, new Color(0.95f, 0.85f, 0.7f));
                    }
                    else
                        for (int k = 0; k < 6; k++)
                            B(b, f, (k - 2.5f) * w * 0.14f, y, -hd * 0.0f - dp * 0.02f, w * 0.1f, 0.3f + (k % 3) * 0.04f, dp * 0.45f,
                                k % 3 == 0 ? new Color(0.6f, 0.2f, 0.2f) : k % 3 == 1 ? new Color(0.2f, 0.35f, 0.5f) : new Color(0.7f, 0.6f, 0.3f));
                }
                return;
            }
            if (Has(d, "mannequin", "마네킹"))
            {
                C(b, f, 0, 0, 0, 0.4f, 0.05f, dark, true);
                C(b, f, 0, 0.05f, 0, 0.05f, 0.75f, new Color(0.4f, 0.35f, 0.3f));
                b.Cyl(f.P(0, 1.05f, 0), new Vector3(0.36f, 0.5f, 0.24f), f.Rot, main);
                S(b, f, 0, 1.45f, 0, 0.22f, main);
                b.Solid(f.P(0, 0.8f, 0), new Vector3(0.4f, 1.6f, 0.4f));
                return;
            }
            if (Has(d, "curtain", "커튼"))
            {
                B(b, f, 0, 2.05f, hd - 0.06f, w, 0.05f, 0.05f, new Color(0.6f, 0.5f, 0.35f));
                for (int i = 0; i < 6; i++)
                    B(b, f, (i - 2.5f) * w / 6f, 0.1f, hd - 0.1f - (i % 2) * 0.05f, w / 6f + 0.02f, 1.95f, 0.04f, i % 2 == 0 ? main : Shade(main, 0.9f));
                b.Solid(f.P(0, 1f, hd - 0.1f), Abs(f.Rot * new Vector3(w, 2f, 0.15f)));
                return;
            }
            if (Has(d, "stove", "난로"))
            {
                B(b, f, 0, 0, 0, w * 0.7f, 0.85f, dp * 0.6f, main, true);
                B(b, f, 0, 0.25f, -dp * 0.3f - 0.005f, w * 0.35f, 0.3f, 0.01f, new Color(1f, 0.55f, 0.2f));
                C(b, f, 0, 0.85f, dp * 0.1f, 0.18f, 1.5f, Shade(main, 0.8f));
                return;
            }
            if (Has(d, "wood", "장작"))
            {
                C(b, f, 0, 0, 0, Mathf.Min(w, dp) * 0.8f, 0.4f, new Color(0.6f, 0.45f, 0.25f), true);
                for (int i = 0; i < 3; i++)
                    b.Cyl(f.P((i - 1) * 0.15f, 0.48f, 0), new Vector3(0.12f, 0.55f, 0.12f), f.Rot * Quaternion.Euler(0, 0, 90f), main);
                return;
            }
            if (Has(d, "pot", "화분"))
            {
                C(b, f, 0, 0, 0, Mathf.Min(w, dp) * 0.6f, 0.45f, new Color(0.65f, 0.38f, 0.25f), true);
                S(b, f, 0, 0.85f, 0, 0.6f, main);
                S(b, f, 0.15f, 1.15f, 0.1f, 0.4f, Shade(main, 1.15f));
                S(b, f, -0.12f, 1.05f, -0.1f, 0.35f, Shade(main, 0.85f));
                return;
            }
            if (Has(d, "arch", "아치"))
            {
                foreach (var sx in new[] { -1f, 1f })
                {
                    B(b, f, sx * (hw - 0.08f), 0, 0, 0.14f, 2.1f, 0.14f, new Color(0.5f, 0.36f, 0.22f), true);
                    for (int i = 0; i < 4; i++) S(b, f, sx * (hw - 0.08f), 0.4f + i * 0.45f, 0, 0.32f, i % 2 == 0 ? main : Shade(main, 1.2f));
                }
                B(b, f, 0, 2.1f, 0, w, 0.12f, 0.16f, new Color(0.5f, 0.36f, 0.22f));
                for (int i = 0; i < 4; i++) S(b, f, (i - 1.5f) * w * 0.25f, 2.2f, 0, 0.36f, i % 2 == 0 ? Shade(main, 1.1f) : main);
                return;
            }
            if (Has(d, "cage", "새장"))
            {
                C(b, f, 0, 0, 0, 0.3f, 0.9f, new Color(0.35f, 0.3f, 0.25f), true);
                C(b, f, 0, 0.9f, 0, 0.5f, 0.04f, main);
                for (int i = 0; i < 8; i++)
                {
                    float a = i * Mathf.PI / 4f;
                    C(b, f, Mathf.Cos(a) * 0.23f, 0.94f, Mathf.Sin(a) * 0.23f, 0.02f, 0.5f, main);
                }
                S(b, f, 0, 1.44f, 0, 0.5f, main);
                return;
            }
            if (Has(d, "globe", "지구본"))
            {
                C(b, f, 0, 0, 0, 0.36f, 0.06f, new Color(0.4f, 0.3f, 0.2f), true);
                C(b, f, 0, 0.06f, 0, 0.06f, 0.8f, new Color(0.45f, 0.35f, 0.25f));
                S(b, f, 0, 1.1f, 0, 0.5f, main);
                S(b, f, 0.08f, 1.16f, -0.12f, 0.24f, new Color(0.4f, 0.65f, 0.35f));
                b.Solid(f.P(0, 0.7f, 0), new Vector3(0.4f, 1.4f, 0.4f));
                return;
            }
            // 모르는 가구: 아늑함만큼 높은 상자에 주제 색 띠
            float hh = Mathf.Clamp(0.3f + (d.Decor?.Comfort ?? 3) * 0.12f, 0.3f, 1.6f);
            B(b, f, 0, 0, 0, w * 0.85f, hh, dp * 0.85f, main, true);
            B(b, f, 0, hh, 0, w * 0.87f, 0.06f, dp * 0.87f, accent);
        }

        static Vector3 Abs(Vector3 v) => new Vector3(Mathf.Abs(v.x), Mathf.Abs(v.y), Mathf.Abs(v.z));

        /// <summary>유물: 받침대 위에 귀할수록 큰 물건과 빛나는 유리 덮개.</summary>
        public static void Relic(MeshBatch b, ItemDefinition d, Frame f, bool display)
        {
            var main = d.Color != 0 ? Mats.Hex(d.Color) : UiStyle.TierColor(d.Tier);
            var stone = display ? new Color(0.88f, 0.86f, 0.82f) : new Color(0.55f, 0.5f, 0.46f);
            float top = display ? 1.0f : 0.8f;
            B(b, f, 0, 0, 0, 0.6f, 0.08f, 0.6f, Shade(stone, 0.85f));
            C(b, f, 0, 0.08f, 0, 0.42f, top - 0.16f, stone, true);
            B(b, f, 0, top - 0.08f, 0, 0.56f, 0.08f, 0.56f, Shade(stone, 0.92f));
            float s = 0.16f + 0.04f * (Dollcov.Core.Progress.RelicLogic.RequiredStudyLevel(d) - 1);
            if (d.Width > d.Height) b.Box(f.P(0, top + s * 0.4f, 0), new Vector3(s * 1.6f, s * 0.8f, s), f.Rot * Quaternion.Euler(0, 20f, 0), main);
            else if (d.Height > d.Width) C(b, f, 0, top, 0, s * 0.8f, s * 1.8f, main);
            else S(b, f, 0, top + s * 0.5f, 0, s, main);
            if (display)
            {
                // 유리 덮개 테두리와 귀함 띠
                B(b, f, 0, top + 0.6f, 0, 0.5f, 0.02f, 0.5f, new Color(0.8f, 0.9f, 1f));
                foreach (var sx in new[] { -1f, 1f })
                    foreach (var sz in new[] { -1f, 1f })
                        B(b, f, sx * 0.24f, top, sz * 0.24f, 0.02f, 0.6f, 0.02f, new Color(0.8f, 0.9f, 1f));
                B(b, f, 0, top - 0.3f, -0.215f, 0.3f, 0.06f, 0.01f, UiStyle.TierColor(d.Tier));
            }
        }

        /// <summary>시설 자리. 단계가 0 이면 덮개 덮인 빈 자리.</summary>
        public static void Station(MeshBatch b, StationType t, int level, Frame f)
        {
            if (level <= 0)
            {
                B(b, f, 0, 0, 0, 1.4f, 0.6f, 1.0f, new Color(0.3f, 0.28f, 0.26f), true);
                B(b, f, 0.1f, 0.6f, 0.05f, 1.45f, 0.08f, 1.05f, new Color(0.45f, 0.42f, 0.33f));
                B(b, f, -0.4f, 0, -0.65f, 0.3f, 0.3f, 0.3f, new Color(0.4f, 0.32f, 0.22f));
                return;
            }
            var wood = new Color(0.55f, 0.4f, 0.26f);
            var metal = new Color(0.5f, 0.52f, 0.55f);
            switch (t)
            {
                case StationType.Workbench:
                    B(b, f, 0, 0.82f, 0, 1.8f, 0.08f, 0.9f, wood, false);
                    foreach (var sx in new[] { -0.82f, 0.82f }) foreach (var sz in new[] { -0.36f, 0.36f }) B(b, f, sx, 0, sz, 0.1f, 0.82f, 0.1f, Shade(wood, 0.7f));
                    b.Solid(f.P(0, 0.45f, 0), Abs(f.Rot * new Vector3(1.8f, 0.9f, 0.9f)));
                    B(b, f, -0.55f, 0.9f, -0.2f, 0.3f, 0.2f, 0.25f, metal);
                    B(b, f, 0, 0.9f, 0.45f, 1.8f, 0.9f, 0.06f, Shade(wood, 0.8f));
                    for (int i = 0; i < 4; i++) B(b, f, -0.5f + i * 0.33f, 1.2f, 0.4f, 0.05f, 0.35f, 0.04f, i % 2 == 0 ? new Color(0.75f, 0.2f, 0.2f) : metal);
                    break;
                case StationType.Storage:
                    B(b, f, 0, 0, 0.2f, 1.8f, 2.0f, 0.6f, Shade(wood, 0.8f), true);
                    for (int r = 0; r < 3; r++)
                        for (int i = 0; i < 3; i++)
                            B(b, f, -0.55f + i * 0.55f, 0.1f + r * 0.65f, -0.12f, 0.45f, 0.4f, 0.12f, r % 2 == i % 2 ? new Color(0.45f, 0.48f, 0.3f) : new Color(0.6f, 0.45f, 0.25f));
                    break;
                case StationType.Infirmary:
                    B(b, f, 0, 0, 0, 1.9f, 0.55f, 0.8f, new Color(0.85f, 0.87f, 0.9f), true);
                    B(b, f, -0.6f, 0.55f, 0, 0.5f, 0.1f, 0.6f, Color.white);
                    B(b, f, 0.95f, 0, 0.6f, 0.4f, 1.0f, 0.4f, Color.white, true);
                    B(b, f, 0.95f, 0.65f, 0.395f, 0.24f, 0.07f, 0.01f, new Color(0.85f, 0.15f, 0.15f));
                    B(b, f, 0.95f, 0.565f, 0.395f, 0.07f, 0.24f, 0.01f, new Color(0.85f, 0.15f, 0.15f));
                    break;
                case StationType.Training:
                    B(b, f, 0, 0, 0, 1.8f, 0.05f, 1.4f, new Color(0.25f, 0.35f, 0.55f));
                    C(b, f, 0.4f, 0, 0.2f, 0.08f, 1.0f, wood, true);
                    b.Cyl(f.P(0.4f, 1.25f, 0.2f), new Vector3(0.42f, 0.55f, 0.3f), f.Rot, new Color(0.8f, 0.7f, 0.5f));
                    S(b, f, 0.4f, 1.68f, 0.2f, 0.26f, new Color(0.8f, 0.7f, 0.5f));
                    B(b, f, -0.5f, 0, 0.3f, 0.5f, 0.12f, 0.24f, metal);
                    break;
                case StationType.Generator:
                    B(b, f, 0, 0, 0, 1.4f, 0.9f, 0.9f, new Color(0.35f, 0.4f, 0.32f), true);
                    C(b, f, -0.35f, 0.9f, 0, 0.35f, 0.4f, metal);
                    C(b, f, 0.35f, 0.9f, 0.1f, 0.12f, 0.8f, new Color(0.3f, 0.3f, 0.3f));
                    B(b, f, 0, 0.3f, -0.455f, 1.2f, 0.1f, 0.01f, new Color(0.95f, 0.8f, 0.15f));
                    B(b, f, 0.5f, 0.6f, -0.455f, 0.12f, 0.12f, 0.01f, level >= 2 ? new Color(0.3f, 1f, 0.4f) : new Color(1f, 0.4f, 0.3f));
                    break;
                case StationType.Kitchen:
                    B(b, f, 0, 0, 0.1f, 1.9f, 0.9f, 0.7f, new Color(0.85f, 0.85f, 0.82f), true);
                    B(b, f, 0, 0.9f, 0.1f, 1.9f, 0.05f, 0.72f, new Color(0.35f, 0.35f, 0.38f));
                    C(b, f, -0.45f, 0.95f, 0.1f, 0.4f, 0.3f, metal);
                    C(b, f, 0.4f, 0.95f, 0.1f, 0.3f, 0.12f, new Color(0.25f, 0.25f, 0.25f));
                    B(b, f, 0, 0.35f, -0.255f, 0.6f, 0.4f, 0.01f, new Color(0.2f, 0.2f, 0.22f));
                    break;
                case StationType.Garden:
                    for (int i = 0; i < 2; i++)
                    {
                        float x = (i - 0.5f) * 0.9f;
                        B(b, f, x, 0, 0, 0.8f, 0.4f, 1.0f, new Color(0.5f, 0.35f, 0.22f), true);
                        B(b, f, x, 0.4f, 0, 0.74f, 0.03f, 0.94f, new Color(0.3f, 0.22f, 0.15f));
                        for (int k = 0; k < Mathf.Min(4, level + 1); k++) S(b, f, x + (k % 2 - 0.5f) * 0.35f, 0.58f, (k / 2 - 0.5f) * 0.45f, 0.3f, new Color(0.3f, 0.65f + k * 0.05f, 0.3f));
                    }
                    break;
                case StationType.Exchange:
                    B(b, f, 0, 0, 0, 1.8f, 1.0f, 0.6f, Shade(wood, 1.1f), true);
                    B(b, f, 0, 1.0f, 0, 1.85f, 0.05f, 0.65f, new Color(0.3f, 0.22f, 0.15f));
                    C(b, f, -0.5f, 1.05f, 0, 0.3f, 0.04f, new Color(0.85f, 0.7f, 0.3f));
                    C(b, f, -0.5f, 1.09f, 0, 0.04f, 0.3f, new Color(0.85f, 0.7f, 0.3f));
                    for (int i = 0; i < 3; i++) C(b, f, 0.3f + i * 0.12f, 1.05f, 0.05f, 0.08f, 0.05f + i * 0.04f, new Color(0.9f, 0.8f, 0.35f));
                    break;
                case StationType.Tailor:
                    B(b, f, -0.3f, 0.75f, 0, 1.2f, 0.06f, 0.7f, wood, false);
                    foreach (var sx in new[] { -0.82f, 0.22f }) B(b, f, sx, 0, 0, 0.08f, 0.75f, 0.6f, Shade(wood, 0.7f));
                    b.Solid(f.P(-0.3f, 0.4f, 0), Abs(f.Rot * new Vector3(1.2f, 0.8f, 0.7f)));
                    B(b, f, -0.45f, 0.81f, 0, 0.4f, 0.22f, 0.18f, new Color(0.2f, 0.2f, 0.22f));
                    C(b, f, 0.7f, 0, 0, 0.3f, 0.05f, new Color(0.3f, 0.3f, 0.3f), true);
                    C(b, f, 0.7f, 0.05f, 0, 0.04f, 0.8f, new Color(0.3f, 0.3f, 0.3f));
                    b.Cyl(f.P(0.7f, 1.1f, 0), new Vector3(0.36f, 0.55f, 0.26f), f.Rot, new Color(0.8f, 0.45f, 0.55f));
                    break;
                case StationType.Lab:
                    B(b, f, 0, 0, 0.05f, 1.8f, 0.9f, 0.7f, new Color(0.75f, 0.78f, 0.8f), true);
                    B(b, f, 0, 0.9f, 0.05f, 1.82f, 0.04f, 0.72f, new Color(0.2f, 0.22f, 0.24f));
                    Color[] liq = { new Color(0.3f, 0.9f, 0.4f), new Color(0.4f, 0.6f, 1f), new Color(1f, 0.5f, 0.3f), new Color(0.9f, 0.4f, 0.9f) };
                    for (int i = 0; i < 4; i++)
                    {
                        C(b, f, -0.6f + i * 0.4f, 0.94f, 0, 0.14f, 0.24f + (i % 2) * 0.1f, liq[i]);
                        C(b, f, -0.6f + i * 0.4f, 1.18f + (i % 2) * 0.1f, 0, 0.05f, 0.1f, new Color(0.85f, 0.9f, 0.95f));
                    }
                    break;
                case StationType.Study:
                    B(b, f, 0, 0.75f, -0.1f, 1.5f, 0.06f, 0.7f, Shade(wood, 0.8f), false);
                    foreach (var sx in new[] { -0.68f, 0.68f }) B(b, f, sx, 0, -0.1f, 0.08f, 0.75f, 0.6f, Shade(wood, 0.6f));
                    b.Solid(f.P(0, 0.4f, -0.1f), Abs(f.Rot * new Vector3(1.5f, 0.8f, 0.7f)));
                    B(b, f, 0, 1.0f, 0.4f, 1.8f, 1.1f, 0.06f, new Color(0.15f, 0.25f, 0.2f));
                    B(b, f, -0.3f, 1.4f, 0.36f, 0.6f, 0.02f, 0.01f, new Color(0.9f, 0.9f, 0.85f));
                    B(b, f, 0.2f, 1.2f, 0.36f, 0.8f, 0.02f, 0.01f, new Color(0.9f, 0.9f, 0.85f));
                    for (int i = 0; i < 3; i++) B(b, f, 0.3f + i * 0.08f, 0.81f, -0.2f, 0.06f, 0.24f, 0.18f, i == 1 ? new Color(0.6f, 0.2f, 0.2f) : new Color(0.25f, 0.35f, 0.55f));
                    break;
                default:
                    B(b, f, 0, 0, 0, 1.4f, 1.0f, 0.9f, metal, true);
                    break;
            }
            // 단계 표시 등: 단계마다 작은 불빛 하나
            for (int i = 0; i < Mathf.Min(level, 5); i++)
                B(b, f, -0.4f + i * 0.2f, 0, -0.75f, 0.12f, 0.04f, 0.12f, new Color(1f, 0.8f, 0.35f));
        }
    }
}
