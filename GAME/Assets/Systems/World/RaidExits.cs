using System.Collections.Generic;
using Dollcov.Core.Progress;
using UnityEngine;
using UnityEngine.Rendering;

namespace Dollcov.Game
{
    /// <summary>
    /// 탈출 지점을 이름에 맞는 장소로 꾸미고, 길이 나가는 자리의 담장을 튼다. 무엇으로 보일지는 <see cref="ExitRules"/>, 모양은 <see cref="ExitForms"/> 가 정한다.
    /// 충돌체와 난수는 건드리지 않는다: 담장은 그림에만 틈이 나고 막는 상자는 통째로 남는다.
    /// </summary>
    public partial class RaidWorld
    {
        /// <summary>담장 한 변. 탈출 지점 앞은 그물을 비우고 입구의 그림이 대신 선다. yaw 는 그 변의 바깥쪽 방위.</summary>
        void FenceSide(Transform root, Vector3 a, Vector3 b, float h, WallStyle st, float yaw)
        {
            var gaps = Map.Plan != null && Surfaces.Available ? ExitRules.Gaps(Map.Plan, Map.Layout, yaw) : null;
            if (gaps == null || gaps.Count == 0) { Wall(root, a, b, h, 1f, st); return; }
            // 자리와 막는 상자는 Wall 과 같다
            Vector3 mid = (a + b) * 0.5f, d = b - a;
            float len = d.magnitude, full = len + 0.5f, y0 = -h * 0.5f;
            var go = new GameObject("벽");
            go.transform.SetParent(root, false);
            go.AddComponent<BoxCollider>().size = new Vector3(1f, h, full);
            go.transform.position = new Vector3(mid.x, h * 0.5f, mid.z);
            go.transform.rotation = Quaternion.LookRotation(d);
            bool alongX = Mathf.Abs(d.x) > Mathf.Abs(d.z);
            float zero = alongX ? mid.x : mid.z;
            var sm = new SurfMesh();
            void Run(float from, float to)
            {
                if (to - from < 0.05f) return;
                float c = (from + to) * 0.5f, L = to - from;
                sm.Box(new Vector3(0, 0, c), new Vector3(1f, h, L), st.Body);
                sm.Box(new Vector3(0, y0 + st.BandH * 0.5f, c), new Vector3(1.06f, st.BandH, L + 0.02f), st.Band, 0.7f);
                sm.Box(new Vector3(0, h * 0.5f - 0.05f, c), new Vector3(1.08f, 0.12f, L + 0.04f), st.Trim, 0.4f);
            }
            float at = -full * 0.5f;
            foreach (var g in gaps) { Run(at, g.at - zero - g.half); at = Mathf.Max(at, g.at - zero + g.half); }
            Run(at, full * 0.5f);
            for (float z = -len * 0.5f; z <= len * 0.5f + 0.01f; z += len / Mathf.Max(1, Mathf.Round(len / 6f)))
                // 입구의 기둥과 겹치지 않게 틈 곁의 담장 기둥도 뺀다
                if (!gaps.Exists(g => Mathf.Abs(g.at - zero - z) < g.half + 1.2f)) sm.Box(new Vector3(0, 0.06f, z), new Vector3(1.22f, h + 0.12f, 0.45f), st.Band, 0.8f);
            OpenShell(go, sm, st.Surf, "벽");
            go.AddComponent<Occluder>();
        }

        void DressExit(ExtractionPoint e, MapPlan plan, PlanExit x)
        {
            if (!Surfaces.Available) return;
            var spot = ExitRules.SpotOf(plan, x, Map.Layout);
            Tint T(Color c) => new Tint(c.r, c.g, c.b);
            spot.Ground = T(Color.Lerp(m_Look.Grass, Color.black, 0.35f)); spot.Tar = T(m_Look.Asphalt); spot.Dirt = T(m_Look.Dirt);
            var go = new GameObject("탈출 지점의 모습");
            go.transform.SetParent(e.transform, false);
            go.transform.localRotation = Quaternion.Euler(0f, spot.Yaw, 0f);
            var v = go.AddComponent<ExitView>();
            v.World = this; v.Spot = spot;
            e.Dress(v);
        }

        /// <summary>그물을 겉면마다 하나씩 달고, 단 것을 돌려준다.</summary>
        internal List<MeshRenderer> HangExit(Transform to, LandMesh mesh, string name)
        {
            var l = new List<MeshRenderer>();
            foreach (var (surf, m) in BakeLand(mesh, name))
            {
                var go = new GameObject(name);
                go.transform.SetParent(to, false);
                Skin(go, m, surf);
                l.Add(go.GetComponent<MeshRenderer>());
            }
            return l;
        }
    }

    /// <summary>
    /// 탈출 지점 하나의 그림: 가까이에서는 온전한 그물(겉면 넷까지), 멀면 그물 하나, 아주 멀면 그리지 않는다.
    /// 켜진 등의 빛무리는 그물 하나에 모아 늘 카메라를 보게 돌린다. 카메라와 주인공 사이에 들면 그림자만 남기고 숨는다.
    /// </summary>
    public sealed class ExitView : MonoBehaviour
    {
        /// <summary>온전히 그리는 거리, 아예 그리지 않는 거리(m).</summary>
        const float Near = 46f, Gone = 165f;
        static Material s_Halo;
        static bool s_HaloTried;
        static readonly int s_Add = Shader.PropertyToID("_Add"), s_Mul = Shader.PropertyToID("_Mul");

        public RaidWorld World;
        public ExitSpot Spot;

        sealed class Look
        {
            public List<MeshRenderer> Near, Far;
            public ExitDrawing Draw;
            public readonly List<Plume> Plumes = new List<Plume>();
        }

        readonly Look[] m_Looks = new Look[2];
        Look m_Now;
        int m_Shown = -1;
        bool m_Hidden;
        float m_Next;
        Mesh m_Glow;
        MeshRenderer m_GlowDraw;
        Vector3[] m_GlowAt;
        readonly List<Bounds> m_Tall = new List<Bounds>();

        /// <summary>열린 모습이나 닫힌 모습으로 바꾼다. 출격 도중에 불러도 된다.</summary>
        public void Show(bool open)
        {
            if (m_Now != null && m_Now == m_Looks[open ? 1 : 0]) return;
            if (m_Now != null) { Turn(m_Now.Near, false); Turn(m_Now.Far, false); foreach (var p in m_Now.Plumes) World.Plumes.Remove(p); }
            var look = m_Now = m_Looks[open ? 1 : 0] ??= Make(open);
            World.Plumes.AddRange(look.Plumes);
            m_Tall.Clear();
            foreach (var (lo, hi) in look.Draw.Tall) { var b = new Bounds(); b.SetMinMax(V(lo), V(hi)); m_Tall.Add(b); }
            m_Shown = -1; m_Hidden = false; m_Next = 0f;
            MakeGlow(look.Draw.Lamps);
            // 그리기 목록에 실을지는 거리를 잰 뒤에 정한다
            Apply(1);
        }

        static Vector3 V(System.Numerics.Vector3 v) => new Vector3(v.X, v.Y, v.Z);

        Look Make(bool open)
        {
            var look = new Look { Draw = ExitForms.Draw(Spot, open) };
            look.Near = World.HangExit(transform, look.Draw.Mesh, "탈출 지점");
            look.Far = World.HangExit(transform, ExitForms.Draw(Spot, open, true).Mesh, "먼 탈출 지점");
            foreach (var (kind, at) in look.Draw.Plumes) look.Plumes.Add(new Plume { Kind = kind, At = transform.TransformPoint(V(at)), Dir = Vector3.up });
            Turn(look.Near, false); Turn(look.Far, false);
            return look;
        }

        static void Turn(List<MeshRenderer> l, bool on) { foreach (var r in l) if (r != null && r.enabled != on) r.enabled = on; }

        /// <summary>0 은 온전히, 1 은 간단히, 2 는 그리지 않음.</summary>
        void Apply(int level)
        {
            if (level == m_Shown) return;
            m_Shown = level;
            Turn(m_Now.Near, level == 0);
            Turn(m_Now.Far, level == 1);
            if (m_GlowDraw != null) m_GlowDraw.enabled = level < 2 && m_Now.Draw.Lamps.Count > 0;
            Cover(m_Hidden);
        }

        void Cover(bool hidden)
        {
            m_Hidden = hidden;
            foreach (var r in m_Shown == 0 ? m_Now.Near : m_Now.Far) r.shadowCastingMode = hidden ? ShadowCastingMode.ShadowsOnly : ShadowCastingMode.On;
            if (m_GlowDraw != null) m_GlowDraw.forceRenderingOff = hidden;
        }

        // ── 등의 빛무리 ──────────────────────────────

        void MakeGlow(List<ExitLamp> lamps)
        {
            if (!s_HaloTried)
            {
                s_HaloTried = true;
                var sh = Shader.Find("Dollcov/Glow");
                if (sh != null) { s_Halo = new Material(sh) { name = "탈출 지점의 등", hideFlags = HideFlags.DontSave }; s_Halo.SetFloat(s_Mul, 0f); }
            }
            if (s_Halo == null || lamps.Count == 0) { if (m_GlowDraw != null) m_GlowDraw.enabled = false; return; }
            if (m_Glow == null)
            {
                var go = new GameObject("등의 빛무리");
                go.transform.SetParent(transform, false);
                m_Glow = new Mesh { name = "등의 빛무리" };
                m_Glow.MarkDynamic();
                go.AddComponent<MeshFilter>().sharedMesh = m_Glow;
                m_GlowDraw = go.AddComponent<MeshRenderer>();
                m_GlowDraw.sharedMaterial = s_Halo;
                m_GlowDraw.shadowCastingMode = ShadowCastingMode.Off;
                m_GlowDraw.receiveShadows = false;
                m_GlowDraw.lightProbeUsage = LightProbeUsage.Off;
                m_GlowDraw.reflectionProbeUsage = ReflectionProbeUsage.Off;
            }
            bool linear = QualitySettings.activeColorSpace == ColorSpace.Linear;
            int n = lamps.Count;
            m_GlowAt = new Vector3[n * 4];
            var c = new Color[n * 4]; var uv = new Vector2[n * 4]; var t = new int[n * 6];
            var box = new Bounds(V(lamps[0].At), Vector3.zero);
            for (int i = 0; i < n; i++)
            {
                var k = new Color(lamps[i].Color.R, lamps[i].Color.G, lamps[i].Color.B, 1f);
                if (linear) k = k.linear;
                for (int q = 0; q < 4; q++) { c[i * 4 + q] = k; uv[i * 4 + q] = new Vector2(q < 2 ? -1f : 1f, q == 1 || q == 2 ? 1f : -1f); m_GlowAt[i * 4 + q] = V(lamps[i].At); }
                t[i * 6] = i * 4; t[i * 6 + 1] = i * 4 + 1; t[i * 6 + 2] = i * 4 + 2; t[i * 6 + 3] = i * 4; t[i * 6 + 4] = i * 4 + 2; t[i * 6 + 5] = i * 4 + 3;
                box.Encapsulate(new Bounds(V(lamps[i].At), Vector3.one * lamps[i].Radius * 2f));
            }
            m_Glow.Clear();
            m_Glow.vertices = m_GlowAt; m_Glow.colors = c; m_Glow.uv = uv;
            m_Glow.SetTriangles(t, 0, false);
            m_Glow.bounds = box;
        }

        /// <summary>빛무리를 카메라 쪽으로 돌린다.</summary>
        void Face(Transform cam)
        {
            var back = Quaternion.Inverse(transform.rotation);
            Vector3 u = back * cam.right, v = back * cam.up, toward = back * -cam.forward;
            var lamps = m_Now.Draw.Lamps;
            for (int i = 0; i < lamps.Count; i++)
            {
                float r = lamps[i].Radius;
                // 등갓과 유리에 파묻히지 않게 조금 앞으로 당긴다
                var at = V(lamps[i].At) + toward * 0.18f;
                m_GlowAt[i * 4] = at - (u + v) * r; m_GlowAt[i * 4 + 1] = at + (v - u) * r; m_GlowAt[i * 4 + 2] = at + (u + v) * r; m_GlowAt[i * 4 + 3] = at + (u - v) * r;
            }
            m_Glow.vertices = m_GlowAt;
        }

        void LateUpdate()
        {
            var view = TopDownCamera.Active;
            if (World == null || !World.Ready || view == null || m_Now == null) return;
            var cam = view.transform;
            if (Time.unscaledTime >= m_Next)
            {
                m_Next = Time.unscaledTime + 0.15f;
                float zoom = Mathf.Clamp(50f / Mathf.Max(5f, view.Camera.fieldOfView), 1f, 2.5f), d = (transform.position - cam.position).magnitude - Spot.Wall, near = Near * zoom + (m_Shown == 0 ? 4f : 0f);
                Apply(d < near ? 0 : d < Gone + (m_Shown < 2 ? 6f : 0f) ? 1 : 2);
                // 낮에는 등만 환하고, 어두워질수록 빛무리가 번진다
                if (s_Halo != null) s_Halo.SetFloat(s_Add, Mathf.Lerp(0.3f, 0.95f, World.Darkness));
                bool hide = m_Shown < 2 && Between(cam.position);
                if (hide != m_Hidden) Cover(hide);
            }
            if (m_GlowDraw != null && m_GlowDraw.enabled && !m_Hidden && m_GlowDraw.isVisible) Face(cam);
        }

        /// <summary>그림의 높은 덩이가 카메라와 주인공 사이를 가리는지. 눈높이로 볼 때는 감추지 않는다.</summary>
        bool Between(Vector3 eye)
        {
            if (World.Player == null) return false;
            var head = World.Player.transform.position + Vector3.up * 1.2f;
            if ((head - transform.position).sqrMagnitude > 45f * 45f || (head - eye).sqrMagnitude < 36f) return false;
            Vector3 a = transform.InverseTransformPoint(eye), b = transform.InverseTransformPoint(head);
            float len = (b - a).magnitude;
            var ray = new Ray(a, b - a);
            foreach (var box in m_Tall) if (box.IntersectRay(ray, out float d) && d < len) return true;
            return false;
        }

        void OnDestroy() { if (m_Glow != null) Destroy(m_Glow); }
    }
}
