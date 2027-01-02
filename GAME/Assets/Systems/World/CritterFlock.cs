using System.Collections.Generic;
using Dollcov.Core.Nature;
using Dollcov.Core.Progress;
using UnityEngine;

namespace Dollcov.Game
{
    public partial class Fx
    {
        /// <summary>물 위에 번지는 동그라미 하나 (뛰어든 개구리, 달아난 물고기).</summary>
        public static void WaterRing(Vector3 pos, float size)
        {
            ref var r = ref Spawn(Mode.Flat, CellRing, new Vector3(pos.x, 0.068f, pos.z), 1.1f);
            r.Axis = Vector3.up;
            r.Size0 = size * 0.2f; r.Size1 = size;
            r.C0 = A(new Color(0.75f, 0.85f, 0.88f), 0.4f); r.C1 = A(new Color(0.75f, 0.85f, 0.88f), 0f);
        }
    }

    /// <summary>
    /// 주인공 둘레의 작은 짐승: 새·쥐·다람쥐·토끼·개구리·나비·잠자리·물고기. 누가 다가오거나 큰 소리가 나면 달아나 숨는다.
    /// 까마귀 떼(<see cref="CrowFlocks"/>)보다 작고 가까이에 있으며 소리를 내지 않는다. 충돌체가 없고 적은 이것을 보지도 듣지도 않는다.
    /// 그물은 갈래마다 한 번만 만들어 돌려 쓰고, 움직이는 몸은 재어 둔 수만큼만 둔다.
    /// </summary>
    public sealed class CritterFlock : MonoBehaviour
    {
        const int MostBeasts = 18, FewBeasts = 7;
        const float Forget = 52f;

        enum State : byte { Rest, Flee, Hide }

        sealed class Beast
        {
            public Transform T;
            public MeshFilter F;
            public Vector3 Vel, Home;
            public float Size, Grow, Phase, Delay, Next, Until, Hop;
            public int V;
            public State Now;
        }

        sealed class Group
        {
            public Critter Kind;
            public Vector3 At;
            public bool Scared;
            public readonly List<Beast> Beasts = new List<Beast>();
        }

        public RaidWorld World;
        readonly List<Group> m_Groups = new List<Group>();
        readonly Stack<Group> m_SpareGroups = new Stack<Group>();
        readonly Stack<Beast> m_Spare = new Stack<Beast>();
        readonly Dictionary<int, Mesh> m_Meshes = new Dictionary<int, Mesh>();
        int m_Out;
        float m_NextTry, m_NextLook;

        void Start()
        {
            m_NextTry = Time.time + 1f;
            Noise.Emitted += OnNoise;
        }

        void OnDestroy()
        {
            Noise.Emitted -= OnNoise;
            foreach (var m in m_Meshes.Values) if (m != null) Destroy(m);
        }

        Mesh Look(Critter k, bool moving, int v)
        {
            int key = (int)k * 8 + v * 2 + (moving ? 1 : 0);
            if (!m_Meshes.TryGetValue(key, out var m)) m_Meshes[key] = m = RaidWorld.StirBake(CritterShapes.Make(k, moving, v), "작은 짐승 " + k);
            return m;
        }

        Beast Hatch(Critter k, int v, bool moving)
        {
            Beast b;
            if (m_Spare.Count > 0) { b = m_Spare.Pop(); b.F.sharedMesh = Look(k, moving, v); b.T.gameObject.SetActive(true); }
            else
            {
                var go = new GameObject("작은 짐승");
                go.transform.SetParent(transform, false);
                RaidWorld.StirRenderer(go, Look(k, moving, v), false);
                b = new Beast { T = go.transform, F = go.GetComponent<MeshFilter>() };
            }
            b.V = v; b.Now = State.Rest; b.Grow = 0f; b.Vel = Vector3.zero; b.Hop = 0f;
            b.Size = Random.Range(0.92f, 1.12f); b.Phase = Random.Range(0f, 6.28f); b.Next = Time.time + Random.Range(0.1f, 1.4f);
            b.T.localScale = Vector3.zero;
            m_Out++;
            return b;
        }

        void Release(Beast b) { b.T.gameObject.SetActive(false); m_Spare.Push(b); m_Out--; }

        void Drop(int i)
        {
            var g = m_Groups[i];
            foreach (var b in g.Beasts) Release(b);
            g.Beasts.Clear();
            m_Groups.RemoveAt(i);
            m_SpareGroups.Push(g);
        }

        void OnNoise(Vector3 pos, float radius, Actor source, float _)
        {
            if (radius < 8f) return;
            foreach (var g in m_Groups) if (!g.Scared && (pos - g.At).sqrMagnitude < radius * radius * 0.4f) Scare(g, pos);
        }

        void Scare(Group g, Vector3 from)
        {
            bool hovers = LivingRules.Hovers(g.Kind);
            g.Scared = !hovers;   // 나비와 잠자리는 비켜났다가 다시 맴돈다
            foreach (var b in g.Beasts)
            {
                if (b.Now != State.Rest) continue;
                var away = b.T.position - from; away.y = 0f;
                away = away.sqrMagnitude > 0.01f ? away.normalized : Vector3.forward;
                away = Quaternion.Euler(0f, Random.Range(-40f, 40f), 0f) * away;
                b.Delay = Time.time + (hovers ? 0f : Random.Range(0f, 0.35f));
                b.Until = b.Delay + (hovers ? 1.6f : g.Kind == Critter.Fish ? 1.3f : g.Kind == Critter.Frog ? 2.6f : 6.5f);
                b.Now = State.Flee;
                b.Hop = 0f; b.Next = 0f;
                float v = LivingRules.Flee(g.Kind) * Random.Range(0.85f, 1.15f);
                b.Vel = away * v;
                if (LivingRules.Flies(g.Kind)) b.Vel += Vector3.up * Random.Range(2f, 3.4f);
            }
        }

        void Update()
        {
            if (World == null || !World.Ready || World.Player == null || Time.timeScale <= 0f || RaidWorld.StirMat == null) return;
            var me = World.Player.transform.position;
            if (Time.time >= m_NextTry)
            {
                m_NextTry = Time.time + Random.Range(1.6f, 3.6f);
                if (m_Out < (GameSettings.Graphics <= 0 ? FewBeasts : MostBeasts) - 3) TrySettle(me);
            }
            bool look = Time.time >= m_NextLook;
            if (look) m_NextLook = Time.time + 0.15f;
            float dt = Time.deltaTime;
            for (int i = m_Groups.Count - 1; i >= 0; i--)
            {
                var g = m_Groups[i];
                if (g.Beasts.Count == 0 || (g.At - me).sqrMagnitude > Forget * Forget) { Drop(i); continue; }
                if (look && !g.Scared)
                {
                    float shy = LivingRules.Shy(g.Kind);
                    foreach (var a in Actor.All)
                    {
                        if (a == null || a.IsDead) continue;
                        var d = a.transform.position - g.At; d.y = 0f;
                        if (d.sqrMagnitude > (shy + 3f) * (shy + 3f) || !Close(g, a.transform.position, shy)) continue;
                        Scare(g, a.transform.position);
                        break;
                    }
                }
                for (int k = g.Beasts.Count - 1; k >= 0; k--)
                {
                    var b = g.Beasts[k];
                    if (b.Now == State.Hide)
                    {
                        b.Grow -= dt * 4f;
                        if (b.Grow <= 0f) { Release(b); g.Beasts.RemoveAt(k); continue; }
                    }
                    else b.Grow = Mathf.Min(1f, b.Grow + dt * 2.5f);
                    b.T.localScale = Vector3.one * (b.Size * b.Grow);
                    Move(g, b, dt);
                }
            }
        }

        static bool Close(Group g, Vector3 p, float r)
        {
            foreach (var b in g.Beasts)
            {
                var d = b.T.position - p; d.y = 0f;
                if (d.sqrMagnitude < r * r) return true;
            }
            return false;
        }

        void Move(Group g, Beast b, float dt)
        {
            bool flee = b.Now != State.Rest && Time.time >= b.Delay;
            if (flee && b.Now == State.Flee && Time.time > b.Until)
            {
                if (LivingRules.Hovers(g.Kind)) { b.Now = State.Rest; b.Home = b.T.position; b.Home.y = 0f; g.At = b.Home; }
                else Hide(g, b);
            }
            if (LivingRules.Hovers(g.Kind)) Hover(g, b, flee, dt);
            else if (g.Kind == Critter.Fish) Swim(b, flee, dt);
            else if (flee && LivingRules.Flies(g.Kind)) Fly(g, b, dt);
            else if (flee) Run(g, b, dt);
            else Idle(g, b, dt);
        }

        static void Hide(Group g, Beast b)
        {
            if (b.Now == State.Hide) return;
            b.Now = State.Hide;
            if (g.Kind == Critter.Fish) Fx.WaterRing(b.T.position, 1.1f);
        }

        /// <summary>쉬는 동안: 두리번거리고, 쪼고, 몇 걸음 콩콩 뛴다.</summary>
        void Idle(Group g, Beast b, float dt)
        {
            if (b.Now != State.Rest)
            {
                // 놀라서 막 달아나려는 참: 제자리에 선다 (여기서 콩콩 뛰면 정해 둔 달아날 방향과 빠르기를 잃는다)
                var at = b.T.position;
                at.y = Mathf.MoveTowards(at.y, 0.03f, dt);
                b.T.position = at;
                return;
            }
            if (b.Hop > 0f)
            {
                // 뛰는 중: 짧은 포물선
                b.Hop -= dt;
                var p = b.T.position + b.Vel * dt;
                p.y = 0.03f + Mathf.Max(0f, Mathf.Sin(Mathf.Clamp01(b.Hop / 0.22f) * Mathf.PI)) * 0.09f;
                b.T.position = p;
                return;
            }
            if (Time.time < b.Next) return;
            bool calm = g.Kind == Critter.Frog;
            b.Next = Time.time + (calm ? Random.Range(1.5f, 5f) : Random.Range(0.25f, 1.7f));
            float yaw = b.T.eulerAngles.y, roll = Random.value;
            if (roll < 0.36f && !calm) { b.T.rotation = Quaternion.Euler(LivingRules.Flies(g.Kind) ? Random.Range(24f, 38f) : Random.Range(4f, 12f), yaw, 0f); return; }
            b.T.rotation = Quaternion.Euler(0f, yaw + Random.Range(-70f, 70f), 0f);
            if (roll < 0.62f) return;
            float far = g.Kind == Critter.Hare ? 0.5f : g.Kind == Critter.Rat ? 0.45f : 0.24f;
            var to = b.T.position + b.T.forward * far;
            if ((to - g.At).sqrMagnitude > 6f || Shut(to, g.Kind)) return;
            b.Vel = b.T.forward * (far / 0.22f);
            b.Hop = 0.22f;
        }

        /// <summary>그 자리를 벽이나 물건, 물이 막는지.</summary>
        bool Shut(Vector3 p, Critter k)
        {
            var plan = World.Map.Plan;
            return plan != null && (k == Critter.Frog ? plan.HitsWall(p.x, p.z, 0.15f) || plan.HitsItem(p.x, p.z, 0.15f) : plan.Hits(p.x, p.z, 0.18f));
        }

        void Fly(Group g, Beast b, float dt)
        {
            if (b.Hop == 0f) { b.Hop = 1f; b.F.sharedMesh = Look(g.Kind, true, b.V); }
            b.Vel += Vector3.up * (0.6f * dt);
            b.T.position += b.Vel * dt;
            b.T.rotation = Quaternion.Slerp(b.T.rotation, Quaternion.LookRotation(b.Vel), dt * 7f);
        }

        /// <summary>네발짐승과 개구리: 막히면 옆으로 꺾고, 꺾을 데가 없거나 멀리 가면 숨는다. 개구리는 물에 뛰어든다.</summary>
        void Run(Group g, Beast b, float dt)
        {
            bool frog = g.Kind == Critter.Frog;
            if (b.Hop == 0f) { b.Hop = 1f; b.F.sharedMesh = Look(g.Kind, true, b.V); }
            var p = b.T.position;
            if (Time.time >= b.Next && b.Now == State.Flee)
            {
                b.Next = Time.time + 0.12f;
                if (frog && World.Map.Plan != null && World.Map.Plan.InWater(p.x, p.z, -0.35f)) { Fx.WaterRing(p, 0.9f); Hide(g, b); return; }
                if (Shut(p + b.Vel.normalized * 0.7f, g.Kind))
                {
                    var was = b.Vel;
                    bool free = false;
                    for (int k = 1; k <= 4 && !free; k++)
                    {
                        b.Vel = Quaternion.Euler(0f, (k % 2 == 0 ? -1f : 1f) * (k + 1) / 2 * 50f, 0f) * was;
                        free = !Shut(p + b.Vel.normalized * 0.7f, g.Kind);
                    }
                    if (!free) { b.Vel = Vector3.zero; Hide(g, b); return; }
                }
            }
            if (b.Vel.sqrMagnitude < 0.01f) return;
            b.Phase += dt * (frog ? 5.4f : g.Kind == Critter.Hare ? 9f : 13f);
            float hop = Mathf.Abs(Mathf.Sin(b.Phase));
            // 개구리는 뛰어오른 동안에만 나아간다
            p += b.Vel * (dt * (frog ? 0.35f + 1.1f * hop : 1f));
            p.y = 0.02f + hop * (frog ? 0.34f : g.Kind == Critter.Hare ? 0.2f : g.Kind == Critter.Squirrel ? 0.1f : 0.025f);
            b.T.position = p;
            float tip = Mathf.Cos(b.Phase) * (Mathf.Sin(b.Phase) < 0f ? 1f : -1f) * (g.Kind == Critter.Rat ? 2f : 13f);
            b.T.rotation = Quaternion.Slerp(b.T.rotation, Quaternion.LookRotation(b.Vel) * Quaternion.Euler(tip, 0f, 0f), dt * 14f);
        }

        /// <summary>나비는 꽃 위를 팔랑거리고, 잠자리는 멈췄다가 휙 옮겨 간다.</summary>
        void Hover(Group g, Beast b, bool flee, float dt)
        {
            bool dart = g.Kind == Critter.Dragonfly;
            var p = b.T.position;
            if (flee) b.Vel.y = Mathf.MoveTowards(b.Vel.y, p.y < 2.2f ? 1.1f : 0f, dt * 4f);
            else
            {
                if (Time.time >= b.Next)
                {
                    b.Next = Time.time + (dart ? Random.Range(0.7f, 2f) : Random.Range(0.3f, 0.9f));
                    var to = b.Home + new Vector3(Random.Range(-2.4f, 2.4f), Random.Range(0.35f, dart ? 1.3f : 1.1f), Random.Range(-2.4f, 2.4f)) - p;
                    b.Vel = dart ? Random.value < 0.4f ? Vector3.zero : to.normalized * Random.Range(2f, 3.6f) : Vector3.ClampMagnitude(to, 1f) * 0.9f;
                }
                if (dart) b.Vel *= Mathf.Exp(-dt * 1.8f);
            }
            p += b.Vel * dt;
            b.Phase += dt;
            if (!dart) p.y += Mathf.Sin(b.Phase * 7f) * dt * 0.7f;
            p.y = Mathf.Clamp(p.y, 0.25f, 2.6f);
            b.T.position = p;
            var flat = new Vector3(b.Vel.x, 0f, b.Vel.z);
            if (flat.sqrMagnitude > 0.02f) b.T.rotation = Quaternion.Slerp(b.T.rotation, Quaternion.LookRotation(flat), dt * (dart ? 10f : 4f));
        }

        void Swim(Beast b, bool flee, float dt)
        {
            if (Time.time >= b.Next)
            {
                b.Next = Time.time + 0.16f;
                if (b.Now == State.Rest) b.Vel = Quaternion.Euler(0f, Mathf.Sin(Time.time * 0.5f + b.Phase) * 9f, 0f) * b.Vel.normalized * 0.42f;
                // 기슭에 닿기 전에 돌아선다
                for (int k = 0; k < 8 && !World.FishWater(b.T.position.x + b.Vel.normalized.x * 0.9f, b.T.position.z + b.Vel.normalized.z * 0.9f); k++) b.Vel = Quaternion.Euler(0f, 45f, 0f) * b.Vel;
            }
            if (flee && b.Hop == 0f) { b.Hop = 1f; b.F.sharedMesh = Look(Critter.Fish, true, b.V); Fx.WaterRing(b.T.position, 0.8f); }
            var p = b.T.position + b.Vel * dt;
            p.y = 0.0592f;
            b.T.position = p;
            if (b.Vel.sqrMagnitude > 0.001f) b.T.rotation = Quaternion.Slerp(b.T.rotation, Quaternion.LookRotation(b.Vel), dt * 5f);
        }

        // ── 자리 잡기 ─────────────────────────────

        void TrySettle(Vector3 me)
        {
            bool night = World.IsNight, fish = !night && World.Weather != Weather.Blizzard && Random.value < 0.34f;
            for (int tries = 0; tries < 10; tries++)
            {
                float a = Random.Range(0f, Mathf.PI * 2f), d = fish ? Random.Range(9f, 26f) : Random.Range(20f, 36f);
                var p = new Vector3(me.x + Mathf.Cos(a) * d, 0.03f, me.z + Mathf.Sin(a) * d);
                if (Mathf.Abs(p.x) > RaidWorld.HalfSize - 5f || Mathf.Abs(p.z) > RaidWorld.HalfSize - 5f) continue;
                var kind = fish ? Critter.Fish : LivingRules.Ground(World.ZoneAt(p), night, World.Weather, Random.value);
                if (kind == Critter.None || !Fits(kind, p)) continue;
                float shy = LivingRules.Shy(kind) + 3f;
                bool near = false;
                foreach (var x in Actor.All) near |= x != null && !x.IsDead && (x.transform.position - p).sqrMagnitude < shy * shy;
                foreach (var g in m_Groups) near |= (g.At - p).sqrMagnitude < 64f;
                if (!near) { Settle(kind, p); return; }
            }
        }

        bool Fits(Critter k, Vector3 p)
        {
            var plan = World.Map.Plan;
            if (k == Critter.Fish) return World.FishWater(p.x, p.z);
            if (plan == null) return !Physics.CheckSphere(p + Vector3.up * 1.2f, 1f, Layers.ShotMask, QueryTriggerInteraction.Ignore);
            if (plan.Indoors(p.x, p.z, 0.8f) || plan.Hits(p.x, p.z, k == Critter.Frog || k == Critter.Rat ? 0.3f : 0.9f)) return false;
            if (k == Critter.Frog) return plan.InWater(p.x, p.z, 3f);
            if (LivingRules.Hovers(k) && plan.OnPaved(p.x, p.z, 0f)) return false;
            // 설계도에 없는 소품과 나무
            return !Physics.CheckSphere(p + Vector3.up * 0.9f, 0.7f, Layers.ShotMask, QueryTriggerInteraction.Ignore);
        }

        /// <summary>그 자리에 한 무리를 둔다 (화면 찍기 도구도 부른다).</summary>
        public void Settle(Critter kind, Vector3 p)
        {
            var g = m_SpareGroups.Count > 0 ? m_SpareGroups.Pop() : new Group();
            g.Kind = kind; g.At = p; g.Scared = false;
            var (least, most) = LivingRules.Group(kind);
            bool hovers = LivingRules.Hovers(kind);
            for (int n = Random.Range(least, most + 1); n > 0; n--)
            {
                var off = Random.insideUnitCircle * (most > 1 ? 1.5f : 0f);
                var at = p + new Vector3(off.x, 0f, off.y);
                if (kind == Critter.Fish ? !World.FishWater(at.x, at.z) : !hovers && Shut(at, kind)) at = p;
                // 눈밭의 토끼는 흰 털이고, 다른 곳의 토끼는 갈색이다
                int v = kind == Critter.Hare ? World.ZoneAt(p) == MapLayout.Snow ? 2 : Random.Range(0, 2) : Random.Range(0, 3);
                var b = Hatch(kind, v, hovers);
                b.Home = at;
                if (hovers) at.y = Random.Range(0.4f, 1.1f);
                b.T.SetPositionAndRotation(at, Quaternion.Euler(0f, Random.Range(0f, 360f), 0f));
                if (kind == Critter.Fish) b.Vel = b.T.forward * 0.42f;
                g.Beasts.Add(b);
            }
            m_Groups.Add(g);
        }
    }
}
