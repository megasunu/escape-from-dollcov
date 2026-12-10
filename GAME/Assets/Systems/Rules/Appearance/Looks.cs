using System.Collections.Generic;

namespace Dollcov.Core.Appearance
{
    public enum LookSlot
    {
        Hair,
        Eyes,
        Outfit,
        /// <summary>피부색</summary>
        Skin,
        /// <summary>입술색</summary>
        Lips,
        /// <summary>흰자색</summary>
        Sclera,
        /// <summary>매니큐어 색</summary>
        Nail,
    }

    /// <summary>외형 꾸미기에서 고를 수 있는 색 하나.</summary>
    public sealed class ColorOption
    {
        public string Id;
        public string Name;
        /// <summary>0xRRGGBB</summary>
        public int Rgb;
    }

    /// <summary>
    /// 외형 색 목록 등록부. 목록은 Data/Appearance 에 있다.
    /// 저장 파일은 순서 번호를 기억하므로, 모드는 지우기보다 뒤에 더하는 쪽이 안전하다.
    /// </summary>
    public static class LookDatabase
    {
        static readonly Dictionary<LookSlot, List<ColorOption>> s_Colors = new Dictionary<LookSlot, List<ColorOption>>();

        /// <summary>목록이 바뀔 때마다 오른다. 화면 쪽 임시 저장을 새로 만들 때 쓴다.</summary>
        public static int Version { get; private set; }

        public static IReadOnlyList<ColorOption> Colors(LookSlot slot)
        {
            if (!s_Colors.TryGetValue(slot, out var list)) s_Colors[slot] = list = new List<ColorOption>();
            return list;
        }

        public static ColorOption Get(LookSlot slot, string id)
        {
            foreach (var c in Colors(slot)) if (c.Id == id) return c;
            return null;
        }

        public static void Register(LookSlot slot, ColorOption c)
        {
            Colors(slot);
            Registry.Put(s_Colors[slot], c, x => x.Id);
            Version++;
        }

        public static void Clear()
        {
            s_Colors.Clear();
            Version++;
        }
    }
}
