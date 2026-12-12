using System.Collections.Generic;
using System.IO;
using UnityEngine;
using UnityEngine.Rendering;

namespace Dollcov.Game
{
    /// <summary>
    /// 실제 사람 뼈 모형 (Art/Bones/Resources/HumanBones.bytes, ETC/Tools/bone_import.py 로 만든 것)을 읽는다.
    /// 자료: BodyParts3D, (c) The Database Center for Life Science, CC Attribution 4.0 International.
    /// 좌표는 게임 뼈대 기준(휴식 자세, 미터)이다.
    /// </summary>
    public static class BoneLibrary
    {
        public const string Credit = "BodyParts3D, © The Database Center for Life Science, CC BY 4.0";
        static Dictionary<string, Mesh> s_Meshes;

        public static bool TryGet(string boneId, out Mesh mesh)
        {
            Ensure();
            return s_Meshes.TryGetValue(boneId, out mesh);
        }

        public static int Count { get { Ensure(); return s_Meshes.Count; } }

        static void Ensure()
        {
            if (s_Meshes != null) return;
            s_Meshes = new Dictionary<string, Mesh>();
            var ta = Resources.Load<TextAsset>("HumanBones");
            if (ta == null) { Debug.LogWarning("[돌코프] 실제 뼈 모형 자료(HumanBones)가 없습니다. 코드 모양을 씁니다."); return; }
            using (var r = new BinaryReader(new MemoryStream(ta.bytes)))
            {
                if (new string(r.ReadChars(4)) != "DCBN") return;
                int n = r.ReadInt32();
                for (int b = 0; b < n; b++)
                {
                    string id = System.Text.Encoding.UTF8.GetString(r.ReadBytes(r.ReadInt32()));
                    int vc = r.ReadInt32(), ic = r.ReadInt32();
                    var v = new Vector3[vc];
                    for (int i = 0; i < vc; i++) v[i] = new Vector3(r.ReadSingle(), r.ReadSingle(), r.ReadSingle());
                    var idx = new int[ic];
                    bool small = vc < 65536;
                    for (int i = 0; i < ic; i++) idx[i] = small ? r.ReadUInt16() : (int)r.ReadUInt32();
                    var m = new Mesh { name = id, indexFormat = vc < 65536 ? IndexFormat.UInt16 : IndexFormat.UInt32 };
                    m.vertices = v;
                    m.triangles = idx;
                    m.RecalculateNormals();
                    m.RecalculateBounds();
                    s_Meshes[id] = m;
                }
            }
        }
    }
}
