using Dollcov.Core.Profile;
using Dollcov.Core.Progress;
using UnityEngine;
using UnityEngine.Rendering;

namespace Dollcov.Game
{
    /// <summary>
    /// 게임 전체 흐름: 은신처 ↔ 출격 ↔ 결과. 어떤 장면에서 재생해도 스스로 필요한 것을 만든다.
    /// </summary>
    public class GameFlow : MonoBehaviour
    {
        public static GameFlow Instance { get; private set; }

        public PlayerProfile Profile { get; private set; }
        /// <summary>임무를 주는 기본 상인 (보급상).</summary>
        public Trader Trader { get; private set; }
        public System.Collections.Generic.List<Trader> Traders { get; private set; }

        /// <summary>이 물건을 가장 비싸게 사 주는 상인.</summary>
        public Trader BestBuyer(Dollcov.Core.Items.ItemInstance it) => Trader.BestBuyer(Traders, it);

        Camera m_Cam;
        Light m_Sun;
        GameObject m_HideoutRoot;
        HideoutScreen m_Hideout;
        RaidWorld m_World;
        RaidHud m_Hud;
        TopDownCamera m_TopDown;
        TitleScreen m_Title;
        HideoutWalk m_Walk;

        /// <summary>해 (걸어 다니는 은신처가 층마다 밝기를 바꾼다).</summary>
        public Light Sun => m_Sun;
        /// <summary>은신처를 걸어 다니는 중인가.</summary>
        public bool Walking => m_Walk != null;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Boot()
        {
            if (FindFirstObjectByType<GameFlow>() != null) return;
            new GameObject("돌코프 게임").AddComponent<GameFlow>();
        }

        void Awake()
        {
            if (Instance != null && Instance != this) { Destroy(gameObject); return; }
            Instance = this;
            Application.targetFrameRate = 144;
            gameObject.AddComponent<ErrorOverlay>();

            // 장면에 원래 있던 카메라·조명은 치운다
            foreach (var c in FindObjectsByType<Camera>(FindObjectsSortMode.None)) Destroy(c.gameObject);
            foreach (var l in FindObjectsByType<Light>(FindObjectsSortMode.None)) Destroy(l.gameObject);
            foreach (var a in FindObjectsByType<AudioListener>(FindObjectsSortMode.None)) Destroy(a);

            var camGo = new GameObject("카메라");
            m_Cam = camGo.AddComponent<Camera>();
            m_Cam.clearFlags = CameraClearFlags.SolidColor;
            m_Cam.nearClipPlane = 0.1f;
            m_Cam.farClipPlane = 400f;
            m_Cam.fieldOfView = 50f;
            camGo.AddComponent<AudioListener>();
            camGo.tag = "MainCamera";

            var sunGo = new GameObject("태양");
            m_Sun = sunGo.AddComponent<Light>();
            m_Sun.type = LightType.Directional;
            m_Sun.shadows = LightShadows.Soft;
            m_Sun.transform.rotation = Quaternion.Euler(52f, -35f, 0f);

            QualitySettings.shadowDistance = 70f;
            Sfx.EnsureBuilt();

            // 게임 자료: 기본 자료 → 모드 순서로 등록 (저장 파일을 읽기 전에 해야 물건을 알아본다)
            ModLoader.LoadAll();
            GameSettings.Load();
            Profile = SaveSystem.LoadOrCreate();
            Traders = Trader.CreateAll();
            Trader = Traders[0];
            EnterHideout(null);
            // 제목 화면은 은신처 장면 위에 띄운다
            if (m_Hideout != null) m_Hideout.HideUi = true;
            m_Title = gameObject.AddComponent<TitleScreen>();
            m_Title.Flow = this;
        }

        void OnApplicationQuit()
        {
            // 출격 중에 게임을 끄면 그 판은 실종 처리 (편집기에서 재생을 멈출 때는 제외)
            if (!Application.isEditor && m_World != null && !m_World.HasEnded)
            {
                if (m_Held == null) Profile.Loadout.LoseOnDeath();
                Profile.Stats.Raids++;
                Profile.Stats.Deaths++;
            }
            if (m_Held != null)
            {
                OperatorRun.Finish(Profile, m_Held, false, Trader);
                m_Held = null;
            }
            SaveSystem.Save(Profile);
        }

        void SetLighting(bool raid, bool night = false)
        {
            RenderSettings.ambientMode = AmbientMode.Flat;
            m_Sun.shadows = LightShadows.Soft;
            QualitySettings.shadowDistance = 70f;
            // 출격 중에는 원래 해 방향, 은신처에서는 캐릭터 얼굴을 앞쪽 위에서 비춘다
            m_Sun.transform.rotation = raid ? Quaternion.Euler(52f, -35f, 0f) : Quaternion.Euler(38f, 160f, 0f);
            if (raid && night)
            {
                m_Sun.intensity = 0.12f;
                m_Sun.color = new Color(0.55f, 0.65f, 1f);
                RenderSettings.ambientLight = new Color(0.07f, 0.08f, 0.12f);
                RenderSettings.fog = true;
                RenderSettings.fogMode = FogMode.Linear;
                RenderSettings.fogColor = new Color(0.03f, 0.04f, 0.07f);
                RenderSettings.fogStartDistance = 18f;
                RenderSettings.fogEndDistance = 70f;
                m_Cam.backgroundColor = new Color(0.03f, 0.04f, 0.07f);
            }
            else if (raid)
            {
                m_Sun.intensity = 1.15f;
                m_Sun.color = new Color(1f, 0.95f, 0.86f);
                RenderSettings.ambientLight = new Color(0.46f, 0.48f, 0.54f);
                RenderSettings.fog = true;
                RenderSettings.fogMode = FogMode.Linear;
                RenderSettings.fogColor = new Color(0.62f, 0.66f, 0.7f);
                RenderSettings.fogStartDistance = 55f;
                RenderSettings.fogEndDistance = 150f;
                m_Cam.backgroundColor = new Color(0.62f, 0.66f, 0.7f);
            }
            else
            {
                m_Sun.intensity = 0.85f;
                m_Sun.color = new Color(1f, 0.9f, 0.8f);
                RenderSettings.ambientLight = new Color(0.32f, 0.3f, 0.34f);
                RenderSettings.fog = false;
                m_Cam.backgroundColor = new Color(0.08f, 0.07f, 0.09f);
            }
        }

        // ── 은신처 ──────────────────────────────

        void EnterHideout(RaidOutcome? outcome)
        {
            EndWalk();
            if (m_World != null) Destroy(m_World.gameObject);
            if (m_Hud != null) Destroy(m_Hud);
            if (m_TopDown != null) Destroy(m_TopDown);
            m_World = null;
            m_Hud = null;
            m_TopDown = null;
            Fx.ClearAll();
            Notice.Clear();
            Time.timeScale = 1f;

            SetLighting(false);
            BuildHideoutRoom();
            m_Cam.transform.SetPositionAndRotation(new Vector3(0.15f, 1.25f, 3.4f), Quaternion.Euler(6f, 180f, 0f));
            m_Cam.fieldOfView = 40f;

            m_Hideout = gameObject.AddComponent<HideoutScreen>();
            m_Hideout.Flow = this;
            m_Hideout.PreviewRoot = m_HideoutRoot.transform;
            if (outcome.HasValue) m_Hideout.ShowResult(outcome.Value);
        }

        void BuildHideoutRoom()
        {
            if (m_HideoutRoot != null) Destroy(m_HideoutRoot);
            m_HideoutRoot = new GameObject("은신처");
            var t = m_HideoutRoot.transform;
            Prim.Box(t, new Vector3(0, -0.05f, 0), new Vector3(10, 0.1f, 10), new Color(0.3f, 0.24f, 0.2f), true, "바닥");
            Prim.Box(t, new Vector3(0, 2f, -2.2f), new Vector3(10, 4f, 0.2f), new Color(0.42f, 0.38f, 0.36f), true, "벽");
            Prim.Box(t, new Vector3(-3f, 2f, 0), new Vector3(0.2f, 4f, 10), new Color(0.4f, 0.36f, 0.34f), true, "벽");
            Prim.Box(t, new Vector3(3f, 2f, 0), new Vector3(0.2f, 4f, 10), new Color(0.4f, 0.36f, 0.34f), true, "벽");
            // 소품
            Prim.Box(t, new Vector3(-2.2f, 0.9f, -1.7f), new Vector3(1.2f, 1.8f, 0.6f), new Color(0.35f, 0.28f, 0.22f), true, "선반");
            Prim.Box(t, new Vector3(-2.2f, 1.85f, -1.7f), new Vector3(0.3f, 0.3f, 0.3f), new Color(0.95f, 0.9f, 0.88f), false, "인형 머리");
            Prim.Box(t, new Vector3(2.1f, 0.4f, -1.5f), new Vector3(1.4f, 0.8f, 0.8f), new Color(0.28f, 0.34f, 0.24f), true, "무기 상자");
            Prim.Box(t, new Vector3(1.6f, 0.25f, 0.8f), new Vector3(1.8f, 0.5f, 0.9f), new Color(0.5f, 0.25f, 0.3f), true, "침대");
            Prim.Box(t, new Vector3(0, 2.6f, -2.09f), new Vector3(1.6f, 0.9f, 0.02f), new Color(0.2f, 0.25f, 0.3f), false, "지도");

            var lampGo = new GameObject("등불");
            lampGo.transform.SetParent(t, false);
            lampGo.transform.localPosition = new Vector3(0.6f, 2.8f, 1.2f);
            var lamp = lampGo.AddComponent<Light>();
            lamp.type = LightType.Point;
            lamp.color = new Color(1f, 0.82f, 0.6f);
            lamp.range = 8f;
            lamp.intensity = 2.2f;
            lamp.shadows = LightShadows.Soft;

            var fillGo = new GameObject("보조등");
            fillGo.transform.SetParent(t, false);
            fillGo.transform.localPosition = new Vector3(-1.2f, 1.6f, 2.5f);
            var fill = fillGo.AddComponent<Light>();
            fill.type = LightType.Point;
            fill.color = new Color(0.7f, 0.75f, 1f);
            fill.range = 6f;
            fill.intensity = 0.9f;
        }

        // ── 걸어 다니는 은신처 ──────────────────────

        /// <summary>은신처 화면을 잠시 숨기고, 내 인형으로 은신처 건물을 걸어 다닌다.</summary>
        public void EnterWalk()
        {
            if (m_Walk != null || m_Hideout == null || m_Title != null) return;
            m_Hideout.enabled = false;
            if (m_HideoutRoot != null) m_HideoutRoot.SetActive(false);
            Notice.Clear();
            m_Cam.fieldOfView = 50f;
            m_TopDown = m_Cam.gameObject.AddComponent<TopDownCamera>();
            m_Walk = new GameObject("걸어 다니는 은신처").AddComponent<HideoutWalk>();
            m_Walk.Begin(this, m_TopDown);
        }

        /// <summary>걷기를 마치고 은신처 화면으로 돌아간다. then 으로 화면의 탭을 고를 수 있다.</summary>
        public void ExitWalk(System.Action<HideoutScreen> then = null)
        {
            if (m_Walk == null) return;
            EndWalk();
            SetLighting(false);
            if (m_HideoutRoot != null) m_HideoutRoot.SetActive(true);
            m_Cam.transform.SetPositionAndRotation(new Vector3(0.15f, 1.25f, 3.4f), Quaternion.Euler(6f, 180f, 0f));
            m_Cam.fieldOfView = 40f;
            if (m_Hideout != null)
            {
                m_Hideout.enabled = true;
                then?.Invoke(m_Hideout);
            }
        }

        void EndWalk()
        {
            if (m_Walk == null) return;
            Destroy(m_Walk.gameObject);
            m_Walk = null;
            if (m_TopDown != null)
            {
                m_TopDown.enabled = false;
                Destroy(m_TopDown);
            }
            m_TopDown = null;
            Notice.Clear();
        }

        // ── 출격 ────────────────────────────────

        OperatorRun.Held m_Held;

        public static long NowUnix => System.DateTimeOffset.UtcNow.ToUnixTimeSeconds();

        public void StartRaid(MapDefinition map, bool asOperator = false)
        {
            EndWalk();
            if (m_Hideout != null) Destroy(m_Hideout);
            if (m_HideoutRoot != null) Destroy(m_HideoutRoot);
            m_Hideout = null;
            m_HideoutRoot = null;
            Notice.Clear();

            SetLighting(true, map.Night);
            if (map.Layout == MapLayout.Woods && !map.Night)
            {
                // 안개 낀 숲
                RenderSettings.fogColor = new Color(0.6f, 0.66f, 0.62f);
                RenderSettings.fogStartDistance = 16f;
                RenderSettings.fogEndDistance = 80f;
                RenderSettings.ambientLight = new Color(0.42f, 0.46f, 0.44f);
                m_Sun.intensity = 0.85f;
                m_Cam.backgroundColor = RenderSettings.fogColor;
            }
            if (asOperator)
            {
                // 원래 장비가 그대로인 상태로 대기 시간만 먼저 저장한다 (도중에 꺼져도 장비는 안전)
                Profile.OperatorReadyAt = NowUnix + OperatorRun.CooldownSeconds;
                SaveSystem.Save(Profile);
                m_Held = OperatorRun.Begin(Profile, new System.Random(), NowUnix);
            }
            else
            {
                m_Held = null;
                Rebuy.Remember(Profile);
                HideoutLogic.GiveRaidSupplies(Profile);
                var helpers = CompanionLogic.GiveSupport(Profile);
                if (helpers.Count > 0) Notice.Show("동료 출격 지원: " + string.Join(", ", helpers), UiStyle.Good, 5f);
            }
            m_Cam.fieldOfView = 50f;
            m_TopDown = m_Cam.gameObject.AddComponent<TopDownCamera>();

            int seed = Random.Range(int.MinValue, int.MaxValue);
            m_World = RaidWorld.Build(seed, map, Profile, m_TopDown);
            if (map.Night) m_World.Player.SetFlashlight(true);
            m_World.Ended += OnRaidEnded;
            m_Hud = gameObject.AddComponent<RaidHud>();
            m_Hud.World = m_World;
            m_Hud.Profile = Profile;
            if (asOperator) Notice.Show("임시 대원 출격 — 죽어도 내 장비는 안전합니다", UiStyle.Good, 6f);
            Notice.Show(map.Name + " — 녹색 깃발 탈출 지점으로 살아서 돌아오세요", UiStyle.Accent, 5f);
        }

        void OnRaidEnded(RaidOutcome o)
        {
            // 경험치: 처치 + 생존 보너스 + 가치 보너스, 훈련실 배율
            long xp = o.KillXp;
            if (o.Survived) xp += (m_Held != null ? 200 : 400) + System.Math.Max(0, o.ValueOut - o.ValueIn) / 200;
            xp = (long)(xp * HideoutLogic.XpMultiplier(Profile));
            int levelBefore = Profile.Level;
            Profile.AddXp(xp);
            o.XpGained = (int)xp;
            o.LeveledUp = Profile.Level > levelBefore;
            // 능력치 경험치 (죽어도 쌓인다)
            if (m_World != null && m_World.Player != null)
            {
                var ups = new System.Collections.Generic.List<string>();
                for (int i = 0; i < Skills.Count; i++)
                    if (Skills.Add(Profile, (SkillType)i, Mathf.RoundToInt(m_World.Player.SkillGain[i])))
                        ups.Add(Skills.Names[i] + " " + Skills.LevelOf(Profile, (SkillType)i) + "단계");
                o.SkillUps = string.Join(", ", ups);
            }
            QuestLogic.OnRaidEnded(Profile, o.MapId, o.Survived, o.Kills, o.EliteKills, o.BossKills);
            Dailies.Refresh(Profile, NowUnix);
            Dailies.OnRaidEnded(Profile, o.MapId, o.Survived, o.Kills, o.EliteKills);
            QuestLogic.Refresh(Profile);

            var s = Profile.Stats;
            s.Raids++;
            DwellingLogic.OnRaidReturn(Profile);
            s.Kills += o.Kills;
            s.EliteKills += o.EliteKills;
            s.BossKills += o.BossKills;
            if (o.Survived)
            {
                s.Survived++;
                long haul = System.Math.Max(0, o.ValueOut - o.ValueIn);
                s.TotalEarned += haul;
                if (haul > s.BestHaul) s.BestHaul = haul;
                if (!string.IsNullOrEmpty(o.MapId)) s.EscapedMaps.Add(o.MapId);
                if (m_Held != null) s.OperatorEscapes++;
            }
            else
            {
                s.Deaths++;
                if (m_Held == null)
                {
                    var insured = Insurance.InsuredCarried(Profile.Loadout);
                    Profile.Loadout.LoseOnDeath();
                    var back = Insurance.ResolveDeath(Profile, insured, new System.Random(), it => BestBuyer(it).SellPriceOf(it));
                    o.InsuranceTotal = insured.Count;
                    o.InsuranceBack = back.Count;
                }
            }
            if (m_Held != null)
            {
                o.Operator = true;
                o.OperatorSold = OperatorRun.Finish(Profile, m_Held, o.Survived, Trader);
                m_Held = null;
            }
            bool relief = Profile.GrantReliefIfBroke();
            var newAch = Achievements.Check(Profile);
            if (newAch.Count > 0) o.NewAchievements = string.Join(", ", newAch.ConvertAll(a => a.Name));
            SaveSystem.Save(Profile);
            EnterHideout(o);
            if (relief) Notice.Show("보급상이 구호 물자를 창고에 넣어 주었습니다", UiStyle.Good, 6f);
        }

        public void SaveNow() => SaveSystem.Save(Profile);

        public void EnterHideoutFromTitle()
        {
            if (m_Title != null) Destroy(m_Title);
            m_Title = null;
            if (m_Hideout != null) m_Hideout.HideUi = false;
        }

        public void ResetProfile()
        {
            SaveSystem.Delete();
            Profile = PlayerProfile.CreateNew();
            SaveSystem.Save(Profile);
        }
    }
}
