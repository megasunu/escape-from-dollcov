using Dollcov.Core.Progress;
using UnityEngine;

namespace Dollcov.Game
{
    /// <summary>
    /// 눈 덮인 지도: 겉면 셰이더에 넘기는 눈 지도(어디에 어느 높이부터 눈이 쌓이는지), 길가 눈더미, 얼어붙은 호수, 활주로 표시, 내리는 눈.
    /// 모두 겉모습뿐이라 충돌과 길찾기는 바뀌지 않는다.
    /// </summary>
    public partial class RaidWorld
    {
        const int SnowSize = 1024;
        static readonly int s_SnowMask = Shader.PropertyToID("_SnowMask"), s_SnowArea = Shader.PropertyToID("_SnowArea");
        static readonly Color s_Snow = new Color(0.84f, 0.88f, 0.94f);

        Texture2D m_SnowMask;

        bool Snowy => Map.Layout == MapLayout.Snow;

        /// <summary>눈 지도를 만들어 건다. 눈 없는 지도에서는 꺼 둔다.</summary>
        void LaySnow()
        {
            Shader.SetGlobalVector(s_SnowArea, Vector4.zero);
            bool rain = Weather == Weather.Rain;
            if ((!Snowy && !rain) || !Surfaces.Available) return;
            gameObject.AddComponent<Snowfall>().World = this;
            if (Map.Plan == null) return;
            var plan = Map.Plan;
            float area = HalfSize * 2f + 20f, cell = area / SnowSize;
            var px = new Color32[SnowSize * SnowSize];
            void Paint(float x0, float z0, float x1, float z1, Color32 c)
            {
                int I(float v) => Mathf.Clamp(Mathf.RoundToInt((v + area * 0.5f) / cell), 0, SnowSize);
                int ax = I(x0), bx = I(x1), az = I(z0), bz = I(z1);
                for (int z = az; z < bz; z++)
                    for (int x = ax; x < bx; x++) px[z * SnowSize + x] = c;
            }
            // 네 번째 값(알파)은 물과 발자국 길에만 준다: 그 밖의 맨땅은 셰이더가 늘 눈으로 덮는다
            // 치운 바닥: 0.25m 아래에는 눈이 얼룩으로만 남는다 (차 지붕이나 상자 위에는 쌓인다)
            var cleared = new Color32(4, 255, 0, 0);
            foreach (var q in plan.Paved) Paint(q.X0, q.Z0, q.X1, q.Z1, cleared);
            // 흙길은 물이 스며들어, 비가 와도 웅덩이가 작고 옅게 고인다 (초록 값이 낮으면 포장이 아닌 바닥)
            foreach (var q in plan.Roads) Paint(q.X0, q.Z0, q.X1, q.Z1, rain && q.Dirt ? new Color32(cleared.r, 51, cleared.b, 0) : cleared);
            // 눈 위의 발자국 길: 새 눈을 걷고, 다져진 눈은 RaidWear 의 SnowPath 가 그린다
            if (Snowy)
                foreach (var l in plan.Paths)
                    foreach (var p in l) Paint(p.X - 0.55f, p.Z - 0.55f, p.X + 0.55f, p.Z + 0.55f, new Color32(4, 40, 0, 255));
            foreach (var q in plan.Ice) Paint(q.X0, q.Z0, q.X1, q.Z1, new Color32(4, 200, 0, 0));
            foreach (var q in plan.Waters) Paint(q.X0, q.Z0, q.X1, q.Z1, new Color32(4, 0, 0, 255));
            // 실내에는 쌓이지 않고 지붕 위에만 쌓인다
            foreach (var b in plan.Buildings) Paint(b.X0, b.Z0, b.X1, b.Z1, new Color32((byte)Mathf.Min(255, Mathf.RoundToInt((b.Height + 0.12f) / 16f * 255f)), 0, 0, 0));
            // 바람에 쓸린 무늬: 되풀이되지 않는 큰 얼룩과 작은 얼룩을 b 에 담는다
            float seed = plan.LookSeed % 97 * 3.1f;
            for (int z = 0; z < SnowSize; z++)
                for (int x = 0; x < SnowSize; x++)
                {
                    float u = x * cell, v = z * cell;
                    float n = Mathf.PerlinNoise(u * 0.031f + seed, v * 0.026f) * 0.5f + Mathf.PerlinNoise(u * 0.095f, v * 0.12f + seed) * 0.32f + Mathf.PerlinNoise(u * 0.31f + 7f, v * 0.29f + seed) * 0.18f;
                    int i = z * SnowSize + x;
                    px[i].b = (byte)Mathf.Clamp(Mathf.RoundToInt(n * 255f), 0, 255);
                }
            m_SnowMask = new Texture2D(SnowSize, SnowSize, TextureFormat.RGBA32, false, true) { name = "눈 지도", wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Bilinear };
            m_SnowMask.SetPixels32(px);
            m_SnowMask.Apply(false, true);
            Shader.SetGlobalTexture(s_SnowMask, m_SnowMask);
            Shader.SetGlobalVector(s_SnowArea, new Vector4(1f / area, Snowy ? 1f : 0f, rain ? 1f : 0f, 0));
        }

        void ClearSnow()
        {
            foreach (var s in GetComponents<Snowfall>()) Destroy(s);
            if (m_SnowMask == null) return;
            // 다음 전장이 이미 눈을 깔았으면 그대로 둔다
            if (Current == this || Current == null) Shader.SetGlobalVector(s_SnowArea, Vector4.zero);
            Destroy(m_SnowMask);
            m_SnowMask = null;
        }

        /// <summary>길섶에 밀어 놓은 눈 둔덕. 밟고 지나갈 수 있게 낮고 넓적하다.</summary>
        void SnowBank(bool alongX, float s, float len, float edge, float side)
        {
            for (float q = Rd(0.3f, 1.4f); q < len; q += Rd(1.6f, 3.6f))
            {
                var p = On(alongX, s + q, edge + side * Rd(0.15f, 0.7f), 0f);
                if (OnPaving(p) || Map.Plan.Indoors(p.x, p.z, 0.6f)) continue;
                m_Kit.At(p);
                float w = Rd(1.5f, 3.4f);
                m_Kit.Blob(p, new Vector3(w, Rd(0.16f, 0.36f), Rd(0.8f, 1.5f)), Quaternion.Euler(0, (alongX ? 0f : 90f) + Rd(-12f, 12f), 0), s_Snow * Rd(0.94f, 1f), Surf.Plaster, 0.3f, m_Road.Next(99999), 0.16f, false);
            }
        }

        /// <summary>얼어붙은 호수: 푸르스름한 얼음판, 흰 금, 둘레의 눈.</summary>
        void BuildIce(MapPlan plan)
        {
            if (plan.Ice.Count == 0) return;
            if (m_Road == null) m_Road = new System.Random(plan.LookSeed + 13);
            m_Kit.Shadow = false;
            var ice = new Color(0.5f, 0.64f, 0.72f);
            for (int n = 0; n < plan.Ice.Count; n++)
            {
                var r = plan.Ice[n];
                float w = r.X1 - r.X0, d = r.Z1 - r.Z0;
                Flat(Surfaces.Paint(Prim.Box(transform, new Vector3((r.X0 + r.X1) * 0.5f, 0.012f, (r.Z0 + r.Z1) * 0.5f), new Vector3(w, 0.02f, d), ice, false, "얼음"), Surf.Plaster, ice));
                // 금: 몇 번 꺾이며 뻗는다
                for (int i = (int)(w * d / 45f); i > 0; i--)
                {
                    var p = new Vector3(Rd(r.X0 + 1f, r.X1 - 1f), 0.026f, Rd(r.Z0 + 1f, r.Z1 - 1f));
                    float yaw = Rd(0, 360);
                    for (int k = m_Road.Next(2, 6); k > 0; k--)
                    {
                        float len = Rd(0.7f, 2.4f);
                        var dir = Quaternion.Euler(0, yaw, 0) * Vector3.forward;
                        var c = p + dir * len * 0.5f;
                        if (!r.Contains(c.x, c.z, -0.5f)) break;
                        m_Kit.At(c);
                        m_Kit.Box(c, new Vector3(Rd(0.02f, 0.06f), 0.004f, len), Quaternion.Euler(0, yaw, 0), new Color(0.78f, 0.87f, 0.92f), Surf.Plaster, 0f);
                        p += dir * len;
                        yaw += Rd(-55f, 55f);
                    }
                }
                // 물가: 눈이 얼음 위로 들쭉날쭉 번진다 (눈 없는 지도의 얼음판은 스케이트장이다)
                for (int e = 0; Snowy && e < 4; e++)
                {
                    bool alongX = e < 2;
                    float side = e % 2 == 0 ? -1f : 1f, line = e == 0 ? r.Z0 : e == 1 ? r.Z1 : e == 2 ? r.X0 : r.X1;
                    float from = alongX ? r.X0 : r.Z0, to = alongX ? r.X1 : r.Z1;
                    for (float s = from; s < to; s += Rd(1.2f, 2.4f))
                    {
                        var outside = On(alongX, s, line + side * 0.6f, 0);
                        if (plan.Ice.Exists(q => q.Contains(outside.x, outside.z, 0f))) continue;
                        var p = On(alongX, s, line + side * Rd(-0.7f, 0.3f), 0.03f + Rd(0f, 0.004f));
                        m_Kit.At(p);
                        m_Kit.Patch(p, Rd(1.3f, 2.6f), Rd(0.8f, 1.7f), alongX ? 0f : 90f, 11, 0.3f, s_Snow * 0.97f, Surf.Plaster, 0.3f, m_Road.Next(99999));
                    }
                }
            }
            m_Kit.Shadow = true;
        }

        /// <summary>활주로: 양 끝의 빗살 무늬, 가운데 끊긴 줄, 가장자리 줄, 착지 자리와 바퀴 자국, 옆 등.</summary>
        void DressRunway(PlanRoad r)
        {
            bool alongX = r.X1 - r.X0 > r.Z1 - r.Z0;
            float s0 = alongX ? r.X0 : r.Z0, s1 = alongX ? r.X1 : r.Z1, u0 = alongX ? r.Z0 : r.X0, u1 = alongX ? r.Z1 : r.X1;
            float mid = (u0 + u1) * 0.5f, half = (u1 - u0) * 0.5f;
            var white = new Color(0.8f, 0.8f, 0.78f);
            Color Worn(float a, float b) => Color.Lerp(white, m_Look.Asphalt, Rd(a, b));
            foreach (float end in new[] { -1f, 1f })
            {
                float at = end < 0 ? s0 : s1;
                for (int i = 0; i < 6; i++)
                    foreach (float side in new[] { -1f, 1f }) Mark(alongX, at - end * 11f, mid + side * (2f + i * (half - 3.4f) / 6f), 14f, 1f, Worn(0f, 0.4f));
                foreach (float side in new[] { -1f, 1f })
                {
                    Mark(alongX, at - end * 62f, mid + side * half * 0.42f, 22f, 2.6f, Worn(0.05f, 0.4f));
                    for (int i = 0; i < 3; i++) Mark(alongX, at - end * 100f, mid + side * (half * 0.3f + i * 1.6f), 12f, 0.8f, Worn(0.05f, 0.45f));
                }
                for (int i = 0; i < 26; i++)
                    Mark(alongX, at - end * Rd(40f, 120f), mid + (RdC(0.5f) ? 1f : -1f) * Rd(1.6f, 3.6f), Rd(6f, 18f), Rd(0.25f, 0.45f), m_Look.Asphalt * Rd(0.5f, 0.75f));
            }
            for (float s = s0 + 28f; s < s1 - 34f; s += 13f) Mark(alongX, s + 3.5f, mid, 7f, 0.6f, Worn(0f, 0.4f));
            for (float s = s0; s < s1; s += 10f)
                foreach (float side in new[] { -1f, 1f }) Mark(alongX, s + 5f, mid + side * (half - 0.7f), 9.9f, 0.3f, Worn(0.05f, 0.5f));
            // 옆 등
            for (float s = s0 + 6f; s < s1; s += 18f)
                foreach (float side in new[] { -1f, 1f })
                {
                    var p = On(alongX, s, mid + side * (half - 0.15f), 0f);
                    m_Kit.At(p);
                    m_Kit.Cyl(p + Vector3.up * 0.09f, Quaternion.identity, 0.18f, 0.12f, 0.09f, 8, new Color(0.72f, 0.56f, 0.2f), Surf.Metal);
                    m_Kit.Blob(p + Vector3.up * 0.2f, new Vector3(0.14f, 0.12f, 0.14f), Quaternion.identity, new Color(0.95f, 0.93f, 0.8f), Surf.Plaster, 0f, 1, 0f, true);
                }
            foreach (float side in new[] { -1f, 1f })
                for (float s = s0; s < s1; s += 8f)
                {
                    float c = s + 4f, e = side < 0 ? u0 : u1;
                    var o = On(alongX, c, e + side * 1f, 0f);
                    if (!OnRoadPlan(o)) SnowBank(alongX, s, 8f, e, side);
                }
        }

        bool OnRoadPlan(Vector3 p) => Map.Plan.Roads.Exists(q => q.Contains(p.x, p.z, 1f));
    }

    /// <summary>
    /// 내리는 눈: 눈송이를 담은 네모 덩어리 셋을 카메라가 보는 자리 둘레에서 되풀이해 흘려보낸다.
    /// 눈송이마다 계산하지 않으므로 거의 공짜다. 주인공이 실내에 있으면 옅어진다.
    /// </summary>
    public sealed class Snowfall : MonoBehaviour
    {
        const float Span = 26f, Tall = 13f;
        const int Flakes = 420;

        public RaidWorld World;
        Mesh m_Mesh;
        Material m_Mat;
        float m_Show = 1f, m_Travel;
        MaterialPropertyBlock m_Block;

        void Start()
        {
            var sh = Shader.Find("Dollcov/Snowfall");
            if (sh == null) { enabled = false; return; }
            m_Mat = new Material(sh);
            m_Block = new MaterialPropertyBlock();
            var rng = new System.Random(77);
            float R() => (float)rng.NextDouble();
            var v = new Vector3[Flakes * 4];
            var uv = new Vector4[Flakes * 4];
            var t = new int[Flakes * 6];
            for (int i = 0; i < Flakes; i++)
            {
                var p = new Vector3(R() * Span, R() * Tall, R() * Span);
                float size = 0.02f + R() * R() * 0.045f, sway = R() * 6.28f;
                for (int k = 0; k < 4; k++)
                {
                    v[i * 4 + k] = p;
                    uv[i * 4 + k] = new Vector4(k == 0 || k == 3 ? -1f : 1f, k < 2 ? -1f : 1f, size, sway);
                }
                t[i * 6] = i * 4; t[i * 6 + 1] = i * 4 + 1; t[i * 6 + 2] = i * 4 + 2;
                t[i * 6 + 3] = i * 4; t[i * 6 + 4] = i * 4 + 2; t[i * 6 + 5] = i * 4 + 3;
            }
            m_Mesh = new Mesh { name = "눈송이", vertices = v, triangles = t };
            m_Mesh.SetUVs(0, uv);
            m_Mesh.bounds = new Bounds(Vector3.zero, Vector3.one * 4000f);
        }

        void OnDestroy()
        {
            if (m_Mesh != null) Destroy(m_Mesh);
            if (m_Mat != null) Destroy(m_Mat);
        }

        static readonly Snd s_Thunder = new Snd("amb.thunder.0", "amb.thunder.1") { Bus = SfxBus.Ambience, Pitch = 0.1f, VolJitter = 0.2f, Ref = 70f, Max = 260f, Limit = 2, Priority = 0.8f };
        float m_NextBolt = -1f, m_Bolt = -10f, m_Rumble = -1f;

        /// <summary>번개와 천둥: 두 번 깜박이고, 먼 번개일수록 늦고 작게 울린다.</summary>
        void Storm()
        {
            float now = Time.time;
            if (m_NextBolt < 0f) m_NextBolt = now + Random.Range(8f, 25f);
            if (now >= m_NextBolt)
            {
                m_NextBolt = now + Random.Range(18f, 55f);
                m_Bolt = now;
                m_Rumble = now + Random.Range(0.5f, 3f);
            }
            float t = now - m_Bolt;
            if (t < 1f)
            {
                float k = Mathf.Max(Mathf.Clamp01(1f - t / 0.12f), t > 0.18f ? Mathf.Clamp01(1f - (t - 0.18f) / 0.35f) * 0.8f : 0f);
                SceneLighting.Flash(k * 0.6f);
            }
            if (m_Rumble > 0f && now >= m_Rumble)
            {
                float far = m_Rumble - m_Bolt;
                m_Rumble = -1f;
                var dir = Random.insideUnitCircle.normalized;
                Sfx.Play(s_Thunder, Sfx.EarPos + new Vector3(dir.x, 0, dir.y) * (30f + far * 30f), 1f);
            }
        }

        void OnDisable() => SceneLighting.EndFlash();

        void LateUpdate()
        {
            if (m_Mesh == null || World == null || World.Player == null) return;
            if (World.Weather == Weather.Rain && World.Ready && Time.timeScale > 0f) Storm();
            var p = World.Player.transform.position;
            bool inside = World.Map.Plan != null && World.Map.Plan.Indoors(p.x, p.z, 0f);
            m_Show = Mathf.MoveTowards(m_Show, inside ? 0f : 1f, Time.deltaTime * 1.5f);
            if (m_Show <= 0.01f) return;
            // 셰이더가 주인공 둘레의 네모 안으로 눈송이를 되돌린다 (카메라는 비스듬히 위에서 보므로 앞쪽으로 넓게)
            m_Block.SetVector("_Center", new Vector4(p.x, 0, p.z, m_Show));
            m_Block.SetVector("_Box", new Vector4(Span, Tall, Span, 0));
            m_Block.SetColor("_Color", Color.Lerp(new Color(0.96f, 0.97f, 1f, 0.9f), new Color(0.4f, 0.44f, 0.55f, 0.9f), World.Darkness));
            var w = World.Weather;
            if (w == Weather.Rain)
            {
                // 빗줄기: 떨어지는 쪽으로 길게 늘인 가는 선
                m_Block.SetColor("_Color", Color.Lerp(new Color(0.72f, 0.78f, 0.86f, 0.5f), new Color(0.36f, 0.42f, 0.55f, 0.5f), World.Darkness));
                for (int i = 0; i < 3; i++)
                {
                    var fall = new Vector3(1.6f + i * 0.4f, -17f - i * 2.5f, -1.1f);
                    var dir = fall.normalized * (0.3f + i * 0.06f);
                    m_Block.SetVector("_Streak", new Vector4(dir.x, dir.y, dir.z, 0.22f));
                    m_Block.SetVector("_Drift", new Vector4(fall.x, fall.y, fall.z, i * 7.3f));
                    Graphics.DrawMesh(m_Mesh, Matrix4x4.identity, m_Mat, 0, null, 0, m_Block, false, false);
                }
                return;
            }
            bool storm = w == Weather.Blizzard;
            float push = storm ? 5.5f + 1.5f * Mathf.Sin(Time.time * 0.23f) : 1f;
            m_Travel += Time.deltaTime * push;
            m_Block.SetVector("_Streak", storm ? new Vector4(0.1f, -0.03f, -0.05f, 1.1f) : new Vector4(0, 0, 0, 1));
            int layers = storm ? 6 : 3;
            for (int i = 0; i < layers; i++)
            {
                float t = i % 3;
                // 바람 세기가 오르내려도 눈송이가 튀지 않게 흘러간 거리를 쌓아 넘긴다
                m_Block.SetVector("_Shift", new Vector4((1.4f + t * 0.5f) * m_Travel, 0, (-0.7f + t * 0.2f) * m_Travel, 0));
                m_Block.SetVector("_Drift", new Vector4(0, (-1.5f - t * 0.45f) * (storm ? 2.2f : 1f), 0, i * 7.3f));
                Graphics.DrawMesh(m_Mesh, Matrix4x4.identity, m_Mat, 0, null, 0, m_Block, false, false);
            }
        }
    }
}
