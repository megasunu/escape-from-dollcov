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
            if (Snowy) return; // 눈에 덮여 보이지 않는다
            var keep = m_Road;
            m_Road = new System.Random(plan.LookSeed + 29);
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
            m_Road = keep;
        }

        /// <summary>그 자리가 풀밭인지: 길·포장·물·건물 위에는 덧칠하지 않는다.</summary>
        bool OpenGrass(MapPlan plan, Vector3 p, float pad) =>
            !OnPaving(p) && !plan.Indoors(p.x, p.z, pad) && !plan.InWater(p.x, p.z, pad)
            && !plan.Roads.Exists(q => q.Contains(p.x, p.z, pad)) && !plan.Rails.Exists(q => q.Contains(p.x, p.z, pad));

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
