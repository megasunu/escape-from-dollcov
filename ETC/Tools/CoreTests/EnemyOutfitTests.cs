using System;
using System.Collections.Generic;
using System.Linq;
using Dollcov.Core.Enemies;
using Dollcov.Core.Items;
using Dollcov.Core.Progress;

/// <summary>적의 차림: 지도마다 다른 무리, 같은 자리면 같은 차림, 지닌 것과 어긋나지 않는 조끼·철모·신발·주머니.</summary>
static class EnemyOutfitTests
{
    public static void Run(Action<bool, string> check)
    {
        var looks = new Dictionary<string, HashSet<string>>();
        foreach (var map in MapDatabase.All)
        {
            var bands = EnemyWardrobe.Bands(map.Id);
            check(bands.Count >= 3 && bands.Select(b => b.Name).Distinct().Count() == bands.Count, $"차림 {map.Id}: 무리가 셋 이상이고 이름이 겹치지 않음");
            check(bands.All(b => b.Coats.Length > 0 && b.Pants.Length > 0 && b.Hats.Length > 0 && b.HatColors.Length > 0 && !b.Hats.Contains(HatKind.Helmet)),
                $"차림 {map.Id}: 옷과 모자 색이 있고, 방어구인 철모는 옷장에 없음");
            looks[map.Id] = new HashSet<string>(bands.SelectMany(b => b.Coats.Select(c => b.Coat + " " + c)));

            // 지도 곳곳에 세워 보면 무리가 모두 나오고 차림이 여러 가지다
            var seen = new HashSet<string>();
            var who = new HashSet<string>();
            bool same = true;
            for (int i = 0; i < 400; i++)
            {
                float x = (i % 20 - 10) * 33.3f, z = (i / 20 - 10) * 33.7f;
                var o = EnemyWardrobe.Pick(map.Id, x, z, new EnemyKit { Kind = EnemyKind.Soldier });
                var again = EnemyWardrobe.Pick(map.Id, x, z, new EnemyKit { Kind = EnemyKind.Soldier });
                same &= Text(o) == Text(again);
                who.Add(o.Band);
                seen.Add(Text(o));
            }
            check(same, $"차림 {map.Id}: 같은 자리와 갈래면 늘 같음");
            check(who.Count == bands.Count && seen.Count >= 40, $"차림 {map.Id}: 모든 무리가 나오고 서로 다른 차림 {seen.Count}가지");
        }
        var ids = looks.Keys.ToList();
        bool apart = true;
        for (int i = 0; i < ids.Count; i++) for (int j = i + 1; j < ids.Count; j++) apart &= !looks[ids[i]].Overlaps(looks[ids[j]]);
        check(apart, "차림: 지도끼리 같은 겉옷과 색을 쓰지 않음");
        check(EnemyWardrobe.Pick("없는 지도", 3f, 4f, default).Band != null && EnemyWardrobe.Pick(null, 0f, 0f, default) != null, "차림: 등록하지 않은 지도에서도 옷을 입음");

        // 지닌 것만 보인다
        bool gear = true;
        for (int t = 0; t <= 3; t++)
            foreach (EnemyKind k in Enum.GetValues(typeof(EnemyKind)))
            {
                ItemInstance A(string s) => t == 0 ? null : ItemDatabase.Create("arm_" + s + "_t" + t);
                var o = EnemyWardrobe.Pick("factory", 5f * t, 9f, new EnemyKit { Kind = k, Body = A("body"), Head = A("head"), Feet = A("feet"), Grenades = t });
                gear &= o.VestTier == t && o.HelmetTier == t && o.BootTier == t && o.Grenades == t && (o.Hat == HatKind.Helmet) == (t > 0) && (o.Boots == BootKind.Combat) == (t > 0);
                gear &= t == 0 || (o.VestColor == A("body").Def.Color && o.HelmetColor == A("head").Def.Color && o.BootColor == A("feet").Def.Color);
                gear &= o.Pouch == PouchKind.None && !o.Holster && !o.Sheath && !o.LongSheath;
            }
        check(gear, "차림: 조끼·철모·신발·수류탄 주머니가 실제로 지닌 것과 등급, 수, 색이 같음");
        bool pouches = true;
        foreach (var e in EnemyDatabase.All)
            foreach (var w in e.Weapons)
            {
                var o = EnemyWardrobe.Pick("woods", 1f, 2f, new EnemyKit { Kind = e.Kind, Weapon = ItemDatabase.Create(w.ItemId) });
                pouches &= o.Pouch != PouchKind.None && o.Holster == (ItemDatabase.Get(w.ItemId).Weapon.Class == WeaponClass.HG);
            }
        check(pouches, "차림: 총을 든 적은 그 총에 맞는 탄 주머니를 참");
        foreach (var (id, near, far) in new[] { ("mel_dagger", true, false), ("mel_katana", false, true), ("mel_knuckle", false, false) })
        {
            var o = EnemyWardrobe.Pick("woods", 1f, 2f, new EnemyKit { Melee = ItemDatabase.Create(id) });
            check(o.Sheath == near && o.LongSheath == far, "차림: 지닌 근접 무기에 맞는 칼집 " + id);
        }

        // 멀리서 알아보는 표시는 갈래마다 하나뿐
        var marks = new Dictionary<EnemyKind, string>();
        foreach (EnemyKind k in Enum.GetValues(typeof(EnemyKind)))
        {
            var o = EnemyWardrobe.Pick("airfield", 30f, 40f, new EnemyKit { Kind = k });
            marks[k] = $"{o.Antenna} {o.Regal} {o.Cloak} {o.Apron} {o.Quilted}";
        }
        check(marks.Values.Distinct().Count() == marks.Count, "차림: 갈래마다 윤곽 표시가 다름");
    }

    static string Text(EnemyOutfit o) => $"{o.Band} {o.Coat} {o.CoatColor} {o.PantsColor} {o.Hat} {o.HatColor} {o.ScarfColor} {o.KneePads} {o.Radio} {o.SideBag}";
}
