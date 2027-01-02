using System.Collections.Generic;
using Dollcov.Core.Progress;
using UnityEngine;

namespace Dollcov.Game
{
    /// <summary>
    /// 물가와 물 위: 젖은 진흙 띠와 물결 자국, 조약돌, 떠 있는 잎과 나뭇조각, 연잎, 부러진 말뚝, 기슭에 걸린 인형 조각.
    /// 늪·강·호수·바다·수영장·저수조·언 호수가 저마다 다르다. 겉모습뿐이라 충돌도 길찾기도 바뀌지 않고, 자리마다 제 난수(<see cref="SeedBits"/>)를 쓴다.
    /// 작은 살림과 같은 칸 그물에 담겨 주인공이 다가갈 때 만들어진다(<see cref="BuildCell"/>).
    /// 기슭은 네모난 물을 이어 붙여 계단처럼 꺾이므로, 물인 정도(0~1)를 번지게 해 그 등고선을 따라 그린다.
    /// </summary>
    public partial class RaidWorld
    {
        enum Brine { Swamp, River, Lake, Pool, Basin, Sea, Ice, Rink }

        /// <summary>물인 정도를 재는 눈 (m), 한 칸의 눈 수, 칸 밖으로 더 재는 눈 수, 번지는 반지름(눈).</summary>
        const float WetStep = 0.625f;
        const int WetSpan = 80, WetPad = 10, WetBlur = 3, WetSize = WetSpan + WetPad * 2 + 1;
        /// <summary>젖은 띠가 끝나고 물이 드러나는 등고선.</summary>
        const float WetEdge = 0.66f;

        float[] m_Wet, m_WetSwap;
        /// <summary>지금 재고 있는 칸의 첫 눈 자리.</summary>
        float m_WetX, m_WetZ;

        static readonly Color s_Foam = new Color(0.66f, 0.72f, 0.71f), s_Wrack = new Color(0.24f, 0.25f, 0.14f), s_Lily = new Color(0.27f, 0.44f, 0.23f), s_Duckweed = new Color(0.36f, 0.45f, 0.17f), s_WetWood = new Color(0.25f, 0.2f, 0.15f);

        Color WaterTone => Map.Layout == MapLayout.Marsh ? new Color(0.15f, 0.19f, 0.13f) : new Color(0.12f, 0.23f, 0.28f);

        /// <summary>한 칸의 물가를 작은 살림의 그물에 더한다.</summary>
        IEnumerable<float> DressShores(ClutterStore c, int cell)
        {
            var plan = c.Plan;
            if (plan.Waters.Count + plan.Ice.Count == 0) yield break;
            var box = PropKit.CellBounds(cell);
            m_WetX = box.min.x - WetPad * WetStep; m_WetZ = box.min.z - WetPad * WetStep;
            List<PlanRoad> soft = null, hard = null, ice = null;
            foreach (var q in plan.Waters) if (InWetCell(q)) { if (IsNatural(plan, q)) (soft ??= new List<PlanRoad>()).Add(q); else (hard ??= new List<PlanRoad>()).Add(q); }
            foreach (var q in plan.Ice) if (InWetCell(q)) (ice ??= new List<PlanRoad>()).Add(q);
            if (soft == null && hard == null && ice == null) yield break;
            m_Mute = false;
            m_F = c.Field;
            m_Bits.At(box.center);
            // 비행장의 물은 얼음에 뚫은 구멍뿐이다
            if (Snowy) { foreach (var q in plan.Waters) { float x = (q.X0 + q.X1) * 0.5f, z = (q.Z0 + q.Z1) * 0.5f; if (PropKit.CellAt(new Vector3(x, 0, z)) == cell) FishingHole(plan, q, x, z); } }
            else
            {
                if (soft != null)
                {
                    foreach (int _ in Soak(plan, soft)) yield return 0.1f;
                    foreach (int _ in StirWater(plan, soft, true)) yield return 0.2f;
                    foreach (int _ in PaintShore(plan)) yield return 0.3f;
                    foreach (int _ in Strew(plan, soft, box)) yield return 0.5f;
                }
                if (hard != null)
                {
                    foreach (int _ in Soak(plan, hard)) yield return 0.6f;
                    foreach (int _ in StirWater(plan, hard, false)) yield return 0.65f;
                    foreach (int _ in Ripples(plan, 0.72f, 0.04f, 0.56f, 0.0615f)) yield return 0.7f;
                    foreach (int _ in Strew(plan, hard, box)) yield return 0.8f;
                    if (plan.OpenSea) foreach (var q in hard) Fenders(plan, q, cell);
                }
                HangWater(c.Roots[Small][cell]);
            }
            if (ice == null) yield break;
            foreach (int _ in Soak(plan, ice)) yield return 0.85f;
            foreach (int _ in Strew(plan, ice, box, true)) yield return 0.9f;
        }

        bool InWetCell(PlanRoad q)
        {
            const float span = (WetSize - 1) * WetStep;
            return q.X1 > m_WetX && q.X0 < m_WetX + span && q.Z1 > m_WetZ && q.Z0 < m_WetZ + span;
        }

        // ── 물인 정도 ────────────────────────────

        /// <summary>물 네모들을 눈에 칠하고 두 번 번지게 한다. 곧은 기슭이면 기슭에서 0.5, 바깥 2m 에서 0, 물 쪽 2m 에서 1 에 가깝다.</summary>
        IEnumerable<int> Soak(MapPlan plan, List<PlanRoad> waters)
        {
            m_Wet ??= new float[WetSize * WetSize];
            m_WetSwap ??= new float[WetSize * WetSize];
            System.Array.Clear(m_Wet, 0, m_Wet.Length);
            int At(float v, float from) => Mathf.CeilToInt((v - from) / WetStep);
            void Fill(float x0, float z0, float x1, float z1)
            {
                int ax = Mathf.Max(0, At(x0, m_WetX)), bx = Mathf.Min(WetSize, At(x1, m_WetX)), az = Mathf.Max(0, At(z0, m_WetZ)), bz = Mathf.Min(WetSize, At(z1, m_WetZ));
                for (int x = ax; x < bx; x++) for (int z = az; z < bz; z++) m_Wet[x * WetSize + z] = 1f;
            }
            foreach (var q in waters) Fill(q.X0, q.Z0, q.X1, q.Z1);
            // 다리와 널마루 밑도 물로 친다. 뭍에 걸친 끝은 빼야 하므로 옆이 물인 줄만 칠한다
            foreach (var b in plan.Bridges)
            {
                if (b.X1 < m_WetX || b.X0 > m_WetX + WetSize * WetStep || b.Z1 < m_WetZ || b.Z0 > m_WetZ + WetSize * WetStep) continue;
                for (int k = 0; k < WetSize; k++)
                {
                    float s = (b.WalkX ? m_WetX : m_WetZ) + k * WetStep;
                    if (s < (b.WalkX ? b.X0 : b.Z0) || s > (b.WalkX ? b.X1 : b.Z1)) continue;
                    bool over = b.WalkX ? plan.InWater(s, b.Z0 - 0.4f, 0f) || plan.InWater(s, b.Z1 + 0.4f, 0f) : plan.InWater(b.X0 - 0.4f, s, 0f) || plan.InWater(b.X1 + 0.4f, s, 0f);
                    if (!over) continue;
                    if (b.WalkX) Fill(s - 0.01f, b.Z0, s + 0.01f, b.Z1 + 0.01f); else Fill(b.X0, s - 0.01f, b.X1 + 0.01f, s + 0.01f);
                }
            }
            yield return 0;
            Blur(m_Wet, m_WetSwap); Blur(m_WetSwap, m_Wet);
            yield return 1;
            Blur(m_Wet, m_WetSwap); Blur(m_WetSwap, m_Wet);
        }

        /// <summary>한 방향으로 번지게 해 가로세로를 바꿔 담는다 (두 번 부르면 제자리로 돌아온다).</summary>
        static void Blur(float[] from, float[] to)
        {
            const float k = 1f / (WetBlur * 2 + 1);
            for (int a = 0; a < WetSize; a++)
            {
                int row = a * WetSize;
                float sum = from[row] * (WetBlur + 1);
                for (int i = 1; i <= WetBlur; i++) sum += from[row + i];
                for (int i = 0; i < WetSize; i++)
                {
                    to[i * WetSize + a] = sum * k;
                    sum += from[row + Mathf.Min(WetSize - 1, i + WetBlur + 1)] - from[row + Mathf.Max(0, i - WetBlur)];
                }
            }
        }

        float WetAt(float x, float z)
        {
            float u = Mathf.Clamp((x - m_WetX) / WetStep, 0f, WetSize - 1.001f), v = Mathf.Clamp((z - m_WetZ) / WetStep, 0f, WetSize - 1.001f);
            int a = (int)u, b = (int)v, i = a * WetSize + b;
            u -= a; v -= b;
            return Mathf.Lerp(Mathf.Lerp(m_Wet[i], m_Wet[i + 1], v), Mathf.Lerp(m_Wet[i + WetSize], m_Wet[i + WetSize + 1], v), u);
        }

        /// <summary>기슭을 들쭉날쭉하게 흔든 값.</summary>
        static float Ragged(float v, float x, float z) => v <= 0f || v >= 1f ? v : v + (Mathf.PerlinNoise(x * 0.42f + 300f, z * 0.42f + 300f) - 0.5f) * 0.34f * Mathf.Min(1f, Mathf.Min(v, 1f - v) * 5f);

        /// <summary>반지름 r 인 것이 기슭에 걸리지 않고 물에 떠 있을 수 있는지.</summary>
        bool Afloat(Vector3 p, float r) => Ragged(WetAt(p.x, p.z), p.x, p.z) > WetEdge + 0.02f + r * 0.22f && Map.Plan.InWater(p.x, p.z, -r * 0.6f) && !OnBridge(Map.Plan, p.x, p.z, r);

        // ── 젖은 띠와 물결 ─────────────────────────

        /// <summary>뭍의 흙에서 젖은 진흙까지 스며드는 띠와, 그 너머 바닥이 비치다 깊어지는 얕은 물. 둘은 등고선에서 매끄럽게 갈린다.</summary>
        IEnumerable<int> PaintShore(MapPlan plan)
        {
            const float y = 0.0605f, shallow = 0.0585f;
            bool swamp = Map.Layout == MapLayout.Marsh;
            var deep = WaterTone;
            var mud = Color.Lerp(m_Look.Dirt, m_Look.Grass, swamp ? 0.4f : 0.18f) * (swamp ? 0.72f : 0.9f);
            var wet = mud * (swamp ? 0.5f : 0.56f);
            var under = Color.Lerp(mud, deep, 0.62f);
            var at = new int[WetSize * WetSize];
            Color Tone(float v, Vector3 p)
            {
                if (v < 0.3f) return Color.Lerp(GroundAt(p), mud, Ease(0.05f, 0.3f, v));
                return v < 0.46f ? Color.Lerp(mud, wet, Ease(0.3f, 0.46f, v)) : Color.Lerp(wet, under, 0.45f * Ease(0.48f, WetEdge, v));
            }
            // 젖은 곳일수록 풀 무늬를 거둔다
            int Corner(Vector3 p, float v) => m_F.Vert(p, Vector3.up, Tone(v, p), v < 0.3f ? 1f - v * 1.8f : 0.4f);
            // 얕은 물은 수면과 같은 재질로 그려, 깊은 쪽 끝이 수면과 이어져 보이게 한다
            Color Shoal(float v) { var c = Color.Lerp(under, deep, Ease(WetEdge, 0.95f, v)); c.a = Ease(0.7f, 0.96f, v); return c; }
            var px = new Vector3[4]; var pv = new float[4]; var pi = new int[4]; var cut = new List<int>(6); var sea = new List<(Vector3 p, float v)>(6);
            for (int x = WetPad; x < WetPad + WetSpan; x++)
            {
                if (x % 10 == 0) yield return x;
                for (int z = WetPad; z < WetPad + WetSpan; z++)
                {
                    int i = x * WetSize + z;
                    float a = m_Wet[i], b = m_Wet[i + 1], c = m_Wet[i + WetSize + 1], d = m_Wet[i + WetSize], hi = Mathf.Max(Mathf.Max(a, b), Mathf.Max(c, d)), lo = Mathf.Min(Mathf.Min(a, b), Mathf.Min(c, d));
                    if (hi < 0.04f || lo > 0.985f) continue;
                    float x0 = m_WetX + x * WetStep, z0 = m_WetZ + z * WetStep, mx = x0 + WetStep * 0.5f, mz = z0 + WetStep * 0.5f;
                    if (plan.OnRoad(mx, mz, 0.1f) || plan.OnRail(mx, mz, 0.1f) || plan.OnPaved(mx, mz, 0f) || plan.Indoors(mx, mz, 0.3f) || OnBridge(plan, mx, mz)) continue;
                    for (int k = 0; k < 4; k++)
                    {
                        int kx = k > 1 ? 1 : 0, kz = k == 1 || k == 2 ? 1 : 0, n = i + kx * WetSize + kz;
                        px[k] = new Vector3(x0 + kx * WetStep, y, z0 + kz * WetStep);
                        pv[k] = Ragged(m_Wet[n], px[k].x, px[k].z);
                        pi[k] = n;
                    }
                    // 네 귀퉁이를 돌며 물 쪽을 잘라 낸다
                    cut.Clear(); sea.Clear();
                    Vector3 e0 = default, e1 = default; int ends = 0;
                    for (int k = 0; k < 4; k++)
                    {
                        int n = (k + 1) % 4;
                        // 꼭짓점 번호는 1 을 더해 적어 0 이 빈자리다
                        if (pv[k] <= WetEdge) { if (at[pi[k]] == 0) at[pi[k]] = Corner(px[k], pv[k]) + 1; cut.Add(at[pi[k]] - 1); }
                        else sea.Add((new Vector3(px[k].x, shallow, px[k].z), pv[k]));
                        if (pv[k] <= WetEdge == pv[n] <= WetEdge) continue;
                        var p = Vector3.Lerp(px[k], px[n], (WetEdge - pv[k]) / (pv[n] - pv[k]));
                        cut.Add(Corner(p, WetEdge)); sea.Add((new Vector3(p.x, shallow, p.z), WetEdge));
                        if (ends++ == 0) e0 = p; else e1 = p;
                    }
                    for (int k = 2; k < cut.Count; k++) m_F.Face(cut[0], cut[k - 1], cut[k]);
                    for (int k = 2; k < sea.Count; k++) m_Bits.Shade(sea[0].p, sea[k - 1].p, sea[k].p, Vector3.up, Shoal(sea[0].v), Shoal(sea[k - 1].v), Shoal(sea[k].v), Surf.Plaster);
                    // 물이 핥는 금
                    if (ends == 2 && Mathf.PerlinNoise(mx * 0.5f + 90f, mz * 0.5f) > 0.3f) m_F.Line(e0 + Vector3.up * 0.0015f, e1 + Vector3.up * 0.0015f, 0.025f + 0.06f * Mathf.PerlinNoise(mx * 1.3f, mz * 1.3f + 40f), Color.Lerp(deep, s_Foam, swamp ? 0.26f : 0.5f));
                }
            }
            foreach (int _ in Ripples(plan, 0.82f, 0.035f, 0.5f, 0.0605f)) yield return 1;
            foreach (int _ in Ripples(plan, 0.93f, 0.03f, 0.56f, 0.0605f)) yield return 1;
        }

        static bool OnBridge(MapPlan plan, float x, float z, float r = 0f)
        {
            foreach (var b in plan.Bridges) if (x > b.X0 - r && x < b.X1 + r && z > b.Z0 - r && z < b.Z1 + r) return true;
            return false;
        }

        /// <summary>기슭과 나란한 잔물결: 물인 정도가 level 인 등고선을 군데군데 끊어 그린다.</summary>
        IEnumerable<int> Ripples(MapPlan plan, float level, float wide, float whole, float y)
        {
            bool clear = Map.Layout == MapLayout.Resort || Map.Layout == MapLayout.Residential;
            var tone = Color.Lerp(WaterTone, s_Foam, Map.Layout == MapLayout.Marsh ? 0.18f : 0.34f);
            for (int x = WetPad; x < WetPad + WetSpan; x++)
            {
                if (x % 16 == 0) yield return x;
                for (int z = WetPad; z < WetPad + WetSpan; z++)
                {
                    int i = x * WetSize + z;
                    float a = m_Wet[i], b = m_Wet[i + 1], c = m_Wet[i + WetSize + 1], d = m_Wet[i + WetSize];
                    if (Mathf.Max(Mathf.Max(a, b), Mathf.Max(c, d)) < level - 0.12f || Mathf.Min(Mathf.Min(a, b), Mathf.Min(c, d)) > level + 0.12f) continue;
                    float x0 = m_WetX + x * WetStep, z0 = m_WetZ + z * WetStep, mx = x0 + WetStep * 0.5f, mz = z0 + WetStep * 0.5f;
                    if (Mathf.PerlinNoise(mx * 0.33f + level * 90f, mz * 0.33f + 20f) < 1f - whole || !plan.InWater(mx, mz, -0.1f) || OnBridge(plan, mx, mz)) continue;
                    a = Ragged(a, x0, z0); b = Ragged(b, x0, z0 + WetStep); c = Ragged(c, x0 + WetStep, z0 + WetStep); d = Ragged(d, x0 + WetStep, z0);
                    Vector3 e0 = default, e1 = default; int ends = 0;
                    void Edge(float u, float v, float ax, float az, float bx, float bz)
                    {
                        if (u <= level == v <= level) return;
                        float t = (level - u) / (v - u);
                        var p = new Vector3(Mathf.Lerp(ax, bx, t), y, Mathf.Lerp(az, bz, t));
                        if (ends++ == 0) e0 = p; else e1 = p;
                    }
                    Edge(a, b, x0, z0, x0, z0 + WetStep); Edge(b, c, x0, z0 + WetStep, x0 + WetStep, z0 + WetStep); Edge(c, d, x0 + WetStep, z0 + WetStep, x0 + WetStep, z0); Edge(d, a, x0 + WetStep, z0, x0, z0);
                    if (ends != 2 || (e1 - e0).sqrMagnitude < 0.0004f) continue;
                    // 수영장과 분수대의 물은 밝다
                    var col = clear && IsPool(plan, mx, mz) ? new Color(0.55f, 0.8f, 0.84f) : tone;
                    m_F.Line(e0, e1, wide * (0.7f + 0.7f * Mathf.PerlinNoise(mx * 1.7f, mz * 1.7f)), col);
                }
            }
        }

        // ── 놓기 ───────────────────────────────

        /// <summary>그 자리에서 가장 가까운 물이 어떤 물인지.</summary>
        Brine BrineOf(MapPlan plan, List<PlanRoad> waters, bool ice, Brine?[] known, float x, float z)
        {
            int at = 0; float best = float.MaxValue;
            for (int i = 0; i < waters.Count; i++)
            {
                var q = waters[i];
                float dx = Mathf.Max(0f, Mathf.Max(q.X0 - x, x - q.X1)), dz = Mathf.Max(0f, Mathf.Max(q.Z0 - z, z - q.Z1)), d = dx * dx + dz * dz;
                if (d < best) { best = d; at = i; if (d <= 0f) break; }
            }
            if (known[at].HasValue) return known[at].Value;
            var near = waters[at]; Brine kind;
            float w = near.X1 - near.X0, l = near.Z1 - near.Z0, cx = near.X0 + w * 0.5f, cz = near.Z0 + l * 0.5f;
            if (ice) kind = Snowy ? Brine.Ice : Brine.Rink;
            else if (plan.OpenSea) kind = near.Z1 < -HalfSize + 40f ? Brine.Sea : Brine.Basin;
            else if (IsPool(plan, cx, cz)) kind = Brine.Pool;
            else if (!IsNatural(plan, near)) kind = Brine.Basin;
            // 강은 5m 쯤 되는 토막을 이어 붙이고, 못은 2m 남짓한 켜를 쌓는다 (PlanKit.River, Lake)
            else if (Mathf.Min(w, l) > 3.5f && Mathf.Max(w, l) < 14f) kind = Brine.River;
            else kind = Map.Layout == MapLayout.Marsh ? Brine.Swamp : Brine.Lake;
            known[at] = kind;
            return kind;
        }

        /// <summary>기슭과 물 위에 눈금을 놓아 자리마다 하나씩 흩어 놓는다.</summary>
        IEnumerable<int> Strew(MapPlan plan, List<PlanRoad> waters, Bounds box, bool ice = false)
        {
            const float step = 1.4f;
            var known = new Brine?[waters.Count];
            int from = Mathf.CeilToInt(box.min.x / step), z0 = Mathf.CeilToInt(box.min.z / step);
            for (int i = from; i * step < box.max.x; i++)
            {
                if ((i - from) % 4 == 3) yield return i;
                for (int j = z0; j * step < box.max.z; j++)
                {
                    float x = i * step, z = j * step;
                    if (WetAt(x, z) < 0.04f || Mathf.Abs(x) > HalfSize - 0.5f || Mathf.Abs(z) > HalfSize - 0.5f) continue;
                    SeedBits(x, z, 23);
                    x += Bd(-0.6f, 0.6f); z += Bd(-0.6f, 0.6f);
                    float v = Ragged(WetAt(x, z), x, z);
                    if (v < 0.1f || OnBridge(plan, x, z, 0.35f) || plan.HitsItem(x, z, 0.35f)) continue;
                    var kind = BrineOf(plan, waters, ice, known, x, z);
                    var f = new Fr(new Vector3(x, 0f, z), Bd(0f, 360f));
                    if (kind == Brine.Ice || kind == Brine.Rink) { if (plan.OnIce(x, z, -0.3f)) OnFrozen(f, kind, v); else if (kind == Brine.Ice && v < 0.5f && YardFree(plan, x, z, 0.3f)) FrozenBank(f); continue; }
                    bool inside = plan.InWater(x, z, -0.25f);
                    if (kind == Brine.Pool || kind == Brine.Basin || kind == Brine.Sea) { if (!inside || v < 0.6f) continue; if (kind == Brine.Sea) OnSea(f, v); else OnStill(f, kind, v); continue; }
                    if (v < WetEdge) { if (v > 0.46f || YardFree(plan, x, z, 0.2f) && !plan.OnPath(x, z, 0.2f)) OnBank(f, kind, v); }
                    else if (inside) OnWater(plan, f, kind, v);
                }
            }
        }

        // ── 조각 ───────────────────────────────

        /// <summary>물 위에 번지는 동그라미. gap 만큼은 끊긴다.</summary>
        void WaterRing(Vector3 p, float r, float wide, Color c, float gap = 0f)
        {
            const int n = 11;
            float from = Bd(0f, 6.28f);
            int first = -1, count = Mathf.RoundToInt(n * (1f - gap));
            for (int i = 0; i <= count; i++)
            {
                float a = from + i * 6.2832f / n;
                var d = new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a));
                int k = m_F.Vert(p + d * (r - wide), Vector3.up, c, 0.1f);
                m_F.Vert(p + d * (r + wide), Vector3.up, c, 0.1f);
                if (i == 0) { first = k; continue; }
                m_F.Face(k - 2, k, k - 1); m_F.Face(k - 1, k, k + 1);
            }
        }

        /// <summary>한쪽이 갈라진 둥근 연잎.</summary>
        void LilyPad(Vector3 p, float r, Color c)
        {
            float from = Bd(0f, 6.28f);
            var n = (Vector3.up + new Vector3(Bd(-0.12f, 0.12f), 0f, Bd(-0.12f, 0.12f))).normalized;
            int mid = m_F.Vert(p, n, c * 1.25f, 0.2f);
            for (int i = 0; i <= 8; i++)
            {
                float a = from + i * 0.72f, k = r * Bd(0.92f, 1.06f);
                m_F.Vert(p + new Vector3(Mathf.Cos(a) * k, 0.006f, Mathf.Sin(a) * k), n, c * (i % 2 == 0 ? 0.92f : 0.78f), 0.2f);
                if (i > 0) m_F.Face(mid, mid + i + 1, mid + i);
            }
        }

        void LilyPads(Fr f, bool swamp)
        {
            int n = m_Bit.Next(3, 8);
            for (int k = 0; k < n; k++)
            {
                float r = Bd(0.13f, 0.34f);
                var p = f.W(Bd(-0.75f, 0.75f), 0.062f + k * 0.0025f, Bd(-0.75f, 0.75f));
                if (!Afloat(p, r)) continue;
                LilyPad(p, r, BdV(Color.Lerp(s_Lily, s_Duckweed, Bd(0f, swamp ? 0.7f : 0.3f)), 0.14f));
                if (r > 0.22f && BdC(0.3f))
                {
                    var c = BdC(0.5f) ? new Color(0.86f, 0.62f, 0.7f) : s_Stuffing;
                    for (int ring = 0; ring < 2; ring++)
                        for (int i = 0; i < 6; i++)
                        {
                            float a = i * 1.047f + ring * 0.5f; var d = new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a));
                            m_F.Blade(p + Vector3.up * 0.02f, p + d * (0.15f - ring * 0.05f) + Vector3.up * (0.06f + ring * 0.05f), new Vector3(-d.z, 0f, d.x) * 0.035f, c, c * (1f - ring * 0.08f));
                        }
                    m_F.Pebble(p + Vector3.up * 0.05f, 0.06f, 0f, s_Brass * 1.25f);
                }
                else if (swamp && r > 0.25f && BdC(0.16f)) Frog(new Fr(p, Bd(0f, 360f)));
            }
        }

        void Frog(Fr f)
        {
            var c = new Color(0.34f, 0.5f, 0.2f);
            Bs(f, 0f, 0.045f, 0f, 0.11f, 0.08f, 0.14f, c);
            foreach (float x in new[] { -0.035f, 0.035f }) { Bb(f, x, 0.09f, -0.045f, 0.03f, 0.03f, 0.03f, s_Bin); Bb(f, x * 1.9f, 0.02f, 0.04f, 0.03f, 0.03f, 0.1f, c * 0.8f, x * 600f); }
        }

        /// <summary>물 위의 납작한 잎 하나.</summary>
        void FloatLeaf(Vector3 p, float len, Color c)
        {
            float a = Bd(0f, 6.28f);
            Vector3 d = new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a)) * len, s = new Vector3(-d.z, 0f, d.x) * 0.5f;
            int i = m_F.Vert(p - d, Vector3.up, c * 0.8f, 0.2f);
            m_F.Vert(p + s, Vector3.up, c, 0.2f); m_F.Vert(p + d, Vector3.up, c, 0.2f); m_F.Vert(p - s, Vector3.up, c * 0.9f, 0.2f);
            m_F.Face(i, i + 1, i + 2); m_F.Face(i, i + 2, i + 3);
        }

        void FloatLeaves(Fr f, int n, float spread, Color[] cols) { for (; n > 0; n--) { var p = f.W(Bd(-spread, spread), 0.0625f + n % 5 * 0.0015f, Bd(-spread, spread)); if (Afloat(p, 0.1f)) FloatLeaf(p, Bd(0.06f, 0.12f), BdV(BdP(cols), 0.15f)); } }

        /// <summary>부러지고 기운 말뚝과 그 둘레의 물결. 가늘고 무릎 높이라 엄폐물로 보이지 않는다.</summary>
        void Stakes(Fr f, bool wet)
        {
            int n = m_Bit.Next(2, 5);
            var wood = BdV(s_WetWood * 1.5f, 0.12f);
            for (int k = 0; k < n; k++)
            {
                float h = Bd(0.22f, 0.7f), x = (k - (n - 1) * 0.5f) * Bd(0.45f, 0.65f), z = Bd(-0.1f, 0.1f), tilt = Bd(-16f, 16f);
                Bc(f, x, h * 0.5f, z, h, 0.06f, 0.05f, wood, EndGrain * 0.75f, 6, tilt, 0f, Bd(-14f, 14f));
                Bc(f, x, 0.07f, z, 0.12f, 0.066f, 0.064f, s_Wrack * 0.8f, null, 6);
                if (wet) WaterRing(f.W(x, 0.0635f, z), Bd(0.14f, 0.2f), 0.014f, Color.Lerp(WaterTone, s_Foam, 0.35f), 0.25f);
            }
            // 걸쳐 남은 가로대나 밧줄
            if (n > 2 && BdC(0.5f)) Bb(f, 0.1f, Bd(0.14f, 0.26f), 0.06f, 1.1f, 0.05f, 0.03f, wood * 0.85f, 0f, 0f, Bd(-14f, 14f));
        }

        /// <summary>물에 떠밀려 온 나뭇가지와 널조각.</summary>
        void Driftwood(Fr f, float y)
        {
            var c = BdC(0.5f) ? BdV(new Color(0.5f, 0.46f, 0.4f), 0.1f) : BdV(s_WetWood * 1.6f, 0.1f);
            if (BdC(0.4f)) { for (int k = m_Bit.Next(1, 4); k > 0; k--) Bb(f, Bd(-0.25f, 0.25f), y + k * 0.012f, Bd(-0.3f, 0.3f), Bd(0.5f, 1.1f), 0.03f, 0.13f, BdV(c, 0.15f), Bd(-40f, 40f)); return; }
            float l = Bd(0.45f, 0.95f), bend = Bd(-0.18f, 0.18f);
            m_F.Twig(f.W(-l, y, 0f), f.W(0f, y + 0.03f, bend), 0.075f, 0.06f, c * 0.8f, c); m_F.Twig(f.W(0f, y + 0.03f, bend), f.W(l, y, bend * 0.3f), 0.06f, 0.03f, c, c * 1.1f);
            for (int k = m_Bit.Next(1, 4); k > 0; k--) { float t = Bd(-0.6f, 0.6f) * l, s = k % 2 == 0 ? 1f : -1f; m_F.Twig(f.W(t, y + 0.03f, bend * 0.6f), f.W(t + 0.22f, y + Bd(0.05f, 0.18f), bend * 0.6f + s * Bd(0.2f, 0.4f)), 0.022f, 0.008f, c, c * 1.15f); }
        }

        /// <summary>물에 뜨거나 기슭에 밀려 온 인형. 머리카락이 물결에 풀어졌다.</summary>
        void DrownedDoll(Fr f, float y, bool afloat)
        {
            Color dress = BdP(s_Cloths) * 0.82f, hair = BdP(s_Hair) * 0.85f, skin = s_Skin * 0.93f;
            for (int k = 0; k < 7; k++) { float a = -1.57f + (k - 3) * 0.42f; var d = f.R * new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a)); var q = f.W(0f, y + 0.008f, -0.34f); m_F.Blade(q, q + d * Bd(0.24f, 0.4f), new Vector3(-d.z, 0f, d.x) * 0.05f, hair, hair * 0.8f); }
            Bc(f, 0f, y + 0.03f, 0f, 0.4f, 0.17f, 0.075f, dress, null, 8, 90f); Bs(f, 0f, y + 0.045f, -0.31f, 0.24f, 0.18f, 0.25f, skin); Bs(f, 0f, y + 0.035f, -0.36f, 0.27f, 0.15f, 0.22f, hair);
            foreach (float x in new[] { -0.045f, 0.045f }) Bb(f, x, y + 0.133f, -0.29f, 0.026f, 0.012f, 0.036f, s_Bin);
            foreach (float x in new[] { -1f, 1f }) { if (x > 0f || BdC(0.7f)) Bc(f, x * 0.2f, y + 0.02f, -0.12f, 0.26f, 0.03f, 0.028f, skin, null, 5, 90f, x * Bd(50f, 105f)); Bc(f, x * 0.07f, y + 0.02f, 0.28f, 0.28f, 0.036f, 0.032f, skin, null, 5, 90f, x * Bd(0f, 22f)); }
            if (afloat) WaterRing(f.W(0f, 0.0615f, -0.05f), 0.62f, 0.02f, Color.Lerp(WaterTone, s_Foam, 0.35f), 0.4f);
        }

        void PebbleBed(Fr f, int n, float spread, float size, Color c, float y = 0.061f) { for (; n > 0; n--) m_F.Pebble(f.W(Bd(-spread, spread), y, Bd(-spread, spread)), size * Bd(0.45f, 1.5f), Bd(0f, 6.28f), BdV(c, 0.2f)); }

        /// <summary>물이 밀어다 놓은 부스러기 줄: 마른 잎, 잔가지, 물풀.</summary>
        void Flotsam(Fr f, Color[] cols)
        {
            for (int k = m_Bit.Next(8, 14); k > 0; k--)
            {
                var p = f.W(Bd(-0.9f, 0.9f), 0.0625f, Bd(-0.16f, 0.16f));
                if (k % 3 == 0) { float a = Bd(0f, 6.28f); var d = new Vector3(Mathf.Cos(a), 0.05f, Mathf.Sin(a)) * Bd(0.1f, 0.2f); m_F.Twig(p - d, p + d, 0.01f, 0.006f, s_WetWood, s_WetWood * 1.5f); }
                else FloatLeaf(p, Bd(0.05f, 0.1f), BdV(k % 3 == 1 ? s_Wrack : BdP(cols) * 0.75f, 0.2f));
            }
        }

        // ── 기슭 (늪·강·호수) ───────────────────────

        static readonly Color s_RiverStone = new Color(0.5f, 0.5f, 0.47f);

        void OnBank(Fr f, Brine kind, float v)
        {
            int roll = m_Bit.Next(100);
            var cols = LayoutAt(f.P) == MapLayout.Woods || kind == Brine.Swamp ? s_WoodLeaves : s_TownLeaves;
            bool swamp = Map.Layout == MapLayout.Marsh;
            if (v < 0.3f)
            {
                // 마른 쪽: 풀이 드리우고 조약돌이 드문드문
                if (roll < 30) Tussock(f.P + Vector3.up * 0.05f, m_Bit.Next(7, 12), Bd(0.25f, 0.55f), m_Look.Grass * 0.55f, Color.Lerp(m_Look.Grass * 1.5f, s_Hay, Bd(0.1f, 0.6f)));
                else if (roll < (kind == Brine.River ? 62 : 46)) PebbleBed(f, m_Bit.Next(4, 9), 0.6f, 0.11f, s_RiverStone);
                else if (roll < 49) MudPrints(f);
                else if (roll < 58) Driftwood(f, 0.08f);
                return;
            }
            if (v < 0.48f)
            {
                // 젖은 띠: 돌은 젖어 짙고, 물이 두고 간 것이 쌓인다
                if (roll < (kind == Brine.River ? 46 : swamp ? 16 : 32)) PebbleBed(f, m_Bit.Next(5, 11), 0.55f, 0.13f, s_RiverStone * 0.72f);
                else if (roll < 62) Flotsam(f, cols);
                else if (roll < 68) Driftwood(f, 0.085f);
                else if (roll < 74) MudPrints(f);
                else if (roll < 77) DollLimb(new Fr(f.W(0f, 0.059f, 0f), Bd(0f, 360f)));
                else if (roll < 79) DollHead(new Fr(f.W(0f, 0.03f, 0f), Bd(0f, 360f)));
                else if (roll < 80) Shoes(new Fr(f.W(0f, 0.05f, 0f), Bd(0f, 360f)));
                else if (roll < 82) Bottle(new Fr(f.W(0f, 0.045f, 0f), Bd(0f, 360f)), true);
                else if (roll < 84 && swamp) Basket(new Fr(f.W(0f, 0.03f, 0f), 0f), s_Wrack);
                return;
            }
            // 물과 맞닿은 금
            if (roll < 22) PebbleBed(f, m_Bit.Next(4, 9), 0.5f, 0.16f, s_RiverStone * 0.58f, 0.059f);
            else if (roll < 33) Stakes(f, false);
            else if (roll < 42) Driftwood(f, 0.075f);
            else if (roll < 60) Tussock(f.P + Vector3.up * 0.04f, m_Bit.Next(5, 9), Bd(0.3f, 0.6f), s_Wrack, Color.Lerp(s_Lily, s_Hay, Bd(0.2f, 0.9f)));
            else if (roll < 63) DrownedDoll(f, 0.06f, false);
            else if (roll < 65) { Fluff(new Fr(f.W(0f, 0.059f, 0f), 0f)); DollLimb(new Fr(f.W(0.2f, 0.05f, 0.1f), Bd(0f, 360f))); }
        }

        /// <summary>진흙에 찍힌 새 발자국이나 신발 자국.</summary>
        void MudPrints(Fr f)
        {
            var c = Color.Lerp(m_Look.Dirt, m_Look.Grass, 0.3f) * 0.5f;
            bool bird = BdC(0.7f);
            for (int k = 0; k < 5; k++)
            {
                var p = new Fr(f.W((k % 2 - 0.5f) * (bird ? 0.1f : 0.22f), 0.0635f, k * (bird ? 0.17f : 0.36f) - 0.7f), f.R.eulerAngles.y + Bd(-12f, 12f));
                if (bird) { foreach (float a in new[] { -32f, 0f, 32f }) { var d = p.R * Quaternion.Euler(0f, a, 0f) * Vector3.forward; m_F.Line(p.P, p.P + d * 0.08f, 0.016f, c); } }
                else { m_F.Line(p.W(0f, 0f, -0.03f), p.W(0f, 0f, 0.13f), 0.09f, c); m_F.Line(p.W(0f, 0f, -0.13f), p.W(0f, 0f, -0.06f), 0.07f, c); }
            }
        }

        // ── 물 위 (늪·강·호수) ──────────────────────

        void OnWater(MapPlan plan, Fr f, Brine kind, float v)
        {
            int roll = m_Bit.Next(1000);
            bool near = v < 0.93f;
            var cols = LayoutAt(f.P) == MapLayout.Woods || Map.Layout == MapLayout.Marsh ? s_WoodLeaves : s_TownLeaves;
            if (kind == Brine.River)
            {
                // 흐르는 물: 물살을 따라 긴 줄과 떠내려가는 것
                bool alongX = FlowsX(plan, f.P);
                var g = new Fr(f.P, (alongX ? 90f : 0f) + Bd(-5f, 5f));
                if (roll < 420) for (int k = m_Bit.Next(1, 4); k > 0; k--) { float s = Bd(-0.7f, 0.7f), u = Bd(-0.5f, 0.5f), l = Bd(0.35f, 1.1f); Vector3 a = g.W(u, 0.0625f, s - l), b = g.W(u + Bd(-0.06f, 0.06f), 0.0625f, s + l); if (Floats(plan, a) && Floats(plan, b)) m_F.Line(a, b, Bd(0.02f, 0.05f), Color.Lerp(WaterTone, s_Foam, Bd(0.15f, 0.45f))); }
                else if (roll < 560) FloatLeaves(f, m_Bit.Next(2, 6), 0.7f, cols);
                else if (roll < 600) Driftwood(g, 0.05f);
                else if (near && roll < 660) { float s = Bd(0.3f, 0.55f); var c = s_RiverStone * Bd(0.55f, 0.75f); Bl(f.W(0f, 0.06f, 0f), new Vector3(s * 1.25f, s * 0.55f, s), f.R, c, m_Bit.Next(999), 0.16f); m_F.Line(g.W(-s * 0.7f, 0.0635f, -0.1f), g.W(-s * 0.5f, 0.0635f, 0.75f), 0.04f, s_Foam * 0.8f); m_F.Line(g.W(s * 0.7f, 0.0635f, -0.1f), g.W(s * 0.5f, 0.0635f, 0.75f), 0.04f, s_Foam * 0.8f); WaterRing(f.W(0f, 0.0625f, 0f), s * 0.72f, 0.025f, Color.Lerp(WaterTone, s_Foam, 0.55f), 0.2f); }
                else if (near && roll < 690) Stakes(g, true);
                else if (roll < 694) DrownedDoll(g, 0.045f, true);
                return;
            }
            bool swamp = kind == Brine.Swamp;
            if (near)
            {
                if (roll < (swamp ? 190 : 130)) LilyPads(f, swamp);
                else if (roll < (swamp ? 360 : 190)) Scum(f);
                else if (roll < 460) FloatLeaves(f, m_Bit.Next(2, 7), 0.7f, cols);
                else if (roll < 510) Stakes(f, true);
                else if (roll < 545) Driftwood(f, 0.05f);
                else if (roll < 555) DrownedDoll(f, 0.045f, true);
                else if (roll < 565) { var p = new Fr(f.W(0f, 0.03f, 0f), Bd(0f, 360f)); Bottle(p, true); WaterRing(p.W(0f, 0.029f, 0.03f), 0.2f, 0.012f, Color.Lerp(WaterTone, s_Foam, 0.3f), 0.3f); }
                return;
            }
            // 기슭에서 먼 물: 드문드문
            if (roll < (swamp ? 60 : 26)) LilyPads(f, swamp);
            else if (roll < (swamp ? 120 : 34)) Scum(f);
            else if (roll < 190) FloatLeaves(f, m_Bit.Next(1, 4), 0.6f, cols);
            else if (roll < 215) { var c = Color.Lerp(WaterTone, s_Foam, 0.28f); float r = Bd(0.16f, 0.5f); WaterRing(f.W(0f, 0.0625f, 0f), r, 0.014f, c); WaterRing(f.W(0f, 0.0625f, 0f), r * 0.5f, 0.01f, c * 1.1f); }
            else if (roll < 223) Driftwood(f, 0.045f);
            else if (roll < 225) DrownedDoll(f, 0.045f, true);
        }

        static bool Floats(MapPlan plan, Vector3 p) => plan.InWater(p.x, p.z, -0.15f) && !OnBridge(plan, p.x, p.z);

        /// <summary>강이 동서로 흐르는지: 그쪽으로 물이 더 멀리 이어진다.</summary>
        static bool FlowsX(MapPlan plan, Vector3 p)
        {
            int n = 0;
            for (float k = 6f; k < 25f; k += 6f) foreach (float s in new[] { -k, k }) { if (plan.InWater(p.x + s, p.z, 1f)) n++; if (plan.InWater(p.x, p.z + s, 1f)) n--; }
            return n >= 0;
        }

        /// <summary>개구리밥이 모여 뜬 자리.</summary>
        void Scum(Fr f)
        {
            float r = Bd(0.4f, 0.85f);
            if (!Afloat(f.P, r)) r = 0.3f;
            var c = BdV(s_Duckweed, 0.14f);
            var tone = WaterTone;
            m_F.Soft(f.W(0f, 0.0595f, 0f), r, r * Bd(0.5f, 0.85f), f.R.eulerAngles.y, 9, 0f, Color.Lerp(c, tone, 0.3f), p => Color.Lerp(tone, c, 0.2f), 0.25f, m_Bit, default, 0f);
            for (int k = m_Bit.Next(7, 14); k > 0; k--) { var p = f.W(Bd(-r, r) * 0.95f, 0.0625f, Bd(-r, r) * 0.7f); if (Afloat(p, 0.06f)) FloatLeaf(p, Bd(0.03f, 0.065f), BdV(c * 1.25f, 0.2f)); }
        }

        // ── 바다 ───────────────────────────────

        void OnSea(Fr f, float v)
        {
            int roll = m_Bit.Next(1000);
            bool near = v < 0.97f;
            var foam = Color.Lerp(WaterTone, s_Foam, 0.5f);
            if (near)
            {
                // 부두 밑에 몰린 거품과 쓰레기
                if (roll < 210) for (int k = m_Bit.Next(3, 7); k > 0; k--) { var p = f.W(Bd(-0.5f, 0.5f), 0.0635f, Bd(-0.4f, 0.4f)); WaterRing(p, Bd(0.05f, 0.15f), 0.016f, foam, 0.2f); }
                else if (roll < 320) Weeds(f);
                else if (roll < 400) Driftwood(f, 0.05f);
                else if (roll < 450) NetFloats(f);
                else if (roll < 485) { Bb(f, 0f, 0.07f, 0f, 0.62f, 0.34f, 0.46f, BdV(s_Oak * 1.3f, 0.12f), 0f, Bd(-12f, 12f), Bd(-16f, 16f)); foreach (float x in new[] { -0.2f, 0.2f }) Bb(f, x, 0.075f, 0f, 0.07f, 0.355f, 0.475f, s_Oak * 0.9f, 0f, 0f, 6f); WaterRing(f.W(0f, 0.0625f, 0f), 0.46f, 0.025f, foam, 0.2f); }
                else if (roll < 515) Barrel(f);
                else if (roll < 560) { Bottle(new Fr(f.W(0f, 0.03f, 0f), Bd(0f, 360f)), true); Bottle(new Fr(f.W(0.3f, 0.03f, 0.15f), Bd(0f, 360f)), true); }
                else if (roll < 575) DrownedDoll(f, 0.045f, true);
                else if (roll < 590) { DollLimb(new Fr(f.W(0f, 0.03f, 0f), 0f)); DollLimb(new Fr(f.W(0.3f, 0.03f, 0.2f), 70f)); Fluff(new Fr(f.W(-0.3f, 0.045f, 0f), 0f)); }
                else if (roll < 640) OilSheen(f);
                return;
            }
            if (roll < 60) { for (int k = m_Bit.Next(2, 5); k > 0; k--) { var g = new Fr(f.W(Bd(-1f, 1f), 0.0625f, Bd(-0.6f, 0.6f)), Bd(-12f, 12f)); float l = Bd(0.3f, 0.9f); m_F.Line(g.W(-l, 0f, 0f), g.W(l, 0f, 0f), Bd(0.025f, 0.06f), Color.Lerp(WaterTone, s_Foam, Bd(0.2f, 0.45f))); } }
            else if (roll < 74) Buoy(f);
            else if (roll < 84) OilSheen(f);
            else if (roll < 96) Driftwood(f, 0.045f);
            else if (roll < 108) Weeds(f);
            else if (roll < 112) Barrel(f);
            else if (roll < 115) DrownedDoll(f, 0.045f, true);
        }

        void Weeds(Fr f)
        {
            for (int k = m_Bit.Next(6, 11); k > 0; k--) { float a = Bd(-0.5f, 0.5f) + (k % 2) * 3.14f; var d = f.R * new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a)); var p = f.W(Bd(-0.12f, 0.12f), 0.062f + k * 0.001f, Bd(-0.12f, 0.12f)); m_F.Blade(p, p + d * Bd(0.25f, 0.6f), new Vector3(-d.z, 0f, d.x) * 0.045f, s_Wrack, BdV(s_Wrack * 1.5f, 0.15f)); }
        }

        void NetFloats(Fr f)
        {
            var c = BdC(0.5f) ? new Color(0.76f, 0.4f, 0.16f) : s_Stuffing;
            Vector3 last = default;
            for (int k = 0; k < 6; k++)
            {
                float x = k * 0.36f - 0.9f, z = Mathf.Sin(k * 1.1f) * 0.22f;
                var p = f.W(x, 0.0635f, z);
                if (!Map.Plan.InWater(p.x, p.z, -0.1f)) { last = default; continue; }
                Bs(f, x, 0.065f, z, 0.15f, 0.11f, 0.11f, k % 3 == 2 ? c * 0.75f : c);
                if (last != default) m_F.Line(last, p, 0.022f, s_Straw * 0.55f);
                last = p;
            }
        }

        void Barrel(Fr f)
        {
            var c = BdC(0.5f) ? s_RustTone : BdP(s_Cloths);
            Bc(f, 0f, 0.05f, 0f, 0.86f, 0.28f, 0.28f, c, c * 0.7f, 11, 90f, 0f, Bd(-4f, 4f)); foreach (float z in new[] { -0.2f, 0.2f }) Bc(f, 0f, 0.05f, z, 0.05f, 0.295f, 0.295f, c * 0.75f, null, 11, 90f);
            WaterRing(f.W(0f, 0.0625f, 0f), 0.58f, 0.025f, Color.Lerp(WaterTone, s_Foam, 0.45f), 0.3f);
        }

        void Buoy(Fr f)
        {
            var c = BdC(0.6f) ? new Color(0.78f, 0.34f, 0.14f) : new Color(0.72f, 0.2f, 0.18f);
            float a = Bd(-9f, 9f), b = Bd(-9f, 9f);
            Bs(f, 0f, 0.12f, 0f, 0.56f, 0.42f, 0.56f, c); Bc(f, 0f, 0.36f, 0f, 0.2f, 0.13f, 0.07f, s_Stuffing, null, 8, a, 0f, b); Bc(f, 0f, 0.5f, 0f, 0.14f, 0.02f, 0.02f, s_Bin, null, 5, a, 0f, b);
            WaterRing(f.W(0f, 0.0625f, 0f), 0.38f, 0.03f, Color.Lerp(WaterTone, s_Foam, 0.5f), 0.15f); WaterRing(f.W(0f, 0.0625f, 0f), 0.62f, 0.015f, Color.Lerp(WaterTone, s_Foam, 0.3f), 0.45f);
        }

        /// <summary>물에 뜬 기름: 보라와 풀빛이 번갈아 비친다.</summary>
        void OilSheen(Fr f)
        {
            float r = Bd(0.5f, 1.1f); var tone = WaterTone;
            m_F.Soft(f.W(0f, 0.0585f, 0f), r, r * 0.6f, f.R.eulerAngles.y, 11, 0f, new Color(0.2f, 0.2f, 0.3f), p => tone, 0f, m_Bit, default, 0f);
            m_F.Soft(f.W(0.1f, 0.0602f, 0f), r * 0.55f, r * 0.3f, f.R.eulerAngles.y, 9, 0f, new Color(0.3f, 0.32f, 0.24f), p => new Color(0.24f, 0.2f, 0.32f), 0f, m_Bit, default, 0f);
        }

        /// <summary>부두 벽에 매단 헌 바퀴와 벽에 낀 물때.</summary>
        void Fenders(MapPlan plan, PlanRoad q, int cell)
        {
            for (int e = 0; e < 4; e++)
            {
                bool alongX = e < 2;
                float side = e % 2 == 0 ? -1f : 1f, line = e == 0 ? q.Z0 : e == 1 ? q.Z1 : e == 2 ? q.X0 : q.X1, from = alongX ? q.X0 : q.Z0, to = alongX ? q.X1 : q.Z1;
                for (float s = Mathf.Ceil(from / 2f) * 2f + 1f; s < to - 0.5f; s += 2f)
                {
                    var p = On(alongX, s, line - side * 0.5f, 0f);
                    if (PropKit.CellAt(p) != cell) continue;
                    var o = On(alongX, s, line + side * 0.4f, 0f);
                    if (Mathf.Abs(o.x) > HalfSize || Mathf.Abs(o.z) > HalfSize || plan.InWater(o.x, o.z, 0f) || OnBridge(plan, p.x, p.z)) continue;
                    SeedBits(p.x, p.z, 29);
                    // 앞(-z)이 물 쪽
                    var f = new Fr(p, alongX ? (side > 0f ? 0f : 180f) : side > 0f ? 90f : 270f);
                    Bb(f, 0f, 0.1f, 0.059f, 2f, Bd(0.07f, 0.13f), 0.03f, BdV(s_Wrack, 0.2f));
                    for (int k = m_Bit.Next(1, 4); k > 0; k--) Bb(f, Bd(-0.9f, 0.9f), 0.17f, 0.06f, Bd(0.06f, 0.2f), Bd(0.06f, 0.2f), 0.026f, BdV(s_Wrack * 1.25f, 0.2f));
                    if (!BdC(0.3f)) continue;
                    Bc(f, 0f, 0.16f, -0.03f, 0.17f, 0.3f, 0.3f, Rubber * 1.6f, Rubber * 1.2f, 12, -90f); Bc(f, 0f, 0.16f, -0.122f, 0.012f, 0.15f, 0.15f, s_Bin * 0.5f, null, 9, -90f);
                    foreach (float x in new[] { -0.12f, 0.12f }) Bb(f, x, 0.43f, 0.03f, 0.03f, 0.16f, 0.06f, s_Straw * 0.7f, 0f, 0f, x * 100f);
                }
            }
        }

        // ── 수영장과 저수조 ─────────────────────────

        void OnStill(Fr f, Brine kind, float v)
        {
            int roll = m_Bit.Next(1000);
            bool pool = kind == Brine.Pool;
            var light = pool ? new Color(0.55f, 0.8f, 0.84f) : Color.Lerp(WaterTone, s_Foam, 0.25f);
            if (roll < (pool ? 230 : 130))
            {
                // 일렁이는 빛줄
                var p = f.W(0f, 0.0625f, 0f); float a = Bd(0f, 6.28f);
                for (int k = m_Bit.Next(3, 6); k > 0; k--) { var q = p + new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a)) * Bd(0.16f, 0.3f); if (Floats(Map.Plan, q)) m_F.Line(p, q, Bd(0.014f, 0.03f), light); p = q; a += Bd(-1.2f, 1.2f); }
            }
            else if (roll < (pool ? 440 : 330)) FloatLeaves(f, m_Bit.Next(2, 7), 0.6f, s_TownLeaves);
            else if (!pool && roll < 420) Scum(f);
            else if (!pool && roll < 450) Driftwood(f, 0.045f);
            else if (pool && roll < 447) SwimRing(f);
            else if (pool && roll < 452) { var c = BdP(s_Petals); Bs(f, 0f, 0.15f, 0f, 0.34f, 0.34f, 0.34f, c); Bb(f, 0f, 0.15f, 0f, 0.345f, 0.07f, 0.13f, s_Stuffing, 20f, 15f); WaterRing(f.W(0f, 0.0635f, 0f), 0.26f, 0.014f, light, 0.3f); }
            else if (pool && roll < 458) Duck(f);
            else if (pool && roll < 463) { var c = BdP(s_Cloths); for (int k = -2; k < 3; k++) Bb(f, k * 0.13f, 0.075f, 0f, 0.12f, 0.06f, 1.5f, k % 2 == 0 ? c : s_Stuffing); Bb(f, 0f, 0.13f, 0.62f, 0.62f, 0.08f, 0.24f, c * 0.85f); }
            else if (roll < (pool ? 466 : 456)) DrownedDoll(f, 0.05f, true);
        }

        void SwimRing(Fr f)
        {
            var c = BdP(s_Petals);
            for (int k = 0; k < 10; k++) { float a = k * 0.628f; Bb(f, Mathf.Cos(a) * 0.32f, 0.1f, Mathf.Sin(a) * 0.32f, 0.16f, 0.13f, 0.215f, k % 2 == 0 ? c : s_Stuffing, -a * Mathf.Rad2Deg); }
            if (BdC(0.4f)) SitDoll(new Fr(f.W(0f, 0.04f, 0f), Bd(0f, 360f)), 1.5f);
        }

        void Duck(Fr f)
        {
            var c = new Color(0.86f, 0.7f, 0.2f);
            Bs(f, 0f, 0.1f, 0f, 0.16f, 0.13f, 0.22f, c); Bs(f, 0f, 0.2f, -0.07f, 0.11f, 0.11f, 0.11f, c); Bb(f, 0f, 0.19f, -0.135f, 0.05f, 0.02f, 0.05f, new Color(0.8f, 0.4f, 0.14f)); foreach (float x in new[] { -0.035f, 0.035f }) Bb(f, x, 0.22f, -0.115f, 0.016f, 0.02f, 0.012f, s_Bin);
        }

        // ── 얼음 ───────────────────────────────

        void OnFrozen(Fr f, Brine kind, float v)
        {
            int roll = m_Bit.Next(1000);
            var pale = new Color(0.76f, 0.86f, 0.92f); var dark = new Color(0.3f, 0.44f, 0.54f);
            if (kind == Brine.Rink)
            {
                // 스케이트장: 날이 지난 둥근 자국
                if (roll < 330) { float a = Bd(0f, 6.28f), turn = Bd(-0.35f, 0.35f); var p = f.W(0f, 0.0355f, 0f); for (int k = 0; k < 6; k++) { var q = p + new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a)) * 0.34f; if (!Map.Plan.OnIce(q.x, q.z, -0.2f)) break; m_F.Line(p, q, 0.018f, pale); p = q; a += turn; } }
                else if (roll < 400) for (int k = m_Bit.Next(2, 5); k > 0; k--) FloatLeaf(f.W(Bd(-0.6f, 0.6f), 0.037f, Bd(-0.6f, 0.6f)), Bd(0.06f, 0.11f), BdV(BdP(s_TownLeaves), 0.15f));
                else if (roll < 412) SitDoll(new Fr(f.W(0f, 0.025f, 0f), Bd(0f, 360f)), Bd(1.3f, 1.7f));
                else if (roll < 420) Shoes(new Fr(f.W(0f, 0.025f, 0f), Bd(0f, 360f)));
                return;
            }
            if (v < 0.72f)
            {
                // 기슭에 밀려 올라온 얼음장
                if (roll < 340) for (int k = m_Bit.Next(2, 5); k > 0; k--) { float s = Bd(0.25f, 0.6f); Bb(f, Bd(-0.6f, 0.6f), 0.06f, Bd(-0.4f, 0.4f), s, 0.06f, s * Bd(0.6f, 1f), Color.Lerp(pale, dark, Bd(0f, 0.5f)), Bd(0f, 180f), Bd(-28f, 28f), Bd(-22f, 22f)); }
                else if (roll < 480) Stalks(new Fr(f.W(0f, 0.02f, 0f), 0f), m_Bit.Next(4, 9), 0.4f, 0.65f);
                else if (roll < 530) Stakes(f, false);
                else if (roll < 560) Driftwood(f, 0.06f);
                return;
            }
            if (roll < 150)
            {
                // 별처럼 갈라진 금과 눌린 자국
                int n = m_Bit.Next(5, 8);
                for (int k = 0; k < n; k++) { float a = (k + Bd(-0.3f, 0.3f)) * 6.28f / n; var p = f.W(0f, 0.0375f, 0f); for (int i = 0; i < 2; i++) { var q = p + new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a)) * Bd(0.25f, 0.7f); m_F.Line(p, q, i == 0 ? 0.028f : 0.014f, pale); p = q; a += Bd(-0.5f, 0.5f); } }
            }
            else if (roll < 300)
            {
                // 얼음 속에 갇힌 공기 방울
                for (int k = m_Bit.Next(5, 11); k > 0; k--) { float s = Bd(0.02f, 0.07f); m_F.Pebble(f.W(Bd(-0.6f, 0.6f), 0.0335f, Bd(-0.6f, 0.6f)), s * 1.4f, Bd(0f, 6.28f), pale); }
            }
            else if (roll < 380) { float r = Bd(0.6f, 1.3f); m_F.Soft(f.W(0f, 0.0345f, 0f), r, r * 0.6f, f.R.eulerAngles.y, 11, 0f, dark, p => new Color(0.5f, 0.64f, 0.72f), 0f, m_Bit, default, 0f); }
            else if (roll < 430) for (int k = m_Bit.Next(1, 4); k > 0; k--) FloatLeaf(f.W(Bd(-0.5f, 0.5f), 0.0385f, Bd(-0.5f, 0.5f)), Bd(0.06f, 0.11f), BdP(s_WoodLeaves));
            else if (roll < 437)
            {
                // 얼음에 반쯤 갇힌 인형
                float r = 0.75f; m_F.Soft(f.W(0f, 0.0345f, 0f), r, r, 0f, 11, 0f, dark * 0.8f, p => new Color(0.5f, 0.64f, 0.72f), 0f, m_Bit, default, 0f);
                DrownedDoll(f, 0.005f, false);
            }
            else if (roll < 441) { DollLimb(new Fr(f.W(0f, 0.01f, 0f), 0f)); DollHead(new Fr(f.W(0.35f, -0.03f, 0.1f), Bd(0f, 360f))); }
        }

        /// <summary>눈 덮인 기슭: 눈 위로 나온 마른 갈대.</summary>
        void FrozenBank(Fr f) { if (BdC(0.42f)) Stalks(f, m_Bit.Next(4, 9), 0.45f, Bd(0.5f, 0.9f)); }

        /// <summary>낚시 구멍: 살얼음 테두리와 퍼낸 얼음 부스러기, 깃발 달린 얼레.</summary>
        void FishingHole(MapPlan plan, PlanRoad q, float x, float z)
        {
            SeedBits(x, z, 31);
            float r = Mathf.Min(q.X1 - q.X0, q.Z1 - q.Z0) * 0.5f;
            var pale = new Color(0.74f, 0.84f, 0.9f);
            foreach (float s in new[] { -1f, 1f }) { m_F.Line(new Vector3(q.X0 - 0.1f, 0.0565f, z + s * r), new Vector3(q.X1 + 0.1f, 0.0565f, z + s * r), 0.22f, pale); m_F.Line(new Vector3(x + s * r, 0.0575f, q.Z0 - 0.1f), new Vector3(x + s * r, 0.0575f, q.Z1 + 0.1f), 0.22f, pale * 0.96f); }
            for (int k = 0; k < 30; k++) { float a = Bd(0f, 6.28f), d = r * Bd(1.15f, 1.9f); m_F.Pebble(new Vector3(x + Mathf.Cos(a) * d, 0.03f, z + Mathf.Sin(a) * d), Bd(0.06f, 0.18f), a, pale * Bd(0.85f, 1.05f)); }
            for (int k = 0; k < 4; k++) FloatLeaf(new Vector3(x + Bd(-0.6f, 0.6f) * r, 0.0535f, z + Bd(-0.6f, 0.6f) * r), Bd(0.08f, 0.16f), pale);
            float yaw = Bd(0f, 360f);
            var f = new Fr(new Vector3(x, 0.03f, z) + Quaternion.Euler(0f, yaw, 0f) * Vector3.forward * (r * 1.5f), yaw);
            if (plan.HitsItem(f.P.x, f.P.z, 0.2f)) return;
            Bb(f, 0f, 0.03f, 0f, 0.5f, 0.04f, 0.06f, s_Oak); Bb(f, 0f, 0.22f, 0f, 0.03f, 0.4f, 0.03f, s_Oak * 1.2f); Bb(f, 0.1f, 0.38f, 0f, 0.18f, 0.11f, 0.01f, new Color(0.74f, 0.26f, 0.16f)); Bc(f, 0f, 0.14f, 0f, 0.05f, 0.06f, 0.06f, s_Bin, null, 8, 90f);
            m_F.Line(f.W(0f, 0.03f, 0f), new Vector3(x, 0.0565f, z), 0.01f, s_Bin);
        }
    }
}
