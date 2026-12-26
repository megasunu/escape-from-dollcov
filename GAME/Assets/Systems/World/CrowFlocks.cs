using System.Collections.Generic;
using Dollcov.Core.Progress;
using UnityEngine;

namespace Dollcov.Game
{
    /// <summary>
    /// 땅에 내려앉아 모이를 쪼는 까마귀 떼. 누가 가까이 오거나 큰 소리가 나면 한꺼번에 날아오른다.
    /// 적이 지나갈 때도 날아오르므로, 멀리서 새가 뜨면 거기에 누가 있다는 뜻이다. 밤과 비·눈보라에는 없다.
    /// </summary>
    public sealed class CrowFlocks : MonoBehaviour
    {
        const int MaxFlocks = 3;
        const float Scare = 6.5f;

        sealed class Bird
        {
            public Transform Body, Left, Right;
            public Vector3 Vel;
            public float Phase, Delay, Next;
            public bool Flying;
        }

        sealed class Flock
        {
            public Vector3 At;
            public readonly List<Bird> Birds = new List<Bird>();
            public bool Up;
            public float Since;
        }

        public RaidWorld World;
        readonly List<Flock> m_Flocks = new List<Flock>();
        readonly Stack<Bird> m_Spare = new Stack<Bird>();
        float m_NextTry, m_NextLook;
        Mesh m_Body, m_Wing;
        Material m_Mat;
        static readonly Snd s_Caw = new Snd("amb.crow.0", "amb.crow.1") { Pitch = 0.12f, VolJitter = 0.2f, Ref = 12f, Max = 75f, Limit = 3, Priority = 0.6f };
        static readonly Snd s_Flap = new Snd("amb.leaves.0") { Pitch = 0.1f, VolJitter = 0.2f, Ref = 8f, Max = 45f, Limit = 2, Priority = 0.5f };

        void Start()
        {
            m_Mat = Surfaces.Get(Surf.Plaster, new Color(0.075f, 0.075f, 0.095f));
            m_Body = BodyMesh();
            m_Wing = new Mesh { name = "까마귀 날개" };
            m_Wing.vertices = new[] { new Vector3(0, 0, 0.1f), new Vector3(0, 0, -0.1f), new Vector3(0.24f, 0.01f, 0.09f), new Vector3(0.42f, 0, -0.07f),
                                      new Vector3(0, 0, 0.1f), new Vector3(0, 0, -0.1f), new Vector3(0.24f, 0.01f, 0.09f), new Vector3(0.42f, 0, -0.07f) };
            m_Wing.triangles = new[] { 0, 2, 1, 2, 3, 1, 4, 5, 6, 6, 5, 7 };
            m_Wing.RecalculateNormals();
            m_NextTry = Time.time + 2f;
            Noise.Emitted += OnNoise;
        }

        void OnDestroy()
        {
            Noise.Emitted -= OnNoise;
            if (m_Body != null) Destroy(m_Body);
            if (m_Wing != null) Destroy(m_Wing);
        }

        static Mesh BodyMesh()
        {
            // 부리 끝에서 꼬리까지 여섯모 고리를 이은 몸통
            float[] z = { 0.27f, 0.2f, 0.13f, 0.02f, -0.12f, -0.3f }, r = { 0.006f, 0.022f, 0.052f, 0.075f, 0.05f, 0.03f }, y = { 0.19f, 0.2f, 0.2f, 0.15f, 0.12f, 0.1f };
            var v = new List<Vector3>();
            var t = new List<int>();
            for (int i = 0; i < z.Length; i++)
                for (int k = 0; k < 6; k++)
                {
                    float a = k * Mathf.PI / 3f;
                    v.Add(new Vector3(Mathf.Cos(a) * r[i] * (i == z.Length - 1 ? 1.7f : 1f), y[i] + Mathf.Sin(a) * r[i] * (i == z.Length - 1 ? 0.3f : 1f), z[i]));
                }
            for (int i = 0; i + 1 < z.Length; i++)
                for (int k = 0; k < 6; k++)
                {
                    int a = i * 6 + k, b = i * 6 + (k + 1) % 6, c = a + 6, d = b + 6;
                    t.AddRange(new[] { a, c, b, b, c, d });
                }
            var m = new Mesh { name = "까마귀 몸" };
            m.SetVertices(v);
            m.SetTriangles(t, 0);
            m.RecalculateNormals();
            m.RecalculateBounds();
            return m;
        }

        Transform Part(string name, Transform parent, Mesh mesh)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            var r = go.AddComponent<MeshRenderer>();
            r.sharedMaterial = m_Mat;
            r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            return go.transform;
        }

        Bird Hatch()
        {
            if (m_Spare.Count > 0)
            {
                var old = m_Spare.Pop();
                old.Body.gameObject.SetActive(true);
                return old;
            }
            var b = new Bird { Body = Part("까마귀", transform, m_Body) };
            b.Left = Part("왼 날개", b.Body, m_Wing);
            b.Right = Part("오른 날개", b.Body, m_Wing);
            b.Left.localPosition = b.Right.localPosition = new Vector3(0, 0.17f, 0.02f);
            b.Left.localScale = new Vector3(-1f, 1f, 1f);
            return b;
        }

        void Release(Flock f)
        {
            foreach (var b in f.Birds)
            {
                b.Body.gameObject.SetActive(false);
                m_Spare.Push(b);
            }
            m_Flocks.Remove(f);
        }

        void OnNoise(Vector3 pos, float radius, Actor source, float _)
        {
            foreach (var f in m_Flocks)
                if (!f.Up && radius > 8f && Vector3.Distance(pos, f.At) < radius * 0.7f) Flush(f, pos);
        }

        void Flush(Flock f, Vector3 from)
        {
            f.Up = true;
            f.Since = Time.time;
            var away = f.At - from;
            away.y = 0;
            away = away.sqrMagnitude > 0.01f ? away.normalized : Vector3.forward;
            foreach (var b in f.Birds)
            {
                var side = Quaternion.Euler(0, Random.Range(-55f, 55f), 0) * away;
                b.Vel = side * Random.Range(4.5f, 7.5f) + Vector3.up * Random.Range(2.6f, 4.2f);
                b.Delay = Time.time + Random.Range(0f, 0.45f);
            }
            Sfx.Play(s_Flap, f.At + Vector3.up, 0.9f);
            Sfx.Play(s_Caw, f.At + Vector3.up * 2f, 0.8f);
        }

        void Update()
        {
            if (World == null || !World.Ready || World.Player == null || Time.timeScale <= 0f) return;
            var me = World.Player.transform.position;
            if (Time.time >= m_NextTry)
            {
                m_NextTry = Time.time + Random.Range(5f, 12f);
                bool calm = !World.IsNight && World.Weather != Weather.Rain && World.Weather != Weather.Blizzard;
                if (calm && m_Flocks.Count < MaxFlocks) TryLand(me);
            }
            bool look = Time.time >= m_NextLook;
            if (look) m_NextLook = Time.time + 0.2f;
            for (int i = m_Flocks.Count - 1; i >= 0; i--)
            {
                var f = m_Flocks[i];
                if (f.Up ? Time.time - f.Since > 9f : (f.At - me).sqrMagnitude > 75f * 75f) { Release(f); continue; }
                if (!f.Up && look)
                    foreach (var a in Actor.All)
                        if (a != null && !a.IsDead && (a.transform.position - f.At).sqrMagnitude < Scare * Scare) { Flush(f, a.transform.position); break; }
                foreach (var b in f.Birds) Move(f, b);
            }
        }

        static void Move(Flock f, Bird b)
        {
            float dt = Time.deltaTime;
            if (f.Up && Time.time >= b.Delay)
            {
                b.Flying = true;
                b.Vel += Vector3.up * (0.5f * dt);
                b.Body.position += b.Vel * dt;
                b.Body.rotation = Quaternion.Slerp(b.Body.rotation, Quaternion.LookRotation(b.Vel), dt * 6f);
                float beat = Mathf.Sin(Time.time * 21f + b.Phase) * 48f + 8f;
                b.Right.localRotation = Quaternion.Euler(0, 0, beat);
                b.Left.localRotation = Quaternion.Euler(0, 0, -beat);
                return;
            }
            if (Time.time < b.Next) return;
            // 앉은 새: 두리번거리다 콩콩 뛰고 땅을 쫀다
            b.Next = Time.time + Random.Range(0.25f, 1.6f);
            float roll = Random.value;
            var e = b.Body.eulerAngles;
            if (roll < 0.4f) b.Body.rotation = Quaternion.Euler(Random.Range(28f, 42f), e.y, 0);
            else
            {
                b.Body.rotation = Quaternion.Euler(0, e.y + Random.Range(-60f, 60f), 0);
                if (roll > 0.75f)
                {
                    var p = b.Body.position + b.Body.forward * 0.18f;
                    if ((p - f.At).sqrMagnitude < 6f) b.Body.position = p;
                }
            }
        }

        void TryLand(Vector3 me)
        {
            var plan = World.Map.Plan;
            for (int tries = 0; tries < 12; tries++)
            {
                float a = Random.Range(0f, Mathf.PI * 2f), d = Random.Range(26f, 48f);
                var p = new Vector3(me.x + Mathf.Cos(a) * d, 0, me.z + Mathf.Sin(a) * d);
                if (Mathf.Abs(p.x) > RaidWorld.HalfSize - 6f || Mathf.Abs(p.z) > RaidWorld.HalfSize - 6f) continue;
                if (plan != null && (plan.Indoors(p.x, p.z, 2f) || plan.Hits(p.x, p.z, 2.2f))) continue;
                if (Physics.CheckSphere(p + Vector3.up * 1.6f, 1.4f, Layers.ShotMask, QueryTriggerInteraction.Ignore)) continue;
                bool near = false;
                foreach (var x in Actor.All) near |= x != null && !x.IsDead && (x.transform.position - p).sqrMagnitude < 100f;
                foreach (var x in m_Flocks) near |= (x.At - p).sqrMagnitude < 400f;
                if (near) continue;
                Land(p);
                return;
            }
        }

        /// <summary>그 자리에 한 떼를 내려앉힌다 (화면 찍기 도구도 부른다).</summary>
        public void Land(Vector3 p)
        {
            var f = new Flock { At = p };
            for (int i = Random.Range(4, 9); i > 0; i--)
            {
                var b = Hatch();
                var off = Random.insideUnitCircle * 1.9f;
                b.Body.position = p + new Vector3(off.x, 0.05f, off.y);
                b.Body.rotation = Quaternion.Euler(0, Random.Range(0f, 360f), 0);
                b.Body.localScale = Vector3.one * Random.Range(1.05f, 1.3f);
                // 접은 날개: 몸 옆에 붙여 뒤로 눕힌다
                b.Right.localRotation = Quaternion.Euler(0, 62f, -62f);
                b.Left.localRotation = Quaternion.Euler(0, -62f, 62f);
                b.Phase = Random.Range(0f, 6.28f);
                b.Next = Time.time + Random.Range(0f, 1.5f);
                b.Flying = false;
                f.Birds.Add(b);
            }
            m_Flocks.Add(f);
        }
    }
}
