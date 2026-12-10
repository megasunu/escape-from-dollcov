using Dollcov.Core.Appearance;

namespace Dollcov.Data
{
    /// <summary>기본 외형 색 목록. 육체 모양은 BaseBody, 장식은 모양을 코드가 만들기 때문에 Systems/Actors/DollVisual 에 있다.</summary>
    public static class BaseLooks
    {
        static void C(LookSlot slot, string id, string name, int rgb)
            => LookDatabase.Register(slot, new ColorOption { Id = id, Name = name, Rgb = rgb });

        public static void Register()
        {
            C(LookSlot.Hair, "pink", "벚꽃 분홍", 0xFAA8C7);
            C(LookSlot.Hair, "blonde", "금발", 0xF2E09E);
            C(LookSlot.Hair, "sky", "하늘색", 0x8CBFFA);
            C(LookSlot.Hair, "silver", "은발", 0xEBEBF2);
            C(LookSlot.Hair, "black", "흑발", 0x403338);
            C(LookSlot.Hair, "brown", "밤색", 0x9E6142);
            C(LookSlot.Hair, "lavender", "라벤더", 0xBF8CF2);

            C(LookSlot.Eyes, "blue", "파랑", 0x4C8CF2);
            C(LookSlot.Eyes, "green", "초록", 0x4CBF73);
            C(LookSlot.Eyes, "red", "빨강", 0xE64C59);
            C(LookSlot.Eyes, "purple", "보라", 0xA666E6);
            C(LookSlot.Eyes, "gold", "황금", 0xF2BF40);

            C(LookSlot.Outfit, "navy", "남색 제복", 0x384061);
            C(LookSlot.Outfit, "white", "흰 제복", 0xF2F2F7);
            C(LookSlot.Outfit, "black", "검은 제복", 0x26262B);
            C(LookSlot.Outfit, "olive", "국방색 전투복", 0x6B7A52);
            C(LookSlot.Outfit, "wine", "자주 제복", 0x9E2E38);

            C(LookSlot.Skin, "fair", "밝은", 0xFFE3D1);
            C(LookSlot.Skin, "pale", "창백한", 0xF4EEEC);
            C(LookSlot.Skin, "peach", "복숭아", 0xF7CDB4);
            C(LookSlot.Skin, "tan", "그을린", 0xD9A47E);
            C(LookSlot.Skin, "brown", "갈색", 0x9C6848);
            C(LookSlot.Skin, "deep", "짙은", 0x6B4532);
            C(LookSlot.Skin, "porcelain", "도자기 흰색", 0xE8E6EA);

            C(LookSlot.Lips, "rose", "장밋빛", 0xD9727F);
            C(LookSlot.Lips, "coral", "산호", 0xF08A6E);
            C(LookSlot.Lips, "nude", "살구", 0xC98C80);
            C(LookSlot.Lips, "cherry", "체리", 0xB0203A);
            C(LookSlot.Lips, "plum", "자두", 0x7A2F4F);

            C(LookSlot.Sclera, "white", "흰색", 0xFFFFFF);
            C(LookSlot.Sclera, "ivory", "상아색", 0xF3EEDC);
            C(LookSlot.Sclera, "black", "검은 흰자", 0x1C1A20);

            C(LookSlot.Nail, "red", "빨강", 0xE0283C);
            C(LookSlot.Nail, "pink", "분홍", 0xF79AC0);
            C(LookSlot.Nail, "coral", "산호", 0xFF7F66);
            C(LookSlot.Nail, "nude", "누드 베이지", 0xE7C2AE);
            C(LookSlot.Nail, "white", "흰색", 0xF8F8F8);
            C(LookSlot.Nail, "black", "검정", 0x1E1E24);
            C(LookSlot.Nail, "navy", "남색", 0x2B3A78);
            C(LookSlot.Nail, "mint", "민트", 0x8FE3C8);
            C(LookSlot.Nail, "lilac", "연보라", 0xC7A6F2);
            C(LookSlot.Nail, "gold", "금색", 0xE8C25A);
            C(LookSlot.Nail, "silver", "은색", 0xC9CED6);
        }
    }
}
