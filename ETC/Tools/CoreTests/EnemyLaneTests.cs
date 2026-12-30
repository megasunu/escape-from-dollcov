using System;
using Dollcov.Core.Enemies;

// 적의 엄폐 자리(물체의 실제 모양)와 동료 사선·이어 돌기 규칙 검사.
static class EnemyLaneTests
{
    static Flat[] Box(float x, float z, float w, float d, float yaw)
    {
        double a = yaw * Math.PI / 180.0;
        float c = (float)Math.Cos(a), s = (float)Math.Sin(a);
        var p = new Flat[8];
        for (int i = 0; i < 8; i++)
        {
            // 위아래 꼭짓점이 겹치는 여덟 점 (게임에서 넣는 것과 같다). 셈 오차처럼 아주 조금 흔든다
            float u = ((i & 1) == 0 ? -w : w) * 0.5f, v = ((i & 4) == 0 ? -d : d) * 0.5f, e = (i & 2) == 0 ? 1e-5f : -1e-5f;
            p[i] = new Flat(x + u * c + v * s + e, z + v * c - u * s - e);
        }
        return p;
    }

    /// <summary>점에서 모양까지의 거리 (안이면 음수).</summary>
    static float Gap(CoverShape s, Flat p)
    {
        float best = float.MaxValue; bool inside = true;
        for (int i = 0; i < s.Count; i++)
        {
            Flat a = s[i], b = s[(i + 1) % s.Count];
            var e = b - a;
            if (Flat.Cross(e, p - a) < 0f) inside = false;
            float t = Math.Max(0f, Math.Min(1f, Flat.Dot(p - a, e) / Flat.Dot(e, e)));
            best = Math.Min(best, Flat.Distance(p, a + e * t));
        }
        return inside ? -best : best;
    }

    public static void Run(Action<bool, string> check)
    {
        Shapes(check);
        Few(check);
        Lanes(check);
        Flanks(check);
    }

    static void Shapes(Action<bool, string> check)
    {
        var shape = new CoverShape();
        var spots = new CoverSpot[CoverShape.MaxSpots];
        // 어느 방향으로 돌려도 꼭짓점 넷, 넓은 상자·긴 벽 모두 자리가 나오고 모두 가려진다
        bool four = true, some = true, hidden = true, clear = true, open = true, near = true, corner = true;
        foreach (var (w, d) in new[] { (12f, 0.25f), (8f, 6f), (2.4f, 1.2f), (1f, 1f), (20f, 0.3f) })
            for (int yaw = 0; yaw < 180; yaw += 5)
                for (int dir = 0; dir < 360; dir += 45)
                {
                    shape.SetHull(Box(3f, -2f, w, d, yaw), 8);
                    if (shape.Count != 4) four = false;
                    var threat = new Flat(3f + 18f * (float)Math.Sin(dir * Math.PI / 180), -2f + 18f * (float)Math.Cos(dir * Math.PI / 180));
                    int n = shape.FindSpots(threat, new Flat(5f, 0f), spots);
                    float seen = shape.WidthFrom(threat);
                    if (seen > 0.8f && n == 0) some = false;
                    bool peek = false;
                    for (int i = 0; i < n; i++)
                    {
                        var s = spots[i];
                        float gap = Gap(shape, s.Pos);
                        if (!shape.Blocks(threat, s.Pos)) hidden = false;
                        if (gap < 0.45f) clear = false;   // 몸(반지름 0.35)이 벽에 닿지 않는다
                        if (gap > 0.75f && seen > 3f) near = false; // 큰 물체에서는 면에 붙어 선다
                        for (int k = 0; k < s.Peeks; k++)
                        {
                            var q = k == 0 ? s.PeekA : s.PeekB;
                            peek = true;
                            if (shape.Blocks(threat, q) || Gap(shape, q) < 0.45f || Flat.Distance(q, s.Pos) > CoverShape.MaxPeek + 0.01f) open = false;
                        }
                    }
                    if (seen > 0.8f && !peek) corner = false;
                }
        check(four, "돌린 상자의 모양은 늘 꼭짓점 넷");
        check(some, "어느 방향으로 돌린 물체에서도 숨을 자리가 나온다");
        check(hidden, "뽑은 자리는 모두 상대에게서 가려진다");
        check(clear, "뽑은 자리는 벽에 끼지 않는다");
        check(near, "큰 물체에서는 돌린 면에 붙어 선다 (경계 상자의 빈 귀퉁이가 아니라)");
        check(open, "나가 쏘는 자리에서는 상대가 보이고 벽에 끼지 않는다");
        check(corner, "어느 방향으로 돌려도 모서리에서 나가 쏠 자리가 있다");

        // 얇은 벽을 끝에서 보면 숨을 데가 없다. 가는 기둥도 엄폐가 아니다
        shape.SetHull(Box(0f, 0f, 0.25f, 10f, 0f), 8);
        check(shape.FindSpots(new Flat(0f, 20f), new Flat(1f, 0f), spots) == 0, "얇은 벽을 끝에서 보면 가려 주지 못한다");
        shape.SetRound(new Flat(0f, 0f), 0.2f);
        check(shape.FindSpots(new Flat(0f, 20f), new Flat(1f, 0f), spots) == 0, "가는 기둥은 엄폐가 아니다");
        shape.SetRound(new Flat(0f, 0f), 1f);
        int r = shape.FindSpots(new Flat(0f, 20f), new Flat(1f, 0f), spots);
        check(r > 0 && spots[0].Pos.Z < -1.3f && spots[0].Pos.Z > -2f && Math.Abs(spots[0].Pos.X) < 0.2f && spots[0].Peeks == 2, "바위 바로 뒤, 양옆으로 나갈 수 있다");

        // 상대가 물체 안(또는 바로 위)이면 자리 없음, 모양이 되지 않는 점들도 탈 나지 않는다
        check(shape.FindSpots(new Flat(0.1f, 0f), new Flat(3f, 0f), spots) == 0, "상대와 겹친 물체는 쓰지 않는다");
        shape.SetHull(new[] { new Flat(0, 0), new Flat(1, 0), new Flat(2, 0) }, 3);
        check(shape.Count == 0 && shape.FindSpots(new Flat(0, 9), new Flat(0, 0), spots) == 0, "한 줄로 놓인 점은 모양이 아니다");
        // 기울어진 상자: 여덟 꼭짓점의 바깥을 감싼다
        shape.SetHull(new[] { new Flat(0, 0), new Flat(2, 0), new Flat(0, 1), new Flat(2, 1), new Flat(1, -0.5f), new Flat(3, -0.5f), new Flat(1, 0.5f), new Flat(3, 0.5f) }, 8);
        check(shape.Count == 6, "기울어진 상자는 여섯 모");
    }

    static void Few(Action<bool, string> check)
    {
        var few = new BestFew(4);
        var values = new[] { 5f, 1f, 9f, 3f, 7f, 2f, 8f };
        for (int i = 0; i < values.Length; i++) few.Add(i, values[i]);
        check(few.Count == 4 && few.Id(0) == 1 && few.Id(1) == 5 && few.Id(2) == 3 && few.Id(3) == 0, "가까운 물체 넷만 순서대로 남긴다");
        few.Clear();
        few.Add(3, 1f);
        check(few.Count == 1 && few.Id(0) == 3, "비운 뒤 다시 쓴다");
    }

    static void Lanes(Action<bool, string> check)
    {
        var me = new Flat(0, 0); var foe = new Flat(0, 20);
        check(FireLanes.Blocked(me, foe, new Flat(0.2f, 8f)), "사선 위의 동료는 막는 것");
        check(!FireLanes.Blocked(me, foe, new Flat(1.2f, 8f)), "옆으로 비켜선 동료는 막지 않음");
        check(!FireLanes.Blocked(me, foe, new Flat(0f, -3f)), "등 뒤의 동료는 막지 않음");
        check(!FireLanes.Blocked(me, foe, new Flat(0f, 23f)), "상대 너머의 동료는 막지 않음");
        check(!FireLanes.Blocked(me, me, me), "상대와 겹쳐도 탈 나지 않음");
        FireLanes.Blocked(me, foe, new Flat(0f, 5f), out float along);
        check(Math.Abs(along - 0.25f) < 0.001f, "사선 위 어디쯤인지 안다");
        check(FireLanes.SideAwayFrom(me, foe, new Flat(0.3f, 8f)) == -1 && FireLanes.SideAwayFrom(me, foe, new Flat(-0.3f, 8f)) == 1, "동료의 반대쪽으로 비켜선다");
        var mates = new[] { new Flat(0f, 5f) };
        check(FireLanes.PathCost(new[] { new Flat(-5, 10), new Flat(5, 10) }, 2, foe, mates, 1) == 1f, "동료의 사선을 가로지르는 길");
        check(FireLanes.PathCost(new[] { new Flat(-5, 2), new Flat(5, 2) }, 2, foe, mates, 1) == 0f, "동료 등 뒤로 지나는 길은 괜찮다");
        check(FireLanes.PathCost(new[] { new Flat(-5, 10), new Flat(0, 10) }, 2, foe, mates, 1) >= 3f, "동료의 사선 위에 멈춰 서면 안 된다");
        check(Math.Abs(FireLanes.AngleBetween(foe, new Flat(0, 10), new Flat(10, 20)) - 90f) < 0.01f, "벌어진 각도");
    }

    static void Flanks(Action<bool, string> check)
    {
        var moves = new FireLanes.FlankMove[4];
        var foe = new Flat(0, 0); var self = new Flat(0, -12);
        // 동료가 없으면 예전과 같다: 고른 방향으로 80도
        int n = FireLanes.FlankMoves(self, foe, 1, 0f, true, new Flat[0], 0, moves);
        check(n == 4 && moves[0].Side == 1 && moves[0].Angle == 80f, "막는 동료가 없으면 고른 쪽 80도부터");
        check(Math.Abs(moves[0].Pos.Length - 12f) < 0.01f, "상대와의 거리를 지키며 돈다");
        check(moves[0].Pos.X < 0f, "상대를 가운데 두고 시계 방향으로 돈다");
        // 고른 쪽에 가까이 붙은 동료의 사선을 가로지르게 되면, 가로지르지 않는 자리를 먼저 고른다
        var mates = new[] { new Flat(-9f, -9f) };
        n = FireLanes.FlankMoves(self, foe, 1, 0f, true, mates, 1, moves);
        check(n > 0 && FireLanes.PathCost(new[] { self, moves[0].Pos }, 2, foe, mates, 1) == 0f, "동료의 사선을 가로지르지 않는 쪽으로 돈다");
        for (int i = 1; i < n; i++) if (moves[i].Cost < moves[i - 1].Cost) check(false, "옆돌기 자리는 나은 순서");
        // 이어 돌 때는 같은 쪽으로만, 합쳐서 150도를 넘지 않는다
        n = FireLanes.FlankMoves(self, foe, 1, 80f, false, mates, 1, moves);
        bool same = n > 0;
        for (int i = 0; i < n; i++) if (moves[i].Side != 1 || 80f + moves[i].Angle > FireLanes.MaxTurn) same = false;
        check(same, "이어 돌 때 되돌아가거나 등 뒤까지 가지 않는다");

        check(FireLanes.KeepFlanking(1, 80f, false, 180f, 14f, 1f), "돌았는데 안 보이면 이어서 돈다");
        check(!FireLanes.KeepFlanking(1, 80f, true, 90f, 14f, 1f), "옆에서 보이면 그만 돌고 싸운다");
        check(FireLanes.KeepFlanking(1, 60f, true, 20f, 14f, 1f), "보여도 아직 정면이면 이어서 돈다");
        check(!FireLanes.KeepFlanking(FireLanes.MaxLegs, 80f, false, 180f, 14f, 1f), "끝없이 돌지 않는다");
        check(!FireLanes.KeepFlanking(2, 140f, false, 180f, 14f, 1f), "충분히 돌았으면 그만");
        check(!FireLanes.KeepFlanking(1, 80f, false, 180f, 5f, 1f), "가까우면 그만 돌고 싸운다");
        check(!FireLanes.KeepFlanking(1, 80f, false, 180f, 14f, 0.4f), "다쳤으면 더 돌지 않는다");
    }
}
