// 미리 보기: 주인공과 동료가 걸친 장비. 인형 적는 법은 doll_view.sh 첫머리의 "me:".
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Dollcov.Core.Appearance;
using Dollcov.Core.Items;
using Dollcov.Game;
using UnityEngine;

namespace UnityEngine
{
    public class TextAsset : Object { public byte[] bytes; }
    public static class Debug { public static void LogWarning(object o) => Console.WriteLine(o); public static void LogError(object o) => Console.WriteLine(o); }
    public static class Resources
    {
        public static T Load<T>(string name) where T : class
        {
            string f = Path.Combine(Environment.GetEnvironmentVariable("AVATARS") ?? "", name + ".bytes");
            return File.Exists(f) ? new TextAsset { bytes = File.ReadAllBytes(f) } as T : null;
        }
        public static void UnloadAsset(Object o) { }
    }
}

static class WornLook
{
    /// <summary>"me" 인형: 체형은 기본, 완성형 외형 이름표, "r숫자"(무작위), 또는 "부위=모양/부위=모양".</summary>
    public static DollVisual Build(string who, string wear, System.Random rng)
    {
        BodyPreset b = BodyPreset.PlayerDefault();
        if (who.StartsWith("r") && int.TryParse(who.Substring(1), out int seed)) 
        {
            var r = new System.Random(seed);
            foreach (var g in BodyRegions.All)
            {
                var list = BodyDatabase.ShapesOf(g.Id, true);
                if (list.Count > 0) b.SetShape(g.Id, list[r.Next(list.Count)].Id);
                foreach (var q in g.Params) b.SetParam(q.Key, q.Min + (q.Max - q.Min) * (float)r.NextDouble());
            }
        }
        else if (AvatarDatabase.Get(who) != null) b.Avatar = who;
        else
            foreach (var kv in who.Split('/').Where(x => x.Contains('=')))
            {
                var q = kv.Split('=');
                if (float.TryParse(q[1], System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out float f)) b.SetParam(q[0], f);
                else b.SetShape(q[0], q[1]);
            }
        var set = Outfit.Default();
        if (who.Contains("head_")) set.Set(OutfitSlot.Head, who.Split('/').First(x => x.StartsWith("head_")));
        var v = DollVisual.Build(new GameObject("주인공").transform, null, b, DollVisual.PlayerPalette(0, set));
        Wear(v, wear);
        return v;
    }

    public static void Wear(DollVisual v, string wear)
    {
        ItemDefinition bag = null, body = null, head = null, feet = null;
        foreach (var id in wear.Split('+').Where(x => x != ""))
        {
            var d = ItemDatabase.Get(id == "bag_big" ? "bag_tactical" : id);
            if (d == null) throw new Exception("모르는 물건 " + id);
            if (id == "bag_big") d = new ItemDefinition { Id = "bag_big", Color = 0x5A4A5E, Backpack = new BackpackStats { GridWidth = 7, GridHeight = 7 } };
            if (d.Backpack != null) bag = d; else if (d.Armor.Slot == ArmorSlot.Head) head = d; else if (d.Armor.Slot == ArmorSlot.Feet) feet = d; else body = d;
        }
        v.SetWorn(bag, body, head, feet);
    }
}
