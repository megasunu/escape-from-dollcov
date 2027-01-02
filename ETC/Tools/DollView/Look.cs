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
        var palette = kind == EnemyKind.Boss ? DollVisual.BossPalette() : DollVisual.EnemyPalette(rng, kind == EnemyKind.Elite);
        return DollVisual.Build(new GameObject("적").transform, null, def.Body?.Roll(rng), palette, false);
    }
}
