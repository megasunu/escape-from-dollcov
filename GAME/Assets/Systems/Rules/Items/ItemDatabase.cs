using System.Collections.Generic;

namespace Dollcov.Core.Items
{
    /// <summary>
    /// 게임에 등장하는 모든 물건의 등록부. 물건 목록 자체는 Data/Items 에 있고,
    /// 게임 시작 때 기본 자료 → 모드 순서로 등록된다. 같은 이름표로 다시 등록하면 덮어쓴다.
    /// </summary>
    public static class ItemDatabase
    {
        static readonly Dictionary<string, ItemDefinition> s_Items = new Dictionary<string, ItemDefinition>();
        static readonly List<ItemDefinition> s_Order = new List<ItemDefinition>();
        static readonly Dictionary<string, string> s_Renamed = new Dictionary<string, string>();

        /// <summary>등록된 순서대로 모든 물건.</summary>
        public static IReadOnlyList<ItemDefinition> All => s_Order;

        public static ItemDefinition Get(string id)
        {
            if (id == null) return null;
            return s_Items.TryGetValue(id, out var d) ? d : null;
        }

        public static ItemInstance Create(string id, int count = 1)
        {
            var def = Get(id);
            if (def == null) return null;
            var it = new ItemInstance(def, count);
            if (def.Weapon != null) it.LoadedAmmo = def.Weapon.MagazineSize;
            return it;
        }

        /// <summary>한 묶음보다 많은 수를 묶음 한도에 맞춰 나눠 만든다 (Create 는 한 묶음까지만 만든다). 없는 물건이면 빈 목록.</summary>
        public static List<ItemInstance> CreateStacks(string id, int count)
        {
            var made = new List<ItemInstance>();
            while (count > 0)
            {
                var it = Create(id, count);
                if (it == null) break;
                count -= it.Count;
                made.Add(it);
            }
            return made;
        }

        /// <summary>물건을 등록한다. 같은 이름표가 있으면 그 자리를 새 정의로 바꾼다.</summary>
        public static void Register(ItemDefinition d)
        {
            if (d == null || string.IsNullOrEmpty(d.Id)) return;
            if (d.Weight <= 0f) d.Weight = DefaultWeight(d);
            if (s_Items.TryGetValue(d.Id, out var old)) s_Order[s_Order.IndexOf(old)] = d;
            else s_Order.Add(d);
            s_Items[d.Id] = d;
        }

        public static bool Remove(string id)
        {
            if (id == null || !s_Items.TryGetValue(id, out var d)) return false;
            s_Items.Remove(id);
            s_Order.Remove(d);
            return true;
        }

        public static void Clear()
        {
            s_Items.Clear();
            s_Order.Clear();
            s_Renamed.Clear();
        }

        /// <summary>없어진 물건의 옛 이름표를 대신할 새 이름표를 적어 둔다 (예전 저장 파일을 읽을 때 쓴다).</summary>
        public static void RegisterRename(string oldId, string newId)
        {
            if (string.IsNullOrEmpty(oldId) || string.IsNullOrEmpty(newId) || oldId == newId) return;
            s_Renamed[oldId] = newId;
        }

        /// <summary>옛 이름표와 새 이름표 목록.</summary>
        public static IReadOnlyDictionary<string, string> Renamed => s_Renamed;

        /// <summary>
        /// 저장 파일 등에서 읽은 이름표를 지금 쓰는 이름표로 바꾼다.
        /// 등록된 물건이면 그대로, 옛 이름표면 새 이름표로 (여러 번 바뀌었으면 끝까지 따라간다), 둘 다 아니면 그대로 돌려준다.
        /// </summary>
        public static string Resolve(string id)
        {
            if (id == null || s_Items.ContainsKey(id)) return id;
            for (int i = 0; i < 8 && id != null && !s_Items.ContainsKey(id) && s_Renamed.TryGetValue(id, out var next); i++) id = next;
            return id;
        }

        /// <summary>무게를 다시 계산해야 할 때 (모드가 크기·종류를 바꾼 뒤) 쓴다.</summary>
        public static float DefaultWeightOf(ItemDefinition d) => DefaultWeight(d);

        /// <summary>무게를 따로 적지 않은 물건의 기본 무게.</summary>
        static float DefaultWeight(ItemDefinition d)
        {
            int cells = d.Width * d.Height;
            switch (d.Category)
            {
                case ItemCategory.Ammo:
                    {
                        string cal = d.Ammo?.Caliber;
                        return cal == "12g" ? 0.045f : cal == "762" ? 0.025f : 0.012f;
                    }
                case ItemCategory.Weapon: return 0.7f + cells * 0.45f;
                case ItemCategory.Armor: return d.Armor != null && d.Armor.ArmorClass >= 4 ? 9f : 4.5f;
                case ItemCategory.Helmet: return d.Armor != null && d.Armor.HeadDamageMul <= 0.6f ? 2.4f : 1.3f;
                case ItemCategory.Boots: return 0.9f;
                case ItemCategory.Backpack: return 0.6f + cells * 0.1f;
                case ItemCategory.Throwable: return 0.4f;
                case ItemCategory.Attachment: return 0.25f * cells;
                case ItemCategory.Food: return 0.3f * cells;
                case ItemCategory.Medical: return 0.15f * cells;
                case ItemCategory.Melee: return 0.15f + cells * 0.2f;
                default: return 0.3f * cells;
            }
        }
    }
}
