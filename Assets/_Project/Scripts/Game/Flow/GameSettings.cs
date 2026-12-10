using UnityEngine;

namespace Dollcov.Game
{
    /// <summary>사용자 설정. 이 컴퓨터에 따로 저장된다.</summary>
    public static class GameSettings
    {
        public static float MasterVolume { get; private set; } = 0.8f;
        public static float CameraRotateSpeed { get; private set; } = 1f;
        public static float ScreenShake { get; private set; } = 1f;
        public static bool Fullscreen { get; private set; } = true;
        public static bool ShowDamageNumbers { get; private set; } = true;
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
            switch (Graphics)
            {
                case 0:
                    QualitySettings.shadows = ShadowQuality.Disable;
                    QualitySettings.antiAliasing = 0;
                    QualitySettings.pixelLightCount = 1;
                    break;
                case 1:
                    QualitySettings.shadows = ShadowQuality.HardOnly;
                    QualitySettings.shadowDistance = 60f;
                    QualitySettings.shadowResolution = ShadowResolution.Medium;
                    QualitySettings.antiAliasing = 2;
                    QualitySettings.pixelLightCount = 3;
                    break;
                default:
                    QualitySettings.shadows = ShadowQuality.All;
                    QualitySettings.shadowDistance = 90f;
                    QualitySettings.shadowResolution = ShadowResolution.High;
                    QualitySettings.antiAliasing = 4;
                    QualitySettings.pixelLightCount = 6;
                    break;
            }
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
            CameraRotateSpeed = PlayerPrefs.GetFloat("camrot", 1f);
            ScreenShake = PlayerPrefs.GetFloat("shake", 1f);
            Fullscreen = PlayerPrefs.GetInt("full", 1) == 1;
            ShowDamageNumbers = PlayerPrefs.GetInt("dmgnum", 1) == 1;
            Difficulty = Mathf.Clamp(PlayerPrefs.GetInt("diff", 1), 0, 2);
            Graphics = Mathf.Clamp(PlayerPrefs.GetInt("gfx", 1), 0, 2);
            VSync = PlayerPrefs.GetInt("vsync", 1) == 1;
            Apply();
            ApplyGraphics();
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
        /// <summary>닫기를 누르면 false.</summary>
        public static bool Draw(float W, float H)
        {
            UiStyle.Fill(new Rect(0, 0, W, H), new Color(0, 0, 0, 0.6f));
            var r = new Rect(W / 2 - 300, H / 2 - 320, 600, 640);
            UiStyle.PanelBox(r, "설정");
            float vol = GameSettings.MasterVolume, cam = GameSettings.CameraRotateSpeed, shake = GameSettings.ScreenShake;
            bool full = GameSettings.Fullscreen, dmg = GameSettings.ShowDamageNumbers;
            float y = r.y + 60;
            GUI.Label(new Rect(r.x + 30, y, 200, 28), $"소리 크기  {vol * 100:0}%", UiStyle.Label);
            vol = GUI.HorizontalSlider(new Rect(r.x + 260, y + 10, 300, 20), vol, 0f, 1f);
            y += 56;
            GUI.Label(new Rect(r.x + 30, y, 230, 28), $"카메라 회전 속도  {cam:0.0}", UiStyle.Label);
            cam = GUI.HorizontalSlider(new Rect(r.x + 260, y + 10, 300, 20), cam, 0.3f, 3f);
            y += 56;
            GUI.Label(new Rect(r.x + 30, y, 230, 28), $"화면 흔들림  {shake * 100:0}%", UiStyle.Label);
            shake = GUI.HorizontalSlider(new Rect(r.x + 260, y + 10, 300, 20), shake, 0f, 1f);
            y += 56;
            if (GUI.Button(new Rect(r.x + 30, y, 260, 40), full ? "전체 화면: 켬" : "전체 화면: 끔", UiStyle.Button)) full = !full;
            if (GUI.Button(new Rect(r.x + 300, y, 260, 40), dmg ? "피해 숫자: 켬" : "피해 숫자: 끔", UiStyle.Button)) dmg = !dmg;
            y += 56;
            GUI.Label(new Rect(r.x + 30, y + 6, 200, 28), "난이도", UiStyle.Label);
            for (int i = 0; i < 3; i++)
            {
                var b = new Rect(r.x + 160 + i * 135, y, 125, 40);
                if (GUI.Button(b, GameSettings.DifficultyNames[i], UiStyle.Button)) GameSettings.SetDifficulty(i);
                if (GameSettings.Difficulty == i) UiStyle.Frame(b, UiStyle.Accent, 2);
            }
            y += 56;
            GUI.Label(new Rect(r.x + 30, y + 6, 200, 28), "화면 품질", UiStyle.Label);
            for (int i = 0; i < 3; i++)
            {
                var b = new Rect(r.x + 160 + i * 135, y, 125, 40);
                if (GUI.Button(b, GameSettings.GraphicsNames[i], UiStyle.Button)) GameSettings.SetGraphics(i, GameSettings.VSync);
                if (GameSettings.Graphics == i) UiStyle.Frame(b, UiStyle.Accent, 2);
            }
            y += 56;
            if (GUI.Button(new Rect(r.x + 30, y, 260, 40), GameSettings.VSync ? "수직 동기화: 켬" : "수직 동기화: 끔", UiStyle.Button))
                GameSettings.SetGraphics(GameSettings.Graphics, !GameSettings.VSync);
            y += 54;
            GUI.Label(new Rect(r.x + 30, y, r.width - 60, 40), "<color=#aaa>난이도는 다음 출격부터 적용됩니다. 조작키는 F1 도움말에서 볼 수 있습니다.</color>", UiStyle.Small);
            if (vol != GameSettings.MasterVolume || cam != GameSettings.CameraRotateSpeed || shake != GameSettings.ScreenShake
                || full != GameSettings.Fullscreen || dmg != GameSettings.ShowDamageNumbers)
                GameSettings.Set(vol, cam, shake, full, dmg);
            return !GUI.Button(new Rect(r.x + r.width / 2 - 120, r.yMax - 64, 240, 48), "닫기", UiStyle.BigButton);
        }
    }
}
