using System;
using System.Collections.Generic;

namespace Dollcov.Core.Progress
{
    /// <summary>
    /// 간판과 벽보에 쓰는 글자를 획으로 푼다. 글꼴 그림 없이 벽 그물에 바로 담으려고 쓴다 (한 글자에 네모 열 개 안팎).
    /// 글자 하나는 한 변이 1 인 네모 안에 들고, x 는 오른쪽, y 는 위쪽이다.
    /// </summary>
    public static class FacadeText
    {
        public readonly struct Stroke
        {
            public readonly float X0, Y0, X1, Y1;
            /// <summary>획의 굵기 (1 이 보통). 좁은 칸에 가로획이 여럿이면 가늘게 써야 뭉개지지 않는다.</summary>
            public readonly float Weight;
            public Stroke(float x0, float y0, float x1, float y1, float weight = 1f) { X0 = x0; Y0 = y0; X1 = x1; Y1 = y1; Weight = weight; }
        }

        const string Initials = "ㄱㄲㄴㄷㄸㄹㅁㅂㅃㅅㅆㅇㅈㅉㅊㅋㅌㅍㅎ";
        const string Vowels = "ㅏㅐㅑㅒㅓㅔㅕㅖㅗㅘㅙㅚㅛㅜㅝㅞㅟㅠㅡㅢㅣ";
        static readonly string[] s_Finals = { "", "ㄱ", "ㄲ", "ㄱㅅ", "ㄴ", "ㄴㅈ", "ㄴㅎ", "ㄷ", "ㄹ", "ㄹㄱ", "ㄹㅁ", "ㄹㅂ", "ㄹㅅ", "ㄹㅌ", "ㄹㅍ", "ㄹㅎ", "ㅁ", "ㅂ", "ㅂㅅ", "ㅅ", "ㅆ", "ㅇ", "ㅈ", "ㅊ", "ㅋ", "ㅌ", "ㅍ", "ㅎ" };

        // 획: 네 수가 한 줄 (x0 y0 x1 y1, 100 이 1)
        static readonly Dictionary<char, int[]> s_Jamo = new Dictionary<char, int[]>
        {
            ['ㄱ'] = new[] { 0, 100, 100, 100, 100, 100, 88, 0 },
            ['ㄴ'] = new[] { 0, 100, 0, 0, 0, 0, 100, 0 },
            ['ㄷ'] = new[] { 0, 100, 100, 100, 0, 100, 0, 0, 0, 0, 100, 0 },
            ['ㄹ'] = new[] { 0, 100, 100, 100, 100, 100, 100, 52, 0, 52, 100, 52, 0, 52, 0, 0, 0, 0, 100, 0 },
            ['ㅁ'] = new[] { 0, 100, 100, 100, 100, 100, 100, 0, 0, 0, 100, 0, 0, 100, 0, 0 },
            ['ㅂ'] = new[] { 0, 100, 0, 0, 100, 100, 100, 0, 0, 52, 100, 52, 0, 0, 100, 0 },
            ['ㅅ'] = new[] { 52, 100, 0, 0, 46, 62, 100, 0 },
            ['ㅇ'] = new[] { 50, 100, 7, 75, 7, 75, 7, 25, 7, 25, 50, 0, 50, 0, 93, 25, 93, 25, 93, 75, 93, 75, 50, 100 },
            ['ㅈ'] = new[] { 0, 100, 100, 100, 52, 100, 0, 0, 46, 62, 100, 0 },
            ['ㅊ'] = new[] { 30, 100, 70, 100, 0, 74, 100, 74, 52, 74, 0, 0, 46, 48, 100, 0 },
            ['ㅋ'] = new[] { 0, 100, 100, 100, 100, 100, 88, 0, 0, 54, 94, 54 },
            ['ㅌ'] = new[] { 0, 100, 100, 100, 0, 52, 100, 52, 0, 0, 100, 0, 0, 100, 0, 0 },
            ['ㅍ'] = new[] { 0, 100, 100, 100, 0, 0, 100, 0, 28, 100, 28, 0, 72, 100, 72, 0 },
            ['ㅎ'] = new[] { 30, 100, 70, 100, 0, 76, 100, 76, 50, 56, 14, 28, 14, 28, 50, 0, 50, 0, 86, 28, 86, 28, 50, 56 },
            ['ㅏ'] = new[] { 25, 100, 25, 0, 25, 50, 100, 50 },
            ['ㅑ'] = new[] { 25, 100, 25, 0, 25, 66, 100, 66, 25, 34, 100, 34 },
            ['ㅓ'] = new[] { 80, 100, 80, 0, 0, 50, 80, 50 },
            ['ㅕ'] = new[] { 80, 100, 80, 0, 0, 66, 80, 66, 0, 34, 80, 34 },
            ['ㅣ'] = new[] { 55, 100, 55, 0 },
            ['ㅐ'] = new[] { 10, 100, 10, 0, 95, 100, 95, 0, 10, 50, 95, 50 },
            ['ㅒ'] = new[] { 10, 100, 10, 0, 95, 100, 95, 0, 10, 64, 95, 64, 10, 36, 95, 36 },
            ['ㅔ'] = new[] { 48, 100, 48, 0, 100, 100, 100, 0, 0, 50, 48, 50 },
            ['ㅖ'] = new[] { 48, 100, 48, 0, 100, 100, 100, 0, 0, 64, 48, 64, 0, 36, 48, 36 },
            ['ㅗ'] = new[] { 0, 0, 100, 0, 50, 0, 50, 100 },
            ['ㅛ'] = new[] { 0, 0, 100, 0, 32, 0, 32, 100, 68, 0, 68, 100 },
            ['ㅜ'] = new[] { 0, 100, 100, 100, 50, 100, 50, 0 },
            ['ㅠ'] = new[] { 0, 100, 100, 100, 32, 100, 32, 0, 68, 100, 68, 0 },
            ['ㅡ'] = new[] { 0, 50, 100, 50 },
        };
        static readonly Dictionary<char, string> s_Pairs = new Dictionary<char, string>
        {
            ['ㄲ'] = "ㄱㄱ", ['ㄸ'] = "ㄷㄷ", ['ㅃ'] = "ㅂㅂ", ['ㅆ'] = "ㅅㅅ", ['ㅉ'] = "ㅈㅈ",
            ['ㅘ'] = "ㅗㅏ", ['ㅙ'] = "ㅗㅐ", ['ㅚ'] = "ㅗㅣ", ['ㅝ'] = "ㅜㅓ", ['ㅞ'] = "ㅜㅔ", ['ㅟ'] = "ㅜㅣ", ['ㅢ'] = "ㅡㅣ",
        };
        static readonly string[] s_Digits =
        {
            "TLRBlr", "Rr", "TRMlB", "TRMrB", "LMRr", "TLMrB", "TLlMrB", "TRr", "TLRMlrB", "TLRMrB",
        };

        public static bool Knows(char c) => c == ' ' || c >= '0' && c <= '9' || c >= 0xAC00 && c <= 0xD7A3;

        /// <summary>글자 하나의 획.</summary>
        public static List<Stroke> Of(char c)
        {
            if (s_Made.TryGetValue(c, out var l)) return l;
            l = new List<Stroke>();
            if (c >= '0' && c <= '9') Digit(l, s_Digits[c - '0']);
            else if (c >= 0xAC00 && c <= 0xD7A3) Syllable(l, c - 0xAC00);
            s_Made[c] = l;
            return l;
        }
        static readonly Dictionary<char, List<Stroke>> s_Made = new Dictionary<char, List<Stroke>>();

        static void Digit(List<Stroke> l, string on)
        {
            foreach (char k in on)
                l.Add(k == 'T' ? new Stroke(0.18f, 0.95f, 0.82f, 0.95f) : k == 'M' ? new Stroke(0.18f, 0.5f, 0.82f, 0.5f) : k == 'B' ? new Stroke(0.18f, 0.05f, 0.82f, 0.05f)
                    : k == 'L' ? new Stroke(0.18f, 0.95f, 0.18f, 0.5f) : k == 'R' ? new Stroke(0.82f, 0.95f, 0.82f, 0.5f) : k == 'l' ? new Stroke(0.18f, 0.5f, 0.18f, 0.05f) : new Stroke(0.82f, 0.5f, 0.82f, 0.05f));
        }

        static void Syllable(List<Stroke> l, int n)
        {
            char first = Initials[n / 588], vowel = Vowels[n % 588 / 28];
            string last = s_Finals[n % 28];
            bool closed = last.Length > 0;
            float low = closed ? 0.46f : 0.04f;
            string v = s_Pairs.TryGetValue(vowel, out var two) ? two : vowel.ToString();
            bool flat = "ㅗㅛㅜㅠㅡ".IndexOf(v[0]) >= 0;
            if (!flat)
            {
                Put(l, first, 0.04f, closed ? 0.53f : 0.16f, 0.56f, 0.96f);
                Put(l, v[0], 0.66f, low, 0.98f, 1f);
            }
            else if (v.Length == 1)
            {
                Put(l, first, 0.16f, closed ? 0.69f : 0.52f, 0.84f, 0.99f);
                Put(l, v[0], 0.02f, closed ? 0.45f : 0.1f, 0.98f, closed ? 0.58f : 0.38f);
            }
            else
            {
                Put(l, first, 0.06f, closed ? 0.7f : 0.52f, 0.58f, 0.96f);
                Put(l, v[0], 0.02f, closed ? 0.44f : 0.14f, 0.64f, closed ? 0.58f : 0.38f);
                Put(l, v[1], 0.72f, low, 1f, 1f);
            }
            for (int i = 0; i < last.Length; i++)
            {
                float w = 0.8f / last.Length, x = 0.12f + i * w;
                Put(l, last[i], x, 0.02f, x + w - (last.Length > 1 ? 0.08f : 0f), 0.34f);
            }
        }

        static void Put(List<Stroke> l, char j, float x0, float y0, float x1, float y1)
        {
            if (s_Pairs.TryGetValue(j, out var two))
            {
                float mid = (x0 + x1) * 0.5f;
                Put(l, two[0], x0, y0, mid - 0.04f, y1);
                Put(l, two[1], mid + 0.04f, y0, x1, y1);
                return;
            }
            var s = s_Jamo[j];
            bool dense = j == 'ㄹ' || j == 'ㅌ' || j == 'ㅎ' || j == 'ㅊ' || j == 'ㅂ';
            float weight = dense ? Math.Min(1f, (y1 - y0) / 0.52f) : Math.Min(1f, (y1 - y0) / 0.38f);
            if (weight < 0.58f) weight = "ㅏㅑㅓㅕㅗㅛㅜㅠㅡㅣㅐㅒㅔㅖ".IndexOf(j) >= 0 ? 0.8f : 0.58f;
            if ("ㅐㅒㅔㅖ".IndexOf(j) >= 0) weight = 0.7f;   // 세로획이 나란하다
            for (int i = 0; i < s.Length; i += 4)
                l.Add(new Stroke(x0 + (x1 - x0) * s[i] * 0.01f, y0 + (y1 - y0) * s[i + 1] * 0.01f, x0 + (x1 - x0) * s[i + 2] * 0.01f, y0 + (y1 - y0) * s[i + 3] * 0.01f, weight));
        }
    }
}
