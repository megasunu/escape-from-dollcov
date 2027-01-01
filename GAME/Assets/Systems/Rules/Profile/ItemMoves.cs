using System;
using Dollcov.Core.Items;

namespace Dollcov.Core.Profile
{
    /// <summary>가방 화면에서 물건을 옮기는 규칙. 화면 없이 시험할 수 있게 떼어 두었다 (한 물건이 두 곳에 남지 않아야 한다).</summary>
    public static class ItemMoves
    {
        /// <summary>물건이 아직 어딘가(격자나 내 장비 칸)에 있는가. 다 썼거나 팔았거나 건네준 물건이면 거짓.</summary>
        public static bool Exists(Loadout lo, ItemInstance it)
            => it != null && (it.Owner != null || (lo != null && lo.SlotOf(it).HasValue));

        /// <summary>출격 중 전리품 창이 없을 때의 빠른 이동: 주머니 ↔ 배낭, 보안 상자 → 주머니·배낭. from 은 지금 들어 있는 격자 (장비 칸이면 null).</summary>
        public static bool QuickCarried(Loadout lo, ItemInstance it, GridInventory from)
        {
            if (from == null) return false; // 장비 칸 (배낭이 없을 때 BackpackGrid 도 null 이라 아래에서 같다고 보면 안 된다)
            if (from == lo.Pockets && lo.BackpackGrid != null) return lo.BackpackGrid.TryAdd(it);
            if (from == lo.BackpackGrid) return lo.Pockets.TryAdd(it);
            if (from == lo.Secure) return lo.TryAddCarried(it);
            return false;
        }

        public enum AttachResult { CannotAttach, Done, NoRoom }

        /// <summary>
        /// 격자나 장비 칸에 있던 부착물(또는 총검)을 총에 붙인다. 원래 붙어 있던 것은 부착물이 있던 자리 → 그 격자 → place 순서로 둔다.
        /// 둘 곳이 없으면 모두 원래대로 되돌린다.
        /// </summary>
        public static AttachResult Attach(Loadout lo, ItemInstance gun, ItemInstance att, Func<ItemInstance, bool> place)
        {
            if (gun == null || att == null || !gun.CanAttach(att)) return AttachResult.CannotAttach;
            var fromGrid = att.Owner;
            var fromSlot = lo?.SlotOf(att);
            int fx = att.X, fy = att.Y;
            bool frot = att.Rotated;
            if (fromSlot.HasValue) lo.Unequip(fromSlot.Value);
            var at = WeaponRules.FindSlot(gun, att, out _).Value;
            var old = gun.AttachAt(att, at);
            if (old == null) return AttachResult.Done;
            bool placed = fromSlot.HasValue && Loadout.Accepts(fromSlot.Value, old.Def) && lo.Get(fromSlot.Value) == null;
            if (placed) lo.Equip(fromSlot.Value, old);
            if (!placed) placed = fromGrid != null && (fromGrid.TryPlace(old, fx, fy, frot) || fromGrid.TryAdd(old));
            if (!placed && place != null) placed = place(old);
            if (placed) return AttachResult.Done;
            gun.AttachAt(old, at); // 자리를 다시 고르게 하면 다른 빈 자리에 붙어, att 가 총에 남은 채 제자리에도 돌아간다
            gun.RestoreOverflow();
            if (fromSlot.HasValue) lo.Equip(fromSlot.Value, att);
            else if (fromGrid != null && !fromGrid.TryPlace(att, fx, fy, frot)) fromGrid.TryAdd(att);
            return AttachResult.NoRoom;
        }
    }
}
