using System.Collections.Generic;
using UnityEngine;

namespace Dollcov.Game
{
    /// <summary>
    /// 화면 글꼴, 색, 상자 모양. 기준 해상도 1920×1080에 맞춰 그리고 화면 크기에 따라 늘린다.
    /// </summary>
    public static class UiStyle
    {
        public const float RefWidth = 1920f;
        public const float RefHeight = 1080f;

        public static readonly Color Accent = new Color(0.98f, 0.62f, 0.75f);
        public static readonly Color Panel = new Color(0.07f, 0.075f, 0.09f, 0.88f);
        public static readonly Color PanelLight = new Color(0.14f, 0.15f, 0.18f, 0.92f);
        public static readonly Color Cell = new Color(0.16f, 0.17f, 0.2f, 0.9f);
        public static readonly Color Good = new Color(0.5f, 0.95f, 0.55f);
        public static readonly Color Bad = new Color(1f, 0.4f, 0.4f);
        public static readonly Color Warn = new Color(1f, 0.8f, 0.4f);
        public static readonly Color Muted = new Color(0.65f, 0.66f, 0.7f);

        public static GUIStyle TinyCenter, ItemName, ItemCount, TextField, Label, Small, Tiny, Large, Title, CenterLarge, Center, Button, BigButton, Tab, TabOn, RightLabel, TinyRight, TitleCenter, TinyWrap;
        static Font s_Font;
        static bool s_Ready;
        static readonly Dictionary<Color, Texture2D> s_Tex = new Dictionary<Color, Texture2D>();

        public static float Scale => Mathf.Min(Screen.width / RefWidth, Screen.height / RefHeight);
        public static float Width => Screen.width / Scale;
        public static float Height => Screen.height / Scale;

        /// <summary>OnGUI 처음에 호출. 화면 배율을 적용한다.</summary>
        public static void Begin()
        {
            Ensure();
            GUI.matrix = Matrix4x4.Scale(new Vector3(Scale, Scale, 1f));
        }

        static void Ensure()
        {
            if (s_Ready && s_Font != null) return;
            s_Ready = true;
            // 게임에 넣어 둔 한글 글꼴(나눔고딕, Art/Fonts/Resources)을 먼저 쓴다. 브라우저판에는 컴퓨터 글꼴이 없다.
            s_Font = Resources.Load<Font>("NanumGothic");
            if (s_Font == null) s_Font = Font.CreateDynamicFontFromOSFont(new[] { "Malgun Gothic", "맑은 고딕", "Apple SD Gothic Neo", "NanumGothic", "Noto Sans CJK KR", "Noto Sans KR", "Gulim", "Arial" }, 16);

            Label = Make(18, Color.white);
            Small = Make(15, new Color(0.9f, 0.9f, 0.92f));
            Tiny = Make(12, new Color(0.95f, 0.95f, 0.95f));
            Large = Make(24, Color.white, FontStyle.Bold);
            Title = Make(44, Color.white, FontStyle.Bold);
            TitleCenter = Make(44, Color.white, FontStyle.Bold);
            TitleCenter.alignment = TextAnchor.MiddleCenter;
            CenterLarge = Make(24, Color.white, FontStyle.Bold);
            CenterLarge.alignment = TextAnchor.MiddleCenter;
            Center = Make(18, Color.white);
            Center.alignment = TextAnchor.MiddleCenter;
            RightLabel = Make(18, Color.white);
            RightLabel.alignment = TextAnchor.MiddleRight;
            Tiny.wordWrap = false;
            TinyRight = new GUIStyle(Tiny) { alignment = TextAnchor.MiddleRight };
            // 긴 안내 글: 칸 너비에서 줄을 바꾸고 위에서부터 쓴다
            TinyWrap = new GUIStyle(Tiny) { wordWrap = true, alignment = TextAnchor.UpperLeft };
            TinyCenter = new GUIStyle(Tiny) { alignment = TextAnchor.MiddleCenter, padding = new RectOffset(0, 0, 0, 0) };
            Small.wordWrap = true;

            // 단추: 테두리가 있는 작은 무늬를 늘려 그린다 (9칸 늘이기). 올리면 밝아지고 분홍 테두리, 누르면 분홍으로 찬다.
            Button = new GUIStyle(GUI.skin.button) { font = s_Font, fontSize = 18, richText = true };
            Button.normal.background = BoxTex(new Color(0.17f, 0.18f, 0.22f, 0.96f), new Color(1f, 1f, 1f, 0.13f));
            Button.hover.background = BoxTex(new Color(0.25f, 0.26f, 0.32f, 0.97f), new Color(Accent.r, Accent.g, Accent.b, 0.85f));
            Button.active.background = BoxTex(new Color(0.86f, 0.5f, 0.63f, 0.98f), Accent);
            Button.focused.background = Button.normal.background;
            Button.onNormal.background = Button.normal.background;
            Button.onHover.background = Button.hover.background;
            Button.onActive.background = Button.active.background;
            Button.border = new RectOffset(BoxEdge, BoxEdge, BoxEdge, BoxEdge);
            Button.normal.textColor = new Color(0.9f, 0.91f, 0.94f);
            Button.hover.textColor = Color.white;
            Button.active.textColor = new Color(0.08f, 0.05f, 0.07f);
            Button.focused.textColor = Button.normal.textColor;
            Button.padding = new RectOffset(10, 10, 6, 6);
            Button.alignment = TextAnchor.MiddleCenter;

            BigButton = new GUIStyle(Button) { fontSize = 26, fontStyle = FontStyle.Bold };
            BigButton.normal.background = BoxTex(new Color(0.72f, 0.28f, 0.41f, 0.97f), new Color(1f, 0.72f, 0.82f, 0.55f), new Color(0.5f, 0.15f, 0.26f, 1f), 3);
            BigButton.hover.background = BoxTex(new Color(0.86f, 0.38f, 0.53f, 0.98f), new Color(1f, 0.92f, 0.95f, 0.95f), new Color(0.6f, 0.2f, 0.32f, 1f), 3);
            BigButton.active.background = BoxTex(new Color(1f, 0.72f, 0.82f, 1f), Color.white);
            BigButton.focused.background = BigButton.onNormal.background = BigButton.normal.background;
            BigButton.onHover.background = BigButton.hover.background;
            BigButton.border = new RectOffset(BoxEdge, BoxEdge, BoxEdge, BoxEdge + 2);
            BigButton.normal.textColor = BigButton.hover.textColor = Color.white;
            BigButton.active.textColor = new Color(0.25f, 0.05f, 0.12f);

            TextField = new GUIStyle(GUI.skin.textField) { font = s_Font, fontSize = 18 };
            TextField.padding = new RectOffset(8, 8, 5, 5);

            // 탭: 평소엔 어둡고 글자가 흐리며, 올리면 아래에 분홍 줄이 생기고, 고른 탭은 분홍으로 찬다
            Tab = new GUIStyle(Button) { fontSize = 20 };
            var tabFill = new Color(0.12f, 0.125f, 0.15f, 0.92f);
            Tab.normal.background = BoxTex(tabFill, new Color(1f, 1f, 1f, 0.06f));
            Tab.hover.background = BoxTex(new Color(0.21f, 0.22f, 0.27f, 0.96f), new Color(1f, 1f, 1f, 0.12f), Accent, 3);
            Tab.active.background = BoxTex(new Color(0.55f, 0.36f, 0.45f, 0.98f), Accent, Accent, 3);
            Tab.focused.background = Tab.onNormal.background = Tab.normal.background;
            Tab.onHover.background = Tab.hover.background;
            Tab.border = new RectOffset(BoxEdge, BoxEdge, BoxEdge, BoxEdge + 2);
            Tab.normal.textColor = new Color(0.74f, 0.76f, 0.82f);
            Tab.hover.textColor = Color.white;
            Tab.active.textColor = Color.white;
            TabOn = new GUIStyle(Tab) { fontStyle = FontStyle.Bold };
            TabOn.normal.background = TabOn.focused.background = TabOn.onNormal.background =
                BoxTex(Accent, new Color(1f, 0.85f, 0.9f, 1f), new Color(1f, 0.95f, 0.97f, 1f), 3);
            TabOn.hover.background = TabOn.onHover.background = BoxTex(new Color(1f, 0.72f, 0.82f, 1f), Color.white, Color.white, 3);
            TabOn.active.background = TabOn.hover.background;
            TabOn.normal.textColor = TabOn.hover.textColor = TabOn.active.textColor = TabOn.focused.textColor = new Color(0.1f, 0.04f, 0.07f);

            ItemName = new GUIStyle(GUI.skin.label) { font = s_Font, fontSize = 11, richText = false, wordWrap = false, clipping = TextClipping.Overflow };
            ItemName.padding = new RectOffset(0, 0, 0, 0);
            ItemName.margin = new RectOffset(0, 0, 0, 0);
            ItemName.normal.textColor = new Color(0.96f, 0.96f, 0.97f);
            ItemName.alignment = TextAnchor.MiddleLeft;
            ItemCount = new GUIStyle(ItemName) { alignment = TextAnchor.MiddleRight };
        }

        /// <summary>단추 테두리 두께 (기준 화면 점). 화면이 줄어도 사라지지 않게 2로 둔다.</summary>
        const int BoxEdge = 2;

        /// <summary>테두리(그리고 아래 띠)가 있는 작은 무늬. 9칸 늘이기로 어떤 크기에도 테두리 두께가 같다.</summary>
        static Texture2D BoxTex(Color fill, Color edge, Color bottom = default, int bottomRows = 0)
        {
            const int N = 8;
            var t = new Texture2D(N, N, TextureFormat.RGBA32, false) { hideFlags = HideFlags.HideAndDontSave, filterMode = FilterMode.Point, wrapMode = TextureWrapMode.Clamp };
            var px = new Color[N * N];
            for (int y = 0; y < N; y++)
            for (int x = 0; x < N; x++)
            {
                // 텍스처의 y=0 이 아래쪽
                Color c = fill;
                if (bottomRows > 0 && y < bottomRows) c = bottom;
                else if (x < BoxEdge || x >= N - BoxEdge || y < BoxEdge || y >= N - BoxEdge) c = edge;
                px[y * N + x] = c;
            }
            t.SetPixels(px);
            t.Apply();
            return t;
        }

        /// <summary>물건 칸의 이름: 칸 너비에 맞게 글자를 줄이고, 그래도 넘치면 뒤를 자른다.</summary>
        public static void FitName(string name, float maxWidth, out string text, out int size)
        {
            var key = new NameKey { Name = name, Width = Mathf.RoundToInt(maxWidth) };
            if (s_NameFit.TryGetValue(key, out var v)) { text = v.Key; size = v.Value; return; }
            text = name;
            size = 11;
            var st = ItemName;
            int keep = st.fontSize;
            for (size = 11; size >= 9; size--)
            {
                st.fontSize = size;
                if (st.CalcSize(new GUIContent(name)).x <= maxWidth) break;
            }
            if (size < 9)
            {
                // 가장 작은 글자로도 넘치면 끝 글자를 빼고 '…' 대신 짧은 점을 붙인다
                size = 9;
                st.fontSize = size;
                for (int n = name.Length - 1; n >= 1; n--)
                {
                    text = name.Substring(0, n) + ".";
                    if (st.CalcSize(new GUIContent(text)).x <= maxWidth) break;
                }
            }
            st.fontSize = keep;
            s_NameFit[key] = new KeyValuePair<string, int>(text, size);
        }

        struct NameKey : System.IEquatable<NameKey>
        {
            public string Name;
            public int Width;
            public bool Equals(NameKey o) => Width == o.Width && Name == o.Name;
            public override bool Equals(object o) => o is NameKey k && Equals(k);
            public override int GetHashCode() => (Name != null ? Name.GetHashCode() : 0) * 31 + Width;
        }

        static readonly Dictionary<NameKey, KeyValuePair<string, int>> s_NameFit = new Dictionary<NameKey, KeyValuePair<string, int>>();

        static GUIStyle Make(int size, Color c, FontStyle style = FontStyle.Normal)
        {
            var s = new GUIStyle(GUI.skin.label) { font = s_Font, fontSize = size, fontStyle = style, richText = true };
            s.normal.textColor = c;
            return s;
        }

        public static Texture2D Tex(Color c)
        {
            if (s_Tex.TryGetValue(c, out var t) && t != null) return t;
            t = new Texture2D(1, 1) { hideFlags = HideFlags.HideAndDontSave };
            t.SetPixel(0, 0, c);
            t.Apply();
            s_Tex[c] = t;
            return t;
        }

        public static void Fill(Rect r, Color c)
        {
            if (Event.current.type != EventType.Repaint) return;
            GUI.DrawTexture(r, Tex(Color.white), ScaleMode.StretchToFill, true, 0, c, 0, 0);
        }

        static Texture2D s_CellTile;
        static int s_CellTileSize;

        /// <summary>
        /// 격자 칸 바탕: cols×rows 칸을 칸마다 1 씩 띄운 c 색 네모로 한 번에 그린다 (칸마다 Fill 하면 그리기 호출이 칸 수만큼 든다).
        /// cell 은 칸 크기 (화면 기준 단위, 정수).
        /// </summary>
        public static void CellTiles(Rect area, int cols, int rows, int cell, Color c)
        {
            if (Event.current.type != EventType.Repaint || cols <= 0 || rows <= 0) return;
            if (s_CellTile == null || s_CellTileSize != cell)
            {
                // 칸 하나 크기 무늬: 가장자리 1 칸은 투명, 안쪽은 흰색 (색은 그릴 때 입힌다)
                s_CellTileSize = cell;
                s_CellTile = new Texture2D(cell, cell, TextureFormat.RGBA32, false) { hideFlags = HideFlags.HideAndDontSave, wrapMode = TextureWrapMode.Repeat, filterMode = FilterMode.Bilinear };
                var px = new Color32[cell * cell];
                for (int y = 0; y < cell; y++)
                for (int x = 0; x < cell; x++)
                    px[y * cell + x] = x == 0 || y == 0 || x == cell - 1 || y == cell - 1 ? new Color32(255, 255, 255, 0) : new Color32(255, 255, 255, 255);
                s_CellTile.SetPixels32(px);
                s_CellTile.Apply(false, true);
            }
            var old = GUI.color;
            GUI.color = c;
            GUI.DrawTextureWithTexCoords(area, s_CellTile, new Rect(0, 0, cols, rows), true);
            GUI.color = old;
        }

        public static void Frame(Rect r, Color c, float w = 1f)
        {
            Fill(new Rect(r.x, r.y, r.width, w), c);
            Fill(new Rect(r.x, r.yMax - w, r.width, w), c);
            Fill(new Rect(r.x, r.y, w, r.height), c);
            Fill(new Rect(r.xMax - w, r.y, w, r.height), c);
        }

        static Texture2D s_FadeTex;

        /// <summary>왼쪽은 c, 오른쪽으로 갈수록 투명해지는 띠 (무늬 한 장을 부드럽게 늘려 그려 줄무늬가 생기지 않는다).</summary>
        public static void FadeRight(Rect r, Color c)
        {
            if (Event.current.type != EventType.Repaint) return;
            if (s_FadeTex == null)
            {
                const int N = 64;
                s_FadeTex = new Texture2D(N, 1, TextureFormat.RGBA32, false) { hideFlags = HideFlags.HideAndDontSave, filterMode = FilterMode.Bilinear, wrapMode = TextureWrapMode.Clamp };
                for (int i = 0; i < N; i++)
                {
                    float t = i / (N - 1f);
                    s_FadeTex.SetPixel(i, 0, new Color(1f, 1f, 1f, (1f - t) * (1f - t)));
                }
                s_FadeTex.Apply();
            }
            GUI.DrawTexture(r, s_FadeTex, ScaleMode.StretchToFill, true, 0, c, 0, 0);
        }

        static Texture2D s_FadeDownTex;

        /// <summary>위쪽 절반 남짓은 c 로 덮고, 그 아래로 부드럽게 투명해지는 띠.</summary>
        public static void FadeDown(Rect r, Color c)
        {
            if (Event.current.type != EventType.Repaint) return;
            if (s_FadeDownTex == null)
            {
                const int N = 64;
                s_FadeDownTex = new Texture2D(1, N, TextureFormat.RGBA32, false) { hideFlags = HideFlags.HideAndDontSave, filterMode = FilterMode.Bilinear, wrapMode = TextureWrapMode.Clamp };
                for (int i = 0; i < N; i++)
                {
                    // 무늬의 y=0 이 아래쪽
                    float t = 1f - i / (N - 1f);
                    float a = 1f - Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0.55f, 1f, t));
                    s_FadeDownTex.SetPixel(0, i, new Color(1f, 1f, 1f, a));
                }
                s_FadeDownTex.Apply();
            }
            GUI.DrawTexture(r, s_FadeDownTex, ScaleMode.StretchToFill, true, 0, c, 0, 0);
        }

        /// <summary>모서리가 둥근 상자.</summary>
        public static void Round(Rect r, Color c, float radius)
        {
            if (Event.current.type != EventType.Repaint) return;
            GUI.DrawTexture(r, Tex(Color.white), ScaleMode.StretchToFill, true, 0, c, 0, radius);
        }

        /// <summary>모서리가 둥근 테두리만.</summary>
        public static void RoundFrame(Rect r, Color c, float width, float radius)
        {
            if (Event.current.type != EventType.Repaint) return;
            GUI.DrawTexture(r, Tex(Color.white), ScaleMode.StretchToFill, true, 0, c, width, radius);
        }

        /// <summary>제목 띠와 분홍 왼쪽 줄이 있는 정보 상자 (출격 화면 표시판용).</summary>
        public static void HudBox(Rect r, string title = null, string right = null)
        {
            Fill(new Rect(r.x + 3, r.y + 3, r.width, r.height), new Color(0, 0, 0, 0.25f));
            Fill(r, new Color(0.055f, 0.06f, 0.075f, 0.86f));
            Frame(r, new Color(1f, 1f, 1f, 0.09f));
            Fill(new Rect(r.x, r.y, 3, r.height), new Color(Accent.r, Accent.g, Accent.b, 0.9f));
            if (title == null) return;
            Fill(new Rect(r.x + 3, r.y, r.width - 3, 30), new Color(1f, 1f, 1f, 0.05f));
            Fill(new Rect(r.x + 3, r.y + 30, r.width - 3, 1), new Color(1f, 1f, 1f, 0.1f));
            GUI.Label(new Rect(r.x + 14, r.y + 4, r.width - 24, 24), Bold(title), Small);
            if (right != null)
            {
                var st = TinyRight;
                GUI.Label(new Rect(r.x + 14, r.y + 4, r.width - 26, 24), right, st);
            }
        }

        static readonly System.Collections.Generic.Dictionary<string, string> s_Bold = new System.Collections.Generic.Dictionary<string, string>();

        /// <summary>굵은 글 꼬리표를 붙인 글 (같은 글은 한 번만 만든다. 매 프레임 그리는 판 제목용).</summary>
        public static string Bold(string text)
        {
            if (!s_Bold.TryGetValue(text, out var b))
            {
                if (s_Bold.Count > 256) s_Bold.Clear();
                s_Bold[text] = b = "<b>" + text + "</b>";
            }
            return b;
        }

        public static void PanelBox(Rect r, string title = null)
        {
            Fill(r, Panel);
            Frame(r, new Color(1f, 1f, 1f, 0.08f));
            if (title != null)
            {
                Fill(new Rect(r.x, r.y, r.width, 34), PanelLight);
                Fill(new Rect(r.x, r.y + 33, r.width, 1), new Color(Accent.r, Accent.g, Accent.b, 0.6f));
                GUI.Label(new Rect(r.x + 12, r.y + 4, r.width - 24, 28), title, Label);
            }
        }

        public static void ShadowLabel(Rect r, string text, GUIStyle style, Color color)
        {
            var old = style.normal.textColor;
            style.normal.textColor = new Color(0, 0, 0, color.a * 0.8f);
            GUI.Label(new Rect(r.x + 2, r.y + 2, r.width, r.height), text, style);
            style.normal.textColor = color;
            GUI.Label(r, text, style);
            style.normal.textColor = old;
        }

        public static void Bar(Rect r, float t, Color fill, Color back)
        {
            Fill(r, back);
            Fill(new Rect(r.x, r.y, r.width * Mathf.Clamp01(t), r.height), fill);
        }

        public static string Money(long v) => v.ToString("N0") + " 크레딧";

        /// <summary>등급 색. 1등급 회색, 2등급 초록, 3등급 파랑, 그보다 높은 등급은 금색.</summary>
        public static Color TierColor(Core.Items.ItemTier t)
        {
            switch (t)
            {
                case Core.Items.ItemTier.T1: return new Color(0.6f, 0.6f, 0.62f);
                case Core.Items.ItemTier.T2: return new Color(0.45f, 0.85f, 0.45f);
                case Core.Items.ItemTier.T3: return new Color(0.45f, 0.65f, 1f);
                default: return (int)t > 3 ? new Color(1f, 0.7f, 0.25f) : new Color(0.6f, 0.6f, 0.62f);
            }
        }

        /// <summary>현재 마우스 위치 (기준 해상도 좌표, OnGUI 밖에서도 사용 가능).</summary>
        public static Vector2 MouseRef
        {
            get
            {
                var m = GameInput.MousePosition;
                return new Vector2(m.x, Screen.height - m.y) / Scale;
            }
        }
    }
}
