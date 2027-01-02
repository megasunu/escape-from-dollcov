using System;
using System.Collections.Generic;
using System.Linq;
using Dollcov.Core.Progress;
using Dollcov.Data;

/// <summary>70번에서 찾은 버그가 되살아나지 않는지: 전시품의 총알 재질, 이름표가 만드는 쓰레기, 칸을 짓다 만 뒤의 바닥.</summary>
static class HallBugTests
{
    public static void Run(Action<bool, string> check)
    {
        Exhibits(check);
        Garbage(check);
        HalfCells(check);
    }

    /// <summary>전시관의 어항 자리에는 물이 없다. 게임처럼 맞은 자리로 물건을 찾아 재질을 고른다.</summary>
    static void Exhibits(Action<bool, string> check)
    {
        int shown = 0, plain = 0;
        foreach (var map in MapDatabase.All.Where(m => m.Plan != null))
        {
            var finder = new ImpactRules.Finder(map.Plan);
            var looks = new Dictionary<(PlanProp, float, float), int>();
            foreach (var (i, theme, turn) in HallShow.Pieces(map.Plan)) if (HallShow.Shows(theme) && HallForms.Kinds(i.Kind) > 0) looks[(i.Kind, i.X, i.Z)] = HallForms.Pick(i.Kind, theme, turn);
            foreach (var i in map.Plan.Items)
            {
                if (HallForms.Kinds(i.Kind) == 0) continue;
                float h = PlanItem.SizeOf(i.Kind).Item2;
                if (!finder.Find(i.X, h * 0.9f, i.Z, out var kind, out _, out _) || kind != i.Kind) continue;
                int want = looks.TryGetValue((i.Kind, i.X, i.Z), out int v) ? v : -1;
                check(finder.Exhibit == want, $"{map.Id} 의 {i.Kind} ({i.X:0.0}, {i.Z:0.0}) 모습 {finder.Exhibit} != {want}");
                if (want < 0) { plain++; continue; }
                shown++;
                foreach (bool top in new[] { false, true })
                    for (float y = 0.1f; y <= h; y += 0.1f)
                        check(ImpactRules.OfExhibit(i.Kind, want, y, top, ImpactStuff.Stone) != ImpactStuff.Water, $"전시품 {i.Kind} {want} 에서 물이 튐");
            }
        }
        check(shown > 20 && plain > 20, $"전시품 {shown}, 여느 물건 {plain}");
        ImpactStuff Of(PlanProp k, int v, float y, bool top = false) => ImpactRules.OfExhibit(k, v, y, top, ImpactStuff.Stone);
        check(Of(PlanProp.Aquarium, 3, 1.1f) == ImpactStuff.Wood && Of(PlanProp.Aquarium, 6, 1.1f) == ImpactStuff.Cloth && Of(PlanProp.Aquarium, 1, 1.5f, true) == ImpactStuff.Glass, "낮은 전시품의 재질");
        check(Of(PlanProp.Statue, 6, 0.8f) == ImpactStuff.Stone && Of(PlanProp.Statue, 6, 1.6f) == ImpactStuff.Cloth && Of(PlanProp.Statue, 4, 1.6f) == ImpactStuff.Glass, "받침대 위 전시품의 재질");
        check(ImpactRules.OfProp(PlanProp.Aquarium, 0f, 1.5f, 0f, true, ImpactStuff.Metal) == ImpactStuff.Water, "여느 어항의 윗면은 물");
    }

    /// <summary>이름표 놓기는 화면을 그릴 때마다 부르므로 새로 만드는 것이 없어야 한다.</summary>
    static void Garbage(Action<bool, string> check)
    {
        var l = new List<TagItem>();
        for (int i = 0; i < 24; i++) l.Add(new TagItem { Kind = (TagKind)(i % 3), X = 300f + i * 31f, Y = 200f + i % 5 * 9f, W = 130f, H = 24f, Distance = (i * 7 % 24) * 0.25f, Range = 7f, Must = i == 4 });
        TagLayout.Place(l);
        var first = l.ToArray();
        long from = GC.GetAllocatedBytesForCurrentThread();
        for (int i = 0; i < 200; i++) TagLayout.Place(l);
        long made = GC.GetAllocatedBytesForCurrentThread() - from;
        check(made < 2000, $"이름표를 놓을 때마다 새로 만드는 것 {made / 200}바이트");
        check(l.SequenceEqual(first), "같은 이름표는 다시 놓아도 같은 자리");
    }

    /// <summary>한 칸을 짓다 말고 다른 칸을 먼저 지어도, 앞서 다른 칸을 지었어도 바닥이 같다.</summary>
    static void HalfCells(Action<bool, string> check)
    {
        foreach (var map in MapDatabase.All.Where(m => m.Plan != null))
        {
            ulong Cell(GroundPaint p, float x, float z)
            {
                var pen = new CellSealTests.SealPen(null);
                foreach (int _ in p.Fringe(pen, x, z, x + 50f, z + 50f)) { }
                foreach (int _ in p.Draw(pen, x, z, x + 50f, z + 50f)) { }
                return pen.Sum;
            }
            GroundPaint New() => new GroundPaint(map.Plan, map.Layout, GroundTests.Look(map.Layout));
            ulong want = Cell(New(), 0f, -50f);
            var used = New();
            foreach (int stop in new[] { 1, 6, 25, 90, 260 })
            {
                int n = 0;
                foreach (int _ in used.Draw(new CellSealTests.SealPen(null), -50f, 0f, 0f, 50f)) if (++n >= stop) break;
                check(Cell(used, 0f, -50f) == want, $"{map.Id} 의 칸이 {stop}걸음에서 그만둔 다른 칸 뒤에 달라짐");
            }
        }
    }
}
