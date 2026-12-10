using Dollcov.Core.Appearance;

namespace Dollcov.Data
{
    /// <summary>기본 외형 색 목록. 머리 모양과 장식은 모양을 코드가 만들기 때문에 Systems/Actors/DollVisual 에 있다.</summary>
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
        }
    }
}
