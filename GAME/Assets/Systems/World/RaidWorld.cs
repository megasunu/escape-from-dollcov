using System;
using System.Collections.Generic;
using Dollcov.Core.Enemies;
using Dollcov.Core.Items;
using Dollcov.Core.Loot;
using Dollcov.Core.Profile;
using Dollcov.Core.Progress;
using UnityEngine;
using UnityEngine.AI;

namespace Dollcov.Game
{
    public struct RaidOutcome
    {
        public bool Survived;
        public string Reason;
        public int Kills;
        public int EliteKills;
        public int BossKills;
        public int KillXp;
        public string MapId;
        public string MapName;
        public float TimeSpent;
        public int XpGained;
        public bool LeveledUp;
        public int ValueIn;
        public int ValueOut;
        /// <summary>임시 대원 출격이었는지.</summary>
        public bool Operator;
        /// <summary>임시 대원 출격에서 창고 자리가 없어 팔린 금액.</summary>
        public long OperatorSold;
        /// <summary>보험으로 돌려받은 물건 수 / 보험에 들었던 물건 수.</summary>
        public int InsuranceBack, InsuranceTotal;
        /// <summary>이번 출격에서 단계가 오른 능력치 이름들.</summary>
        public string SkillUps;
        /// <summary>이번에 이룬 업적 이름들.</summary>
        public string NewAchievements;
    }

    /// <summary>
    /// 한 판의 전장. 지도를 자동으로 만들거나 설계도대로 짓고, 시간·탈출·사망을 관리한다.
    /// </summary>
    public partial class RaidWorld : MonoBehaviour
    {
        public static RaidWorld Current { get; private set; }
        /// <summary>이번 판에 우두머리가 나왔는지.</summary>
        public bool HasBoss { get; private set; }
        /// <summary>이번 판의 잠긴 보급고 (없을 수도 있음).</summary>
        public LootContainer Cache { get; private set; }
        /// <summary>이 출격에 쓰러져 있는 동료 인형들 (구조 신호).</summary>
        public readonly List<LootContainer> Rescues = new List<LootContainer>();
        /// <summary>이번 판의 보급품 (아직 안 떨어졌으면 null).</summary>
        public Airdrop Drop { get; private set; }
        float m_DropAt = -1f;

        /// <summary>지금 지도의 가운데에서 담장까지의 거리 (설계도가 정한다).</summary>
        public static float HalfSize { get; private set; } = 75f;
        public const float ExtractSeconds = Core.Progress.Extraction.Seconds;

        public MapDefinition Map { get; private set; }
        public string MapName => Map.Name;
        /// <summary>지금 시각 (0~24). 출격하는 동안 흐른다.</summary>
        public float Hour { get; private set; } = DayClock.FirstHour;
        /// <summary>어두운 정도 (0 한낮, 1 한밤).</summary>
        public float Darkness { get; private set; }
        /// <summary>어두운 때인지. 지도가 아니라 지금 시각의 성질이라 판 도중에 바뀐다.</summary>
        public bool IsNight => Darkness > 0.5f;
        float m_NextSky;
        public float Duration = 20f * 60f;
        /// <summary>지도 화면에 그릴 건물·구역 사각형 (x, z 평면).</summary>
        public readonly List<Rect> MapRects = new List<Rect>();
        /// <summary>지도 화면에 그릴 길 (고정 지도만).</summary>
        public readonly List<Rect> MapRoads = new List<Rect>();
        public float TimeLeft { get; private set; }
        public PlayerController Player { get; private set; }
        public readonly List<ExtractionPoint> Extractions = new List<ExtractionPoint>();
        public readonly List<EnemyAI> Enemies = new List<EnemyAI>();
        public ExtractionPoint ExtractingAt { get; private set; }
        /// <summary>조건 때문에 나갈 수 없는 탈출구 안에 있을 때 그 까닭.</summary>
        public string BlockedExtract { get; private set; }
        PlayerProfile m_Profile;
        public float ExtractProgress => ExtractingAt == null ? 0f : Mathf.Clamp01(m_ExtractTimer / ExtractSeconds);
        public bool HasEnded { get; private set; }

        public event Action<RaidOutcome> Ended;

        System.Random m_Rng;
        /// <summary>겉모습(벽 색·지붕 장식 등)만 고르는 난수. 지도 배치 난수와 따로 두어 배치가 바뀌지 않게 한다.</summary>
        System.Random m_Deco;
        /// <summary>코드로 만든 벽·지붕 그물 (전장이 사라질 때 지운다).</summary>
        readonly List<Mesh> m_Meshes = new List<Mesh>();
        /// <summary>창문을 내지 않을 자리 (칸막이가 바깥벽과 만나는 곳).</summary>
        readonly List<Vector3> m_NoWindow = new List<Vector3>();
        GroundLook m_Look;
        readonly List<Rect> m_Occupied = new List<Rect>();
        readonly List<Vector3> m_EnemySpots = new List<Vector3>();
        readonly List<Vector3> m_EliteSpots = new List<Vector3>();
        NavMeshDataInstance m_Nav;
        float m_ExtractTimer;
        float m_DeathTimer = -1f;
        int m_ValueIn;
        int m_LastBeep;

        /// <summary>
        /// 전장을 만들기 시작한다. 지도는 <see cref="Construct"/> 를 끝까지 돌려야 다 지어진다
        /// (큰 지도를 한 번에 지으면 화면이 몇 초씩 멈추므로 여러 장면에 나눠 짓는다).
        /// </summary>
        public static RaidWorld Begin(int seed, MapDefinition map, float hour)
        {
            var go = new GameObject("전장");
            var w = go.AddComponent<RaidWorld>();
            Current = w;
            w.Map = map;
            w.Hour = DayClock.Wrap(hour);
            w.Darkness = DayClock.Darkness(hour);
            w.Weather = WeatherRules.Pick(seed, map.Layout);
            SceneLighting.SetWeather(map, w.Weather, w.Hour);
            HalfSize = map.Plan != null ? map.Plan.Half : 75f;
            w.m_Rng = new System.Random(seed);
            // 고정 지도는 겉모습도 늘 같게 한다
            w.m_Deco = new System.Random(map.Plan != null ? map.Plan.LookSeed : seed * 31 + 7);
            w.Duration = map.DurationMinutes * 60f;
            w.TimeLeft = w.Duration;
            // 바닥 상자가 없는 곳의 발소리 (부두는 콘크리트 판이 깔려 있다)
            Sfx.SnowGround = map.Layout == MapLayout.Snow;
            Sfx.DefaultGround = map.Plan == null && map.Layout == MapLayout.Port ? Surf.Concrete : Surf.Grass;
            return w;
        }

        /// <summary>이 판의 날씨.</summary>
        public Weather Weather { get; private set; }
        string m_Title;
        /// <summary>화면 왼쪽 위에 보이는 지도 이름과 날씨.</summary>
        public string Title => m_Title ??= MapName + " · " + WeatherRules.Name(Weather, Snowy);

        /// <summary>개발용 (화면 찍기 도구): 날씨를 바로 바꾼다.</summary>
        public void TestWeather(Weather w)
        {
            Weather = w;
            m_Title = null;
            SceneLighting.SetWeather(Map, w, Hour);
            ClearSnow();
            LaySnow();
            if (m_Ambience != null) m_Ambience.FadeOut();
            m_Ambience = SfxAmbience.Attach(gameObject, m_Zone, IsNight, Weather);
        }

        /// <summary>지도가 다 지어져 판이 시작되었는지.</summary>
        public bool Ready { get; private set; }

        /// <summary>지금 짓고 있는 것 (준비 화면에 보인다).</summary>
        public string BuildStep { get; private set; } = "";
        /// <summary>뒤에서 도는 일을 기다리는 중 (더 돌려도 소용없으니 다음 장면으로 넘어간다).</summary>
        public bool Waiting { get; private set; }
        readonly System.Diagnostics.Stopwatch m_StepWatch = new System.Diagnostics.Stopwatch();
        readonly System.Text.StringBuilder m_StepLog = new System.Text.StringBuilder();

        void Step(string name)
        {
            if (m_StepWatch.IsRunning) m_StepLog.Append(BuildStep).Append(' ').Append(m_StepWatch.ElapsedMilliseconds).Append("ms, ");
            BuildStep = name;
            m_StepWatch.Restart();
        }

        /// <summary>
        /// 지도를 조금씩 짓는다. 돌려주는 값은 진행 정도(0~1)이고, 부르는 쪽이 적당히 끊어 가며 이어 돌린다.
        /// 짓는 동안에는 시간이 멈춰 있어야 한다 (물리 갱신이 끼어들면 고정 지도의 소품 자리가 달라질 수 있다).
        /// </summary>
        public IEnumerable<float> Construct(PlayerProfile profile, TopDownCamera cam)
        {
            foreach (float k in Generate(profile, cam)) yield return k;
            // 보급품 투하: 판의 30~60% 지점에서 (75% 확률)
            m_DropAt = m_Rng.NextDouble() < 0.75 ? Duration * R(0.3f, 0.6f) : -1f;
            Player.enabled = true;
            gameObject.AddComponent<CrowFlocks>().World = this;
            gameObject.AddComponent<SkyFx>().World = this;
            gameObject.AddComponent<RaidTracks>().World = this;
            RaidHorizon.Attach(this, cam.Camera);
            gameObject.AddComponent<LivingMap>().World = this;
            gameObject.AddComponent<CritterFlock>().World = this;
            Ready = true;
            Step("");
            Debug.Log("[돌코프] 출격 준비 " + m_StepLog);
        }

        /// <summary>출격 지원품을 받은 뒤 가지고 들어간 물건의 값을 다시 센다 (지원품이 번 돈으로 세이지 않게).</summary>
        public void RecountGear() => m_ValueIn = m_Profile.Loadout.TotalValue();

        void OnDestroy()
        {
            ClearSnow();
            ClearThin();
            if (m_Nav.valid) NavMesh.RemoveNavMeshData(m_Nav);
            foreach (var m in m_Meshes) if (m != null) Destroy(m);
            if (Current == this) Current = null;
        }

        float R(float a, float b) => a + (float)m_Rng.NextDouble() * (b - a);
        int RI(int a, int bExclusive) => m_Rng.Next(a, bExclusive);
        bool Chance(float p) => m_Rng.NextDouble() < p;

        // ── 지도 생성 ────────────────────────────

        /// <summary>
        /// 땅·도로·흙길처럼 바닥에 깐 판은 그림자를 드리울 데가 없으므로 그림자 그리기에서 뺀다
        /// (넓은 판이 그림자 지도 전체를 단계마다 한 번씩 칠해 브라우저판에서 비쌌다). 그림자를 받는 것은 그대로.
        /// 그 위에 놓인 것을 다 그린 뒤에 낮은 판일수록 나중에 그려, 가려질 자리를 칠하지 않는다.
        /// </summary>
        static GameObject Flat(GameObject go)
        {
            var r = go != null ? go.GetComponent<Renderer>() : null;
            if (r == null) return go;
            r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            r.sharedMaterial = Surfaces.Later(r.sharedMaterial, Surfaces.LaterStep(go.transform.position.y + go.transform.lossyScale.y * 0.5f));
            return go;
        }

        /// <summary>건물 바닥 판: 그림자는 그대로 두고, 바닥 꾸밈과 가구와 지붕을 그린 뒤에 그린다.</summary>
        static GameObject Floored(GameObject go)
        {
            var r = go != null ? go.GetComponent<Renderer>() : null;
            if (r != null) r.sharedMaterial = Surfaces.Later(r.sharedMaterial, 4);
            return go;
        }

        IEnumerable<float> Generate(PlayerProfile profile, TopDownCamera cam)
        {
            foreach (float done in Lay(profile)) yield return Mathf.Lerp(0f, 0.65f, done);
            foreach (float done in BuildNavMesh()) yield return Mathf.Lerp(0.65f, 0.92f, done);
            Step("적을 배치하는 중");
            var t = transform;
            var spawn = m_Spawn;

            // 배경 소리 (지도별 바람·새·기계·파도·풀벌레)
            m_Zone = LayoutAt(spawn);
            m_NightSound = IsNight;
            m_Ambience = SfxAmbience.Attach(gameObject, m_Zone, IsNight, Weather);
            // 출발점이 길찾기 바닥 위에 있도록 맞춘다. 못 찾으면 더 넓게 찾고, 그래도 없으면 바닥 높이로 올린다
            // (바닥 높이에 딱 붙여 세우면 바닥을 뚫고 떨어지는 일이 있었다)
            if (NavMesh.SamplePosition(spawn, out var spawnHit, 8f, NavMesh.AllAreas) ||
                NavMesh.SamplePosition(spawn, out spawnHit, 30f, NavMesh.AllAreas)) spawn = spawnHit.position;
            else if (Physics.Raycast(spawn + Vector3.up * 30f, Vector3.down, out var groundHit, 60f, Layers.ShotMask, QueryTriggerInteraction.Ignore))
                spawn = groundHit.point;
            spawn += Vector3.up * 0.05f;

            // 철사 덫
            // 넓은 지도는 넓이에 맞춰 늘리되, 사람이 다닐 만한 곳(적 자리 둘레)에 놓는다
            bool wide = HalfSize > 100f;
            int traps = (Map.Danger >= 3 ? 6 : 3) * (wide ? 6 : 1), placed = 0;
            for (int tries = 0; tries < traps * 14 && placed < traps; tries++)
            {
                var c = wide ? m_EnemySpots[RI(0, m_EnemySpots.Count)] + new Vector3(R(-14, 14), 0, R(-14, 14))
                    : new Vector3(R(-HalfSize + 8, HalfSize - 8), 0, R(-HalfSize + 8, HalfSize - 8));
                if (Vector3.Distance(c, spawn) < 25f) continue;
                if (!NavMesh.SamplePosition(c, out var ch, 2f, NavMesh.AllAreas)) continue;
                var dir = Quaternion.Euler(0, R(0, 180), 0) * Vector3.forward;
                Vector3 a = ch.position - dir * 1.4f, b = ch.position + dir * 1.4f;
                if (!NavMesh.SamplePosition(a, out var ah, 0.4f, NavMesh.AllAreas) || !NavMesh.SamplePosition(b, out var bh, 0.4f, NavMesh.AllAreas)) continue;
                if (Physics.Linecast(ah.position + Vector3.up * 0.25f, bh.position + Vector3.up * 0.25f, Layers.ShotMask, QueryTriggerInteraction.Ignore)) continue;
                Tripwire.Create(t, ah.position, bh.position);
                placed++;
            }

            // 플레이어
            Player = PlayerController.Spawn(spawn, Mathf.Atan2(-spawn.x, -spawn.z) * Mathf.Rad2Deg, profile);
            Player.transform.SetParent(t, true);
            Player.enabled = false; // 다 지어질 때까지 움직이지 않는다
            Player.Cam = cam;
            cam.Target = Player.transform;
            cam.SnapTo(Mathf.Atan2(-spawn.x, -spawn.z) * Mathf.Rad2Deg);
            m_ValueIn = profile.Loadout.TotalValue();
            m_Profile = profile;

            // 적 배치
            Shuffle(m_EnemySpots);
            var kinds = new List<EnemyKind>();
            for (int i = 0; i < Map.Rushers; i++) kinds.Add(EnemyKind.Rusher);
            for (int i = 0; i < Map.Snipers; i++) kinds.Add(EnemyKind.Sniper);
            for (int i = 0; i < (Map.Danger >= 3 ? 2 : 1) * (wide ? 3 : 1); i++) kinds.Add(EnemyKind.Bomber);
            while (kinds.Count < Map.Enemies) kinds.Add(EnemyKind.Soldier);
            Shuffle(kinds);
            int k = 0;
            foreach (var p in m_EnemySpots)
            {
                if (k >= kinds.Count) break;
                // 출격 직후 바로 교전하지 않도록 시작 지점 근처는 비운다 (저격수는 더 멀리)
                if (Vector3.Distance(p, spawn) < (kinds[k] == EnemyKind.Sniper ? 70f : 52f)) continue;
                Station(p, kinds[k]);
                k++;
            }
            for (int i = 0; i < Map.Elites; i++)
            {
                bool post = i < m_EliteSpots.Count;
                var spot = post ? m_EliteSpots[i] : m_EnemySpots[m_Rng.Next(m_EnemySpots.Count)];
                if (!post && Vector3.Distance(spot, spawn) < 52f) continue;
                Station(spot, EnemyKind.Elite);
            }

            // 떠돌이 분대: 분대장 하나와 대원 둘이 지도를 넓게 돌아다닌다
            int squads = (Map.Danger >= 3 ? 2 : 1) * (wide ? 3 : 1);
            for (int sq = 0; sq < squads; sq++)
            {
                Vector3 at = spawn;
                for (int tries = 0; tries < 30; tries++)
                {
                    var c = m_EnemySpots[m_Rng.Next(m_EnemySpots.Count)];
                    // 돌아다니는 분대라 넓은 지도에서는 훨씬 멀리서 시작한다: 55m 면 출격 1분 안에 들이닥친다
                    if (Vector3.Distance(c, spawn) > (wide ? 110f : 55f)) { at = c; break; }
                }
                if (at == spawn) continue;
                Station(at, EnemyKind.Soldier, true, 2f, EnemyKind.Soldier, EnemyKind.Rusher);
            }

            // 우두머리 인형사와 호위 둘 (확률)
            if (m_Rng.NextDouble() < Map.BossChance)
            {
                Vector3 bossSpot = spawn;
                for (int tries = 0; tries < 30; tries++)
                {
                    var c = m_EnemySpots[m_Rng.Next(m_EnemySpots.Count)];
                    if (Vector3.Distance(c, spawn) > 60f) { bossSpot = c; break; }
                }
                if (bossSpot != spawn)
                {
                    HasBoss = true;
                    Station(bossSpot, EnemyKind.Boss, false, 2.5f, EnemyKind.Elite, EnemyKind.Elite);
                }
            }
            for (int left = m_Posts.Count; left > 0; left--)
            {
                yield return Mathf.Lerp(0.98f, 0.92f, left / 40f);
                int before = m_Posts.Count;
                WakeNear(1);
                if (m_Posts.Count == before) break;
            }
        }

        /// <summary>땅·길·건물·소품까지 깐다 (길찾기 바닥 앞까지). 빌드할 때 길을 미리 지으려고도 부른다.</summary>
        IEnumerable<float> Lay(PlayerProfile profile)
        {
            Step("땅을 고르는 중");
            var t = transform;
            if (Map.Plan != null && Application.isPlaying)
            {
                // 편집기에서는 설계도를 고친 뒤 옛 자료가 남아 있을 수 있어 읽지 않는다 (빌드는 늘 새로 굽는다)
                if (!Map.Plan.Restored && !Application.isEditor)
                {
                    var saved = Resources.Load<TextAsset>("Nav/" + Map.Id + "_plan");
                    if (saved != null) Map.Plan.Restore(saved.bytes);
                }
                var tape = Resources.Load<TextAsset>("Nav/" + Map.Id + "_spots");
                if (tape != null) m_Tape = new SpotTape(tape.bytes);
            }
            m_Look = GroundLook.For(Map);
            LaySnow();
            m_Kit = new PropKit(t) { SmallCaster = 0.4f, DepthFirst = true };
            var grass = m_Look.Grass;
            var asphalt = m_Look.Asphalt;
            var concrete = m_Look.Concrete;

            float inner = HalfSize * 2 + 20;
            Flat(Surfaces.Paint(Prim.Box(t, new Vector3(0, -0.5f, 0), new Vector3(inner, 1f, inner), grass, true, "땅"), Surf.Grass, grass));
            // 담장 밖도 빈 허공으로 보이지 않도록 넓고 어두운 땅을 깐다 (밟을 수는 없음).
            // 안쪽 땅 밑에 통째로 깔면 화면 전체를 두 번 칠할 수 있으므로 안쪽 땅을 둘러싼 네 조각으로 깐다
            var outer = Color.Lerp(grass, Color.black, 0.35f);
            float OuterSize = (HalfSize + RaidHorizon.Reach) * 2f;
            float band = (OuterSize - inner) * 0.5f, mid = (OuterSize + inner) * 0.25f;
            Flat(Surfaces.Paint(Prim.Box(t, new Vector3(0, -0.53f, mid), new Vector3(OuterSize, 1f, band), outer, false, "바깥 땅"), Surf.Grass, outer));
            Flat(Surfaces.Paint(Prim.Box(t, new Vector3(0, -0.53f, -mid), new Vector3(OuterSize, 1f, band), outer, false, "바깥 땅"), Surf.Grass, outer));
            Flat(Surfaces.Paint(Prim.Box(t, new Vector3(mid, -0.53f, 0), new Vector3(band, 1f, inner), outer, false, "바깥 땅"), Surf.Grass, outer));
            Flat(Surfaces.Paint(Prim.Box(t, new Vector3(-mid, -0.53f, 0), new Vector3(band, 1f, inner), outer, false, "바깥 땅"), Surf.Grass, outer));

            // 도로 (칸 사이) — 무작위로 배치하는 공장 지도만
            if (Map.Layout == MapLayout.Factory && Map.Plan == null)
            {
                // 차선 조각은 그물 하나로 합치고 그림자를 끈다 (예전에는 조각마다 따로 그렸다)
                var lanes = new MeshBatch();
                foreach (float c in new[] { -23f, 23f })
                {
                    Flat(Surfaces.Paint(Prim.Box(t, new Vector3(c, 0.01f, 0), new Vector3(8f, 0.02f, HalfSize * 2), asphalt, false, "도로"), Surf.Asphalt, asphalt));
                    Flat(Surfaces.Paint(Prim.Box(t, new Vector3(0, 0.012f, c), new Vector3(HalfSize * 2, 0.02f, 8f), asphalt, false, "도로"), Surf.Asphalt, asphalt));
                    for (float z = -HalfSize + 3; z < HalfSize; z += 7f)
                        lanes.Box(new Vector3(c, 0.025f, z), new Vector3(0.2f, 0.01f, 2.5f), new Color(0.85f, 0.8f, 0.4f));
                }
                var lanesGo = lanes.Bake(t, "차선", false);
                foreach (var mf in lanesGo.GetComponentsInChildren<MeshFilter>()) m_Meshes.Add(mf.sharedMesh);
            }

            // 외곽 담장
            BuildFence(t, concrete);

            // 설계도가 있으면 그대로 짓고, 없으면 무작위로 배치한다
            yield return 0.02f;
            if (Map.Plan != null) foreach (float done in BuildPlan(Map.Plan, profile)) yield return Mathf.Lerp(0.02f, 0.55f, done);
            else m_Spawn = BuildRandom(profile);
            SealShell();
            // 소품 (겉모습 난수만 쓴다)
            foreach (float done in PlaceProps(m_Spawn)) yield return Mathf.Lerp(0.55f, 1f, done);
            // 밟힌 흙(m_Worn)과 소품 자리(m_Props)를 보고 풀을 비우므로 다 지은 뒤에 심는다
            Step("풀밭을 까는 중");
            PlaceNotes();
            KeepScarsClear();
            KeepCampsClear();
            SowMeadow();
        }

        /// <summary>출발 자리 (짓는 동안 정해진다).</summary>
        Vector3 m_Spawn;

        // ── 적 깨우기: 큰 지도의 적을 한꺼번에 만들면 무거우므로, 주인공이 다가올 때 만든다 ──

        /// <summary>
        /// 이 거리 안으로 다가오면 적을 만든다. 안개가 끝나는 거리(최대 130m)보다 멀어 나타나는 순간이 보이지 않는다.
        /// </summary>
        const float WakeRange = 150f;

        sealed class Post
        {
            public Vector3 At;
            public EnemyKind Kind;
            public bool Roamer;
            public float Ring;
            public EnemyKind[] Mates;
        }

        readonly List<Post> m_Posts = new List<Post>();
        float m_NextWake;

        void Station(Vector3 at, EnemyKind kind, bool roamer = false, float ring = 2f, params EnemyKind[] mates)
            => m_Posts.Add(new Post { At = at, Kind = kind, Roamer = roamer, Ring = ring, Mates = mates });

        /// <summary>가까워진 자리의 적을 만든다. limit 는 한 번에 만들 무리 수 (나눠 만들어 끊기지 않게).</summary>
        void WakeNear(int limit = int.MaxValue)
        {
            var me = Player.transform.position;
            for (int i = m_Posts.Count - 1; i >= 0 && limit > 0; i--)
            {
                var post = m_Posts[i];
                if ((post.At - me).sqrMagnitude > WakeRange * WakeRange) continue;
                m_Posts.RemoveAt(i);
                limit--;
                var lead = EnemyAI.Spawn(transform, post.At, m_Rng, post.Kind);
                if (lead == null) continue;
                lead.Roamer = post.Roamer;
                Enemies.Add(lead);
                for (int g = 0; g < post.Mates.Length; g++)
                {
                    var off = Quaternion.Euler(0, 360f * (g + 0.5f) / post.Mates.Length, 0) * Vector3.forward * post.Ring;
                    var mate = EnemyAI.Spawn(transform, post.At + off, m_Rng, post.Mates[g]);
                    if (mate != null) { mate.Leader = lead; Enemies.Add(mate); }
                }
            }
        }

        /// <summary>무작위 배치: 건물·엄폐물·상자·탈출 지점을 놓고 출발 자리를 돌려준다.</summary>
        Vector3 BuildRandom(PlayerProfile profile)
        {
            var t = transform;
            if (Map.Layout == MapLayout.Residential) BuildResidential();
            else if (Map.Layout == MapLayout.Port) BuildPort();
            else if (Map.Layout == MapLayout.Woods) BuildWoods();
            else
            {
                // 3×3 구역
                for (int gx = -1; gx <= 1; gx++)
                for (int gz = -1; gz <= 1; gz++)
                {
                    var center = new Vector3(gx * 46f, 0, gz * 46f);
                    if (gx == 0 && gz == 0) BuildFactory(center);
                    else if (Chance(0.72f)) BuildHouse(center + new Vector3(R(-4, 4), 0, R(-4, 4)), R(12, 19), R(10, 15));
                    else BuildYard(center);
                }
            }

            // 흩어진 엄폐물과 나무
            for (int i = 0; i < 45; i++)
            {
                var p = new Vector3(R(-HalfSize + 4, HalfSize - 4), 0, R(-HalfSize + 4, HalfSize - 4));
                if (Blocked(p, 3f)) continue;
                if (Map.Layout != MapLayout.Port && Chance(0.55f)) BuildTree(p);
                else if (Chance(0.5f)) BuildCar(p, R(0, 360));
                else BuildBarrier(p, R(0, 360));
                Occupy(p, 3f);
            }

            // 밖에 놓인 상자
            for (int i = 0; i < 10; i++)
            {
                var p = new Vector3(R(-HalfSize + 6, HalfSize - 6), 0, R(-HalfSize + 6, HalfSize - 6));
                if (Blocked(p, 1.5f)) continue;
                LootContainer.CreateCrate(t, p, R(0, 360), ContainerKind.Junk, m_Rng, 0.8f * Map.LootRichness);
                Occupy(p, 1.5f);
            }

            // 열쇠로 여는 보급고 하나
            for (int tries = 0; tries < 40; tries++)
            {
                var p = new Vector3(R(-HalfSize + 10, HalfSize - 10), 0, R(-HalfSize + 10, HalfSize - 10));
                if (Blocked(p, 2f)) continue;
                Cache = LootContainer.CreateCache(t, p, R(0, 360), m_Rng, 2.2f * Map.LootRichness);
                Occupy(p, 2f);
                break;
            }

            // 구조 신호: 아직 데려오지 못한 동료 인형이 쓰러져 있다
            foreach (var comp in CompanionLogic.RescuesFor(profile, Map.Id))
                for (int tries = 0; tries < 40; tries++)
                {
                    var p = new Vector3(R(-HalfSize + 12, HalfSize - 12), 0, R(-HalfSize + 12, HalfSize - 12));
                    if (Blocked(p, 1.5f)) continue;
                    Rescues.Add(LootContainer.CreateRescue(t, p, R(0, 360), comp.Name, ItemDatabase.Create(comp.RescueItem)));
                    Occupy(p, 1.5f);
                    break;
                }

            // 출발 위치와 탈출 지점 (출발한 쪽의 반대편들)
            string[] sideNames = { "서쪽 철로", "동쪽 검문소", "북쪽 하수구", "남쪽 정문" };
            int spawnSide = RI(0, 4);
            Vector3 spawn = FreeSpot(SidePoint(spawnSide, 66f, R(-40, 40)));
            var exits = new List<ExtractionPoint>();
            for (int s = 0; s < 4; s++)
            {
                if (s == spawnSide) continue;
                var p = SidePoint(s, 68f, R(-45, 45));
                var e = ExtractionPoint.Create(t, FreeSpot(p), sideNames[s]);
                exits.Add(e);
                Extractions.Add(e);
            }
            int closed = RI(0, exits.Count);
            for (int i = 0; i < exits.Count; i++) exits[i].SetActive(i != closed);
            // 조건부 탈출구: 출발한 쪽에서 먼 모퉁이 하나
            {
                Vector3 sp = SidePoint(spawnSide, 1f, 0f);
                float sx = sp.x != 0 ? -Mathf.Sign(sp.x) : (RI(0, 2) == 0 ? -1f : 1f);
                float sz = sp.z != 0 ? -Mathf.Sign(sp.z) : (RI(0, 2) == 0 ? -1f : 1f);
                bool paid = RI(0, 2) == 0;
                var cp = FreeSpot(new Vector3(sx * 56f, 0, sz * 56f));
                var ce = ExtractionPoint.Create(t, cp, paid ? "밀수꾼의 뒷길" : "좁은 배수관");
                if (paid) ce.Cost = Core.Progress.Extraction.TollFor(Map.Danger); else ce.NoBackpack = true;
                ce.SetActive(true);
                Extractions.Add(ce);
            }
            return spawn;
        }

        Vector3 SidePoint(int side, float dist, float along)
        {
            switch (side)
            {
                case 0: return new Vector3(-dist, 0, along);
                case 1: return new Vector3(dist, 0, along);
                case 2: return new Vector3(along, 0, dist);
                default: return new Vector3(along, 0, -dist);
            }
        }

        void Shuffle<T>(List<T> list)
        {
            for (int i = list.Count - 1; i > 0; i--)
            {
                int j = m_Rng.Next(i + 1);
                (list[i], list[j]) = (list[j], list[i]);
            }
        }

        void Occupy(Vector3 c, float half) => m_Occupied.Add(new Rect(c.x - half, c.z - half, half * 2, half * 2));
        void OccupyRect(Vector3 c, float w, float d) => m_Occupied.Add(new Rect(c.x - w / 2, c.z - d / 2, w, d));

        bool Blocked(Vector3 p, float half)
        {
            var r = new Rect(p.x - half, p.z - half, half * 2, half * 2);
            foreach (var o in m_Occupied) if (o.Overlaps(r)) return true;
            // 도로 위는 비워 둔다
            if (Map.Layout == MapLayout.Factory && Map.Plan == null)
            foreach (float c in new[] { -23f, 23f })
                if (Mathf.Abs(p.x - c) < 4f + half || Mathf.Abs(p.z - c) < 4f + half) return true;
            return false;
        }

        void BuildFence(Transform t, Color c)
        {
            float h = 4f;
            var root = new GameObject("담장").transform;
            root.SetParent(t, false);
            var st = new WallStyle { Surf = Surf.Concrete, Body = c, Band = c * 0.82f, BandH = 0.6f, Trim = Color.Lerp(c, Color.white, 0.15f), Posts = true };
            // 바다가 있는 지도는 남쪽을 틔우고 바다가 시작하는 곳까지만 담장을 두른다
            float south = -HalfSize - 1;
            if (Map.Plan != null && Map.Plan.OpenSea)
            {
                foreach (var w in Map.Plan.Waters) south = Mathf.Max(south, w.Z1);
            }
            else FenceSide(root, new Vector3(-HalfSize - 1, 0, south), new Vector3(HalfSize + 1, 0, south), h, st, 180f);
            FenceSide(root, new Vector3(-HalfSize - 1, 0, HalfSize + 1), new Vector3(HalfSize + 1, 0, HalfSize + 1), h, st, 0f);
            FenceSide(root, new Vector3(-HalfSize - 1, 0, south), new Vector3(-HalfSize - 1, 0, HalfSize + 1), h, st, 270f);
            FenceSide(root, new Vector3(HalfSize + 1, 0, south), new Vector3(HalfSize + 1, 0, HalfSize + 1), h, st, 90f);
        }

        /// <summary>a에서 b까지 벽 한 토막. 질감 셰이더가 있으면 벽 아래 띠·윗면 테두리·창문을 한 그물로 만든다.</summary>
        GameObject Wall(Transform parent, Vector3 a, Vector3 b, float h, float thick, WallStyle st, float baseY = 0f, bool windows = true)
        {
            Vector3 mid = (a + b) * 0.5f;
            Vector3 d = b - a;
            float len = d.magnitude;
            if (len < 0.05f) return null;
            float L = len + thick * 0.5f;
            GameObject go;
            if (!Surfaces.Available)
                go = Prim.Box(parent, Vector3.zero, new Vector3(thick, h, L), st.Body, true, "벽");
            else
            {
                go = new GameObject("벽");
                go.transform.SetParent(parent, false);
                go.AddComponent<BoxCollider>().size = new Vector3(thick, h, L);
            }
            go.transform.position = new Vector3(mid.x, baseY + h * 0.5f, mid.z);
            go.transform.rotation = Quaternion.LookRotation(new Vector3(d.x, 0, d.z));
            if (Surfaces.Available)
            {
                var sm = new SurfMesh();
                float y0 = -h * 0.5f;
                sm.Box(Vector3.zero, new Vector3(thick, h, L), st.Body);
                // 벽 아래 띠 (땅에 닿는 벽만)
                if (baseY < 0.01f && st.BandH > 0f && h > st.BandH + 0.3f)
                    sm.Box(new Vector3(0, y0 + st.BandH * 0.5f, 0), new Vector3(thick + 0.06f, st.BandH, L + 0.02f), st.Band, 0.7f);
                // 윗면 테두리 (지붕이 숨었을 때나 담장에서 보인다)
                sm.Box(new Vector3(0, h * 0.5f - 0.05f, 0), new Vector3(thick + 0.08f, 0.12f, L + 0.04f), st.Trim, 0.4f);
                if (st.Posts)
                    for (float z = -len * 0.5f; z <= len * 0.5f + 0.01f; z += len / Mathf.Max(1, Mathf.Round(len / 6f)))
                        sm.Box(new Vector3(0, 0.06f, z), new Vector3(thick + 0.22f, h + 0.12f, 0.45f), st.Band, 0.8f);
                if (windows && baseY < 0.01f && st.Windows > 0) WallWindows(sm, go.transform, len, h, thick, st);
                // 문 위 상인방이면 문틀 (상인방과 함께 숨는다)
                if (baseY > 0.01f && thick < 0.5f)
                {
                    float fd = thick + 0.08f;
                    sm.Box(new Vector3(0, y0 + 0.05f, 0), new Vector3(fd, 0.1f, len), st.Frame, 0.2f);
                    sm.Box(new Vector3(0, y0 - baseY * 0.5f, -len * 0.5f + 0.05f), new Vector3(fd, baseY, 0.1f), st.Frame, 0.2f);
                    sm.Box(new Vector3(0, y0 - baseY * 0.5f, len * 0.5f - 0.05f), new Vector3(fd, baseY, 0.1f), st.Frame, 0.2f);
                }
                OpenShell(go, sm, st.Surf, "벽");
            }
            go.AddComponent<Occluder>();
            return go;
        }

        GameObject m_Shell;
        SurfMesh m_ShellMesh;
        Surf m_ShellSurf;
        string m_ShellName;

        /// <summary>
        /// 벽이나 지붕의 그물을 바로 굽지 않고 열어 둔다. 뒤이어 붙이는 꾸밈 가운데 겉면이 같은 것은 이 그물에 함께 담아
        /// (<see cref="Attach"/>) 그리는 물체를 줄인다. 다음 벽을 세우거나 건물이 끝날 때 굽는다.
        /// </summary>
        void OpenShell(GameObject go, SurfMesh sm, Surf surf, string name)
        {
            SealShell();
            m_Shell = go; m_ShellMesh = sm; m_ShellSurf = surf; m_ShellName = name;
        }

        void SealShell()
        {
            if (m_ShellMesh == null) return;
            var far = HouseFar();
            var mesh = m_ShellMesh.Bake(m_ShellName);
            m_Meshes.Add(mesh);
            Skin(m_Shell, mesh, m_ShellSurf);
            SwapHouse(far);
            m_Shell = null;
            m_ShellMesh = null;
        }

        /// <summary>벽 양면에 창문 (어두운 유리, 창틀, 창턱). Windows 1: 보통 창, 2: 높이 달린 띠 창 (창고·공장).</summary>
        void WallWindows(SurfMesh sm, Transform wall, float len, float h, float thick, WallStyle st)
        {
            bool strip = st.Windows == 2;
            if (!strip && h < 2.8f) return;
            float ww = strip ? 2.6f : 1.15f, wh = strip ? (h >= 4.5f ? 1f : 0.7f) : 1.2f;
            float bottom = strip ? h - wh - (h >= 4.5f ? 0.6f : 0.5f) : 0.95f;
            float spacing = strip ? 4.6f : 3.3f;
            int n = Mathf.FloorToInt((len - 0.8f) / spacing);
            if (n < 1 && len >= ww + 1.2f) n = 1;
            if (n < 1) return;
            ww = Mathf.Min(ww, len / n - 0.9f);
            if (ww < 0.7f) return;
            float y0 = -h * 0.5f;
            float cy = y0 + bottom + wh * 0.5f;
            var glass = new Color(0.1f, 0.13f, 0.17f);
            var sky = new Color(0.34f, 0.42f, 0.5f);
            float fd = thick + 0.07f;
            for (int i = 0; i < n; i++)
            {
                float z = -len * 0.5f + len * (i + 0.5f) / n;
                var world = wall.TransformPoint(new Vector3(0, 0, z));
                bool skip = false;
                foreach (var p in m_NoWindow)
                    if (new Vector2(p.x - world.x, p.z - world.z).magnitude < ww * 0.5f + 0.5f) skip = true;
                if (skip) continue;
                sm.Box(new Vector3(0, cy, z), new Vector3(thick + 0.02f, wh, ww), glass, 0f, sky);
                RaidImpacts.Window(wall, cy, z, ww, wh, thick, strip);
                sm.Box(new Vector3(0, cy + wh * 0.5f + 0.045f, z), new Vector3(fd, 0.09f, ww + 0.18f), st.Frame, 0.2f);
                sm.Box(new Vector3(0, cy - wh * 0.5f - 0.04f, z), new Vector3(thick + 0.18f, 0.08f, ww + 0.28f), st.Trim, 0.3f);
                sm.Box(new Vector3(0, cy, z - ww * 0.5f - 0.045f), new Vector3(fd, wh, 0.09f), st.Frame, 0.2f);
                sm.Box(new Vector3(0, cy, z + ww * 0.5f + 0.045f), new Vector3(fd, wh, 0.09f), st.Frame, 0.2f);
                if (strip)
                    for (float m = -ww * 0.5f + 0.65f; m < ww * 0.5f - 0.1f; m += 0.65f)
                        sm.Box(new Vector3(0, cy, z + m), new Vector3(thick + 0.05f, wh, 0.05f), st.Frame, 0.2f);
                else
                {
                    sm.Box(new Vector3(0, cy, z), new Vector3(thick + 0.05f, wh, 0.05f), st.Frame, 0.2f);
                    sm.Box(new Vector3(0, cy + wh * 0.18f, z), new Vector3(thick + 0.05f, 0.05f, ww), st.Frame, 0.2f);
                }
            }
        }

        /// <summary>문 구멍이 있는 벽. doorT는 a에서 문 중심까지의 거리 (음수면 문 없음).</summary>
        void WallWithDoor(Transform parent, Vector3 a, Vector3 b, float h, WallStyle st, float doorT, float doorW = 2.3f, bool windows = true)
        {
            if (doorT < 0) { Wall(parent, a, b, h, 0.3f, st, 0f, windows); return; }
            Vector3 dir = (b - a).normalized;
            m_Doors.Add(a + dir * doorT);
            Vector3 d0 = a + dir * (doorT - doorW * 0.5f);
            Vector3 d1 = a + dir * (doorT + doorW * 0.5f);
            Wall(parent, a, d0, h, 0.3f, st, 0f, windows);
            Wall(parent, d1, b, h, 0.3f, st, 0f, windows);
            Wall(parent, d0, d1, h - 2.5f, 0.3f, st, 2.5f); // 문 위 상인방
        }

        void BuildHouse(Vector3 center, float w, float d)
        {
            var root = new GameObject("건물").transform;
            root.SetParent(transform, false);
            root.position = center;
            float h = 3.2f;
            Color wallC = Color.Lerp(new Color(0.62f, 0.58f, 0.52f), new Color(0.5f, 0.42f, 0.38f), (float)m_Rng.NextDouble());
            var hs = HouseStyle(center, w, d, wallC);
            OccupyRect(center, w + 4, d + 4);
            MapRects.Add(new Rect(center.x - w / 2, center.z - d / 2, w, d));
            m_Buildings.Add(new Vector4(center.x, center.z, w, d));

            Floored(Surfaces.Paint(Prim.Box(root, new Vector3(0, 0.05f, 0), new Vector3(w, 0.1f, d), hs.Floor, true, "바닥"), hs.FloorSurf, hs.Floor));

            Vector3 c00 = center + new Vector3(-w / 2, 0, -d / 2);
            Vector3 c10 = center + new Vector3(w / 2, 0, -d / 2);
            Vector3 c11 = center + new Vector3(w / 2, 0, d / 2);
            Vector3 c01 = center + new Vector3(-w / 2, 0, d / 2);

            // 문: 최소 두 면
            int doorA = RI(0, 4);
            int doorB = (doorA + RI(1, 4)) % 4;
            float Door(int side, float len) => (side == doorA || side == doorB) ? R(1.8f, len - 1.8f) : -1f;
            // 난수를 예전과 같은 순서로 뽑은 뒤 짓는다 (칸막이 자리를 알아야 바깥벽 창문을 피할 수 있다)
            float door0 = Door(0, w), door1 = Door(1, d), door2 = Door(2, w), door3 = Door(3, d);
            float partX = 0f, partDoor = -1f;
            if (w > 13f) { partX = R(-w * 0.15f, w * 0.15f); partDoor = d * R(0.3f, 0.7f); }
            m_NoWindow.Clear();
            if (partDoor >= 0f)
            {
                m_NoWindow.Add(center + new Vector3(partX, 0, -d / 2));
                m_NoWindow.Add(center + new Vector3(partX, 0, d / 2));
            }
            WallWithDoor(root, c00, c10, h, hs.Wall, door0);
            WallWithDoor(root, c10, c11, h, hs.Wall, door1);
            WallWithDoor(root, c11, c01, h, hs.Wall, door2);
            WallWithDoor(root, c01, c00, h, hs.Wall, door3);

            // 칸막이
            if (partDoor >= 0f)
                WallWithDoor(root, center + new Vector3(partX, 0, -d / 2), center + new Vector3(partX, 0, d / 2), h, hs.Wall.Darker(0.95f), partDoor, 2.3f, false);
            m_NoWindow.Clear();

            // 선반
            for (int i = 0; i < 2; i++)
            {
                var p = center + new Vector3(R(-w / 2 + 1.2f, w / 2 - 1.2f), 0, (i == 0 ? -1 : 1) * (d / 2 - 0.6f));
                var shelf = Prim.Box(root, Vector3.zero, new Vector3(2f, 1.8f, 0.6f), new Color(0.35f, 0.3f, 0.25f), true, "선반");
                shelf.transform.position = p + Vector3.up * 0.9f;
                shelf.AddComponent<Occluder>();
            }

            // 지붕
            var roof = MakeRoof(root, center + Vector3.up * (h + 0.15f), new Vector3(w + 0.6f, 0.3f, d + 0.6f), hs.Roof, new Color(0.32f, 0.22f, 0.2f));
            roof.AddComponent<Occluder>();
            roof.AddComponent<Roof>().Area = new Bounds(center + Vector3.up * h * 0.5f, new Vector3(w, h + 1f, d));

            // 상자
            int crates = RI(1, 4);
            for (int i = 0; i < crates; i++)
            {
                var p = center + new Vector3(R(-w / 2 + 1.2f, w / 2 - 1.2f), 0.1f, R(-d / 2 + 1.5f, d / 2 - 1.5f));
                int roll = RI(0, 100);
                var kind = roll < 45 ? ContainerKind.Junk : roll < 70 ? ContainerKind.Medical : roll < 93 ? ContainerKind.Weapons : ContainerKind.Safe;
                LootContainer.CreateCrate(root, p, R(0, 360), kind, m_Rng, Map.LootRichness);
            }
            if (Chance(0.5f)) AddRoomLamp(center + Vector3.up * (h - 0.4f), Mathf.Max(w, d) * 0.6f);

            m_EnemySpots.Add(center + new Vector3(R(-w / 4, w / 4), 0, R(-d / 4, d / 4)));
            m_EnemySpots.Add(center + new Vector3(w / 2 + 3f, 0, R(-d / 2, d / 2)));
        }

        void BuildFactory(Vector3 center)
        {
            var root = new GameObject("공장").transform;
            root.SetParent(transform, false);
            root.position = center;
            float w = 28f, d = 22f, h = 5f;
            var wallC = new Color(0.45f, 0.47f, 0.5f);
            var ws = new WallStyle { Surf = Surf.Metal, Body = new Color(0.5f, 0.55f, 0.58f), Band = m_Look.Concrete * 0.9f, BandH = 1.1f, Trim = new Color(0.36f, 0.38f, 0.4f), Frame = new Color(0.25f, 0.27f, 0.3f), Windows = 2 };
            var inner = new WallStyle { Surf = Surf.Concrete, Body = wallC * 1.25f, Band = wallC * 0.9f, BandH = 0.3f, Trim = wallC, Frame = ws.Frame };
            OccupyRect(center, w + 4, d + 4);
            MapRects.Add(new Rect(center.x - w / 2, center.z - d / 2, w, d));
            m_Buildings.Add(new Vector4(center.x, center.z, w, d));

            Surfaces.Paint(Prim.Box(root, new Vector3(0, 0.05f, 0), new Vector3(w, 0.1f, d), new Color(0.38f, 0.38f, 0.4f), true, "바닥"), Surf.Concrete, new Color(0.46f, 0.46f, 0.47f));
            Vector3 c00 = center + new Vector3(-w / 2, 0, -d / 2);
            Vector3 c10 = center + new Vector3(w / 2, 0, -d / 2);
            Vector3 c11 = center + new Vector3(w / 2, 0, d / 2);
            Vector3 c01 = center + new Vector3(-w / 2, 0, d / 2);
            WallWithDoor(root, c00, c10, h, ws, w * 0.5f, 3.5f);
            WallWithDoor(root, c10, c11, h, ws, d * 0.3f);
            WallWithDoor(root, c11, c01, h, ws, w * 0.5f, 3.5f);
            WallWithDoor(root, c01, c00, h, ws, d * 0.7f);

            // 내부 작업실
            WallWithDoor(root, center + new Vector3(-w / 2, 0, 3f), center + new Vector3(-4f, 0, 3f), 3.2f, inner, 4f, 2.3f, false);
            WallWithDoor(root, center + new Vector3(-4f, 0, 3f), center + new Vector3(-4f, 0, d / 2), 3.2f, inner, 3f, 2.3f, false);

            // 생산 설비 (엄폐물)
            for (int i = 0; i < 5; i++)
            {
                var p = center + new Vector3(R(-2f, w / 2 - 3f), 0, R(-d / 2 + 3f, 1f));
                var m = Prim.Box(root, Vector3.zero, new Vector3(R(1.5f, 3f), R(1.2f, 2.2f), R(1.5f, 3f)), new Color(0.3f, 0.35f, 0.4f), true, "설비");
                m.transform.position = p + Vector3.up * m.transform.localScale.y * 0.5f;
                m.AddComponent<Occluder>();
            }
            // 인형 생산 선반
            for (int i = 0; i < 4; i++)
            {
                var p = center + new Vector3(-w / 2 + 2f + i * 2.6f, 0, -d / 2 + 1.2f);
                var s = Prim.Box(root, Vector3.zero, new Vector3(2.2f, 2f, 0.7f), new Color(0.4f, 0.32f, 0.28f), true, "선반");
                s.transform.position = p + Vector3.up;
                s.AddComponent<Occluder>();
            }

            var roof = MakeRoof(root, center + Vector3.up * (h + 0.2f), new Vector3(w + 0.8f, 0.4f, d + 0.8f),
                new RoofStyle { Metal = true, Color = new Color(0.42f, 0.45f, 0.48f), Eave = new Color(0.3f, 0.32f, 0.34f), Edge = m_Look.Concrete * 0.95f }, new Color(0.3f, 0.32f, 0.34f));
            roof.AddComponent<Occluder>();
            roof.AddComponent<Roof>().Area = new Bounds(center + Vector3.up * h * 0.5f, new Vector3(w, h + 1f, d));

            // 좋은 상자는 작업실 안
            LootContainer.CreateCrate(root, center + new Vector3(-w / 2 + 2f, 0.1f, d / 2 - 2f), 0, ContainerKind.Safe, m_Rng, 1.5f);
            LootContainer.CreateCrate(root, center + new Vector3(-7f, 0.1f, d / 2 - 1.5f), 0, ContainerKind.Weapons, m_Rng, 1.5f);
            LootContainer.CreateCrate(root, center + new Vector3(w / 2 - 2f, 0.1f, -d / 2 + 2f), 90, ContainerKind.Medical, m_Rng, 1.2f);
            LootContainer.CreateCrate(root, center + new Vector3(4f, 0.1f, 5f), 0, ContainerKind.Junk, m_Rng, 1.2f);

            m_EliteSpots.Add(center + new Vector3(-8f, 0, 7f));
            m_EnemySpots.Add(center + new Vector3(6f, 0, -4f));
            m_EnemySpots.Add(center + new Vector3(-6f, 0, -6f));
            m_EnemySpots.Add(center + new Vector3(10f, 0, 6f));
        }

        void BuildYard(Vector3 center)
        {
            var root = new GameObject("적치장").transform;
            root.SetParent(transform, false);
            OccupyRect(center, 26, 26);
            MapRects.Add(new Rect(center.x - 12, center.z - 12, 24, 24));
            Color[] cols = { new Color(0.6f, 0.25f, 0.2f), new Color(0.2f, 0.35f, 0.55f), new Color(0.3f, 0.45f, 0.3f), new Color(0.7f, 0.55f, 0.2f) };
            int n = RI(3, 6);
            for (int i = 0; i < n; i++)
            {
                var p = center + new Vector3(R(-10, 10), 0, R(-10, 10));
                var cc = cols[RI(0, cols.Length)];
                var box = Prim.Box(root, Vector3.zero, new Vector3(2.5f, 2.6f, 6f), cc, true, "화물 컨테이너");
                Surfaces.Paint(box, Surf.Metal, cc);
                box.transform.position = p + Vector3.up * 1.3f;
                box.transform.rotation = Quaternion.Euler(0, RI(0, 4) * 90 + R(-8, 8), 0);
                box.AddComponent<Occluder>();
                m_Containers.Add(new Vector4(p.x, 0, p.z, box.transform.eulerAngles.y));
            }
            for (int i = 0; i < 2; i++)
                LootContainer.CreateCrate(root, center + new Vector3(R(-11, 11), 0, R(-11, 11)), R(0, 360),
                    Chance(0.3f) ? ContainerKind.Weapons : ContainerKind.Junk, m_Rng, 1f);
            m_EnemySpots.Add(center + new Vector3(R(-6, 6), 0, R(-6, 6)));
        }

        /// <summary>주거 구역: 작은 집이 격자로 늘어선 골목.</summary>
        void BuildResidential()
        {
            int n = 0;
            for (int gx = -2; gx <= 2; gx++)
            for (int gz = -2; gz <= 2; gz++)
            {
                var center = new Vector3(gx * 28f + R(-2, 2), 0, gz * 28f + R(-2, 2));
                if (gx == 0 && gz == 0)
                {
                    BuildHouse(center, 16f, 13f);
                    m_EliteSpots.Add(center);
                    // 중앙 집에는 금고
                    LootContainer.CreateCrate(transform, center + new Vector3(-5f, 0.1f, 4f), 0, ContainerKind.Safe, m_Rng, 1.5f);
                }
                else if (Chance(0.85f)) BuildHouse(center, R(9, 13), R(8, 11));
                else BuildYard(center);
                n++;
            }
            // 골목 담장 몇 개
            for (int i = 0; i < 14; i++)
            {
                var p = new Vector3(R(-HalfSize + 5, HalfSize - 5), 0, R(-HalfSize + 5, HalfSize - 5));
                if (Blocked(p, 3f)) continue;
                var garden = new WallStyle { Surf = Surf.Brick, Body = new Color(0.62f, 0.42f, 0.34f), Band = new Color(0.5f, 0.48f, 0.45f), BandH = 0.3f, Trim = new Color(0.72f, 0.7f, 0.66f) };
                var wall = Wall(transform, p, p + Quaternion.Euler(0, RI(0, 2) * 90, 0) * Vector3.forward * R(4, 8), 1.6f, 0.25f, garden);
                Occupy(p, 3f);
                _ = wall;
            }
        }

        /// <summary>숲: 가운데 연구소, 흩어진 오두막, 빽빽한 나무와 바위, 흙길.</summary>
        void BuildWoods()
        {
            var t = transform;
            // 흙길 두 줄기 (십자)
            var dirt = m_Look.Dirt;
            m_PathX = R(-8, 8);
            Flat(Surfaces.Paint(Prim.Box(t, new Vector3(m_PathX, 0.01f, 0), new Vector3(5f, 0.02f, HalfSize * 2), dirt, false, "흙길"), Surf.Dirt, dirt));
            m_PathZ = R(-8, 8);
            Flat(Surfaces.Paint(Prim.Box(t, new Vector3(0, 0.012f, m_PathZ), new Vector3(HalfSize * 2, 0.02f, 5f), dirt, false, "흙길"), Surf.Dirt, dirt));

            // 가운데 연구소: 큰 건물 + 금고 + 정예
            BuildHouse(Vector3.zero, 20f, 15f);
            m_EliteSpots.Add(Vector3.zero);
            LootContainer.CreateCrate(t, new Vector3(-7f, 0.1f, 5f), 0, ContainerKind.Safe, m_Rng, 1.6f);
            LootContainer.CreateCrate(t, new Vector3(6f, 0.1f, -4.5f), 90, ContainerKind.Medical, m_Rng, 1.3f);

            // 오두막 여섯 채
            int cabins = 0;
            for (int tries = 0; tries < 60 && cabins < 6; tries++)
            {
                var c = new Vector3(R(-55, 55), 0, R(-55, 55));
                if (c.magnitude < 24f || Blocked(c, 9f)) continue;
                BuildHouse(c, R(8, 11), R(7, 9));
                cabins++;
            }

            // 바위 무더기
            for (int i = 0; i < 26; i++)
            {
                var p = new Vector3(R(-HalfSize + 5, HalfSize - 5), 0, R(-HalfSize + 5, HalfSize - 5));
                if (Blocked(p, 2.5f)) continue;
                float s = R(1.6f, 3.4f);
                BuildRock(p, s);
                Occupy(p, s * 0.7f);
                if (Chance(0.35f)) m_EnemySpots.Add(p + new Vector3(s + 1f, 0, 0));
            }

            // 빽빽한 나무 (길 위는 비운다)
            for (int i = 0; i < 170; i++)
            {
                var p = new Vector3(R(-HalfSize + 3, HalfSize - 3), 0, R(-HalfSize + 3, HalfSize - 3));
                if (Blocked(p, 1.8f)) continue;
                if (Mathf.Abs(p.x) < 4f || Mathf.Abs(p.z) < 4f) continue;
                BuildTree(p);
                Occupy(p, 1.6f);
            }

            // 사냥꾼 망루 셋 (저격수 자리)
            for (int i = 0; i < 3; i++)
            {
                var p = new Vector3(R(-50, 50), 0, R(-50, 50));
                if (Blocked(p, 3f)) continue;
                var root = new GameObject("망루").transform;
                root.SetParent(t, false);
                root.position = p;
                var wood = new Color(0.4f, 0.3f, 0.2f);
                for (int l = 0; l < 4; l++)
                    Prim.Box(root, new Vector3(l < 2 ? -1f : 1f, 1.5f, l % 2 == 0 ? -1f : 1f), new Vector3(0.2f, 3f, 0.2f), wood, true, "기둥");
                Prim.Box(root, new Vector3(0, 3.05f, 0), new Vector3(2.6f, 0.15f, 2.6f), wood, false, "발판");
                Occupy(p, 2f);
                m_EnemySpots.Add(p + new Vector3(2.5f, 0, 0));
                LootContainer.CreateCrate(root, p + new Vector3(0, 0.05f, 0), R(0, 360), ContainerKind.Weapons, m_Rng, Map.LootRichness);
            }
        }

        /// <summary>항구: 컨테이너 더미 사이 골목, 창고 셋, 가운데 관제실, 크레인.</summary>
        void BuildPort()
        {
            var t = transform;
            // 바닥: 콘크리트 부두
            Flat(Surfaces.Paint(Prim.Box(t, new Vector3(0, 0.01f, 0), new Vector3(HalfSize * 2, 0.02f, HalfSize * 2), m_Look.Pier, false, "부두 바닥"), Surf.Concrete, m_Look.Pier));

            // 관제실 (가운데)
            BuildHouse(Vector3.zero, 13f, 10f);
            m_EliteSpots.Add(Vector3.zero);
            LootContainer.CreateCrate(t, new Vector3(-4.5f, 0.1f, 3.2f), 0, ContainerKind.Safe, m_Rng, 1.5f);

            // 창고 셋
            var warehouseCells = new List<Vector2Int>();
            while (warehouseCells.Count < 3)
            {
                var c = new Vector2Int(RI(-3, 4), RI(-3, 4));
                if (Mathf.Abs(c.x) <= 1 && Mathf.Abs(c.y) <= 1) continue;
                if (Mathf.Abs(c.x) == 3 || Mathf.Abs(c.y) == 3) continue;
                if (warehouseCells.Contains(c)) continue;
                warehouseCells.Add(c);
            }
            foreach (var c in warehouseCells)
                BuildHouse(new Vector3(c.x * 19f, 0, c.y * 19f), R(15, 18), R(12, 15));

            // 컨테이너 더미
            Color[] cols =
            {
                new Color(0.62f, 0.24f, 0.18f), new Color(0.18f, 0.34f, 0.55f), new Color(0.28f, 0.45f, 0.3f),
                new Color(0.75f, 0.56f, 0.18f), new Color(0.55f, 0.55f, 0.58f), new Color(0.4f, 0.22f, 0.4f),
            };
            for (int gx = -3; gx <= 3; gx++)
            for (int gz = -3; gz <= 3; gz++)
            {
                var center = new Vector3(gx * 19f + R(-1.5f, 1.5f), 0, gz * 19f + R(-1.5f, 1.5f));
                if (Blocked(center, 5f)) continue;
                if (Chance(0.15f)) continue; // 빈 공터
                var root = new GameObject("컨테이너 더미").transform;
                root.SetParent(t, false);
                bool alongX = Chance(0.5f);
                int count = RI(2, 5);
                float width = count * 2.6f;
                for (int i = 0; i < count; i++)
                {
                    float off = -width / 2 + 1.3f + i * 2.6f;
                    var pos = center + (alongX ? new Vector3(off, 0, 0) : new Vector3(0, 0, off));
                    int levels = Chance(0.45f) ? 2 : 1;
                    for (int lv = 0; lv < levels; lv++)
                    {
                        var cc = cols[RI(0, cols.Length)];
                        var box = Prim.Box(root, Vector3.zero, new Vector3(2.45f, 2.6f, 6f), cc, true, "화물 컨테이너");
                        Surfaces.Paint(box, Surf.Metal, cc);
                        box.transform.position = pos + Vector3.up * (1.3f + lv * 2.6f);
                        box.transform.rotation = Quaternion.Euler(0, alongX ? 0 : 90, 0);
                        box.AddComponent<Occluder>();
                        if (lv == 0) m_Containers.Add(new Vector4(pos.x, 0, pos.z, alongX ? 0 : 90));
                    }
                }
                if (alongX) OccupyRect(center, width + 2f, 8f);
                else OccupyRect(center, 8f, width + 2f);
                MapRects.Add(alongX ? new Rect(center.x - width / 2, center.z - 3f, width, 6f) : new Rect(center.x - 3f, center.z - width / 2, 6f, width));
                // 더미 옆 상자와 적 위치
                var side = alongX ? new Vector3(0, 0, Chance(0.5f) ? 4.6f : -4.6f) : new Vector3(Chance(0.5f) ? 4.6f : -4.6f, 0, 0);
                if (Chance(0.4f))
                    LootContainer.CreateCrate(root, center + side + new Vector3(R(-2, 2), 0.05f, R(-2, 2)) * 0.5f, R(0, 360),
                        Chance(0.35f) ? ContainerKind.Weapons : ContainerKind.Junk, m_Rng, Map.LootRichness);
                m_EnemySpots.Add(center + side * 1.6f);
            }

            // 크레인 둘 (장식)
            for (int i = 0; i < 2; i++)
            {
                var p = new Vector3(R(-50, 50), 0, i == 0 ? -62f : 62f);
                var root = new GameObject("크레인").transform;
                root.SetParent(t, false);
                root.position = p;
                var yellow = new Color(0.85f, 0.65f, 0.15f);
                for (int l = 0; l < 4; l++)
                {
                    var leg = new Vector3(l < 2 ? -3.5f : 3.5f, 6f, l % 2 == 0 ? -2.5f : 2.5f);
                    Prim.Box(root, leg, new Vector3(0.6f, 12f, 0.6f), yellow, true, "다리");
                }
                Prim.Box(root, new Vector3(0, 12.4f, 0), new Vector3(9f, 0.9f, 6f), yellow * 0.9f, false, "몸체");
                Prim.Box(root, new Vector3(0, 13.2f, i == 0 ? 10f : -10f), new Vector3(1.2f, 0.8f, 26f), yellow, false, "팔");
                root.gameObject.AddComponent<Occluder>();
                OccupyRect(p, 9f, 7f);
            }
        }

        // ── 겉모습 (바닥·벽·지붕 질감과 색) ────────────

        /// <summary>지도마다 다른 바닥 색조.</summary>
        struct GroundLook
        {
            public Color Grass, Asphalt, Dirt, Concrete, Pier;

            public static GroundLook For(MapDefinition map)
            {
                // 공장지대 (맑은 낮): 여름 풀밭, 회색 아스팔트
                var k = new GroundLook
                {
                    Grass = new Color(0.34f, 0.39f, 0.27f), Asphalt = new Color(0.25f, 0.25f, 0.27f), Dirt = new Color(0.45f, 0.37f, 0.27f),
                    Concrete = new Color(0.55f, 0.54f, 0.5f), Pier = new Color(0.47f, 0.47f, 0.46f),
                };
                if (map.Layout == MapLayout.Residential)
                {
                    // 주택가: 손질된 잔디, 따뜻한 담장
                    k.Grass = new Color(0.36f, 0.42f, 0.25f); k.Concrete = new Color(0.6f, 0.56f, 0.5f);
                }
                else if (map.Layout == MapLayout.Port)
                {
                    // 항구: 소금기에 바랜 회청색 바닥
                    k.Grass = new Color(0.33f, 0.36f, 0.29f); k.Concrete = new Color(0.52f, 0.53f, 0.53f); k.Pier = new Color(0.46f, 0.47f, 0.48f);
                }
                else if (map.Layout == MapLayout.Woods)
                {
                    // 숲: 짙은 이끼빛 땅, 젖은 흙길
                    k.Grass = new Color(0.27f, 0.34f, 0.22f); k.Dirt = new Color(0.4f, 0.33f, 0.24f); k.Concrete = new Color(0.5f, 0.5f, 0.47f);
                }
                else if (map.Layout == MapLayout.Resort)
                {
                    // 휴양지: 손질된 잔디, 밝은 돌바닥, 산길 흙
                    k.Grass = new Color(0.31f, 0.41f, 0.24f); k.Dirt = new Color(0.43f, 0.35f, 0.25f);
                    k.Concrete = new Color(0.66f, 0.63f, 0.56f); k.Pier = new Color(0.6f, 0.57f, 0.5f);
                }
                else if (map.Layout == MapLayout.Downtown)
                {
                    // 도심: 공원 잔디, 짙은 차도, 밝은 보도
                    k.Grass = new Color(0.33f, 0.4f, 0.25f); k.Asphalt = new Color(0.23f, 0.23f, 0.25f);
                    k.Concrete = new Color(0.57f, 0.56f, 0.54f); k.Pier = new Color(0.52f, 0.51f, 0.49f);
                }
                else if (map.Layout == MapLayout.Snow)
                {
                    // 고원: 눈 밑의 마른 풀, 언 흙, 서리 낀 활주로 (눈은 셰이더가 위에 덮는다)
                    k.Grass = new Color(0.44f, 0.42f, 0.34f); k.Asphalt = new Color(0.27f, 0.28f, 0.3f); k.Dirt = new Color(0.42f, 0.38f, 0.33f);
                    k.Concrete = new Color(0.56f, 0.57f, 0.58f); k.Pier = new Color(0.49f, 0.5f, 0.52f);
                }
                else if (map.Layout == MapLayout.Marsh)
                {
                    // 늪지: 누렇게 뜬 풀, 검은 진흙, 물때 낀 콘크리트
                    k.Grass = new Color(0.33f, 0.36f, 0.2f); k.Asphalt = new Color(0.24f, 0.24f, 0.24f); k.Dirt = new Color(0.36f, 0.3f, 0.22f);
                    k.Concrete = new Color(0.5f, 0.51f, 0.46f); k.Pier = new Color(0.44f, 0.45f, 0.41f);
                }
                else if (map.Layout == MapLayout.Hospital)
                {
                    // 병원: 비에 젖은 잔디, 물때 낀 콘크리트
                    k.Grass = new Color(0.31f, 0.39f, 0.27f); k.Asphalt = new Color(0.24f, 0.25f, 0.27f); k.Concrete = new Color(0.56f, 0.57f, 0.55f);
                }
                return k;
            }
        }

        sealed class WallStyle
        {
            public Surf Surf = Surf.Plaster;
            public Color Body, Band, Trim, Frame = new Color(0.86f, 0.84f, 0.8f);
            /// <summary>벽 아래 띠 높이 (0이면 없음).</summary>
            public float BandH = 0.45f;
            /// <summary>0: 창 없음, 1: 보통 창, 2: 높이 달린 띠 창.</summary>
            public int Windows;
            /// <summary>담장 기둥.</summary>
            public bool Posts;

            public WallStyle Darker(float k) => new WallStyle { Surf = Surf, Body = Body * k, Band = Band, Trim = Trim, Frame = Frame, BandH = BandH, Windows = 0, Posts = Posts };
        }

        sealed class RoofStyle
        {
            /// <summary>참이면 평평한 철판 지붕 (난간·채광창·환기구), 아니면 기와 모임지붕.</summary>
            public bool Metal;
            public Surf Surf = Surf.RoofTile;
            public Color Color, Eave, Edge;
            /// <summary>평지붕의 갈래와 채광창의 자리 (설계도 건물만).</summary>
            public RoofTop Top;
        }

        struct HouseLook
        {
            public WallStyle Wall;
            public RoofStyle Roof;
            public Surf FloorSurf;
            public Color Floor;
        }

        static Color Pick(System.Random r, Color[] cols) => cols[r.Next(cols.Length)];

        /// <summary>지도 종류와 건물 크기에 맞는 벽·지붕·바닥. 겉모습 전용 난수만 쓴다.</summary>
        HouseLook HouseStyle(Vector3 center, float w, float d, Color oldWall)
        {
            var r = m_Deco;
            var white = new Color(0.88f, 0.86f, 0.82f);
            var band = Color.Lerp(m_Look.Concrete, Color.black, 0.2f);
            Color[] plaster = { new Color(0.86f, 0.8f, 0.66f), new Color(0.85f, 0.71f, 0.62f), new Color(0.7f, 0.75f, 0.78f), new Color(0.72f, 0.77f, 0.65f), new Color(0.86f, 0.85f, 0.81f) };
            Color[] brick = { new Color(0.64f, 0.36f, 0.28f), new Color(0.52f, 0.37f, 0.29f), new Color(0.74f, 0.6f, 0.46f) };
            Color[] tiles = { new Color(0.6f, 0.3f, 0.22f), new Color(0.3f, 0.32f, 0.36f), new Color(0.27f, 0.37f, 0.31f), new Color(0.26f, 0.33f, 0.46f), new Color(0.42f, 0.3f, 0.24f) };
            Color[] siding = { new Color(0.33f, 0.47f, 0.5f), new Color(0.32f, 0.4f, 0.55f), new Color(0.58f, 0.36f, 0.27f), new Color(0.6f, 0.61f, 0.62f), new Color(0.62f, 0.55f, 0.36f) };
            var wood = new Color(0.58f, 0.45f, 0.34f);
            var tile = Pick(r, tiles);
            var k = new HouseLook
            {
                Wall = new WallStyle { Surf = Surf.Plaster, Body = Pick(r, plaster), Band = band, Trim = white, Frame = white, Windows = 1 },
                Roof = new RoofStyle { Color = tile, Eave = Color.Lerp(tile, Color.black, 0.45f), Edge = Color.Lerp(tile, Color.black, 0.3f) },
                FloorSurf = Surf.Wood, Floor = wood,
            };
            var metalRoof = new RoofStyle { Metal = true, Color = new Color(0.45f, 0.48f, 0.5f), Eave = new Color(0.32f, 0.34f, 0.36f), Edge = Color.Lerp(m_Look.Concrete, Color.white, 0.05f) };

            if (Map.Layout == MapLayout.Woods)
            {
                if (w >= 18f)
                {
                    // 숲 속 연구소: 흰 회벽, 철판 지붕, 띠 창
                    k.Wall = new WallStyle { Surf = Surf.Plaster, Body = new Color(0.8f, 0.82f, 0.8f), Band = band, Trim = new Color(0.6f, 0.62f, 0.62f), Frame = new Color(0.3f, 0.33f, 0.36f), Windows = 2, BandH = 0.6f };
                    k.Roof = metalRoof; k.FloorSurf = Surf.Concrete; k.Floor = new Color(0.62f, 0.63f, 0.62f);
                }
                else
                {
                    // 오두막: 나무 판자벽, 돌 받침, 어두운 지붕
                    var dark = Pick(r, new[] { new Color(0.3f, 0.27f, 0.23f), new Color(0.25f, 0.32f, 0.26f), new Color(0.4f, 0.27f, 0.2f) });
                    k.Wall = new WallStyle { Surf = Surf.Wood, Body = Color.Lerp(new Color(0.55f, 0.4f, 0.28f), new Color(0.45f, 0.34f, 0.25f), (float)r.NextDouble()), Band = new Color(0.42f, 0.41f, 0.38f), BandH = 0.5f, Trim = new Color(0.36f, 0.27f, 0.2f), Frame = new Color(0.82f, 0.78f, 0.68f), Windows = 1 };
                    k.Roof = new RoofStyle { Color = dark, Eave = Color.Lerp(dark, Color.black, 0.45f), Edge = Color.Lerp(dark, Color.black, 0.3f) };
                }
            }
            else if (Map.Layout == MapLayout.Port)
            {
                if (center.sqrMagnitude < 1f)
                {
                    // 관제실: 흰 회벽, 철판 지붕
                    k.Wall = new WallStyle { Surf = Surf.Plaster, Body = new Color(0.78f, 0.79f, 0.77f), Band = band, Trim = new Color(0.55f, 0.57f, 0.58f), Frame = new Color(0.3f, 0.36f, 0.42f), Windows = 1 };
                    k.Roof = metalRoof; k.FloorSurf = Surf.Concrete; k.Floor = new Color(0.55f, 0.55f, 0.54f);
                }
                else
                {
                    // 창고: 골함석 벽, 높이 달린 띠 창, 철판 지붕
                    var c = Pick(r, siding);
                    k.Wall = new WallStyle { Surf = Surf.Metal, Body = c, Band = band, BandH = 0.7f, Trim = Color.Lerp(c, Color.black, 0.35f), Frame = new Color(0.28f, 0.3f, 0.32f), Windows = 2 };
                    k.Roof = metalRoof; k.FloorSurf = Surf.Concrete; k.Floor = new Color(0.5f, 0.5f, 0.5f);
                }
            }
            else if (Map.Layout == MapLayout.Residential)
            {
                // 주택: 파스텔 회벽 또는 벽돌, 여러 색 기와
                if (r.NextDouble() < 0.4) k.Wall.Surf = Surf.Brick;
                if (k.Wall.Surf == Surf.Brick) k.Wall.Body = Pick(r, brick);
            }
            else
            {
                // 공장지대: 벽돌 사무동이나 회색 회벽 창고
                if (r.NextDouble() < 0.5) { k.Wall.Surf = Surf.Brick; k.Wall.Body = Pick(r, brick); }
                else { k.Wall.Body = Color.Lerp(oldWall, new Color(0.7f, 0.7f, 0.68f), 0.5f); k.Wall.Frame = new Color(0.32f, 0.35f, 0.38f); }
                if (r.NextDouble() < 0.5) { k.Roof = metalRoof; k.FloorSurf = Surf.Concrete; k.Floor = new Color(0.5f, 0.49f, 0.47f); }
            }
            return k;
        }

        /// <summary>
        /// 채광창: 가운데가 솟은 유리 지붕. 유리 칸마다 밝기가 다르고 드문드문 깨지거나 판자로 막혔다.
        /// 칸 모양은 자리로 정해, 지붕을 꾸미는 난수의 순서를 바꾸지 않는다.
        /// </summary>
        static void Skylight(SurfMesh sm, Vector3 c, RoofLight l, Color bar)
        {
            const float hw = RoofLight.Half;
            float rise = l.Rise, len = l.Len, step = l.Step, ridge = c.x + l.Ridge, z0 = c.z - len * 0.5f, z1 = c.z + len * 0.5f;
            int n = l.Cells;
            var glass = new Color(0.3f, 0.41f, 0.47f);
            for (int i = 0; i < n; i++)
                foreach (float side in new[] { -1f, 1f })
                {
                    float a = z0 + step * i, b = a + step;
                    int h = l.State(i, side);
                    var col = h == 0 ? new Color(0.05f, 0.06f, 0.07f) : h == 1 ? new Color(0.42f, 0.33f, 0.23f) : glass * (0.8f + h * 0.022f) * (side > 0f ? 1.1f : 0.86f);
                    // 톱니 지붕의 등은 골판이고, 군데군데 녹슨 판이 섞였다
                    if (!l.Glazed(side)) col = h < 3 ? new Color(0.43f, 0.35f, 0.29f) : new Color(0.44f, 0.46f, 0.46f) * (0.88f + h * 0.01f);
                    col.a = 1f;
                    sm.Quad(new Vector3(c.x + side * hw, c.y, a), new Vector3(c.x + side * hw, c.y, b), new Vector3(ridge, c.y + rise, b), new Vector3(ridge, c.y + rise, a), new Vector3(side, 1f, 0f), col, h == 1 || !l.Glazed(side) ? 0.8f : 0f);
                }
            // 창살과 용마루, 양 끝 막음
            foreach (float side in new[] { -1f, 1f })
            {
                float run = hw - side * l.Ridge, slope = Mathf.Sqrt(run * run + rise * rise), tilt = Mathf.Atan2(rise, run) * Mathf.Rad2Deg;
                for (int i = 0; i <= n; i++)
                    sm.Box(new Vector3((ridge + c.x + side * hw) * 0.5f, c.y + rise * 0.5f + 0.015f, z0 + step * i), new Vector3(slope, 0.05f, 0.07f), Quaternion.Euler(0, 0, -side * tilt), bar, 0.4f);
            }
            sm.Box(new Vector3(ridge, c.y + rise + 0.02f, c.z), new Vector3(0.12f, 0.07f, len + 0.1f), bar, 0.4f);
            foreach (float z in new[] { z0, z1 })
                sm.Quad(new Vector3(c.x - hw, c.y, z), new Vector3(c.x + hw, c.y, z), new Vector3(ridge, c.y + rise, z), new Vector3(ridge, c.y + rise, z), new Vector3(0, 0, z < c.z ? -1f : 1f), bar * 0.8f, 0.4f);
        }

        /// <summary>지붕. 기와는 네 면이 기운 모임지붕, 철판은 난간·채광창·환기구가 있는 평지붕. 셰이더가 없으면 예전 상자.</summary>
        GameObject MakeRoof(Transform parent, Vector3 pos, Vector3 size, RoofStyle rs, Color fallback)
        {
            GameObject go;
            if (!Surfaces.Available)
            {
                go = Prim.Box(parent, Vector3.zero, size, fallback, false, "지붕");
                go.transform.position = pos;
                return go;
            }
            go = new GameObject("지붕");
            go.transform.SetParent(parent, false);
            go.transform.position = pos;
            var sm = new SurfMesh();
            float w = size.x, t = size.y, d = size.z, top = t * 0.5f;
            var r = m_Deco;
            m_RoofVents.Clear();
            // 처마 테두리: 지붕판 둘레의 어두운 띠
            sm.Box(Vector3.zero, new Vector3(w, t, d), rs.Eave, 0.4f);
            if (rs.Metal)
            {
                sm.Box(new Vector3(0, top - 0.01f, 0), new Vector3(w - 0.1f, 0.04f, d - 0.1f), rs.Color);
                // 난간
                float pw = 0.3f, ph = 0.45f, py = top + ph * 0.5f - 0.02f;
                sm.Box(new Vector3(0, py, d * 0.5f - pw * 0.5f), new Vector3(w, ph, pw), rs.Edge, 0.8f);
                sm.Box(new Vector3(0, py, -d * 0.5f + pw * 0.5f), new Vector3(w, ph, pw), rs.Edge, 0.8f);
                sm.Box(new Vector3(w * 0.5f - pw * 0.5f, py, 0), new Vector3(pw, ph, d - pw * 2f), rs.Edge, 0.8f);
                sm.Box(new Vector3(-w * 0.5f + pw * 0.5f, py, 0), new Vector3(pw, ph, d - pw * 2f), rs.Edge, 0.8f);
                // 채광창 줄. 자리는 RoofTop 이 정하고 건물 안의 빛도 같은 것을 쓴다
                var lights = rs.Top?.Lights;
                if (lights == null)
                {
                    lights = new List<RoofLight>();
                    int n = Mathf.Max(1, Mathf.FloorToInt(w / 7f));
                    for (int i = 0; i < n; i++) lights.Add(new RoofLight { X = -w * 0.5f + w * (i + 0.5f) / n, Len = d * 0.6f });
                }
                foreach (var l in lights)
                {
                    sm.Box(new Vector3(l.X, top + 0.04f, 0), new Vector3(RoofLight.Half * 2f + 0.2f, 0.1f, l.Len + 0.2f), rs.Eave, 0.3f);
                    Skylight(sm, new Vector3(l.X, top + 0.09f, 0), l, rs.Edge * 0.62f);
                }
                // 환기구
                int vents = r.Next(2, 5);
                for (int i = 0; i < vents; i++)
                {
                    var p = new Vector3(((float)r.NextDouble() - 0.5f) * (w - 3f), top, ((float)r.NextDouble() - 0.5f) * (d - 3f));
                    if (Mathf.Abs(p.z) < d * 0.3f + 0.8f) p.z = Mathf.Sign(p.z + 0.01f) * (d * 0.3f + 0.9f);
                    m_RoofVents.Add(p);
                    sm.Box(p + Vector3.up * 0.3f, new Vector3(0.8f, 0.6f, 0.8f), new Color(0.55f, 0.57f, 0.58f), 0.6f);
                    sm.Box(p + Vector3.up * 0.65f, new Vector3(1.05f, 0.1f, 1.05f), new Color(0.4f, 0.42f, 0.44f), 0.6f);
                }
            }
            else
            {
                // 모임지붕: 긴 쪽을 따라 용마루, 네 면이 처마로 기운다
                float hx = w * 0.5f, hz = d * 0.5f;
                float rise = Mathf.Min(w, d) * 0.16f;
                float yb = top, yt = top + rise;
                bool alongX = w >= d;
                float rr = alongX ? hx - hz : hz - hx;
                var r0 = alongX ? new Vector3(-rr, yt, 0) : new Vector3(0, yt, -rr);
                var r1 = alongX ? new Vector3(rr, yt, 0) : new Vector3(0, yt, rr);
                Vector3 a = new Vector3(-hx, yb, -hz), b = new Vector3(hx, yb, -hz), c = new Vector3(hx, yb, hz), e = new Vector3(-hx, yb, hz);
                var col = rs.Color;
                if (alongX)
                {
                    sm.Quad(a, b, r1, r0, new Vector3(0, 1, -1), col);
                    sm.Quad(c, e, r0, r1, new Vector3(0, 1, 1), col);
                    sm.Quad(b, c, r1, r1, new Vector3(1, 1, 0), col);
                    sm.Quad(e, a, r0, r0, new Vector3(-1, 1, 0), col);
                    sm.Box(new Vector3(0, yt + 0.04f, 0), new Vector3(rr * 2f + 0.3f, 0.12f, 0.28f), rs.Edge, 0.5f);
                }
                else
                {
                    sm.Quad(b, c, r1, r0, new Vector3(1, 1, 0), col);
                    sm.Quad(e, a, r0, r1, new Vector3(-1, 1, 0), col);
                    sm.Quad(a, b, r0, r0, new Vector3(0, 1, -1), col);
                    sm.Quad(c, e, r1, r1, new Vector3(0, 1, 1), col);
                    sm.Box(new Vector3(0, yt + 0.04f, 0), new Vector3(0.28f, 0.12f, rr * 2f + 0.3f), rs.Edge, 0.5f);
                }
                // 굴뚝
                if (r.NextDouble() < 0.55)
                {
                    float cx = ((float)r.NextDouble() - 0.5f) * w * 0.4f, cz = ((float)r.NextDouble() - 0.5f) * d * 0.3f;
                    var brick = new Color(0.55f, 0.36f, 0.3f);
                    m_RoofVents.Add(new Vector3(cx, 1f, cz));
                    sm.Box(new Vector3(cx, yb + rise * 0.5f + 0.3f, cz), new Vector3(0.6f, rise + 0.6f, 0.6f), brick, 0.6f);
                    sm.Box(new Vector3(cx, yb + rise + 0.62f, cz), new Vector3(0.75f, 0.08f, 0.75f), new Color(0.4f, 0.4f, 0.4f), 0.5f);
                }
            }
            OpenShell(go, sm, rs.Metal && rs.Surf == Surf.RoofTile ? Surf.Metal : rs.Surf, "지붕");
            return go;
        }

        Vector3 FreeSpot(Vector3 p)
        {
            for (int i = 0; i < 12 && Blocked(p, 3f); i++) p += new Vector3(R(-4, 4), 0, R(-4, 4));
            return p;
        }

        /// <summary>길찾기 바닥을 짓는 데 쓸 충돌체와 설정을 모은다.</summary>
        List<NavMeshBuildSource> NavSources(out NavMeshBuildSettings settings, out Bounds bounds)
        {
            Physics.SyncTransforms();
            var sources = new List<NavMeshBuildSource>();
            var markups = new List<NavMeshBuildMarkup>();
            bounds = new Bounds(Vector3.zero, new Vector3(HalfSize * 2 + 10, 20f, HalfSize * 2 + 10));
            // 바다를 막는 상자 위가 걸을 수 있는 섬이 되지 않게 한다
            if (m_Sea != null) markups.Add(new NavMeshBuildMarkup { root = m_Sea, overrideArea = true, area = 1 });
            NavMeshBuilder.CollectSources(bounds, Layers.ShotMask, NavMeshCollectGeometry.PhysicsColliders, 0, markups, sources);
            settings = NavMesh.GetSettingsByID(0);
            settings.agentRadius = 0.4f;
            settings.agentHeight = 1.7f;
            settings.agentClimb = 0.35f;
            // 큰 지도는 칸을 넓혀 짓는 시간을 줄인다 (반지름 0.4m 가 두 칸으로 반올림되는 크기)
            if (HalfSize > 100f)
            {
                settings.overrideVoxelSize = true;
                settings.voxelSize = 0.22f;
            }
            SteadySources(sources);
            return sources;
        }

        /// <summary>
        /// 편집기에서 지어 본 판을 치운다. 편집기에서는 OnDestroy 가 불리지 않으므로 이 판이 만든 그물과 눈 그림을 직접 지운다
        /// (남겨 두면 지도 수 × 견줘 본 판 수만큼 쌓여 빌드가 메모리 부족으로 죽는다).
        /// </summary>
        void Scrap()
        {
            foreach (var m in m_Meshes) if (m != null) DestroyImmediate(m);
            m_Meshes.Clear();
            if (m_SnowMask != null) DestroyImmediate(m_SnowMask);
            m_SnowMask = null;
            DestroyImmediate(gameObject);
        }

        /// <summary>미리 지을 때 견줘 보는 판 수.</summary>
        const int BakeSeeds = 8;

        /// <summary>
        /// 빌드할 때 부른다: 지도를 지어 보고 길찾기 바닥과, 실행할 때 지형이 같은지 대조할 지형표를 돌려준다.
        /// 판 난수를 달리해도 같은 지형이 나오는지 여러 번 지어 확인하고, 다르면 미리 넣지 않는다 (null).
        /// </summary>
        public static NavMeshData Bake(MapDefinition map, out string print, out byte[] tape)
        {
            print = null;
            tape = null;
            NavMeshData data = null;
            for (int seed = 1; seed <= BakeSeeds; seed++)
            {
                var w = Begin(seed, map, DayClock.FirstHour);
                try
                {
                    foreach (float _ in w.Lay(PlayerProfile.CreateNew())) { }
                    var sources = w.NavSources(out var settings, out var bounds);
                    if (seed == 1)
                    {
                        print = NavPrint.Of(sources);
                        tape = w.m_Tape.Written;
                        data = NavMeshBuilder.BuildNavMeshData(settings, sources, bounds, Vector3.zero, Quaternion.identity);
                        Debug.Log($"[돌코프 빌드] 길 {map.Id}: 충돌체 {sources.Count}개");
                    }
                    else
                    {
                        string differ = NavPrint.Differ(print, sources);
                        if (differ == null) continue;
                        Debug.LogWarning($"[돌코프 빌드] 길 {map.Id}: 판마다 지형이 달라 미리 넣지 않습니다 ({differ})");
                        return null;
                    }
                }
                finally { w.Scrap(); Current = null; }
            }
            return data;
        }

        IEnumerable<float> BuildNavMesh()
        {
            Step("길을 살피는 중");
            var sources = NavSources(out var settings, out var bounds);
            yield return 0.12f;
            // 빌드할 때 미리 지어 넣은 바닥이 있고 지형이 그때와 같으면 그대로 쓴다
            var print = Resources.Load<TextAsset>("Nav/" + Map.Id + "_print");
            if (print != null)
            {
                string differ = NavPrint.Differ(print.text, sources);
                var baked = differ == null ? Resources.Load<NavMeshData>("Nav/" + Map.Id) : null;
                if (baked != null)
                {
                    m_Nav = NavMesh.AddNavMeshData(baked);
                    m_StepLog.Append("(미리 지은 길) ");
                    yield break;
                }
                m_StepLog.Append("(길을 새로 지음: ").Append(differ ?? "자료 없음").Append(", ").Append(m_Tape.State).Append(") ");
            }
            // 지은 바닥은 지역마다 남겨 두고, 다시 출격하면 달라진 타일만 고친다
            if (!s_NavCache.TryGetValue(Map.Id, out var data) || data == null)
                s_NavCache[Map.Id] = data = new NavMeshData(settings.agentTypeID) { name = "길 " + Map.Id };
            m_Nav = NavMesh.AddNavMeshData(data);
            // 윈도우판은 뒤에서 짓고 화면은 이어 그린다. 브라우저판은 뒤에서 도는 일꾼이 없어 이 단계만 한 번에 짓는다
            // (타일을 줄 단위로 나눠 지어 보면 옆 타일을 거듭 지어 총 시간이 서너 배가 된다)
            var job = NavMeshBuilder.UpdateNavMeshDataAsync(data, settings, sources, bounds);
            Waiting = true;
            while (!job.isDone) yield return Mathf.Lerp(0.15f, 1f, job.progress);
            Waiting = false;
        }

        /// <summary>
        /// 엔진은 충돌체 목록이 지난번과 같은 타일을 건너뛴다. 고정 지도의 바닥이 판마다 똑같이 나오도록 자리로 줄 세우고, 물체 번호를 지우고,
        /// 나올 때도 안 나올 때도 있는 상자는 나올 수 있는 자리를 모두 막아 둔다 (안 나온 자리는 적이 비켜 갈 뿐이다).
        /// </summary>
        void SteadySources(List<NavMeshBuildSource> sources)
        {
            var keyed = new List<(bool loose, Vector3 at, Vector3 size, NavMeshBuildSource s)>(sources.Count);
            void Add(NavMeshBuildSource s, bool loose) => keyed.Add((loose, s.transform.GetColumn(3), s.size, s));
            foreach (var q in sources)
            {
                var s = q;
                bool loose = s.component != null && s.component.GetComponentInParent<LootContainer>() != null;
                if (loose && Map.Plan != null) continue;
                if (s.shape != NavMeshBuildSourceShape.Mesh) { s.component = null; s.sourceObject = null; }
                Add(s, loose);
            }
            if (Map.Plan != null)
            {
                foreach (var c in Map.Plan.Crates)
                {
                    var size = LootContainer.BodySize(c.Kind);
                    Block(new Vector3(c.X, CrateFloor(c), c.Z), c.Yaw, size);
                }
                // 보급고는 방향이 판마다 달라 어느 쪽으로 놓여도 덮이는 크기로 막는다
                foreach (var p in Map.Plan.CacheSpots) Block(V(p), 0f, new Vector3(1.4f, 1.2f, 1.4f));
            }
            void Block(Vector3 at, float yaw, Vector3 size) => Add(new NavMeshBuildSource
            {
                shape = NavMeshBuildSourceShape.Box, size = size,
                transform = Matrix4x4.TRS(at + Vector3.up * size.y * 0.5f, Quaternion.Euler(0, yaw, 0), Vector3.one),
            }, false);
            keyed.Sort((a, b) =>
            {
                int c = a.loose.CompareTo(b.loose);
                if (c == 0) c = a.at.x.CompareTo(b.at.x);
                if (c == 0) c = a.at.z.CompareTo(b.at.z);
                if (c == 0) c = a.at.y.CompareTo(b.at.y);
                if (c == 0) c = a.size.x.CompareTo(b.size.x);
                if (c == 0) c = a.size.y.CompareTo(b.size.y);
                return c != 0 ? c : a.size.z.CompareTo(b.size.z);
            });
            sources.Clear();
            foreach (var k in keyed) sources.Add(k.s);
        }

        static readonly Dictionary<string, NavMeshData> s_NavCache = new Dictionary<string, NavMeshData>();

        void SpawnAirdrop()
        {
            for (int tries = 0; tries < 60; tries++)
            {
                // 넓은 지도에서는 연기가 보이고 달려갈 만한 거리 안에 떨어뜨린다
                var me = Player.transform.position;
                float lim = HalfSize - 12f;
                var p = HalfSize > 100f
                    ? new Vector3(Mathf.Clamp(me.x + R(-180, 180), -lim, lim), 0, Mathf.Clamp(me.z + R(-180, 180), -lim, lim))
                    : new Vector3(R(-lim, lim), 0, R(-lim, lim));
                if (!NavMesh.SamplePosition(p, out var hit, 3f, NavMesh.AllAreas)) continue;
                if (Physics.Raycast(hit.position + Vector3.up * 0.5f, Vector3.up, 60f, Layers.ShotMask, QueryTriggerInteraction.Ignore)) continue; // 지붕 아래 제외
                if (Vector3.Distance(hit.position, Player.transform.position) < 25f) continue;
                Drop = Airdrop.Create(transform, hit.position, m_Rng, 2f * Map.LootRichness);
                Notice.Show("보급품이 투하됩니다! 붉은 연기를 찾으세요 (지도 M)", new Color(1f, 0.6f, 0.3f), 6f);
                Sfx.Play2D(Sfx.Beep, 0.8f);
                return;
            }
        }

        MapLayout m_Zone;
        bool m_NightSound;
        SfxAmbience m_Ambience;

        /// <summary>그 자리의 구역 겉모습 (구역이 없는 지도는 지도의 Layout).</summary>
        MapLayout LayoutAt(Vector3 p) => Map.Plan != null ? Map.Plan.LayoutAt(p.x, p.z, Map.Layout) : Map.Layout;

        /// <summary>주인공이 선 구역에 맞춰 배경 소리와 맨땅의 발소리를 바꾼다.</summary>
        void FollowZone()
        {
            var p = Player.transform.position;
            if (Map.Plan != null) Sfx.DefaultGround = Map.Plan.Paved.Exists(q => q.Contains(p.x, p.z, 0f)) || Map.Plan.Ice.Exists(q => q.Contains(p.x, p.z, 0f)) ? Surf.Concrete : Surf.Grass;
            if (m_Ambience != null) m_Ambience.Sheltered = Map.Plan != null && Map.Plan.Indoors(p.x, p.z, 0f);
            var zone = LayoutAt(p);
            if (zone == m_Zone && m_NightSound == IsNight) return;
            m_Zone = zone;
            m_NightSound = IsNight;
            if (m_Ambience != null) m_Ambience.FadeOut();
            m_Ambience = SfxAmbience.Attach(gameObject, zone, IsNight, Weather);
        }

        // ── 시간 ────────────────────────────────

        /// <summary>시간을 흘려보내고 해·하늘·안개를 맞춘다. 한 번에 바뀌는 양이 아주 작아 1초에 네 번이면 매끄럽다.</summary>
        void PassTime(float dt)
        {
            Hour = DayClock.Advance(Hour, dt);
            if (Time.time < m_NextSky) return;
            m_NextSky = Time.time + 0.25f;
            bool was = IsNight;
            Darkness = DayClock.Darkness(Hour);
            SceneLighting.SetHour(Hour);
            if (was == IsNight || Player.IsDead) return;
            if (IsNight) Notice.Show("날이 어두워집니다 — 적의 눈도 어두워지지만 손전등 불빛은 잘 보입니다 (손전등 " + GameInput.KeyName(GameInput.Key(GameInput.Action.Flashlight)) + ")", new Color(0.65f, 0.75f, 1f), 7f);
            else Notice.Show("날이 밝아 옵니다 — 이제 멀리서도 적의 눈에 띕니다", new Color(1f, 0.85f, 0.55f), 6f);
        }

        /// <summary>개발용 (화면 찍기 도구): 시각을 바로 바꾼다.</summary>
        public void TestHour(float hour)
        {
            Hour = DayClock.Wrap(hour);
            m_NextSky = 0f;
        }

        // ── 진행 관리 ────────────────────────────

        void Update()
        {
            if (!Ready || HasEnded || Player == null) return;
            float dt = Time.deltaTime;
            TimeLeft -= dt;
            if (TimeLeft <= 0f)
            {
                End(false, "시간 초과 — 실종 처리");
                return;
            }

            PassTime(dt);

            if (Player.IsDead)
            {
                if (m_DeathTimer < 0f) m_DeathTimer = 2.8f;
                m_DeathTimer -= dt;
                if (m_DeathTimer <= 0f) End(false, "사망");
                return;
            }

            if (Drop == null && m_DropAt > 0f && Duration - TimeLeft >= m_DropAt)
            {
                m_DropAt = -1f;
                SpawnAirdrop();
            }

            if (Time.time >= m_NextWake)
            {
                m_NextWake = Time.time + 0.2f;
                if (m_Posts.Count > 0) WakeNear(1);
                FollowZone();
            }

            for (int i = 0; i < Tripwire.Live.Count; i++) Tripwire.Live[i].Check(Player.transform.position, Player.IsCrouching);

            ExtractionPoint inside = null;
            BlockedExtract = null;
            foreach (var e in Extractions)
            {
                if (!e.Active || !e.Inside(Player.transform.position)) continue;
                string why = e.BlockReason(Player, m_Profile.Money);
                if (why != null) { BlockedExtract = why; continue; }
                inside = e; break;
            }

            if (inside != ExtractingAt)
            {
                ExtractingAt = inside;
                m_ExtractTimer = 0f;
                m_LastBeep = 0;
            }
            if (ExtractingAt != null)
            {
                m_ExtractTimer += dt;
                int sec = Mathf.FloorToInt(m_ExtractTimer);
                if (sec > m_LastBeep) { m_LastBeep = sec; Sfx.Play2D(Sfx.Beep, 0.6f); }
                if (Core.Progress.Extraction.Done(m_ExtractTimer)
                    && Core.Progress.Extraction.TryPay(m_Profile.Money, ExtractingAt.Cost, out long after))
                {
                    m_Profile.Money = after;
                    End(true, ExtractingAt.DisplayName + "(으)로 탈출 성공" + (ExtractingAt.Cost > 0 ? $" (통행료 {ExtractingAt.Cost:N0})" : ""));
                }
            }
        }

        void End(bool survived, string reason)
        {
            if (HasEnded) return;
            HasEnded = true;
            Sfx.Play2D(survived ? Sfx.Extract : Sfx.Fail);
            var outcome = new RaidOutcome
            {
                Survived = survived,
                Reason = reason,
                Kills = Player != null ? Player.Kills : 0,
                EliteKills = Player != null ? Player.EliteKills : 0,
                BossKills = Player != null ? Player.BossKills : 0,
                KillXp = Player != null ? Player.KillXp : 0,
                MapId = Map.Id,
                MapName = Map.Name,
                TimeSpent = Duration - Mathf.Max(0f, TimeLeft),
                ValueIn = m_ValueIn,
                ValueOut = survived && Player != null ? Player.Loadout.TotalValue() : 0,
            };
            Ended?.Invoke(outcome);
        }

        /// <summary>일시 정지 메뉴의 "포기하고 나가기".</summary>
        public void Abandon() => End(false, "작전 포기");
    }
}
