namespace Dollcov.Game
{
    /// <summary>
    /// 값이 같으면 지난번에 만든 글을 그대로 쓴다. OnGUI 는 한 프레임에 여러 번 불리므로
    /// 매번 글을 합치면(숫자 → 글, 색 꼬리표 붙이기) 쓰레기가 쌓여 가끔 멈칫한다.
    /// 쓰는 법: <c>string t = c.Same(key) ? c.Text : c.Set(만든 글);</c>
    /// </summary>
    public sealed class TextCache
    {
        long m_Key = long.MinValue;
        object m_Ref;
        string m_Text;

        /// <summary>지난번과 같은 열쇠(와 같은 물체)인가. 다르면 새 열쇠를 기억하고 false (그다음 Set 으로 글을 넣는다).</summary>
        public bool Same(long key, object with = null)
        {
            if (m_Text != null && key == m_Key && ReferenceEquals(with, m_Ref)) return true;
            m_Key = key;
            m_Ref = with;
            m_Text = null;
            return false;
        }

        public string Set(string text) => m_Text = text ?? "";

        public string Text => m_Text;
    }

    /// <summary>자주 쓰는 작은 수의 글 (0~2047 은 미리 만들어 둔 것을 돌려준다).</summary>
    public static class UiText
    {
        static readonly string[] s_Nums = new string[2048];

        public static string Num(int n)
        {
            if (n < 0 || n >= s_Nums.Length) return n.ToString();
            return s_Nums[n] ??= n.ToString();
        }
    }
}
