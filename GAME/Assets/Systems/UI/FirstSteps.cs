using Dollcov.Core.Progress;
using UnityEngine;

namespace Dollcov.Game
{
    /// <summary>길잡이 한 줄의 글과 모양. 키 이름은 바꿔 둔 설정을 따른다.</summary>
    public static class FirstStepsLine
    {
        const float Height = 40f;

        /// <summary>"<b>F</b> 키". 키를 비워 두었으면 어디서 정하는지 알려 준다.</summary>
        static string Key(GameInput.Action a)
        {
            var k = GameInput.Key(a);
            if (k != KeyCode.None) return "<color=#fd6><b>" + GameInput.KeyName(k) + "</b></color> 키";
            return "설정에서 '" + GameInput.ActionNames[(int)a] + "' 키를 정한 뒤 그 키";
        }

        static string Hot(string s) => "<color=#fd6><b>" + s + "</b></color>";

        public static string PickMap(string map) => "처음에는 " + Hot(map) + "가 알맞습니다. 그 칸의 " + Hot("출격") + "을 누르세요";

        public static string Text(FirstStep s, FirstHeal heal = FirstHeal.None)
        {
            switch (s)
            {
                case FirstStep.Gear: return "오른쪽 창고의 총과 방어구를 " + Hot("Ctrl+클릭") + "해 몸에 갖추세요";
                case FirstStep.Deploy: return "준비가 끝났습니다. 오른쪽 위 " + Hot("출격") + "을 누르세요";
                case FirstStep.Move: return Hot("W A S D") + "로 움직이세요. 달리기는 " + Key(GameInput.Action.Sprint);
                case FirstStep.Aim: return "마우스로 겨누고, " + Hot("우클릭") + "을 누르고 있으면 정조준합니다";
                case FirstStep.Loot: return "상자를 찾아 다가가 " + Key(GameInput.Action.Interact) + "로 뒤지세요";
                case FirstStep.Map: return Key(GameInput.Action.Map) + "로 지도를 펴 탈출 지점을 확인하세요";
                case FirstStep.Extract: return "나갈 때는 오른쪽 위 목록의 " + Hot("탈출 지점") + "에서 " + RaidWorld.ExtractSeconds.ToString("0") + "초 머무르세요";
                case FirstStep.Shoot: return "적입니다! 마우스로 겨누고 " + Hot("좌클릭") + "으로 쏘세요";
                default:
                    return heal == FirstHeal.Bleed ? "피가 납니다. " + Key(GameInput.Action.UseBleed) + "로 지혈하세요"
                        : heal == FirstHeal.Splint ? "뼈가 부러졌습니다. " + Key(GameInput.Action.UseSplint) + "로 부목을 대세요"
                        : "다쳤습니다. " + Key(GameInput.Action.UseMedkit) + "로 구급상자를 쓰세요";
            }
        }

        static readonly GUIContent s_Content = new GUIContent();

        /// <summary>가운데 x, 위쪽 y 에 한 줄을 그린다. 너비가 모자라면 글자를 줄여 옆 판을 넘지 않는다. 마우스는 받지 않는다.</summary>
        public static void Draw(float centerX, float y, float maxWidth, string text, float alpha = 1f, bool done = false)
        {
            if (Event.current.type != EventType.Repaint) return;
            var st = UiStyle.Center;
            int keepSize = st.fontSize;
            bool keepWrap = st.wordWrap;
            st.wordWrap = false;
            s_Content.text = text;
            st.fontSize = 20;
            float w = st.CalcSize(s_Content).x;
            while (w > maxWidth - 40f && st.fontSize > 12) { st.fontSize--; w = st.CalcSize(s_Content).x; }
            var r = new Rect(centerX - w / 2f - 20f, y, w + 40f, Height);
            var edge = done ? UiStyle.Good : UiStyle.Accent;
            UiStyle.Fill(r, new Color(0.05f, 0.055f, 0.07f, 0.84f * alpha));
            UiStyle.Fill(new Rect(r.x, r.y, 3f, r.height), new Color(edge.r, edge.g, edge.b, alpha));
            var keep = GUI.color;
            GUI.color = new Color(done ? 0.6f : 1f, 1f, done ? 0.65f : 1f, alpha);
            GUI.Label(r, s_Content, st);
            GUI.color = keep;
            st.fontSize = keepSize;
            st.wordWrap = keepWrap;
        }

        /// <summary>누를 단추 둘레에 천천히 밝아졌다 어두워지는 테.</summary>
        public static void Ring(Rect r)
        {
            float a = 0.55f + 0.45f * Mathf.Sin(Time.unscaledTime * 4f);
            UiStyle.Frame(new Rect(r.x - 4f, r.y - 4f, r.width + 8f, r.height + 8f), new Color(1f, 0.85f, 0.4f, a), 3f);
        }
    }

    /// <summary>출격 중 길잡이: 한 일을 알아보고, 지금 필요한 한 줄을 아래 가운데에 보인다.</summary>
    public partial class RaidHud
    {
        const float SeeEnemyWithin = 35f, ExitNear = 45f, TimeShortSeconds = 300f;
        const float DoneShowSeconds = 1f;

        FirstStepsGuide m_Guide = new FirstStepsGuide();
        FirstStep? m_GuideStep;
        FirstHeal m_GuideHeal;
        FirstStepsView m_GuideView;
        string m_GuideText;
        float m_GuideLook, m_GuideWalked, m_GuideAimed, m_GuideDoneAt = -10f;
        Vector3 m_GuidePos;
        bool m_GuidePosSet;
        int m_GuideShots, m_GuideTreats, m_GuideWas;

        static bool GuideOn => GameSettings.ShowGuide;

        void UpdateGuide()
        {
            // 일시 정지의 설정에서 처음부터 다시 보기를 눌렀으면 이 판에서 한 일도 잊고 새로 센다
            if ((m_GuideWas & ~Profile.FirstStepsDone) != 0)
            {
                m_Guide = new FirstStepsGuide();
                m_GuideWalked = m_GuideAimed = 0f;
                m_GuideShots = Player.ShotsFired;
                m_GuideTreats = Player.TreatmentsDone;
                m_GuideStep = null;
                m_GuideText = null;
            }
            m_GuideWas = Profile.FirstStepsDone;
            if (Profile.FirstStepsDone == FirstSteps.All || !GuideOn) { m_GuideStep = null; m_GuideText = null; return; }

            // 한 일 알아보기: 길잡이가 그 줄을 보이기 전에 해도 마친 것으로 친다
            var pos = Player.transform.position;
            if (m_GuidePosSet && !Player.InputBlocked && GameInput.Move.sqrMagnitude > 0.01f)
                m_GuideWalked += Mathf.Min(1f, Vector3.Distance(pos, m_GuidePos));
            m_GuidePos = pos;
            m_GuidePosSet = true;
            if (Player.IsAiming) m_GuideAimed += Time.deltaTime;
            if (m_GuideWalked > 4f) Done(FirstStep.Move);
            if (m_GuideAimed > 0.6f) Done(FirstStep.Aim);
            if (GameInput.MapShown) Done(FirstStep.Map);
            if (Player.ShotsFired != m_GuideShots) { m_GuideShots = Player.ShotsFired; Done(FirstStep.Shoot); }
            if (Player.TreatmentsDone != m_GuideTreats) { m_GuideTreats = Player.TreatmentsDone; Done(FirstStep.Heal); }

            // 둘레 살피기는 가끔만
            bool look = Time.time >= m_GuideLook;
            if (look)
            {
                m_GuideLook = Time.time + 0.3f;
                m_GuideView.EnemySeen = !FirstSteps.Has(Profile.FirstStepsDone, FirstStep.Shoot) && SeesEnemy();
                m_GuideView.NearExit = false;
                foreach (var e in World.Extractions)
                    if (e.Active && (e.transform.position - pos).sqrMagnitude < ExitNear * ExitNear) m_GuideView.NearExit = true;
                m_GuideHeal = FirstSteps.HealNeed(Player.Health, Profile.Loadout.FindCarried);
            }
            m_GuideView.CanHeal = m_GuideHeal != FirstHeal.None && Player.UsingItem == null;
            m_GuideView.HasGun = Player.CurrentGun != null;
            m_GuideView.TimeShort = World.TimeLeft < TimeShortSeconds;
            // 가방·지도를 펴거나 탈출을 세는 동안, 치료하는 동안에는 물러난다
            m_GuideView.Hidden = m_InventoryOpen || m_MapOpen || m_Reading != null || Player.IsDead || World.ExtractingAt != null || Player.UsingItem != null;

            var was = m_GuideStep;
            m_GuideStep = m_Guide.Tick(Profile.FirstStepsDone, m_GuideView, Time.deltaTime);
            // 글은 단계가 바뀌거나 둘레를 살필 때만 새로 짓는다 (장면마다 지으면 버리는 글이 쌓인다)
            if (m_GuideStep.HasValue) { if (look || m_GuideStep != was || m_GuideText == null) m_GuideText = FirstStepsLine.Text(m_GuideStep.Value, m_GuideHeal); }
            else if (was.HasValue && FirstSteps.Has(Profile.FirstStepsDone, was.Value)) m_GuideDoneAt = Time.time;
        }

        void Done(FirstStep s) => FirstSteps.Finish(Profile, s);

        bool SeesEnemy()
        {
            var cam = Player.Cam != null ? Player.Cam.Camera : null;
            if (cam == null) return false;
            foreach (var e in World.Enemies)
            {
                if (e == null || e.IsDead) continue;
                if ((e.transform.position - Player.transform.position).sqrMagnitude > SeeEnemyWithin * SeeEnemyWithin) continue;
                var p = cam.WorldToViewportPoint(e.ChestPosition);
                if (p.z <= 0f || p.x < 0f || p.x > 1f || p.y < 0f || p.y > 1f) continue;
                if (Ballistics.ClearLine(Player.EyePosition, e.ChestPosition)) return true;
            }
            return false;
        }

        /// <summary>아래 가운데: 왼쪽 상태판과 오른쪽 무기판 사이, 알림 글과 투척물 고르기 창보다 아래, 달리기 막대보다 위.</summary>
        void DrawGuide(float W, float H)
        {
            if (!GuideOn || m_Paused || m_MapOpen || m_GuideText == null) return;
            float since = Time.time - m_GuideDoneAt;
            bool done = !m_GuideStep.HasValue;
            if (done && since > DoneShowSeconds) return;
            FirstStepsLine.Draw(W / 2f, H - 118f, W - 2f * 480f, m_GuideText, done ? 1f - since / DoneShowSeconds : 1f, done);
        }
    }
}
