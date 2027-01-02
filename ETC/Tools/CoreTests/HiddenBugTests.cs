using System;
using System.IO;
using System.Linq;
using Dollcov.Core.Enemies;
using Dollcov.Core.Progress;
using Dollcov.Data;

/// <summary>숨은 버그 찾기(47번)에서 나온 것들이 되살아나지 않는지 본다: 빈 모자 목록, 먼 모습에만 있는 겉면, 묶어 그리면 깨지는 셰이더.</summary>
static class HiddenBugTests
{
    public static void Run(Action<bool, string> check)
    {
        // 모자를 적지 않은 무리: 0 으로 나누다 적이 나오지 못했다
        EnemyWardrobe.Register("_모자없음", new OutfitBand { Name = "맨머리", Coats = new[] { 0x505050 }, Pants = new[] { 0x404040 }, Hats = new HatKind[0] }, new OutfitBand { Name = "빈칸", Coats = new[] { 0x505050 }, Pants = new[] { 0x404040 } });
        bool bare = true;
        try { for (int i = 0; i < 40; i++) bare &= EnemyWardrobe.Pick("_모자없음", i * 90f, i * 37f, new EnemyKit { Kind = EnemyKind.Soldier }).Hat == HatKind.None; }
        catch (Exception ex) { bare = false; Console.WriteLine(ex.Message); }
        check(bare, "차림: 모자 목록이 비었으면 맨머리");
        BaseContent.Register();

        // 게임은 겉면마다 가까운 그물을 먼 그물로 바꿔 건다. 가까운 모습에 없는 겉면이 먼 모습에 있으면 그 조각은 영영 보이지 않는다
        foreach (PlanProp kind in Enum.GetValues(typeof(PlanProp)))
            for (int form = 0; form < 6; form++)
            {
                var look = new FurnitureLook(form % 3, 1, form > 2, 5 + form * 7);
                FurnitureGauge near = new FurnitureGauge(), far = new FurnitureGauge();
                if (!new FurnitureForms(near).Body(kind, look)) continue;
                new FurnitureForms(new FarPen(far)).Body(kind, look);
                check(far.Stuffs.IsSubsetOf(near.Stuffs), $"먼 모습 {kind} [{form}]: 가까운 모습에 없는 겉면 {string.Join(", ", far.Stuffs.Except(near.Stuffs))}");
            }

        // 정점에 물체 좌표의 매인 점을 적은 셰이더는 엔진이 그물을 합치면 안 된다
        const string Shaders = "GAME/Assets/Art/Shaders/Resources";
        var dir = new DirectoryInfo(Directory.GetCurrentDirectory());
        while (dir != null && !Directory.Exists(Path.Combine(dir.FullName, Shaders))) dir = dir.Parent;
        if (dir == null) { Console.WriteLine("셰이더 폴더를 찾지 못해 묶어 그리기 검사를 건너뜀"); return; }
        foreach (var f in Directory.GetFiles(Path.Combine(dir.FullName, Shaders), "*.shader"))
        {
            string text = File.ReadAllText(f);
            if (text.Contains("pivot : TEXCOORD")) check(text.Contains("\"DisableBatching\"=\"True\""), Path.GetFileName(f) + ": 매인 점을 쓰는데 묶어 그리기를 막지 않음");
        }
    }
}
