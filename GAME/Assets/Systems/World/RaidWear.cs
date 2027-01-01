using System.Collections.Generic;
using Dollcov.Core.Progress;
using UnityEngine;

namespace Dollcov.Game
{
    /// <summary>
    /// 사람이 쓰던 자리의 바닥: 모닥불·야외 탁자·천막·문 앞은 밟혀 드러난 흙, 분수·석상·우물 둘레는 둥글게 깐 돌바닥.
    /// 겉모습뿐이라 충돌도 길찾기도 바뀌지 않는다. 자기 난수를 써서 다른 꾸밈의 자리도 건드리지 않는다.
    /// </summary>
    public partial class RaidWorld
    {
        /// <summary>풀이 나지 않을 자리 (x, z 가운데, y 는 반지름).</summary>
        readonly List<Vector3> m_Worn = new List<Vector3>();

        /// <summary>둘레가 밟혀 흙이 드러나는 반지름. 0 이면 그대로 둔다.</summary>
        static float WornRadius(PlanProp k)
        {
            switch (k)
            {
                case PlanProp.Campfire: return 2.7f;
                case PlanProp.Tent: case PlanProp.StiltHut: case PlanProp.Carousel: return 2.6f;
                case PlanProp.PicnicTable: case PlanProp.JungleGym: case PlanProp.Seesaw: case PlanProp.Stall: case PlanProp.FishRack: return 1.9f;
                case PlanProp.Goalpost: case PlanProp.Workbench: case PlanProp.Tractor: case PlanProp.Excavator: case PlanProp.LogPile: return 1.7f;
                case PlanProp.Bench: case PlanProp.WatchTower: return 1.2f;
                default: return 0f;
            }
        }

        /// <summary>둘레에 까는 둥근 돌바닥의 겹 수. 0 이면 깔지 않는다.</summary>
        static int StoneRings(PlanProp k)
        {
            switch (k)
            {
                case PlanProp.Fountain: case PlanProp.Obelisk: return 3;
                case PlanProp.Statue: case PlanProp.Well: return 2;
                default: return 0;
            }
        }

        void DressWear(MapPlan plan)
        {
            var keep = m_Road;
            m_Road = new System.Random(plan.LookSeed + 29);
            if (Snowy)
            {
                // 흙과 돌바닥은 눈에 덮여 보이지 않고, 다져진 발자국 길만 남는다
                foreach (var l in plan.Paths) SnowPath(plan, l);
                m_Road = keep;
                return;
            }
            foreach (var i in plan.Items)
            {
                float r = WornRadius(i.Kind);
                int rings = StoneRings(i.Kind);
                if (r <= 0f && rings == 0) continue;
                var p = new Vector3(i.X, 0f, i.Z);
                if (plan.Indoors(i.X, i.Z, 0.3f)) continue;
                if (rings > 0)
                {
                    var (w, _, d) = PlanItem.SizeOf(i.Kind);
                    StoneCircle(plan, p, Mathf.Max(w, d) * 0.5f, rings);
                }
                else Trodden(plan, p, r);
            }
            // 풀밭으로 난 문 앞
            foreach (var b in plan.Buildings)
                foreach (var w in b.Walls)
                {
                    if (!w.Outer) continue;
                    float side = w.AlongX ? (w.Line > (b.Z0 + b.Z1) * 0.5f ? 1f : -1f) : (w.Line > (b.X0 + b.X1) * 0.5f ? 1f : -1f), at = w.Line + side * 1.7f;
                    foreach (var d in w.Doors) Trodden(plan, w.AlongX ? new Vector3(d.At, 0, at) : new Vector3(at, 0, d.At), 1.1f + d.Width * 0.3f);
                }
            foreach (var l in plan.Paths) Footpath(plan, l);
            m_Road = keep;
        }

        /// <summary>그 자리가 풀밭인지: 길·포장·물·건물 위에는 덧칠하지 않는다.</summary>
        bool OpenGrass(MapPlan plan, Vector3 p, float pad)
        {
            if (OnPaving(p) || plan.Indoors(p.x, p.z, pad) || plan.InWater(p.x, p.z, pad)) return false;
            if (plan.OnRoad(p.x, p.z, pad) || plan.OnRail(p.x, p.z, pad)) return false;
            if (m_Covers == null)
            {
                // 칠한 표시 수백 개 가운데 잔디와 모래만, 다리와 함께 추려 둔다
                m_Covers = new List<PlanRoad>();
                foreach (var q in plan.Marks) if (q.Look == MarkLook.Turf || q.Look == MarkLook.Sand) m_Covers.Add(new PlanRoad(q.X0, q.Z0, q.X1, q.Z1));
                foreach (var q in plan.Bridges) m_Covers.Add(new PlanRoad(q.X0, q.Z0, q.X1, q.Z1));
            }
            foreach (var q in m_Covers) if (q.Contains(p.x, p.z, 0f)) return false;
            return true;
        }

        List<PlanRoad> m_Covers;

        /// <summary>밟혀 드러난 흙: 큰 얼룩 하나와 가장자리로 번진 작은 얼룩 몇 개.</summary>
        void Trodden(MapPlan plan, Vector3 p, float r)
        {
            if (!OpenGrass(plan, p, 0.2f)) return;
            m_Worn.Add(new Vector3(p.x, r * 0.8f, p.z));
            var edge = Color.Lerp(m_Look.Dirt, m_Look.Grass, 0.4f);
            m_Kit.At(p);
            int n = 4 + Mathf.RoundToInt(r * 1.5f);
            float turn = Rd(0f, 360f);
            for (int i = 0; i < n; i++)
            {
                var q = p + Quaternion.Euler(0, turn + 360f * i / n + Rd(-16f, 16f), 0) * Vector3.forward * r * Rd(0.55f, 0.95f);
                if (!OpenGrass(plan, q, 0.35f)) continue;
                m_Kit.Patch(q + Vector3.up * Rd(0.04f, 0.042f), r * Rd(0.32f, 0.55f), r * Rd(0.24f, 0.42f), Rd(0f, 360f), 9, 0.35f, edge, Surf.Dirt, 1f, m_Road.Next(99999));
            }
            m_Kit.Patch(p + Vector3.up * 0.0435f, r * Rd(0.7f, 0.85f), r * Rd(0.6f, 0.75f), Rd(0f, 360f), 12, 0.25f, Color.Lerp(m_Look.Dirt, m_Look.Grass, 0.12f), Surf.Dirt, 1f, m_Road.Next(99999));
        }

        /// <summary>굽이치는 오솔길: 한 줄로 이어진 흙과 군데군데 파고든 풀, 드문드문 박힌 돌.</summary>
        void Footpath(MapPlan plan, List<PlanPoint> line)
        {
            var soil = Color.Lerp(m_Look.Dirt, m_Look.Grass, 0.1f);
            var edge = Color.Lerp(m_Look.Dirt, m_Look.Grass, 0.45f);
            float wide = Rd(0.55f, 0.75f);
            for (int i = 0; i < line.Count; i++)
            {
                var p = new Vector3(line[i].X, 0f, line[i].Z);
                PlanPoint a = line[Mathf.Max(0, i - 1)], b = line[Mathf.Min(line.Count - 1, i + 1)];
                var dir = new Vector3(b.X - a.X, 0, b.Z - a.Z).normalized;
                var side = new Vector3(dir.z, 0, -dir.x);
                float yaw = Mathf.Atan2(-dir.z, dir.x) * Mathf.Rad2Deg;
                if (!OpenGrass(plan, p, 0.3f)) continue;
                m_Worn.Add(new Vector3(p.x, wide * 1.15f, p.z));
                m_Kit.At(p);
                // 끝으로 갈수록 가늘어지지 않게 고르게 깔되, 이웃한 조각끼리 높이를 달리해 깜빡이지 않게 한다
                m_Kit.Patch(p + Vector3.up * (0.041f + i % 3 * 0.0008f), MapPlan.PathStep * Rd(0.8f, 1.05f), wide * Rd(0.8f, 1.15f), yaw + Rd(-9f, 9f), 9, 0.2f, soil, Surf.Dirt, 1f, m_Road.Next(99999));
                if (RdC(0.45f))
                {
                    var q = p + side * (RdC(0.5f) ? 1f : -1f) * wide * Rd(0.75f, 1.2f);
                    if (OpenGrass(plan, q, 0.35f)) m_Kit.Patch(q + Vector3.up * 0.039f, Rd(0.5f, 1f), Rd(0.22f, 0.42f), yaw + Rd(-15f, 15f), 8, 0.35f, edge, Surf.Dirt, 1f, m_Road.Next(99999));
                }
                if (RdC(0.07f))
                {
                    float g = Rd(0.08f, 0.2f);
                    m_Kit.Blob(p + side * Rd(-0.6f, 0.6f) + Vector3.up * 0.04f, new Vector3(g * 1.3f, g * 0.6f, g), Quaternion.Euler(0, Rd(0, 360), 0), new Color(0.5f, 0.48f, 0.44f) * Rd(0.8f, 1.1f), Surf.Rock, 0.5f, i, 0.25f, true);
                }
            }
        }

        /// <summary>눈 위의 발자국 길: 다져져 푸르스름해진 눈과 좌우로 번갈아 찍힌 발자국.</summary>
        void SnowPath(MapPlan plan, List<PlanPoint> line)
        {
            var packed = new Color(0.67f, 0.71f, 0.78f);
            for (int i = 0; i < line.Count; i++)
            {
                var p = new Vector3(line[i].X, 0f, line[i].Z);
                PlanPoint a = line[Mathf.Max(0, i - 1)], b = line[Mathf.Min(line.Count - 1, i + 1)];
                var dir = new Vector3(b.X - a.X, 0, b.Z - a.Z).normalized;
                var side = new Vector3(dir.z, 0, -dir.x);
                float yaw = Mathf.Atan2(-dir.z, dir.x) * Mathf.Rad2Deg;
                if (!OpenGrass(plan, p, 0.3f)) continue;
                m_Kit.At(p);
                // 가장자리는 셰이더가 눈으로 덮으므로 바탕 눈과 같은 무늬여야 이음매가 없다. 포장에 닿는 끝은 짧게 줄여 덮지 않는다
                float fit = OpenGrass(plan, p, 1.2f) ? 1f : 0.55f;
                m_Kit.Patch(p + Vector3.up * (0.041f + i % 3 * 0.0008f), 1.35f * fit, Rd(1.05f, 1.25f) * fit, yaw, 10, 0.12f, packed * Rd(0.98f, 1.02f), Surf.Grass, 0.4f, m_Road.Next(99999));
                for (int k = 0; k < 2; k++)
                    m_Kit.Patch(p + dir * (k * 0.6f + Rd(-0.08f, 0.08f)) + side * ((k == 0 ? 0.2f : -0.2f) + Rd(-0.07f, 0.07f)) + Vector3.up * 0.0445f, 0.17f, 0.075f, yaw + Rd(-12f, 12f), 8, 0.06f, packed * 0.72f, Surf.Plaster, 0.2f, m_Road.Next(99999));
            }
        }

        /// <summary>둥글게 깐 돌바닥. 바깥 겹일수록 빠진 돌이 많고 틈에 풀이 보인다.</summary>
        void StoneCircle(MapPlan plan, Vector3 p, float inner, int rings)
        {
            const float slab = 0.95f;
            m_Kit.At(p);
            if (OpenGrass(plan, p, 0f)) m_Worn.Add(new Vector3(p.x, (inner + rings * slab) * 0.8f, p.z));
            for (int k = 0; k < rings; k++)
            {
                float r = inner + (k + 0.4f) * slab;
                int n = Mathf.Max(6, Mathf.RoundToInt(2f * Mathf.PI * r / 1.15f));
                float turn = Rd(0f, 360f), half = Mathf.PI * r / n - 0.035f;
                for (int i = 0; i < n; i++)
                {
                    if (RdC(k * 0.13f)) continue;
                    var rot = Quaternion.Euler(0, turn + 360f * i / n, 0);
                    var q = p + rot * Vector3.forward * r;
                    if (!OpenGrass(plan, q, 0.5f)) continue;
                    float tone = Rd(0.84f, 1.08f);
                    m_Kit.Box(q + Vector3.up * 0.03f, new Vector3(half * 2f, 0.05f, slab - 0.08f), rot * Quaternion.Euler(0, Rd(-2.5f, 2.5f), 0), m_Look.Concrete * tone, Surf.Rock, 0.7f);
                }
            }
        }
    }
}
