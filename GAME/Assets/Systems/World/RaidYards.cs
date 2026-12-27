using System.Collections.Generic;
using Dollcov.Core.Progress;
using UnityEngine;

namespace Dollcov.Game
{
    /// <summary>
    /// 넓은 콘크리트 마당 꾸미기: 컨테이너 자리에 칠한 구획선과 녹물, 기름 얼룩, 바퀴 자국, 덧바른 판, 금.
    /// 그리고 화물 컨테이너의 모형(모서리 기둥, 문짝, 빗장, 옆면 표시). 마당 바닥은 겉모습뿐이라 충돌도 길찾기도 바뀌지 않는다.
    /// </summary>
    public partial class RaidWorld
    {
        void DressYards(MapPlan plan)
        {
            if (Snowy) return; // 눈에 덮여 보이지 않는다
            var keep = m_Road;
            m_Road = new System.Random(plan.LookSeed + 41);
            foreach (var i in plan.Items)
                if ((i.Kind == PlanProp.Container || i.Kind == PlanProp.ContainerStack) && !plan.Indoors(i.X, i.Z, 0.3f)) CargoBay(new Vector3(i.X, 0, i.Z), i.Yaw);
            foreach (var r in plan.Paved)
            {
                float w = r.X1 - r.X0, d = r.Z1 - r.Z0;
                if (Mathf.Min(w, d) < 14f) continue;
                for (int n = (int)(w * d / 85f); n > 0; n--)
                {
                    var p = new Vector3(Rd(r.X0 + 2f, r.X1 - 2f), 0, Rd(r.Z0 + 2f, r.Z1 - 2f));
                    float roll = Rd(0, 1);
                    if (!OpenYard(plan, p, 2.5f)) continue;
                    bool town = Town(LayoutAt(p)) && LayoutAt(p) != MapLayout.Factory;
                    if (roll < 0.26f) Slab(p, m_Look.Concrete * (RdC(0.6f) ? Rd(0.72f, 0.84f) : Rd(1.08f, 1.16f)));
                    else if (roll < 0.5f) YardStain(p, town);
                    else if (roll < 0.68f && !town) Tracks(p);
                    else if (roll < 0.86f) Crack(p);
                    else if (roll < 0.92f) Drain(RdC(0.5f), p.x, p.z);
                    else Litter(p + Vector3.up * 0.052f, town);
                }
            }
            // 포장된 땅의 나무는 흙 칸에 심겨 있다
            foreach (var t in plan.Trees())
            {
                var p = new Vector3(t.X, 0, t.Z);
                if (OnPaving(p) && !Snowy) TreePit(p);
            }
            m_Road = new System.Random(plan.LookSeed + 43);
            foreach (var r in plan.Paved) { FrayYard(plan, r); WeatherYard(plan, r); }
            m_Road = keep;
        }

        /// <summary>포장된 땅의 가장자리: 풀밭과 맞닿은 곳에만 풀이 파고들고 부서진 조각이 흩어진다. 길·물·건물·다른 마당과 닿은 곳은 그대로 둔다.</summary>
        void FrayYard(MapPlan plan, PlanRoad r)
        {
            foreach (bool alongX in new[] { true, false })
                foreach (float side in new[] { -1f, 1f })
                {
                    float s0 = alongX ? r.X0 : r.Z0, s1 = alongX ? r.X1 : r.Z1, edge = alongX ? (side < 0f ? r.Z0 : r.Z1) : (side < 0f ? r.X0 : r.X1);
                    for (float s = s0 + Rd(0f, 1f); s < s1; s += Rd(1.1f, 2.6f))
                    {
                        var outer = On(alongX, s, edge + side * 0.9f, 0); var inner = On(alongX, s, edge - side * 0.9f, 0);
                        if (Mathf.Abs(outer.x) > HalfSize - 1f || Mathf.Abs(outer.z) > HalfSize - 1f || OnPaving(outer) || !OpenYard(plan, outer, 0.8f) || !OpenYard(plan, inner, 0.8f)) continue;
                        var p = On(alongX, s, edge + side * Rd(-0.12f, 0.3f), 0.05f);
                        m_Kit.At(p);
                        m_Kit.Patch(p, Rd(0.8f, 1.9f), Rd(0.4f, 0.85f), alongX ? 0f : 90f, 9, 0.35f, m_Look.Grass, Surf.Grass, 1f, m_Road.Next(99999));
                        if (!RdC(0.16f)) continue;
                        float g = Rd(0.14f, 0.34f);
                        m_Kit.Box(On(alongX, s + Rd(-0.6f, 0.6f), edge + side * Rd(0.3f, 0.9f), 0.055f), new Vector3(g * 1.4f, 0.07f, g), Quaternion.Euler(0, Rd(0f, 360f), 0), m_Look.Concrete * Rd(0.8f, 1f), Surf.Concrete, 0.6f);
                    }
                }
        }

        /// <summary>오래 버려진 포장 바닥: 3m 마다 있는 판의 이음새(Surfaces.Concrete 의 무늬와 같은 간격)에 난 풀줄과 풀포기, 넓게 빛바랜 자국.</summary>
        void WeatherYard(MapPlan plan, PlanRoad r)
        {
            float w = r.X1 - r.X0, d = r.Z1 - r.Z0;
            if (Mathf.Min(w, d) < 8f) return;
            for (int n = (int)(w * d / 420f); n > 0; n--)
            {
                var p = new Vector3(Rd(r.X0 + 3f, r.X1 - 3f), 0, Rd(r.Z0 + 3f, r.Z1 - 3f));
                float size = Rd(1.6f, 3.4f), tone = RdC(0.6f) ? Rd(0.86f, 0.93f) : Rd(1.05f, 1.1f);
                if (!OpenYard(plan, p, size)) continue;
                m_Kit.At(p);
                m_Kit.Patch(p + Vector3.up * 0.0385f, size, size * Rd(0.55f, 0.9f), Rd(0f, 360f), 13, 0.3f, m_Look.Pier * tone, Surf.Concrete, 1f, m_Road.Next(99999));
            }
            var green = Color.Lerp(m_Look.Grass, m_Look.Dirt, 0.3f);
            for (int n = (int)(w * d / 75f); n > 0; n--)
            {
                bool alongX = RdC(0.5f);
                float x = Rd(r.X0 + 0.6f, r.X1 - 0.6f), z = Rd(r.Z0 + 0.6f, r.Z1 - 0.6f);
                if (alongX) z = Mathf.Round(z / 3f) * 3f; else x = Mathf.Round(x / 3f) * 3f;
                var p = new Vector3(x, 0, z);
                if (!r.Contains(x, z, -0.4f) || !OpenYard(plan, p, 0.7f)) continue;
                m_Kit.At(p);
                m_Kit.Patch(p + Vector3.up * 0.045f, Rd(0.35f, 1.3f), Rd(0.04f, 0.11f), alongX ? 0f : 90f, 8, 0.35f, green * Rd(0.85f, 1.05f), Surf.Grass, 1f, m_Road.Next(99999));
                if (!RdC(0.3f)) continue;
                float g = Rd(0.14f, 0.3f);
                m_Kit.Blob(p + Vector3.up * 0.06f, new Vector3(g * 1.3f, g * 0.8f, g), Quaternion.Euler(0, Rd(0f, 360f), 0), green * Rd(0.9f, 1.15f), Surf.Leaf, 0.5f, m_Road.Next(99999), 0.2f, true);
            }
        }

        /// <summary>가로수 자리: 돌 테두리를 두른 네모난 흙 칸.</summary>
        void TreePit(Vector3 p)
        {
            const float half = 0.95f;
            m_Kit.At(p);
            m_Kit.Box(p + Vector3.up * 0.043f, new Vector3(half * 2f, 0.012f, half * 2f), Quaternion.identity, m_Look.Dirt * 0.8f, Surf.Dirt, 1f);
            foreach (float s in new[] { -1f, 1f })
            {
                m_Kit.Box(p + new Vector3(0, 0.05f, s * half), new Vector3(half * 2f + 0.16f, 0.09f, 0.16f), Quaternion.identity, m_Look.Concrete * 0.86f, Surf.Concrete, 0.7f);
                m_Kit.Box(p + new Vector3(s * half, 0.05f, 0), new Vector3(0.16f, 0.09f, half * 2f - 0.16f), Quaternion.identity, m_Look.Concrete * 0.86f, Surf.Concrete, 0.7f);
            }
        }

        static bool OpenYard(MapPlan plan, Vector3 p, float pad) =>
            !plan.Indoors(p.x, p.z, pad) && !plan.InWater(p.x, p.z, pad) && !plan.Roads.Exists(q => q.Contains(p.x, p.z, pad))
            && !plan.Rails.Exists(q => q.Contains(p.x, p.z, pad)) && !plan.Ice.Exists(q => q.Contains(p.x, p.z, pad));

        /// <summary>바랜 구획선: 컨테이너보다 조금 넓은 네모와, 문 앞으로 흘러내린 녹물.</summary>
        void CargoBay(Vector3 p, float yaw)
        {
            if (!OnPaving(p)) return;
            m_Kit.At(p);
            var rot = Quaternion.Euler(0, yaw, 0);
            var paint = Color.Lerp(new Color(0.8f, 0.6f, 0.22f), m_Look.Concrete, Rd(0.1f, 0.5f));
            void Line(float x, float z, float w, float d)
            {
                if (!RdC(0.1f)) m_Kit.Box(p + Vector3.up * 0.043f + rot * new Vector3(x, 0, z), new Vector3(w, 0.008f, d), rot, paint, Surf.Asphalt, 0.7f);
            }
            foreach (float s in new[] { -1f, 1f }) { Line(s * 1.55f, 0, 0.11f, 6.9f); Line(0, s * 3.4f, 3f, 0.11f); }
            if (RdC(0.6f))
                m_Kit.Patch(p + Vector3.up * 0.0445f + rot * new Vector3(Rd(-0.7f, 0.7f), 0, -3.2f), Rd(0.4f, 0.9f), Rd(0.4f, 0.8f), yaw, 11, 0.32f, Color.Lerp(m_Look.Concrete, new Color(0.42f, 0.24f, 0.13f), 0.6f), Surf.Concrete, 0.7f, m_Road.Next(99999));
        }

        /// <summary>덧바른 콘크리트 판.</summary>
        void Slab(Vector3 p, Color col)
        {
            m_Kit.At(p);
            m_Kit.Box(p + Vector3.up * 0.0405f, new Vector3(Rd(1.4f, 3.8f), 0.008f, Rd(1.4f, 3.8f)), Quaternion.identity, col, Surf.Concrete, 0.8f);
        }

        /// <summary>기름이 번진 자리: 큰 얼룩과 둘레의 작은 방울.</summary>
        void YardStain(Vector3 p, bool town)
        {
            var col = Color.Lerp(m_Look.Concrete, new Color(0.16f, 0.15f, 0.14f), town ? 0.28f : 0.55f);
            float r = Rd(0.4f, town ? 0.9f : 1.4f);
            Stain(p, col, r);
            for (int k = m_Road.Next(1, 4); k > 0; k--) { float a = Rd(0, 6.28f); Stain(p + new Vector3(Mathf.Cos(a), 0, Mathf.Sin(a)) * (r + Rd(0.15f, 0.6f)), col, Rd(0.08f, 0.25f)); }
        }

        /// <summary>지게차와 짐차가 돌아 나간 굽은 바퀴 자국.</summary>
        void Tracks(Vector3 p)
        {
            var col = Color.Lerp(m_Look.Concrete, new Color(0.18f, 0.18f, 0.18f), Rd(0.3f, 0.5f));
            float yaw = Rd(0, 360), bend = Rd(-9f, 9f);
            for (int k = m_Road.Next(4, 9); k > 0; k--)
            {
                if (!OpenYard(Map.Plan, p, 1.4f) || !OnPaving(p)) return;
                m_Kit.At(p);
                var rot = Quaternion.Euler(0, yaw, 0);
                foreach (float x in new[] { -0.6f, 0.6f }) m_Kit.Box(p + Vector3.up * 0.0435f + rot * new Vector3(x, 0, 0), new Vector3(0.17f, 0.005f, 1.12f), rot, col, Surf.Concrete, 0.7f);
                p += rot * Vector3.forward; yaw += bend;
            }
        }

        /// <summary>화물 컨테이너 하나. 문은 -z 쪽. 색과 갈래마다 그물 하나를 함께 쓴다.</summary>
        void BuildCargoBox(Transform root, Fr f, Color col)
        {
            if (!Surfaces.Available) { Tall(root, f, 2.45f, 2.6f, 6f, col, Surf.Metal, "화물 컨테이너"); return; }
            int v = Mathf.Abs(Mathf.RoundToInt(f.P.x * 7f) * 31 + Mathf.RoundToInt(f.P.z * 7f) * 17 + Mathf.RoundToInt(f.P.y)) % 4;
            int tone = System.Array.IndexOf(s_PortCargo, col);
            if (tone < 0) tone = s_PortCargo.Length + Mathf.Max(0, System.Array.IndexOf(s_Cargo, col));
            var g = Group(root, f, "화물 컨테이너");
            foreach (var (s, mesh) in CargoMeshes(-1 - (tone * 4 + v), col, v))
            {
                var go = new GameObject(s.ToString());
                go.transform.SetParent(g, false);
                go.AddComponent<MeshFilter>().sharedMesh = mesh;
                var mr = go.AddComponent<MeshRenderer>();
                mr.sharedMaterial = Surfaces.Painted(s);
                mr.lightProbeUsage = UnityEngine.Rendering.LightProbeUsage.Off;
                mr.reflectionProbeUsage = UnityEngine.Rendering.ReflectionProbeUsage.Off;
            }
            var box = g.gameObject.AddComponent<BoxCollider>();
            box.center = new Vector3(0, 1.3f, 0);
            box.size = new Vector3(2.45f, 2.6f, 6f);
            g.gameObject.AddComponent<SurfaceTag>().Surf = Surf.Metal;
        }

        List<(Surf surf, Mesh mesh)> CargoMeshes(int key, Color col, int v)
        {
            if (m_Molds.TryGetValue(key, out var list)) return list;
            var m = new Mold { V = v };
            Color frame = col * 0.78f, bar = Color.Lerp(col, new Color(0.62f, 0.62f, 0.6f), 0.6f), rust = new Color(0.4f, 0.23f, 0.13f), pale = new Color(0.82f, 0.81f, 0.76f);
            m.B(0, 1.32f, 0, 2.37f, 2.44f, 5.9f, col, Surf.Metal, 0, 0, 0, 1f);
            foreach (float x in new[] { -1.15f, 1.15f })
            {
                foreach (float z in new[] { -2.92f, 2.92f }) m.B(x, 1.3f, z, 0.15f, 2.6f, 0.16f, frame);
                foreach (float y in new[] { 0.09f, 2.53f }) m.B(x, y, 0, 0.14f, 0.14f, 5.75f, frame);
                // 지게차 발 구멍
                foreach (float z in new[] { -0.8f, 0.8f }) m.B(x * 1.055f, 0.1f, z, 0.03f, 0.11f, 0.4f, new Color(0.1f, 0.1f, 0.1f), Surf.Metal, 0, 0, 0, 0f);
            }
            foreach (float z in new[] { -2.93f, 2.93f }) foreach (float y in new[] { 0.09f, 2.53f }) m.B(0, y, z, 2.2f, 0.14f, 0.14f, frame);
            // 문짝 둘과 빗장 넷
            m.B(0, 1.31f, -2.965f, 0.035f, 2.3f, 0.03f, new Color(0.12f, 0.12f, 0.12f), Surf.Metal, 0, 0, 0, 0f);
            foreach (float x in new[] { -0.82f, -0.32f, 0.32f, 0.82f })
            {
                m.C(x, 1.31f, -2.985f, 2.36f, 0.028f, 0.028f, bar, Surf.Metal, 0, 0, 6);
                m.B(x + (x < 0 ? 0.13f : -0.13f), 1.08f, -3f, 0.3f, 0.05f, 0.03f, bar * 0.8f);
            }
            // 옆면 표시: 상표 네모, 띠, 번호
            foreach (float s in new[] { -1f, 1f })
            {
                float x = s * 1.2f;
                for (int k = 0; k < 4; k++) m.B(x, 2.18f, s * (1.7f + k * 0.24f), 0.012f, 0.2f, k == 2 ? 0.08f : 0.16f, pale * 0.95f, Surf.Plaster, 0, 0, 0, 0.4f);
                if (v == 0) m.B(x, 1.35f, 0, 0.012f, 0.34f, 5.6f, pale, Surf.Plaster);
                else if (v == 1) { m.B(x, 1.4f, s * -0.6f, 0.012f, 0.95f, 0.95f, pale, Surf.Plaster, 45); m.B(x * 1.004f, 1.4f, s * -0.6f, 0.012f, 0.55f, 0.55f, col * 0.8f, Surf.Metal, 45); }
                else if (v == 2) for (int k = 0; k < 5; k++) m.B(x, 1.45f, s * (-1.7f + k * 0.62f), 0.012f, 0.62f, k % 2 == 0 ? 0.42f : 0.3f, pale, Surf.Plaster);
                if (v == 3 || v == 1) for (int k = 0; k < 4; k++) m.B(x, 0.3f + k % 3 * 0.12f, -2.2f + k * 1.35f, 0.01f, 0.35f + k % 2 * 0.4f, 0.3f + k % 3 * 0.2f, Color.Lerp(col, rust, 0.75f), Surf.Metal, 0, 0, 0, 1f);
            }
            // 지붕: 골과 녹
            for (int k = 0; k < 9; k++) m.B(0, 2.55f, -2.4f + k * 0.6f, 2.1f, 0.03f, 0.1f, col * 0.88f);
            if (v != 0) for (int k = 0; k < v; k++) m.S(-0.6f + (k * 7 + v * 3) % 5 * 0.3f, 2.545f, -2f + (k * 5 + v * 4) % 9 * 0.5f, 0.35f + (k + v) % 3 * 0.25f, 0.03f, 0.5f + (k * 2 + v) % 3 * 0.4f, Color.Lerp(col, rust, 0.3f + k * 0.1f), Surf.Metal, 0.3f, false, v * 5 + k);
            list = new List<(Surf, Mesh)>();
            foreach (var kv in m.Parts)
            {
                var mesh = kv.Value.Bake("거푸집 컨테이너");
                mesh.UploadMeshData(true);
                m_Meshes.Add(mesh);
                list.Add((kv.Key, mesh));
            }
            return m_Molds[key] = list;
        }
    }
}
