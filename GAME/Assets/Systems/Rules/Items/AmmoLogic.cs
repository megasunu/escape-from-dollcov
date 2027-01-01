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
        /// 한 묶음까지만 돌려주므로, 탄을 잃으면 안 되는 곳은 UnloadInto 로 먼저 비운다.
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

        /// <summary>장전된 탄을 한 묶음까지 빼서 돌려준다 (비었거나 모드가 지운 탄이면 null, 지운 탄은 총에 그대로 둔다). 탄창이 한 묶음보다 크면 남은 탄은 총에 그대로 있다.</summary>
        public static ItemInstance Unload(ItemInstance gun)
        {
            if (gun.LoadedAmmo <= 0) return null;
            var ammo = ItemDatabase.Create(LoadedId(gun), gun.LoadedAmmo);
            if (ammo == null) return null;
            gun.LoadedAmmo -= ammo.Count;
            return ammo;
        }

        /// <summary>
        /// 장전된 탄을 묶음으로 나눠 모두 place 로 옮긴다. 자리가 모자라면 못 옮긴 만큼만 총에 남기고 false.
        /// </summary>
        public static bool UnloadInto(ItemInstance gun, Func<ItemInstance, bool> place)
        {
            while (gun.LoadedAmmo > 0)
            {
                var ammo = Unload(gun);
                if (ammo == null) return false;
                if (place(ammo)) continue;
                gun.LoadedAmmo += ammo.Count; // 일부만 합쳐졌으면 Count 에는 남은 수만 있다
                return false;
            }
            return true;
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
