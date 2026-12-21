using System;
using System.Collections.Generic;

namespace Dollcov.Core.Items
{
    /// <summary>탄 종류 고르기 규칙.</summary>
    public static class AmmoLogic
    {
        public static string CaliberOf(ItemDefinition weaponDef)
            => weaponDef?.Weapon == null ? null : ItemDatabase.Get(weaponDef.Weapon.AmmoId)?.Ammo?.Caliber;

        /// <summary>지금 총에 들어 있는 탄 종류.</summary>
        public static string LoadedId(ItemInstance gun) => gun.LoadedAmmoId ?? gun.Def.Weapon.AmmoId;

        public static bool Fits(ItemDefinition weaponDef, ItemDefinition ammo)
        {
            string cal = CaliberOf(weaponDef);
            return cal != null && ammo?.Ammo != null && ammo.Ammo.Caliber == cal;
        }

        /// <summary>이 총에 맞는 모든 탄 종류 (기본 탄 먼저).</summary>
        public static List<ItemDefinition> FittingAmmo(ItemDefinition weaponDef)
        {
            var list = new List<ItemDefinition>();
            foreach (var d in ItemDatabase.All)
                if (Fits(weaponDef, d)) list.Add(d);
            list.Sort((a, b) => (a.Id == weaponDef.Weapon.AmmoId ? 0 : 1).CompareTo(b.Id == weaponDef.Weapon.AmmoId ? 0 : 1));
            return list;
        }

        /// <summary>저절로 고를 때의 순위: 등급이 높은 것, 같으면 특수탄보다 일반탄·산탄, 그다음 관통력.</summary>
        static float Rank(ItemDefinition d)
            => (int)d.Tier * 10f + (AmmoKinds.IsSpecial(d.Ammo.Kind) ? 0f : 5f) + (d.Ammo.Penetration < 0 ? 0f : d.Ammo.Penetration) + d.Ammo.PenetrationAdd;

        /// <summary>
        /// 재장전할 탄을 고른다. 들어 있는 종류가 남아 있으면 그것을, 아니면 등급이 가장 높은 것(같으면 일반탄)을 고른다.
        /// 특수탄은 탄 바꾸기 키로 직접 골라 넣는다.
        /// prefer를 주면 그 종류를 먼저 고른다. 맞는 탄이 하나도 없으면 null.
        /// </summary>
        public static string ChooseReload(ItemInstance gun, Func<string, int> count, string prefer = null)
        {
            if (prefer != null && count(prefer) > 0 && Fits(gun.Def, ItemDatabase.Get(prefer))) return prefer;
            string loaded = LoadedId(gun);
            if (gun.LoadedAmmo > 0 && count(loaded) > 0) return loaded;
            ItemDefinition best = null;
            foreach (var d in FittingAmmo(gun.Def))
            {
                if (count(d.Id) <= 0) continue;
                if (best == null || Rank(d) > Rank(best)) best = d;
            }
            return best?.Id;
        }

        /// <summary>
        /// 다른 종류로 바꿔 넣기 전에 들어 있던 탄을 뺀다. 빼낸 탄 묶음을 돌려준다 (없으면 null).
        /// </summary>
        public static ItemInstance SwapOut(ItemInstance gun, string newId)
        {
            string loaded = LoadedId(gun);
            if (newId == loaded || gun.LoadedAmmo <= 0)
            {
                gun.LoadedAmmoId = newId == gun.Def.Weapon.AmmoId ? null : newId;
                return null;
            }
            var old = ItemDatabase.Create(loaded, gun.LoadedAmmo);
            gun.LoadedAmmo = 0;
            gun.LoadedAmmoId = newId == gun.Def.Weapon.AmmoId ? null : newId;
            return old;
        }

        /// <summary>장전된 탄을 모두 빼서 묶음으로 돌려준다.</summary>
        public static ItemInstance Unload(ItemInstance gun)
        {
            if (gun.LoadedAmmo <= 0) return null;
            var ammo = ItemDatabase.Create(LoadedId(gun), gun.LoadedAmmo);
            gun.LoadedAmmo = 0;
            return ammo;
        }

        /// <summary>다음 종류의 탄 (돌려 고르기용). 가진 것 중에서 고른다.</summary>
        public static string NextType(ItemInstance gun, Func<string, int> count)
        {
            var list = FittingAmmo(gun.Def);
            string loaded = LoadedId(gun);
            int start = list.FindIndex(d => d.Id == loaded);
            for (int i = 1; i <= list.Count; i++)
            {
                var d = list[(start + i + list.Count) % list.Count];
                if (d.Id != loaded && count(d.Id) > 0) return d.Id;
            }
            return null;
        }
    }
}
