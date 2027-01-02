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
            SceneLighting.InitSun(m_Sun);
            m_Sun.transform.rotation = Quaternion.Euler(52f, -35f, 0f);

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
            // 지도를 짓는 중이면 아직 출격하지 않은 것이다 (출격 단추를 누를 때 저장해 두었다)
            if (m_Loading != null && m_Held == null) return;
            // 출격 중에 게임을 끄면 그 판은 실종 처리 (편집기에서 재생을 멈출 때는 제외)
            if (!Application.isEditor && m_World != null && !m_World.HasEnded)
            {
                Profile.WorldHour = DayClock.AfterRaid(m_World.Hour);
                RaidLoss.Quit(Profile, m_Held, new System.Random(), Traders);
                m_Held = null;
            }
            if (m_Held != null)
            {
                OperatorRun.Finish(Profile, m_Held, false, Trader);
                m_Held = null;
            }
            SaveSystem.Save(Profile);
        }

        /// <summary>
        /// 개발용 (화면 찍기 도구가 브라우저에서 SendMessage 로 부른다): 화면 자리 "가로,세로" (0~1, 왼쪽 위 기준)가
        /// 가리키는 땅에 적 병사를 세운다. 출격 중이 아니면 아무것도 하지 않는다.
        /// </summary>
        /// <remarks>"가로,세로,교전" 처럼 셋째 값을 주면 주인공이 피해를 받지 않고 이 적을 저절로 겨눈다 (찍는 동안 게임 시간이 흘러도 교전 장면을 얻도록).
        /// 셋째 값이 "돌격" 이면 돌격 인형이 달려들며 주인공은 다치지 않고 겨누지도 않는다 (몸이 겹치는지 확인용).
        /// 셋째 값이 "치료" 면 그 적은 그 자리에 웅크려 응급 처치 동작만 한다.</remarks>
        public void TestSpawnEnemy(string at)
        {
            if (!TestGround(at, out var p)) return;
            var player = RaidWorld.Current.Player;
            var parts = at.Split(',');
            bool rush = parts.Length >= 3 && parts[2].Trim() == "돌격";
            var e = EnemyAI.Spawn(RaidWorld.Current.transform, p, new System.Random(), rush ? Dollcov.Core.Enemies.EnemyKind.Rusher : Dollcov.Core.Enemies.EnemyKind.Soldier);
            if (e != null && parts.Length >= 3 && parts[2].Trim() == "치료")
            {
                // 치료 동작 확인용: 이 적은 싸우지 않고 그 자리에서 응급 처치 동작만 되풀이한다
                e.TestHealPose = true;
                return;
            }
            if (e == null || player == null || parts.Length < 3) return;
            player.TestInvulnerable = true;
            if (!rush) player.TestAimTarget = e;
        }

        /// <summary>
        /// 개발용 (화면 찍기 도구): 화면 자리 "가로,세로,수" 의 땅에 적 병사 분대를 세우고, 분대와 주인공 사이에
        /// 낮은 상자·높은 벽 몇 개를 놓는다 (엄폐·옆돌기 확인용). 주인공은 다치지 않고, 적 머리 위에 지금 행동이 글자로 보인다.
        /// 넷째 값 "다침" 을 주면 첫 병사가 방금 크게 다친 채로(치료 도구 하나) 시작한다 (후퇴·치료 확인용).
        /// </summary>
        public void TestSquad(string at)
        {
            if (!TestGround(at, out var p)) return;
            var player = RaidWorld.Current.Player;
            if (player == null) return;
            var parts = at.Split(',');
            int n = parts.Length >= 3 && int.TryParse(parts[2], out int k) ? Mathf.Clamp(k, 1, 6) : 3;
            player.TestInvulnerable = true;
            EnemyAI.ShowTacticLabels = true;
            Vector3 to = player.transform.position - p;
            to.y = 0f;
            float d = to.magnitude;
            if (d < 0.1f) return;
            to /= d;
            var side = new Vector3(-to.z, 0f, to.x);
            var rng = new System.Random();
            // 엄폐물: 분대 앞쪽(주인공 쪽) 3~7m 사이에 낮은 상자와 높은 벽
            for (int i = 0; i < 5; i++)
            {
                bool tall = i % 2 == 1;
                Vector3 c = p + to * (3f + (float)rng.NextDouble() * 4f) + side * ((i - 2) * 3.2f + (float)rng.NextDouble() - 0.5f);
                var size = tall ? new Vector3(2.4f, 2.1f, 0.35f) : new Vector3(1.5f, 1.05f, 0.9f);
                var box = Prim.Box(RaidWorld.Current.transform, Vector3.zero, size, tall ? new Color(0.62f, 0.6f, 0.56f) : new Color(0.55f, 0.42f, 0.26f), true, tall ? "시험 벽" : "시험 상자");
                box.transform.SetPositionAndRotation(new Vector3(c.x, size.y * 0.5f, c.z), Quaternion.LookRotation(to));
                var ob = box.AddComponent<UnityEngine.AI.NavMeshObstacle>();
                ob.carving = true;
                ob.size = Vector3.one;
            }
            for (int i = 0; i < n; i++)
            {
                Vector3 at2 = p + side * ((i - (n - 1) * 0.5f) * 2.6f) - to * (float)rng.NextDouble();
                var e = EnemyAI.Spawn(RaidWorld.Current.transform, at2, rng, Dollcov.Core.Enemies.EnemyKind.Soldier);
                if (e == null) continue;
                RaidWorld.Current.Enemies.Add(e);
                e.transform.rotation = Quaternion.LookRotation(to);
                if (i == 0 && parts.Length >= 4) e.TestWound();
            }
        }

        /// <summary>개발용 (화면 찍기 도구): 적의 평소 생활 장면 (앉기·불·책상·상자·이야기·평소·소리·시체). 주인공을 그 곁으로 옮긴다.</summary>
        public void TestEnemyLife(string what)
        {
            var at = EnemyAI.TestScene(what);
            if (!at.HasValue) { Debug.LogError("돌코프 TestEnemyLife: 자리를 찾지 못함 " + what); return; }
            var inv = System.Globalization.CultureInfo.InvariantCulture;
            TestTeleport(at.Value.x.ToString(inv) + "," + at.Value.z.ToString(inv));
            if (TopDownCamera.Active != null) TopDownCamera.Active.SnapTo(EnemyAI.TestFacing);
        }

        /// <summary>개발용 (화면 찍기 도구): 화면 자리의 땅에 까마귀 한 떼를 내려앉힌다.</summary>
        public void TestCrows(string at)
        {
            var flocks = FindAnyObjectByType<CrowFlocks>();
            if (flocks != null && TestGround(at, out var p)) flocks.Land(p);
        }

        /// <summary>개발용 (화면 찍기 도구): 번개가 번쩍인 순간의 밝기로 멈춰 둔다 (0 이면 되돌린다).</summary>
        public void TestFlash(string k)
        {
            if (float.TryParse(k, System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out float v)) SceneLighting.Flash(Mathf.Clamp01(v));
        }

        /// <summary>개발용 (화면 찍기 도구): 화면 자리가 가리키는 땅에서 수류탄 폭발을 일으킨다.</summary>
        public void TestBlast(string at)
        {
            if (TestGround(at, out var p)) Grenade.Blast(null, p + Vector3.up * 0.2f, 100f, 6f);
        }

        /// <summary>개발용 (화면 찍기 도구): "재질" 또는 "창문·빨래·마네킹·표지판·허수아비,쏠 발 수". 가장 가까운 것 앞에 서서 쏜다 (<see cref="RaidImpacts.Test"/>).</summary>
        public void TestImpact(string spec)
        {
            var parts = (spec ?? "").Split(',');
            int shots = 1;
            if (parts.Length > 1) int.TryParse(parts[1], out shots);
            var stand = RaidImpacts.Test(parts[0], shots);
            if (stand.HasValue) TestTeleport(System.FormattableString.Invariant($"{stand.Value.x},{stand.Value.z}"));
            if (TopDownCamera.Active != null) TopDownCamera.Active.SnapTo(RaidImpacts.TestFacing);
        }

        /// <summary>개발용 (화면 찍기 도구): 화면 자리의 땅에 주인공을 향한 시멘트 벽을 세운다 (맞은 자리 효과 확인용).</summary>
        public void TestWall(string at)
        {
            if (!TestGround(at, out var p) || RaidWorld.Current.Player == null) return;
            var to = RaidWorld.Current.Player.transform.position - p;
            to.y = 0f;
            var wall = Prim.Box(RaidWorld.Current.transform, Vector3.zero, new Vector3(3f, 2.2f, 0.3f), new Color(0.62f, 0.6f, 0.56f), true, "시험 벽");
            wall.transform.SetPositionAndRotation(p + Vector3.up * 1.1f, to.sqrMagnitude > 0.01f ? Quaternion.LookRotation(to) : Quaternion.identity);
        }

        /// <summary>개발용 (화면 찍기 도구): 창고를 비우고 등록된 물건을 from 번째부터 하나씩 채운다. "시간" 이면 물건 그림의 수와 만든 시간을 적는다.</summary>
        public void TestItems(string from)
        {
            if (!int.TryParse(from, out int i))
            {
                Debug.Log($"돌코프 물건 그림: {ItemIcons.Count}장, {ItemIcons.Bytes / 1024}KB, 만든 시간 {ItemIcons.TotalMs:0.0}ms, 가장 오래 걸린 것 {ItemIcons.WorstMs:0.0}ms");
                return;
            }
            Profile.Stash.Clear();
            var all = Dollcov.Core.Items.ItemDatabase.All;
            for (; i < all.Count; i++) Profile.Stash.TryAdd(Dollcov.Core.Items.ItemDatabase.Create(all[i].Id, all[i].MaxStack));
        }

        /// <summary>개발용 (화면 찍기 도구): 1번 칸에 새 총을 들리고 부착물을 달아 탄을 채운다.</summary>
        public void TestEquip(string ids)
        {
            // "총,부착물,부착물…": 1번 칸에 새 총을 들리고 부착물을 달아 탄을 채운다
            var pl = RaidWorld.Current != null ? RaidWorld.Current.Player : null;
            if (pl == null) return;
            var parts = ids.Split(',');
            var gun = Dollcov.Core.Items.ItemDatabase.Create(parts[0].Trim());
            if (gun?.Def.Weapon == null) return;
            for (int i = 1; i < parts.Length; i++)
            {
                var a = Dollcov.Core.Items.ItemDatabase.Create(parts[i].Trim());
                if (a != null && gun.CanAttach(a)) gun.Attach(a);
                else Debug.LogError("돌코프 TestEquip: 달 수 없음 " + parts[i]);
            }
            gun.LoadedAmmo = gun.Weapon.MagazineSize;
            // 총을 하나씩 바꿔 가며 찍는 동안 지나가던 적에게 쓰러지지 않게 한다
            pl.TestInvulnerable = true;
            // 재장전하는 모습도 볼 수 있게 같은 탄을 조금 지닌다
            string ammo = Dollcov.Core.Items.AmmoLogic.LoadedId(gun);
            if (!string.IsNullOrEmpty(ammo) && pl.Loadout.CountCarried(ammo) < 30) pl.Loadout.TryAddCarried(Dollcov.Core.Items.ItemDatabase.Create(ammo, 30));
            pl.Loadout.Unequip(Dollcov.Core.Profile.EquipSlot.Primary1);
            pl.Loadout.Equip(Dollcov.Core.Profile.EquipSlot.Primary1, gun);
            pl.SetActiveSlot(Dollcov.Core.Profile.EquipSlot.Primary1);
        }

        /// <summary>개발용 (화면 찍기 도구): "물건,물건…" 을 맞는 칸(배낭, 몸통, 머리, 신발)에 걸친다. "벗기" 는 네 칸을 비운다.</summary>
        public void TestWear(string ids)
        {
            var lo = RaidWorld.Current != null && RaidWorld.Current.Player != null ? RaidWorld.Current.Player.Loadout : Profile?.Loadout;
            if (lo == null) return;
            foreach (var raw in ids.Split(','))
            {
                string id = raw.Trim();
                if (id == "벗기")
                {
                    foreach (var s in new[] { Dollcov.Core.Profile.EquipSlot.Backpack, Dollcov.Core.Profile.EquipSlot.Armor, Dollcov.Core.Profile.EquipSlot.Helmet, Dollcov.Core.Profile.EquipSlot.Boots }) lo.Unequip(s);
                    continue;
                }
                var it = Dollcov.Core.Items.ItemDatabase.Create(id);
                if (it == null) { Debug.LogError("돌코프 TestWear: 모르는 물건 " + id); continue; }
                var to = it.Def.Backpack != null ? Dollcov.Core.Profile.EquipSlot.Backpack : it.Def.Armor == null ? (Dollcov.Core.Profile.EquipSlot?)null
                    : it.Def.Armor.Slot == Dollcov.Core.Items.ArmorSlot.Head ? Dollcov.Core.Profile.EquipSlot.Helmet : it.Def.Armor.Slot == Dollcov.Core.Items.ArmorSlot.Feet ? Dollcov.Core.Profile.EquipSlot.Boots : Dollcov.Core.Profile.EquipSlot.Armor;
                if (to == null) continue;
                lo.Unequip(to.Value);
                lo.Equip(to.Value, it);
            }
        }

        /// <summary>개발용 (화면 찍기 도구): 주인공을 여러 부위 다친 상태로 만든다 (상태판의 인형 그림·출혈·골절 표시 확인용). "적", "적쓰러짐" 은 가까운 적에게.</summary>
        public void TestHurt(string who)
        {
            var pl = RaidWorld.Current != null ? RaidWorld.Current.Player : null;
            if (pl == null) return;
            if (who == "적" || who == "적쓰러짐")
            {
                // 주인공 대신 가장 가까운 적을 한 대 맞히거나 쓰러뜨린다 (표정 확인용)
                Actor near = null;
                float best = float.MaxValue;
                foreach (var a in Actor.All)
                {
                    if (a == null || a.Team != Team.Enemy || a.IsDead) continue;
                    float d = (a.transform.position - pl.transform.position).sqrMagnitude;
                    if (d < best) { best = d; near = a; }
                }
                if (near == null) return;
                bool kill = who == "적쓰러짐";
                near.TakeHit(kill ? Dollcov.Core.Health.BodyPartType.Head : Dollcov.Core.Health.BodyPartType.LeftArm, kill ? 999f : 15f, 99f, pl, near.ChestPosition, (near.transform.position - pl.transform.position).normalized);
                return;
            }
            var parts = pl.Health.Parts;
            parts[(int)Dollcov.Core.Health.BodyPartType.Head].Current *= 0.8f;
            var chest = parts[(int)Dollcov.Core.Health.BodyPartType.Chest];
            chest.Current *= 0.7f; chest.Bleeding = Dollcov.Core.Health.BleedLevel.Light;
            var la = parts[(int)Dollcov.Core.Health.BodyPartType.LeftArm];
            la.Current *= 0.6f; la.Bleeding = Dollcov.Core.Health.BleedLevel.Heavy;
            parts[(int)Dollcov.Core.Health.BodyPartType.RightArm].Current = 0f;
            var rl = parts[(int)Dollcov.Core.Health.BodyPartType.RightLeg];
            rl.Current *= 0.3f; rl.Fractured = true;
            pl.TestInvulnerable = true;
        }

        /// <summary>개발용 (화면 찍기 도구): 출격 중 게임 빠르기를 바꾼다 (느린 화면 찍기에서 짧은 효과를 잡으려고). 일시 정지 중이면 무시.</summary>
        public void TestTimeScale(string scale)
        {
            if (RaidWorld.Current == null || Time.timeScale <= 0f) return;
            if (float.TryParse(scale, System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out float k))
                Time.timeScale = Mathf.Clamp(k, 0.02f, 1f);
        }

        /// <summary>개발용 (화면 찍기 도구): 화질 단계를 바꾼다 ("0" 낮음, "1" 보통, "2" 높음). 설정 화면과 같은 길로 저장된다.</summary>
        public void TestGraphics(string level)
        {
            if (int.TryParse(level, out int g)) GameSettings.SetGraphics(g, GameSettings.VSync);
        }

        /// <summary>개발용 (화면 찍기 도구): 모든 인형이 "Pain" 같은 이름의 표정(Mood)을 짓게 한다. 빈 값이면 원래대로.</summary>
        public void TestFace(string mood)
        {
            DollVisual.TestMood = System.Enum.TryParse(mood, out Dollcov.Core.Appearance.Mood m) ? m : (Dollcov.Core.Appearance.Mood?)null;
        }

        /// <summary>개발용 (화면 찍기 도구): 길잡이를 "Loot" 같은 단계부터 보인다 (앞선 단계는 마친 것으로).</summary>
        public void TestGuide(string step)
        {
            if (!System.Enum.TryParse(step, out FirstStep s)) return;
            FirstSteps.Restart(Profile);
            for (int i = 0; i < (int)s; i++) FirstSteps.Finish(Profile, (FirstStep)i);
            GameSettings.SetShowGuide(true);
        }

        /// <summary>
        /// 개발용 (화면 찍기 도구): 출격 중에는 "번호" 로 그 지도의 번호째(0부터) 쪽지 앞에 선다.
        /// 은신처에서는 지도마다 "수" 만큼 읽은 것으로 하고 기록장을 편다 (저장 파일도 바뀐다).
        /// </summary>
        public void TestNote(string spec)
        {
            if (!int.TryParse(spec, out int n) || Profile == null) return;
            var world = RaidWorld.Current;
            if (world == null)
            {
                foreach (var m in MapDatabase.All)
                {
                    var notes = NoteDatabase.OfMap(m.Id);
                    for (int i = 0; i < n && i < notes.Count; i++) NoteLogic.Read(Profile, notes[i].Id);
                }
                SaveNow();
                if (m_Hideout != null) m_Hideout.OpenJournal();
                return;
            }
            if (n < 0 || n >= world.Notes.Count) return;
            // 쪽지에 닿으면서 상자에서는 떨어진, 비어 있는 자리
            var stand = NoteLogic.StandFor(world.Map.Plan, NoteLogic.SpotOf(world.Map.Plan, world.Notes[n].Note));
            if (stand.HasValue) TestTeleport(System.FormattableString.Invariant($"{stand.Value.X},{stand.Value.Z}"));
        }

        /// <summary>개발용 (화면 찍기 도구): 출격 지역의 시각을 "21.5" 처럼 바꾼다 (낮밤 확인용).</summary>
        public void TestHour(string hour)
        {
            if (!float.TryParse(hour, System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out float h)) return;
            if (RaidWorld.Current != null) RaidWorld.Current.TestHour(h);
            else if (m_Walk != null) m_Walk.TestSky(h, null);   // 걷는 은신처에서는 저장을 바꾸지 않고 모습만
        }

        /// <summary>개발용 (화면 찍기 도구): 날씨를 "Rain" 처럼 이름으로 바꾼다.</summary>
        public void TestWeather(string name)
        {
            if (!System.Enum.TryParse(name, out Weather w)) return;
            if (RaidWorld.Current != null) RaidWorld.Current.TestWeather(w);
            else if (m_Walk != null) m_Walk.TestSky(null, w);
        }

        /// <summary>개발용 (화면 찍기 도구): 주인공을 지역 좌표 "x,z" 로 옮긴다 (밤 가로등 같은 자리를 찍으려고).</summary>
        public void TestTeleport(string at)
        {
            var pl = RaidWorld.Current != null ? RaidWorld.Current.Player : null;
            if (pl == null || string.IsNullOrEmpty(at)) return;
            if (at == "stay") { pl.TestInvulnerable = true; return; }   // 옮기지 않고 다치지 않게만
            var parts = at.Split(',');
            var inv = System.Globalization.CultureInfo.InvariantCulture;
            if (parts.Length < 2 || !float.TryParse(parts[0], System.Globalization.NumberStyles.Float, inv, out float x)
                || !float.TryParse(parts[1], System.Globalization.NumberStyles.Float, inv, out float z)) return;
            var cc = pl.GetComponent<CharacterController>();
            if (cc != null) cc.enabled = false;
            pl.transform.position = new Vector3(x, 0.05f, z);
            if (cc != null) cc.enabled = true;
            pl.TestInvulnerable = true;
        }

        readonly System.Collections.Generic.Dictionary<string, System.Collections.Generic.List<Renderer>> m_TestHidden =
            new System.Collections.Generic.Dictionary<string, System.Collections.Generic.List<Renderer>>();
        readonly System.Collections.Generic.List<Light> m_TestLights = new System.Collections.Generic.List<Light>();
        readonly System.Collections.Generic.List<(Light l, LightShadows s)> m_TestShadowed = new System.Collections.Generic.List<(Light, LightShadows)>();
        readonly System.Collections.Generic.List<(Renderer r, UnityEngine.Rendering.ShadowCastingMode m)> m_TestCasters =
            new System.Collections.Generic.List<(Renderer, UnityEngine.Rendering.ShadowCastingMode)>();

        /// <summary>
        /// 개발용 (화면 찍기 도구의 프레임 점검): 그리기 항목을 잠시 끄고 켜서 어디에 시간이 드는지 잰다.
        /// "이름=0" 은 끄기, "이름=1" 은 다시 켜기, 쉼표로 여럿. 이름: shadow(해 그림자), aa(다중 표본), lights(해 말고 모든 조명),
        /// pointshadow(점 조명 그림자), props(소품), actors(인형들), fx(효과), world(지역 전체), hud(화면 표시판·은신처 화면),
        /// room(은신처 방), doll(은신처 미리보기 인형). "reset" 은 모두 되돌린다.
        /// 해 그림자 손보기 재기: "cascades=N"(단계 나눔 수), "sdist=N"(그림자 거리 m), "sres=N"(해 그림자 지도 크기),
        /// "cast:이름=0"(지역 바로 밑 그 이름 물체들이 그림자를 드리우지 않게, 이름 actors 는 인형들).
        /// </summary>
        /// <summary>
        /// 개발용 (화면 찍기 도구): 1층 방을 모두 되찾은 상태로 하고 모든 가구를 방마다 들어가는 만큼 놓은 뒤,
        /// 걸어 다니는 은신처 중이면 그 층을 다시 만들고 값 번째 방 문 안쪽에 선다 (가구 모양 확인용, 저장 파일도 바뀐다).
        /// </summary>
        public void TestFurnish(string room)
        {
            // "방" 또는 "방,가구 수": 수를 주면 그만큼만 놓아 빈자리를 남긴다 (가구 옮기기 확인용)
            var spec = (room ?? "").Split(',');
            if (!int.TryParse(spec[0], out int roomIndex)) roomIndex = 0;
            if (spec.Length < 2 || !int.TryParse(spec[1], out int most)) most = 12;
            if (Profile == null) return;
            var decor = new System.Collections.Generic.List<Dollcov.Core.Items.ItemDefinition>();
            foreach (var d in Dollcov.Core.Items.ItemDatabase.All) if (d.Decor != null) decor.Add(d);
            int next = 0;
            foreach (var r in Dollcov.Core.Progress.DwellingDatabase.Rooms)
            {
                if (r.Floor != Dollcov.Core.Progress.Floor.Ground) continue;
                Profile.RestoredRooms.Add(r.Id);
                var g = Dollcov.Core.Progress.DwellingLogic.GridOf(Profile, r);
                // 큰 것부터 넣어 방마다 여러 종류가 보이게
                for (int tries = 0; tries < decor.Count && g.Items.Count < most; tries++)
                {
                    var d = decor[(next + tries) % decor.Count];
                    if (g.TryAdd(new Dollcov.Core.Items.ItemInstance(d))) { next = (next + tries + 1) % decor.Count; tries = -1; }
                }
            }
            if (m_Walk != null) m_Walk.TestRebuild(roomIndex);
        }

        /// <summary>
        /// 개발용 (화면 찍기 도구): "단계,번호". 모든 시설을 그 단계로 하고 걷는 은신처의 번호째 시설 앞에 선다.
        /// 번호가 음수면 전시실에 모든 유물을 놓고 그 앞에 선다 (저장 파일도 바뀐다).
        /// </summary>
        public void TestStation(string spec)
        {
            if (Profile == null || m_Walk == null) return;
            var parts = (spec ?? "").Split(',');
            int.TryParse(parts[0], out int level);
            int index = 0;
            if (parts.Length > 1) int.TryParse(parts[1], out index);
            for (int i = 0; i < Profile.StationLevels.Length; i++) Profile.StationLevels[i] = Mathf.Clamp(level, 0, 5);
            Profile.ApplyStashSize();
            if (index < 0)
                foreach (var r in Dollcov.Core.Progress.DwellingDatabase.Rooms)
                {
                    if (r.Kind != Dollcov.Core.Progress.RoomKind.Display) continue;
                    Profile.RestoredRooms.Add(r.Id);
                    var g = Dollcov.Core.Progress.DwellingLogic.GridOf(Profile, r);
                    g.Clear();
                    foreach (var d in Dollcov.Core.Progress.RelicLogic.AllRelics()) g.TryAdd(new Dollcov.Core.Items.ItemInstance(d));
                }
            m_Walk.TestStation(index);
        }

        /// <summary>
        /// 개발용 (화면 찍기 도구): 모든 동료를 합류시키고 신뢰도를 끝까지 올려 전용 의뢰가 열린 상태로 한다
        /// (동료 탭의 긴 글 자리 확인용, 저장 파일도 바뀐다). "moa" 처럼 이름표를 주면 그 동료를 마주 세우고 좋아하는 선물을 창고에 넣는다.
        /// </summary>
        public void TestCompanions(string id)
        {
            if (Profile == null) return;
            int max = Dollcov.Core.Progress.CompanionLogic.TrustSteps[Dollcov.Core.Progress.CompanionLogic.MaxTrustLevel];
            foreach (var c in Dollcov.Core.Progress.CompanionDatabase.All)
            {
                var st = Dollcov.Core.Progress.CompanionLogic.StateOf(Profile, c.Id);
                st.Joined = true;
                st.Trust = max;
            }
            var mate = string.IsNullOrEmpty(id) ? null : Dollcov.Core.Progress.CompanionDatabase.Get(id);
            if (mate == null || m_Hideout == null) return;
            var gift = mate.LikedGifts.Count > 0 ? Dollcov.Core.Items.ItemDatabase.Create(mate.LikedGifts[0]) : null;
            if (gift != null) Profile.Stash.TryAdd(gift);
            m_Hideout.OpenCompanion(mate.Id);
        }

        /// <summary>
        /// 개발용 (화면 찍기 도구): "몸짓,번호". 걷는 은신처 1층에서 동료가 앉거나(sit) 시설을 만지거나(work) 복도로 나서게(out) 한다.
        /// 모든 동료를 합류시키고 시설을 3단계로 올리며, 1층 거실 둘에 소파와 침대, 소파와 의자를 놓아 동료에게 준다 (저장 파일도 바뀐다).
        /// </summary>
        public void TestLife(string spec)
        {
            if (Profile == null || m_Walk == null) return;
            var parts = (spec ?? "").Split(',');
            int index = 0;
            if (parts.Length > 1) int.TryParse(parts[1], out index);
            TestCompanions("");
            for (int i = 0; i < Profile.StationLevels.Length; i++) Profile.StationLevels[i] = Mathf.Max(Profile.StationLevels[i], 3);
            Profile.ApplyStashSize();
            var all = Dollcov.Core.Progress.CompanionDatabase.All;
            int n = 0;
            foreach (var r in Dollcov.Core.Progress.DwellingDatabase.Rooms)
            {
                if (r.Floor != Dollcov.Core.Progress.Floor.Ground || r.Kind != Dollcov.Core.Progress.RoomKind.Living || n >= all.Count) continue;
                Profile.RestoredRooms.Add(r.Id);
                Profile.RoomOwner[r.Id] = all[n++].Id;
                var g = Dollcov.Core.Progress.DwellingLogic.GridOf(Profile, r);
                g.Clear();
                foreach (var (id, x, y, rot) in new[] { ("deco_home_sofa", 0, 0, false), n == 1 ? ("deco_bar_cot", r.Width - 1, 1, true) : ("deco_lib_chair", 3, 0, false) })
                    g.TryPlace(new Dollcov.Core.Items.ItemInstance(Dollcov.Core.Items.ItemDatabase.Get(id)), x, y, rot);
            }
            m_Walk.TestLife(parts[0], index);
        }

        /// <summary>개발용 (화면 찍기 도구): "층,방,되찾음". 걷는 은신처의 그 층(0 1층, 1 지하, 2 2층, 3 3층, 4 옥상)에 서고, 되찾음이 1 이면 그 층의 방을 모두 되찾는다 (저장 파일도 바뀐다).</summary>
        public void TestFloor(string spec)
        {
            if (Profile == null || m_Walk == null) return;
            var parts = (spec ?? "").Split(',');
            int floor = 0, room = -1;
            int.TryParse(parts[0], out floor);
            if (parts.Length > 1) int.TryParse(parts[1], out room);
            var at = (Dollcov.Core.Progress.Floor)Mathf.Clamp(floor, 0, 4);
            if (parts.Length > 2 && parts[2] == "1")
                foreach (var r in Dollcov.Core.Progress.DwellingDatabase.Rooms) if (r.Floor == at) Profile.RestoredRooms.Add(r.Id);
            m_Walk.TestFloor(at, room);
        }

        /// <summary>개발용 (화면 찍기 도구): 거처가 그 등급이 되도록 방·시설·동료를 채운다 (배경 방 확인용, 저장 파일도 바뀐다. 오르기만 한다).</summary>
        public void TestDwelling(string grade)
        {
            if (Profile == null || !int.TryParse(grade, out int g)) return;
            g = Mathf.Clamp(g, 1, Dollcov.Core.Progress.DwellingLogic.MaxGrade);
            foreach (var r in Dollcov.Core.Progress.DwellingDatabase.Rooms)
                if (Dollcov.Core.Progress.DwellingLogic.RestoredCount(Profile) < Dollcov.Core.Progress.DwellingLogic.GradeRooms[g]) Profile.RestoredRooms.Add(r.Id);
            for (int lv = 1; lv <= 5; lv++)
                for (int i = 0; i < Profile.StationLevels.Length; i++)
                    if (Profile.StationLevels[i] < lv && Dollcov.Core.Progress.DwellingLogic.StationSum(Profile) < Dollcov.Core.Progress.DwellingLogic.GradeStations[g]) Profile.StationLevels[i] = lv;
            Profile.ApplyStashSize();
            foreach (var c in Dollcov.Core.Progress.CompanionDatabase.All)
                if (Dollcov.Core.Progress.CompanionLogic.JoinedCount(Profile) < Dollcov.Core.Progress.DwellingLogic.GradeCompanions[g]) Dollcov.Core.Progress.CompanionLogic.StateOf(Profile, c.Id).Joined = true;
        }

        public void TestToggle(string spec)
        {
            if (string.IsNullOrEmpty(spec)) return;
            foreach (var part in spec.Split(','))
            {
                var kv = part.Split('=');
                string name = kv[0].Trim();
                bool on = kv.Length > 1 && kv[1].Trim() == "1";
                if (name == "reset")
                {
                    foreach (var k in new System.Collections.Generic.List<string>(m_TestHidden.Keys)) TestHide(k, true);
                    foreach (var l in m_TestLights) if (l != null) l.enabled = true;
                    m_TestLights.Clear();
                    if (m_Sun != null) m_Sun.shadows = LightShadows.Soft;
                    if (m_Hud != null) m_Hud.enabled = true;
                    if (m_Hideout != null && m_Title == null) m_Hideout.HideUi = false;
                    foreach (var (l, sh) in m_TestShadowed) if (l != null) l.shadows = sh;
                    m_TestShadowed.Clear();
                    foreach (var (r, m) in m_TestCasters) if (r != null) r.shadowCastingMode = m;
                    m_TestCasters.Clear();
                    SceneLighting.ApplyQuality();
                    continue;
                }
                int.TryParse(kv.Length > 1 ? kv[1].Trim() : "", out int num);
                if (name == "cascades") { QualitySettings.shadowCascades = num; continue; }
                if (name == "sdist") { QualitySettings.shadowDistance = num; continue; }
                if (name == "sres") { if (m_Sun != null) m_Sun.shadowCustomResolution = num; continue; }
                if (name == "shard") { if (m_Sun != null) m_Sun.shadows = LightShadows.Hard; continue; }
                if (name == "casters")
                {
                    // 지역 바로 밑 물체마다 그림자를 드리우는 그물 수와 삼각형 수를 기록에 남긴다
                    var sum = new System.Collections.Generic.Dictionary<string, (int n, long tris)>();
                    void Count(string label, Transform t)
                    {
                        sum.TryGetValue(label, out var v);
                        foreach (var r in t.GetComponentsInChildren<Renderer>())
                        {
                            if (!r.enabled || r.shadowCastingMode == UnityEngine.Rendering.ShadowCastingMode.Off) continue;
                            Mesh m = r is SkinnedMeshRenderer sk ? sk.sharedMesh : r.GetComponent<MeshFilter>()?.sharedMesh;
                            if (m == null) continue;
                            v.n++;
                            for (int i = 0; i < m.subMeshCount; i++) v.tris += m.GetIndexCount(i) / 3;
                        }
                        sum[label] = v;
                    }
                    if (RaidWorld.Current != null) foreach (Transform c in RaidWorld.Current.transform) Count(c.name, c);
                    foreach (var a in Actor.All) if (a != null) Count("인형", a.transform);
                    var sb = new System.Text.StringBuilder("돌코프 그림자 드리우는 것:");
                    foreach (var kvp in sum) if (kvp.Value.n > 0) sb.Append($" {kvp.Key} {kvp.Value.n}개 {kvp.Value.tris / 1000}천,");
                    Debug.Log(sb.ToString());
                    continue;
                }
                if (name == "views")
                {
                    // 카메라 안에 드는 것을 겹마다: 그물 수, 그리기 횟수(깊이 먼저 포함), 삼각형 수, 그림자를 드리우는 그물 수
                    var cam = Camera.main;
                    if (cam == null || RaidWorld.Current == null) continue;
                    var planes = GeometryUtility.CalculateFrustumPlanes(cam);
                    var sum = new System.Collections.Generic.SortedDictionary<string, (int n, int draws, long tris, int casters)>();
                    void See(string label, Transform t)
                    {
                        sum.TryGetValue(label, out var v);
                        foreach (var r in t.GetComponentsInChildren<Renderer>())
                        {
                            if (!r.enabled || r.forceRenderingOff || !GeometryUtility.TestPlanesAABB(planes, r.bounds)) continue;
                            var m = r is SkinnedMeshRenderer sk ? sk.sharedMesh : r.GetComponent<MeshFilter>()?.sharedMesh;
                            if (m == null) continue;
                            if (r.shadowCastingMode != UnityEngine.Rendering.ShadowCastingMode.Off) v.casters++;
                            if (r.shadowCastingMode == UnityEngine.Rendering.ShadowCastingMode.ShadowsOnly) continue;
                            v.n++;
                            v.draws += r.sharedMaterials.Length;
                            for (int i = 0; i < m.subMeshCount; i++) v.tris += m.GetIndexCount(i) / 3;
                        }
                        if (v.n + v.casters > 0) sum[label] = v;
                    }
                    foreach (Transform c in RaidWorld.Current.transform) if (c.GetComponentInChildren<Actor>() == null) See(c.name, c);
                    foreach (var a in Actor.All) if (a != null) See("인형", a.transform);
                    var sb = new System.Text.StringBuilder("돌코프 화면에 드는 것 (그물/그리기/세모/그림자):");
                    foreach (var kvp in sum) sb.Append($" {kvp.Key} {kvp.Value.n}/{kvp.Value.draws}/{kvp.Value.tris}/{kvp.Value.casters},");
                    Debug.Log(sb.ToString());
                    continue;
                }
                if (name.StartsWith("cast:"))
                {
                    string target = name.Substring(5);
                    void Off(Transform t)
                    {
                        foreach (var r in t.GetComponentsInChildren<Renderer>())
                            if (r.shadowCastingMode == UnityEngine.Rendering.ShadowCastingMode.On)
                            {
                                m_TestCasters.Add((r, r.shadowCastingMode));
                                r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                            }
                    }
                    if (target == "actors") { foreach (var a in Actor.All) if (a != null) Off(a.transform); }
                    else if (RaidWorld.Current != null)
                        foreach (Transform c in RaidWorld.Current.transform) if (c.name == target) Off(c);
                    continue;
                }
                switch (name)
                {
                    case "shadow": if (m_Sun != null) m_Sun.shadows = on ? LightShadows.Soft : LightShadows.None; break;
                    case "aa": if (on) SceneLighting.ApplyQuality(); else QualitySettings.antiAliasing = 0; break;
                    case "hud":
                        if (m_Hud != null) m_Hud.enabled = on;
                        if (m_Hideout != null) m_Hideout.HideUi = !on;
                        break;
                    case "pointshadow":
                        if (on) { foreach (var (l, sh) in m_TestShadowed) if (l != null) l.shadows = sh; m_TestShadowed.Clear(); }
                        else foreach (var l in FindObjectsByType<Light>(FindObjectsSortMode.None))
                                if (l != m_Sun && l.shadows != LightShadows.None) { m_TestShadowed.Add((l, l.shadows)); l.shadows = LightShadows.None; }
                        break;
                    case "lights":
                        if (on) { foreach (var l in m_TestLights) if (l != null) l.enabled = true; m_TestLights.Clear(); }
                        else foreach (var l in FindObjectsByType<Light>(FindObjectsSortMode.None))
                                if (l != m_Sun && l.enabled) { l.enabled = false; m_TestLights.Add(l); }
                        break;
                    default: TestHide(name, on); break;
                }
            }
        }

        void TestHide(string name, bool show)
        {
            if (show)
            {
                if (m_TestHidden.TryGetValue(name, out var list)) foreach (var r in list) if (r != null) r.enabled = true;
                m_TestHidden.Remove(name);
                return;
            }
            if (m_TestHidden.ContainsKey(name)) return;
            var hide = new System.Collections.Generic.List<Renderer>();
            void Add(Transform t) { if (t != null) foreach (var r in t.GetComponentsInChildren<Renderer>()) if (r.enabled) { r.enabled = false; hide.Add(r); } }
            var world = RaidWorld.Current != null ? RaidWorld.Current.transform : null;
            if (name == "props" && world != null) { foreach (Transform c in world) if (c.name == "소품" || c.name == "나무") Add(c); }
            else if (name == "actors") foreach (var a in Actor.All) if (a != null) Add(a.transform);
            else if (name == "fx") { var fx = GameObject.Find("효과"); if (fx != null) Add(fx.transform); }
            else if (name == "world") Add(world);
            else if (name == "room" && m_HideoutRoot != null)
            {
                foreach (Transform c in m_HideoutRoot.transform) if (c.name != "미리보기") Add(c);
            }
            else if (name == "doll" && m_HideoutRoot != null) Add(m_HideoutRoot.transform.Find("미리보기"));
            m_TestHidden[name] = hide;
        }

        bool TestGround(string at, out Vector3 point)
        {
            point = default;
            if (RaidWorld.Current == null || m_Cam == null || string.IsNullOrEmpty(at)) return false;
            var parts = at.Split(',');
            if (parts.Length < 2) return false;
            var inv = System.Globalization.CultureInfo.InvariantCulture;
            if (!float.TryParse(parts[0], System.Globalization.NumberStyles.Float, inv, out float fx)) return false;
            if (!float.TryParse(parts[1], System.Globalization.NumberStyles.Float, inv, out float fy)) return false;
            var ray = m_Cam.ScreenPointToRay(new Vector3(fx * Screen.width, (1f - fy) * Screen.height, 0f));
            if (!Physics.Raycast(ray, out var hit, 300f, Layers.ShotMask, QueryTriggerInteraction.Ignore)) return false;
            point = hit.point;
            return true;
        }

        /// <summary>은신처·시작 화면 조명 (출격 조명은 <see cref="SceneLighting.Raid"/>).</summary>
        void SetHideoutLighting() => SceneLighting.Hideout(m_Sun, m_Cam);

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
            Sfx.StopWorld();
            Notice.Clear();
            Time.timeScale = 1f;

            SetHideoutLighting();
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
            // 가구·조명·소품이 있는 방 (그리기 호출은 겉면 종류 수만큼)
            HideoutRoom.Build(m_HideoutRoot.transform, () => Profile);
            SfxAmbience.AttachHideout(m_HideoutRoot, Dollcov.Core.Progress.Floor.Ground, Profile.WorldHour);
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
            m_TopDown.WholeWalls = true;
            m_Walk = new GameObject("걸어 다니는 은신처").AddComponent<HideoutWalk>();
            m_Walk.Begin(this, m_TopDown);
            m_Walk.gameObject.AddComponent<DepthFirst>();
        }

        /// <summary>걷기를 마치고 은신처 화면으로 돌아간다. then 으로 화면의 탭을 고를 수 있다.</summary>
        public void ExitWalk(System.Action<HideoutScreen> then = null)
        {
            if (m_Walk == null) return;
            EndWalk();
            SetHideoutLighting();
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

            SceneLighting.Raid(map, m_Sun, m_Cam, Profile.WorldHour);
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
            }
            m_Cam.fieldOfView = 50f;
            m_TopDown = m_Cam.gameObject.AddComponent<TopDownCamera>();

            int seed = Random.Range(int.MinValue, int.MaxValue);
            Sfx.StopWorld();
            Sfx.Play2D(Sfx.Deploy);
            m_Loading = gameObject.AddComponent<RaidLoading>();
            m_Loading.MapName = map.Name;
            StartCoroutine(BuildRaid(seed, map, asOperator));
        }

        RaidLoading m_Loading;

        /// <summary>준비 화면을 보이며 지도를 나눠 짓고, 다 되면 판을 시작한다.</summary>
        System.Collections.IEnumerator BuildRaid(int seed, MapDefinition map, bool asOperator)
        {
            // 짓는 동안에는 시간을 멈추고 반쯤 지은 지도를 그리지 않는다
            Time.timeScale = 0f;
            int mask = m_Cam.cullingMask;
            m_Cam.cullingMask = 0;
            yield return null; // 준비 화면부터 보인다

            var world = RaidWorld.Begin(seed, map, Profile.WorldHour);
            m_Loading.World = world;
            using (var steps = world.Construct(Profile, m_TopDown).GetEnumerator())
            {
                var watch = System.Diagnostics.Stopwatch.StartNew();
                while (true)
                {
                    bool more;
                    try { more = steps.MoveNext(); }
                    catch (System.Exception e)
                    {
                        // 짓다가 잘못되면 준비 화면에 갇히지 않게 은신처로 돌려보낸다
                        Debug.LogException(e);
                        m_World = world;
                        m_Cam.cullingMask = mask;
                        CloseLoading();
                        if (m_Held != null) { OperatorRun.Cancel(Profile, m_Held); m_Held = null; SaveSystem.Save(Profile); }
                        EnterHideout(null);
                        Notice.Show("지역에 들어가지 못했습니다. 다시 출격해 주세요", UiStyle.Bad, 6f);
                        yield break;
                    }
                    if (!more) break;
                    m_Loading.Progress = Mathf.Max(m_Loading.Progress, steps.Current);
                    // 한 장면에 이만큼씩 짓는다
                    if (!world.Waiting && watch.ElapsedMilliseconds < 80) continue;
                    yield return null;
                    watch.Restart();
                }
            }

            // 첫 장면은 그물과 재질을 처음 그려 느리므로 준비 화면 뒤에서 미리 그린다
            m_Loading.Progress = 1f;
            m_Cam.cullingMask = mask;
            yield return null;
            yield return null;
            CloseLoading();
            Time.timeScale = 1f;

            m_World = world;
            if (m_World.IsNight) m_World.Player.SetFlashlight(true);
            m_World.Ended += OnRaidEnded;
            m_Hud = gameObject.AddComponent<RaidHud>();
            m_Hud.World = m_World;
            m_Hud.Profile = Profile;
            if (!asOperator)
            {
                // 지원품은 지역에 들어간 다음에 준다 (짓다가 실패해 돌아가면 받은 것이 남아 다시 나갈 때 또 받았다)
                HideoutLogic.GiveRaidSupplies(Profile);
                var helpers = CompanionLogic.GiveSupport(Profile);
                m_World.RecountGear();
                if (helpers.Count > 0) Notice.Show("동료 출격 지원: " + string.Join(", ", helpers), UiStyle.Good, 5f);
            }
            if (asOperator) Notice.Show("임시 대원 출격 — 죽어도 내 장비는 안전합니다", UiStyle.Good, 6f);
            Notice.Show(map.Name + " — 녹색 깃발 탈출 지점으로 살아서 돌아오세요", UiStyle.Accent, 5f);
        }

        void CloseLoading()
        {
            Destroy(m_Loading);
            m_Loading = null;
        }

        void OnRaidEnded(RaidOutcome o)
        {
            if (m_World != null) Profile.WorldHour = DayClock.AfterRaid(m_World.Hour);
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
                FirstSteps.Finish(Profile, FirstStep.Extract);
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
                    (o.InsuranceTotal, o.InsuranceBack) = RaidLoss.LoseGear(Profile, new System.Random(), Traders);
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

        /// <summary>설정의 '길잡이 처음부터 다시'. 출격 중에는 판이 끝날 때 함께 저장된다 (도중에 저장하면 그때의 장비가 적힌다).</summary>
        public void RestartGuide()
        {
            FirstSteps.Restart(Profile);
            GameSettings.SetShowGuide(true);
            if (m_World == null && m_Loading == null) SaveNow();
        }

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
