using Dollcov.Core.Appearance;

namespace Dollcov.Data
{
    /// <summary>
    /// 기본 의상 조각 목록 (자리 10개). 의상은 겉모습만 있고 방어·성능 수치가 없다.
    /// 생김새는 Systems/Actors/DollVisual 이 Style 이름표를 보고 만든다.
    /// 지금 조각들은 의상 체계 전부터 있던 임시 의상(세일러 교복)과 장식 4종을 자리별로 나눈 것이다.
    /// </summary>
    public static class BaseOutfits
    {
        static void P(OutfitSlot slot, string id, string name, string style, int rgb = -1)
            => OutfitDatabase.Register(new OutfitPiece { Id = id, Name = name, Slot = slot, Style = style, Rgb = rgb });

        public static void Register()
        {
            // 머리 (예전 장식)
            P(OutfitSlot.Head, "head_ribbon", "큰 리본", "ribbon", 0xE6334C);
            P(OutfitSlot.Head, "head_cat", "고양이 귀", "cat_ears");
            P(OutfitSlot.Head, "head_glasses", "안경", "glasses", 0x261F1F);
            // 귀
            P(OutfitSlot.Ear, "ear_flower", "꽃 머리핀", "flower_pin", 0xFFD966);
            // 목
            P(OutfitSlot.Neck, "neck_ribbon", "가슴 리본", "chest_ribbon", 0xD92640);
            // 상의 (옷 색)
            P(OutfitSlot.Top, "top_sailor", "세일러 상의", "sailor");
            P(OutfitSlot.Top, "top_plain", "민무늬 상의", "plain");
            // 하의 (옷 색을 짙게)
            P(OutfitSlot.Bottom, "bottom_pleated", "주름치마", "pleated_skirt");
            // 속옷 (상의·하의를 벗으면 보인다)
            P(OutfitSlot.Underwear, "under_basic", "기본 속옷", "basic", 0xF2F0EB);
            // 팔 (소매, 옷 색)
            P(OutfitSlot.Arms, "arms_long", "긴 소매", "long_sleeves");
            // 손
            P(OutfitSlot.Hands, "hands_gloves", "흰 장갑", "gloves", 0xF4F4F0);
            // 다리 (색은 인형마다: 주인공은 검정, 적은 회색)
            P(OutfitSlot.Legs, "legs_stockings", "스타킹", "stockings");
            // 발
            P(OutfitSlot.Feet, "feet_loafers", "구두", "loafers");
        }
    }
}
