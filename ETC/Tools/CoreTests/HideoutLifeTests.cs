using System;
using System.Collections.Generic;
using System.Linq;
using Dollcov.Core.Items;
using Dollcov.Core.Nature;
using Dollcov.Core.Profile;
using Dollcov.Core.Progress;

/// <summary>살아 있는 은신처: 시각과 날씨에 따른 빛, 벽에 거는 것, 움직이는 그물, 시설 둘레, 동료의 하루. 걷는 자리와 그리기 수와 저장이 그대로인지도 본다.</summary>
static class HideoutLifeTests
{
    sealed class Pen : IHidePen
    {
        public int Faces, Glows, Faults;
        public bool Bad;
        public readonly HashSet<(HideLayer, int)> Parts = new HashSet<(HideLayer, int)>();
        public readonly List<(HideLayer l, HidePoint lo, HidePoint hi)> Bits = new List<(HideLayer, HidePoint, HidePoint)>();
        public readonly List<(HidePoint at, Tint c, float power)> Lights = new List<(HidePoint, Tint, float)>();
        public void Quad(HideLayer l, int g, HidePoint a, HidePoint b, HidePoint c, HidePoint d, HidePoint f, Tint ca, Tint cb, Tint cc, Tint cd, float tex)
        {
            Faces += c.X == d.X && c.Y == d.Y && c.Z == d.Z ? 1 : 2;
            bool wall = l == HideLayer.Shell || l == HideLayer.Lining;
            foreach (var k in new[] { ca, cb, cc, cd }) Bad |= !(k.R >= 0f && k.R <= 1f && k.G >= 0f && k.G <= 1f && k.B >= 0f && k.B <= 1f);
            if (wall != g >= 0 || float.IsNaN(a.X + b.Y + c.Z + d.X + f.Y)) Bad = true;
            Parts.Add((l, g));
            HidePoint[] p = { a, b, c, d };
            Bits.Add((l, new HidePoint(p.Min(q => q.X), p.Min(q => q.Y), p.Min(q => q.Z)), new HidePoint(p.Max(q => q.X), p.Max(q => q.Y), p.Max(q => q.Z))));
        }
        public void Glow(HidePoint at, HidePoint a, HidePoint b, Tint c, float power, float fault)
        {
            Glows++; if (fault > 0f) Faults++;
            Bad |= !(power >= 0f && power <= 1.01f) || float.IsNaN(at.X + at.Z + a.X + b.Z);
            Lights.Add((at, c, power));
        }
        public int Draws => Parts.Count + Parts.Count(k => k.Item1 == HideLayer.Shell || k.Item1 == HideLayer.Things) + (Glows > 0 ? 2 : 0);
    }

    static readonly Weather[] s_Weathers = { Weather.Clear, Weather.Cloudy, Weather.Fog, Weather.Rain, Weather.Blizzard };

    static PlayerProfile Rich()
    {
        var p = new PlayerProfile();
        foreach (var d in ItemDatabase.All)
            if (d.Category == ItemCategory.Valuable || d.Category == ItemCategory.Food || d.Category == ItemCategory.Material || d.Category == ItemCategory.Medical) p.Stash.TryAdd(ItemDatabase.Create(d.Id, Math.Min(4, Math.Max(1, d.MaxStack))));
        foreach (var d in ItemDatabase.All.Where(d => d.Category == ItemCategory.Weapon).Take(5)) p.Stash.TryAdd(ItemDatabase.Create(d.Id));
        foreach (var n in NoteDatabase.All) p.ReadNotes.Add(n.Id);
        foreach (var a in Achievements.All) p.Achievements.Add(a.Id);
        foreach (var m in MapDatabase.All) p.Stats.EscapedMaps.Add(m.Id);
        return p;
    }

    public static void Run(Action<bool, string> check)
    {
        Skies(check);
        Floors(check);
        Keeps(check);
        Stirs(check);
        Day(check);
    }

    // ── 시각과 날씨 ──

    static void Skies(Action<bool, string> check)
    {
        float Light(Tint c) => c.R * 0.3f + c.G * 0.59f + c.B * 0.11f;
        foreach (var w in s_Weathers)
        {
            HideoutSky last = null; bool smooth = true;
            for (float h = 0f; h < 24f; h += 0.05f)
            {
                var s = new HideoutSky(h, w);
                if (last != null) smooth &= Math.Abs(Light(s.GlassHigh) - Light(last.GlassHigh)) < 0.04f && Math.Abs(Light(s.Haze) - Light(last.Haze)) < 0.03f && Math.Abs(s.BeamPower - last.BeamPower) < 0.09f;
                last = s;
                foreach (Floor f in Enum.GetValues(typeof(Floor)))
                {
                    s.Room(f, out float pitch, out _, out _, out float power, out float shadow, out var amb);
                    if (!(pitch >= 30f && pitch <= 70f && power >= 0f && power < 1.3f && shadow > 0f && shadow <= 0.8f && Light(amb) > 0.2f)) smooth = false;
                }
            }
            check(smooth, $"은신처 하늘: {w} 하루 내내 튀지 않고 방이 늘 보일 만큼 밝음");
        }
        HideoutSky noon = new HideoutSky(13f, Weather.Clear), dusk = new HideoutSky(18.6f, Weather.Clear), night = new HideoutSky(23.5f, Weather.Clear), eve = new HideoutSky(21f, Weather.Clear), rain = new HideoutSky(13f, Weather.Rain);
        check(Light(noon.GlassHigh) > 3f * Light(night.GlassHigh) && Light(noon.Outdoors(new Tint(0.5f, 0.5f, 0.5f), 0.2f)) > 2f * Light(night.Outdoors(new Tint(0.5f, 0.5f, 0.5f), 0.2f)), "은신처 하늘: 밤의 창과 마당은 낮보다 훨씬 어두움");
        check(dusk.Beam.R > dusk.Beam.B * 1.8f && dusk.Slant > noon.Slant * 1.5f && night.Beam.B > night.Beam.R, "은신처 하늘: 노을은 붉고 길게 들고, 달빛은 푸름");
        check(new HideoutSky(8f, Weather.Clear).SunX < 0f && new HideoutSky(17f, Weather.Clear).SunX > 0f, "은신처 하늘: 아침 해는 동쪽에서, 저녁 해는 서쪽에서 듦");
        check(noon.Lamp(RoomUse.Home, false, false) == 0f && eve.Lamp(RoomUse.Home, false, false) == 1f && rain.Lamp(RoomUse.Home, false, false) > 0.5f, "은신처 등: 맑은 낮에는 꺼지고 저녁과 비 오는 날에는 켜짐");
        check(night.Lamp(RoomUse.Bed, false, false) < 0.3f && night.Lamp(RoomUse.Hotel, false, true) > 0.4f && night.Lamp(RoomUse.Works, true, false) > 0.5f, "은신처 등: 잘 때는 침실을 어둡게 하고 복도와 지하는 켜 둠");
        check(rain.BeamPower == 0f && rain.SoftPower > 0f, "은신처 하늘: 비 오는 날에는 빛줄기 없이 번진 빛만 듦");
        foreach (var s in new[] { noon, night })
        {
            s.Room(Floor.Basement, out float bp, out _, out var bc, out float bw, out _, out var ba); s.Room(Floor.Ground, out float gp, out _, out var gc, out float gw, out _, out var ga);
            float At(float p, Tint c, float w, Tint m) => Light(c) * w * (float)Math.Sin(p * Math.PI / 180) + Light(m);
            check(At(bp, bc, bw, ba) > 0.72f * At(gp, gc, gw, ga), $"은신처 등: 지하도 다른 층만큼 밝음 ({At(bp, bc, bw, ba) / At(gp, gc, gw, ga):0.00})");
        }
        var seen = Enumerable.Range(0, 400).Select(HideoutSky.WeatherOf).ToList();
        check(s_Weathers.All(w => seen.Contains(w)) && seen.Count(w => w == Weather.Clear) > 150 && seen[0] == Weather.Clear && HideoutSky.WeatherOf(37) == HideoutSky.WeatherOf(37), "은신처 날씨: 출격 수로 정해져 늘 같고, 맑은 날이 가장 많음");
    }

    // ── 층마다 ──

    static void Floors(Action<bool, string> check)
    {
        var stations = Enum.GetValues(typeof(StationType)).Cast<StationType>().ToList();
        var keep = HideoutKeep.Of(Rich());
        foreach (Floor floor in Enum.GetValues(typeof(Floor)))
            foreach (int grade in new[] { 1, 5 })
                foreach (var (hour, w) in new[] { (13f, Weather.Cloudy), (18.8f, Weather.Clear), (23.5f, Weather.Clear), (20f, Weather.Blizzard) })
                {
                    var plan = HideoutLayout.Plan(floor, DwellingDatabase.Rooms, stations);
                    var sky = new HideoutSky(hour, w);
                    HideoutDecor Make(bool live) => live
                        ? new HideoutDecor(plan, grade, r => true, f => true) { Sky = sky, Keep = keep, Stir = new HideoutStir(hour, 5f), LevelOf = t => grade }
                        : new HideoutDecor(plan, grade, r => true, f => true);
                    string n = $"살아 있는 은신처 {floor} {grade}등급 {hour}시 {w}";
                    Pen was = new Pen(), now = new Pen(), twice = new Pen();
                    Make(false).Draw(was);
                    var decor = Make(true); decor.Draw(now);
                    var again = Make(true); again.Draw(twice);
                    check(!now.Bad, n + " 바른 수와 빛깔");
                    check(now.Faces == twice.Faces && now.Glows == twice.Glows && decor.Stir.Mesh.V.SequenceEqual(again.Stir.Mesh.V), n + " 늘 같은 모습");
                    check(now.Draws == was.Draws, $"{n} 벽과 바닥의 그리기가 그대로 {was.Draws} → {now.Draws}");
                    check(now.Faces < was.Faces + 9000 && now.Faces < 38000, $"{n} 면 {was.Faces} → {now.Faces}");
                    check(decor.Walls.SelectMany(g => g.Solids).Count() == Make(false).Walls.SelectMany(g => g.Solids).Count(), n + " 충돌 상자가 그대로");

                    var open = plan.Rooms.Select(r => (r.X + 0.45f, r.Z + 0.45f, r.X + r.W - 0.45f, r.Z + r.D - 0.45f)).ToList();
                    open.Add((plan.CorridorX0 + 0.35f, -0.95f, plan.CorridorX1 - 0.35f, 0.95f));
                    if (plan.HasHall) open.Add((plan.HallX0 + 0.4f, -3.65f, plan.HallX1 - 0.4f, 3.65f));
                    int block = now.Bits.Count(b => b.hi.Y > 0.05f && b.lo.Y < 1.72f && open.Any(o => b.hi.X > o.Item1 && b.lo.X < o.Item3 && b.hi.Z > o.Item2 && b.lo.Z < o.Item4));
                    check(block == 0, $"{n} 걷는 자리를 막는 꾸밈 {block}");
                    var mesh = decor.Stir.Mesh;
                    int loose = mesh.V.Count(v => v.Y > 0.05f && v.Y < 1.72f && open.Any(o => v.X > o.Item1 && v.X < o.Item3 && v.Z > o.Item2 && v.Z < o.Item4));
                    check(loose == 0, $"{n} 걷는 자리에 들어온 움직이는 것 {loose}");

                    // 바깥의 새와 빨래도 시야를 가리지 않는다
                    var foot = decor.Footprint(); float worst = 0f;
                    for (int i = 0; i < mesh.V.Count; i++)
                    {
                        var v = mesh.V[i];
                        float d = foot.Min(q => { float dx = Math.Max(0f, Math.Max(q.U0 - v.X, v.X - q.U1)), dz = Math.Max(0f, Math.Max(q.Y0 - v.Z, v.Z - q.Y1)); return (float)Math.Sqrt(dx * dx + dz * dz); });
                        // 맴도는 것은 가장 가까이 오는 때로 잰다
                        if ((int)mesh.Move[i].X == (int)Stir.Spin && d > 1f) { var p = mesh.Pivot[i]; float r = (float)Math.Sqrt((v.X - p.X) * (v.X - p.X) + (v.Z - p.Z) * (v.Z - p.Z)); d = Math.Max(0.01f, p.Z - plan.MaxZ - r); }
                        if (d > 0.3f && v.Y > 0.3f) worst = Math.Max(worst, (v.Y - 0.3f) / d);
                    }
                    check(worst < 0.62f, $"{n} 바깥의 움직이는 것이 시야를 가림 {worst:0.00}");
                    check(mesh.Faces < 9000, $"{n} 움직이는 그물의 면 {mesh.Faces}");
                    int cover = decor.Stir.Parts.Sum(q => q.to - q.from), prev = 0; bool whole = cover == mesh.T.Count;
                    foreach (var q in decor.Stir.Parts) { whole &= q.from == prev && q.group < decor.Walls.Count; prev = q.to; }
                    check(whole, n + " 세모마다 달린 벽이 적혀 있음");
                    if (floor == Floor.Ground) Console.WriteLine($"{n}: 그리기 {was.Draws} → {now.Draws} + 움직임 1 + 불과 김 {(decor.Stir.Plumes.Count > 0 || floor == Floor.Ground ? 1 : 0)} + 비·눈 {(w == Weather.Rain || w == Weather.Blizzard ? 1 : 0)}, 면 {was.Faces} → {now.Faces} + {mesh.Faces}");
                }

        // 창으로 든 빛은 그 방 안에 떨어진다
        var ground = HideoutLayout.Plan(Floor.Ground, DwellingDatabase.Rooms, stations);
        bool inside = true;
        for (float h = 0f; h < 24f; h += 2f)
        {
            var pen = new Pen(); new HideoutDecor(ground, 3, r => true, f => true) { Sky = new HideoutSky(h, Weather.Clear) }.Draw(pen);
            foreach (var (at, _, _) in pen.Lights) inside &= at.X > ground.CorridorX0 - 0.1f && at.X < ground.MaxX && at.Z > ground.MinZ && at.Z < ground.MaxZ;
        }
        check(inside, "창으로 든 빛이 집 안에 떨어짐");

        // 시설의 단계가 오를수록 둘레의 물건이 는다
        int before = -1; bool grows = true;
        for (int lv = 0; lv <= 5; lv++)
        {
            var pen = new Pen(); new HideoutDecor(ground, 3, r => true, f => true) { Sky = new HideoutSky(13f, Weather.Clear), LevelOf = t => lv }.Draw(pen);
            grows &= pen.Faces > before; before = pen.Faces;
        }
        check(grows, "시설의 단계가 오를 때마다 둘레가 늘어남");
        var old = new Pen(); new HideoutDecor(ground, 1, r => true, f => true) { Sky = new HideoutSky(21f, Weather.Clear) }.Draw(old);
        var fine = new Pen(); new HideoutDecor(ground, 5, r => true, f => true) { Sky = new HideoutSky(21f, Weather.Clear) }.Draw(fine);
        check(old.Faults > 0 && old.Faults < old.Glows / 2 && fine.Faults == 0, $"깜박이는 등은 낡은 거처의 몇 개뿐 ({old.Faults}/{old.Glows})");
    }

    // ── 모은 것 ──

    static void Keeps(Action<bool, string> check)
    {
        var rich = Rich(); string save = ProfileSaveText(rich);
        var k = HideoutKeep.Of(rich);
        check(k.Relics.Count == RelicLogic.TotalRelics() && k.Loot.Count >= 8 && k.Foods.Count >= 4 && k.Guns.Count >= 3, $"내보일 것: 유물 {k.Relics.Count}, 전리품 {k.Loot.Count}, 먹을 것 {k.Foods.Count}, 총 {k.Guns.Count}");
        check(k.Medals.All(m => m) && k.Medals.Count == Achievements.All.Count && k.Notes.Count == NoteDatabase.All.Count && k.Maps.All(m => m), "내보일 것: 업적과 쪽지와 지역이 모두 담김");
        check(ProfileSaveText(rich) == save, "내보일 것을 읽어도 프로필이 바뀌지 않음");
        var none = HideoutKeep.Of(new PlayerProfile());
        check(none.Relics.Count == 0 && none.Loot.Count == 0 && none.Notes.Count == 0 && none.Medals.Count == Achievements.All.Count && !none.Medals.Any(m => m), "내보일 것: 처음에는 빈 홈뿐");
        // 받침대에 올린 유물은 선반에서 빠진다
        var one = new PlayerProfile(); var relic = ItemDatabase.Create("rel_toy"); one.Stash.TryAdd(relic);
        check(HideoutKeep.Of(one).Relics.Count == 1, "창고의 유물은 선반에 놓임");
        one.Stash.Remove(relic);
        check(HideoutKeep.Of(one).Relics.Count == 0, "창고에서 나간 유물은 선반에서도 빠짐");

        int Faces(Floor f, HideoutKeep keep, Func<RoomDefinition, bool> ok)
        {
            var pen = new Pen(); new HideoutDecor(HideoutLayout.Plan(f, DwellingDatabase.Rooms, null), 3, ok, q => true) { Sky = new HideoutSky(13f, Weather.Clear), Keep = keep }.Draw(pen);
            return pen.Faces;
        }
        check(Faces(Floor.Ground, k, r => true) > Faces(Floor.Ground, none, r => true) + 400, "1층: 모은 것이 벽과 선반에 보임");
        check(Faces(Floor.Third, k, r => true) > Faces(Floor.Third, none, r => true) + 400, "3층: 전시실과 서재에 모은 것이 보임");
        // 처음부터 쓰는 거실만 있어도 보인다
        check(Faces(Floor.Ground, k, r => r.StartsRestored) > Faces(Floor.Ground, none, r => r.StartsRestored) + 300, "처음의 거실에서도 모은 것이 보임");
    }

    static string ProfileSaveText(PlayerProfile p) => string.Join("|", p.Stash.Items.Select(i => $"{i.Def.Id},{i.X},{i.Y},{i.Count}")) + p.WorldHour + p.ReadNotes.Count + p.Achievements.Count + p.Money;

    // ── 움직이는 것 ──

    static void Stirs(Action<bool, string> check)
    {
        // 시곗바늘: 셰이더와 같은 셈으로 돌려, 문자판을 마주 본 쪽에서 시계 방향인지 본다
        foreach (var (hour, face) in new[] { (3f, new System.Numerics.Vector3(1, 0, 0)), (9f, new System.Numerics.Vector3(0, 0, -1)) })
        {
            var s = new HideoutStir(hour, 100f); s.Hands(0, default, face, 0.2f);
            System.Numerics.Vector3 right = System.Numerics.Vector3.Cross(System.Numerics.Vector3.UnitY, -face);
            System.Numerics.Vector3 Turn(int i, float t)
            {
                var m = s.Mesh.Move[i]; float a = t * m.Y + m.Z, c = (float)Math.Cos(a), q = (float)Math.Sin(a); var v = s.Mesh.V[i]; var ax = s.Mesh.Axis[i];
                return v * c + System.Numerics.Vector3.Cross(ax, v) * q + ax * System.Numerics.Vector3.Dot(ax, v) * (1f - c);
            }
            var tip = (Turn(2, 100f) + Turn(3, 100f)) * 0.5f;
            check(System.Numerics.Vector3.Dot(tip, right) * (hour < 6f ? 1f : -1f) > 0.08f && Math.Abs(tip.Y) < 0.02f, $"시침이 {hour}시를 가리킴");
            var later = (Turn(6, 100f + 900f) + Turn(7, 100f + 900f)) * 0.5f;
            check(System.Numerics.Vector3.Dot(later, right) > 0.1f, "15분 뒤 분침은 3시 쪽에 있음 (시계 방향)");
        }
        foreach (var d in ItemDatabase.All.Where(d => d.Decor != null))
        {
            var s = new HideoutStir(9f, 0f);
            var st = new HideoutStir.Stand(5f, 5f, 0f, -1f, d.Width, d.Height);
            s.Furniture(d, st);
            bool some = s.Mesh.T.Count > 0;
            if (HideoutStir.Moves(d)) check(some, "움직이는 가구에 움직이는 그물이 있음 " + d.Id);
            // 깃발의 천은 멈춘 모습일 때처럼 깃대에서 칸 밖으로 조금 나온다
            check(s.Mesh.V.All(v => v.X > 5f - d.Width * 0.5f - 0.3f && v.X < 5f + d.Width * 0.5f + 0.3f && v.Z > 5f - d.Height * 0.5f - 0.1f && v.Z < 5f + d.Height * 0.5f + 0.1f && v.Y > -0.05f && v.Y < 2.4f), "움직이는 것이 가구 자리 안에 있음 " + d.Id);
        }
        check(ItemDatabase.All.Count(HideoutStir.Moves) >= 3, "시계와 커튼과 깃발이 움직임");
        var fire = new HideoutStir(9f, 0f); fire.Furniture(ItemDatabase.Get("deco_cabin_stove"), new HideoutStir.Stand(0f, 0f, 0f, -1f, 2f, 2f));
        check(fire.Plumes.Any(p => p.Kind == HidePuff.Stove) && fire.Plumes.Any(p => p.Kind == HidePuff.Kettle), "난로에 불이 타고 주전자에서 김이 오름");
        foreach (HidePuff k in Enum.GetValues(typeof(HidePuff)))
            check(HideoutStir.Puffs(k).All(q => q.Count > 0 && q.Life > 0f && (q.Kind != PuffKind.Smoke && q.Kind != PuffKind.Steam || q.A <= LivingRules.MostSmoke)), "연기와 김이 옅음 " + k);
        var copy = fire.Copy(); fire.Furniture(ItemDatabase.Get("deco_home_clock"), new HideoutStir.Stand(3f, 0f, 0f, -1f, 1f, 1f));
        check(copy.Mesh.T.Count < fire.Mesh.T.Count && copy.Plumes.Count == fire.Plumes.Count, "베낀 묶음은 따로 자람");
    }

    // ── 동료의 하루 ──

    const float Dt = 0.05f, Far = 1000f;
    static float Dist(float ax, float az, float bx, float bz) => (float)Math.Sqrt((ax - bx) * (ax - bx) + (az - bz) * (az - bz));

    static void Day(Action<bool, string> check)
    {
        check(CompanionDay.PartOf(7f) == DayPart.Morning && CompanionDay.PartOf(13f) == DayPart.Day && CompanionDay.PartOf(20f) == DayPart.Evening && CompanionDay.PartOf(23f) == DayPart.Night && CompanionDay.PartOf(3f) == DayPart.Night, "하루가 아침·낮·저녁·밤으로 나뉨");
        check(!CompanionDay.OnDuty(DayPart.Night, "mushoe", 3, 5) && !CompanionDay.OnDuty(DayPart.Day, "mushoe", 3, 0)
            && CompanionDatabase.All.Any(c => CompanionDay.OnDuty(DayPart.Day, c.Id, 3, 1)) && CompanionDatabase.All.Any(c => !CompanionDay.OnDuty(DayPart.Day, c.Id, 3, 1)), "방이 있는 동료는 번갈아 시설에 나오고, 밤과 짓지 않은 시설에는 나오지 않음");

        var plan = HideoutLayout.Plan(Floor.Ground, DwellingDatabase.Rooms, HideoutDatabase.Stations.Select(s => s.Type).ToList());
        var solids = plan.Stations.Select(s => new RoamRect(s.X - 0.9f, s.Z - 0.45f, s.X + 0.9f, s.Z + 0.45f, 0.9f)).ToList();
        foreach (var (part, want) in new[] { (DayPart.Morning, RoamAct.Talk), (DayPart.Day, RoamAct.Work), (DayPart.Evening, RoamAct.Talk), (DayPart.Night, RoamAct.Lean) })
            for (int seed = 1; seed <= 2; seed++)
            {
                var area = RoamArea.ForHall(plan, solids);
                check(area.Talks.Count >= 10 && area.Leans.Count >= 4, $"작업 마당에 모일 자리 {area.Talks.Count}, 기댈 벽 {area.Leans.Count}");
                var rng = new Random(seed); var all = new List<CompanionRoamer>();
                foreach (var s in plan.Stations) { HideoutLayout.KeeperSpot(s, out float x, out float z); all.Add(new CompanionRoamer(area, x, z, 0f, s.Type, rng)); }
                foreach (var c in all) { c.SetPart(part); c.Settle(all); }
                int began = all.Count(c => c.Act == want);
                check(began >= 3, $"{part}: 들어섰을 때 이미 {want} ({began})");
                float near = Far, jump = 0f; bool clear = true, calm = true; double doing = 0, talk = 0, tea = 0, sleep = 0; int both = 0;
                for (float t = 0; t < 150f; t += Dt)
                {
                    foreach (var c in all)
                    {
                        float ox = c.X, oz = c.Z; c.Tick(Dt, Far, Far, all);
                        jump = Math.Max(jump, Dist(ox, oz, c.X, c.Z));
                        foreach (var b in solids) clear &= b.Dist2(c.X, c.Z) >= 0.27f * 0.27f;
                        clear &= c.X > plan.HallX0 + 0.27f && c.X < plan.HallX1 - 0.27f && Math.Abs(c.Z) < 3.73f;
                        if (c.Act == want) doing += Dt;
                        talk += c.TalkWeight * Dt; tea += c.TeaWeight * Dt; sleep += c.DozeWeight * Dt;
                        calm &= c.SitWeight == 0f && c.LieWeight == 0f;
                    }
                    for (int i = 0; i < all.Count; i++) for (int j = i + 1; j < all.Count; j++)
                    {
                        near = Math.Min(near, Dist(all[i].X, all[i].Z, all[j].X, all[j].Z));
                        if (all[i].Saying > 0.9f && all[j].Saying > 0.9f && Dist(all[i].X, all[i].Z, all[j].X, all[j].Z) < 2f) both++;
                    }
                }
                check(doing > 150f * all.Count * (part == DayPart.Night ? 0.3f : 0.28f), $"{part}: 때에 맞는 일을 자주 함 ({doing / 150f / all.Count:0%})");
                check(clear && near >= RoamArea.Separation - 0.01f && jump <= CompanionRoamer.WalkSpeed * Dt + 0.002f, $"{part}: 시설과 벽을 뚫지 않고 서로 떨어져 걷기만 함 (가까움 {near:0.00}, 걸음 {jump:0.000})");
                check(calm, $"{part}: 앉을 데 없는 작업 마당에서는 앉거나 눕지 않음");
                if (want == RoamAct.Talk) check(talk > 60f && both < 130, $"{part}: 마주 서서 번갈아 이야기함 ({talk:0}초, 겹침 {both})");
                check((tea > 50f) == (part == DayPart.Morning) && (sleep > 50f) == (part == DayPart.Night), $"{part}: 찻잔은 아침에, 잠은 밤에만");
            }

        // 침대가 있으면 눕고, 의자뿐이면 앉아서, 둘 다 없으면 벽에 기대어 잔다
        var room = plan.PlotOf("g_side");
        foreach (var (piece, rot) in new[] { ("deco_bar_cot", false), ("deco_bar_cot", true), ("deco_lib_chair", false), ("", false) })
        {
            var g = new GridInventory(room.Room.Width, room.Room.Height);
            ItemInstance it = null;
            if (piece != "") { it = new ItemInstance(ItemDatabase.Get(piece)); g.TryPlace(it, 0, 0, rot); }
            var boxes = it == null ? new List<RoamRect>() : new List<RoamRect> { FurnitureMove.Footprint(room, it) };
            var c = new CompanionRoamer(RoamArea.ForRoom(room, g, boxes), room.DoorX + 1.2f, room.DoorZ + room.Inward * 0.4f, 0f, null, new Random(4));
            c.SetPart(DayPart.Night);
            string n = "밤 " + (piece == "" ? "빈 방" : piece + (rot ? " 돌림" : ""));
            bool settled = c.Settle(null);
            check(settled && c.Asleep && (piece == "deco_bar_cot" ? c.LieWeight == 1f : c.DozeWeight == 1f) && (piece == "") == (c.Act == RoamAct.Lean), n + ": 이미 자고 있음");
            if (piece == "deco_bar_cot")
            {
                var s = c.ActStop; var own = s.Own;
                check(own.Dist2(s.PillowX, s.PillowZ) == 0f && Math.Abs(s.HeadX * s.HeadX + s.HeadZ * s.HeadZ - 1f) < 0.001f, n + ": 베개가 침대 위에 있음");
                float fx = s.PillowX - s.HeadX * 1.5f, fz = s.PillowZ - s.HeadZ * 1.5f;
                check(own.Dist2(fx, fz) == 0f, n + ": 발도 침대 위에 있음");
                check((Math.Abs(s.HeadX) > 0.5f) == (own.X1 - own.X0 > own.Z1 - own.Z0), n + ": 긴 쪽으로 누움");
                // 베개 쪽은 가구 모양(HideoutProps)과 같다: 앞에서 보아 왼쪽, 세로로 놓였으면 앞쪽
                FurnitureMove.Facing(room, (own.X0 + own.X1) * 0.5f, rot, out float ax, out float az);
                check(Math.Abs(s.HeadX - az) < 0.01f && Math.Abs(s.HeadZ + ax) < 0.01f, n + ": 머리가 베개 쪽");
            }
            float x0 = c.X, z0 = c.Z;
            for (int i = 0; i < 200; i++) c.Tick(Dt, c.X + 0.9f, c.Z, null);
            check(c.Asleep && !c.Watching && Dist(x0, z0, c.X, c.Z) < 0.001f && c.LookYaw == 0f, n + ": 다가가도 깨지 않음");
            // 아침이 오면 일어난다
            c.SetPart(DayPart.Morning);
            float jump = 0f; bool up = false;
            for (int i = 0; i < 9000; i++) { float ox = c.X, oz = c.Z; c.Tick(Dt, Far, Far, null); jump = Math.Max(jump, Dist(ox, oz, c.X, c.Z)); up |= c.Act == RoamAct.None; }
            check(up && c.LieWeight == 0f && c.DozeWeight == 0f && jump <= CompanionRoamer.WalkSpeed * Dt + 0.002f, n + ": 때가 바뀌면 일어남");
            if (it == null) continue;
            // 자던 침대를 집으면 일어나 비켜 선다
            var d = new CompanionRoamer(RoamArea.ForRoom(room, g, boxes), room.DoorX + 1.2f, room.DoorZ + room.Inward * 0.4f, 0f, null, new Random(5));
            d.SetPart(DayPart.Night); d.Settle(null);
            var foot = FurnitureMove.Footprint(room, it); d.Home.Lift(foot); d.LiftSeat(foot, Far, Far);
            for (int i = 0; i < 80; i++) d.Tick(Dt, Far, Far, null);
            check(d.LieWeight == 0f && d.SitWeight == 0f && foot.Dist2(d.X, d.Z) >= 0.27f * 0.27f, n + ": 누운 가구를 집으면 일어나 비킴");
        }

        // 가구를 옮겨 구역이 바뀌어도 기대거나 이야기하던 동료가 그대로 움직인다
        {
            var c = new CompanionRoamer(RoamArea.ForRoom(room, null, null), room.DoorX + 1.2f, room.DoorZ + room.Inward * 0.4f, 0f, null, new Random(6));
            c.SetPart(DayPart.Night); c.Settle(null);
            float x = c.X, z = c.Z;
            c.Refit(RoamArea.ForRoom(room, null, null), null, Far, Far);
            check(Dist(x, z, c.X, c.Z) < 0.3f, "구역이 바뀌어도 선 자리를 지킴");
            for (int i = 0; i < 400; i++) c.Tick(Dt, Far, Far, null);
            check(c.Home.Clear(c.X, c.Z), "구역이 바뀐 뒤에도 벽을 뚫지 않음");
        }
    }
}
