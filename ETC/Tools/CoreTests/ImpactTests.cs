using System;
using System.Linq;
using Dollcov.Core.Progress;
using Dollcov.Data;

/// <summary>총알이 닿은 것의 재질 고르기, 재질마다 다른 모습, 조각 수의 한도, 창유리, 흔들림 검사.</summary>
static class ImpactTests
{
    public static void Run(Action<bool, string> check)
    {
        void Is(ImpactStuff got, ImpactStuff want, string what) => check(got == want, $"맞은 재질: {what} 은(는) {want} (나온 값 {got})");

        // 겉면 질감
        foreach (var (surf, want) in new[] { ("Grass", ImpactStuff.Grass), ("Asphalt", ImpactStuff.Stone), ("Dirt", ImpactStuff.Dirt), ("Concrete", ImpactStuff.Stone), ("Plaster", ImpactStuff.Plaster), ("Brick", ImpactStuff.Brick),
            ("Wood", ImpactStuff.Wood), ("Metal", ImpactStuff.Metal), ("RoofTile", ImpactStuff.Brick), ("Bark", ImpactStuff.Wood), ("Leaf", ImpactStuff.Leaf), ("Rock", ImpactStuff.Stone), ("없는 이름", ImpactStuff.Stone) })
            Is(ImpactRules.OfSurface(surf), want, surf);

        // 지도 물건: 모르는 것은 겉면 그대로, 아는 것은 맞은 자리로
        ImpactStuff Prop(PlanProp k, float y, float z = 0f, bool top = false, ImpactStuff plain = ImpactStuff.Metal, float x = 0f) => ImpactRules.OfProp(k, x, y, z, top, plain);
        Is(Prop(PlanProp.Container, 1f), ImpactStuff.Metal, "화물 상자");
        Is(Prop(PlanProp.Workbench, 0.5f, plain: ImpactStuff.Wood), ImpactStuff.Wood, "작업대");
        Is(Prop(PlanProp.Car, 0.6f), ImpactStuff.Metal, "차 문"); Is(Prop(PlanProp.Car, 1.2f), ImpactStuff.Glass, "차창"); Is(Prop(PlanProp.Car, 1.5f, top: true), ImpactStuff.Metal, "차 지붕");
        Is(Prop(PlanProp.Truck, 2.2f, 3f), ImpactStuff.Glass, "짐차 앞창"); Is(Prop(PlanProp.Truck, 2.2f, -1f), ImpactStuff.Metal, "짐차 짐칸");
        Is(Prop(PlanProp.Bed, 0.6f), ImpactStuff.Cloth, "침대"); Is(Prop(PlanProp.Sofa, 0.4f), ImpactStuff.Cloth, "소파"); Is(Prop(PlanProp.Mannequin, 1.2f), ImpactStuff.Doll, "마네킹");
        Is(Prop(PlanProp.Sandbags, 0.5f), ImpactStuff.Sand, "모래 자루"); Is(Prop(PlanProp.Snowman, 1f), ImpactStuff.Snow, "눈사람"); Is(Prop(PlanProp.HayBale, 1f), ImpactStuff.Straw, "짚더미");
        Is(Prop(PlanProp.Aquarium, 1.1f), ImpactStuff.Glass, "어항"); Is(Prop(PlanProp.Aquarium, 0.4f), ImpactStuff.Wood, "어항 받침"); Is(Prop(PlanProp.Toilet, 0.5f), ImpactStuff.Ceramic, "변기");

        // 땅: 물, 얼음, 다리, 실내, 눈
        var plan = new MapPlan();
        plan.Waters.Add(new PlanRoad(0f, 0f, 20f, 20f));
        plan.Ice.Add(new PlanRoad(30f, 0f, 40f, 10f));
        plan.Roads.Add(new PlanRoad(50f, 0f, 60f, 10f));
        plan.Buildings.Add(new PlanBuilding("집", default, 70f, 0f, 80f, 10f, 3f));
        ImpactStuff Ground(float x, float z, bool snowy, ImpactStuff floor) => ImpactRules.OfGround(plan, x, z, snowy, floor);
        Is(Ground(10f, 10f, false, ImpactStuff.Grass), ImpactStuff.Water, "물"); Is(Ground(10f, 10f, true, ImpactStuff.Grass), ImpactStuff.Water, "눈 지도의 물");
        Is(Ground(35f, 5f, true, ImpactStuff.Grass), ImpactStuff.Ice, "얼음");
        Is(Ground(-10f, 5f, true, ImpactStuff.Grass), ImpactStuff.Snow, "눈밭"); Is(Ground(-10f, 5f, false, ImpactStuff.Grass), ImpactStuff.Grass, "풀밭");
        Is(Ground(55f, 5f, true, ImpactStuff.Stone), ImpactStuff.Stone, "치운 길"); Is(Ground(55f, 5f, true, ImpactStuff.Dirt), ImpactStuff.Dirt, "치운 흙길");
        Is(Ground(75f, 5f, true, ImpactStuff.Dirt), ImpactStuff.Dirt, "실내 흙바닥"); Is(Ground(75f, 5f, true, ImpactStuff.Wood), ImpactStuff.Wood, "실내 마루");
        Is(ImpactRules.OfGround(null, 0f, 0f, false, ImpactStuff.Stone), ImpactStuff.Stone, "설계도 없는 지도");

        // 모습: 재질마다 눈에 띄게 다르고, 한 번에 만드는 수에 한도가 있다
        var all = (ImpactStuff[])Enum.GetValues(typeof(ImpactStuff));
        foreach (var s in all)
        {
            var l = ImpactRules.Look(s);
            check(l != null && l.Bits > 0 && l.Count <= 18, $"맞은 모습: {s} 조각 수 {l?.Count}");
            foreach (var o in all)
            {
                if (o <= s) continue;
                var k = ImpactRules.Look(o);
                float tone = Math.Abs(l.Br - k.Br) + Math.Abs(l.Bg - k.Bg) + Math.Abs(l.Bb - k.Bb);
                bool second = (l.Bits2 > 0) != (k.Bits2 > 0) || l.Bits2 > 0 && l.Bit2 != k.Bit2;
                check(l.Bit != k.Bit || second || tone > 0.25f || Math.Abs(l.Sparks - k.Sparks) > 4, $"맞은 모습: {s} 와 {o} 가 구별됨");
            }
        }
        check(all.All(s => s == ImpactStuff.Metal || ImpactRules.Look(s).Sparks < ImpactRules.Look(ImpactStuff.Metal).Sparks / 2), "맞은 모습: 불꽃은 쇠에서 가장 크게 튄다");
        foreach (var s in new[] { ImpactStuff.Wood, ImpactStuff.Snow, ImpactStuff.Water, ImpactStuff.Cloth, ImpactStuff.Leaf, ImpactStuff.Dirt, ImpactStuff.Sand }) check(ImpactRules.Look(s).Sparks == 0, $"맞은 모습: {s} 에서는 불꽃이 없다");

        // 얼마나 만들지
        check(ImpactRules.Detail(10f, true, 0f, 0) == 1f && ImpactRules.Detail(10f, false, 0f, 0) == 0f && ImpactRules.Detail(ImpactRules.FarLimit + 1f, true, 0f, 0) == 0f && ImpactRules.Detail(10f, true, 0.95f, 0) == 0f, "맞은 모습: 화면 밖과 먼 곳, 조각이 꽉 찬 때는 건너뜀");
        check(ImpactRules.Detail(10f, true, 0.6f, 0) < 1f && ImpactRules.Detail(10f, true, 0f, 12) < ImpactRules.Detail(10f, true, 0f, 5) && ImpactRules.Detail(60f, true, 0f, 0) < ImpactRules.Detail(40f, true, 0f, 0), "맞은 모습: 몰리거나 멀수록 적게");
        check(ImpactRules.Scale(10, 0.5f) == 5 && ImpactRules.Scale(3, 0.1f) == 1 && ImpactRules.Scale(0, 1f) == 0 && ImpactRules.Scale(5, 0f) == 0, "맞은 모습: 조각 수 줄이기");

        // 창유리
        foreach (bool strip in new[] { false, true })
        {
            var w = new WindowPanes(strip ? 2.6f : 1.15f, 1.2f, strip);
            check(w.Count == 4, $"창유리: 칸 수 {w.Count}");
            for (int i = 0; i < w.Count; i++)
            {
                var r = w.Rect(i);
                check(r.Z1 > r.Z0 + 0.1f && r.Y1 > r.Y0 + 0.1f && w.At((r.Z0 + r.Z1) * 0.5f, (r.Y0 + r.Y1) * 0.5f) == i, "창유리: 칸 가운데는 그 칸 " + i);
            }
            check(w.At(0f, 0f) == -1 && w.At(5f, 0f) == -1, "창유리: 창살과 창 밖은 유리가 아님");
            check(w.Hit(0, 0f, 0f, false) && w[0] == WindowPanes.Crack.Cracked && w[1] == WindowPanes.Crack.Whole, "창유리: 첫 발에 그 칸만 금");
            check(w.Hit(0, 0f, 0f, false) && w[0] == WindowPanes.Crack.Broken && !w.Hit(0, 0f, 0f, false), "창유리: 둘째 발에 깨지고 더는 바뀌지 않음");
            check(w.Hit(1, 0f, 0f, true) && w[1] == WindowPanes.Crack.Broken, "창유리: 폭발에는 바로 깨짐");
        }

        // 흔들림: 밀리면 기울고, 한도를 넘지 않고, 느린 장면에서도 잦아든다
        foreach (float dt in new[] { 0.008f, 0.033f, 0.25f })
        {
            var s = new Sway { Speed = 60f };
            float top = 0f;
            for (float t = 0f; t < 12f; t += dt) { s.Step(dt, 1.7f, 1.5f, 12f); top = Math.Max(top, Math.Abs(s.Angle)); }
            check(top > 0.5f && top <= 12f && s.Still, $"흔들림: 한 장면 {dt}초에 가장 크게 {top:0.0}도, 끝에 {s.Angle:0.00}도");
        }

        // 물건 찾기: 진짜 지도의 물건 가운데를 물으면 그 물건(또는 겹친 더 작은 것)이 나온다
        foreach (var map in MapDatabase.All.ToList())
        {
            if (map.Plan == null) continue;
            var f = new ImpactRules.Finder(map.Plan);
            int miss = 0, seen = 0;
            foreach (var i in map.Plan.Items)
            {
                var (w, h, d) = PlanItem.SizeOf(i.Kind);
                if (h <= 0f) continue;
                seen++;
                if (!f.Find(i.X, h * 0.5f, i.Z, out var k, out _, out _)) { miss++; continue; }
                var (kw, _, kd) = PlanItem.SizeOf(k);
                if (kw * kd > w * d + 0.001f) miss++;
            }
            check(seen > 50 && miss == 0, $"{map.Id} 맞은 물건 찾기: {seen}개 가운데 {miss}개 놓침");
        }
        // 돌려 놓은 물건의 좌표: 옆으로 돌린 짐차의 앞창
        var turned = new MapPlan();
        turned.Items.Add(new PlanItem(PlanProp.Truck, 10f, 10f, 90f));
        check(new ImpactRules.Finder(turned).Find(13.4f, 2.2f, 10f, out var truck, out float lx, out float lz) && truck == PlanProp.Truck && Math.Abs(lx) < 0.01f && Math.Abs(lz - 3.4f) < 0.01f, $"돌려 놓은 물건의 좌표 ({lx}, {lz})");
    }
}
