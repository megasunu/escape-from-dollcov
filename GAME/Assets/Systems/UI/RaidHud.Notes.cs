using Dollcov.Core.Progress;
using UnityEngine;

namespace Dollcov.Game
{
    /// <summary>
    /// 출격 중 쪽지 읽기: 가까이서 줍기 키로 펴고, 움직이거나 한 번 더 누르면 접는다. 놀이는 멈추지 않는다.
    /// 상자가 손에 닿을 때는 상자가 먼저다.
    /// </summary>
    public partial class RaidHud
    {
        NoteSheet m_NoteNear, m_Reading;
        Vector3 m_ReadAt;
        string m_NoteFoot;
        readonly TextCache m_NotePrompt = new TextCache();

        void CloseNote() => m_Reading = null;

        void UpdateNotes()
        {
            var me = Player.transform.position;
            m_NoteNear = null;
            float best = NoteLogic.Reach;
            foreach (var s in World.Notes)
            {
                s.Show(NoteLogic.IsRead(Profile, s.Note.Id));
                var to = s.transform.position - me;
                float d = new Vector2(to.x, to.z).magnitude;
                if (d >= best || Mathf.Abs(to.y) > 2f || !s.VisibleFrom(me)) continue;
                best = d;
                m_NoteNear = s;
            }

            bool busy = Player.IsDead || m_InventoryOpen || m_MapOpen || World.ExtractingAt != null;
            bool moved = GameInput.Move.sqrMagnitude > 0.01f || (me - m_ReadAt).sqrMagnitude > 0.3f * 0.3f;
            bool pressed = !busy && !Player.InputBlocked && Player.FocusContainer == null && GameInput.Interact;
            if (m_Reading != null)
            {
                if (busy || moved || pressed) CloseNote();
                return;
            }
            if (pressed && m_NoteNear != null) OpenNote(m_NoteNear);
        }

        void OpenNote(NoteSheet s)
        {
            m_Reading = s;
            m_ReadAt = Player.transform.position;
            bool fresh = NoteLogic.Read(Profile, s.Note.Id);
            var (read, all) = NoteLogic.Count(Profile, s.Note.Map);
            m_NoteFoot = (fresh ? "<color=#8a5a20><b>기록장에 옮겨 적었습니다</b></color>" : "이미 읽은 쪽지") + $"   {read} / {all}장";
            Sfx.Play2D(Sfx.PickUp, 0.5f);
        }

        void DrawNote(float W, float H)
        {
            if (m_Paused || m_MapOpen || Player.IsDead) return;
            if (m_Reading != null) { NotePaper.Draw(new Rect(W / 2f - 300f, 112f, 600f, 250f), m_Reading.Note, m_NoteFoot + "   <color=#777>움직이면 닫힘</color>"); return; }
            if (m_NoteNear == null || Player.FocusContainer != null || World.ExtractingAt != null) return;
            bool read = NoteLogic.IsRead(Profile, m_NoteNear.Note.Id);
            long key = (long)GameInput.Key(GameInput.Action.Interact) * 2 + (read ? 1 : 0);
            string text = m_NotePrompt.Same(key) ? m_NotePrompt.Text : m_NotePrompt.Set($"<b>{K(GameInput.Action.Interact)}</b>  " + (read ? "<color=#aaa>쪽지 다시 읽기</color>" : "쪽지 읽기"));
            UiStyle.ShadowLabel(new Rect(0, H * 0.62f, W, 30), text, UiStyle.CenterLarge, Color.white);
        }
    }

    /// <summary>펼친 쪽지 한 장의 그림 (출격 화면과 은신처 기록장이 함께 쓴다).</summary>
    public static class NotePaper
    {
        static GUIStyle s_Title, s_Body, s_Foot;

        static void Ensure()
        {
            if (s_Title != null && s_Title.font == UiStyle.Label.font) return;
            GUIStyle Ink(GUIStyle from, int size, TextAnchor at)
            {
                var s = new GUIStyle(from) { fontSize = size, wordWrap = true, alignment = at };
                s.normal.textColor = s.hover.textColor = new Color(0.16f, 0.14f, 0.13f);
                return s;
            }
            s_Title = Ink(UiStyle.Large, 23, TextAnchor.MiddleLeft);
            s_Body = Ink(UiStyle.Label, 19, TextAnchor.UpperLeft);
            s_Foot = Ink(UiStyle.Small, 14, TextAnchor.MiddleLeft);
        }

        public static void Draw(Rect r, RaidNote n, string foot)
        {
            if (Event.current.type != EventType.Repaint) return;
            Ensure();
            UiStyle.Fill(new Rect(r.x + 5, r.y + 6, r.width, r.height), new Color(0, 0, 0, 0.4f));
            UiStyle.Fill(r, new Color(0.93f, 0.9f, 0.81f, 0.97f));
            UiStyle.Frame(r, new Color(0.45f, 0.34f, 0.22f, 0.9f), 2f);
            // 공책 줄
            for (float y = r.y + 92f; y < r.yMax - 44f; y += 27f) UiStyle.Fill(new Rect(r.x + 24, y, r.width - 48, 1), new Color(0.4f, 0.5f, 0.65f, 0.22f));
            GUI.Label(new Rect(r.x + 24, r.y + 12, r.width - 48, 34), n.Title, s_Title);
            UiStyle.Fill(new Rect(r.x + 24, r.y + 50, r.width - 48, 2), new Color(0.6f, 0.3f, 0.3f, 0.5f));
            GUI.Label(new Rect(r.x + 24, r.y + 62, r.width - 48, r.height - 106), n.Text, s_Body);
            GUI.Label(new Rect(r.x + 24, r.yMax - 36, r.width - 48, 26), "<b>" + n.Place + "</b>   " + foot, s_Foot);
        }
    }
}
