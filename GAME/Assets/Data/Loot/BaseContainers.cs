using Dollcov.Core.Items;
using Dollcov.Core.Loot;

namespace Dollcov.Data
{
    /// <summary>기본 상자 종류: 이름, 칸 크기, 들어가는 물건.</summary>
    public static class BaseContainers
    {
        public static void Register()
        {
            ContainerDatabase.Register(new ContainerDefinition
            {
                Kind = ContainerKind.Junk, Name = "잡동사니 상자", Width = 5, Height = 4, MinItems = 1, MaxItems = 5,
                Categories = { ItemCategory.Material, ItemCategory.Valuable, ItemCategory.Ammo, ItemCategory.Food, ItemCategory.Key, ItemCategory.Furniture },
                // 잡동사니 속에 굴러다니는 흔한 근접 무기
                ExtraItems = { "med_bandage", "mel_kitchen", "mel_bat" },
            });
            ContainerDatabase.Register(new ContainerDefinition
            {
                Kind = ContainerKind.Weapons, Name = "무기 상자", Width = 6, Height = 4, MinItems = 1, MaxItems = 4,
                Categories = { ItemCategory.Weapon, ItemCategory.Melee, ItemCategory.Ammo, ItemCategory.Armor, ItemCategory.Helmet, ItemCategory.Boots, ItemCategory.Throwable, ItemCategory.Attachment },
            });
            ContainerDatabase.Register(new ContainerDefinition
            {
                Kind = ContainerKind.Medical, Name = "의료 상자", Width = 4, Height = 3, MinItems = 1, MaxItems = 5,
                Categories = { ItemCategory.Medical },
                ExtraItems = { "mat_chem", "mat_cloth", "drink_water" },
            });
            ContainerDatabase.Register(new ContainerDefinition
            {
                Kind = ContainerKind.Safe, Name = "금고", Width = 3, Height = 3, MinItems = 1, MaxItems = 3,
                Categories = { ItemCategory.Valuable }, RareWeightMul = 3,
            });
            ContainerDatabase.Register(new ContainerDefinition
            {
                Kind = ContainerKind.EnemyBody, Name = "인형 잔해", Width = 6, Height = 5, MinItems = 1, MaxItems = 3,
                Excluded = { ItemCategory.Backpack },
            });
        }
    }
}
