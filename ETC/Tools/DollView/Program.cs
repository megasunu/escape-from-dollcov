// 적 인형을 게임 코드 그대로 지어 자세를 잡고, 화면에 그릴 삼각형을 dolls.json 으로 뽑는다. 쓰는 법은 doll_view.sh 첫머리.
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Text;
using Dollcov.Core.Appearance;
using Dollcov.Core.Enemies;
using Dollcov.Core.Items;
using Dollcov.Game;
using UnityEngine;

static class Program
{
    static readonly System.Globalization.CultureInfo Inv = System.Globalization.CultureInfo.InvariantCulture;

    static string s_Next;

    static int Main(string[] a)
    {
        Dollcov.Data.BaseContent.Register();
        var sb = new StringBuilder("[");
        for (int i = 1; i < a.Length; i++)
        {
            if (i > 1) sb.Append(',');
            One(a[i], sb);
        }
        File.WriteAllText(Path.Combine(a[0], "dolls.json"), sb.Append(']').ToString());
        return 0;
    }

    static void One(string spec, StringBuilder sb)
    {
        var p = spec.Split(':');
        string map = p[0];
        var kind = Enum.TryParse<EnemyKind>(p.Length > 1 ? p[1] : "", true, out var k) ? k : EnemyKind.Soldier;
        int seed = p.Length > 2 && int.TryParse(p[2], out int sd) ? sd : 1;
        string pose = p.Length > 3 && p[3] != "" ? p[3] : "stand";
        UnityEngine.Random.R = new System.Random(seed);
        Time.time = 10f;
        var rng = new System.Random(seed);
        var def = EnemyDatabase.Get(kind);
        string gunId = p.Length > 4 && p[4] != "" ? p[4] : def.PickWeapon(rng.Next(100));
        var gun = gunId != null ? ItemDatabase.Create(gunId) : null;
        var clock = System.Diagnostics.Stopwatch.StartNew();
        bool me = map == "me";
        var v = me ? WornLook.Build(p[1], p.Length > 5 ? p[5] : "", rng) : Look.Build(map, kind, seed, rng, gun, p.Length > 5 ? p[5] : "", def);
        if (me) { kind = EnemyKind.Soldier; Look.Note = ""; if (p.Length < 5 || p[4] == "") gun = null; }
        int next = (int)(UnityEngine.Random.value * 1e6f), nextRng = rng.Next(1000000); // 옷을 고치기 전과 뒤에 같아야 한다 (난수를 쓴 횟수)
        double ms = clock.Elapsed.TotalMilliseconds;
        s_Next = next + "/" + nextRng;
        if (kind == EnemyKind.Boss) v.Model.localScale = v.Model.localScale * 1.12f;
        v.SetWeapon(gun?.Def, gun);
        v.SetBlade(kind == EnemyKind.Rusher);

        var update = typeof(DollVisual).GetMethod("Update", BindingFlags.NonPublic | BindingFlags.Instance);
        void Run(float sec) { for (float t = 0; t < sec; t += Time.deltaTime) { Time.time += Time.deltaTime; update.Invoke(v, null); } }
        float cut = p.Length > 6 ? float.Parse(p[6], Inv) : 1.2f;
        switch (pose)
        {
            case "aim": v.SetAiming(true); break;
            case "crouch": v.SetCrouch(true); break;
            case "crouchaim": v.SetCrouch(true); v.SetAiming(true); break;
            case "walk": v.SetMoveSpeed(1.6f); break;
            case "run": v.SetMoveSpeed(4.9f); break;
            case "heal": v.SetCrouch(true); v.SetHealing(true); break;
            case "sit": v.SetSitting(1f, 0.45f, 0.14f, 0f); break;
            case "work": v.SetWorking(1f, 0.8f, 0.35f); break;
            case "fall": case "fallback": case "fallside":
                Run(0.5f); v.Flinch(pose == "fall" ? Vector3.forward : pose == "fallback" ? Vector3.back : Vector3.right, 0.5f); v.SetDead(); break;
        }
        Run(cut);
        Dump(spec, v, ms, sb);
    }

    sealed class Out { public List<Vector3> V = new List<Vector3>(), N = new List<Vector3>(); public List<Vector4> C = new List<Vector4>(); public List<Vector4> L = new List<Vector4>(); public List<int> T = new List<int>(); }

    static void Dump(string spec, DollVisual v, double ms, StringBuilder sb)
    {
        var o = new Out();
        int draws = 0, skinTris = 0, otherTris = 0, wornTris = 0;
        var root = v.transform.root;
        foreach (var r in root.GetComponentsInChildren<Renderer>(false))
        {
            if (!r.enabled || r.forceRenderingOff) continue;
            if (r is SkinnedMeshRenderer s)
            {
                var q0 = s.sharedMesh; int faces = q0.Subs.Sum(q => q.Count) / 3;
                bool worn = q0.C.Count > 0; draws += s.sharedMaterials.Length; if (worn) wornTris = faces; else skinTris += faces;
                int b = o.V.Count;
                var m = s.bones.Select((x, i) => x.localToWorldMatrix * q0.bindposes[i]).ToArray(); var nm = m.Select(x => x.inverse.transpose).ToArray();
                // 완성형 외형은 그림 대신 묶음마다의 색으로 칠한다
                Vector4[] group = null;
                if (q0.Uv4[0] == null) { group = new Vector4[q0.V.Count]; for (int k = 0; k < q0.Subs.Count; k++) { var sc = s.sharedMaterials[k].GetColor("_ShadeColor"); var gc = s.sharedMaterials[k].shader.name.EndsWith("Face") ? new Vector4(0.98f, 0.8f, 0.76f, 0) : sc.r > 0.9f ? new Vector4(1f, 0.87f, 0.8f, 0.002f) : sc.r > 0.73f ? new Vector4(0.42f, 0.46f, 0.6f, 0.002f) : new Vector4(0.75f, 0.6f, 0.45f, 0.002f); foreach (int i in q0.Subs[k]) group[i] = gc; } }
                for (int i = 0; i < q0.V.Count; i++)
                {
                    var w = q0.boneWeights[i]; var at4 = Vector3.zero; var n4 = Vector3.zero;
                    void Add(int bone, float k) { if (k <= 0f) return; at4 += m[bone].MultiplyPoint3x4(q0.V[i]) * k; n4 += nm[bone].MultiplyVector(q0.N[i]) * k; }
                    Add(w.boneIndex0, w.weight0); Add(w.boneIndex1, w.weight1); Add(w.boneIndex2, w.weight2); Add(w.boneIndex3, w.weight3);
                    o.V.Add(at4); o.N.Add(n4.normalized);
                    if (worn) { var c = q0.C[i]; o.C.Add(new Vector4(c.r, c.g, c.b, 0.0024f * c.a)); o.L.Add(new Vector4(0.07f, 0.07f, 0.08f, q0.Uv4[0][i].x * 0.6f)); }
                    else if (group != null) { o.C.Add(group[i]); o.L.Add(new Vector4(0.3f, 0.2f, 0.2f, 0)); }
                    else { o.C.Add(q0.Uv4[0][i]); o.L.Add(q0.Uv4[1][i]); }
                }
                foreach (var t in s.sharedMesh.Subs) foreach (int i in t) o.T.Add(b + i);
                continue;
            }
            var f = r.GetComponent<MeshFilter>();
            if (f == null || f.sharedMesh == null) continue;
            draws++;
            var at = r.transform.localToWorldMatrix; var an = at.inverse.transpose;
            var mat = r.sharedMaterial;
            if (mat.mainTexture != null) { Decal(o, mat.mainTexture, at); otherTris += 2; continue; }
            var shape = DollShapes.For(f.sharedMesh, at);
            IList<Vector3> sv = shape?.V, sn = shape?.N; if (shape == null) { sv = f.sharedMesh.V; sn = f.sharedMesh.N; }
            int b0 = o.V.Count; var col = mat.color; bool vc = f.sharedMesh.C.Count == sv.Count; bool flat = mat.shader.name.StartsWith("Sprites");
            for (int i = 0; i < sv.Count; i++)
            {
                o.V.Add(at.MultiplyPoint3x4(sv[i])); o.N.Add(an.MultiplyVector(sn[i]).normalized);
                var c = vc ? f.sharedMesh.C[i] : col; o.C.Add(new Vector4(c.r, c.g, c.b, flat ? 0 : 0.002f)); o.L.Add(new Vector4(c.r * 0.35f, c.g * 0.3f, c.b * 0.33f, flat ? 99 : 0));
            }
            bool flip = at.determinant < 0;
            foreach (var t in shape != null ? new[] { shape.T.ToList() }.ToList() : f.sharedMesh.Subs)
            {
                otherTris += t.Count / 3;
                for (int i = 0; i < t.Count; i += 3) { o.T.Add(b0 + t[i]); o.T.Add(b0 + t[flip ? i + 2 : i + 1]); o.T.Add(b0 + t[flip ? i + 1 : i + 2]); }
            }
        }
        float top = o.V.Max(q => q.y), low = o.V.Min(q => q.y);
        Console.WriteLine($"{spec,-44} 그리기 {draws}, 몸 면 {skinTris}, 걸친 장비 면 {wornTris}, 나머지 면 {otherTris}, 꼭대기 {top:0.00}, 바닥 {low:0.00}, 짓는 시간 {ms:0}ms  {Look.Note}  난수 {s_Next}");
        string F(float x) => x.ToString("0.####", Inv);
        sb.Append("{\"name\":\"").Append(spec).Append("\",\"note\":\"").Append(Look.Note).Append("\",\"v\":[").Append(string.Join(",", o.V.Select(q => F(q.x) + "," + F(q.y) + "," + F(q.z))))
          .Append("],\"n\":[").Append(string.Join(",", o.N.Select(q => F(q.x) + "," + F(q.y) + "," + F(q.z))))
          .Append("],\"c\":[").Append(string.Join(",", o.C.Select(q => F(q.x) + "," + F(q.y) + "," + F(q.z) + "," + F(q.w))))
          .Append("],\"l\":[").Append(string.Join(",", o.L.Select(q => F(q.x) + "," + F(q.y) + "," + F(q.z) + "," + F(q.w))))
          .Append("],\"t\":[").Append(string.Join(",", o.T)).Append("]}");
    }

    /// <summary>얼굴 그림은 작은 네모들로 바꿔 그린다 (그림을 따로 넘기지 않으려고).</summary>
    static void Decal(Out o, Texture2D tex, Matrix4x4 at)
    {
        const int G = 48;
        for (int y = 0; y < G; y++)
            for (int x = 0; x < G; x++)
            {
                var c = tex.Pixels[Math.Min(tex.height - 1, (int)((y + 0.5f) / G * tex.height)) * tex.width + Math.Min(tex.width - 1, (int)((x + 0.5f) / G * tex.width))];
                if (c.a < 0.45f) continue;
                int b = o.V.Count;
                for (int k = 0; k < 4; k++)
                {
                    o.V.Add(at.MultiplyPoint3x4(new Vector3((x + k % 2) / (float)G - 0.5f, (y + k / 2) / (float)G - 0.5f, 0))); o.N.Add(Vector3.up);
                    o.C.Add(new Vector4(c.r, c.g, c.b, 0)); o.L.Add(new Vector4(0, 0, 0, 99));
                }
                foreach (int i in new[] { 0, 1, 2, 1, 3, 2, 0, 2, 1, 1, 2, 3 }) o.T.Add(b + i);
            }
    }
}
