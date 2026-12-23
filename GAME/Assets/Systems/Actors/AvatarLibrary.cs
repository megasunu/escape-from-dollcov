using System.Collections.Generic;
using System.IO;
using UnityEngine;
using Dollcov.Core.Appearance;

namespace Dollcov.Game
{
    /// <summary>
    /// 완성형 외형 묶음 (Art/Avatars/Resources/Avatar_*.bytes, ETC/Tools/avatar_import.py 로 만든 것)을 읽는다.
    /// 휴식 자세의 살갗 그물, 게임 관절 무게, 눈 깜빡임 변형, 묶음(피부·옷·머리카락·얼굴 그림)별 그림이 들어 있다.
    /// 그림이 커서 고른 것만 읽고, 쓰는 인형이 없는 것은 다음 것을 읽을 때 버린다.
    /// </summary>
    public static class AvatarLibrary
    {
        /// <summary>관절 번호 (굽는 도구의 BONES 순서). 16 부터는 왼손·오른손의 검지~새끼손가락 세 마디씩.</summary>
        public const int Hips = 0, Spine = 1, Head = 2, ArmL = 3, ElbowL = 4, WristL = 5, ArmR = 6, ElbowR = 7, WristR = 8,
            LegL = 9, KneeL = 10, AnkleL = 11, LegR = 12, KneeR = 13, AnkleR = 14, Hair = 15, Finger = 16;

        public sealed class Model
        {
            public float HipY, HipX, Thigh, Calf, ShoulderX, ShoulderZ, UpperArm, Forearm, Height, HeadY, NeckY, HeadZ, HandScale, Top;
            /// <summary>몸 앞면의 z (손상 자국 자리): 머리, 가슴, 배, 아래팔, 허벅지.</summary>
            public float FrontHead, FrontChest, FrontStomach, FrontArm, FrontLeg;
            /// <summary>팔을 늘어뜨릴 때 바깥으로 더 벌리는 각도 (넓은 치마에 손이 묻히지 않게).</summary>
            public float ArmOut;
            public Vector3[] Joints;
            public Mesh Mesh;
            public Material[] Materials;
            public int Users;
            internal readonly List<Texture2D> Textures = new List<Texture2D>();
        }

        static readonly Dictionary<string, Model> s_Models = new Dictionary<string, Model>();
        static readonly Dictionary<string, Texture2D> s_Thumbs = new Dictionary<string, Texture2D>();

        /// <summary>육체가 고른 완성형 외형 (자작 캐릭터거나 자료가 없으면 null).</summary>
        public static Model For(BodyPreset b)
        {
            var def = b != null ? AvatarDatabase.Get(b.Avatar) : null;
            return def != null ? Load(def.Resource) : null;
        }

        public static Texture2D Thumb(AvatarDef def)
        {
            if (s_Thumbs.TryGetValue(def.Id, out var t) && t != null) return t;
            var ta = Resources.Load<TextAsset>(def.Resource + "_thumb");
            if (ta == null) return null;
            t = Decode(ta.bytes, false, false);
            Resources.UnloadAsset(ta);
            s_Thumbs[def.Id] = t;
            return t;
        }

        static Texture2D Decode(byte[] data, bool mips, bool linear)
        {
            var t = new Texture2D(2, 2, TextureFormat.RGBA32, mips, linear);
            t.LoadImage(data, true);
            t.wrapMode = TextureWrapMode.Clamp;
            t.filterMode = mips ? FilterMode.Trilinear : FilterMode.Bilinear;
            t.anisoLevel = mips ? 2 : 1;
            return t;
        }

        static void DropUnused()
        {
            var drop = new List<string>();
            foreach (var kv in s_Models) if (kv.Value.Users <= 0) drop.Add(kv.Key);
            foreach (var k in drop)
            {
                var m = s_Models[k];
                Object.Destroy(m.Mesh);
                foreach (var x in m.Materials) Object.Destroy(x);
                foreach (var x in m.Textures) Object.Destroy(x);
                s_Models.Remove(k);
            }
        }

        static Model Load(string resource)
        {
            if (s_Models.TryGetValue(resource, out var m) && m.Mesh != null) return m;
            var ta = Resources.Load<TextAsset>(resource);
            if (ta == null) { Debug.LogWarning("[돌코프] 외형 자료(" + resource + ")가 없습니다."); return null; }
            DropUnused();
            using (var r = new BinaryReader(new MemoryStream(ta.bytes))) m = Read(r, resource);
            Resources.UnloadAsset(ta);
            if (m == null) { Debug.LogWarning("[돌코프] 외형 자료(" + resource + ")를 읽지 못했습니다."); return null; }
            s_Models[resource] = m;
            return m;
        }

        static Model Read(BinaryReader r, string name)
        {
            if (new string(r.ReadChars(4)) != "DCAV" || r.ReadInt32() != 1) return null;
            var f = new float[r.ReadInt32()];
            for (int i = 0; i < f.Length; i++) f[i] = r.ReadSingle();
            var m = new Model
            {
                HipY = f[0], HipX = f[1], Thigh = f[2], Calf = f[3], ShoulderX = f[4], ShoulderZ = f[5], UpperArm = f[6], Forearm = f[7],
                Height = f[8], HeadY = f[9], NeckY = f[10], HeadZ = f[11], HandScale = f[12], Top = f[13],
                FrontHead = f[14], FrontChest = f[15], FrontStomach = f[16], FrontArm = f[17], FrontLeg = f[18],
            };
            m.Joints = new Vector3[r.ReadInt32()];
            for (int i = 0; i < m.Joints.Length; i++) m.Joints[i] = new Vector3(r.ReadSingle(), r.ReadSingle(), r.ReadSingle());

            int n = r.ReadInt32();
            var lo = new Vector3(r.ReadSingle(), r.ReadSingle(), r.ReadSingle());
            var hi = new Vector3(r.ReadSingle(), r.ReadSingle(), r.ReadSingle());
            var size = (hi - lo) / 65535f;
            var pos = new Vector3[n];
            for (int i = 0; i < n; i++) pos[i] = lo + new Vector3(r.ReadUInt16() * size.x, r.ReadUInt16() * size.y, r.ReadUInt16() * size.z);
            var nor = new Vector3[n];
            for (int i = 0; i < n; i++) nor[i] = new Vector3(r.ReadSByte(), r.ReadSByte(), r.ReadSByte()).normalized;
            var uv = new Vector2[n];
            for (int i = 0; i < n; i++) uv[i] = new Vector2(r.ReadUInt16() / 65535f, r.ReadUInt16() / 65535f);
            var bi = r.ReadBytes(n * 4);
            var bw = r.ReadBytes(n * 4);
            var w = new BoneWeight[n];
            for (int i = 0; i < n; i++)
            {
                int k = i * 4;
                w[i] = new BoneWeight
                {
                    boneIndex0 = bi[k], boneIndex1 = bi[k + 1], boneIndex2 = bi[k + 2], boneIndex3 = bi[k + 3],
                    weight0 = bw[k] / 255f, weight1 = bw[k + 1] / 255f, weight2 = bw[k + 2] / 255f, weight3 = bw[k + 3] / 255f,
                };
            }
            // 손 높이에서 아래몸(치마 포함)의 반너비를 재어 팔 벌림을 정한다
            float half = 0f, handTop = m.Joints[WristL].y + 0.02f, handLow = m.Joints[WristL].y - 0.12f;
            for (int i = 0; i < n; i++)
                if ((bi[i * 4] == Hips || bi[i * 4] == LegL || bi[i * 4] == LegR) && pos[i].y < handTop && pos[i].y > handLow) half = Mathf.Max(half, Mathf.Abs(pos[i].x));
            float reach = (half + 0.03f - m.ShoulderX) / (m.UpperArm + m.Forearm + 0.05f);
            m.ArmOut = Mathf.Clamp(Mathf.Asin(Mathf.Clamp(reach, 0f, 0.6f)) * Mathf.Rad2Deg - 6f, 0f, 24f);
            int nb = r.ReadInt32();
            float bs = r.ReadSingle() / 32767f;
            var idx = new int[nb];
            for (int i = 0; i < nb; i++) idx[i] = r.ReadUInt16();
            var blink = new Vector3[n];
            for (int i = 0; i < nb; i++) blink[idx[i]] = new Vector3(r.ReadInt16() * bs, r.ReadInt16() * bs, r.ReadInt16() * bs);

            var mesh = new Mesh { name = name };
            mesh.vertices = pos;
            mesh.normals = nor;
            mesh.uv = uv;
            mesh.boneWeights = w;
            var bind = new Matrix4x4[m.Joints.Length];
            for (int i = 0; i < bind.Length; i++) bind[i] = Matrix4x4.Translate(-BindPoint(m, i));
            mesh.bindposes = bind;
            int ns = r.ReadInt32();
            mesh.subMeshCount = ns;
            m.Materials = new Material[ns];
            for (int s = 0; s < ns; s++)
            {
                int group = r.ReadInt32();
                var tri = new int[r.ReadInt32()];
                for (int i = 0; i < tri.Length; i++) tri[i] = r.ReadUInt16();
                mesh.SetTriangles(tri, s, false);
                var tex = Decode(r.ReadBytes(r.ReadInt32()), true, false);
                m.Textures.Add(tex);
                int ml = r.ReadInt32();
                Texture2D mask = null;
                if (ml > 0) { mask = Decode(r.ReadBytes(ml), true, true); m.Textures.Add(mask); }
                m.Materials[s] = Material(group, tex, mask);
            }
            mesh.AddBlendShapeFrame("깜빡임", 100f, blink, null, null);
            mesh.RecalculateBounds();
            m.Mesh = mesh;
            return m;
        }

        /// <summary>머리는 게임 인형처럼 머리 가운데를 중심으로 돌린다. 나머지는 관절 자리 그대로.</summary>
        public static Vector3 BindPoint(Model m, int bone) => bone == Head ? new Vector3(0, m.HeadY, 0) : bone == Hips ? new Vector3(0, m.HipY, 0) : bone == Spine ? new Vector3(0, SpineY(m), 0) : m.Joints[bone];

        /// <summary>윗몸 관절 높이 (DollVisual.Skeleton.T(0.88) 과 같은 식).</summary>
        static float SpineY(Model m) => m.HipY + 0.1f * m.Height;

        static Material Material(int group, Texture2D tex, Texture2D mask)
        {
            bool face = group == 3;
            var sh = Shader.Find(face ? "Dollcov/AvatarFace" : "Dollcov/Avatar");
            if (sh == null) sh = Shader.Find("Legacy Shaders/Diffuse");
            var mat = new Material(sh) { mainTexture = tex };
            if (mask != null) mat.SetTexture("_AlphaTex", mask);
            if (face) return mat;
            // 피부, 옷, 머리카락: 그늘 색과 외곽선 색
            mat.SetColor("_ShadeColor", group == 0 ? new Color(0.93f, 0.76f, 0.76f) : group == 1 ? new Color(0.74f, 0.7f, 0.82f) : new Color(0.72f, 0.66f, 0.78f));
            mat.SetColor("_OutlineColor", group == 0 ? new Color(0.45f, 0.24f, 0.22f) : new Color(0.16f, 0.12f, 0.16f));
            mat.SetFloat("_Rim", group == 0 ? 0.12f : 0.18f);
            return mat;
        }
    }
}
