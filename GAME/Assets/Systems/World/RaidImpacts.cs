using System.Collections.Generic;
using Dollcov.Core.Progress;
using UnityEngine;

namespace Dollcov.Game
{
    /// <summary>
    /// 총알과 폭발이 닿은 물건의 반응: 재질에 맞는 조각, 창유리의 금과 깨짐, 마네킹·빨래·표지판의 흔들림.
    /// 무엇이 튈지는 규칙(<see cref="ImpactRules"/>)이 고른다. 겉모습만 바꾼다: 충돌체를 만들거나 옮기지 않으므로
    /// 엄폐, 관통, 피해, 길찾기, 적의 눈과 귀는 그대로다.
    /// </summary>
    public sealed class RaidImpacts : MonoBehaviour
    {
        /// <summary>한꺼번에 흔들리는 물건과, 깨진 유리를 기억하는 벽의 한도.</summary>
        const int MaxSwaying = 24, MaxBroken = 24;
        /// <summary>이보다 먼 물건은 흔들지 않고, 깨진 유리도 그리지 않는다.</summary>
        const float SwayRange = 60f, GlassRange = 75f;

        static RaidImpacts s_Now;
        static readonly ImpactStuff[] s_OfSurf = System.Array.ConvertAll((Surf[])System.Enum.GetValues(typeof(Surf)), s => ImpactRules.OfSurface(s.ToString()));

        RaidWorld m_World;
        ImpactRules.Finder m_Finder;
        Camera m_Cam;
        int m_Frame, m_Bursts;

        static RaidImpacts Now
        {
            get
            {
                var w = RaidWorld.Current;
                if (w == null) return null;
                if (s_Now == null || s_Now.m_World != w)
                {
                    s_Now = w.gameObject.AddComponent<RaidImpacts>();
                    s_Now.m_World = w;
                }
                return s_Now;
            }
        }

        /// <summary>물건 찾는 표는 지도를 짓는 동안 미리 만든다 (첫 발에 화면이 멈칫하지 않게).</summary>
        void Start()
        {
            if (m_World != null && m_World.Map.Plan != null) m_Finder ??= new ImpactRules.Finder(m_World.Map.Plan);
        }

        // ── 총알 ─────────────────────────────

        /// <summary>총알이 벽·바닥·물건에 맞은 자리. tint 는 맞은 면의 색 (모르면 없음).</summary>
        public static void Bullet(RaycastHit h, Vector3 dir, Color? tint)
        {
            var me = Now;
            Vector3 pos = h.point;
            var stuff = me != null ? me.StuffAt(h, dir, ref pos, ref tint) : ImpactStuff.Stone;
            bool pane = me != null && me.HitWindow(h, dir);
            if (pane) { stuff = ImpactStuff.Glass; tint = null; }
            float detail = me != null ? me.DetailAt(pos) : 1f;
            Fx.Burst(stuff, pos, h.normal, dir, tint, detail, me != null ? me.Shade : 1f, 1f, pane ? null : h.collider);
            if (me == null) return;
            me.Coat(stuff, pos, h.normal, dir, detail);
            if (me.m_Swings.TryGetValue(h.collider.transform, out var s)) me.Push(s, dir, 1f);
        }

        /// <summary>총알이 지나간 길: 빨래는 막지 않으므로 스쳐 지나가며 천 조각이 날리고 흔들린다.</summary>
        public static void Passed(Vector3 from, Vector3 to, Vector3 dir)
        {
            var me = Now;
            if (me == null) return;
            foreach (var s in me.m_Lines)
            {
                if (s.Root == null || !me.Near(s.At, SwayRange)) continue;
                Vector3 a = s.Root.InverseTransformPoint(from), b = s.Root.InverseTransformPoint(to);
                if (a.z * b.z > 0f || Mathf.Abs(a.z - b.z) < 1e-4f) continue;
                var p = Vector3.Lerp(a, b, a.z / (a.z - b.z));
                bool hit = false;
                foreach (var r in s_Laundry) hit |= r.Contains(new Vector2(p.x, p.y));
                if (!hit) continue;
                var at = s.Root.TransformPoint(p);
                Fx.Burst(ImpactStuff.Cloth, at, dir, dir, null, me.DetailAt(at), me.Shade, 1f, null, false);
                me.Push(s, dir, 1f);
            }
        }

        /// <summary>빨랫줄에 걸린 것들의 자리 (거푸집 ClothesLine 의 천과 같다).</summary>
        static readonly Rect[] s_Laundry = { new Rect(-1.65f, 0.8f, 1.1f, 1f), new Rect(-0.25f, 1.2f, 0.6f, 0.6f), new Rect(0.55f, 1.03f, 0.5f, 0.78f), new Rect(1.25f, 1.43f, 0.3f, 0.38f) };

        // ── 폭발 ─────────────────────────────

        /// <summary>폭발이 둘레를 때린다: 땅과 가까운 벽에서 조각이 튀고, 유리가 깨지고, 물건이 흔들린다.</summary>
        public static void Blast(Vector3 c, float radius)
        {
            var me = Now;
            if (me == null) return;
            me.BlastWindows(c, radius);
            me.Struck(c, Vector3.down, 3f, 2.2f);
            for (int i = 0; i < 8; i++)
            {
                float a = (i + 0.5f) * Mathf.PI / 4f;
                me.Struck(c + Vector3.up * 0.4f, new Vector3(Mathf.Cos(a), 0.05f, Mathf.Sin(a)).normalized, radius * 0.7f, 1.4f);
            }
            foreach (var s in me.m_Swings.Values)
            {
                var d = s.At + Vector3.up - c;
                float far = d.magnitude;
                if (far < radius * 2f) me.Push(s, d / Mathf.Max(0.1f, far), 3.5f * (1f - far / (radius * 2f)));
            }
        }

        /// <summary>땅에 그을음이 남는 자리인지 (물 위에는 남지 않는다).</summary>
        public static bool Scorches(Vector3 c) => RaidWorld.Current == null || ImpactRules.GroundAt(RaidWorld.Current.Map.Plan, c.x, c.z) != ImpactGround.Water;

        void Struck(Vector3 from, Vector3 dir, float reach, float scale)
        {
            if (!Physics.Raycast(from, dir, out var h, reach, Layers.ShotMask, QueryTriggerInteraction.Ignore) || h.collider.GetComponentInParent<Actor>() != null) return;
            var pos = h.point;
            Color? tint = Ballistics.SurfaceColor(h.collider);
            var stuff = StuffAt(h, dir, ref pos, ref tint);
            Fx.Burst(stuff, pos, h.normal, dir, tint, DetailAt(pos), Shade, scale, null, false);
        }

        // ── 재질 ─────────────────────────────

        /// <summary>맞은 것의 재질. 물은 물낯으로 자리를 옮기고, 땅은 색을 쓰지 않는다 (길도 땅 충돌체에 맞으므로 색이 맞지 않는다).</summary>
        ImpactStuff StuffAt(RaycastHit h, Vector3 dir, ref Vector3 pos, ref Color? tint)
        {
            var plan = m_World.Map.Plan;
            var c = h.collider;
            var tag = c.GetComponent<SurfaceTag>();
            bool drawn = c.TryGetComponent<Renderer>(out var r);
            if (tag == null && !drawn && plan != null && pos.y < 0.55f)
            {
                // 물을 막는 낮은 상자: 물낯까지 마저 내려간 자리에서 튄다
                var inside = pos + dir * 0.15f;
                if (ImpactRules.GroundAt(plan, inside.x, inside.z) == ImpactGround.Water)
                {
                    pos = dir.y < -0.15f ? pos + dir * Mathf.Min(2f, (pos.y - 0.05f) / -dir.y) : inside;
                    pos.y = 0.05f;
                    tint = null;
                    return ImpactStuff.Water;
                }
            }
            bool known = Sfx.SurfaceOf(c, pos, out var surf);
            if (h.normal.y > 0.6f && pos.y < 0.13f && tag == null)
            {
                tint = null;
                return ImpactRules.OfGround(plan, pos.x, pos.z, m_World.Map.Layout == MapLayout.Snow, s_OfSurf[(int)Sfx.GroundAt(pos + Vector3.up * 0.05f)]);
            }
            var plain = known ? s_OfSurf[(int)surf] : ImpactStuff.Stone;
            if (drawn || plan == null) return plain;   // 벽처럼 제 그물이 있는 것은 겉면이 곧 재질이다
            m_Finder ??= new ImpactRules.Finder(plan);
            if (!m_Finder.Find(pos.x, pos.y, pos.z, out var kind, out float lx, out float lz)) return plain;
            bool top = h.normal.y > 0.6f;
            // 전시관에서는 어항과 석상 자리에 다른 것이 서 있다 (RaidHalls)
            var stuff = m_Finder.Exhibit >= 0 && Surfaces.Available ? ImpactRules.OfExhibit(kind, m_Finder.Exhibit, pos.y, top, plain) : ImpactRules.OfProp(kind, lx, pos.y, lz, top, plain);
            if (stuff != plain && stuff != ImpactStuff.Cloth && stuff != ImpactStuff.Doll) tint = null;
            return stuff;
        }

        /// <summary>눈이 덮인 윗면이면 눈가루, 비에 젖은 바닥이면 물방울이 함께 튄다.</summary>
        void Coat(ImpactStuff stuff, Vector3 pos, Vector3 normal, Vector3 dir, float detail)
        {
            if (normal.y < 0.6f || stuff == ImpactStuff.Water || stuff == ImpactStuff.Snow || stuff == ImpactStuff.Ice) return;
            var plan = m_World.Map.Plan;
            if (plan == null || plan.Indoors(pos.x, pos.z, 0f)) return;
            if (m_World.Map.Layout == MapLayout.Snow) { if (pos.y > 0.25f) Fx.Burst(ImpactStuff.Snow, pos, normal, dir, null, detail * 0.5f, Shade, 0.8f, null, false); }
            else if (pos.y < 0.13f && StepRules.At(plan, pos.x, pos.z, m_World.Map.Layout, m_World.Weather) == StepOn.Water)
                Fx.Burst(ImpactStuff.Water, pos, normal, dir, null, detail * 0.5f, Shade, 0.6f, null, false);
        }

        /// <summary>효과 조각은 조명을 받지 않으므로 밤에는 어둡게 그린다.</summary>
        float Shade => Mathf.Lerp(1f, 0.4f, m_World.Darkness);

        /// <summary>이 자리에 조각을 얼마나 만들지. 화면 밖이거나 멀면 0.</summary>
        float DetailAt(Vector3 p)
        {
            if (m_Frame != Time.frameCount) { m_Frame = Time.frameCount; m_Bursts = 0; }
            if (m_Cam == null || !m_Cam.isActiveAndEnabled) m_Cam = Camera.main;
            if (m_Cam == null) return 0f;
            var v = m_Cam.WorldToViewportPoint(p);
            bool on = v.z > 0f && v.x > -0.08f && v.x < 1.08f && v.y > -0.08f && v.y < 1.08f;
            // 배율 조준경으로 당겨 보면 먼 곳도 가깝게 친다
            float dist = v.z * Mathf.Tan(m_Cam.fieldOfView * 0.5f * Mathf.Deg2Rad) / 0.577f;
            float k = ImpactRules.Detail(dist, on, Fx.Load, m_Bursts);
            if (k > 0f) m_Bursts++;
            return k;
        }

        bool Near(Vector3 p, float range)
        {
            var pl = m_World.Player;
            return pl != null && (pl.transform.position - p).sqrMagnitude < range * range;
        }

        // ── 창유리 ─────────────────────────────

        sealed class Pane
        {
            public float Y, Z, W, H;
            public bool Strip;
            /// <summary>처음 맞을 때 만든다.</summary>
            public WindowPanes State;
        }

        sealed class Wall
        {
            public Transform T;
            public Vector3 At;
            /// <summary>벽 가운데에서 유리 겉면까지.</summary>
            public float Face;
            public readonly List<Pane> Panes = new List<Pane>();
            public View Shown;
        }

        /// <summary>벽 하나의 금 가고 깨진 유리를 그리는 그물.</summary>
        sealed class View
        {
            public Wall Of;
            public Occluder Hider;
            public Mesh Mesh;
            public MeshFilter Filter;
            public MeshRenderer Renderer;
        }

        readonly Dictionary<Transform, Wall> m_Walls = new Dictionary<Transform, Wall>();
        readonly List<View> m_Views = new List<View>();

        /// <summary>벽을 지을 때 창 하나를 적어 둔다. (y, z) 는 벽 기준 창의 가운데.</summary>
        public static void Window(Transform wall, float y, float z, float w, float h, float thick, bool strip)
        {
            var me = Now;
            if (me == null) return;
            if (!me.m_Walls.TryGetValue(wall, out var l)) me.m_Walls[wall] = l = new Wall { T = wall, At = wall.position, Face = thick * 0.5f + 0.01f };
            l.Panes.Add(new Pane { Y = y, Z = z, W = w, H = h, Strip = strip });
        }

        /// <summary>맞은 자리가 유리면 금을 내거나 깬다. 이미 깨진 칸은 유리가 없으므로 거짓.</summary>
        bool HitWindow(RaycastHit h, Vector3 dir)
        {
            if (!m_Walls.TryGetValue(h.collider.transform, out var wall)) return false;
            var p = wall.T.InverseTransformPoint(h.point);
            if (Mathf.Abs(wall.T.InverseTransformDirection(h.normal).x) < 0.7f) return false;
            foreach (var w in wall.Panes)
            {
                float z = p.z - w.Z, y = p.y - w.Y;
                if (Mathf.Abs(z) > w.W * 0.5f || Mathf.Abs(y) > w.H * 0.5f) continue;
                w.State ??= new WindowPanes(w.W, w.H, w.Strip);
                int i = w.State.At(z, y);
                if (i < 0 || !w.State.Hit(i, z, y, false)) return false;
                if (w.State[i] == WindowPanes.Crack.Broken) Shatter(wall, w, i, h.normal, dir);
                Redraw(wall);
                return true;
            }
            return false;
        }

        void BlastWindows(Vector3 c, float radius)
        {
            float reach = radius * 1.6f;
            int looks = 0;
            foreach (var wall in m_Walls.Values)
            {
                if (wall.T == null || (wall.At - c).sqrMagnitude > (reach + 30f) * (reach + 30f)) continue;
                bool changed = false;
                foreach (var w in wall.Panes)
                {
                    var mid = wall.T.TransformPoint(new Vector3(0f, w.Y, w.Z));
                    float d = Vector3.Distance(mid, c);
                    if (d > reach) continue;
                    float side = Mathf.Sign(wall.T.InverseTransformPoint(c).x);
                    var n = wall.T.right * side;
                    // 폭발이 보이는 창만 깨진다
                    if (++looks > 24) break;
                    if (Physics.Linecast(c, mid + n * (wall.Face + 0.1f), Layers.ShotMask, QueryTriggerInteraction.Ignore)) continue;
                    w.State ??= new WindowPanes(w.W, w.H, w.Strip);
                    for (int i = 0; i < w.State.Count; i++)
                    {
                        var r = w.State.Rect(i);
                        if (!w.State.Hit(i, Random.Range(r.Z0, r.Z1), Random.Range(r.Y0, r.Y1), d < radius)) continue;
                        changed = true;
                        if (w.State[i] == WindowPanes.Crack.Broken) Shatter(wall, w, i, n, (mid - c) / Mathf.Max(0.1f, d));
                    }
                }
                if (changed) Redraw(wall);
            }
        }

        /// <summary>유리 칸이 통째로 쏟아진다.</summary>
        void Shatter(Wall wall, Pane w, int lite, Vector3 normal, Vector3 dir)
        {
            var r = w.State.Rect(lite);
            float side = Mathf.Sign(wall.T.InverseTransformDirection(normal).x);
            for (int k = 0; k < 2; k++)
            {
                var at = wall.T.TransformPoint(new Vector3(side * wall.Face, w.Y + Mathf.Lerp(r.Y0, r.Y1, 0.3f + 0.4f * k), w.Z + Mathf.Lerp(r.Z0, r.Z1, 0.3f + 0.4f * k)));
                Fx.Burst(ImpactStuff.Glass, at, normal, dir, null, DetailAt(at), Shade, 1.5f, null, false);
            }
        }

        static readonly Color s_Dark = new Color(0.025f, 0.03f, 0.035f), s_Frost = new Color(0.66f, 0.76f, 0.82f), s_Edge = new Color(0.36f, 0.46f, 0.52f);

        void Redraw(Wall wall)
        {
            var v = wall.Shown ??= TakeView(wall);
            var sm = new SurfMesh();
            foreach (var w in wall.Panes)
            {
                if (w.State == null) continue;
                for (int i = 0; i < w.State.Count; i++)
                    if (w.State[i] != WindowPanes.Crack.Whole)
                        foreach (float side in new[] { -1f, 1f }) DrawLite(sm, wall, w, i, side);
            }
            if (v.Mesh != null) Destroy(v.Mesh);
            v.Filter.sharedMesh = v.Mesh = sm.Bake("깨진 유리");
        }

        View TakeView(Wall wall)
        {
            View v;
            if (m_Views.Count < MaxBroken)
            {
                var go = new GameObject("깨진 유리");
                go.transform.SetParent(transform, false);
                v = new View { Filter = go.AddComponent<MeshFilter>(), Renderer = go.AddComponent<MeshRenderer>() };
                v.Renderer.sharedMaterial = Surfaces.Painted(Surf.Plaster);
                v.Renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                v.Renderer.lightProbeUsage = UnityEngine.Rendering.LightProbeUsage.Off;
                v.Renderer.reflectionProbeUsage = UnityEngine.Rendering.ReflectionProbeUsage.Off;
                m_Views.Add(v);
            }
            else
            {
                // 가장 먼 벽의 유리를 새것으로 되돌리고 그 자리를 쓴다
                v = m_Views[0];
                foreach (var o in m_Views) if ((o.Of.At - wall.At).sqrMagnitude > (v.Of.At - wall.At).sqrMagnitude) v = o;
                foreach (var p in v.Of.Panes) p.State = null;
                v.Of.Shown = null;
            }
            v.Of = wall;
            if (v.Hider != null) v.Hider.Leave(v.Renderer);
            v.Filter.transform.SetPositionAndRotation(wall.T.position, wall.T.rotation);
            // 벽이 비치거나 숨으면 유리도 똑같이 비치고 숨는다
            v.Hider = wall.T.GetComponent<Occluder>();
            if (v.Hider != null) v.Hider.Follow(v.Renderer);
            return v;
        }

        /// <summary>
        /// 유리 칸 하나. 금: 맞은 자리에서 뻗는 흰 줄과 거미줄. 깨짐: 어두운 구멍과 창틀에 남은 뾰족한 조각.
        /// 창살보다 안쪽(유리 겉면에서 1센티미터 안)에 그려 창살에 가려진다.
        /// </summary>
        static void DrawLite(SurfMesh sm, Wall wall, Pane w, int i, float side)
        {
            var r = w.State.Rect(i);
            var at = w.State.HitAt(i);
            var rng = new System.Random(Mathf.RoundToInt((at.Z * 37f + at.Y * 91f + w.Z * 13f) * 100f) + i);
            float R(float a, float b) => a + (float)rng.NextDouble() * (b - a);
            var n = new Vector3(side, 0f, 0f);
            Vector3 P(float z, float y, float lift) => new Vector3(side * (wall.Face + lift), w.Y + y, w.Z + z);
            void Line(Vector2 a, Vector2 b, float wa, float wb, Color c)
            {
                var d = b - a;
                if (d.sqrMagnitude < 1e-6f) return;
                var s = new Vector2(-d.y, d.x).normalized * 0.5f;
                sm.Quad(P(a.x - s.x * wa, a.y - s.y * wa, 0.006f), P(a.x + s.x * wa, a.y + s.y * wa, 0.006f), P(b.x + s.x * wb, b.y + s.y * wb, 0.006f), P(b.x - s.x * wb, b.y - s.y * wb, 0.006f), n, c, 0f);
            }
            if (w.State[i] == WindowPanes.Crack.Broken)
            {
                sm.Quad(P(r.Z0, r.Y0, 0.003f), P(r.Z0, r.Y1, 0.003f), P(r.Z1, r.Y1, 0.003f), P(r.Z1, r.Y0, 0.003f), n, s_Dark, 0f);
                float short_ = Mathf.Min(r.Z1 - r.Z0, r.Y1 - r.Y0);
                for (int e = 0; e < 4; e++)
                {
                    bool flat = e < 2;
                    float from = flat ? r.Z0 : r.Y0, to = flat ? r.Z1 : r.Y1, edge = e == 0 ? r.Y0 : e == 1 ? r.Y1 : e == 2 ? r.Z0 : r.Z1, into = e % 2 == 0 ? 1f : -1f;
                    for (float a = from; a < to - 0.02f;)
                    {
                        float b = Mathf.Min(to, a + R(0.07f, 0.2f)), tip = R(a, b), deep = edge + into * short_ * (R(0f, 1f) < 0.25f ? R(0.25f, 0.42f) : R(0.05f, 0.18f));
                        Vector3 T(float along, float off) => flat ? P(along, off, 0.006f) : P(off, along, 0.006f);
                        var c = T(tip, deep);
                        sm.Quad(T(a, edge), T(b, edge), c, c, n, Color.Lerp(s_Edge, s_Frost, R(0f, 0.6f)), 0f);
                        a = b;
                    }
                }
                return;
            }
            // 금
            var o = new Vector2(at.Z, at.Y);
            int arms = rng.Next(7, 10);
            float turn = R(0f, 6.28f);
            var rings = new Vector2[2, arms];
            for (int k = 0; k < arms; k++)
            {
                float a = turn + (k + R(-0.3f, 0.3f)) * Mathf.PI * 2f / arms;
                var d = new Vector2(Mathf.Cos(a), Mathf.Sin(a));
                // 칸의 끝까지의 거리
                float far = Mathf.Min(Mathf.Abs(d.x) < 1e-3f ? 9f : ((d.x > 0f ? r.Z1 : r.Z0) - o.x) / d.x, Mathf.Abs(d.y) < 1e-3f ? 9f : ((d.y > 0f ? r.Y1 : r.Y0) - o.y) / d.y);
                float len = Mathf.Min(far, R(0.25f, 0.75f));
                var mid = o + d * len * 0.5f + new Vector2(-d.y, d.x) * (len * R(-0.06f, 0.06f));
                mid.x = Mathf.Clamp(mid.x, r.Z0, r.Z1); mid.y = Mathf.Clamp(mid.y, r.Y0, r.Y1);
                Line(o, mid, 0.022f, 0.014f, s_Frost);
                Line(mid, o + d * len, 0.014f, 0.004f, s_Frost);
                rings[0, k] = o + d * Mathf.Min(far, R(0.06f, 0.09f));
                rings[1, k] = o + d * Mathf.Min(far, R(0.14f, 0.2f));
            }
            for (int q = 0; q < 2; q++)
                for (int k = 0; k < arms; k++) if (q == 0 || R(0f, 1f) < 0.65f) Line(rings[q, k], rings[q, (k + 1) % arms], 0.01f, 0.008f, s_Frost * 0.9f);
            // 총알 구멍
            sm.Quad(P(o.x - 0.022f, o.y, 0.008f), P(o.x, o.y + 0.022f, 0.008f), P(o.x + 0.022f, o.y, 0.008f), P(o.x, o.y - 0.022f, 0.008f), n, s_Dark, 0f);
        }

        // ── 흔들림 ─────────────────────────────

        sealed class Swing
        {
            public Transform Root;
            public Vector3 At;
            public Transform[] Parts;
            public Vector3 Pivot;
            /// <summary>흔들리는 수(1초), 잦아드는 빠르기, 가장 크게 기우는 각도, 총알 한 발의 힘(도/초).</summary>
            public float Freq, Damp, Max, Kick;
            /// <summary>물건 기준 x 축으로만 도는 것(빨래)과 y 축으로만 도는 것(깃발). 둘 다 아니면 밀린 쪽으로 기운다.</summary>
            public bool Line, Flag;
            public Sway X, Z;
            public bool Active;
        }

        readonly Dictionary<Transform, Swing> m_Swings = new Dictionary<Transform, Swing>();
        readonly List<Swing> m_Lines = new List<Swing>(), m_Active = new List<Swing>();

        /// <summary>키 큰 물건을 지을 때, 맞으면 흔들리는 것을 적어 둔다.</summary>
        public static void Hang(Transform root, PlanProp kind)
        {
            Swing s;
            switch (kind)
            {
                case PlanProp.Mannequin: s = new Swing { Freq = 1.7f, Damp = 1.5f, Max = 12f, Kick = 60f }; break;
                case PlanProp.Scarecrow: s = new Swing { Freq = 2.1f, Damp = 1.8f, Max = 9f, Kick = 55f }; break;
                case PlanProp.RoadSign: case PlanProp.Hoop: s = new Swing { Freq = 5f, Damp = 2.6f, Max = 2f, Kick = 32f }; break;
                case PlanProp.ClothesLine: s = new Swing { Freq = 0.8f, Damp = 0.8f, Max = 65f, Kick = 120f, Line = true, Pivot = new Vector3(0f, 1.82f, 0f) }; break;
                case PlanProp.Flagpole: s = new Swing { Freq = 0.5f, Damp = 0.7f, Max = 60f, Kick = 60f, Flag = true }; break;
                default: return;
            }
            var me = Now;
            if (me == null) return;
            var parts = new List<Transform>();
            foreach (Transform t in root)
                if (t.GetComponent<MeshFilter>() != null && (!s.Line && !s.Flag || t.name == nameof(Surf.Plaster))) parts.Add(t);   // 빨래와 깃발은 천만 흔들린다
            if (parts.Count == 0) return;
            s.Root = root; s.At = root.position; s.Parts = parts.ToArray();
            me.m_Swings[root] = s;
            if (s.Line) me.m_Lines.Add(s);
        }

        void Push(Swing s, Vector3 dir, float force)
        {
            if (s.Root == null || !Near(s.At, SwayRange)) return;
            if (!s.Active)
            {
                if (m_Active.Count >= MaxSwaying) return;
                s.Active = true;
                m_Active.Add(s);
            }
            var d = s.Root.InverseTransformDirection(dir) * (s.Kick * force);
            // 천은 줄 아래에 매달려 있으므로 밀린 쪽으로 가려면 거꾸로 돈다
            if (s.Line) s.X.Speed -= d.z;
            else if (s.Flag) s.X.Speed -= d.z;
            else { s.X.Speed += d.z; s.Z.Speed -= d.x; }
        }

        void Update()
        {
            float dt = Time.deltaTime;
            for (int i = m_Active.Count - 1; i >= 0 && dt > 0f; i--)
            {
                var s = m_Active[i];
                s.X.Step(dt, s.Freq, s.Damp, s.Max);
                s.Z.Step(dt, s.Freq, s.Damp, s.Max);
                bool done = s.Root == null || s.X.Still && s.Z.Still;
                if (done) { s.X = s.Z = default; s.Active = false; m_Active.RemoveAt(i); }
                if (s.Root == null) continue;
                var q = s.Flag ? Quaternion.Euler(0f, s.X.Angle, 0f) : Quaternion.Euler(s.X.Angle, 0f, s.Z.Angle);
                foreach (var t in s.Parts) { t.localRotation = q; t.localPosition = s.Pivot - q * s.Pivot; }
            }
            foreach (var v in m_Views)
            {
                bool show = v.Of.T != null && Near(v.Of.At, GlassRange);
                if (v.Renderer.enabled != show) v.Renderer.enabled = show;
            }
        }

        void OnDestroy()
        {
            foreach (var v in m_Views) if (v.Mesh != null) Destroy(v.Mesh);
            if (s_Now == this) s_Now = null;
        }

        // ── 개발용 (화면 찍기 도구) ─────────────────────────────

        /// <summary>
        /// "재질": 주인공 위쪽에 재질마다 상자를 두 줄로 세우고 한 번씩 때린다.
        /// "창문"·"빨래"·"마네킹"·"표지판": 주인공에게서 가장 가까운 것 앞에 서서 한 발 쏜다 (쉼표 뒤의 수는 더 쏠 발 수, 0 이면 서기만 한다).
        /// </summary>
        public static Vector3? Test(string what, int shots)
        {
            TestFacing = 0f;
            var me = Now;
            if (me == null || me.m_World.Player == null) return null;
            var p = me.m_World.Player.transform.position;
            if (what == "재질") { me.TestRow(p); return null; }
            Vector3 aim = default, n = default;
            float best = float.MaxValue;
            if (what == "창문")
                foreach (var w in me.m_Walls.Values)
                    foreach (var k in w.Panes)
                        foreach (float side in new[] { -1f, 1f })
                        {
                            // 창을 위에서 내려다보는 화면에 잘 보이도록 남쪽을 보는 바깥 창만 고른다
                            var q = w.T.TransformPoint(new Vector3(side * w.Face, k.Y - k.H * 0.2f, k.Z + k.W * 0.2f));
                            var m = w.T.right * side;
                            float d = (q - p).sqrMagnitude;
                            if (m.z > -0.9f || d >= best || me.m_World.Map.Plan != null && me.m_World.Map.Plan.Indoors(q.x + m.x * 2f, q.z + m.z * 2f, 0f)) continue;
                            if (Physics.CheckSphere(q + m * 2.5f, 0.4f, Layers.ShotMask, QueryTriggerInteraction.Ignore)) continue;
                            best = d; aim = q; n = m;
                        }
            else
                foreach (var s in me.m_Swings.Values)
                {
                    string name = s.Line ? "빨래" : s.Flag ? "깃발" : s.Max > 10f ? "마네킹" : s.Max < 3f ? "표지판" : "허수아비";
                    float d = (s.At - p).sqrMagnitude;
                    if (name != what || d >= best) continue;
                    best = d;
                    n = s.Line ? s.Root.forward : Vector3.back;
                    aim = s.Line ? s.Root.TransformPoint(new Vector3(-1.1f, 1.3f, 0f)) : s.At + Vector3.up * 1.1f;
                }
            if (best == float.MaxValue) { Debug.LogError("돌코프 TestImpact: 찾지 못함 " + what); return null; }
            for (int i = 0; i < shots; i++)
            {
                Vector3 from = aim + n * 2.2f;
                bool hit = Physics.Raycast(from, -n, out var h, 3f, Layers.ShotMask, QueryTriggerInteraction.Ignore);
                if (hit) Bullet(h, -n, Ballistics.SurfaceColor(h.collider));
                Passed(from, hit ? h.point : from - n * 3f, -n);
            }
            TestFacing = Quaternion.LookRotation(new Vector3(-n.x, 0f, -n.z)).eulerAngles.y;
            return aim + n * 2.5f;
        }

        /// <summary>방금 세운 것이 화면 위쪽에 오는 카메라 방향 (도).</summary>
        public static float TestFacing { get; private set; }

        void TestRow(Vector3 p)
        {
            var all = (ImpactStuff[])System.Enum.GetValues(typeof(ImpactStuff));
            for (int i = 0; i < all.Length; i++)
            {
                int row = i / 9;
                var look = ImpactRules.Look(all[i]);
                var c = new Color(look.Br, look.Bg, look.Bb) * 0.8f;
                float h = 0.6f + row * 0.9f;
                var at = new Vector3(p.x + (i % 9 - 4) * 1.5f, 0f, p.z + 2.6f + row * 2.4f);
                Prim.Box(transform, at + Vector3.up * h * 0.5f, new Vector3(0.9f, h, 0.5f), c, true, "시험 " + all[i]);
                Fx.Burst(all[i], at + new Vector3(0f, h * 0.75f, -0.25f), Vector3.back, Vector3.forward, null, 1f, Shade, 1f, null);
            }
        }
    }

    /// <summary>재질마다 다른 맞은 자리 효과. 조각은 다른 효과와 같은 배열에서 꺼내 쓴다 (수의 한도도 함께).</summary>
    public partial class Fx
    {
        /// <summary>효과 조각이 찬 정도 (0~1).</summary>
        public static float Load => s_Instance == null ? 0f : s_Instance.m_Count / (float)MaxParticles;

        static int CellOf(ImpactBit b)
        {
            switch (b)
            {
                case ImpactBit.Splinter: return CellSplinter;
                case ImpactBit.Shard: return CellShard;
                case ImpactBit.Leaf: return CellLeaf;
                case ImpactBit.Rag: return CellRag;
                case ImpactBit.Fluff: return CellFluff;
                case ImpactBit.Drop: return CellSoft;
                default: return CellChip;
            }
        }

        /// <summary>
        /// 맞은 자리: 재질에 맞는 불티, 먼지, 조각, 자국. tint 는 맞은 면의 색, detail 은 조각을 얼마나 만들지(0 이면 자국만),
        /// shade 는 둘레의 밝기, scale 은 크기와 세기 (폭발은 크게), on 은 자국이 붙는 물체.
        /// </summary>
        public static void Burst(ImpactStuff stuff, Vector3 pos, Vector3 normal, Vector3 dir, Color? tint, float detail, float shade, float scale, Collider on, bool mark = true)
        {
            var l = ImpactRules.Look(stuff);
            if (normal.sqrMagnitude < 1e-4f) normal = -dir;
            normal.Normalize();
            if (mark) Mark(stuff, l, pos, normal, shade, on);
            if (detail <= 0f) return;

            if (l.Sparks > 0)
            {
                var hot = new Color(1f, 0.85f, 0.45f);
                float big = l.Sparks > 6 ? 0.26f : 0.16f;
                ref var fl = ref Spawn(Mode.Billboard, CellStar, pos + normal * 0.03f, 0.05f);
                fl.Size0 = big; fl.Size1 = big * 1.25f;
                fl.Rot = Random.Range(0f, 360f);
                fl.C0 = A(hot, 0.95f); fl.C1 = A(hot, 0f);
                fl.Add = true;
                var refl = Vector3.Reflect(dir.normalized, normal);
                for (int i = ImpactRules.Scale(l.Sparks, detail); i > 0; i--)
                {
                    ref var s = ref Spawn(Mode.Stretch, CellSpark, pos + normal * 0.02f, Random.Range(0.14f, l.Sparks > 6 ? 0.5f : 0.3f));
                    s.Vel = (refl * 0.6f + normal * 0.5f + Random.insideUnitSphere * 0.6f).normalized * Random.Range(4f, 10f);
                    s.Grav = 9.8f; s.Drag = 2f;
                    s.Size0 = s.Size1 = 0.016f; s.Len = 0.05f;
                    s.C0 = A(hot, 1f); s.C1 = A(new Color(1f, 0.45f, 0.1f), 0f);
                    s.Add = true;
                }
            }

            var dust = new Color(l.R, l.G, l.B);
            var bit = new Color(l.Br, l.Bg, l.Bb);
            if (tint.HasValue) { dust = Color.Lerp(dust, tint.Value, 0.35f); bit = Color.Lerp(bit, tint.Value, 0.6f); }
            dust *= shade; bit *= shade;

            for (int i = ImpactRules.Scale(l.Puffs, detail); i > 0; i--)
            {
                ref var d = ref Spawn(Mode.Billboard, CellPuff, pos + normal * 0.05f, Random.Range(0.5f, 0.9f) * Mathf.Sqrt(scale));
                d.Vel = (normal + Random.insideUnitSphere * 0.5f) * (Random.Range(0.6f, 1.5f) * scale);
                d.Drag = 3f; d.Grav = -0.15f;
                d.Size0 = 0.08f * scale; d.Size1 = l.PuffSize * scale * Random.Range(0.75f, 1.1f);
                d.Rot = Random.Range(0f, 360f); d.RotVel = Random.Range(-60f, 60f);
                d.C0 = A(dust, l.PuffAlpha); d.C1 = A(dust, 0f);
                d.FadeIn = 0.04f;
            }

            float floor = normal.y > 0.5f ? pos.y : Mathf.Max(0.05f, pos.y - 2.5f);
            if (stuff == ImpactStuff.Water) { Splash(l, pos, bit, detail, scale); return; }
            Bits(l, l.Bit, ImpactRules.Scale(l.Bits, detail), bit, pos, normal, floor, scale);
            Bits(l, l.Bit2, ImpactRules.Scale(l.Bits2, detail), bit * l.Tone2, pos, normal, floor, scale);
        }

        static void Bits(ImpactLook l, ImpactBit kind, int n, Color c, Vector3 pos, Vector3 normal, float floor, float scale)
        {
            bool sliver = kind == ImpactBit.Splinter, soft = kind == ImpactBit.Fluff;
            for (; n > 0; n--)
            {
                float heavy = l.Fall;
                ref var b = ref Spawn(sliver ? Mode.Spin : Mode.Billboard, CellOf(kind), pos + normal * 0.03f, Random.Range(0.5f, 0.9f) / Mathf.Sqrt(Mathf.Max(0.2f, heavy)));
                b.Vel = (normal * 0.9f + Random.insideUnitSphere * 0.75f).normalized * (l.Speed * Random.Range(0.5f, 1.3f) * Mathf.Sqrt(scale));
                b.Grav = 9.8f * heavy;
                b.Drag = l.Drag;
                b.Bounce = true;
                b.FloorY = floor + 0.012f;
                float size = l.Size * Random.Range(0.6f, 1.25f) * Mathf.Sqrt(scale);
                if (sliver)
                {
                    b.Len = size; b.Size0 = b.Size1 = Mathf.Max(0.014f, size * 0.16f);
                    b.Rot = Random.Range(0f, 6.28f); b.RotVel = Random.Range(10f, 26f) * (Random.value < 0.5f ? -1f : 1f);
                }
                else
                {
                    b.Size0 = size; b.Size1 = soft ? size * 1.5f : size;
                    b.Rot = Random.Range(0f, 360f); b.RotVel = Random.Range(-600f, 600f) * Mathf.Min(1f, heavy + 0.1f);
                }
                var k = c * Random.Range(0.78f, 1.12f);
                // 땅에 놓인 뒤 마지막에 옅어진다 (C1 만 투명하면 처음부터 묽어지므로 조각은 조금 남긴다)
                b.C0 = A(k, 1f); b.C1 = A(k, soft ? 0f : 0.35f);
            }
        }

        /// <summary>물보라: 위로 솟는 물줄기, 떨어지는 물방울, 물낯에 퍼지는 동그라미.</summary>
        static void Splash(ImpactLook l, Vector3 pos, Color c, float detail, float scale)
        {
            float k = Mathf.Sqrt(scale);
            for (int i = ImpactRules.Scale(l.Bits, detail); i > 0; i--)
            {
                ref var d = ref Spawn(Mode.Stretch, CellSoft, pos + Vector3.up * 0.03f, Random.Range(0.45f, 0.75f) * k);
                var side = Random.insideUnitCircle * 0.9f;
                d.Vel = new Vector3(side.x, Random.Range(0.6f, 1f) * l.Speed, side.y) * k;
                d.Grav = 9.8f; d.Drag = 0.4f;
                d.Size0 = l.Size * k; d.Size1 = l.Size * 0.5f * k; d.Len = 0.05f;
                d.C0 = A(c, 0.85f); d.C1 = A(c, 0.1f);
            }
            ref var ring = ref Spawn(Mode.Flat, CellRing, pos + Vector3.up * 0.03f, 0.8f * k);
            ring.Axis = Vector3.up;
            ring.Size0 = 0.1f; ring.Size1 = 1f * scale;
            ring.C0 = A(c, 0.6f); ring.C1 = A(c, 0f);
        }

        static void Mark(ImpactStuff stuff, ImpactLook l, Vector3 pos, Vector3 normal, float shade, Collider on)
        {
            bool crack = stuff == ImpactStuff.Glass || stuff == ImpactStuff.Ice || stuff == ImpactStuff.Ceramic;
            if (l.Hole <= 0f && !(crack && on != null)) return;
            if (crack) SpawnDecal(CellCrack, pos, normal, stuff == ImpactStuff.Glass ? 0.34f : 0.2f, A((stuff == ImpactStuff.Ceramic ? new Color(0.25f, 0.24f, 0.23f) : Color.white) * shade, 0.9f), 14f, on);
            else SpawnDecal(CellHole, pos, normal, l.Hole * Random.Range(0.85f, 1.15f), A(Color.white, stuff == ImpactStuff.Snow ? 0.45f : 0.9f), 14f, on);
        }
    }
}
