using Dollcov.Core.Profile;
using Dollcov.Core.Progress;
using UnityEngine;

namespace Dollcov.Game
{
    /// <summary>은신처 기록 탭의 쪽지 기록장: 왼쪽에서 지도를, 오른쪽에서 쪽지를 골라 다시 읽는다.</summary>
    public sealed class NoteJournal
    {
        public bool Open;
        string m_Map, m_Note;
        Vector2 m_Scroll;

        /// <summary>단추에 적는 글: 모두 몇 장 가운데 몇 장.</summary>
        public static string ButtonText(PlayerProfile p)
        {
            var (read, all) = NoteLogic.Count(p);
            return $"쪽지 기록장  {read}/{all}";
        }

        public void Draw(Rect area, PlayerProfile p)
        {
            var r = new Rect(area.x + 10, area.y + 10, area.width - 20, area.height - 20);
            var (got, total) = NoteLogic.Count(p);
            UiStyle.PanelBox(r, $"쪽지 기록장  (찾은 쪽지 {got} / {total}장)");
            if (Sfx.Button(new Rect(r.xMax - 124, r.y + 4, 112, 30), "돌아가기", UiStyle.Button)) { Open = false; Sfx.Play2D(Sfx.UiClick); return; }

            MapDefinition picked = null;
            foreach (var m in MapDatabase.All) if (m.Id == m_Map && NoteLogic.Count(p, m.Id).all > 0) picked = m;
            const float left = 226f;
            float y = r.y + 50;
            foreach (var m in MapDatabase.All)
            {
                var (read, all) = NoteLogic.Count(p, m.Id);
                if (all == 0) continue;
                if (picked == null) { picked = m; m_Map = m.Id; m_Note = null; }
                if (Sfx.Button(new Rect(r.x + 14, y, left, 48), $"<size=15>{m.Name}  {(read == all ? "<b>" : "")}{read}/{all}{(read == all ? "</b>" : "")}</size>", m == picked ? UiStyle.TabOn : UiStyle.Tab))
                {
                    m_Map = m.Id; m_Note = null; m_Scroll = Vector2.zero; picked = m;
                    Sfx.Play2D(Sfx.UiClick);
                }
                y += 54;
            }
            if (picked == null) return;

            float x = r.x + 14 + left + 16, w = r.xMax - 14 - x;
            const float paper = 270f, row = 46f;
            var notes = NoteDatabase.OfMap(picked.Id);
            var list = new Rect(x, r.y + 50, w, r.yMax - 14 - paper - 14 - (r.y + 50));
            bool bar = notes.Count * row > list.height;
            float rw = w - (bar ? 18f : 0f);
            m_Scroll = GUI.BeginScrollView(list, m_Scroll, new Rect(0, 0, rw, notes.Count * row));
            RaidNote shown = null;
            for (int i = 0; i < notes.Count; i++)
            {
                var n = notes[i];
                var c = new Rect(0, i * row, rw, row - 6f);
                if (!NoteLogic.IsRead(p, n.Id))
                {
                    UiStyle.Fill(c, new Color(1, 1, 1, 0.03f));
                    GUI.Label(new Rect(c.x + 14, c.y + 9, c.width - 28, 24), $"<color=#777>아직 찾지 못함  ·  {n.Place}</color>", UiStyle.Small);
                    continue;
                }
                // 처음 열면 찾은 것 가운데 첫 장을 펴 둔다
                if (m_Note == null) m_Note = n.Id;
                if (n.Id == m_Note) shown = n;
                if (Sfx.Button(c, $"<size=16>{n.Title}</size>  <size=13>{n.Place}</size>", n.Id == m_Note ? UiStyle.TabOn : UiStyle.Tab)) { m_Note = n.Id; shown = n; Sfx.Play2D(Sfx.UiClick); }
            }
            GUI.EndScrollView();

            var pr = new Rect(x, r.yMax - 14 - paper, w, paper);
            if (shown != null) { NotePaper.Draw(pr, shown, picked.Name); return; }
            UiStyle.Fill(pr, new Color(1, 1, 1, 0.04f));
            GUI.Label(pr, "<color=#999>이 지역에서 읽은 쪽지가 없습니다\n책상이나 의자, 바닥에 놓인 종이를 찾아보세요</color>", UiStyle.Center);
        }
    }
}
