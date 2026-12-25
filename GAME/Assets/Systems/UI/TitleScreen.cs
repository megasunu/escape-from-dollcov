using UnityEngine;

namespace Dollcov.Game
{
    /// <summary>제목 화면.</summary>
    public class TitleScreen : MonoBehaviour
    {
        public GameFlow Flow;
        bool m_Settings;
        float m_T;

        void Update()
        {
            m_T += Time.unscaledDeltaTime;
            if (m_Settings && GameInput.Pause) m_Settings = SettingsWindow.Back();
        }

        static GUIStyle s_Title, s_Sub;

        void OnGUI()
        {
            UiStyle.Begin();
            float W = UiStyle.Width, H = UiStyle.Height;
            // 왼쪽 판: 오른쪽 끝을 부드럽게 흐려 캐릭터 쪽으로 자연스럽게 이어지게 한다
            const float PW = 720;
            UiStyle.Fill(new Rect(0, 0, PW, H), new Color(0.03f, 0.03f, 0.04f, 0.84f));
            UiStyle.FadeRight(new Rect(PW, 0, 140, H), new Color(0.03f, 0.03f, 0.04f, 0.84f));
            UiStyle.Fill(new Rect(PW - 1, 0, 2, H), new Color(UiStyle.Accent.r, UiStyle.Accent.g, UiStyle.Accent.b, 0.35f));

            if (s_Title == null || s_Title.font != UiStyle.Title.font)
            {
                s_Title = new GUIStyle(UiStyle.Title) { fontSize = 84 };
                s_Sub = new GUIStyle(UiStyle.Large) { fontSize = 22 };
            }
            // 제목 덩어리와 단추 덩어리를 화면 높이에 맞춰 가운데쯤 둔다
            float x = 88;
            // 단추 자리는 화면 높이와 상관없이 고정 (화면 찍기 도구가 같은 자리를 누른다)
            const float top = 130f;
            float y = top;
            UiStyle.Fill(new Rect(x, y, 56, 4), UiStyle.Accent);
            y += 20;
            UiStyle.ShadowLabel(new Rect(x - 4, y, 620, 104), "돌코프 탈출", s_Title, Color.white);
            y += 108;
            UiStyle.ShadowLabel(new Rect(x, y, 600, 32), "E S C A P E   F R O M   D O L L C O V", s_Sub, UiStyle.Accent);
            y += 46;
            GUI.Label(new Rect(x, y, 540, 56), "<color=#c8c9d0>폭주한 인형들의 도시에서 물자를 챙겨 살아 나오세요.</color>", UiStyle.Label);
            y += 96;

            // 단추: 같은 너비로 세로로 쌓는다
            const float BW = 440;
            if (Sfx.Button(new Rect(x, y, BW, 68), "은신처로", UiStyle.BigButton)) { Sfx.Play2D(Sfx.UiClick); Flow.EnterHideoutFromTitle(); }
            y += 68 + 8;
            var p = Flow != null ? Flow.Profile : null;
            if (p != null)
                GUI.Label(new Rect(x + 2, y, BW, 24),
                    $"<color=#8a8c99><size=15>{p.Name} · {p.Level}등급 · 출격 {p.Stats.Raids}번 · <color=#c8b560>{UiStyle.Money(p.Money)}</color></size></color>", UiStyle.Small);
            // 저장 파일을 예비본에서 되살렸거나 새로 시작했으면 알린다
            if (SaveSystem.LoadNote != null)
                GUI.Label(new Rect(x + 2, y + 20, PW - x - 60, 24), "<color=#f0b060><size=14>" + SaveSystem.LoadNote + "</size></color>", UiStyle.Small);
            y += 44;
            if (Sfx.Button(new Rect(x, y, BW, 52), "설정", UiStyle.Button)) { Sfx.Play2D(Sfx.UiClick); m_Settings = true; }
            y += 62;
            if (!WebBridge.IsBrowser && Sfx.Button(new Rect(x, y, BW, 52), "끝내기", UiStyle.Button))
            {
#if UNITY_EDITOR
                UnityEditor.EditorApplication.isPlaying = false;
#else
                Application.Quit();
#endif
            }

            // 아래 안내: 가는 줄 위에 기본 조작과 판 정보
            float fy = H - 112;
            UiStyle.Fill(new Rect(x, fy, PW - x - 60, 1), new Color(1f, 1f, 1f, 0.1f));
            GUI.Label(new Rect(x, fy + 12, PW - x - 60, 24),
                "<color=#9a9ca8><b>WASD</b> 이동 · <b>마우스</b> 조준·사격 · <b>Tab</b> 가방 · <b>" + GameInput.KeyName(GameInput.Key(GameInput.Action.Interact)) + "</b> 줍기 · <b>F1</b> 조작법</color>", UiStyle.Small);
            if (ModLoader.Mods.Count > 0)
            {
                string mods = $"<color=#9c9>모드 {ModLoader.Mods.Count}개 적용</color>";
                if (ModLoader.ErrorCount > 0) mods += $"  <color=#f96>(문제 {ModLoader.ErrorCount}줄 — 기록 창 확인)</color>";
                GUI.Label(new Rect(x, fy + 40, PW - x - 60, 24), mods, UiStyle.Small);
            }
            else GUI.Label(new Rect(x, fy + 40, PW - x - 60, 24), "<color=#666870>시제품 · 협동 모드 준비 중</color>", UiStyle.Small);

            if (m_Settings) m_Settings = SettingsWindow.Draw(W, H);
        }
    }
}
