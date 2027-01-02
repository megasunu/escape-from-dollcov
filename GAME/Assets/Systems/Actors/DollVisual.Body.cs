using System.Collections.Generic;
using Dollcov.Core.Appearance;
using Dollcov.Core.Health;
using UnityEngine;
using R = Dollcov.Core.Appearance.BodyRegions;
using OutfitSet = Dollcov.Core.Appearance.Outfit;

namespace Dollcov.Game
{
    /// <summary>
    /// 뼈대에 육체 부위를 붙인다. 부위마다 BodyPreset 의 모양·수치·색을 읽는다.
    /// 의상(Palette.Wear, 자리 10개)이 덮는 구역은 맨살 대신 옷 색으로 칠하거나, 옷 조각을 덧붙인다.
    /// 의상은 방어구와 상관없이 늘 보인다.
    /// </summary>
    public partial class DollVisual
    {
        /// <summary>체형 수치로 계산한 뼈 길이와 위치.</summary>
        struct Skeleton
        {
            public float Height, Leg, Arm, Width;
            public float HipY, HipX, Thigh, Calf, ShoulderX, ShoulderZ, UpperArm, Forearm, HeadY, HeadScale;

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
                s.HeadScale = b.Param("body.head") * b.Param("skull.size") * 1.06f;
                return s;
            }

            /// <summary>완성형 외형의 뼈대. T(1.26) 이 그 모형의 어깨 높이가 된다.</summary>
            public static Skeleton FromAvatar(AvatarLibrary.Model a) => new Skeleton
            {
                Height = a.Height, Leg = 1f, Arm = 1f, Width = 1f, HeadScale = 1f,
                HipY = a.HipY, HipX = a.HipX, Thigh = a.Thigh, Calf = a.Calf, HeadY = a.HeadY,
                ShoulderX = a.ShoulderX, ShoulderZ = a.ShoulderZ, UpperArm = a.UpperArm, Forearm = a.Forearm,
            };
        }

        BodyPreset m_Body;
        Palette m_Costume;
        OutfitSet m_Wear;
        Skeleton m_Sk;
        bool m_Detail;
        Color m_SkinColor;
        float m_SkinSmooth;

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
            m_Wear = p.Wear ?? OutfitSet.Default();
            m_Sk = sk;
            m_Detail = detail;
            if (m_Avatar != null) return; // 완성형 외형은 관절을 만든 뒤 통째로 입힌다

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

            if (p.Dress != null)
            {
                // 키에 맞춘 옷 그물은 합친 뒤 지운다 (DropSewing)
                MeshKit.CollectInto(m_Sewing = new Dictionary<string, Mesh>());
                try { BuildDressed(b, sk); }
                finally { MeshKit.CollectInto(null); }
            }
            else
            {
                BuildTorso(b, p, sk);
                for (int side = 0; side < 2; side++)
                {
                    BuildArm(b, p, sk, side);
                    BuildLeg(b, p, sk, side);
                }
            }
            BuildHead(b, p);
            if (p.Dress != null) DressHead();
            BuildJoints(b, p, sk);
            BuildMarks(b, p, sk);
        }

        // ── 의상 자리 ─────────────────────────────

        /// <summary>그 자리에 입은 조각 (몸 덮개만 입힌 화면이면 늘 null).</summary>
        OutfitPiece W(OutfitSlot s) => m_Costume.Bare ? null : m_Wear?.Piece(s);

        /// <summary>조각의 색. 색이 정해지지 않은 조각(-1)은 인형의 색 구성(fallback)을 따른다.</summary>
        static Color WearColor(OutfitPiece piece, Color fallback) => piece != null && piece.Rgb >= 0 ? C(piece.Rgb) : fallback;

        static readonly Color s_UnderDefault = new Color(0.95f, 0.94f, 0.92f);

        // 의상이 덮는가 (팔: 소매, 다리: 스타킹 / 몸 덮개: 몸통만)
        bool CoversArms(Palette p) => W(OutfitSlot.Arms) != null;
        bool CoversLegs(Palette p) => W(OutfitSlot.Legs) != null;
        static readonly Color s_Suit = new Color(0.22f, 0.22f, 0.27f);

        // ── 몸통 ─────────────────────────────

        void BuildTorso(BodyPreset b, Palette p, Skeleton sk)
        {
            float w = sk.Width;
            float hips = b.Param("hips.width") * (b.Shape(R.Hips) == "hips_wide" ? 1.08f : 1f);
            float waist = b.Param("waist.width") * (b.Shape(R.Waist) == "waist_narrow" ? 0.9f : 1f);
            float chest = b.Param("chest.size") * (b.Shape(R.Chest) == "chest_flat" ? 0.92f : 1f);
            // 몸통 색: 상의(하의) → 없으면 속옷 → 없으면 몸 덮개 색
            var topP = W(OutfitSlot.Top);
            var botP = W(OutfitSlot.Bottom);
            var under = W(OutfitSlot.Underwear);
            var underCol = WearColor(under, s_UnderDefault);
            var top = topP != null ? WearColor(topP, p.Outfit) : under != null ? underCol : s_Suit;
            var lower = botP != null ? WearColor(botP, p.OutfitAccent) : under != null ? underCol : s_Suit;

            // 골반 (치마 속), 허리에서 가슴까지 (곡면)
            // 윗끝은 치마 허리선(0.885)보다 아래, 배보다 조금 가늘게 끝내 배 안으로 숨긴다
            // (예전엔 치마 위로 살짝 나와 배와 거의 같은 면이 겹쳐 허리 둘레에 톱니 모양 가장자리가 보였다)
            Surf(MeshKit.Loft(new[] { new Vector3(0, sk.T(0.69f), 0), new Vector3(0, sk.T(0.79f), 0), new Vector3(0, sk.T(0.865f), 0) },
                new[] { new Vector2(0.118f * hips * w, 0.088f * w), new Vector2(0.148f * hips * w, 0.104f * w), new Vector2(0.098f * waist * w, 0.073f * w) }), Model, Vector3.zero, Quaternion.identity, lower, "골반");
            // 배 (허리) 와 가슴우리
            // 아래쪽은 치마 속까지 내려 윗몸이 숙이거나 비틀려도 허리에 틈·가장자리가 보이지 않게
            Surf(MeshKit.Loft(new[] { new Vector3(0, sk.T(0.82f), 0), new Vector3(0, sk.T(0.87f), 0), new Vector3(0, sk.T(0.95f), 0.002f), new Vector3(0, sk.T(1.03f), 0.004f) },
                new[] { new Vector2(0.098f * waist * w, 0.072f * w), new Vector2(0.108f * waist * w, 0.08f * w), new Vector2(0.096f * waist * w, 0.077f * w), new Vector2(0.115f * w, 0.088f * w) }),
                Model, Vector3.zero, Quaternion.identity, top, "배");
            Surf(MeshKit.Loft(new[] { new Vector3(0, sk.T(0.99f), 0.003f), new Vector3(0, sk.T(1.06f), 0.004f), new Vector3(0, sk.T(1.15f), 0.004f), new Vector3(0, sk.T(1.24f), 0), new Vector3(0, sk.T(1.3f), 0) },
                new[] { new Vector2(0.11f * w, 0.085f * w), new Vector2(0.126f * w, 0.095f * w * chest), new Vector2(0.14f * w, 0.1f * w * chest), new Vector2(0.135f * w, 0.082f * w), new Vector2(0.09f * w, 0.06f * w) }),
                Model, Vector3.zero, Quaternion.identity, top, "가슴우리");
            // 어깨뼈 (등 위쪽 두 둔덕), 엉덩이
            for (int s = -1; s <= 1; s += 2)
            {
                Piece(PrimitiveType.Sphere, Model, new Vector3(s * 0.055f * w, sk.T(1.19f), -0.068f * w), new Vector3(0.075f, 0.09f, 0.04f) * w, top, 0.1f, "어깨뼈");
                Piece(PrimitiveType.Sphere, Model, new Vector3(s * 0.058f * hips * w, sk.T(0.75f), -0.06f * w), new Vector3(0.11f * hips, 0.1f, 0.085f) * w, lower, 0.1f, "엉덩이");
            }
            if (b.Shape(R.Chest) == "chest_base")
                for (int s = -1; s <= 1; s += 2)
                    Piece(PrimitiveType.Sphere, Model, new Vector3(s * 0.043f * w, sk.T(1.105f), 0.058f * w * chest), new Vector3(0.088f, 0.076f, 0.07f) * w * chest, top, 0.1f, "가슴 굴곡");

            // 어깨 (둥근 어깨 끝)
            string sh = b.Shape(R.Shoulders);
            bool cover = CoversArms(p);
            for (int s = -1; s <= 1; s += 2)
            {
                var pos = new Vector3(s * (sk.ShoulderX - 0.03f), sk.T(1.245f), 0);
                var c = cover ? top : m_SkinColor;
                if (sh == "shoulders_square") Piece(PrimitiveType.Cube, Model, pos, new Vector3(0.085f, 0.065f, 0.085f) * w, c, cover ? 0.1f : m_SkinSmooth, "어깨세모근", 0f, !cover);
                else Piece(PrimitiveType.Sphere, Model, pos, Vector3.one * (sh == "shoulders_narrow" ? 0.078f : 0.088f) * w, c, cover ? 0.1f : m_SkinSmooth, "어깨세모근", 0f, !cover);
                // 쇄골: 목 밑에서 어깨 끝으로 (옷·몸 덮개 아래 살짝 도드라짐)
                {
                    var cb = Piece(PrimitiveType.Capsule, Model, new Vector3(s * 0.055f * w, sk.T(1.272f), 0.046f * w), new Vector3(0.013f, 0.045f * w, 0.013f), top, 0.1f, "쇄골");
                    cb.transform.localRotation = Quaternion.Euler(0, s * -12f, s * 82f);
                }
            }

            // 목
            float nl = b.Param("neck.length"), nw = b.Param("neck.width") * (b.Shape(R.Neck) == "neck_thin" ? 0.85f : 1f);
            SkinSurf(MeshKit.Loft(new[] { new Vector3(0, sk.T(1.26f), -0.005f), new Vector3(0, sk.HeadY - 0.09f, 0f) },
                new[] { new Vector2(0.042f * nw, 0.038f * nw), new Vector2(0.034f * nw, 0.032f * nw) }), Model, Vector3.zero, "목");
            Skin(PrimitiveType.Sphere, Model, new Vector3(0, sk.T(1.32f), -0.022f * nw), new Vector3(0.06f * nw, 0.05f, 0.04f * nw), "목덜미", 0.97f);
            float neckY = sk.T(1.335f) + (nl - 1f) * 0.025f * sk.Height;
            if (b.Shape(R.Neck) == "neck_seam")
                Piece(PrimitiveType.Cylinder, Model, new Vector3(0, neckY, 0), new Vector3(0.076f * nw, 0.003f, 0.07f * nw), m_SkinColor * 0.55f, 0.1f, "목 이음새");

            if (p.Bare) return;
            // 하의: 주름치마 (생김새가 하나뿐이라 하의는 모두 치마로 그린다)
            if (botP != null)
            {
                Surf(MeshKit.Skirt(0.12f * hips * w, 0.25f * hips * w, 0.2f * sk.Height, 10, 0.012f, 0.82f), Model, new Vector3(0, sk.T(0.885f), 0), Quaternion.identity, lower, "치마", false, 0.0032f);
                float skirtH = 0.2f * sk.Height;
                Surf(MeshKit.Skirt(0.247f * hips * w, 0.252f * hips * w, 0.014f, 10, 0.012f, 0.82f), Model, new Vector3(0, sk.T(0.885f) - skirtH + 0.016f, 0), Quaternion.identity, p.Trim, "치맛단", false, 0f);
            }
            // 상의: 세일러 상의만 깃이 있다
            if (topP != null && topP.Style == "sailor") BuildSailorCollar(p, sk, w, chest);
            // 목: 가슴 리본
            var neckP = W(OutfitSlot.Neck);
            if (neckP == null) return;
            var red = WearColor(neckP, new Color(0.85f, 0.15f, 0.25f));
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

        /// <summary>세일러 깃: 어깨를 두르는 깃, 앞으로 모이는 V자 선, 등 뒤 네모 깃과 줄무늬.</summary>
        void BuildSailorCollar(Palette p, Skeleton sk, float w, float chest)
        {
            var trim = p.Trim;
            var stripe = p.OutfitAccent;
            var ring = new List<Vector3>();
            var rad = new List<Vector2>();
            for (int i = 0; i <= 12; i++)
            {
                float a = Mathf.Lerp(-150f, 150f, i / 12f) * Mathf.Deg2Rad;
                ring.Add(new Vector3(Mathf.Sin(a) * 0.088f * w, sk.T(1.28f) - Mathf.Cos(a) * 0.006f, -Mathf.Cos(a) * 0.072f * w));
                rad.Add(new Vector2(0.007f, 0.036f));
            }
            Surf(MeshKit.Loft(ring, rad, 10, null, Vector3.up), Model, Vector3.zero, Quaternion.identity, trim, "세일러 깃", false, 0.0024f);
            // 앞 V자
            float fz = 0.095f * w * chest;
            for (int s = -1; s <= 1; s += 2)
            {
                var m = MeshKit.Strand(new Vector3(s * 0.075f * w, sk.T(1.285f), 0.045f * w), new Vector3(s * 0.065f * w, sk.T(1.27f), 0.085f * w),
                    new Vector3(s * 0.03f, sk.T(1.24f), fz + 0.01f), new Vector3(0, sk.T(1.21f), fz + 0.012f), 0.03f, 0.008f, Vector3.up, trim, trim, 8, 0.3f);
                MeshKit.Make(m, Model, Vector3.zero, Quaternion.identity, Mats.Toon(trim, 0.0022f), "깃 앞");
            }
            // 등 뒤 네모 깃 (줄무늬 두 줄)
            var flap = Piece(PrimitiveType.Cube, Model, new Vector3(0, sk.T(1.215f), -0.088f * w), new Vector3(0.19f * w, 0.11f, 0.008f), trim, 0.1f, "등 깃");
            flap.transform.localRotation = Quaternion.Euler(-12f, 0, 0);
            for (int k = 0; k < 2; k++)
            {
                var st = Piece(PrimitiveType.Cube, flap.transform, new Vector3(0, -0.36f + k * 0.12f, -0.7f), new Vector3(0.92f, 0.05f, 0.5f), stripe, 0.1f, "깃 줄무늬");
                st.GetComponent<Renderer>().sharedMaterial = Mats.Toon(stripe, 0f);
            }
        }

        // ── 팔과 손 ─────────────────────────────

        void BuildArm(BodyPreset b, Palette p, Skeleton sk, int side)
        {
            var shoulder = side == 0 ? m_ArmL : m_ArmR;
            var elbow = side == 0 ? m_ElbowL : m_ElbowR;
            var wrist = side == 0 ? m_WristL : m_WristR;
            bool cover = CoversArms(p);
            var col = cover ? WearColor(W(OutfitSlot.Arms), p.Outfit) : m_SkinColor;
            float sm = cover ? 0.1f : m_SkinSmooth;

            string ua = b.Shape(R.UpperArm);
            float uw = b.Param("upper_arm.width") * (ua == "uarm_thin" ? 0.86f : ua == "uarm_muscle" ? 1.15f : 1f) * sk.Width;
            var armMat = Mats.Toon(col, 0.0028f, 0f, !cover);
            MeshKit.Make(MeshKit.Loft(new[] { new Vector3(0, 0.01f, 0), new Vector3(0, -sk.UpperArm * 0.45f, 0), new Vector3(0, -sk.UpperArm, 0) },
                new[] { new Vector2(0.044f * uw, 0.043f * uw), new Vector2(0.04f * uw, 0.039f * uw), new Vector2(0.032f * uw, 0.032f * uw) }), shoulder, Vector3.zero, Quaternion.identity, armMat, "위팔");
            float fw = b.Param("forearm.width") * (b.Shape(R.Forearm) == "farm_thin" ? 0.86f : 1f) * sk.Width;
            MeshKit.Make(MeshKit.Loft(new[] { new Vector3(0, 0.005f, 0), new Vector3(0, -sk.Forearm * 0.35f, 0), new Vector3(0, -sk.Forearm + 0.005f, 0) },
                new[] { new Vector2(0.034f * fw, 0.033f * fw), new Vector2(0.033f * fw, 0.031f * fw), new Vector2(0.024f * fw, 0.022f * fw) }), elbow, Vector3.zero, Quaternion.identity, armMat, "아래팔");
            // 팔꿈치 뒤 뼈 둔덕
            Piece(PrimitiveType.Sphere, elbow, new Vector3(0, 0.004f, -0.022f * uw), new Vector3(0.03f, 0.034f, 0.026f) * uw, col, sm, "팔꿈치", 0f, !cover);
            if (cover) Piece(PrimitiveType.Cylinder, elbow, new Vector3(0, -sk.Forearm + 0.02f, 0), new Vector3(0.064f * fw, 0.013f, 0.062f * fw), p.Trim, 0.1f, "소맷단");

            BuildHand(b, wrist, side);
        }

        static readonly float[] s_FingerZ = { 0.036f, 0.021f, 0.007f, -0.007f, -0.021f };
        static readonly float[] s_FingerLen = { 1f, 0.95f, 1.05f, 0.97f, 0.8f };

        void BuildHand(BodyPreset b, Transform wrist, int side)
        {
            string shape = b.Shape(R.Hands);
            float hs = b.Param("hands.size") * (shape == "hands_small" ? 0.88f : 1f);
            bool mech = shape == "hands_mech", doll = shape == "hands_doll";
            // 손 의상(장갑)을 끼면 손 전체를 장갑 색으로 칠하고 손톱은 그리지 않는다
            var glove = W(OutfitSlot.Hands);
            var col = glove != null ? WearColor(glove, Color.white) : mech ? C(0x6E7480) : m_SkinColor;
            float sm = glove != null ? 0.1f : mech ? 0.8f : m_SkinSmooth;
            bool bare = !mech && glove == null; // 맨살인가 (피부 재질)
            var hand = new GameObject("손").transform;
            hand.SetParent(wrist, false);
            hand.localScale = Vector3.one * hs;
            m_HandScale = hs;

            if (!m_Detail)
            {
                Piece(PrimitiveType.Sphere, hand, new Vector3(0, -0.035f, 0), Vector3.one * 0.08f, col, sm, "손");
                return;
            }
            float out_ = side == 0 ? -1f : 1f;   // 손등 쪽 (왼손 -x, 오른손 +x)
            float curl = -out_;                  // 손바닥 쪽으로 굽는 회전 방향
            float nl = b.Param("nails.length");

            // 손바닥 (손등 포함), 엄지두덩, 손목뼈
            MeshKit.Make(MeshKit.Loft(new[] { new Vector3(0, 0f, 0), new Vector3(0, -0.03f, 0), new Vector3(0, -0.056f, 0) },
                new[] { new Vector2(0.012f, 0.024f), new Vector2(0.015f, 0.031f), new Vector2(0.013f, 0.03f) }, 12), hand, Vector3.zero, Quaternion.identity, Mats.Toon(col, 0.002f, mech && glove == null ? 1f : 0f, bare), "손바닥");
            Piece(PrimitiveType.Sphere, hand, new Vector3(-out_ * 0.007f, -0.026f, 0.02f), new Vector3(0.02f, 0.032f, 0.024f), col, sm, "엄지두덩", 0f, bare);
            Piece(PrimitiveType.Sphere, hand, new Vector3(out_ * 0.008f, -0.002f, -0.021f), Vector3.one * 0.011f, col, sm, "손목뼈", 0f, bare);
            if (mech && glove == null)
                Piece(PrimitiveType.Cylinder, hand, new Vector3(0, -0.002f, 0), new Vector3(0.05f, 0.006f, 0.05f), C(0x3A3E46), 0.8f, "기계 손목");

            if (doll)
            {
                // 인형 손: 손가락이 붙어 있지만 손톱 자리는 다섯
                Piece(PrimitiveType.Capsule, hand, new Vector3(0, -0.072f, -0.004f), new Vector3(0.026f, 0.022f, 0.056f), col, sm, "붙은 손가락", 0f, bare);
                var th = Piece(PrimitiveType.Capsule, hand, new Vector3(0, -0.035f, 0.036f), new Vector3(0.014f, 0.016f, 0.014f), col, sm, "엄지", 0f, bare);
                th.transform.localRotation = Quaternion.Euler(-35f, 0, 0);
                for (int f = 0; f < 5; f++)
                {
                    var tip = f == 0 ? new Vector3(0, -0.047f, 0.044f) : new Vector3(0, -0.088f, s_FingerZ[f] * 0.95f);
                    if (glove == null) BuildNail(b, hand, tip + new Vector3(out_ * 0.0068f, 0, 0), out_, nl, b.Nails[BodyPreset.Finger(side, f)], f == 0);
                }
                return;
            }

            // 네 손가락: 첫마디·가운뎃마디·끝마디 (마디마다 관절, 자연스럽게 살짝 굽힘)
            string[] segName = { "첫마디", "가운뎃마디", "끝마디" };
            float[] segLen = { 0.021f, 0.0145f, 0.012f };
            float[] segR = { 0.0068f, 0.0063f, 0.0057f };
            float[] bend = { 7f, 13f, 9f };
            for (int f = 1; f < 5; f++)
            {
                float L = s_FingerLen[f];
                Transform j = hand;
                var at = new Vector3(0, -0.054f, s_FingerZ[f]);
                for (int k = 0; k < 3; k++)
                {
                    var piv = Pivot("손가락 관절", j, at);
                    piv.localRotation = Quaternion.Euler(0, 0, curl * bend[k] * (1f + 0.18f * (f - 1)));
                    m_Fingers.Add(new FingerJoint { T = piv, Base = piv.localRotation, Side = side, Seg = k, Dir = curl });
                    float sl = segLen[k] * L, r = segR[k] * (f == 4 ? 0.9f : 1f);
                    Piece(PrimitiveType.Capsule, piv, new Vector3(0, -sl * 0.5f, 0), new Vector3(r * 2f, sl * 0.5f + r, r * 2f), col, sm, segName[k], 0f, bare);
                    if (k == 0) Piece(PrimitiveType.Sphere, piv, new Vector3(out_ * 0.004f, 0.001f, 0), Vector3.one * 0.0115f, col, sm, "손가락 관절", 0f, bare);
                    j = piv;
                    at = new Vector3(0, -sl, 0);
                }
                if (glove == null) BuildNail(b, j, new Vector3(out_ * 0.0062f, -segLen[2] * L - 0.002f, 0), out_, nl, b.Nails[BodyPreset.Finger(side, f)], false);
            }

            // 엄지: 엄지두덩에서 앞(+z)으로 비스듬히, 두 마디
            var tb = Pivot("손가락 관절", hand, new Vector3(-out_ * 0.002f, -0.03f, 0.03f));
            tb.localRotation = Quaternion.Euler(-38f, 0, curl * 12f);
            Piece(PrimitiveType.Capsule, tb, new Vector3(0, -0.009f, 0), new Vector3(0.016f, 0.0165f, 0.016f), col, sm, "첫마디", 0f, bare);
            var tt = Pivot("손가락 관절", tb, new Vector3(0, -0.018f, 0));
            tt.localRotation = Quaternion.Euler(0, 0, curl * 14f);
            Piece(PrimitiveType.Capsule, tt, new Vector3(0, -0.007f, 0), new Vector3(0.0145f, 0.0142f, 0.0145f), col, sm, "끝마디", 0f, bare);
            if (glove == null) BuildNail(b, tt, new Vector3(out_ * 0.0066f, -0.014f, 0), out_, nl, b.Nails[BodyPreset.Finger(side, 0)], false);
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
            var col = cover ? WearColor(W(OutfitSlot.Legs), p.Legs) : m_SkinColor;
            float sm = cover ? 0.2f : m_SkinSmooth;

            string th = b.Shape(R.Thigh);
            float tw = b.Param("thigh.width") * (th == "thigh_thin" ? 0.88f : th == "thigh_plump" ? 1.12f : 1f) * sk.Width;
            var legMat = Mats.Toon(col, 0.0032f, cover ? 0.6f : 0f, !cover);
            MeshKit.Make(MeshKit.Loft(new[] { new Vector3(0, 0.03f, 0), new Vector3(0, -sk.Thigh * 0.4f, 0.004f), new Vector3(0, -sk.Thigh, 0) },
                new[] { new Vector2(0.072f * tw, 0.072f * tw), new Vector2(0.062f * tw, 0.065f * tw), new Vector2(0.043f * tw, 0.045f * tw) }), hip, Vector3.zero, Quaternion.identity, legMat, "허벅지");
            float cw = b.Param("calf.width") * (b.Shape(R.Calf) == "calf_thin" ? 0.88f : 1f) * sk.Width;
            MeshKit.Make(MeshKit.Loft(new[] { new Vector3(0, 0.01f, 0), new Vector3(0, -sk.Calf * 0.3f, -0.006f), new Vector3(0, -sk.Calf * 0.75f, 0), new Vector3(0, -sk.Calf + 0.01f, 0) },
                new[] { new Vector2(0.043f * cw, 0.044f * cw), new Vector2(0.047f * cw, 0.051f * cw), new Vector2(0.031f * cw, 0.032f * cw), new Vector2(0.025f * cw, 0.026f * cw) }), knee, Vector3.zero, Quaternion.identity, legMat, "정강이");
            // 종아리 근육 (뒤쪽 볼록), 무릎뼈 (앞쪽 둥근 뼈)
            Piece(PrimitiveType.Sphere, knee, new Vector3(0, -sk.Calf * 0.3f, -0.016f * cw), new Vector3(0.078f, 0.13f, 0.07f) * cw, col, sm, "종아리 근육", 0f, !cover);
            if (b.Shape(R.Knee) != "knee_ball")
                Piece(PrimitiveType.Sphere, knee, new Vector3(0, 0.004f, 0.028f * cw), new Vector3(0.04f, 0.046f, 0.028f) * cw, col, sm, "무릎뼈", 0f, !cover);

            string kn = b.Shape(R.Knee);
            if (kn == "knee_ball") Piece(PrimitiveType.Sphere, knee, Vector3.zero, Vector3.one * 0.085f * cw, cover ? col : m_SkinColor * 0.95f, sm, "구체 관절 무릎", 0f, !cover);
            else if (kn == "knee_seam" && !cover) Piece(PrimitiveType.Cylinder, knee, Vector3.zero, new Vector3(0.084f * cw, 0.003f, 0.084f * cw), m_SkinColor * 0.55f, 0.1f, "무릎 이음새");

            // 발: 발 의상(구두)이 덮는다. 구두 없이 다리 의상만 입었으면 스타킹 발
            string ft = b.Shape(R.Feet);
            float fs = b.Param("feet.size") * (ft == "feet_small" ? 0.88f : 1f);
            float ay = -sk.Calf - 0.005f;
            var shoe = W(OutfitSlot.Feet);
            if (shoe != null)
            {
                Surf(MeshKit.Loft(new[] { new Vector3(0, ay + 0.01f, -0.05f * fs), new Vector3(0, ay, 0.02f * fs), new Vector3(0, ay - 0.008f, 0.1f * fs) },
                    new[] { new Vector2(0.042f * fs, 0.04f), new Vector2(0.046f * fs, 0.034f), new Vector2(0.038f * fs, 0.024f) }, 14, null, Vector3.right),
                    knee, Vector3.zero, Quaternion.identity, WearColor(shoe, p.Shoes), "구두", false, 0.003f, 1f);
                return;
            }
            if (cover)
            {
                Surf(MeshKit.Loft(new[] { new Vector3(0, ay + 0.012f, -0.042f * fs), new Vector3(0, ay, 0.02f * fs), new Vector3(0, ay - 0.008f, 0.09f * fs) },
                    new[] { new Vector2(0.034f * fs, 0.034f), new Vector2(0.037f * fs, 0.026f), new Vector2(0.034f * fs, 0.018f) }, 14, null, Vector3.right),
                    knee, Vector3.zero, Quaternion.identity, col, "스타킹 발", false, 0.003f, 0.6f);
                return;
            }
            float flat = ft == "feet_doll" ? 1.15f : 1f;
            // 복사뼈 (발목 안팎), 발뒤꿈치, 발가락 다섯
            for (int s = -1; s <= 1; s += 2)
                Skin(PrimitiveType.Sphere, knee, new Vector3(s * 0.024f * cw, ay + 0.03f, -0.006f), Vector3.one * 0.014f, "복사뼈");
            Skin(PrimitiveType.Sphere, knee, new Vector3(0, ay + 0.006f, -0.036f * fs), new Vector3(0.05f, 0.045f, 0.05f) * fs, "발뒤꿈치");
            if (ft != "feet_doll")
            {
                float io = side == 0 ? 1f : -1f; // 엄지발가락은 안쪽
                for (int t = 0; t < 5; t++)
                {
                    float tx = io * (0.022f - t * 0.011f) * fs;
                    float sz = (t == 0 ? 0.019f : 0.0145f - t * 0.0008f) * fs;
                    Skin(PrimitiveType.Sphere, knee, new Vector3(tx, ay - 0.008f, (0.098f - t * 0.006f) * fs), new Vector3(sz, sz * 0.8f, sz * 1.25f), "발가락");
                }
            }
            SkinSurf(MeshKit.Loft(new[] { new Vector3(0, ay + 0.012f, -0.04f * fs), new Vector3(0, ay, 0.02f * fs), new Vector3(0, ay - 0.008f, 0.09f * fs) },
                new[] { new Vector2(0.032f * fs, 0.034f * flat), new Vector2(0.036f * fs, 0.026f * flat), new Vector2(0.034f * fs, 0.018f * flat) }, 14, null, Vector3.right), knee, Vector3.zero, ft == "feet_doll" ? "인형 발" : "발등");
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
            MeshKit.MakeMulti(MeshKit.Head(m_HeadR, m_Taper, m_Jaw, m_Cheek, m_Back, true), m_Head, Vector3.zero, Quaternion.identity,
                Mats.Toon(m_SkinColor, 0.0032f, m_SkinSmooth > 0.7f ? 1f : 0f, true, false, true), "두상", MeshKit.HeadRegions);

            BuildEyes(b);
            BuildMouthNose(b);
            BuildEars(b);
            BuildSkinDetails(b);
            BuildHair(b);
            // 머리·귀 의상 (장식)
            var hair = C(b.HairColor);
            var headP = W(OutfitSlot.Head);
            if (headP != null) BuildAccessory(headP.Style, WearColor(headP, hair), hair);
            var earP = W(OutfitSlot.Ear);
            if (earP != null) BuildAccessory(earP.Style, WearColor(earP, hair), hair);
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
                m_EyeSpec[side] = spec;
                EyeMat(EyeArt.Open, side);
                EyeMat(EyeArt.Closed, side);
                var eye = Decal(FacePaint.Eye(spec), m_Head, new Vector3(x, y, FaceZ(x, y) + 0.004f), new Vector2(0.088f * wk, 0.084f) * size, yaw, -s * tilt, side == 1, side == 0 ? "왼눈" : "오른눈");
                m_EyeR[side] = eye.GetComponent<Renderer>();
                m_EyeAt[side] = Mark(eye, yaw, -s * tilt);

                // 빛나는 눈은 은은한 빛 점을 덧붙인다
                if (iris.Pattern == "glow" || iris.Pattern == "mech")
                {
                    var g = Prim.Make(PrimitiveType.Sphere, m_Head, new Vector3(x, y - 0.004f, FaceZ(x, y) + 0.002f), new Vector3(0.016f, 0.016f, 0.004f) * size, C(iris.Color), false, "눈빛");
                    g.GetComponent<Renderer>().sharedMaterial = Glow(Color.Lerp(C(iris.Color), Color.white, 0.3f));
                    m_EyeGlow[side] = g;
                }

                // 눈썹
                float by = y + 0.052f * size + b.Param("brows.height");
                float bx = x * 1.02f + (brow == "brow_short" ? -s * 0.006f : 0f);
                var browGo = Decal(browTex, m_Head, new Vector3(bx, by, FaceZ(bx, by) + 0.003f), new Vector2(0.06f, 0.03f), yaw, -s * b.Param("brows.tilt"), side == 1, "눈썹");
                m_FaceSmall.Add(browGo.GetComponent<Renderer>());
                m_BrowAt[side] = Mark(browGo, yaw, -s * b.Param("brows.tilt"));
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
                case "nose_dot":
                    Skin(PrimitiveType.Sphere, m_Head, new Vector3(0, ny, nz), new Vector3(0.008f, 0.006f, 0.006f) * ns, "코끝", 0.82f);
                    Skin(PrimitiveType.Capsule, m_Head, new Vector3(0, ny + 0.012f, nz - 0.004f), new Vector3(0.007f, 0.012f, 0.007f) * ns, "콧등", 1f).transform.localRotation = Quaternion.Euler(-18f, 0, 0);
                    break;
                case "nose_line": Skin(PrimitiveType.Cube, m_Head, new Vector3(0.002f, ny + 0.004f, nz), new Vector3(0.0025f, 0.012f, 0.003f) * ns, "코", 0.72f).transform.localRotation = Quaternion.Euler(-15f, 0, 10f); break;
                case "nose_bridge": Skin(PrimitiveType.Capsule, m_Head, new Vector3(0, ny + 0.006f, nz - 0.004f), new Vector3(0.012f, 0.016f, 0.012f) * ns, "콧등").transform.localRotation = Quaternion.Euler(-14f, 0, 0); break;
            }

            // 입
            float ms = b.Param("mouth.size");
            float my = -0.085f * m_Jaw + b.Param("mouth.height");
            var lips = C(b.Color(BodyColors.Lips, 0xD9727F));
            m_MouthShape = b.Shape(R.Mouth);
            m_Lips = lips;
            m_MouthR = Decal(FacePaint.Mouth(m_MouthShape, b.Shape(R.Expression), lips), m_Head, new Vector3(0, my, FaceZ(0, my) + 0.003f), new Vector2(0.06f, 0.04f) * ms, 0f, 0f, false, "입").GetComponent<Renderer>();
            m_MouthBase = m_MouthR.sharedMaterial;
            m_FaceSmall.Add(m_MouthR);
        }

        void BuildEars(BodyPreset b)
        {
            string side = LegacySide(b.Shape(R.HairSide));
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
                        Skin(PrimitiveType.Sphere, m_Head, new Vector3(s * ex, -0.012f, -0.005f), new Vector3(0.026f, 0.046f, 0.036f) * es, "귓바퀴");
                        Skin(PrimitiveType.Sphere, m_Head, new Vector3(s * (ex + 0.002f), -0.038f * es, 0f), new Vector3(0.02f, 0.02f, 0.02f) * es, "귓불");
                        Skin(PrimitiveType.Sphere, m_Head, new Vector3(s * (ex + 0.009f), -0.014f, -0.002f), new Vector3(0.012f, 0.03f, 0.02f) * es, "귓속", 0.86f);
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
                void SmallDecal(Texture2D t, Vector3 pos, Vector2 size, float yaw, float roll, bool flip, string name)
                    => m_FaceSmall.Add(Decal(t, m_Head, pos, size, yaw, roll, flip, name).GetComponent<Renderer>());
                for (int s = -1; s <= 1; s += 2)
                {
                    float x = s * 0.074f, y = -0.05f;
                    SmallDecal(tex, new Vector3(x, y, FaceZ(x, y) + 0.002f), new Vector2(0.05f, 0.032f), s * 32f, 0f, s > 0, "홍조");
                }
                if (blush == "blush_nose")
                    SmallDecal(tex, new Vector3(0, -0.047f, FaceZ(0, -0.047f) + 0.003f), new Vector2(0.026f, 0.016f), 0f, 0f, false, "코끝 홍조");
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

        /// <summary>흔들리는 머리 다발 (양갈래·포니테일·긴 머리). 걸음과 숨에 맞춰 흔든다.</summary>
        struct Sway { public Transform T; public Quaternion Base; public float Phase, Amount; public int Side; }
        readonly List<Sway> m_Sways = new List<Sway>();

        /// <summary>머리 겉면 위의 한 점 (방향 d, 머리카락 두께만큼 띄움).</summary>
        Vector3 OnScalp(Vector3 d, float lift = 0.018f) => d.normalized * (m_HeadR + lift);

        void Strand(Transform parent, Vector3 p0, Vector3 p1, Vector3 p2, Vector3 p3, float width, float thick, Vector3 side, string name, bool tipColor = true, float shade = 1f)
        {
            var root = m_HairC * (0.8f * shade);
            root.a = 1f;
            var mid = m_HairC * shade;
            mid.a = 1f;
            var tip = (tipColor ? m_TipC : m_HairC) * Mathf.Lerp(1f, shade, 0.5f);
            tip.a = 1f;
            var mesh = MeshKit.Strand(p0, p1, p2, p3, width, thick, side, root, tip, m_Detail ? 10 : 6, 0.04f, mid);
            MeshKit.Make(mesh, parent, Vector3.zero, Quaternion.identity, m_HairMat, name);
        }

        Transform SwayPivot(Transform parent, Vector3 at, float amount, int side, string name)
        {
            var t = new GameObject(name).transform;
            t.SetParent(parent, false);
            t.localPosition = at;
            m_Sways.Add(new Sway { T = t, Base = t.localRotation, Phase = Random.value * 6.28f, Amount = amount, Side = side });
            return t;
        }

        /// <summary>새 머리 모양을 이 인형이 그릴 줄 아는 옛 모양 다섯 가지 중 가까운 것으로.</summary>
        public static string LegacyBack(string id)
        {
            switch (id)
            {
                case "long_straight": case "long_wave": case "hime": case "half_up": return "long";
                case "side_pony": case "braid": case "side_braid": return "pony";
                case "pigtails": case "short_twin": return "twin";
                case "odango": return "buns";
                case "short": case "shag": case "wolf": case "bob_side": case "medium": return "bob";
                case "low_tail": return "pony";
                default: return id;
            }
        }

        /// <summary>새 앞머리 모양을 이 인형이 그릴 줄 아는 옛 모양으로.</summary>
        public static string LegacyFront(string id)
        {
            switch (id)
            {
                case "front_soft": return "front_parted";
                case "front_messy": return "front_spiky";
                default: return id;
            }
        }

        /// <summary>새 옆머리 모양을 이 인형이 그릴 줄 아는 옛 모양으로.</summary>
        public static string LegacySide(string id)
        {
            switch (id)
            {
                case "side_frame": return "side_ear";
                case "side_messy": return "side_short";
                default: return id;
            }
        }

        void BuildHair(BodyPreset b)
        {
            m_HairC = C(b.HairColor);
            m_TipC = C(b.HairTipColor);
            var line = Color.Lerp(m_HairC * 0.38f, new Color(0.2f, 0.1f, 0.14f), 0.35f);
            m_HairMat = Mats.Toon(Color.white, 0.0024f, 0f, false, true, true, 0.3f, line);
            m_HairCapMat = Mats.Toon(m_HairC * 0.94f, 0.0032f, 0f, false, true, false, 0.3f, line);
            var head = m_Head;
            float R0 = m_HeadR;
            m_Sways.Clear();

            // 정수리 덮개 (얼굴 앞은 비움)
            MeshKit.Make(MeshKit.Head(R0 + 0.014f, 1f, 0.92f, 1f, 1.04f), head, new Vector3(0, 0.022f, -0.022f), Quaternion.identity, m_HairCapMat, "머리카락");

            // ── 앞머리: 뒤 겹(넓고 짙게) + 앞 겹(가늘게, 길이를 엇갈려) ──
            float fl = b.Param("hair_front.length");
            var bangs = new GameObject("앞머리").transform;
            bangs.SetParent(head, false);
            string front = LegacyFront(b.Shape(R.HairFront));
            if (front != "front_none")
            {
                for (int layer = 0; layer < 2; layer++)
                {
                    int n = layer == 0 ? (m_Detail ? 7 : 5) : (m_Detail ? 11 : 7);
                    for (int i = 0; i < n; i++)
                    {
                        float t = i / (float)(n - 1) * 2f - 1f; // -1 ~ 1
                        float tipX = t * 0.118f, shift = 0f, len = 1f;
                        float width = layer == 0 ? 0.062f : 0.044f;
                        float[] pat = { 1f, 0.82f, 1.06f, 0.9f, 0.78f, 1.02f };
                        switch (front)
                        {
                            case "front_swept": shift = 0.03f + 0.025f * t; len = Mathf.Lerp(1.18f, 0.72f, (t + 1f) * 0.5f); break;
                            case "front_parted":
                                tipX = t * 0.13f + Mathf.Sign(t) * 0.022f; len = Mathf.Lerp(0.78f, 1.12f, Mathf.Abs(t));
                                if (Mathf.Abs(t) < 0.18f) continue;
                                break;
                            case "front_spiky": len = i % 2 == 0 ? 1.12f : 0.74f; width *= 1.2f; break;
                            default: len = pat[i % pat.Length]; break;
                        }
                        if (layer == 0) len = len * 0.95f + 0.08f;
                        // 가운데는 짧게, 옆으로 갈수록 길게 (얼굴선을 감싸도록)
                        len += Mathf.Abs(t) * 0.25f;
                        float tipY = 0.04f - 0.05f * (len * fl - 1f) - 0.02f * (len - 0.85f);
                        float x3 = tipX + shift;
                        float lift = layer == 0 ? 0.012f : 0.022f;
                        var p0 = OnScalp(new Vector3(t * 0.35f, 1f, 0.12f), 0.016f);
                        var p1 = OnScalp(new Vector3(t * 0.55f, 0.72f, 0.78f), 0.03f + lift);
                        float cx = Mathf.Clamp(x3, -0.12f, 0.12f);
                        var p2 = new Vector3(x3 * 1.02f, tipY + 0.06f, FaceZ(cx, Mathf.Clamp(tipY + 0.06f, -0.1f, 0.12f)) + 0.02f + lift);
                        var p3 = new Vector3(x3 + t * 0.006f, tipY, FaceZ(cx, Mathf.Clamp(tipY, -0.1f, 0.12f)) + 0.006f + lift);
                        Strand(bangs, p0, p1, p2, p3, width, layer == 0 ? 0.02f : 0.014f, Vector3.right, "앞머리 가닥", true, layer == 0 ? 0.86f : 1f);
                    }
                }
            }

            // ── 얼굴 옆 잔머리 (귀 앞으로 내려와 얼굴선을 감쌈) ──
            float sl = b.Param("hair_side.length");
            string sideHair = LegacySide(b.Shape(R.HairSide));
            if (sideHair != "side_none")
                for (int s = -1; s <= 1; s += 2)
                {
                    float endY = (sideHair == "side_short" ? -0.07f : sideHair == "side_ear" ? -0.13f : -0.34f) * sl;
                    // 귀 앞 잔머리 2가닥
                    for (int k = 0; k < 2; k++)
                    {
                        var p0 = OnScalp(new Vector3(s * 0.62f, 0.62f, 0.5f), 0.016f);
                        var p1 = new Vector3(s * (R0 * 0.92f), 0.06f, 0.1f - k * 0.02f);
                        var p2 = new Vector3(s * (R0 * 0.88f + 0.01f), endY * 0.55f, 0.085f - k * 0.02f);
                        var p3 = new Vector3(s * (R0 * 0.8f + k * 0.012f), endY - k * 0.03f, 0.075f - k * 0.025f);
                        Strand(head, p0, p1, p2, p3, k == 0 ? 0.04f : 0.05f, 0.016f, Vector3.forward, "잔머리", true, k == 0 ? 1f : 0.9f);
                    }
                    // 귀 뒤쪽 옆머리
                    for (int k = 0; k < 2; k++)
                    {
                        float z = 0.02f - k * 0.05f;
                        var p0 = OnScalp(new Vector3(s * 0.8f, 0.55f, z * 4f), 0.014f);
                        var p1 = new Vector3(s * (R0 + 0.03f), 0.0f, z + 0.01f);
                        var p2 = new Vector3(s * (R0 + 0.028f), endY * 0.6f, z + 0.01f);
                        var p3 = new Vector3(s * (R0 + 0.005f), endY - 0.01f - k * 0.02f, z + 0.015f);
                        Strand(head, p0, p1, p2, p3, 0.06f, 0.022f, Vector3.forward, "옆머리", true, 0.9f);
                    }
                }

            // ── 뒷머리: 안쪽 겹(짙고 짧게) + 바깥 겹 ──
            float bl = b.Param("hair_back.length"), tie = b.Param("hair_back.tie");
            string back = LegacyBack(b.Shape(R.HairBack));
            float shortEnd = back == "bob" ? -0.1f * bl : back == "long" ? -0.42f * bl : -0.14f;
            Transform backParent = back == "long" ? SwayPivot(head, new Vector3(0, 0.04f, -0.06f), 0.7f, 0, "뒷머리 흔들림") : head;
            Vector3 bo = back == "long" ? new Vector3(0, 0.04f, -0.06f) : Vector3.zero;
            for (int layer = 0; layer < 2; layer++)
            {
                int nb = layer == 0 ? (m_Detail ? 7 : 5) : (m_Detail ? 10 : 6);
                for (int i = 0; i < nb; i++)
                {
                    float a = Mathf.Lerp(-118f, 118f, i / (float)(nb - 1)) * Mathf.Deg2Rad + (layer == 0 ? 0.08f : 0f);
                    var dir = new Vector3(Mathf.Sin(a), 0f, -Mathf.Cos(a));
                    float end = shortEnd * (layer == 0 ? 0.9f : 1f) - (i % 3) * 0.015f;
                    float spread = back == "long" ? 0.05f : back == "bob" ? 0.02f : 0.012f;
                    float lift = layer == 0 ? 0f : 0.008f;
                    var p0 = OnScalp(new Vector3(dir.x * 0.5f, 0.85f, dir.z * 0.5f), 0.016f) - bo;
                    var p1 = dir * (R0 + 0.04f + lift) + new Vector3(0, 0.06f, 0) - bo;
                    var p2 = dir * (R0 + 0.03f + spread + lift) + new Vector3(0, end * 0.5f, 0) - bo;
                    var p3 = dir * (R0 + (back == "bob" ? -0.012f : spread) + lift) + new Vector3(0, end, 0) - bo;
                    Strand(backParent, p0, p1, p2, p3, back == "long" ? 0.09f : 0.078f, 0.024f, Vector3.Cross(Vector3.up, dir), "뒷머리", true, layer == 0 ? 0.82f : 1f);
                }
            }
            var scrunchie = Color.Lerp(new Color(0.85f, 0.2f, 0.3f), m_HairC, 0.2f);
            switch (back)
            {
                case "twin":
                    for (int s = -1; s <= 1; s += 2)
                    {
                        var tieP = new Vector3(s * (R0 + 0.008f), 0.075f + tie, -0.055f);
                        Piece(PrimitiveType.Sphere, head, tieP, new Vector3(0.03f, 0.042f, 0.042f), scrunchie, 0.1f, "머리끈");
                        var piv = SwayPivot(head, tieP, 1f, s, "양갈래 흔들림");
                        TailBundle(piv, new Vector3(s * 0.1f, 0.035f, -0.02f), new Vector3(s * 0.12f, -0.38f * bl, -0.05f), 0.078f, s);
                    }
                    break;
                case "pony":
                    {
                        var tieP = new Vector3(0, 0.1f + tie, -R0 - 0.012f);
                        Piece(PrimitiveType.Sphere, head, tieP, new Vector3(0.045f, 0.04f, 0.03f), scrunchie, 0.1f, "머리끈");
                        var piv = SwayPivot(head, tieP, 1f, 0, "포니테일 흔들림");
                        TailBundle(piv, new Vector3(0, 0.07f, -0.09f), new Vector3(0, -0.33f * bl, -0.13f), 0.095f, 0);
                        break;
                    }
                case "buns":
                    for (int s = -1; s <= 1; s += 2)
                    {
                        var c = new Vector3(s * 0.09f, 0.15f + tie, -0.04f);
                        MeshKit.Make(MeshKit.Head(0.055f * Mathf.Lerp(1f, bl, 0.5f), 1f, 1f, 1f, 1f), head, c, Quaternion.identity, m_HairCapMat, "똥머리");
                        // 똥머리를 감은 결
                        for (int k = 0; k < 3; k++)
                        {
                            float a = k * 2.1f;
                            var o = new Vector3(Mathf.Cos(a), 0.3f, Mathf.Sin(a)) * 0.05f;
                            Strand(head, c + o * 0.4f + new Vector3(0, 0.045f, 0), c + o * 1.3f + new Vector3(0, 0.02f, 0), c + new Vector3(-o.z, -0.01f, o.x) * 1.2f, c + new Vector3(-o.x, -0.035f, -o.z), 0.035f, 0.012f, Vector3.up, "똥머리 결", false, 0.95f);
                        }
                        Strand(head, c + new Vector3(s * 0.03f, 0.02f, 0.02f), c + new Vector3(s * 0.07f, 0.0f, 0.03f), c + new Vector3(s * 0.08f, -0.06f, 0.02f), c + new Vector3(s * 0.07f, -0.11f, 0.01f), 0.03f, 0.012f, Vector3.forward, "잔머리");
                    }
                    break;
            }

            // ── 바보털 ──
            string tuft = b.Shape(R.HairTuft);
            if (tuft != "tuft_none")
            {
                int nt = tuft == "tuft_two" ? 2 : 1;
                for (int k = 0; k < nt; k++)
                {
                    float o = k == 0 ? 0f : -0.025f;
                    var p0 = OnScalp(new Vector3(o, 1f, 0.25f), 0.01f);
                    var g = SwayPivot(head, p0, 1.6f, 0, "바보털");
                    Strand(g, Vector3.zero, new Vector3(0.01f, 0.05f, 0.015f), new Vector3(0.045f - k * 0.07f, 0.075f, 0.04f), new Vector3(0.065f - k * 0.1f, 0.045f, 0.06f), 0.024f, 0.01f, Vector3.right, "바보털", false);
                }
            }
        }

        /// <summary>묶은 머리 다발 (양갈래·포니테일): 묶은 자리(pivot 원점)에서 바깥으로 휘어 내려오는 가닥들.</summary>
        void TailBundle(Transform pivot, Vector3 bulge, Vector3 end, float width, int s)
        {
            int n = m_Detail ? 5 : 3;
            var side = s == 0 ? Vector3.right : Vector3.forward;
            for (int k = 0; k < n; k++)
            {
                float o = (k - (n - 1) * 0.5f) * 0.02f;
                var off = side * o;
                bool inner = k == 0 || k == n - 1;
                Strand(pivot, off * 0.3f, bulge + off + new Vector3(0, 0.01f * k, 0), Vector3.Lerp(bulge, end, 0.55f) + off * 1.5f + new Vector3(s * 0.025f, 0, 0),
                    end + off * 2f + new Vector3(0, -(k % 2) * 0.035f, 0), width * (inner ? 0.8f : 1.1f), 0.04f, side, "묶은 머리", true, inner ? 0.86f : 1f);
            }
            // 묶은 자리에서 위로 삐친 짧은 가닥
            Strand(pivot, Vector3.zero, new Vector3(s * 0.03f, 0.03f, -0.01f), new Vector3(s * 0.05f, 0.04f, -0.02f), new Vector3(s * 0.07f, 0.02f, -0.03f), 0.03f, 0.012f, side, "묶은 머리 끝", false);
        }

        /// <summary>머리·귀 의상 조각을 생김새 이름표(OutfitPiece.Style)로 만든다. col 은 조각 색, hair 는 머리카락 색.</summary>
        void BuildAccessory(string style, Color col, Color hair)
        {
            var h = m_Head;
            switch (style)
            {
                case "ribbon": // 큰 리본
                    var red = col;
                    var l = Prim.Box(h, new Vector3(-0.07f, 0.19f, -0.06f), new Vector3(0.12f, 0.08f, 0.03f), red, false, "리본");
                    l.transform.localRotation = Quaternion.Euler(0, 0, 20f);
                    var r = Prim.Box(h, new Vector3(0.07f, 0.19f, -0.06f), new Vector3(0.12f, 0.08f, 0.03f), red, false, "리본");
                    r.transform.localRotation = Quaternion.Euler(0, 0, -20f);
                    Prim.Box(h, new Vector3(0, 0.19f, -0.06f), new Vector3(0.04f, 0.05f, 0.04f), red * 0.8f, false, "리본 매듭");
                    break;
                case "cat_ears": // 고양이 귀 (색을 정하지 않으면 머리카락 색)
                    for (int s = -1; s <= 1; s += 2)
                    {
                        var ear = Prim.Box(h, new Vector3(0.1f * s, 0.19f, 0f), new Vector3(0.07f, 0.09f, 0.03f), col, false, "고양이 귀");
                        ear.transform.localRotation = Quaternion.Euler(0, 0, -25f * s + 45f);
                        Prim.Box(ear.transform, new Vector3(0, -0.05f, 0.55f), new Vector3(0.6f, 0.6f, 0.2f), new Color(1f, 0.75f, 0.8f), false, "귀 안쪽");
                    }
                    break;
                case "glasses": // 안경
                    var frame = col;
                    float gap = m_Body.Param("eyes.gap"), ey = -0.005f + m_Body.Param("eyes.height");
                    for (int s = -1; s <= 1; s += 2)
                        Prim.Make(PrimitiveType.Cylinder, h, new Vector3(0.055f * gap * s, ey, 0.155f), new Vector3(0.075f, 0.004f, 0.075f), frame, false, "안경알")
                            .transform.localRotation = Quaternion.Euler(90, 0, 0);
                    Prim.Box(h, new Vector3(0, ey + 0.005f, 0.156f), new Vector3(0.04f, 0.008f, 0.008f), frame, false, "안경 다리");
                    break;
                case "flower_pin": // 꽃 머리핀
                    var petal = col;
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

        /// <summary>부위마다 금이 간 자국 하나. 금이 늘면 그물만 더 많은 것으로 바꾼다 (모든 인형이 나눠 쓰는 작은 그물).</summary>
        readonly MeshFilter[] m_Wounds = new MeshFilter[7];
        readonly int[] m_WoundShown = new int[7];
        static readonly Dictionary<int, Mesh> s_WoundMesh = new Dictionary<int, Mesh>();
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
                if (want != m_WoundShown[i]) ShowWounds((BodyPartType)i, want);
            }
        }

        void ShowWounds(BodyPartType part, int count)
        {
            int i = (int)part;
            m_WoundShown[i] = count;
            if (count == 0)
            {
                if (m_Wounds[i] != null) m_Wounds[i].gameObject.SetActive(false);
                return;
            }
            WoundPlace(part, out var parent, out var at, out float r);
            if (m_Wounds[i] == null)
            {
                var go = MeshKit.Make(null, parent, at, Quaternion.identity, Mats.Toon(new Color(0.12f, 0.1f, 0.12f), 0f), "손상");
                // 살갗에 붙은 몇 밀리미터짜리 금이라 그림자는 보이지 않는다
                go.GetComponent<Renderer>().shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                m_Wounds[i] = go.GetComponent<MeshFilter>();
                if (m_BodyHidden) go.GetComponent<Renderer>().forceRenderingOff = true;
            }
            m_Wounds[i].sharedMesh = WoundMesh(r, count);
            m_Wounds[i].gameObject.SetActive(true);
        }

        void WoundPlace(BodyPartType part, out Transform parent, out Vector3 at, out float r)
        {
            switch (part)
            {
                case BodyPartType.Head: parent = m_Head; at = new Vector3(0.05f, 0.04f, 0.13f); r = 0.03f; break;
                case BodyPartType.Chest: parent = m_Spine; at = new Vector3(0.04f, m_Sk.T(1.12f) - m_SpineY, 0.1f * m_Sk.Width); r = 0.04f; break;
                case BodyPartType.Stomach: parent = m_Spine; at = new Vector3(-0.03f, m_Sk.T(0.93f) - m_SpineY, 0.088f * m_Sk.Width); r = 0.03f; break;
                case BodyPartType.LeftArm: parent = m_ElbowL; at = new Vector3(0, -0.06f, 0.036f); r = 0.025f; break;
                case BodyPartType.RightArm: parent = m_ElbowR; at = new Vector3(0, -0.06f, 0.036f); r = 0.025f; break;
                case BodyPartType.LeftLeg: parent = m_LegL; at = new Vector3(0, -0.2f, 0.062f); r = 0.035f; break;
                default: parent = m_LegR; at = new Vector3(0, -0.2f, 0.062f); r = 0.035f; break;
            }
            WoundOnCloth(part, ref at);
            if (m_Avatar != null)
                at.z = part == BodyPartType.Head ? m_Avatar.FrontHead : part == BodyPartType.Chest ? m_Avatar.FrontChest : part == BodyPartType.Stomach ? m_Avatar.FrontStomach
                    : part == BodyPartType.LeftArm || part == BodyPartType.RightArm ? m_Avatar.FrontArm - m_Avatar.ShoulderZ : m_Avatar.FrontLeg;
        }

        /// <summary>금 count 군데 (한 군데는 어긋난 짧은 선 둘). r 은 퍼진 폭.</summary>
        static Mesh WoundMesh(float r, int count)
        {
            int key = Mathf.RoundToInt(r * 10000f) * 4 + count;
            if (s_WoundMesh.TryGetValue(key, out var mesh) && mesh != null) return mesh;
            var box = DollShapes.Box;
            var v = new List<Vector3>();
            var n = new List<Vector3>();
            var t = new List<int>();
            void Line(Vector3 at, Vector3 size, float turn)
            {
                var q = Quaternion.Euler(0, 0, turn);
                foreach (int i in box.T) t.Add(v.Count + i);
                for (int i = 0; i < box.V.Length; i++) { v.Add(at + q * Vector3.Scale(box.V[i], size)); n.Add(q * box.N[i]); }
            }
            for (int k = 0; k < count; k++)
            {
                var c = new Vector3((k - 1) * r * 0.7f, (k % 2) * r * 0.6f - r * 0.3f, 0.002f * k);
                Line(c + new Vector3(-0.004f, 0.004f, 0), new Vector3(0.014f, 0.0025f, 0.003f), -50f + k * 20f);
                Line(c + new Vector3(0.004f, -0.003f, 0), new Vector3(0.012f, 0.0025f, 0.003f), 25f - k * 10f);
            }
            mesh = new Mesh { name = "금" };
            mesh.SetVertices(v);
            mesh.SetNormals(n);
            mesh.SetTriangles(t, 0);
            mesh.RecalculateBounds();
            s_WoundMesh[key] = mesh;
            return mesh;
        }
    }
}
