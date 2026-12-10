using System.Collections.Generic;
using System.IO;
using UnityEngine;
using UnityEngine.Rendering;

namespace Dollcov.Game
{
    /// <summary>
    /// 해부 모형의 근육과 피부 (Art/Body/Resources/HumanBody.bytes, ETC/Tools/body_import.py 로 만든 것)를 읽는다.
    /// 좌표는 뼈대와 같은 게임 기준(휴식 자세, 미터)이다.
    /// 근육: BodyParts3D, (c) The Database Center for Life Science, CC BY 4.0 (일부는 도구가 채운 모양).
    /// 피부: VRoid 기본 여성 몸 (VRoid 프로젝트, CC0) 을 뼈대에 맞춰 늘인 것.
    /// </summary>
    public static class BodyLibrary
    {
        public const string MuscleCredit = "BodyParts3D, © The Database Center for Life Science, CC BY 4.0";
        public const string SkinCredit = "VRoid 기본 여성 몸 (VRoid 프로젝트, CC0)";

        public struct Muscle { public string Name; public Mesh Mesh; }

        public struct SkinPart
        {
            public string Name;      // 원래 재질 이름 (…_SKIN, …_EYE, …_FACE)
            public string Texture;   // Resources 안 그림 이름 (없으면 빈 글)
            public bool Blend;       // 반투명 (눈·눈썹·입 그림)
            public Mesh Mesh;
        }

        static List<Muscle> s_Muscles;
        static List<SkinPart> s_Skin;

        public static IReadOnlyList<Muscle> Muscles { get { Ensure(); return s_Muscles; } }
        public static IReadOnlyList<SkinPart> Skin { get { Ensure(); return s_Skin; } }

        static string ReadStr(BinaryReader r) => System.Text.Encoding.UTF8.GetString(r.ReadBytes(r.ReadInt32()));

        static Vector3[] ReadV3(BinaryReader r, int n)
        {
            var v = new Vector3[n];
            for (int i = 0; i < n; i++) v[i] = new Vector3(r.ReadSingle(), r.ReadSingle(), r.ReadSingle());
            return v;
        }

        static int[] ReadIdx(BinaryReader r, int n)
        {
            var idx = new int[n];
            for (int i = 0; i < n; i++) idx[i] = r.ReadUInt16();
            return idx;
        }

        static void Ensure()
        {
            if (s_Muscles != null) return;
            s_Muscles = new List<Muscle>();
            s_Skin = new List<SkinPart>();
            var ta = Resources.Load<TextAsset>("HumanBody");
            if (ta == null) { Debug.LogWarning("[돌코프] 근육·피부 자료(HumanBody)가 없습니다."); return; }
            using (var r = new BinaryReader(new MemoryStream(ta.bytes)))
            {
                if (new string(r.ReadChars(4)) != "DCBD") return;
                int nm = r.ReadInt32();
                for (int k = 0; k < nm; k++)
                {
                    string name = ReadStr(r);
                    int vc = r.ReadInt32(), ic = r.ReadInt32();
                    var m = new Mesh { name = name };
                    m.vertices = ReadV3(r, vc);
                    m.triangles = ReadIdx(r, ic);
                    m.RecalculateNormals();
                    m.RecalculateBounds();
                    s_Muscles.Add(new Muscle { Name = name, Mesh = m });
                }
                int ns = r.ReadInt32();
                for (int k = 0; k < ns; k++)
                {
                    string name = ReadStr(r), tex = ReadStr(r);
                    bool blend = r.ReadInt32() != 0;
                    int vc = r.ReadInt32(), ic = r.ReadInt32();
                    var m = new Mesh { name = name };
                    m.vertices = ReadV3(r, vc);
                    m.normals = ReadV3(r, vc);
                    var uv = new Vector2[vc];
                    for (int i = 0; i < vc; i++) uv[i] = new Vector2(r.ReadSingle(), r.ReadSingle());
                    m.uv = uv;
                    m.triangles = ReadIdx(r, ic);
                    m.RecalculateBounds();
                    s_Skin.Add(new SkinPart { Name = name, Texture = tex, Blend = blend, Mesh = m });
                }
                if (r.BaseStream.Position < r.BaseStream.Length)
                {
                    int nt = r.ReadInt32();
                    for (int k = 0; k < nt; k++)
                    {
                        string name = ReadStr(r);
                        var data = r.ReadBytes(r.ReadInt32());
                        var t = new Texture2D(2, 2, TextureFormat.RGBA32, true) { name = name, wrapMode = TextureWrapMode.Clamp, anisoLevel = 2 };
                        if (t.LoadImage(data)) s_Tex[name] = t;
                    }
                }
            }
        }

        static readonly Dictionary<string, Texture2D> s_Tex = new Dictionary<string, Texture2D>();

        /// <summary>자료 파일 안에 든 피부·얼굴 그림.</summary>
        public static Texture2D Texture(string name)
        {
            Ensure();
            return !string.IsNullOrEmpty(name) && s_Tex.TryGetValue(name, out var t) ? t : null;
        }

        /// <summary>근육 전체를 한 곡면으로 합친다 (근육마다 붉은 기를 조금씩 달리해 경계가 보이게).</summary>
        public static Mesh CombinedMuscles(out int triangles)
        {
            Ensure();
            var verts = new List<Vector3>();
            var norms = new List<Vector3>();
            var cols = new List<Color>();
            var idx = new List<int>();
            foreach (var mu in s_Muscles)
            {
                int off = verts.Count;
                var v = mu.Mesh.vertices; var n = mu.Mesh.normals;
                // 이름으로 정한 고정된 색 차이 (좌우 같은 근육은 같은 색)
                string key = mu.Name.Replace("left ", "").Replace("right ", "");
                int h = 17; foreach (char ch in key) h = h * 31 + ch;
                float t = ((h & 0xffff) / 65535f);
                var c = Color.Lerp(new Color(0.78f, 0.24f, 0.22f), new Color(0.62f, 0.16f, 0.17f), t);
                if (key.Contains("tendon") || key.Contains("aponeurosis")) c = new Color(0.9f, 0.86f, 0.8f);
                verts.AddRange(v); norms.AddRange(n);
                for (int i = 0; i < v.Length; i++) cols.Add(c);
                foreach (int i in mu.Mesh.triangles) idx.Add(i + off);
            }
            var m = new Mesh { name = "근육", indexFormat = IndexFormat.UInt32 };
            m.SetVertices(verts); m.SetNormals(norms); m.SetColors(cols); m.SetTriangles(idx, 0);
            m.RecalculateBounds();
            triangles = idx.Count / 3;
            return m;
        }
    }
}
