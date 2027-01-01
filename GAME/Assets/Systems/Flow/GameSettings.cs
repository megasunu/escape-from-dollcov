using UnityEngine;

namespace Dollcov.Game
{
    /// <summary>사용자 설정. 이 컴퓨터에 따로 저장된다.</summary>
    public static class GameSettings
    {
        public static float MasterVolume { get; private set; } = 0.8f;
        /// <summary>총소리·발소리 같은 효과음 크기.</summary>
        public static float EffectsVolume { get; private set; } = 1f;
        /// <summary>바람·새 같은 환경음 크기.</summary>
        public static float AmbienceVolume { get; private set; } = 0.8f;
        /// <summary>단추·물건 옮기기 같은 화면 소리 크기.</summary>
        public static float UiVolume { get; private set; } = 0.8f;

        public static void SetVolumes(float effects, float ambience, float ui)
        {
            EffectsVolume = Mathf.Clamp01(effects);
            AmbienceVolume = Mathf.Clamp01(ambience);
            UiVolume = Mathf.Clamp01(ui);
            PlayerPrefs.SetFloat("vol_fx", EffectsVolume);
            PlayerPrefs.SetFloat("vol_amb", AmbienceVolume);
            PlayerPrefs.SetFloat("vol_ui", UiVolume);
            PlayerPrefs.Save();
        }
        public static float CameraRotateSpeed { get; private set; } = 1f;
        public static float ScreenShake { get; private set; } = 1f;
        /// <summary>1인칭 정조준의 마우스 감도 (배율이 높으면 그만큼 저절로 느려진다).</summary>
        public static float AimSensitivity { get; private set; } = 1f;
        /// <summary>조준 방향으로 카메라를 미는 정도 (0 = 끔).</summary>
        public static float AimLookAhead { get; private set; } = 1f;
        public static bool Fullscreen { get; private set; } = true;
        public static bool ShowDamageNumbers { get; private set; } = true;
        /// <summary>처음 하는 사람을 위한 한 줄 길잡이를 보일지.</summary>
        public static bool ShowGuide { get; private set; } = true;

        public static void SetShowGuide(bool on)
        {
            ShowGuide = on;
            PlayerPrefs.SetInt("guide", on ? 1 : 0);
            PlayerPrefs.Save();
        }

        /// <summary>0 쉬움, 1 보통, 2 어려움</summary>
        public static int Difficulty { get; private set; } = 1;
        /// <summary>화면 품질 0 낮음, 1 보통, 2 높음.</summary>
        public static int Graphics { get; private set; } = 1;
        public static readonly string[] GraphicsNames = { "낮음", "보통", "높음" };
        public static bool VSync { get; private set; } = true;

        public static void SetGraphics(int g, bool vsync)
        {
            Graphics = Mathf.Clamp(g, 0, 2);
            VSync = vsync;
            PlayerPrefs.SetInt("gfx", Graphics);
            PlayerPrefs.SetInt("vsync", VSync ? 1 : 0);
            PlayerPrefs.Save();
            ApplyGraphics();
        }

        static void ApplyGraphics()
        {
            QualitySettings.vSyncCount = VSync ? 1 : 0;
            Application.targetFrameRate = VSync ? -1 : 144;
            // 그림자·다중 표본·광원 수는 조명 정리 쪽에서 장면 사정과 함께 정한다
            SceneLighting.ApplyQuality();
        }

        public static readonly string[] DifficultyNames = { "쉬움", "보통", "어려움" };
        /// <summary>적이 주는 피해 배율</summary>
        public static float EnemyDamageMul => Difficulty == 0 ? 0.6f : Difficulty == 2 ? 1.3f : 1f;
        /// <summary>적이 반응하는 데 걸리는 시간 배율</summary>
        public static float EnemyReactionMul => Difficulty == 0 ? 1.5f : Difficulty == 2 ? 0.75f : 1f;
        /// <summary>적 조준 오차 배율</summary>
        public static float EnemyAimErrorMul => Difficulty == 0 ? 1.35f : Difficulty == 2 ? 0.8f : 1f;

        public static void SetDifficulty(int d)
        {
            Difficulty = Mathf.Clamp(d, 0, 2);
            PlayerPrefs.SetInt("diff", Difficulty);
            PlayerPrefs.Save();
        }

        static bool s_Loaded;

        public static void Load()
        {
            if (s_Loaded) return;
            s_Loaded = true;
            MasterVolume = PlayerPrefs.GetFloat("vol", 0.8f);
            EffectsVolume = Mathf.Clamp01(PlayerPrefs.GetFloat("vol_fx", 1f));
            AmbienceVolume = Mathf.Clamp01(PlayerPrefs.GetFloat("vol_amb", 0.8f));
            UiVolume = Mathf.Clamp01(PlayerPrefs.GetFloat("vol_ui", 0.8f));
            CameraRotateSpeed = PlayerPrefs.GetFloat("camrot", 1f);
            ScreenShake = PlayerPrefs.GetFloat("shake", 1f);
            AimLookAhead = PlayerPrefs.GetFloat("lookahead", 1f);
            AimSensitivity = Mathf.Clamp(PlayerPrefs.GetFloat("aimsens", 1f), 0.2f, 3f);
            Fullscreen = PlayerPrefs.GetInt("full", 1) == 1;
            ShowDamageNumbers = PlayerPrefs.GetInt("dmgnum", 1) == 1;
            ShowGuide = PlayerPrefs.GetInt("guide", 1) == 1;
            Difficulty = Mathf.Clamp(PlayerPrefs.GetInt("diff", 1), 0, 2);
            Graphics = Mathf.Clamp(PlayerPrefs.GetInt("gfx", 1), 0, 2);
            VSync = PlayerPrefs.GetInt("vsync", 1) == 1;
            Apply();
            ApplyGraphics();
        }

        public static void SetAimSensitivity(float v)
        {
            AimSensitivity = Mathf.Clamp(v, 0.2f, 3f);
            PlayerPrefs.SetFloat("aimsens", AimSensitivity);
            PlayerPrefs.Save();
        }

        public static void SetLookAhead(float v)
        {
            AimLookAhead = Mathf.Clamp01(v);
            PlayerPrefs.SetFloat("lookahead", AimLookAhead);
            PlayerPrefs.Save();
        }

        public static void Set(float volume, float camRot, float shake, bool fullscreen, bool damageNumbers)
        {
            MasterVolume = Mathf.Clamp01(volume);
            CameraRotateSpeed = Mathf.Clamp(camRot, 0.3f, 3f);
            ScreenShake = Mathf.Clamp01(shake);
            Fullscreen = fullscreen;
            ShowDamageNumbers = damageNumbers;
            PlayerPrefs.SetFloat("vol", MasterVolume);
            PlayerPrefs.SetFloat("camrot", CameraRotateSpeed);
            PlayerPrefs.SetFloat("shake", ScreenShake);
            PlayerPrefs.SetInt("full", Fullscreen ? 1 : 0);
            PlayerPrefs.SetInt("dmgnum", ShowDamageNumbers ? 1 : 0);
            PlayerPrefs.Save();
            Apply();
        }

        static void Apply()
        {
            AudioListener.volume = MasterVolume;
            if (!Application.isEditor && Screen.fullScreen != Fullscreen)
                Screen.fullScreenMode = Fullscreen ? FullScreenMode.FullScreenWindow : FullScreenMode.Windowed;
        }
    }

    /// <summary>설정 창 (제목 화면과 일시 정지에서 함께 쓴다).</summary>
    public static class SettingsWindow
    {
        static bool s_KeysOpen;
        static int s_Waiting = -1;
        /// <summary>키 바꾸기를 Esc 로 그만둔 장면 번호 (같은 Esc 가 창까지 닫지 않게).</summary>
        static int s_CancelFrame = -1;
        static Vector2 s_KeyScroll;

        static void DrawKeys(float W, float H)
        {
            var r = new Rect(W / 2 - 380, H / 2 - 400, 760, 800);
            UiStyle.PanelBox(r, "조작키 바꾸기");
            var e = Event.current;
            if (s_Waiting >= 0 && e.type == EventType.KeyDown && e.keyCode != KeyCode.None)
            {
                if (e.keyCode != KeyCode.Escape && e.keyCode != KeyCode.F1 && e.keyCode != KeyCode.F9 && e.keyCode != KeyCode.F10)
                    GameInput.Rebind((GameInput.Action)s_Waiting, e.keyCode);
                s_Waiting = -1;
                s_CancelFrame = Time.frameCount;
                e.Use();
            }
            var names = GameInput.ActionNames;
            var view = new Rect(r.x + 20, r.y + 50, r.width - 40, r.height - 130);
            var content = new Rect(0, 0, view.width - 20, names.Length * 30);
            s_KeyScroll = GUI.BeginScrollView(view, s_KeyScroll, content);
            for (int i = 0; i < names.Length; i++)
            {
                var row = new Rect(0, i * 30, content.width, 28);
                if (i % 2 == 0) UiStyle.Fill(row, new Color(1, 1, 1, 0.04f));
                GUI.Label(new Rect(row.x + 10, row.y + 2, 420, 26), names[i], UiStyle.Small);
                string label = s_Waiting == i ? "<color=#fd6>키를 누르세요…</color>" : GameInput.KeyName(GameInput.Key((GameInput.Action)i));
                if (Sfx.Button(new Rect(row.xMax - 220, row.y + 1, 210, 26), label, UiStyle.Button)) s_Waiting = i;
            }
            GUI.EndScrollView();
            GUI.Label(new Rect(r.x + 20, r.yMax - 72, 400, 26), "<color=#aaa>이미 쓰던 키를 고르면 서로 맞바뀝니다. Esc는 취소.</color>", UiStyle.Tiny);
            if (Sfx.Button(new Rect(r.x + 20, r.yMax - 46, 200, 36), "기본값으로", UiStyle.Button)) { GameInput.ResetBindings(); s_Waiting = -1; }
            if (Sfx.Button(new Rect(r.xMax - 220, r.yMax - 46, 200, 36), "돌아가기", UiStyle.Button)) { s_KeysOpen = false; s_Waiting = -1; }
        }

        /// <summary>Esc: 키 바꾸기 → 설정 → 닫힘 순서로 한 겹 물러난다. 창이 아직 떠 있으면 true.</summary>
        public static bool Back()
        {
            if (s_Waiting >= 0 || s_CancelFrame == Time.frameCount) return true; // 키 바꾸기를 그만두는 Esc
            if (!s_KeysOpen) return false;
            s_KeysOpen = false;
            return true;
        }

        /// <summary>닫기를 누르면 false.</summary>
        public static bool Draw(float W, float H)
        {
            UiStyle.Fill(new Rect(0, 0, W, H), new Color(0, 0, 0, 0.6f));
            if (s_KeysOpen) { DrawKeys(W, H); return true; }
            var r = new Rect(W / 2 - 300, H / 2 - 408, 600, 816);
            UiStyle.PanelBox(r, "설정");
            float vol = GameSettings.MasterVolume, cam = GameSettings.CameraRotateSpeed, shake = GameSettings.ScreenShake;
            bool full = GameSettings.Fullscreen, dmg = GameSettings.ShowDamageNumbers;
            float y = r.y + 60;
            GUI.Label(new Rect(r.x + 30, y, 230, 28), $"전체 소리  {vol * 100:0}%", UiStyle.Label);
            vol = GUI.HorizontalSlider(new Rect(r.x + 260, y + 10, 300, 20), vol, 0f, 1f);
            y += 44;
            // 효과음·환경음·화면 소리를 한 줄에 셋
            float fx = GameSettings.EffectsVolume, amb = GameSettings.AmbienceVolume, ui = GameSettings.UiVolume;
            GUI.Label(new Rect(r.x + 30, y, 175, 24), $"효과음  {fx * 100:0}%", UiStyle.Small);
            GUI.Label(new Rect(r.x + 215, y, 175, 24), $"환경음  {amb * 100:0}%", UiStyle.Small);
            GUI.Label(new Rect(r.x + 400, y, 175, 24), $"화면 소리  {ui * 100:0}%", UiStyle.Small);
            fx = GUI.HorizontalSlider(new Rect(r.x + 30, y + 30, 165, 20), fx, 0f, 1f);
            amb = GUI.HorizontalSlider(new Rect(r.x + 215, y + 30, 165, 20), amb, 0f, 1f);
            ui = GUI.HorizontalSlider(new Rect(r.x + 400, y + 30, 165, 20), ui, 0f, 1f);
            if (fx != GameSettings.EffectsVolume || amb != GameSettings.AmbienceVolume || ui != GameSettings.UiVolume)
                GameSettings.SetVolumes(fx, amb, ui);
            y += 68;
            GUI.Label(new Rect(r.x + 30, y, 230, 28), $"카메라 회전 속도  {cam:0.0}", UiStyle.Label);
            cam = GUI.HorizontalSlider(new Rect(r.x + 260, y + 10, 300, 20), cam, 0.3f, 3f);
            y += 56;
            GUI.Label(new Rect(r.x + 30, y, 230, 28), $"화면 흔들림  {shake * 100:0}%", UiStyle.Label);
            shake = GUI.HorizontalSlider(new Rect(r.x + 260, y + 10, 300, 20), shake, 0f, 1f);
            y += 56;
            float ahead = GameSettings.AimLookAhead;
            GUI.Label(new Rect(r.x + 30, y, 230, 28), $"조준 방향 시야  {ahead * 100:0}%", UiStyle.Label);
            ahead = GUI.HorizontalSlider(new Rect(r.x + 260, y + 10, 300, 20), ahead, 0f, 1f);
            if (ahead != GameSettings.AimLookAhead) GameSettings.SetLookAhead(ahead);
            y += 48;
            float sens = GameSettings.AimSensitivity;
            GUI.Label(new Rect(r.x + 30, y, 230, 28), $"정조준 감도  {sens:0.0}", UiStyle.Label);
            sens = GUI.HorizontalSlider(new Rect(r.x + 260, y + 10, 300, 20), sens, 0.2f, 3f);
            if (sens != GameSettings.AimSensitivity) GameSettings.SetAimSensitivity(sens);
            y += 56;
            if (Sfx.Button(new Rect(r.x + 30, y, 260, 40), full ? "전체 화면: 켬" : "전체 화면: 끔", UiStyle.Button)) full = !full;
            if (Sfx.Button(new Rect(r.x + 300, y, 260, 40), dmg ? "피해 숫자: 켬" : "피해 숫자: 끔", UiStyle.Button)) dmg = !dmg;
            y += 56;
            GUI.Label(new Rect(r.x + 30, y + 6, 200, 28), "난이도", UiStyle.Label);
            for (int i = 0; i < 3; i++)
            {
                var b = new Rect(r.x + 160 + i * 135, y, 125, 40);
                if (Sfx.Button(b, GameSettings.DifficultyNames[i], UiStyle.Button)) GameSettings.SetDifficulty(i);
                if (GameSettings.Difficulty == i) UiStyle.Frame(b, UiStyle.Accent, 2);
            }
            y += 56;
            GUI.Label(new Rect(r.x + 30, y + 6, 200, 28), "화면 품질", UiStyle.Label);
            for (int i = 0; i < 3; i++)
            {
                var b = new Rect(r.x + 160 + i * 135, y, 125, 40);
                if (Sfx.Button(b, GameSettings.GraphicsNames[i], UiStyle.Button)) GameSettings.SetGraphics(i, GameSettings.VSync);
                if (GameSettings.Graphics == i) UiStyle.Frame(b, UiStyle.Accent, 2);
            }
            y += 56;
            if (Sfx.Button(new Rect(r.x + 30, y, 260, 40), GameSettings.VSync ? "수직 동기화: 켬" : "수직 동기화: 끔", UiStyle.Button))
                GameSettings.SetGraphics(GameSettings.Graphics, !GameSettings.VSync);
            if (Sfx.Button(new Rect(r.x + 300, y, 260, 40), "조작키 바꾸기", UiStyle.Button)) s_KeysOpen = true;
            y += 54;
            if (Sfx.Button(new Rect(r.x + 30, y, 260, 40), GameSettings.ShowGuide ? "길잡이: 켬" : "길잡이: 끔", UiStyle.Button)) GameSettings.SetShowGuide(!GameSettings.ShowGuide);
            var flow = GameFlow.Instance;
            bool fresh = GameSettings.ShowGuide && flow != null && flow.Profile != null && flow.Profile.FirstStepsDone == 0;
            if (Sfx.Button(new Rect(r.x + 300, y, 260, 40), fresh ? "길잡이: 처음부터 나옵니다" : "길잡이 처음부터 다시", UiStyle.Button) && flow != null) flow.RestartGuide();
            y += 48;
            GUI.Label(new Rect(r.x + 30, y, r.width - 60, 40), "<color=#aaa>난이도는 다음 출격부터 적용됩니다. 조작키는 '조작키 바꾸기'에서 바꿀 수 있습니다.</color>", UiStyle.Small);
            if (vol != GameSettings.MasterVolume || cam != GameSettings.CameraRotateSpeed || shake != GameSettings.ScreenShake
                || full != GameSettings.Fullscreen || dmg != GameSettings.ShowDamageNumbers)
                GameSettings.Set(vol, cam, shake, full, dmg);
            return !Sfx.Button(new Rect(r.x + r.width / 2 - 120, r.yMax - 64, 240, 48), "닫기", UiStyle.BigButton);
        }
    }
}
