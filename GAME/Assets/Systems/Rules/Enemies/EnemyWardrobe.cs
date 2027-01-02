using System.Collections.Generic;
using Dollcov.Core.Items;

namespace Dollcov.Core.Enemies
{
    /// <summary>겉옷의 재단. 모두 몸을 덮는 작업복과 군용 차림이다.</summary>
    public enum CoatCut
    {
        /// <summary>야전 상의: 깃, 가슴 주머니, 허리 아래까지 오는 자락</summary>
        Field,
        /// <summary>위아래가 붙은 작업복: 반사 띠</summary>
        Work,
        /// <summary>경비 제복: 셔츠 깃, 어깨 장식, 단추</summary>
        Guard,
        /// <summary>두건 달린 두꺼운 면 웃옷</summary>
        Hoodie,
        /// <summary>두꺼운 겨울 겉옷: 긴 자락, 털 깃</summary>
        Parka,
        /// <summary>비옷: 번들거리는 긴 자락</summary>
        Rain,
    }

    public enum HatKind { None, Cap, Beanie, HardHat, FurHat, Boonie, PeakedCap, Kerchief, Hood, Helmet }

    /// <summary>신발의 모양. 방어구 신발을 신었으면 늘 Combat 이다.</summary>
    public enum BootKind { Work, Rubber, Combat }

    /// <summary>탄을 넣은 주머니. 들고 있는 총의 종류를 따른다.</summary>
    public enum PouchKind { None, Pistol, Smg, Rifle, Sniper, Shell, Box }

    /// <summary>한 지도에 있는 적 무리 하나의 옷장 (지도마다 여러 무리가 구역을 나눠 가진다).</summary>
    public sealed class OutfitBand
    {
        public string Name;
        public CoatCut Coat;
        public int[] Coats, Pants;
        /// <summary>쓰는 모자들. 하나를 고른다 (None 도 넣을 수 있다).</summary>
        public HatKind[] Hats;
        public int[] HatColors;
        /// <summary>깃과 띠의 색, 장갑 색, 구두 색.</summary>
        public int Trim = 0xC8C4B8, Glove = 0x3A3632, Shoe = 0x3A3028;
        public BootKind Boots = BootKind.Work;
        /// <summary>왼팔 완장 색. 음수면 없음.</summary>
        public int Armband = -1;
        /// <summary>목도리 색들 (비면 두르지 않는다)와 두를 확률 0~100.</summary>
        public int[] Scarves;
        public int ScarfChance = 100;
        /// <summary>저격수의 위장 덮개 색.</summary>
        public int Cloak = 0x5A6040;
    }

    /// <summary>차림을 정할 때 보는 것: 누구이고, 무엇을 실제로 지녔는가.</summary>
    public struct EnemyKit
    {
        public EnemyKind Kind;
        public ItemInstance Weapon, Melee, Body, Head, Feet;
        public int Grenades;
    }

    /// <summary>적 하나의 정해진 차림. 색은 0xRRGGBB, 음수면 없음. 모양은 Actors/DollVisual.Dress*.cs 가 만든다.</summary>
    public sealed class EnemyOutfit
    {
        public EnemyKind Kind;
        public string Band;
        public CoatCut Coat;
        public int CoatColor, PantsColor, TrimColor, ScarfColor = -1, ArmbandColor = -1, GloveColor, HatColor, CloakColor;
        public HatKind Hat;
        public BootKind Boots;
        public int BootColor;
        /// <summary>실제로 입은 방어구의 등급 (0 이면 입지 않음)과 그 물건의 색.</summary>
        public int VestTier, VestColor, HelmetTier, HelmetColor, BootTier;
        public PouchKind Pouch;
        /// <summary>수류탄 주머니 수. 지닌 수와 같다.</summary>
        public int Grenades;
        /// <summary>총을 꽂는 집(권총을 든 적), 허리의 짧은 칼집, 등에 멘 긴 칼집.</summary>
        public bool Holster, Sheath, LongSheath;
        public bool KneePads, Radio, SideBag;
        /// <summary>멀리서 보이는 표시. 정예와 우두머리: 높은 안테나와 깃발, 저격수: 너덜너덜한 덮개, 가위 인형: 흰 앞치마, 폭탄 인형: 누빈 옷과 빗금 띠.</summary>
        public bool Antenna, Cloak, Apron, Quilted, Regal;
    }

    /// <summary>
    /// 적의 옷장. 지도마다 무리 몇이 있고, 선 자리로 무리를, 선 자리와 갈래로 그 안의 색과 모자를 고른다.
    /// 배치와 싸움의 난수를 건드리지 않도록 난수를 받지 않고 자리에서 셈한다 (같은 자리, 같은 갈래면 늘 같은 차림).
    /// 겉모습만 정한다. 방어구와 주머니는 실제로 지닌 것만 그린다.
    /// </summary>
    public static class EnemyWardrobe
    {
        /// <summary>한 무리가 차지하는 구역의 한 변(미터).</summary>
        public const float BandArea = 80f;

        static readonly Dictionary<string, List<OutfitBand>> s_Maps = new Dictionary<string, List<OutfitBand>>();
        static readonly List<OutfitBand> s_Plain = new List<OutfitBand>
        {
            new OutfitBand { Name = "떠돌이", Coat = CoatCut.Field, Coats = new[] { 0x5C5A4C }, Pants = new[] { 0x3E3C38 }, Hats = new[] { HatKind.None, HatKind.Cap }, HatColors = new[] { 0x4A4840 } },
        };

        public static void Register(string mapId, params OutfitBand[] bands) => s_Maps[mapId] = new List<OutfitBand>(bands);
        public static void Clear() => s_Maps.Clear();

        /// <summary>그 지도의 무리들. 등록하지 않은 지도(모드)는 떠돌이 한 무리.</summary>
        public static IReadOnlyList<OutfitBand> Bands(string mapId)
            => mapId != null && s_Maps.TryGetValue(mapId, out var l) && l.Count > 0 ? l : s_Plain;

        static uint Mix(uint h, int v)
        {
            unchecked
            {
                h ^= (uint)v;
                h *= 0x9E3779B1u;
                h ^= h >> 15;
                h *= 0x85EBCA77u;
                return h ^ (h >> 13);
            }
        }

        static int Cell(float v, float size) => (int)System.Math.Floor(v / size);

        /// <summary>그 자리를 차지한 무리.</summary>
        public static OutfitBand BandAt(string mapId, float x, float z)
        {
            var all = Bands(mapId);
            uint h = Mix(Mix(Mix(17u, mapId?.Length ?? 0), Cell(x, BandArea)), Cell(z, BandArea));
            return all[(int)(h % (uint)all.Count)];
        }

        static int Dark(int rgb, float k)
        {
            int C(int s) => (int)(((rgb >> s) & 255) * k);
            return (C(16) << 16) | (C(8) << 8) | C(0);
        }

        static int Tier(ItemInstance i) => i == null ? 0 : (int)i.Def.Tier;

        /// <summary>적의 차림을 정한다.</summary>
        public static EnemyOutfit Pick(string mapId, float x, float z, EnemyKit kit)
        {
            var b = BandAt(mapId, x, z);
            uint h = Mix(Mix(Mix(91u, (int)System.Math.Round(x * 50f)), (int)System.Math.Round(z * 50f)), (int)kit.Kind);
            int step = 0;
            int Roll(int n) { h = Mix(h, ++step); return (int)((h >> 4) % (uint)n); }
            int Of(int[] a) => a == null || a.Length == 0 ? -1 : a[Roll(a.Length)];

            var o = new EnemyOutfit
            {
                Kind = kit.Kind, Band = b.Name, Coat = b.Coat, CoatColor = Of(b.Coats), PantsColor = Of(b.Pants), TrimColor = b.Trim, GloveColor = b.Glove,
                Hat = b.Hats == null || b.Hats.Length == 0 ? HatKind.None : b.Hats[Roll(b.Hats.Length)], HatColor = Of(b.HatColors), Boots = b.Boots, BootColor = b.Shoe, ArmbandColor = b.Armband, CloakColor = b.Cloak,
            };
            int scarf = Of(b.Scarves);
            if (Roll(100) < b.ScarfChance) o.ScarfColor = scarf;
            o.KneePads = Roll(100) < 25;
            o.Radio = Roll(100) < 15;
            o.SideBag = Roll(100) < 35;

            // 실제로 지닌 것
            o.VestTier = Tier(kit.Body);
            if (o.VestTier > 0) o.VestColor = kit.Body.Def.Color;
            o.HelmetTier = Tier(kit.Head);
            if (o.HelmetTier > 0) { o.Hat = HatKind.Helmet; o.HelmetColor = kit.Head.Def.Color; }
            o.BootTier = Tier(kit.Feet);
            if (o.BootTier > 0) { o.Boots = BootKind.Combat; o.BootColor = kit.Feet.Def.Color; }
            o.Pouch = PouchFor(kit.Weapon?.Def);
            o.Holster = o.Pouch == PouchKind.Pistol;
            o.Grenades = kit.Grenades;
            var melee = kit.Melee?.Def.Melee;
            if (melee != null && melee.Kind != MeleeKind.Fist)
            {
                if (melee.Role == WeaponRole.Primary) o.LongSheath = true; else o.Sheath = true;
            }

            switch (kit.Kind)
            {
                case EnemyKind.Sniper:
                    o.Cloak = true;
                    if (o.HelmetTier == 0) { o.Hat = HatKind.Hood; o.HatColor = b.Cloak; }
                    o.ArmbandColor = -1;
                    o.SideBag = true;
                    break;
                case EnemyKind.Elite:
                    // 무리의 옷 그대로지만 짙고, 붉은 완장과 안테나 깃발로 알아본다
                    o.CoatColor = Dark(o.CoatColor, 0.55f);
                    o.PantsColor = Dark(o.PantsColor, 0.6f);
                    o.ArmbandColor = 0xC8242C;
                    o.ScarfColor = -1;
                    o.GloveColor = 0x1E1C1C;
                    o.Antenna = o.Radio = o.KneePads = true;
                    o.SideBag = false;
                    break;
                case EnemyKind.Boss:
                    o.Regal = o.Antenna = true;
                    o.Coat = CoatCut.Guard;
                    o.CoatColor = 0x1F1429;
                    o.PantsColor = 0x15141A;
                    o.TrimColor = 0xD9B24D;
                    o.GloveColor = 0xEDE8E0;
                    o.ArmbandColor = 0xC8242C;
                    o.ScarfColor = -1;
                    o.KneePads = o.Radio = o.SideBag = false;
                    break;
                case EnemyKind.Rusher:
                    o.Apron = true;
                    if (o.Coat == CoatCut.Parka || o.Coat == CoatCut.Rain) o.Coat = CoatCut.Hoodie; // 앞치마가 긴 자락에 묻히지 않게
                    if (o.HelmetTier == 0) { o.Hat = HatKind.Kerchief; o.HatColor = 0xB8323A; }
                    o.ArmbandColor = -1;
                    o.KneePads = o.Radio = o.SideBag = false;
                    break;
                case EnemyKind.Bomber:
                    o.Quilted = true;
                    if (o.HelmetTier == 0) { o.Hat = HatKind.Hood; o.HatColor = 0xC8641E; }
                    o.ArmbandColor = -1;
                    o.ScarfColor = -1;
                    o.KneePads = o.Radio = o.SideBag = false;
                    break;
            }
            return o;
        }

        /// <summary>총에 맞는 탄 주머니.</summary>
        public static PouchKind PouchFor(ItemDefinition gun)
        {
            if (gun?.Weapon == null) return PouchKind.None;
            switch (gun.Weapon.Class)
            {
                case WeaponClass.HG: return PouchKind.Pistol;
                case WeaponClass.SMG: return PouchKind.Smg;
                case WeaponClass.SG: return PouchKind.Shell;
                case WeaponClass.MG: return PouchKind.Box;
                case WeaponClass.SR: case WeaponClass.DMR: return PouchKind.Sniper;
                default: return PouchKind.Rifle;
            }
        }
    }
}
