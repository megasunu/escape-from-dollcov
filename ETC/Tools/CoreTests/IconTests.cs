using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using Dollcov.Core.Icons;
using Dollcov.Core.Items;

/// <summary>물건 그림: 기본 물건마다 서로 다른 그림이 있는지, 모드 물건과 모르는 물건의 차례, 부착물이 보이는지, 크기와 시간이 넘치지 않는지.</summary>
static class IconTests
{
    public static void Run(Action<bool, string> Check)
    {
        var keys = new Dictionary<string, string>();
        var looks = new Dictionary<string, string>();
        long bytes = 0;
        foreach (var d in ItemDatabase.All)
        {
            string key = ItemPicture.KeyOf(d);
            Check(key != null, "그림이 있음: " + d.Id);
            if (key == null) continue;
            Check(keys.TryAdd(key, d.Id), "그림이 겹치지 않음: " + d.Id + " " + key);
            var im = ItemPicture.Make(d);
            Check(im != null && im.Pixels.Length == im.Width * im.Height * 4, "그림을 만듦: " + d.Id);
            if (im == null) continue;
            bytes += im.Pixels.Length;
            Check(im.Width <= 280 && im.Height <= 170 && im.Width >= 20 && im.Height >= (d.Melee != null ? 14 : 20), $"그림 크기 {d.Id} {im.Width}×{im.Height}");
            int solid = 0, rim = 0; float light = 0f;
            for (int i = 0; i < im.Pixels.Length; i += 4)
            {
                if (im.Pixels[i + 3] > 200) { solid++; light += Math.Max(im.Pixels[i], Math.Max(im.Pixels[i + 1], im.Pixels[i + 2])); }
                int x = i / 4 % im.Width, y = i / 4 / im.Width;
                if ((x == 0 || y == 0 || x == im.Width - 1 || y == im.Height - 1) && im.Pixels[i + 3] > 40) rim++;
            }
            Check(solid > im.Width * im.Height * 0.12f, "그림이 비지 않음: " + d.Id);
            Check(light / solid > 62f, $"어두운 칸에서도 보임: {d.Id} {light / solid:0}");
            Check(rim == 0, "테두리가 잘리지 않음: " + d.Id);
            Check(looks.TryAdd(Convert.ToBase64String(System.Security.Cryptography.SHA1.Create().ComputeHash(im.Pixels)), d.Id), "점까지 같은 그림이 없음: " + d.Id);
        }
        Check(bytes * 4 / 3 < 7 * 1024 * 1024, "모든 그림의 기억 7MB 아래: " + bytes * 4 / 3 / 1024 + "KB");

        // 모드 물건: 낯선 이름표라도 갈래와 성능과 이름으로 고르고, 모르는 것은 갈래 그림(null)
        string Of(ItemCategory c, string name, Action<ItemDefinition> set = null) { var d = new ItemDefinition { Id = "mod_x", Name = name, Category = c }; set?.Invoke(d); return ItemPicture.NameOf(d); }
        Check(Of(ItemCategory.Food, "호밀빵") == "bread", "모드 빵");
        Check(Of(ItemCategory.Food, "이상한 것", d => d.Medical = new MedicalStats { Hydration = 20 }) == "water", "모드 음료");
        Check(Of(ItemCategory.Medical, "약", d => d.Medical = new MedicalStats { FixesFracture = true }) == "splint", "모드 부목");
        Check(Of(ItemCategory.Ammo, "새 탄", d => d.Ammo = new AmmoStats { Caliber = "45", Kind = AmmoKind.Tracer }) == "round9:Tracer", "모드 권총탄");
        Check(Of(ItemCategory.Ammo, "새 탄", d => d.Ammo = new AmmoStats { Caliber = "545" }) == "round556:Standard", "모드 소총탄");
        Check(Of(ItemCategory.Attachment, "새 소음기", d => d.Attachment = new AttachmentStats { Slot = AttachmentSlot.Muzzle, NoiseMul = 0.4f }) == "suppressor", "모드 소음기");
        Check(Of(ItemCategory.Armor, "새 조끼", d => d.Tier = (ItemTier)5) == "vest3", "모드 방탄복");
        foreach (ItemCategory c in Enum.GetValues(typeof(ItemCategory)))
        {
            var d = new ItemDefinition { Id = null, Name = null, Category = c };
            string n = ItemPicture.NameOf(d); // 성능도 이름도 없는 물건에서 멈추지 않는다
            Check(n == null == (ItemPicture.Make(d) == null), "빈 물건: " + c);
        }
        Check(Of(ItemCategory.Material, "모르는 것") == null && Of(ItemCategory.Valuable, "모르는 것") == null, "모르는 물건은 갈래 그림");

        // 부착물을 달면 그림이 달라지고 떼면 돌아온다
        var gun = ItemDatabase.Create("wpn_ar_t2");
        string bare = ItemPicture.KeyOf(gun.Def, gun);
        var scope = ItemDatabase.Create("att_scope");
        var before = ItemPicture.Make(gun.Def, gun);
        gun.Attach(scope);
        var after = ItemPicture.Make(gun.Def, gun);
        Check(ItemPicture.KeyOf(gun.Def, gun) != bare && !before.Pixels.SequenceEqual(after.Pixels), "조준경을 단 총");
        gun.Detach(AttachmentSlot.Optic);
        Check(ItemPicture.KeyOf(gun.Def, gun) == bare, "떼면 본디 그림");

        // 그림이 달라지는 물건은 열쇠도 달라야 한다: 같으면 먼저 본 것의 그림을 함께 쓴다 (빛깔과 등급이 같은 모드 투척물과 총)
        void Apart(string what, Func<int, ItemDefinition> make)
        {
            ItemDefinition x = make(0), y = make(1);
            Check(!ItemPicture.Make(x).Pixels.SequenceEqual(ItemPicture.Make(y).Pixels) && ItemPicture.KeyOf(x) != ItemPicture.KeyOf(y), "그림이 다르면 열쇠도 다름: " + what);
        }
        Apart("파편과 연막", k => new ItemDefinition { Id = "mod_t" + k, Category = ItemCategory.Throwable, Color = 0x556644, Throwable = new ThrowableStats { Smoke = k == 1 } });
        Apart("연막과 섬광", k => new ItemDefinition { Id = "mod_t" + k, Category = ItemCategory.Throwable, Color = 0x556644, Throwable = new ThrowableStats { Smoke = k == 0, Flash = k == 1 } });
        Apart("한 줄 총과 두 줄 총", k => new ItemDefinition { Id = "mod_g" + k, Category = ItemCategory.Weapon, Color = gun.Def.Color, Tier = gun.Def.Tier, Width = gun.Def.Width, Height = 1 + k, Weapon = gun.Def.Weapon });

        // 같은 물건은 늘 같은 그림
        var can = ItemDatabase.Get("food_can");
        Check(ItemPicture.Make(can).Pixels.SequenceEqual(ItemPicture.Make(can).Pixels), "되풀이해도 같음");
    }
}
