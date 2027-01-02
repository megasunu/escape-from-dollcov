using System.Collections.Generic;
using Dollcov.Core.Progress;
using UnityEngine;

namespace Dollcov.Game
{
    /// <summary>
    /// 출격 중에 펴는 지도(M): 종이 지도 밑그림, 가 본 곳, 이름과 기호, 사용자가 남긴 표시, 방위와 거리 자.
    /// 밑그림과 기호는 출격하자마자 프레임마다 조금씩 그려 두어 처음 펼 때 멈칫하지 않으며, 같은 지도로 다시 나가면 그대로 쓴다.
    /// 이름 자리, 가 본 곳, 표시의 규칙은 Rules/Progress/MapTable.cs 에 있다.
    /// </summary>
    public sealed class RaidMapScreen
    {
        const int SheetSize = 1400;   // 700m 지도에서 1m 가 두 화소
        const float Band = MapSpread.Band, IconHalf = 15f;

        readonly RaidWorld m_World;
        readonly MapPaper m_Paper;
        readonly MapSeen m_Seen;
        readonly MapMarks m_Marks;
        readonly string m_MarksKey;
        MapWindow m_Win;
        bool m_Follow = true;
        int m_Kind;

        // 마우스: 눌러 끌면 옮기고, 끌지 않고 떼면 표시를 남긴다
        bool m_Pressing, m_Dragged;
        Vector2 m_PressAt, m_LastAt;

        /// <summary>지도, 지도를 두른 틀, 왼쪽 풀이 판의 자리 (화면 기준 단위).</summary>
        Rect m_Map, m_Frame, m_Panel;

        PlayerController Player => m_World.Player;

        public RaidMapScreen(RaidWorld world)
        {
            m_World = world;
            m_Paper = MapPaper.Of(world.Map.Layout);
            m_Win = new MapWindow { Half = RaidWorld.HalfSize, Side = 880f, Zoom = 1f };
            m_Seen = new MapSeen(m_Win.Half);
            m_MarksKey = "map_marks_" + world.Map.Id;
            m_Marks = MapMarks.Load(PlayerPrefs.GetString(m_MarksKey, ""), m_Win.Half);
            m_Prep = Prepare();
            Arrange(UiStyle.Width, UiStyle.Height);
            GameInput.MapHit = Over;
        }

        public void Close()
        {
            GameInput.MapHit = null;
            if (m_Veil != null) Object.Destroy(m_Veil);
        }

        // ── 미리 그려 두기 ──

        static Texture2D s_Icons, s_Arrows, s_Sheet, s_SheetSmall;
        static MapPlan s_SheetOf;
        static MapSheet s_Painter;
        static MapPlan s_PainterOf;

        IEnumerator<float> m_Prep;
        readonly System.Diagnostics.Stopwatch m_Watch = new System.Diagnostics.Stopwatch();
        Texture2D m_Veil;
        Color32[] m_VeilPx;

        bool SheetReady => s_Sheet != null && s_SheetOf == m_World.Map.Plan && m_World.Map.Plan != null;

        static Texture2D Upload(byte[] px, int w, int h, string name)
        {
            var t = new Texture2D(w, h, TextureFormat.RGBA32, false) { name = name, wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Bilinear, hideFlags = HideFlags.DontSave };
            t.LoadRawTextureData(px);
            t.Apply(false, true);
            return t;
        }

        IEnumerator<float> Prepare()
        {
            if (s_Icons == null)
            {
                int w = MapIcons.Cell * MapIcons.Cols, h = MapIcons.Cell * MapIcons.Rows;
                var px = new byte[w * h * 4];
                for (int k = 0; k < MapIcons.Cols * MapIcons.Rows; k++) { MapIcons.PaintIcon(px, k); yield return 0f; }
                s_Icons = Upload(px, w, h, "지도 기호");
                yield return 0f;
            }
            if (s_Arrows == null)
            {
                int w = MapIcons.ArrowCell * MapIcons.ArrowCols, h = MapIcons.ArrowCell * MapIcons.ArrowRows;
                var px = new byte[w * h * 4];
                for (int k = 0; k < MapIcons.Turns; k++) { MapIcons.PaintArrow(px, k); yield return 0f; }
                s_Arrows = Upload(px, w, h, "지도 화살표");
                yield return 0f;
            }
            var plan = m_World.Map.Plan;
            if (plan == null || SheetReady) yield break;
            // 지난 출격에서 그리다 만 것이 있으면 이어서 그린다
            if (s_Painter == null || s_PainterOf != plan) { s_Painter = new MapSheet(plan, SheetSize, m_World.Map.Layout); s_PainterOf = plan; }
            while (!s_Painter.Step()) yield return s_Painter.Progress;
            if (s_Sheet != null) Object.Destroy(s_Sheet);
            if (s_SheetSmall != null) Object.Destroy(s_SheetSmall);
            s_Sheet = null;
            s_SheetSmall = Upload(s_Painter.Small, SheetSize / 2, SheetSize / 2, "지도 밑그림 (작게)");
            yield return 1f;   // 큰 그림은 다음 프레임에 올린다
            s_Sheet = Upload(s_Painter.Pixels, SheetSize, SheetSize, "지도 밑그림");
            s_SheetOf = plan;
            s_Painter = null; s_PainterOf = null;
        }

        /// <summary>프레임마다: 밑그림을 조금 그리고, 걸은 자리를 적는다.</summary>
        public void Tick()
        {
            // 누른 채 지도를 접거나 멈춤 화면을 열면 없던 일로 (멈춘 동안 뗀 것을 이어 할 때 누른 것으로 쳐 표시가 남았다)
            if (!GameInput.MapShown || Time.timeScale <= 0f) m_Pressing = false;
            if (m_Prep != null)
            {
                // 한 프레임에 천분의 2초, 이미 펴 놓고 기다리는 중이면 천분의 8초까지
                float limit = GameInput.MapShown ? 8f : 2f;
                m_Watch.Restart();
                do
                {
                    if (!m_Prep.MoveNext()) { m_Prep = null; break; }
                    if (m_Prep.Current >= 1f) break;
                } while (m_Watch.Elapsed.TotalMilliseconds < limit);
            }
            var me = Player.transform.position;
            if (m_Seen.Walk(me.x, me.z)) m_SeenNew = true;
        }

        bool m_SeenNew = true;

        /// <summary>가 보지 않은 곳을 덮는 옅은 그늘. 걸은 자리가 늘었을 때만 지도를 편 동안 다시 올린다 (100×100 이라 싸다).</summary>
        void UpdateVeil()
        {
            if (!m_SeenNew && m_Veil != null) return;
            m_SeenNew = false;
            if (m_Veil == null)
            {
                m_Veil = new Texture2D(MapSeen.N, MapSeen.N, TextureFormat.RGBA32, false) { name = "가 보지 않은 곳", wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Bilinear, hideFlags = HideFlags.DontSave };
                m_VeilPx = new Color32[MapSeen.N * MapSeen.N];
            }
            var c = (Color32)(Rgb(m_Paper.Ink) * 0.7f);
            for (int i = 0; i < m_VeilPx.Length; i++) { c.a = (byte)((255 - m_Seen.Lit[i]) * 0.3f); m_VeilPx[i] = c; }
            m_Veil.SetPixels32(m_VeilPx);
            m_Veil.Apply(false);
        }

        // ── 자리와 마우스 ──

        /// <summary>지금 화면 크기에 맞는 자리.</summary>
        void Arrange(float W, float H)
        {
            var p = MapSpread.Fit(W, H, m_World.Extractions.Count);
            m_Map = new Rect(p.X, p.Y, p.Side, p.Side);
            m_Frame = new Rect(p.X - Band, p.Y - Band - MapSpread.Head, p.Side + Band + MapSpread.Rim, p.Side + Band + MapSpread.Head + MapSpread.Rim);
            m_Panel = new Rect(p.PanelX, p.PanelY, MapSpread.PanelW, MapSpread.PanelH);
            m_Win.Side = p.Side;
        }

        bool Over()
        {
            var m = UiStyle.MouseRef;
            return m_Frame.Contains(m) || m_Panel.Contains(m);
        }

        float Reach => 20f / m_Win.Unit;

        /// <summary>지도를 펴 놓은 동안의 휠과 마우스.</summary>
        public void TickShown()
        {
            Arrange(UiStyle.Width, UiStyle.Height);
            var mouse = UiStyle.MouseRef;
            var at = mouse - m_Map.position;
            float turn = GameInput.ThrowHeld ? 0f : GameInput.Scroll;
            if (Mathf.Abs(turn) > 0.01f) Zoom(turn > 0f ? 1.25f : 0.8f, m_Map.Contains(mouse) ? at : m_Map.size * 0.5f);

            if (GameInput.MapPressed(0))
            {
                if (m_Panel.Contains(mouse)) PressPanel(mouse);
                else if (m_Map.Contains(mouse)) { m_Pressing = true; m_Dragged = false; m_PressAt = m_LastAt = mouse; }
            }
            if (m_Pressing && GameInput.MapHeld(0))
            {
                if ((mouse - m_PressAt).sqrMagnitude > 49f) m_Dragged = true;
                if (m_Dragged && mouse != m_LastAt)
                {
                    if (m_Win.Zoom > 1f) m_Follow = false;
                    m_Win.Look(m_Win.X - (mouse.x - m_LastAt.x) / m_Win.Unit, m_Win.Z + (mouse.y - m_LastAt.y) / m_Win.Unit);
                    m_LastAt = mouse;
                }
            }
            else if (m_Pressing)
            {
                m_Pressing = false;
                if (!m_Dragged) PressMap(m_PressAt - m_Map.position, false);
            }
            if (GameInput.MapPressed(1) && m_Map.Contains(mouse)) PressMap(at, true);

            if (m_Follow) { var me = Player.transform.position; m_Win.Look(me.x, me.z); }
            else m_Win.Look(m_Win.X, m_Win.Z);
        }

        /// <summary>주인공을 따라가는 동안에는 주인공 둘레를, 옮겨 놓은 뒤에는 마우스 밑을 키운다. 다 줄이면 다시 따라간다.</summary>
        void Zoom(float by, Vector2 at)
        {
            float z = Mathf.Clamp(m_Win.Zoom * by, 1f, MapWindow.MaxZoom);
            if (z < 1.05f) { z = 1f; m_Follow = true; }
            if (m_Follow) m_Win.Zoom = z; else m_Win.ZoomAt(at.x, at.y, z);
        }

        void PressMap(Vector2 at, bool onlyErase)
        {
            m_Win.ToMap(at.x, at.y, out float x, out float z);
            if (onlyErase && m_Marks.Near(x, z, Reach) < 0) return;
            if (!m_Marks.Press(x, z, m_Kind, Reach)) { Sfx.Play2D(Sfx.Empty, 0.5f); return; }   // 꽉 찼다는 것은 풀이 판의 개수 빛깔로 보인다
            MarksChanged();
        }

        void MarksChanged()
        {
            m_MarksVersion++;
            Sfx.Play2D(Sfx.UiClick, 0.5f);
            PlayerPrefs.SetString(m_MarksKey, m_Marks.Save());
            PlayerPrefs.Save();
        }

        int m_MarksVersion;

        // ── 그리기 ──

        static GUIStyle s_Name, s_Text;
        readonly List<MapName> m_Names = new List<MapName>();
        readonly List<int> m_Icons = new List<int>();
        readonly Dictionary<string, float> m_Wide = new Dictionary<string, float>();
        long m_NamesKey = long.MinValue;
        static readonly GUIContent s_Content = new GUIContent();

        static Color Rgb(int c, float a = 1f) => new Color((c >> 16 & 255) / 255f, (c >> 8 & 255) / 255f, (c & 255) / 255f, a);

        /// <summary>밤에는 같은 종이를 어둡고 푸르게 본다.</summary>
        Color Lit(Color c) => m_World.IsNight ? new Color(c.r * 0.72f, c.g * 0.77f, c.b * 0.9f, c.a) : c;

        static void DrawIcon(MapIcon k, float x, float y, float size)
        {
            if (s_Icons == null) { UiStyle.Fill(new Rect(x - size * 0.3f, y - size * 0.3f, size * 0.6f, size * 0.6f), k == MapIcon.ExitShut ? UiStyle.Bad : k == MapIcon.ExitOpen ? UiStyle.Good : UiStyle.Warn); return; }
            GUI.DrawTextureWithTexCoords(new Rect(x - size * 0.5f, y - size * 0.5f, size, size), s_Icons, new Rect((int)k % MapIcons.Cols / (float)MapIcons.Cols, (int)k / MapIcons.Cols / (float)MapIcons.Rows, 1f / MapIcons.Cols, 1f / MapIcons.Rows), true);
        }

        static void DrawArrow(float yaw, float x, float y, float size)
        {
            if (s_Arrows == null) { UiStyle.Fill(new Rect(x - 6f, y - 6f, 12f, 12f), UiStyle.Accent); return; }
            int k = MapIcons.TurnOf(yaw);
            GUI.DrawTextureWithTexCoords(new Rect(x - size * 0.5f, y - size * 0.5f, size, size), s_Arrows, new Rect(k % MapIcons.ArrowCols / (float)MapIcons.ArrowCols, k / MapIcons.ArrowCols / (float)MapIcons.ArrowRows, 1f / MapIcons.ArrowCols, 1f / MapIcons.ArrowRows), true);
        }

        static void Text(Rect r, string t, Color c, int size = 15, TextAnchor at = TextAnchor.MiddleLeft)
        {
            if (s_Text == null || s_Text.font != UiStyle.Small.font) s_Text = new GUIStyle(UiStyle.Small) { wordWrap = false, clipping = TextClipping.Overflow, padding = new RectOffset(0, 0, 0, 0), margin = new RectOffset(0, 0, 0, 0) };
            s_Text.fontSize = size; s_Text.alignment = at; s_Text.normal.textColor = c;
            GUI.Label(r, t, s_Text);
        }

        float WidthOf(string t, int size)
        {
            string key = size + t;
            if (m_Wide.TryGetValue(key, out float w)) return w;
            if (m_Wide.Count > 600) m_Wide.Clear();
            s_Name.fontSize = size;
            s_Content.text = t;
            return m_Wide[key] = s_Name.CalcSize(s_Content).x + 10f;
        }

        public void Draw(float W, float H)
        {
            if (Event.current.type != EventType.Repaint) return;
            Arrange(W, H);
            if (s_Name == null || s_Name.font != UiStyle.Small.font)
                s_Name = new GUIStyle(UiStyle.Small) { wordWrap = false, richText = false, clipping = TextClipping.Overflow, alignment = TextAnchor.MiddleCenter, padding = new RectOffset(0, 0, 0, 0), margin = new RectOffset(0, 0, 0, 0) };
            UiStyle.Fill(m_Frame, new Color(0.05f, 0.055f, 0.065f, 0.95f));
            UiStyle.Frame(m_Frame, new Color(1f, 1f, 1f, 0.12f));
            DrawHead();
            DrawBands();
            GUI.BeginGroup(m_Map);
            var r = new Rect(0f, 0f, m_Map.width, m_Map.height);
            DrawGround(r);
            DrawNames(r);
            GUI.EndGroup();
            UiStyle.Frame(new Rect(m_Map.x - 1f, m_Map.y - 1f, m_Map.width + 2f, m_Map.height + 2f), Lit(Rgb(m_Paper.Paper, 0.8f)), 2f);
            if (!SheetReady && m_World.Map.Plan != null)
                Text(new Rect(m_Map.x, m_Map.yMax - 40f, m_Map.width, 24f), "지도를 펴는 중…", Lit(Rgb(m_Paper.Ink)), 17, TextAnchor.MiddleCenter);
            DrawPanel();
        }

        readonly TextCache m_TitleText = new TextCache(), m_RulerText = new TextCache(), m_SeenText = new TextCache(), m_MarkText = new TextCache(), m_ZoomText = new TextCache(), m_HoverText = new TextCache();

        /// <summary>머리띠: 지도 이름, 거리 자, 방위.</summary>
        void DrawHead()
        {
            float y = m_Frame.y + 4f;
            Text(new Rect(m_Map.x, y, 400f, 36f), m_TitleText.Same(0) ? m_TitleText.Text : m_TitleText.Set("<b>" + m_World.MapName + "</b>"), Color.white, 20);
            DrawIcon(MapIcon.North, m_Map.xMax - 20f, y + 18f, 36f);
            Text(new Rect(m_Map.xMax - 74f, y, 32f, 36f), "북", UiStyle.Accent, 17, TextAnchor.MiddleRight);
            int m = MapWindow.Ruler(m_Win.Unit, 190f);
            float w = m * m_Win.Unit, x = m_Map.xMax - 90f - w;
            var light = new Color(0.92f, 0.91f, 0.86f);
            for (int i = 0; i < 4; i++) UiStyle.Fill(new Rect(x + w * i / 4f, y + 22f, w / 4f, 5f), i % 2 == 0 ? light : new Color(0.45f, 0.46f, 0.48f));
            UiStyle.Fill(new Rect(x - 1f, y + 16f, 2f, 12f), light); UiStyle.Fill(new Rect(x + w - 1f, y + 16f, 2f, 12f), light);
            Text(new Rect(x, y - 2f, w, 18f), m_RulerText.Same(m) ? m_RulerText.Text : m_RulerText.Set(m + "m"), light, 14, TextAnchor.MiddleCenter);
        }

        static readonly string[] s_Cols = { "가", "나", "다", "라", "마", "바", "사" }, s_Rows = { "1", "2", "3", "4", "5", "6", "7" };

        /// <summary>100m 칸의 이름: 위쪽은 가~사, 왼쪽은 1~7. 밑그림의 옅은 칸 줄과 맞는다.</summary>
        void DrawBands()
        {
            if (m_Win.Half != 350f) return;
            var c = new Color(0.72f, 0.72f, 0.7f);
            for (int i = 0; i < 7; i++)
            {
                m_Win.ToScreen(-350f + i * 100f, 350f - i * 100f, out float x0, out float y0);
                float cell = 100f * m_Win.Unit;
                float ax = Mathf.Max(0f, x0), bx = Mathf.Min(m_Map.width, x0 + cell), ay = Mathf.Max(0f, y0), by = Mathf.Min(m_Map.height, y0 + cell);
                if (bx - ax > 20f) Text(new Rect(m_Map.x + ax, m_Map.y - Band, bx - ax, Band - 2f), s_Cols[i], c, 14, TextAnchor.MiddleCenter);
                if (by - ay > 20f) Text(new Rect(m_Map.x - Band, m_Map.y + ay, Band - 2f, by - ay), s_Rows[i], c, 14, TextAnchor.MiddleCenter);
            }
        }

        void DrawGround(Rect r)
        {
            UiStyle.Fill(r, Lit(Rgb(m_Paper.Paper)));
            float half = m_Win.Half, view = m_Win.View;
            var uv = new Rect((m_Win.X - view + half) / (half * 2f), (m_Win.Z - view + half) / (half * 2f), view / half, view / half);
            var was = GUI.color;
            if (SheetReady)
            {
                GUI.color = Lit(was);
                // 화면 화소보다 그림이 두 배 넘게 촘촘하면 반으로 줄여 둔 것을 쓴다
                bool small = m_Map.width * m_Win.Zoom * UiStyle.Scale < SheetSize / 2.1f;
                GUI.DrawTextureWithTexCoords(r, small ? s_SheetSmall : s_Sheet, uv, false);
                GUI.color = was;
            }
            else if (m_World.Map.Plan == null)
            {
                foreach (var b in m_World.MapRoads) Block(b, Lit(Rgb(m_Paper.Road)), r);
                foreach (var b in m_World.MapRects) Block(b, Lit(Rgb(m_Paper.Ink, 0.6f)), r);
            }
            UpdateVeil();
            GUI.DrawTextureWithTexCoords(r, m_Veil, uv, true);
        }

        void Block(Rect b, Color c, Rect r)
        {
            m_Win.ToScreen(b.xMin, b.yMax, out float x0, out float y0);
            m_Win.ToScreen(b.xMax, b.yMin, out float x1, out float y1);
            var q = Rect.MinMaxRect(Mathf.Max(x0, 0f), Mathf.Max(y0, 0f), Mathf.Min(x1, r.width), Mathf.Min(y1, r.height));
            if (q.width > 0f && q.height > 0f) UiStyle.Fill(q, c);
        }

        void AddIcon(MapIcon k, Vector3 at, string text, int rank, int font, bool must = false)
        {
            m_Names.Add(new MapName { Text = text, X = at.x, Z = at.z, Icon = IconHalf, Rank = rank, Must = must, W = text == null ? 0f : WidthOf(text, font), H = font * 1.5f });
            m_Icons.Add((int)k);
        }

        /// <summary>이름과 기호를 모아 자리를 정한다. 배율이나 탈출구·보급고·표시의 상태가 바뀔 때만 다시 한다 (옮길 때는 그대로).</summary>
        void Gather()
        {
            // 작은 화면에서는 기준 단위의 글자를 키워 읽히게 한다. 자리가 없어진 이름은 지도를 키우면 나온다
            int font = Mathf.Clamp(Mathf.RoundToInt(12f / UiStyle.Scale), 17, 30);
            long key = Mathf.RoundToInt(m_Map.width) * 31L + Mathf.RoundToInt(m_Win.Zoom * 1000f);
            key = key * 31 + font;
            foreach (var e in m_World.Extractions) key = key * 2 + (e.Active ? 1 : 0);
            key = key * 3 + (m_World.Drop == null ? 0 : m_World.Drop.Landed ? 2 : 1);
            foreach (var c in m_World.Rescues) key = key * 3 + (c == null ? 0 : c.Grid.Items.Count == 0 ? 2 : 1);
            key = key * 3 + (m_World.Cache == null ? 0 : m_World.Cache.Locked ? 2 : 1);
            key = key * 1009 + m_MarksVersion;
            if (key == m_NamesKey) return;
            m_NamesKey = key;
            m_Names.Clear(); m_Icons.Clear();
            foreach (var e in m_World.Extractions)
                AddIcon(!e.Active ? MapIcon.ExitShut : e.Conditional ? MapIcon.ExitTerms : MapIcon.ExitOpen, e.transform.position,
                    e.DisplayName + (!e.Active ? " (폐쇄)" : e.Conditional ? " (" + e.ConditionText + ")" : ""), e.Active ? 0 : 2, font, true);
            if (m_World.Drop != null) AddIcon(MapIcon.Drop, m_World.Drop.transform.position, m_World.Drop.Landed ? "보급품" : "보급품 (낙하 중)", 1, font, true);
            if (m_World.Cache != null) AddIcon(MapIcon.Cache, m_World.Cache.transform.position, m_World.Cache.Locked ? "보급고 (잠김)" : "보급고", 3, font);
            foreach (var c in m_World.Rescues)
            {
                if (c == null) continue;
                bool done = c.Grid.Items.Count == 0;
                AddIcon(done ? MapIcon.RescueDone : MapIcon.Rescue, c.transform.position, done ? "구조 신호 (회수함)" : "구조 신호: " + c.DisplayName, 3, font);
            }
            foreach (var k in m_Marks.All) AddIcon(MapIcon.MarkGo + k.Kind, new Vector3(k.X, 0f, k.Z), null, 9, font);
            if (m_World.Map.Plan != null)
                foreach (var l in m_World.Map.Plan.Labels)
                {
                    if (!l.Major && m_Win.Half >= 100f && m_Win.Zoom < MapNames.MinorZoom) continue;   // 전체로 볼 때는 구역 이름만
                    int size = l.Major ? font : font - 2;
                    m_Names.Add(new MapName { Text = l.Text, X = l.At.X, Z = l.At.Z, Rank = l.Major ? 4 : 6, W = WidthOf(l.Text, size), H = size * 1.4f });
                    m_Icons.Add(-1);
                }
            MapNames.Place(m_Names, m_Map.width * m_Win.Zoom, m_Win.Half);
        }

        void DrawNames(Rect r)
        {
            Gather();
            m_Win.ToScreen(-m_Win.Half, m_Win.Half, out float ox, out float oy);
            int font = Mathf.Clamp(Mathf.RoundToInt(12f / UiStyle.Scale), 17, 30);
            var paper = Lit(Rgb(m_Paper.Paper, 0.84f));
            var ink = Rgb(m_Paper.Ink);
            for (int i = 0; i < m_Names.Count; i++)
            {
                var n = m_Names[i];
                var q = new Rect(ox + n.Left, oy + n.Top, n.W, n.H);
                if (!n.Shown || q.xMax < 0f || q.yMax < 0f || q.x > r.width || q.y > r.height) continue;
                bool shut = m_Icons[i] == (int)MapIcon.ExitShut;
                UiStyle.Round(q, paper, 5f);
                s_Name.fontSize = n.Rank == 6 ? font - 2 : font;
                s_Name.normal.textColor = shut ? Color.Lerp(ink, new Color(0.62f, 0.2f, 0.18f), 0.55f) : ink;
                GUI.Label(q, n.Text, s_Name);
            }
            int hover = -1;
            float best = 18f * 18f;
            var mouse = UiStyle.MouseRef - m_Map.position;
            for (int i = 0; i < m_Names.Count; i++)
            {
                if (m_Icons[i] < 0) continue;
                var p = At(m_Names[i].X, m_Names[i].Z);
                if (p.x < -IconHalf || p.y < -IconHalf || p.x > r.width + IconHalf || p.y > r.height + IconHalf) continue;
                DrawIcon((MapIcon)m_Icons[i], Mathf.Clamp(p.x, 0f, r.width), Mathf.Clamp(p.y, 0f, r.height), m_Icons[i] >= (int)MapIcon.MarkGo ? 30f : 34f);
                if (GameInput.MouseOnMap && !m_Dragged && (p - mouse).sqrMagnitude < best) { best = (p - mouse).sqrMagnitude; hover = i; }
            }
            var me = Player.transform.position;
            var at = At(me.x, me.z);
            DrawArrow(Player.transform.eulerAngles.y, at.x, at.y, 84f);
            if (hover < 0) return;

            // 기호에 마우스를 대면 이름과 내게서 얼마나 떨어졌는지
            var h = m_Names[hover];
            int far = Mathf.RoundToInt(Vector2.Distance(new Vector2(me.x, me.z), new Vector2(h.X, h.Z)));
            string text = m_HoverText.Same(far * 64L + hover, h) ? m_HoverText.Text : m_HoverText.Set((h.Text ?? "내 표시: " + MapMarks.NameOf(m_Icons[hover] - (int)MapIcon.MarkGo)) + "  " + far + "m");
            s_Name.fontSize = font; s_Name.normal.textColor = Color.white;
            s_Content.text = text;
            float w = s_Name.CalcSize(s_Content).x + 20f, t = font * 1.7f;
            var tip = new Rect(Mathf.Clamp(mouse.x - w * 0.5f, 2f, Mathf.Max(2f, r.width - w - 2f)), mouse.y - t - 22f < 2f ? mouse.y + 26f : mouse.y - t - 22f, w, t);
            UiStyle.Round(tip, new Color(0.06f, 0.065f, 0.08f, 0.95f), 5f);
            GUI.Label(tip, text, s_Name);
        }

        Vector2 At(float x, float z) { m_Win.ToScreen(x, z, out float sx, out float sy); return new Vector2(sx, sy); }

        // ── 풀이 판 ──

        Rect KindRect(int k) => new Rect(m_Panel.x + 14f + k * 69f, m_Panel.y + 288f, 65f, 62f);
        Rect ClearRect => new Rect(m_Panel.x + 170f, m_Panel.y + 358f, 116f, 30f);
        Rect MinusRect => new Rect(m_Panel.x + 14f, m_Panel.y + 408f, 40f, 34f);
        Rect PlusRect => new Rect(m_Panel.x + 116f, m_Panel.y + 408f, 40f, 34f);
        Rect MeRect => new Rect(m_Panel.x + 170f, m_Panel.y + 408f, 116f, 34f);

        void PressPanel(Vector2 mouse)
        {
            for (int k = 0; k < MapMarks.Kinds; k++) if (KindRect(k).Contains(mouse)) { m_Kind = k; Sfx.Play2D(Sfx.UiClick, 0.5f); return; }
            if (ClearRect.Contains(mouse)) { if (m_Marks.All.Count > 0) { m_Marks.All.Clear(); MarksChanged(); } }
            else if (MinusRect.Contains(mouse)) Zoom(0.8f, m_Map.size * 0.5f);
            else if (PlusRect.Contains(mouse)) Zoom(1.25f, m_Map.size * 0.5f);
            else if (MeRect.Contains(mouse)) { m_Follow = true; if (m_Win.Zoom < 2f) m_Win.Zoom = 2.5f; }
        }

        static void Key(Rect r, bool on, bool live, Vector2 mouse)
        {
            bool hot = live && r.Contains(mouse);
            UiStyle.Fill(r, on ? new Color(0.42f, 0.24f, 0.32f, 0.95f) : hot ? new Color(0.25f, 0.26f, 0.32f, 0.97f) : new Color(0.16f, 0.17f, 0.21f, 0.96f));
            UiStyle.Frame(r, on || hot ? UiStyle.Accent : new Color(1f, 1f, 1f, 0.13f));
        }

        void DrawPanel()
        {
            var p = m_Panel;
            UiStyle.HudBox(p, "지도 풀이");
            var soft = new Color(0.9f, 0.9f, 0.92f);
            var mouse = UiStyle.MouseRef;
            float y = p.y + 36f;
            void Row(MapIcon k, string t, int col) { DrawIcon(k, p.x + 28f + col * 140f, y + 14f, 28f); Text(new Rect(p.x + 48f + col * 140f, y, 90f, 28f), t, soft); }
            Row(MapIcon.ExitOpen, "열린 탈출구", 0); Row(MapIcon.Cache, "보급고", 1); y += 29f;
            Row(MapIcon.ExitTerms, "조건부", 0); Row(MapIcon.Rescue, "구조 신호", 1); y += 29f;
            Row(MapIcon.ExitShut, "닫힌 탈출구", 0); Row(MapIcon.Drop, "보급품", 1); y += 29f;
            DrawArrow(0f, p.x + 28f, y + 14f, 62f); Text(new Rect(p.x + 48f, y, 90f, 28f), "나", soft); y += 34f;
            void Patch(int fill, string t, int col, bool dots = false)
            {
                var q = new Rect(p.x + 16f + col * 92f, y + 4f, 24f, 16f);
                UiStyle.Fill(q, Rgb(dots ? m_Paper.Paper : fill)); UiStyle.Frame(q, Rgb(m_Paper.Ink));
                if (dots) for (int i = 0; i < 3; i++) UiStyle.Fill(new Rect(q.x + 3f + i * 7f, q.y + 7f, 5f, 3f), Rgb(fill));
                Text(new Rect(q.xMax + 6f, y, 60f, 24f), t, soft, 14);
            }
            Patch(m_Paper.Wood, "숲", 0); Patch(m_Paper.Water, "물", 1); Patch(0xB2A48E, "건물", 2); y += 25f;
            Patch(m_Paper.Road, "찻길", 0); Patch(m_Paper.Dirt, "흙길", 1); Patch(0x6E5638, "오솔길", 2, true);

            y = p.y + 224f;
            UiStyle.Fill(new Rect(p.x + 14f, y, p.width - 28f, 1f), new Color(1f, 1f, 1f, 0.12f));
            Text(new Rect(p.x + 14f, y + 6f, 270f, 26f), m_SeenText.Same(m_Seen.Percent) ? m_SeenText.Text : m_SeenText.Set("이번에 둘러본 곳 <color=#fd6><b>" + m_Seen.Percent + "%</b></color>  <color=#999>(밝은 곳)</color>"), soft);
            Text(new Rect(p.x + 14f, y + 36f, 270f, 24f), "<b>남길 표시</b>", soft);
            for (int k = 0; k < MapMarks.Kinds; k++)
            {
                var q = KindRect(k);
                Key(q, k == m_Kind, true, mouse);
                DrawIcon(MapIcon.MarkGo + k, q.center.x, q.y + 23f, 34f);
                Text(new Rect(q.x, q.yMax - 21f, q.width, 18f), MapMarks.NameOf(k), k == m_Kind ? Color.white : soft, 14, TextAnchor.MiddleCenter);
            }
            int count = m_Marks.All.Count;
            Text(new Rect(p.x + 14f, ClearRect.y, 150f, 30f), m_MarkText.Same(count) ? m_MarkText.Text : m_MarkText.Set("남긴 표시 " + count + " / " + MapMarks.Max), count < MapMarks.Max ? soft : UiStyle.Warn);
            Key(ClearRect, false, count > 0, mouse);
            Text(ClearRect, "모두 지우기", count > 0 ? soft : new Color(0.5f, 0.5f, 0.53f), 14, TextAnchor.MiddleCenter);
            Key(MinusRect, false, true, mouse); Text(MinusRect, "-", soft, 20, TextAnchor.MiddleCenter);
            Key(PlusRect, false, true, mouse); Text(PlusRect, "+", soft, 20, TextAnchor.MiddleCenter);
            int z10 = Mathf.RoundToInt(m_Win.Zoom * 10f);
            Text(new Rect(MinusRect.xMax, MinusRect.y, PlusRect.x - MinusRect.xMax, 34f), m_ZoomText.Same(z10) ? m_ZoomText.Text : m_ZoomText.Set((z10 / 10f).ToString("0.0") + "배"), soft, 15, TextAnchor.MiddleCenter);
            Key(MeRect, m_Follow && m_Win.Zoom > 1.05f, true, mouse); Text(MeRect, "내 자리로", soft, 14, TextAnchor.MiddleCenter);
            y = MeRect.yMax + 10f;
            var faint = new Color(0.68f, 0.69f, 0.73f);
            Text(new Rect(p.x + 14f, y, 272f, 20f), "누르기: 표시 남기기 · 다시 눌러 지우기", faint, 14);
            Text(new Rect(p.x + 14f, y + 22f, 272f, 20f), "끌기: 지도 옮기기 · 휠: 키우기", faint, 14);
            var key = GameInput.Key(GameInput.Action.Map);
            Text(new Rect(p.x + 14f, y + 44f, 272f, 20f), m_TitleKey.Same((long)key) ? m_TitleKey.Text : m_TitleKey.Set("<b>" + GameInput.KeyName(key) + "</b>: 닫기 · 지도 밖에서는 그대로 쏩니다"), faint, 14);
        }

        readonly TextCache m_TitleKey = new TextCache();
    }
}
