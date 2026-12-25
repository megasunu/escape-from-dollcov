using UnityEngine;

namespace Dollcov.Game
{
    /// <summary>출격 준비 화면: 지도를 짓는 동안 지역 이름과 진행 막대, 도움말을 보인다.</summary>
    public class RaidLoading : MonoBehaviour
    {
        public string MapName;
        public RaidWorld World;
        /// <summary>진행 정도 (0~1).</summary>
        public float Progress;

        static readonly string[] s_Tips =
        {
            "총소리는 적을 부릅니다. 앉거나 천천히 걸으면 덜 들킵니다",
            "밤에는 적의 눈이 어두워지지만 손전등 불빛은 멀리서도 보입니다",
            "노란 깃발은 조건부 탈출구입니다. 지도에서 조건을 확인하세요",
            "귀한 물건에는 보험을 들어 두면 잃어도 돌아올 때가 있습니다",
            "출격하는 동안에도 시간이 흐릅니다. 해가 언제 지는지 살피세요",
        };

        string m_Tip;

        void Awake() => m_Tip = s_Tips[Random.Range(0, s_Tips.Length)];

        void OnGUI()
        {
            UiStyle.Begin();
            float W = UiStyle.Width, H = UiStyle.Height;
            UiStyle.Fill(new Rect(0, 0, W, H), new Color(0.05f, 0.05f, 0.065f, 1f));
            float w = Mathf.Min(620f, W - 80f), x = (W - w) * 0.5f, y = H * 0.5f - 60f;
            UiStyle.ShadowLabel(new Rect(0, y - 40f, W, 44f), MapName, UiStyle.CenterLarge, Color.white);
            UiStyle.Bar(new Rect(x, y + 24f, w, 10f), Progress, UiStyle.Accent, UiStyle.PanelLight);
            UiStyle.ShadowLabel(new Rect(0, y + 44f, W, 28f), World != null ? World.BuildStep : "", UiStyle.Center, UiStyle.Muted);
            UiStyle.ShadowLabel(new Rect(0, H - 110f, W, 28f), m_Tip, UiStyle.Center, UiStyle.Muted);
        }
    }
}
