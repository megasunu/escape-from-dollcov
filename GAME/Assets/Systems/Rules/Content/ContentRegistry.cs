using Dollcov.Core.Appearance;
using Dollcov.Core.Enemies;
using Dollcov.Core.Items;
using Dollcov.Core.Loot;
using Dollcov.Core.Profile;
using Dollcov.Core.Progress;

namespace Dollcov.Core
{
    /// <summary>
    /// 모든 등록부를 한곳에서 다룬다.
    /// 불러오는 순서: 모두 비우기 → 기본 자료(Data) → 모드 자료(Mods) 순서대로.
    /// </summary>
    public static class ContentRegistry
    {
        public static void ClearAll()
        {
            ItemDatabase.Clear();
            ContainerDatabase.Clear();
            MapDatabase.Clear();
            EnemyDatabase.Clear();
            QuestDatabase.Clear();
            HideoutDatabase.Clear();
            CompanionDatabase.Clear();
            DwellingDatabase.Clear();
            TraderDatabase.Clear();
            LookDatabase.Clear();
            BodyDatabase.Clear();
            OutfitDatabase.Clear();
            AvatarDatabase.Clear();
        }
    }
}
