using System.Collections.Generic;
using Dollcov.Core.Items;
using Dollcov.Core.Profile;

namespace Dollcov.Core.Progress
{
    /// <summary>은신처 화면 배경에 놓을 때의 가구 모양 갈래.</summary>
    public enum BackdropKind { Rug, Table, Bench, Sofa, Chair, Bed, Clock, Flag, Tools, Lamp, Shelf, Mannequin, Curtain, Stove, Wood, Pot, Arch, Cage, Globe, Other }

    /// <summary>배경 방에서 가구가 놓일 수 있는 자리.</summary>
    public enum BackdropSlot
    {
        /// <summary>인형 밑 깔개</summary>
        Rug,
        /// <summary>인형 뒤 오른쪽 바닥 등</summary>
        Lamp,
        Chair,
        Table,
        Shelf,
        /// <summary>창 양옆 커튼</summary>
        Curtain,
        Bench,
        Bed,
        /// <summary>인형과 작업대 사이 뒷벽: 은신처 탭의 두 판 사이로도 잘 보인다</summary>
        BesideDoll,
        /// <summary>바닥 등 옆 뒷벽</summary>
        BesideLamp,
        /// <summary>창 밑</summary>
        UnderWindow,
        /// <summary>작업대 앞 구석</summary>
        Corner,
    }

    /// <summary>자리 하나의 크기와 방향 (미터, 배경 방 좌표: 인형이 원점, 카메라는 +z 쪽, 화면 오른쪽이 -x).</summary>
    public sealed class BackdropPlace
    {
        public BackdropSlot Slot;
        public float X, Z, MaxW, MaxD, MaxH;
        /// <summary>앞이 바라보는 방향 (길이 1).</summary>
        public float FaceX, FaceZ = 1f;
        /// <summary>이 자리에만 어울리는 갈래. null 이면 자유 자리.</summary>
        public BackdropKind[] Only;
    }

    /// <summary>배경에 놓기로 한 가구 하나.</summary>
    public sealed class BackdropPiece
    {
        public BackdropPlace Place;
        public BackdropKind Kind;
        public ItemDefinition Item;
        /// <summary>보이는 너비(좌우)와 깊이(앞뒤).</summary>
        public float W, D;
    }

    /// <summary>거처 등급마다 다른 벽·바닥·창·빛. 색은 0xRRGGBB.</summary>
    public sealed class BackdropStyle
    {
        public int Floor, Wall, WallStripe, LowerWall, Trim, SideWall, Cloth, Rug, RugTrim;
        /// <summary>시멘트 바닥 (아니면 나무 마루).</summary>
        public bool BareFloor;
        /// <summary>벽 아래쪽 판자 벽널.</summary>
        public bool Panels;
        /// <summary>벽돌이 드러난 자리와 얼룩.</summary>
        public bool Damaged;
        /// <summary>옆벽을 칠했는지 (아니면 벽돌).</summary>
        public bool PaintedSides;
        public bool Curtains, StringLights, Armchair;
        /// <summary>금빛 띠와 벽널 테두리.</summary>
        public bool Gilded;
        /// <summary>창을 막은 판자 수.</summary>
        public int Boards;
        /// <summary>천장에서 내린 등 수.</summary>
        public int Pendants;
        /// <summary>창 너머 불 켜진 집 수.</summary>
        public int CityLights;
        /// <summary>바닥 등의 색, 밝기, 닿는 거리.</summary>
        public int LampColor;
        public float LampPower, LampRange;
    }

    /// <summary>배경 방 한 장의 설계.</summary>
    public sealed class BackdropPlan
    {
        public int Grade;
        public BackdropStyle Style;
        public readonly List<BackdropPiece> Pieces = new List<BackdropPiece>();
        /// <summary>그림이 같으면 같은 값. 달라졌을 때만 배경을 다시 짓는다.</summary>
        public string Key = "";

        public BackdropPiece At(BackdropSlot s)
        {
            foreach (var p in Pieces) if (p.Place.Slot == s) return p;
            return null;
        }
    }

    /// <summary>
    /// 은신처 화면 뒤 방에 무엇을 어디에 보일지 고르는 규칙.
    /// 되찾은 방에 놓인 가구를 처음 머문 방 → 생활·전시 방 → 작업 방 차례로, 같은 방 안에서는 아늑한 것부터 살피고,
    /// 전용 자리(깔개·등·의자 등)가 비었으면 그곳에, 아니면 잘 보이는 자유 자리부터 채운다. 같은 가구는 한 번만 보인다.
    /// </summary>
    public static class HideoutBackdrop
    {
        // 배경 방 크기 (HideoutRoom 이 그대로 쓴다)
        public const float Right = -2.9f, Left = 3.1f, Back = -2.3f, Front = 2.6f, Ceiling = 2.65f;
        /// <summary>카메라 자리.</summary>
        public const float CameraX = 0.15f, CameraZ = 3.4f;
        /// <summary>인형이 몸을 돌리며 차지하는 반지름.</summary>
        public const float DollRadius = 0.75f;

        static readonly BackdropPlace[] s_Places =
        {
            new BackdropPlace { Slot = BackdropSlot.Rug, X = 0.15f, Z = -0.15f, MaxW = 2.5f, MaxD = 1.8f, MaxH = 0.05f, Only = new[] { BackdropKind.Rug } },
            new BackdropPlace { Slot = BackdropSlot.Lamp, X = -1f, Z = -1.55f, MaxW = 0.4f, MaxD = 0.4f, MaxH = 1.7f, Only = new[] { BackdropKind.Lamp } },
            new BackdropPlace { Slot = BackdropSlot.Chair, X = -2.08f, Z = -0.75f, MaxW = 1.45f, MaxD = 0.85f, MaxH = 1.1f, FaceX = 0.788f, FaceZ = 0.616f, Only = new[] { BackdropKind.Sofa, BackdropKind.Chair } },
            new BackdropPlace { Slot = BackdropSlot.Table, X = -1.6f, Z = 0.2f, MaxW = 0.8f, MaxD = 0.65f, MaxH = 1.2f, Only = new[] { BackdropKind.Table } },
            new BackdropPlace { Slot = BackdropSlot.Shelf, X = -2.28f, Z = -2.05f, MaxW = 1f, MaxD = 0.5f, MaxH = 2.1f, Only = new[] { BackdropKind.Shelf } },
            // 커튼은 창 양옆 벽에 걸리므로 바닥 자리를 차지하지 않는다 (X 는 창 가운데)
            new BackdropPlace { Slot = BackdropSlot.Curtain, X = -1.6f, Z = -2.2f, MaxW = 1.7f, MaxD = 0.2f, MaxH = 2.4f, Only = new[] { BackdropKind.Curtain } },
            new BackdropPlace { Slot = BackdropSlot.Bench, X = 2.16f, Z = -1.95f, MaxW = 1.6f, MaxD = 0.66f, MaxH = 1.2f, Only = new[] { BackdropKind.Bench } },
            new BackdropPlace { Slot = BackdropSlot.Bed, X = 2.55f, Z = 0.35f, MaxW = 0.95f, MaxD = 1.95f, MaxH = 0.9f, FaceZ = -1f, Only = new[] { BackdropKind.Bed } },
            // 자유 자리: 잘 보이는 곳부터
            new BackdropPlace { Slot = BackdropSlot.BesideDoll, X = 0.95f, Z = -1.93f, MaxW = 0.8f, MaxD = 0.7f, MaxH = 2.45f },
            new BackdropPlace { Slot = BackdropSlot.BesideLamp, X = -0.78f, Z = -2.02f, MaxW = 0.62f, MaxD = 0.5f, MaxH = 1.7f },
            new BackdropPlace { Slot = BackdropSlot.UnderWindow, X = -1.47f, Z = -2.02f, MaxW = 0.6f, MaxD = 0.5f, MaxH = 1.4f },
            new BackdropPlace { Slot = BackdropSlot.Corner, X = 1.9f, Z = -1.2f, MaxW = 0.85f, MaxD = 0.75f, MaxH = 2.45f },
        };

        public static IReadOnlyList<BackdropPlace> Places => s_Places;

        public static BackdropPlace PlaceOf(BackdropSlot s)
        {
            foreach (var p in s_Places) if (p.Slot == s) return p;
            return null;
        }

        // 등급 1~5: 은신처, 임시 거처, 거처, 보금자리, 거점
        static readonly BackdropStyle[] s_Styles =
        {
            // 잔해를 겨우 치운 곳: 시멘트 바닥, 벗겨진 회벽, 판자로 막은 창, 알전구 하나
            new BackdropStyle { Floor = 0x6E6A66, Wall = 0x857F76, WallStripe = 0x857F76, LowerWall = 0x736D66, Trim = 0x4A423C, SideWall = 0x74564A, Cloth = 0x6A665C, Rug = 0x55564E, RugTrim = 0x7C7768,
                BareFloor = true, Damaged = true, Boards = 4, CityLights = 1, LampColor = 0xFFD9A8, LampPower = 1.3f, LampRange = 5f },
            // 임시 거처: 낡은 마루, 두 빛깔로 칠한 벽, 판자 두 장, 거친 커튼
            new BackdropStyle { Floor = 0x74583F, Wall = 0x92856F, WallStripe = 0x92856F, LowerWall = 0x5F6657, Trim = 0x4A3527, SideWall = 0x7C5548, Cloth = 0x6B6F57, Rug = 0x4C5A4A, RugTrim = 0x9C9272,
                Boards = 2, Curtains = true, Armchair = true, CityLights = 2, LampColor = 0xFFCB90, LampPower = 1.5f, LampRange = 5.2f },
            // 거처: 줄무늬 벽지와 판자 벽널, 꼬마전구, 붉은 커튼과 깔개
            new BackdropStyle { Floor = 0x805738, Wall = 0x9E8573, WallStripe = 0x8C7366, LowerWall = 0x6B4730, Trim = 0x422B1F, SideWall = 0x805445, Cloth = 0x802B30, Rug = 0x8C3330, RugTrim = 0xC7A87A,
                Panels = true, Boards = 1, Curtains = true, StringLights = true, Armchair = true, CityLights = 4, LampColor = 0xFFBD75, LampPower = 1.7f, LampRange = 5.5f },
            // 보금자리: 윤나는 마루, 풀빛 벽지, 트인 창, 천장 등
            new BackdropStyle { Floor = 0x8E5630, Wall = 0x7C8468, WallStripe = 0x6E775D, LowerWall = 0x7A4C2C, Trim = 0x4C2E1C, SideWall = 0x7A7A62, Cloth = 0x3F6350, Rug = 0x3E5E50, RugTrim = 0xD0B480,
                Panels = true, PaintedSides = true, Curtains = true, StringLights = true, Armchair = true, CityLights = 7, Pendants = 1, LampColor = 0xFFBE78, LampPower = 1.8f, LampRange = 5.8f },
            // 거점: 짙은 마루와 벽널, 쪽빛 벽지, 금빛 띠, 천장 등 둘
            new BackdropStyle { Floor = 0x6E4028, Wall = 0x58667E, WallStripe = 0x4C5A72, LowerWall = 0x5E3620, Trim = 0x3A2216, SideWall = 0x56607A, Cloth = 0x2E3F70, Rug = 0x30406A, RugTrim = 0xD8B660,
                Panels = true, PaintedSides = true, Gilded = true, Curtains = true, StringLights = true, Armchair = true, CityLights = 10, Pendants = 2, LampColor = 0xFFC486, LampPower = 1.95f, LampRange = 6f },
        };

        public static BackdropStyle StyleOf(int grade)
        {
            int i = grade - 1;
            return s_Styles[i < 0 ? 0 : i >= s_Styles.Length ? s_Styles.Length - 1 : i];
        }

        // ── 가구 갈래와 크기 ──

        static bool Has(ItemDefinition d, params string[] words)
        {
            string id = d.Id ?? "", name = (d.Name ?? "") + (d.ShortName ?? "");
            foreach (var w in words) if (id.Contains(w) || name.Contains(w)) return true;
            return false;
        }

        /// <summary>가구 갈래. 걷는 은신처가 모양을 고르는 차례(HideoutProps.Furniture)와 같다.</summary>
        public static BackdropKind KindOf(ItemDefinition d)
        {
            if (Has(d, "rug", "깔개")) return BackdropKind.Rug;
            if (Has(d, "table", "crate", "bench", "식탁", "탁자", "작업대"))
                return !Has(d, "crate", "상자") && Has(d, "bench", "작업대") ? BackdropKind.Bench : BackdropKind.Table;
            if (Has(d, "sofa", "chair", "소파", "의자")) return Has(d, "sofa", "소파") ? BackdropKind.Sofa : BackdropKind.Chair;
            if (Has(d, "cot", "bed", "침대")) return BackdropKind.Bed;
            if (Has(d, "clock", "시계")) return BackdropKind.Clock;
            if (Has(d, "flag", "깃발")) return BackdropKind.Flag;
            if (Has(d, "tools", "공구")) return BackdropKind.Tools;
            if (Has(d, "lamp", "등")) return BackdropKind.Lamp;
            if (Has(d, "case", "shelf", "진열장", "책장")) return BackdropKind.Shelf;
            if (Has(d, "mannequin", "마네킹")) return BackdropKind.Mannequin;
            if (Has(d, "curtain", "커튼")) return BackdropKind.Curtain;
            if (Has(d, "stove", "난로")) return BackdropKind.Stove;
            if (Has(d, "wood", "장작")) return BackdropKind.Wood;
            if (Has(d, "pot", "화분")) return BackdropKind.Pot;
            if (Has(d, "arch", "아치")) return BackdropKind.Arch;
            if (Has(d, "cage", "새장")) return BackdropKind.Cage;
            if (Has(d, "globe", "지구본")) return BackdropKind.Globe;
            return BackdropKind.Other;
        }

        /// <summary>갈래마다 알맞은 너비·깊이·높이와, 줄여도 모양이 망가지지 않는 가장 작은 너비.</summary>
        static void SizeOf(BackdropKind k, out float w, out float d, out float h, out float minW)
        {
            switch (k)
            {
                case BackdropKind.Rug: w = 2.5f; d = 1.8f; h = 0.03f; minW = 1.5f; break;
                case BackdropKind.Table: w = 0.8f; d = 0.65f; h = 1.15f; minW = 0.6f; break;
                case BackdropKind.Bench: w = 1.6f; d = 0.66f; h = 1.1f; minW = 1.3f; break;
                case BackdropKind.Sofa: w = 1.45f; d = 0.85f; h = 0.95f; minW = 1.3f; break;
                case BackdropKind.Chair: w = 0.85f; d = 0.8f; h = 1.05f; minW = 0.75f; break;
                case BackdropKind.Bed: w = 0.95f; d = 1.95f; h = 0.8f; minW = 0.8f; break;
                case BackdropKind.Clock: w = 0.5f; d = 0.4f; h = 1.8f; minW = 0.5f; break;
                case BackdropKind.Flag: w = 0.8f; d = 0.3f; h = 2.2f; minW = 0.8f; break;
                case BackdropKind.Tools: w = 0.8f; d = 0.4f; h = 1.7f; minW = 0.7f; break;
                case BackdropKind.Lamp: w = 0.4f; d = 0.4f; h = 1.65f; minW = 0.4f; break;
                case BackdropKind.Shelf: w = 1f; d = 0.5f; h = 2f; minW = 0.7f; break;
                case BackdropKind.Mannequin: w = 0.45f; d = 0.45f; h = 1.65f; minW = 0.45f; break;
                case BackdropKind.Curtain: w = 1.7f; d = 0.2f; h = 2.3f; minW = 1.7f; break;
                case BackdropKind.Stove: w = 0.75f; d = 0.7f; h = 2.4f; minW = 0.7f; break;
                case BackdropKind.Wood: w = 0.7f; d = 0.7f; h = 0.6f; minW = 0.5f; break;
                case BackdropKind.Pot: w = 0.6f; d = 0.6f; h = 1.35f; minW = 0.5f; break;
                case BackdropKind.Arch: w = 0.8f; d = 0.4f; h = 2.4f; minW = 0.8f; break;
                case BackdropKind.Cage: w = 0.5f; d = 0.5f; h = 1.6f; minW = 0.5f; break;
                case BackdropKind.Globe: w = 0.6f; d = 0.5f; h = 1.4f; minW = 0.5f; break;
                default: w = 0.7f; d = 0.65f; h = 1.65f; minW = 0.5f; break;
            }
        }

        /// <summary>이 갈래가 자리에 어울리고 들어가면 놓일 너비와 깊이를 준다. 깔개와 커튼은 전용 자리에만 놓는다.</summary>
        public static bool Fits(BackdropKind k, BackdropPlace p, out float w, out float d)
        {
            SizeOf(k, out w, out d, out float h, out float minW);
            if (p.Only != null) { if (System.Array.IndexOf(p.Only, k) < 0) return false; }
            else if (k == BackdropKind.Rug || k == BackdropKind.Curtain) return false;
            // 벽에 거는 공구판은 방 한가운데 홀로 서지 않게 한다
            else if (k == BackdropKind.Tools && p.Slot == BackdropSlot.Corner) return false;
            if (h > p.MaxH) return false;
            if (w > p.MaxW) w = p.MaxW;
            if (w < minW) return false;
            if (d > p.MaxD)
            {
                if (p.MaxD < d * 0.7f) return false;
                d = p.MaxD;
            }
            return true;
        }

        // ── 고르기 ──

        static int RoomRank(RoomDefinition r) => r.StartsRestored ? 0 : r.Kind == RoomKind.Work ? 2 : 1;

        struct Candidate
        {
            public ItemDefinition Item;
            public int Rank, Comfort;
        }

        public static BackdropPlan Plan(PlayerProfile p)
        {
            var plan = new BackdropPlan { Grade = p == null ? 1 : DwellingLogic.Grade(p) };
            plan.Style = StyleOf(plan.Grade);
            if (p != null)
            {
                var list = new List<Candidate>();
                foreach (var r in DwellingDatabase.Rooms)
                {
                    if (!DwellingLogic.IsRestored(p, r) || !p.RoomItems.TryGetValue(r.Id, out var g)) continue;
                    foreach (var it in g.Items)
                    {
                        if (it?.Def?.Decor == null) continue;
                        list.Add(new Candidate { Item = it.Def, Rank = RoomRank(r), Comfort = it.Def.Decor.Comfort });
                    }
                }
                // 놓은 차례나 칸 자리와 상관없이 늘 같은 결과가 나오게 이름표까지 견준다
                list.Sort((a, b) => a.Rank != b.Rank ? a.Rank.CompareTo(b.Rank)
                    : a.Comfort != b.Comfort ? b.Comfort.CompareTo(a.Comfort)
                    : string.CompareOrdinal(a.Item.Id, b.Item.Id));
                var shown = new HashSet<string>();
                foreach (var c in list)
                {
                    if (shown.Contains(c.Item.Id)) continue;
                    var kind = KindOf(c.Item);
                    foreach (var place in s_Places)
                    {
                        if (plan.At(place.Slot) != null || !Fits(kind, place, out float w, out float d)) continue;
                        plan.Pieces.Add(new BackdropPiece { Place = place, Kind = kind, Item = c.Item, W = w, D = d });
                        shown.Add(c.Item.Id);
                        break;
                    }
                }
                // 자리 차례로 두어 고른 차례만 다른 같은 그림을 다시 짓지 않게 한다
                plan.Pieces.Sort((a, b) => a.Place.Slot.CompareTo(b.Place.Slot));
            }
            var key = new System.Text.StringBuilder();
            key.Append(plan.Grade);
            foreach (var x in plan.Pieces) key.Append('|').Append((int)x.Place.Slot).Append(':').Append(x.Item.Id);
            plan.Key = key.ToString();
            return plan;
        }
    }
}
