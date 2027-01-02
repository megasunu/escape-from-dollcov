using Dollcov.Core.Enemies;
using Dollcov.Core.Items;
using Dollcov.Game;
using UnityEngine;

/// <summary>EnemyAI.Init 과 같은 차례로 차림을 정해 인형을 짓는다.</summary>
static class Look
{
    public static string Note = "";

    public static DollVisual Build(string map, EnemyKind kind, int seed, System.Random rng, ItemInstance gun, string armor, EnemyDefinition def)
    {
        ItemInstance Armor(string slot, int i)
        {
            int t = kind == EnemyKind.Elite ? (i == 0 ? 3 : 2) : kind == EnemyKind.Boss ? 3 : armor.Length > i ? armor[i] - '0' : 0;
            return t > 0 ? ItemDatabase.Create("arm_" + slot + "_t" + t) : null;
        }
        var palette = kind == EnemyKind.Boss ? DollVisual.BossPalette() : DollVisual.EnemyPalette(rng, kind == EnemyKind.Elite);
        // 씨앗이 1 늘면 한 구역 옆으로 가므로, 잇따른 씨앗은 대개 다른 무리다
        palette.Dress = EnemyWardrobe.Pick(map, seed * EnemyWardrobe.BandArea + 3f, seed * 7f, new EnemyKit
        {
            Kind = kind, Weapon = gun, Body = Armor("body", 1), Head = Armor("head", 0), Feet = Armor("feet", 2), Grenades = def.Grenades,
            Melee = def.MeleeChance > rng.Next(100) ? ItemDatabase.Create(def.PickMelee(rng.Next(100))) : null,
        });
        Note = palette.Dress.Band;
        var v = DollVisual.Build(new GameObject("적").transform, null, def.Body?.Roll(rng), palette, false);
        // EnemyAI.BuildBombPack 의 등짐
        if (kind == EnemyKind.Bomber)
        {
            var pack = Prim.Box(v.Back, new Vector3(0, 1.1f, -0.26f) - v.Back.localPosition, new Vector3(0.36f, 0.42f, 0.18f), new Color(0.55f, 0.15f, 0.12f), false, "폭탄");
            Prim.Box(pack.transform, new Vector3(0, 0.62f, 0), new Vector3(0.3f, 0.12f, 0.3f), new Color(0.2f, 0.2f, 0.2f), false, "기폭 장치");
        }
        return v;
    }
}
