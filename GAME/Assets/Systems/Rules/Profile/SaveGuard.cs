using System;
using System.Collections.Generic;

namespace Dollcov.Core.Profile
{
    /// <summary>
    /// 저장 파일 지키기: 끝까지 쓰이지 않은(잘린) 글, 빈 파일, 읽을 수 없는 글을 걸러 내고
    /// 여러 후보(본 파일 → 쓰다 만 임시 파일 → 예비본) 가운데 처음으로 온전히 읽히는 것을 고른다.
    /// 글을 물건으로 바꾸는 일(JSON 읽기)은 엔진 쪽이 parse 로 넘겨준다.
    /// </summary>
    public static class SaveGuard
    {
        /// <summary>
        /// 글이 끝까지 쓰인 JSON 객체처럼 보이는가: '{' 로 시작해 '}' 로 끝나고, 따옴표 밖의 괄호 짝이 맞으며 따옴표가 닫혔다.
        /// (쓰다가 꺼져 뒤가 잘린 파일은 대개 여기서 걸린다. 잘린 글을 읽으면 앞부분만 채워진 프로필이 되어 물건을 잃는다.)
        /// </summary>
        public static bool LooksComplete(string text)
        {
            if (string.IsNullOrEmpty(text)) return false;
            int a = 0, b = text.Length - 1;
            while (a <= b && char.IsWhiteSpace(text[a])) a++;
            while (b >= a && char.IsWhiteSpace(text[b])) b--;
            if (a >= b || text[a] != '{' || text[b] != '}') return false;
            int depth = 0;
            bool inStr = false, esc = false;
            for (int i = a; i <= b; i++)
            {
                char c = text[i];
                if (c == '\0') return false; // 덜 쓰인 파일은 빈 바이트로 채워져 있기도 하다
                if (inStr)
                {
                    if (esc) esc = false;
                    else if (c == '\\') esc = true;
                    else if (c == '"') inStr = false;
                    continue;
                }
                if (c == '"') inStr = true;
                else if (c == '{' || c == '[') depth++;
                else if (c == '}' || c == ']')
                {
                    depth--;
                    if (depth < 0) return false;
                    if (depth == 0 && i != b) return false; // 맨 바깥 객체가 끝난 뒤에 글이 더 있다
                }
            }
            return depth == 0 && !inStr;
        }

        /// <summary>
        /// 글 하나를 프로필로 읽는다. 잘렸거나 읽을 수 없으면 null 과 까닭(problem)을 돌려준다. 예외는 밖으로 내보내지 않는다.
        /// </summary>
        public static PlayerProfile TryRead(string text, Func<string, ProfileSave> parse, out string problem)
        {
            problem = null;
            if (string.IsNullOrEmpty(text) || text.Trim().Length == 0) { problem = "빈 파일"; return null; }
            if (!LooksComplete(text)) { problem = "끝까지 쓰이지 않은 파일"; return null; }
            try
            {
                var save = parse(text);
                if (save == null) { problem = "읽을 수 없는 파일"; return null; }
                return ProfileSerializer.FromSave(save);
            }
            catch (Exception ex)
            {
                problem = "읽는 중 오류: " + ex.Message;
                return null;
            }
        }

        /// <summary>
        /// 후보 글을 순서대로 읽어 처음으로 온전한 프로필을 돌려준다. used 는 쓴 후보의 번호 (모두 실패하면 -1),
        /// problems 에는 건너뛴 후보마다 "번호: 까닭" 을 적는다 (null 이면 적지 않음). 없는 후보는 null 로 넘긴다.
        /// </summary>
        public static PlayerProfile LoadFirst(IList<string> candidates, Func<string, ProfileSave> parse, out int used, List<string> problems = null)
        {
            used = -1;
            if (candidates == null) return null;
            for (int i = 0; i < candidates.Count; i++)
            {
                if (candidates[i] == null) continue; // 파일 없음
                var p = TryRead(candidates[i], parse, out string why);
                if (p != null) { used = i; return p; }
                problems?.Add(i + ": " + why);
            }
            return null;
        }
    }
}
