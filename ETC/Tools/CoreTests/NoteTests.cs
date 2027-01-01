using System;
using System.Linq;
using Dollcov.Core.Profile;
using Dollcov.Core.Progress;

/// <summary>전장의 쪽지: 글의 꼴, 놓인 자리와 걸어서 닿음, 상자와 키가 겹치지 않음, 읽은 기록의 저장, 보상이 없음.</summary>
static class NoteTests
{
    public static void Run(Action<bool, string> check)
    {
        var all = NoteDatabase.All;
        check(all.Select(n => n.Id).Distinct().Count() == all.Count && all.Select(n => n.Text).Distinct().Count() == all.Count, "쪽지: 이름표와 글은 저마다 다름");
        foreach (var n in all)
        {
            check(MapDatabase.Find(n.Map) != null && n.Id.StartsWith(n.Map + "_"), "쪽지: 있는 지도에 놓임 " + n.Id);
            check(!string.IsNullOrEmpty(n.Title) && !string.IsNullOrEmpty(n.Place) && n.Text.Length >= 40 && n.Text.Length <= 110, $"쪽지: 짧은 글 {n.Id} ({n.Text.Length}자)");
            int lines = n.Text.Count(c => c == '.' || c == '?');
            check(lines >= 2 && lines <= 5, $"쪽지: 두세 문장쯤 {n.Id} ({lines})");
            check(!(n.Title + n.Place + n.Text).Any(c => (c >= 'a' && c <= 'z') || (c >= 'A' && c <= 'Z') || c == '<' || (c >= 0x3040 && c <= 0x30ff) || (c >= 0x4e00 && c <= 0x9fff)), "쪽지: 우리말로만 씀 " + n.Id);
        }
        Saves(check);
    }

    static void Saves(Action<bool, string> check)
    {
        var p = PlayerProfile.CreateNew();
        var (read, total) = NoteLogic.Count(p);
        check(read == 0 && total == NoteDatabase.All.Count, "쪽지: 새 저장은 읽은 것이 없음");
        var a = NoteDatabase.All[0];
        var b = NoteDatabase.All[NoteDatabase.All.Count - 1];
        long money = p.Money, xp = p.Experience;
        int items = p.Stash.Items.Count;
        check(NoteLogic.Read(p, a.Id) && !NoteLogic.Read(p, a.Id) && NoteLogic.Read(p, b.Id) && !NoteLogic.Read(p, "없는 쪽지"), "쪽지: 처음 읽을 때만 새로 적힘");
        check(p.Money == money && p.Experience == xp && p.Stash.Items.Count == items, "쪽지: 읽어도 돈과 경험치와 물건은 그대로");
        check(NoteLogic.Count(p).read == 2 && NoteLogic.Count(p, a.Map).read == 1 && NoteLogic.Count(p, b.Map).read == 1, "쪽지: 지도마다 읽은 수");

        p.ReadNotes.Add("mod_gone");
        var back = ProfileSerializer.FromSave(ProfileSerializer.ToSave(p));
        check(back.ReadNotes.SetEquals(p.ReadNotes), "쪽지: 읽은 기록이 저장을 오감 (지금 없는 쪽지의 기록도 버리지 않음)");
        check(NoteLogic.IsRead(back, a.Id) && NoteLogic.Count(back).read == 2, "쪽지: 없는 쪽지는 세지 않음");

        // 쪽지 칸이 없던 예전 저장과 망가진 칸
        var old = ProfileSerializer.ToSave(p);
        old.notes = null;
        var q = ProfileSerializer.FromSave(old);
        check(q.ReadNotes.Count == 0 && q.Money == p.Money && q.Stash.Items.Count == p.Stash.Items.Count, "쪽지: 칸이 없는 예전 저장도 그대로 열림");
        check(new ProfileSave().notes != null && new ProfileSave().notes.Count == 0, "쪽지: 빠진 칸은 빈 목록");
        old.notes = new System.Collections.Generic.List<string> { null, "", a.Id, a.Id };
        check(ProfileSerializer.FromSave(old).ReadNotes.Count == 1, "쪽지: 빈 칸과 겹친 칸은 건너뜀");
    }

    /// <summary>한 지도의 쪽지 자리. walk 는 출발 자리에서 걸어서 닿는 칸인지 (지도 검사가 채운 격자).</summary>
    public static void Places(Action<bool, string> check, MapDefinition map, Func<float, float, bool> walk)
    {
        var m = map.Plan;
        var notes = NoteDatabase.OfMap(map.Id);
        check(notes.Count >= 6 && notes.Count <= 8, $"{map.Id} 쪽지 수 {notes.Count}");
        foreach (var n in notes)
        {
            var s = NoteLogic.SpotOf(m, n);
            var at = new PlanPoint(s.X, s.Z);
            string what = $"{map.Id} 쪽지 {n.Id} ({s.X:0.0}, {s.Z:0.0})";
            check(s.OnFloor == !n.On.HasValue, what + " 적어 둔 물건 위에 놓임");
            if (s.OnFloor)
            {
                check(!m.Hits(s.X, s.Z, 0.25f) && !m.Trees().Exists(t => t.To(at) < 0.7f), what + " 바닥 자리가 비어 있음");
                check(!m.Crates.Exists(c => at.To(new PlanPoint(c.X, c.Z)) < 1.2f), what + " 상자에서 떨어짐");
            }
            check(NoteLogic.StandFor(m, s, walk).HasValue, what + " 걸어서 닿고, 상자에 가리지 않고 읽을 자리가 있음");
            check(!m.Exits.Exists(e => e.At.To(at) < 9f), what + " 탈출 자리에서 떨어짐");
            check(!m.CacheSpots.Concat(m.RescueSpots).Any(p => p.To(at) < 1.5f), what + " 보급고와 구조 자리에서 떨어짐");
            // 장소 이름이 맞는지: 이름난 곳의 표시나 건물이 가까이 있다
            check(m.Labels.Exists(l => l.At.To(at) < 20f) || m.Indoors(s.X, s.Z, 0f), what + " 이름난 장소 안");
            check(!notes.Exists(o => o != n && new PlanPoint(NoteLogic.SpotOf(m, o).X, NoteLogic.SpotOf(m, o).Z).To(at) < 15f), what + " 다른 쪽지와 떨어짐");
        }
    }
}
