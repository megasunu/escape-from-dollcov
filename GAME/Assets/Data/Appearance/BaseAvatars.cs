using Dollcov.Core.Appearance;

namespace Dollcov.Data
{
    /// <summary>기본 완성형 외형 9종 (모두 VRoid 프로젝트의 무료 배포 견본). 출처와 조건은 ETC/Docs/Tech/asset-credits.md.</summary>
    public static class BaseAvatars
    {
        const string Cc0 = "VRoid 프로젝트 · CC0 (자유 이용)";
        const string Sample = "VRoid 프로젝트 · 상업 이용·수정·재배포 허용";

        static void A(string id, string name, string desc, string credit = Cc0)
            => AvatarDatabase.Register(new AvatarDef { Id = id, Name = name, Desc = desc, Resource = "Avatar_" + id, Credit = credit });

        public static void Register()
        {
            A("shino", "센다가야 시노", "검은 긴 머리, 니트 조끼 교복");
            A("shibu", "센다가야 시부", "검은 단발, 니트 조끼 교복");
            A("darkness", "다크니스 시부", "붉은 단발, 어두운 무늬 원피스");
            A("victoria", "빅토리아 루빈", "금분홍 옆머리, 분홍 원피스");
            A("vita", "비타", "은발, 푸른 빛 전투복");
            A("vivi", "비비", "갈색 단발, 초록 앞치마 원피스");
            A("neko", "고양이 귀 소녀", "검은 양갈래와 고양이 귀, 흰 원피스");
            A("sample_a", "견본 가", "갈색 단발, 흰 겉옷과 반바지", Sample);
            A("sample_b", "견본 나", "보라 긴 머리, 점퍼와 분홍 치마", Sample);
        }
    }
}
