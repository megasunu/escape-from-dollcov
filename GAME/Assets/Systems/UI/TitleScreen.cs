using UnityEngine;

namespace Dollcov.Game
{
    /// <summary>제목 화면.</summary>
    public class TitleScreen : MonoBehaviour
    {
        public GameFlow Flow;
        bool m_Settings;
        float m_T;

        void Update() => m_T += Time.unscaledDeltaTime;

        void OnGUI()
        {
            UiStyle.Begin();
            float W = UiStyle.Width, H = UiStyle.Height;
            UiStyle.Fill(new Rect(0, 0, 760, H), new Color(0.03f, 0.03f, 0.04f, 0.82f));
            UiStyle.Fill(new Rect(759, 0, 2, H), UiStyle.Accent);

            var title = new GUIStyle(UiStyle.Title) { fontSize = 76 };
            UiStyle.ShadowLabel(new Rect(80, 150, 700, 100), "돌코프 탈출", title, Color.white);
            UiStyle.ShadowLabel(new Rect(84, 250, 700, 40), "ESCAPE FROM DOLLCOV", UiStyle.Large, UiStyle.Accent);
            GUI.Label(new Rect(84, 300, 620, 60), "폭주한 인형들의 도시에서 물자를 챙겨 살아 나오세요.", UiStyle.Label);

            float y = 420;
            if (GUI.Button(new Rect(80, y, 420, 64), "은신처로", UiStyle.BigButton)) { Sfx.Play2D(Sfx.UiClick); Flow.EnterHideoutFromTitle(); }
            y += 84;
            if (GUI.Button(new Rect(80, y, 420, 52), "설정", UiStyle.Button)) m_Settings = true;
            y += 70;
            if (!WebBridge.IsBrowser && GUI.Button(new Rect(80, y, 420, 52), "끝내기", UiStyle.Button))
            {
#if UNITY_EDITOR
                UnityEditor.EditorApplication.isPlaying = false;
#else
                Application.Quit();
#endif
            }
            GUI.Label(new Rect(84, H - 60, 620, 30), "<color=#777>시제품 · 협동 모드 준비 중</color>", UiStyle.Small);
            if (ModLoader.Mods.Count > 0)
            {
                string mods = $"<color=#9c9>모드 {ModLoader.Mods.Count}개 적용</color>";
                if (ModLoader.ErrorCount > 0) mods += $"  <color=#f96>(문제 {ModLoader.ErrorCount}줄 — 기록 창 확인)</color>";
                GUI.Label(new Rect(84, H - 90, 620, 30), mods, UiStyle.Small);
            }

            if (m_Settings) m_Settings = SettingsWindow.Draw(W, H);
        }
    }
}
