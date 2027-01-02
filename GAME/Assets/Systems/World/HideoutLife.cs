using System.Collections.Generic;
using Dollcov.Core.Progress;
using UnityEngine;
using UnityEngine.Rendering;

namespace Dollcov.Game
{
    /// <summary>
    /// 걸어 다니는 은신처 한 층의 살아 있는 것을 그린다. 움직이는 천과 바늘과 새는 그물 하나(Dollcov/Stir), 불과 김과 연기도 그물 하나(Dollcov/Plume),
    /// 비나 눈은 오는 날에만 그물 하나(Dollcov/Snowfall)다. 모두 그림자가 없고, 움직임은 셰이더가 셈하므로 한 번 만들면 벽이 숨을 때만 손댄다.
    /// 무엇이 어디에 있는지는 규칙(<see cref="HideoutStir"/>)이 정한다.
    /// </summary>
    [DefaultExecutionOrder(1001)]
    public sealed class HideoutLife : MonoBehaviour
    {
        static readonly int s_Wind = Shader.PropertyToID("_LiveWind"), s_Eye = Shader.PropertyToID("_LiveEye"), s_Fire = Shader.PropertyToID("_LiveFire");
        const int Drops = 760;

        public HideoutSky Sky;
        /// <summary>벽 묶음의 차례대로, 숨었는지 물어볼 벽.</summary>
        public readonly List<Occluder> Walls = new List<Occluder>();
        public Transform Me;

        HideoutStir m_Stir;
        Mesh m_Mesh, m_Puffs, m_Rain;
        Material m_PuffMat, m_RainMat;
        ulong m_Hid;
        float m_Blow;
        MaterialPropertyBlock m_Block;
        Vector4 m_Center, m_Box;
        readonly List<int> m_Show = new List<int>();

        /// <summary>움직이는 것을 (다시) 짓는다. 가구를 옮기면 통째로 다시 부른다.</summary>
        public void Show(HideoutStir stir)
        {
            m_Stir = stir;
            m_Hid = 0;
            if (RaidWorld.StirMat != null && stir.Mesh.T.Count > 0)
            {
                var next = RaidWorld.StirBake(stir.Mesh, "은신처의 움직이는 것", true);
                // 맴도는 새처럼 멀리 도는 것도 화면 가장자리에서 사라지지 않게
                var box = next.bounds; box.Expand(16f); next.bounds = box;
                var f = GetComponent<MeshFilter>();
                if (f == null) { RaidWorld.StirRenderer(gameObject, next, false); }
                else f.sharedMesh = next;
                if (m_Mesh != null) Destroy(m_Mesh);
                m_Mesh = next;
            }
            BuildPuffs(stir.Plumes);
        }

        // ── 불과 김 ───────────────────────────

        void BuildPuffs(List<HidePlume> plumes)
        {
            if (m_PuffMat == null)
            {
                var sh = Shader.Find("Dollcov/Plume");
                if (sh == null || !Surfaces.Available) return;
                m_PuffMat = new Material(sh) { name = "은신처의 불과 김", mainTexture = Surfaces.Noise };
                m_Puffs = new Mesh { name = "은신처의 불과 김" };
            }
            var v = new List<Vector3>(); var dir = new List<Vector3>(); var uv = new List<Vector4>(); var set = new List<Vector4>(); var c = new List<Color>(); var t = new List<int>();
            bool linear = QualitySettings.activeColorSpace == ColorSpace.Linear;
            foreach (var q in plumes)
            {
                int n = 0;
                foreach (var s in HideoutStir.Puffs(q.Kind))
                {
                    var tint = new Color(s.R, s.G, s.B);
                    if (linear) tint = tint.linear;
                    tint.a = s.A;
                    for (int i = 0; i < s.Count; i++, n++)
                    {
                        // 불꽃은 불 창을 따라 옆으로 늘어서고, 나머지는 둥글게 흩어진다
                        float id = LivingRules.Pick(q.At.X, q.At.Z, 100 + n, 1000) * 0.001f, turn = id * 44f, off = s.Spread * Mathf.Sqrt(Mathf.Repeat(id * 7.7f, 1f));
                        var at = new Vector3(q.At.X, q.At.Y + s.Lift, q.At.Z);
                        if (s.Kind == PuffKind.Flame) at += Vector3.Cross(Vector3.up, new Vector3(q.Dir.X, 0f, q.Dir.Z)).normalized * (s.Spread * ((i + 0.5f) / s.Count * 2f - 1f));
                        else at += new Vector3(Mathf.Cos(turn) * off, 0f, Mathf.Sin(turn) * off);
                        int b = v.Count;
                        for (int k = 0; k < 4; k++)
                        {
                            v.Add(at); c.Add(tint); dir.Add(new Vector3(q.Dir.X, q.Dir.Y, q.Dir.Z));
                            uv.Add(new Vector4(k < 2 ? -1f : 1f, k == 1 || k == 2 ? 1f : -1f, (i + 0.35f * id) / s.Count, id));
                            set.Add(new Vector4((int)s.Kind, s.Size, s.Rise, s.Life));
                        }
                        t.Add(b); t.Add(b + 1); t.Add(b + 2); t.Add(b); t.Add(b + 2); t.Add(b + 3);
                    }
                }
            }
            m_Puffs.Clear();
            if (v.Count == 0) return;
            m_Puffs.SetVertices(v); m_Puffs.SetColors(c);
            m_Puffs.SetUVs(0, uv); m_Puffs.SetUVs(1, set); m_Puffs.SetUVs(2, dir);
            m_Puffs.SetTriangles(t, 0, false);
            m_Puffs.bounds = new Bounds(Vector3.zero, Vector3.one * 4000f);
        }

        // ── 비와 눈 ───────────────────────────

        /// <summary>집 밖에만 내리는 비나 눈. 방울마다 떨어질 자리를 집을 비켜 정해 두므로 지붕을 걷어 낸 방 안으로 들지 않는다 (옥상에는 내린다).</summary>
        public void Pour(FloorPlan plan, List<FacadeRect> foot, bool roof)
        {
            var sh = Shader.Find("Dollcov/Snowfall");
            if (sh == null) return;
            const float Reach = 13f, Tall = 9f;
            float x0 = plan.MinX - Reach, z0 = plan.MinZ - Reach, w = plan.MaxX - plan.MinX + Reach * 2f, d = plan.MaxZ - plan.MinZ + Reach * 2f;
            m_RainMat = new Material(sh);
            m_Block = new MaterialPropertyBlock();
            var rng = new System.Random(311);
            float R() => (float)rng.NextDouble();
            var v = new List<Vector3>(); var uv = new List<Vector4>(); var t = new List<int>();
            for (int i = 0; i < Drops; i++)
            {
                var p = new Vector3(x0 + R() * w, R() * Tall, z0 + R() * d);
                bool inside = false;
                if (!roof) foreach (var q in foot) inside |= p.x > q.U0 - 0.9f && p.x < q.U1 + 0.9f && p.z > q.Y0 - 0.9f && p.z < q.Y1 + 0.9f;
                if (inside) continue;
                float size = 0.022f + R() * R() * 0.04f, sway = R() * 6.28f;
                int b = v.Count;
                for (int k = 0; k < 4; k++) { v.Add(p); uv.Add(new Vector4(k == 0 || k == 3 ? -1f : 1f, k < 2 ? -1f : 1f, size, sway)); }
                t.Add(b); t.Add(b + 1); t.Add(b + 2); t.Add(b); t.Add(b + 2); t.Add(b + 3);
            }
            m_Rain = new Mesh { name = Sky.Snowy ? "눈송이" : "빗줄기" };
            m_Rain.SetVertices(v); m_Rain.SetUVs(0, uv); m_Rain.SetTriangles(t, 0, false);
            m_Rain.bounds = new Bounds(Vector3.zero, Vector3.one * 4000f);
            m_Center = new Vector4(x0 + w * 0.5f, 0f, z0 + d * 0.5f, 1f); m_Box = new Vector4(w, Tall, d, 0f);
        }

        void DrawRain()
        {
            if (m_Rain == null) return;
            m_Block.SetVector("_Center", m_Center);
            m_Block.SetVector("_Box", m_Box);
            m_Block.SetVector("_Shift", Vector4.zero);
            if (Sky.Snowy)
            {
                m_Block.SetColor("_Color", Color.Lerp(new Color(0.95f, 0.96f, 1f, 0.9f), new Color(0.45f, 0.5f, 0.62f, 0.85f), Sky.Dark));
                m_Block.SetVector("_Streak", new Vector4(0f, 0f, 0f, 1.2f));
                m_Block.SetVector("_Drift", new Vector4(0f, -1.1f, 0f, 0f));
            }
            else
            {
                m_Block.SetColor("_Color", Color.Lerp(new Color(0.72f, 0.78f, 0.86f, 0.5f), new Color(0.36f, 0.42f, 0.55f, 0.5f), Sky.Dark));
                m_Block.SetVector("_Streak", new Vector4(0f, -0.34f, 0f, 0.22f));
                m_Block.SetVector("_Drift", new Vector4(0f, -16f, 0f, 0f));
            }
            Graphics.DrawMesh(m_Rain, Matrix4x4.identity, m_RainMat, 0, null, 0, m_Block, false, false);
        }

        // ── 틀마다 ────────────────────────────

        void LateUpdate()
        {
            if (Sky == null) return;
            // 방 안의 천은 살랑거릴 만큼만, 바깥은 날씨만큼 분다
            float gust = Mathf.Min(0.55f, LivingRules.Gust(Sky.Weather) * 0.7f) * (0.6f + 0.8f * Mathf.PerlinNoise(Time.time * 0.17f, 3.1f));
            m_Blow += Time.deltaTime * gust * 1.6f;
            var me = Me != null ? Me.position : Vector3.zero;
            Shader.SetGlobalVector(s_Wind, new Vector4(SkyRules.WindX, SkyRules.WindZ, gust, m_Blow));
            Shader.SetGlobalVector(s_Eye, new Vector4(me.x, me.y + 1.1f, me.z, 70f));
            Shader.SetGlobalVector(s_Fire, new Vector4(0.9f, 1f, 0f, 0f));
            HideWithWalls();
            if (m_PuffMat != null && m_Puffs.vertexCount > 0) Graphics.DrawMesh(m_Puffs, Matrix4x4.identity, m_PuffMat, 0, null, 0, null, ShadowCastingMode.Off, false);
            DrawRain();
        }

        /// <summary>숨은 벽에 달린 커튼과 바늘을 그물에서 뺀다 (숨은 벽이 달라질 때만).</summary>
        void HideWithWalls()
        {
            if (m_Mesh == null) return;
            ulong hid = 0;
            for (int i = 0; i < Walls.Count && i < 64; i++) if (Walls[i] != null && Walls[i].Hidden) hid |= 1UL << i;
            if (hid == m_Hid) return;
            m_Hid = hid;
            m_Show.Clear();
            foreach (var (from, to, group) in m_Stir.Parts)
                if (group < 0 || group > 63 || (hid >> group & 1UL) == 0) for (int i = from; i < to; i++) m_Show.Add(m_Stir.Mesh.T[i]);
            m_Mesh.SetTriangles(m_Show, 0, false);
        }

        void OnDestroy()
        {
            if (m_Mesh != null) Destroy(m_Mesh);
            if (m_Puffs != null) Destroy(m_Puffs);
            if (m_PuffMat != null) Destroy(m_PuffMat);
            if (m_Rain != null) Destroy(m_Rain);
            if (m_RainMat != null) Destroy(m_RainMat);
        }
    }
}
