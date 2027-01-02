using UnityEngine;

namespace Dollcov.Game
{
    /// <summary>
    /// 큰 차들: 버스, 트럭, 불자동차, 제설차, 구급차. 거푸집으로 갈래(0~3)마다 한 번만 만들어 함께 쓴다.
    /// 겉모습뿐이며 크기는 예전 상자와 같은 자리에 맞춘다.
    /// </summary>
    public partial class RaidWorld
    {
        static readonly Arch[] s_BusArches = { new Arch(3f, 0.48f, 0.6f), new Arch(-2.9f, 0.48f, 0.6f) }, s_AidArches = { new Arch(1.7f, 0.37f, 0.47f) };

        static T Of4<T>(int v, params T[] l) => l[v % l.Length];

        /// <summary>옆면에 난 바퀴집: 어두운 안쪽과 둘레의 테.</summary>
        static void Well(Veh v, float x, float y, float z, float r, in Coat coat)
        {
            foreach (float s in s_Sides)
            {
                v.Dial(s * x, y, z, r, Veh.Gloom, Veh.Gloom, 14);
                v.Guard(s * (x + 0.035f), y, z, r + 0.05f, 0.05f, -8f, 188f, coat, 8);
            }
        }

        /// <summary>트럭 운전칸. z0~z1 은 뒤끝과 앞끝, top 은 지붕 높이. 창은 1.72m 위에 난다.</summary>
        static void TruckCab(Veh v, Color c, float rust, float half, float z0, float z1, float top, int seed, bool crew = false, int broken = -1)
        {
            var coat = new Coat(c, rust, seed * 31 + 7);
            const float Belt = 1.7f;
            Color trim = c * 0.75f, seam = c * 0.32f;
            var k = new Cabin(Belt, half, z0, z1, top - 0.14f, half - 0.09f, z0 + 0.04f, z1 - 0.3f);
            v.Stack(coat, true, new Tier(0.68f, half - 0.03f, z0, z1 - 0.03f, 0.12f), new Tier(1.05f, half, z0, z1, 0.14f), new Tier(Belt, half, z0, z1, 0.14f), new Tier(top - 0.14f, half - 0.09f, z0 + 0.04f, z1 - 0.3f, 0.14f), new Tier(top, half - 0.2f, z0 + 0.14f, z1 - 0.44f, 0.14f));
            v.Pane(k, 0, 0.06f, 0.94f, 0.06f, 0.92f, broken == 0, seed);
            if (broken != 0)
            {
                v.Pane(k.On(0, 0.3f, 0.1f, 0.018f), k.On(0, 0.4f, 0.1f, 0.018f), k.On(0, 0.58f, 0.9f, 0.018f), k.On(0, 0.48f, 0.9f, 0.018f), Vector3.forward);
                for (int n = 0; n < 2; n++) { float u = 0.2f + n * 0.4f; v.Q(k.On(0, u, 0.05f, 0.022f), k.On(0, u + 0.02f, 0.02f, 0.022f), k.On(0, u + 0.24f, 0.24f, 0.022f), k.On(0, u + 0.23f, 0.28f, 0.022f), Vector3.forward, Veh.Dark * 0.5f); }
            }
            v.Pane(k, 1, 0.25f, 0.75f, 0.2f, 0.8f);
            for (int s = 2; s < 4; s++)
            {
                float x = s == 2 ? -1f : 1f;
                if (crew) { v.Pane(k, s, 0.06f, 0.46f, 0.06f, 0.9f); v.Pane(k, s, 0.52f, 0.95f, 0.06f, 0.9f, broken == s, seed); }
                else v.Pane(k, s, 0.14f, 0.93f, 0.06f, 0.9f, broken == s, seed);
                float side = x * (half + 0.006f), door = crew ? (z0 + z1) * 0.5f : z0 + 0.2f;
                v.Fx(side, 1.25f, door, 0.9f, 0.025f, seam); v.Fx(side, 1.25f, z1 - 0.16f, 0.9f, 0.025f, seam);
                v.Fx(side * 1.004f, 1.52f, door + 0.18f, 0.05f, 0.2f, Veh.Chrome);
                // 발판과 팔을 뻗은 거울
                v.B(x * (half + 0.02f), 0.6f, (door + z1) * 0.5f - 0.1f, 0.18f, 0.05f, 0.5f, Veh.Dark * 1.6f);
                v.Bar(new Vector3(x * half, 1.75f, z1 - 0.12f), new Vector3(x * (half + 0.13f), 2.1f, z1 + 0.04f), 0.03f, Veh.Dark);
                v.B(x * (half + 0.12f), 2.02f, z1 + 0.05f, 0.18f, 0.34f, 0.06f, Veh.Dark); v.Fz(x * (half + 0.12f), 2.02f, z1 + 0.017f, 0.14f, 0.29f, -1f, Veh.GlassHigh, Veh.GlassHigh * 1.4f);
                // 둥근 전조등과 깜빡이
                float e = x * (half - 0.26f);
                v.Eye(e, 1.03f, z1 + 0.008f, 0.17f, 1f, Veh.Dark, Veh.Chrome * 0.8f, 10); v.Eye(e, 1.03f, z1 + 0.014f, 0.125f, 1f, Veh.Lamp, Veh.Lamp * 0.8f, 10);
                v.Fz(e, 1.27f, z1 + 0.008f, 0.2f, 0.07f, 1f, Veh.Amber);
            }
            // 숨구멍과 쇠 범퍼, 번호판
            v.Fz(0, 1.12f, z1 + 0.006f, half * 1.05f, 0.5f, 1f, Veh.Dark * 0.6f);
            for (int n = 0; n < 5; n++) v.B(0, 0.92f + n * 0.1f, z1 + 0.015f, half * 1.03f, 0.035f, 0.03f, trim);
            v.Fz(0, 1.53f, z1 + 0.008f, half * 1.3f, 0.04f, 1f, seam);
            v.B(0, 0.58f, z1 + 0.07f, half * 1.9f, 0.24f, 0.13f, Veh.Dark * 2.2f); v.B2(half * 0.94f, 0.58f, z1 + 0.02f, 0.24f, 0.23f, 0.12f, Veh.Dark * 2.1f, Surf.Metal, 0, 36f);
            v.Fz(0, 0.58f, z1 + 0.138f, 0.5f, 0.15f, 1f, new Color(0.78f, 0.77f, 0.7f)); v.Fz(0, 0.58f, z1 + 0.141f, 0.36f, 0.06f, 1f, Veh.Dark);
            for (int n = 0; n < 3; n++) v.B((n - 1) * 0.3f, top + 0.015f, z1 - 0.56f, 0.12f, 0.05f, 0.07f, Veh.Amber, Surf.Metal, 0, 0, 0, 0f);
        }

        /// <summary>트럭 뼈대: 세로 들보 둘, 가로 들보, 기름통과 공기통, 흙받이, 후미등.</summary>
        static void Chassis(Veh v, float z0, float z1, float half)
        {
            var iron = new Color(0.2f, 0.2f, 0.21f);
            v.B2(0.42f, 0.66f, (z0 + z1) * 0.5f, 0.12f, 0.22f, z1 - z0, iron);
            for (float z = z0 + 0.3f; z < z1; z += 1.2f) v.B(0, 0.66f, z, 0.8f, 0.12f, 0.1f, iron);
            v.C(-0.82f, 0.62f, 0.5f, 0.95f, 0.22f, 0.22f, new Color(0.46f, 0.46f, 0.44f), Surf.Metal, 90, 0, 10, null, true);
            v.B(0.82f, 0.62f, 0.55f, 0.36f, 0.34f, 0.7f, iron * 1.5f); v.B(0.82f, 0.8f, 0.55f, 0.38f, 0.03f, 0.72f, iron * 2f);
            v.B(0, 0.56f, z0 - 0.02f, half * 1.8f, 0.14f, 0.08f, iron * 1.3f);
            foreach (float x in s_Sides)
            {
                v.B(x * (half - 0.26f), 0.7f, z0 - 0.05f, 0.34f, 0.13f, 0.05f, iron); v.Fz(x * (half - 0.32f), 0.7f, z0 - 0.08f, 0.16f, 0.1f, -1f, Veh.Tail, Veh.Tail * 1.3f); v.Fz(x * (half - 0.17f), 0.7f, z0 - 0.08f, 0.1f, 0.1f, -1f, Veh.Amber);
                v.B(x * (half - 0.22f), 0.38f, z0 + 0.16f, 0.36f, 0.42f, 0.025f, Veh.Dark);
            }
            v.Fz(0, 0.56f, z0 - 0.065f, 0.44f, 0.12f, -1f, new Color(0.72f, 0.66f, 0.4f));
        }

        static void ShapeTruck(Mold m)
        {
            var v = new Veh(m);
            int n = m.V;
            var c = Of4(n, Rgb(0.34f, 0.4f, 0.3f), Rgb(0.28f, 0.43f, 0.52f), Rgb(0.7f, 0.67f, 0.6f), Rgb(0.6f, 0.27f, 0.2f));
            Chassis(v, -3.5f, 3.3f, 1.14f);
            TruckCab(v, c, Of4(n, 0.25f, 0.42f, 0.16f, 0.3f), 1.1f, 1.75f, 3.45f, n == 2 ? 2.62f : 2.68f, n + 1, false, n == 1 ? 3 : -1);
            var coat = new Coat(c, 0.35f, n + 40);
            foreach (float x in s_Sides) v.Guard(x * 1.19f, 0.48f, 2.6f, 0.6f, 0.3f, 2f, 178f, coat, 7);
            var wood = s_Timber;
            if (n < 2)
            {
                // 나무 짐칸: 널마다 틈이 있고 쇠기둥이 선다
                float wall = n == 0 ? 0.5f : 0.66f;
                v.B(0, 0.86f, -1f, 2.34f, 0.12f, 5f, wood, Surf.Wood, 0, 0, 0, 0.6f);
                for (int k = 0; k < 6; k++) v.B(0, 0.925f, -3.25f + k * 0.9f, 2.26f, 0.012f, 0.04f, wood * 0.55f, Surf.Wood);
                int planks = n == 0 ? 2 : 3;
                for (int k = 0; k < planks; k++)
                {
                    float y = 0.92f + (k + 0.5f) * wall / planks; var col = wood * (0.82f + (k + n) % 2 * 0.14f);
                    v.B2(1.14f, y, -1f, 0.06f, wall / planks - 0.025f, 5f, col, Surf.Wood, 0, 0, 0, 0.6f);
                    if (n == 0) v.B(0, y, -3.47f, 2.3f, wall / planks - 0.025f, 0.06f, col, Surf.Wood, 0, 0, 0, 0.6f);
                }
                if (n == 1) v.B(0, 0.78f, -3.55f, 2.28f, 0.5f, 0.06f, wood * 0.9f, Surf.Wood, 12f, 0, 0, 0.6f);   // 내려진 뒤 문짝
                v.B(0, 1.28f, 1.47f, 2.3f, 0.82f, 0.06f, wood * 0.85f, Surf.Wood, 0, 0, 0, 0.6f);
                for (int k = 0; k < 5; k++) v.B2(1.175f, 0.9f + wall * 0.5f, -3.35f + k * 1.18f, 0.05f, wall + 0.1f, 0.08f, Veh.Dark * 2.4f);
                foreach (float x in s_Sides) v.C(x * 0.62f, 1.72f, 1.55f, 0.06f, 0.03f, 0.03f, Veh.Dark);
            }
            switch (n)
            {
                case 0:
                {
                    // 활대에 씌운 천: 활대 사이가 처지고 뒤 자락이 젖혀져 있다
                    Color cloth = Rgb(0.42f, 0.45f, 0.34f), fold = Rgb(0.33f, 0.36f, 0.27f);
                    const int Rows = 11, Cols = 9;
                    var p = new Vector3[Rows * Cols]; var q = new Color[Rows * Cols];
                    float[] ax = { 1.16f, 1.15f, 1.12f, 0.86f, 0f, -0.86f, -1.12f, -1.15f, -1.16f }, ay = { 1.3f, 1.8f, 2.34f, 2.66f, 2.76f, 2.66f, 2.34f, 1.8f, 1.3f };
                    for (int r = 0; r < Rows; r++)
                        for (int k = 0; k < Cols; k++)
                        {
                            bool sag = r % 2 == 1;
                            p[r * Cols + k] = new Vector3(ax[k] * (sag ? 0.955f : 1f), ay[k] - (sag && k > 1 && k < 7 ? 0.07f : 0f) + (k == 0 || k == 8 ? (r * 5 + k) % 3 * 0.05f : 0f), 1.42f - r * 0.486f);
                            q[r * Cols + k] = SurfMesh.Tone(Color.Lerp(cloth, fold, sag ? 0.55f : (r + k) % 3 * 0.12f), 0.5f);
                        }
                    v.Sheet(p, q, Rows, Cols, false, true, 0.6f, Surf.Plaster);
                    v.Q(new Vector3(-1.14f, 1.3f, 1.42f), new Vector3(1.14f, 1.3f, 1.42f), new Vector3(0.9f, 2.68f, 1.42f), new Vector3(-0.9f, 2.68f, 1.42f), Vector3.forward, fold, cloth, 0.5f, Surf.Plaster);
                    v.Q(new Vector3(-1.12f, 1.42f, -3.44f), new Vector3(1.12f, 1.42f, -3.44f), new Vector3(0.88f, 2.66f, -3.44f), new Vector3(-0.88f, 2.66f, -3.44f), Vector3.back, Veh.Gloom, Veh.Gloom);
                    v.Q(new Vector3(-1.13f, 1.35f, -3.46f), new Vector3(-0.35f, 1.5f, -3.5f), new Vector3(-0.12f, 2.72f, -3.46f), new Vector3(-0.88f, 2.66f, -3.46f), Vector3.back, fold, cloth, 0.5f, Surf.Plaster);
                    v.B(0.5f, 1.66f, -3.3f, 0.7f, 0.5f, 0.2f, Rgb(0.6f, 0.47f, 0.32f), Surf.Wood);
                    for (int k = 0; k < 9; k++) v.B2(1.165f, 1.24f, -3.2f + k * 0.56f, 0.02f, 0.22f, 0.025f, Rgb(0.66f, 0.6f, 0.46f), Surf.Plaster);
                    break;
                }
                case 1:
                {
                    // 열린 짐칸: 궤짝, 기름통, 포대, 밧줄 친 덮개
                    Color crate = Rgb(0.62f, 0.48f, 0.32f);
                    v.B(-0.5f, 1.4f, 0.55f, 1f, 0.92f, 1.2f, crate, Surf.Wood, 0, 6f, 0, 0.8f); foreach (float y in new[] { 1.05f, 1.75f }) v.B(-0.5f, y, 0.55f, 1.04f, 0.1f, 1.24f, crate * 0.75f, Surf.Wood, 0, 6f);
                    v.B(-0.55f, 2.05f, 0.5f, 0.7f, 0.36f, 0.6f, crate * 1.1f, Surf.Wood, 0, -14f, 0, 0.8f);
                    for (int k = 0; k < 4; k++)
                    {
                        float x = 0.5f + k % 2 * 0.06f, z = 0.9f - k * 0.68f; var d = k % 3 == 0 ? s_Rusty : Rgb(0.25f, 0.4f, 0.48f);
                        v.C(x, 1.39f, z, 0.92f, 0.31f, 0.31f, d, Surf.Metal, 0, 0, 12, d * 0.8f); foreach (float y in new[] { 1.24f, 1.56f }) v.C(x, y, z, 0.04f, 0.325f, 0.325f, d * 0.8f, Surf.Metal, 0, 0, 12);
                    }
                    v.S(-0.45f, 1.1f, -1.05f, 1.15f, 1.05f, 1.5f, Rgb(0.36f, 0.42f, 0.44f), Surf.Plaster, 0.1f, false, 9); foreach (float z in new[] { -1.35f, -0.75f }) v.B(-0.45f, 1.63f, z, 0.6f, 0.02f, 0.03f, Rgb(0.7f, 0.62f, 0.44f), Surf.Plaster);
                    for (int k = 0; k < 6; k++) v.S(-0.55f + k % 2 * 0.5f + k / 4 * 0.1f, 1.04f + k / 4 * 0.19f, -2.3f - k % 4 / 2 * 0.52f, 0.72f, 0.27f, 0.48f, Rgb(0.62f, 0.55f, 0.42f) * (0.88f + k % 3 * 0.07f), Surf.Plaster, 0.07f, false, k + 3);
                    v.C(0.65f, 1.04f, -2.6f, 0.22f, 0.42f, 0.42f, Rubber * 1.5f, Surf.Metal, 0, 0, 14, Rubber * 1.2f); v.C(0.65f, 1.06f, -2.6f, 0.2f, 0.22f, 0.22f, Veh.Gloom, Surf.Metal, 0, 0, 10);
                    break;
                }
                case 2:
                {
                    // 상자 짐칸: 골 진 옆판, 모서리 쇠, 감아올리는 뒷문
                    Color box = Rgb(0.74f, 0.73f, 0.68f), band = Rgb(0.3f, 0.45f, 0.5f);
                    var bc = new Coat(box, 0.3f, 77);
                    v.Stack(bc, true, new Tier(0.84f, 1.17f, -3.5f, 1.5f, 0.05f), new Tier(1.5f, 1.17f, -3.5f, 1.5f, 0.05f), new Tier(2.2f, 1.17f, -3.5f, 1.5f, 0.05f), new Tier(2.84f, 1.17f, -3.5f, 1.5f, 0.05f), new Tier(2.9f, 1.12f, -3.45f, 1.45f, 0.06f));
                    foreach (float x in s_Sides)
                    {
                        v.Fx(x * 1.175f, 1.55f, -1f, 0.42f, 4.9f, band, band * 1.1f, 0.06f);
                        for (int k = 0; k < 9; k++) v.Fx(x * 1.178f, 1.87f, -3.2f + k * 0.55f, 1.9f, 0.03f, box * 0.72f, box * 0.78f, 0.05f);
                        foreach (float z in new[] { -3.48f, 1.48f }) v.B(x * 1.15f, 1.87f, z, 0.08f, 2.06f, 0.08f, Veh.Chrome * 0.85f);
                        v.B(x * 1.16f, 0.88f, -1f, 0.06f, 0.1f, 5f, Veh.Chrome * 0.7f);
                    }
                    for (int k = 0; k < 8; k++) v.Fz(0, 1.06f + k * 0.215f, -3.512f, 2.04f, 0.195f, -1f, box * 0.78f, box * 0.9f, 0.06f);
                    v.B(0, 1f, -3.54f, 0.5f, 0.05f, 0.05f, Veh.Dark); v.B(0, 0.8f, -3.56f, 2.2f, 0.06f, 0.12f, Veh.Dark * 2f);
                    for (int k = 0; k < 4; k++) v.B(0, 2.91f, -2.8f + k * 1.2f, 2.2f, 0.025f, 0.05f, box * 0.8f);
                    v.B(0, 2.62f, 1.56f, 1.3f, 0.34f, 0.14f, box * 0.9f);
                    break;
                }
                default:
                {
                    // 기름 나르는 차: 타원 통, 이음 띠, 사다리와 뚜껑
                    Color tank = Rgb(0.6f, 0.61f, 0.6f);
                    var tc = new Coat(tank, 0.45f, 91);
                    v.Tube(tc, 16, true, true, 0f, new Hoop(1.44f, 1.86f, 0.85f, 0.62f), new Hoop(1.36f, 1.86f, 1.05f, 0.83f), new Hoop(1.2f, 1.86f, 1.13f, 0.9f), new Hoop(-0.2f, 1.86f, 1.13f, 0.9f), new Hoop(-1.7f, 1.86f, 1.13f, 0.9f), new Hoop(-3.2f, 1.86f, 1.13f, 0.9f), new Hoop(-3.36f, 1.86f, 1.05f, 0.83f), new Hoop(-3.44f, 1.86f, 0.85f, 0.62f));
                    foreach (float z in new[] { 0.9f, -1f, -2.9f }) { v.Tube(new Coat(Rgb(0.62f, 0.27f, 0.2f), 0.2f, 5), 16, false, false, 0f, new Hoop(z + 0.06f, 1.86f, 1.145f, 0.915f), new Hoop(z - 0.06f, 1.86f, 1.145f, 0.915f)); v.B(0, 0.92f, z, 1.7f, 0.24f, 0.2f, Veh.Dark * 2f); }
                    v.B2(0.34f, 2.78f, -1f, 0.04f, 0.05f, 4.2f, Veh.Chrome); v.B(0, 2.76f, -1f, 0.6f, 0.03f, 4.2f, Veh.Dark * 2.4f);
                    foreach (float z in new[] { 0.3f, -2.3f }) { v.C(0, 2.83f, z, 0.14f, 0.26f, 0.26f, tank * 0.85f, Surf.Metal, 0, 0, 12); v.B(0, 2.915f, z, 0.4f, 0.03f, 0.05f, Veh.Dark); }
                    v.B2(0.2f, 1.75f, -3.5f, 0.04f, 2f, 0.04f, Veh.Chrome); for (int k = 0; k < 7; k++) v.B(0, 0.9f + k * 0.28f, -3.5f, 0.4f, 0.035f, 0.035f, Veh.Chrome);
                    foreach (float x in s_Sides) v.Q(new Vector3(x * 1.15f, 1.55f, -0.75f), new Vector3(x * 1.15f, 1.55f, -0.15f), new Vector3(x * 1.15f, 2.12f, -0.15f), new Vector3(x * 1.15f, 2.12f, -0.75f), Vector3.right * x, Rgb(0.8f, 0.5f, 0.15f), Rgb(0.85f, 0.56f, 0.18f));
                    v.C(1.1f, 0.95f, -2.6f, 0.4f, 0.08f, 0.08f, Veh.Chrome * 0.8f, Surf.Metal, 0, 90, 8);
                    break;
                }
            }
            v.Axle(1.16f, 2.6f, 0.48f, 0.3f, true, c * 0.8f, 14, n == 1 ? 1 : 0);
            v.Axle(1.16f, -1.6f, 0.48f, 0.34f, true, c * 0.8f, 14, n == 3 ? 2 : 0); v.Axle(1.16f, -2.7f, 0.48f, 0.34f, true, c * 0.8f, 14, n == 0 ? 2 : 0);
        }

        static void ShapeBus(Mold m)
        {
            var v = new Veh(m);
            int n = m.V;
            var c = Of4(n, Rgb(0.72f, 0.58f, 0.24f), Rgb(0.3f, 0.48f, 0.42f), Rgb(0.67f, 0.66f, 0.6f), Rgb(0.6f, 0.3f, 0.24f));
            var skirt = Of4(n, Rgb(0.36f, 0.28f, 0.2f), Rgb(0.78f, 0.77f, 0.7f), Rgb(0.28f, 0.4f, 0.52f), Rgb(0.76f, 0.72f, 0.62f));
            var coat = new Coat(c, Of4(n, 0.3f, 0.22f, 0.34f, 0.45f), n * 17 + 3);
            float[] zs = { 4.76f, 4.7f, 4.5f, 4.1f, 3.61f, 3.56f, 3.42f, 3.22f, 3f, 2.78f, 2.58f, 2.44f, 2.39f, 1f, -1f, -2.29f, -2.34f, -2.48f, -2.68f, -2.9f, -3.12f, -3.32f, -3.46f, -3.51f, -4.5f, -4.7f, -4.76f };
            var ribs = new Rib[zs.Length];
            for (int i = 0; i < zs.Length; i++) { float a = Mathf.Abs(zs[i]), e = a > 4.75f ? 1f : a > 4.6f ? 0.4f : 0f; ribs[i] = new Rib(zs[i], 1.25f - e * 0.13f, 2.78f - e * 0.1f, 2.86f - e * 0.12f, 0.16f); }
            v.Hull(ribs, s_BusArches, 0.36f, 0f, coat, n == 3 ? new Vector4(1.2f, 1f, 4.6f, 0.24f) : default);
            v.B(0, 0.62f, 0, 1.9f, 0.5f, 9f, Veh.Dark * 0.5f, Surf.Metal, 0, 0, 0, 0f);
            foreach (float x in s_Sides)
            {
                float s = x * 1.256f;
                bool doors = x < 0f;
                // 옆창 여섯: 위쪽 여닫이 살, 몇 장은 깨져 있다
                for (int k = 0; k < 7; k++)
                {
                    float z = -3.94f + k * 1.27f;
                    if (doors && k == 6) continue;
                    bool hit = (k * 3 + n * 5 + (doors ? 1 : 0)) % 7 == 1 || n == 3 && k % 3 == 0;
                    v.Pane(new Vector3(s, 1.5f, z - 0.55f), new Vector3(s, 1.5f, z + 0.55f), new Vector3(s, 2.4f, z + 0.55f), new Vector3(s, 2.4f, z - 0.55f), Vector3.right * x, hit, k + n);
                    if (!hit) v.Fx(s * 1.003f, 2.12f, z, 0.03f, 1.1f, Veh.Dark * 1.6f);
                    v.Fx(s * 1.002f, 1.47f, z, 0.03f, 1.16f, c * 0.45f);
                }
                v.Fx(s, 1.18f, 0, 0.2f, 9.2f, skirt, skirt * 1.05f, 0.06f);
                v.B(x * 1.255f, 1.02f, 0, 0.03f, 0.05f, 9.3f, Veh.Chrome * 0.8f);
                for (int k = 0; k < 4; k++) v.Fx(s, 0.68f, -1.8f + k * 1.05f, 0.5f, 0.02f, c * 0.35f);
                v.Fx(s, 2.6f, 0, 0.03f, 9.1f, c * 0.5f);
                v.Fx(s, 0.72f, -4.15f, 0.34f, 0.7f, Veh.Dark); for (int k = 0; k < 4; k++) v.Fx(s * 1.002f, 0.6f + k * 0.08f, -4.15f, 0.025f, 0.66f, c * 0.7f);
                // 거울 팔
                v.Bar(new Vector3(x * 1.15f, 2.55f, 4.7f), new Vector3(x * 1.28f, 2.35f, 4.86f), 0.035f, Veh.Dark); v.B(x * 1.26f, 2.12f, 4.86f, 0.18f, 0.42f, 0.07f, Veh.Dark); v.Fz(x * 1.26f, 2.12f, 4.82f, 0.14f, 0.36f, -1f, Veh.GlassHigh, Veh.GlassHigh * 1.4f);
                v.Eye(x * 0.82f, 0.86f, 4.768f, 0.17f, 1f, Veh.Dark, Veh.Chrome, 10); v.Eye(x * 0.82f, 0.86f, 4.774f, 0.13f, 1f, Veh.Lamp, Veh.Lamp * 0.8f, 10); v.Eye(x * 0.48f, 0.86f, 4.768f, 0.1f, 1f, Veh.Lamp * 0.8f, Veh.Chrome * 0.6f); v.Fz(x * 0.84f, 1.12f, 4.768f, 0.22f, 0.07f, 1f, Veh.Amber);
                v.Fz(x * 0.9f, 1.02f, -4.768f, 0.2f, 0.3f, -1f, Veh.Tail, Veh.Tail * 1.3f); v.Fz(x * 0.9f, 1.27f, -4.768f, 0.2f, 0.12f, -1f, Veh.Amber);
            }
            // 앞문: 두 짝 접는 문 (한 갈래는 열려 있다)
            bool open = n == 2;
            v.Q(new Vector3(-1.262f, 0.46f, 3.72f), new Vector3(-1.262f, 0.46f, 4.56f), new Vector3(-1.262f, 2.46f, 4.56f), new Vector3(-1.262f, 2.46f, 3.72f), Vector3.left, open ? Veh.Gloom : c * 0.42f, open ? Veh.Gloom : c * 0.5f);
            for (int k = 0; k < 2; k++)
            {
                float z = 3.93f + k * 0.42f;
                if (open) { v.B(-1.3f, 1.46f, k == 0 ? 3.72f : 4.56f, 0.2f, 1.96f, 0.04f, c * 0.85f); v.Fz(-1.3f, 1.7f, (k == 0 ? 3.72f : 4.56f) + 0.025f, 0.13f, 1.2f, 1f, Veh.GlassLow, Veh.GlassHigh); v.B(-1.1f, 0.5f + k * 0.2f, 4.14f, 0.26f, 0.05f, 0.76f, Veh.Dark * 2f); }
                else { v.Q(new Vector3(-1.266f, 0.62f, z - 0.17f), new Vector3(-1.266f, 0.62f, z + 0.17f), new Vector3(-1.266f, 2.36f, z + 0.17f), new Vector3(-1.266f, 2.36f, z - 0.17f), Vector3.left, Veh.GlassLow, Veh.GlassHigh); v.Fx(-1.269f, 1.2f, z, 0.04f, 0.36f, Veh.Chrome); }
            }
            // 앞뒤 창, 행선판, 범퍼
            v.Pane(new Vector3(-1.06f, 1.42f, 4.77f), new Vector3(1.06f, 1.42f, 4.77f), new Vector3(1.02f, 2.36f, 4.768f), new Vector3(-1.02f, 2.36f, 4.768f), Vector3.forward, n == 3, 4);
            v.B(0, 1.9f, 4.775f, 0.05f, 0.94f, 0.02f, c * 0.7f);
            if (n != 3) foreach (float x in new[] { -0.75f, 0.2f }) v.Q(new Vector3(x, 1.44f, 4.782f), new Vector3(x + 0.03f, 1.42f, 4.782f), new Vector3(x + 0.5f, 1.72f, 4.782f), new Vector3(x + 0.48f, 1.75f, 4.782f), Vector3.forward, Veh.Dark * 0.5f);
            v.Fz(0, 2.51f, 4.772f, 1.5f, 0.22f, 1f, Veh.Dark * 0.7f); for (int k = 0; k < 5; k++) v.Fz(-0.5f + k * 0.25f, 2.51f, 4.776f, 0.15f, 0.1f, 1f, Rgb(0.78f, 0.6f, 0.24f));
            v.Pane(new Vector3(-0.95f, 1.6f, -4.77f), new Vector3(0.95f, 1.6f, -4.77f), new Vector3(0.92f, 2.34f, -4.77f), new Vector3(-0.92f, 2.34f, -4.77f), Vector3.back, n == 1, 2);
            v.Fz(0, 0.98f, -4.768f, 1.3f, 0.6f, -1f, c * 0.6f, c * 0.72f); for (int k = 0; k < 5; k++) v.Fz(0, 0.78f + k * 0.1f, -4.773f, 1.16f, 0.035f, -1f, Veh.Dark);
            foreach (float d in s_Sides) { v.B(0, 0.45f, d * 4.8f, 2.2f, 0.24f, 0.12f, Veh.Dark * 2.1f); v.B2(1.14f, 0.45f, d * 4.74f, 0.24f, 0.23f, 0.1f, Veh.Dark * 2f, Surf.Metal, 0, d * 38f); v.Fz(0, 0.46f, d * 4.863f, 0.5f, 0.14f, d, d > 0f ? Rgb(0.78f, 0.77f, 0.7f) : Rgb(0.72f, 0.66f, 0.4f)); }
            // 지붕: 골, 바람 나드는 문, 냉방기
            for (int k = 0; k < 8; k++) v.B(0, 2.845f, -4f + k * 1.14f, 1.9f, 0.035f, 0.05f, c * 0.85f);
            v.Stack(new Coat(c * 0.9f, 0.2f, 8), true, new Tier(2.8f, 0.74f, 0.45f, 2.55f, 0.1f), new Tier(2.96f, 0.7f, 0.5f, 2.5f, 0.12f), new Tier(2.99f, 0.62f, 0.6f, 2.4f, 0.12f));
            foreach (float x in s_Sides) { v.C(x * 0.32f, 2.995f, 1.5f, 0.02f, 0.25f, 0.25f, Veh.Dark * 1.5f, Surf.Metal, 0, 0, 12); v.B(x * 0.32f, 3.008f, 1.5f, 0.46f, 0.01f, 0.05f, Veh.Chrome * 0.7f, Surf.Metal, 0, 40f); }
            v.B(0, 2.9f, -2.6f, 0.86f, 0.08f, 0.86f, Veh.Dark * 2.3f, Surf.Metal, n == 1 ? 9f : 0f); v.B(0, 2.92f, -0.6f, 0.7f, 0.07f, 0.7f, c * 0.8f);
            v.Axle(1.27f, 3f, 0.48f, 0.3f, true, null, 14, n == 1 ? 2 : 0); v.Axle(1.27f, -2.9f, 0.48f, 0.34f, true, null, 14, n == 3 ? 3 : n == 0 ? 1 : 0);
        }

        static void ShapeFireTruck(Mold m)
        {
            // 불자동차: 두 줄 운전칸, 감아올리는 짐칸 문, 위에 눕힌 사다리, 푸른 경광등
            var v = new Veh(m);
            var red = Rgb(0.66f, 0.15f, 0.12f) * (0.92f + m.V * 0.04f); red.a = 1f;
            Color cream = Rgb(0.8f, 0.78f, 0.7f), chrome = Veh.Chrome;
            var coat = new Coat(red, 0.14f + m.V * 0.07f, m.V + 60);
            Chassis(v, -3.78f, 3.5f, 1.18f);
            TruckCab(v, red, 0.1f + m.V * 0.06f, 1.18f, 1.62f, 3.74f, 2.46f, m.V + 9, true, m.V == 2 ? 0 : -1);
            v.Fz(0, 1.36f, 3.752f, 1.6f, 0.12f, 1f, cream);
            v.Stack(coat, true, new Tier(0.72f, 1.2f, -3.84f, 1.5f, 0.06f), new Tier(1.4f, 1.2f, -3.84f, 1.5f, 0.06f), new Tier(2.16f, 1.2f, -3.84f, 1.5f, 0.06f), new Tier(2.22f, 1.14f, -3.78f, 1.44f, 0.08f));
            foreach (float x in s_Sides)
            {
                v.Fx(x * 1.206f, 0.98f, -1.17f, 0.15f, 5.2f, cream, cream, 0.05f); v.Fx(x * 1.187f, 1f, 2.7f, 0.13f, 1.9f, cream, cream, 0.05f);
                for (int k = 0; k < 3; k++)
                {
                    float z = 0.66f - k * 1.62f;
                    bool up = k == (m.V + (x < 0f ? 1 : 0)) % 4;   // 열려 있는 칸에는 호스와 연장이 보인다
                    v.Fx(x * 1.207f, 1.6f, z, 0.98f, 1.42f, up ? Veh.Gloom : chrome * 0.92f, up ? Veh.Gloom : chrome, 0.1f);
                    if (!up) { for (int j = 0; j < 6; j++) v.Fx(x * 1.21f, 1.2f + j * 0.155f, z, 0.02f, 1.4f, chrome * 0.62f); v.B(x * 1.215f, 1.16f, z, 0.03f, 0.05f, 0.4f, Veh.Dark); }
                    else { v.Dial(x * 1.212f, 1.42f, z - 0.36f, 0.24f, Rgb(0.72f, 0.62f, 0.42f), Rgb(0.5f, 0.4f, 0.26f)); v.Dial(x * 1.212f, 1.42f, z + 0.18f, 0.24f, Rgb(0.72f, 0.62f, 0.42f), Rgb(0.5f, 0.4f, 0.26f)); v.Fx(x * 1.212f, 1.84f, z, 0.12f, 1.1f, Rgb(0.7f, 0.56f, 0.2f)); v.B(x * 1.2f, 2.07f, z, 0.1f, 0.12f, 1.4f, chrome); }
                    foreach (float e in s_Sides) v.B(x * 1.208f, 1.6f, z + e * 0.74f, 0.04f, 1.04f, 0.05f, red * 0.8f);
                }
                v.Guard(x * 1.24f, 0.5f, 2.6f, 0.62f, 0.3f, 2f, 178f, coat, 7); Guard2(x);
                v.B(x * 1.1f, 2.3f, -1.2f, 0.05f, 0.05f, 5f, chrome); for (int k = 0; k < 4; k++) v.B(x * 1.1f, 2.26f, 1.1f - k * 1.5f, 0.04f, 0.1f, 0.04f, chrome);
                // 사다리
                v.B(x * 0.36f, 2.52f, -0.9f, 0.08f, 0.12f, 5.6f, chrome); v.B(x * 0.28f, 2.63f, -1.2f, 0.06f, 0.1f, 5f, chrome * 0.9f);
                v.Fz(x * 0.98f, 1.5f, -3.845f, 0.18f, 0.5f, -1f, Veh.Tail, Veh.Tail * 1.3f);
            }
            for (int k = 0; k < 13; k++) { v.B(0, 2.52f, 1.7f - k * 0.43f, 0.7f, 0.045f, 0.045f, chrome * 0.85f); if (k < 11) v.B(0, 2.63f, 1.1f - k * 0.43f, 0.56f, 0.04f, 0.04f, chrome * 0.8f); }
            v.C(0, 2.33f, -3.3f, 0.24f, 0.44f, 0.4f, Veh.Dark * 3f, Surf.Metal, 0, 0, 12); v.B(0, 2.3f, 1.1f, 0.9f, 0.16f, 0.14f, Veh.Dark * 2f);
            // 뒤: 감아 둔 호스와 밸브, 발판
            v.Fz(0, 1.5f, -3.845f, 1.5f, 1f, -1f, red * 0.6f); v.Eye(0, 1.55f, -3.85f, 0.42f, -1f, Rgb(0.35f, 0.3f, 0.24f), Rgb(0.74f, 0.66f, 0.46f), 14); v.Eye(0, 1.55f, -3.855f, 0.14f, -1f, chrome, chrome * 0.6f);
            v.B(0, 0.62f, -3.86f, 2.2f, 0.06f, 0.2f, chrome * 0.8f);
            for (int k = 0; k < 2; k++) v.C(k == 0 ? -1.2f : 1.2f, 0.82f, -3.2f, 0.16f, 0.09f, 0.09f, Rgb(0.7f, 0.55f, 0.27f), Surf.Metal, 0, 90, 8, null, true);
            v.B(0, 2.5f, 2.95f, 1.8f, 0.05f, 0.34f, Veh.Dark); v.B2(0.56f, 2.58f, 2.95f, 0.62f, 0.14f, 0.28f, Rgb(0.2f, 0.34f, 0.7f), Surf.Metal, 0, 0, 0, 0f); v.B(0, 2.58f, 2.95f, 0.4f, 0.12f, 0.24f, chrome);
            v.Axle(1.22f, 2.6f, 0.5f, 0.32f, true, Rgb(0.7f, 0.68f, 0.62f), 14, m.V == 1 ? 1 : 0); v.Axle(1.22f, -1.4f, 0.5f, 0.34f, true, Rgb(0.7f, 0.68f, 0.62f), 14); v.Axle(1.22f, -2.6f, 0.5f, 0.34f, true, Rgb(0.7f, 0.68f, 0.62f), 14, m.V == 3 ? 2 : 0);

            void Guard2(float x) { foreach (float z in new[] { -1.4f, -2.6f }) { v.Dial(x * 1.209f, 0.5f, z, 0.57f, Veh.Gloom, Veh.Gloom, 14); v.Guard(x * 1.245f, 0.5f, z, 0.6f, 0.05f, 12f, 168f, coat, 7); } }
        }

        static void ShapeSnowPlow(Mold m)
        {
            var v = new Veh(m);
            var c = Of4(m.V, Rgb(0.8f, 0.5f, 0.16f), Rgb(0.76f, 0.62f, 0.22f));
            var coat = new Coat(c, 0.2f + m.V * 0.08f, m.V + 70);
            Chassis(v, -3.5f, 2.3f, 1.08f);
            TruckCab(v, c, 0.14f + m.V * 0.08f, 1.06f, 0.62f, 2.46f, 2.62f, m.V + 20, false, m.V == 3 ? 2 : -1);
            v.C(0, 2.72f, 1.35f, 0.18f, 0.12f, 0.1f, Rgb(0.95f, 0.58f, 0.12f), Surf.Metal, 0, 0, 10); v.B(0, 2.63f, 1.35f, 0.9f, 0.04f, 0.24f, Veh.Dark);
            // 모래 통: 아래로 좁아지고 살이 붙어 있다
            var hop = new Coat(c * 0.9f, 0.4f, m.V + 75);
            v.Stack(hop, false, new Tier(0.84f, 0.7f, -3.1f, 0.2f, 0.05f), new Tier(1.35f, 1.1f, -3.4f, 0.42f, 0.05f), new Tier(2f, 1.1f, -3.4f, 0.42f, 0.05f));
            v.B2(1.1f, 2.01f, -1.49f, 0.09f, 0.08f, 3.9f, c * 0.7f); foreach (float z in new[] { -3.4f, 0.42f }) v.B(0, 2.01f, z, 2.24f, 0.08f, 0.09f, c * 0.7f);
            for (int k = 0; k < 5; k++) v.B2(1.12f, 1.66f, -3.1f + k * 0.8f, 0.05f, 0.68f, 0.08f, c * 0.75f);
            if (m.V % 2 == 0) { var sand = Rgb(0.58f, 0.52f, 0.42f); v.Fy(0, 1.8f, -1.49f, 2.14f, 3.76f, sand, 0.6f, Surf.Dirt); v.S(0.1f, 1.76f, -2.1f, 2f, 0.7f, 2.3f, sand * 1.04f, Surf.Dirt, 0.05f, false, 4 + m.V); v.S(-0.15f, 1.76f, -0.6f, 1.8f, 0.5f, 1.9f, sand * 1.04f, Surf.Dirt, 0.05f, false, 8 + m.V); }
            else { v.Fy(0, 1.97f, -1.49f, 2.1f, 3.7f, Rgb(0.36f, 0.42f, 0.44f), 0.5f, Surf.Plaster); for (int k = 0; k < 5; k++) v.B(0, 2f, -3f + k * 0.76f, 2.2f, 0.04f, 0.05f, Veh.Dark * 2f); }
            v.C(0, 0.62f, -3.62f, 0.12f, 0.46f, 0.46f, Veh.Dark * 2.4f, Surf.Metal, 0, 0, 14); v.B(0, 0.9f, -3.5f, 0.5f, 0.5f, 0.3f, c * 0.7f);
            // 둥글게 휜 눈삽: 비스듬히 달려 있다
            float[] by = { 0.16f, 0.3f, 0.55f, 0.85f, 1.12f, 1.28f }, bz = { 0.16f, 0.02f, -0.06f, -0.03f, 0.1f, 0.26f };
            const int Cols = 5;
            var p = new Vector3[by.Length * Cols]; var q = new Color[p.Length];
            var turn = Quaternion.Euler(0, 14f, 0);
            for (int r = 0; r < by.Length; r++)
                for (int k = 0; k < Cols; k++) { p[r * Cols + k] = new Vector3(0, 0, 3.15f) + turn * new Vector3(-1.5f + k * 0.75f, by[r], bz[r]); q[r * Cols + k] = r == 0 ? SurfMesh.Tone(Veh.Chrome, 0.2f) : coat.At(k * 0.8f, by[r] + 0.3f, k); }
            v.Sheet(p, q, by.Length, Cols); v.Sheet(p, q, by.Length, Cols, false, true);
            for (int k = 0; k < 5; k++) { var a = new Vector3(0, 0, 3.15f) + turn * new Vector3(-1.4f + k * 0.7f, 0.25f, -0.1f); v.Bar(a, a + turn * new Vector3(0, 0.9f, 0.14f), 0.06f, c * 0.65f); }
            foreach (float x in s_Sides) { v.Bar(new Vector3(x * 0.45f, 0.55f, 2.3f), new Vector3(x * 0.5f, 0.5f, 3.05f - x * 0.12f), 0.13f, Veh.Dark * 2f); v.Bar(new Vector3(x * 0.25f, 0.95f, 2.5f), new Vector3(x * 0.3f, 0.62f, 3f - x * 0.07f), 0.07f, Veh.Chrome); var t = new Vector3(0, 0, 3.15f) + turn * new Vector3(x * 1.45f, 1.28f, 0.2f); v.B(t.x, t.y + 0.28f, t.z, 0.03f, 0.56f, 0.03f, Rgb(0.85f, 0.4f, 0.12f)); v.Guard(x * 1.16f, 0.5f, 1.6f, 0.62f, 0.32f, 2f, 178f, coat, 7); }
            v.Axle(1.14f, 1.6f, 0.5f, 0.32f, true, c * 0.8f, 14); v.Axle(1.14f, -1.2f, 0.5f, 0.34f, true, c * 0.8f, 14, m.V == 2 ? 1 : 0); v.Axle(1.14f, -2.5f, 0.5f, 0.34f, true, c * 0.8f, 14);
        }

        /// <summary>구급차. 충돌체 셋은 예전 상자와 같은 자리다.</summary>
        void BuildAmbulance(Transform root, Fr f)
        {
            var g = Group(root, f, "구급차");
            var white = new Color(0.84f, 0.85f, 0.82f);
            Block(g, new Vector3(0, 1.4f, -0.8f), new Vector3(2.2f, 2.1f, 3.6f), white, Surf.Metal);          // 짐칸
            Block(g, new Vector3(0, 0.8f, 1.8f), new Vector3(2.1f, 0.9f, 1.6f), white, Surf.Metal);           // 앞머리
            Block(g, new Vector3(0, 1.55f, 1.35f), new Vector3(1.95f, 0.7f, 0.8f), new Color(0.12f, 0.16f, 0.19f), Surf.Metal); // 앞유리
            HangVehicle(g, VehKind.Ambulance, new Dice(f.P).I(4));
        }

        static void ShapeAmbulance(Mold m)
        {
            var v = new Veh(m);
            int n = m.V;
            Color white = Rgb(0.82f, 0.82f, 0.77f), red = Rgb(0.66f, 0.17f, 0.14f), seam = white * 0.4f;
            var coat = new Coat(white, 0.14f + n * 0.07f, n + 80);
            // 앞머리와 운전칸
            float[] zs = { 2.58f, 2.52f, 2.36f, 2.17f, 2.12f, 1.98f, 1.84f, 1.7f, 1.56f, 1.42f, 1.28f, 1.23f, 0.95f };
            var ribs = new Rib[zs.Length];
            for (int i = 0; i < zs.Length; i++) { float e = i == 0 ? 1f : i == 1 ? 0.45f : i == 2 ? 0.1f : 0f, t = Mathf.Clamp01((2.58f - zs[i]) / 1.1f); ribs[i] = new Rib(zs[i], 1.04f - e * 0.16f, Mathf.Lerp(1.02f, 1.26f, t) - e * 0.08f, Mathf.Lerp(1.08f, 1.31f, t) - e * 0.1f, 0.1f); }
            v.Hull(ribs, s_AidArches, 0.32f, 0.01f, coat, n == 2 ? new Vector4(-0.9f, 0.9f, 2.4f, 0.16f) : default);
            v.B(0, 0.55f, 0, 1.6f, 0.4f, 4.9f, Veh.Dark * 0.5f, Surf.Metal, 0, 0, 0, 0f);
            var k = new Cabin(1.22f, 0.99f, 0.9f, 1.86f, 2.02f, 0.9f, 0.9f, 1.28f);
            v.Stack(coat, true, new Tier(1.22f, 0.99f, 0.9f, 1.86f, 0.1f), new Tier(2.02f, 0.9f, 0.9f, 1.28f, 0.1f), new Tier(2.1f, 0.82f, 0.9f, 1.16f, 0.1f));
            v.Pane(k, 0, 0.06f, 0.94f, 0.08f, 0.94f, n == 1, 3); foreach (int s in new[] { 2, 3 }) v.Pane(k, s, 0.12f, 0.9f, 0.1f, 0.88f, n == 3 && s == 2, 5);
            if (n != 1) for (int w = 0; w < 2; w++) { float u = 0.2f + w * 0.36f; v.Q(k.On(0, u, 0.1f, 0.02f), k.On(0, u + 0.02f, 0.07f, 0.02f), k.On(0, u + 0.25f, 0.24f, 0.02f), k.On(0, u + 0.24f, 0.28f, 0.02f), Vector3.forward, Veh.Dark * 0.5f); }
            // 짐칸
            v.Stack(coat, true, new Tier(0.4f, 1.08f, -2.6f, 1f, 0.06f), new Tier(1.2f, 1.1f, -2.6f, 1f, 0.07f), new Tier(2.36f, 1.1f, -2.6f, 1f, 0.07f), new Tier(2.45f, 1.02f, -2.52f, 0.9f, 0.1f));
            v.Fz(0, 2.24f, 1.007f, 1.5f, 0.24f, 1f, red);
            Well(v, 1.105f, 0.37f, -1.7f, 0.45f, coat);
            foreach (float x in s_Sides)
            {
                // 붉은 띠와 푸른 줄, 십자, 옆창
                v.Fx(x * 1.107f, 1.16f, -0.8f, 0.26f, 3.5f, red, red * 1.1f, 0.05f); v.Fx(x * 1.107f, 0.97f, -0.8f, 0.05f, 3.5f, Rgb(0.26f, 0.38f, 0.58f)); v.Fx(x * 1.052f, 1.02f, 1.36f, 0.16f, 0.66f, red, red * 1.1f, 0.05f);
                v.Fx(x * 1.108f, 1.82f, -1.5f, 0.52f, 0.18f, red); v.Fx(x * 1.109f, 1.82f, -1.5f, 0.18f, 0.52f, red);
                v.Pane(new Vector3(x * 1.108f, 1.6f, -0.62f), new Vector3(x * 1.108f, 1.6f, 0.22f), new Vector3(x * 1.108f, 2.1f, 0.22f), new Vector3(x * 1.108f, 2.1f, -0.62f), Vector3.right * x, n == 0 && x > 0f, 2);
                v.Fx(x * 1.052f, 0.9f, 0.98f, 0.66f, 0.022f, seam); v.Fx(x * 1.054f, 1.13f, 1.14f, 0.05f, 0.18f, Veh.Chrome);
                v.Fx(x * 1.108f, 1.45f, 0.42f, 1.7f, 0.022f, seam);
                v.Bar(new Vector3(x * 0.96f, 1.34f, 1.7f), new Vector3(x * 1.1f, 1.46f, 1.74f), 0.035f, Veh.Dark); v.B(x * 1.12f, 1.5f, 1.74f, 0.17f, 0.25f, 0.07f, Veh.Dark); v.Fz(x * 1.12f, 1.5f, 1.7f, 0.13f, 0.2f, -1f, Veh.GlassHigh, Veh.GlassHigh * 1.4f);
                v.Fz(x * 0.66f, 0.84f, 2.588f, 0.3f, 0.19f, 1f, Veh.Dark); v.Fz(x * 0.66f, 0.84f, 2.593f, 0.25f, 0.14f, 1f, Veh.Lamp * 0.85f, Veh.Lamp); v.Fz(x * 0.66f, 0.7f, 2.59f, 0.25f, 0.05f, 1f, Veh.Amber);
                v.Fz(x * 0.95f, 1.1f, -2.607f, 0.16f, 0.36f, -1f, Veh.Tail, Veh.Tail * 1.3f);
                v.B(x * 0.9f, 2.5f, -2.45f, 0.26f, 0.1f, 0.14f, Rgb(0.2f, 0.34f, 0.66f), Surf.Metal, 0, 0, 0, 0f);
            }
            v.Fz(0, 0.84f, 2.589f, 0.9f, 0.2f, 1f, Veh.Dark * 0.6f); for (int j = 0; j < 3; j++) v.Fz(0, 0.78f + j * 0.06f, 2.593f, 0.88f, 0.018f, 1f, Veh.Chrome);
            v.B(0, 0.46f, 2.6f, 1.8f, 0.2f, 0.12f, Veh.Dark * 2f); v.B2(0.95f, 0.46f, 2.52f, 0.24f, 0.19f, 0.11f, Veh.Dark * 2f, Surf.Metal, 0, 38f); v.Fz(0, 0.47f, 2.665f, 0.44f, 0.13f, 1f, Rgb(0.78f, 0.77f, 0.7f));
            // 뒷문: 한 갈래는 열려 있고 들것이 보인다
            bool open = n == 2;
            v.Fz(0, 1.36f, -2.606f, 1.56f, 1.72f, -1f, open ? Veh.Gloom : white * 0.94f, open ? Veh.Gloom : white, 0.05f);
            foreach (float x in s_Sides)
            {
                if (open) { v.B(x * 0.95f, 1.36f, -2.66f, 0.5f, 1.7f, 0.05f, white * 0.95f, Surf.Metal, 0, x * -14f); continue; }
                v.Pane(new Vector3(x * 0.4f - 0.26f, 1.5f, -2.611f), new Vector3(x * 0.4f + 0.26f, 1.5f, -2.611f), new Vector3(x * 0.4f + 0.26f, 2f, -2.611f), new Vector3(x * 0.4f - 0.26f, 2f, -2.611f), Vector3.back);
                v.Fz(x * 0.09f, 1.32f, -2.613f, 0.05f, 0.2f, -1f, Veh.Chrome);
            }
            if (open) { v.B(0, 1.02f, -2.45f, 0.62f, 0.1f, 0.5f, Rgb(0.7f, 0.72f, 0.7f), Surf.Metal); v.B(0, 0.94f, -2.45f, 0.66f, 0.04f, 0.5f, Veh.Chrome); } else v.Fz(0, 1.36f, -2.612f, 0.025f, 1.72f, -1f, seam);
            v.B(0, 0.42f, -2.64f, 1.9f, 0.1f, 0.16f, Veh.Chrome * 0.7f); v.Fz(0, 0.56f, -2.612f, 0.44f, 0.13f, -1f, Rgb(0.72f, 0.66f, 0.4f));
            // 지붕: 십자, 숨구멍, 경광등
            v.Fy(0, 2.457f, -0.9f, 1.3f, 0.4f, red, 0.05f); v.Fy(0, 2.458f, -0.9f, 0.4f, 1.3f, red, 0.05f);
            v.C(0, 2.5f, -2f, 0.1f, 0.2f, 0.17f, Veh.Chrome * 0.8f, Surf.Metal, 0, 0, 10);
            v.B(0, 2.47f, 0.66f, 1.6f, 0.05f, 0.3f, Veh.Dark); v.B2(0.5f, 2.54f, 0.66f, 0.54f, 0.12f, 0.25f, n == 3 ? Rgb(0.3f, 0.34f, 0.4f) : Rgb(0.2f, 0.36f, 0.7f), Surf.Metal, 0, 0, 0, 0f); v.B(0, 2.54f, 0.66f, 0.34f, 0.1f, 0.2f, Veh.Chrome);
            v.Axle(1.07f, 1.7f, 0.37f, 0.26f, true, null, 14, n == 1 ? 2 : 0); v.Axle(1.12f, -1.7f, 0.37f, 0.28f, true, null, 14, n == 3 ? 1 : 0);
        }
    }
}
