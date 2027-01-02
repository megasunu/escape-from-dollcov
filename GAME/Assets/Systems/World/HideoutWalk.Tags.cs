using System.Collections.Generic;
using Dollcov.Core.Progress;
using UnityEngine;

namespace Dollcov.Game
{
    /// <summary>걷는 은신처의 이름표와 말풍선을 그린다. 무엇을 어디에 얼마나 짙게 둘지는 <see cref="TagLayout"/> 이 정한다.</summary>
    public partial class HideoutWalk
    {
        /// <summary>글 하나가 지금 보이는 모습. 숨거나 비켜설 때 툭 바뀌지 않고 스르르 옮겨 간다.</summary>
        sealed class TagLook { public float Alpha, Lift; public bool Shown; public string Text; public Vector2 Size; }

        /// <summary>이름표는 그 번호, 말풍선은 -1 - 동료 번호.</summary>
        readonly Dictionary<int, TagLook> m_Looks = new Dictionary<int, TagLook>();
        readonly List<TagItem> m_Items = new List<TagItem>();
        readonly List<int> m_ItemKeys = new List<int>();

        TagLook LookAt(int key, string text, bool bubble)
        {
            if (!m_Looks.TryGetValue(key, out var k)) m_Looks[key] = k = new TagLook();
            if (k.Text == text) return k;
            k.Text = text;
            var content = new GUIContent(text);
            if (!bubble) { var size = UiStyle.Center.CalcSize(content); k.Size = new Vector2(size.x + 10f, 24f); return k; }
            float w = Mathf.Min(460, UiStyle.Small.CalcSize(content).x + 28);
            k.Size = new Vector2(w, Mathf.Max(34, UiStyle.Small.CalcHeight(content, w - 24) + 12));
            return k;
        }

        void AddItem(Camera cam, float s, Vector3 at, int key, string text, TagItem item)
        {
            var sp = cam.WorldToScreenPoint(at);
            if (sp.z <= 0) return;
            bool bubble = item.Kind == TagKind.Bubble;
            var k = LookAt(key, text, bubble);
            item.X = sp.x / s; item.W = k.Size.x; item.H = k.Size.y;
            item.Y = (Screen.height - sp.y) / s - (bubble ? k.Size.y : k.Size.y * 0.5f);
            item.Shown = k.Shown;
            m_Items.Add(item);
            m_ItemKeys.Add(key);
        }

        void DrawTags(Camera cam, Vector3 me, float s)
        {
            if (Event.current.type != EventType.Repaint) return;
            m_Items.Clear();
            m_ItemKeys.Clear();
            for (int i = 0; i < m_Tags.Count; i++)
            {
                var t = m_Tags[i];
                var d = t.Pos - me;
                d.y = 0;
                float far = d.magnitude;
                if (far > t.Range) continue;
                // 말을 걸 수 있는 거리의 동료는 언제나 이름이 보인다
                Resident who = null;
                foreach (var r in m_Residents) if (r.TagAt == i) { who = r; break; }
                bool must = false;
                if (who != null) { var q = m_Spots[who.SpotAt].Pos - me; q.y = 0; must = q.magnitude < m_Spots[who.SpotAt].Range; }
                AddItem(cam, s, t.Pos, i, t.Text, new TagItem { Kind = who != null ? TagKind.Name : TagKind.Place, Distance = far, Range = t.Range, Must = must });
            }
            for (int i = 0; i < m_Residents.Count; i++)
            {
                var r = m_Residents[i];
                if (r.T == null || string.IsNullOrEmpty(r.Line)) continue;
                var d = r.T.position - me;
                d.y = 0;
                AddItem(cam, s, r.T.position + Vector3.up * (2.45f - (r.Roam != null ? SitDrop * r.Roam.SitWeight : 0f)), -1 - i, r.Line, new TagItem { Kind = TagKind.Bubble, Distance = d.magnitude });
            }
            TagLayout.Place(m_Items);

            float dt = Time.unscaledDeltaTime;
            foreach (var k in m_Looks.Values) k.Shown = false;
            var old = GUI.color;
            // 가까운 것이 위에 오도록 옅은 이름, 또렷한 이름, 말풍선의 차례로 그린다
            for (int pass = 0; pass < 2; pass++)
                for (int i = 0; i < m_Items.Count; i++)
                {
                    var t = m_Items[i];
                    bool bubble = t.Kind == TagKind.Bubble;
                    if (bubble != (pass == 1)) continue;
                    var k = m_Looks[m_ItemKeys[i]];
                    k.Shown = t.Alpha > 0f;
                    if (k.Alpha <= 0.01f) k.Lift = t.Lift;
                    k.Alpha = t.Must ? 1f : Mathf.MoveTowards(k.Alpha, t.Alpha, dt * 5f);
                    if (k.Shown) k.Lift = Mathf.Lerp(k.Lift, t.Lift, 1f - Mathf.Exp(-dt * 14f));
                    if (k.Alpha <= 0.01f) continue;
                    var rect = new Rect(t.X - t.W * 0.5f, t.Y - k.Lift, t.W, t.H);
                    if (bubble) { DrawBubble(rect, k.Text, k.Alpha); continue; }
                    GUI.color = new Color(1f, 1f, 1f, k.Alpha);
                    UiStyle.ShadowLabel(new Rect(t.X - 220, rect.y - 2, 440, 28), k.Text, UiStyle.Center, m_Tags[m_ItemKeys[i]].Color);
                    GUI.color = old;
                }
            // 시야를 벗어난 것은 다음에 처음부터 스며든다
            foreach (var k in m_Looks.Values) if (!k.Shown) k.Alpha = Mathf.MoveTowards(k.Alpha, 0f, dt);
        }

        static void DrawBubble(Rect rb, string line, float a)
        {
            UiStyle.Fill(rb, new Color(0.98f, 0.96f, 0.9f, 0.92f * a));
            UiStyle.Fill(new Rect(rb.center.x - 6, rb.yMax, 12, 8), new Color(0.98f, 0.96f, 0.9f, 0.92f * a));
            var old = GUI.color;
            GUI.color = new Color(1, 1, 1, a);
            GUI.Label(new Rect(rb.x + 12, rb.y + 6, rb.width - 24, rb.height - 12), "<color=#3a2c28>" + line + "</color>", UiStyle.Small);
            GUI.color = old;
        }
    }
}
