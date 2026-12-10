using System.Collections.Generic;
using UnityEngine;

namespace Dollcov.Game
{
    /// <summary>부분 모델이 여럿인 조각(두상 등)의 세부 구역 이름.</summary>
    public class AnatomyTag : MonoBehaviour
    {
        public string[] SubParts;
    }

    /// <summary>
    /// 세부 조각 목록: 꾸미기로 고르는 부위(BodyRegions)보다 더 잘게 나눈, 모델을 만드는 내부 단위.
    /// 플레이어는 고르지 않는다. 조각 이름은 만들어지는 물체 이름과 같다 (세부 조각 보기에서 색으로 구분).
    /// 문서: ETC/Docs/Design/character-parts.md 15장.
    /// </summary>
    public static class Anatomy
    {
        public struct Part
        {
            public string Name, Region, Note;
            public Part(string name, string region, string note = null) { Name = name; Region = region; Note = note; }
        }

        public static readonly Part[] All =
        {
            // 머리
            new Part("정수리", "두상"), new Part("이마", "두상"), new Part("관자놀이", "두상", "안으로 살짝 들어감"),
            new Part("눈가·콧등", "두상"), new Part("볼", "얼굴형", "볼살이 앞옆으로 도톰"), new Part("턱선", "얼굴형"),
            new Part("턱끝", "얼굴형", "앞으로 살짝 나옴"), new Part("뒤통수", "두상", "뒤로 둥글게"), new Part("턱 밑", "얼굴형"),
            new Part("귓바퀴", "귀"), new Part("귓불", "귀"), new Part("귓속", "귀"),
            new Part("코끝", "코"), new Part("콧등", "코"),
            // 몸통
            new Part("목", "목"), new Part("목덜미", "목"), new Part("쇄골", "어깨", "맨살일 때 보임"),
            new Part("가슴우리", "가슴"), new Part("가슴 굴곡", "가슴"), new Part("어깨뼈", "어깨", "등 위쪽 두 둔덕"),
            new Part("배", "허리"), new Part("골반", "골반"), new Part("엉덩이", "골반"),
            // 팔
            new Part("어깨세모근", "어깨"), new Part("위팔", "위팔"), new Part("팔꿈치", "위팔", "뒤쪽 뼈 둔덕"),
            new Part("아래팔", "아래팔"), new Part("손목뼈", "아래팔", "새끼손가락 쪽 둔덕"),
            new Part("손바닥", "손"), new Part("엄지두덩", "손"), new Part("손가락 관절", "손", "손가락마다 3마디 (엄지는 2마디)"),
            new Part("첫마디", "손"), new Part("가운뎃마디", "손"), new Part("끝마디", "손", "손톱이 붙음"),
            // 다리
            new Part("허벅지", "허벅지"), new Part("무릎뼈", "무릎", "앞쪽 둥근 뼈"), new Part("종아리 근육", "종아리", "뒤쪽 볼록"),
            new Part("정강이", "종아리"), new Part("복사뼈", "발", "발목 안팎 둔덕"),
            new Part("발뒤꿈치", "발"), new Part("발등", "발"), new Part("발가락", "발", "다섯 개"),
        };

        static readonly Dictionary<string, Color> s_Colors = new Dictionary<string, Color>();

        /// <summary>조각 이름마다 고정된 구분 색.</summary>
        public static Color DebugColor(string name)
        {
            if (s_Colors.TryGetValue(name, out var c)) return c;
            int h = 17;
            foreach (char ch in name) h = h * 31 + ch;
            float hue = ((h & 0x7fffffff) % 360) / 360f;
            c = Color.HSVToRGB(hue, 0.65f, 0.95f);
            s_Colors[name] = c;
            return c;
        }

        /// <summary>세부 조각 보기: 조각마다 다른 색으로 칠한다. off 면 원래 재질로 되돌린다.</summary>
        public static void Show(Transform root, bool on, Dictionary<Renderer, Material[]> saved)
        {
            if (root == null) return;
            if (!on)
            {
                foreach (var kv in saved) if (kv.Key != null) kv.Key.sharedMaterials = kv.Value;
                saved.Clear();
                return;
            }
            foreach (var r in root.GetComponentsInChildren<Renderer>(true))
            {
                if (!r.enabled || saved.ContainsKey(r)) continue;
                var mats = r.sharedMaterials;
                if (mats.Length == 0 || mats[0] == null || mats[0].shader == null) continue;
                string sh = mats[0].shader.name;
                if (sh == "Dollcov/Face" || sh.StartsWith("Sprites/")) continue; // 얼굴 그림과 빛 점은 그대로
                saved[r] = mats;
                var tag = r.GetComponent<AnatomyTag>();
                var next = new Material[mats.Length];
                for (int i = 0; i < mats.Length; i++)
                {
                    string n = tag != null && tag.SubParts != null && i < tag.SubParts.Length ? tag.SubParts[i] : r.gameObject.name;
                    next[i] = Mats.Toon(DebugColor(n), 0.0025f);
                }
                r.sharedMaterials = next;
            }
        }
    }
}
