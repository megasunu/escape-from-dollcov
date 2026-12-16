using System;
using System.Collections.Generic;
using System.Text;

namespace Dollcov.Core.Appearance
{
    /// <summary>
    /// 의상 자리 10개. 의상은 겉모습만 정하고 방어·성능 수치가 전혀 없다 (성능은 방어구 Items.ArmorStats 가 맡는다).
    /// 방어구를 입어도 캐릭터의 겉모습은 의상이 정한다. 저장 파일은 자리 이름표(Ids)로 기억하므로 순서를 바꿔도 된다.
    /// </summary>
    public enum OutfitSlot
    {
        Head,
        Ear,
        Neck,
        Top,
        Bottom,
        Underwear,
        Arms,
        Hands,
        Legs,
        Feet,
    }

    public static class OutfitSlots
    {
        public const int Count = 10;

        /// <summary>저장·모드용 자리 이름표. 바꾸지 않는다.</summary>
        public static readonly string[] Ids = { "head", "ear", "neck", "top", "bottom", "underwear", "arms", "hands", "legs", "feet" };

        /// <summary>화면에 쓰는 자리 이름.</summary>
        public static readonly string[] Names = { "머리", "귀", "목", "상의", "하의", "속옷", "팔", "손", "다리", "발" };

        public static string Name(OutfitSlot s) => Names[(int)s];
        public static string Id(OutfitSlot s) => Ids[(int)s];

        public static bool TryParse(string id, out OutfitSlot slot)
        {
            slot = OutfitSlot.Head;
            if (id == null) return false;
            string x = id.Trim();
            for (int i = 0; i < Count; i++)
                if (string.Equals(Ids[i], x, StringComparison.OrdinalIgnoreCase) || Names[i] == x) { slot = (OutfitSlot)i; return true; }
            return Enum.TryParse(x, true, out slot) && (int)slot >= 0 && (int)slot < Count;
        }
    }

    /// <summary>
    /// 의상 한 벌 중 한 조각 (예: 세일러 상의). 목록은 Data/Appearance/BaseOutfits 에 있다.
    /// 생김새는 Systems/Actors/DollVisual 이 Style 이름표를 보고 만든다 (모드는 있는 생김새에 이름·색만 바꿔 더할 수 있다).
    /// </summary>
    public sealed class OutfitPiece
    {
        public string Id;
        public string Name;
        public OutfitSlot Slot;
        /// <summary>생김새 이름표 (DollVisual 이 안다).</summary>
        public string Style;
        /// <summary>
        /// 색 0xRRGGBB. -1 이면 인형의 색 구성을 따른다: 상의·팔은 옷 색, 하의는 옷 색을 짙게, 다리는 다리 색, 발은 신발 색,
        /// 머리·귀는 머리카락 색 (고양이 귀).
        /// </summary>
        public int Rgb = -1;
    }

    /// <summary>의상 조각 등록부.</summary>
    public static class OutfitDatabase
    {
        static readonly List<OutfitPiece> s_All = new List<OutfitPiece>();

        /// <summary>목록이 바뀔 때마다 오른다.</summary>
        public static int Version { get; private set; }

        public static IReadOnlyList<OutfitPiece> All => s_All;

        public static OutfitPiece Get(string id)
        {
            if (string.IsNullOrEmpty(id)) return null;
            foreach (var p in s_All) if (p.Id == id) return p;
            return null;
        }

        /// <summary>그 자리에 입을 수 있는 조각들 (등록 순서).</summary>
        public static List<OutfitPiece> InSlot(OutfitSlot slot)
        {
            var list = new List<OutfitPiece>();
            foreach (var p in s_All) if (p.Slot == slot) list.Add(p);
            return list;
        }

        public static void Register(OutfitPiece p)
        {
            if (p == null || string.IsNullOrEmpty(p.Id)) return;
            Registry.Put(s_All, p, x => x.Id);
            Version++;
        }

        public static bool Remove(string id)
        {
            var p = Get(id);
            if (p == null) return false;
            s_All.Remove(p);
            Version++;
            return true;
        }

        public static void Clear()
        {
            s_All.Clear();
            Version++;
        }
    }

    /// <summary>
    /// 입고 있는 의상 한 벌: 자리마다 조각 이름표 하나 (비면 그 자리는 아무것도 입지 않음).
    /// 글로 바꾸면 "top=top_sailor;bottom=bottom_pleated;…" 이다.
    /// </summary>
    public sealed class Outfit
    {
        readonly string[] m_Pieces = new string[OutfitSlots.Count];

        /// <summary>입은 조각이 바뀔 때마다 오른다 (화면이 매 프레임 글을 만들지 않고 바뀜을 알아챈다).</summary>
        public int Revision { get; private set; }

        /// <summary>자리의 조각 이름표 (없으면 null).</summary>
        public string Get(OutfitSlot s) => m_Pieces[(int)s];

        /// <summary>자리의 조각 (없거나 등록되지 않은 조각이면 null).</summary>
        public OutfitPiece Piece(OutfitSlot s) => OutfitDatabase.Get(m_Pieces[(int)s]);

        public bool Has(OutfitSlot s) => Piece(s) != null;

        /// <summary>자리에 조각을 입힌다. null·빈 글이면 벗는다. 다른 자리의 조각이면 false.</summary>
        public bool Set(OutfitSlot s, string pieceId)
        {
            if (string.IsNullOrEmpty(pieceId)) pieceId = null;
            else
            {
                var p = OutfitDatabase.Get(pieceId);
                if (p != null && p.Slot != s) return false;
            }
            if (m_Pieces[(int)s] != pieceId) { m_Pieces[(int)s] = pieceId; Revision++; }
            return true;
        }

        public Outfit Clone()
        {
            var o = new Outfit();
            Array.Copy(m_Pieces, o.m_Pieces, m_Pieces.Length);
            return o;
        }

        public string ToText()
        {
            var sb = new StringBuilder();
            for (int i = 0; i < OutfitSlots.Count; i++)
            {
                if (string.IsNullOrEmpty(m_Pieces[i])) continue;
                if (sb.Length > 0) sb.Append(';');
                sb.Append(OutfitSlots.Ids[i]).Append('=').Append(m_Pieces[i]);
            }
            return sb.ToString();
        }

        /// <summary>글을 읽는다. 모르는 자리·다른 자리의 조각은 건너뛴다. 빈 글이면 아무것도 입지 않은 벌.</summary>
        public static Outfit Parse(string text)
        {
            var o = new Outfit();
            if (string.IsNullOrEmpty(text)) return o;
            foreach (var part in text.Split(';'))
            {
                int eq = part.IndexOf('=');
                if (eq <= 0) continue;
                if (!OutfitSlots.TryParse(part.Substring(0, eq), out var slot)) continue;
                o.Set(slot, part.Substring(eq + 1).Trim());
            }
            return o;
        }

        /// <summary>
        /// 기본 의상 한 벌: 세일러 상의(긴 소매), 가슴 리본, 주름치마, 기본 속옷, 스타킹, 구두.
        /// (의상 체계 전에 모든 인형이 입던 임시 의상을 자리별로 나눈 것)
        /// </summary>
        public static Outfit Default()
        {
            var o = new Outfit();
            o.m_Pieces[(int)OutfitSlot.Neck] = "neck_ribbon";
            o.m_Pieces[(int)OutfitSlot.Top] = "top_sailor";
            o.m_Pieces[(int)OutfitSlot.Bottom] = "bottom_pleated";
            o.m_Pieces[(int)OutfitSlot.Underwear] = "under_basic";
            o.m_Pieces[(int)OutfitSlot.Arms] = "arms_long";
            o.m_Pieces[(int)OutfitSlot.Legs] = "legs_stockings";
            o.m_Pieces[(int)OutfitSlot.Feet] = "feet_loafers";
            return o;
        }

        /// <summary>예전 장식 번호 (0 없음, 1 큰 리본, 2 고양이 귀, 3 안경, 4 꽃 머리핀).</summary>
        public static readonly string[] LegacyAccessory = { null, "head_ribbon", "head_cat", "head_glasses", "ear_flower" };

        /// <summary>예전 저장의 장식 번호를 기본 의상 위에 옮긴다.</summary>
        public static Outfit FromLegacy(int accessory)
        {
            var o = Default();
            int a = Math.Abs(accessory) % LegacyAccessory.Length;
            string id = LegacyAccessory[a];
            if (id != null) o.m_Pieces[(int)(a == 4 ? OutfitSlot.Ear : OutfitSlot.Head)] = id;
            return o;
        }

        public override bool Equals(object obj) => obj is Outfit o && o.ToText() == ToText();
        public override int GetHashCode() => ToText().GetHashCode();
    }
}
