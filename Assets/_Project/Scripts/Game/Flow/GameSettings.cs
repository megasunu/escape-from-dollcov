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
            Apply();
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
            var r = new Rect(W / 2 - 300, H / 2 - 240, 600, 480);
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
            y += 60;
            GUI.Label(new Rect(r.x + 30, y, r.width - 60, 60), "<color=#aaa>조작키는 F1 도움말에서 볼 수 있습니다.</color>", UiStyle.Small);
            if (vol != GameSettings.MasterVolume || cam != GameSettings.CameraRotateSpeed || shake != GameSettings.ScreenShake
                || full != GameSettings.Fullscreen || dmg != GameSettings.ShowDamageNumbers)
                GameSettings.Set(vol, cam, shake, full, dmg);
            return !GUI.Button(new Rect(r.x + r.width / 2 - 120, r.yMax - 64, 240, 48), "닫기", UiStyle.BigButton);
        }
    }
}
