using System.Collections.Generic;
using Dollcov.Core.Progress;
using UnityEngine;

namespace Dollcov.Game
{
    /// <summary>
    /// 고정 지도의 길 꾸미기: 인도와 연석, 차선, 횡단보도와 정지선, 맨홀·빗물받이·금 간 자국, 흙길 바퀴 자국, 풀이 파고든 길섶, 물가.
    /// 모두 겉모습뿐이라 충돌도 길찾기도 바뀌지 않는다. 자기 난수를 따로 써서 다른 소품 자리도 건드리지 않는다.
    /// </summary>
    public partial class RaidWorld
    {
        /// <summary>인도 폭과 윗면 높이. 충돌은 없으므로 발이 묻혀 보이지 않게 아주 낮게 둔다.</summary>
        const float WalkWidth = 2f, WalkTop = 0.056f, MarkY = 0.047f;

        System.Random m_Road;
        float Rd(float a, float b) => a + (float)m_Road.NextDouble() * (b - a);
        bool RdC(float p) => m_Road.NextDouble() < p;

        static bool MainRoad(PlanRoad r)
        {
            float w = r.X1 - r.X0, d = r.Z1 - r.Z0;
            return r.Asphalt && !r.Dirt && Mathf.Min(w, d) >= 5.5f && Mathf.Min(w, d) <= 14f && Mathf.Max(w, d) >= 60f;
        }

        /// <summary>인도를 까는 동네인지 (숲길과 산길, 부두에는 없다).</summary>
        static bool Town(MapLayout l) => l == MapLayout.Factory || l == MapLayout.Residential || l == MapLayout.Downtown;

        void DressStreets(MapPlan plan)
        {
            m_Road = new System.Random(plan.LookSeed + 13);
            m_Kit.Shadow = false;
            for (int i = 0; i < plan.Roads.Count; i++)
            {
                var r = plan.Roads[i];
                if (r.Dirt) { DressTrail(plan, i); continue; }
                if (!r.Asphalt) { DressPath(plan, i); continue; }
                if (MainRoad(r)) DressRoad(plan, i);
                else if (Mathf.Min(r.X1 - r.X0, r.Z1 - r.Z0) > 14f)
                {
                    if (Mathf.Max(r.X1 - r.X0, r.Z1 - r.Z0) > 200f) DressRunway(r);
                    else DressLot(r);
                }
            }
            for (int i = 0; i < plan.Roads.Count; i++)
                for (int k = 0; k < plan.Roads.Count; k++)
                {
                    PlanRoad a = plan.Roads[i], b = plan.Roads[k];
                    if (!MainRoad(a) || !MainRoad(b) || a.X1 - a.X0 < a.Z1 - a.Z0 || b.X1 - b.X0 > b.Z1 - b.Z0) continue;
                    if (a.X0 >= b.X1 || a.X1 <= b.X0 || a.Z0 >= b.Z1 || a.Z1 <= b.Z0) continue;
                    DressCrossing(a, b);
                }
            DressWear(plan);
            DressYards(plan);
            foreach (var k in plan.Marks) DrawMark(k);
            m_Kit.Shadow = true;
        }

        /// <summary>바닥에 칠한 줄·깔개 한 칸. 건물 안이면 마룻바닥 위에 놓는다. 넓은 것은 나누어 그려 가까운 묶음에 들어가게 한다.</summary>
        void DrawMark(PlanMark k)
        {
            float w = k.X1 - k.X0, d = k.Z1 - k.Z0;
            var mid = new Vector3((k.X0 + k.X1) * 0.5f, 0, (k.Z0 + k.Z1) * 0.5f);
            bool inside = Map.Plan.Indoors(mid.x, mid.z, 0f);
            if (k.Look == MarkLook.Turf || k.Look == MarkLook.Sand)
            {
                bool turf = k.Look == MarkLook.Turf;
                var fill = turf ? Color.Lerp(m_Look.Grass, new Color(0.46f, 0.66f, 0.3f), 0.6f) : new Color(0.78f, 0.7f, 0.5f);
                int form = Mathf.Abs(Mathf.RoundToInt(mid.x * 3f) + Mathf.RoundToInt(mid.z * 7f));
                m_Worn.Add(new Vector3(mid.x, Mathf.Min(w, d) * 0.5f, mid.z)); // 긴 풀이 덮지 않게
                m_Kit.At(mid);
                // 둘레 한 겹(깎다 만 잔디·젖은 모래)과 안쪽
                // 겹쳐 놓은 것은 나중 것이 위로 온다. 넓은 것은 모서리를 잘게 나눠 매끈하게
                float up = 0f, rough = w * d > 260f ? 0.35f : 1f;
                foreach (var o in Map.Plan.Marks)
                {
                    if (o.X0 == k.X0 && o.Z0 == k.Z0 && o.X1 == k.X1 && o.Z1 == k.Z1) break;
                    if ((o.Look == MarkLook.Turf || o.Look == MarkLook.Sand) && o.X0 < k.X1 && o.X1 > k.X0 && o.Z0 < k.Z1 && o.Z1 > k.Z0) up += 0.009f;
                }
                mid.y = up;
                m_Kit.Patch(mid + Vector3.up * 0.036f, w * 0.5f, d * 0.5f, 0, w * d > 260f ? 44 : 26, (turf ? 0.06f : 0.16f) * rough, Color.Lerp(fill, turf ? m_Look.Grass : m_Look.Dirt, 0.5f), turf ? Surf.Grass : Surf.Dirt, 0.7f, form);
                m_Kit.Patch(mid + Vector3.up * 0.042f, w * 0.44f, d * 0.43f, 0, w * d > 260f ? 44 : 26, (turf ? 0.05f : 0.14f) * rough, fill, turf ? Surf.Grass : Surf.Dirt, 0.6f, form + 1);
                return;
            }
            Color col; var surf = Surf.Plaster; float lift = 0.004f, tex = 0.6f;
            switch (k.Look)
            {
                case MarkLook.White: col = new Color(0.8f, 0.79f, 0.74f); lift = 0.015f; break;
                case MarkLook.Yellow: col = new Color(0.8f, 0.6f, 0.22f); lift = 0.015f; break;
                case MarkLook.Carpet: col = new Color(0.5f, 0.17f, 0.17f); tex = 0.9f; break;
                case MarkLook.Tile: col = new Color(0.76f, 0.73f, 0.66f); surf = Surf.Concrete; tex = 0.7f; break;
                case MarkLook.Dark: col = new Color(0.25f, 0.27f, 0.3f); tex = 0.9f; break;
                default: col = new Color(0.32f, 0.5f, 0.42f); break;
            }
            float y = (inside ? 0.1f : 0.05f) + lift;
            // 모래판과 잔디 위에 그린 줄은 그것보다 위로
            if (!inside) foreach (var o in Map.Plan.Marks) if ((o.Look == MarkLook.Turf || o.Look == MarkLook.Sand) && mid.x > o.X0 && mid.x < o.X1 && mid.z > o.Z0 && mid.z < o.Z1) y += 0.009f;
            // 타일 위의 깔개처럼 넓은 표시끼리 겹치면 나중 것이 위로 (같은 높이면 줄무늬로 깨져 보인다). 칠한 줄은 늘 그 위다
            if (k.Look != MarkLook.White && k.Look != MarkLook.Yellow)
            {
                int under = 0;
                foreach (var o in Map.Plan.Marks)
                {
                    if (o.X0 == k.X0 && o.Z0 == k.Z0 && o.X1 == k.X1 && o.Z1 == k.Z1 && o.Look == k.Look) break;
                    bool wide = o.Look == MarkLook.Carpet || o.Look == MarkLook.Tile || o.Look == MarkLook.Dark || o.Look == MarkLook.Green;
                    if (wide && o.Look != k.Look && o.X0 < k.X1 && o.X1 > k.X0 && o.Z0 < k.Z1 && o.Z1 > k.Z0) under++;
                }
                y += Mathf.Min(under, 2) * 0.004f;
            }
            int nx = Mathf.Max(1, Mathf.CeilToInt(w / 24f)), nz = Mathf.Max(1, Mathf.CeilToInt(d / 24f));
            for (int i = 0; i < nx; i++)
                for (int j = 0; j < nz; j++)
                {
                    var c = new Vector3(k.X0 + w * (i + 0.5f) / nx, y - 0.004f, k.Z0 + d * (j + 0.5f) / nz);
                    m_Kit.At(c);
                    m_Kit.Box(c, new Vector3(w / nx, 0.008f, d / nz), Quaternion.identity, col, surf, tex);
                }
        }

        /// <summary>다리: 널빤지 다리는 판자와 밧줄 난간, 돌다리는 돌 난간벽. 충돌체가 없다 (양옆은 물이 막는다).</summary>
        void DrawBridge(PlanBridge b)
        {
            var c = new Vector3((b.X0 + b.X1) * 0.5f, 0, (b.Z0 + b.Z1) * 0.5f);
            float len = b.WalkX ? b.X1 - b.X0 : b.Z1 - b.Z0, wide = b.WalkX ? b.Z1 - b.Z0 : b.X1 - b.X0, half = wide * 0.5f;
            Vector3 P(float s, float u, float y) => c + On(b.WalkX, s, u, y);
            if (m_Road == null) m_Road = new System.Random(Map.Plan.LookSeed + 13);
            m_Kit.At(c);
            if (b.Stone)
            {
                var stone = new Color(0.52f, 0.51f, 0.47f);
                foreach (float u in new[] { -half + 0.22f, half - 0.22f })
                {
                    m_Kit.Box(P(0, u, 0.38f), Dims(b.WalkX, len, 0.44f, 0.76f), Quaternion.identity, stone, Surf.Rock);
                    m_Kit.Box(P(0, u, 0.82f), Dims(b.WalkX, len + 0.2f, 0.56f, 0.14f), Quaternion.identity, stone * 1.08f, Surf.Rock);
                    foreach (float s in new[] { -len * 0.5f, 0f, len * 0.5f })
                    {
                        m_Kit.Box(P(s, u, 0.5f), Dims(b.WalkX, 0.66f, 0.66f, 1f), Quaternion.identity, stone * 0.94f, Surf.Rock);
                        m_Kit.Box(P(s, u, 1.06f), Dims(b.WalkX, 0.78f, 0.78f, 0.14f), Quaternion.identity, stone * 1.1f, Surf.Rock);
                    }
                }
                return;
            }
            var wood = new Color(0.45f, 0.34f, 0.24f);
            if (b.Deck) { DrawDeck(b, wood * 0.94f); return; }
            int n = Mathf.CeilToInt(len / 0.42f);
            for (int i = 0; i < n; i++)
            {
                float s = -len * 0.5f + (i + 0.5f) * len / n;
                m_Kit.Box(P(s, Rd(-0.05f, 0.05f), 0.075f), Dims(b.WalkX, len / n - 0.04f, wide + 0.1f, 0.05f), Quaternion.Euler(0, Rd(-1.5f, 1.5f), 0), wood * Rd(0.82f, 1.14f), Surf.Wood);
            }
            foreach (float u in new[] { -half - 0.02f, half + 0.02f })
            {
                m_Kit.Box(P(0, u, 0.06f), Dims(b.WalkX, len, 0.16f, 0.16f), Quaternion.identity, wood * 0.7f, Surf.Wood);
                int posts = Mathf.Max(2, Mathf.RoundToInt(len / 2.4f));
                for (int i = 0; i <= posts; i++) m_Kit.Box(P(-len * 0.5f + len * i / posts, u, 0.5f), new Vector3(0.13f, 1f, 0.13f), Quaternion.Euler(0, Rd(-6f, 6f), 0), wood * 0.85f, Surf.Wood);
                m_Kit.Box(P(0, u, 0.96f), Dims(b.WalkX, len + 0.2f, 0.09f, 0.1f), Quaternion.identity, wood * 0.95f, Surf.Wood);
                m_Kit.Box(P(0, u, 0.55f), Dims(b.WalkX, len, 0.06f, 0.07f), Quaternion.identity, wood * 0.9f, Surf.Wood);
            }
        }

        /// <summary>물 위에 띄운 널마루: 널빤지, 가장자리 받침, 물에서 솟은 말뚝. 다른 널마루나 땅과 맞닿은 쪽에는 말뚝을 세우지 않는다.</summary>
        void DrawDeck(PlanBridge b, Color wood)
        {
            float len = b.WalkX ? b.X1 - b.X0 : b.Z1 - b.Z0, wide = b.WalkX ? b.Z1 - b.Z0 : b.X1 - b.X0;
            var c = new Vector3((b.X0 + b.X1) * 0.5f, 0, (b.Z0 + b.Z1) * 0.5f);
            // 넓은 마루는 널을 몇 줄로 나눠 깐다. 겹치는 자리가 깜빡이지 않게 방향마다 높이를 조금 달리한다
            int n = Mathf.CeilToInt(len / 0.42f), lanes = Mathf.Max(1, Mathf.RoundToInt(wide / 4f));
            float lift = b.WalkX ? 0.068f : 0.076f, lane = wide / lanes;
            // 널 틈으로 풀밭이 아니라 어두운 밑이 보이게 받친다
            int under = Mathf.Max(1, Mathf.CeilToInt(len / 12f));
            for (int i = 0; i < under; i++)
            {
                var u = c + On(b.WalkX, -len * 0.5f + (i + 0.5f) * len / under, 0, b.WalkX ? 0.041f : 0.043f);
                m_Kit.At(u);
                m_Kit.Box(u, Dims(b.WalkX, len / under, wide, 0.01f), Quaternion.identity, wood * 0.32f, Surf.Wood, 0.4f);
            }
            for (int k = 0; k < lanes; k++)
                for (int i = 0; i < n; i++)
                {
                    var p = c + On(b.WalkX, -len * 0.5f + (i + 0.5f) * len / n, -wide * 0.5f + (k + 0.5f) * lane + Rd(-0.03f, 0.03f), lift);
                    if (Map.Plan.Indoors(p.x, p.z, -0.3f)) continue;
                    m_Kit.At(p);
                    m_Kit.Box(p, Dims(b.WalkX, len / n - 0.035f, lane - 0.02f, 0.05f), Quaternion.Euler(0, Rd(-0.9f, 0.9f), 0), wood * Rd(0.8f, 1.14f), Surf.Wood);
                }
            for (int e = 0; e < 4; e++)
            {
                bool alongX = e < 2;
                float side = e % 2 == 0 ? -1f : 1f, line = e == 0 ? b.Z0 : e == 1 ? b.Z1 : e == 2 ? b.X0 : b.X1;
                float from = alongX ? b.X0 : b.Z0, to = alongX ? b.X1 : b.Z1;
                int m = Mathf.Max(1, Mathf.RoundToInt((to - from) / 2.4f));
                for (int i = 0; i < m; i++)
                {
                    float s = Mathf.Lerp(from, to, (i + 0.5f) / m);
                    var o = On(alongX, s, line + side * 0.4f, 0);
                    if (!Map.Plan.InWater(o.x, o.z, 0f)) continue;
                    m_Kit.At(o);
                    m_Kit.Box(On(alongX, s, line, 0.05f), Dims(alongX, (to - from) / m, 0.14f, 0.15f), Quaternion.identity, wood * 0.66f, Surf.Wood);
                    if (i % 2 == 0)
                        m_Kit.Cyl(On(alongX, s + Rd(-0.4f, 0.4f), line + side * 0.12f, 0.24f), Quaternion.Euler(Rd(-4f, 4f), 0, Rd(-4f, 4f)), Rd(0.5f, 0.85f), 0.1f, 0.09f, 7, wood * Rd(0.6f, 0.75f), Surf.Wood, 0.8f);
                }
            }
        }

        /// <summary>길을 따라 s, 가로질러 u 인 좌표. alongX 면 길이 동서로 뻗는다.</summary>
        static Vector3 On(bool alongX, float s, float u, float y) => alongX ? new Vector3(s, y, u) : new Vector3(u, y, s);
        static Vector3 Dims(bool alongX, float along, float across, float y) => alongX ? new Vector3(along, y, across) : new Vector3(across, y, along);

        /// <summary>from~to 에서 띠(u0~u1)에 걸리는 다른 길·철로·물·건물을 뺀 나머지 구간들.</summary>
        static List<Vector2> OpenSpans(MapPlan plan, int self, bool alongX, float from, float to, float u0, float u1, float pad, bool onlyMain)
        {
            var cut = new List<Vector2>();
            void Cut(float x0, float z0, float x1, float z1)
            {
                float c0 = alongX ? z0 : x0, c1 = alongX ? z1 : x1;
                if (c0 >= u1 - 0.01f || c1 <= u0 + 0.01f) return;
                cut.Add(alongX ? new Vector2(x0 - pad, x1 + pad) : new Vector2(z0 - pad, z1 + pad));
            }
            for (int i = 0; i < plan.Roads.Count; i++)
                if (i != self && (!onlyMain || MainRoad(plan.Roads[i]))) { var q = plan.Roads[i]; Cut(q.X0, q.Z0, q.X1, q.Z1); }
            foreach (var q in plan.Rails) Cut(q.X0, q.Z0, q.X1, q.Z1);
            foreach (var q in plan.Waters) Cut(q.X0, q.Z0, q.X1, q.Z1);
            if (!onlyMain) foreach (var b in plan.Buildings) Cut(b.X0, b.Z0, b.X1, b.Z1);
            cut.Sort((a, b) => a.x.CompareTo(b.x));
            var open = new List<Vector2>();
            float at = from;
            foreach (var c in cut)
            {
                if (c.x > at + 0.4f) open.Add(new Vector2(at, Mathf.Min(c.x, to)));
                at = Mathf.Max(at, c.y);
                if (at >= to) break;
            }
            if (to > at + 0.4f) open.Add(new Vector2(at, to));
            return open;
        }

        void DressRoad(MapPlan plan, int index)
        {
            var r = plan.Roads[index];
            bool alongX = r.X1 - r.X0 > r.Z1 - r.Z0;
            float s0 = alongX ? r.X0 : r.Z0, s1 = alongX ? r.X1 : r.Z1, u0 = alongX ? r.Z0 : r.X0, u1 = alongX ? r.Z1 : r.X1;
            float mid = (u0 + u1) * 0.5f, wide = u1 - u0;
            var white = new Color(0.8f, 0.79f, 0.74f);
            var yellow = new Color(0.78f, 0.66f, 0.3f);

            // 차선: 교차로에서는 끊는다
            foreach (var span in OpenSpans(plan, index, alongX, s0, s1, u0, u1, 4.6f, true))
            {
                bool lanes = wide > 11f;
                for (float s = span.x + 1f; s < span.y - 2f; s += 6f)
                {
                    float len = Mathf.Min(lanes ? 5.6f : 2.6f, span.y - s);
                    if (RdC(0.06f)) continue;   // 닳아 없어진 칸
                    Mark(alongX, s + len * 0.5f, mid, len, 0.15f, Color.Lerp(yellow, m_Look.Asphalt, Rd(0f, 0.45f)));
                    if (!lanes) continue;
                    foreach (float q in new[] { -0.25f, 0.25f })
                        if (!RdC(0.08f)) Mark(alongX, s + 1.4f, mid + q * wide, 2.6f, 0.13f, Color.Lerp(white, m_Look.Asphalt, Rd(0.05f, 0.5f)));
                }
                foreach (float side in new[] { -1f, 1f })
                    for (float s = span.x; s < span.y - 0.5f; s += 8f)
                    {
                        float len = Mathf.Min(8f, span.y - s);
                        if (!RdC(0.12f)) Mark(alongX, s + len * 0.5f, mid + side * (wide * 0.5f - 0.35f), len, 0.1f, Color.Lerp(white, m_Look.Asphalt, Rd(0.15f, 0.6f)));
                    }
            }

            foreach (float side in new[] { -1f, 1f })
            {
                float edge = side < 0 ? u0 : u1, far = edge + side * WalkWidth;
                foreach (var span in OpenSpans(plan, index, alongX, s0, s1, Mathf.Min(edge, far), Mathf.Max(edge, far), 0f, false))
                    for (float s = span.x; s < span.y - 0.05f; s += 6f)
                    {
                        float len = Mathf.Min(6f, span.y - s), c = s + len * 0.5f;
                        var p = On(alongX, c, edge + side * WalkWidth * 0.5f, 0);
                        if (Mathf.Abs(p.x) > HalfSize || Mathf.Abs(p.z) > HalfSize) continue;
                        if (Town(LayoutAt(p))) Walk(alongX, c, len, edge, side);
                        else GrassEdge(alongX, s, len, edge, side);
                    }
            }

            // 닳은 자국: 맨홀, 빗물받이, 때운 자리, 금, 기름, 바퀴 자국
            for (float s = s0 + Rd(2f, 9f); s < s1; s += Rd(4f, 11f))
            {
                float u = Rd(u0 + 0.9f, u1 - 0.9f), roll = Rd(0, 1);
                var p = On(alongX, s, u, 0);
                if (Mathf.Abs(p.x) > HalfSize || Mathf.Abs(p.z) > HalfSize) continue;
                bool town = Town(LayoutAt(p));
                if (roll < 0.13f && town) Manhole(p);
                else if (roll < 0.25f && town) Drain(alongX, s, RdC(0.5f) ? u0 + 0.28f : u1 - 0.28f);
                else if (roll < 0.4f) Mended(alongX, p);
                else if (roll < 0.72f) Crack(p);
                else if (roll < 0.84f) Stain(p, m_Look.Asphalt * 0.62f, Rd(0.35f, 1.1f));
                else if (roll < 0.92f) Skid(alongX, p);
                else for (int i = m_Road.Next(3, 9); i > 0; i--) Litter(On(alongX, s + Rd(-1.6f, 1.6f), u + Rd(-1f, 1f), MarkY + 0.012f), town);
            }
        }

        /// <summary>좁은 보행로: 풀이 가장자리를 파고들고, 판 사이가 벌어져 있다.</summary>
        void DressPath(MapPlan plan, int index)
        {
            var r = plan.Roads[index];
            bool alongX = r.X1 - r.X0 > r.Z1 - r.Z0;
            float s0 = alongX ? r.X0 : r.Z0, s1 = alongX ? r.X1 : r.Z1, u0 = alongX ? r.Z0 : r.X0, u1 = alongX ? r.Z1 : r.X1;
            foreach (float side in new[] { -1f, 1f })
            {
                float edge = side < 0 ? u0 : u1;
                foreach (var span in OpenSpans(plan, index, alongX, s0, s1, edge - 0.3f, edge + 0.3f, 0.4f, false))
                    if (!OnPaving(On(alongX, (span.x + span.y) * 0.5f, edge + side * 0.6f, 0))) GrassEdge(alongX, span.x, span.y - span.x, edge + side * 0.25f, side);
            }
            if (u1 - u0 > 6f) for (int i = (int)((s1 - s0) * (u1 - u0) / 90f); i > 0; i--) Crack(On(alongX, Rd(s0 + 1f, s1 - 1f), Rd(u0 + 1f, u1 - 1f), 0));
        }

        void Mark(bool alongX, float s, float u, float len, float wide, Color col)
        {
            var c = On(alongX, s, u, MarkY - 0.005f);
            m_Kit.At(c);
            m_Kit.Box(c, Dims(alongX, len, wide, 0.01f), Quaternion.identity, col, Surf.Asphalt, 0.7f);
        }

        /// <summary>인도 한 토막: 보도 판, 길 쪽 연석, 판 사이 이음매.</summary>
        void Walk(bool alongX, float s, float len, float edge, float side)
        {
            var slab = m_Look.Concrete * Rd(0.84f, 0.96f);
            slab.a = 1f;
            var c = On(alongX, s, edge + side * (WalkWidth * 0.5f + 0.1f), WalkTop * 0.5f);
            m_Kit.At(c);
            m_Kit.Box(c, Dims(alongX, len, WalkWidth - 0.2f, WalkTop), Quaternion.identity, slab, Surf.Concrete);
            m_Kit.Box(On(alongX, s, edge + side * 0.1f, 0.045f), Dims(alongX, len, 0.2f, 0.09f), Quaternion.identity, m_Look.Concrete * 1.14f, Surf.Concrete);
            for (float q = -len * 0.5f + 1.5f; q < len * 0.5f; q += 1.5f)
                m_Kit.Box(On(alongX, s + q, edge + side * (WalkWidth * 0.5f + 0.1f), WalkTop), Dims(alongX, 0.035f, WalkWidth - 0.2f, 0.004f), Quaternion.identity, slab * 0.68f, Surf.Concrete, 0.4f);
            // 틈새로 올라온 풀과 내려앉은 자리
            if (RdC(0.3f))
            {
                var p = On(alongX, s + Rd(-len * 0.4f, len * 0.4f), edge + side * Rd(1.2f, WalkWidth), WalkTop + 0.004f);
                m_Kit.Patch(p, Rd(0.3f, 0.9f), Rd(0.2f, 0.45f), alongX ? 0f : 90f, 8, 0.35f, m_Look.Grass * 0.92f, Surf.Grass, 1f, m_Road.Next(99999));
            }
            if (RdC(0.18f)) for (int i = m_Road.Next(2, 6); i > 0; i--) Litter(On(alongX, s + Rd(-2f, 2f), edge + side * Rd(0.4f, 1.8f), WalkTop + 0.01f), true);
        }

        /// <summary>인도가 없는 길섶: 풀과 흙이 아스팔트를 파고든다.</summary>
        void GrassEdge(bool alongX, float s, float len, float edge, float side)
        {
            if (Snowy) { SnowBank(alongX, s, len, edge, side); return; }
            for (float q = Rd(0.2f, 1.6f); q < len; q += Rd(1.1f, 2.6f))
            {
                var p = On(alongX, s + q, edge + side * Rd(0.1f, 0.5f), 0.05f + Rd(0f, 0.004f));
                if (OnPaving(p)) continue;
                m_Kit.At(p);
                bool soil = RdC(0.35f);
                m_Kit.Patch(p, Rd(0.7f, 1.7f), Rd(0.5f, 0.95f), alongX ? 0f : 90f, 9, 0.35f, soil ? Color.Lerp(m_Look.Dirt, m_Look.Grass, 0.35f) : m_Look.Grass, soil ? Surf.Dirt : Surf.Grass, 1f, m_Road.Next(99999));
            }
        }

        void Manhole(Vector3 p)
        {
            m_Kit.At(p);
            var iron = new Color(0.3f, 0.29f, 0.28f);
            m_Kit.Patch(p + Vector3.up * 0.045f, 0.5f, 0.5f, 0, 14, 0f, m_Look.Concrete * 0.75f, Surf.Concrete, 0.6f, 1);
            m_Kit.Patch(p + Vector3.up * 0.049f, 0.41f, 0.41f, 0, 14, 0f, iron, Surf.Metal, 0.8f, 1);
            for (int i = -1; i <= 1; i++) m_Kit.Box(p + new Vector3(i * 0.2f, 0.05f, 0), new Vector3(0.05f, 0.006f, 0.5f - Mathf.Abs(i) * 0.14f), Quaternion.identity, iron * 0.6f, Surf.Metal, 0f);
        }

        void Drain(bool alongX, float s, float u)
        {
            var c = On(alongX, s, u, 0.044f);
            m_Kit.At(c);
            m_Kit.Box(c, Dims(alongX, 0.9f, 0.42f, 0.01f), Quaternion.identity, new Color(0.12f, 0.12f, 0.13f), Surf.Metal, 0.2f);
            for (int i = 0; i < 6; i++) m_Kit.Box(On(alongX, s - 0.375f + i * 0.15f, u, 0.051f), Dims(alongX, 0.05f, 0.4f, 0.008f), Quaternion.identity, new Color(0.4f, 0.39f, 0.37f), Surf.Metal, 0.3f);
        }

        void Mended(bool alongX, Vector3 p)
        {
            m_Kit.At(p);
            m_Kit.Box(p + Vector3.up * 0.04f, Dims(alongX, Rd(1.2f, 4.5f), Rd(0.7f, 1.8f), 0.008f), Quaternion.identity, m_Look.Asphalt * (RdC(0.6f) ? 0.78f : 1.2f), Surf.Asphalt);
        }

        /// <summary>꺾이며 이어지는 금. 틈으로 풀이 올라오기도 한다.</summary>
        void Crack(Vector3 p)
        {
            // 물 위로는 금이 가지 않는다
            if (Map.Plan != null && Map.Plan.Waters.Exists(q => q.Contains(p.x, p.z, 2.5f))) return;
            m_Kit.At(p);
            float yaw = Rd(0, 360);
            var at = p + Vector3.up * 0.0445f;
            // 콘크리트 위에서는 덜 까맣게: 전선처럼 보이지 않도록
            var dark = OnPaving(p) ? m_Look.Concrete * 0.52f : m_Look.Asphalt * 0.55f;
            for (int i = m_Road.Next(4, 9); i > 0; i--)
            {
                float len = Rd(0.22f, 0.6f);
                var rot = Quaternion.Euler(0, yaw, 0);
                m_Kit.Box(at + rot * new Vector3(0, 0, len * 0.5f), new Vector3(Rd(0.02f, 0.05f), 0.006f, len + 0.02f), rot, dark, Surf.Asphalt, 0.2f);
                at += rot * new Vector3(0, 0, len);
                if (RdC(0.25f)) m_Kit.Patch(at + Vector3.up * 0.006f, Rd(0.1f, 0.3f), Rd(0.08f, 0.16f), yaw, 6, 0.4f, m_Look.Grass, Surf.Grass, 1f, i);
                yaw += Rd(-55f, 55f);
            }
        }

        void Stain(Vector3 p, Color col, float r)
        {
            m_Kit.At(p);
            m_Kit.Patch(p + Vector3.up * 0.046f, r, r * Rd(0.6f, 1f), Rd(0, 360), 11, 0.28f, col, Surf.Asphalt, 0.5f, m_Road.Next(99999));
        }

        void Skid(bool alongX, Vector3 p)
        {
            m_Kit.At(p);
            float len = Rd(2.5f, 6f);
            var rot = Quaternion.Euler(0, (alongX ? 90f : 0f) + Rd(-9f, 9f), 0);
            foreach (float x in new[] { -0.75f, 0.75f })
                m_Kit.Box(p + Vector3.up * 0.0435f + rot * new Vector3(x, 0, Rd(-0.3f, 0.3f)), new Vector3(0.18f, 0.005f, len), rot, m_Look.Asphalt * 0.62f, Surf.Asphalt, 0.6f);
        }

        /// <summary>종잇조각과 가랑잎.</summary>
        void Litter(Vector3 p, bool town)
        {
            m_Kit.At(p);
            bool paper = town && RdC(0.45f);
            var col = paper ? new Color(0.74f, 0.72f, 0.66f) * Rd(0.8f, 1f) : Color.Lerp(new Color(0.46f, 0.32f, 0.16f), new Color(0.6f, 0.48f, 0.2f), Rd(0, 1));
            float s = paper ? Rd(0.14f, 0.28f) : Rd(0.08f, 0.17f);
            m_Kit.Box(p, new Vector3(s, 0.006f, s * Rd(0.6f, 1.3f)), Quaternion.Euler(Rd(-6f, 6f), Rd(0, 360), Rd(-6f, 6f)), col, Surf.Plaster, 0.2f);
        }

        /// <summary>교차로 네 갈래의 횡단보도와 정지선. 동네 길에만 있다.</summary>
        void DressCrossing(PlanRoad a, PlanRoad b)
        {
            float x0 = b.X0, x1 = b.X1, z0 = a.Z0, z1 = a.Z1;
            if (!Town(LayoutAt(new Vector3((x0 + x1) * 0.5f, 0, (z0 + z1) * 0.5f)))) return;
            const float Room = 9f;
            if (a.X0 < x0 - Room) Zebra(true, x0, -1f, z0, z1);
            if (a.X1 > x1 + Room) Zebra(true, x1, 1f, z0, z1);
            if (b.Z0 < z0 - Room) Zebra(false, z0, -1f, x0, x1);
            if (b.Z1 > z1 + Room) Zebra(false, z1, 1f, x0, x1);
        }

        void Zebra(bool alongX, float from, float side, float u0, float u1)
        {
            if (RdC(0.12f)) return;
            var white = new Color(0.82f, 0.81f, 0.77f);
            float wear = Rd(0.05f, 0.4f);
            for (float u = u0 + 0.75f; u < u1 - 0.4f; u += 1f)
                if (!RdC(0.07f)) Mark(alongX, from + side * 1.75f, u, 2.4f, 0.5f, Color.Lerp(white, m_Look.Asphalt, Mathf.Clamp01(wear + Rd(-0.1f, 0.25f))));
            float mid = (u0 + u1) * 0.5f, half = (u1 - u0) * 0.5f;
            // 정지선은 교차로로 들어오는 차로 쪽에만 (오른쪽 통행)
            float lane = alongX ? -side : side;
            Mark(alongX, from + side * 3.9f, mid + lane * half * -0.5f, 0.35f, half - 0.7f, Color.Lerp(white, m_Look.Asphalt, wear));
        }

        /// <summary>주차장: 차 대는 줄(가로 3.4m 간격, 세로 10.5m 간격 — 설계도의 차 자리와 같다)과 기름 얼룩.</summary>
        void DressLot(PlanRoad r)
        {
            var white = new Color(0.8f, 0.79f, 0.74f);
            // 주유소 마당에는 차 대는 줄이 없다
            bool pumps = Map.Plan.Items.Exists(i => i.Kind == PlanProp.FuelCanopy && r.Contains(i.X, i.Z, 0f));
            for (float z = r.Z0 + 3.4f; z < r.Z1 - 3f && !pumps; z += 10.5f)
                for (float x = r.X0 + 0.7f; x < r.X1 - 0.4f; x += 3.4f)
                {
                    if (!RdC(0.1f)) Mark(false, z, x, 4.9f, 0.12f, Color.Lerp(white, m_Look.Asphalt, Rd(0.05f, 0.5f)));
                    if (RdC(0.2f)) Stain(new Vector3(x + 1.7f, 0, z + Rd(-1f, 1f)), m_Look.Asphalt * 0.6f, Rd(0.3f, 0.8f));
                }
            for (int i = (int)((r.X1 - r.X0) * (r.Z1 - r.Z0) / 130f); i > 0; i--)
                Crack(new Vector3(Rd(r.X0 + 2f, r.X1 - 2f), 0, Rd(r.Z0 + 2f, r.Z1 - 2f)));
        }

        /// <summary>흙길: 들쭉날쭉한 가장자리, 가운데 풀, 바퀴 자국, 웅덩이.</summary>
        void DressTrail(MapPlan plan, int index)
        {
            var r = plan.Roads[index];
            bool alongX = r.X1 - r.X0 > r.Z1 - r.Z0;
            float s0 = alongX ? r.X0 : r.Z0, s1 = alongX ? r.X1 : r.Z1, u0 = alongX ? r.Z0 : r.X0, u1 = alongX ? r.Z1 : r.X1, mid = (u0 + u1) * 0.5f;
            foreach (float side in new[] { -1f, 1f })
            {
                float edge = side < 0 ? u0 : u1;
                foreach (var span in OpenSpans(plan, index, alongX, s0, s1, edge - 0.6f, edge + 0.6f, 0.5f, false))
                    for (float s = span.x; s < span.y; s += Rd(1.5f, 3.2f))
                    {
                        // 흙이 번진 자리와 풀이 파고든 자리를 번갈아 둔다
                        bool grass = RdC(0.5f);
                        var p = On(alongX, s, edge + side * (grass ? Rd(0f, 0.35f) : Rd(-0.1f, 0.3f)), grass ? 0.05f : 0.046f);
                        if (Mathf.Abs(p.x) > HalfSize || Mathf.Abs(p.z) > HalfSize || (grass && OnPaving(p))) continue;
                        m_Kit.At(p);
                        m_Kit.Patch(p, Rd(0.9f, 2f), Rd(0.45f, 0.95f), alongX ? 0f : 90f, 9, 0.35f, grass ? m_Look.Grass : m_Look.Dirt, grass ? Surf.Grass : Surf.Dirt, 1f, m_Road.Next(99999));
                    }
            }
            // 바퀴 자국은 길에만 (맨땅 마당과 좁은 샛길에는 없다)
            if (u1 - u0 < 4f || s1 - s0 < 40f) return;
            foreach (var span in OpenSpans(plan, index, alongX, s0, s1, u0, u1, 0.5f, false))
                for (float s = span.x; s < span.y; s += Rd(3f, 6f))
                {
                    float len = Rd(3f, 7f), roll = Rd(0, 1);
                    len = Mathf.Min(len, span.y - s);
                    foreach (float x in new[] { -0.8f, 0.8f })
                    {
                        if (RdC(0.15f)) continue;
                        var c = On(alongX, s + len * 0.5f, mid + x, 0.047f);
                        m_Kit.At(c);
                        m_Kit.Patch(c, len * 0.55f, Rd(0.14f, 0.24f), (alongX ? 0f : 90f) + Rd(-1.5f, 1.5f), 10, 0.15f, m_Look.Dirt * 0.82f, Surf.Dirt, 1f, m_Road.Next(99999));
                    }
                    var q = On(alongX, s, mid + Rd(-0.25f, 0.25f), 0.049f);
                    m_Kit.At(q);
                    if (roll < 0.4f) m_Kit.Patch(q, Rd(0.6f, 1.8f), Rd(0.15f, 0.35f), alongX ? 0f : 90f, 8, 0.35f, Color.Lerp(m_Look.Grass, m_Look.Dirt, 0.2f), Surf.Grass, 1f, m_Road.Next(99999));
                    else if (roll < 0.52f)
                    {
                        // 빗물이 고인 웅덩이
                        float w = Rd(0.5f, 1.2f);
                        int seed = m_Road.Next(99999);
                        m_Kit.Patch(q, w * 1.2f, w * 0.72f, alongX ? 0f : 90f, 11, 0.25f, m_Look.Dirt * 0.62f, Surf.Dirt, 0.6f, seed);
                        m_Kit.Patch(q + Vector3.up * 0.004f, w, w * 0.55f, alongX ? 0f : 90f, 11, 0.25f, new Color(0.3f, 0.36f, 0.38f), Surf.Plaster, 0f, seed);
                    }
                    else if (roll < 0.75f)
                        for (int i = m_Road.Next(2, 6); i > 0; i--)
                        {
                            float g = Rd(0.06f, 0.18f);
                            m_Kit.Blob(On(alongX, s + Rd(-1f, 1f), mid + Rd(-2f, 2f), 0.045f), new Vector3(g * 1.3f, g * 0.7f, g), Quaternion.Euler(0, Rd(0, 360), 0), new Color(0.5f, 0.48f, 0.44f) * Rd(0.8f, 1.1f), Surf.Rock, 0.5f, i, 0.25f, true);
                        }
                }
        }

        // ── 물가 ──

        /// <summary>휴양지의 포장된 바닥 위 물은 맑은 수영장·온천이다.</summary>
        bool IsPool(MapPlan plan, float x, float z) => (Map.Layout == MapLayout.Resort && plan.Roads.Exists(q => q.Contains(x, z, 0f)))
            || (Map.Layout == MapLayout.Residential && plan.Paved.Exists(q => q.Contains(x, z, 0f)));

        /// <summary>턱을 두르지 않는 자연스러운 못·호수인지: 바다·수영장·포장된 땅의 분수대가 아닌 물.</summary>
        bool IsNatural(MapPlan plan, PlanRoad w)
        {
            float x = (w.X0 + w.X1) * 0.5f, z = (w.Z0 + w.Z1) * 0.5f;
            if (plan.OpenSea || IsPool(plan, x, z)) return false;
            return !plan.Paved.Exists(q => q.X0 <= w.X0 && q.X1 >= w.X1 && q.Z0 <= w.Z0 && q.Z1 >= w.Z1);
        }

        /// <summary>호숫가: 젖은 진흙이 물 위로 들쭉날쭉 번지고, 갈대·물가 돌·연잎이 있다. 못 들어가는 자리는 그대로다.</summary>
        void DressShore(MapPlan plan, PlanRoad w)
        {
            if (m_Road == null) m_Road = new System.Random(plan.LookSeed + 13);
            if (Snowy) return;
            m_Kit.Shadow = false;
            var mud = Color.Lerp(m_Look.Dirt, m_Look.Grass, 0.25f) * 0.78f;
            for (int e = 0; e < 4; e++)
            {
                bool alongX = e < 2;
                float side = e % 2 == 0 ? -1f : 1f;
                float line = e == 0 ? w.Z0 : e == 1 ? w.Z1 : e == 2 ? w.X0 : w.X1;
                float from = alongX ? w.X0 : w.Z0, to = alongX ? w.X1 : w.Z1;
                // 딱 모서리에서 시작하면 그 점이 어느 쪽 물에도 들지 않아, 맞닿은 변까지 진흙이 깔린다
                for (float s = from + 0.08f; s < to; s += Rd(0.8f, 1.7f))
                {
                    var outside = On(alongX, s, line + side * 0.6f, 0);
                    if (plan.InWater(outside.x, outside.z, 0f)) continue;     // 물끼리 맞닿은 변
                    if (plan.Bridges.Exists(q => q.Deck && outside.x > q.X0 && outside.x < q.X1 && outside.z > q.Z0 && outside.z < q.Z1)) continue; // 널마루 밑
                    if (plan.Roads.Exists(q => !q.Dirt && q.Contains(outside.x, outside.z, 0f))) continue; // 다리·포장
                    float yaw = alongX ? 0f : 90f;
                    var p = On(alongX, s, line + side * Rd(-0.35f, 0.5f), 0.051f + Rd(0f, 0.003f));
                    m_Kit.At(p);
                    m_Kit.Patch(p, Rd(0.9f, 1.9f), Rd(0.6f, 1.25f), yaw, 10, 0.32f, Vary2(mud, 0.08f), Surf.Dirt, 1f, m_Road.Next(99999));
                    if (RdC(0.55f))
                    {
                        var g = On(alongX, s, line + side * Rd(0.8f, 1.7f), 0.057f);
                        if (!OnPaving(g)) m_Kit.Patch(g, Rd(0.8f, 1.6f), Rd(0.5f, 0.95f), yaw, 9, 0.35f, m_Look.Grass, Surf.Grass, 1f, m_Road.Next(99999));
                    }
                    float roll = Rd(0, 1);
                    if (roll < 0.34f) Reeds(On(alongX, s, line - side * Rd(0f, 1.1f), 0.03f));
                    else if (roll < 0.5f)
                    {
                        float g = Rd(0.35f, 0.9f);
                        var stone = new Color(0.44f, 0.45f, 0.43f) * Rd(0.85f, 1.1f);
                        m_Kit.Blob(On(alongX, s, line - side * Rd(0f, 0.7f), g * 0.12f), new Vector3(g * 1.3f, g * 0.6f, g), Quaternion.Euler(0, Rd(0, 360), 0), stone, Surf.Rock, 1f, m_Road.Next(9999), 0.3f, true, stone * 0.6f);
                    }
                    else if (roll < 0.62f)
                        for (int i = m_Road.Next(2, 6); i > 0; i--)
                        {
                            var l = On(alongX, s + Rd(-1.5f, 1.5f), line - side * Rd(1.2f, 4f), 0.053f);
                            if (plan.InWater(l.x, l.z, -0.4f)) m_Kit.Patch(l, Rd(0.16f, 0.34f), Rd(0.16f, 0.3f), Rd(0, 360), 8, 0.08f, new Color(0.26f, 0.42f, 0.22f) * Rd(0.85f, 1.15f), Surf.Leaf, 0.4f, i);
                        }
                }
            }
            m_Kit.Shadow = true;
        }

        Color Vary2(Color c, float k) { float f = 1f + Rd(-k, k); return new Color(c.r * f, c.g * f, c.b * f, 1f); }

        /// <summary>갈대 한 무더기.</summary>
        void Reeds(Vector3 p)
        {
            m_Kit.At(p);
            var stem = new Color(0.36f, 0.42f, 0.2f);
            var dry = new Color(0.66f, 0.58f, 0.34f);
            for (int i = m_Road.Next(7, 14); i > 0; i--)
            {
                float a = Rd(0, Mathf.PI * 2f), h = Rd(0.8f, 1.7f);
                var dir = new Vector3(Mathf.Cos(a), 0, Mathf.Sin(a));
                var root = p + dir * Rd(0f, 0.45f);
                var tip = root + dir * Rd(0.05f, 0.3f) + Vector3.up * h;
                m_Kit.Blade(root, tip, new Vector3(-dir.z, 0, dir.x) * 0.035f, stem * 0.75f, Color.Lerp(stem, dry, Rd(0.2f, 1f)), Surf.Grass, 0.3f);
                if (RdC(0.3f)) m_Kit.Cyl(tip - Vector3.up * 0.12f, Quaternion.identity, 0.22f, 0.03f, 0.025f, 5, new Color(0.34f, 0.22f, 0.13f), Surf.Bark, 0.3f);
            }
        }
    }
}
