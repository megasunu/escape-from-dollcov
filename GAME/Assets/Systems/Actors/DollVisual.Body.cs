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

        /// <summary>기본 도형 조각 (만화풍 재질). 작은 조각은 외곽선을 생략한다.</summary>
        GameObject Piece(PrimitiveType type, Transform parent, Vector3 pos, Vector3 scale, Color c, float smooth = 0.1f, string name = null, float rotZ = 0f, bool skin = false)
        {
            var go = Prim.Make(type, parent, pos, scale, c, false, name);
            float sz = Mathf.Max(Mathf.Abs(scale.x), Mathf.Max(Mathf.Abs(scale.y), Mathf.Abs(scale.z)));
            go.GetComponent<Renderer>().sharedMaterial = Mats.Toon(c, Outline(sz), smooth > 0.7f ? 1f : 0f, skin);
            if (rotZ != 0f) go.transform.localRotation = Quaternion.Euler(0, 0, rotZ);
            return go;
        }

        static float Outline(float size) => size >= 0.06f ? 0.0032f : size >= 0.028f ? 0.002f : 0f;

        GameObject Skin(PrimitiveType type, Transform parent, Vector3 pos, Vector3 scale, string name = null, float tint = 1f)
            => Piece(type, parent, pos, scale, m_SkinColor * tint, m_SkinSmooth, name, 0f, true);

        /// <summary>곡면 조각 (MeshKit).</summary>
        GameObject Surf(Mesh mesh, Transform parent, Vector3 pos, Quaternion rot, Color c, string name, bool skin = false, float outline = 0.0032f, float gloss = 0f)
            => MeshKit.Make(mesh, parent, pos, rot, Mats.Toon(c, outline, gloss, skin), name);

        GameObject SkinSurf(Mesh mesh, Transform parent, Vector3 pos, string name)
            => MeshKit.Make(mesh, parent, pos, Quaternion.identity, Mats.Toon(m_SkinColor, 0.0032f, m_SkinSmooth > 0.7f ? 1f : 0f, true), name);

        /// <summary>얼굴 그림 한 장 (사각 판). flip 이면 좌우를 뒤집는다.</summary>
        GameObject Decal(Texture2D tex, Transform parent, Vector3 pos, Vector2 size, float yaw, float roll, bool flip, string name)
        {
            var go = GameObject.CreatePrimitive(PrimitiveType.Quad);
            go.name = name;
            Object.DestroyImmediate(go.GetComponent<Collider>());
            go.transform.SetParent(parent, false);
            go.transform.localPosition = pos;
            go.transform.localRotation = Quaternion.Euler(0, 180f + yaw, 0) * Quaternion.Euler(0, 0, roll);
            go.transform.localScale = new Vector3(flip ? -size.x : size.x, size.y, 1f);
            var r = go.GetComponent<Renderer>();
            r.sharedMaterial = FacePaint.Material(tex);
            r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            r.receiveShadows = false;
            return go;
        }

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
            var lower = p.Bare ? s_Suit : p.OutfitAccent;

            // 골반 (치마 속), 허리에서 가슴까지 (곡면)
            Surf(MeshKit.Loft(new[] { new Vector3(0, sk.T(0.69f), 0), new Vector3(0, sk.T(0.79f), 0), new Vector3(0, sk.T(0.9f), 0) },
                new[] { new Vector2(0.118f * hips * w, 0.088f * w), new Vector2(0.136f * hips * w, 0.1f * w), new Vector2(0.11f * waist * w, 0.083f * w) }), Model, Vector3.zero, Quaternion.identity, lower, "골반");
            Surf(MeshKit.Loft(new[] { new Vector3(0, sk.T(0.87f), 0), new Vector3(0, sk.T(0.95f), 0), new Vector3(0, sk.T(1.05f), 0.004f), new Vector3(0, sk.T(1.15f), 0.004f), new Vector3(0, sk.T(1.24f), 0), new Vector3(0, sk.T(1.3f), 0) },
                new[] { new Vector2(0.112f * waist * w, 0.083f * w), new Vector2(0.104f * waist * w, 0.08f * w), new Vector2(0.128f * w, 0.096f * w * chest), new Vector2(0.14f * w, 0.1f * w * chest), new Vector2(0.135f * w, 0.082f * w), new Vector2(0.09f * w, 0.06f * w) }),
                Model, Vector3.zero, Quaternion.identity, top, "몸통");

            // 어깨 (둥근 어깨 끝)
            string sh = b.Shape(R.Shoulders);
            bool cover = CoversArms(p);
            for (int s = -1; s <= 1; s += 2)
            {
                var pos = new Vector3(s * (sk.ShoulderX - 0.03f), sk.T(1.245f), 0);
                var c = cover ? top : m_SkinColor;
                if (sh == "shoulders_square") Piece(PrimitiveType.Cube, Model, pos, new Vector3(0.085f, 0.065f, 0.085f) * w, c, cover ? 0.1f : m_SkinSmooth, "어깨", 0f, !cover);
                else Piece(PrimitiveType.Sphere, Model, pos, Vector3.one * (sh == "shoulders_narrow" ? 0.078f : 0.088f) * w, c, cover ? 0.1f : m_SkinSmooth, "어깨", 0f, !cover);
            }

            // 목
            float nl = b.Param("neck.length"), nw = b.Param("neck.width") * (b.Shape(R.Neck) == "neck_thin" ? 0.85f : 1f);
            SkinSurf(MeshKit.Loft(new[] { new Vector3(0, sk.T(1.26f), -0.005f), new Vector3(0, sk.HeadY - 0.09f, 0f) },
                new[] { new Vector2(0.042f * nw, 0.038f * nw), new Vector2(0.034f * nw, 0.032f * nw) }), Model, Vector3.zero, "목");
            float neckY = sk.T(1.335f) + (nl - 1f) * 0.025f * sk.Height;
            if (b.Shape(R.Neck) == "neck_seam")
                Piece(PrimitiveType.Cylinder, Model, new Vector3(0, neckY, 0), new Vector3(0.076f * nw, 0.003f, 0.07f * nw), m_SkinColor * 0.55f, 0.1f, "목 이음새");

            if (p.Bare) return;
            // 임시 의상: 주름치마와 가슴 리본
            Surf(MeshKit.Skirt(0.12f * hips * w, 0.25f * hips * w, 0.2f * sk.Height, 10, 0.012f, 0.82f), Model, new Vector3(0, sk.T(0.885f), 0), Quaternion.identity, p.OutfitAccent, "치마", false, 0.0032f);
            var red = new Color(0.85f, 0.15f, 0.25f);
            float rz = 0.1f * w * chest + 0.004f;
            for (int s = -1; s <= 1; s += 2)
            {
                var wing = Piece(PrimitiveType.Sphere, Model, new Vector3(s * 0.035f, sk.T(1.235f), rz), new Vector3(0.06f, 0.038f, 0.02f), red, 0.1f, "리본");
                wing.transform.localRotation = Quaternion.Euler(0, 0, s * 18f);
                var tail = Piece(PrimitiveType.Capsule, Model, new Vector3(s * 0.022f, sk.T(1.19f), rz - 0.002f), new Vector3(0.018f, 0.035f, 0.01f), red * 0.9f, 0.1f, "리본 끈");
                tail.transform.localRotation = Quaternion.Euler(0, 0, s * 20f);
            }
            Piece(PrimitiveType.Sphere, Model, new Vector3(0, sk.T(1.235f), rz + 0.004f), new Vector3(0.022f, 0.026f, 0.02f), red * 0.8f, 0.1f, "리본 매듭");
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
            var armMat = Mats.Toon(col, 0.0028f, 0f, !cover);
            MeshKit.Make(MeshKit.Loft(new[] { new Vector3(0, 0.01f, 0), new Vector3(0, -sk.UpperArm * 0.45f, 0), new Vector3(0, -sk.UpperArm, 0) },
                new[] { new Vector2(0.041f * uw, 0.04f * uw), new Vector2(0.038f * uw, 0.037f * uw), new Vector2(0.031f * uw, 0.031f * uw) }), shoulder, Vector3.zero, Quaternion.identity, armMat, "위팔");
            float fw = b.Param("forearm.width") * (b.Shape(R.Forearm) == "farm_thin" ? 0.86f : 1f) * sk.Width;
            MeshKit.Make(MeshKit.Loft(new[] { new Vector3(0, 0.005f, 0), new Vector3(0, -sk.Forearm * 0.35f, 0), new Vector3(0, -sk.Forearm + 0.005f, 0) },
                new[] { new Vector2(0.032f * fw, 0.031f * fw), new Vector2(0.032f * fw, 0.03f * fw), new Vector2(0.023f * fw, 0.021f * fw) }), elbow, Vector3.zero, Quaternion.identity, armMat, "아래팔");
            if (cover) Piece(PrimitiveType.Cylinder, elbow, new Vector3(0, -sk.Forearm + 0.02f, 0), new Vector3(0.062f * fw, 0.012f, 0.06f * fw), p.OutfitAccent, 0.1f, "소맷단");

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
            MeshKit.Make(MeshKit.Loft(new[] { new Vector3(0, 0f, 0), new Vector3(0, -0.03f, 0), new Vector3(0, -0.058f, 0) },
                new[] { new Vector2(0.012f, 0.024f), new Vector2(0.015f, 0.031f), new Vector2(0.013f, 0.03f) }, 12), hand, Vector3.zero, Quaternion.identity, Mats.Toon(col, 0.002f, mech ? 1f : 0f, !mech), "손바닥");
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
            var legMat = Mats.Toon(col, 0.0032f, cover ? 0.6f : 0f, !cover);
            MeshKit.Make(MeshKit.Loft(new[] { new Vector3(0, 0.03f, 0), new Vector3(0, -sk.Thigh * 0.4f, 0.004f), new Vector3(0, -sk.Thigh, 0) },
                new[] { new Vector2(0.064f * tw, 0.066f * tw), new Vector2(0.057f * tw, 0.06f * tw), new Vector2(0.041f * tw, 0.043f * tw) }), hip, Vector3.zero, Quaternion.identity, legMat, "허벅지");
            float cw = b.Param("calf.width") * (b.Shape(R.Calf) == "calf_thin" ? 0.88f : 1f) * sk.Width;
            MeshKit.Make(MeshKit.Loft(new[] { new Vector3(0, 0.01f, 0), new Vector3(0, -sk.Calf * 0.3f, -0.006f), new Vector3(0, -sk.Calf * 0.75f, 0), new Vector3(0, -sk.Calf + 0.01f, 0) },
                new[] { new Vector2(0.041f * cw, 0.042f * cw), new Vector2(0.045f * cw, 0.048f * cw), new Vector2(0.03f * cw, 0.031f * cw), new Vector2(0.025f * cw, 0.026f * cw) }), knee, Vector3.zero, Quaternion.identity, legMat, "종아리");

            string kn = b.Shape(R.Knee);
            if (kn == "knee_ball") Piece(PrimitiveType.Sphere, knee, Vector3.zero, Vector3.one * 0.085f * cw, cover ? col : m_SkinColor * 0.95f, sm, "구체 관절 무릎", 0f, !cover);
            else if (kn == "knee_seam" && !cover) Piece(PrimitiveType.Cylinder, knee, Vector3.zero, new Vector3(0.084f * cw, 0.003f, 0.084f * cw), m_SkinColor * 0.55f, 0.1f, "무릎 이음새");

            // 발 (구두가 덮는다)
            string ft = b.Shape(R.Feet);
            float fs = b.Param("feet.size") * (ft == "feet_small" ? 0.88f : 1f);
            float ay = -sk.Calf - 0.005f;
            if (cover)
            {
                Surf(MeshKit.Loft(new[] { new Vector3(0, ay + 0.01f, -0.05f * fs), new Vector3(0, ay, 0.02f * fs), new Vector3(0, ay - 0.008f, 0.1f * fs) },
                    new[] { new Vector2(0.042f * fs, 0.04f), new Vector2(0.046f * fs, 0.034f), new Vector2(0.038f * fs, 0.024f) }, 14, null, Vector3.right),
                    knee, Vector3.zero, Quaternion.identity, p.Shoes, "구두", false, 0.003f, 1f);
                return;
            }
            float flat = ft == "feet_doll" ? 1.15f : 1f;
            SkinSurf(MeshKit.Loft(new[] { new Vector3(0, ay + 0.012f, -0.04f * fs), new Vector3(0, ay, 0.02f * fs), new Vector3(0, ay - 0.008f, 0.09f * fs) },
                new[] { new Vector2(0.032f * fs, 0.034f * flat), new Vector2(0.036f * fs, 0.026f * flat), new Vector2(0.034f * fs, 0.018f * flat) }, 14, null, Vector3.right), knee, Vector3.zero, ft == "feet_doll" ? "인형 발" : "발");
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

        float m_HeadR = 0.15f, m_Taper = 0.8f, m_Jaw = 1f, m_Cheek = 1f, m_Back = 1f;

        /// <summary>두상 앞면에서 (x, y) 자리의 높이. 얼굴 그림을 이 위에 붙인다.</summary>
        float FaceZ(float x, float y) => MeshKit.HeadFrontZ(x, y, m_HeadR, m_Taper, m_Jaw, m_Cheek, m_Back);

        void BuildHead(BodyPreset b, Palette p)
        {
            // 두상과 얼굴형은 하나의 곡면 (아래쪽이 턱으로 좁아짐)
            string sk = b.Shape(R.Skull);
            m_HeadR = sk == "skull_small" ? 0.143f : 0.15f;
            m_Back = sk == "skull_round" ? 1.08f : 1f;
            switch (b.Shape(R.Face))
            {
                case "face_slim": m_Taper = 0.6f; m_Jaw = 1.12f; break;
                case "face_square": m_Taper = 0.9f; m_Jaw = 0.96f; break;
                case "face_child": m_Taper = 0.86f; m_Jaw = 0.86f; break;
                default: m_Taper = 0.76f; m_Jaw = 1.02f; break;
            }
            m_Jaw *= b.Param("face.jaw");
            m_Cheek = b.Param("face.cheek");
            SkinSurf(MeshKit.Head(m_HeadR, m_Taper, m_Jaw, m_Cheek, m_Back), m_Head, Vector3.zero, "두상");

            BuildEyes(b);
            BuildMouthNose(b);
            BuildEars(b);
            BuildSkinDetails(b);
            BuildHair(b);
            BuildAccessory(p.Accessory, C(b.HairColor));
        }

        void BuildEyes(BodyPreset b)
        {
            string shape = b.Shape(R.Eyes);
            string expr = b.Shape(R.Expression);
            float size = b.Param("eyes.size"), gap = b.Param("eyes.gap"), tilt = b.Param("eyes.tilt"), eh = b.Param("eyes.height");
            float wk = shape == "eyes_sharp" ? 1.08f : shape == "eyes_glass" ? 1.06f : 1f;
            var sclera = C(b.Color(BodyColors.Sclera, 0xFFFFFF));
            var lash = C(b.LashColor);
            string brow = b.Shape(R.Brows);
            var browTex = FacePaint.Brow(brow, C(b.BrowColor));

            for (int side = 0; side < 2; side++)
            {
                float s = side == 0 ? -1f : 1f;
                float x = s * 0.056f * gap, y = -0.012f + eh;
                var iris = side == 0 ? b.IrisLeft : b.IrisRightEffective;
                var spec = new FacePaint.EyeSpec
                {
                    Shape = shape, Pattern = iris.Pattern, Iris = C(iris.Color), Iris2 = C(iris.Color2), Sclera = sclera, Lash = lash,
                    Lashes = b.Shape(R.Lashes), Sleepy = expr == "expr_sleepy",
                };
                float yaw = s * 22f;
                Decal(FacePaint.Eye(spec), m_Head, new Vector3(x, y, FaceZ(x, y) + 0.004f), new Vector2(0.088f * wk, 0.084f) * size, yaw, -s * tilt, side == 1, side == 0 ? "왼눈" : "오른눈");

                // 빛나는 눈은 은은한 빛 점을 덧붙인다
                if (iris.Pattern == "glow" || iris.Pattern == "mech")
                {
                    var g = Prim.Make(PrimitiveType.Sphere, m_Head, new Vector3(x, y - 0.004f, FaceZ(x, y) + 0.002f), new Vector3(0.016f, 0.016f, 0.004f) * size, C(iris.Color), false, "눈빛");
                    g.GetComponent<Renderer>().sharedMaterial = Glow(Color.Lerp(C(iris.Color), Color.white, 0.3f));
                }

                // 눈썹
                float by = y + 0.052f * size + b.Param("brows.height");
                float bx = x * 1.02f + (brow == "brow_short" ? -s * 0.006f : 0f);
                Decal(browTex, m_Head, new Vector3(bx, by, FaceZ(bx, by) + 0.003f), new Vector2(0.06f, 0.03f), yaw, -s * b.Param("brows.tilt"), side == 1, "눈썹");
            }
        }

        void BuildMouthNose(BodyPreset b)
        {
            // 코: 작은 점·선 (만화풍이라 아주 작게)
            string nose = b.Shape(R.Nose);
            float ns = b.Param("nose.size"), ny = -0.05f + b.Param("nose.height");
            float nz = FaceZ(0, ny);
            switch (nose)
            {
                case "nose_dot": Skin(PrimitiveType.Sphere, m_Head, new Vector3(0, ny, nz), new Vector3(0.008f, 0.006f, 0.006f) * ns, "코", 0.82f); break;
                case "nose_line": Skin(PrimitiveType.Cube, m_Head, new Vector3(0.002f, ny + 0.004f, nz), new Vector3(0.0025f, 0.012f, 0.003f) * ns, "코", 0.72f).transform.localRotation = Quaternion.Euler(-15f, 0, 10f); break;
                case "nose_bridge": Skin(PrimitiveType.Capsule, m_Head, new Vector3(0, ny + 0.006f, nz - 0.004f), new Vector3(0.012f, 0.016f, 0.012f) * ns, "콧등").transform.localRotation = Quaternion.Euler(-14f, 0, 0); break;
            }

            // 입
            float ms = b.Param("mouth.size");
            float my = -0.085f * m_Jaw + b.Param("mouth.height");
            var lips = C(b.Color(BodyColors.Lips, 0xD9727F));
            Decal(FacePaint.Mouth(b.Shape(R.Mouth), b.Shape(R.Expression), lips), m_Head, new Vector3(0, my, FaceZ(0, my) + 0.003f), new Vector2(0.06f, 0.04f) * ms, 0f, 0f, false, "입");
        }

        void BuildEars(BodyPreset b)
        {
            string side = b.Shape(R.HairSide);
            if (side == "side_ear" || side == "side_long") return; // 옆머리가 귀를 가린다
            string ears = b.Shape(R.Ears);
            float es = b.Param("ears.size");
            float ex = m_HeadR + 0.02f;
            for (int s = -1; s <= 1; s += 2)
            {
                switch (ears)
                {
                    case "ears_elf":
                        Skin(PrimitiveType.Capsule, m_Head, new Vector3(s * (ex + 0.018f), 0f, -0.01f), new Vector3(0.022f, 0.05f, 0.026f) * es, "뾰족 귀").transform.localRotation = Quaternion.Euler(0, 0, -s * 62f);
                        break;
                    case "ears_small":
                        Skin(PrimitiveType.Sphere, m_Head, new Vector3(s * ex, -0.02f, -0.005f), new Vector3(0.022f, 0.04f, 0.03f) * es, "귀");
                        break;
                    default:
                        Skin(PrimitiveType.Sphere, m_Head, new Vector3(s * ex, -0.018f, -0.005f), new Vector3(0.028f, 0.052f, 0.036f) * es, "귀");
                        if (ears == "ears_seam")
                            Piece(PrimitiveType.Cylinder, m_Head, new Vector3(s * (ex - 0.012f), -0.018f, -0.005f), new Vector3(0.046f, 0.0015f, 0.056f) * es, m_SkinColor * 0.5f, 0.1f, "귀 이음새", 90f);
                        break;
                }
            }
        }

        void BuildSkinDetails(BodyPreset b)
        {
            string blush = b.Shape(R.Blush);
            if (blush != "blush_none")
            {
                var bc = Color.Lerp(m_SkinColor, new Color(1f, 0.35f, 0.45f), 0.65f);
                var tex = FacePaint.Blush(bc);
                for (int s = -1; s <= 1; s += 2)
                {
                    float x = s * 0.074f, y = -0.05f;
                    Decal(tex, m_Head, new Vector3(x, y, FaceZ(x, y) + 0.002f), new Vector2(0.05f, 0.032f), s * 32f, 0f, s > 0, "홍조");
                }
                if (blush == "blush_nose")
                    Decal(tex, m_Head, new Vector3(0, -0.047f, FaceZ(0, -0.047f) + 0.003f), new Vector2(0.026f, 0.016f), 0f, 0f, false, "코끝 홍조");
            }
            string fr = b.Shape(R.Freckles);
            var brown = Color.Lerp(m_SkinColor, new Color(0.45f, 0.28f, 0.2f), 0.6f);
            void Dot(float x, float y, float size) => Piece(PrimitiveType.Sphere, m_Head, new Vector3(x, y, FaceZ(x, y) + 0.0005f), new Vector3(size, size, 0.002f), brown, 0.1f, "점");
            switch (fr)
            {
                case "freckles":
                    if (!m_Detail) break;
                    float[] fx = { 0.05f, 0.062f, 0.075f, 0.057f, 0.07f };
                    float[] fy = { -0.04f, -0.046f, -0.042f, -0.056f, -0.058f };
                    for (int i = 0; i < fx.Length; i++) { Dot(fx[i], fy[i], 0.004f); Dot(-fx[i], fy[i] + 0.002f, 0.004f); }
                    break;
                case "mole_tear": Dot(-0.07f, -0.05f, 0.005f); break;
                case "mole_mouth": Dot(0.024f, -0.095f * m_Jaw, 0.0045f); break;
            }
        }

        // ── 머리카락 (가닥) ─────────────────────────────

        Material m_HairMat, m_HairCapMat;
        Color m_HairC, m_TipC;

        /// <summary>머리 겉면 위의 한 점 (방향 d, 머리카락 두께만큼 띄움).</summary>
        Vector3 OnScalp(Vector3 d, float lift = 0.018f) => d.normalized * (m_HeadR + lift);

        void Strand(Transform parent, Vector3 p0, Vector3 p1, Vector3 p2, Vector3 p3, float width, float thick, Vector3 side, string name, bool tipColor = true)
        {
            var mesh = MeshKit.Strand(p0, p1, p2, p3, width, thick, side, m_HairC, tipColor ? m_TipC : m_HairC, m_Detail ? 9 : 6);
            MeshKit.Make(mesh, parent, Vector3.zero, Quaternion.identity, m_HairMat, name);
        }

        void BuildHair(BodyPreset b)
        {
            m_HairC = C(b.HairColor);
            m_TipC = C(b.HairTipColor);
            var line = Color.Lerp(m_HairC * 0.38f, new Color(0.2f, 0.1f, 0.14f), 0.35f);
            m_HairMat = Mats.Toon(Color.white, 0.0026f, 0f, false, true, true, 0.3f, line);
            m_HairCapMat = Mats.Toon(m_HairC, 0.0032f, 0f, false, true, false, 0.3f, line);
            var head = m_Head;
            float R0 = m_HeadR;

            // 정수리 덮개 (얼굴 앞은 비움)
            MeshKit.Make(MeshKit.Head(R0 + 0.014f, 1f, 0.92f, 1f, 1.04f), head, new Vector3(0, 0.022f, -0.022f), Quaternion.identity, m_HairCapMat, "머리카락");

            // ── 앞머리 ──
            float fl = b.Param("hair_front.length");
            var bangs = new GameObject("앞머리").transform;
            bangs.SetParent(head, false);
            m_Bangs = bangs;
            string front = b.Shape(R.HairFront);
            if (front != "front_none")
            {
                int n = m_Detail ? 9 : 6;
                for (int i = 0; i < n; i++)
                {
                    float t = i / (float)(n - 1) * 2f - 1f; // -1 ~ 1
                    float tipX = t * 0.115f, shift = 0f, len = 1f, width = 0.05f;
                    switch (front)
                    {
                        case "front_swept": shift = 0.03f + 0.02f * t; len = Mathf.Lerp(1.15f, 0.75f, (t + 1f) * 0.5f); break;
                        case "front_parted": tipX = t * 0.13f + Mathf.Sign(t) * 0.02f; len = Mathf.Lerp(0.8f, 1.1f, Mathf.Abs(t)); if (Mathf.Abs(t) < 0.2f) continue; break;
                        case "front_spiky": len = i % 2 == 0 ? 1.1f : 0.8f; width = 0.06f; break;
                        default: len = i % 2 == 0 ? 1f : 0.88f; break;
                    }
                    float tipY = 0.035f - 0.05f * (len * fl - 1f) - 0.02f * (len - 0.85f);
                    float x3 = tipX + shift;
                    var p0 = OnScalp(new Vector3(t * 0.35f, 1f, 0.15f), 0.016f);
                    var p1 = OnScalp(new Vector3(t * 0.55f, 0.75f, 0.75f), 0.03f);
                    var p2 = new Vector3(x3 * 1.02f, tipY + 0.06f, FaceZ(Mathf.Clamp(x3, -0.12f, 0.12f), Mathf.Clamp(tipY + 0.06f, -0.1f, 0.12f)) + 0.026f);
                    var p3 = new Vector3(x3, tipY, FaceZ(Mathf.Clamp(x3, -0.12f, 0.12f), Mathf.Clamp(tipY, -0.1f, 0.12f)) + 0.014f);
                    Strand(bangs, p0, p1, p2, p3, width, 0.016f, Vector3.right, "앞머리 가닥");
                }
            }
            m_BangsScale = bangs.localScale;

            // ── 옆머리 ──
            float sl = b.Param("hair_side.length");
            string sideHair = b.Shape(R.HairSide);
            if (sideHair != "side_none")
                for (int s = -1; s <= 1; s += 2)
                {
                    float endY = sideHair == "side_short" ? -0.06f : sideHair == "side_ear" ? -0.11f : -0.34f;
                    endY *= sl;
                    for (int k = 0; k < 2; k++)
                    {
                        float z = 0.05f - k * 0.045f;
                        var p0 = OnScalp(new Vector3(s * 0.8f, 0.55f, z * 4f), 0.014f);
                        var p1 = new Vector3(s * (R0 + 0.03f), 0.0f, z + 0.02f);
                        var p2 = new Vector3(s * (R0 + 0.025f), endY * 0.6f, z + 0.02f);
                        var p3 = new Vector3(s * (R0 + (sideHair == "side_long" ? 0.0f : 0.005f)), endY - k * 0.02f, z + 0.03f);
                        Strand(head, p0, p1, p2, p3, 0.055f, 0.02f, Vector3.forward, "옆머리");
                    }
                }

            // ── 뒷머리 ──
            float bl = b.Param("hair_back.length"), tie = b.Param("hair_back.tie");
            string back = b.Shape(R.HairBack);
            int nb = m_Detail ? 9 : 6;
            // 짧은 뒷머리 (모든 모양의 밑바탕): 뒤통수를 덮고 목덜미에서 끝남
            float shortEnd = back == "bob" ? -0.1f * bl : back == "long" ? -0.4f * bl : -0.13f;
            for (int i = 0; i < nb; i++)
            {
                float a = Mathf.Lerp(-115f, 115f, i / (float)(nb - 1)) * Mathf.Deg2Rad;
                var dir = new Vector3(Mathf.Sin(a), 0f, -Mathf.Cos(a));
                var p0 = OnScalp(new Vector3(dir.x * 0.5f, 0.85f, dir.z * 0.5f), 0.016f);
                var p1 = dir * (R0 + 0.04f) + new Vector3(0, 0.06f, 0);
                float spread = back == "long" ? 0.05f : back == "bob" ? 0.02f : 0.01f;
                var p2 = dir * (R0 + 0.03f + spread) + new Vector3(0, shortEnd * 0.5f, 0);
                var p3 = dir * (R0 + (back == "bob" ? -0.01f : spread)) + new Vector3(0, shortEnd - (i % 2) * 0.02f, 0);
                Strand(head, p0, p1, p2, p3, back == "long" ? 0.085f : 0.075f, 0.024f, Vector3.Cross(Vector3.up, dir), "뒷머리");
            }
            switch (back)
            {
                case "twin":
                    for (int s = -1; s <= 1; s += 2)
                    {
                        var tieP = new Vector3(s * (R0 + 0.01f), 0.07f + tie, -0.05f);
                        Piece(PrimitiveType.Sphere, head, tieP, Vector3.one * 0.035f, Color.Lerp(m_HairC, new Color(0.85f, 0.2f, 0.3f), 0.7f), 0.1f, "머리끈");
                        TailBundle(head, tieP, new Vector3(s * 0.11f, 0.03f, -0.03f), new Vector3(s * 0.12f, -0.36f * bl, -0.06f), 0.075f, s);
                    }
                    break;
                case "pony":
                    {
                        var tieP = new Vector3(0, 0.1f + tie, -R0 - 0.01f);
                        Piece(PrimitiveType.Sphere, head, tieP, Vector3.one * 0.04f, Color.Lerp(m_HairC, new Color(0.85f, 0.2f, 0.3f), 0.7f), 0.1f, "머리끈");
                        TailBundle(head, tieP, new Vector3(0, 0.07f, -0.1f), new Vector3(0, -0.32f * bl, -0.2f), 0.09f, 0);
                        break;
                    }
                case "buns":
                    for (int s = -1; s <= 1; s += 2)
                    {
                        var c = new Vector3(s * 0.09f, 0.15f + tie, -0.04f);
                        MeshKit.Make(MeshKit.Head(0.055f * Mathf.Lerp(1f, bl, 0.5f), 1f, 1f, 1f, 1f), head, c, Quaternion.identity, m_HairCapMat, "똥머리");
                        Strand(head, c + new Vector3(s * 0.03f, 0.02f, 0.02f), c + new Vector3(s * 0.07f, 0.0f, 0.03f), c + new Vector3(s * 0.08f, -0.06f, 0.02f), c + new Vector3(s * 0.07f, -0.1f, 0.01f), 0.03f, 0.012f, Vector3.forward, "잔머리");
                    }
                    break;
            }

            // ── 바보털 ──
            m_Tufts.Clear();
            string tuft = b.Shape(R.HairTuft);
            if (tuft != "tuft_none")
            {
                int nt = tuft == "tuft_two" ? 2 : 1;
                for (int k = 0; k < nt; k++)
                {
                    float o = k == 0 ? 0f : -0.025f;
                    var g = new GameObject("바보털").transform;
                    g.SetParent(head, false);
                    var p0 = OnScalp(new Vector3(o, 1f, 0.25f), 0.01f);
                    Strand(g, p0, p0 + new Vector3(0.01f, 0.05f, 0.015f), p0 + new Vector3(0.045f - k * 0.07f, 0.07f, 0.04f), p0 + new Vector3(0.06f - k * 0.1f, 0.045f, 0.06f), 0.022f, 0.01f, Vector3.right, "바보털", false);
                    m_Tufts.Add(g.gameObject);
                }
            }
        }

        /// <summary>묶은 머리 다발 (양갈래·포니테일): 묶은 자리에서 바깥으로 휘어 내려오는 가닥 서너 개.</summary>
        void TailBundle(Transform head, Vector3 tieP, Vector3 bulge, Vector3 end, float width, int s)
        {
            int n = m_Detail ? 4 : 3;
            for (int k = 0; k < n; k++)
            {
                float o = (k - (n - 1) * 0.5f) * 0.022f;
                var side = s == 0 ? Vector3.right : Vector3.forward;
                var off = side * o;
                Strand(head, tieP + off * 0.3f, tieP + bulge + off, Vector3.Lerp(tieP + bulge, end, 0.55f) + off * 1.4f + new Vector3(s * 0.02f, 0, 0),
                    end + off * 1.8f + new Vector3(0, -k % 2 * 0.03f, 0), width * (k == 1 ? 1.15f : 0.9f), 0.04f, side, "묶은 머리");
            }
        }

        /// <summary>모자를 쓰면 바보털을 숨기고 앞머리를 눌린 모양(납작하게)으로 바꾼다.</summary>
        void ApplyHatHiding(bool hat)
        {
            foreach (var t in m_Tufts) if (t != null) t.SetActive(!hat);
            if (m_Bangs != null) m_Bangs.localScale = hat ? new Vector3(m_BangsScale.x * 1.02f, m_BangsScale.y * 0.85f, m_BangsScale.z) : m_BangsScale;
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
