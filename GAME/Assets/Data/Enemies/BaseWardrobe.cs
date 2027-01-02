using Dollcov.Core.Enemies;

namespace Dollcov.Data
{
    /// <summary>지도마다 있는 적 무리와 그 옷장. 지도의 쓰임과 날씨에 어울리는 작업복, 제복, 겨울옷, 비옷이다.</summary>
    public static class BaseWardrobe
    {
        static int[] C(params int[] c) => c;
        static HatKind[] H(params HatKind[] h) => h;

        public static void Register()
        {
            EnemyWardrobe.Register("factory",
                new OutfitBand { Name = "제련소 작업조", Coat = CoatCut.Work, Coats = C(0x2F4A6B, 0x3A5470, 0x29405E), Pants = C(0x2F4A6B), Trim = 0xD8DC9A, Hats = H(HatKind.HardHat), HatColors = C(0xE8B820, 0xE8B820, 0xE8E4DA), Glove = 0xB89860, Shoe = 0x4A3624, Armband = -1, Cloak = 0x5A5650 },
                new OutfitBand { Name = "항만 하역조", Coat = CoatCut.Hoodie, Coats = C(0x6E4A30, 0x7A5638, 0x54483E), Pants = C(0x34465A, 0x3A3A40), Trim = 0xC8B898, Hats = H(HatKind.Beanie, HatKind.Beanie, HatKind.HardHat), HatColors = C(0x8A3A2A, 0x2E4650), Glove = 0x8A7450, Armband = 0xD88A2A, Cloak = 0x6A5A48 },
                new OutfitBand { Name = "창고 경비", Coat = CoatCut.Guard, Coats = C(0x5E6A74, 0x66727C), Pants = C(0x2C3138), Trim = 0xD8DCE0, Hats = H(HatKind.Cap), HatColors = C(0x2C3138), Armband = 0xE0C030, Cloak = 0x60646A });
            EnemyWardrobe.Register("residential",
                new OutfitBand { Name = "동네 자경단", Coat = CoatCut.Field, Coats = C(0x7A6E4E, 0x6A6A48, 0x8A7A58), Pants = C(0x3C4A60, 0x46423C), Hats = H(HatKind.Cap, HatKind.None, HatKind.Cap), HatColors = C(0x3E5A3E, 0x7A3A30), Armband = 0x3E8A4E, Cloak = 0x6A6048 },
                new OutfitBand { Name = "골목 패거리", Coat = CoatCut.Hoodie, Coats = C(0x8A4038, 0x5A6A7A, 0x6A5A74, 0xA08A58), Pants = C(0x2E3644, 0x3A3A3A), Hats = H(HatKind.Beanie, HatKind.None, HatKind.Cap), HatColors = C(0x2E2E34, 0xB87A30), Glove = 0x4A4440, Shoe = 0xB8B4AC, Cloak = 0x6A5A50 },
                new OutfitBand { Name = "이삿짐 인부", Coat = CoatCut.Work, Coats = C(0x4E6E50, 0x5A7A5A), Pants = C(0x4E6E50), Trim = 0xE0D8B8, Hats = H(HatKind.Cap), HatColors = C(0x3E5640), Glove = 0xD0C4A0, Cloak = 0x5A6448 });
            EnemyWardrobe.Register("woods",
                new OutfitBand { Name = "산림 순찰대", Coat = CoatCut.Field, Coats = C(0x4C5E3A, 0x58683E, 0x445434), Pants = C(0x5A5038, 0x4A4634), Trim = 0xB8A878, Hats = H(HatKind.Boonie), HatColors = C(0x566040, 0x6A6444), Glove = 0x5A4A34, Cloak = 0x4E5E34 },
                new OutfitBand { Name = "연구소 경비", Coat = CoatCut.Guard, Coats = C(0x2E5456, 0x34605E), Pants = C(0x26302F), Trim = 0xC8E0D8, Hats = H(HatKind.Cap, HatKind.PeakedCap), HatColors = C(0x22383A), Armband = 0x40B0A0, Cloak = 0x3E5A48 },
                new OutfitBand { Name = "제재소 벌목꾼", Coat = CoatCut.Hoodie, Coats = C(0x94402E, 0x7A3A30, 0x8A6A3A), Pants = C(0x4A3C2E), Hats = H(HatKind.Beanie, HatKind.HardHat), HatColors = C(0xC86A28), Glove = 0xA07A48, Shoe = 0x5A4028, Cloak = 0x5E5A38 });
            EnemyWardrobe.Register("resort",
                new OutfitBand { Name = "리조트 경비", Coat = CoatCut.Guard, Coats = C(0x6E2A3A, 0x78303E), Pants = C(0x2A2428), Trim = 0xE0C880, Hats = H(HatKind.PeakedCap), HatColors = C(0x5A2230), Glove = 0xE8E4DC, Shoe = 0x201C1C, Cloak = 0x5A5446 },
                new OutfitBand { Name = "사냥꾼", Coat = CoatCut.Field, Coats = C(0x80603A, 0x6E5A3A), Pants = C(0x4E4A36, 0x5A4A34), Trim = 0xD07A30, Hats = H(HatKind.Boonie, HatKind.Cap), HatColors = C(0xC86A28, 0x6A5434), Glove = 0x6A5034, Scarves = C(0xC86A28), ScarfChance = 40, Cloak = 0x6A6238 },
                new OutfitBand { Name = "온천 관리인", Coat = CoatCut.Work, Coats = C(0x4A6A7A, 0x527484), Pants = C(0x4A6A7A), Trim = 0xE8E8E0, Hats = H(HatKind.Kerchief, HatKind.Cap), HatColors = C(0xD8D4C8, 0x3A5664), Glove = 0xC8C4B8, Boots = BootKind.Rubber, Shoe = 0x3A4A50, Cloak = 0x56645A });
            EnemyWardrobe.Register("downtown",
                new OutfitBand { Name = "시청 경비대", Coat = CoatCut.Guard, Coats = C(0x263A62, 0x2C4470), Pants = C(0x1E2436), Trim = 0xD8DCE8, Hats = H(HatKind.PeakedCap), HatColors = C(0x1E2C4C), Glove = 0x1E1E22, Shoe = 0x1C1C20, Armband = 0xE8E4DC, Cloak = 0x5A5C62 },
                new OutfitBand { Name = "은행 용역", Coat = CoatCut.Field, Coats = C(0x34363C, 0x3E4048), Pants = C(0x26272C), Trim = 0x9AA0A8, Hats = H(HatKind.Cap), HatColors = C(0x24252A), Glove = 0x1E1E20, Shoe = 0x1E1C1C, Armband = 0xE0B428, Cloak = 0x54565A },
                new OutfitBand { Name = "공원 무리", Coat = CoatCut.Hoodie, Coats = C(0x6A7A4A, 0xA06A3A, 0x70506A), Pants = C(0x34405A, 0x403A36), Hats = H(HatKind.Beanie, HatKind.Kerchief, HatKind.None), HatColors = C(0x3A3A40, 0x8A3A40), Shoe = 0xA8A49C, Scarves = C(0x8A3A40, 0x3E5A6E), ScarfChance = 50, Cloak = 0x5E6250 });
            EnemyWardrobe.Register("airfield",
                new OutfitBand { Name = "고원 수비대", Coat = CoatCut.Parka, Coats = C(0xD4D8DA, 0xC4CACC), Pants = C(0x8A9094, 0x9AA0A4), Trim = 0x8A7A68, Hats = H(HatKind.FurHat), HatColors = C(0x6A5A4C, 0x8A8480), Glove = 0x4A4440, Scarves = C(0xA83A34, 0x4A6A8A), Shoe = 0x4A4440, Cloak = 0xE4E8EA },
                new OutfitBand { Name = "활주로 정비반", Coat = CoatCut.Parka, Coats = C(0xC8702A, 0xB8641E), Pants = C(0x38424E), Trim = 0x4A3E36, Hats = H(HatKind.Beanie, HatKind.FurHat), HatColors = C(0x38424E, 0x5A4A3E), Glove = 0x2E3238, Scarves = C(0xE0D8C0, 0x38424E), Cloak = 0xDCE0E2 },
                new OutfitBand { Name = "빙하 연구대", Coat = CoatCut.Parka, Coats = C(0x2E5C88, 0x386A94), Pants = C(0x2A323C), Trim = 0xE8E4DC, Hats = H(HatKind.Hood, HatKind.Beanie), HatColors = C(0x2E5C88), Glove = 0xD0702A, Scarves = C(0xE8E4DC, 0xD0702A), Cloak = 0xDCE6EC });
            EnemyWardrobe.Register("marsh",
                new OutfitBand { Name = "늪지 어부", Coat = CoatCut.Rain, Coats = C(0xC8A428, 0xB89424), Pants = C(0x4A5244, 0x3E4640), Trim = 0x6A5A30, Hats = H(HatKind.Hood, HatKind.Boonie), HatColors = C(0xC09C26), Boots = BootKind.Rubber, Shoe = 0x2E4A3A, Glove = 0x4A5A4A, Cloak = 0x5A6236 },
                new OutfitBand { Name = "벌목장 일꾼", Coat = CoatCut.Rain, Coats = C(0x3E5C46, 0x46664C), Pants = C(0x4A4234), Trim = 0xA89868, Hats = H(HatKind.HardHat, HatKind.Hood), HatColors = C(0xD8702A, 0x3E5C46), Boots = BootKind.Rubber, Shoe = 0x3A3428, Glove = 0x8A6A3A, Cloak = 0x4A5634 },
                new OutfitBand { Name = "가공 공장 작업조", Coat = CoatCut.Work, Coats = C(0x7A9090, 0x6E8486), Pants = C(0x7A9090), Trim = 0xE8ECE4, Hats = H(HatKind.Kerchief, HatKind.Cap), HatColors = C(0xE0E4E0, 0x54707A), Boots = BootKind.Rubber, Shoe = 0xB8BCB4, Glove = 0xC86A4A, Cloak = 0x5E6A48 });
        }
    }
}
