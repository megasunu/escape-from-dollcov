using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using System.Threading.Tasks;
using Dollcov.Core.Gear;
using Dollcov.Core.Items;

/// <summary>
/// 총과 손에 드는 물건의 생김새: 총구·조준선·손 자리가 예전 그대로인지, 겨눌 때 화면 가운데를 가리지 않는지,
/// 그물이 성하고 면 수가 넘치지 않는지, 노리쇠와 탄창이 제때 움직이고 제자리로 돌아오는지.
/// GEAR=1 이면 총마다 면 수를 적는다.
/// </summary>
static class GearTests
{
    // 겉모습을 고치기 전의 값 (예전 DollVisual.Gun.cs 에서 옮겨 적음): 총구 z, 총구 y, 조준기 받침 y, 조준기 z, 개머리 길이, 왼손 y, 왼손 z, 탄피 x y z, 탄피 종류
    static readonly Dictionary<GunForm, float[]> Before = new Dictionary<GunForm, float[]>
    {
        [GunForm.Pistol] = new[] { 0.135f, 0.03f, 0.055f, 0.03f, 0f, -0.05f, -0.004f, 0.018f, 0.045f, 0.04f, 0 },
        [GunForm.MachinePistol] = new[] { 0.165f, 0.03f, 0.055f, 0.03f, 0f, -0.05f, -0.004f, 0.018f, 0.045f, 0.04f, 0 },
        [GunForm.Smg] = new[] { 0.39f, 0.035f, 0.062f, 0.06f, 0.22f, -0.01f, 0.21f, 0.026f, 0.045f, 0.07f, 0 },
        [GunForm.Shotgun] = new[] { 0.6f, 0.054f, 0.068f, 0.06f, 0.24f, -0.016f, 0.29f, 0.026f, 0.04f, 0.07f, 2 },
        [GunForm.Bolt] = new[] { 0.68f, 0.056f, 0.072f, 0.06f, 0.24f, -0.006f, 0.22f, 0.02f, 0.06f, 0.06f, 1 },
        [GunForm.Lmg] = new[] { 0.64f, 0.038f, 0.089f, 0.05f, 0.22f, -0.008f, 0.25f, 0.03f, 0.035f, 0.08f, 1 },
        [GunForm.Carbine] = new[] { 0.48f, 0.036f, 0.075f, 0.07f, 0.22f, -0.012f, 0.212f, 0.026f, 0.045f, 0.07f, 1 },
        [GunForm.Rifle] = new[] { 0.57f, 0.036f, 0.075f, 0.07f, 0.22f, -0.012f, 0.233f, 0.026f, 0.045f, 0.07f, 1 },
        [GunForm.Dmr] = new[] { 0.66f, 0.036f, 0.075f, 0.07f, 0.22f, -0.009f, 0.245f, 0.026f, 0.045f, 0.07f, 1 },
    };

    static ItemInstance Gun(string id, params string[] atts)
    {
        var it = ItemDatabase.Create(id);
        foreach (var a in atts) it.Attach(ItemDatabase.Create(a));
        return it;
    }

    static bool Near(float a, float b) => MathF.Abs(a - b) < 1e-4f;

    public static void Run(Action<bool, string> Check)
    {
        var guns = ItemDatabase.All.Where(d => d.Weapon != null).ToList();
        var atts = ItemDatabase.All.Where(d => d.AttachSlotOf.HasValue).ToList();
        Check(guns.Count >= 24 && guns.Select(d => GunShape.FormOf(d)).Distinct().Count() >= 7, "총 모양: 기본 총이 일곱 갈래로 나뉜다");

        // ── 자리 ──
        foreach (var kv in Before)
        {
            var p = GunShape.Layout.Of(kv.Key); var b = kv.Value;
            Check(Near(p.MuzzleZ, b[0]) && Near(p.MuzzleY, b[1]) && Near(p.OpticY, b[2]) && Near(p.OpticZ, b[3]) && Near(p.StockLen, b[4]), $"총 모양: {kv.Key} 의 총구·조준기·개머리 자리가 예전과 같다");
            Check(Near(p.GripL.Y, b[5]) && Near(p.GripL.Z, b[6]) && Near(p.Eject.X, b[7]) && Near(p.Eject.Y, b[8]) && Near(p.Eject.Z, b[9]) && p.Casing == (int)b[10], $"총 모양: {kv.Key} 의 왼손·탄피 자리가 예전과 같다");
        }
        Check(Near(GunShape.GripR.X, 0.03f) && Near(GunShape.GripR.Y, -0.032f) && Near(GunShape.GripR.Z, -0.014f), "총 모양: 오른손 자리가 예전과 같다");
        float Muzzle(string id, string a) => GunShape.Build(ItemDatabase.Get(id), Gun(id, a), false).MuzzleZ - ItemMuzzle(id);
        float ItemMuzzle(string id) => GunShape.Layout.Of(GunShape.FormOf(ItemDatabase.Get(id))).MuzzleZ;
        foreach (var (id, a, add) in new[] { ("wpn_ar_t2", "att_suppressor", 0.19f), ("wpn_hg_t2", "att_suppressor", 0.13f), ("wpn_ar_t2", "att_barrel_long", 0.11f), ("wpn_ar_t2", "att_barrel_short", 0f),
            ("wpn_ar_t2", "att_comp", 0.06f), ("wpn_ar_t2", "att_flash", 0.067f), ("wpn_sg_t2", "att_choke", 0.053f), ("wpn_sg_t2", "att_duckbill", 0.079f) })
            Check(Near(Muzzle(id, a), add), $"총 모양: {id} 에 {a} 를 달면 총구가 예전만큼 나간다");

        // ── 총마다, 부착물마다 ──
        var fails = new System.Collections.Concurrent.ConcurrentQueue<string>();
        void Want(bool ok, string what) { if (!ok) fails.Enqueue(what); }
        Parallel.ForEach(guns, d =>
        {
            var bare = new ItemInstance(d);
            var g = GunShape.Build(d, bare, true); var far = GunShape.Build(d, bare, false);
            if (Environment.GetEnvironmentVariable("GEAR") == "1") Console.WriteLine($"{d.Id} {g.Form}: 가까이 {g.Mesh.Faces}, 멀리 {far.Mesh.Faces}");
            Sound(g.Mesh, d.Id, Want); Sound(far.Mesh, d.Id + " 멀리", Want);
            Want(g.Mesh.Faces <= 5600, d.Id + " 가까이서 볼 면 수 " + g.Mesh.Faces);
            Want(far.Mesh.Faces <= 1000, d.Id + " 멀리서 볼 면 수 " + far.Mesh.Faces);
            Near2(g, d.Id, Want);
            Aim(g, bare, d.Id, false, Want);
            Moves(g, bare, d.Id, Want);
            foreach (var a in atts)
            {
                var it = new ItemInstance(d); var ai = new ItemInstance(a);
                if (!it.CanAttach(ai)) continue;
                it.Attach(ai);
                string name = d.Id + " + " + a.Id;
                var w = GunShape.Build(d, it, true);
                Sound(w.Mesh, name, Want);
                Want(!Same(w.Mesh, g.Mesh), name + " 달아도 모양이 그대로");
                Want(!Same(GunShape.Build(d, it, false).Mesh, far.Mesh), name + " 멀리서 모양이 그대로");
                if (WeaponRules.ZoomOf(a.Attachment) <= 1f) Aim(w, it, name, a.AttachSlotOf == AttachmentSlot.Optic && a.Attachment.Kind != AttachmentKind.IronSight, Want);
            }
        });
        Check(fails.IsEmpty, "총 모양: " + string.Join(" / ", fails.Take(6)) + (fails.Count > 6 ? $" 밖에 {fails.Count - 6}" : ""));

        // ── 갈래와 등급의 차이 ──
        var sides = new[] { "wpn_hg_t2", "wpn_smg_t2", "wpn_mg_t2", "wpn_ar_t2", "wpn_rf_t2", "wpn_sr_t2", "wpn_dmr_t2", "wpn_sg_t2" }.Select(id => (id, s: Outline(GunShape.Build(ItemDatabase.Get(id), null, true).Mesh))).ToList();
        for (int i = 0; i < sides.Count; i++)
            for (int j = i + 1; j < sides.Count; j++)
            {
                int both = 0, any = 0;
                for (int k = 0; k < sides[i].s.Length; k++) { if (sides[i].s[k] && sides[j].s[k]) both++; if (sides[i].s[k] || sides[j].s[k]) any++; }
                Check(both < any * 0.8f, $"총 모양: {sides[i].id} 와 {sides[j].id} 의 옆모습이 다르다 (겹침 {both / (float)any:0.00})");
            }
        foreach (var k in new[] { "hg", "smg", "mg", "ar", "rf", "sr", "dmr", "sg" })
        {
            var t = new[] { 1, 2, 3 }.Select(n => GunShape.Build(ItemDatabase.Get($"wpn_{k}_t{n}"), null, true).Mesh).ToArray();
            Check(!Same(t[0], t[1]) && !Same(t[1], t[2]), $"총 모양: {k} 의 등급마다 모양이나 색이 다르다");
        }

        // ── 칼과 투척물 ──
        foreach (var d in ItemDatabase.All.Where(x => x.Melee != null))
        {
            var bad = new List<string>();
            var m = HandShape.Melee(d);
            Sound(m, d.Id, (ok, w) => { if (!ok) bad.Add(w); });
            float len = HandShape.LengthOf(d.Melee), low = -m.V.Min(v => v.Y);
            if (d.Melee.Kind != MeleeKind.Fist) Check(low > len * 0.97f && low < len * 1.04f, $"근접 무기 모양: {d.Id} 의 끝이 사거리 길이와 맞다 ({low:0.000}, {len:0.000})");
            Check(bad.Count == 0 && m.Faces <= 2200, $"근접 무기 모양: {d.Id} 의 그물이 성하다 (면 {m.Faces}) {string.Join(", ", bad)}");
        }
        for (int k = 0; k < 3; k++)
        {
            var held = HandShape.Throwable(k, false); var live = HandShape.Throwable(k, true);
            var bad = new List<string>();
            Sound(held, "든", (ok, w) => { if (!ok) bad.Add(w); }); Sound(live, "던진", (ok, w) => { if (!ok) bad.Add(w); });
            Check(bad.Count == 0 && live.Faces < held.Faces && held.Faces <= 1400 && held.V.All(v => v.Length() < 0.09f), $"투척물 모양: {k} 번이 성하고 손에 쥘 크기다 {string.Join(", ", bad)}");
        }
    }

    static bool Same(GearMesh a, GearMesh b) => a.V.Length == b.V.Length && a.V.SequenceEqual(b.V) && a.C.SequenceEqual(b.C);

    /// <summary>그물이 성한가: 수가 맞고, 법선의 길이가 1 이고, 세모가 법선 쪽을 보고, 넓이 없는 세모가 없다.</summary>
    static void Sound(GearMesh m, string name, Action<bool, string> want)
    {
        bool ok = m.T.Length > 0 && m.N.Length == m.V.Length && m.C.Length == m.V.Length && m.S.Length == m.V.Length && m.V.Length < 65000;
        for (int i = 0; i < m.V.Length && ok; i++)
            ok = float.IsFinite(m.V[i].LengthSquared()) && MathF.Abs(m.N[i].Length() - 1f) < 0.01f && m.C[i].X >= 0f && m.C[i].X <= 1f && m.C[i].W >= 0f && m.C[i].W <= 1f && m.S[i].X >= 0f && m.S[i].Y <= 1f;
        want(ok, name + " 꼭짓점이 상함");
        int bad = 0;
        for (int i = 0; i < m.T.Length; i += 3)
        {
            int a = m.T[i], b = m.T[i + 1], c = m.T[i + 2];
            if (Vector3.Dot(Vector3.Cross(m.V[b] - m.V[a], m.V[c] - m.V[a]), m.N[a] + m.N[b] + m.N[c]) <= 0f) bad++;
        }
        want(bad == 0, name + $" 뒤집힌 세모 {bad}");
        // 부분끼리 세모가 섞이지 않아야 따로 움직인다
        for (int i = 0; i < m.T.Length; i += 3)
        {
            int p = PartOf(m, m.T[i]);
            if (PartOf(m, m.T[i + 1]) == p && PartOf(m, m.T[i + 2]) == p) continue;
            want(false, name + " 부분에 걸친 세모"); break;
        }
    }

    static int PartOf(GearMesh m, int v) { int p = 0; while (v >= m.Start[p + 1]) p++; return p; }

    /// <summary>총몸이 정해 둔 자리에 정말 있는가: 총구 끝, 개머리 끝, 오른손이 쥘 손잡이.</summary>
    static void Near2(GunShape g, string name, Action<bool, string> want)
    {
        var V = g.Mesh.V; int body = g.Mesh.Start[1];
        float tip = V.Max(v => v.Z), butt = V.Take(body).Min(v => v.Z);
        want(MathF.Abs(tip - g.MuzzleZ) < 0.004f, name + $" 총구 끝 {tip:0.000} 와 자리 {g.MuzzleZ:0.000}");
        if (g.Long) want(MathF.Abs(butt + g.Place.StockLen) < 0.008f, name + $" 개머리 끝 {butt:0.000}");
        bool Body(float y, float z) => V.Take(body).Any(v => MathF.Abs(v.Y - y) < 0.03f && MathF.Abs(v.Z - z) < 0.03f);
        want(Body(GunShape.GripR.Y, GunShape.GripR.Z), name + " 오른손이 빈 곳을 쥠");
        if (g.Long) want(V.Any(v => MathF.Abs(v.Y - (g.Place.GripL.Y + 0.016f)) < 0.02f && MathF.Abs(v.Z - g.Place.GripL.Z) < 0.075f), name + " 왼손이 빈 곳을 받침");
    }

    // ── 조준 ─────────────────────────────

    /// <summary>정조준한 눈에서 한 방향(오른쪽 x 도, 위 y 도)이 총에 막히는가. 눈의 자리는 FirstPersonGun 과 같다.</summary>
    static bool Blocked(GearMesh m, Vector3[] v, Vector3 eye, float x, float y)
    {
        const float R = MathF.PI / 180f;
        var d = Vector3.Normalize(new Vector3(MathF.Tan(x * R), MathF.Tan(y * R), 1f));
        for (int i = 0; i < m.T.Length; i += 3)
        {
            Vector3 a = v[m.T[i]], e1 = v[m.T[i + 1]] - a, e2 = v[m.T[i + 2]] - a, p = Vector3.Cross(d, e2);
            float det = Vector3.Dot(e1, p);
            if (MathF.Abs(det) < 1e-12f) continue;
            var s = eye - a;
            float u = Vector3.Dot(s, p) / det;
            if (u < 0f || u > 1f) continue;
            var q = Vector3.Cross(s, e1);
            float w = Vector3.Dot(d, q) / det;
            if (w < 0f || u + w > 1f) continue;
            if (Vector3.Dot(e2, q) / det > 0.03f) return true; // 가까운 면(0.03) 앞은 그려지지 않는다
        }
        return false;
    }

    static void Aim(GunShape g, ItemInstance it, string name, bool window, Action<bool, string> want)
    {
        var eye = new Vector3(0f, g.SightY, g.Place.OpticZ - (g.Long ? 0.27f : 0.42f));
        var v = (Vector3[])g.Mesh.V.Clone(); var n = (Vector3[])g.Mesh.N.Clone();
        var p = new PartPose[GearMesh.Parts];
        float interval = it.Weapon.FireInterval;
        // 가만히 있을 때, 쏘는 도중, 다 쏘아 노리쇠가 걸렸을 때
        foreach (var (since, empty) in new[] { (99f, false), (MathF.Min(0.04f, interval * 0.3f), false), (99f, true) })
        {
            g.Motion.Pose(since, interval, empty, -1f, 0, true, p);
            for (int i = 0; i < p.Length; i++) GunMotion.Apply(g.Mesh, i, p[i], v, n);
            bool clear = true;
            foreach (var (x, y) in window
                ? new[] { (0f, 0f), (1.5f, 0f), (-1.5f, 0f), (0f, 1.5f), (0f, -0.6f), (1.1f, 1.1f), (-1.1f, 1.1f) }
                : new[] { (0f, 0.1f), (0.3f, 0.1f), (-0.3f, 0.1f), (0f, 0.6f), (0.4f, 0.6f), (-0.4f, 0.6f), (0f, 0.9f) })
                clear &= !Blocked(g.Mesh, v, eye, x, y);
            want(clear, name + $" 겨눈 자리가 가림 (쏜 뒤 {since}, 빈 총 {empty})");
            // 가늠쇠 끝이 겨누는 점 바로 아래에 있고, 그 양옆은 트여 있다
            if (!window) want(Blocked(g.Mesh, v, eye, 0f, -0.08f) && !Blocked(g.Mesh, v, eye, 0.42f, -0.08f) && !Blocked(g.Mesh, v, eye, -0.42f, -0.08f), name + $" 가늠쇠 끝이 가운데에 없음 (쏜 뒤 {since}, 빈 총 {empty})");
        }
    }

    // ── 움직임 ─────────────────────────────

    static void Moves(GunShape g, ItemInstance it, string name, Action<bool, string> want)
    {
        var m = g.Motion; float interval = it.Weapon.FireInterval, reload = it.Weapon.ReloadTime;
        var p = new PartPose[GearMesh.Parts];
        int bolt = (int)GearPart.Bolt, mag = (int)GearPart.Mag, act = (int)GearPart.Action;
        bool Rest() => p[bolt].Move.Length() < 1e-5f && MathF.Abs(p[bolt].Roll) < 1e-3f && p[act].Move.Length() < 1e-5f && MathF.Abs(p[act].Pitch) < 1e-3f && p[mag].Hidden == m.Loose && (m.Loose || p[mag].Move.Length() < 1e-5f);
        want(g.Mesh.Has(GearPart.Bolt) && g.Mesh.Has(GearPart.Mag) && m.Travel > 0.02f, name + " 노리쇠나 탄창이 없음");
        m.Pose(99f, interval, false, -1f, 0, false, p); want(Rest(), name + " 가만히 있을 때 부분이 밀려 있음");
        want(m.Cycle(interval) <= interval + 1e-4f, name + $" 다음 발까지 움직임이 끝나지 않음 ({m.Cycle(interval):0.00} / {interval:0.00})");
        m.Pose(interval, interval, false, -1f, 0, false, p); want(Rest(), name + " 다음 발 때 부분이 밀려 있음");
        float most = 0f;
        for (float t = 0f; t < interval; t += 0.004f) { m.Pose(t, interval, false, -1f, 0, false, p); most = MathF.Max(most, -p[bolt].Move.Z); }
        want(most > m.Travel * 0.9f, name + " 쏴도 노리쇠가 물러나지 않음");
        m.Pose(99f, interval, true, -1f, 0, false, p);
        bool open = -p[bolt].Move.Z > m.Travel * 0.99f;
        want(open == (g.Form != GunForm.Lmg && m.ActionTravel <= 0f), name + " 다 쏜 뒤의 노리쇠");

        foreach (bool empty in new[] { false, true })
        {
            bool gone = false; float jump = 0f; Vector3 last = default; bool lastHidden = true;
            for (int i = 0; i <= 400; i++)
            {
                m.Pose(99f, interval, empty, i / 400f, 5, false, p);
                gone |= m.Loose ? !p[mag].Hidden : p[mag].Hidden;
                if (i > 0 && !p[mag].Hidden && !lastHidden) jump = MathF.Max(jump, (p[mag].Move - last).Length());
                last = p[mag].Move; lastHidden = p[mag].Hidden;
            }
            want(gone, name + (m.Loose ? " 재장전하는데 넣는 탄이 안 보임" : " 재장전하는데 탄창이 빠지지 않음"));
            want(jump < 0.03f, name + $" 탄창이 튄다 ({jump:0.000})");
            want(Rest(), name + $" 재장전이 끝났는데 제자리가 아님 (빈 총 {empty})");
            if (!m.Loose) { m.Pose(99f, interval, empty, 0.62f, 5, false, p); want(!p[mag].Hidden && p[mag].Move.Length() < 1e-4f, name + " 탄창 넣는 소리 뒤에도 탄창이 떠 있음"); }
        }
        want(reload > 0f, name + " 재장전 시간");
    }

    // ── 옆모습 ─────────────────────────────

    const int W = 200, H = 90;

    /// <summary>오른쪽에서 본 그림자 (한 칸 5밀리미터).</summary>
    static bool[] Outline(GearMesh m)
    {
        var hit = new bool[W * H];
        for (int i = 0; i < m.T.Length; i += 3)
        {
            Vector2 A(int k) { var v = m.V[m.T[i + k]]; return new Vector2((v.Z + 0.27f) / 0.005f, (v.Y + 0.25f) / 0.005f); }
            Vector2 a = A(0), b = A(1), c = A(2);
            float area = (b.X - a.X) * (c.Y - a.Y) - (b.Y - a.Y) * (c.X - a.X);
            if (MathF.Abs(area) < 1e-4f) continue;
            for (int y = Math.Max(0, (int)MathF.Min(a.Y, MathF.Min(b.Y, c.Y))); y <= Math.Min(H - 1, (int)MathF.Max(a.Y, MathF.Max(b.Y, c.Y)) + 1); y++)
                for (int x = Math.Max(0, (int)MathF.Min(a.X, MathF.Min(b.X, c.X))); x <= Math.Min(W - 1, (int)MathF.Max(a.X, MathF.Max(b.X, c.X)) + 1); x++)
                {
                    float u = ((b.X - x) * (c.Y - y) - (b.Y - y) * (c.X - x)) / area, w = ((c.X - x) * (a.Y - y) - (c.Y - y) * (a.X - x)) / area;
                    if (u >= 0f && w >= 0f && u + w <= 1f) hit[y * W + x] = true;
                }
        }
        return hit;
    }
}
