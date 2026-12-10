using System.Collections.Generic;
using Dollcov.Core.Appearance;
using Dollcov.Core.Health;
using UnityEngine;
using R = Dollcov.Core.Appearance.BodyRegions;

namespace Dollcov.Game
{
    /// <summary>
    /// 뼈대에 육체 부위를 붙인다. 부위마다 BodyPreset 의 모양·수치·색을 읽는다.
    /// 의상이 덮는 구역(가림 구역)은 맨살 대신 옷 색으로 칠하거나, 옷 조각을 덧붙인다.
    /// </summary>
    public partial class DollVisual
    {
        /// <summary>체형 수치로 계산한 뼈 길이와 위치.</summary>
        struct Skeleton
        {
            public float Height, Leg, Arm, Width;
            public float HipY, HipX, Thigh, Calf, ShoulderX, UpperArm, Forearm, HeadY, HeadScale;

            /// <summary>기준 체형의 몸통 높이 y 를 이 체형의 높이로 바꾼다.</summary>
            public float T(float y) => HipY + (y - 0.78f) * Height;

            public static Skeleton From(BodyPreset b)
            {
                var s = new Skeleton
                {
                    Height = b.Param("body.height"),
                    Leg = b.Param("body.leg"),
                    Arm = b.Param("body.arm"),
                };
                string build = b.Shape(R.Build);
                s.Width = build == "build_slim" ? 0.92f : build == "build_fit" ? 1.07f : 1f;
                float hips = b.Param("hips.width") * (b.Shape(R.Hips) == "hips_wide" ? 1.08f : 1f);
                float shoulders = b.Param("shoulders.width") * (b.Shape(R.Shoulders) == "shoulders_narrow" ? 0.93f : 1f);
                s.HipY = 0.78f * s.Height * s.Leg;
                s.HipX = 0.09f * hips * s.Width;
                s.Thigh = 0.38f * s.Height * s.Leg;
                s.Calf = 0.36f * s.Height * s.Leg;
                s.ShoulderX = 0.19f * shoulders * s.Width;
                s.UpperArm = 0.2f * s.Arm * s.Height;
                s.Forearm = 0.19f * s.Arm * s.Height;
                s.HeadY = s.T(1.47f) + (b.Param("neck.length") - 1f) * 0.05f * s.Height;
                s.HeadScale = b.Param("body.head") * b.Param("skull.size");
                return s;
            }
        }

        BodyPreset m_Body;
        Palette m_Costume;
        Skeleton m_Sk;
        bool m_Detail;
        Color m_SkinColor;
        float m_SkinSmooth;
        readonly List<GameObject> m_Tufts = new List<GameObject>();
        Transform m_Bangs;
        Vector3 m_BangsScale;

        static readonly Dictionary<int, Material> s_Glow = new Dictionary<int, Material>();

        /// <summary>빛을 받지 않고 스스로 빛나 보이는 재질 (빛나는 눈동자).</summary>
        static Material Glow(Color c)
        {
            Color32 k = c;
            int key = (k.r << 16) | (k.g << 8) | k.b;
            if (s_Glow.TryGetValue(key, out var m) && m != null) return m;
            m = new Material(Mats.Unlit) { color = c };
            s_Glow[key] = m;
            return m;
        }

        static Color C(int rgb) => Mats.Hex(rgb);

        GameObject Piece(PrimitiveType type, Transform parent, Vector3 pos, Vector3 scale, Color c, float smooth = 0.1f, string name = null, float rotZ = 0f)
        {
            var go = Prim.Make(type, parent, pos, scale, c, false, name);
            if (smooth != 0.1f) go.GetComponent<Renderer>().sharedMaterial = Mats.Get(c, smooth);
            if (rotZ != 0f) go.transform.localRotation = Quaternion.Euler(0, 0, rotZ);
            return go;
        }

        GameObject Skin(PrimitiveType type, Transform parent, Vector3 pos, Vector3 scale, string name = null, float tint = 1f)
            => Piece(type, parent, pos, scale, m_SkinColor * tint, m_SkinSmooth, name);

        void BuildBody(BodyPreset b, Palette p, Skeleton sk, bool detail)
        {
            m_Body = b;
            m_Costume = p;
            m_Sk = sk;
            m_Detail = detail;

            // 피부 재질
            var skin = C(b.Color(BodyColors.Skin, 0xFFE3D1));
            switch (b.Shape(R.SkinMat))
            {
                case "porcelain": m_SkinColor = Color.Lerp(skin, new Color(0.97f, 0.97f, 1f), 0.25f); m_SkinSmooth = 0.85f; break;
                case "plastic": m_SkinColor = skin; m_SkinSmooth = 0.02f; break;
                case "cloth": m_SkinColor = skin * 0.96f; m_SkinSmooth = 0f; break;
                case "wood": m_SkinColor = Color.Lerp(skin, C(0xB98A5E), 0.55f); m_SkinSmooth = 0.15f; break;
                default: m_SkinColor = skin; m_SkinSmooth = 0.25f; break;
            }
            m_SkinColor.a = 1f;

            BuildTorso(b, p, sk);
            for (int side = 0; side < 2; side++)
            {
                BuildArm(b, p, sk, side);
                BuildLeg(b, p, sk, side);
            }
            BuildHead(b, p);
            BuildJoints(b, p, sk);
            BuildMarks(b, p, sk);
        }

        // 의상이 덮는가 (임시 의상: 긴소매 상의, 치마, 스타킹, 구두 / 몸 덮개: 몸통만)
        bool CoversArms(Palette p) => !p.Bare;
        bool CoversLegs(Palette p) => !p.Bare;
        static readonly Color s_Suit = new Color(0.22f, 0.22f, 0.27f);

        // ── 몸통 ─────────────────────────────

        void BuildTorso(BodyPreset b, Palette p, Skeleton sk)
        {
            float w = sk.Width;
            float hips = b.Param("hips.width") * (b.Shape(R.Hips) == "hips_wide" ? 1.08f : 1f);
            float waist = b.Param("waist.width") * (b.Shape(R.Waist) == "waist_narrow" ? 0.9f : 1f);
            float chest = b.Param("chest.size") * (b.Shape(R.Chest) == "chest_flat" ? 0.92f : 1f);
            var top = p.Bare ? s_Suit : p.Outfit;

            // 골반, 허리, 가슴 (몸통은 의상이나 몸 덮개가 항상 덮는다)
            Piece(PrimitiveType.Sphere, Model, new Vector3(0, sk.T(0.8f), 0), new Vector3(0.29f * hips * w, 0.17f * sk.Height, 0.21f * w), p.Bare ? s_Suit : p.OutfitAccent, 0.1f, "골반");
            Piece(PrimitiveType.Capsule, Model, new Vector3(0, sk.T(0.93f), 0), new Vector3(0.23f * waist * w, 0.09f * sk.Height, 0.17f * w), top, 0.1f, "허리");
            Piece(PrimitiveType.Capsule, Model, new Vector3(0, sk.T(1.08f), 0), new Vector3(0.29f * w, 0.22f * sk.Height, 0.2f * w * chest), top, 0.1f, "가슴");

            // 어깨
            string sh = b.Shape(R.Shoulders);
            for (int s = -1; s <= 1; s += 2)
            {
                var pos = new Vector3(s * (sk.ShoulderX - 0.025f), sk.T(1.25f), 0);
                if (sh == "shoulders_square") Piece(PrimitiveType.Cube, Model, pos, new Vector3(0.1f, 0.075f, 0.1f) * w, CoversArms(p) ? top : m_SkinColor, CoversArms(p) ? 0.1f : m_SkinSmooth, "어깨");
                else Piece(PrimitiveType.Sphere, Model, pos, Vector3.one * (sh == "shoulders_narrow" ? 0.09f : 0.1f) * w, CoversArms(p) ? top : m_SkinColor, CoversArms(p) ? 0.1f : m_SkinSmooth, "어깨");
            }

            // 목
            float nl = b.Param("neck.length"), nw = b.Param("neck.width") * (b.Shape(R.Neck) == "neck_thin" ? 0.85f : 1f);
            float neckY = sk.T(1.335f) + (nl - 1f) * 0.025f * sk.Height;
            Skin(PrimitiveType.Cylinder, Model, new Vector3(0, neckY, 0), new Vector3(0.075f * nw, 0.06f * nl * sk.Height, 0.075f * nw), "목");
            if (b.Shape(R.Neck) == "neck_seam")
                Piece(PrimitiveType.Cylinder, Model, new Vector3(0, neckY, 0), new Vector3(0.079f * nw, 0.004f, 0.079f * nw), m_SkinColor * 0.55f, 0.1f, "목 이음새");

            if (p.Bare) return;
            // 임시 의상: 치마와 가슴 리본
            Piece(PrimitiveType.Cylinder, Model, new Vector3(0, sk.T(0.77f), 0), new Vector3(0.42f * hips * w, 0.09f, 0.36f * w), p.OutfitAccent, 0.1f, "치마");
            Piece(PrimitiveType.Cylinder, Model, new Vector3(0, sk.T(0.71f), 0), new Vector3(0.46f * hips * w, 0.03f, 0.4f * w), p.OutfitAccent, 0.1f, "치마 단");
            Prim.Box(Model, new Vector3(0, sk.T(1.24f), 0.105f * w * chest), new Vector3(0.12f, 0.06f, 0.03f), new Color(0.85f, 0.15f, 0.25f), false, "리본");
        }

        // ── 팔과 손 ─────────────────────────────

        void BuildArm(BodyPreset b, Palette p, Skeleton sk, int side)
        {
            var shoulder = side == 0 ? m_ArmL : m_ArmR;
            var elbow = side == 0 ? m_ElbowL : m_ElbowR;
            var wrist = side == 0 ? m_WristL : m_WristR;
            bool cover = CoversArms(p);
            var col = cover ? p.Outfit : m_SkinColor;
            float sm = cover ? 0.1f : m_SkinSmooth;

            string ua = b.Shape(R.UpperArm);
            float uw = b.Param("upper_arm.width") * (ua == "uarm_thin" ? 0.86f : ua == "uarm_muscle" ? 1.15f : 1f) * sk.Width;
            Piece(PrimitiveType.Capsule, shoulder, new Vector3(0, -sk.UpperArm * 0.5f, 0), new Vector3(0.08f * uw, sk.UpperArm * 0.5f, 0.08f * uw), col, sm, "위팔");
            float fw = b.Param("forearm.width") * (b.Shape(R.Forearm) == "farm_thin" ? 0.86f : 1f) * sk.Width;
            Piece(PrimitiveType.Capsule, elbow, new Vector3(0, -sk.Forearm * 0.5f, 0), new Vector3(0.07f * fw, sk.Forearm * 0.5f, 0.07f * fw), col, sm, "아래팔");
            if (cover) Piece(PrimitiveType.Cylinder, elbow, new Vector3(0, -sk.Forearm + 0.012f, 0), new Vector3(0.075f * fw, 0.012f, 0.075f * fw), p.OutfitAccent, 0.1f, "소맷단");

            BuildHand(b, wrist, side);
        }

        static readonly float[] s_FingerZ = { 0.036f, 0.021f, 0.007f, -0.007f, -0.021f };
        static readonly float[] s_FingerLen = { 1f, 0.95f, 1.05f, 0.97f, 0.8f };

        void BuildHand(BodyPreset b, Transform wrist, int side)
        {
            string shape = b.Shape(R.Hands);
            float hs = b.Param("hands.size") * (shape == "hands_small" ? 0.88f : 1f);
            bool mech = shape == "hands_mech", doll = shape == "hands_doll";
            var col = mech ? C(0x6E7480) : m_SkinColor;
            float sm = mech ? 0.8f : m_SkinSmooth;
            var hand = new GameObject("손").transform;
            hand.SetParent(wrist, false);
            hand.localScale = Vector3.one * hs;

            if (!m_Detail)
            {
                Piece(PrimitiveType.Sphere, hand, new Vector3(0, -0.035f, 0), Vector3.one * 0.08f, col, sm, "손");
                return;
            }
            // 손바닥 (손등은 바깥쪽: 왼손 -x, 오른손 +x)
            Piece(PrimitiveType.Cube, hand, new Vector3(0, -0.03f, 0), new Vector3(0.028f, 0.055f, 0.06f), col, sm, "손바닥");
            if (doll)
                Piece(PrimitiveType.Capsule, hand, new Vector3(0, -0.072f, -0.004f), new Vector3(0.026f, 0.022f, 0.056f), col, sm, "붙은 손가락");
            for (int f = 1; f < 5 && !doll; f++)
            {
                float len = 0.019f * s_FingerLen[f];
                Piece(PrimitiveType.Capsule, hand, new Vector3(0, -0.056f - len, s_FingerZ[f]), new Vector3(0.013f, len, 0.013f), col, sm, "손가락");
            }
            var thumb = Piece(PrimitiveType.Capsule, hand, new Vector3(0, -0.035f, 0.036f), new Vector3(0.014f, 0.016f, 0.014f), col, sm, "엄지");
            thumb.transform.localRotation = Quaternion.Euler(-35f, 0, 0);
            if (mech)
                Piece(PrimitiveType.Cylinder, hand, new Vector3(0, -0.002f, 0), new Vector3(0.05f, 0.006f, 0.05f), C(0x3A3E46), 0.8f, "기계 손목");

            // 손톱
            float out_ = side == 0 ? -1f : 1f;
            float nl = b.Param("nails.length");
            for (int f = 0; f < 5; f++)
            {
                Vector3 tip;
                if (f == 0) tip = new Vector3(0, -0.047f, 0.044f);
                else if (doll) tip = new Vector3(0, -0.088f, s_FingerZ[f] * 0.95f);
                else tip = new Vector3(0, -0.056f - 0.038f * s_FingerLen[f] + 0.004f, s_FingerZ[f]);
                BuildNail(b, hand, tip + new Vector3(out_ * 0.0068f, 0, 0), out_, nl, b.Nails[BodyPreset.Finger(side, f)], f == 0);
            }
        }

        void BuildNail(BodyPreset b, Transform hand, Vector3 tip, float out_, float lengthK, NailArt art, bool thumb)
        {
            string shape = b.Shape(R.Nails);
            float len = 0.011f * lengthK * (shape == "nails_long" ? 1.35f : shape == "nails_short" ? 0.8f : 1f);
            float wid = shape == "nails_round" ? 0.0085f : 0.0095f;
            // 손끝 쪽으로 자라므로 가운데를 손끝 아래로 옮긴다
            var root = new GameObject("손톱").transform;
            root.SetParent(hand, false);
            root.localPosition = tip + new Vector3(0, -len * 0.5f + 0.006f, 0);
            if (thumb) root.localRotation = Quaternion.Euler(-35f, 0, 0);

            var natural = Color.Lerp(m_SkinColor, new Color(1f, 0.86f, 0.86f), 0.45f);
            var baseC = art.Base < 0 ? natural : C(art.Base);
            var patC = C(art.PatternColor);
            float sm = art.Finish == "matte" ? 0f : art.Finish == "glitter" ? 0.95f : art.Finish == "metal" ? 1f : 0.75f;
            if (art.Finish == "glitter") baseC = Color.Lerp(baseC, Color.white, 0.18f);
            if (art.Base < 0) sm = 0.4f;
            var size = new Vector3(0.0026f, len, wid);

            void Layer(Vector3 pos, Vector3 sz, Color c, PrimitiveType t = PrimitiveType.Cube)
                => Piece(t, root, pos, sz, c, sm, "손톱 무늬");

            if (art.Base < 0 || art.Pattern == "solid") Layer(Vector3.zero, size, baseC);
            else switch (art.Pattern)
            {
                case "french":
                    Layer(new Vector3(0, len * 0.18f, 0), new Vector3(size.x, len * 0.64f, wid), baseC);
                    Layer(new Vector3(0, -len * 0.32f, 0), new Vector3(size.x, len * 0.36f, wid), patC);
                    break;
                case "gradient":
                    Layer(new Vector3(0, len * 0.33f, 0), new Vector3(size.x, len * 0.34f, wid), baseC);
                    Layer(Vector3.zero, new Vector3(size.x, len * 0.34f, wid), Color.Lerp(baseC, patC, 0.5f));
                    Layer(new Vector3(0, -len * 0.33f, 0), new Vector3(size.x, len * 0.34f, wid), patC);
                    break;
                case "half":
                    Layer(new Vector3(0, 0, wid * 0.25f), new Vector3(size.x, len, wid * 0.5f), baseC);
                    Layer(new Vector3(0, 0, -wid * 0.25f), new Vector3(size.x, len, wid * 0.5f), patC);
                    break;
                default:
                    Layer(Vector3.zero, size, baseC);
                    float o = out_ * 0.0016f;
                    switch (art.Pattern)
                    {
                        case "dots":
                            Layer(new Vector3(o, len * 0.18f, wid * 0.2f), Vector3.one * 0.0028f, patC, PrimitiveType.Sphere);
                            Layer(new Vector3(o, -len * 0.2f, -wid * 0.18f), Vector3.one * 0.0028f, patC, PrimitiveType.Sphere);
                            break;
                        case "stripe":
                            Layer(new Vector3(o * 0.5f, 0, 0), new Vector3(0.0012f, len * 0.16f, wid * 1.02f), patC);
                            break;
                        case "heart":
                            Layer(new Vector3(o, 0.0008f, 0.0013f), Vector3.one * 0.0026f, patC, PrimitiveType.Sphere);
                            Layer(new Vector3(o, 0.0008f, -0.0013f), Vector3.one * 0.0026f, patC, PrimitiveType.Sphere);
                            var h = Piece(PrimitiveType.Cube, root, new Vector3(o, -0.0008f, 0), new Vector3(0.001f, 0.0026f, 0.0026f), patC, sm, "하트");
                            h.transform.localRotation = Quaternion.Euler(45f, 0, 0);
                            break;
                        case "star":
                            Layer(new Vector3(o, 0, 0), new Vector3(0.001f, 0.0045f, 0.0012f), patC);
                            Layer(new Vector3(o, 0, 0), new Vector3(0.001f, 0.0012f, 0.0045f), patC);
                            break;
                    }
                    break;
            }
            if (shape == "nails_pointy")
            {
                var pt = Piece(PrimitiveType.Cube, root, new Vector3(0, -len * 0.5f, 0), new Vector3(0.0024f, wid * 0.7f, wid * 0.7f), art.Pattern == "french" || art.Pattern == "gradient" ? patC : baseC, sm, "뾰족 손톱");
                pt.transform.localRotation = Quaternion.Euler(45f, 0, 0);
            }
            // 붙이는 장식은 손톱 뿌리 쪽
            var at = new Vector3(out_ * 0.0022f, len * 0.3f, 0);
            switch (art.Charm)
            {
                case "gem": Piece(PrimitiveType.Sphere, root, at, Vector3.one * 0.0042f, new Color(0.6f, 0.95f, 1f), 1f, "보석"); break;
                case "pearl": Piece(PrimitiveType.Sphere, root, at, Vector3.one * 0.0042f, new Color(0.98f, 0.96f, 0.92f), 0.9f, "진주"); break;
                case "ribbon":
                    Piece(PrimitiveType.Cube, root, at, new Vector3(0.002f, 0.003f, 0.0065f), new Color(1f, 0.45f, 0.65f), 0.4f, "리본");
                    break;
                case "star":
                    var st = Piece(PrimitiveType.Cube, root, at, new Vector3(0.002f, 0.0035f, 0.0035f), new Color(1f, 0.85f, 0.3f), 0.9f, "별");
                    st.transform.localRotation = Quaternion.Euler(45f, 0, 0);
                    break;
            }
        }

        // ── 다리와 발 ─────────────────────────────

        void BuildLeg(BodyPreset b, Palette p, Skeleton sk, int side)
        {
            var hip = side == 0 ? m_LegL : m_LegR;
            var knee = side == 0 ? m_KneeL : m_KneeR;
            bool cover = CoversLegs(p);
            var col = cover ? p.Legs : m_SkinColor;
            float sm = cover ? 0.2f : m_SkinSmooth;

            string th = b.Shape(R.Thigh);
            float tw = b.Param("thigh.width") * (th == "thigh_thin" ? 0.88f : th == "thigh_plump" ? 1.12f : 1f) * sk.Width;
            Piece(PrimitiveType.Capsule, hip, new Vector3(0, -sk.Thigh * 0.5f, 0), new Vector3(0.12f * tw, sk.Thigh * 0.5f, 0.12f * tw), col, sm, "허벅지");
            float cw = b.Param("calf.width") * (b.Shape(R.Calf) == "calf_thin" ? 0.88f : 1f) * sk.Width;
            Piece(PrimitiveType.Capsule, knee, new Vector3(0, -sk.Calf * 0.5f, 0), new Vector3(0.095f * cw, sk.Calf * 0.5f, 0.095f * cw), col, sm, "종아리");

            string kn = b.Shape(R.Knee);
            if (kn == "knee_ball") Piece(PrimitiveType.Sphere, knee, Vector3.zero, Vector3.one * 0.1f * cw, cover ? col : m_SkinColor * 0.95f, sm, "구체 관절 무릎");
            else if (kn == "knee_seam" && !cover) Piece(PrimitiveType.Cylinder, knee, Vector3.zero, new Vector3(0.1f * cw, 0.003f, 0.1f * cw), m_SkinColor * 0.55f, 0.1f, "무릎 이음새");

            // 발 (구두가 덮는다)
            string ft = b.Shape(R.Feet);
            float fs = b.Param("feet.size") * (ft == "feet_small" ? 0.88f : 1f);
            var ankle = new Vector3(0, -sk.Calf, 0.03f);
            if (cover)
            {
                Piece(PrimitiveType.Cube, knee, ankle, new Vector3(0.11f * fs, 0.07f, 0.18f * fs), p.Shoes, 0.3f, "구두");
                return;
            }
            if (ft == "feet_doll")
                Skin(PrimitiveType.Sphere, knee, ankle + new Vector3(0, 0.005f, 0.01f), new Vector3(0.085f, 0.065f, 0.17f) * fs, "인형 발");
            else
            {
                Skin(PrimitiveType.Cube, knee, ankle, new Vector3(0.075f, 0.055f, 0.13f) * fs, "발");
                Skin(PrimitiveType.Sphere, knee, ankle + new Vector3(0, -0.005f, 0.065f * fs), new Vector3(0.078f, 0.045f, 0.06f) * fs, "발가락");
            }
        }

        // ── 관절 표현 ─────────────────────────────

        void BuildJoints(BodyPreset b, Palette p, Skeleton sk)
        {
            string j = b.Shape(R.Joints);
            if (j == "joints_none") return;
            var seam = m_SkinColor * 0.55f;
            var metal = C(0x8A8F99);
            float neckY = sk.T(1.3f);
            void At(Transform parent, Vector3 pos, float size, bool exposed, bool vertical = false)
            {
                if (!exposed) return;
                switch (j)
                {
                    case "ball":
                        Piece(PrimitiveType.Sphere, parent, pos, Vector3.one * size * 1.05f, m_SkinColor * 0.93f, m_SkinSmooth, "구체 관절");
                        Piece(PrimitiveType.Cylinder, parent, pos, new Vector3(size * 1.07f, 0.002f, size * 1.07f), seam, 0.1f, "관절 틈");
                        break;
                    case "stitch":
                        for (int i = 0; i < 6; i++)
                        {
                            float a = i * 60f * Mathf.Deg2Rad;
                            var st = Piece(PrimitiveType.Cube, parent, pos + new Vector3(Mathf.Cos(a), 0, Mathf.Sin(a)) * size * 0.52f, new Vector3(0.004f, 0.016f, 0.004f), C(0x3A2A24), 0.1f, "바느질");
                            st.transform.localRotation = Quaternion.Euler(0, -i * 60f, 20f);
                        }
                        Piece(PrimitiveType.Cylinder, parent, pos, new Vector3(size * 1.02f, 0.0015f, size * 1.02f), seam, 0.1f, "이음새");
                        break;
                    case "screw":
                        for (int s = -1; s <= 1; s += 2)
                        {
                            var sc = Piece(PrimitiveType.Cylinder, parent, pos + new Vector3(s * size * 0.52f, 0, 0), new Vector3(size * 0.35f, 0.005f, size * 0.35f), metal, 0.8f, "나사");
                            sc.transform.localRotation = Quaternion.Euler(0, 0, 90f);
                        }
                        break;
                }
            }
            bool arms = !CoversArms(p), legs = !CoversLegs(p);
            At(Model, new Vector3(0, neckY, 0), 0.08f, true);
            foreach (var e in new[] { m_ElbowL, m_ElbowR }) At(e, Vector3.zero, 0.07f, arms);
            foreach (var w in new[] { m_WristL, m_WristR }) At(w, new Vector3(0, -0.004f, 0), 0.06f, true);
            foreach (var a in new[] { m_ArmL, m_ArmR }) At(a, Vector3.zero, 0.09f, arms);
            foreach (var k in new[] { m_KneeL, m_KneeR }) At(k, Vector3.zero, 0.09f, legs && b.Shape(R.Knee) != "knee_ball");
            foreach (var k in new[] { m_KneeL, m_KneeR }) At(k, new Vector3(0, -sk.Calf + 0.03f, 0), 0.07f, legs);
            foreach (var h in new[] { m_LegL, m_LegR }) At(h, Vector3.zero, 0.11f, legs);
        }

        // ── 표식 (위치를 고를 수 있음) ─────────────────────────────

        void BuildMarks(BodyPreset b, Palette p, Skeleton sk)
        {
            string m = b.Shape(R.Marks);
            if (m == "marks_none") return;
            int place = (int)b.Param("marks.place");
            Transform parent;
            Vector3 pos;
            Quaternion rot;
            switch (place)
            {
                case 1: parent = Model; pos = new Vector3(0.033f, sk.T(1.335f), 0.022f); rot = Quaternion.Euler(0, 55f, 0); break;
                case 2:
                    if (CoversArms(p)) return;
                    parent = m_ArmR; pos = new Vector3(0.045f, -0.04f, 0); rot = Quaternion.Euler(0, 90f, 0); break;
                case 3: parent = m_WristR; pos = new Vector3(0.0155f * b.Param("hands.size"), -0.03f, 0); rot = Quaternion.Euler(0, 90f, 0); break;
                case 4:
                    if (CoversLegs(p)) return;
                    parent = m_LegR; pos = new Vector3(0, -0.13f, 0.06f * b.Param("thigh.width") * sk.Width); rot = Quaternion.identity; break;
                default: parent = m_Head; pos = new Vector3(0.078f, -0.055f, 0.122f); rot = Quaternion.Euler(0, 32f, 0); break;
            }
            var root = new GameObject("표식").transform;
            root.SetParent(parent, false);
            root.localPosition = pos;
            root.localRotation = rot;
            var dark = new Color(0.15f, 0.13f, 0.16f);
            switch (m)
            {
                case "serial":
                    for (int i = 0; i < 4; i++)
                        Piece(PrimitiveType.Cube, root, new Vector3(-0.012f + i * 0.008f, 0, 0), new Vector3(0.0025f + (i % 2) * 0.0015f, 0.016f, 0.002f), dark, 0.1f, "일련번호");
                    break;
                case "tattoo":
                    var pink = new Color(0.85f, 0.2f, 0.5f);
                    Piece(PrimitiveType.Sphere, root, new Vector3(-0.0045f, 0.003f, 0), new Vector3(0.011f, 0.011f, 0.002f), pink, 0.1f, "문신");
                    Piece(PrimitiveType.Sphere, root, new Vector3(0.0045f, 0.003f, 0), new Vector3(0.011f, 0.011f, 0.002f), pink, 0.1f, "문신");
                    var t = Piece(PrimitiveType.Cube, root, new Vector3(0, -0.003f, 0), new Vector3(0.011f, 0.011f, 0.002f), pink, 0.1f, "문신");
                    t.transform.localRotation = Quaternion.Euler(0, 0, 45f);
                    break;
                case "scar":
                    Piece(PrimitiveType.Cube, root, Vector3.zero, new Vector3(0.03f, 0.004f, 0.002f), Color.Lerp(m_SkinColor, new Color(0.9f, 0.55f, 0.55f), 0.6f), 0.3f, "흉터", 35f);
                    break;
                case "crack":
                    Piece(PrimitiveType.Cube, root, new Vector3(-0.006f, 0.006f, 0), new Vector3(0.016f, 0.0025f, 0.002f), dark, 0.1f, "금", -50f);
                    Piece(PrimitiveType.Cube, root, new Vector3(0.002f, -0.002f, 0), new Vector3(0.012f, 0.0025f, 0.002f), dark, 0.1f, "금", 20f);
                    Piece(PrimitiveType.Cube, root, new Vector3(0.008f, -0.009f, 0), new Vector3(0.01f, 0.0025f, 0.002f), dark, 0.1f, "금", -60f);
                    break;
            }
        }

        // ── 머리 ─────────────────────────────

        void BuildHead(BodyPreset b, Palette p)
        {
            var head = m_Head;
            // 두상
            string sk = b.Shape(R.Skull);
            if (sk == "skull_round") Skin(PrimitiveType.Sphere, head, new Vector3(0, 0, -0.01f), new Vector3(0.3f, 0.3f, 0.32f), "두상");
            else Skin(PrimitiveType.Sphere, head, Vector3.zero, Vector3.one * (sk == "skull_small" ? 0.285f : 0.3f), "두상");

            // 얼굴형 (턱과 볼)
            float jaw = b.Param("face.jaw"), cheek = b.Param("face.cheek");
            string face = b.Shape(R.Face);
            // 턱은 두상 안쪽에 묻어 두고 아래쪽 윤곽(턱선)만 드러나게 한다
            Vector3 fs; float fy = -0.075f - (jaw - 1f) * 0.03f; bool cube = false;
            switch (face)
            {
                case "face_slim": fs = new Vector3(0.19f, 0.2f, 0.22f); fy -= 0.012f; break;
                case "face_square": fs = new Vector3(0.21f, 0.13f, 0.2f); cube = true; break;
                case "face_child": fs = new Vector3(0.27f, 0.16f, 0.24f); fy += 0.008f; break;
                default: fs = new Vector3(0.25f, 0.17f, 0.24f); break;
            }
            fs.x *= cheek; fs.y *= jaw;
            float fz = cube ? 0.015f : 0.0f;
            Skin(cube ? PrimitiveType.Cube : PrimitiveType.Sphere, head, new Vector3(0, fy, fz), fs, "턱");
            float faceFront = fz + fs.z * 0.5f;

            BuildEyes(b);
            BuildMouthNose(b, fy, faceFront);
            BuildEars(b);
            BuildSkinDetails(b);
            BuildHair(b);
            BuildAccessory(p.Accessory, C(b.HairColor));
        }

        static float FaceZ(float x, float y, float r = 0.15f)
        {
            float d = r * r - x * x - y * y;
            return d > 0 ? Mathf.Sqrt(d) : 0f;
        }

        void BuildEyes(BodyPreset b)
        {
            string shape = b.Shape(R.Eyes);
            string expr = b.Shape(R.Expression);
            float size = b.Param("eyes.size"), gap = b.Param("eyes.gap"), tilt = b.Param("eyes.tilt"), eh = b.Param("eyes.height");
            Vector2 sc; float baseTilt = 0f;
            switch (shape)
            {
                case "eyes_droop": sc = new Vector2(0.058f, 0.06f); baseTilt = -12f; break;
                case "eyes_sharp": sc = new Vector2(0.062f, 0.044f); baseTilt = 12f; break;
                case "eyes_glass": sc = new Vector2(0.064f, 0.072f); break;
                default: sc = new Vector2(0.055f, 0.066f); break;
            }
            sc *= size;
            var sclera = C(b.Color(BodyColors.Sclera, 0xFFFFFF));
            bool lidded = shape == "eyes_half" || expr == "expr_sleepy";
            string lash = b.Shape(R.Lashes);

            for (int side = 0; side < 2; side++)
            {
                float s = side == 0 ? -1f : 1f;
                float x = s * 0.055f * gap, y = -0.005f + eh;
                float z = FaceZ(x, y) - 0.004f;
                var eye = new GameObject(side == 0 ? "왼눈" : "오른눈").transform;
                eye.SetParent(m_Head, false);
                eye.localPosition = new Vector3(x, y, z);
                // 눈 바깥쪽 끝이 올라가는 쪽이 + 기울기
                eye.localRotation = Quaternion.Euler(0, s * 18f, s * (baseTilt + tilt));

                Piece(PrimitiveType.Sphere, eye, Vector3.zero, new Vector3(sc.x, sc.y, 0.022f), sclera, shape == "eyes_glass" ? 0.95f : 0.3f, "흰자");
                var iris = side == 0 ? b.IrisLeft : b.IrisRightEffective;
                BuildIris(eye, iris, sc);
                if (lidded)
                    Skin(PrimitiveType.Cube, eye, new Vector3(0, sc.y * 0.3f, 0.006f), new Vector3(sc.x * 1.15f, sc.y * 0.5f, 0.02f), "눈꺼풀");

                // 속눈썹
                var lc = C(b.LashColor);
                float top = lidded ? sc.y * 0.06f : sc.y * 0.47f;
                if (lash != "lash_none")
                {
                    bool longL = lash == "lash_long";
                    Piece(PrimitiveType.Cube, eye, new Vector3(0, top, 0.007f), new Vector3(sc.x * 1.08f, longL ? 0.009f : 0.006f, 0.008f), lc, 0.1f, "속눈썹");
                    if (longL || m_Detail)
                        Piece(PrimitiveType.Cube, eye, new Vector3(s * sc.x * 0.55f, top + 0.004f, 0.004f), new Vector3(longL ? 0.018f : 0.01f, 0.005f, 0.006f), lc, 0.1f, "속눈썹 꼬리", s * 35f);
                    if (lash == "lash_lower")
                        Piece(PrimitiveType.Cube, eye, new Vector3(s * sc.x * 0.12f, -sc.y * 0.47f, 0.006f), new Vector3(sc.x * 0.6f, 0.0035f, 0.006f), lc, 0.1f, "아래 속눈썹");
                }

                // 눈썹
                string brow = b.Shape(R.Brows);
                var bc = C(b.BrowColor);
                float by = y + sc.y * 0.5f + 0.03f + b.Param("brows.height");
                float bx = x * 1.02f + (brow == "brow_short" ? -s * 0.008f : 0f);
                float bz = FaceZ(bx, by) + 0.001f;
                float bt = s * b.Param("brows.tilt") + (brow == "brow_up" ? s * 14f : 0f);
                var bv = new Vector3(brow == "brow_short" ? 0.028f : 0.044f, brow == "brow_thick" ? 0.012f : 0.007f, 0.005f);
                if (brow == "brow_arch")
                {
                    Piece(PrimitiveType.Cube, m_Head, new Vector3(bx - s * 0.012f, by, bz), new Vector3(0.028f, 0.008f, 0.006f), bc, 0.1f, "눈썹", -s * 14f + bt).transform.localRotation *= Quaternion.Euler(0, s * 18f, 0);
                    Piece(PrimitiveType.Cube, m_Head, new Vector3(bx + s * 0.012f, by - 0.002f, bz - 0.002f), new Vector3(0.026f, 0.008f, 0.006f), bc, 0.1f, "눈썹", s * 16f + bt).transform.localRotation *= Quaternion.Euler(0, s * 18f, 0);
                }
                else
                {
                    var g = Piece(PrimitiveType.Cube, m_Head, new Vector3(bx, by, bz), bv, bc, 0.1f, "눈썹");
                    g.transform.localRotation = Quaternion.Euler(0, s * 18f, bt);
                }
            }
        }

        void BuildIris(Transform eye, IrisLook iris, Vector2 sc)
        {
            var ic = C(iris.Color);
            var i2 = C(iris.Color2);
            var isz = new Vector3(sc.x * 0.68f, sc.y * 0.72f, 0.012f);
            var irisPos = new Vector3(0, -sc.y * 0.06f, 0.009f);
            var pupil = new Vector3(0.014f, 0.02f, 0.006f) * (sc.x / 0.055f);
            var dark = Color.Lerp(ic, Color.black, 0.75f);
            switch (iris.Pattern)
            {
                case "glow":
                    {
                        var a = Piece(PrimitiveType.Sphere, eye, irisPos, isz, ic, 0.1f, "빛나는 눈동자");
                        a.GetComponent<Renderer>().sharedMaterial = Glow(ic);
                        var c = Piece(PrimitiveType.Sphere, eye, irisPos + new Vector3(0, 0, 0.004f), isz * 0.55f, ic, 0.1f, "빛나는 속");
                        c.GetComponent<Renderer>().sharedMaterial = Glow(Color.Lerp(ic, Color.white, 0.55f));
                        Piece(PrimitiveType.Cube, eye, irisPos + new Vector3(0, 0, 0.007f), new Vector3(0.004f, isz.y * 0.6f, 0.002f), dark, 0.1f, "세로 동공");
                        return;
                    }
                case "mech":
                    {
                        Piece(PrimitiveType.Sphere, eye, irisPos, isz, C(0x7A808A), 0.9f, "기계 눈");
                        Piece(PrimitiveType.Cylinder, eye, irisPos + new Vector3(0, 0, 0.004f), new Vector3(isz.x * 0.7f, 0.001f, isz.x * 0.7f), C(0x2A2D33), 0.8f, "렌즈 테")
                            .transform.localRotation = Quaternion.Euler(90f, 0, 0);
                        var d = Piece(PrimitiveType.Sphere, eye, irisPos + new Vector3(0, 0, 0.007f), Vector3.one * 0.012f, ic, 0.1f, "렌즈 빛");
                        d.GetComponent<Renderer>().sharedMaterial = Glow(ic);
                        return;
                    }
                case "ring":
                    Piece(PrimitiveType.Sphere, eye, irisPos, isz, i2, 0.6f, "눈동자 고리");
                    Piece(PrimitiveType.Sphere, eye, irisPos + new Vector3(0, 0, 0.002f), isz * 0.72f, ic, 0.6f, "눈동자");
                    break;
                default:
                    Piece(PrimitiveType.Sphere, eye, irisPos, isz, ic, 0.6f, "눈동자");
                    // 아래쪽을 밝게 (만화풍 눈동자)
                    Piece(PrimitiveType.Sphere, eye, irisPos + new Vector3(0, -isz.y * 0.18f, 0.002f), new Vector3(isz.x * 0.7f, isz.y * 0.45f, 0.008f), Color.Lerp(ic, Color.white, 0.3f), 0.6f, "눈동자 밝은 곳");
                    break;
            }
            var front = irisPos + new Vector3(0, 0, 0.0065f);
            switch (iris.Pattern)
            {
                case "star":
                    Piece(PrimitiveType.Sphere, eye, front, pupil * 0.6f, dark, 0.2f, "동공");
                    for (int k = 0; k < 4; k++)
                        Piece(PrimitiveType.Cube, eye, front + new Vector3(0, 0, 0.001f), new Vector3(0.026f * sc.x / 0.055f, 0.0045f, 0.002f), i2, 0.3f, "별 눈동자", k * 45f + 0.01f)
                            .transform.localScale = k % 2 == 0 ? new Vector3(0.026f * sc.x / 0.055f, 0.0045f, 0.002f) : new Vector3(0.016f * sc.x / 0.055f, 0.0035f, 0.002f);
                    break;
                case "heart":
                    Piece(PrimitiveType.Sphere, eye, front + new Vector3(-0.0055f, 0.003f, 0.001f), new Vector3(0.012f, 0.012f, 0.003f), i2, 0.3f, "하트 눈동자");
                    Piece(PrimitiveType.Sphere, eye, front + new Vector3(0.0055f, 0.003f, 0.001f), new Vector3(0.012f, 0.012f, 0.003f), i2, 0.3f, "하트 눈동자");
                    Piece(PrimitiveType.Cube, eye, front + new Vector3(0, -0.0035f, 0.0008f), new Vector3(0.012f, 0.012f, 0.003f), i2, 0.3f, "하트 눈동자", 45f);
                    break;
                default:
                    Piece(PrimitiveType.Sphere, eye, front, pupil, dark, 0.2f, "동공");
                    break;
            }
            // 반짝임
            var hl = Piece(PrimitiveType.Sphere, eye, irisPos + new Vector3(sc.x * 0.14f, sc.y * 0.17f, 0.0095f), Vector3.one * 0.011f * (sc.x / 0.055f), Color.white, 0.1f, "반짝임");
            hl.GetComponent<Renderer>().sharedMaterial = Glow(Color.white);
        }

        void BuildMouthNose(BodyPreset b, float jawY, float faceFront)
        {
            // 코
            string nose = b.Shape(R.Nose);
            float ns = b.Param("nose.size"), ny = -0.035f + b.Param("nose.height");
            float nz = FaceZ(0, ny) + 0.002f;
            switch (nose)
            {
                case "nose_dot": Skin(PrimitiveType.Sphere, m_Head, new Vector3(0, ny, nz), Vector3.one * 0.012f * ns, "코", 0.86f); break;
                case "nose_line": Skin(PrimitiveType.Cube, m_Head, new Vector3(0.002f, ny + 0.004f, nz), new Vector3(0.0035f, 0.018f, 0.004f) * ns, "코", 0.8f).transform.localRotation = Quaternion.Euler(-15f, 0, 8f); break;
                case "nose_bridge": Skin(PrimitiveType.Capsule, m_Head, new Vector3(0, ny + 0.008f, nz - 0.004f), new Vector3(0.016f, 0.022f, 0.016f) * ns, "콧등").transform.localRotation = Quaternion.Euler(-12f, 0, 0); break;
            }

            // 입
            string mouth = b.Shape(R.Mouth), expr = b.Shape(R.Expression);
            float ms = b.Param("mouth.size");
            float my = jawY + 0.002f + b.Param("mouth.height");
            float mz = Mathf.Max(faceFront, FaceZ(0, my)) + 0.002f;
            var lips = C(b.Color(BodyColors.Lips, 0xD9727F));
            float w = (mouth == "mouth_wide" ? 0.05f : 0.032f) * ms;
            if (expr == "expr_pout") w *= 0.65f;
            float th = (expr == "expr_pout" ? 0.0055f : 0.0075f) * ms;
            var mroot = new GameObject("입").transform;
            mroot.SetParent(m_Head, false);
            mroot.localPosition = new Vector3(0, my, mz);
            if (expr == "expr_smile")
            {
                Piece(PrimitiveType.Cube, mroot, new Vector3(-w * 0.25f, 0, 0), new Vector3(w * 0.55f, th, 0.005f), lips, 0.3f, "입", -14f);
                Piece(PrimitiveType.Cube, mroot, new Vector3(w * 0.25f, 0, 0), new Vector3(w * 0.55f, th, 0.005f), lips, 0.3f, "입", 14f);
            }
            else Piece(PrimitiveType.Cube, mroot, Vector3.zero, new Vector3(w, th, 0.005f), lips, 0.3f, "입");
            if (mouth == "mouth_fang")
            {
                for (int s = -1; s <= 1; s += 2)
                    Piece(PrimitiveType.Cube, mroot, new Vector3(s * w * 0.28f, -th * 0.9f, 0.0015f), new Vector3(0.005f, 0.008f, 0.003f), Color.white, 0.6f, "송곳니", 45f);
            }
            if (mouth == "mouth_seam")
            {
                for (int s = -1; s <= 1; s += 2)
                    Piece(PrimitiveType.Cube, mroot, new Vector3(s * (w * 0.5f + 0.002f), -0.016f, -0.004f), new Vector3(0.0025f, 0.03f, 0.003f), m_SkinColor * 0.45f, 0.1f, "이음선");
            }
        }

        void BuildEars(BodyPreset b)
        {
            string side = b.Shape(R.HairSide);
            if (side == "side_ear" || side == "side_long") return; // 옆머리가 귀를 가린다
            string ears = b.Shape(R.Ears);
            float es = b.Param("ears.size");
            for (int s = -1; s <= 1; s += 2)
            {
                switch (ears)
                {
                    case "ears_elf":
                        Skin(PrimitiveType.Capsule, m_Head, new Vector3(s * 0.17f, 0.012f, -0.005f), new Vector3(0.024f, 0.05f, 0.028f) * es, "뾰족 귀").transform.localRotation = Quaternion.Euler(0, 0, -s * 58f);
                        break;
                    case "ears_small":
                        Skin(PrimitiveType.Sphere, m_Head, new Vector3(s * 0.16f, -0.012f, 0f), new Vector3(0.024f, 0.042f, 0.032f) * es, "귀");
                        break;
                    default:
                        Skin(PrimitiveType.Sphere, m_Head, new Vector3(s * 0.163f, -0.01f, 0f), new Vector3(0.03f, 0.055f, 0.04f) * es, "귀");
                        if (ears == "ears_seam")
                            Piece(PrimitiveType.Cylinder, m_Head, new Vector3(s * 0.15f, -0.01f, 0f), new Vector3(0.048f, 0.0015f, 0.06f) * es, m_SkinColor * 0.5f, 0.1f, "귀 이음새", 90f);
                        break;
                }
            }
        }

        void BuildSkinDetails(BodyPreset b)
        {
            string blush = b.Shape(R.Blush);
            if (blush != "blush_none")
            {
                var bc = Color.Lerp(m_SkinColor, new Color(1f, 0.45f, 0.55f), 0.5f);
                for (int s = -1; s <= 1; s += 2)
                    Piece(PrimitiveType.Sphere, m_Head, new Vector3(s * 0.072f, -0.042f, FaceZ(0.072f, -0.042f) - 0.003f), new Vector3(0.036f, 0.016f, 0.01f), bc, 0.1f, "홍조").transform.localRotation = Quaternion.Euler(0, s * 28f, 0);
                if (blush == "blush_nose")
                    Piece(PrimitiveType.Sphere, m_Head, new Vector3(0, -0.033f, FaceZ(0, -0.033f) + 0.0005f), new Vector3(0.016f, 0.01f, 0.006f), bc, 0.1f, "코끝 홍조");
            }
            string fr = b.Shape(R.Freckles);
            var brown = Color.Lerp(m_SkinColor, new Color(0.45f, 0.28f, 0.2f), 0.6f);
            void Dot(float x, float y, float size) => Piece(PrimitiveType.Sphere, m_Head, new Vector3(x, y, FaceZ(x, y) + 0.0005f), new Vector3(size, size, 0.002f), brown, 0.1f, "점");
            switch (fr)
            {
                case "freckles":
                    if (!m_Detail) break;
                    float[] fx = { 0.05f, 0.062f, 0.075f, 0.057f, 0.07f };
                    float[] fy = { -0.028f, -0.034f, -0.03f, -0.044f, -0.046f };
                    for (int i = 0; i < fx.Length; i++) { Dot(fx[i], fy[i], 0.0045f); Dot(-fx[i], fy[i] + 0.002f, 0.0045f); }
                    break;
                case "mole_tear": Dot(-0.074f, -0.034f, 0.006f); break;
                case "mole_mouth": Dot(0.026f, -0.088f, 0.0055f); break;
            }
        }

        void BuildHair(BodyPreset b)
        {
            var hair = C(b.HairColor);
            var tip = C(b.HairTipColor);
            bool hasTip = b.HairTipColor != b.HairColor;
            var head = m_Head;
            const float sm = 0.35f;

            // 정수리 (항상)
            Piece(PrimitiveType.Sphere, head, new Vector3(0, 0.035f, -0.035f), Vector3.one * 0.335f, hair, sm, "머리카락");

            // 가닥: 끝색이 있으면 아래쪽을 끝색으로 덧칠한다
            void Strand(Vector3 pos, Vector3 scale, Quaternion rot, string name)
            {
                var t = new GameObject(name).transform;
                t.SetParent(head, false);
                t.localPosition = pos;
                t.localRotation = rot;
                Piece(PrimitiveType.Capsule, t, Vector3.zero, scale, hair, sm, name);
                if (hasTip)
                    Piece(PrimitiveType.Capsule, t, new Vector3(0, -scale.y * 0.62f, 0), new Vector3(scale.x * 1.05f, scale.y * 0.42f, scale.z * 1.05f), tip, sm, name + " 끝");
            }

            // 앞머리
            float fl = b.Param("hair_front.length");
            var bangs = new GameObject("앞머리").transform;
            bangs.SetParent(head, false);
            bangs.localPosition = new Vector3(0, 0.15f, 0.03f);
            m_Bangs = bangs;
            switch (b.Shape(R.HairFront))
            {
                case "front_swept":
                    Piece(PrimitiveType.Sphere, bangs, new Vector3(0.015f, -0.055f - (fl - 1f) * 0.04f, 0), new Vector3(0.31f, 0.18f * fl, 0.28f), hair, sm, "옆으로 넘긴 앞머리", 14f);
                    break;
                case "front_parted":
                    Piece(PrimitiveType.Sphere, bangs, new Vector3(-0.06f, -0.06f - (fl - 1f) * 0.04f, 0), new Vector3(0.19f, 0.17f * fl, 0.27f), hair, sm, "갈라진 앞머리", -12f);
                    Piece(PrimitiveType.Sphere, bangs, new Vector3(0.06f, -0.06f - (fl - 1f) * 0.04f, 0), new Vector3(0.19f, 0.17f * fl, 0.27f), hair, sm, "갈라진 앞머리", 12f);
                    break;
                case "front_spiky":
                    Piece(PrimitiveType.Sphere, bangs, new Vector3(0, -0.045f, -0.005f), new Vector3(0.3f, 0.14f, 0.27f), hair, sm, "앞머리");
                    for (int i = -1; i <= 1; i++)
                        Piece(PrimitiveType.Capsule, bangs, new Vector3(i * 0.05f, -0.09f - (fl - 1f) * 0.03f, 0.1f - Mathf.Abs(i) * 0.015f), new Vector3(0.032f, 0.04f * fl, 0.03f), hair, sm, "삐친 앞머리", i * 12f);
                    break;
                case "front_none":
                    break;
                default:
                    Piece(PrimitiveType.Sphere, bangs, new Vector3(0, -0.055f - (fl - 1f) * 0.04f, 0), new Vector3(0.31f, 0.18f * fl, 0.28f), hair, sm, "앞머리");
                    break;
            }
            m_BangsScale = bangs.localScale;

            // 옆머리
            float sl = b.Param("hair_side.length");
            for (int s = -1; s <= 1; s += 2)
            {
                switch (b.Shape(R.HairSide))
                {
                    case "side_short": Strand(new Vector3(s * 0.138f, -0.035f, 0.03f), new Vector3(0.065f, 0.075f * sl, 0.075f), Quaternion.Euler(0, 0, s * 4f), "옆머리"); break;
                    case "side_ear": Strand(new Vector3(s * 0.142f, -0.07f, 0.02f), new Vector3(0.08f, 0.12f * sl, 0.09f), Quaternion.Euler(0, 0, s * 3f), "옆머리"); break;
                    case "side_long": Strand(new Vector3(s * 0.13f, -0.08f - 0.12f * sl, 0.035f), new Vector3(0.07f, 0.24f * sl, 0.075f), Quaternion.Euler(0, 0, s * 2f), "옆머리"); break;
                }
            }

            // 뒷머리
            float bl = b.Param("hair_back.length"), tie = b.Param("hair_back.tie");
            switch (b.Shape(R.HairBack))
            {
                case "pony":
                    Piece(PrimitiveType.Sphere, head, new Vector3(0, 0.11f + tie, -0.17f), Vector3.one * 0.09f, hair * 0.85f, sm, "묶음");
                    Strand(new Vector3(0, -0.09f + tie - (bl - 1f) * 0.2f, -0.22f), new Vector3(0.1f, 0.2f * bl, 0.1f), Quaternion.Euler(18f, 0, 0), "포니테일");
                    break;
                case "bob":
                    Piece(PrimitiveType.Sphere, head, new Vector3(0, -0.05f - (bl - 1f) * 0.1f, -0.04f), new Vector3(0.35f, 0.22f * bl, 0.33f), hair, sm, "단발");
                    break;
                case "long":
                    Strand(new Vector3(0, -0.25f - (bl - 1f) * 0.3f, -0.12f), new Vector3(0.3f, 0.3f * bl, 0.1f), Quaternion.identity, "긴 머리");
                    break;
                case "buns":
                    Piece(PrimitiveType.Capsule, head, new Vector3(0, -0.15f, -0.11f), new Vector3(0.24f, 0.16f, 0.09f), hair, sm, "뒷머리");
                    for (int s = -1; s <= 1; s += 2)
                        Piece(PrimitiveType.Sphere, head, new Vector3(s * 0.1f, 0.2f + tie, -0.04f), Vector3.one * 0.12f * Mathf.Lerp(1f, bl, 0.5f), hair, sm, "똥머리");
                    break;
                default: // 양갈래
                    Piece(PrimitiveType.Capsule, head, new Vector3(0, -0.17f, -0.11f), new Vector3(0.26f, 0.2f, 0.1f), hair, sm, "뒷머리");
                    for (int s = -1; s <= 1; s += 2)
                        Strand(new Vector3(s * 0.19f, -0.11f + tie - (bl - 1f) * 0.2f, -0.06f), new Vector3(0.09f, 0.21f * bl, 0.09f), Quaternion.Euler(0, 0, s * 14f), "양갈래");
                    break;
            }

            // 바보털
            m_Tufts.Clear();
            string tuft = b.Shape(R.HairTuft);
            if (tuft != "tuft_none")
            {
                m_Tufts.Add(Piece(PrimitiveType.Capsule, head, new Vector3(0.01f, 0.19f, 0.02f), new Vector3(0.018f, 0.045f, 0.018f), hair, sm, "바보털", -25f));
                m_Tufts[0].transform.localRotation *= Quaternion.Euler(-30f, 0, 0);
                if (tuft == "tuft_two")
                {
                    m_Tufts.Add(Piece(PrimitiveType.Capsule, head, new Vector3(-0.02f, 0.185f, 0.005f), new Vector3(0.016f, 0.04f, 0.016f), hair, sm, "바보털", 30f));
                    m_Tufts[1].transform.localRotation *= Quaternion.Euler(-20f, 0, 0);
                }
            }
        }

        /// <summary>모자를 쓰면 바보털을 숨기고 앞머리를 눌린 모양(납작하게)으로 바꾼다.</summary>
        void ApplyHatHiding(bool hat)
        {
            foreach (var t in m_Tufts) if (t != null) t.SetActive(!hat);
            if (m_Bangs != null) m_Bangs.localScale = hat ? new Vector3(m_BangsScale.x * 1.02f, m_BangsScale.y * 0.8f, m_BangsScale.z) : m_BangsScale;
        }

        void BuildAccessory(int acc, Color hair)
        {
            var h = m_Head;
            switch (acc)
            {
                case 1: // 큰 리본
                    var red = new Color(0.9f, 0.2f, 0.3f);
                    var l = Prim.Box(h, new Vector3(-0.07f, 0.19f, -0.06f), new Vector3(0.12f, 0.08f, 0.03f), red, false, "리본");
                    l.transform.localRotation = Quaternion.Euler(0, 0, 20f);
                    var r = Prim.Box(h, new Vector3(0.07f, 0.19f, -0.06f), new Vector3(0.12f, 0.08f, 0.03f), red, false, "리본");
                    r.transform.localRotation = Quaternion.Euler(0, 0, -20f);
                    Prim.Box(h, new Vector3(0, 0.19f, -0.06f), new Vector3(0.04f, 0.05f, 0.04f), red * 0.8f, false, "리본 매듭");
                    break;
                case 2: // 고양이 귀
                    for (int s = -1; s <= 1; s += 2)
                    {
                        var ear = Prim.Box(h, new Vector3(0.1f * s, 0.19f, 0f), new Vector3(0.07f, 0.09f, 0.03f), hair, false, "고양이 귀");
                        ear.transform.localRotation = Quaternion.Euler(0, 0, -25f * s + 45f);
                        Prim.Box(ear.transform, new Vector3(0, -0.05f, 0.55f), new Vector3(0.6f, 0.6f, 0.2f), new Color(1f, 0.75f, 0.8f), false, "귀 안쪽");
                    }
                    break;
                case 3: // 안경
                    var frame = new Color(0.15f, 0.12f, 0.12f);
                    float gap = m_Body.Param("eyes.gap"), ey = -0.005f + m_Body.Param("eyes.height");
                    for (int s = -1; s <= 1; s += 2)
                        Prim.Make(PrimitiveType.Cylinder, h, new Vector3(0.055f * gap * s, ey, 0.155f), new Vector3(0.075f, 0.004f, 0.075f), frame, false, "안경알")
                            .transform.localRotation = Quaternion.Euler(90, 0, 0);
                    Prim.Box(h, new Vector3(0, ey + 0.005f, 0.156f), new Vector3(0.04f, 0.008f, 0.008f), frame, false, "안경 다리");
                    break;
                case 4: // 꽃 머리핀
                    var petal = new Color(1f, 0.85f, 0.4f);
                    for (int i = 0; i < 5; i++)
                    {
                        float a = i * 72f * Mathf.Deg2Rad;
                        Prim.Make(PrimitiveType.Sphere, h, new Vector3(0.13f + Mathf.Cos(a) * 0.025f, 0.13f + Mathf.Sin(a) * 0.025f, 0.08f), Vector3.one * 0.03f, petal, false, "꽃잎");
                    }
                    Prim.Make(PrimitiveType.Sphere, h, new Vector3(0.13f, 0.13f, 0.085f), Vector3.one * 0.025f, new Color(0.95f, 0.5f, 0.2f), false, "꽃술");
                    break;
            }
        }

        // ── 전투 중 손상 표시 ─────────────────────────────

        readonly GameObject[][] m_Wounds = new GameObject[7][];
        float m_NextWoundCheck;

        /// <summary>부위 체력이 낮을수록 그 부위에 금이 늘어난다. 치료하면 사라진다.</summary>
        void UpdateWounds()
        {
            if (m_Owner == null || m_Owner.Health == null || Time.time < m_NextWoundCheck) return;
            m_NextWoundCheck = Time.time + 0.3f;
            var parts = m_Owner.Health.Parts;
            for (int i = 0; i < parts.Length && i < 7; i++)
            {
                float frac = parts[i].Max > 0 ? parts[i].Current / parts[i].Max : 1f;
                int want = frac >= 0.75f ? 0 : frac >= 0.5f ? 1 : frac >= 0.25f ? 2 : 3;
                if (want > 0 && m_Wounds[i] == null) m_Wounds[i] = MakeWounds((BodyPartType)i);
                if (m_Wounds[i] == null) continue;
                for (int k = 0; k < m_Wounds[i].Length; k++) m_Wounds[i][k].SetActive(k < want);
            }
        }

        GameObject[] MakeWounds(BodyPartType part)
        {
            Transform parent;
            Vector3 at;
            float r;
            switch (part)
            {
                case BodyPartType.Head: parent = m_Head; at = new Vector3(0.05f, 0.04f, 0.13f); r = 0.03f; break;
                case BodyPartType.Chest: parent = Model; at = new Vector3(0.04f, m_Sk.T(1.12f), 0.1f * m_Sk.Width); r = 0.04f; break;
                case BodyPartType.Stomach: parent = Model; at = new Vector3(-0.03f, m_Sk.T(0.93f), 0.088f * m_Sk.Width); r = 0.03f; break;
                case BodyPartType.LeftArm: parent = m_ElbowL; at = new Vector3(0, -0.06f, 0.036f); r = 0.025f; break;
                case BodyPartType.RightArm: parent = m_ElbowR; at = new Vector3(0, -0.06f, 0.036f); r = 0.025f; break;
                case BodyPartType.LeftLeg: parent = m_LegL; at = new Vector3(0, -0.2f, 0.062f); r = 0.035f; break;
                default: parent = m_LegR; at = new Vector3(0, -0.2f, 0.062f); r = 0.035f; break;
            }
            var dark = new Color(0.12f, 0.1f, 0.12f);
            var list = new GameObject[3];
            for (int k = 0; k < 3; k++)
            {
                var g = new GameObject("손상 " + k);
                g.transform.SetParent(parent, false);
                g.transform.localPosition = at + new Vector3((k - 1) * r * 0.7f, (k % 2) * r * 0.6f - r * 0.3f, 0.002f * k);
                Piece(PrimitiveType.Cube, g.transform, new Vector3(-0.004f, 0.004f, 0), new Vector3(0.014f, 0.0025f, 0.003f), dark, 0.1f, "금", -50f + k * 20f);
                Piece(PrimitiveType.Cube, g.transform, new Vector3(0.004f, -0.003f, 0), new Vector3(0.012f, 0.0025f, 0.003f), dark, 0.1f, "금", 25f - k * 10f);
                g.SetActive(false);
                list[k] = g;
            }
            return list;
        }
    }
}
