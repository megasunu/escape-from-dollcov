using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text;
using Dollcov.Core.Progress;
using Dollcov.Data;
using Dollcov.Game;
using UnityEngine;

// 큰 건물의 지붕을 게임 코드 그대로 지어 지도마다 면 수와 그리는 횟수를 재고, 고른 지붕은 그림거리로 뽑는다 (처마 둘레의 꾸밈과 도는 환풍기는 빠진다).
// 적는 법: 지도이름=x,z   예: downtown=209,71
namespace Dollcov.Game
{
    public static class Surfaces { public static bool Available = true; }
    public static class Prim { public static GameObject Box(Transform p, Vector3 a, Vector3 s, Color c, bool solid, string n) => new GameObject(n); }

    /// <summary>흉내 낸 엔진에 없는, 배열의 앞부분만 담는 부름.</summary>
    static class MeshFill
    {
        public static void SetVertices(this Mesh m, Vector3[] v, int from, int n) => m.V = v.Skip(from).Take(n).ToList();
        public static void SetNormals(this Mesh m, Vector3[] v, int from, int n) => m.N = v.Skip(from).Take(n).ToList();
        public static void SetColors(this Mesh m, Color[] v, int from, int n) => m.C = v.Skip(from).Take(n).ToList();
        public static void SetTriangles(this Mesh m, int[] v, int from, int n, int sub, bool bounds) => m.Subs[sub] = v.Skip(from).Take(n).ToList();
    }

    public partial class RaidWorld
    {
        static readonly Color Rubber = Color.black;
        static bool Homely(PlanLook k) => FacadeRules.Homely(k);
        static bool Works(PlanLook k) => FacadeRules.Works(k);
        sealed class Ground { public Color Concrete = new Color(0.55f, 0.54f, 0.5f); }
        sealed class Place { public MapPlan Plan; public MapLayout Layout; }
        struct Fr { public Vector3 P; public Quaternion R; public Vector3 W(float x, float y, float z) => P; }
        sealed class PropKit { public void Box(Vector3 c, Vector3 s, Quaternion r, Color k, Surf f, float t) { } public void Cyl(Vector3 c, Quaternion r, float h, float a, float b, int n, Color k, Surf f, float t, Color? u, bool d) { } public void Blob(Vector3 c, Vector3 s, Quaternion r, Color k, Surf f, float t, int e, float j, bool l, Color u) { } }

        readonly Ground m_Look = new Ground();
        readonly Place Map = new Place();
        readonly List<Vector3> m_RoofVents = new List<Vector3>();
        readonly List<Vector4> m_RoofFans = new List<Vector4>();
        System.Random m_Deco = new System.Random(5), m_Face = new System.Random(7);
        GameObject m_Shell; SurfMesh m_ShellMesh; Surf m_ShellSurf;
        bool Snowy => Map.Layout == MapLayout.Snow;
        MapLayout LayoutAt(Vector3 p) => Map.Plan.LayoutAt(p.x, p.z, Map.Layout);
        Color Vary(Color c, float k) => c; Color PickD(Color[] c) => c[0];
        void OpenShell(GameObject go, SurfMesh sm, Surf surf, string name) { m_Shell = go; m_ShellMesh = sm; m_ShellSurf = surf; }
        void LiveRoof(GameObject roof) => m_RoofFans.Clear();
        void LiveFlue(GameObject roof, PlanBuilding b, Vector3? flue) { }
        Mold m_Extra;
        void Attach(Mold m, Transform to) => m_Extra = m;

        public RaidWorld(MapPlan plan, MapLayout layout) { Map.Plan = plan; Map.Layout = layout; }

        /// <summary>RaidPlan 이 지붕을 짓는 차례 그대로. 첫 그물이 지붕판이다.</summary>
        public List<Mesh> Make(PlanBuilding b, out bool flat)
        {
            m_Extra = null; m_House = null; m_HouseFine = null;
            var center = new Vector3((b.X0 + b.X1) * 0.5f, 0f, (b.Z0 + b.Z1) * 0.5f);
            var look = PlanLookOf(b.Look);
            StyleHouse(b, center, ref look);
#if TOPS
            TopRoof(b, center, ref look);
#endif
            float w = b.X1 - b.X0 + 0.6f, d = b.Z1 - b.Z0 + 0.6f, h = b.Height;
            flat = look.Roof.Metal;
            var roof = MakeRoof(null, center + Vector3.up * (h + 0.15f), new Vector3(w, 0.3f, d), look.Roof, Color.white);
            DressRoof(roof, b, look, w, d, m_Face);
            WeatherRoof(roof, b, look, w, d);
            m_HouseFine?.Invoke();
            var l = new List<Mesh> { m_ShellMesh.Bake("지붕") };
            if (m_Extra != null) foreach (var p in m_Extra.Parts) if (p.Value != m_ShellMesh) l.Add(p.Value.Bake("겉꾸밈"));
            return l;
        }
    }
}

static class Program
{
    static void Main(string[] a)
    {
        CultureInfo.CurrentCulture = CultureInfo.InvariantCulture;
        BaseContent.Register();
        var rows = new StringBuilder(); var json = new StringBuilder("[");
        foreach (var map in MapDatabase.All)
        {
            if (map.Plan == null) continue;
            var world = new RaidWorld(map.Plan, map.Layout);
            long faces = 0, draws = 0, tiled = 0; int n = 0;
            foreach (var b in map.Plan.Buildings)
            {
                var l = world.Make(b, out bool flat);
                int f = l.Sum(m => m.Subs[0].Count / 3);
                if (flat) { faces += f; draws += l.Count; n++; } else tiled += f;
                float x = (b.X0 + b.X1) * 0.5f, z = (b.Z0 + b.Z1) * 0.5f;
                rows.AppendLine($"{map.Id}|{x:0.#},{z:0.#}|{b.Name}|{b.Look}|{(flat ? 1 : 0)}|{f}|{l.Count}");
                foreach (var q in a.Skip(1))
                {
                    var s = q.Split('=', ','); if (s[0] != map.Id || Math.Abs(float.Parse(s[1]) - x) > 2f || Math.Abs(float.Parse(s[2]) - z) > 2f) continue;
                    StringBuilder V = new StringBuilder(), N = new StringBuilder(), C = new StringBuilder(), T = new StringBuilder(); int at = 0;
                    string F(float v) => v.ToString("0.####");
                    foreach (var m in l)
                    {
                        foreach (var v in m.V) V.Append(F(v.x)).Append(',').Append(F(v.y)).Append(',').Append(F(v.z)).Append(',');
                        foreach (var v in m.N) N.Append(F(v.x)).Append(',').Append(F(v.y)).Append(',').Append(F(v.z)).Append(',');
                        foreach (var v in m.C) C.Append(F(v.r)).Append(',').Append(F(v.g)).Append(',').Append(F(v.b)).Append(',');
                        foreach (int i in m.Subs[0]) T.Append(i + at).Append(',');
                        at += m.V.Count;
                    }
                    string E(StringBuilder t) => t.ToString().TrimEnd(',');
                    if (json.Length > 1) json.Append(",\n");
                    json.Append($"{{\"name\":\"{q}\",\"v\":[{E(V)}],\"n\":[{E(N)}],\"c\":[{E(C)}],\"t\":[{E(T)}]}}");
                }
            }
            Console.WriteLine($"{map.Id}: 평지붕 {n}채 면 {faces} 그리기 {draws}, 기와지붕 면 {tiled}");
        }
        File.WriteAllText(Path.Combine(a[0], "roofs.txt"), rows.ToString());
        File.WriteAllText(Path.Combine(a[0], "landmarks.json"), json.Append(']').ToString());
    }
}
