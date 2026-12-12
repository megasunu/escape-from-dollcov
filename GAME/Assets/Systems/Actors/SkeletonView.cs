using System.Collections.Generic;
using Dollcov.Core.Anatomy;
using UnityEngine;

namespace Dollcov.Game
{
    /// <summary>
    /// 사람 뼈대 206개를 하나씩 만들어 관절로 이어 붙인다 (HumanSkeleton 자료).
    /// 뼈마다 물체가 하나씩 있고, 자식 뼈는 부모 뼈의 관절 자리에 매달려 함께 움직인다.
    /// 관절은 종류별 색 구슬로 표시한다. 개발용 보기 (꾸미기 화면의 "뼈대 보기").
    /// 층을 바꾸면 뼈 위에 근육(BodyLibrary), 그 위에 피부를 입힌 해부 모형을 보여 준다.
    /// </summary>
    public class SkeletonView : MonoBehaviour
    {
        public static readonly Color BoneColor = new Color(0.94f, 0.91f, 0.82f);
        static readonly Color[] s_KindColor =
        {
            new Color(0.95f, 0.3f, 0.3f),   // 절구
            new Color(0.3f, 0.55f, 1f),     // 경첩
            new Color(0.3f, 0.85f, 0.45f),  // 중쇠
            new Color(1f, 0.85f, 0.25f),    // 안장
            new Color(0.75f, 0.45f, 1f),    // 타원
            new Color(0.6f, 0.6f, 0.65f),   // 평면
            new Color(0.35f, 0.85f, 0.9f),  // 연골
            new Color(0.45f, 0.4f, 0.35f),  // 봉합
        };

        readonly Dictionary<string, Transform> m_Bones = new Dictionary<string, Transform>();
        readonly Dictionary<string, Quaternion> m_Rest = new Dictionary<string, Quaternion>();
        readonly List<GameObject> m_Markers = new List<GameObject>();

        public int BoneCount => m_Bones.Count;
        public int JointCount { get; private set; }

        static Vector3 U(V3 v) => new Vector3(v.X, v.Y, v.Z);

        public static SkeletonView Build(Transform parent)
        {
            var root = new GameObject("뼈대");
            root.transform.SetParent(parent, false);
            var v = root.AddComponent<SkeletonView>();
            v.Construct();
            return v;
        }

        void Construct()
        {
            // 1) 뼈마다 관절 자리(Head)에 물체를 두고 부모 뼈 아래에 매단다
            foreach (var b in HumanSkeleton.Bones)
            {
                var t = new GameObject(b.Name).transform;
                t.SetParent(transform, false);
                t.localPosition = U(b.Head);
                m_Bones[b.Id] = t;
            }
            foreach (var b in HumanSkeleton.Bones)
            {
                if (b.Parent == null) continue;
                m_Bones[b.Id].SetParent(m_Bones[b.Parent], true);
            }
            foreach (var kv in m_Bones) m_Rest[kv.Key] = kv.Value.localRotation;

            // 2) 뼈 모양
            foreach (var b in HumanSkeleton.Bones) BuildBone(b, m_Bones[b.Id]);

            // 3) 관절 구슬 (봉합은 생략)
            int n = 0;
            foreach (var j in HumanSkeleton.Joints)
            {
                n++;
                if (j.Kind == JointKind.Suture) continue;
                var child = HumanSkeleton.Get(j.ChildBone);
                float size = Mathf.Clamp(child.Width * (j.Kind == JointKind.Ball ? 1.6f : 1.1f), 0.003f, 0.02f);
                if (child.Shape == BoneShape.Vertebra) size = child.Width * 1.6f;
                var g = Prim.Make(PrimitiveType.Sphere, m_Bones[j.ChildBone], Vector3.zero, Vector3.one * size, s_KindColor[(int)j.Kind], false, j.Name);
                g.transform.position = transform.TransformPoint(U(j.Position));
                if (child.Shape == BoneShape.Vertebra) g.transform.localScale = new Vector3(size * 1.1f, size * 0.35f, size);
                g.GetComponent<Renderer>().sharedMaterial = Mats.Toon(s_KindColor[(int)j.Kind], 0f);
                m_Markers.Add(g);
            }
            JointCount = n;
        }

        static Material ToneMat(PieceTone t)
        {
            switch (t)
            {
                case PieceTone.Dark: return Mats.Toon(new Color(0.24f, 0.18f, 0.16f), 0f, 0f, false, false, false, 0f);
                case PieceTone.Cartilage: return Mats.Toon(new Color(0.72f, 0.84f, 0.9f), 0f, 0.6f, false, false, false, 0.2f);
                case PieceTone.Tooth: return Mats.Toon(new Color(1f, 0.99f, 0.95f), 0f, 1f, false, false, false, 0.2f);
                default: return Mats.Toon(BoneColor, 0.0016f, 0f, false, false, false, 0.25f);
            }
        }

        /// <summary>실제 뼈 모형으로 만든 뼈 수.</summary>
        public int RealBones { get; private set; }

        /// <summary>전체 삼각형 수 (다각형 수).</summary>
        public int Triangles { get; private set; }
        /// <summary>해부 표지 갖춤 비율 평균 (닮음 점수).</summary>
        public float Likeness => BonePlans.AverageScore;
        /// <summary>false 면 움직임을 멈춘다 (가까이 볼 때).</summary>
        public bool Animate = true;

        /// <summary>뼈 하나: 조각 계획을 고해상도 곡면으로 만들어 뼈 물체에 붙인다.</summary>
        void BuildBone(BoneDef b, Transform t)
        {
            Mesh mesh;
            var tones = new List<PieceTone>();
            if (BoneLibrary.TryGet(b.Id, out mesh))
            {
                // 실제 뼈 모형 (BodyParts3D)
                tones.Add(PieceTone.Bone);
                RealBones++;
            }
            else
            {
                var plan = BonePlans.Get(b.Id);
                if (plan == null) return;
                mesh = BoneMesher.Build(b, plan, tones);
            }
            var g = new GameObject(b.Name + " 모양");
            g.transform.SetParent(t, false);
            // 곡면은 뼈대 기준 좌표로 만들었으므로 뼈대 원점에 맞춘다
            g.transform.position = transform.position;
            g.transform.rotation = transform.rotation;
            g.AddComponent<MeshFilter>().sharedMesh = mesh;
            var mats = new Material[tones.Count];
            for (int i = 0; i < mats.Length; i++) mats[i] = ToneMat(tones[i]);
            g.AddComponent<MeshRenderer>().sharedMaterials = mats;
            m_BoneShapes.Add(g);
            for (int i = 0; i < mesh.subMeshCount; i++) Triangles += (int)mesh.GetIndexCount(i) / 3;
        }

        // ── 층: 뼈 → 근육 → 피부 ─────────────────────────────────────────────────

        /// <summary>보여 줄 층. 근육 층은 뼈 위에 근육을, 피부 층은 그 위를 덮은 피부(와 얼굴)를 보여 준다.</summary>
        public enum Layer { Bone, Muscle, Skin }

        public Layer Current { get; private set; } = Layer.Bone;
        GameObject m_MuscleRoot, m_SkinRoot;
        readonly List<GameObject> m_BoneShapes = new List<GameObject>();
        public int MuscleCount { get; private set; }
        public int MuscleTriangles { get; private set; }
        public int SkinTriangles { get; private set; }

        public void SetLayer(Layer layer)
        {
            if (layer == Current && (layer == Layer.Bone || (layer == Layer.Muscle ? m_MuscleRoot : m_SkinRoot) != null)) return;
            Current = layer;
            if (layer != Layer.Bone && m_MuscleRoot == null) BuildMuscles();
            if (layer == Layer.Skin && m_SkinRoot == null) BuildSkin();
            foreach (var g in m_BoneShapes) if (g != null) g.SetActive(layer != Layer.Skin);
            if (m_MuscleRoot != null) m_MuscleRoot.SetActive(layer == Layer.Muscle);
            if (m_SkinRoot != null) m_SkinRoot.SetActive(layer == Layer.Skin);
        }

        void BuildMuscles()
        {
            m_MuscleRoot = new GameObject("근육");
            m_MuscleRoot.transform.SetParent(transform, false);
            var mesh = BodyLibrary.CombinedMuscles(out int tris);
            m_MuscleRoot.AddComponent<MeshFilter>().sharedMesh = mesh;
            m_MuscleRoot.AddComponent<MeshRenderer>().sharedMaterial =
                Mats.Toon(Color.white, 0.0012f, 0.5f, false, false, true, 0.3f, new Color(0.3f, 0.06f, 0.07f));
            MuscleCount = BodyLibrary.Muscles.Count;
            MuscleTriangles = tris;
        }

        static int FaceOrder(string name)
        {
            if (name.Contains("EyeWhite")) return 1;
            if (name.Contains("EyeIris")) return 2;
            if (name.Contains("EyeHighlight")) return 3;
            if (name.Contains("FaceMouth")) return 1;
            if (name.Contains("FaceEyeline")) return 4;
            if (name.Contains("FaceEyelash")) return 5;
            if (name.Contains("FaceBrow")) return 5;
            return 2;
        }

        void BuildSkin()
        {
            m_SkinRoot = new GameObject("피부");
            m_SkinRoot.transform.SetParent(transform, false);
            var skinMats = new Dictionary<string, Material>();
            foreach (var part in BodyLibrary.Skin)
            {
                if (part.Name.Contains("EyeExtra")) continue; // 특수 효과용 (보통 숨김)
                var g = new GameObject(part.Name);
                g.transform.SetParent(m_SkinRoot.transform, false);
                g.AddComponent<MeshFilter>().sharedMesh = part.Mesh;
                var tex = BodyLibrary.Texture(part.Texture);
                Material mat;
                if (part.Name.EndsWith("_SKIN"))
                {
                    string key = part.Texture ?? "";
                    if (!skinMats.TryGetValue(key, out mat))
                    {
                        mat = new Material(Mats.Toon(Color.white, 0.0014f, 0f, true, false, false, 0.35f, new Color(0.45f, 0.24f, 0.22f)));
                        if (tex != null) mat.SetTexture("_MainTex", tex);
                        skinMats[key] = mat;
                    }
                }
                else
                {
                    mat = new Material(FacePaint.Material(tex != null ? tex : Texture2D.whiteTexture));
                    mat.renderQueue = 3000 + FaceOrder(part.Name);
                }
                g.AddComponent<MeshRenderer>().sharedMaterial = mat;
                SkinTriangles += (int)part.Mesh.GetIndexCount(0) / 3;
            }
        }

        // ── 머리카락 (피부 층) ──────────────────────────────────────────────────

        GameObject m_HairRoot;
        string m_HairKey;
        public int HairTriangles { get; private set; }

        /// <summary>꾸미기 설정의 앞머리·옆머리·뒷머리 모양과 머리색으로 피부 층에 머리카락을 입힌다 (바뀔 때만 다시 만든다).</summary>
        public void SetHair(Dollcov.Core.Appearance.BodyPreset b)
        {
            if (m_SkinRoot == null || b == null) return;
            string front = b.Shape(Dollcov.Core.Appearance.BodyRegions.HairFront);
            string side = b.Shape(Dollcov.Core.Appearance.BodyRegions.HairSide);
            string back = b.Shape(Dollcov.Core.Appearance.BodyRegions.HairBack);
            string key = front + "|" + side + "|" + back + "|" + b.HairColor + "|" + b.HairTipColor;
            if (key == m_HairKey && m_HairRoot != null) return;
            m_HairKey = key;
            if (m_HairRoot != null) Destroy(m_HairRoot);
            m_HairRoot = new GameObject("머리카락");
            m_HairRoot.transform.SetParent(m_SkinRoot.transform, false);
            HairTriangles = 0;
            var root = Mats.Hex(b.HairColor);
            var tip = Mats.Hex(b.HairTipColor);
            var line = Color.Lerp(root * 0.38f, new Color(0.2f, 0.1f, 0.14f), 0.35f);
            var hairMat = Mats.Toon(Color.white, 0.0012f, 0f, false, true, true, 0.3f, line);
            var tieMat = Mats.Toon(new Color(0.62f, 0.12f, 0.2f), 0.001f, 0.6f, false, false, false, 0.3f);
            foreach (var name in new[] { "cap", front, side, back, back + "__tie" })
            {
                if (!HairLibrary.TryGet(name, out var part)) continue;
                var g = new GameObject(name);
                g.transform.SetParent(m_HairRoot.transform, false);
                var mesh = Instantiate(part.Mesh);
                if (!part.Tie) mesh.colors = HairLibrary.Colors(part, name == "cap" ? root * 0.94f : root, name == "cap" ? root * 0.94f : tip);
                g.AddComponent<MeshFilter>().sharedMesh = mesh;
                g.AddComponent<MeshRenderer>().sharedMaterial = part.Tie ? tieMat : hairMat;
                HairTriangles += (int)mesh.GetIndexCount(0) / 3;
            }
        }

        /// <summary>뼈 물체 (가까이 보기 카메라가 쓴다).</summary>
        public Transform Bone(string id) => m_Bones.TryGetValue(id, out var t) ? t : null;

        // ── 관절이 실제로 움직이는지 보여 주는 작은 동작 ─────────────────────────────

        void Rot(string id, Vector3 euler)
        {
            if (m_Bones.TryGetValue(id, out var t)) t.localRotation = m_Rest[id] * Quaternion.Euler(euler);
        }

        void Update()
        {
            // 근육·피부는 휴식 자세로 고정된 모양이라 뼈 층에서만 움직인다
            bool anim = Animate && Current == Layer.Bone;
            foreach (var mk in m_Markers) if (mk != null && mk.activeSelf != anim) mk.SetActive(anim);
            if (!anim)
            {
                foreach (var kv in m_Rest) m_Bones[kv.Key].localRotation = kv.Value;
                return;
            }
            float s = Time.unscaledTime;
            float a = Mathf.Sin(s * 1.3f);
            Rot("occipital", new Vector3(a * 6f, Mathf.Sin(s * 0.7f) * 10f, 0));       // 고개 (고리뒤통수·고리중쇠)
            Rot("mandible", new Vector3(Mathf.Max(0f, Mathf.Sin(s * 2.1f)) * 9f, 0, 0)); // 입 벌리기 (턱관절)
            for (int side = 0; side < 2; side++)
            {
                string x = side == 0 ? "_l" : "_r";
                float m = side == 0 ? -1f : 1f;
                Rot("humerus" + x, new Vector3(-a * 14f, 0, m * (8f + a * 4f)));        // 어깨관절
                float elbow = 25f + Mathf.Sin(s * 1.3f + side) * 20f;
                Rot("ulna" + x, new Vector3(-elbow, 0, 0));                               // 팔꿈치
                Rot("radius" + x, new Vector3(-elbow, 0, 0));
                float curl = (Mathf.Sin(s * 1.7f + side * 1.3f) * 0.5f + 0.5f) * 40f;   // 손가락 쥐었다 펴기
                for (int f = 2; f <= 5; f++)
                    for (int i = 1; i <= 3; i++)
                        Rot("phalanx" + f + "_" + i + x, new Vector3(-curl * (i == 1 ? 0.8f : 1f), 0, 0)); // 손바닥(앞) 쪽으로 굽힘
                Rot("femur" + x, new Vector3(Mathf.Sin(s * 1.3f + side * Mathf.PI) * 10f, 0, 0)); // 엉덩관절
                Rot("tibia" + x, new Vector3(Mathf.Max(0f, Mathf.Sin(s * 1.3f + side * Mathf.PI + 1f)) * 18f, 0, 0)); // 무릎
            }
        }
    }
}
