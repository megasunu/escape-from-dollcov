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

        public static GUIStyle TextField, Label, Small, Tiny, Large, Title, CenterLarge, Center, Button, BigButton, Tab, TabOn, RightLabel, TinyRight, TitleCenter;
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
            Small.wordWrap = true;

            Button = new GUIStyle(GUI.skin.button) { font = s_Font, fontSize = 18, richText = true };
            SetBg(Button, new Color(0.2f, 0.21f, 0.25f, 0.95f), new Color(0.3f, 0.31f, 0.37f, 0.95f), new Color(0.98f, 0.62f, 0.75f, 0.95f));
            Button.normal.textColor = Button.hover.textColor = Color.white;
            Button.active.textColor = Color.black;
            Button.padding = new RectOffset(10, 10, 6, 6);

            BigButton = new GUIStyle(Button) { fontSize = 26, fontStyle = FontStyle.Bold };
            SetBg(BigButton, new Color(0.75f, 0.3f, 0.42f, 0.95f), new Color(0.9f, 0.4f, 0.55f, 0.95f), new Color(1f, 0.7f, 0.8f, 0.95f));

            TextField = new GUIStyle(GUI.skin.textField) { font = s_Font, fontSize = 18 };
            TextField.padding = new RectOffset(8, 8, 5, 5);

            Tab = new GUIStyle(Button) { fontSize = 20 };
            TabOn = new GUIStyle(Tab);
            SetBg(TabOn, Accent, Accent, Accent);
            TabOn.normal.textColor = TabOn.hover.textColor = Color.black;
        }

        static GUIStyle Make(int size, Color c, FontStyle style = FontStyle.Normal)
        {
            var s = new GUIStyle(GUI.skin.label) { font = s_Font, fontSize = size, fontStyle = style, richText = true };
            s.normal.textColor = c;
            return s;
        }

        static void SetBg(GUIStyle s, Color normal, Color hover, Color active)
        {
            s.normal.background = Tex(normal);
            s.hover.background = Tex(hover);
            s.active.background = Tex(active);
            s.focused.background = Tex(normal);
            s.onNormal.background = Tex(normal);
            s.border = new RectOffset(0, 0, 0, 0);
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

        public static void Frame(Rect r, Color c, float w = 1f)
        {
            Fill(new Rect(r.x, r.y, r.width, w), c);
            Fill(new Rect(r.x, r.yMax - w, r.width, w), c);
            Fill(new Rect(r.x, r.y, w, r.height), c);
            Fill(new Rect(r.xMax - w, r.y, w, r.height), c);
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

        public static Color RarityColor(Core.Items.ItemRarity r)
        {
            switch (r)
            {
                case Core.Items.ItemRarity.Uncommon: return new Color(0.45f, 0.85f, 0.45f);
                case Core.Items.ItemRarity.Rare: return new Color(0.45f, 0.65f, 1f);
                case Core.Items.ItemRarity.Legendary: return new Color(1f, 0.7f, 0.25f);
                default: return new Color(0.6f, 0.6f, 0.62f);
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
