using System.Collections.Generic;
using Dollcov.Core.Enemies;
using UnityEngine;

namespace Dollcov.Game
{
    /// <summary>
    /// 적의 모자와 철모와 두건. 철모는 실제로 머리 방어구를 썼을 때만 그린다. 머리카락을 다 만든 뒤에 얹고,
    /// 묶은 머리는 모자 아래로 내리고 두건 속 머리카락은 지운다 (머리카락 만드는 차례와 난수는 그대로).
    /// </summary>
    public partial class DollVisual
    {
        const float HatZ = -0.012f;

        void DressHead()
        {
            var d = Dress;
            if (d.Hat == HatKind.None) return;
            TuckHair(d.Hat, d.HelmetTier);
            var c = C(d.HatColor);
            var dark = c * 0.74f;
            dark.a = 1f;
            switch (d.Hat)
            {
                case HatKind.Cap:
                    Dome(c, "모자", 0f, 0.082f, 0.194f, 0.14f, 0.192f, 0.19f, 0.168f, 0.225f, 0.12f, 0.245f, 0.058f, 0.25f, 0.004f);
                    Brim(0.096f, 0.262f, new Vector3(0.21f, 0.014f, 0.16f), 9f, dark, 0f);
                    Ball(m_Head, new Vector3(0, 0.25f, HatZ), Vector3.one * 0.022f, dark, "모자 꼭지");
                    break;
                case HatKind.Beanie:
                    Dome(c, "털모자", 0f, 0.09f, 0.196f, 0.15f, 0.192f, 0.205f, 0.166f, 0.245f, 0.118f, 0.268f, 0.06f, 0.274f, 0.004f);
                    HeadBand(0.066f, 0.126f, 0.206f, dark, "털모자 단");
                    break;
                case HatKind.HardHat:
                    Dome(c, "안전모", 0.9f, 0.088f, 0.206f, 0.14f, 0.204f, 0.19f, 0.178f, 0.225f, 0.126f, 0.245f, 0.06f, 0.25f, 0.004f);
                    HeadBand(0.084f, 0.098f, 0.226f, c, "안전모 테", 0.9f);
                    Brim(0.092f, 0.245f, new Vector3(0.2f, 0.014f, 0.09f), 6f, c, 0.9f);
                    for (int s = -1; s <= 1; s++)
                        Ridge(s * 0.045f, s == 0 ? 0.012f : 0.004f, c * 0.92f);
                    break;
                case HatKind.FurHat:
                    Dome(C(0x5A6068), "털가죽 모자", 0f, 0.1f, 0.2f, 0.16f, 0.2f, 0.2f, 0.18f, 0.228f, 0.12f, 0.24f, 0.05f, 0.243f, 0.004f);
                    HeadBand(0.076f, 0.155f, 0.226f, c, "털 테");
                    Pad(m_Head, new Vector3(0, 0.125f, 0.222f), new Vector3(0.17f, 0.085f, 0.05f), c * 1.08f, "털 앞단");
                    for (int s = -1; s <= 1; s += 2)
                        Pad(m_Head, new Vector3(s * 0.208f, 0.005f, -0.015f), new Vector3(0.045f, 0.18f, 0.125f), c, "털 귀덮개", Quaternion.Euler(0, 0, -s * 4f));
                    break;
                case HatKind.Boonie:
                    Dome(c, "챙 모자", 0f, 0.085f, 0.2f, 0.15f, 0.196f, 0.198f, 0.176f, 0.212f, 0.13f, 0.214f, 0.004f);
                    HeadBand(0.098f, 0.118f, 0.202f, dark, "모자 띠");
                    Lid(c, "넓은 챙", 0f, 0.05f, 0.19f, 0.06f, 0.286f, 0.065f, 0.296f, 0.071f, 0.292f, 0.094f, 0.2f);
                    break;
                case HatKind.PeakedCap:
                    HeadBand(0.084f, 0.134f, 0.2f, dark, "제모 띠");
                    Lid(c, "제모", 0f, 0.125f, 0.19f, 0.132f, 0.2f, 0.168f, 0.238f, 0.186f, 0.236f, 0.2f, 0.2f, 0.212f, 0.1f, 0.214f, 0.004f);
                    Brim(0.088f, 0.24f, new Vector3(0.2f, 0.013f, 0.11f), 20f, new Color(0.1f, 0.1f, 0.11f), 1f);
                    Pad(m_Head, new Vector3(0, 0.15f, 0.222f), new Vector3(0.042f, 0.046f, 0.014f), C(0xD9B24D), "모표", Quaternion.Euler(18f, 0, 0), 1f);
                    break;
                case HatKind.Kerchief:
                    Dome(c, "머릿수건", 0f, 0.092f, 0.202f, 0.13f, 0.2f, 0.18f, 0.172f, 0.21f, 0.12f, 0.222f, 0.055f, 0.224f, 0.004f);
                    HeadBand(0.084f, 0.112f, 0.205f, dark, "머릿수건 단");
                    for (int s = -1; s <= 1; s += 2)
                        Pad(m_Head, new Vector3(s * 0.032f, 0.045f, -0.232f), new Vector3(0.045f, 0.12f, 0.018f), c, "수건 매듭", Quaternion.Euler(-14f, 0, s * 20f));
                    break;
                case HatKind.Hood:
                    BuildHood(d, c);
                    break;
                case HatKind.Helmet:
                    BuildHelmet(d);
                    break;
            }
        }

        // ── 머리카락 정리 ─────────────────────────────

        void TuckHair(HatKind hat, int tier)
        {
            bool hood = hat == HatKind.Hood;
            bool deep = hood || hat == HatKind.Helmet;
            var gone = new List<Transform>();
            void Look(Transform t)
            {
                foreach (Transform c in t)
                {
                    string n = c.name;
                    if (n == "바보털" || n == "똥머리" || n == "똥머리 결") gone.Add(c);
                    else if (hood && (n == "뒷머리" || n == "옆머리" || n.StartsWith("묶은 머리") || n == "머리끈" || n == "귓바퀴" || n == "귓불" || n == "귓속")) gone.Add(c);
                    // 묶은 자리를 모자 아래로 내린다
                    else if (n == "포니테일 흔들림") c.localPosition += new Vector3(0, deep ? -0.19f : -0.13f, deep ? -0.012f : 0.004f);
                    else if (n == "양갈래 흔들림") c.localPosition += new Vector3(0, deep ? -0.15f : -0.085f, 0);
                    else if (n == "머리끈") c.localPosition += Mathf.Abs(c.localPosition.x) > 0.05f ? new Vector3(0, deep ? -0.15f : -0.085f, 0) : new Vector3(0, deep ? -0.19f : -0.13f, deep ? -0.012f : 0.004f);
                    Look(c);
                }
            }
            Look(m_Head);
            foreach (var t in gone)
            {
                // 관절을 겸하는 것(바보털)은 그리는 부분만 없어도 되므로 통째로 감춘다
                foreach (var r in t.GetComponentsInChildren<MeshRenderer>(true)) r.enabled = false;
            }
        }

        // ── 모자 조각 ─────────────────────────────

        /// <summary>둥근 덮개. rows 는 (높이, 반지름) 짝을 아래에서 위로.</summary>
        void Dome(Color c, string name, float gloss, params float[] rows) => Lid(c, name, gloss, rows);

        void Lid(Color c, string name, float gloss, params float[] rows)
        {
            var at = new Vector3[rows.Length / 2];
            var r = new Vector2[at.Length];
            for (int i = 0; i < at.Length; i++)
            {
                // 꼭대기로 갈수록 머리 모양을 따라 조금 뒤로
                at[i] = new Vector3(0, rows[i * 2], HatZ);
                r[i] = new Vector2(rows[i * 2 + 1], rows[i * 2 + 1] * 1.02f);
            }
            Tube(m_Head, at, r, c, name, 18, gloss);
        }

        void HeadBand(float y0, float y1, float r, Color c, string name, float gloss = 0f)
            => Lid(c, name, gloss, y0, r - 0.022f, y0 + 0.001f, r - 0.003f, (y0 + y1) * 0.5f, r, y1 - 0.001f, r - 0.003f, y1, r - 0.022f);

        void Brim(float y, float z, Vector3 size, float tilt, Color c, float gloss)
            => Pad(m_Head, new Vector3(0, y, z + HatZ), size, c, "챙", Quaternion.Euler(tilt, 0, 0), gloss);

        /// <summary>안전모 위의 앞뒤로 긴 골.</summary>
        void Ridge(float x, float lift, Color c)
        {
            var at = new List<Vector3>();
            var r = new List<Vector2>();
            c.a = 1f;
            for (int i = 0; i <= 8; i++)
            {
                float a = Mathf.Lerp(-58f, 58f, i / 8f) * Mathf.Deg2Rad;
                at.Add(new Vector3(x, 0.09f + Mathf.Cos(a) * (0.158f + lift * 0.5f) - Mathf.Abs(x) * 0.25f, HatZ + Mathf.Sin(a) * 0.2f));
                r.Add(new Vector2(0.011f, 0.006f + lift * 0.4f));
            }
            Surf(MeshKit.Loft(at, r, 6, null, Vector3.right, false, false), m_Head, Vector3.zero, Quaternion.identity, c, "안전모 골", false, 0f, 0.9f);
        }

        /// <summary>쓴 두건: 얼굴 앞이 둥글게 트인 덮개. 저격수는 뒤가 뾰족하고 헝겊이 달린다.</summary>
        void BuildHood(EnemyOutfit d, Color c)
        {
            bool point = d.Cloak;
            float gloss = d.Coat == CoatCut.Rain && !d.Cloak && !d.Quilted ? 0.7f : 0f;
            float fat = d.Quilted ? 0.012f : 0f;
            float[] z = { 0.141f, 0.14f, 0.125f, 0.06f, -0.03f, -0.12f, -0.185f, point ? -0.265f : -0.226f, point ? -0.31f : -0.232f };
            float[] r = { 0.178f, 0.196f, 0.214f, 0.23f, 0.234f, 0.208f, 0.158f, point ? 0.072f : 0.068f, 0.004f };
            float[] y = { 0.03f, 0.03f, 0.03f, 0.03f, 0.03f, 0.03f, 0.036f, point ? 0.075f : 0.04f, point ? 0.085f : 0.04f };
            var at = new List<Vector3>();
            var rad = new List<Vector2>();
            for (int i = 0; i < z.Length; i++)
            {
                at.Add(new Vector3(0, y[i], z[i]));
                rad.Add(new Vector2((r[i] + fat) * 0.98f, r[i] + fat));
            }
            Surf(MeshKit.Loft(at, rad, 20, null, Vector3.right, false, false), m_Head, Vector3.zero, Quaternion.identity, c, "두건", false, 0.0032f, gloss);
            if (d.Coat == CoatCut.Parka && !d.Cloak && !d.Quilted) HoodRim(C(d.TrimColor), 0.03f);
            if (!point) return;
            Color[] tone = { c * 0.8f, Color.Lerp(c, Color.white, 0.16f), Color.Lerp(c, C(0x6A5030), 0.35f) };
            for (int i = 0; i < 9; i++)
            {
                // 머리 위와 뒤에 비죽비죽 선 헝겊
                float a = Mathf.Lerp(-80f, 80f, i / 8f) * Mathf.Deg2Rad;
                float zz = (i % 3 - 1) * 0.075f - 0.02f;
                var p = new Vector3(Mathf.Sin(a) * 0.235f, 0.03f + Mathf.Cos(a) * 0.235f, zz);
                var col = tone[i % 3];
                col.a = 1f;
                Pad(m_Head, p, new Vector3(0.036f, 0.09f + i % 2 * 0.03f, 0.014f), col, "헝겊", Quaternion.Euler(0, 0, -a * Mathf.Rad2Deg) * Quaternion.Euler(-48f, 0, (i % 2 * 2 - 1) * 14f));
            }
        }

        /// <summary>두건 가장자리의 털.</summary>
        void HoodRim(Color c, float fat)
        {
            var at = new List<Vector3>();
            var r = new List<Vector2>();
            for (int i = 0; i <= 18; i++)
            {
                float a = i / 18f * Mathf.PI * 2f + Mathf.PI;
                at.Add(new Vector3(Mathf.Sin(a) * 0.206f, 0.03f + Mathf.Cos(a) * 0.208f, 0.118f));
                r.Add(new Vector2(fat * 0.8f, fat * 0.7f));
            }
            Surf(MeshKit.Loft(at, r, 8, null, Vector3.forward, false, false), m_Head, Vector3.zero, Quaternion.identity, c, "두건 털", false, 0.0024f);
        }

        void BuildHelmet(EnemyOutfit d)
        {
            var c = C(d.HelmetColor);
            var dark = c * 0.7f;
            dark.a = 1f;
            if (d.HelmetTier == 1)
            {
                // 둥근 철모: 아래로 벌어진 테
                Lid(c, "철모", 0.3f, 0.062f, 0.19f, 0.066f, 0.236f, 0.076f, 0.238f, 0.1f, 0.22f, 0.15f, 0.208f, 0.2f, 0.174f, 0.235f, 0.116f, 0.252f, 0.05f, 0.255f, 0.004f);
                HeadBand(0.104f, 0.122f, 0.222f, s_Strap, "철모 띠");
                return;
            }
            // 전술 철모: 귀까지 내려온 덮개, 옆 레일, 앞 받침
            Lid(c, "철모", 0.2f, 0.078f, 0.19f, 0.08f, 0.218f, 0.13f, 0.218f, 0.18f, 0.2f, 0.222f, 0.152f, 0.248f, 0.088f, 0.258f, 0.03f, 0.259f, 0.004f);
            for (int s = -1; s <= 1; s += 2)
            {
                Pad(m_Head, new Vector3(s * 0.212f, 0.035f, -0.03f), new Vector3(0.045f, 0.15f, 0.17f), c, "철모 귀덮개");
                Ball(m_Head, new Vector3(s * 0.232f, 0.01f, -0.02f), new Vector3(0.045f, 0.095f, 0.095f), dark, "귀마개");
                Pad(m_Head, new Vector3(s * 0.218f, 0.135f, 0f), new Vector3(0.018f, 0.024f, 0.16f), dark, "철모 레일");
            }
            Pad(m_Head, new Vector3(0, 0.05f, -0.222f), new Vector3(0.28f, 0.11f, 0.05f), c, "철모 뒷덮개", Quaternion.Euler(8f, 0, 0));
            if (d.Regal)
            {
                // 우두머리: 금빛 테와 높은 깃 장식, 뒤로 늘어진 붉은 천
                var gold = C(0xD9B24D);
                HeadBand(0.084f, 0.11f, 0.222f, gold, "금빛 테", 1f);
                for (int i = 0; i < 6; i++)
                {
                    float a = Mathf.Lerp(38f, -62f, i / 5f);
                    var turn = Quaternion.Euler(a, 0, 0);
                    Pad(m_Head, new Vector3(0, 0.07f, HatZ) + turn * new Vector3(0, 0.235f, 0), new Vector3(0.034f, 0.13f - Mathf.Abs(i - 2.5f) * 0.012f, 0.072f), C(i % 2 == 0 ? 0xB0202C : 0xC8303A), "깃 장식", turn);
                }
                for (int s = -1; s <= 1; s += 2)
                    Pad(m_Head, new Vector3(s * 0.045f, -0.06f, -0.262f), new Vector3(0.07f, 0.2f, 0.016f), C(0xB0202C), "붉은 천", Quaternion.Euler(-6f, 0, s * 7f));
                return;
            }
            Pad(m_Head, new Vector3(0, 0.165f, 0.2f), new Vector3(0.05f, 0.05f, 0.034f), dark, "철모 앞 받침", Quaternion.Euler(-16f, 0, 0));
            if (d.Kind == EnemyKind.Elite)
            {
                // 올려 쓴 보안경과 붉은 줄
                for (int s = -1; s <= 1; s += 2)
                {
                    Pad(m_Head, new Vector3(s * 0.055f, 0.128f, 0.212f), new Vector3(0.098f, 0.062f, 0.04f), new Color(0.12f, 0.12f, 0.13f), "보안경", Quaternion.Euler(-10f, s * 15f, 0));
                    Pad(m_Head, new Vector3(s * 0.057f, 0.129f, 0.229f), new Vector3(0.078f, 0.042f, 0.02f), C(0xC85A1E), "보안경 알", Quaternion.Euler(-10f, s * 15f, 0), 1f);
                }
                Ridge2(C(0xC8242C));
            }
        }

        /// <summary>정예 철모 한가운데의 붉은 줄.</summary>
        void Ridge2(Color c)
        {
            var at = new List<Vector3>();
            var r = new List<Vector2>();
            float[] y = { 0.18f, 0.222f, 0.248f, 0.26f, 0.248f, 0.222f, 0.18f, 0.13f }, z = { 0.204f, 0.155f, 0.09f, 0f, -0.09f, -0.155f, -0.204f, -0.222f };
            for (int i = 0; i < y.Length; i++)
            {
                at.Add(new Vector3(0, y[i], z[i] + HatZ));
                r.Add(new Vector2(0.02f, 0.006f));
            }
            Surf(MeshKit.Loft(at, r, 6, null, Vector3.right, false, false), m_Head, Vector3.zero, Quaternion.identity, c, "붉은 줄", false, 0f);
        }
    }
}
