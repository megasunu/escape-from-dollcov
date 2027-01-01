using System.Collections.Generic;
using Dollcov.Core.Progress;
using UnityEngine;

namespace Dollcov.Game
{
    /// <summary>
    /// 손때 묻은 작은 살림: 탁자와 책상 위, 방바닥과 벽 아래, 문 앞, 바깥 물건의 둘레, 나무 밑의 낙엽.
    /// 겉모습뿐이라 충돌도 길찾기도 바뀌지 않는다. 자기 난수를 자리마다 새로 뽑아 다른 꾸밈의 자리도 건드리지 않는다.
    /// 재질 하나로 칸마다 그물 한 장이 되고, 주인공 둘레의 칸만 그린다(<see cref="NearOnly"/>).
    /// </summary>
    public partial class RaidWorld
    {
        PropKit m_Bits;
        System.Random m_Bit;
        /// <summary>작은 것이 들어서면 안 되는 자리 (x, z, 반지름): 상자, 문 앞, 벽 옆 소품, 이미 놓은 살림. 4m 칸으로 나눈다.</summary>
        Dictionary<long, List<Vector3>> m_BitBusy;

        enum Trade { Home, Office, Shop, Clinic, Works, Wild }

        static readonly Color s_Paper = new Color(0.85f, 0.83f, 0.76f), s_Straw = new Color(0.74f, 0.62f, 0.34f), s_Clay = new Color(0.62f, 0.38f, 0.27f), s_Brass = new Color(0.7f, 0.56f, 0.28f),
            s_Stuffing = new Color(0.88f, 0.87f, 0.83f), s_Oak = new Color(0.45f, 0.32f, 0.21f), s_Tin = new Color(0.58f, 0.6f, 0.6f), s_Bin = new Color(0.16f, 0.17f, 0.19f), s_Sprout = new Color(0.33f, 0.46f, 0.22f);
        static readonly Color[] s_Cloths = { new Color(0.62f, 0.27f, 0.25f), new Color(0.27f, 0.42f, 0.55f), new Color(0.72f, 0.58f, 0.28f), new Color(0.38f, 0.5f, 0.36f), new Color(0.5f, 0.36f, 0.5f), new Color(0.76f, 0.55f, 0.55f) };
        static readonly Color[] s_Glazes = { new Color(0.84f, 0.84f, 0.8f), new Color(0.45f, 0.6f, 0.66f), new Color(0.75f, 0.5f, 0.36f), new Color(0.62f, 0.68f, 0.5f) };
        static readonly Color[] s_Bottles = { new Color(0.2f, 0.38f, 0.24f), new Color(0.42f, 0.26f, 0.13f), new Color(0.5f, 0.64f, 0.66f), new Color(0.66f, 0.3f, 0.24f) };
        static readonly Color[] s_Hair = { new Color(0.35f, 0.24f, 0.17f), new Color(0.74f, 0.58f, 0.32f), new Color(0.2f, 0.18f, 0.2f), new Color(0.7f, 0.42f, 0.5f), new Color(0.6f, 0.62f, 0.7f) };
        static readonly Color[] s_Petals = { new Color(0.8f, 0.3f, 0.3f), new Color(0.86f, 0.72f, 0.3f), new Color(0.84f, 0.8f, 0.82f), new Color(0.6f, 0.42f, 0.7f) };

        float Bd(float a, float b) => a + (float)m_Bit.NextDouble() * (b - a);
        bool BdC(float p) => m_Bit.NextDouble() < p;
        Color BdP(Color[] c) => c[m_Bit.Next(c.Length)];
        Color BdV(Color c, float k) { float f = 1f + Bd(-k, k); return new Color(c.r * f, c.g * f, c.b * f, 1f); }

        /// <summary>자리마다 새 난수: 앞의 것을 더하거나 빼도 뒤의 모습이 밀리지 않는다.</summary>
        void SeedBits(float x, float z, int salt)
        {
            unchecked
            {
                uint h = (uint)(Mathf.RoundToInt(x * 10f) * 73856093 ^ Mathf.RoundToInt(z * 10f) * 19349663 ^ (Map.Plan.LookSeed + salt) * 83492791);
                h ^= h >> 15; h *= 2246822519u; h ^= h >> 13;
                m_Bit = new System.Random((int)(h >> 1));
            }
        }

        // ── 비어 있는 자리 ─────────────────────────

        static long BitKey(int cx, int cz) => ((long)cx << 32) ^ (uint)cz;
        static int BitCell(float v) => Mathf.FloorToInt(v * 0.25f);

        void Busy(float x, float z, float r)
        {
            for (int cx = BitCell(x - r); cx <= BitCell(x + r); cx++)
                for (int cz = BitCell(z - r); cz <= BitCell(z + r); cz++)
                {
                    if (!m_BitBusy.TryGetValue(BitKey(cx, cz), out var l)) m_BitBusy[BitKey(cx, cz)] = l = new List<Vector3>();
                    l.Add(new Vector3(x, z, r));
                }
        }

        bool IsBusy(float x, float z, float r)
        {
            for (int cx = BitCell(x - r); cx <= BitCell(x + r); cx++)
                for (int cz = BitCell(z - r); cz <= BitCell(z + r); cz++)
                {
                    if (!m_BitBusy.TryGetValue(BitKey(cx, cz), out var l)) continue;
                    foreach (var q in l) { float dx = q.x - x, dz = q.y - z, s = q.z + r; if (dx * dx + dz * dz < s * s) return true; }
                }
            return false;
        }

        /// <summary>벽에서 떨어진 정도가 pad 이상인지 (문틈은 벽으로 치지 않는다).</summary>
        static bool OffWalls(PlanBuilding b, float x, float z, float pad)
        {
            pad += PlanBuilding.WallThickness * 0.5f;
            if (x < b.X0 + pad || x > b.X1 - pad || z < b.Z0 + pad || z > b.Z1 - pad) return false;
            foreach (var w in b.Walls)
            {
                if (w.Outer) continue;
                float along = w.AlongX ? x : z, off = Mathf.Abs((w.AlongX ? z : x) - w.Line);
                if (off < pad && along > Mathf.Min(w.From, w.To) - pad && along < Mathf.Max(w.From, w.To) + pad) return false;
            }
            return true;
        }

        /// <summary>바깥 땅에 반지름 r 인 것을 놓을 만한지. 찻길 한가운데와 물은 비운다.</summary>
        bool YardFree(MapPlan plan, float x, float z, float r)
            => !plan.HitsItem(x, z, r) && !plan.Indoors(x, z, r + 0.15f) && !plan.InWater(x, z, r) && !plan.OnRoad(x, z, r) && !plan.OnRail(x, z, r) && !plan.OnIce(x, z, r) && !IsBusy(x, z, r);

        // ── 짓기 ───────────────────────────────

        IEnumerable<float> PlaceClutter(MapPlan plan)
        {
            // 질감 셰이더가 없으면(단색 그리기) 조각마다 무거우므로 그만둔다. 길을 미리 지을 때는 보이지 않으니 건너뛴다
            if (plan == null || !Surfaces.Available || !Application.isPlaying) yield break;
            Step("살림을 늘어놓는 중");
            m_Bits = new PropKit(transform) { Shadow = false };
            m_BitBusy = new Dictionary<long, List<Vector3>>();
            foreach (var c in plan.Crates) Busy(c.X, c.Z, 0.75f);
            foreach (var d in m_Doors) Busy(d.x, d.z, 0.95f);
            foreach (var q in m_Props) if (!plan.Indoors(q.x, q.y, 0f)) Busy(q.x, q.y, Mathf.Min(q.z, 1.1f));

            // 물건이 어느 건물 안인지 한 번만 찾는다
            var homes = new Dictionary<long, List<PlanBuilding>>();
            foreach (var b in plan.Buildings)
                for (int cx = Mathf.FloorToInt(b.X0 / 16f); cx <= Mathf.FloorToInt(b.X1 / 16f); cx++)
                    for (int cz = Mathf.FloorToInt(b.Z0 / 16f); cz <= Mathf.FloorToInt(b.Z1 / 16f); cz++)
                    {
                        if (!homes.TryGetValue(BitKey(cx, cz), out var l)) homes[BitKey(cx, cz)] = l = new List<PlanBuilding>();
                        l.Add(b);
                    }
            PlanBuilding HomeOf(float x, float z)
            {
                if (homes.TryGetValue(BitKey(Mathf.FloorToInt(x / 16f), Mathf.FloorToInt(z / 16f)), out var l))
                    foreach (var b in l) if (x > b.X0 && x < b.X1 && z > b.Z0 && z < b.Z1) return b;
                return null;
            }

            int done = 0;
            foreach (var i in plan.Items)
            {
                if (++done % 256 == 0) yield return 0.4f * done / plan.Items.Count;
                SeedBits(i.X, i.Z, 1);
                m_Bits.At(new Vector3(i.X, 0f, i.Z));
                var home = HomeOf(i.X, i.Z);
                DressTop(i, home == null ? Trade.Wild : TradeOf(home), home != null);
                DressSide(plan, i, home);
            }
            done = 0;
            foreach (var b in plan.Buildings)
            {
                if (++done % 8 == 0) yield return 0.4f + 0.4f * done / plan.Buildings.Count;
                LitterRooms(plan, b);
                DressSteps(plan, b);
            }
            if (!Snowy) foreach (var t in plan.Trees()) Windfall(plan, t.X, t.Z);
            for (float x = -HalfSize + 5f; x < HalfSize - 5f; x += 8.5f)
            {
                yield return 0.8f;
                for (float z = -HalfSize + 5f; z < HalfSize - 5f; z += 8.5f) Wildling(plan, x, z);
            }
            foreach (float k in DressFields(plan)) yield return Mathf.Lerp(0.8f, 0.85f, k);
            yield return 0.85f;
            var meshes = new List<Mesh>();
            foreach (float k in m_Bits.BakeSteps(meshes)) yield return 0.85f + 0.15f * k;
            m_Meshes.AddRange(meshes);
            m_Bits.Root.gameObject.AddComponent<NearOnly>().World = this;
            m_Bits = null;
            m_BitBusy = null;
        }

        static Trade TradeOf(PlanBuilding b)
        {
            switch (b.Look)
            {
                case PlanLook.Hospital: case PlanLook.Lab: return Trade.Clinic;
                case PlanLook.Office: case PlanLook.Glass: return Trade.Office;
                case PlanLook.Shop: return Trade.Shop;
                case PlanLook.Factory: case PlanLook.Metal: return Trade.Works;
                default: return Trade.Home;
            }
        }

        // ── 조각 그리기: f 는 놓인 면 위의 자리 ─────────────

        void Bb(Fr f, float x, float y, float z, float w, float h, float d, Color c, float yaw = 0f, float pitch = 0f, float roll = 0f)
            => m_Bits.Box(f.W(x, y, z), new Vector3(w, h, d), f.R * Quaternion.Euler(pitch, yaw, roll), c, Surf.Plaster, 0f);
        void Bc(Fr f, float x, float y, float z, float h, float r0, float r1, Color c, Color? top = null, int sides = 7, float pitch = 0f, float yaw = 0f, float roll = 0f)
            => m_Bits.Cyl(f.W(x, y, z), f.R * Quaternion.Euler(pitch, yaw, roll), h, r0, r1, sides, c, Surf.Plaster, 0f, top);
        void Bs(Fr f, float x, float y, float z, float w, float h, float d, Color c)
            => m_Bits.Blob(f.W(x, y, z), new Vector3(w, h, d), f.R, c, Surf.Plaster, 0f, 3, 0f, false);
        void Bf(Fr f, float x, float z, float rx, float rz, Color c, float yaw = 0f, int sides = 7, float jitter = 0.2f, float y = 0f)
            => m_Bits.Patch(f.W(x, y, z), rx, rz, f.R.eulerAngles.y + yaw, sides, jitter, c, Surf.Plaster, 0f, m_Bit.Next(9999));

        void Cup(Fr f) { var c = BdP(s_Glazes); Bc(f, 0, 0.05f, 0, 0.1f, 0.036f, 0.045f, c, s_Oak * 0.5f); Bb(f, 0.055f, 0.05f, 0, 0.03f, 0.05f, 0.012f, c); }
        void Bottle(Fr f, bool lying = false)
        {
            var c = BdP(s_Bottles);
            if (lying) { Bc(f, 0, 0.045f, 0, 0.2f, 0.045f, 0.045f, c, null, 7, 90f); Bc(f, 0, 0.045f, 0.14f, 0.1f, 0.03f, 0.015f, c, null, 6, 90f); return; }
            Bc(f, 0, 0.1f, 0, 0.2f, 0.045f, 0.045f, c); Bc(f, 0, 0.245f, 0, 0.1f, 0.035f, 0.016f, c, s_Straw, 6); Bc(f, 0, 0.09f, 0, 0.09f, 0.047f, 0.047f, s_Paper);
        }
        void Dish(Fr f) { Bc(f, 0, 0.012f, 0, 0.024f, 0.09f, 0.13f, BdP(s_Glazes), BdC(0.5f) ? s_Clay : (Color?)null, 10); Bb(f, 0.18f, 0.006f, 0, 0.018f, 0.01f, 0.17f, s_Tin); Bb(f, -0.18f, 0.006f, 0, 0.018f, 0.01f, 0.17f, s_Tin, 6f); }
        void Fruit(Fr f) { Bc(f, 0, 0.045f, 0, 0.09f, 0.08f, 0.16f, BdP(s_Glazes), s_Oak * 0.6f, 9); var c = BdC(0.5f) ? new Color(0.76f, 0.3f, 0.2f) : new Color(0.83f, 0.58f, 0.2f); foreach (float a in new[] { 0f, 2.1f, 4.2f }) Bs(f, Mathf.Cos(a) * 0.07f, 0.11f, Mathf.Sin(a) * 0.07f, 0.1f, 0.1f, 0.1f, BdV(c, 0.12f)); }
        void Pot(Fr f) { var c = BdC(0.5f) ? s_Tin : new Color(0.3f, 0.42f, 0.5f); Bc(f, 0, 0.09f, 0, 0.18f, 0.13f, 0.13f, c, BdC(0.4f) ? new Color(0.5f, 0.32f, 0.16f) : c * 0.6f, 10); foreach (float x in new[] { -0.15f, 0.15f }) Bb(f, x, 0.13f, 0, 0.05f, 0.025f, 0.06f, s_Bin); }
        void Kettle(Fr f) { var c = BdP(s_Glazes); Bc(f, 0, 0.075f, 0, 0.15f, 0.1f, 0.06f, c, c * 0.8f, 9); Bs(f, 0, 0.17f, 0, 0.04f, 0.04f, 0.04f, s_Bin); Bc(f, 0.12f, 0.1f, 0, 0.12f, 0.022f, 0.014f, c, null, 5, 0, 0, -50f); Bb(f, -0.12f, 0.09f, 0, 0.03f, 0.1f, 0.02f, c); }
        void Books(Fr f, int n) { float y = 0f; for (int k = 0; k < n; k++) { float h = Bd(0.03f, 0.055f), t = Bd(-22f, 22f); var c = BdP(s_Cloths); Bb(f, 0, y + h * 0.5f, 0, 0.2f, h, 0.27f, c, t); Bb(f, 0.008f, y + h * 0.5f, 0.004f, 0.196f, h * 0.7f, 0.274f, s_Paper, t); y += h; } }
        void OpenBook(Fr f) { var c = BdP(s_Cloths); Bb(f, 0, 0.008f, 0, 0.42f, 0.012f, 0.29f, c); Bb(f, -0.1f, 0.024f, 0, 0.19f, 0.02f, 0.27f, s_Paper, 0, 0, -4f); Bb(f, 0.1f, 0.024f, 0, 0.19f, 0.02f, 0.27f, s_Paper, 0, 0, 4f); for (int k = 0; k < 3; k++) Bb(f, -0.1f, 0.037f, 0.07f - k * 0.06f, 0.13f, 0.003f, 0.012f, s_Bin); }
        void Papers(Fr f, int n, float spread) { for (int k = 0; k < n; k++) { float x = Bd(-spread, spread), z = Bd(-spread, spread), t = Bd(0f, 180f); Bb(f, x, 0.006f + k * 0.004f, z, 0.21f, 0.004f, 0.29f, BdV(s_Paper, 0.08f), t); if (k == n - 1) Bb(f, x, 0.009f + k * 0.004f, z, 0.13f, 0.003f, 0.16f, new Color(0.55f, 0.54f, 0.52f), t); } }
        void Vase(Fr f) { Bc(f, 0, 0.09f, 0, 0.18f, 0.06f, 0.045f, BdP(s_Glazes)); var c = BdP(s_Petals); for (int k = 0; k < 4; k++) { float a = k * 1.57f + Bd(0f, 1f), r = Bd(0.04f, 0.1f), y = Bd(0.28f, 0.38f); Bc(f, Mathf.Cos(a) * r * 0.5f, 0.23f, Mathf.Sin(a) * r * 0.5f, 0.16f, 0.008f, 0.008f, s_Sprout, null, 4); Bs(f, Mathf.Cos(a) * r, y, Mathf.Sin(a) * r, 0.075f, 0.06f, 0.075f, BdV(c, 0.15f)); } }
        void Candle(Fr f) { Bc(f, 0, 0.01f, 0, 0.02f, 0.07f, 0.08f, s_Brass); float h = Bd(0.05f, 0.16f); Bc(f, 0, 0.02f + h * 0.5f, 0, h, 0.026f, 0.024f, s_Stuffing, null, 6); Bb(f, 0, 0.03f + h, 0, 0.008f, 0.025f, 0.008f, s_Bin); }
        void DeskLamp(Fr f) { var c = BdC(0.5f) ? new Color(0.2f, 0.4f, 0.32f) : new Color(0.55f, 0.24f, 0.2f); Bc(f, 0, 0.015f, 0, 0.03f, 0.09f, 0.08f, s_Bin, null, 9); Bc(f, 0, 0.18f, 0, 0.32f, 0.012f, 0.012f, s_Brass, null, 5); Bc(f, 0, 0.38f, -0.05f, 0.13f, 0.13f, 0.05f, c, null, 9, -14f); }
        void Phone(Fr f) { var c = BdC(0.6f) ? s_Bin : new Color(0.6f, 0.2f, 0.18f); Bb(f, 0, 0.045f, 0, 0.2f, 0.09f, 0.19f, c); Bc(f, 0, 0.095f, -0.02f, 0.015f, 0.06f, 0.06f, s_Paper, s_Tin, 9); Bb(f, 0, 0.125f, 0.05f, 0.26f, 0.04f, 0.05f, c * 1.2f, BdC(0.3f) ? 40f : 0f); }
        void Radio(Fr f) { var c = BdV(s_Oak * 1.2f, 0.15f); Bb(f, 0, 0.11f, 0, 0.36f, 0.22f, 0.14f, c); Bb(f, -0.07f, 0.12f, -0.072f, 0.17f, 0.14f, 0.01f, s_Straw); foreach (float y in new[] { 0.08f, 0.15f }) Bc(f, 0.11f, y, -0.075f, 0.02f, 0.022f, 0.022f, s_Bin, null, 7, 90f); Bb(f, 0.15f, 0.32f, 0.04f, 0.008f, 0.24f, 0.008f, s_Tin, 0, 0, -14f); }
        void Frame(Fr f) { Bb(f, 0, 0.1f, 0, 0.17f, 0.21f, 0.02f, s_Brass * 0.8f, 0, 12f); Bb(f, 0, 0.1f, -0.012f, 0.13f, 0.16f, 0.012f, s_Paper * 0.8f, 0, 12f); Bb(f, 0, 0.09f, -0.02f, 0.06f, 0.08f, 0.008f, s_Skin, 0, 12f); }
        void Typewriter(Fr f) { Bb(f, 0, 0.05f, 0, 0.34f, 0.1f, 0.3f, s_Bin); Bb(f, 0, 0.13f, 0.08f, 0.38f, 0.07f, 0.1f, s_Bin * 1.4f); Bb(f, 0, 0.22f, 0.09f, 0.22f, 0.18f, 0.006f, s_Paper, 0, -10f); for (int k = 0; k < 3; k++) Bb(f, 0, 0.107f - k * 0.012f, -0.05f - k * 0.04f, 0.26f, 0.012f, 0.022f, s_Paper * 0.85f); }
        void Pills(Fr f) { for (int k = m_Bit.Next(3, 6); k > 0; k--) { float x = Bd(-0.16f, 0.16f), z = Bd(-0.1f, 0.1f), h = Bd(0.08f, 0.15f); var c = BdC(0.5f) ? new Color(0.55f, 0.32f, 0.14f) : new Color(0.75f, 0.8f, 0.8f); Bc(f, x, h * 0.5f, z, h, 0.032f, 0.032f, c, null, 6); Bc(f, x, h + 0.012f, z, 0.025f, 0.034f, 0.034f, s_Stuffing, null, 6); } }
        void Tray(Fr f) { Bb(f, 0, 0.012f, 0, 0.4f, 0.024f, 0.26f, s_Tin); for (int k = 0; k < 4; k++) Bb(f, -0.13f + k * 0.08f, 0.03f, 0, 0.014f, 0.012f, Bd(0.12f, 0.2f), k % 2 == 0 ? s_Tin * 1.3f : s_Bin, Bd(-8f, 8f)); Bs(f, 0.15f, 0.045f, 0.05f, 0.08f, 0.05f, 0.08f, s_Stuffing); }
        void Cog(Fr f) { float r = Bd(0.07f, 0.13f); var c = BdC(0.5f) ? s_Brass : s_Tin; Bc(f, 0, 0.02f, 0, 0.04f, r, r, c, null, 10); Bb(f, 0, 0.02f, 0, r * 2.25f, 0.034f, r * 0.35f, c, 0); Bb(f, 0, 0.02f, 0, r * 2.25f, 0.034f, r * 0.35f, c, 60f); Bb(f, 0, 0.02f, 0, r * 2.25f, 0.034f, r * 0.35f, c, 120f); Bc(f, 0, 0.043f, 0, 0.006f, r * 0.3f, r * 0.3f, s_Bin, null, 7); }
        void Spanner(Fr f) { Bb(f, 0, 0.012f, 0, 0.035f, 0.02f, 0.26f, s_Tin); foreach (float z in new[] { -0.14f, 0.14f }) Bb(f, 0, 0.014f, z, 0.075f, 0.026f, 0.05f, s_Tin * 1.1f); }
        void OilCan(Fr f) { var c = BdC(0.5f) ? new Color(0.62f, 0.2f, 0.16f) : new Color(0.24f, 0.36f, 0.3f); Bc(f, 0, 0.06f, 0, 0.12f, 0.07f, 0.06f, c, null, 8); Bc(f, 0.03f, 0.19f, 0, 0.18f, 0.014f, 0.006f, s_Tin, null, 5, 0, 0, -20f); }
        void Tins(Fr f, int n) { for (int k = 0; k < n; k++) Bc(f, (k % 3 - 1) * 0.105f, 0.055f + k / 3 * 0.11f, k / 3 * 0.02f, 0.108f, 0.046f, 0.046f, BdP(s_Cloths), s_Tin, 7); }
        void Jar(Fr f) { Bc(f, 0, 0.1f, 0, 0.2f, 0.085f, 0.085f, BdP(s_Petals) * 0.9f, null, 9); Bc(f, 0, 0.21f, 0, 0.03f, 0.09f, 0.08f, s_Brass, null, 9); }
        void Scales(Fr f) { Bb(f, 0, 0.05f, 0, 0.26f, 0.1f, 0.2f, new Color(0.4f, 0.52f, 0.5f)); Bc(f, 0, 0.19f, 0.02f, 0.03f, 0.11f, 0.11f, s_Paper, null, 10, 90f); Bc(f, 0, 0.32f, 0.02f, 0.02f, 0.1f, 0.15f, s_Tin, null, 10); }
        void Blocks(Fr f) { for (int k = m_Bit.Next(4, 8); k > 0; k--) Bb(f, Bd(-0.3f, 0.3f), 0.04f, Bd(-0.3f, 0.3f), 0.08f, 0.08f, 0.08f, BdP(s_Petals), Bd(0f, 90f)); Bb(f, 0, 0.12f, 0, 0.08f, 0.08f, 0.08f, BdP(s_Cloths), 20f); }
        void DollHead(Fr f) { Bs(f, 0, 0.09f, 0, 0.17f, 0.18f, 0.17f, s_Skin); if (BdC(0.6f)) Bs(f, 0, 0.115f, 0.022f, 0.19f, 0.17f, 0.17f, BdP(s_Hair)); foreach (float x in new[] { -0.035f, 0.035f }) Bb(f, x, 0.09f, -0.083f, 0.022f, 0.03f, 0.012f, s_Bin); }
        void DollLimb(Fr f) { float t = Bd(-20f, 20f); Bc(f, 0, 0.032f, 0, 0.2f, 0.032f, 0.026f, s_Skin, null, 6, 90f, t); Bs(f, 0, 0.032f, 0.12f, 0.055f, 0.045f, 0.075f, s_Skin); Bs(f, 0, 0.035f, -0.11f, 0.06f, 0.06f, 0.06f, s_Tin); }
        void Fluff(Fr f) { for (int k = m_Bit.Next(2, 5); k > 0; k--) { float s = Bd(0.06f, 0.15f); Bs(f, Bd(-0.25f, 0.25f), s * 0.25f, Bd(-0.25f, 0.25f), s * 1.3f, s * 0.6f, s, s_Stuffing); } }

        /// <summary>앉아 있는 인형 (앞은 -z). 키는 s 배.</summary>
        void SitDoll(Fr f, float s)
        {
            Color dress = BdP(s_Cloths), hair = BdP(s_Hair);
            float nod = Bd(-0.035f, 0.035f) * s;
            Bc(f, 0, 0.13f * s, 0, 0.26f * s, 0.13f * s, 0.055f * s, dress, null, 8);
            foreach (float x in new[] { -0.05f, 0.05f }) { Bc(f, x * s, 0.035f * s, -0.17f * s, 0.2f * s, 0.032f * s, 0.028f * s, s_Skin, null, 5, 90f); Bb(f, x * s, 0.045f * s, -0.28f * s, 0.055f * s, 0.085f * s, 0.05f * s, s_Bin); }
            foreach (float x in new[] { -1f, 1f }) Bc(f, x * 0.095f * s, 0.17f * s, -0.03f * s, 0.17f * s, 0.022f * s, 0.024f * s, s_Skin, null, 5, 18f, 0, x * 24f);
            Bs(f, nod, 0.34f * s, 0, 0.18f * s, 0.19f * s, 0.18f * s, s_Skin); Bs(f, nod, 0.368f * s, 0.024f * s, 0.205f * s, 0.18f * s, 0.185f * s, hair);
            foreach (float x in new[] { -0.037f, 0.037f }) Bb(f, nod + x * s, 0.335f * s, -0.088f * s, 0.024f * s, 0.034f * s, 0.012f * s, s_Bin);
            if (BdC(0.5f)) foreach (float x in new[] { -0.1f, 0.1f }) Bs(f, nod + x * s, 0.31f * s, 0.03f * s, 0.06f * s, 0.16f * s, 0.06f * s, hair);
            else Bb(f, nod, 0.455f * s, 0, 0.1f * s, 0.045f * s, 0.03f * s, dress * 1.2f);
        }

        void Bucket(Fr f, Color inside) { var c = BdC(0.5f) ? s_Tin : BdP(s_Cloths); Bc(f, 0, 0.14f, 0, 0.28f, 0.11f, 0.15f, c, inside, 9); Bb(f, 0.11f, 0.29f, 0, 0.012f, 0.1f, 0.24f, s_Tin * 0.8f, 0, 0, -60f); }
        void Basket(Fr f, Color inside) { Bc(f, 0, 0.11f, 0, 0.22f, 0.17f, 0.21f, s_Straw * 0.85f, inside, 9); Bc(f, 0, 0.215f, 0, 0.03f, 0.22f, 0.22f, s_Straw * 0.65f, inside, 9); for (int k = 0; k < 3; k++) Bs(f, Bd(-0.1f, 0.1f), 0.24f, Bd(-0.1f, 0.1f), 0.13f, 0.09f, 0.13f, BdV(inside, 0.15f)); }
        void FlowerPot(Fr f, float s) { Bc(f, 0, 0.11f * s, 0, 0.22f * s, 0.09f * s, 0.13f * s, BdV(s_Clay, 0.12f), s_Oak * 0.5f, 8); var c = BdP(s_Petals); Bs(f, 0, 0.3f * s, 0, 0.3f * s, 0.24f * s, 0.3f * s, s_Sprout); if (BdC(0.75f)) for (int k = 0; k < 5; k++) { float a = k * 1.26f + 0.3f; Bs(f, Mathf.Cos(a) * 0.11f * s, 0.38f * s, Mathf.Sin(a) * 0.11f * s, 0.07f * s, 0.06f * s, 0.07f * s, c); } }
        void Shoes(Fr f) { var c = BdC(0.4f) ? s_Bin : BdC(0.5f) ? s_Oak : BdP(s_Cloths); foreach (float x in new[] { -0.07f, 0.07f }) { float t = Bd(-14f, 14f); Bb(f, x, 0.03f, 0, 0.085f, 0.06f, 0.23f, c, t); Bb(f, x, 0.085f, 0.06f, 0.08f, 0.06f, 0.1f, c * 0.9f, t); } }
        void TrashBag(Fr f) { float s = Bd(0.8f, 1.15f); var c = BdC(0.7f) ? s_Bin * 1.25f : new Color(0.3f, 0.36f, 0.42f); m_Bits.Blob(f.W(0, 0.2f * s, 0), new Vector3(0.52f, 0.46f, 0.48f) * s, f.R, c, Surf.Plaster, 0f, m_Bit.Next(99), 0.1f, true); Bc(f, 0, 0.46f * s, 0, 0.1f, 0.03f, 0.06f, c, null, 5); }
        void Suitcase(Fr f, bool lying) { var c = BdP(s_Cloths) * 0.8f; if (lying) { Bb(f, 0, 0.09f, 0, 0.62f, 0.18f, 0.42f, c); foreach (float x in new[] { -0.2f, 0.2f }) Bb(f, x, 0.092f, 0, 0.04f, 0.184f, 0.424f, s_Oak); Bb(f, 0, 0.1f, -0.23f, 0.14f, 0.03f, 0.03f, s_Bin); } else { Bb(f, 0, 0.23f, 0, 0.6f, 0.42f, 0.18f, c); foreach (float x in new[] { -0.2f, 0.2f }) Bb(f, x, 0.23f, 0, 0.04f, 0.424f, 0.184f, s_Oak); Bb(f, 0, 0.46f, 0, 0.15f, 0.03f, 0.03f, s_Bin); } }
        void Broom(Fr f) { Bc(f, 0, 0.72f, 0.02f, 1.25f, 0.015f, 0.015f, s_Straw, null, 5, 11f, 0, 5f); Bb(f, -0.05f, 0.1f, -0.11f, 0.26f, 0.18f, 0.07f, s_Straw * 0.8f, 0, 11f, 5f); }
        void Umbrella(Fr f) { Bc(f, 0, 0.42f, 0.02f, 0.62f, 0.02f, 0.055f, BdP(s_Cloths), null, 6, 12f); Bc(f, 0, 0.8f, 0.1f, 0.16f, 0.012f, 0.012f, s_Oak, null, 5, 12f); }
        void RolledRug(Fr f) { var c = BdP(s_Cloths); Bc(f, 0, 0.1f, 0, 1.3f, 0.1f, 0.1f, c, s_Straw, 9, 0, 0, 90f); foreach (float x in new[] { -0.5f, 0.5f }) Bc(f, x, 0.1f, 0, 0.06f, 0.104f, 0.104f, s_Straw, null, 9, 0, 0, 90f); }
        void NewsStack(Fr f) { for (int k = m_Bit.Next(2, 5); k > 0; k--) Bb(f, 0, k * 0.07f - 0.035f, 0, 0.32f, 0.066f, 0.42f, BdV(s_Paper * 0.88f, 0.08f), Bd(-6f, 6f)); Bb(f, 0, 0.1f, 0, 0.33f, 0.202f, 0.03f, s_Oak * 0.7f); }
        void WoodCrate(Fr f, Color inside) { var c = BdV(s_Oak * 1.3f, 0.12f); Bb(f, 0, 0.13f, 0, 0.44f, 0.2f, 0.3f, inside * 0.8f); foreach (float z in new[] { -0.16f, 0.16f }) foreach (float y in new[] { 0.07f, 0.2f }) Bb(f, 0, y, z, 0.5f, 0.1f, 0.025f, c); foreach (float x in new[] { -0.24f, 0.24f }) Bb(f, x, 0.135f, 0, 0.025f, 0.25f, 0.33f, c * 0.9f); }
        void Jerrycan(Fr f) { var c = BdC(0.5f) ? new Color(0.3f, 0.36f, 0.24f) : new Color(0.58f, 0.2f, 0.16f); Bb(f, 0, 0.2f, 0, 0.32f, 0.4f, 0.16f, c); Bb(f, 0.03f, 0.43f, 0, 0.18f, 0.03f, 0.04f, c * 0.8f); Bc(f, -0.12f, 0.43f, 0, 0.06f, 0.03f, 0.03f, s_Bin, null, 6); Bb(f, 0, 0.2f, 0, 0.24f, 0.06f, 0.164f, c * 0.8f, 0, 0, 45f); }
        void Toolbox(Fr f) { var c = BdC(0.6f) ? new Color(0.6f, 0.2f, 0.16f) : new Color(0.24f, 0.36f, 0.46f); Bb(f, 0, 0.1f, 0, 0.44f, 0.2f, 0.2f, c); Bb(f, 0, 0.21f, 0, 0.45f, 0.03f, 0.21f, c * 0.7f); Bb(f, 0, 0.26f, 0, 0.24f, 0.025f, 0.03f, s_Tin); }
        void Rope(Fr f) { var c = BdV(s_Straw * 0.85f, 0.1f); for (int k = 0; k < 3; k++) Bc(f, 0, 0.025f + k * 0.045f, 0, 0.044f, 0.2f - k * 0.012f, 0.2f - k * 0.012f, c * (1f - k % 2 * 0.15f), k == 2 ? s_Oak * 0.5f : (Color?)null, 10); }
        void Shards(Fr f) { for (int k = m_Bit.Next(5, 9); k > 0; k--) Bf(f, Bd(-0.4f, 0.4f), Bd(-0.4f, 0.4f), Bd(0.03f, 0.09f), Bd(0.02f, 0.05f), new Color(0.6f, 0.73f, 0.76f), Bd(0f, 180f), 3, 0.2f, 0.004f); }
        void Plasterfall(Fr f, Color c) { Bf(f, 0, 0, Bd(0.25f, 0.45f), Bd(0.2f, 0.35f), Color.Lerp(c, s_Oak, 0.45f), Bd(0f, 180f), 9, 0.3f); for (int k = m_Bit.Next(3, 6); k > 0; k--) { float s = Bd(0.05f, 0.14f); Bb(f, Bd(-0.3f, 0.3f), s * 0.3f, Bd(-0.3f, 0.3f), s * 1.4f, s * 0.6f, s, BdV(c, 0.1f), Bd(0f, 180f), Bd(-15f, 15f)); } }
        void Casings(Fr f) { for (int k = m_Bit.Next(6, 11); k > 0; k--) Bb(f, Bd(-0.35f, 0.35f), 0.012f, Bd(-0.35f, 0.35f), 0.022f, 0.022f, 0.065f, s_Brass * 1.15f, Bd(0f, 180f)); }
        void Leaves(Fr f, int n, float r, Color[] cols) { for (int k = 0; k < n; k++) { float a = Bd(0f, 6.28f), d = Mathf.Sqrt(Bd(0.02f, 1f)) * r; Bf(f, Mathf.Cos(a) * d, Mathf.Sin(a) * d, Bd(0.07f, 0.12f), Bd(0.035f, 0.06f), BdV(BdP(cols), 0.15f), Bd(0f, 180f), 5, 0.12f, k % 3 * 0.003f); } }

        // ── 가구 위 ─────────────────────────────

        static readonly Dictionary<PlanProp, (float y, Vector2[] at)> s_Tops = new Dictionary<PlanProp, (float, Vector2[])>
        {
            { PlanProp.Table, (0.775f, new[] { new Vector2(0.32f, 0.12f), new Vector2(-0.3f, -0.2f), new Vector2(-0.12f, 0.36f), new Vector2(0.18f, -0.34f) }) },
            { PlanProp.Desk, (0.795f, new[] { new Vector2(-0.58f, 0.16f), new Vector2(0.58f, 0.16f), new Vector2(0.6f, -0.2f), new Vector2(-0.58f, -0.2f) }) },
            { PlanProp.Counter, (1.095f, new[] { new Vector2(-2.6f, 0), new Vector2(-1.7f, 0.05f), new Vector2(-0.8f, -0.05f), new Vector2(0.3f, 0), new Vector2(1.3f, 0.05f), new Vector2(2.3f, 0) }) },
            { PlanProp.Kitchen, (0.935f, new[] { new Vector2(0.02f, 0.1f), new Vector2(-1.1f, 0), new Vector2(0.05f, -0.2f) }) },
            { PlanProp.CashDesk, (0.96f, new[] { new Vector2(0.05f, 0.05f), new Vector2(0.78f, 0.12f) }) },
            { PlanProp.Workbench, (0.91f, new[] { new Vector2(-0.15f, 0.22f), new Vector2(0.45f, 0.2f), new Vector2(-0.95f, -0.15f) }) },
            { PlanProp.SewingTable, (0.77f, new[] { new Vector2(0.56f, 0.2f), new Vector2(-0.56f, 0.25f) }) },
            { PlanProp.PicnicTable, (0.79f, new[] { new Vector2(-0.75f, 0.12f), new Vector2(0.05f, -0.16f), new Vector2(0.72f, -0.12f) }) },
            { PlanProp.SchoolDesk, (0.745f, new[] { new Vector2(-0.15f, -0.25f) }) },
            { PlanProp.Piano, (1.305f, new[] { new Vector2(-0.5f, 0.14f), new Vector2(0.5f, 0.14f) }) },
            { PlanProp.Bed, (0.61f, new[] { new Vector2(0.18f, -0.45f), new Vector2(-0.2f, 0.25f) }) },
            { PlanProp.Sofa, (0.54f, new[] { new Vector2(-0.6f, -0.02f), new Vector2(0.55f, -0.02f) }) },
            { PlanProp.Bench, (0.49f, new[] { new Vector2(-0.8f, 0), new Vector2(0.65f, 0) }) },
        };

        void DressTop(PlanItem i, Trade t, bool inside)
        {
            if (!s_Tops.TryGetValue(i.Kind, out var top) || (!inside && Snowy)) return;
            var f = new Fr(new Vector3(i.X, 0, i.Z), i.Yaw);
            bool soft = i.Kind == PlanProp.Bed || i.Kind == PlanProp.Sofa || i.Kind == PlanProp.Bench;
            foreach (var at in top.at)
            {
                if (!BdC(soft ? 0.34f : 0.72f)) continue;
                var q = new Fr(f.W(at.x + Bd(-0.04f, 0.04f), top.y, at.y + Bd(-0.03f, 0.03f)), i.Yaw + Bd(-25f, 25f));
                if (soft) { OnSeat(q, i.Kind == PlanProp.Bench); continue; }
                switch (i.Kind)
                {
                    case PlanProp.Kitchen: OnStove(q); break;
                    case PlanProp.Workbench: OnBench(q); break;
                    case PlanProp.SewingTable: if (BdC(0.5f)) Threads(q); else if (BdC(0.5f)) DollLimb(q); else DollHead(q); break;
                    case PlanProp.Piano: if (BdC(0.35f)) Frame(q); else if (BdC(0.4f)) Candle(q); else if (BdC(0.5f)) Vase(q); else SitDoll(q, 0.8f); break;
                    case PlanProp.SchoolDesk: if (BdC(0.5f)) OpenBook(q); else Books(q, m_Bit.Next(1, 4)); break;
                    case PlanProp.Table: case PlanProp.PicnicTable: if (t == Trade.Clinic || t == Trade.Works) OnDesk(q, t); else OnTable(q); break;
                    default: OnDesk(q, t); break;
                }
            }
        }

        void Threads(Fr f) { for (int k = 0; k < 4; k++) { float x = (k % 2 - 0.5f) * 0.1f, z = (k / 2 - 0.5f) * 0.1f; Bc(f, x, 0.04f, z, 0.07f, 0.032f, 0.032f, BdP(s_Cloths), s_Straw, 7); Bc(f, x, 0.08f, z, 0.012f, 0.038f, 0.038f, s_Straw, null, 7); } }

        void OnSeat(Fr f, bool bench)
        {
            int roll = m_Bit.Next(100);
            if (roll < 30) SitDoll(f, Bd(0.9f, 1.25f));
            else if (roll < 50 && !bench) Bb(f, 0, 0.07f, 0.08f, 0.38f, 0.13f, 0.36f, BdP(s_Cloths), 0, -18f);
            else if (roll < 66) OpenBook(f);
            else if (roll < 84) { Bb(f, 0, 0.02f, 0, 0.5f, 0.035f, 0.4f, BdP(s_Cloths)); Bb(f, 0.05f, 0.05f, 0.03f, 0.36f, 0.03f, 0.28f, BdP(s_Cloths), 8f); }
            else Papers(f, 2, 0.08f);
        }

        void OnStove(Fr f)
        {
            switch (m_Bit.Next(6))
            {
                case 0: Pot(f); break;
                case 1: Kettle(f); break;
                case 2: Bb(f, 0, 0.014f, 0, 0.36f, 0.026f, 0.24f, s_Oak * 1.4f); Bb(f, 0.06f, 0.035f, 0, 0.03f, 0.012f, 0.24f, s_Tin, 20f); Bs(f, -0.08f, 0.05f, 0, 0.09f, 0.07f, 0.14f, new Color(0.8f, 0.45f, 0.2f)); break;
                case 3: for (int k = 0; k < 4; k++) Bc(f, 0, 0.012f + k * 0.022f, 0, 0.02f, 0.08f, 0.125f, BdP(s_Glazes), null, 10); break;
                case 4: Fruit(f); break;
                default: Bottle(f); break;
            }
        }

        void OnTable(Fr f)
        {
            int roll = m_Bit.Next(100);
            if (roll < 26) Dish(f); else if (roll < 40) Cup(f); else if (roll < 52) Bottle(f); else if (roll < 60) Fruit(f); else if (roll < 68) Kettle(f);
            else if (roll < 75) Candle(f); else if (roll < 82) Vase(f); else if (roll < 88) Books(f, 2); else if (roll < 93) Radio(f); else SitDoll(f, 0.75f);
        }

        void OnBench(Fr f)
        {
            int roll = m_Bit.Next(100);
            if (roll < 24) Cog(f); else if (roll < 42) Spanner(f); else if (roll < 56) OilCan(f); else if (roll < 70) DollHead(f); else if (roll < 82) DollLimb(f); else if (roll < 92) Tins(f, 3); else Radio(f);
        }

        void OnDesk(Fr f, Trade t)
        {
            int roll = m_Bit.Next(100);
            switch (t)
            {
                case Trade.Clinic: if (roll < 32) Pills(f); else if (roll < 52) Tray(f); else if (roll < 68) Papers(f, 3, 0.08f); else if (roll < 78) Books(f, 2); else if (roll < 88) DollHead(f); else DeskLamp(f); break;
                case Trade.Works: if (roll < 24) Cog(f); else if (roll < 42) Spanner(f); else if (roll < 56) OilCan(f); else if (roll < 72) Papers(f, 2, 0.08f); else if (roll < 86) DollLimb(f); else Cup(f); break;
                case Trade.Shop: if (roll < 26) Tins(f, m_Bit.Next(3, 7)); else if (roll < 48) Jar(f); else if (roll < 62) Scales(f); else if (roll < 76) Papers(f, 2, 0.06f); else if (roll < 88) Bottle(f); else SitDoll(f, 0.8f); break;
                default:
                    if (roll < 20) Papers(f, 3, 0.08f); else if (roll < 36) Books(f, m_Bit.Next(2, 5)); else if (roll < 50) DeskLamp(f); else if (roll < 60) Phone(f); else if (roll < 72) Cup(f);
                    else if (roll < 80) Frame(f); else if (roll < 88) OpenBook(f); else if (roll < 94) Typewriter(f); else SitDoll(f, 0.75f);
                    break;
            }
        }

        // ── 물건 둘레 ────────────────────────────

        /// <summary>그 물건을 쓰던 사람이 곁에 두고 간 것 한두 개.</summary>
        void DressSide(MapPlan plan, PlanItem i, PlanBuilding home)
        {
            var (w, _, d) = PlanItem.SizeOf(i.Kind);
            var f = new Fr(new Vector3(i.X, 0, i.Z), i.Yaw);
            float floor = home != null ? 0.105f : 0.01f;
            // 물건 네모에서 off 만큼 떨어진 자리. side: 0 앞(-z), 1 오른쪽, 2 뒤, 3 왼쪽
            bool At(int side, float along, float off, float r, out Fr q)
            {
                float x = side == 1 ? w * 0.5f + off : side == 3 ? -w * 0.5f - off : along * w * 0.5f, z = side == 0 ? -d * 0.5f - off : side == 2 ? d * 0.5f + off : along * d * 0.5f;
                var p = f.W(x, floor, z);
                q = new Fr(p, i.Yaw + (side == 1 ? 270f : side == 2 ? 180f : side == 3 ? 90f : 0f) + Bd(-20f, 20f));
                if (home != null ? !OffWalls(home, p.x, p.z, r) || plan.HitsItem(p.x, p.z, r) || IsBusy(p.x, p.z, r) : !YardFree(plan, p.x, p.z, r)) return false;
                Busy(p.x, p.z, r);
                return true;
            }
            bool Any(float off, float r, out Fr q)
            {
                int s = m_Bit.Next(4);
                for (int k = 0; k < 4; k++) if (At((s + k) % 4, Bd(-0.8f, 0.8f), off, r, out q)) return true;
                q = default;
                return false;
            }
            Fr a;
            switch (i.Kind)
            {
                case PlanProp.Grave:
                    if (!BdC(0.6f) || !At(0, 0, 0.24f, 0.12f, out a)) return;
                    if (BdC(0.4f)) Candle(a); else if (BdC(0.5f)) { for (int k = 0; k < 3; k++) { Bc(a, k * 0.05f - 0.05f, 0.03f, 0, 0.26f, 0.008f, 0.008f, s_Sprout, null, 4, 90f, k * 12f - 12f); Bs(a, k * 0.08f - 0.08f, 0.04f, 0.13f, 0.08f, 0.06f, 0.08f, BdP(s_Petals)); } } else SitDoll(a, 0.85f);
                    return;
                case PlanProp.Statue: case PlanProp.Obelisk: case PlanProp.GreatTree:
                    for (int k = 0; k < 5; k++) if (At(k % 4, Bd(-0.8f, 0.8f), 0.3f, 0.14f, out a)) { if (k % 3 == 0) Candle(a); else if (k % 3 == 1) FlowerPot(a, 0.8f); else SitDoll(a, 0.9f); }
                    return;
                case PlanProp.Tent:
                    if (At(BdC(0.5f) ? 0 : 2, 0.5f, 0.35f, 0.18f, out a)) Shoes(a);
                    if (Any(0.45f, 0.25f, out a)) { if (BdC(0.5f)) Suitcase(a, true); else Bucket(a, new Color(0.3f, 0.38f, 0.4f)); }
                    if (Any(0.4f, 0.2f, out a)) Tins(a, 3);
                    return;
                case PlanProp.Campfire:
                    for (int k = 0; k < 3; k++) if (At(k, Bd(-0.6f, 0.6f), Bd(0.35f, 0.7f), 0.2f, out a)) { if (k == 0) Pot(a); else if (k == 1) { Bottle(a, true); Tins(new Fr(a.W(0.25f, 0, 0.1f), 30f), 2); } else Cup(a); }
                    return;
                case PlanProp.Bench:
                    if (BdC(0.3f) && At(BdC(0.5f) ? 1 : 3, 0, 0.3f, 0.2f, out a)) { if (BdC(0.4f)) Suitcase(a, false); else if (BdC(0.5f)) Bottle(a); else NewsStack(a); }
                    return;
                case PlanProp.BusStop:
                    if (At(0, 0.4f, 0.35f, 0.28f, out a)) Suitcase(a, BdC(0.4f));
                    if (BdC(0.5f) && At(0, -0.4f, 0.3f, 0.2f, out a)) SitDoll(a, 1.3f);
                    return;
                case PlanProp.Dumpster:
                    for (int k = m_Bit.Next(1, 4); k > 0; k--) if (Any(0.35f, 0.26f, out a)) TrashBag(a);
                    return;
                case PlanProp.Vending:
                    if (BdC(0.7f) && At(0, Bd(-0.6f, 0.6f), 0.4f, 0.12f, out a)) { var c = BdP(s_Cloths); for (int k = 0; k < 3; k++) Bc(a, Bd(-0.2f, 0.2f), 0.035f, Bd(-0.2f, 0.2f), 0.12f, 0.034f, 0.034f, c, s_Tin, 6, 90f, Bd(0f, 180f)); }
                    return;
                case PlanProp.Mailbox:
                    if (BdC(0.7f) && At(0, 0, 0.35f, 0.15f, out a)) for (int k = 0; k < 4; k++) Bb(a, Bd(-0.25f, 0.25f), 0.006f + k * 0.003f, Bd(-0.2f, 0.2f), 0.19f, 0.005f, 0.12f, k == 1 ? BdP(s_Petals) : s_Paper, Bd(0f, 180f));
                    return;
                case PlanProp.Well:
                    if (Any(0.35f, 0.18f, out a)) Bucket(a, new Color(0.25f, 0.36f, 0.4f));
                    if (Any(0.4f, 0.22f, out a)) Rope(a);
                    return;
                case PlanProp.LogPile:
                    if (At(BdC(0.5f) ? 0 : 2, Bd(-0.5f, 0.5f), 0.55f, 0.3f, out a))
                    {
                        // 도끼가 박힌 모탕과 튄 장작
                        Bc(a, 0, 0.17f, 0, 0.34f, 0.23f, 0.21f, new Color(0.36f, 0.28f, 0.21f), new Color(0.66f, 0.53f, 0.37f), 9);
                        Bc(a, 0.12f, 0.52f, 0, 0.5f, 0.017f, 0.017f, s_Straw, null, 5, 0, 0, -32f); Bb(a, 0.01f, 0.36f, 0, 0.13f, 0.1f, 0.025f, s_Tin, 0, 0, -32f);
                        for (int k = 0; k < 5; k++) Bb(a, Bd(-0.6f, 0.6f), 0.03f, Bd(-0.55f, 0.55f), 0.28f, 0.06f, 0.07f, new Color(0.62f, 0.49f, 0.33f), Bd(0f, 180f));
                    }
                    return;
                case PlanProp.HayBale:
                    for (int k = 0; k < 2; k++) if (Any(Bd(0.2f, 0.5f), 0.1f, out a)) for (int q = 0; q < 7; q++) Bb(a, Bd(-0.4f, 0.4f), 0.012f, Bd(-0.4f, 0.4f), 0.3f, 0.012f, 0.02f, BdV(s_Straw, 0.15f), Bd(0f, 180f));
                    return;
                case PlanProp.GardenBed:
                    if (At(0, Bd(-0.7f, 0.7f), 0.35f, 0.2f, out a))
                    {
                        if (BdC(0.6f)) { var c = BdC(0.5f) ? s_Tin : new Color(0.3f, 0.5f, 0.42f); Bc(a, 0, 0.12f, 0, 0.24f, 0.11f, 0.1f, c, c * 0.5f, 9); Bc(a, 0.19f, 0.16f, 0, 0.26f, 0.02f, 0.016f, c, null, 5, 0, 0, -52f); Bc(a, 0.3f, 0.25f, 0, 0.03f, 0.045f, 0.03f, c, null, 7, 0, 0, -52f); Bb(a, -0.14f, 0.16f, 0, 0.025f, 0.18f, 0.02f, c); }
                        else Basket(a, BdC(0.5f) ? new Color(0.8f, 0.42f, 0.18f) : new Color(0.72f, 0.24f, 0.18f));
                    }
                    return;
                case PlanProp.ClothesLine:
                    if (At(BdC(0.5f) ? 0 : 2, Bd(-0.6f, 0.6f), 0.4f, 0.24f, out a)) Basket(a, BdP(s_Glazes));
                    return;
                case PlanProp.FishRack: case PlanProp.Boat:
                    if (Any(0.4f, 0.24f, out a)) { if (BdC(0.6f)) { Basket(a, new Color(0.56f, 0.62f, 0.64f)); } else Rope(a); }
                    if (Any(0.4f, 0.2f, out a)) Bucket(a, new Color(0.3f, 0.4f, 0.42f));
                    return;
                case PlanProp.Car:
                    if (BdC(0.7f) && At(BdC(0.5f) ? 1 : 3, 0.2f, 0.35f, 0.1f, out a)) Shards(a);
                    if (BdC(0.25f) && At(2, Bd(-0.4f, 0.4f), 0.5f, 0.3f, out a)) Suitcase(a, true);
                    return;
                case PlanProp.Sandbags: case PlanProp.WatchTower:
                    if (BdC(0.75f) && At(BdC(0.5f) ? 0 : 2, Bd(-0.5f, 0.5f), 0.45f, 0.15f, out a)) Casings(a);
                    if (BdC(0.4f) && Any(0.35f, 0.22f, out a)) { Bb(a, 0, 0.11f, 0, 0.42f, 0.22f, 0.2f, new Color(0.32f, 0.37f, 0.25f)); Bb(a, 0, 0.225f, 0, 0.43f, 0.02f, 0.21f, new Color(0.25f, 0.29f, 0.2f)); }
                    return;
                case PlanProp.Generator: case PlanProp.Tractor: case PlanProp.Excavator: case PlanProp.Forklift: case PlanProp.Snowmobile: case PlanProp.SnowPlow:
                    if (Any(0.4f, 0.2f, out a)) Jerrycan(a);
                    if (BdC(0.5f) && Any(0.4f, 0.24f, out a)) Toolbox(a);
                    return;
                case PlanProp.Machine: case PlanProp.Workbench: case PlanProp.Conveyor: case PlanProp.Press:
                    if (BdC(0.5f) && Any(0.35f, 0.2f, out a)) { if (BdC(0.4f)) Toolbox(a); else if (BdC(0.5f)) Bucket(a, s_Skin); else WoodCrate(a, s_Skin); }
                    return;
                case PlanProp.Stall:
                    for (int k = -1; k < 2; k++) if (At(0, k * 0.6f, 0.35f, 0.24f, out a)) Basket(a, k < 0 ? new Color(0.74f, 0.27f, 0.2f) : k == 0 ? new Color(0.82f, 0.6f, 0.22f) : new Color(0.4f, 0.52f, 0.24f));
                    return;
                case PlanProp.Bed: case PlanProp.BunkBed: case PlanProp.Bathtub:
                    if (BdC(0.5f) && At(BdC(0.5f) ? 1 : 3, Bd(-0.6f, 0.2f), 0.28f, 0.16f, out a)) { if (i.Kind == PlanProp.Bathtub) Bucket(a, new Color(0.45f, 0.58f, 0.6f)); else Shoes(a); }
                    return;
                case PlanProp.Crib: case PlanProp.Television: case PlanProp.Sandbox: case PlanProp.Swing: case PlanProp.Slide: case PlanProp.Seesaw: case PlanProp.JungleGym:
                    if (BdC(0.7f) && Any(0.45f, 0.3f, out a)) { if (BdC(0.5f)) Blocks(a); else SitDoll(a, 1.2f); }
                    return;
                case PlanProp.Bookshelf:
                    if (BdC(0.5f) && At(0, Bd(-0.7f, 0.7f), 0.3f, 0.2f, out a)) Books(a, m_Bit.Next(3, 7));
                    return;
                case PlanProp.Shelf: case PlanProp.DollRack:
                    if (BdC(0.35f) && At(0, Bd(-0.7f, 0.7f), 0.35f, 0.2f, out a)) { if (i.Kind == PlanProp.DollRack) { DollHead(a); DollLimb(new Fr(a.W(0.25f, 0, 0.05f), 70f)); } else WoodCrate(a, BdP(s_Cloths)); }
                    return;
                case PlanProp.Sink: case PlanProp.Kitchen: case PlanProp.Washer:
                    if (BdC(0.35f) && At(BdC(0.5f) ? 1 : 3, 0, 0.25f, 0.18f, out a)) { if (i.Kind == PlanProp.Washer) Basket(a, BdP(s_Glazes)); else Bucket(a, s_Bin); }
                    return;
                case PlanProp.DollPile: case PlanProp.GiantDoll:
                    for (int k = 0; k < 6; k++) if (Any(Bd(0.2f, 0.9f), 0.12f, out a)) { if (k % 3 == 0) DollHead(a); else if (k % 3 == 1) DollLimb(a); else Fluff(a); }
                    return;
                case PlanProp.PicnicTable:
                    if (BdC(0.5f) && Any(0.35f, 0.22f, out a)) Basket(a, new Color(0.78f, 0.62f, 0.38f));
                    return;
                case PlanProp.Shed: case PlanProp.Beehive:
                    if (Any(0.35f, 0.2f, out a)) { if (BdC(0.5f)) Bucket(a, s_Straw); else FlowerPot(a, 1.1f); }
                    return;
            }
        }

        // ── 방바닥과 벽 아래 ─────────────────────────

        void LitterRooms(MapPlan plan, PlanBuilding b)
        {
            if (b.Look == PlanLook.Glasshouse) return;
            var t = TradeOf(b);
            float area = (b.X1 - b.X0) * (b.Z1 - b.Z0);
            SeedBits((b.X0 + b.X1) * 0.5f, (b.Z0 + b.Z1) * 0.5f, 2);
            var plaster = Color.Lerp(PlanLookOf(b.Look).Wall.Body, Color.white, 0.12f);
            // 바닥에 흩어진 납작한 것
            for (int n = Mathf.Clamp(Mathf.RoundToInt(area / 7f), 5, 110); n > 0; n--)
            {
                float x = Bd(b.X0, b.X1), z = Bd(b.Z0, b.Z1);
                if (!OffWalls(b, x, z, 0.35f) || plan.HitsItem(x, z, 0.2f) || IsBusy(x, z, 0.12f)) continue;
                m_Bits.At(new Vector3(x, 0, z));
                var f = new Fr(new Vector3(x, 0.13f, z), Bd(0f, 360f));
                int roll = m_Bit.Next(100);
                if (roll < 20) Papers(f, m_Bit.Next(2, 5), 0.38f);
                else if (roll < 34) Plasterfall(f, plaster);
                else if (roll < 44) Fluff(f);
                else if (roll < 52) Bottle(f, true);
                else if (roll < 59) Shards(f);
                else if (roll < 66) Casings(f);
                else if (roll < 74) DollLimb(f);
                else if (roll < 79) DollHead(f);
                else if (t == Trade.Works) { if (roll < 90) Cog(f); else Spanner(f); }
                else if (t == Trade.Clinic) { if (roll < 90) Pills(f); else Papers(f, 4, 0.3f); }
                else if (t == Trade.Home && roll < 87) Blocks(f);
                else if (roll < 92) OpenBook(f);
                else Shoes(f);
            }
            // 벽 아래에 기대 둔 것
            foreach (var w in b.Walls)
            {
                float from = Mathf.Min(w.From, w.To), to = Mathf.Max(w.From, w.To), mid = w.AlongX ? (b.Z0 + b.Z1) * 0.5f : (b.X0 + b.X1) * 0.5f;
                for (int n = Mathf.Clamp(Mathf.RoundToInt((to - from) / 1.9f), 2, 26); n > 0; n--)
                {
                    float at = Bd(from + 0.5f, to - 0.5f), side = w.Outer ? (w.Line < mid ? 1f : -1f) : BdC(0.5f) ? 1f : -1f;
                    int pick = m_Bit.Next(100);
                    const float r = 0.24f;
                    float off = w.Line + side * (PlanBuilding.WallThickness * 0.5f + r), x = w.AlongX ? at : off, z = w.AlongX ? off : at;
                    if (to - from < 1.4f || !OffWalls(b, x, z, r - 0.02f) || plan.HitsItem(x, z, r) || IsBusy(x, z, r)) continue;
                    Busy(x, z, r);
                    m_Bits.At(new Vector3(x, 0, z));
                    // 등을 벽에 대고 방을 본다 (앞은 -z)
                    var f = new Fr(new Vector3(x, 0.105f, z), (w.AlongX ? (side > 0f ? 180f : 0f) : side > 0f ? 270f : 90f) + Bd(-7f, 7f));
                    AtWall(f, t, pick);
                }
            }
        }

        void AtWall(Fr f, Trade t, int pick)
        {
            if (pick < 14) { SitDoll(f, Bd(1.2f, 1.7f)); return; }
            if (pick < 22) { Broom(f); return; }
            if (pick < 32) { Bucket(f, new Color(0.26f, 0.33f, 0.35f)); return; }
            if (pick < 40) { TrashBag(f); return; }
            if (pick < 48) { WoodCrate(f, BdP(s_Bottles)); return; }
            switch (t)
            {
                case Trade.Works: if (pick < 62) Toolbox(f); else if (pick < 76) Jerrycan(f); else if (pick < 86) Rope(f); else { WoodCrate(f, s_Skin); DollHead(new Fr(f.W(0, 0.2f, 0), 25f)); } break;
                case Trade.Clinic: if (pick < 62) { WoodCrate(f, s_Stuffing); Pills(new Fr(f.W(0, 0.2f, 0), 0f)); } else if (pick < 74) NewsStack(f); else if (pick < 86) Fluff(f); else FlowerPot(f, 1.3f); break;
                case Trade.Office: if (pick < 66) NewsStack(f); else if (pick < 80) Books(f, m_Bit.Next(4, 8)); else if (pick < 90) FlowerPot(f, 1.4f); else Umbrella(f); break;
                case Trade.Shop: if (pick < 66) Tins(f, 6); else if (pick < 78) Basket(f, BdP(s_Petals)); else if (pick < 88) NewsStack(f); else FlowerPot(f, 1.3f); break;
                default:
                    if (pick < 58) Suitcase(f, BdC(0.4f)); else if (pick < 66) FlowerPot(f, 1.4f); else if (pick < 73) Umbrella(f); else if (pick < 81) Books(f, m_Bit.Next(4, 8)); else if (pick < 87) RolledRug(new Fr(f.W(0, 0, 0.08f), f.R.eulerAngles.y));
                    else if (pick < 93) Basket(f, BdP(s_Cloths)); else { Bottle(new Fr(f.W(-0.08f, 0, 0), 0)); Bottle(new Fr(f.W(0.06f, 0, 0.05f), 0)); Bottle(new Fr(f.W(0.1f, 0, -0.1f), 40f), true); }
                    break;
            }
        }

        // ── 문 앞과 나무 밑 ─────────────────────────

        /// <summary>바깥문 앞: 발닦개와 문 옆에 놓인 살림 한두 개.</summary>
        void DressSteps(MapPlan plan, PlanBuilding b)
        {
            var t = TradeOf(b);
            foreach (var w in b.Walls)
            {
                if (!w.Outer) continue;
                float side = w.Line > (w.AlongX ? (b.Z0 + b.Z1) * 0.5f : (b.X0 + b.X1) * 0.5f) ? 1f : -1f, yaw = w.AlongX ? (side > 0f ? 180f : 0f) : side > 0f ? 270f : 90f;
                foreach (var d in w.Doors)
                {
                    Vector3 P(float along, float off) => w.AlongX ? new Vector3(d.At + along, 0f, w.Line + side * off) : new Vector3(w.Line + side * off, 0f, d.At + along);
                    var c = P(0, 0);
                    SeedBits(c.x, c.z, 3);
                    foreach (float s in new[] { -1f, 1f })
                    {
                        if (!BdC(0.6f)) continue;
                        var p = P(s * (d.Width * 0.5f + Bd(0.3f, 0.5f)), 0.5f);
                        // 문 앞을 비우는 둥근 자리에는 걸리므로 문틀 바로 옆만 따로 본다
                        if (plan.HitsItem(p.x, p.z, 0.2f) || plan.InWater(p.x, p.z, 0.3f) || plan.Indoors(p.x, p.z, 0.1f) || plan.OnRoad(p.x, p.z, 0f)) continue;
                        m_Bits.At(p);
                        var f = new Fr(p + Vector3.up * 0.02f, yaw + Bd(-10f, 10f));
                        int roll = m_Bit.Next(100);
                        if (t == Trade.Works) { if (roll < 35) Bucket(f, s_Bin); else if (roll < 65) Jerrycan(f); else if (roll < 85) Rope(f); else Toolbox(f); }
                        else if (t == Trade.Clinic) { if (roll < 55) FlowerPot(f, 1.3f); else if (roll < 80) TrashBag(f); else SitDoll(f, 1.4f); }
                        else if (Snowy) { if (roll < 40) Shoes(f); else if (roll < 70) Broom(f); else Bucket(f, s_Stuffing); }
                        else if (roll < 42) { FlowerPot(f, Bd(1.1f, 1.6f)); if (BdC(0.5f)) FlowerPot(new Fr(f.W(s * 0.05f, 0, -0.38f), 0f), Bd(0.8f, 1.1f)); }
                        else if (roll < 56) Shoes(f);
                        else if (roll < 68) { for (int k = 0; k < 3; k++) { Bc(f, k * 0.12f - 0.12f, 0.1f, 0, 0.2f, 0.045f, 0.045f, s_Stuffing, null, 7); Bc(f, k * 0.12f - 0.12f, 0.23f, 0, 0.07f, 0.035f, 0.022f, s_Stuffing, BdP(s_Petals), 6); } }
                        else if (roll < 80) SitDoll(f, Bd(1.2f, 1.6f));
                        else if (roll < 90) Umbrella(f);
                        else NewsStack(f);
                    }
                }
            }
        }

        /// <summary>빈 들판의 작은 자연물: 들꽃, 고사리, 조약돌, 그루터기 이끼. 눈밭에는 마른 풀대와 짐승 발자국.</summary>
        void Wildling(MapPlan plan, float x, float z)
        {
            SeedBits(x, z, 5);
            if (!BdC(0.7f)) return;
            x += Bd(-3.5f, 3.5f); z += Bd(-3.5f, 3.5f);
            var p = new Vector3(x, 0.01f, z);
            if (!OpenGrass(plan, p, 0.8f) || !YardFree(plan, x, z, 0.6f)) return;
            m_Bits.At(p);
            var f = new Fr(p, Bd(0f, 360f));
            var layout = LayoutAt(p);
            bool wild = layout == MapLayout.Woods || layout == MapLayout.Marsh;
            int roll = m_Bit.Next(100);
            if (Snowy)
            {
                if (roll < 45) for (int k = 0; k < 9; k++) Bf(f, (k % 2 - 0.5f) * 0.16f + Bd(-0.03f, 0.03f), k * 0.34f - 1.4f, 0.06f, 0.09f, new Color(0.55f, 0.6f, 0.68f), 0, 6, 0.1f, 0.045f);
                else if (roll < 75) Fern(f, m_Bit.Next(4, 7), Bd(0.3f, 0.6f), new Color(0.46f, 0.38f, 0.24f), new Color(0.68f, 0.58f, 0.4f));
                else Pebbles(f, new Color(0.46f, 0.48f, 0.52f));
                return;
            }
            if (roll < (wild ? 22 : 46))
            {
                // 들꽃 무리: 한 무리는 한 빛깔
                var c = BdP(s_Petals);
                for (int k = m_Bit.Next(7, 13); k > 0; k--)
                {
                    float fx = Bd(-0.75f, 0.75f), fz = Bd(-0.75f, 0.75f), h = Bd(0.16f, 0.32f);
                    Bc(f, fx, h * 0.5f, fz, h, 0.008f, 0.007f, s_Sprout, null, 3);
                    Bc(f, fx, h + 0.012f, fz, 0.03f, 0.02f, 0.06f, BdV(c, 0.12f), s_Brass * 1.2f, 6, Bd(-20f, 20f), 0, Bd(-20f, 20f));
                }
            }
            else if (roll < (wild ? 62 : 60)) for (int k = m_Bit.Next(1, 4); k > 0; k--) Fern(new Fr(f.W(Bd(-0.6f, 0.6f), 0, Bd(-0.6f, 0.6f)), Bd(0f, 360f)), m_Bit.Next(7, 10), Bd(0.4f, 0.75f), new Color(0.2f, 0.31f, 0.15f), new Color(0.38f, 0.5f, 0.24f));
            else if (roll < 82) Pebbles(f, new Color(0.5f, 0.49f, 0.45f));
            else if (roll < 94) Leaves(new Fr(f.W(0, 0.04f, 0), 0), m_Bit.Next(5, 10), 1f, wild ? s_WoodLeaves : s_TownLeaves);
            else if (roll < 97) DollLimb(f);
            else Bottle(f, true);
        }

        void Pebbles(Fr f, Color c) { for (int k = m_Bit.Next(4, 9); k > 0; k--) { float s = Bd(0.07f, 0.24f); m_Bits.Blob(f.W(Bd(-0.7f, 0.7f), s * 0.15f, Bd(-0.7f, 0.7f)), new Vector3(s * 1.3f, s * 0.7f, s), f.R * Quaternion.Euler(0, Bd(0f, 180f), 0), BdV(c, 0.15f), Surf.Plaster, 0f, k, 0.14f, true); } }

        /// <summary>둥글게 벌어진 잎줄기 다발.</summary>
        void Fern(Fr f, int n, float size, Color root, Color tip)
        {
            for (int k = 0; k < n; k++)
            {
                float a = (k + Bd(-0.3f, 0.3f)) * 6.283f / n, s = size * Bd(0.75f, 1.1f);
                var dir = f.R * new Vector3(Mathf.Cos(a), 0, Mathf.Sin(a));
                m_Bits.Blade(f.P, f.P + dir * s * 0.75f + Vector3.up * s * 0.6f, new Vector3(-dir.z, 0, dir.x) * s * 0.16f, root, tip, Surf.Plaster, 0f);
            }
        }

        static readonly Color[] s_TownLeaves = { new Color(0.68f, 0.45f, 0.17f), new Color(0.62f, 0.3f, 0.15f), new Color(0.7f, 0.58f, 0.24f), new Color(0.45f, 0.44f, 0.2f) },
            s_WoodLeaves = { new Color(0.42f, 0.3f, 0.17f), new Color(0.5f, 0.38f, 0.2f), new Color(0.36f, 0.35f, 0.18f) };

        /// <summary>나무 밑: 떨어진 잎과 잔가지, 드물게 버섯이나 기대앉은 인형.</summary>
        void Windfall(MapPlan plan, float x, float z)
        {
            SeedBits(x, z, 4);
            var layout = LayoutAt(new Vector3(x, 0, z));
            bool wild = layout == MapLayout.Woods || layout == MapLayout.Marsh || layout == MapLayout.Factory;
            m_Bits.At(new Vector3(x, 0, z));
            var f = new Fr(new Vector3(x, 0.048f, z), Bd(0f, 360f));
            Leaves(f, m_Bit.Next(9, 16), 2.3f, wild ? s_WoodLeaves : s_TownLeaves);
            for (int k = m_Bit.Next(0, 3); k > 0; k--) Bc(f, Bd(-1.6f, 1.6f), 0f, Bd(-1.6f, 1.6f), Bd(0.4f, 0.8f), 0.02f, 0.01f, s_Oak * 0.8f, null, 5, 90f, Bd(0f, 180f));
            int roll = m_Bit.Next(100);
            float a = Bd(0f, 6.28f), px = x + Mathf.Cos(a) * 0.5f, pz = z + Mathf.Sin(a) * 0.5f;
            if (roll >= 24 || !YardFree(plan, px, pz, 0.15f)) return;
            var q = new Fr(new Vector3(px, 0.01f, pz), 270f - a * Mathf.Rad2Deg);
            if (roll < 16)
            {
                if (!wild) return;
                var cap = BdC(0.4f) ? new Color(0.68f, 0.22f, 0.17f) : new Color(0.6f, 0.47f, 0.32f);
                for (int k = m_Bit.Next(3, 6); k > 0; k--) { float mx = Bd(-0.2f, 0.2f), mz = Bd(-0.2f, 0.2f), h = Bd(0.06f, 0.14f); Bc(q, mx, h * 0.5f, mz, h, 0.018f, 0.014f, s_Stuffing, null, 5); Bc(q, mx, h + 0.018f, mz, 0.045f, 0.055f, 0.012f, cap, null, 7); }
            }
            else if (roll < 20) SitDoll(q, Bd(1.1f, 1.5f));
            else Rope(q);
        }
    }

    /// <summary>작은 살림은 가까이에서만 보인다: 주인공 둘레의 칸만 그린다.</summary>
    public sealed class NearOnly : MonoBehaviour
    {
        public RaidWorld World;
        MeshRenderer[] m_Cells;
        Bounds[] m_Bounds;
        float m_Next;

        void LateUpdate()
        {
            if (World == null || World.Player == null || Time.unscaledTime < m_Next) return;
            m_Next = Time.unscaledTime + 0.2f;
            if (m_Cells == null)
            {
                m_Cells = GetComponentsInChildren<MeshRenderer>(true);
                m_Bounds = new Bounds[m_Cells.Length];
                for (int i = 0; i < m_Cells.Length; i++) m_Bounds[i] = m_Cells[i].bounds;
            }
            float far = GameSettings.Graphics <= 0 ? 24f : 40f;
            var at = World.Player.transform.position;
            for (int i = 0; i < m_Cells.Length; i++)
            {
                bool near = m_Bounds[i].SqrDistance(at) < far * far;
                if (m_Cells[i].enabled != near) m_Cells[i].enabled = near;
            }
        }
    }
}
