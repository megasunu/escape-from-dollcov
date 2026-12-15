using System.Collections.Generic;
using UnityEngine;

namespace Dollcov.Game
{
    /// <summary>화면 가운데 아래에 잠깐 뜨는 안내 문구.</summary>
    public static class Notice
    {
        struct Entry
        {
            public string Text;
            public float Until;
            public Color Color;
        }

        static readonly List<Entry> s_Entries = new List<Entry>();

        public static void Show(string text, float seconds = 2.5f) => Show(text, Color.white, seconds);

        public static void Show(string text, Color color, float seconds = 2.5f)
        {
            s_Entries.Add(new Entry { Text = text, Until = Time.unscaledTime + seconds, Color = color });
            if (s_Entries.Count > 4) s_Entries.RemoveAt(0);
        }

        public static void Clear() => s_Entries.Clear();

        /// <summary>OnGUI 안에서 호출 (기준 해상도 좌표).</summary>
        public static void Draw(float width, float y)
        {
            float now = Time.unscaledTime;
            // 지난 문구 지우기 (닫힘 함수를 만들지 않게 직접 돈다)
            for (int i = s_Entries.Count - 1; i >= 0; i--)
                if (s_Entries[i].Until < now) s_Entries.RemoveAt(i);
            for (int i = 0; i < s_Entries.Count; i++)
            {
                var e = s_Entries[i];
                float a = Mathf.Clamp01((e.Until - now) * 2f);
                var c = e.Color;
                c.a = a;
                UiStyle.ShadowLabel(new Rect(0, y + i * 34, width, 32), e.Text, UiStyle.CenterLarge, c);
            }
        }
    }
}
