using Dollcov.Core.Profile;
using UnityEngine;

namespace Dollcov.Game
{
    /// <summary>장비 칸, 주머니, 배낭을 그리는 공용 화면 조각 (은신처·전투 공용).</summary>
    public static class LoadoutPanel
    {
        public static string SlotName(EquipSlot s)
        {
            switch (s)
            {
                case EquipSlot.Primary: return "주무기";
                case EquipSlot.Secondary: return "보조무기";
                case EquipSlot.Armor: return "몸통 방어구";
                case EquipSlot.Helmet: return "머리 방어구";
                case EquipSlot.Boots: return "신발";
                default: return "배낭";
            }
        }

        /// <summary>그린 영역의 아래쪽 y를 돌려준다.</summary>
        public static float Draw(InventoryUI inv, Loadout lo, float x, float y, bool showKeys)
        {
            inv.DrawSlot(EquipSlot.Primary, new Rect(x, y, 250, 100), showKeys ? "주무기 (1)" : "주무기");
            inv.DrawSlot(EquipSlot.Secondary, new Rect(x + 270, y, 250, 100), showKeys ? "보조무기 (2)" : "보조무기");
            y += 110;
            // 방어구 자리 셋 (머리·몸통·신발)과 배낭. 방어구는 성능만 맡고 겉모습은 의상이 정한다
            inv.DrawSlot(EquipSlot.Helmet, new Rect(x, y, 110, 120), "머리");
            inv.DrawSlot(EquipSlot.Armor, new Rect(x + 116, y, 140, 120), "몸통");
            inv.DrawSlot(EquipSlot.Boots, new Rect(x + 262, y, 110, 120), "신발");
            inv.DrawSlot(EquipSlot.Backpack, new Rect(x + 378, y, 142, 120), "배낭");
            y += 128;
            // 무게는 따로 한 줄에 적는다 (아래 칸 이름과 겹치지 않게)
            float kg = lo.TotalWeight();
            string col = kg > Loadout.HeavyLimit ? "f66" : kg > Loadout.LightLimit ? "fc6" : "aaa";
            GUI.Label(new Rect(x, y, 520, 22),
                $"<color=#{col}>무게 {kg:0.0} / {Loadout.LightLimit:0}kg</color>" + (kg > Loadout.HeavyLimit ? " <color=#f66>(달리기 불가)</color>" : kg > Loadout.LightLimit ? " <color=#fc6>(느려짐)</color>" : ""),
                UiStyle.Small);
            y += 54;
            inv.DrawGrid(lo.Pockets, new Vector2(x, y), "주머니");
            inv.DrawGrid(lo.Secure, new Vector2(x + 240, y), "<color=#8cf>보안 상자</color> <color=#888>(죽어도 남음)</color>");
            y += lo.Secure.Height * InventoryUI.Cell + 40;
            if (lo.BackpackGrid != null)
            {
                inv.DrawGrid(lo.BackpackGrid, new Vector2(x, y), lo.Get(EquipSlot.Backpack).Def.Name);
                y += lo.BackpackGrid.Height * InventoryUI.Cell;
            }
            else
            {
                GUI.Label(new Rect(x, y - 20, 420, 30), "배낭을 장착하면 더 많이 챙길 수 있습니다", UiStyle.Small);
                y += 20;
            }
            return y;
        }
    }
}
