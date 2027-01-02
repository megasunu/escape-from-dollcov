using System.Collections.Generic;
using Dollcov.Core.Progress;
using UnityEngine;

namespace Dollcov.Game
{
    /// <summary>
    /// 건물 겉모습: 문 위 차양과 처마, 문등, 덧창과 꽃 상자, 실외기, 배수관, 담쟁이, 지붕 위 설비.
    /// 모두 보기만 하는 것이라 부딪히지 않고, 붙어 있는 벽이나 지붕이 숨을 때 함께 숨는다.
    /// </summary>
    public partial class RaidWorld
    {
        static readonly Color s_PipeGray = new Color(0.44f, 0.47f, 0.48f), s_UnitWhite = new Color(0.74f, 0.75f, 0.72f), s_DarkIron = new Color(0.17f, 0.18f, 0.19f), s_WarmLamp = new Color(1f, 0.86f, 0.58f);
        static readonly Color[] s_Awning =
        {
            new Color(0.68f, 0.25f, 0.2f), new Color(0.2f, 0.42f, 0.4f), new Color(0.26f, 0.36f, 0.56f), new Color(0.74f, 0.52f, 0.2f), new Color(0.46f, 0.28f, 0.42f),
        };
        static readonly Color[] s_Shutter = { new Color(0.28f, 0.42f, 0.4f), new Color(0.5f, 0.25f, 0.2f), new Color(0.3f, 0.36f, 0.5f), new Color(0.42f, 0.34f, 0.22f) };
        /// <summary>방금 만든 지붕에 놓인 것들의 자리 (서로 겹치지 않게). 기와지붕의 굴뚝은 y 가 1 이다.</summary>
        readonly List<Vector3> m_RoofVents = new List<Vector3>();

        static bool Homely(PlanLook k) => k == PlanLook.CreamHouse || k == PlanLook.BlueHouse || k == PlanLook.GreenHouse || k == PlanLook.Villa || k == PlanLook.Cabin || k == PlanLook.Manor;
        static bool Works(PlanLook k) => k == PlanLook.Factory || k == PlanLook.Metal;

        /// <summary>벽이나 지붕의 꾸밈을 모을 거푸집. 겉면이 벽과 같은 꾸밈은 아직 굽지 않은 벽 그물에 바로 담긴다.</summary>
        Mold DressOf(GameObject shell)
        {
            var m = new Mold();
            if (m_ShellMesh != null && m_Shell == shell)
            {
                m.Parts[m_ShellSurf] = m_ShellMesh;
                // 작은 집은 재질이 다른 꾸밈도 벽 그물에 함께 담아 그리는 횟수를 줄인다 (RaidHouses)
                if (m_House != null) m.All = m_ShellMesh;
            }
            return m;
        }

        /// <summary>꾸밈 그물을 벽이나 지붕에 붙인다 (벽 그물에 함께 담은 것은 벽을 구울 때 나온다).</summary>
        void Attach(Mold m, Transform to)
        {
            foreach (var part in m.Parts)
            {
                if (part.Value == m_ShellMesh) continue;
                var go = new GameObject("겉꾸밈");
                go.transform.SetParent(to, false);
                var mesh = part.Value.Bake("겉꾸밈");
                m_Meshes.Add(mesh);
                Skin(go, mesh, part.Key);
            }
        }

        /// <summary>바깥벽 한 토막의 꾸밈. side 는 벽 기준 바깥쪽(+1 또는 -1).</summary>
        void DressWall(GameObject wall, PlanBuilding b, WallStyle st, float len, float side, bool cornerA, bool cornerB, System.Random r)
        {
            if (wall == null || !Surfaces.Available || len < 1.2f || b.Look == PlanLook.Glasshouse) return;
            var m = DressOf(wall);
            float h = b.Height, half = PlanBuilding.WallThickness * 0.5f;
            // along: 벽을 따라, y: 땅에서, o: 벽에서 튀어나온 거리의 가운데
            void Box(float along, float y, float o, float wide, float high, float deep, Color c, Surf s = Surf.Metal, float tilt = 0f) => m.B(side * (half + o), y - h * 0.5f, along, deep, high, wide, c, s, 0, 0, side * tilt);
            var t = wall.transform;
            float end = len * 0.5f;

            // 배수관: 건물 모서리마다
            foreach (var (on, at) in new[] { (cornerA, -end + 0.28f), (cornerB, end - 0.28f) })
            {
                if (!on || len < 2.6f || m_House != null && !m_House.Spouts) continue;
                Box(at, h * 0.5f, 0.07f, 0.11f, h, 0.11f, s_PipeGray);
                Box(at, h - 0.12f, 0.12f, 0.3f, 0.24f, 0.22f, s_PipeGray * 0.9f);
                Box(at, h * 0.55f, 0.07f, 0.17f, 0.06f, 0.15f, s_PipeGray * 0.75f);
            }

            bool strip = st.Windows == 2;
            float spacing = strip ? 4.6f : 3.3f, ww = strip ? 2.6f : 1.15f;
            int n = Mathf.FloorToInt((len - 0.8f) / spacing);
            if (n < 1 && len >= ww + 1.2f) n = 1;
            if (n < 1) { if (m.Parts.Count > 0) Attach(m, t); return; }
            ww = Mathf.Min(ww, len / n - 0.9f);
            var shutter = s_Shutter[Mathf.Abs(Mathf.RoundToInt(b.X0 * 0.7f + b.Z0)) % s_Shutter.Length];

            for (int i = 0; i < n; i++)
            {
                float z = -end + len * (i + 0.5f) / n;
                var world = t.TransformPoint(new Vector3(0, 0, z));
                bool window = st.Windows > 0 && ww >= 0.7f;
                foreach (var p in m_NoWindow) if (new Vector2(p.x - world.x, p.z - world.z).magnitude < ww * 0.5f + 0.5f) window = false;
                if (!window || strip) continue;
                // 작은 집의 창 둘레는 RaidHouses 가 그린다 (난수는 예전과 같은 차례로 뽑는다)
                if (m_House != null) { if (Homely(b.Look) && r.Next(100) < 45) r.Next(2); continue; }
                if (Homely(b.Look))
                {
                    // 덧창과 꽃 상자
                    foreach (float s in new[] { -1f, 1f })
                    {
                        Box(z + s * (ww * 0.5f + 0.3f), 1.55f, 0.035f, 0.36f, 1.24f, 0.05f, shutter);
                        for (int k = 0; k < 4; k++) Box(z + s * (ww * 0.5f + 0.3f), 1.14f + k * 0.27f, 0.065f, 0.28f, 0.04f, 0.03f, shutter * 0.72f);
                    }
                    if (r.Next(100) < 45)
                    {
                        Box(z, 0.78f, 0.15f, ww, 0.2f, 0.22f, new Color(0.42f, 0.3f, 0.2f));
                        var bloom = r.Next(2) == 0 ? new Color(0.78f, 0.34f, 0.36f) : new Color(0.86f, 0.74f, 0.36f);
                        for (int k = 0; k < 4; k++) { float a = z - ww * 0.36f + k * ww * 0.24f; Box(a, 0.93f, 0.15f, 0.2f, 0.16f, 0.2f, new Color(0.28f, 0.4f, 0.2f)); Box(a + 0.04f, 1.03f, 0.17f, 0.09f, 0.08f, 0.09f, bloom); }
                    }
                }
                else if (b.Look == PlanLook.Shop || b.Look == PlanLook.Hotel)
                {
                    // 창 위 줄무늬 차양
                    var cloth = s_Awning[Mathf.Abs(Mathf.RoundToInt(b.X0 + b.Z0 * 0.3f)) % s_Awning.Length];
                    for (int k = 0; k < 5; k++) Box(z + (k - 2) * 0.32f, 2.36f, 0.36f, 0.32f, 0.05f, 0.8f, k % 2 == 0 ? cloth : s_China, Surf.Plaster, -24f);
                }
            }

            // 창과 창 사이
            for (int i = 1; i < n; i++)
            {
                float z = -end + len * i / n;
                int roll = r.Next(100);
                TakeSlot(b, strip, z, roll);
                if (b.Look == PlanLook.Stone || b.Look == PlanLook.Manor || b.Look == PlanLook.Chapel)
                {
                    Box(z, h * 0.5f, 0.08f, 0.42f, h, 0.16f, st.Trim * 0.95f, Surf.Concrete);
                    Box(z, h - 0.2f, 0.12f, 0.6f, 0.26f, 0.24f, st.Trim, Surf.Concrete);
                    Box(z, 0.2f, 0.12f, 0.6f, 0.4f, 0.24f, st.Trim * 0.85f, Surf.Concrete);
                }
                else if (b.Look == PlanLook.Glass) Box(z, h * 0.5f, 0.1f, 0.12f, h, 0.2f, st.Trim);
                else if (strip)
                {
                    Box(z, h * 0.5f, 0.06f, 0.2f, h, 0.12f, st.Trim);
                    if (roll < 30) { Box(z + 0.9f, 1.7f, 0.05f, 0.9f, 0.7f, 0.1f, s_DarkIron); for (int k = 0; k < 4; k++) Box(z + 0.9f, 1.46f + k * 0.16f, 0.1f, 0.84f, 0.05f, 0.1f, s_PipeGray, Surf.Metal, 25f); }
                    else if (roll < 50) { Box(z - 0.7f, 1.5f, 0.12f, 0.5f, 0.7f, 0.24f, new Color(0.62f, 0.62f, 0.56f)); Box(z - 0.7f, h * 0.5f + 0.9f, 0.05f, 0.06f, h - 1.9f, 0.06f, s_DarkIron); }
                    else if (roll < 66) Lamp(z);
                }
                else if (h >= 3f && roll < (Homely(b.Look) ? 14 : 42))
                {
                    // 실외기: 받침대 위 바람개비 상자
                    Box(z, 2.5f, 0.26f, 0.86f, 0.62f, 0.36f, s_UnitWhite);
                    Box(z - 0.12f, 2.5f, 0.45f, 0.5f, 0.5f, 0.02f, s_DarkIron); Box(z - 0.12f, 2.5f, 0.465f, 0.4f, 0.07f, 0.02f, s_PipeGray); Box(z - 0.12f, 2.5f, 0.465f, 0.07f, 0.4f, 0.02f, s_PipeGray);
                    Box(z, 2.15f, 0.24f, 0.96f, 0.05f, 0.44f, s_DarkIron); Box(z + 0.5f, 1.3f, 0.03f, 0.05f, 2f, 0.05f, s_UnitWhite * 0.85f);
                }
                else if (roll < 60) { Box(z, 1.45f, 0.08f, 0.36f, 0.5f, 0.16f, new Color(0.6f, 0.61f, 0.57f)); Box(z, 1.52f, 0.165f, 0.18f, 0.18f, 0.02f, s_DarkIron); Box(z, 0.6f, 0.03f, 0.04f, 1.2f, 0.04f, s_DarkIron); }
                else if (roll < 74) Lamp(z);
                else if (roll > 88 && !Snowy)
                {
                    // 담쟁이
                    int leaf = 7 + r.Next(5);
                    for (int k = 0; k < leaf; k++)
                    {
                        float up = k / (float)leaf, a = z + ((float)r.NextDouble() - 0.5f) * Mathf.Lerp(1.5f, 0.6f, up), y = Mathf.Lerp(0.15f, h - 0.6f, up), size = Mathf.Lerp(0.9f, 0.5f, up);
                        m.S(side * (half + 0.05f), y - h * 0.5f, a, 0.24f, size, size, new Color(0.26f, 0.38f, 0.19f) * Mathf.Lerp(0.8f, 1.15f, up), Surf.Leaf, 0.12f, false, k + 3);
                    }
                }
            }
            void Lamp(float z)
            {
                Box(z, 2.5f, 0.2f, 0.06f, 0.06f, 0.4f, s_DarkIron); Box(z, 2.46f, 0.42f, 0.34f, 0.08f, 0.34f, s_DarkIron); Box(z, 2.39f, 0.42f, 0.2f, 0.08f, 0.2f, s_WarmLamp);
            }
            if (m.Parts.Count > 0) Attach(m, t);
        }

        /// <summary>
        /// 안쪽 칸막이벽에 거는 것: 액자, 벽시계, 게시판, 소화기, 연장판, 표지. 건물 갈래에 따라 다르고 벽이 숨을 때 함께 숨는다.
        /// 벽 하나에 그물이 많아야 하나만 늘도록 질감은 한 가지만 쓴다 (회벽이면 벽 그물에 함께 담겨 늘지 않는다).
        /// </summary>
        void HangInside(GameObject wall, PlanBuilding b, float len, System.Random r, float outer = 0f, bool windows = false)
        {
            if (wall == null || !Surfaces.Available || len < 1.6f || b.Look == PlanLook.Glasshouse) return;
            var m = DressOf(wall);
            float h = b.Height, half = PlanBuilding.WallThickness * 0.5f;
            // 바깥벽은 안쪽 면에만, 창과 창 사이에 건다 (창 자리는 DressWall 과 같은 셈)
            float spacing = outer != 0f && PlanLookOf(b.Look).Wall.Windows == 2 ? 4.6f : 3.3f;
            int panes = Mathf.FloorToInt((len - 0.8f) / spacing);
            if (outer != 0f && windows && panes < 2) return;
            foreach (float side in new[] { -1f, 1f })
            {
                if (outer != 0f && side == outer) continue;
                bool between = outer != 0f && windows;
                int slots = between ? panes - 1 : Mathf.Max(1, Mathf.FloorToInt(len / 3f));
                for (int i = 0; i < slots; i++)
                {
                    if (r.Next(100) >= (between ? 60 : 46)) continue;
                    float at = between ? -len * 0.5f + len * (i + 1f) / panes : -len * 0.5f + len * (i + 0.5f) / slots + (r.Next(-20, 21) * 0.01f);
                    if (outer != 0f)
                    {
                        // 칸막이가 와 닿는 자리에는 걸지 않는다
                        var world = wall.transform.TransformPoint(new Vector3(0, 0, at));
                        if (m_NoWindow.Exists(p => new Vector2(p.x - world.x, p.z - world.z).magnitude < 0.95f)) continue;
                    }
                    float s = side;
                    TakeHung(wall, side, at);
                    void Box(float along, float y, float o, float wide, float high, float deep, Color c, float lean = 0f) => m.B(s * (half + o), y - h * 0.5f, at + along, deep, high, wide, c, Surf.Plaster, lean);
                    int roll = r.Next(100);
                    if (roll < 14) Clock();
                    else if (Works(b.Look)) { if (roll < 44) Tools(); else if (roll < 74) Warning(); else Extinguisher(); }
                    else if (b.Look == PlanLook.Hospital || b.Look == PlanLook.Lab) { if (roll < 40) Board(); else if (roll < 62) Chart(); else if (roll < 82) Cross(); else Extinguisher(); }
                    else if (b.Look == PlanLook.Office || b.Look == PlanLook.Glass || b.Look == PlanLook.Shop) { if (roll < 46) Board(); else if (roll < 78) Poster(); else Extinguisher(); }
                    else { if (roll < 62) Picture(0f, 0.62f + r.Next(4) * 0.12f); else if (roll < 84) { Picture(-0.48f, 0.4f); Picture(0.1f, 0.4f); Picture(0.62f, 0.34f); } else Shelf(); }

                    void Clock()
                    {
                        // 벽을 보고 누운 둥근 판과 바늘
                        m.C(s * (half + 0.03f), 2.05f - h * 0.5f, at, 0.06f, 0.26f, 0.26f, s_DarkIron, Surf.Plaster, 0, 90, 14); m.C(s * (half + 0.035f), 2.05f - h * 0.5f, at, 0.07f, 0.22f, 0.22f, s_China, Surf.Plaster, 0, 90, 14);
                        Box(0.05f, 2.08f, 0.075f, 0.12f, 0.03f, 0.02f, s_DarkIron); Box(0, 2.12f, 0.075f, 0.03f, 0.16f, 0.02f, s_DarkIron);
                    }
                    void Picture(float off, float wide)
                    {
                        float high = wide * (r.Next(2) == 0 ? 0.76f : 1.2f), y = 1.72f, lean = r.Next(6) == 0 ? 7f : 0f;
                        var frame = r.Next(2) == 0 ? new Color(0.4f, 0.28f, 0.17f) : new Color(0.62f, 0.5f, 0.26f);
                        Box(off, y, 0.025f, wide, high, 0.05f, frame, lean); Box(off, y, 0.035f, wide - 0.1f, high - 0.1f, 0.05f, new Color(0.82f, 0.79f, 0.7f), lean);
                        // 풍경이나 인형 얼굴
                        if (r.Next(3) > 0) { var sky = new Color(0.5f, 0.62f, 0.7f); Box(off, y + high * 0.13f, 0.042f, wide - 0.18f, high * 0.42f, 0.05f, sky, lean); Box(off, y - high * 0.2f, 0.044f, wide - 0.18f, high * 0.24f, 0.05f, new Color(0.36f, 0.46f, 0.28f), lean); }
                        else { Box(off, y, 0.042f, wide - 0.18f, high - 0.18f, 0.05f, new Color(0.34f, 0.26f, 0.3f), lean); Box(off, y - 0.02f, 0.05f, wide * 0.34f, high * 0.4f, 0.05f, s_Skin, lean); Box(off, y + high * 0.17f, 0.054f, wide * 0.42f, high * 0.16f, 0.05f, new Color(0.45f, 0.3f, 0.2f), lean); }
                    }
                    void Board()
                    {
                        Box(0, 1.65f, 0.025f, 1.3f, 0.85f, 0.05f, new Color(0.45f, 0.33f, 0.21f)); Box(0, 1.65f, 0.035f, 1.2f, 0.75f, 0.05f, new Color(0.66f, 0.53f, 0.36f));
                        for (int k = r.Next(4, 8); k > 0; k--) Box(r.Next(-48, 49) * 0.01f, 1.65f + r.Next(-22, 23) * 0.01f, 0.05f, 0.2f, 0.26f, 0.03f, k % 4 == 0 ? new Color(0.86f, 0.76f, 0.42f) : k % 4 == 1 ? new Color(0.66f, 0.76f, 0.8f) : s_China, r.Next(-9, 10));
                    }
                    void Poster()
                    {
                        var c = s_Awning[r.Next(s_Awning.Length)]; float lean = r.Next(-3, 4);
                        Box(0, 1.6f, 0.012f, 0.72f, 1f, 0.02f, s_China, lean); Box(0, 1.72f, 0.018f, 0.62f, 0.6f, 0.02f, c, lean); Box(0, 1.72f, 0.024f, 0.26f, 0.34f, 0.02f, s_Skin, lean); Box(0, 1.28f, 0.018f, 0.5f, 0.08f, 0.02f, c * 0.7f, lean); Box(0, 1.17f, 0.018f, 0.36f, 0.05f, 0.02f, s_DarkIron, lean);
                    }
                    void Chart()
                    {
                        Box(0, 1.65f, 0.015f, 0.56f, 0.95f, 0.03f, s_China);
                        for (int k = 0; k < 5; k++) for (int q = 0; q <= k; q++) Box((q - k * 0.5f) * (0.14f - k * 0.012f), 2f - k * 0.16f, 0.032f, 0.1f - k * 0.015f, 0.1f - k * 0.015f, 0.01f, s_DarkIron);
                    }
                    void Cross()
                    {
                        Box(0, 1.9f, 0.03f, 0.5f, 0.5f, 0.06f, s_China); Box(0, 1.9f, 0.05f, 0.34f, 0.12f, 0.05f, new Color(0.72f, 0.2f, 0.2f)); Box(0, 1.9f, 0.05f, 0.12f, 0.34f, 0.05f, new Color(0.72f, 0.2f, 0.2f));
                    }
                    void Warning()
                    {
                        Box(0, 1.8f, 0.015f, 0.8f, 0.5f, 0.03f, new Color(0.82f, 0.66f, 0.2f)); for (int k = 0; k < 4; k++) Box(-0.3f + k * 0.2f, 1.62f, 0.032f, 0.08f, 0.1f, 0.02f, s_DarkIron, 28f);
                        Box(0, 1.9f, 0.032f, 0.56f, 0.08f, 0.02f, s_DarkIron); Box(0, 1.78f, 0.032f, 0.4f, 0.05f, 0.02f, s_DarkIron);
                    }
                    void Extinguisher()
                    {
                        Box(0, 0.95f, 0.1f, 0.18f, 0.5f, 0.18f, new Color(0.72f, 0.18f, 0.15f)); Box(0, 1.24f, 0.1f, 0.08f, 0.1f, 0.08f, s_DarkIron); Box(0.08f, 1.1f, 0.12f, 0.04f, 0.32f, 0.04f, s_DarkIron); Box(0, 1.62f, 0.015f, 0.26f, 0.26f, 0.02f, new Color(0.72f, 0.18f, 0.15f)); Box(0, 1.62f, 0.022f, 0.1f, 0.16f, 0.02f, s_China);
                    }
                    void Tools()
                    {
                        Box(0, 1.6f, 0.02f, 1.5f, 0.8f, 0.04f, new Color(0.5f, 0.42f, 0.3f));
                        for (int k = 0; k < 6; k++) { float a = -0.62f + k * 0.25f; Box(a, 1.6f, 0.05f, 0.05f, 0.4f, 0.03f, k % 2 == 0 ? new Color(0.6f, 0.36f, 0.2f) : s_PipeGray); Box(a, 1.8f, 0.055f, k % 3 == 0 ? 0.2f : 0.1f, 0.09f, 0.04f, s_DarkIron); }
                    }
                    void Shelf()
                    {
                        Box(0, 1.6f, 0.12f, 1.1f, 0.05f, 0.24f, new Color(0.45f, 0.32f, 0.2f));
                        for (int k = 0; k < 7; k++) Box(-0.44f + k * 0.12f, 1.62f + 0.13f + k % 3 * 0.015f, 0.11f, 0.08f, 0.25f + k % 3 * 0.03f, 0.17f, s_Awning[(k + r.Next(3)) % s_Awning.Length] * 0.9f); Box(0.44f, 1.72f, 0.12f, 0.14f, 0.2f, 0.14f, s_China);
                    }
                }
            }
            if (m.Parts.Count > 0) Attach(m, wall.transform);
        }

        /// <summary>바깥문 둘레: 차양이나 처마, 문등, 디딤돌. 문 위 벽에 붙어 함께 숨는다.</summary>
        void DressDoor(GameObject lintel, PlanBuilding b, HouseLook look, float width, float side)
        {
            if (lintel == null || !Surfaces.Available) return;
            if (m_House != null) { PorchHouse(lintel, b, width, side); return; }
            var m = DressOf(lintel);
            float h = b.Height, mid = 2.5f + (h - 2.5f) * 0.5f, half = PlanBuilding.WallThickness * 0.5f;
            void Box(float along, float y, float o, float wide, float high, float deep, Color c, Surf s = Surf.Metal, float tilt = 0f) => m.B(side * (half + o), y - mid, along, deep, high, wide, c, s, 0, 0, side * tilt);
            void SideLamps(float along)
            {
                foreach (float s in new[] { -1f, 1f }) { Box(s * along, 2.1f, 0.08f, 0.14f, 0.3f, 0.16f, s_DarkIron); Box(s * along, 2.08f, 0.12f, 0.1f, 0.2f, 0.14f, s_WarmLamp); }
            }
            int pick = Mathf.Abs(Mathf.RoundToInt(b.X0 + b.Z0 * 0.3f)) % s_Awning.Length;
            float wd = width + 0.9f;
            // 디딤돌과 신발 털개
            Box(0, 0.05f, 0.5f, width + 0.4f, 0.1f, 1f, new Color(0.56f, 0.55f, 0.51f), Surf.Concrete);
            if (!Works(b.Look)) Box(0, 0.11f, 0.45f, width * 0.6f, 0.02f, 0.6f, Homely(b.Look) ? new Color(0.4f, 0.3f, 0.2f) : new Color(0.26f, 0.28f, 0.29f), Surf.Plaster);

            if (b.Look == PlanLook.Shop || b.Look == PlanLook.Hotel)
            {
                var cloth = s_Awning[pick];
                int n = Mathf.Max(4, Mathf.RoundToInt(wd / 0.36f));
                for (int k = 0; k < n; k++)
                {
                    float a = -wd * 0.5f + wd * (k + 0.5f) / n;
                    var c = k % 2 == 0 ? cloth : s_China;
                    Box(a, 2.72f, 0.66f, wd / n, 0.05f, 1.42f, c, Surf.Plaster, -20f); Box(a, 2.38f, 1.32f, wd / n, 0.2f, 0.04f, c, Surf.Plaster);
                }
                // 간판: 판 위에 가게 무늬
                float sy = Mathf.Min(h - 0.4f, 3.45f);
                if (h >= 3.8f)
                {
                    float sw = Mathf.Max(wd, 3.2f);
                    Box(0, sy, 0.1f, sw, 0.62f, 0.14f, cloth * 0.7f); Box(0, sy, 0.18f, sw - 0.14f, 0.48f, 0.03f, s_China);
                    Box(-sw * 0.5f + 0.42f, sy, 0.2f, 0.3f, 0.3f, 0.03f, cloth); for (int k = 0; k < 4; k++) { float a = -sw * 0.5f + 0.95f + k * 0.5f; Box(a, sy + 0.08f, 0.2f, 0.3f, 0.06f, 0.03f, s_DarkIron); Box(a - 0.1f, sy, 0.2f, 0.06f, 0.24f, 0.03f, s_DarkIron); Box(a + 0.04f, sy - 0.09f, 0.2f, 0.24f, 0.05f, 0.03f, s_DarkIron); }
                }
                SideLamps(width * 0.5f + 0.3f);
            }
            else if (Homely(b.Look) || b.Look == PlanLook.Brick || b.Look == PlanLook.Chapel)
            {
                // 작은 처마와 받침
                var tile = look.Roof.Metal ? new Color(0.36f, 0.33f, 0.31f) : look.Roof.Color;
                Box(0, 2.78f, 0.55f, wd, 0.1f, 1.24f, tile, Surf.RoofTile, -17f); Box(0, 2.6f, 1.12f, wd, 0.1f, 0.08f, look.Wall.Trim, Surf.Wood);
                foreach (float s in new[] { -1f, 1f }) { Box(s * (wd * 0.5f - 0.1f), 2.36f, 0.4f, 0.09f, 0.09f, 1f, look.Wall.Trim, Surf.Wood, 42f); Box(s * (wd * 0.5f - 0.1f), 2.4f, 0.05f, 0.1f, 0.8f, 0.1f, look.Wall.Trim, Surf.Wood); }
                SideLamps(width * 0.5f + 0.3f);
            }
            else if (Works(b.Look))
            {
                Box(0, 2.72f, 0.5f, wd, 0.07f, 1f, new Color(0.3f, 0.33f, 0.34f), Surf.Metal, -8f);
                Box(0, 2.95f, 0.3f, 0.06f, 0.06f, 0.6f, s_DarkIron); Box(0, 2.93f, 0.6f, 0.4f, 0.1f, 0.4f, new Color(0.72f, 0.56f, 0.18f)); Box(0, 2.86f, 0.6f, 0.26f, 0.06f, 0.26f, s_WarmLamp);
                // 조심 줄무늬
                foreach (float s in new[] { -1f, 1f }) for (int k = 0; k < 6; k++) Box(s * (width * 0.5f + 0.16f), 0.25f + k * 0.4f, 0.03f, 0.16f, 0.4f, 0.04f, k % 2 == 0 ? new Color(0.78f, 0.6f, 0.16f) : s_DarkIron);
            }
            else
            {
                // 평평한 현관 지붕과 매다는 줄
                Box(0, 2.76f, 0.8f, wd + 0.6f, 0.16f, 1.6f, look.Wall.Trim, Surf.Concrete); Box(0, 2.76f, 1.61f, wd + 0.6f, 0.1f, 0.03f, look.Wall.Band);
                Box(0, 2.66f, 0.8f, wd * 0.6f, 0.05f, 0.3f, s_WarmLamp);
                if (h > 3.4f) foreach (float s in new[] { -1f, 1f }) Box(s * wd * 0.42f, 3.1f, 0.7f, 0.05f, 0.05f, 1.5f, s_DarkIron, Surf.Metal, -24f);
                if (b.Look == PlanLook.Hospital)
                {
                    float y = 3.2f; var green = new Color(0.2f, 0.52f, 0.42f);
                    Box(0, y, 1.5f, 0.9f, 0.8f, 0.08f, s_China); Box(0, y, 1.56f, 0.6f, 0.18f, 0.05f, green); Box(0, y, 1.56f, 0.18f, 0.6f, 0.05f, green);
                }
                SideLamps(width * 0.5f + 0.35f);
            }
            Attach(m, lintel.transform);
        }

        /// <summary>지붕 위: 평지붕에는 냉각기·물탱크·풍관·난간 화단, 기와지붕에는 안테나·천창·햇빛판.</summary>
        void DressRoof(GameObject roof, PlanBuilding b, HouseLook look, float w, float d, System.Random r)
        {
            if (roof == null || !Surfaces.Available || b.Look == PlanLook.Glasshouse) return;
            var m = DressOf(roof);
            const float top = 0.15f;
            if (!look.Roof.Metal)
            {
                float rise = Mathf.Min(w, d) * 0.16f; bool alongX = w >= d;
                float hs = Mathf.Min(w, d) * 0.5f, run = Mathf.Abs(w - d) * 0.5f, ang = Mathf.Atan2(rise, hs) * Mathf.Rad2Deg;
                // 비탈 위의 판: a 는 용마루를 따라, f 는 처마(0)에서 용마루(1)까지, up 은 비탈의 어느 쪽
                void Slab(float a, float f, float up, float wide, float deep, float high, float lift, Color c, float tex = 0.5f)
                {
                    float o = -up * hs * (1f - f), y = top + rise * f + lift;
                    m_RoofVents.Add(alongX ? new Vector3(a, 0, o) : new Vector3(o, 0, a));
                    if (alongX) m.B(a, y, o, wide, high, deep, c, Surf.Metal, up > 0 ? -ang : ang, 0, 0, tex); else m.B(o, y, a, deep, high, wide, c, Surf.Metal, 0, 0, up > 0 ? ang : -ang, tex);
                }
                float edge = Mathf.Max(0.6f, run - 0.8f);
                int kind = r.Next(4);
                if (kind == 0) for (int i = 0; i < 3; i++) { float a = -1.3f + i * 1.3f; Slab(a, 0.5f, 1, 1.2f, 1.8f, 0.06f, 0.1f, s_PipeGray); Slab(a, 0.5f, 1, 1.1f, 1.7f, 0.06f, 0.13f, new Color(0.1f, 0.15f, 0.26f), 0f); }
                if (kind == 1 || kind == 2) for (int i = 0; i < 2; i++) { float a = (i * 2 - 1) * Mathf.Min(edge, 2.6f); Slab(a, 0.45f, kind == 1 ? 1 : -1, 1f, 1.2f, 0.14f, 0.06f, look.Wall.Trim); Slab(a, 0.45f, kind == 1 ? 1 : -1, 0.8f, 1f, 0.06f, 0.14f, s_Glass, 0f); }
                // 텔레비전 안테나
                if (r.Next(100) < 55)
                {
                    float a = (float)(r.NextDouble() - 0.5) * edge, y = top + rise;
                    float x = alongX ? a : 0, z = alongX ? 0 : a;
                    m_RoofVents.Add(new Vector3(x, 0, z));
                    m.C(x, y + 0.9f, z, 1.8f, 0.03f, 0.025f, s_DarkIron); m.B(x, y + 1.7f, z, 1.5f, 0.03f, 0.03f, s_PipeGray); for (int k = 0; k < 5; k++) m.B(x - 0.6f + k * 0.3f, y + 1.7f, z, 0.025f, 0.025f, 0.8f - k * 0.1f, s_PipeGray);
                }
                // 처마 물받이
                if (m_House == null) foreach (float s in new[] { -1f, 1f }) { m.B(0, top - 0.06f, s * (d * 0.5f + 0.06f), w + 0.2f, 0.12f, 0.14f, s_PipeGray); m.B(s * (w * 0.5f + 0.06f), top - 0.06f, 0, 0.14f, 0.12f, d, s_PipeGray); }
                Attach(m, roof.transform);
                return;
            }

            // 콘크리트 지붕은 겉면이 다른 설비도 지붕 그물에 함께 담아 그리는 횟수를 줄인다
            if (look.Roof.Top != null && look.Roof.Top.Masonry && m_Shell == roof) m.All = m_ShellMesh;
            // 평지붕: 채광창(가운데 0.6) 양쪽 띠에 설비를 늘어놓는다
            float lane = d * 0.4f + 0.1f, room = d * 0.2f - 0.7f;
            var used = m_RoofVents;
            bool Spot(float need, out float x, out float z)
            {
                x = z = 0;
                if (room < need) return false;
                for (int i = 0; i < 10; i++)
                {
                    x = ((float)r.NextDouble() - 0.5f) * (w - 3f - need); z = lane * (r.Next(2) == 0 ? -1 : 1);
                    bool free = true;
                    foreach (var u in used) if (Mathf.Abs(u.x - x) < need * 0.5f + 1.4f && u.z * z > 0) free = false;
                    if (free) { used.Add(new Vector3(x - need * 0.3f, 0, z)); used.Add(new Vector3(x + need * 0.3f, 0, z)); return true; }
                }
                return false;
            }
            void Cooler(float x, float z)
            {
                m.B(x, top + 0.5f, z, 2f, 0.9f, 1.3f, s_UnitWhite); m.B(x, top + 0.98f, z, 2.06f, 0.06f, 1.36f, s_PipeGray);
                foreach (float s in new[] { -0.5f, 0.5f }) { m.C(x + s, top + 1.04f, z, 0.08f, 0.42f, 0.42f, s_DarkIron, Surf.Metal, 0, 0, 12); m.B(x + s, top + 1.1f, z, 0.76f, 0.03f, 0.09f, s_PipeGray); m.B(x + s, top + 1.1f, z, 0.09f, 0.03f, 0.76f, s_PipeGray); }
                m.B(x, top + 0.12f, z - 0.8f, 0.14f, 0.14f, 0.9f, s_DarkIron);
                foreach (float s in new[] { -0.5f, 0.5f }) m_RoofFans.Add(new Vector4(x + s, top + 1.13f, z, 0.37f));
            }
            int units = Mathf.Clamp(Mathf.RoundToInt(w / 14f), 1, 5);
            for (int i = 0; i < units; i++)
            {
                if (!Spot(2.1f, out float x, out float z)) { if (Spot(1.35f, out x, out z)) Cooler(x, z); continue; }
                switch (Works(b.Look) ? r.Next(3) : 3 + r.Next(4))
                {
                    case 0: // 회전 환기통
                        for (int k = -1; k < 2; k++) { m.C(x + k * 0.95f, top + 0.4f, z, 0.8f, 0.22f, 0.22f, s_PipeGray); m.S(x + k * 0.95f, top + 1f, z, 0.78f, 0.66f, 0.78f, new Color(0.62f, 0.64f, 0.65f), Surf.Metal); m_RoofFans.Add(new Vector4(x + k * 0.95f, top + 1f, z, -0.4f)); }
                        break;
                    case 1: // 굽은 굴뚝
                        m.C(x, top + 1.1f, z, 2.2f, 0.4f, 0.36f, new Color(0.48f, 0.4f, 0.34f), Surf.Metal, 0, 0, 12); m.C(x, top + 2.24f, z, 0.12f, 0.48f, 0.48f, s_DarkIron, Surf.Metal, 0, 0, 12); m.B(x + 0.9f, top + 0.4f, z, 1.4f, 0.5f, 0.6f, s_PipeGray);
                        LiveFlue(roof, b, new Vector3(x, top + 2.3f, z));
                        break;
                    case 2: case 3: Cooler(x, z); break;
                    case 4: // 물탱크
                        m.C(x, top + 1.25f, z, 1.6f, 0.92f, 0.92f, new Color(0.74f, 0.64f, 0.4f), Surf.Plaster, 0, 0, 14); m.C(x, top + 2.16f, z, 0.24f, 0.95f, 0.2f, new Color(0.66f, 0.56f, 0.34f), Surf.Plaster, 0, 0, 14);
                        foreach (float a in new[] { -0.55f, 0.55f }) foreach (float c in new[] { -0.55f, 0.55f }) m.B(x + a, top + 0.24f, z + c, 0.1f, 0.48f, 0.1f, s_DarkIron);
                        break;
                    case 5: // 풍관
                        m.B(x, top + 0.45f, z, 2.6f, 0.5f, 0.55f, s_PipeGray); m.B(x - 1.05f, top + 0.2f, z + 0.3f, 0.55f, 0.5f, 1.1f, s_PipeGray * 0.92f); for (int k = -1; k < 2; k++) m.B(x + k * 0.8f, top + 0.45f, z, 0.07f, 0.58f, 0.63f, s_PipeGray * 0.7f); m.C(x + 1.1f, top + 0.95f, z, 0.6f, 0.22f, 0.22f, s_PipeGray); m.C(x + 1.1f, top + 1.32f, z, 0.16f, 0.36f, 0.06f, s_DarkIron);
                        break;
                    default: // 접시 안테나
                        m.C(x, top + 0.5f, z, 1f, 0.07f, 0.06f, s_DarkIron); m.C(x, top + 1.1f, z + 0.12f, 0.26f, 0.12f, 0.7f, s_China, Surf.Metal, 50, 0, 14); m.S(x, top + 1.6f, z + 0.62f, 0.12f, 0.12f, 0.12f, s_DarkIron);
                        break;
                }
            }
            // 지붕 나들문
            if (!Works(b.Look) && w > 26f && d > 22f)
            {
                float x = w * 0.5f - 3.4f, z = d * 0.5f - 2.4f;
                m.B(x, top + 1.2f, z, 3f, 2.4f, 2.4f, look.Wall.Body, Surf.Concrete); m.B(x, top + 2.46f, z, 3.4f, 0.14f, 2.8f, look.Wall.Trim, Surf.Concrete); m.B(x, top + 1f, z - 1.22f, 1f, 2f, 0.06f, new Color(0.34f, 0.4f, 0.38f));
            }
            // 숙박 건물과 사무 건물의 난간 화단
            if (b.Look == PlanLook.Hotel || b.Look == PlanLook.Glass || b.Look == PlanLook.Shop)
                for (float x = -w * 0.5f + 2.2f; x < w * 0.5f - 2f; x += 3.4f)
                {
                    m.B(x, top + 0.28f, -d * 0.5f + 0.65f, 1.8f, 0.5f, 0.55f, new Color(0.45f, 0.36f, 0.27f), Surf.Wood);
                    for (int k = -1; k < 2; k++) m.S(x + k * 0.55f, top + 0.62f, -d * 0.5f + 0.65f, 0.66f, 0.56f, 0.6f, Snowy ? s_Snow : new Color(0.27f, 0.39f, 0.2f), Snowy ? Surf.Plaster : Surf.Leaf, 0.12f, false, k + 7);
                }
            if (b.Look == PlanLook.Hospital)
            {
                // 구조대가 알아보게 그린 십자
                float z = -lane, s = Mathf.Min(room, 2.4f);
                if (s > 0.9f) { m.B(0, top + 0.03f, z, s, 0.03f, s * 0.34f, new Color(0.24f, 0.55f, 0.46f), Surf.Plaster); m.B(0, top + 0.031f, z, s * 0.34f, 0.03f, s, new Color(0.24f, 0.55f, 0.46f), Surf.Plaster); }
            }
            if (m.Parts.Count > 0) Attach(m, roof.transform);
            LiveRoof(roof);
        }
    }
}
