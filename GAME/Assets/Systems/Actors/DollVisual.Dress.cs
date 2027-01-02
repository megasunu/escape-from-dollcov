using System.Collections.Generic;
using Dollcov.Core.Appearance;
using Dollcov.Core.Enemies;
using UnityEngine;
using R = Dollcov.Core.Appearance.BodyRegions;

namespace Dollcov.Game
{
    /// <summary>
    /// 적의 차림새: 겉옷, 바지, 장갑, 신발. 무엇을 입을지는 규칙(<see cref="EnemyWardrobe"/>)이 정하고 여기서는 모양만 만든다.
    /// 옷이 몸을 다 덮으므로 그 속의 몸 조각(몸통, 팔, 다리)은 만들지 않는다. 조각은 모두 관절에 붙는 만화풍 조각이라 MergeBody 가 몸 그물에 함께 합친다
    /// (그리는 횟수가 늘지 않는다). 판정 충돌체와 관절은 건드리지 않고 난수도 쓰지 않는다.
    /// 조끼와 주머니와 표시는 DollVisual.DressGear.cs, 모자는 DollVisual.DressHead.cs.
    /// </summary>
    public partial class DollVisual
    {
        /// <summary>겉옷의 두께(미터). 총을 쥔 자리와 붕대, 다친 자국을 이만큼 바깥으로 옮긴다.</summary>
        float m_Cloth, m_SleeveCloth;
        /// <summary>가슴 앞에 덧입은 조끼와 주머니까지의 두께.</summary>
        float m_ChestGear;
        EnemyOutfit Dress => m_Costume.Dress;
        /// <summary>이 인형의 키에 맞춰 만든 옷 그물. 몸에 합치고 나면 쓸 데가 없다.</summary>
        Dictionary<string, Mesh> m_Sewing;

        /// <summary>옷 그물을 지운다. 합치지 못해 조각마다 그리는 인형이면 사라질 때 지운다.</summary>
        void DropSewing()
        {
            if (m_Sewing == null) return;
            foreach (var m in m_Sewing.Values) if (m != null) Destroy(m);
            m_Sewing = null;
        }

        // 겉옷 몸통의 단면: 높이(기준 체형), 옆 반지름, 앞뒤 반지름 (두께는 따로 더한다)
        static readonly float[] s_CoatY = { 0.83f, 0.9f, 1f, 1.1f, 1.18f, 1.245f, 1.285f, 1.31f };
        static readonly float[] s_CoatX = { 0.126f, 0.124f, 0.131f, 0.144f, 0.156f, 0.154f, 0.118f, 0.064f };
        static readonly float[] s_CoatZ = { 0.092f, 0.092f, 0.098f, 0.104f, 0.102f, 0.086f, 0.068f, 0.054f };
        const float CoatMidZ = 0.003f;

        /// <summary>기준 높이 y 에서 겉옷 겉면의 반지름 (x 옆, y 앞뒤).</summary>
        Vector2 CoatAt(float y, float more = 0f)
        {
            int i = 1;
            while (i < s_CoatY.Length - 1 && y > s_CoatY[i]) i++;
            float t = Mathf.InverseLerp(s_CoatY[i - 1], s_CoatY[i], y), w = m_Sk.Width;
            float cloth = (m_Cloth + more) * (y > 1.26f ? 0.6f : 1f);
            return new Vector2(Mathf.Lerp(s_CoatX[i - 1], s_CoatX[i], t) * w + cloth, Mathf.Lerp(s_CoatZ[i - 1], s_CoatZ[i], t) * w + cloth);
        }

        /// <summary>겉옷 겉면의 한 점 (모델 기준). turn 은 앞에서 오른쪽으로 돌린 각도, lift 는 겉면에서 띄운 거리.</summary>
        Vector3 OnCoat(float y, float turn, float lift)
        {
            var r = CoatAt(y);
            float a = turn * Mathf.Deg2Rad;
            return new Vector3(Mathf.Sin(a) * (r.x + lift), m_Sk.T(y), Mathf.Cos(a) * (r.y + lift) + CoatMidZ);
        }

        // ── 조각 ─────────────────────────────

        static Mesh s_Pad, s_Ball;

        /// <summary>모서리를 깎은 한 변 1 상자 (주머니, 챙, 판). 법선이 이어져 외곽선이 벌어지지 않는다.</summary>
        static Mesh PadMesh => s_Pad != null ? s_Pad : s_Pad = Lathe("옷 판", new[] { -0.5f, -0.5f, -0.3f, 0.3f, 0.5f, 0.5f }, new[] { 0.02f, 0.34f, 0.5f, 0.5f, 0.34f, 0.02f }, 12, 5f);
        static Mesh BallMesh => s_Ball != null ? s_Ball : s_Ball = Lathe("옷 공", new[] { -0.5f, -0.43f, -0.25f, 0f, 0.25f, 0.43f, 0.5f }, new[] { 0.01f, 0.25f, 0.433f, 0.5f, 0.433f, 0.25f, 0.01f }, 12, 2f);

        /// <summary>y 축 둘레로 돌려 만든 그물. power 2 는 둥근 단면, 클수록 네모에 가깝다.</summary>
        static Mesh Lathe(string name, float[] ys, float[] rs, int sides, float power)
        {
            var v = new List<Vector3>();
            var t = new List<int>();
            for (int i = 0; i < ys.Length; i++)
                for (int k = 0; k < sides; k++)
                {
                    // 네모난 단면은 모서리에 점이 놓이게 반 칸 돌린다
                    float a = (k + (power > 2f ? 0.5f : 0f)) / sides * Mathf.PI * 2f, c = Mathf.Cos(a), s = Mathf.Sin(a);
                    float d = Mathf.Pow(Mathf.Pow(Mathf.Abs(c), power) + Mathf.Pow(Mathf.Abs(s), power), -1f / power);
                    v.Add(new Vector3(c * d * rs[i], ys[i], s * d * rs[i]));
                }
            for (int i = 0; i < ys.Length - 1; i++)
                for (int k = 0; k < sides; k++)
                {
                    int a = i * sides + k, b = i * sides + (k + 1) % sides;
                    t.Add(a); t.Add(a + sides); t.Add(b);
                    t.Add(b); t.Add(a + sides); t.Add(b + sides);
                }
            var m = new Mesh { name = name };
            m.SetVertices(v);
            m.SetTriangles(t, 0);
            m.RecalculateNormals();
            m.RecalculateBounds();
            return m;
        }

        /// <summary>깎은 상자 하나.</summary>
        Transform Pad(Transform at, Vector3 pos, Vector3 size, Color c, string name, Quaternion? turn = null, float gloss = 0f)
        {
            float big = Mathf.Max(size.x, Mathf.Max(size.y, size.z));
            var t = MeshKit.Make(PadMesh, at, pos, turn ?? Quaternion.identity, Mats.Toon(c, Outline(big), gloss), name).transform;
            t.localScale = size;
            return t;
        }

        Transform Ball(Transform at, Vector3 pos, Vector3 size, Color c, string name, bool skin = false, float gloss = 0f)
        {
            var t = MeshKit.Make(BallMesh, at, pos, Quaternion.identity, Mats.Toon(c, Outline(size.y), gloss, skin), name).transform;
            t.localScale = size;
            return t;
        }

        /// <summary>곧은 관. 끝을 둥글게 덮지 않는다 (속이 비칠 만한 끝은 마지막 단면을 좁혀 막는다).</summary>
        GameObject Tube(Transform at, Vector3[] c, Vector2[] r, Color col, string name, int sides = 14, float gloss = 0f, float outline = 0.0032f, bool capA = false, bool capB = false)
            => Surf(MeshKit.Loft(c, r, sides, null, null, capA, capB), at, Vector3.zero, Quaternion.identity, col, name, false, outline, gloss);

        /// <summary>관절 둘레의 띠 (완장, 반사 띠, 소맷단). r 은 안쪽 반지름, thick 은 겉으로 나온 두께.</summary>
        void Band(Transform at, float x, float z, float y, Vector2 r, float high, float thick, Color c, string name, float gloss = 0f)
        {
            Vector3 P(float h) => new Vector3(x, y + h * high, z);
            var inner = r - new Vector2(0.004f, 0.004f);
            var outer = r + new Vector2(thick, thick);
            Tube(at, new[] { P(-0.5f), P(-0.49f), P(0.49f), P(0.5f) }, new[] { inner, outer, outer, inner }, c, name, 14, gloss, high >= 0.03f ? 0.002f : 0f);
        }

        /// <summary>겉옷 몸통 둘레의 띠. 몸통의 굵기를 따른다.</summary>
        void CoatBand(float y0, float y1, float thick, Color c, string name, float gloss = 0f)
        {
            Vector3 P(float y) => new Vector3(0, m_Sk.T(y), CoatMidZ);
            float mid = (y0 + y1) * 0.5f;
            Tube(Model, new[] { P(y0), P(y0 + 0.001f), P(mid), P(y1 - 0.001f), P(y1) },
                new[] { CoatAt(y0, -0.004f), CoatAt(y0, thick), CoatAt(mid, thick), CoatAt(y1, thick), CoatAt(y1, -0.004f) }, c, name, 18, gloss, 0.002f);
        }

        // ── 몸 ─────────────────────────────

        /// <summary>BuildBody 에서 몸통·팔·다리 대신 부른다.</summary>
        void BuildDressed(BodyPreset b, Skeleton sk)
        {
            var d = Dress;
            m_Cloth = d.Quilted ? 0.034f : d.Coat == CoatCut.Parka ? 0.032f : d.Coat == CoatCut.Rain ? 0.022f : d.Coat == CoatCut.Hoodie ? 0.018f : 0.012f;
            m_SleeveCloth = m_Cloth * 0.6f;
            m_ChestGear = ChestGearDepth(d);

            DressNeck(b, sk);
            DressTorso(d, sk);
            for (int side = 0; side < 2; side++)
            {
                DressArm(d, b, sk, side);
                DressLeg(d, sk, side);
            }
            DressGear(d, sk);
        }

        void DressNeck(BodyPreset b, Skeleton sk)
        {
            float nw = b.Param("neck.width") * (b.Shape(R.Neck) == "neck_thin" ? 0.85f : 1f);
            SkinSurf(MeshKit.Loft(new[] { new Vector3(0, sk.T(1.28f), -0.005f), new Vector3(0, sk.HeadY - 0.09f, 0f) },
                new[] { new Vector2(0.042f * nw, 0.038f * nw), new Vector2(0.034f * nw, 0.032f * nw) }), Model, Vector3.zero, "목");
        }

        void DressTorso(EnemyOutfit d, Skeleton sk)
        {
            var coat = C(d.CoatColor);
            var trim = C(d.TrimColor);
            float w = sk.Width, gloss = d.Coat == CoatCut.Rain ? 0.7f : 0f;

            // 몸통
            var at = new List<Vector3>();
            var r = new List<Vector2>();
            for (int i = 0; i < s_CoatY.Length; i++)
            {
                at.Add(new Vector3(0, sk.T(s_CoatY[i]), CoatMidZ));
                r.Add(CoatAt(s_CoatY[i]));
            }
            Surf(MeshKit.Loft(at, r, 20, null, null, false, false), Model, Vector3.zero, Quaternion.identity, coat, "겉옷", false, 0.0032f, gloss);
            if (d.Quilted)
                // 누빈 옷: 불룩한 마디 셋
                for (int k = 0; k < 3; k++) Quilt(0.895f + k * 0.1f, 0.095f, coat);

            // 바지 골반. 아래 끝은 가랑이로 둥글게 모인다
            var pants = d.Coat == CoatCut.Work ? coat : C(d.PantsColor);
            Vector3 Hp(float y) => new Vector3(0, sk.T(y), 0);
            Tube(Model, new[] { Hp(0.655f), Hp(0.675f), Hp(0.72f), Hp(0.79f), Hp(0.875f) },
                new[] { new Vector2(0.03f, 0.03f) * w, new Vector2(0.085f, 0.07f) * w, new Vector2(0.14f, 0.1f) * w, new Vector2(0.158f, 0.112f) * w, new Vector2(0.14f, 0.104f) * w }, pants, "바지 골반", 18);

            // 웃옷 자락 (허리띠 아래로 내려온다)
            bool longer = d.Quilted || d.Regal || d.Coat == CoatCut.Parka || d.Coat == CoatCut.Rain;
            float hem = d.Coat == CoatCut.Work ? 0f : longer ? 0.665f : 0.75f;
            if (hem > 0f)
            {
                float more = m_Cloth * 0.7f;
                Vector2 Out(float x, float z) => new Vector2(x * w + more, z * w + more);
                Tube(Model, new[] { Hp(0.888f), Hp(0.84f), Hp(0.79f), Hp(hem), Hp(hem - 0.001f) },
                    new[] { Out(0.14f, 0.104f), Out(0.158f, 0.114f), Out(0.172f, 0.124f), longer ? Out(0.19f, 0.15f) : Out(0.18f, 0.132f), Out(0.15f, 0.1f) }, coat, "웃옷 자락", 18, gloss);
                if (d.Regal || d.Coat == CoatCut.Parka)
                    Tube(Model, new[] { Hp(hem + 0.02f), Hp(hem + 0.019f), Hp(hem - 0.003f), Hp(hem - 0.004f) }, new[] { Out(0.18f, 0.14f), Out(0.191f, 0.15f), Out(0.194f, 0.154f), Out(0.17f, 0.13f) }, trim, "웃옷 자락", 18, 0f, 0.002f);
            }

            // 깃
            float cy = 1.292f;
            var collar = d.Coat == CoatCut.Parka ? trim : d.Coat == CoatCut.Guard ? (d.Regal ? trim : new Color(0.93f, 0.92f, 0.9f)) : coat * 0.86f;
            collar.a = 1f;
            float fat = d.Coat == CoatCut.Parka ? 0.03f : d.Coat == CoatCut.Hoodie || d.Coat == CoatCut.Rain ? 0.02f : 0.01f;
            Ring(new Vector3(0, sk.T(cy + 0.018f), 0.002f), new Vector2(0.062f + fat, 0.056f + fat), new Vector2(0.007f + fat * 0.7f, 0.027f + fat * 0.3f), collar, "깃");
            if (d.Coat == CoatCut.Hoodie && d.Hat != HatKind.Hood)
                // 등에 젖혀 둔 두건
                Ball(Model, new Vector3(0, sk.T(1.255f), -0.1f * w - m_Cloth), new Vector3(0.2f, 0.12f, 0.085f), coat * 0.9f, "젖힌 두건");

            DressFront(d, coat, trim);
        }

        /// <summary>누빈 마디 하나.</summary>
        void Quilt(float y0, float high, Color c)
        {
            Vector3 P(float k) => new Vector3(0, m_Sk.T(y0 + high * k), CoatMidZ);
            Vector2 A(float k, float more) => CoatAt(y0 + high * k, more);
            Tube(Model, new[] { P(0f), P(0.15f), P(0.5f), P(0.85f), P(1f) }, new[] { A(0f, -0.002f), A(0.15f, 0.01f), A(0.5f, 0.017f), A(0.85f, 0.01f), A(1f, -0.002f) }, c, "누빔", 18, 0f, 0.002f);
        }

        /// <summary>가로로 놓인 고리 (깃, 목도리). r 은 고리 반지름, tube 는 단면의 반지름 (x 가로, y 세로).</summary>
        void Ring(Vector3 center, Vector2 r, Vector2 tube, Color c, string name, float tilt = 0f, Transform on = null)
        {
            const int N = 14;
            var at = new List<Vector3>();
            var rad = new List<Vector2>();
            var turn = Quaternion.Euler(tilt, 0, 0);
            for (int i = 0; i <= N; i++)
            {
                float a = i * Mathf.PI * 2f / N + Mathf.PI;
                at.Add(center + turn * new Vector3(Mathf.Sin(a) * r.x, 0, Mathf.Cos(a) * r.y));
                rad.Add(new Vector2(tube.y, tube.x));
            }
            Surf(MeshKit.Loft(at, rad, 8, null, Vector3.up, false, false), on != null ? on : Model, Vector3.zero, Quaternion.identity, c, name, false, 0.0024f);
        }

        /// <summary>겉옷 앞면을 따라 내려오는 좁은 줄 (여밈, 지퍼, 멜빵).</summary>
        void FrontLine(float turn, float y0, float y1, float wide, float thick, float lift, Color c, string name)
        {
            var at = new List<Vector3>();
            var r = new List<Vector2>();
            for (int i = 0; i <= 7; i++)
            {
                at.Add(OnCoat(Mathf.Lerp(y0, y1, i / 7f), turn, lift));
                r.Add(new Vector2(wide * 0.5f, thick * 0.5f));
            }
            Surf(MeshKit.Loft(at, r, 6, null, Quaternion.Euler(0, turn, 0) * Vector3.right, false, false), Model, Vector3.zero, Quaternion.identity, c, name, false, 0f);
        }

        void DressFront(EnemyOutfit d, Color coat, Color trim)
        {
            var seam = coat * 0.72f;
            seam.a = 1f;
            bool open = d.VestTier == 0 && !d.Apron;
            switch (d.Coat)
            {
                case CoatCut.Guard:
                    if (open)
                    {
                        // 셔츠 앞섶과 넥타이, 단추 두 줄
                        FrontLine(0f, 1.15f, 1.275f, 0.05f, 0.006f, 0f, new Color(0.93f, 0.92f, 0.9f), "셔츠");
                        FrontLine(0f, 1.12f, 1.27f, 0.02f, 0.006f, 0.003f, d.Regal ? C(0xB0202C) : new Color(0.13f, 0.13f, 0.17f), "넥타이");
                        for (int k = 0; k < 3; k++)
                            for (int s = -1; s <= 1; s += 2)
                                Ball(Model, OnCoat(0.94f + k * 0.07f, s * 14f, 0.002f), new Vector3(0.013f, 0.013f, 0.008f), trim, "단추", false, 0.8f);
                    }
                    for (int s = -1; s <= 1; s += 2)
                        Pad(Model, new Vector3(s * 0.135f * m_Sk.Width, m_Sk.T(1.262f) + m_Cloth, 0f), d.Regal ? new Vector3(0.1f, 0.022f, 0.11f) : new Vector3(0.085f, 0.012f, 0.045f), trim, "어깨 장식", Quaternion.Euler(0, 0, -s * 24f));
                    break;
                case CoatCut.Work:
                    // 반사 띠: 가슴과 팔과 정강이 (팔다리는 DressArm, DressLeg)
                    if (d.VestTier == 0) CoatBand(1.005f, 1.035f, 0.002f, trim, "반사 띠", 0.6f);
                    if (open) FrontLine(0f, 0.9f, 1.27f, 0.012f, 0.005f, 0f, seam, "지퍼");
                    break;
                default:
                    if (open) FrontLine(0f, 0.9f, 1.27f, d.Coat == CoatCut.Parka || d.Coat == CoatCut.Rain ? 0.03f : 0.012f, 0.006f, 0f, seam, "여밈");
                    if (d.Coat == CoatCut.Field && open)
                        for (int s = -1; s <= 1; s += 2)
                        {
                            Pad(Model, OnCoat(1.12f, s * 34f, 0.002f), new Vector3(0.062f, 0.07f, 0.014f), coat * 0.94f, "가슴 주머니", Quaternion.Euler(0, s * 30f, 0));
                            Pad(Model, OnCoat(1.148f, s * 34f, 0.006f), new Vector3(0.066f, 0.02f, 0.014f), seam, "주머니 덮개", Quaternion.Euler(0, s * 30f, 0));
                        }
                    break;
            }
        }

        // ── 팔 ─────────────────────────────

        void DressArm(EnemyOutfit d, BodyPreset b, Skeleton sk, int side)
        {
            var shoulder = side == 0 ? m_ArmL : m_ArmR;
            var elbow = side == 0 ? m_ElbowL : m_ElbowR;
            var wrist = side == 0 ? m_WristL : m_WristR;
            var coat = C(d.CoatColor);
            float w = sk.Width, k = m_SleeveCloth, U = sk.UpperArm, F = sk.Forearm, gloss = d.Coat == CoatCut.Rain ? 0.7f : 0f;
            Vector2 O(float r) => new Vector2(r * w + k, r * w + k);
            Tube(shoulder, new[] { new Vector3(0, -0.014f, 0), new Vector3(0, -U * 0.45f, 0), new Vector3(0, -U, 0) }, new[] { O(0.05f), O(0.045f), O(0.038f) }, coat, "소매", 14, gloss, 0.0032f, true, true);
            Tube(elbow, new[] { new Vector3(0, 0f, 0), new Vector3(0, -F * 0.4f, 0), new Vector3(0, -F + 0.016f, 0), new Vector3(0, -F + 0.015f, 0) }, new[] { O(0.038f), O(0.038f), O(0.031f), new Vector2(0.015f, 0.015f) }, coat, "아래 소매", 14, gloss, 0.0032f, true);
            var cuff = d.Coat == CoatCut.Parka || d.Coat == CoatCut.Guard ? C(d.TrimColor) : coat * 0.78f;
            cuff.a = 1f;
            Band(elbow, 0, 0, -F + 0.028f, O(0.032f), 0.026f, 0.004f, cuff, "소맷단");
            if (d.Coat == CoatCut.Work) Band(shoulder, 0, 0, -U * 0.72f, O(0.0425f), 0.026f, 0.002f, C(d.TrimColor), "반사 띠", 0.6f);
            if (side == 0 && d.ArmbandColor >= 0) Band(shoulder, 0, 0, -U * 0.42f, O(0.0465f), 0.055f, 0.004f, C(d.ArmbandColor), "완장");

            // 장갑 낀 손 (멀리서만 보이는 적이라 둥근 덩이 하나. 크기와 자리는 BuildHand 와 같다)
            float hs = b.Param("hands.size") * (b.Shape(R.Hands) == "hands_small" ? 0.88f : 1f);
            m_HandScale = hs;
            Ball(wrist, new Vector3(0, -0.035f, 0) * hs, Vector3.one * 0.084f * hs, C(d.GloveColor), "장갑");
            Band(wrist, 0, 0, -0.004f, new Vector2(0.034f, 0.034f), 0.034f, 0.002f, C(d.GloveColor), "장갑 목");
        }

        // ── 다리 ─────────────────────────────

        void DressLeg(EnemyOutfit d, Skeleton sk, int side)
        {
            var hip = side == 0 ? m_LegL : m_LegR;
            var knee = side == 0 ? m_KneeL : m_KneeR;
            var coat = C(d.CoatColor);
            var pants = d.Coat == CoatCut.Work ? coat : C(d.PantsColor);
            float w = sk.Width, T = sk.Thigh, K = sk.Calf, puff = d.Coat == CoatCut.Parka || d.Quilted ? 0.008f : 0f;
            Vector2 O(float r) => new Vector2(r * w + puff, r * w + puff);
            Tube(hip, new[] { new Vector3(0, 0.02f, 0), new Vector3(0, -T * 0.4f, 0.003f), new Vector3(0, -T, 0) }, new[] { O(0.079f), O(0.073f), O(0.058f) }, pants, "바지", 14, 0f, 0.0032f, true, true);

            bool high = d.Boots != BootKind.Work;
            float top = -K * (d.Boots == BootKind.Rubber ? 0.3f : d.Boots == BootKind.Combat ? (d.BootTier >= 3 ? 0.36f : 0.5f) : 0.72f);
            Tube(knee, new[] { new Vector3(0, 0f, 0), new Vector3(0, top * 0.6f, -0.003f), new Vector3(0, top, 0), new Vector3(0, top - 0.02f, 0) }, new[] { O(0.058f), O(0.059f), O(0.057f), O(0.04f) }, pants, "바지 아래", 14, 0f, 0.0032f, true);
            if (d.Coat == CoatCut.Work && d.Boots == BootKind.Work) Band(knee, 0, 0, -K * 0.45f, O(0.061f), 0.026f, 0.002f, C(d.TrimColor), "반사 띠", 0.6f);

            // 우두머리의 뒷자락 (다리마다 하나씩 달아 걸을 때 뚫리지 않는다)
            if (d.Regal)
            {
                float y = -0.33f * sk.Height, back = -0.1f * w - m_Cloth;
                Pad(hip, new Vector3(0, y * 0.5f, back), new Vector3(0.185f, -y, 0.022f), coat, "뒷자락");
                Pad(hip, new Vector3(0, y + 0.008f, back), new Vector3(0.19f, 0.022f, 0.027f), C(d.TrimColor), "뒷자락 단");
            }

            // 신발: 목은 정강이에, 발은 발목에 (이름을 보고 BuildRig 가 나눈다)
            var boot = C(d.BootColor);
            float shine = d.Boots == BootKind.Rubber ? 0.9f : d.Boots == BootKind.Combat ? 0.25f : 0f;
            float ay = -K - 0.005f;
            Tube(knee, new[] { new Vector3(0, top + 0.001f, 0), new Vector3(0, top, 0), new Vector3(0, Mathf.Lerp(top, -K, 0.6f), 0), new Vector3(0, -K + 0.005f, 0), new Vector3(0, -K - 0.01f, 0) },
                new[] { O(0.045f), O(high ? 0.061f : 0.053f), O(high ? 0.05f : 0.047f), O(0.043f), O(0.03f) }, boot, "신발 목", 14, shine);
            if (d.Boots == BootKind.Combat)
                for (int i = 0; i < d.BootTier; i++) Band(knee, 0, 0, Mathf.Lerp(top, -K, 0.2f + i * 0.25f), O(0.058f - i * 0.0045f), 0.016f, 0.003f, boot * 0.6f, "신발 띠");
            if (d.Boots == BootKind.Rubber) Band(knee, 0, 0, top - 0.008f, O(0.0605f), 0.018f, 0.003f, boot * 0.75f, "장화 테");
            Surf(MeshKit.Loft(new[] { new Vector3(0, ay + 0.012f, -0.045f), new Vector3(0, ay + 0.002f, 0.02f), new Vector3(0, ay - 0.004f, 0.088f) },
                new[] { new Vector2(0.046f, 0.04f), new Vector2(0.05f, 0.035f), new Vector2(0.045f, 0.027f) }, 12, null, Vector3.right), knee, Vector3.zero, Quaternion.identity, boot, "신발", false, 0.003f, shine);
            Pad(knee, new Vector3(0, ay - 0.025f, 0.018f), new Vector3(0.104f, 0.019f, 0.235f), d.Boots == BootKind.Rubber ? boot * 0.6f : new Color(0.12f, 0.11f, 0.11f), "신발 밑창");

            if (d.KneePads)
            {
                float z = 0.058f * w + puff;
                Pad(knee, new Vector3(0, -0.006f, z), new Vector3(0.082f, 0.1f, 0.03f), new Color(0.17f, 0.17f, 0.18f), "무릎 보호대");
                Pad(knee, new Vector3(0, -0.006f, z + 0.013f), new Vector3(0.05f, 0.055f, 0.016f), new Color(0.28f, 0.28f, 0.29f), "무릎 보호대");
                Band(knee, 0, 0, -0.04f, O(0.058f), 0.014f, 0.003f, new Color(0.17f, 0.17f, 0.18f), "무릎 띠");
            }
        }

        // ── 자세가 읽는 값 ─────────────────────────────

        /// <summary>다친 자국을 살갗이 아니라 옷 겉면에 놓는다.</summary>
        void WoundOnCloth(Dollcov.Core.Health.BodyPartType part, ref Vector3 at)
        {
            if (Dress == null) return;
            const float Over = 0.002f;
            switch (part)
            {
                case Dollcov.Core.Health.BodyPartType.Head: break;
                case Dollcov.Core.Health.BodyPartType.Chest: at.z = CoatAt(1.12f).y + m_ChestGear + Over; break;
                case Dollcov.Core.Health.BodyPartType.Stomach: at.z = CoatAt(0.93f).y + CoatMidZ + (Dress.VestTier >= 3 ? 0.03f : 0f) + Over; break;
                case Dollcov.Core.Health.BodyPartType.LeftArm: case Dollcov.Core.Health.BodyPartType.RightArm: at.z = 0.037f * m_Sk.Width + m_SleeveCloth + Over; break;
default:
                    if (at.y > -0.3f && Dress.Apron) at.y = -0.3f; // 앞치마 아래
                    at.z = 0.068f * m_Sk.Width + 0.009f + Over;
                    break;
            }
        }
    }
}
