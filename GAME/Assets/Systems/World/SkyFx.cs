using System.Collections.Generic;
using Dollcov.Core.Progress;
using UnityEngine;
using UnityEngine.Rendering;

namespace Dollcov.Game
{
    public partial class RaidWorld
    {
        /// <summary>난간을 두른 평지붕인지 (빗물이 처마 전체가 아니라 몇 곳에서만 떨어진다).</summary>
        internal bool FlatRoof(PlanBuilding b) => PlanLookOf(b.Look).Roof.Metal;
        /// <summary>그 자리의 구역 겉모습 (잎의 빛깔을 고른다).</summary>
        internal MapLayout ZoneAt(Vector3 p) => LayoutAt(p);
    }

    /// <summary>
    /// 전장의 하늘과 바람: 구름 그림자와 흐르는 안개(겉면 셰이더에 넘기는 값), 튀는 빗방울과 처마 물, 날리는 잎, 비 오는 밤의 먼 번개.
    /// 모두 겉모습뿐이다. 그 날씨와 시각이 아니면 셰이더에 0 을 넘기고 아무것도 그리지 않는다.
    /// </summary>
    public sealed class SkyFx : MonoBehaviour
    {
        /// <summary>물방울이 튀는 네모의 한 변, 물이 떨어지는 처마를 찾는 거리, 처마를 다시 찾는 걸음(m).</summary>
        const float SplashSpan = 30f, EaveReach = 24f, EaveStep = 5f;
        const int Splashes = 560, MaxDrips = 420, LeafCount = 150;
        static readonly Vector3 s_LeafBox = new Vector3(32f, 4.5f, 32f);

        static readonly int s_SkyNoise = Shader.PropertyToID("_SkyNoise"), s_CloudFlow = Shader.PropertyToID("_CloudFlow"),
            s_MistFlow = Shader.PropertyToID("_MistFlow"), s_MistSize = Shader.PropertyToID("_MistSize"), s_FarBolt = Shader.PropertyToID("_FarBolt"),
            s_Center = Shader.PropertyToID("_Center"), s_Box = Shader.PropertyToID("_Box"), s_Span = Shader.PropertyToID("_Span"),
            s_Color = Shader.PropertyToID("_Color"), s_Travel = Shader.PropertyToID("_Travel"), s_LeafA = Shader.PropertyToID("_LeafA"), s_LeafB = Shader.PropertyToID("_LeafB");
        /// <summary>지금 셰이더에 값을 건 전장 (다음 전장이 시작된 뒤 앞 전장이 치워져도 끄지 않게).</summary>
        static SkyFx s_Owner;

        public RaidWorld World;

        Mesh m_Splash, m_Drips, m_Leaves;
        Material m_WaterMat, m_LeafMat;
        Vector3 m_DripAt;
        bool m_HasDrips;
        /// <summary>바깥에 있는 정도: 실내에 들면 안개와 빗물이 옅어진다.</summary>
        float m_Out = 1f;
        float m_Cloud, m_Mist, m_Wind, m_LeafShow, m_NextZone;
        Color m_LeafA, m_LeafB, m_WantA, m_WantB;

        static readonly Vector3 s_Wind = new Vector3(SkyRules.WindX, 0f, SkyRules.WindZ);

        void Start()
        {
            s_Owner = this;
            Calm();
            if (Surfaces.Available) Shader.SetGlobalTexture(s_SkyNoise, Surfaces.Noise);
            LeafTint(World.Map.Layout);
            m_LeafA = m_WantA; m_LeafB = m_WantB;
        }

        static void Calm()
        {
            Shader.SetGlobalVector(s_CloudFlow, Vector4.zero);
            Shader.SetGlobalVector(s_MistFlow, Vector4.zero);
            Shader.SetGlobalVector(s_FarBolt, Vector4.zero);
        }

        void OnDestroy()
        {
            if (s_Owner == this)
            {
                s_Owner = null;
                Calm();
                SceneLighting.FarFlash(0f);
            }
            foreach (var m in new[] { m_Splash, m_Drips, m_Leaves }) if (m != null) Destroy(m);
            if (m_WaterMat != null) Destroy(m_WaterMat);
            if (m_LeafMat != null) Destroy(m_LeafMat);
        }

        void LateUpdate()
        {
            if (World == null || World.Player == null || s_Owner != this) return;
            var p = World.Player.transform.position;
            bool inside = World.Map.Plan != null && World.Map.Plan.Indoors(p.x, p.z, 0f);
            m_Out = Mathf.MoveTowards(m_Out, inside ? 0f : 1f, Time.deltaTime * 1.5f);
            Flow();
            if (World.Weather == Weather.Rain) Water(p);
            FarStorm();
            Leaves(p);
        }

        /// <summary>구름 그림자와 바닥 안개를 바람 따라 흘린다.</summary>
        void Flow()
        {
            var w = World.Weather;
            // 거리를 쌓아 넘기되, 무늬가 되풀이되는 크기마다 되돌려 오래 지나도 자리가 거칠어지지 않게 한다
            const float CloudSize = 150f;
            float cloud = SkyRules.CloudShade(w, World.Darkness);
            if (cloud > 0f)
            {
                m_Cloud = Mathf.Repeat(m_Cloud + Time.deltaTime * 4.2f, 100000f);
                Shader.SetGlobalVector(s_CloudFlow, new Vector4(Mathf.Repeat(s_Wind.x * m_Cloud, CloudSize * 5f), Mathf.Repeat(s_Wind.z * m_Cloud, CloudSize * 5f), 1f / CloudSize, cloud));
            }
            else Shader.SetGlobalVector(s_CloudFlow, Vector4.zero);

            float mist = SkyRules.Mist(w) * m_Out;
            if (mist > 0f)
            {
                bool storm = w == Weather.Blizzard;
                // 눈보라는 바람을 따라 길게 끌리는 줄로 낮고 빠르게, 안개는 뭉게뭉게 느리게
                m_Mist += Time.deltaTime * (storm ? 7.5f : 0.85f);
                Shader.SetGlobalVector(s_MistSize, storm ? new Vector4(1f / 70f, 1f / 16f, s_Wind.x, s_Wind.z) : new Vector4(1f / 75f, 1f / 52f, s_Wind.x, s_Wind.z));
                Shader.SetGlobalVector(s_MistFlow, new Vector4(m_Mist, storm ? 0.9f : 2.6f, mist, 0f));
            }
            else Shader.SetGlobalVector(s_MistFlow, Vector4.zero);
        }

        // ── 빗물 ────────────────────────────────

        void Water(Vector3 p)
        {
            if (m_Splash == null)
            {
                var sh = Shader.Find("Dollcov/Splash");
                if (sh == null || World.Map.Plan == null) return;
                m_WaterMat = new Material(sh) { name = "튀는 물" };
                m_WaterMat.SetFloat(s_Span, SplashSpan);
                var rng = new System.Random(19);
                float R() => (float)rng.NextDouble();
                var q = new Quads(Splashes);
                for (int i = 0; i < Splashes; i++) q.Add(new Vector3(R() * SplashSpan, 0f, R() * SplashSpan), 0.06f + 0.06f * R(), R());
                m_Splash = q.Bake(new Mesh { name = "튀는 물방울" }, 3);
                m_Drips = new Mesh { name = "처마 물" };
                m_Drips.MarkDynamic();
                m_DripAt = new Vector3(0, 1e6f, 0);
            }
            if (m_Out <= 0.01f) return;
            m_WaterMat.SetVector(s_Center, new Vector4(p.x, 0, p.z, m_Out));
            m_WaterMat.SetColor(s_Color, Color.Lerp(new Color(0.8f, 0.86f, 0.93f, 0.6f), new Color(0.42f, 0.48f, 0.62f, 0.55f), World.Darkness));
            // 화질 낮음은 물방울을 셋에 하나만, 처마 물은 그리지 않는다
            int level = GameSettings.Graphics;
            Draw(m_Splash, m_WaterMat, level <= 0 ? 0 : level == 1 ? 1 : 2);
            if (level <= 0) return;
            if ((new Vector3(p.x, 0, p.z) - m_DripAt).sqrMagnitude > EaveStep * EaveStep) FindEaves(new Vector3(p.x, 0, p.z));
            if (m_HasDrips) Draw(m_Drips, m_WaterMat, 0);
        }

        static void Draw(Mesh m, Material mat, int part)
            => Graphics.DrawMesh(m, Matrix4x4.identity, mat, 0, null, part, null, ShadowCastingMode.Off, false);

        /// <summary>가까운 집들의 처마를 따라 물이 떨어질 자리를 모은다 (몇 걸음 옮길 때마다 한 번).</summary>
        void FindEaves(Vector3 me)
        {
            m_DripAt = me;
            m_Eaves ??= new Quads(MaxDrips);
            m_Eaves.Clear();
            foreach (var b in World.Map.Plan.Buildings)
            {
                const float Out = 0.34f;   // 지붕판은 벽보다 0.3m 나온다
                if (me.x < b.X0 - EaveReach || me.x > b.X1 + EaveReach || me.z < b.Z0 - EaveReach || me.z > b.Z1 + EaveReach) continue;
                float gap = World.FlatRoof(b) ? 2.9f : 0.85f, y = b.Height + 0.12f;
                Eave(me, true, b.Z0 - Out, b.X0, b.X1, y, gap);
                Eave(me, true, b.Z1 + Out, b.X0, b.X1, y, gap);
                Eave(me, false, b.X0 - Out, b.Z0, b.Z1, y, gap);
                Eave(me, false, b.X1 + Out, b.Z0, b.Z1, y, gap);
            }
            m_HasDrips = m_Eaves.Count > 0;
            m_Eaves.Bake(m_Drips, 1);
        }

        Quads m_Eaves;

        void Eave(Vector3 me, bool alongX, float line, float from, float to, float y, float gap)
        {
            if (Mathf.Abs((alongX ? me.z : me.x) - line) > EaveReach) return;
            float at = alongX ? me.x : me.z;
            // 자리는 걸어도 그대로여야 하므로 처마의 처음부터 센 번호로 흩는다
            for (int i = Mathf.Max(0, Mathf.FloorToInt((at - EaveReach - from) / gap)); ; i++)
            {
                float id = Mathf.Repeat(Mathf.Sin((i + 1) * 12.99f + line * 7.13f + from) * 4375.85f, 1f), s = from + (i + id) * gap;
                if (s > to || s > at + EaveReach || m_Eaves.Full) return;
                if (World.Map.Plan.Indoors(alongX ? s : line, alongX ? line : s, 0f)) continue;   // 붙어 지은 옆집 안
                m_Eaves.Add(new Vector3(alongX ? s : line, y, alongX ? line : s), 0.075f + 0.025f * id, id);
            }
        }

        // ── 먼 번개 ──────────────────────────────

        static readonly Snd s_Rumble = new Snd("amb.thunder.0", "amb.thunder.1") { Bus = SfxBus.Ambience, Pitch = 0.08f, VolJitter = 0.2f, Ref = 70f, Max = 320f, Limit = 2, Priority = 0.6f };
        float m_NextFar = -1f, m_Far = -10f, m_Roll = -1f, m_FarPower;
        Vector3 m_FarDir;
        bool m_FarLit;

        /// <summary>비 오는 밤: 하늘가가 희미하게 여러 번 깜박이고, 한참 뒤에 낮게 우르릉거린다.</summary>
        void FarStorm()
        {
            if (Time.timeScale <= 0f) return; // 멈춘 동안에는 오던 천둥을 잊지 않고 그대로 둔다
            bool on = World.Weather == Weather.Rain && World.IsNight && World.Ready;
            float now = Time.time, k = 0f;
            if (!on) m_NextFar = m_Roll = -1f;
            else
            {
                if (m_NextFar < 0f) m_NextFar = now + Random.Range(4f, 12f);
                if (now >= m_NextFar)
                {
                    m_NextFar = now + Random.Range(9f, 26f);
                    m_Far = now;
                    m_FarPower = Random.Range(0.45f, 1f);
                    var d = Random.insideUnitCircle.normalized;
                    m_FarDir = new Vector3(d.x, 0.35f, d.y).normalized;
                    m_Roll = now + Random.Range(4.5f, 8f);
                }
                float t = now - m_Far;
                // 구름 속에서 번지는 빛이라 가까운 번개처럼 딱 끊기지 않고 잔물결친다
                if (t < 1.1f) k = m_FarPower * (1f - t / 1.1f) * Mathf.Clamp01(0.45f + 0.55f * Mathf.Sin(t * 21f) + 0.25f * Mathf.Sin(t * 47f));
                if (m_Roll > 0f && now >= m_Roll)
                {
                    m_Roll = -1f;
                    Sfx.Play(s_Rumble, Sfx.EarPos + new Vector3(m_FarDir.x, 0, m_FarDir.z) * 190f, 0.6f);
                }
            }
            if (k <= 0f && !m_FarLit) return;
            m_FarLit = k > 0f;
            Shader.SetGlobalVector(s_FarBolt, new Vector4(m_FarDir.x, m_FarDir.y, m_FarDir.z, k * (0.15f + 0.3f * m_Out)));
            SceneLighting.FarFlash(k);
        }

        // ── 날리는 잎 ─────────────────────────────

        void Leaves(Vector3 p)
        {
            var w = World.Weather;
            if (Time.time >= m_NextZone) { m_NextZone = Time.time + 1f; LeafTint(World.ZoneAt(p)); }
            float want = SkyRules.Leaves(m_LeafZone, w) * (GameSettings.Graphics <= 0 ? 0.5f : 1f);
            // 실내에 들면 한꺼번에 사라지지 않고 하나씩 줄어든다
            m_LeafShow = Mathf.MoveTowards(m_LeafShow, want * m_Out, Time.deltaTime * 0.7f);
            // 바람은 몰아쳤다 잦아든다
            float gust = 0.55f + 0.9f * Mathf.PerlinNoise(Time.time * 0.16f, 3.7f);
            m_Wind += Time.deltaTime * 1.9f * gust * SkyRules.Wind(w);
            if (m_LeafShow <= 0.001f) return;
            if (m_Leaves == null)
            {
                var sh = Shader.Find("Dollcov/Leaves");
                if (sh == null) return;
                m_LeafMat = new Material(sh) { name = "날리는 잎" };
                var rng = new System.Random(83);
                float R() => (float)rng.NextDouble();
                var q = new Quads(LeafCount);
                for (int i = 0; i < LeafCount; i++) q.AddLeaf(new Vector3(R() * s_LeafBox.x, R() * s_LeafBox.y, R() * s_LeafBox.z), i / (float)LeafCount, R());
                m_Leaves = q.Bake(new Mesh { name = "날리는 잎" }, 1);
            }
            m_LeafA = Color.Lerp(m_LeafA, m_WantA, Time.deltaTime);
            m_LeafB = Color.Lerp(m_LeafB, m_WantB, Time.deltaTime);
            m_LeafMat.SetVector(s_Center, new Vector4(p.x, 0, p.z, m_LeafShow));
            m_LeafMat.SetVector(s_Box, s_LeafBox);
            m_LeafMat.SetVector(s_Travel, s_Wind * m_Wind);
            m_LeafMat.SetColor(s_LeafA, m_LeafA);
            m_LeafMat.SetColor(s_LeafB, m_LeafB);
            Draw(m_Leaves, m_LeafMat, 0);
        }

        MapLayout m_LeafZone;

        /// <summary>구역에 맞는 잎의 두 빛깔.</summary>
        void LeafTint(MapLayout l)
        {
            m_LeafZone = l;
            switch (l)
            {
                case MapLayout.Woods: m_WantA = new Color(0.56f, 0.42f, 0.2f); m_WantB = new Color(0.45f, 0.52f, 0.24f); break;           // 가랑잎과 솔빛
                case MapLayout.Resort: m_WantA = new Color(0.86f, 0.62f, 0.24f); m_WantB = new Color(0.76f, 0.36f, 0.2f); break;          // 단풍
                case MapLayout.Residential: m_WantA = new Color(0.92f, 0.66f, 0.68f); m_WantB = new Color(0.8f, 0.62f, 0.32f); break;     // 꽃잎과 마른 잎
                case MapLayout.Hospital: m_WantA = new Color(0.86f, 0.76f, 0.34f); m_WantB = new Color(0.6f, 0.6f, 0.3f); break;          // 은행잎
                case MapLayout.Marsh: m_WantA = new Color(0.84f, 0.8f, 0.64f); m_WantB = new Color(0.62f, 0.56f, 0.34f); break;           // 갈대 이삭
                case MapLayout.Downtown: m_WantA = new Color(0.8f, 0.79f, 0.74f); m_WantB = new Color(0.66f, 0.54f, 0.32f); break;        // 종잇조각과 가로수 잎
                default: m_WantA = new Color(0.62f, 0.56f, 0.44f); m_WantB = new Color(0.72f, 0.7f, 0.64f); break;                         // 먼지 묻은 검불과 종이
            }
        }

        /// <summary>작은 네모 모음: 자리는 네 귀퉁이가 같고, 셰이더가 uv 로 벌린다.</summary>
        sealed class Quads
        {
            readonly List<Vector3> m_V;
            readonly List<Vector4> m_Uv;
            readonly List<int> m_T;
            readonly int m_Max;
            public int Count { get; private set; }
            public bool Full => Count >= m_Max;

            public Quads(int max)
            {
                m_Max = max;
                m_V = new List<Vector3>(max * 4); m_Uv = new List<Vector4>(max * 4); m_T = new List<int>(max * 6);
            }

            public void Clear() { m_V.Clear(); m_Uv.Clear(); m_T.Clear(); Count = 0; }

            public void Add(Vector3 p, float size, float id) => Put(p, new Vector2(-1, -1), new Vector2(1, -1), new Vector2(1, 1), new Vector2(-1, 1), size, id);
            public void AddLeaf(Vector3 p, float order, float id) => Put(p, new Vector2(0, -1), new Vector2(0.5f, -0.1f), new Vector2(0, 1), new Vector2(-0.5f, -0.1f), order, id);

            void Put(Vector3 p, Vector2 a, Vector2 b, Vector2 c, Vector2 d, float z, float w)
            {
                int i = m_V.Count;
                for (int k = 0; k < 4; k++) m_V.Add(p);
                m_Uv.Add(new Vector4(a.x, a.y, z, w)); m_Uv.Add(new Vector4(b.x, b.y, z, w)); m_Uv.Add(new Vector4(c.x, c.y, z, w)); m_Uv.Add(new Vector4(d.x, d.y, z, w));
                m_T.Add(i); m_T.Add(i + 1); m_T.Add(i + 2); m_T.Add(i); m_T.Add(i + 2); m_T.Add(i + 3);
                Count++;
            }

            /// <summary>그물로 굽는다. parts 가 3 이면 앞에서부터 삼분의 일, 삼분의 이, 모두를 그리는 세 묶음을 둔다 (화질 단계).</summary>
            public Mesh Bake(Mesh m, int parts)
            {
                m.Clear();
                m.SetVertices(m_V);
                m.SetUVs(0, m_Uv);
                m.subMeshCount = parts;
                for (int i = 0; i < parts; i++) m.SetTriangles(m_T, 0, Count * (i + 1) / parts * 6, i, false);
                m.bounds = new Bounds(Vector3.zero, Vector3.one * 4000f);   // 셰이더가 옮기므로 늘 보이는 것으로 친다
                return m;
            }
        }
    }
}
