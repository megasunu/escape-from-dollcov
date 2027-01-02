using System.Collections.Generic;
using System.Runtime.InteropServices;
using Dollcov.Core.Nature;
using Dollcov.Core.Progress;
using UnityEngine;
using UnityEngine.Rendering;

namespace Dollcov.Game
{
    public partial class RaidWorld
    {
        /// <summary>심은 덤불: 자리(x, z), 반지름, 갈래. 지나가는 인형이 스치는지 볼 때만 쓴다.</summary>
        internal readonly List<Vector4> BushSpots = new List<Vector4>();
    }

    /// <summary>
    /// 지나간 자리: 발자국과 물결(그물 하나에 고리처럼 돌려 쓴다), 눕는 풀과 흔들리는 덤불(셰이더에 가까운 자리만 넘긴다), 물방울과 먼지와 잎.
    /// 인형의 자리를 읽기만 하는 겉모습이다. 소리를 내지 않고 충돌체도 만들지 않아 적의 눈과 귀와 길찾기는 그대로다.
    /// </summary>
    [DefaultExecutionOrder(400)]
    public sealed class RaidTracks : MonoBehaviour
    {
        const int MaxPrints = 360, MaxRipples = 24, MaxWalkers = 10;
        /// <summary>셰이더의 _Tread 칸 수와 같아야 한다. 앞의 몇 칸은 지금 서 있는 인형, 나머지는 방금 지나간 자리.</summary>
        const int Treads = 16, Bodies = 4, Trail = Treads - Bodies;
        const float Range = 32f, TreadGap = 0.8f, BushCell = 4f;

        static readonly int s_Tread = Shader.PropertyToID("_Tread"), s_TreadCount = Shader.PropertyToID("_TreadCount"), s_Now = Shader.PropertyToID("_TrackNow");
        static RaidTracks s_Owner;

        [StructLayout(LayoutKind.Sequential)]
        struct Vert
        {
            public Vector3 P;
            /// <summary>xy 귀퉁이(-1..1, y 는 발끝 쪽), z 찍힌 때, w 남는 시간.</summary>
            public Vector4 Uv;
            /// <summary>rgb 바닥에 곱하는 색, a 밀려난 가장자리의 밝기 (음수면 물결).</summary>
            public Vector4 Tint;
        }

        struct Walker
        {
            public Actor Who;
            public Vector3 Last;
            public float Speed, Gone, Trod, Wet, NextBrush;
            public bool Left, Known;
        }

        public RaidWorld World;

        readonly Vert[] m_V = new Vert[(MaxPrints + MaxRipples) * 4];
        readonly Walker[] m_Walkers = new Walker[MaxWalkers], m_Before = new Walker[MaxWalkers];
        readonly Actor[] m_Want = new Actor[MaxWalkers];
        readonly float[] m_Far = new float[MaxWalkers];
        readonly Vector4[] m_Tread = new Vector4[Treads], m_Trail = new Vector4[Trail];
        Mesh m_Mesh;
        Material m_Mat;
        int m_Next, m_NextRipple, m_NextTrail, m_BushWide;
        float m_Until, m_NextPick;
        int[] m_BushHead, m_BushLink;

        void Start()
        {
            s_Owner = this;
            for (int i = 0; i < Trail; i++) m_Trail[i].z = -100f;
            SortBushes();
            var sh = Shader.Find("Dollcov/Track");
            if (sh == null) return;
            m_Mat = new Material(sh) { name = "지나간 자리" };
            m_Mesh = new Mesh { name = "지나간 자리" };
            m_Mesh.MarkDynamic();
            m_Mesh.SetVertexBufferParams(m_V.Length,
                new VertexAttributeDescriptor(VertexAttribute.Position, VertexAttributeFormat.Float32, 3),
                new VertexAttributeDescriptor(VertexAttribute.TexCoord0, VertexAttributeFormat.Float32, 4),
                new VertexAttributeDescriptor(VertexAttribute.TexCoord1, VertexAttributeFormat.Float32, 4));
            m_Mesh.SetVertexBufferData(m_V, 0, 0, m_V.Length);
            var t = new int[m_V.Length / 4 * 6];
            for (int i = 0, v = 0; i < t.Length; i += 6, v += 4)
            {
                t[i] = v; t[i + 1] = v + 1; t[i + 2] = v + 2; t[i + 3] = v; t[i + 4] = v + 2; t[i + 5] = v + 3;
            }
            m_Mesh.SetTriangles(t, 0, false);
            m_Mesh.bounds = new Bounds(Vector3.zero, Vector3.one * 4000f);
        }

        void OnDestroy()
        {
            if (m_Mesh != null) Destroy(m_Mesh);
            if (m_Mat != null) Destroy(m_Mat);
            if (s_Owner != this) return;
            s_Owner = null;
            Shader.SetGlobalFloat(s_TreadCount, 0f);
        }

        void LateUpdate()
        {
            if (World == null || World.Player == null || s_Owner != this) return;
            float dt = Time.deltaTime, now = Time.time;
            if (dt > 0f)
            {
                if (now >= m_NextPick) { m_NextPick = now + 0.5f; Pick(); }
                for (int i = 0; i < MaxWalkers; i++) if (m_Walkers[i].Who != null) Follow(ref m_Walkers[i], i == 0, dt, now);
            }
            PushTreads(now);
            if (m_Mesh == null || now >= m_Until) return;
            m_Mat.SetFloat(s_Now, now);
            Graphics.DrawMesh(m_Mesh, Matrix4x4.identity, m_Mat, 0, null, 0, null, ShadowCastingMode.Off, false);
        }

        // ── 누구를 볼지 ──────────────────────────────

        /// <summary>주인공과 가까운 적 몇을 고른다. 이미 보던 인형은 걷던 만큼과 젖은 신발을 잇는다.</summary>
        void Pick()
        {
            int level = GameSettings.Graphics, max = level <= 0 ? 4 : MaxWalkers, n = 1;
            m_Want[0] = World.Player;
            var me = World.Player.transform.position;
            for (int i = 0; i < World.Enemies.Count; i++)
            {
                var e = World.Enemies[i];
                if (e == null || e.IsDead) continue;
                float d = (e.transform.position - me).sqrMagnitude;
                if (d > Range * Range) continue;
                // 가까운 차례로 끼워 넣는다
                int at = n < max ? n++ : d < m_Far[max - 1] ? max - 1 : -1;
                if (at < 0) continue;
                for (; at > 1 && m_Far[at - 1] > d; at--) { m_Want[at] = m_Want[at - 1]; m_Far[at] = m_Far[at - 1]; }
                m_Want[at] = e; m_Far[at] = d;
            }
            for (int i = n; i < MaxWalkers; i++) m_Want[i] = null;
            System.Array.Copy(m_Walkers, m_Before, MaxWalkers);
            for (int i = 0; i < MaxWalkers; i++)
            {
                m_Walkers[i] = new Walker { Who = m_Want[i] };
                for (int k = 0; k < MaxWalkers && m_Want[i] != null; k++) if (m_Before[k].Who == m_Want[i]) { m_Walkers[i] = m_Before[k]; break; }
            }
        }

        // ── 걸음 ────────────────────────────────────

        void Follow(ref Walker w, bool own, float dt, float now)
        {
            var p = w.Who.transform.position;
            var move = p - w.Last;
            move.y = 0f;
            float gone = move.magnitude;
            w.Last = p;
            // 처음 보거나 순간 이동했거나 쓰러졌으면 걸음으로 치지 않는다
            if (!w.Known || gone > 2f || w.Who.IsDead) { w.Known = true; w.Speed = w.Gone = 0f; return; }
            w.Speed = Mathf.Lerp(w.Speed, gone / dt, 1f - Mathf.Exp(-dt * 12f));
            w.Wet = Mathf.Max(0f, w.Wet - dt / TrackRules.DrySeconds);
            if (w.Speed < 0.4f || gone < 1e-5f) return;
            var dir = move / gone;

            w.Trod += gone;
            if (w.Trod >= TreadGap)
            {
                w.Trod = 0f;
                // 먼 적이 주인공의 자리를 밀어내지 않게 가까운 둘만 남긴다
                if (own || w.Who == m_Walkers[1].Who)
                {
                    m_Trail[m_NextTrail] = new Vector4(p.x, p.z, now, 0f);
                    m_NextTrail = (m_NextTrail + 1) % Trail;
                }
            }
            if (now >= w.NextBrush && w.Speed > 0.9f) Brush(ref w, p, dir, now);

            w.Gone += gone;
            float crouch = w.Who is PlayerController pc && pc.IsCrouching ? 1f : 0f;
            if (w.Gone < TrackRules.Stride(w.Speed, crouch)) return;
            w.Gone = 0f;
            w.Left = !w.Left;
            Tread(ref w, p, dir, now);
        }

        static readonly Vector4 s_Snow = new Vector4(0.56f, 0.64f, 0.78f, 0.1f), s_Mud = new Vector4(0.42f, 0.39f, 0.36f, 0.16f), s_Sand = new Vector4(0.6f, 0.55f, 0.48f, 0.16f),
            s_Soil = new Vector4(0.6f, 0.56f, 0.52f, 0.06f), s_Damp = new Vector4(0.5f, 0.53f, 0.57f, 0f);

        /// <summary>한 발을 딛는다: 땅에 맞는 자국, 물결과 물방울, 먼지.</summary>
        void Tread(ref Walker w, Vector3 p, Vector3 dir, float now)
        {
            if (p.y > 0.25f) return;   // 상자나 계단 위
            var map = World.Map;
            bool rain = World.Weather == Weather.Rain, rich = GameSettings.Graphics > 0;
            var plan = map.Plan;
            var ground = TrackRules.GroundAt(plan, p.x, p.z, map.Layout, World.Weather);
            bool inside = plan != null && plan.Indoors(p.x, p.z, 0f);
            var mark = TrackRules.MarkOn(ground, rain && !inside ? 0f : w.Wet);   // 비에 젖은 바닥에는 젖은 발자국이 보이지 않는다
            w.Wet = TrackRules.WetAfterStep(w.Wet, ground, rain && !inside);

            // 뒷걸음이면 발끝은 몸이 보는 쪽이다
            var toe = Vector3.Dot(w.Who.transform.forward, dir) < -0.25f ? -dir : dir;
            var side = new Vector3(toe.z, 0f, -toe.x) * (w.Left ? -1f : 1f);
            var foot = p + dir * 0.1f + side * 0.1f;
            if (ground == TrackGround.Water)
            {
                bool open = TrackRules.Pooled(plan, p.x, p.z);
                if (rich)
                {
                    if (open) Ripple(foot, now, w.Speed);
                    Fx.StepSplash(foot + Vector3.up * 0.06f, dir, Mathf.Clamp01(w.Speed / 5f), Shade);
                }
                if (open) return;
                // 질퍽한 풀밭: 물낯이 없으므로 물방울만 튀고 진흙에 자국이 남는다
                ground = TrackGround.Mud;
                mark = TrackRules.MarkOn(ground, 0f);
            }
            if (mark.Depth > 0f)
            {
                var tint = ground == TrackGround.Snow ? s_Snow : ground == TrackGround.Mud ? s_Mud : ground == TrackGround.Sand ? s_Sand : ground == TrackGround.Soil ? s_Soil : s_Damp;
                // 마루와 나무다리는 땅보다 높이 깔려 있다
                foot.y = inside ? 0.112f : ground == TrackGround.Hard && plan != null && OnBridge(plan, p) ? 0.095f : 0.0655f;
                var col = Vector4.Lerp(Vector4.one, tint, mark.Depth);
                col.w = tint.w * mark.Depth;
                int cap = TrackRules.Capacity(GameSettings.Graphics);
                m_Next = m_Next >= cap ? 0 : m_Next;
                Put(m_Next, foot, toe * 0.17f, side * 0.1f, now, mark.Life, col);
                m_Next++;
            }
            float dust = rich && !inside ? TrackRules.DustOf(ground, World.Weather, w.Speed) : 0f;
            if (dust > 0.05f)
                Fx.StepDust(foot + Vector3.up * 0.05f, -dir, dust, (ground == TrackGround.Sand ? new Color(0.78f, 0.7f, 0.54f) : new Color(0.6f, 0.52f, 0.41f)) * Shade);
        }

        static bool OnBridge(MapPlan plan, Vector3 p)
        {
            foreach (var b in plan.Bridges) if (!b.Stone && p.x > b.X0 && p.x < b.X1 && p.z > b.Z0 && p.z < b.Z1) return true;
            return false;
        }

        float Shade => Mathf.Lerp(1f, 0.35f, World.Darkness);

        void Ripple(Vector3 p, float now, float speed)
        {
            p.y = 0.0665f;
            float r = Mathf.Lerp(0.45f, 0.85f, speed / 5f);
            Put(MaxPrints + m_NextRipple, p, Vector3.forward * r, Vector3.right * r, now, 1.3f, new Vector4(0.9f, 0.96f, 1f, -1f));
            m_NextRipple = (m_NextRipple + 1) % MaxRipples;
        }

        /// <summary>그물의 한 칸을 새 네모로 바꾼다 (그 네 점만 올린다).</summary>
        void Put(int slot, Vector3 p, Vector3 up, Vector3 right, float now, float life, Vector4 tint)
        {
            if (m_Mesh == null) return;
            int v = slot * 4;
            for (int k = 0; k < 4; k++)
            {
                float x = k == 0 || k == 3 ? -1f : 1f, y = k < 2 ? -1f : 1f;
                m_V[v + k] = new Vert { P = p + right * x + up * y, Uv = new Vector4(x, y, now, life), Tint = tint };
            }
            m_Mesh.SetVertexBufferData(m_V, v, v, 4, 0, MeshUpdateFlags.DontRecalculateBounds | MeshUpdateFlags.DontValidateIndices | MeshUpdateFlags.DontNotifyMeshUsers);
            m_Until = Mathf.Max(m_Until, now + life);
        }

        // ── 풀과 덤불 ─────────────────────────────────

        /// <summary>지금 서 있는 인형과 방금 지나간 자리를 풀밭과 잎 셰이더에 넘긴다. xy 자리, z 눌린 정도, w 지나간 뒤의 시간(서 있는 인형은 -1).</summary>
        void PushTreads(float now)
        {
            int n = 0;
            for (int i = 0; i < MaxWalkers && n < Bodies; i++)
            {
                var who = m_Walkers[i].Who;
                if (who == null || who.IsDead) continue;
                var p = who.transform.position;
                if (p.y < 0.6f) m_Tread[n++] = new Vector4(p.x, p.z, 1f, -1f);
            }
            if (GameSettings.Graphics > 0)
                for (int i = 0; i < Trail; i++)
                {
                    float age = now - m_Trail[i].z, k = TrackRules.Pressed(age);
                    if (k > 0.01f) m_Tread[n++] = new Vector4(m_Trail[i].x, m_Trail[i].y, k, age);
                }
            Shader.SetGlobalVectorArray(s_Tread, m_Tread);
            Shader.SetGlobalFloat(s_TreadCount, n);
        }

        /// <summary>덤불을 칸으로 나눠 이어 둔다 (걸을 때마다 모두 훑지 않게).</summary>
        void SortBushes()
        {
            var all = World.BushSpots;
            m_BushWide = Mathf.CeilToInt(RaidWorld.HalfSize * 2f / BushCell) + 2;
            m_BushHead = new int[m_BushWide * m_BushWide];
            m_BushLink = new int[all.Count];
            for (int i = 0; i < m_BushHead.Length; i++) m_BushHead[i] = -1;
            for (int i = 0; i < all.Count; i++)
            {
                int c = BushAt(all[i].x) * m_BushWide + BushAt(all[i].y);
                m_BushLink[i] = m_BushHead[c];
                m_BushHead[c] = i;
            }
        }

        int BushAt(float v) => Mathf.Clamp((int)((v + RaidWorld.HalfSize) / BushCell) + 1, 0, m_BushWide - 1);

        /// <summary>덤불을 스치면 잎이 몇 장 떨어진다 (흔들림은 셰이더가 한다).</summary>
        void Brush(ref Walker w, Vector3 p, Vector3 dir, float now)
        {
            int cx = BushAt(p.x), cz = BushAt(p.z);
            for (int x = Mathf.Max(0, cx - 1); x <= cx + 1 && x < m_BushWide; x++)
                for (int z = Mathf.Max(0, cz - 1); z <= cz + 1 && z < m_BushWide; z++)
                    for (int i = m_BushHead[x * m_BushWide + z]; i >= 0; i = m_BushLink[i])
                    {
                        var b = World.BushSpots[i];
                        float dx = b.x - p.x, dz = b.y - p.z, r = b.z + 0.3f;
                        if (dx * dx + dz * dz > r * r) continue;
                        w.NextBrush = now + 0.45f;
                        Color leaf;
                        switch ((BushKind)(int)b.w)
                        {
                            case BushKind.Snowy: leaf = new Color(0.86f, 0.9f, 0.96f); break;
                            case BushKind.Twig: leaf = new Color(0.44f, 0.35f, 0.25f); break;
                            case BushKind.Flower: leaf = new Color(0.86f, 0.62f, 0.68f); break;
                            case BushKind.Reed: leaf = new Color(0.68f, 0.6f, 0.38f); break;
                            default: leaf = new Color(0.3f, 0.43f, 0.2f); break;
                        }
                        Fx.BrushLeaves(new Vector3(p.x + dx * 0.4f, 0.45f, p.z + dz * 0.4f), dir, GameSettings.Graphics <= 0 ? 1 : 3, leaf * Shade, (BushKind)(int)b.w == BushKind.Snowy);
                        return;
                    }
        }
    }

    // ── 걸음의 작은 조각 (그림은 다른 효과와 같은 그물에 들어간다) ──
    public partial class Fx
    {
        /// <summary>얕은 물을 디딜 때 튀는 물방울 몇 개. power 는 걷는 세기(0~1).</summary>
        public static void StepSplash(Vector3 pos, Vector3 dir, float power, float shade)
        {
            if (Load > 0.7f) return;
            var c = new Color(0.78f, 0.86f, 0.92f) * shade;
            for (int i = 3 + Mathf.RoundToInt(power * 5f); i > 0; i--)
            {
                ref var d = ref Spawn(Mode.Stretch, CellSoft, pos, Random.Range(0.22f, 0.4f));
                var side = Random.insideUnitCircle * (0.5f + power);
                d.Vel = new Vector3(side.x, Random.Range(0.8f, 1.5f + power * 1.3f), side.y) + dir * power * 0.8f;
                d.Grav = 9.8f; d.Drag = 0.5f;
                d.Size0 = 0.028f; d.Size1 = 0.014f; d.Len = 0.035f;
                d.C0 = A(c, 0.75f); d.C1 = A(c, 0.1f);
            }
        }

        /// <summary>마른 흙과 모래를 디딜 때 이는 옅은 먼지.</summary>
        public static void StepDust(Vector3 pos, Vector3 back, float power, Color color)
        {
            if (Load > 0.7f) return;
            for (int i = power > 0.6f ? 2 : 1; i > 0; i--)
            {
                ref var p = ref Spawn(Mode.Billboard, CellPuff, pos, Random.Range(0.5f, 0.9f));
                p.Vel = back * Random.Range(0.1f, 0.5f) + new Vector3(Random.Range(-0.25f, 0.25f), 0.15f + 0.15f * power, Random.Range(-0.25f, 0.25f));
                p.Drag = 2.5f;
                p.Size0 = 0.08f; p.Size1 = Random.Range(0.25f, 0.4f) * (0.7f + 0.5f * power);
                p.Rot = Random.Range(0f, 360f); p.RotVel = Random.Range(-30f, 30f);
                p.C0 = A(color, 0.1f + 0.16f * power); p.C1 = A(color, 0f);
                p.FadeIn = 0.06f;
            }
        }

        /// <summary>덤불에서 떨어지는 잎 몇 장 (눈을 인 덤불이면 눈가루).</summary>
        public static void BrushLeaves(Vector3 pos, Vector3 dir, int n, Color color, bool snow)
        {
            if (Load > 0.7f) return;
            for (; n > 0; n--)
            {
                ref var b = ref Spawn(Mode.Billboard, snow ? CellSoft : CellLeaf, pos + Random.insideUnitSphere * 0.25f, Random.Range(0.9f, 1.5f));
                b.Vel = dir * Random.Range(0.2f, 0.9f) + new Vector3(Random.Range(-0.5f, 0.5f), Random.Range(0.3f, 0.9f), Random.Range(-0.5f, 0.5f));
                b.Grav = snow ? 5f : 2.2f; b.Drag = 2f;
                b.Bounce = true; b.FloorY = 0.075f;
                b.Size0 = b.Size1 = Random.Range(0.035f, 0.06f);
                b.Rot = Random.Range(0f, 360f); b.RotVel = Random.Range(-260f, 260f);
                var k = color * Random.Range(0.8f, 1.15f);
                b.C0 = A(k, 1f); b.C1 = A(k, 0.3f);
            }
        }
    }
}
