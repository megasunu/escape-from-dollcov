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

        // ── 가구: 은신처 방 배경(HideoutRoom)과 같은 겉면 질감 그물(PropKit)로 그린다 ──
        // 충돌체는 예전과 같은 자리·크기의 상자 하나(또는 둘)를 cols 에 둔다 (길찾기·부딪힘은 그대로).

        static void KB(PropKit k, Frame f, float x, float y, float z, float w, float h, float d, Color c, Surf s, float tex = 1f, float yaw = 0f, float roll = 0f)
            => k.Box(f.P(x, y + h * 0.5f, z), new Vector3(w, h, d), f.Rot * Quaternion.Euler(0, yaw, roll), c, s, tex);

        static void KC(PropKit k, Frame f, float x, float y, float z, float dia, float h, Color c, Surf s, float tex = 1f, int sides = 12, Color? top = null)
            => k.Cyl(f.P(x, y + h * 0.5f, z), f.Rot, h, dia * 0.5f, dia * 0.5f, sides, c, s, tex, top);

        static void KS(PropKit k, Frame f, float x, float y, float z, Vector3 size, Color c, Surf s, int seed, float tex = 0.3f, float jitter = 0.04f)
            => k.Blob(f.P(x, y, z), size, f.Rot, c, s, tex, seed, jitter, false);

        /// <summary>예전 단색 상자(B(..., col: true))와 같은 자리·크기의 충돌체.</summary>
        static void Col(MeshBatch cols, Frame f, float x, float y, float z, float w, float h, float d)
            => cols.Solid(f.P(x, y + h * 0.5f, z), new Vector3(w, h, d), f.Rot);

        static Color Vary(System.Random rng, Color c, float v)
        {
            float k = 1f + ((float)rng.NextDouble() * 2f - 1f) * v;
            return new Color(Mathf.Clamp01(c.r * k), Mathf.Clamp01(c.g * k), Mathf.Clamp01(c.b * k));
        }

        static readonly Color FWoodDark = new Color(0.26f, 0.17f, 0.12f);
        static readonly Color FIron = new Color(0.22f, 0.24f, 0.26f);
        static readonly Color FLinen = new Color(0.86f, 0.84f, 0.8f);

        /// <summary>
        /// 가구 하나. 모양은 은신처 방 배경의 가구처럼 나무·천·쇠 질감과 테두리 띠·다리·방석 같은 잔모양을 가진다.
        /// 충돌체는 예전과 같이 바닥 상자 하나(깔개는 없음)를 cols 에 둔다.
        /// </summary>
        public static void Furniture(PropKit k, MeshBatch cols, ItemDefinition d, Frame f)
        {
            var main = d.Color != 0 ? Mats.Hex(d.Color) : ThemeColor(d.Decor?.Theme);
            var accent = ThemeColor(d.Decor?.Theme);
            var dark = Shade(main, 0.6f);
            float w = f.Width - 0.12f, dp = f.Depth - 0.12f;
            float hw = w * 0.5f, hd = dp * 0.5f;
            var rng = new System.Random(Mathf.RoundToInt(f.Origin.x * 37f) * 7919 + Mathf.RoundToInt(f.Origin.z * 53f) + (d.Id ?? "").Length * 131);

            if (Has(d, "rug", "깔개"))
            {
                // 테두리·안쪽 판·가운데 마름모 무늬가 있는 깔개 (밟고 지나간다, 그림자 없음)
                bool sh = k.Shadow;
                k.Shadow = false;
                KB(k, f, 0, 0.001f, 0, w, 0.012f, dp, Shade(main, 0.75f), Surf.Plaster, 0.5f);
                KB(k, f, 0, 0.013f, 0, w - 0.16f, 0.003f, dp - 0.16f, Shade(main, 1.25f), Surf.Plaster, 0.4f);
                KB(k, f, 0, 0.016f, 0, w - 0.24f, 0.003f, dp - 0.24f, main, Surf.Plaster, 0.5f);
                float m = Mathf.Min(w, dp) * 0.38f;
                KB(k, f, 0, 0.019f, 0, m, 0.002f, m, Shade(accent, 0.8f), Surf.Plaster, 0.4f, 45f);
                KB(k, f, 0, 0.021f, 0, m * 0.55f, 0.002f, m * 0.55f, Shade(main, 1.25f), Surf.Plaster, 0.4f, 45f);
                k.Shadow = sh;
                return;
            }
            if (Has(d, "table", "crate", "bench", "식탁", "탁자", "작업대"))
            {
                bool crate = Has(d, "crate", "상자");
                if (crate)
                {
                    // 판자 상자: 모서리 띠와 허리 띠
                    float cw = w * 0.9f, cd = dp * 0.9f, ch = 0.55f;
                    var c = Vary(rng, main, 0.08f);
                    KB(k, f, 0, 0, 0, cw, ch, cd, c, Surf.Wood);
                    Col(cols, f, 0, 0, 0, cw, ch, cd);
                    var e = Shade(c, 0.7f);
                    for (int sx = -1; sx <= 1; sx += 2)
                        for (int sz = -1; sz <= 1; sz += 2)
                            KB(k, f, sx * (cw * 0.5f - 0.02f), 0, sz * (cd * 0.5f - 0.02f), 0.05f, ch + 0.01f, 0.05f, e, Surf.Wood);
                    KB(k, f, 0, ch * 0.5f - 0.03f, 0, cw + 0.012f, 0.06f, cd + 0.012f, e, Surf.Wood);
                    KB(k, f, 0, 0.18f, -cd * 0.5f - 0.006f, cw * 0.5f, 0.07f, 0.004f, new Color(0.8f, 0.72f, 0.3f), Surf.Plaster, 0f);
                    return;
                }
                bool bench = Has(d, "bench", "작업대");
                float h = bench ? 0.9f : 0.76f;
                var wood = Vary(rng, main, 0.06f);
                // 상판, 상판 밑 띠, 네 다리
                KB(k, f, 0, h - 0.06f, 0, w, 0.06f, dp, wood, Surf.Wood);
                KB(k, f, 0, h - 0.14f, 0, w - 0.14f, 0.08f, dp - 0.14f, Shade(wood, 0.8f), Surf.Wood, 0.6f);
                foreach (var sx in new[] { -1f, 1f })
                    foreach (var sz in new[] { -1f, 1f })
                        KB(k, f, sx * (hw - 0.07f), 0, sz * (hd - 0.07f), 0.07f, h - 0.06f, 0.07f, FWoodDark, Surf.Wood);
                Col(cols, f, 0, 0, 0, w, h, dp);
                if (bench)
                {
                    // 아래 칸 판과 공구 상자, 위에 바이스·공구 상자·탄 상자
                    KB(k, f, 0, 0.18f, 0, w - 0.1f, 0.03f, dp - 0.1f, FWoodDark, Surf.Wood);
                    KB(k, f, hw * 0.35f, 0.21f, 0, 0.45f, 0.18f, 0.28f, new Color(0.3f, 0.34f, 0.22f), Surf.Plaster, 0.1f);
                    KB(k, f, -hw * 0.55f, h, -hd * 0.4f, 0.14f, 0.12f, 0.12f, new Color(0.25f, 0.35f, 0.45f), Surf.Metal, 0.3f);
                    KB(k, f, -hw * 0.55f, h + 0.12f, -hd * 0.4f, 0.2f, 0.03f, 0.03f, new Color(0.14f, 0.14f, 0.15f), Surf.Metal, 0f);
                    KB(k, f, hw * 0.4f, h, hd * 0.2f, 0.4f, 0.16f, 0.2f, new Color(0.7f, 0.2f, 0.16f), Surf.Plaster, 0.1f, -6f);
                    KB(k, f, 0, h, -hd * 0.2f, 0.4f, 0.03f, 0.06f, new Color(0.8f, 0.7f, 0.3f), Surf.Metal, 0.2f, 12f);
                }
                else
                {
                    // 식탁보 띠와 꽃병·잔
                    KB(k, f, 0, h, 0, w * 0.35f, 0.004f, dp + 0.02f, Shade(accent, 1.2f), Surf.Plaster, 0.4f);
                    KC(k, f, 0, h, 0, 0.14f, 0.2f, new Color(0.9f, 0.9f, 0.95f), Surf.Plaster, 0.1f, 10);
                    KS(k, f, 0, h + 0.28f, 0, new Vector3(0.16f, 0.14f, 0.16f), new Color(0.9f, 0.4f, 0.4f), Surf.Leaf, 3);
                    KS(k, f, 0.04f, h + 0.24f, 0.03f, new Vector3(0.1f, 0.08f, 0.1f), new Color(0.35f, 0.55f, 0.3f), Surf.Leaf, 4);
                    KC(k, f, hw * 0.5f, h, -hd * 0.3f, 0.07f, 0.09f, new Color(0.62f, 0.25f, 0.2f), Surf.Plaster, 0f, 8, new Color(0.2f, 0.12f, 0.08f));
                }
                return;
            }
            if (Has(d, "sofa", "chair", "소파", "의자"))
            {
                // 안락의자·소파: 천 바탕, 방석, 등받이, 팔걸이, 나무 발
                bool sofa = Has(d, "sofa", "소파");
                var fab = Vary(rng, main, 0.05f);
                KB(k, f, 0, 0.12f, 0, w, 0.3f, dp, fab, Surf.Plaster, 0.4f);
                Col(cols, f, 0, 0, 0, w, 0.42f, dp);
                int seats = sofa ? 2 : 1;
                for (int i = 0; i < seats; i++)
                {
                    float cx = seats == 1 ? 0f : (i - 0.5f) * (w - 0.36f) * 0.5f;
                    KB(k, f, cx, 0.42f, -0.05f, (w - 0.36f) / seats - 0.02f, 0.1f, dp - 0.3f, Shade(fab, 1.12f), Surf.Plaster, 0.4f);
                }
                KB(k, f, 0, 0.42f, hd - 0.1f, w, sofa ? 0.5f : 0.6f, 0.2f, Shade(fab, 0.92f), Surf.Plaster, 0.4f);
                foreach (var sx in new[] { -1f, 1f })
                    KB(k, f, sx * (hw - 0.08f), 0.42f, 0, 0.16f, 0.2f, dp, Shade(fab, 0.88f), Surf.Plaster, 0.4f);
                foreach (var sx in new[] { -1f, 1f })
                    foreach (var sz in new[] { -1f, 1f })
                        KB(k, f, sx * (hw - 0.07f), 0, sz * (hd - 0.07f), 0.05f, 0.12f, 0.05f, FWoodDark, Surf.Wood);
                // 걸쳐 놓은 담요
                if (!sofa) KB(k, f, 0.1f, 0.8f, hd - 0.08f, w * 0.6f, 0.12f, 0.2f, Shade(accent, 1.1f), Surf.Plaster, 0.5f, 0f, 5f);
                return;
            }
            if (Has(d, "cot", "bed", "침대"))
            {
                // 쇠 틀 침대: 머리·발 난간, 요, 담요, 베개
                bool longX = w >= dp;
                float L = longX ? w : dp, Wd = longX ? dp : w;
                // 침대 길이 방향 좌표 (along, across) 를 모양 좌표로
                float Ax(float a, float c) => longX ? a : c;
                float Az(float a, float c) => longX ? c : a;
                float Sw(float a, float c) => longX ? a : c;
                float Sd(float a, float c) => longX ? c : a;
                KB(k, f, 0, 0.27f, 0, w, 0.06f, dp, FIron, Surf.Metal, 0.3f);
                Col(cols, f, 0, 0, 0, w, 0.32f, dp);
                foreach (float e in new[] { -1f, 1f })
                {
                    float hgt = e < 0 ? 0.78f : 0.6f;
                    float a = e * (L * 0.5f - 0.02f);
                    KB(k, f, Ax(a, 0), hgt - 0.04f, Az(a, 0), Sw(0.04f, Wd), 0.04f, Sd(0.04f, Wd), FIron, Surf.Metal, 0.3f);
                    foreach (float s2 in new[] { -1f, 1f })
                    {
                        float c = s2 * (Wd * 0.5f - 0.02f);
                        KB(k, f, Ax(a, c), 0, Az(a, c), 0.04f, hgt, 0.04f, FIron, Surf.Metal, 0.3f);
                    }
                }
                KB(k, f, 0, 0.33f, 0, Sw(L - 0.08f, Wd - 0.06f), 0.13f, Sd(L - 0.08f, Wd - 0.06f), FLinen, Surf.Plaster, 0.3f);
                float bl = L * 0.62f, bc = L * 0.5f - bl * 0.5f - 0.04f;
                KB(k, f, Ax(bc, 0), 0.44f, Az(bc, 0), Sw(bl, Wd - 0.02f), 0.06f, Sd(bl, Wd - 0.02f), main, Surf.Plaster, 0.45f);
                KB(k, f, Ax(bc - bl * 0.5f + 0.09f, 0), 0.48f, Az(bc - bl * 0.5f + 0.09f, 0), Sw(0.18f, Wd - 0.02f), 0.04f, Sd(0.18f, Wd - 0.02f), Shade(main, 1.15f), Surf.Plaster, 0.45f);
                float pa = -L * 0.5f + 0.26f;
                KS(k, f, Ax(pa, 0), 0.5f, Az(pa, 0), new Vector3(Sw(0.32f, 0.55f), 0.13f, Sd(0.32f, 0.55f)), new Color(0.92f, 0.9f, 0.86f), Surf.Plaster, 8, 0.2f, 0.05f);
                return;
            }
            if (Has(d, "clock", "시계"))
            {
                // 괘종시계: 나무 몸통, 윗머리, 문자판, 추 창과 추
                KB(k, f, 0, 0, 0, 0.45f, 1.55f, 0.32f, main, Surf.Wood);
                KB(k, f, 0, 1.55f, 0, 0.5f, 0.25f, 0.36f, Shade(main, 0.85f), Surf.Wood);
                KB(k, f, 0, 0, 0, 0.5f, 0.08f, 0.36f, Shade(main, 0.7f), Surf.Wood);
                Col(cols, f, 0, 0, 0, 0.45f, 1.8f, 0.32f);
                k.Cyl(f.P(0, 1.35f, -0.17f), f.Rot * Quaternion.Euler(90f, 0, 0), 0.02f, 0.17f, 0.17f, 16, new Color(0.95f, 0.93f, 0.85f), Surf.Plaster, 0f);
                KB(k, f, 0, 0.3f, -0.162f, 0.3f, 0.75f, 0.01f, new Color(0.12f, 0.1f, 0.09f), Surf.Plaster, 0f);
                KB(k, f, 0, 0.5f, -0.17f, 0.02f, 0.5f, 0.01f, new Color(0.8f, 0.65f, 0.25f), Surf.Metal, 0f);
                k.Cyl(f.P(0, 0.5f, -0.172f), f.Rot * Quaternion.Euler(90f, 0, 0), 0.01f, 0.05f, 0.05f, 10, new Color(0.85f, 0.7f, 0.3f), Surf.Metal, 0f);
                return;
            }
            if (Has(d, "flag", "깃발"))
            {
                KC(k, f, 0, 0, 0, 0.3f, 0.06f, dark, Surf.Wood, 1f, 12);
                Col(cols, f, 0, 0, 0, 0.3f, 0.06f, 0.3f);
                KC(k, f, 0, 0, 0, 0.05f, 2.1f, new Color(0.6f, 0.6f, 0.6f), Surf.Metal, 0.3f, 8);
                KS(k, f, 0, 2.12f, 0, new Vector3(0.08f, 0.08f, 0.08f), new Color(0.85f, 0.7f, 0.3f), Surf.Metal, 2, 0f, 0f);
                // 천은 살짝 물결치게 세 조각
                for (int i = 0; i < 3; i++)
                    KB(k, f, 0.04f + 0.115f + i * 0.23f, 1.35f, (i % 2) * 0.03f, 0.235f, 0.7f, 0.02f, i % 2 == 0 ? main : Shade(main, 0.88f), Surf.Plaster, 0.4f, (i - 1) * 8f);
                KB(k, f, 0.38f, 1.62f, -0.015f, 0.7f, 0.08f, 0.01f, new Color(0.9f, 0.85f, 0.5f), Surf.Plaster, 0.3f);
                cols.Solid(f.P(0, 1f, 0), new Vector3(0.3f, 2f, 0.3f));
                return;
            }
            if (Has(d, "tools", "공구"))
            {
                // 구멍 판 공구 걸이: 테두리, 구멍 판, 망치·렌치·톱
                KB(k, f, 0, 0, hd - 0.08f, w, 1.7f, 0.08f, dark, Surf.Wood);
                Col(cols, f, 0, 0, hd - 0.08f, w, 1.7f, 0.08f);
                KB(k, f, 0, 0.9f, hd - 0.13f, w * 0.9f, 0.7f, 0.02f, Shade(main, 1.1f), Surf.Wood, 0.5f);
                for (float yy = 0.98f; yy < 1.56f; yy += 0.1f)
                    for (float xx = -w * 0.42f; xx < w * 0.42f; xx += 0.1f)
                        KB(k, f, xx, yy, hd - 0.141f, 0.012f, 0.012f, 0.002f, new Color(0.22f, 0.17f, 0.13f), Surf.Plaster, 0f);
                for (int i = 0; i < 5; i++)
                {
                    float tx = (i - 2) * w * 0.17f, ty = 1.0f + (i % 2) * 0.12f;
                    var metal = new Color(0.7f, 0.7f, 0.72f);
                    if (i % 2 == 0)
                    {
                        KB(k, f, tx, ty, hd - 0.17f, 0.035f, 0.3f, 0.03f, new Color(0.5f, 0.32f, 0.2f), Surf.Wood, 0.4f);
                        KB(k, f, tx, ty + 0.3f, hd - 0.17f, 0.12f, 0.05f, 0.04f, metal, Surf.Metal, 0.2f);
                    }
                    else
                    {
                        KB(k, f, tx, ty, hd - 0.17f, 0.03f, 0.32f, 0.02f, metal, Surf.Metal, 0.2f);
                        KB(k, f, tx, ty + 0.32f, hd - 0.17f, 0.07f, 0.05f, 0.02f, new Color(0.75f, 0.2f, 0.2f), Surf.Plaster, 0f);
                    }
                }
                return;
            }
            if (Has(d, "lamp", "등"))
            {
                // 바닥 등: 받침, 대, 천 갓, 밝은 전구
                KC(k, f, 0, 0, 0, 0.36f, 0.06f, dark, Surf.Metal, 0.3f, 14);
                Col(cols, f, 0, 0, 0, 0.36f, 0.06f, 0.36f);
                KC(k, f, 0, 0.06f, 0, 0.04f, 1.3f, new Color(0.25f, 0.25f, 0.25f), Surf.Metal, 0.2f, 8);
                KS(k, f, 0, 1.3f, 0, new Vector3(0.13f, 0.13f, 0.13f), new Color(1f, 0.95f, 0.75f), Surf.Plaster, 5, 0f, 0f);
                k.Cyl(f.P(0, 1.38f, 0), f.Rot, 0.24f, 0.21f, 0.13f, 14, main, Surf.Plaster, 0.4f);
                cols.Solid(f.P(0, 0.7f, 0), new Vector3(0.3f, 1.4f, 0.3f));
                return;
            }
            if (Has(d, "case", "shelf", "진열장", "책장"))
            {
                bool glass = Has(d, "case", "진열장");
                float h = glass ? 1.6f : 2f;
                float bd = dp * 0.6f, bz = hd * 0.3f;
                var wood = glass ? new Color(0.85f, 0.85f, 0.88f) : Vary(rng, main, 0.05f);
                // 옆판 둘·뒤판·윗판 (충돌체는 예전 통짜 상자 그대로)
                foreach (var sx in new[] { -1f, 1f })
                    KB(k, f, sx * (hw - 0.02f), 0, bz, 0.04f, h, bd, wood, glass ? Surf.Plaster : Surf.Wood, glass ? 0.2f : 1f);
                KB(k, f, 0, 0, bz + bd * 0.5f - 0.01f, w, h, 0.02f, glass ? Shade(wood, 0.8f) : FWoodDark, glass ? Surf.Plaster : Surf.Wood, 0.5f);
                KB(k, f, 0, h - 0.04f, bz, w, 0.04f, bd, wood, glass ? Surf.Plaster : Surf.Wood);
                KB(k, f, 0, 0, bz, w, 0.08f, bd, Shade(wood, 0.8f), glass ? Surf.Plaster : Surf.Wood);
                Col(cols, f, 0, 0, bz, w, h, bd);
                int rows = glass ? 3 : 4;
                Color[] bookCols = { new Color(0.5f, 0.2f, 0.18f), new Color(0.2f, 0.3f, 0.45f), new Color(0.3f, 0.4f, 0.25f), new Color(0.6f, 0.5f, 0.3f), new Color(0.35f, 0.25f, 0.35f), new Color(0.7f, 0.66f, 0.58f) };
                for (int i = 0; i < rows; i++)
                {
                    float y = 0.08f + i * (h - 0.12f) / rows;
                    KB(k, f, 0, y, bz, w - 0.08f, 0.03f, bd - 0.02f, glass ? new Color(0.75f, 0.9f, 1f) : wood, glass ? Surf.Plaster : Surf.Wood, glass ? 0f : 1f);
                    if (glass)
                    {
                        KS(k, f, -w * 0.2f, y + 0.1f, bz, new Vector3(0.14f, 0.14f, 0.14f), new Color(0.95f, 0.75f, 0.85f), Surf.Plaster, i * 2 + 1);
                        KS(k, f, w * 0.2f, y + 0.09f, bz, new Vector3(0.12f, 0.12f, 0.12f), new Color(0.95f, 0.85f, 0.7f), Surf.Plaster, i * 2 + 2);
                        continue;
                    }
                    // 책: 굵기·높이가 다른 책을 줄지어, 가끔 기울여
                    float x = -hw + 0.06f, xEnd = hw - 0.06f - (i % 2 == 0 ? 0.25f : 0f);
                    while (x < xEnd - 0.03f)
                    {
                        float bw = 0.03f + (float)rng.NextDouble() * 0.035f, bh = 0.2f + (float)rng.NextDouble() * 0.12f;
                        bool lean = rng.NextDouble() < 0.12;
                        if (bh > (h - 0.12f) / rows - 0.06f) bh = (h - 0.12f) / rows - 0.06f;
                        KB(k, f, x + bw * 0.5f, y + 0.03f, bz - 0.02f, bw, bh, bd * 0.7f, bookCols[rng.Next(bookCols.Length)], Surf.Plaster, 0.15f, 0f, lean ? -12f : 0f);
                        x += bw + 0.003f + (lean ? 0.04f : 0f);
                    }
                    if (i % 2 == 0) KB(k, f, hw - 0.18f, y + 0.03f, bz, 0.2f, 0.16f, bd * 0.7f, new Color(0.58f, 0.46f, 0.32f), Surf.Plaster, 0.4f, 8f);
                }
                return;
            }
            if (Has(d, "mannequin", "마네킹"))
            {
                KC(k, f, 0, 0, 0, 0.4f, 0.05f, dark, Surf.Wood, 1f, 14);
                Col(cols, f, 0, 0, 0, 0.4f, 0.05f, 0.4f);
                KC(k, f, 0, 0.05f, 0, 0.05f, 0.75f, new Color(0.4f, 0.35f, 0.3f), Surf.Wood, 0.5f, 8);
                k.Blob(f.P(0, 1.05f, 0), new Vector3(0.36f, 0.5f, 0.24f), f.Rot, main, Surf.Plaster, 0.3f, 6, 0.02f, false);
                KS(k, f, 0, 1.38f, 0, new Vector3(0.1f, 0.12f, 0.1f), Shade(main, 0.9f), Surf.Plaster, 7, 0.2f, 0f);
                KS(k, f, 0, 1.5f, 0, new Vector3(0.22f, 0.24f, 0.22f), main, Surf.Plaster, 8, 0.2f, 0.02f);
                cols.Solid(f.P(0, 0.8f, 0), new Vector3(0.4f, 1.6f, 0.4f));
                return;
            }
            if (Has(d, "curtain", "커튼"))
            {
                k.Cyl(f.P(0, 2.07f, hd - 0.06f), f.Rot * Quaternion.Euler(0, 0, 90f), w + 0.1f, 0.018f, 0.018f, 6, new Color(0.6f, 0.5f, 0.35f), Surf.Wood, 0.3f);
                for (int i = 0; i < 8; i++)
                    KB(k, f, (i - 3.5f) * w / 8f, 0.1f, hd - 0.1f - (i % 2) * 0.04f, w / 8f + 0.02f, 1.95f, 0.035f, Vary(rng, i % 2 == 0 ? main : Shade(main, 0.85f), 0.04f), Surf.Plaster, 0.35f);
                KB(k, f, 0, 0.6f, hd - 0.14f, w * 0.3f, 0.04f, 0.04f, new Color(0.75f, 0.62f, 0.3f), Surf.Plaster, 0f);
                cols.Solid(f.P(0, 1f, hd - 0.1f), Abs(f.Rot * new Vector3(w, 2f, 0.15f)));
                return;
            }
            if (Has(d, "stove", "난로"))
            {
                // 무쇠 난로: 다리, 몸통, 불 창, 연통
                float sw = w * 0.7f, sd = dp * 0.6f;
                KB(k, f, 0, 0.12f, 0, sw, 0.73f, sd, main, Surf.Metal, 0.5f);
                KB(k, f, 0, 0.85f, 0, sw + 0.04f, 0.04f, sd + 0.04f, Shade(main, 0.8f), Surf.Metal, 0.3f);
                foreach (var sx in new[] { -1f, 1f })
                    foreach (var sz in new[] { -1f, 1f })
                        KB(k, f, sx * (sw * 0.5f - 0.05f), 0, sz * (sd * 0.5f - 0.05f), 0.06f, 0.12f, 0.06f, Shade(main, 0.6f), Surf.Metal, 0.3f);
                Col(cols, f, 0, 0, 0, sw, 0.85f, sd);
                KB(k, f, 0, 0.3f, -sd * 0.5f - 0.005f, w * 0.35f, 0.3f, 0.01f, new Color(1f, 0.55f, 0.2f), Surf.Plaster, 0f);
                KB(k, f, 0, 0.27f, -sd * 0.5f - 0.008f, w * 0.4f, 0.03f, 0.012f, Shade(main, 0.6f), Surf.Metal, 0f);
                KC(k, f, 0, 0.89f, dp * 0.1f, 0.18f, 1.5f, Shade(main, 0.8f), Surf.Metal, 0.4f, 10);
                return;
            }
            if (Has(d, "wood", "장작"))
            {
                // 장작 더미: 바닥 받침 위에 통나무를 쌓는다
                float pw = Mathf.Min(w, dp) * 0.8f;
                Col(cols, f, 0, 0, 0, pw, 0.4f, pw);
                var log = new Color(0.6f, 0.45f, 0.25f);
                for (int row = 0; row < 3; row++)
                    for (int i = 0; i < 3 - row; i++)
                    {
                        float lx = (i - (2 - row) * 0.5f) * 0.14f;
                        k.Cyl(f.P(lx, 0.07f + row * 0.12f, 0), f.Rot * Quaternion.Euler(90f, 0, 0), pw, 0.065f, 0.065f, 8, Vary(rng, log, 0.1f), Surf.Bark, 1f, new Color(0.78f, 0.62f, 0.4f), true);
                    }
                for (int i = 0; i < 3; i++)
                    k.Cyl(f.P((i - 1) * 0.15f, 0.48f, 0), f.Rot * Quaternion.Euler(0, 0, 90f), 0.55f, 0.06f, 0.06f, 8, main, Surf.Bark, 1f, new Color(0.78f, 0.62f, 0.4f), true);
                return;
            }
            if (Has(d, "pot", "화분"))
            {
                float pd = Mathf.Min(w, dp) * 0.6f;
                k.Cyl(f.P(0, 0.225f, 0), f.Rot, 0.45f, pd * 0.4f, pd * 0.5f, 12, new Color(0.65f, 0.38f, 0.25f), Surf.Plaster, 0.3f, new Color(0.3f, 0.22f, 0.15f));
                KC(k, f, 0, 0.41f, 0, pd + 0.03f, 0.05f, new Color(0.6f, 0.34f, 0.22f), Surf.Plaster, 0.3f, 12);
                Col(cols, f, 0, 0, 0, pd, 0.45f, pd);
                KS(k, f, 0, 0.85f, 0, new Vector3(0.6f, 0.55f, 0.6f), main, Surf.Leaf, 11, 0.6f, 0.08f);
                KS(k, f, 0.15f, 1.15f, 0.1f, new Vector3(0.4f, 0.38f, 0.4f), Shade(main, 1.15f), Surf.Leaf, 12, 0.6f, 0.08f);
                KS(k, f, -0.12f, 1.05f, -0.1f, new Vector3(0.35f, 0.32f, 0.35f), Shade(main, 0.85f), Surf.Leaf, 13, 0.6f, 0.08f);
                return;
            }
            if (Has(d, "arch", "아치"))
            {
                var post = new Color(0.5f, 0.36f, 0.22f);
                foreach (var sx in new[] { -1f, 1f })
                {
                    KB(k, f, sx * (hw - 0.08f), 0, 0, 0.14f, 2.1f, 0.14f, post, Surf.Wood);
                    Col(cols, f, sx * (hw - 0.08f), 0, 0, 0.14f, 2.1f, 0.14f);
                    for (int i = 0; i < 4; i++) KS(k, f, sx * (hw - 0.08f), 0.4f + i * 0.45f, 0, Vector3.one * 0.32f, i % 2 == 0 ? main : Shade(main, 1.2f), Surf.Leaf, 20 + i, 0.6f, 0.08f);
                }
                KB(k, f, 0, 2.1f, 0, w, 0.12f, 0.16f, post, Surf.Wood);
                for (int i = 0; i < 4; i++) KS(k, f, (i - 1.5f) * w * 0.25f, 2.2f, 0, Vector3.one * 0.36f, i % 2 == 0 ? Shade(main, 1.1f) : main, Surf.Leaf, 30 + i, 0.6f, 0.08f);
                return;
            }
            if (Has(d, "cage", "새장"))
            {
                KC(k, f, 0, 0, 0, 0.3f, 0.9f, new Color(0.35f, 0.3f, 0.25f), Surf.Wood, 1f, 10);
                Col(cols, f, 0, 0, 0, 0.3f, 0.9f, 0.3f);
                KC(k, f, 0, 0.9f, 0, 0.5f, 0.04f, main, Surf.Metal, 0.3f, 14);
                for (int i = 0; i < 10; i++)
                {
                    float a = i * Mathf.PI / 5f;
                    KC(k, f, Mathf.Cos(a) * 0.23f, 0.94f, Mathf.Sin(a) * 0.23f, 0.015f, 0.5f, main, Surf.Metal, 0f, 4);
                }
                KS(k, f, 0, 1.44f, 0, new Vector3(0.5f, 0.3f, 0.5f), main, Surf.Metal, 9, 0.2f, 0f);
                KS(k, f, 0, 1.08f, 0, new Vector3(0.1f, 0.1f, 0.12f), new Color(0.95f, 0.85f, 0.35f), Surf.Plaster, 10, 0.2f, 0.03f);
                return;
            }
            if (Has(d, "globe", "지구본"))
            {
                KC(k, f, 0, 0, 0, 0.36f, 0.06f, new Color(0.4f, 0.3f, 0.2f), Surf.Wood, 1f, 14);
                Col(cols, f, 0, 0, 0, 0.36f, 0.06f, 0.36f);
                KC(k, f, 0, 0.06f, 0, 0.06f, 0.8f, new Color(0.45f, 0.35f, 0.25f), Surf.Wood, 0.5f, 8);
                KS(k, f, 0, 1.1f, 0, Vector3.one * 0.5f, main, Surf.Plaster, 14, 0.3f, 0f);
                KS(k, f, 0.08f, 1.16f, -0.12f, new Vector3(0.24f, 0.2f, 0.24f), new Color(0.4f, 0.65f, 0.35f), Surf.Plaster, 15, 0.3f, 0.03f);
                k.Cyl(f.P(0, 1.1f, 0), f.Rot * Quaternion.Euler(0, 0, 23f), 0.02f, 0.28f, 0.28f, 18, new Color(0.8f, 0.65f, 0.3f), Surf.Metal, 0f);
                cols.Solid(f.P(0, 0.7f, 0), new Vector3(0.4f, 1.4f, 0.4f));
                return;
            }
            // 모르는 가구: 아늑함만큼 높은 판자 상자에 주제 색 띠
            float hh = Mathf.Clamp(0.3f + (d.Decor?.Comfort ?? 3) * 0.12f, 0.3f, 1.6f);
            KB(k, f, 0, 0, 0, w * 0.85f, hh, dp * 0.85f, main, Surf.Wood);
            Col(cols, f, 0, 0, 0, w * 0.85f, hh, dp * 0.85f);
            KB(k, f, 0, hh, 0, w * 0.87f, 0.06f, dp * 0.87f, accent, Surf.Wood, 0.6f);
            KB(k, f, 0, 0, 0, w * 0.87f, 0.06f, dp * 0.87f, Shade(main, 0.7f), Surf.Wood, 0.6f);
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
