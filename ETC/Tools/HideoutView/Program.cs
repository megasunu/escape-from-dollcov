using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.IO.Compression;
using System.Linq;
using Dollcov.Core.Items;
using Dollcov.Core.Nature;
using Dollcov.Core.Profile;
using Dollcov.Core.Progress;
using Dollcov.Data;
using V3 = System.Numerics.Vector3;

// 걷는 은신처의 벽과 마당과 벽에 건 것과 움직이는 것을 엔진 없이 그려 본다. 무늬와 그림자와 시설·가구·동료는 없다.
// 적는 법: 이름=층,등급,시각,날씨,가운데x,z,보는 방향(도),기울기(도),거리   예: hall=Ground,3,13,Clear,8,4,0,52,9
static class Program
{
    const int W = 1280, H = 800;
    static float[] s_Depth; static V3[] s_Image; static V3 s_Eye, s_F, s_R, s_U; static float s_K;

    sealed class Pen : IHidePen
    {
        public readonly List<(V3[] p, V3 n, V3[] c, int group)> Quads = new List<(V3[], V3, V3[], int)>();
        public readonly List<(V3 at, V3 a, V3 b, V3 c, float power)> Glows = new List<(V3, V3, V3, V3, float)>();
        static V3 N(HidePoint p) => new V3(p.X, p.Y, p.Z);
        static V3 C(Tint t) => new V3(t.R, t.G, t.B);
        public void Quad(HideLayer l, int g, HidePoint a, HidePoint b, HidePoint c, HidePoint d, HidePoint f, Tint ca, Tint cb, Tint cc, Tint cd, float tex)
        {
            var p = new[] { N(a), N(b), N(c), N(d) };
            var n = V3.Cross(p[1] - p[0], p[2] - p[0]); if (n.LengthSquared() < 1e-12f) n = V3.Cross(p[2] - p[0], p[3] - p[0]);
            if (n.LengthSquared() < 1e-14f) return;
            n = V3.Normalize(n); if (V3.Dot(n, N(f)) < 0f) n = -n;
            Quads.Add((p, n, new[] { C(ca), C(cb), C(cc), C(cd) }, g));
        }
        public void Glow(HidePoint at, HidePoint a, HidePoint b, Tint c, float power, float fault) => Glows.Add((N(at), N(a), N(b), C(c), power));
    }

    static V3 Lin(V3 c) => new V3(MathF.Pow(c.X, 2.2f), MathF.Pow(c.Y, 2.2f), MathF.Pow(c.Z, 2.2f));

    static bool Project(V3 p, out V3 s)
    {
        var d = p - s_Eye; float z = V3.Dot(d, s_F); s = default; if (z < 0.1f) return false;
        s = new V3(W * 0.5f + V3.Dot(d, s_R) / z * s_K, H * 0.5f - V3.Dot(d, s_U) / z * s_K, z); return true;
    }

    static void Tri(V3 a, V3 b, V3 c, Func<float, float, float, int, V3?> shade, bool write)
    {
        if (!Project(a, out a) || !Project(b, out b) || !Project(c, out c)) return;
        float area = (b.X - a.X) * (c.Y - a.Y) - (b.Y - a.Y) * (c.X - a.X); if (MathF.Abs(area) < 1e-4f) return;
        int x0 = Math.Max(0, (int)MathF.Min(a.X, MathF.Min(b.X, c.X))), x1 = Math.Min(W - 1, (int)MathF.Max(a.X, MathF.Max(b.X, c.X)) + 1), y0 = Math.Max(0, (int)MathF.Min(a.Y, MathF.Min(b.Y, c.Y))), y1 = Math.Min(H - 1, (int)MathF.Max(a.Y, MathF.Max(b.Y, c.Y)) + 1);
        for (int y = y0; y <= y1; y++) for (int x = x0; x <= x1; x++)
        {
            float px = x + 0.5f, py = y + 0.5f, u = ((b.X - px) * (c.Y - py) - (b.Y - py) * (c.X - px)) / area, v = ((c.X - px) * (a.Y - py) - (c.Y - py) * (a.X - px)) / area, w = 1f - u - v;
            if (u < 0f || v < 0f || w < 0f) continue;
            float iz = u / a.Z + v / b.Z + w / c.Z, z = 1f / iz; int i = y * W + x;
            if (z > s_Depth[i] + (write ? 0f : 0.004f)) continue;
            var col = shade(u / a.Z * z, v / b.Z * z, w / c.Z * z, i); if (col == null) continue;
            s_Image[i] = col.Value; if (write) s_Depth[i] = z;
        }
    }

    static void Main(string[] args)
    {
        BaseContent.Register();
        var p = new PlayerProfile();
        foreach (var d in ItemDatabase.All.Where(d => d.Category == ItemCategory.Valuable || d.Category == ItemCategory.Food || d.Category == ItemCategory.Material || d.Category == ItemCategory.Medical)) p.Stash.TryAdd(ItemDatabase.Create(d.Id, Math.Min(4, Math.Max(1, d.MaxStack))));
        foreach (var d in ItemDatabase.All.Where(d => d.Category == ItemCategory.Weapon).Where((d, i) => i % 7 == 0).Take(5)) p.Stash.TryAdd(ItemDatabase.Create(d.Id));
        foreach (var n in NoteDatabase.All.Where((n, i) => i % 2 == 0)) p.ReadNotes.Add(n.Id);
        foreach (var a in Achievements.All.Where((a, i) => i % 3 != 2)) p.Achievements.Add(a.Id);
        foreach (var m in MapDatabase.All.Take(5)) p.Stats.EscapedMaps.Add(m.Id);
        var keep = HideoutKeep.Of(p);
        foreach (var arg in args.Skip(1))
        {
            var name = arg.Split('=')[0]; var q = arg.Split('=')[1].Split(',');
            float F(int i) => float.Parse(q[i], CultureInfo.InvariantCulture);
            var floor = Enum.Parse<Floor>(q[0]); int grade = (int)F(1); var sky = new HideoutSky(F(2), Enum.Parse<Weather>(q[3]));
            var plan = HideoutLayout.Plan(floor, DwellingDatabase.Rooms, HideoutDatabase.Stations.Select(s => s.Type).ToList());
            var decor = new HideoutDecor(plan, grade, r => true, f => true) { Sky = sky, Keep = keep, Stir = new HideoutStir(F(2), 0f), LevelOf = t => grade };
            var pen = new Pen(); decor.Draw(pen);
            foreach (var st in plan.Stations) decor.Stir.Station(st.Type, grade, new HideoutStir.Stand(st.X, st.Z, 0f, st.North ? -1f : 1f, 2f, 1.2f));
            sky.Room(floor, out float pitch, out float yaw, out var sc, out float power, out _, out var amb);
            float rp = pitch * MathF.PI / 180f, ry = yaw * MathF.PI / 180f;
            var sun = new V3(MathF.Sin(ry) * MathF.Cos(rp), -MathF.Sin(rp), MathF.Cos(ry) * MathF.Cos(rp));
            V3 sunC = Lin(new V3(sc.R, sc.G, sc.B) * power), a0 = new V3(amb.R, amb.G, amb.B), up = Lin(a0 * 1.25f + new V3(0.02f, 0.02f, 0.05f)), side = Lin(a0 * new V3(1.05f, 0.95f, 0.85f)), down = Lin(a0 * 0.45f);
            V3 Light(V3 n) => sunC * MathF.Max(0f, -V3.Dot(n, sun)) + (n.Y > 0f ? V3.Lerp(side, up, n.Y) : V3.Lerp(side, down, -n.Y));
            float cy = F(6) * MathF.PI / 180f, cp = F(7) * MathF.PI / 180f;
            s_F = new V3(MathF.Sin(cy) * MathF.Cos(cp), -MathF.Sin(cp), MathF.Cos(cy) * MathF.Cos(cp)); s_R = new V3(MathF.Cos(cy), 0f, -MathF.Sin(cy)); s_U = V3.Cross(s_F, s_R);
            var look = new V3(F(4), 0.8f, F(5)); s_Eye = look - s_F * F(8); s_K = H * 0.5f / MathF.Tan(25f * MathF.PI / 180f);
            var haze = Lin(floor == Floor.Basement ? new V3(0.03f, 0.03f, 0.04f) : new V3(sky.Haze.R, sky.Haze.G, sky.Haze.B)) * (floor == Floor.Basement ? V3.One : Light(V3.UnitY));
            s_Depth = Enumerable.Repeat(1e9f, W * H).ToArray(); s_Image = Enumerable.Repeat(haze, W * H).ToArray();
            // 카메라와 가운데 사이를 가리는 벽 묶음은 숨긴다
            var hide = new HashSet<int>();
            for (int g = 0; g < decor.Walls.Count; g++) foreach (var s in decor.Walls[g].Solids) for (float t = 0f; t < 0.95f; t += 0.01f)
            {
                var e = V3.Lerp(s_Eye, look + V3.UnitY * 0.5f, t);
                if (MathF.Abs(e.X - s.At.X) < s.Size.X * 0.5f + 0.6f && MathF.Abs(e.Y - s.At.Y) < s.Size.Y * 0.5f + 0.5f && MathF.Abs(e.Z - s.At.Z) < s.Size.Z * 0.5f + 0.6f) hide.Add(g);
            }
            foreach (var (v, n, c, g) in pen.Quads)
            {
                if (g >= 0 && hide.Contains(g) || V3.Dot(n, v[0] - s_Eye) > 0f) continue;
                var l = Light(n); V3[] k = c.Select(x => Lin(x) * l).ToArray();
                Tri(v[0], v[1], v[2], (a, b, d, _) => k[0] * a + k[1] * b + k[2] * d, true); Tri(v[0], v[2], v[3], (a, b, d, _) => k[0] * a + k[2] * b + k[3] * d, true);
            }
            var m = decor.Stir.Mesh;
            foreach (var (from, to, g) in decor.Stir.Parts)
            {
                if (g >= 0 && hide.Contains(g)) continue;
                for (int i = from; i < to; i += 3)
                {
                    int a = m.T[i], b = m.T[i + 1], d = m.T[i + 2]; var n = m.N[a]; if (V3.Dot(n, m.V[a] - s_Eye) > 0f) n = -n; var l = Light(n);
                    V3 ca = Lin(m.C[a]) * l, cb = Lin(m.C[b]) * l, cd = Lin(m.C[d]) * l; Tri(m.V[a], m.V[b], m.V[d], (x, y, z, _) => ca * x + cb * y + cd * z, true);
                }
            }
            foreach (var (at, a, b, c, pw) in pen.Glows)
            {
                var k = Lin(c) * pw; V3[] v = { at - a - b, at - a + b, at + a + b, at + a - b }; (float, float)[] uv = { (-1, -1), (-1, 1), (1, 1), (1, -1) };
                foreach (var t in new[] { new[] { 0, 1, 2 }, new[] { 0, 2, 3 } })
                    Tri(v[t[0]], v[t[1]], v[t[2]], (x, y, z, i) => { float u = uv[t[0]].Item1 * x + uv[t[1]].Item1 * y + uv[t[2]].Item1 * z, w = uv[t[0]].Item2 * x + uv[t[1]].Item2 * y + uv[t[2]].Item2 * z, f = MathF.Max(0f, 1f - u * u - w * w); f *= f; return s_Image[i] + s_Image[i] * k * (f * 1.5f) + k * (f * 0.05f); }, false);
            }
            Save(Path.Combine(args[0], name + ".png"));
            Console.WriteLine($"{name}: 면 {pen.Quads.Count * 2} + {m.Faces}, 불과 김 {decor.Stir.Plumes.Count}, 마당 {string.Join(" ", decor.YardThings.Select(t => $"{t.name}({t.x:0.0},{t.z:0.0})"))}");
        }
    }

    static void Save(string path)
    {
        var raw = new byte[(W * 3 + 1) * H]; int n = 0;
        for (int y = 0; y < H; y++) { raw[n++] = 0; for (int x = 0; x < W; x++) { var c = s_Image[y * W + x]; foreach (float k in new[] { c.X, c.Y, c.Z }) raw[n++] = (byte)Math.Min(255, MathF.Pow(MathF.Max(0f, k), 1f / 2.2f) * 255f); } }
        using var body = new MemoryStream(); body.WriteByte(0x78); body.WriteByte(1);
        using (var z = new DeflateStream(body, CompressionLevel.Fastest, true)) z.Write(raw, 0, raw.Length);
        uint a = 1, b = 0; foreach (byte k in raw) { a = (a + k) % 65521; b = (b + a) % 65521; }
        body.Write(Big(b << 16 | a), 0, 4);
        using var f = File.Create(path); f.Write(new byte[] { 137, 80, 78, 71, 13, 10, 26, 10 }, 0, 8);
        Chunk(f, "IHDR", Big((uint)W).Concat(Big((uint)H)).Concat(new byte[] { 8, 2, 0, 0, 0 }).ToArray()); Chunk(f, "IDAT", body.ToArray()); Chunk(f, "IEND", Array.Empty<byte>());
    }
    static byte[] Big(uint v) => new[] { (byte)(v >> 24), (byte)(v >> 16), (byte)(v >> 8), (byte)v };
    static void Chunk(Stream f, string type, byte[] data)
    {
        var t = type.Select(c => (byte)c).Concat(data).ToArray(); uint crc = 0xffffffff;
        foreach (byte k in t) { crc ^= k; for (int i = 0; i < 8; i++) crc = (crc & 1) != 0 ? 0xedb88320 ^ (crc >> 1) : crc >> 1; }
        f.Write(Big((uint)data.Length), 0, 4); f.Write(t, 0, t.Length); f.Write(Big(~crc), 0, 4);
    }
}
