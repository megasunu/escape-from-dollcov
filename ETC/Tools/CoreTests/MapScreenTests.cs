using System;
using System.Collections.Generic;
using System.Linq;
using Dollcov.Core.Progress;

/// <summary>출격 지도 화면의 규칙: 이름이 서로 겹치지 않게 놓이는지, 가 본 곳 셈, 남긴 표시, 키우고 옮기기, 밑그림.</summary>
static class MapScreenTests
{
    public static void Run(Action<bool, string> check)
    {
        Spread(check); Names(check); Seen(check); Marks(check); Window(check); Icons(check); Sheets(check);
    }

    /// <summary>지도와 풀이 판이 화면 안에 있고 다른 칸을 가리지 않는지, 화면 모양과 탈출구 수를 바꿔 가며.</summary>
    static void Spread(Action<bool, string> check)
    {
        foreach (var (w, h) in new[] { (1920f, 1080f), (1920f, 1200f), (1920f, 1440f), (1920f, 1920f), (1920f, 3413f), (2560f, 1080f), (3840f, 1080f) })
            for (int exits = 4; exits <= 12; exits++)
            {
                string n = $"지도 자리: {w}×{h} 탈출구 {exits}";
                var p = MapSpread.Fit(w, h, exits);
                var frame = (x0: p.X - MapSpread.Band, y0: p.Y - MapSpread.Band - MapSpread.Head, x1: p.X + p.Side + MapSpread.Rim, y1: p.Y + p.Side + MapSpread.Rim);
                var panel = (x0: p.PanelX, y0: p.PanelY, x1: p.PanelX + MapSpread.PanelW, y1: p.PanelY + MapSpread.PanelH);
                bool Meets((float x0, float y0, float x1, float y1) a, (float x0, float y0, float x1, float y1) b) => a.x0 < b.x1 && a.x1 > b.x0 && a.y0 < b.y1 && a.y1 > b.y0;
                // RaidHud 의 시간, 탈출 지점 목록, 상태, 무기와 투척물
                var huds = new[] { (20f, 16f, 400f, 90f), (w - 500f, 16f, w - 20f, 56f + exits * 30f), (20f, h - 334f, 440f, h - 16f), (w - 380f, h - 170f, w - 20f, h - 16f) };
                foreach (var a in new[] { frame, panel })
                {
                    check(a.x0 >= 0f && a.y0 >= 0f && a.x1 <= w && a.y1 <= h, n + " 화면 안에 있음");
                    check(!huds.Any(b => Meets(a, b)), n + " 다른 칸을 가리지 않음");
                }
                check(!Meets(frame, panel), n + " 지도와 풀이 판이 겹치지 않음");
                check(p.Side >= 860f, n + $" 지도가 작지 않음 ({p.Side:0})");
            }
    }

    /// <summary>일곱 지도의 진짜 이름들로, 넓은 화면과 좁은 화면, 여러 배율에서.</summary>
    static void Names(Action<bool, string> check)
    {
        foreach (var map in MapDatabase.All)
        {
            var plan = map.Plan;
            // (지도 한 변, 글자 크기): 넓은 화면, 네모난 화면, 글자를 가장 키우는 작은 화면
            foreach (var (side, font) in new[] { (880f, 17f), (920f, 20f), (880f, 24f), (880f, 30f) })
                foreach (float zoom in new[] { 1f, 1.25f, 1.5625f, 2.44f, 4f, 8f })
                {
                    string n = $"지도 이름: {map.Id} 글자 {font} 배율 {zoom}";
                    var l = Make(plan, font, zoom);
                    MapNames.Place(l, side * zoom, plan.Half);
                    var on = l.Where(x => x.Shown).ToList();
                    int meets = 0, out_ = 0, onIcon = 0;
                    for (int i = 0; i < on.Count; i++)
                    {
                        var a = on[i];
                        if (a.Left < 0f || a.Top < 0f || a.Left + a.W > side * zoom || a.Top + a.H > side * zoom) out_++;
                        for (int j = i + 1; j < on.Count; j++)
                            if (a.Left < on[j].Left + on[j].W && a.Left + a.W > on[j].Left && a.Top < on[j].Top + on[j].H && a.Top + a.H > on[j].Top) meets++;
                        foreach (var k in l)
                        {
                            if (k.Icon <= 0f) continue;
                            float px = (k.X + plan.Half) / (plan.Half * 2f) * side * zoom, py = (plan.Half - k.Z) / (plan.Half * 2f) * side * zoom;
                            if (a.Left < px + k.Icon && a.Left + a.W > px - k.Icon && a.Top < py + k.Icon && a.Top + a.H > py - k.Icon) onIcon++;
                        }
                    }
                    check(meets == 0, n + $" 이름끼리 겹침 {meets}");
                    check(onIcon == 0, n + $" 기호를 가린 이름 {onIcon}");
                    check(out_ == 0, n + $" 지도 밖으로 나간 이름 {out_}");
                    check(l.All(x => !x.Must || x.Shown), n + " 탈출구 이름이 모두 보임: " + string.Join(",", l.Where(x => x.Must && !x.Shown).Select(x => x.Text)));
                    int all = l.Count(x => x.Text != null), lost = all - on.Count;
                    // 전체로 볼 때는 구역 이름이 거의 다 보이고, 키울수록 나머지도 나온다 (거의 같은 자리에 겹친 이름 한둘만 빠진다)
                    if (zoom < MapNames.MinorZoom) check(lost <= (font > 24f ? all * 0.4f : font > 20f ? all * 0.25f : all * 0.15f), n + $" 적지 못한 구역 이름 {lost}/{all}");
                    else if (zoom >= 4f) check(lost <= all * (font > 24f ? 0.06f : 0.02f), n + $" 적지 못한 이름 {lost}/{all}");
                }
            // 같은 것을 두 번 놓으면 같은 자리 (펼칠 때마다 이름이 옮겨 다니지 않는다)
            var p = Make(plan, 17f, 1f); var q = Make(plan, 17f, 1f);
            MapNames.Place(p, 880f, plan.Half); MapNames.Place(q, 880f, plan.Half); MapNames.Place(q, 880f, plan.Half);
            check(p.Zip(q, (a, b) => a.Shown == b.Shown && a.Left == b.Left && a.Top == b.Top).All(x => x), "지도 이름: " + map.Id + " 다시 놓아도 같은 자리");
        }
        // 붙어 있는 둘 가운데 중요한 것이 남는다
        var two = new List<MapName>();
        for (int i = 0; i < 40; i++) two.Add(new MapName { Text = "이름", W = 80f, H = 24f, Rank = i == 39 ? 0 : 5 });
        MapNames.Place(two, 400f, 50f);
        check(two[39].Shown && two.Count(x => x.Shown) < 40 && two[39].Left == 160f, "지도 이름: 몰리면 중요한 이름이 제자리를 얻고 나머지는 물러남");
    }

    static List<MapName> Make(MapPlan plan, float font, float zoom)
    {
        float Wide(string t, float f) => t.Sum(c => c > 255 ? 0.95f : 0.55f) * f + 10f;
        var l = new List<MapName>();
        int i = 0;
        foreach (var e in plan.Exits)
        {
            bool shut = i++ % 2 == 1;
            string t = e.Name + (shut ? " (폐쇄)" : e.Toll ? " (통행료 17,500)" : e.NoBackpack ? " (배낭 불가)" : "");
            l.Add(new MapName { Text = t, X = e.At.X, Z = e.At.Z, Icon = 15f, Rank = shut ? 2 : 0, Must = true, W = Wide(t, font), H = font * 1.5f });
        }
        if (plan.CacheSpots.Count > 0) l.Add(new MapName { Text = "보급고 (잠김)", X = plan.CacheSpots[0].X, Z = plan.CacheSpots[0].Z, Icon = 15f, Rank = 3, W = Wide("보급고 (잠김)", font), H = font * 1.5f });
        foreach (var r in plan.RescueSpots.Take(3)) l.Add(new MapName { Text = "구조 신호: 쓰러진 인형 갈피", X = r.X, Z = r.Z, Icon = 15f, Rank = 3, W = Wide("구조 신호: 쓰러진 인형 갈피", font), H = font * 1.5f });
        for (int k = 0; k < 4; k++) l.Add(new MapName { X = k * 90f - 150f, Z = k * 70f - 120f, Icon = 15f, Rank = 9 });   // 사용자가 남긴 표시 (이름 없음)
        foreach (var n in plan.Labels) if (n.Major || zoom >= MapNames.MinorZoom) l.Add(new MapName { Text = n.Text, X = n.At.X, Z = n.At.Z, Rank = n.Major ? 4 : 6, W = Wide(n.Text, n.Major ? font : font - 2f), H = (n.Major ? font : font - 2f) * 1.4f });
        return l;
    }

    static void Seen(Action<bool, string> check)
    {
        var s = new MapSeen(350f);
        check(s.Count == 0 && s.Percent == 0 && !s.Has(0f, 0f), "가 본 곳: 처음에는 없음");
        check(s.Walk(0f, 0f) && s.Has(0f, 0f) && s.Has(20f, -15f) && !s.Has(60f, 0f) && !s.Has(0f, -60f), "가 본 곳: 선 자리 둘레만 밝아짐");
        float area = s.Count * 49f, circle = (float)Math.PI * MapSeen.Reach * MapSeen.Reach;
        check(Math.Abs(area - circle) < circle * 0.15f, $"가 본 곳: 밝아진 넓이가 반지름 {MapSeen.Reach}m 원과 비슷함 ({area:0}/{circle:0})");
        check(s.Percent == 1, "가 본 곳: 첫걸음에 1%");
        int was = s.Count;
        check(!s.Walk(1f, 1f) && s.Count == was, "가 본 곳: 제자리걸음은 세지 않음");
        s.Walk(40f, 0f); int ahead = s.Count; s.Walk(0f, 0f);
        check(ahead > was && s.Count == ahead && s.Has(0f, 0f), "가 본 곳: 되돌아와도 두 번 세지 않고 지워지지 않음");
        check(!s.Has(200f, 200f), "가 본 곳: 가지 않은 곳은 그대로");
        // 센 수가 칸을 다시 센 것과 같고, 지도 끝과 밖에서도 탈이 없다
        s.Walk(350f, 350f); s.Walk(-350f, 349f); s.Walk(900f, -900f); s.Walk(-349f, -350f);
        check(s.Count == s.Lit.Count(v => v >= 128) && s.Has(349f, 349f) && !s.Has(351f, 0f), "가 본 곳: 지도 끝에서도 셈이 맞음");
        for (float x = -350f; x <= 350f; x += 20f) for (float z = -350f; z <= 350f; z += 20f) { if (x == 350f - 10f) break; s.Walk(x, z); }
        check(s.Count == MapSeen.N * MapSeen.N && s.Percent == 100, "가 본 곳: 구석구석 다니면 100%");
        var near = new MapSeen(350f);
        for (float x = -350f; x <= 350f; x += 20f) for (float z = -350f; z <= 290f; z += 20f) near.Walk(x, z);
        check(near.Percent > 85 && near.Percent < 100, "가 본 곳: 남은 데가 있으면 100%가 아님 " + near.Percent);
    }

    static void Marks(Action<bool, string> check)
    {
        var m = new MapMarks();
        check(m.Press(10f, 20f, 1, 5f) && m.All.Count == 1 && m.All[0].Kind == 1, "표시: 빈자리를 누르면 남음");
        check(m.Press(13f, 21f, 2, 5f) && m.All.Count == 0, "표시: 있는 자리를 누르면 지워짐");
        check(!m.Press(0f, 0f, 9, 5f) && m.All.Count == 0, "표시: 없는 갈래는 남지 않음");
        for (int i = 0; i < MapMarks.Max; i++) m.Press(i * 20f - 120f, -33.3f, i % MapMarks.Kinds, 5f);
        check(m.All.Count == MapMarks.Max && !m.Press(300f, 300f, 0, 5f) && m.All.Count == MapMarks.Max, "표시: 정한 수보다 많이 남지 않음");
        var back = MapMarks.Load(m.Save(), 350f);
        check(back.All.Count == m.All.Count && back.All.Zip(m.All, (a, b) => a.Kind == b.Kind && Math.Abs(a.X - b.X) < 0.06f && Math.Abs(a.Z - b.Z) < 0.06f).All(x => x), "표시: 저장하고 되읽으면 같음");
        check(m.Near(-118f, -33f, 30f) == 0 && m.Near(-95f, -33f, 30f) == 1, "표시: 겹쳐 닿으면 가까운 것을 고름");
        check(m.Press(-120f, -33f, 0, 5f) && m.All.Count == MapMarks.Max - 1, "표시: 꽉 차도 지울 수 있음");
        check(MapMarks.Load(null, 350f).All.Count == 0 && MapMarks.Load("망가짐;1,2;7,0,0;0,NaN,0;0,999,0;2,5.5,-6", 350f).All.Count == 1, "표시: 망가진 저장과 지도 밖의 것은 버림");
        check(MapMarks.Load(string.Join(";", Enumerable.Repeat("0,1,1", 50)), 350f).All.Count == MapMarks.Max, "표시: 되읽을 때도 수를 지킴");
        check(Enumerable.Range(0, MapMarks.Kinds).Select(MapMarks.NameOf).Distinct().Count() == MapMarks.Kinds, "표시: 갈래마다 이름이 다름");
    }

    static void Window(Action<bool, string> check)
    {
        var w = new MapWindow { Half = 350f, Side = 880f, Zoom = 1f };
        w.Look(200f, -300f);
        check(w.X == 0f && w.Z == 0f, "지도 창: 전체로 볼 때는 가운데");
        w.ToScreen(-350f, 350f, out float a, out float b);
        check(Math.Abs(a) < 0.01f && Math.Abs(b) < 0.01f, "지도 창: 북서쪽 끝이 왼쪽 위");
        w.ToMap(100f, 700f, out float x0, out float z0);
        w.ZoomAt(100f, 700f, 3f);
        w.ToMap(100f, 700f, out float x1, out float z1);
        check(Math.Abs(x0 - x1) < 0.1f && Math.Abs(z0 - z1) < 0.1f, "지도 창: 키워도 마우스 밑의 땅은 제자리");
        w.ZoomAt(0f, 0f, 99f); check(w.Zoom == MapWindow.MaxZoom, "지도 창: 배율에 끝이 있음");
        w.Look(-9999f, 9999f);
        w.ToMap(0f, 0f, out x0, out z0); w.ToMap(880f, 880f, out x1, out z1);
        check(x0 >= -350.01f && z0 <= 350.01f && x1 <= 350f && z1 >= -350f, "지도 창: 지도 밖은 비추지 않음");
        w.ToMap(321f, 654f, out x0, out z0); w.ToScreen(x0, z0, out a, out b);
        check(Math.Abs(a - 321f) < 0.05f && Math.Abs(b - 654f) < 0.05f, "지도 창: 자리 바꿈이 서로 거꾸로");
        w.ZoomAt(440f, 440f, 0.1f); check(w.Zoom == 1f && w.X == 0f && w.Z == 0f, "지도 창: 다 줄이면 온 지도");
        for (float z = 1f; z <= MapWindow.MaxZoom; z *= 1.25f)
        {
            float unit = 880f * z / 700f; int m = MapWindow.Ruler(unit, 190f);
            check(m * unit <= 190f && m * unit >= 60f, $"거리 자: 배율 {z:0.0} 에서 {m}m 가 알맞은 길이 ({m * unit:0})");
        }
    }

    static void Icons(Action<bool, string> check)
    {
        check(MapIcons.TurnOf(0f) == 0 && MapIcons.TurnOf(359f) == 0 && MapIcons.TurnOf(90f) == MapIcons.Turns / 4 && MapIcons.TurnOf(-90f) == MapIcons.Turns * 3 / 4 && MapIcons.TurnOf(719f) == 0, "지도 화살표: 방향 번호");
        var px = MapIcons.PaintIcons();
        var seen = new HashSet<string>();
        int w = MapIcons.Cell * MapIcons.Cols;
        foreach (MapIcon k in Enum.GetValues(typeof(MapIcon)))
        {
            // 모양만 (빛깔을 빼고) 견줘도 탈출구 세 가지가 다르다
            var shape = new char[256]; int ink = 0;
            for (int i = 0; i < 256; i++)
            {
                int x = (int)k % MapIcons.Cols * MapIcons.Cell + i % 16 * 4 + 2, y = (int)k / MapIcons.Cols * MapIcons.Cell + i / 16 * 4 + 2;
                shape[i] = px[(y * w + x) * 4 + 3] > 127 ? '1' : '0'; if (shape[i] == '1') ink++;
            }
            check(ink > 20, "지도 기호: " + k + " 이 그려짐");
            if (k <= MapIcon.ExitShut) check(seen.Add(new string(shape)), "지도 기호: " + k + " 의 모양이 다른 탈출구와 다름");
        }
        // 화살표는 바라보는 쪽으로 길다: 북쪽은 위, 동쪽은 오른쪽
        var ar = MapIcons.PaintArrows(); int aw = MapIcons.ArrowCell * MapIcons.ArrowCols;
        bool On(int turn, float u, float v) { int x = turn % MapIcons.ArrowCols * MapIcons.ArrowCell + (int)((u + 1f) * 48f), y = turn / MapIcons.ArrowCols * MapIcons.ArrowCell + (int)((v + 1f) * 48f); return ar[(y * aw + x) * 4 + 3] > 200; }
        check(On(0, 0f, 0.36f) && !On(0, 0f, -0.36f) && On(MapIcons.Turns / 4, 0.36f, 0f) && !On(MapIcons.Turns / 4, -0.36f, 0f), "지도 화살표: 바라보는 쪽을 가리킴");
    }

    static void Sheets(Action<bool, string> check)
    {
        var looks = new HashSet<int>();
        foreach (var map in MapDatabase.All)
        {
            check(looks.Add(MapPaper.Of(map.Layout).Paper), "지도 밑그림: " + map.Id + " 의 종이 빛깔이 다른 지도와 다름");
            var plan = map.Plan;
            const int n = 700;
            var a = new MapSheet(plan, n, map.Layout);
            int steps = 0; float last = 0f; bool forward = true;
            while (!a.Step()) { steps++; forward &= a.Progress >= last; last = a.Progress; }
            check(steps > 200 && forward && a.Progress == 1f, $"지도 밑그림: {map.Id} 을 잘게 나눠 그림 ({steps}걸음)");
            bool full = true; for (int i = 3; i < a.Pixels.Length; i += 4) full &= a.Pixels[i] == 255;
            for (int i = 3; i < a.Small.Length; i += 4) full &= a.Small[i] == 255;
            check(full && a.Small.Length == n / 2 * (n / 2) * 4, "지도 밑그림: " + map.Id + " 에 빈 화소가 없음");
            // 물은 푸르고, 찻길은 둘레 땅보다 밝고, 건물과 숲은 바탕과 다르다
            (int r, int g, int b) At(float x, float z) { int i = (Math.Min(n - 1, (int)((z + plan.Half) / (plan.Half * 2f) * n)) * n + Math.Min(n - 1, (int)((x + plan.Half) / (plan.Half * 2f) * n))) * 4; return (a.Pixels[i], a.Pixels[i + 1], a.Pixels[i + 2]); }
            bool Free(float x, float z) => !plan.Indoors(x, z, 2f) && !plan.HitsItem(x, z, 2.5f) && !plan.Bridges.Any(q => x > q.X0 - 2f && x < q.X1 + 2f && z > q.Z0 - 2f && z < q.Z1 + 2f);
            var wet = plan.Waters.Where(q => Free((q.X0 + q.X1) / 2f, (q.Z0 + q.Z1) / 2f) && Math.Abs(q.X0 + q.X1) < plan.Half * 2f && Math.Abs(q.Z0 + q.Z1) < plan.Half * 2f).Select(q => At((q.X0 + q.X1) / 2f, (q.Z0 + q.Z1) / 2f)).ToList();
            check(wet.All(c => c.b > c.r), "지도 밑그림: " + map.Id + " 의 물은 푸름");
            int paper = MapPaper.Of(map.Layout).Paper, land = (paper >> 8 & 255) - (paper >> 16 & 255) + 2;
            var trees = plan.Trees().Where(t => Free(t.X, t.Z)).Take(300).Select(t => At(t.X, t.Z)).ToList();
            check(trees.Count(c => c.g - c.r > land) > trees.Count * 0.9f, "지도 밑그림: " + map.Id + " 의 숲은 푸르스름함");
        }
    }
}
