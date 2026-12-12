using System;
using System.Collections.Generic;

namespace Dollcov.Core.Anatomy
{
    /// <summary>엔진 없는 3차원 점 (미터, y 위, z 앞, x 오른쪽).</summary>
    public struct V3
    {
        public float X, Y, Z;
        public V3(float x, float y, float z) { X = x; Y = y; Z = z; }
        public static V3 operator +(V3 a, V3 b) => new V3(a.X + b.X, a.Y + b.Y, a.Z + b.Z);
        public static V3 operator -(V3 a, V3 b) => new V3(a.X - b.X, a.Y - b.Y, a.Z - b.Z);
        public static V3 operator *(V3 a, float k) => new V3(a.X * k, a.Y * k, a.Z * k);
        public float Length => (float)Math.Sqrt(X * X + Y * Y + Z * Z);
        public V3 Mirror => new V3(-X, Y, Z);
    }

    /// <summary>뼈의 생김새 종류 (그리는 방식).</summary>
    public enum BoneShape
    {
        /// <summary>긴뼈: 양 끝이 뭉툭한 막대 (위팔뼈, 넙다리뼈, 손가락뼈 …)</summary>
        Long,
        /// <summary>휜 뼈: 곡선을 따라가는 막대 (갈비뼈, 빗장뼈 …)</summary>
        Curve,
        /// <summary>납작뼈: 납작한 판 (복장뼈, 어깨뼈 …)</summary>
        Flat,
        /// <summary>짧은뼈: 작은 덩어리 (손목뼈, 발목뼈)</summary>
        Short,
        /// <summary>종자뼈: 힘줄 속의 둥근 뼈 (무릎뼈, 콩알뼈)</summary>
        Sesamoid,
        /// <summary>척추뼈: 몸통 + 가시돌기 + 가로돌기</summary>
        Vertebra,
        /// <summary>머리덮개뼈: 머리뼈 구의 한 조각</summary>
        Cranial,
        /// <summary>불규칙뼈: 그 밖의 덩어리 (얼굴뼈, 엉치뼈 …)</summary>
        Irregular,
    }

    public enum Side { Center, Left, Right }

    /// <summary>뼈 하나.</summary>
    public sealed class BoneDef
    {
        public string Id;
        public string Name;
        /// <summary>묶음 (머리뼈, 척추, 가슴우리, 팔, 손, 골반, 다리, 발 …)</summary>
        public string Group;
        public Side Side;
        /// <summary>붙어 있는 부모 뼈. 뿌리(엉치뼈)는 null.</summary>
        public string Parent;
        public BoneShape Shape;
        /// <summary>시작점 (부모와 만나는 관절 자리) / 끝점.</summary>
        public V3 Head, Tail;
        /// <summary>곡선 뼈의 조절점.</summary>
        public V3 C1, C2;
        /// <summary>굵기(반지름) / 두께.</summary>
        public float Width, Thick;
        /// <summary>머리덮개뼈: 구 위 범위 (극각 도, 방위각 도).</summary>
        public float PolarMin, PolarMax, AzMin, AzMax;

        public V3 Center => (Head + Tail) * 0.5f;
    }

    /// <summary>관절 종류.</summary>
    public enum JointKind
    {
        /// <summary>절구관절: 모든 방향으로 돎 (어깨, 엉덩)</summary>
        Ball,
        /// <summary>경첩관절: 한 방향으로 굽힘 (팔꿈치, 무릎, 손가락)</summary>
        Hinge,
        /// <summary>중쇠관절: 축을 중심으로 돎 (고리중쇠, 노자)</summary>
        Pivot,
        /// <summary>안장관절: 두 방향 (엄지 손목손허리)</summary>
        Saddle,
        /// <summary>타원관절: 두 방향 (손목, 손허리손가락)</summary>
        Condyloid,
        /// <summary>평면관절: 미끄러짐 (손목뼈 사이, 갈비척추)</summary>
        Plane,
        /// <summary>연골결합: 조금 움직임 (척추사이, 두덩결합, 갈비연골)</summary>
        Cartilage,
        /// <summary>섬유관절: 움직이지 않음 (머리뼈 봉합)</summary>
        Suture,
    }

    /// <summary>두 뼈를 잇는 관절.</summary>
    public sealed class JointDef
    {
        public string Name;
        public string ParentBone, ChildBone;
        public JointKind Kind;
        public V3 Position;

        public static readonly string[] KindNames = { "절구관절", "경첩관절", "중쇠관절", "안장관절", "타원관절", "평면관절", "연골결합", "섬유관절(봉합)" };
    }

    /// <summary>
    /// 사람 뼈대 전체 (성인 206개)와 관절. 위치는 게임 인형의 기준 체형(키 약 1.6미터, 머리 큰 애니메이션 비율)에 맞췄다.
    /// 엔진이 없어 규칙 검사로 개수·연결을 확인한다. 그리는 쪽은 Systems/Actors/SkeletonView.
    /// </summary>
    public static class HumanSkeleton
    {
        public const int AdultBoneCount = 206;

        static List<BoneDef> s_Bones;
        static List<JointDef> s_Joints;

        public static IReadOnlyList<BoneDef> Bones { get { Ensure(); return s_Bones; } }
        public static IReadOnlyList<JointDef> Joints { get { Ensure(); return s_Joints; } }

        public static BoneDef Get(string id)
        {
            Ensure();
            foreach (var b in s_Bones) if (b.Id == id) return b;
            return null;
        }

        /// <summary>묶음별 개수 (보고용).</summary>
        public static Dictionary<string, int> CountByGroup()
        {
            Ensure();
            var d = new Dictionary<string, int>();
            foreach (var b in s_Bones) d[b.Group] = d.TryGetValue(b.Group, out int n) ? n + 1 : 1;
            return d;
        }

        static V3 P(float x, float y, float z) => new V3(x, y, z);

        static void Ensure()
        {
            if (s_Bones != null) return;
            s_Bones = new List<BoneDef>();
            s_Joints = new List<JointDef>();
            BuildAxial();
            for (int s = 0; s < 2; s++) BuildLimbs(s == 0 ? Side.Left : Side.Right);
            ApplyRealPose();
        }

        /// <summary>
        /// 실제 뼈 모형(BodyParts3D)에서 계산한 뼈 위치·관절 위치로 바꾼다 (HumanSkeletonPose, 도구가 만든 자료).
        /// 손으로 적은 위치는 자료가 없을 때만 쓰인다.
        /// </summary>
        static void ApplyRealPose()
        {
            foreach (var b in s_Bones)
            {
                if (!HumanSkeletonPose.Bones.TryGetValue(b.Id, out var p)) continue;
                b.Head = p.head;
                b.Tail = p.tail;
                b.Width = p.width;
                b.Thick = p.width;
                b.C1 = p.head + (p.tail - p.head) * 0.33f;
                b.C2 = p.head + (p.tail - p.head) * 0.66f;
            }
            foreach (var j in s_Joints)
            {
                if (HumanSkeletonPose.Joints.TryGetValue(j.ParentBone + ">" + j.ChildBone, out var at)) j.Position = at;
                else j.Position = s_Bones.Find(x => x.Id == j.ChildBone).Head;
            }
        }

        static BoneDef Add(string id, string name, string group, Side side, string parent, BoneShape shape, V3 head, V3 tail, float width, float thick = 0f)
        {
            var b = new BoneDef { Id = id, Name = name, Group = group, Side = side, Parent = parent, Shape = shape, Head = head, Tail = tail, Width = width, Thick = thick > 0 ? thick : width };
            b.C1 = head + (tail - head) * 0.33f;
            b.C2 = head + (tail - head) * 0.66f;
            s_Bones.Add(b);
            return b;
        }

        static void Join(string name, string parent, string child, JointKind kind, V3? at = null)
        {
            var c = s_Bones.Find(b => b.Id == child);
            s_Joints.Add(new JointDef { Name = name, ParentBone = parent, ChildBone = child, Kind = kind, Position = at ?? c.Head });
        }

        static string Sfx(Side s) => s == Side.Left ? "_l" : s == Side.Right ? "_r" : "";
        static string Kor(Side s) => s == Side.Left ? "왼" : s == Side.Right ? "오른" : "";

        // ── 몸통 뼈대: 머리뼈, 귓속뼈, 목뿔뼈, 척추, 가슴우리 ─────────────────────────────

        // 머리뼈 구 (뇌머리뼈의 바깥면)
        public static readonly V3 CraniumCenter = new V3(0f, 1.49f, -0.012f);
        public const float CraniumRadius = 0.128f;

        static void BuildAxial()
        {
            // 척추: 아래(엉치)부터 위(목)로. 엉치뼈가 뼈대 전체의 뿌리.
            var sac = Add("sacrum", "엉치뼈", "척추", Side.Center, null, BoneShape.Irregular, P(0, 0.86f, -0.045f), P(0, 0.77f, -0.07f), 0.045f, 0.022f);
            Add("coccyx", "꼬리뼈", "척추", Side.Center, "sacrum", BoneShape.Long, P(0, 0.77f, -0.07f), P(0, 0.735f, -0.06f), 0.008f);
            Join("엉치꼬리관절", "sacrum", "coccyx", JointKind.Cartilage);
            _ = sac;

            string prev = "sacrum";
            V3 at = P(0, 0.86f, -0.03f);
            // 허리뼈 5 (앞으로 굽음), 등뼈 12 (뒤로 굽음), 목뼈 7
            var spec = new List<(string id, string name, float h, float z, float w)>();
            for (int i = 5; i >= 1; i--) spec.Add(("l" + i, "허리뼈 " + i + "번", 0.026f, -0.02f, 0.021f));
            for (int i = 12; i >= 1; i--) spec.Add(("t" + i, "등뼈 " + i + "번", 0.0225f, -0.045f + 0.012f * (float)Math.Sin(Math.PI * (12 - i) / 11.0), 0.016f));
            for (int i = 7; i >= 1; i--)
            {
                string nm = i == 1 ? "목뼈 1번 (고리뼈)" : i == 2 ? "목뼈 2번 (중쇠뼈)" : "목뼈 " + i + "번";
                spec.Add(("c" + i, nm, 0.0165f, -0.022f, 0.012f));
            }
            foreach (var v in spec)
            {
                var head = P(0, at.Y, v.z);
                var tail = P(0, at.Y + v.h, v.z);
                Add(v.id, v.name, "척추", Side.Center, prev, BoneShape.Vertebra, head, tail, v.w);
                JointKind k = v.id == "c1" ? JointKind.Cartilage : v.id == "c2" ? JointKind.Cartilage : JointKind.Cartilage;
                string jn = prev == "sacrum" ? "허리엉치 척추사이" : "척추사이 (" + Get(prev).Name + "–" + v.name + ")";
                if (v.id == "c1") { k = JointKind.Pivot; jn = "고리중쇠관절"; }
                Join(jn, prev, v.id, k);
                prev = v.id;
                at = tail;
            }

            // 머리뼈 (뇌머리뼈 8): 뒤통수뼈가 고리뼈 위에 얹히고, 나머지는 봉합으로 이어짐
            var cc = CraniumCenter;
            BoneDef Cranial(string id, string name, Side s, float p0, float p1, float a0, float a1)
            {
                var b = Add(id, name, "머리뼈", s, "occipital", BoneShape.Cranial, cc, cc, CraniumRadius);
                b.PolarMin = p0; b.PolarMax = p1; b.AzMin = a0; b.AzMax = a1;
                return b;
            }
            var occ = Add("occipital", "뒤통수뼈", "머리뼈", Side.Center, "c1", BoneShape.Cranial, P(0, 1.405f, -0.03f), cc, CraniumRadius);
            occ.PolarMin = 60; occ.PolarMax = 150; occ.AzMin = 140; occ.AzMax = 220;
            Join("고리뒤통수관절", "c1", "occipital", JointKind.Condyloid, P(0, 1.405f, -0.022f));
            Cranial("frontal", "이마뼈", Side.Center, 12, 88, -62, 62);
            Join("관상봉합", "occipital", "frontal", JointKind.Suture, P(0, 1.6f, 0.02f));
            foreach (var s in new[] { Side.Left, Side.Right })
            {
                float m = s == Side.Right ? 1f : -1f;
                var par = Cranial("parietal" + Sfx(s), Kor(s) + " 마루뼈", s, 2, 78, s == Side.Right ? 62 : -140, s == Side.Right ? 140 : -62);
                Join(Kor(s) + " 시옷·시상봉합", "occipital", par.Id, JointKind.Suture, P(0.04f * m, 1.61f, -0.03f));
                var tem = Cranial("temporal" + Sfx(s), Kor(s) + " 관자뼈", s, 78, 118, s == Side.Right ? 62 : -140, s == Side.Right ? 140 : -62);
                Join(Kor(s) + " 비늘봉합", "occipital", tem.Id, JointKind.Suture, P(0.12f * m, 1.49f, -0.01f));
            }
            Add("sphenoid", "나비뼈", "머리뼈", Side.Center, "occipital", BoneShape.Irregular, P(-0.06f, 1.44f, 0.02f), P(0.06f, 1.44f, 0.02f), 0.018f, 0.012f);
            Join("나비뒤통수결합", "occipital", "sphenoid", JointKind.Cartilage, P(0, 1.43f, 0.0f));
            Add("ethmoid", "벌집뼈", "머리뼈", Side.Center, "sphenoid", BoneShape.Irregular, P(0, 1.455f, 0.07f), P(0, 1.455f, 0.1f), 0.014f);
            Join("나비벌집봉합", "sphenoid", "ethmoid", JointKind.Suture);

            // 얼굴뼈 14
            Add("vomer", "보습뼈", "머리뼈", Side.Center, "sphenoid", BoneShape.Flat, P(0, 1.445f, 0.07f), P(0, 1.405f, 0.105f), 0.004f, 0.016f);
            Join("나비보습봉합", "sphenoid", "vomer", JointKind.Suture);
            foreach (var s in new[] { Side.Left, Side.Right })
            {
                float m = s == Side.Right ? 1f : -1f;
                string k = Kor(s) + " ";
                Add("maxilla" + Sfx(s), k + "위턱뼈", "머리뼈", s, "frontal", BoneShape.Irregular, P(0.022f * m, 1.43f, 0.1f), P(0.03f * m, 1.385f, 0.11f), 0.026f, 0.022f);
                Join(k + "이마위턱봉합", "frontal", "maxilla" + Sfx(s), JointKind.Suture);
                Add("nasal" + Sfx(s), k + "코뼈", "머리뼈", s, "frontal", BoneShape.Flat, P(0.006f * m, 1.468f, 0.118f), P(0.009f * m, 1.44f, 0.128f), 0.007f, 0.003f);
                Join(k + "이마코봉합", "frontal", "nasal" + Sfx(s), JointKind.Suture);
                Add("lacrimal" + Sfx(s), k + "눈물뼈", "머리뼈", s, "frontal", BoneShape.Flat, P(0.022f * m, 1.462f, 0.1f), P(0.024f * m, 1.448f, 0.104f), 0.006f, 0.002f);
                Join(k + "이마눈물봉합", "frontal", "lacrimal" + Sfx(s), JointKind.Suture);
                Add("zygomatic" + Sfx(s), k + "광대뼈", "머리뼈", s, "maxilla" + Sfx(s), BoneShape.Irregular, P(0.06f * m, 1.44f, 0.085f), P(0.085f * m, 1.43f, 0.04f), 0.016f, 0.01f);
                Join(k + "광대위턱봉합", "maxilla" + Sfx(s), "zygomatic" + Sfx(s), JointKind.Suture);
                Add("palatine" + Sfx(s), k + "입천장뼈", "머리뼈", s, "maxilla" + Sfx(s), BoneShape.Flat, P(0.012f * m, 1.395f, 0.06f), P(0.014f * m, 1.395f, 0.085f), 0.012f, 0.003f);
                Join(k + "입천장위턱봉합", "maxilla" + Sfx(s), "palatine" + Sfx(s), JointKind.Suture);
                Add("concha" + Sfx(s), k + "아래코선반", "머리뼈", s, "maxilla" + Sfx(s), BoneShape.Irregular, P(0.01f * m, 1.418f, 0.075f), P(0.01f * m, 1.418f, 0.105f), 0.005f);
                Join(k + "코선반위턱봉합", "maxilla" + Sfx(s), "concha" + Sfx(s), JointKind.Suture);
            }
            var mand = Add("mandible", "아래턱뼈", "머리뼈", Side.Center, "temporal_r", BoneShape.Curve, P(0.075f, 1.445f, 0.01f), P(-0.075f, 1.445f, 0.01f), 0.011f, 0.008f);
            mand.C1 = P(0.07f, 1.33f, 0.1f);
            mand.C2 = P(-0.07f, 1.33f, 0.1f);
            Join("오른 턱관절", "temporal_r", "mandible", JointKind.Hinge);
            Join("왼 턱관절", "temporal_l", "mandible", JointKind.Hinge, P(-0.075f, 1.445f, 0.01f));

            // 귓속뼈 6 (망치뼈–모루뼈–등자뼈), 관자뼈 속
            foreach (var s in new[] { Side.Left, Side.Right })
            {
                float m = s == Side.Right ? 1f : -1f;
                string k = Kor(s) + " ";
                string t = "temporal" + Sfx(s);
                Add("malleus" + Sfx(s), k + "망치뼈", "귓속뼈", s, t, BoneShape.Long, P(0.1f * m, 1.46f, -0.005f), P(0.1f * m, 1.452f, -0.004f), 0.0016f);
                Join(k + "고막–망치뼈 연결", t, "malleus" + Sfx(s), JointKind.Suture);
                Add("incus" + Sfx(s), k + "모루뼈", "귓속뼈", s, "malleus" + Sfx(s), BoneShape.Long, P(0.096f * m, 1.46f, -0.008f), P(0.095f * m, 1.453f, -0.009f), 0.0016f);
                Join(k + "망치모루관절", "malleus" + Sfx(s), "incus" + Sfx(s), JointKind.Saddle);
                Add("stapes" + Sfx(s), k + "등자뼈", "귓속뼈", s, "incus" + Sfx(s), BoneShape.Short, P(0.092f * m, 1.454f, -0.01f), P(0.09f * m, 1.454f, -0.01f), 0.0014f);
                Join(k + "모루등자관절", "incus" + Sfx(s), "stapes" + Sfx(s), JointKind.Condyloid);
            }

            // 목뿔뼈 (다른 뼈와 관절 없이 근육에 매달림 → 목뼈 3번에 근육 연결로 표시)
            var hy = Add("hyoid", "목뿔뼈", "목뿔뼈", Side.Center, "c3", BoneShape.Curve, P(0.022f, 1.36f, 0.025f), P(-0.022f, 1.36f, 0.025f), 0.004f);
            hy.C1 = P(0.018f, 1.36f, 0.052f); hy.C2 = P(-0.018f, 1.36f, 0.052f);
            Join("목뿔뼈 (근육으로 매달림)", "c3", "hyoid", JointKind.Cartilage, P(0, 1.36f, 0.03f));

            // 가슴우리: 복장뼈 1 + 갈비뼈 24
            Add("sternum", "복장뼈", "가슴우리", Side.Center, "t1", BoneShape.Flat, P(0, 1.255f, 0.082f), P(0, 1.07f, 0.098f), 0.018f, 0.007f);
            Join("복장뼈 (갈비연골로 이어짐)", "t1", "sternum", JointKind.Cartilage, P(0, 1.25f, 0.06f));
            foreach (var s in new[] { Side.Left, Side.Right })
            {
                float m = s == Side.Right ? 1f : -1f;
                for (int i = 1; i <= 12; i++)
                {
                    var v = Get("t" + i);
                    float y = v.Head.Y + 0.008f;
                    float rx = 0.055f + 0.075f * (float)Math.Sin(Math.PI * Math.Min(i + 1, 11) / 12.0);
                    string id = "rib" + i + Sfx(s);
                    string nm = Kor(s) + " 갈비뼈 " + i + "번" + (i <= 7 ? "" : i <= 10 ? " (거짓갈비)" : " (뜬갈비)");
                    V3 head = P(0.012f * m, y, v.Head.Z - 0.01f);
                    V3 tail;
                    if (i <= 7) tail = P(0.022f * m, 1.24f - (i - 1) * 0.024f, 0.088f);           // 복장뼈에 닿음
                    else if (i <= 10) tail = P((0.035f + (i - 7) * 0.015f) * m, 1.07f - (i - 8) * 0.025f, 0.085f); // 위 갈비연골에 닿음
                    else tail = P(rx * 0.95f * m, y - 0.07f, 0.025f);                              // 떠 있음
                    var r = Add(id, nm, "가슴우리", s, "t" + i, BoneShape.Curve, head, tail, 0.006f, 0.004f);
                    r.C1 = P(rx * 0.8f * m, y + 0.004f, v.Head.Z - 0.05f);
                    r.C2 = P(rx * 1.08f * m, y - 0.05f, 0.05f);
                    Join(Kor(s) + " 갈비척추관절 " + i, "t" + i, id, JointKind.Plane);
                    if (i <= 7) s_Joints.Add(new JointDef { Name = Kor(s) + " 복장갈비관절 " + i, ParentBone = "sternum", ChildBone = id, Kind = i == 1 ? JointKind.Cartilage : JointKind.Plane, Position = tail });
                    else if (i <= 10) s_Joints.Add(new JointDef { Name = Kor(s) + " 갈비연골 연결 " + i, ParentBone = "rib" + (i - 1) + Sfx(s), ChildBone = id, Kind = JointKind.Cartilage, Position = tail });
                }
            }
        }

        // ── 팔다리 뼈대 ─────────────────────────────

        static readonly float[] FingerZ = { 0.036f, 0.021f, 0.007f, -0.007f, -0.021f };
        static readonly float[] FingerLen = { 1f, 0.95f, 1.05f, 0.97f, 0.8f };
        static readonly string[] FingerName = { "엄지", "검지", "중지", "약지", "소지" };
        static readonly string[] ToeName = { "엄지발가락", "둘째 발가락", "셋째 발가락", "넷째 발가락", "새끼발가락" };

        static void BuildLimbs(Side s)
        {
            float m = s == Side.Right ? 1f : -1f;
            string x = Sfx(s), k = Kor(s) + " ";
            V3 M(float px, float py, float pz) => P(px * m, py, pz);

            // 어깨: 빗장뼈, 어깨뼈
            var cl = Add("clavicle" + x, k + "빗장뼈", "어깨", s, "sternum", BoneShape.Curve, M(0.016f, 1.258f, 0.08f), M(0.165f, 1.272f, -0.005f), 0.0065f);
            cl.C1 = M(0.06f, 1.262f, 0.09f); cl.C2 = M(0.12f, 1.27f, 0.02f);
            Join(k + "복장빗장관절", "sternum", cl.Id, JointKind.Saddle);
            var sc = Add("scapula" + x, k + "어깨뼈", "어깨", s, cl.Id, BoneShape.Flat, M(0.165f, 1.27f, -0.02f), M(0.075f, 1.12f, -0.075f), 0.05f, 0.008f);
            Join(k + "봉우리빗장관절", cl.Id, sc.Id, JointKind.Plane);

            // 팔: 위팔뼈, 노뼈(엄지 쪽), 자뼈(새끼 쪽)
            var hu = Add("humerus" + x, k + "위팔뼈", "팔", s, sc.Id, BoneShape.Long, M(0.19f, 1.25f, 0f), M(0.19f, 1.065f, 0f), 0.012f);
            Join(k + "어깨관절", sc.Id, hu.Id, JointKind.Ball);
            var ul = Add("ulna" + x, k + "자뼈", "팔", s, hu.Id, BoneShape.Long, M(0.19f, 1.065f, -0.011f), M(0.19f, 0.872f, -0.013f), 0.0075f);
            Join(k + "팔꿈치관절 (위팔자)", hu.Id, ul.Id, JointKind.Hinge);
            var ra = Add("radius" + x, k + "노뼈", "팔", s, hu.Id, BoneShape.Long, M(0.19f, 1.06f, 0.01f), M(0.19f, 0.874f, 0.013f), 0.0075f);
            Join(k + "팔꿈치관절 (위팔노)", hu.Id, ra.Id, JointKind.Pivot);
            s_Joints.Add(new JointDef { Name = k + "아래노자관절", ParentBone = ul.Id, ChildBone = ra.Id, Kind = JointKind.Pivot, Position = M(0.19f, 0.875f, 0f) });

            // 손목뼈 8: 몸쪽 줄 (손배, 반달, 세모, 콩알), 먼쪽 줄 (큰마름, 작은마름, 알머리, 갈고리)
            float wy = 0.866f, wy2 = 0.852f;
            var carpals = new (string id, string name, float y, float z, string parent)[]
            {
                ("scaphoid", "손배뼈", wy, 0.014f, ra.Id), ("lunate", "반달뼈", wy, 0.002f, ra.Id), ("triquetrum", "세모뼈", wy, -0.01f, ul.Id), ("pisiform", "콩알뼈", wy + 0.002f, -0.017f, "triquetrum"),
                ("trapezium", "큰마름뼈", wy2, 0.022f, "scaphoid"), ("trapezoid", "작은마름뼈", wy2, 0.011f, "scaphoid"), ("capitate", "알머리뼈", wy2, 0f, "lunate"), ("hamate", "갈고리뼈", wy2, -0.013f, "triquetrum"),
            };
            foreach (var c in carpals)
            {
                string pid = c.parent.EndsWith(x) ? c.parent : c.parent + x;
                var b = Add(c.id + x, k + c.name, "손", s, pid, c.id == "pisiform" ? BoneShape.Sesamoid : BoneShape.Short, M(0.19f, c.y, c.z), M(0.19f, c.y - 0.009f, c.z), 0.0055f);
                bool wrist = c.parent == ra.Id || c.parent == ul.Id;
                Join(wrist ? k + "손목관절 (" + c.name + ")" : k + "손목뼈사이관절 (" + c.name + ")", pid, b.Id, wrist ? JointKind.Condyloid : JointKind.Plane);
            }
            // 손허리뼈 5 + 손가락뼈 14
            string[] baseOf = { "trapezium", "trapezoid", "capitate", "hamate", "hamate" };
            float knY = 0.816f;
            for (int f = 0; f < 5; f++)
            {
                float z = FingerZ[f], L = FingerLen[f];
                V3 mh = f == 0 ? M(0.19f - 0.004f, 0.846f, 0.026f) : M(0.19f, 0.846f, z * 0.8f);
                V3 mt = f == 0 ? M(0.19f - 0.006f, 0.826f, 0.038f) : M(0.19f, knY, z);
                var mc = Add("metacarpal" + (f + 1) + x, k + FingerName[f] + " 손허리뼈", "손", s, baseOf[f] + x, BoneShape.Long, mh, mt, 0.0045f);
                Join(k + FingerName[f] + " 손목손허리관절", baseOf[f] + x, mc.Id, f == 0 ? JointKind.Saddle : JointKind.Plane);
                string[] segs = f == 0 ? new[] { "첫마디뼈", "끝마디뼈" } : new[] { "첫마디뼈", "중간마디뼈", "끝마디뼈" };
                float[] lens = f == 0 ? new[] { 0.018f, 0.014f } : new[] { 0.021f * L, 0.0145f * L, 0.012f * L };
                string parent = mc.Id;
                V3 at = mt;
                V3 dir = f == 0 ? new V3(0, -0.7f, 0.7f) : new V3(0, -1f, 0);
                for (int i = 0; i < segs.Length; i++)
                {
                    var tail = at + dir * lens[i];
                    var ph = Add("phalanx" + (f + 1) + "_" + (i + 1) + x, k + FingerName[f] + " " + segs[i], "손", s, parent, BoneShape.Long, at, tail, 0.0038f - i * 0.0004f);
                    Join(i == 0 ? k + FingerName[f] + " 손허리손가락관절" : k + FingerName[f] + " 손가락뼈사이관절 " + i, parent, ph.Id, i == 0 ? JointKind.Condyloid : JointKind.Hinge);
                    parent = ph.Id;
                    at = tail;
                }
            }

            // 골반: 볼기뼈 (엉덩뼈·궁둥뼈·두덩뼈가 붙은 한 뼈)
            var hip = Add("hipbone" + x, k + "볼기뼈", "골반", s, "sacrum", BoneShape.Irregular, M(0.06f, 0.85f, -0.035f), M(0.085f, 0.78f, 0.01f), 0.05f, 0.016f);
            Join(k + "엉치엉덩관절", "sacrum", hip.Id, JointKind.Plane);
            if (s == Side.Right)
                s_Joints.Add(new JointDef { Name = "두덩결합", ParentBone = "hipbone_l", ChildBone = "hipbone_r", Kind = JointKind.Cartilage, Position = P(0, 0.765f, 0.055f) });

            // 다리: 넙다리뼈, 무릎뼈, 정강뼈(안쪽), 종아리뼈(바깥쪽)
            var fe = Add("femur" + x, k + "넙다리뼈", "다리", s, hip.Id, BoneShape.Long, M(0.09f, 0.78f, 0f), M(0.082f, 0.405f, 0f), 0.014f);
            Join(k + "엉덩관절", hip.Id, fe.Id, JointKind.Ball);
            var pa = Add("patella" + x, k + "무릎뼈", "다리", s, fe.Id, BoneShape.Sesamoid, M(0.082f, 0.418f, 0.035f), M(0.082f, 0.392f, 0.037f), 0.014f, 0.007f);
            Join(k + "무릎넙다리관절", fe.Id, pa.Id, JointKind.Plane);
            var ti = Add("tibia" + x, k + "정강뼈", "다리", s, fe.Id, BoneShape.Long, M(0.078f, 0.397f, 0.004f), M(0.078f, 0.058f, 0f), 0.011f);
            Join(k + "무릎관절", fe.Id, ti.Id, JointKind.Hinge);
            var fi = Add("fibula" + x, k + "종아리뼈", "다리", s, ti.Id, BoneShape.Long, M(0.1f, 0.385f, -0.01f), M(0.1f, 0.05f, -0.008f), 0.006f);
            Join(k + "정강종아리관절", ti.Id, fi.Id, JointKind.Plane);

            // 발목뼈 7
            float ay = 0.04f;
            var tarsals = new (string id, string name, float x0, float y, float z, string parent, float w)[]
            {
                ("talus", "목말뼈", 0.08f, ay, 0f, ti.Id, 0.013f), ("calcaneus", "발꿈치뼈", 0.082f, ay - 0.018f, -0.03f, "talus", 0.016f),
                ("navicular", "발배뼈", 0.074f, ay - 0.004f, 0.025f, "talus", 0.009f), ("cuboid", "입방뼈", 0.095f, ay - 0.015f, 0.03f, "calcaneus", 0.009f),
                ("cuneiform1", "안쪽쐐기뼈", 0.066f, ay - 0.008f, 0.045f, "navicular", 0.007f), ("cuneiform2", "중간쐐기뼈", 0.076f, ay - 0.006f, 0.045f, "navicular", 0.0065f),
                ("cuneiform3", "가쪽쐐기뼈", 0.085f, ay - 0.008f, 0.045f, "navicular", 0.0065f),
            };
            foreach (var t in tarsals)
            {
                string pid = t.parent.EndsWith(x) ? t.parent : t.parent + x;
                var b = Add(t.id + x, k + t.name, "발", s, pid, BoneShape.Short, M(t.x0, t.y, t.z), M(t.x0, t.y - 0.004f, t.z + 0.014f), t.w);
                Join(t.id == "talus" ? k + "발목관절" : k + "발목뼈사이관절 (" + t.name + ")", pid, b.Id, t.id == "talus" ? JointKind.Hinge : JointKind.Plane);
            }
            // 발허리뼈 5 + 발가락뼈 14
            string[] footBase = { "cuneiform1", "cuneiform2", "cuneiform3", "cuboid", "cuboid" };
            for (int f = 0; f < 5; f++)
            {
                float fx = 0.066f + f * 0.0095f;
                var mt = Add("metatarsal" + (f + 1) + x, k + ToeName[f] + " 발허리뼈", "발", s, footBase[f] + x, BoneShape.Long, M(fx, ay - 0.01f, 0.055f), M(fx + f * 0.002f, 0.012f, 0.1f - f * 0.006f), f == 0 ? 0.0055f : 0.0042f);
                Join(k + ToeName[f] + " 발목발허리관절", footBase[f] + x, mt.Id, JointKind.Plane);
                string[] segs = f == 0 ? new[] { "첫마디뼈", "끝마디뼈" } : new[] { "첫마디뼈", "중간마디뼈", "끝마디뼈" };
                float[] lens = f == 0 ? new[] { 0.014f, 0.011f } : new[] { 0.01f, 0.006f, 0.005f };
                string parent = mt.Id;
                V3 at = mt.Tail;
                for (int i = 0; i < segs.Length; i++)
                {
                    var tail = at + new V3(0, -0.0015f, 1f) * lens[i];
                    var ph = Add("toe" + (f + 1) + "_" + (i + 1) + x, k + ToeName[f] + " " + segs[i], "발", s, parent, BoneShape.Long, at, tail, (f == 0 ? 0.0045f : 0.0032f) - i * 0.0004f);
                    Join(i == 0 ? k + ToeName[f] + " 발허리발가락관절" : k + ToeName[f] + " 발가락뼈사이관절 " + i, parent, ph.Id, i == 0 ? JointKind.Condyloid : JointKind.Hinge);
                    parent = ph.Id;
                    at = tail;
                }
            }
        }
    }
}
