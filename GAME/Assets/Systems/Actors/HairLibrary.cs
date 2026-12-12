using System.Collections.Generic;
using System.IO;
using UnityEngine;
using UnityEngine.Rendering;

namespace Dollcov.Game
{
    /// <summary>
    /// 해부 모형(피부 층)의 머리카락 (Art/Body/Resources/HumanHair.bytes, ETC/Tools/hair_gen.py 로 만든 것).
    /// 부분 이름은 꾸미기 부위 모양 이름과 같다: cap(두피 덮개), front_*, side_*, 뒷머리 모양(+ "__tie" 묶는 끈).
    /// 정점마다 뿌리(0)→끝(1) 비율이 있어 끝 색을 섞는다.
    /// </summary>
    public static class HairLibrary
    {
        public struct Part
        {
            public string Name;
            public bool Tie;      // 묶는 끈 (머리색이 아닌 장식 색)
            public Mesh Mesh;
            public float[] Tip;   // 정점마다 뿌리→끝 비율
        }

        static Dictionary<string, Part> s_Parts;

        public static bool TryGet(string name, out Part part)
        {
            Ensure();
            return s_Parts.TryGetValue(name, out part);
        }

        public static int Count { get { Ensure(); return s_Parts.Count; } }

        static void Ensure()
        {
            if (s_Parts != null) return;
            s_Parts = new Dictionary<string, Part>();
            var ta = Resources.Load<TextAsset>("HumanHair");
            if (ta == null) { Debug.LogWarning("[돌코프] 머리카락 자료(HumanHair)가 없습니다."); return; }
            using (var r = new BinaryReader(new MemoryStream(ta.bytes)))
            {
                if (new string(r.ReadChars(4)) != "DCHR") return;
                int n = r.ReadInt32();
                for (int k = 0; k < n; k++)
                {
                    string name = System.Text.Encoding.UTF8.GetString(r.ReadBytes(r.ReadInt32()));
                    int kind = r.ReadInt32(), vc = r.ReadInt32(), ic = r.ReadInt32();
                    var v = new Vector3[vc];
                    for (int i = 0; i < vc; i++) v[i] = new Vector3(r.ReadSingle(), r.ReadSingle(), r.ReadSingle());
                    var tip = new float[vc];
                    for (int i = 0; i < vc; i++) tip[i] = r.ReadSingle();
                    var idx = new int[ic];
                    for (int i = 0; i < ic; i++) idx[i] = (int)r.ReadUInt32();
                    var m = new Mesh { name = name, indexFormat = vc < 65536 ? IndexFormat.UInt16 : IndexFormat.UInt32 };
                    m.vertices = v;
                    m.triangles = idx;
                    m.RecalculateNormals();
                    m.RecalculateBounds();
                    s_Parts[name] = new Part { Name = name, Tie = kind == 1, Mesh = m, Tip = tip };
                }
            }
        }

        /// <summary>출처 표시가 필요한(CC BY 등) 머리 모양의 출처 (없으면 null). ETC/Docs/Tech/asset-credits.md 와 같게.</summary>
        public static string Credit(string shape)
        {
            switch (shape)
            {
                case "medium": return "중단발: watatita, \"anime school girl with blazer\" (CC BY 3.0, OpenGameArt)";
                case "half_up": return "하프업: hardboileduser, \"Asian Girl\" (CC BY 4.0, OpenGameArt)";
                case "low_tail": return "낮게 묶은 머리: Seed-san model by VirtualCast, Inc. (VRM 공개 사용권 1.0)";
                default: return null;
            }
        }

        /// <summary>뿌리→끝 비율로 머리색과 끝 색을 섞은 정점 색.</summary>
        public static Color[] Colors(Part p, Color root, Color tip)
        {
            var c = new Color[p.Tip.Length];
            for (int i = 0; i < c.Length; i++)
            {
                float t = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0.45f, 1f, p.Tip[i]));
                c[i] = Color.Lerp(root, tip, t);
            }
            return c;
        }
    }
}
