using System.Collections.Generic;
using Dollcov.Core.Enemies;
using UnityEngine;

namespace Dollcov.Game
{
    /// <summary>
    /// 적이 겉옷 위에 찬 것: 방탄조끼, 멜빵, 탄창 주머니, 허리띠, 작은 가방, 무전기, 칼집, 목도리. 조끼는 실제로 입은 방어구가 있을 때만,
    /// 주머니는 들고 있는 총에 맞게 단다. 정예의 안테나 깃발, 저격수의 덮개, 가위 인형의 앞치마처럼 멀리서 윤곽으로 알아보는 표시도 여기서 만든다.
    /// </summary>
    public partial class DollVisual
    {
        static readonly Color s_Strap = new Color(0.2f, 0.18f, 0.15f), s_Gunmetal = new Color(0.2f, 0.21f, 0.22f);

        static float VestThick(int tier) => tier >= 3 ? 0.03f : tier == 2 ? 0.022f : tier == 1 ? 0.013f : 0f;

        static bool OnChest(PouchKind k) => k == PouchKind.Rifle || k == PouchKind.Smg || k == PouchKind.Box;

        /// <summary>겉옷 앞면에서 가장 앞으로 나온 것까지의 거리 (총을 이만큼 앞에 든다).</summary>
        static float ChestGearDepth(EnemyOutfit d) => VestThick(d.VestTier) + (d.Apron ? 0.006f : 0f);

        void DressGear(EnemyOutfit d, Skeleton sk)
        {
            DressBelt(d, sk);
            if (d.VestTier > 0) DressVest(d, sk);
            DressPouches(d, sk);
            if (d.ScarfColor >= 0) DressScarf(d, sk);
            if (d.Radio) DressRadio(d);
            if (d.Antenna) DressAntenna(d, sk);
            if (d.Cloak) DressCloak(d, sk);
            if (d.Apron) DressApron(d, sk);
            if (d.Quilted) DressHarness(d, sk);
            if (d.LongSheath)
            {
                // 등에 비스듬히 멘 긴 칼집
                var t = Pad(Model, OnCoat(1.06f, 180f, VestThick(d.VestTier) + (d.Cloak ? 0.045f : 0.02f)), new Vector3(0.032f, 0.56f, 0.024f), new Color(0.16f, 0.1f, 0.1f), "긴 칼집", Quaternion.Euler(0, 0, 32f));
                Pad(Model, t.localPosition + t.localRotation * new Vector3(0, 0.33f, 0), new Vector3(0.024f, 0.13f, 0.022f), new Color(0.45f, 0.34f, 0.22f), "칼자루", t.localRotation);
            }
        }

        Vector2 HipAt(float more)
        {
            bool hem = Dress.Coat != CoatCut.Work;
            return new Vector2(0.14f, 0.104f) * m_Sk.Width + Vector2.one * ((hem ? m_Cloth * 0.7f : 0f) + more);
        }

        Vector3 OnHip(float y, float turn, float lift)
        {
            var r = HipAt(lift);
            float a = turn * Mathf.Deg2Rad;
            return new Vector3(Mathf.Sin(a) * r.x, m_Sk.T(y), Mathf.Cos(a) * r.y);
        }

        void DressBelt(EnemyOutfit d, Skeleton sk)
        {
            // 윗몸이 숙으면 겉옷 아래 끝이 허리띠 속에서 움직인다. 위 끝을 안으로 모아 틈을 막는다
            Vector3 P(float y) => new Vector3(0, sk.T(y), 0);
            Tube(Model, new[] { P(0.868f), P(0.869f), P(0.9f), P(0.902f) }, new[] { HipAt(0f), HipAt(0.011f), HipAt(0.011f), new Vector2(0.11f, 0.08f) * sk.Width }, d.Regal ? C(0x8A1C26) : s_Strap, "허리띠", 18, 0f, 0.002f);
            Pad(Model, OnHip(0.885f, 0f, 0.013f), new Vector3(0.04f, 0.032f, 0.01f), d.Regal ? C(d.TrimColor) : new Color(0.5f, 0.48f, 0.42f), "허리띠 쇠", null, 0.8f);
            if (d.SideBag)
            {
                // 왼 허리 뒤의 작은 가방
                var turn = Quaternion.Euler(0, -125f, 0);
                var at = OnHip(0.845f, -125f, 0.036f);
                Pad(Model, at, new Vector3(0.13f, 0.1f, 0.055f), C(0x6E6246), "작은 가방", turn);
                Pad(Model, at + new Vector3(0, 0.026f, 0) + turn * new Vector3(0, 0, 0.006f), new Vector3(0.136f, 0.05f, 0.058f), C(0x5C5038), "작은 가방 덮개", turn);
            }
            if (d.Holster)
            {
                // 권총집 (권총은 손에 들었으므로 비어 있다)
                var turn = Quaternion.Euler(0, 88f, 0);
                Pad(Model, OnHip(0.82f, 88f, 0.022f), new Vector3(0.055f, 0.12f, 0.034f), new Color(0.24f, 0.17f, 0.12f), "권총집", turn);
            }
            if (d.Sheath)
            {
                var turn = Quaternion.Euler(0, -82f, 0) * Quaternion.Euler(0, 0, 8f);
                var at = OnHip(0.815f, -82f, 0.02f);
                Pad(Model, at, new Vector3(0.034f, 0.13f, 0.02f), new Color(0.26f, 0.18f, 0.12f), "칼집", turn);
                Pad(Model, at + turn * new Vector3(0, 0.095f, 0), new Vector3(0.022f, 0.07f, 0.02f), new Color(0.12f, 0.1f, 0.09f), "칼자루 허리띠", turn);
            }
        }

        void DressVest(EnemyOutfit d, Skeleton sk)
        {
            var c = C(d.VestColor);
            var dark = c * 0.72f;
            dark.a = 1f;
            float t = VestThick(d.VestTier), low = d.VestTier >= 3 ? 0.9f : 0.93f, high = 1.2f;
            Vector3 P(float y) => new Vector3(0, sk.T(y), CoatMidZ);
            var at = new List<Vector3> { P(low), P(low + 0.002f) };
            var r = new List<Vector2> { CoatAt(low, -0.003f), CoatAt(low, t) };
            for (float y = low + 0.06f; y < high - 0.03f; y += 0.06f) { at.Add(P(y)); r.Add(CoatAt(y, t)); }
            at.Add(P(high - 0.002f)); r.Add(CoatAt(high, t));
            at.Add(P(high)); r.Add(CoatAt(high, -0.003f));
            Surf(MeshKit.Loft(at, r, 20, null, null, false, false), Model, Vector3.zero, Quaternion.identity, c, "조끼");
            // 어깨끈 (앞에서 어깨를 넘어 뒤로)
            for (int s = -1; s <= 1; s += 2) Strap(s * 0.078f * sk.Width, 1.19f, d.VestTier >= 2 ? 0.055f : 0.04f, t + 0.002f, d.VestTier >= 2 ? c : dark, "조끼 어깨끈");
            if (d.VestTier >= 2)
            {
                // 판 주머니와 끼움 띠
                for (int f = 0; f < 2; f++)
                {
                    float turn = f * 180f;
                    Pad(Model, OnCoat(1.1f, turn, t + 0.002f), new Vector3(0.2f, 0.17f, 0.026f), c * 1.06f, "방탄판", Quaternion.Euler(0, turn, 0));
                    for (int k = 0; k < 2; k++) Pad(Model, OnCoat(1.13f + k * 0.03f, turn, t + 0.015f), new Vector3(0.16f, 0.011f, 0.008f), dark, "끼움 띠", Quaternion.Euler(0, turn, 0));
                }
            }
            if (d.VestTier >= 3)
            {
                // 목 보호대와 아랫배 덮개
                Ring(new Vector3(0, sk.T(1.265f), 0), new Vector2(0.1f, 0.088f), new Vector2(0.012f, 0.028f), dark, "목 보호대");
                Pad(Model, OnHip(0.8f, 0f, 0.026f), new Vector3(0.12f, 0.11f, 0.022f), c, "아랫배 덮개 허리띠");
            }
        }

        /// <summary>어깨를 넘어가는 끈. x 는 끈의 옆 자리, y 는 앞뒤 끝의 높이.</summary>
        void Strap(float x, float y, float wide, float lift, Color c, string name)
        {
            var at = new List<Vector3>();
            var r = new List<Vector2>();
            void Add(float h, float dir)
            {
                var e = CoatAt(h);
                float k = Mathf.Clamp(Mathf.Abs(x) / e.x, 0f, 0.96f);
                at.Add(new Vector3(x, m_Sk.T(h), dir * ((e.y + lift) * Mathf.Sqrt(1f - k * k)) + CoatMidZ));
                r.Add(new Vector2(wide * 0.5f, 0.007f));
            }
            const int Steps = 4;
            for (int i = 0; i <= Steps; i++) Add(Mathf.Lerp(y, 1.25f, i / (float)Steps), 1f);
            at.Add(new Vector3(x, m_Sk.T(1.292f) + m_Cloth * 0.6f + lift * 0.6f, 0.034f)); r.Add(new Vector2(wide * 0.5f, 0.007f));
            at.Add(new Vector3(x, m_Sk.T(1.292f) + m_Cloth * 0.6f + lift * 0.6f, -0.028f)); r.Add(new Vector2(wide * 0.5f, 0.007f));
            for (int i = Steps; i >= 0; i--) Add(Mathf.Lerp(y, 1.25f, i / (float)Steps), -1f);
            Surf(MeshKit.Loft(at, r, 8, null, Vector3.right, false, false), Model, Vector3.zero, Quaternion.identity, c, name, false, 0.002f);
        }

        void DressPouches(EnemyOutfit d, Skeleton sk)
        {
            if (d.Pouch == PouchKind.None) return;
            var cloth = d.VestTier > 0 ? C(d.VestColor) * 1.12f : C(0x6A6248);
            cloth.a = 1f;
            var flap = cloth * 0.78f;
            flap.a = 1f;
            float vest = VestThick(d.VestTier);
            void Pouch(Vector3 at, Quaternion turn, Vector3 size, string name)
            {
                Pad(Model, at, size, cloth, name, turn);
                Pad(Model, at + turn * new Vector3(0, size.y * 0.3f, 0.003f), new Vector3(size.x * 1.06f, size.y * 0.42f, size.z * 1.06f), flap, name, turn);
            }
            if (OnChest(d.Pouch))
            {
                // 조끼가 없으면 멜빵 띠에 단다
                if (d.VestTier == 0)
                {
                    CoatBand(0.945f, 0.985f, 0.006f, s_Strap, "멜빵 띠");
                    for (int s = -1; s <= 1; s += 2) Strap(s * 0.072f * sk.Width, 0.97f, 0.026f, 0.003f, s_Strap, "멜빵");
                }
                int n = d.Pouch == PouchKind.Box ? 2 : 3;
                var size = d.Pouch == PouchKind.Box ? new Vector3(0.095f, 0.085f, 0.045f) : d.Pouch == PouchKind.Smg ? new Vector3(0.04f, 0.1f, 0.028f) : new Vector3(0.056f, 0.088f, 0.032f);
                for (int i = 0; i < n; i++)
                {
                    float turn = (i - (n - 1) * 0.5f) * (d.Pouch == PouchKind.Box ? 46f : d.Pouch == PouchKind.Smg ? 23f : 31f);
                    Pouch(OnCoat(0.965f, turn, vest + 0.006f + size.z * 0.4f), Quaternion.Euler(0, turn * 0.85f, 0), size, "탄창 주머니");
                }
            }
            else
            {
                // 허리띠에: 권총 탄창 둘, 저격총 탄창 둘, 산탄 두 묶음
                int n = 2;
                var size = d.Pouch == PouchKind.Pistol ? new Vector3(0.034f, 0.062f, 0.024f) : d.Pouch == PouchKind.Shell ? new Vector3(0.075f, 0.055f, 0.034f) : new Vector3(0.05f, 0.07f, 0.03f);
                for (int i = 0; i < n; i++)
                {
                    float turn = -28f - i * 24f;
                    Pouch(OnHip(0.868f, turn, 0.011f + size.z * 0.45f), Quaternion.Euler(0, turn, 0), size, "탄 주머니 허리띠");
                }
                if (d.Pouch == PouchKind.Shell)
                    // 어깨에서 허리로 비스듬히 멘 탄띠
                    Bandolier(d, vest);
            }
            // 지닌 수류탄만큼의 둥근 주머니 (오른 허리)
            for (int i = 0; i < d.Grenades; i++)
            {
                float turn = 36f + i * 26f;
                Ball(Model, OnHip(0.862f, turn, 0.03f), new Vector3(0.058f, 0.066f, 0.05f), flap, "수류탄 주머니 허리띠").localRotation = Quaternion.Euler(0, turn, 0);
                Pad(Model, OnHip(0.884f, turn, 0.036f), new Vector3(0.03f, 0.024f, 0.046f), cloth, "수류탄 주머니 허리띠", Quaternion.Euler(0, turn, 0));
            }
        }

        void Bandolier(EnemyOutfit d, float vest)
        {
            // 왼 어깨에서 오른 허리로. 겉옷 겉면을 따라간다
            var at = new List<Vector3>();
            var r = new List<Vector2>();
            for (int i = 0; i <= 12; i++)
            {
                float k = i / 12f;
                at.Add(OnCoat(Mathf.Lerp(1.25f, 0.95f, k), Mathf.Lerp(-44f, 50f, k), vest + 0.007f));
                r.Add(new Vector2(0.018f, 0.006f));
            }
            Surf(MeshKit.Loft(at, r, 6, null, new Vector3(0.6f, 0.8f, 0), false, false), Model, Vector3.zero, Quaternion.identity, s_Strap, "탄띠", false, 0.002f);
            for (int i = 1; i <= 6; i++)
            {
                float k = (i - 0.5f) / 6f;
                Pad(Model, OnCoat(Mathf.Lerp(1.25f, 0.95f, k), Mathf.Lerp(-44f, 50f, k), vest + 0.014f), new Vector3(0.018f, 0.046f, 0.018f), C(0xB03A2C), "산탄", Quaternion.Euler(0, Mathf.Lerp(-40f, 46f, k), 0) * Quaternion.Euler(0, 0, -35f));
            }
        }

        void DressScarf(EnemyOutfit d, Skeleton sk)
        {
            var c = C(d.ScarfColor);
            var dark = c * 0.84f;
            dark.a = 1f;
            float fat = d.Coat == CoatCut.Parka ? 0.02f : 0.008f;
            Ring(new Vector3(0, sk.T(1.293f), 0.004f), new Vector2(0.082f + fat, 0.076f + fat), new Vector2(0.024f, 0.022f), c, "목도리", 6f);
            Ring(new Vector3(0, sk.T(1.322f), 0.002f), new Vector2(0.072f + fat, 0.068f + fat), new Vector2(0.021f, 0.018f), dark, "목도리", -5f);
            // 등 뒤로 늘어진 끝
            Pad(Model, OnCoat(1.2f, 196f, 0.016f), new Vector3(0.062f, 0.2f, 0.02f), c, "목도리 끝", Quaternion.Euler(-4f, 0, 6f));
            Pad(Model, OnCoat(1.1f, 196f, 0.016f) + new Vector3(0.01f, 0, 0), new Vector3(0.066f, 0.024f, 0.022f), dark, "목도리 끝", Quaternion.Euler(-4f, 0, 6f));
        }

        void DressRadio(EnemyOutfit d)
        {
            // 왼 가슴 위의 무전기와 짧은 안테나
            float lift = VestThick(d.VestTier) + 0.014f;
            var turn = Quaternion.Euler(0, -40f, 0);
            var at = OnCoat(1.175f, -42f, lift);
            Pad(Model, at, new Vector3(0.042f, 0.075f, 0.026f), s_Gunmetal, "무전기", turn);
            if (!d.Antenna) Pad(Model, at + new Vector3(-0.012f, 0.07f, 0), new Vector3(0.009f, 0.08f, 0.009f), s_Gunmetal, "짧은 안테나", turn);
        }

        /// <summary>정예와 우두머리의 표시: 왼 어깨 뒤에서 머리 위로 솟은 안테나와 붉은 깃발.</summary>
        void DressAntenna(EnemyOutfit d, Skeleton sk)
        {
            var foot = OnCoat(1.16f, 215f, VestThick(d.VestTier) + 0.02f);
            Pad(Model, foot, new Vector3(0.06f, 0.11f, 0.036f), s_Gunmetal, "안테나 밑동", Quaternion.Euler(0, 35f, 0));
            var lean = Quaternion.Euler(-7f, 0, 9f);
            float len = (d.Regal ? 0.86f : 0.74f) * sk.Height;
            Pad(Model, foot + lean * new Vector3(0, len * 0.5f, 0), new Vector3(0.011f, len, 0.011f), new Color(0.13f, 0.13f, 0.14f), "안테나", lean);
            // 깃발은 뒤로 날린다 (위는 넓고 아래로 좁아지는 두 조각)
            var red = C(d.Regal ? 0xD9B24D : 0xD02830);
            Pad(Model, foot + lean * new Vector3(0, len - 0.06f, -0.085f), new Vector3(0.014f, 0.12f, 0.17f), red, "깃발", lean);
            Pad(Model, foot + lean * new Vector3(0, len - 0.045f, -0.19f), new Vector3(0.012f, 0.075f, 0.09f), red * 0.9f, "깃발", lean);
        }

        /// <summary>저격수의 표시: 어깨와 등을 덮은 너덜너덜한 덮개. 앞은 비워 총을 견착하는 데 걸리지 않는다.</summary>
        void DressCloak(EnemyOutfit d, Skeleton sk)
        {
            var c = C(d.CloakColor);
            // 두건에서 내려온 어깨 덮개
            Vector3 P(float y, float z) => new Vector3(0, sk.T(y), z);
            float w = sk.Width, t = m_Cloth;
            Tube(Model, new[] { P(1.315f, 0f), P(1.27f, -0.008f), P(1.225f, -0.016f), P(1.185f, -0.022f), P(1.184f, -0.022f) },
                new[] { new Vector2(0.075f, 0.066f), new Vector2(0.17f * w + t, 0.1f * w + t), new Vector2(0.235f * w + t, 0.122f * w + t), new Vector2(0.26f * w + t, 0.136f * w + t), new Vector2(0.2f, 0.1f) }, c, "어깨 덮개", 18);
            // 등 자락
            var mid = OnCoat(1.05f, 180f, 0.02f);
            Pad(Model, mid, new Vector3(0.31f * w + t, 0.34f, 0.03f), c * 0.93f, "등 덮개", Quaternion.Euler(5f, 0, 0));
            // 늘어진 헝겊 조각들: 색과 기울기를 번갈아
            Color[] tone = { c * 0.8f, Color.Lerp(c, Color.white, 0.16f), Color.Lerp(c, C(0x6A5030), 0.35f) };
            int n = 0;
            void Rag(Vector3 at, float yaw, float len, float tilt)
            {
                var col = tone[n++ % 3];
                col.a = 1f;
                Pad(Model, at, new Vector3(0.042f, len, 0.014f), col, "헝겊", Quaternion.Euler(0, yaw, 0) * Quaternion.Euler(-16f, 0, tilt));
            }
            for (int i = 0; i < 9; i++)
            {
                float a = Mathf.Lerp(70f, 290f, i / 8f), rad = a * Mathf.Deg2Rad;
                Rag(new Vector3(Mathf.Sin(rad) * (0.262f * w + t), sk.T(1.165f), Mathf.Cos(rad) * (0.138f * w + t) - 0.022f), a, 0.11f + (i % 3) * 0.025f, (i % 2 * 2 - 1) * 9f);
            }
            for (int i = 0; i < 8; i++)
                Rag(mid + new Vector3(((i % 4) - 1.5f) * 0.075f, 0.06f - i / 4 * 0.19f, -0.02f - i / 4 * -0.008f), 180f, 0.14f + (i * 5 % 3) * 0.02f, (i % 2 * 2 - 1) * 8f);
        }

        /// <summary>가위 인형의 표시: 흰 재단 앞치마. 아랫자락은 넓적다리에 나눠 달아 달릴 때 뚫리지 않는다.</summary>
        void DressApron(EnemyOutfit d, Skeleton sk)
        {
            var c = new Color(0.9f, 0.87f, 0.8f);
            // 가슴판: 겉옷 앞면을 따라 내려오는 폭 다섯
            for (int i = -2; i <= 2; i++) FrontLine(i * 18f, 0.89f, 1.17f, 0.08f, 0.014f, 0.01f, c, "앞치마");
            for (int s = -1; s <= 1; s += 2) Strap(s * 0.06f * sk.Width, 1.17f, 0.022f, 0.004f, c * 0.9f, "앞치마 끈");
            for (int side = 0; side < 2; side++)
            {
                float y = -0.24f * sk.Height, x = side == 0 ? 1f : -1f;
                Pad(side == 0 ? m_LegL : m_LegR, new Vector3(x * 0.014f, y * 0.5f + 0.02f, 0.088f * sk.Width + m_Cloth * 0.4f), new Vector3(0.16f, -y + 0.05f, 0.016f), c, "앞치마 자락");
            }
            Pad(Model, OnHip(0.8f, 0f, m_Cloth * 0.4f + 0.018f), new Vector3(0.27f, 0.15f, 0.016f), c, "앞치마 허리띠");
            // 실패와 줄자가 든 주머니
            Pad(Model, OnHip(0.79f, 0f, m_Cloth * 0.4f + 0.028f), new Vector3(0.14f, 0.07f, 0.018f), c * 0.88f, "앞치마 주머니 허리띠");
        }

        /// <summary>폭탄 인형: 등짐(EnemyAI.BuildBombPack)을 멘 끈과 빗금 띠.</summary>
        void DressHarness(EnemyOutfit d, Skeleton sk)
        {
            for (int s = -1; s <= 1; s += 2) Strap(s * 0.08f * sk.Width, 1f, 0.04f, 0.018f, new Color(0.18f, 0.16f, 0.15f), "등짐 끈");
            CoatBand(0.985f, 1.03f, 0.018f, C(0xE8B820), "위험 띠");
            for (int i = 0; i < 7; i++)
            {
                float turn = -72f + i * 24f;
                Pad(Model, OnCoat(1.007f, turn, 0.019f), new Vector3(0.018f, 0.052f, 0.006f), new Color(0.12f, 0.11f, 0.11f), "빗금", Quaternion.Euler(0, turn, 0) * Quaternion.Euler(0, 0, 32f));
            }
        }
    }
}
