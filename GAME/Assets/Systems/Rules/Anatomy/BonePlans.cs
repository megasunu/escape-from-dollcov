using System;
using System.Collections.Generic;

namespace Dollcov.Core.Anatomy
{
    /// <summary>조각 모양.</summary>
    public enum PieceKind
    {
        /// <summary>타원체 (A 중심, R 반지름 x·y·z)</summary>
        Ellipsoid,
        /// <summary>관 (A→B, 반지름 R0→R1, 앞뒤 납작함 Flat)</summary>
        Tube,
        /// <summary>고리 (A 중심, 축 Axis, 큰 반지름 R0, 굵기 R1)</summary>
        Torus,
        /// <summary>삼각 판 (A·B·C 세 점, 두께 R0)</summary>
        Plate,
        /// <summary>곡선 가닥 (A, C1, C2, B, 폭 R0, 두께 R1)</summary>
        Strand,
        /// <summary>뼈 자체 곡선의 한 구간 (T0~T1, 폭 R0, 두께 R1)</summary>
        CurveSpan,
        /// <summary>머리뼈 구 조각 (극각 PolarMin~Max, 방위각 AzMin~Max)</summary>
        Patch,
        /// <summary>모양 없이 이웃 조각이 만들어 내는 표지 (구멍, 패임 등)</summary>
        Formed,
    }

    /// <summary>조각 색.</summary>
    public enum PieceTone { Bone, Dark, Cartilage, Tooth }

    /// <summary>
    /// 조각의 좌표계.
    ///   Bone : 원점 = 뼈 시작점, y = 뼈 방향(끝점이 1), x = 몸 바깥쪽, z = 앞쪽. 길이 단위 = 뼈 길이.
    ///   World: 원점 = 뼈 시작점, y = 위, x = 몸 바깥쪽(왼쪽 뼈는 거울), z = 앞쪽. 단위 = 미터.
    /// </summary>
    public enum PieceFrame { Bone, World }

    /// <summary>뼈를 이루는 조각 하나. Landmarks 는 이 조각이 나타내는 해부 표지 이름(여럿이면 | 로 나눔).</summary>
    public sealed class Piece
    {
        public string Landmarks;
        public PieceKind Kind;
        public PieceTone Tone;
        public V3 A, B, C, C1, C2, R;
        public float R0, R1, Flat = 1f, T0, T1;
        public int Axis = 1;
        public float PolarMin, PolarMax, AzMin, AzMax;

        public IEnumerable<string> Names
        {
            get { foreach (var s in (Landmarks ?? "").Split('|')) if (s.Trim().Length > 0) yield return s.Trim(); }
        }
    }

    /// <summary>뼈 하나의 조각 계획과 기준 표지 목록.</summary>
    public sealed class BonePlan
    {
        public string BoneId;
        public PieceFrame Frame;
        public readonly List<Piece> Pieces = new List<Piece>();
        /// <summary>해부학에서 이 뼈를 알아보게 하는 기준 표지들.</summary>
        public string[] Reference = new string[0];

        /// <summary>기준 표지 중 조각으로 만든 것의 수.</summary>
        public int Covered
        {
            get
            {
                var have = new HashSet<string>();
                foreach (var p in Pieces) foreach (var n in p.Names) have.Add(n);
                int c = 0;
                foreach (var r in Reference) if (have.Contains(r)) c++;
                return c;
            }
        }

        public float Score => Reference.Length == 0 ? 1f : Covered / (float)Reference.Length;

        public IEnumerable<string> Missing
        {
            get
            {
                var have = new HashSet<string>();
                foreach (var p in Pieces) foreach (var n in p.Names) have.Add(n);
                foreach (var r in Reference) if (!have.Contains(r)) yield return r;
            }
        }
    }

    /// <summary>
    /// 206개 뼈마다 조각 계획을 만든다. 닮음 점수 = 해부 표지 갖춤 비율 (실제 뼈 모형 스캔과의 비교가 아니다).
    /// 그리는 쪽: Systems/Actors/SkeletonView (조각을 고해상도 곡면으로 만든다).
    /// </summary>
    public static class BonePlans
    {
        static Dictionary<string, BonePlan> s_Plans;

        public static BonePlan Get(string boneId)
        {
            Ensure();
            return s_Plans.TryGetValue(boneId, out var p) ? p : null;
        }

        public static float AverageScore
        {
            get
            {
                Ensure();
                float sum = 0;
                foreach (var p in s_Plans.Values) sum += p.Score;
                return sum / Math.Max(1, s_Plans.Count);
            }
        }

        public static int Count { get { Ensure(); return s_Plans.Count; } }

        static void Ensure()
        {
            if (s_Plans != null) return;
            s_Plans = new Dictionary<string, BonePlan>();
            foreach (var b in HumanSkeleton.Bones) s_Plans[b.Id] = Make(b);
        }

        // ── 조각 만들기 도우미 ─────────────────────────────

        static V3 P(float x, float y, float z) => new V3(x, y, z);

        static Piece E(string lm, float x, float y, float z, float rx, float ry, float rz, PieceTone t = PieceTone.Bone)
            => new Piece { Landmarks = lm, Kind = PieceKind.Ellipsoid, A = P(x, y, z), R = P(rx, ry, rz), Tone = t };

        static Piece T(string lm, float ax, float ay, float az, float bx, float by, float bz, float r0, float r1, float flat = 1f, PieceTone t = PieceTone.Bone)
            => new Piece { Landmarks = lm, Kind = PieceKind.Tube, A = P(ax, ay, az), B = P(bx, by, bz), R0 = r0, R1 = r1, Flat = flat, Tone = t };

        static Piece Ring(string lm, float x, float y, float z, int axis, float big, float thick, PieceTone t = PieceTone.Bone)
            => new Piece { Landmarks = lm, Kind = PieceKind.Torus, A = P(x, y, z), Axis = axis, R0 = big, R1 = thick, Tone = t };

        static Piece Pl(string lm, V3 a, V3 b, V3 c, float thick, PieceTone t = PieceTone.Bone)
            => new Piece { Landmarks = lm, Kind = PieceKind.Plate, A = a, B = b, C = c, R0 = thick, Tone = t };

        static Piece S(string lm, V3 a, V3 c1, V3 c2, V3 b, float w, float th, PieceTone t = PieceTone.Bone)
            => new Piece { Landmarks = lm, Kind = PieceKind.Strand, A = a, C1 = c1, C2 = c2, B = b, R0 = w, R1 = th, Tone = t };

        static Piece Span(string lm, float t0, float t1, float w, float th, PieceTone t = PieceTone.Bone)
            => new Piece { Landmarks = lm, Kind = PieceKind.CurveSpan, T0 = t0, T1 = t1, R0 = w, R1 = th, Tone = t };

        static Piece Patch(string lm, float p0, float p1, float a0, float a1)
            => new Piece { Landmarks = lm, Kind = PieceKind.Patch, PolarMin = p0, PolarMax = p1, AzMin = a0, AzMax = a1 };

        static Piece F(string lm) => new Piece { Landmarks = lm, Kind = PieceKind.Formed };

        /// <summary>World 좌표계 조각을 절대 위치로 적고 싶을 때: 절대 위치 - 뼈 시작점 (오른쪽 기준, 왼쪽은 거울).</summary>
        static V3 Rel(BoneDef b, float x, float y, float z)
        {
            var h = b.Head;
            float hx = b.Side == Side.Left ? -h.X : h.X;
            return P(x - hx, y - h.Y, z - h.Z);
        }

        static BonePlan Plan(BoneDef b, PieceFrame f, string[] reference, params Piece[] pieces)
        {
            var p = new BonePlan { BoneId = b.Id, Frame = f, Reference = reference };
            p.Pieces.AddRange(pieces);
            return p;
        }

        static string Type(string id)
        {
            string t = id.EndsWith("_l") || id.EndsWith("_r") ? id.Substring(0, id.Length - 2) : id;
            return t;
        }

        // ── 뼈별 계획 ─────────────────────────────

        static BonePlan Make(BoneDef b)
        {
            string t = Type(b.Id);
            if (t.StartsWith("phalanx") || t.StartsWith("toe")) return Phalanx(b, t);
            if (t.StartsWith("metacarpal") || t.StartsWith("metatarsal")) return Metabone(b, t.StartsWith("metacarpal") ? "손허리뼈" : "발허리뼈");
            if (t.StartsWith("rib")) return Rib(b, int.Parse(t.Substring(3)));
            if (b.Shape == BoneShape.Vertebra) return Vertebra(b);
            switch (t)
            {
                case "femur": return Femur(b);
                case "humerus": return Humerus(b);
                case "radius": return Radius(b);
                case "ulna": return Ulna(b);
                case "tibia": return Tibia(b);
                case "fibula": return Fibula(b);
                case "patella": return Patella(b);
                case "clavicle": return Clavicle(b);
                case "scapula": return Scapula(b);
                case "sternum": return Sternum(b);
                case "sacrum": return Sacrum(b);
                case "coccyx": return Coccyx(b);
                case "hipbone": return HipBone(b);
                case "mandible": return Mandible(b);
                case "hyoid": return Hyoid(b);
                case "malleus": case "incus": case "stapes": return Ossicle(b, t);
            }
            if (b.Group == "손" || b.Group == "발") return SmallBone(b, t);
            return Skull(b, t);
        }

        // 넙다리뼈
        static BonePlan Femur(BoneDef b) => Plan(b, PieceFrame.Bone,
            new[] { "넙다리뼈 머리", "넙다리뼈머리오목", "넙다리뼈 목", "큰돌기", "작은돌기", "돌기사이선", "넙다리뼈 몸통", "거친선", "안쪽 관절융기", "가쪽 관절융기", "관절융기사이오목", "무릎면", "안쪽 위관절융기", "가쪽 위관절융기", "오금면", "큰돌기오목", "볼기근거친면" },
            E("넙다리뼈 머리", 0, 0, 0, 0.056f, 0.056f, 0.056f),
            E("넙다리뼈머리오목", -0.05f, 0.005f, 0.005f, 0.01f, 0.01f, 0.01f, PieceTone.Dark),
            T("넙다리뼈 목", 0.0f, 0.0f, 0f, 0.105f, 0.075f, -0.005f, 0.032f, 0.038f),
            E("큰돌기", 0.135f, 0.06f, -0.012f, 0.038f, 0.058f, 0.04f),
            E("작은돌기", 0.055f, 0.135f, -0.03f, 0.02f, 0.026f, 0.02f),
            T("돌기사이선", 0.12f, 0.07f, 0.02f, 0.06f, 0.13f, 0.025f, 0.008f, 0.008f),
            S("넙다리뼈 몸통", P(0.11f, 0.08f, 0), P(0.09f, 0.35f, 0.018f), P(0.05f, 0.66f, 0.016f), P(0.022f, 0.87f, 0), 0.068f, 0.064f),
            T("거친선", 0.085f, 0.28f, -0.03f, 0.05f, 0.72f, -0.03f, 0.009f, 0.007f),
            E("안쪽 관절융기", -0.032f, 0.955f, -0.012f, 0.036f, 0.048f, 0.058f),
            E("가쪽 관절융기", 0.07f, 0.955f, -0.012f, 0.036f, 0.048f, 0.058f),
            E("관절융기사이오목", 0.019f, 0.975f, -0.045f, 0.016f, 0.02f, 0.016f, PieceTone.Dark),
            E("무릎면", 0.02f, 0.925f, 0.035f, 0.042f, 0.032f, 0.018f),
            E("안쪽 위관절융기", -0.055f, 0.925f, -0.005f, 0.018f, 0.022f, 0.022f),
            E("가쪽 위관절융기", 0.095f, 0.925f, -0.005f, 0.016f, 0.02f, 0.02f));

        // 위팔뼈
        static BonePlan Humerus(BoneDef b) => Plan(b, PieceFrame.Bone,
            new[] { "위팔뼈 머리", "해부목", "큰결절", "작은결절", "결절사이고랑", "외과목", "위팔뼈 몸통", "세모근거친면", "안쪽 위관절융기", "가쪽 위관절융기", "위팔뼈 도르래", "위팔뼈 작은머리", "팔꿈치오목", "갈고리오목", "노오목", "노신경고랑" },
            E("위팔뼈 머리", -0.02f, 0, 0, 0.075f, 0.075f, 0.075f),
            Ring("해부목", 0.01f, 0.045f, 0f, 1, 0.058f, 0.012f),
            E("큰결절", 0.07f, 0.055f, 0.012f, 0.042f, 0.055f, 0.042f),
            E("작은결절", 0.018f, 0.06f, 0.062f, 0.024f, 0.034f, 0.024f),
            T("결절사이고랑", 0.052f, 0.04f, 0.058f, 0.04f, 0.2f, 0.045f, 0.009f, 0.008f, 1f, PieceTone.Dark),
            T("외과목", 0.02f, 0.08f, 0.005f, 0.02f, 0.16f, 0.005f, 0.05f, 0.045f),
            S("위팔뼈 몸통", P(0.02f, 0.1f, 0.005f), P(0.025f, 0.38f, 0), P(0.015f, 0.68f, 0), P(0, 0.87f, -0.005f), 0.09f, 0.082f),
            E("세모근거친면", 0.058f, 0.4f, 0.012f, 0.016f, 0.065f, 0.018f),
            E("안쪽 위관절융기", -0.115f, 0.945f, -0.012f, 0.042f, 0.034f, 0.03f),
            E("가쪽 위관절융기", 0.09f, 0.935f, 0f, 0.03f, 0.03f, 0.026f),
            E("위팔뼈 도르래", -0.035f, 0.99f, 0.005f, 0.048f, 0.036f, 0.042f),
            E("위팔뼈 작은머리", 0.045f, 0.985f, 0.02f, 0.034f, 0.034f, 0.034f),
            E("팔꿈치오목", 0f, 0.915f, -0.042f, 0.036f, 0.042f, 0.01f, PieceTone.Dark),
            E("갈고리오목", -0.02f, 0.93f, 0.045f, 0.022f, 0.026f, 0.008f, PieceTone.Dark));

        // 노뼈
        static BonePlan Radius(BoneDef b) => Plan(b, PieceFrame.Bone,
            new[] { "노뼈 머리", "노뼈 목", "노뼈거친면", "노뼈 몸통", "뼈사이모서리", "노뼈 먼쪽끝", "노뼈 붓돌기", "자뼈패임", "등쪽결절" },
            E("노뼈 머리", 0, 0.02f, 0, 0.052f, 0.03f, 0.052f),
            T("노뼈 목", 0, 0.04f, 0, 0, 0.1f, 0, 0.028f, 0.03f),
            E("노뼈거친면", -0.032f, 0.135f, 0.005f, 0.02f, 0.034f, 0.02f),
            S("노뼈 몸통", P(0, 0.1f, 0), P(0.02f, 0.4f, 0), P(0.032f, 0.7f, 0), P(0.02f, 0.92f, 0), 0.07f, 0.054f),
            T("뼈사이모서리", -0.02f, 0.2f, 0f, -0.01f, 0.85f, 0f, 0.007f, 0.006f),
            E("노뼈 먼쪽끝", 0.012f, 0.96f, 0, 0.09f, 0.042f, 0.062f),
            E("노뼈 붓돌기", 0.09f, 1.0f, 0, 0.02f, 0.035f, 0.02f),
            E("자뼈패임", -0.075f, 0.965f, 0, 0.018f, 0.022f, 0.02f, PieceTone.Dark),
            E("등쪽결절", 0.01f, 0.945f, -0.055f, 0.014f, 0.022f, 0.012f));

        // 자뼈
        static BonePlan Ulna(BoneDef b) => Plan(b, PieceFrame.Bone,
            new[] { "팔꿈치머리", "도르래패임", "갈고리돌기", "노뼈패임", "자뼈거친면", "자뼈 몸통", "자뼈 머리", "자뼈 붓돌기" },
            E("팔꿈치머리", 0, -0.045f, -0.04f, 0.045f, 0.07f, 0.042f),
            E("도르래패임", 0, 0.0f, 0.022f, 0.036f, 0.05f, 0.02f, PieceTone.Dark),
            E("갈고리돌기", 0, 0.05f, 0.042f, 0.03f, 0.026f, 0.032f),
            E("노뼈패임", 0.042f, 0.05f, 0.022f, 0.014f, 0.02f, 0.016f, PieceTone.Dark),
            E("자뼈거친면", 0, 0.1f, 0.04f, 0.015f, 0.032f, 0.012f),
            S("자뼈 몸통", P(0, 0.05f, 0), P(0, 0.4f, 0), P(-0.01f, 0.7f, 0), P(0, 0.93f, 0), 0.062f, 0.05f),
            E("자뼈 머리", 0, 0.965f, 0, 0.034f, 0.03f, 0.034f),
            E("자뼈 붓돌기", -0.03f, 1.0f, -0.02f, 0.012f, 0.036f, 0.012f));

        // 정강뼈
        static BonePlan Tibia(BoneDef b) => Plan(b, PieceFrame.Bone,
            new[] { "정강뼈 안쪽 관절융기", "정강뼈 가쪽 관절융기", "융기사이융기", "정강뼈거친면", "정강뼈 몸통", "앞모서리", "가자미근선", "안쪽복사", "아래관절면", "종아리패임", "영양구멍" },
            E("정강뼈 안쪽 관절융기", -0.065f, 0.025f, 0f, 0.075f, 0.036f, 0.072f),
            E("정강뼈 가쪽 관절융기", 0.065f, 0.025f, -0.005f, 0.068f, 0.036f, 0.066f),
            E("융기사이융기", 0, 0.0f, 0, 0.016f, 0.022f, 0.016f),
            E("정강뼈거친면", 0, 0.1f, 0.062f, 0.03f, 0.042f, 0.02f),
            S("정강뼈 몸통", P(0, 0.07f, 0), P(0, 0.4f, 0.006f), P(0, 0.7f, 0), P(0, 0.93f, 0), 0.072f, 0.066f),
            T("앞모서리", 0, 0.15f, 0.042f, 0, 0.82f, 0.032f, 0.009f, 0.006f),
            T("가자미근선", 0.03f, 0.2f, -0.035f, -0.03f, 0.38f, -0.035f, 0.006f, 0.005f),
            E("안쪽복사", -0.048f, 1.0f, 0, 0.026f, 0.05f, 0.03f),
            E("아래관절면", 0, 0.98f, 0, 0.052f, 0.026f, 0.046f),
            E("종아리패임", 0.052f, 0.955f, 0, 0.012f, 0.03f, 0.016f, PieceTone.Dark));

        // 종아리뼈
        static BonePlan Fibula(BoneDef b) => Plan(b, PieceFrame.Bone,
            new[] { "종아리뼈 머리", "종아리뼈 머리끝", "종아리뼈 목", "종아리뼈 몸통", "가쪽복사", "복사오목" },
            E("종아리뼈 머리", 0, 0, 0, 0.05f, 0.05f, 0.05f),
            E("종아리뼈 머리끝", 0.005f, -0.045f, -0.01f, 0.016f, 0.022f, 0.016f),
            T("종아리뼈 목", 0, 0.04f, 0, 0, 0.08f, 0, 0.026f, 0.022f),
            S("종아리뼈 몸통", P(0, 0.06f, 0), P(0.006f, 0.4f, 0), P(0, 0.7f, 0), P(0, 0.9f, 0), 0.036f, 0.03f),
            E("가쪽복사", 0.02f, 0.98f, -0.01f, 0.036f, 0.07f, 0.032f),
            E("복사오목", 0, 0.99f, -0.034f, 0.012f, 0.02f, 0.01f, PieceTone.Dark));

        static BonePlan Patella(BoneDef b) => Plan(b, PieceFrame.Bone,
            new[] { "무릎뼈 바닥", "무릎뼈 꼭지", "무릎뼈 앞면", "무릎뼈 관절면" },
            E("무릎뼈 바닥", 0, 0.2f, 0, 0.55f, 0.32f, 0.22f),
            E("무릎뼈 앞면", 0, 0.5f, 0.08f, 0.5f, 0.5f, 0.17f),
            E("무릎뼈 꼭지", 0, 0.88f, 0.02f, 0.24f, 0.24f, 0.15f),
            E("무릎뼈 관절면", 0, 0.48f, -0.14f, 0.46f, 0.42f, 0.1f, PieceTone.Cartilage));

        static BonePlan Clavicle(BoneDef b) => Plan(b, PieceFrame.Bone,
            new[] { "복장끝", "빗장뼈 몸통", "봉우리끝", "원뿔결절", "마름인대선", "빗장밑고랑" },
            E("복장끝", 0, 0, 0, 0.065f, 0.065f, 0.06f),
            Span("빗장뼈 몸통", 0f, 1f, 0.014f, 0.011f),
            E("봉우리끝", 0, 1.0f, 0, 0.085f, 0.045f, 0.032f),
            E("원뿔결절", 0, 0.82f, -0.05f, 0.03f, 0.035f, 0.025f),
            T("마름인대선", 0, 0.66f, -0.045f, 0, 0.82f, -0.045f, 0.012f, 0.01f),
            T("빗장밑고랑", 0, 0.35f, -0.02f, 0, 0.65f, -0.02f, 0.008f, 0.008f, 1f, PieceTone.Dark));

        static BonePlan Rib(BoneDef b, int n)
        {
            bool floating = n >= 11;
            var p = Plan(b, PieceFrame.Bone,
                new[] { "갈비뼈 머리", "갈비뼈 목", "갈비뼈결절", "갈비뼈각", "갈비뼈 몸통", "갈비뼈고랑", "갈비연골" },
                E("갈비뼈 머리", 0, 0, 0, 0.03f, 0.03f, 0.03f),
                Span("갈비뼈 목", 0f, 0.1f, 0.008f, 0.007f),
                Span("갈비뼈 몸통|갈비뼈각", 0.08f, floating ? 1f : 0.86f, 0.014f, 0.0055f),
                Span("갈비연골", floating ? 0.93f : 0.84f, 1f, 0.011f, 0.007f, PieceTone.Cartilage),
                Span("갈비뼈고랑", 0.2f, 0.75f, 0.003f, 0.0062f, PieceTone.Dark));
            // 결절은 곡선 0.1 지점 뒤쪽
            p.Pieces.Add(new Piece { Landmarks = "갈비뼈결절", Kind = PieceKind.CurveSpan, T0 = 0.09f, T1 = 0.14f, R0 = 0.016f, R1 = 0.012f });
            return p;
        }

        static BonePlan Sternum(BoneDef b) => Plan(b, PieceFrame.World,
            new[] { "복장뼈자루", "목아래패임", "빗장패임", "복장뼈각", "복장뼈 몸통", "칼돌기", "갈비패임" },
            E("복장뼈자루", 0, -0.024f, 0.002f, 0.028f, 0.024f, 0.008f),
            E("목아래패임", 0, 0.0f, 0.004f, 0.009f, 0.006f, 0.008f, PieceTone.Dark),
            E("빗장패임", 0.022f, -0.006f, 0.003f, 0.008f, 0.007f, 0.007f, PieceTone.Dark),
            T("복장뼈각", -0.02f, -0.048f, 0.006f, 0.02f, -0.048f, 0.006f, 0.0035f, 0.0035f),
            Pl("복장뼈 몸통", P(-0.018f, -0.05f, 0.005f), P(0.018f, -0.05f, 0.005f), P(0, -0.165f, 0.012f), 0.012f),
            E("복장뼈 몸통", 0, -0.1f, 0.008f, 0.018f, 0.055f, 0.007f),
            E("칼돌기", 0, -0.175f, 0.012f, 0.008f, 0.016f, 0.004f),
            E("갈비패임", 0.018f, -0.07f, 0.006f, 0.004f, 0.004f, 0.004f, PieceTone.Dark));

        static BonePlan Scapula(BoneDef b) => Plan(b, PieceFrame.World,
            new[] { "봉우리", "어깨뼈가시", "부리돌기", "접시오목", "어깨뼈 목", "위각", "아래각", "안쪽모서리", "가쪽모서리", "가시위오목", "가시아래오목", "어깨밑오목", "어깨위패임" },
            E("봉우리", 0, 0.002f, 0, 0.022f, 0.008f, 0.02f),
            T("어깨뼈가시", -0.1f, -0.045f, -0.062f, -0.004f, -0.004f, -0.012f, 0.006f, 0.009f, 0.6f),
            S("부리돌기", P(-0.022f, -0.03f, 0.0f), P(-0.02f, -0.015f, 0.02f), P(-0.012f, -0.012f, 0.035f), P(0.0f, -0.018f, 0.042f), 0.012f, 0.01f),
            E("접시오목", 0.004f, -0.035f, 0.0f, 0.008f, 0.018f, 0.012f, PieceTone.Cartilage),
            E("어깨뼈 목", -0.012f, -0.035f, -0.008f, 0.011f, 0.015f, 0.011f),
            Pl("가시위오목|위각|안쪽모서리", P(-0.105f, -0.0f, -0.066f), P(-0.1f, -0.05f, -0.07f), P(-0.01f, -0.025f, -0.014f), 0.006f),
            Pl("가시아래오목|아래각|가쪽모서리|어깨밑오목", P(-0.1f, -0.05f, -0.07f), P(-0.088f, -0.155f, -0.06f), P(-0.008f, -0.042f, -0.01f), 0.006f),
            T("안쪽모서리", -0.105f, 0f, -0.066f, -0.088f, -0.155f, -0.06f, 0.004f, 0.004f),
            T("가쪽모서리", -0.008f, -0.045f, -0.01f, -0.088f, -0.155f, -0.06f, 0.006f, 0.004f));

        // 척추뼈: 목·등·허리, 고리뼈, 중쇠뼈
        static BonePlan Vertebra(BoneDef b)
        {
            float w = b.Width, h = (b.Tail - b.Head).Length;
            char region = b.Id[0];
            var ps = new List<Piece>();
            var refs = new List<string> { "척추뼈 몸통", "척추뼈고리뿌리", "척추뼈고리판", "척추구멍", "가시돌기", "가로돌기", "위관절돌기", "아래관절돌기" };
            bool atlas = b.Id == "c1", axis = b.Id == "c2";
            if (atlas)
            {
                refs = new List<string> { "앞고리", "뒤고리", "가쪽덩이", "위관절면", "가로돌기", "가로돌기구멍", "앞결절", "뒤결절", "척추구멍" };
                ps.Add(Ring("앞고리|뒤고리|척추구멍", 0, h * 0.5f, -w * 0.9f, 1, w * 1.25f, w * 0.2f));
                ps.Add(E("가쪽덩이", w * 0.95f, h * 0.5f, -w * 0.55f, w * 0.38f, h * 0.45f, w * 0.42f));
                ps.Add(E("가쪽덩이", -w * 0.95f, h * 0.5f, -w * 0.55f, w * 0.38f, h * 0.45f, w * 0.42f));
                ps.Add(E("위관절면", w * 0.9f, h * 0.9f, -w * 0.5f, w * 0.25f, h * 0.08f, w * 0.32f, PieceTone.Cartilage));
                ps.Add(E("위관절면", -w * 0.9f, h * 0.9f, -w * 0.5f, w * 0.25f, h * 0.08f, w * 0.32f, PieceTone.Cartilage));
                for (int s = -1; s <= 1; s += 2)
                {
                    ps.Add(T("가로돌기", s * w * 1.2f, h * 0.5f, -w * 0.55f, s * w * 2.1f, h * 0.45f, -w * 0.7f, w * 0.22f, w * 0.26f));
                    ps.Add(E("가로돌기구멍", s * w * 1.6f, h * 0.5f, -w * 0.62f, w * 0.1f, h * 0.2f, w * 0.1f, PieceTone.Dark));
                }
                ps.Add(E("앞결절", 0, h * 0.5f, w * 0.38f, w * 0.18f, h * 0.25f, w * 0.12f));
                ps.Add(E("뒤결절", 0, h * 0.5f, -w * 2.15f, w * 0.2f, h * 0.25f, w * 0.15f));
            }
            else
            {
                float lumbar = region == 'l' ? 1f : 0f, thoracic = region == 't' ? 1f : 0f, cervical = region == 'c' ? 1f : 0f;
                ps.Add(T("척추뼈 몸통", 0, h * 0.06f, 0, 0, h * 0.86f, 0, w * 0.98f, w * 1.0f, 0.82f));
                for (int s = -1; s <= 1; s += 2)
                {
                    ps.Add(T("척추뼈고리뿌리", s * w * 0.48f, h * 0.45f, -w * 0.75f, s * w * 0.55f, h * 0.45f, -w * 1.45f, w * 0.24f, w * 0.22f));
                    ps.Add(T("척추뼈고리판", s * w * 0.55f, h * 0.45f, -w * 1.45f, 0, h * 0.4f, -w * 2.05f, w * 0.22f, w * 0.22f, 0.7f));
                    float tx = cervical > 0 ? 1.45f : lumbar > 0 ? 2.1f : 1.75f;
                    float back = thoracic > 0 ? -1.75f : -1.35f;
                    ps.Add(T("가로돌기", s * w * 0.55f, h * 0.5f, -w * 1.3f, s * w * tx, h * 0.55f, w * back, w * 0.2f, w * 0.15f));
                    ps.Add(E("위관절돌기", s * w * 0.58f, h * 0.98f, -w * 1.55f, w * 0.18f, h * 0.26f, w * 0.18f));
                    ps.Add(E("아래관절돌기", s * w * 0.5f, h * 0.0f, -w * 1.75f, w * 0.17f, h * 0.26f, w * 0.17f));
                    if (thoracic > 0)
                    {
                        ps.Add(E("갈비오목", s * w * 0.92f, h * 0.85f, -w * 0.45f, w * 0.13f, h * 0.12f, w * 0.13f, PieceTone.Cartilage));
                        ps.Add(E("가로돌기갈비오목", s * w * tx, h * 0.55f, w * back + w * 0.08f, w * 0.12f, h * 0.1f, w * 0.1f, PieceTone.Cartilage));
                    }
                    if (cervical > 0) ps.Add(E("가로돌기구멍", s * w * 1.05f, h * 0.52f, -w * 1.32f, w * 0.12f, h * 0.22f, w * 0.12f, PieceTone.Dark));
                    if (lumbar > 0) ps.Add(E("꼭지돌기", s * w * 0.7f, h * 0.95f, -w * 1.85f, w * 0.12f, h * 0.12f, w * 0.12f));
                }
                ps.Add(E("척추구멍", 0, h * 0.45f, -w * 1.42f, w * 0.48f, h * 0.32f, w * 0.42f, PieceTone.Dark));
                if (cervical > 0)
                {
                    ps.Add(T("가시돌기|갈라진 가시돌기", 0, h * 0.4f, -w * 2.05f, 0, h * 0.25f, -w * 2.7f, w * 0.2f, w * 0.17f));
                    for (int s = -1; s <= 1; s += 2) ps.Add(E("갈라진 가시돌기", s * w * 0.18f, h * 0.22f, -w * 2.8f, w * 0.12f, h * 0.14f, w * 0.12f));
                    refs.Add("갈라진 가시돌기"); refs.Add("가로돌기구멍"); refs.Add("갈고리돌기");
                }
                else if (lumbar > 0)
                {
                    ps.Add(Pl("가시돌기", P(0, h * 0.8f, -w * 2.05f), P(0, h * 0.0f, -w * 2.05f), P(0, h * 0.4f, -w * 3.0f), w * 0.2f));
                    refs.Add("꼭지돌기"); refs.Add("덧돌기");
                }
                else
                {
                    ps.Add(T("가시돌기", 0, h * 0.4f, -w * 2.05f, 0, -h * 0.65f, -w * 3.2f, w * 0.2f, w * 0.13f));
                    refs.Add("갈비오목"); refs.Add("가로돌기갈비오목");
                }
                if (axis)
                {
                    ps.Add(T("치아돌기", 0, h * 0.9f, 0, 0, h * 0.9f + w * 1.3f, 0.002f, w * 0.32f, w * 0.26f));
                    refs.Add("치아돌기");
                }
            }
            var plan = Plan(b, PieceFrame.World, refs.ToArray(), ps.ToArray());
            return plan;
        }

        static BonePlan Sacrum(BoneDef b)
        {
            var ps = new List<Piece>
            {
                E("엉치뼈 바닥", 0, 0, 0.004f, 0.026f, 0.01f, 0.02f),
                E("엉치뼈곶", 0, -0.002f, 0.022f, 0.018f, 0.008f, 0.006f),
                Pl("엉치뼈 몸통|엉치뼈 날개", P(-0.048f, -0.004f, -0.004f), P(0.048f, -0.004f, -0.004f), P(0, -0.088f, -0.026f), 0.02f),
                E("엉치뼈 날개", 0.032f, -0.006f, -0.006f, 0.02f, 0.012f, 0.02f),
                E("엉치뼈 날개", -0.032f, -0.006f, -0.006f, 0.02f, 0.012f, 0.02f),
                E("귓바퀴면", 0.044f, -0.024f, -0.01f, 0.007f, 0.022f, 0.013f, PieceTone.Cartilage),
                E("귓바퀴면", -0.044f, -0.024f, -0.01f, 0.007f, 0.022f, 0.013f, PieceTone.Cartilage),
                T("정중엉치뼈능선", 0, -0.008f, -0.03f, 0, -0.07f, -0.04f, 0.004f, 0.003f),
                E("엉치뼈 꼭대기", 0, -0.088f, -0.026f, 0.008f, 0.007f, 0.007f),
            };
            for (int i = 0; i < 4; i++)
            {
                float t = (i + 1) / 5f, y = -0.088f * t, z = -0.004f - 0.022f * t;
                float x = 0.017f * (1f - t * 0.4f);
                foreach (int s in new[] { -1, 1 })
                {
                    ps.Add(E("앞엉치뼈구멍", s * x, y, z + 0.011f, 0.004f, 0.004f, 0.003f, PieceTone.Dark));
                    ps.Add(E("뒤엉치뼈구멍", s * x * 0.8f, y, z - 0.011f, 0.003f, 0.003f, 0.003f, PieceTone.Dark));
                }
            }
            return Plan(b, PieceFrame.World, new[] { "엉치뼈 바닥", "엉치뼈곶", "엉치뼈 날개", "귓바퀴면", "앞엉치뼈구멍", "뒤엉치뼈구멍", "정중엉치뼈능선", "엉치뼈 꼭대기", "엉치뼈 몸통" }, ps.ToArray());
        }

        static BonePlan Coccyx(BoneDef b) => Plan(b, PieceFrame.Bone,
            new[] { "꼬리뼈 마디", "꼬리뼈뿔" },
            E("꼬리뼈 마디", 0, 0.15f, 0, 0.32f, 0.16f, 0.2f), E("꼬리뼈 마디", 0, 0.42f, 0, 0.25f, 0.13f, 0.17f),
            E("꼬리뼈 마디", 0, 0.66f, 0, 0.2f, 0.11f, 0.14f), E("꼬리뼈 마디", 0, 0.88f, 0, 0.14f, 0.09f, 0.1f),
            E("꼬리뼈뿔", 0.2f, 0.02f, -0.12f, 0.06f, 0.1f, 0.05f), E("꼬리뼈뿔", -0.2f, 0.02f, -0.12f, 0.06f, 0.1f, 0.05f));

        static BonePlan HipBone(BoneDef b)
        {
            V3 R(float x, float y, float z) => Rel(b, x, y, z);
            var psis = R(0.04f, 0.875f, -0.065f); var crest = R(0.125f, 0.89f, -0.015f); var asis = R(0.105f, 0.852f, 0.047f);
            var acTop = R(0.088f, 0.805f, 0.008f); var sac = R(0.052f, 0.83f, -0.05f); var ac = R(0.092f, 0.78f, 0.005f);
            var pub = R(0.012f, 0.765f, 0.055f); var tub = R(0.062f, 0.728f, -0.022f); var spine = R(0.06f, 0.758f, -0.045f);
            return Plan(b, PieceFrame.World,
                new[] { "엉덩뼈 날개", "엉덩뼈능선", "위앞엉덩뼈가시", "위뒤엉덩뼈가시", "절구", "두덩뼈 위가지", "두덩결합면", "궁둥두덩가지", "궁둥뼈결절", "궁둥뼈 몸통", "폐쇄구멍", "큰궁둥패임", "귓바퀴면", "궁둥뼈가시" },
                Pl("엉덩뼈 날개", psis, crest, acTop, 0.008f),
                Pl("엉덩뼈 날개", crest, asis, acTop, 0.008f),
                Pl("엉덩뼈 날개|큰궁둥패임", psis, acTop, sac, 0.008f),
                S("엉덩뼈능선", psis, psis + P(0.04f, 0.022f, 0.012f), crest + P(0.008f, 0.006f, 0.03f), asis, 0.012f, 0.01f),
                E("위앞엉덩뼈가시", asis.X, asis.Y, asis.Z, 0.009f, 0.009f, 0.009f),
                E("위뒤엉덩뼈가시", psis.X, psis.Y, psis.Z, 0.009f, 0.009f, 0.009f),
                Ring("절구", ac.X, ac.Y, ac.Z, 0, 0.022f, 0.006f),
                E("절구", ac.X + 0.004f, ac.Y, ac.Z, 0.006f, 0.019f, 0.019f, PieceTone.Dark),
                S("두덩뼈 위가지", ac + P(-0.006f, -0.006f, 0.016f), ac + P(-0.03f, -0.008f, 0.035f), pub + P(0.02f, 0.004f, 0), pub, 0.013f, 0.011f),
                E("두덩결합면", pub.X - 0.003f, pub.Y - 0.006f, pub.Z, 0.006f, 0.016f, 0.01f, PieceTone.Cartilage),
                S("궁둥두덩가지", pub + P(0, -0.014f, -0.004f), pub + P(0.02f, -0.03f, -0.02f), tub + P(-0.01f, 0.0f, 0.02f), tub, 0.011f, 0.009f),
                S("궁둥뼈 몸통", ac + P(-0.004f, -0.016f, -0.012f), ac + P(-0.01f, -0.03f, -0.02f), tub + P(0.006f, 0.02f, 0.004f), tub, 0.017f, 0.013f),
                E("궁둥뼈결절", tub.X, tub.Y, tub.Z, 0.013f, 0.018f, 0.015f),
                E("궁둥뼈가시", spine.X, spine.Y, spine.Z, 0.005f, 0.007f, 0.01f),
                E("귓바퀴면", sac.X + 0.002f, sac.Y + 0.004f, sac.Z, 0.006f, 0.022f, 0.012f, PieceTone.Cartilage),
                F("폐쇄구멍"));
        }

        // 아래턱뼈: 시작점 = 오른 관절융기
        static BonePlan Mandible(BoneDef b)
        {
            V3 R(float x, float y, float z) => Rel(b, x, y, z);
            var ps = new List<Piece>();
            var chin = R(0, 1.335f, 0.1f);
            for (int s = -1; s <= 1; s += 2)
            {
                var cond = R(0.075f * s, 1.445f, 0.01f);
                var angle = R(0.07f * s, 1.37f, 0.012f);
                var cor = R(0.062f * s, 1.43f, 0.042f);
                ps.Add(S("아래턱뼈 몸통", angle, angle + P(-0.004f * s, -0.018f, 0.04f), chin + P(0.04f * s, 0.0f, -0.012f), chin, 0.022f, 0.009f));
                ps.Add(T("아래턱뼈 가지", angle.X, angle.Y, angle.Z, cond.X, cond.Y - 0.01f, cond.Z, 0.011f, 0.009f, 0.45f));
                ps.Add(E("관절돌기", cond.X, cond.Y, cond.Z, 0.01f, 0.007f, 0.007f));
                ps.Add(T("근육돌기", angle.X - 0.002f * s, angle.Y + 0.03f, angle.Z + 0.02f, cor.X, cor.Y, cor.Z, 0.008f, 0.003f, 0.4f));
                ps.Add(E("아래턱뼈각", angle.X, angle.Y - 0.004f, angle.Z - 0.004f, 0.006f, 0.01f, 0.01f));
                ps.Add(E("턱끝구멍", 0.028f * s + chin.X, chin.Y + 0.008f, chin.Z - 0.016f, 0.003f, 0.003f, 0.003f, PieceTone.Dark));
                ps.Add(E("아래턱패임", 0.068f * s + chin.X * 0, cond.Y - 0.006f, 0.026f + cond.Z - 0.01f, 0.004f, 0.006f, 0.01f, PieceTone.Dark));
                for (int k = 0; k < 8; k++)
                {
                    float a = (k + 0.5f) / 8f;
                    var p = Bez(chin + P(0, 0.016f, -0.004f), chin + P(0.04f * s, 0.016f, -0.016f), angle + P(-0.004f * s, 0.02f, 0.04f), angle + P(0, 0.024f, 0.012f), a * 0.85f);
                    ps.Add(E("아래 치아|이틀부분", p.X, p.Y + 0.004f, p.Z, 0.0042f, 0.0055f, 0.0042f, PieceTone.Tooth));
                }
            }
            ps.Add(E("턱끝융기", chin.X, chin.Y - 0.004f, chin.Z + 0.003f, 0.014f, 0.01f, 0.006f));
            return Plan(b, PieceFrame.World, new[] { "아래턱뼈 몸통", "아래턱뼈 가지", "관절돌기", "근육돌기", "아래턱패임", "아래턱뼈각", "턱끝융기", "턱끝구멍", "이틀부분", "아래 치아" }, ps.ToArray());
        }

        static V3 Bez(V3 a, V3 b, V3 c, V3 d, float t)
        {
            float u = 1 - t;
            return a * (u * u * u) + b * (3 * u * u * t) + c * (3 * u * t * t) + d * (t * t * t);
        }

        static BonePlan Hyoid(BoneDef b)
        {
            V3 R(float x, float y, float z) => Rel(b, x, y, z);
            return Plan(b, PieceFrame.World, new[] { "목뿔뼈 몸통", "큰뿔", "작은뿔" },
                E("목뿔뼈 몸통", R(0, 1.36f, 0.05f).X, R(0, 1.36f, 0.05f).Y, R(0, 1.36f, 0.05f).Z, 0.01f, 0.005f, 0.004f),
                S("큰뿔", R(0.009f, 1.36f, 0.05f), R(0.02f, 1.362f, 0.045f), R(0.024f, 1.364f, 0.032f), R(0.026f, 1.366f, 0.022f), 0.004f, 0.003f),
                S("큰뿔", R(-0.009f, 1.36f, 0.05f), R(-0.02f, 1.362f, 0.045f), R(-0.024f, 1.364f, 0.032f), R(-0.026f, 1.366f, 0.022f), 0.004f, 0.003f),
                E("작은뿔", R(0.008f, 1.364f, 0.048f).X, R(0.008f, 1.364f, 0.048f).Y, R(0.008f, 1.364f, 0.048f).Z, 0.002f, 0.003f, 0.002f),
                E("작은뿔", R(-0.008f, 1.364f, 0.048f).X, R(-0.008f, 1.364f, 0.048f).Y, R(-0.008f, 1.364f, 0.048f).Z, 0.002f, 0.003f, 0.002f));
        }

        static BonePlan Ossicle(BoneDef b, string t)
        {
            float s = 0.0016f;
            switch (t)
            {
                case "malleus":
                    return Plan(b, PieceFrame.World, new[] { "망치뼈 머리", "망치뼈 자루", "앞돌기" },
                        E("망치뼈 머리", 0, 0.002f, 0, s * 1.2f, s * 1.3f, s * 1.2f), T("망치뼈 자루", 0, 0, 0, 0, -0.008f, 0.001f, s * 0.4f, s * 0.3f),
                        T("앞돌기", 0, 0.001f, 0, 0, 0.001f, 0.003f, s * 0.25f, s * 0.2f));
                case "incus":
                    return Plan(b, PieceFrame.World, new[] { "모루뼈 몸통", "긴다리", "짧은다리" },
                        E("모루뼈 몸통", 0, 0.001f, 0, s * 1.1f, s * 1.2f, s * 1.0f), T("긴다리", 0, 0, 0, -0.001f, -0.006f, 0, s * 0.35f, s * 0.3f),
                        T("짧은다리", 0, 0.001f, 0, 0, 0.0f, -0.004f, s * 0.4f, s * 0.25f));
                default:
                    return Plan(b, PieceFrame.World, new[] { "등자뼈 머리", "등자뼈 다리", "등자뼈 바닥" },
                        E("등자뼈 머리", 0, 0, 0, s * 0.5f, s * 0.5f, s * 0.5f), Ring("등자뼈 다리", -0.0015f, 0, 0, 0, s * 0.9f, s * 0.2f),
                        E("등자뼈 바닥", -0.003f, 0, 0, s * 0.3f, s * 0.9f, s * 1.3f));
            }
        }

        // 손허리뼈·발허리뼈
        static BonePlan Metabone(BoneDef b, string nm) => Plan(b, PieceFrame.Bone,
            new[] { nm + " 바닥", nm + " 몸통", nm + " 머리" },
            E(nm + " 바닥", 0, 0.06f, 0, 0.17f, 0.09f, 0.15f),
            T(nm + " 몸통", 0, 0.1f, 0, 0, 0.86f, 0.02f, 0.08f, 0.07f, 0.9f),
            E(nm + " 머리", 0, 0.93f, 0.01f, 0.14f, 0.1f, 0.15f));

        // 손가락뼈·발가락뼈
        static BonePlan Phalanx(BoneDef b, string t)
        {
            bool distal = t.EndsWith("_3") || ((t.StartsWith("phalanx1") || t.StartsWith("toe1")) && t.EndsWith("_2"));
            if (distal)
                return Plan(b, PieceFrame.Bone, new[] { "끝마디 바닥", "끝마디 몸통", "끝마디거친면" },
                    E("끝마디 바닥", 0, 0.1f, 0, 0.22f, 0.12f, 0.2f),
                    T("끝마디 몸통", 0, 0.15f, 0, 0, 0.75f, 0, 0.12f, 0.1f, 0.85f),
                    E("끝마디거친면", 0, 0.88f, 0.02f, 0.18f, 0.12f, 0.1f));
            return Plan(b, PieceFrame.Bone, new[] { "마디뼈 바닥", "마디뼈 몸통", "마디뼈 도르래" },
                E("마디뼈 바닥", 0, 0.08f, 0, 0.2f, 0.11f, 0.18f),
                T("마디뼈 몸통", 0, 0.12f, 0, 0, 0.86f, 0, 0.11f, 0.09f, 0.85f),
                E("마디뼈 도르래", 0, 0.93f, 0, 0.16f, 0.09f, 0.13f));
        }

        // 손목뼈·발목뼈 (뼈 길이가 짧아 World 좌표, 단위 미터)
        static BonePlan SmallBone(BoneDef b, string t)
        {
            float w = b.Width;
            switch (t)
            {
                case "scaphoid": return Plan(b, PieceFrame.World, new[] { "손배뼈 몸통", "손배뼈결절" }, E("손배뼈 몸통", 0, -0.004f, 0, w * 0.9f, w * 0.75f, w * 1.5f), E("손배뼈결절", 0, -0.005f, w * 1.3f, w * 0.45f, w * 0.5f, w * 0.45f));
                case "lunate": return Plan(b, PieceFrame.World, new[] { "반달뼈 몸통", "반달 오목면" }, E("반달뼈 몸통", 0, -0.004f, 0, w * 0.9f, w * 0.85f, w * 1.0f), E("반달 오목면", 0, -0.008f, 0, w * 0.6f, w * 0.25f, w * 0.7f, PieceTone.Cartilage));
                case "triquetrum": return Plan(b, PieceFrame.World, new[] { "세모뼈 몸통", "콩알관절면" }, E("세모뼈 몸통", 0, -0.004f, 0, w * 0.85f, w * 0.8f, w * 0.95f), E("콩알관절면", -w * 0.6f, -0.004f, -w * 0.3f, w * 0.3f, w * 0.35f, w * 0.3f, PieceTone.Cartilage));
                case "pisiform": return Plan(b, PieceFrame.World, new[] { "콩알뼈" }, E("콩알뼈", 0, -0.003f, 0, w * 0.7f, w * 0.8f, w * 0.7f));
                case "trapezium": return Plan(b, PieceFrame.World, new[] { "큰마름뼈 몸통", "큰마름뼈결절", "안장면" }, E("큰마름뼈 몸통", 0, -0.004f, 0, w * 0.85f, w * 0.85f, w * 1.0f), E("큰마름뼈결절", 0, -0.004f, w * 0.9f, w * 0.35f, w * 0.4f, w * 0.35f), E("안장면", 0, -0.009f, w * 0.3f, w * 0.5f, w * 0.2f, w * 0.5f, PieceTone.Cartilage));
                case "trapezoid": return Plan(b, PieceFrame.World, new[] { "작은마름뼈" }, T("작은마름뼈", 0, -0.001f, 0, 0, -0.008f, 0, w * 0.75f, w * 0.6f, 1.2f));
                case "capitate": return Plan(b, PieceFrame.World, new[] { "알머리뼈 머리", "알머리뼈 몸통" }, E("알머리뼈 머리", 0, -0.001f, 0, w * 0.75f, w * 0.7f, w * 0.75f), T("알머리뼈 몸통", 0, -0.003f, 0, 0, -0.011f, 0, w * 0.85f, w * 0.8f, 1.1f));
                case "hamate": return Plan(b, PieceFrame.World, new[] { "갈고리뼈 몸통", "갈고리뼈 갈고리" }, E("갈고리뼈 몸통", 0, -0.005f, 0, w * 0.85f, w * 0.9f, w * 0.95f), T("갈고리뼈 갈고리", 0, -0.007f, w * 0.4f, -w * 0.4f, -0.008f, w * 1.5f, w * 0.3f, w * 0.18f));
                case "talus": return Plan(b, PieceFrame.World, new[] { "목말뼈 몸통", "목말뼈 도르래", "목말뼈 목", "목말뼈 머리" },
                    E("목말뼈 몸통", 0, -0.003f, -0.004f, w * 1.0f, w * 0.75f, w * 1.1f), E("목말뼈 도르래", 0, 0.004f, -0.004f, w * 0.8f, w * 0.35f, w * 0.95f, PieceTone.Cartilage),
                    T("목말뼈 목", 0, -0.004f, w * 0.5f, -w * 0.15f, -0.006f, w * 1.2f, w * 0.5f, w * 0.48f), E("목말뼈 머리", -w * 0.2f, -0.007f, w * 1.55f, w * 0.55f, w * 0.5f, w * 0.45f));
                case "calcaneus": return Plan(b, PieceFrame.World, new[] { "발꿈치뼈 몸통", "발꿈치뼈융기", "목말받침돌기", "입방관절면" },
                    T("발꿈치뼈 몸통", 0, 0, -w * 0.6f, 0, -0.002f, w * 1.6f, w * 0.75f, w * 0.6f, 0.9f), E("발꿈치뼈융기", 0, -0.004f, -w * 1.1f, w * 0.75f, w * 0.85f, w * 0.6f),
                    E("목말받침돌기", -w * 0.75f, 0.006f, w * 0.4f, w * 0.4f, w * 0.25f, w * 0.45f), E("입방관절면", 0, -0.001f, w * 1.75f, w * 0.5f, w * 0.45f, w * 0.15f, PieceTone.Cartilage));
                case "navicular": return Plan(b, PieceFrame.World, new[] { "발배뼈 몸통", "발배뼈결절" }, E("발배뼈 몸통", 0, -0.002f, 0.004f, w * 1.1f, w * 0.85f, w * 0.6f), E("발배뼈결절", -w * 1.05f, -0.004f, 0.004f, w * 0.4f, w * 0.4f, w * 0.4f));
                case "cuboid": return Plan(b, PieceFrame.World, new[] { "입방뼈 몸통", "입방뼈 고랑" }, T("입방뼈 몸통", 0, -0.001f, 0, 0, -0.003f, 0.012f, w * 0.95f, w * 0.85f, 0.85f), T("입방뼈 고랑", -w * 0.6f, -0.008f, 0.006f, w * 0.9f, -0.008f, 0.01f, w * 0.15f, w * 0.15f, 1f, PieceTone.Dark));
                default: // 쐐기뼈 3
                    return Plan(b, PieceFrame.World, new[] { "쐐기뼈" }, T("쐐기뼈", 0, 0.004f, 0, 0, -0.01f, 0.004f, w * 0.9f, w * 0.45f, 1.4f));
            }
        }

        // 머리뼈 (얼굴뼈 포함, World 좌표 = 절대 위치 - 시작점)
        static BonePlan Skull(BoneDef b, string t)
        {
            V3 R(float x, float y, float z) => Rel(b, x, y, z);
            Piece Ea(string lm, float x, float y, float z, float rx, float ry, float rz, PieceTone tone = PieceTone.Bone)
            {
                var r = R(x, y, z);
                return E(lm, r.X, r.Y, r.Z, rx, ry, rz, tone);
            }
            Piece Ta(string lm, float ax, float ay, float az, float bx, float by, float bz, float r0, float r1, float flat = 1f, PieceTone tone = PieceTone.Bone)
            {
                var a = R(ax, ay, az); var c = R(bx, by, bz);
                return T(lm, a.X, a.Y, a.Z, c.X, c.Y, c.Z, r0, r1, flat, tone);
            }
            switch (t)
            {
                case "frontal":
                    return Plan(b, PieceFrame.World, new[] { "이마뼈 비늘", "눈확위모서리", "미간", "눈썹활", "이마융기", "눈확위패임", "이마뼈 광대돌기", "이마굴", "눈확판" },
                        Patch("이마뼈 비늘", 12, 86, -62, 62),
                        Ea("눈확", 0.04f, 1.462f, 0.096f, 0.027f, 0.023f, 0.02f, PieceTone.Dark),
                        Ea("눈확", -0.04f, 1.462f, 0.096f, 0.027f, 0.023f, 0.02f, PieceTone.Dark),
                        Ta("눈확위모서리", 0.012f, 1.478f, 0.112f, 0.066f, 1.47f, 0.085f, 0.006f, 0.005f),
                        Ta("눈확위모서리", -0.012f, 1.478f, 0.112f, -0.066f, 1.47f, 0.085f, 0.006f, 0.005f),
                        Ea("미간", 0, 1.482f, 0.117f, 0.013f, 0.009f, 0.007f),
                        Ea("눈썹활", 0.035f, 1.486f, 0.108f, 0.02f, 0.006f, 0.006f), Ea("눈썹활", -0.035f, 1.486f, 0.108f, 0.02f, 0.006f, 0.006f),
                        Ea("이마융기", 0.03f, 1.55f, 0.098f, 0.018f, 0.016f, 0.006f), Ea("이마융기", -0.03f, 1.55f, 0.098f, 0.018f, 0.016f, 0.006f),
                        Ea("눈확위패임", 0.024f, 1.477f, 0.112f, 0.003f, 0.003f, 0.003f, PieceTone.Dark), Ea("눈확위패임", -0.024f, 1.477f, 0.112f, 0.003f, 0.003f, 0.003f, PieceTone.Dark),
                        Ea("이마뼈 광대돌기", 0.07f, 1.462f, 0.078f, 0.007f, 0.012f, 0.007f), Ea("이마뼈 광대돌기", -0.07f, 1.462f, 0.078f, 0.007f, 0.012f, 0.007f));
                case "parietal":
                    return Plan(b, PieceFrame.World, new[] { "마루뼈 판", "마루뼈융기", "관자선" },
                        Patch("마루뼈 판", 2, 78, 62, 140),
                        Ea("마루뼈융기", 0.085f, 1.565f, -0.025f, 0.012f, 0.012f, 0.012f),
                        new Piece { Landmarks = "관자선", Kind = PieceKind.Strand, A = R(0.07f, 1.5f, 0.07f), C1 = R(0.11f, 1.56f, 0.04f), C2 = R(0.12f, 1.56f, -0.04f), B = R(0.095f, 1.5f, -0.1f), R0 = 0.003f, R1 = 0.002f });
                case "temporal":
                    return Plan(b, PieceFrame.World, new[] { "관자뼈 비늘", "꼭지돌기", "바깥귀길", "관자뼈 광대돌기", "붓돌기", "턱관절오목", "바위부분", "목동맥관" },
                        Patch("관자뼈 비늘", 78, 118, 62, 140),
                        Ea("꼭지돌기", 0.105f, 1.41f, -0.03f, 0.012f, 0.018f, 0.013f),
                        Ea("바깥귀길", 0.127f, 1.447f, -0.005f, 0.004f, 0.007f, 0.007f, PieceTone.Dark),
                        Ta("관자뼈 광대돌기|광대활", 0.122f, 1.438f, 0.02f, 0.098f, 1.432f, 0.07f, 0.0045f, 0.0045f, 0.6f),
                        Ta("붓돌기", 0.105f, 1.425f, -0.01f, 0.095f, 1.385f, 0.0f, 0.0025f, 0.001f),
                        Ea("턱관절오목", 0.11f, 1.446f, 0.012f, 0.008f, 0.004f, 0.008f, PieceTone.Dark));
                case "occipital":
                    return Plan(b, PieceFrame.World, new[] { "뒤통수비늘", "큰구멍", "뒤통수뼈관절융기", "바깥뒤통수뼈융기", "위목덜미선", "바닥부분", "목정맥구멍", "속뒤통수뼈융기" },
                        Patch("뒤통수비늘", 60, 150, 140, 220),
                        Ea("큰구멍", 0, 1.403f, -0.035f, 0.014f, 0.004f, 0.018f, PieceTone.Dark),
                        Ea("뒤통수뼈관절융기", 0.015f, 1.404f, -0.02f, 0.006f, 0.005f, 0.01f), Ea("뒤통수뼈관절융기", -0.015f, 1.404f, -0.02f, 0.006f, 0.005f, 0.01f),
                        Ea("바깥뒤통수뼈융기", 0, 1.468f, -0.138f, 0.008f, 0.007f, 0.006f),
                        new Piece { Landmarks = "위목덜미선", Kind = PieceKind.Strand, A = R(-0.06f, 1.46f, -0.12f), C1 = R(-0.03f, 1.472f, -0.14f), C2 = R(0.03f, 1.472f, -0.14f), B = R(0.06f, 1.46f, -0.12f), R0 = 0.004f, R1 = 0.003f },
                        Ta("바닥부분", 0, 1.403f, -0.016f, 0, 1.425f, 0.012f, 0.008f, 0.006f, 0.5f));
                case "sphenoid":
                    return Plan(b, PieceFrame.World, new[] { "나비뼈 몸통", "큰날개", "작은날개", "날개돌기", "안장", "시각신경관" },
                        Ea("나비뼈 몸통", 0, 1.44f, 0.02f, 0.016f, 0.014f, 0.016f),
                        Ea("큰날개", 0.093f, 1.462f, 0.06f, 0.012f, 0.022f, 0.016f), Ea("큰날개", -0.093f, 1.462f, 0.06f, 0.012f, 0.022f, 0.016f),
                        Ta("작은날개", 0.008f, 1.448f, 0.04f, 0.04f, 1.45f, 0.06f, 0.004f, 0.002f, 0.5f), Ta("작은날개", -0.008f, 1.448f, 0.04f, -0.04f, 1.45f, 0.06f, 0.004f, 0.002f, 0.5f),
                        Ta("날개돌기", 0.014f, 1.43f, 0.04f, 0.016f, 1.4f, 0.05f, 0.004f, 0.003f, 0.5f), Ta("날개돌기", -0.014f, 1.43f, 0.04f, -0.016f, 1.4f, 0.05f, 0.004f, 0.003f, 0.5f));
                case "ethmoid":
                    return Plan(b, PieceFrame.World, new[] { "체판", "수직판", "벌집미로" },
                        Ea("체판", 0, 1.466f, 0.08f, 0.008f, 0.002f, 0.014f, PieceTone.Dark),
                        Ta("수직판", 0, 1.462f, 0.07f, 0, 1.43f, 0.1f, 0.002f, 0.002f, 4f),
                        Ea("벌집미로", 0.014f, 1.455f, 0.088f, 0.007f, 0.012f, 0.016f), Ea("벌집미로", -0.014f, 1.455f, 0.088f, 0.007f, 0.012f, 0.016f));
                case "vomer":
                    return Plan(b, PieceFrame.World, new[] { "보습뼈 판" }, Ta("보습뼈 판", 0, 1.44f, 0.075f, 0, 1.408f, 0.104f, 0.0018f, 0.0018f, 6f));
                case "maxilla":
                    {
                        var ps = new List<Piece>
                        {
                            Ea("위턱뼈 몸통", 0.03f, 1.415f, 0.1f, 0.026f, 0.022f, 0.016f),
                            Ta("이마돌기", 0.016f, 1.43f, 0.115f, 0.018f, 1.466f, 0.11f, 0.006f, 0.005f, 0.6f),
                            Ea("위턱뼈 광대돌기", 0.052f, 1.428f, 0.088f, 0.01f, 0.01f, 0.01f),
                            Ea("입천장돌기", 0.012f, 1.392f, 0.085f, 0.012f, 0.0025f, 0.02f),
                            Ea("눈확아래구멍", 0.034f, 1.43f, 0.112f, 0.0032f, 0.0032f, 0.003f, PieceTone.Dark),
                            Ea("코패임", 0.012f, 1.42f, 0.118f, 0.006f, 0.017f, 0.004f, PieceTone.Dark),
                            Ea("앞코구멍", 0.004f, 1.425f, 0.117f, 0.008f, 0.02f, 0.006f, PieceTone.Dark),
                            Ea("눈확바닥", 0.042f, 1.445f, 0.095f, 0.022f, 0.004f, 0.016f, PieceTone.Dark),
                        };
                        for (int k = 0; k < 8; k++)
                        {
                            float a = (k + 0.5f) / 8f * 1.25f;
                            float x = 0.045f * (float)Math.Sin(a), z = 0.115f - 0.045f * (1f - (float)Math.Cos(a)) * 1.6f;
                            ps.Add(Ea("위 치아|이틀돌기", x, 1.383f, z, 0.0042f, 0.006f, 0.0042f, PieceTone.Tooth));
                        }
                        return Plan(b, PieceFrame.World, new[] { "위턱뼈 몸통", "이마돌기", "위턱뼈 광대돌기", "입천장돌기", "이틀돌기", "눈확아래구멍", "코패임", "눈확바닥", "위 치아", "위턱굴" }, ps.ToArray());
                    }
                case "nasal":
                    return Plan(b, PieceFrame.World, new[] { "코뼈 판" }, Ta("코뼈 판", 0.005f, 1.468f, 0.117f, 0.008f, 1.44f, 0.127f, 0.004f, 0.005f, 0.5f));
                case "lacrimal":
                    return Plan(b, PieceFrame.World, new[] { "눈물뼈 판", "눈물주머니오목" }, Ea("눈물뼈 판", 0.022f, 1.455f, 0.1f, 0.003f, 0.007f, 0.005f), Ea("눈물주머니오목", 0.021f, 1.452f, 0.104f, 0.002f, 0.004f, 0.002f, PieceTone.Dark));
                case "zygomatic":
                    return Plan(b, PieceFrame.World, new[] { "광대뼈 몸통", "광대뼈 관자돌기", "광대뼈 이마돌기", "눈확가쪽모서리" },
                        Ea("광대뼈 몸통", 0.062f, 1.438f, 0.084f, 0.014f, 0.012f, 0.01f),
                        Ta("광대뼈 관자돌기|광대활", 0.07f, 1.435f, 0.08f, 0.098f, 1.432f, 0.068f, 0.005f, 0.0045f, 0.6f),
                        Ta("광대뼈 이마돌기|눈확가쪽모서리", 0.064f, 1.445f, 0.084f, 0.068f, 1.465f, 0.082f, 0.005f, 0.005f, 0.6f));
                case "palatine":
                    return Plan(b, PieceFrame.World, new[] { "입천장뼈 수평판", "입천장뼈 수직판" }, Ea("입천장뼈 수평판", 0.008f, 1.392f, 0.065f, 0.008f, 0.002f, 0.01f), Ta("입천장뼈 수직판", 0.012f, 1.392f, 0.06f, 0.012f, 1.425f, 0.062f, 0.0015f, 0.0015f, 4f));
                case "concha":
                    return Plan(b, PieceFrame.World, new[] { "아래코선반" }, Ta("아래코선반", 0.008f, 1.418f, 0.08f, 0.008f, 1.418f, 0.11f, 0.003f, 0.002f, 0.6f, PieceTone.Bone));
            }
            // 혹시 빠진 뼈: 몸통 하나
            return Plan(b, PieceFrame.World, new[] { b.Name }, E(b.Name, 0, 0, 0, b.Width, b.Width, b.Width));
        }
    }
}
