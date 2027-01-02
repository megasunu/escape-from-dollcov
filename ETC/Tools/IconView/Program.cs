using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using Dollcov.Core.Icons;
using Dollcov.Core.Items;
using Dollcov.Data;

// 모든 물건의 그림을 엔진 없이 만들어 icons.bin 과 icons.json 으로 내놓고, 갈래별 수와 같은 그림을 쓰는 물건, 만든 시간과 크기를 적는다.
// 사진으로 늘어놓는 것은 view.js.
static class Program
{
    static void Main(string[] args)
    {
        BaseContent.Register();
        var list = new List<(string Id, string Label, ItemDefinition Def, ItemInstance Inst)>();
        foreach (var d in ItemDatabase.All) list.Add((d.Id, d.ShortName ?? d.Name, d, null));
        // 부착물을 단 총 몇 자루와, 모드로 더한 것처럼 이름표가 낯선 물건
        void Gun(string id, params string[] with)
        {
            var it = ItemDatabase.Create(id);
            foreach (var a in with) { var x = ItemDatabase.Create(a); if (it.CanAttach(x)) it.Attach(x); else Console.WriteLine("달 수 없음: " + id + " " + a); }
            list.Add((id + "+", it.Def.ShortName + "+부착", it.Def, it));
        }
        Gun("wpn_hg_t2", "att_dot", "att_suppressor"); Gun("wpn_ar_t2", "att_hg_std", "att_scope", "att_suppressor", "att_fg_vert"); Gun("wpn_ar_t3", "att_holo", "att_mag_drum", "att_ugl");
        Gun("wpn_sr_t3", "att_scope16", "att_barrel_long", "att_bipod"); Gun("wpn_sg_t2", "att_duckbill", "att_stock_cheek"); Gun("wpn_smg_t1", "att_stock_fold", "att_mag", "att_laser");
        foreach (var (n, c, m) in new[] { ("모드 빵", ItemCategory.Food, new MedicalStats { Energy = 10 }), ("모드 음료", ItemCategory.Food, new MedicalStats { Hydration = 10 }), ("모드 약", ItemCategory.Medical, new MedicalStats { PainkillerDuration = 9 }), ("모르는 재료", ItemCategory.Material, null) })
            list.Add(("mod", n, new ItemDefinition { Id = "mod_" + n, Name = n, ShortName = n, Category = c, Medical = m, Color = 0x60A0C0 }, null));

        foreach (var x in list) ItemPicture.Make(x.Def, x.Inst); // 첫 번째는 준비 시간이 섞이므로 버린다
        var times = new List<(double Ms, string Id)>();
        long bytes = 0; var seen = new HashSet<string>();
        using var bin = new BinaryWriter(File.Create(Path.Combine(args[0], "icons.bin")));
        var json = new List<string>();
        foreach (var x in list)
        {
            var sw = Stopwatch.StartNew();
            var im = ItemPicture.Make(x.Def, x.Inst);
            sw.Stop();
            times.Add((sw.Elapsed.TotalMilliseconds, x.Id));
            string key = ItemPicture.KeyOf(x.Def, x.Inst);
            if (im == null) { Console.WriteLine("그림 없음 (갈래 그림): " + x.Id + " " + x.Label); }
            else { if (seen.Add(key)) bytes += im.Pixels.Length * 4L / 3; bin.Write(im.Pixels); }
            var t = new ItemInstance(x.Def, x.Def.MaxStack);
            string low = x.Def.IsStackable ? "×" + x.Def.MaxStack : x.Def.Weapon != null ? x.Def.Weapon.MagazineSize + "/" + x.Def.Weapon.MagazineSize : x.Def.Armor != null && x.Def.Armor.MaxDurability > 0f ? t.Durability + "/" + x.Def.Armor.MaxDurability
                : x.Def.Medical != null && x.Def.Medical.HealPool > 0 ? t.Durability.ToString() : x.Def.Medical != null && x.Def.Medical.Uses > 1 ? t.UsesLeft + "/" + x.Def.Medical.Uses : "";
            json.Add($"{{\"low\":\"{low}\",\"id\":\"{x.Id}\",\"name\":\"{x.Label}\",\"cat\":\"{x.Def.Category}\",\"w\":{x.Def.Width},\"h\":{x.Def.Height},\"c\":{x.Def.Color},\"tier\":{(int)x.Def.Tier},\"iw\":{im?.Width ?? 0},\"ih\":{im?.Height ?? 0}}}");
        }
        File.WriteAllText(Path.Combine(args[0], "icons.json"), "[" + string.Join(",\n", json) + "]");
        foreach (var g in ItemDatabase.All.GroupBy(d => d.Category).OrderBy(g => g.Key))
            Console.WriteLine($"{g.Key,-11} 물건 {g.Count(),3}, 새 그림 {g.Select(d => ItemPicture.KeyOf(d) ?? "갈래").Distinct().Count(),3}");
        foreach (var g in ItemDatabase.All.GroupBy(d => ItemPicture.KeyOf(d)).Where(g => g.Key == null || g.Count() > 1)) Console.WriteLine("같은 그림: " + (g.Key ?? "없음") + " ← " + string.Join(", ", g.Select(d => d.Id)));
        Console.WriteLine($"합계 {list.Count}개, {times.Sum(t => t.Ms):0} ms, 기억 {bytes / 1048576.0:0.00} MB (줄인 그림까지)");
        Console.WriteLine("오래 걸린 것: " + string.Join(", ", times.OrderByDescending(t => t.Ms).Take(8).Select(t => $"{t.Id} {t.Ms:0.0}ms")) + $", 가운데값 {times.Select(t => t.Ms).OrderBy(t => t).ElementAt(times.Count / 2):0.00}ms");
    }
}
