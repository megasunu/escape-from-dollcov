using System.Collections.Generic;
using Dollcov.Core.Gear;
using UnityEngine;

namespace Dollcov.Game
{
    /// <summary>
    /// 규칙에서 만든 총·칼·수류탄의 그물(<see cref="GearMesh"/>)을 엔진의 그물로 옮기고 재질을 준다.
    /// 재질이 둘뿐이라(누운 결, 선 결) 물건 하나를 한 번에 그린다.
    /// </summary>
    public static class GearView
    {
        static readonly Material[] s_Mats = new Material[2];
        static readonly Dictionary<string, Mesh> s_Shared = new Dictionary<string, Mesh>();

        /// <summary>겉면 재질. upright 는 길이가 위아래로 놓인 것(칼, 방망이).</summary>
        public static Material Material(bool upright)
        {
            int i = upright ? 1 : 0;
            if (s_Mats[i] != null) return s_Mats[i];
            var sh = Shader.Find("Dollcov/Gear");
            if (sh == null) return Mats.Toon(Color.white, 0.0024f, 0.15f, vcolor: true, line: new Color(0.07f, 0.07f, 0.08f));
            var m = new Material(sh);
            m.SetColor("_ShadeColor", new Color(0.68f, 0.69f, 0.76f)); // 옷의 그늘빛(보라)을 쓰면 쇠가 보랏빛으로 보인다
            m.SetFloat("_Upright", i);
            return s_Mats[i] = m;
        }

        public static Mesh ToMesh(GearMesh g, string name)
        {
            int n = g.V.Length;
            var v = new Vector3[n]; var nm = new Vector3[n]; var c = new Color[n]; var s = new Vector4[n];
            for (int i = 0; i < n; i++)
            {
                v[i] = To(g.V[i]); nm[i] = To(g.N[i]);
                var k = g.C[i]; c[i] = new Color(k.X, k.Y, k.Z, k.W);
                var m = g.S[i]; s[i] = new Vector4(m.X, m.Y, m.Z, m.W);
            }
            var mesh = new Mesh { name = name };
            mesh.SetVertices(v);
            mesh.SetNormals(nm);
            mesh.SetColors(c);
            mesh.SetUVs(0, s);
            mesh.SetTriangles(g.T, 0);
            return mesh;
        }

        public static Vector3 To(System.Numerics.Vector3 v) => new Vector3(v.X, v.Y, v.Z);

        /// <summary>여럿이 나눠 쓰는 그물 (칼, 수류탄). 같은 이름이면 한 번만 만든다.</summary>
        public static Mesh Shared(string key, System.Func<GearMesh> make)
        {
            if (s_Shared.TryGetValue(key, out var m) && m != null) return m;
            return s_Shared[key] = ToMesh(make(), key);
        }

        /// <summary>그물을 그리는 물체를 만든다 (충돌체 없음).</summary>
        public static GameObject Put(Transform parent, string name, Mesh mesh, bool upright)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            var r = go.AddComponent<MeshRenderer>();
            r.sharedMaterial = Material(upright);
            r.lightProbeUsage = UnityEngine.Rendering.LightProbeUsage.Off;
            r.reflectionProbeUsage = UnityEngine.Rendering.ReflectionProbeUsage.Off;
            return go;
        }

        public static Mesh Throwable(int kind, bool live) => Shared("투척물 " + kind + (live ? " 던짐" : ""), () => HandShape.Throwable(kind, live));
    }
}
