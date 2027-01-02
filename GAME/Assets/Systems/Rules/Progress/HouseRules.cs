using System;
using System.Collections.Generic;

namespace Dollcov.Core.Progress
{
    /// <summary>작은 집의 갈래. 지도마다 한눈에 다르게 보이도록 벽과 창, 현관, 처마가 모두 갈래를 따른다.</summary>
    public enum HouseStyle
    {
        None,
        /// <summary>숲의 통나무집</summary>
        Log,
        /// <summary>막돌을 쌓은 집</summary>
        Stone,
        /// <summary>습지의 말뚝 집</summary>
        Stilt,
        /// <summary>비행장의 함석 막사</summary>
        Tin,
        /// <summary>눈밭의 벽돌 숙소와 난방실</summary>
        Barrack,
        /// <summary>휴양지의 방갈로</summary>
        Bungalow,
        /// <summary>주거지의 벽돌집</summary>
        Town,
        /// <summary>공업 지대의 벽돌 창고</summary>
        Works,
        /// <summary>도심의 작은 가게</summary>
        Corner,
    }

    /// <summary>벽과 지붕의 재질 (게임의 Surf 와 이름이 같다).</summary>
    public enum HouseSkin { Plaster, Brick, Wood, Metal, Concrete, Rock, RoofTile, Bark }

    /// <summary>집 한 채의 칠.</summary>
    public sealed class HousePaint
    {
        public HouseSkin Wall, Roof;
        public Tint Body, Band, Trim, Frame, Tile, Accent;
    }

    /// <summary>벽에 다는 것과 벽에 기댄 것의 갈래.</summary>
    public enum HouseKind { Firewood, Barrel, Ladder, Oars, Floats, Sandbags, Shovel, Cans, Board, Pots, Bike, Pallet, Bottles, Tires, Crates, Menu, Wheel, Hooks, Crumble }

    public sealed class HousePart
    {
        public HouseKind Kind;
        public float U, Y, W, H, Deep;
        public int Seed;
        public FacadeRect Rect => FacadeRect.At(U, Y, W, H);
    }

    /// <summary>창 하나의 꾸밈.</summary>
    public sealed class HouseWindow
    {
        public FacadeRect Pane;
        /// <summary>왼쪽·오른쪽 덧문을 달 자리가 있는지.</summary>
        public bool Left, Right;
        /// <summary>판자로 막은 창, 금 간 유리, 창턱의 화분.</summary>
        public bool Boarded, Cracked, Flowers;
        /// <summary>가게 창 위의 천막.</summary>
        public bool Awning;
        public int Seed;
        /// <summary>꾸밈이 차지하는 네모.</summary>
        public FacadeRect Room;
    }

    /// <summary>바깥벽 한 토막에 그릴 것.</summary>
    public sealed class HouseFace
    {
        public FacadeWall Wall;
        public HouseStyle Style;
        public HousePaint Paint;
        public float BandH;
        public int Seed;
        public readonly List<HouseWindow> Windows = new List<HouseWindow>();
        public readonly List<HousePart> Parts = new List<HousePart>();
    }

    /// <summary>
    /// 보통 집과 작은 건물의 바깥을 정하는 규칙. 모두 겉모습이고 건물 자리에서 셈한 값만 쓰므로 설계도도 지도의 난수도 바뀌지 않는다.
    /// 벽에 기댄 것은 사람이 지나가며 파묻히지 않게 얕게(<see cref="FacadeRules.Shallow"/>) 두고, 창과 문과 상자 앞은 비운다.
    /// </summary>
    public static class HouseRules
    {
        /// <summary>이보다 넓거나 높은 것은 큰 건물이라 다루지 않는다.</summary>
        public const float MaxArea = 130f, MaxHeight = 3.6f;
        /// <summary>창 둘레에 덧문이 차지하는 너비와, 현관이 문 옆으로 나가는 너비.</summary>
        public const float Shutter = 0.5f, PorchSide = 0.5f, PorchDeep = 1.3f;

        public static bool Small(PlanBuilding b)
            => (b.X1 - b.X0) * (b.Z1 - b.Z0) <= MaxArea && b.Height <= MaxHeight && b.Look != PlanLook.Glasshouse && b.Look != PlanLook.Chapel;

        /// <summary>place 는 집이 선 구역, map 은 지도 전체의 성격이다.</summary>
        public static HouseStyle StyleOf(PlanBuilding b, MapLayout place, MapLayout map)
        {
            if (!Small(b)) return HouseStyle.None;
            // 휴양지를 두른 숲의 오두막도 손님방이다
            if (map == MapLayout.Resort && place == MapLayout.Woods && b.Look == PlanLook.Cabin) return HouseStyle.Bungalow;
            bool iron = b.Look == PlanLook.Metal || b.Look == PlanLook.Factory;
            switch (place)
            {
                case MapLayout.Woods: return b.Look == PlanLook.Stone ? HouseStyle.Stone : iron ? HouseStyle.Works : HouseStyle.Log;
                case MapLayout.Marsh: return b.Look == PlanLook.Stone || b.Look == PlanLook.Brick ? HouseStyle.Stone : HouseStyle.Stilt;
                case MapLayout.Snow: return b.Look == PlanLook.Brick ? HouseStyle.Barrack : HouseStyle.Tin;
                case MapLayout.Resort: return b.Look == PlanLook.Stone ? HouseStyle.Stone : iron || b.Look == PlanLook.Lab || b.Look == PlanLook.Hospital || b.Look == PlanLook.Office ? HouseStyle.Works : HouseStyle.Bungalow;
                case MapLayout.Residential: return iron ? HouseStyle.Works : b.Look == PlanLook.Shop ? HouseStyle.Corner : HouseStyle.Town;
                case MapLayout.Downtown: return b.Look == PlanLook.Cabin ? HouseStyle.Log : b.Look == PlanLook.Villa ? HouseStyle.Town : iron ? HouseStyle.Works : HouseStyle.Corner;
                default: return HouseStyle.Works;
            }
        }

        /// <summary>벽의 결이 겉면에서 나온 만큼: 그 위에 붙는 벽보와 물때를 이만큼 밀어낸다.</summary>
        public static float Relief(HouseStyle s) => s == HouseStyle.Log || s == HouseStyle.Stone ? 0.024f : s == HouseStyle.Bungalow || s == HouseStyle.Stilt ? 0.01f : 0f;

        /// <summary>벽에 붙은 상자에서 벽에 묻힌 뒷면과 땅에 닿은 밑면은 보이지 않으므로 그리지 않는다. 모서리 밖으로 나간 통나무 끝처럼 벽 뒤로 물러난 것은 다 그린다.</summary>
        public static (bool back, bool bottom) Buried(WallPoint at, float high, float deep)
            => (at.O - deep * 0.5f <= 0.02f && at.O + deep * 0.5f > 0f, at.Y - high * 0.5f <= 0.011f);

        static Tint T(float r, float g, float b) => new Tint(r, g, b);
        static readonly Tint White = T(0.86f, 0.84f, 0.78f);

        /// <summary>집의 칠. old 는 건물 갈래의 원래 칠로, 지붕이 평평한지처럼 바꾸지 않는 것은 그대로 둔다.</summary>
        public static HousePaint PaintOf(PlanBuilding b, HouseStyle s, MapLayout place)
        {
            int k = FacadeRules.SeedOf(b, 1203);
            Tint Of(params Tint[] l) => l[k % l.Length];
            Tint Also(params Tint[] l) => l[k / 7 % l.Length];
            var p = new HousePaint { Roof = HouseSkin.RoofTile };
            switch (s)
            {
                case HouseStyle.Log:
                    p.Wall = HouseSkin.Wood; p.Roof = HouseSkin.Wood;
                    p.Body = Of(T(0.47f, 0.31f, 0.19f), T(0.55f, 0.39f, 0.24f), T(0.39f, 0.28f, 0.2f), T(0.51f, 0.34f, 0.23f));
                    p.Band = T(0.43f, 0.42f, 0.39f); p.Trim = T(0.31f, 0.21f, 0.14f); p.Frame = T(0.67f, 0.51f, 0.33f);
                    p.Tile = Also(T(0.36f, 0.28f, 0.2f), T(0.3f, 0.29f, 0.25f), T(0.33f, 0.34f, 0.22f)); p.Accent = Also(T(0.56f, 0.2f, 0.16f), T(0.2f, 0.36f, 0.27f), T(0.72f, 0.53f, 0.22f));
                    break;
                case HouseStyle.Stone:
                    p.Wall = HouseSkin.Rock;
                    p.Body = place == MapLayout.Marsh ? Of(T(0.4f, 0.41f, 0.36f), T(0.44f, 0.4f, 0.34f)) : place == MapLayout.Resort ? T(0.68f, 0.62f, 0.52f) : Of(T(0.5f, 0.5f, 0.48f), T(0.53f, 0.49f, 0.43f), T(0.45f, 0.47f, 0.48f));
                    p.Band = p.Body * 0.72f; p.Trim = p.Body * 1.18f; p.Frame = T(0.37f, 0.28f, 0.2f); p.Tile = T(0.4f, 0.4f, 0.39f); p.Accent = T(0.3f, 0.36f, 0.19f);
                    break;
                case HouseStyle.Stilt:
                    p.Wall = HouseSkin.Wood; p.Roof = HouseSkin.Metal;
                    p.Body = Of(T(0.47f, 0.46f, 0.41f), T(0.42f, 0.45f, 0.42f), T(0.5f, 0.45f, 0.37f), T(0.4f, 0.47f, 0.46f));
                    p.Band = T(0.15f, 0.16f, 0.13f); p.Trim = T(0.33f, 0.31f, 0.27f); p.Frame = Also(T(0.36f, 0.5f, 0.5f), T(0.62f, 0.58f, 0.48f), T(0.5f, 0.3f, 0.22f));
                    p.Tile = Of(T(0.5f, 0.32f, 0.22f), T(0.46f, 0.41f, 0.36f), T(0.55f, 0.37f, 0.23f)); p.Accent = Also(T(0.74f, 0.36f, 0.18f), T(0.24f, 0.44f, 0.47f), T(0.78f, 0.66f, 0.3f));
                    break;
                case HouseStyle.Tin:
                    p.Wall = HouseSkin.Metal;
                    p.Body = Of(T(0.41f, 0.46f, 0.36f), T(0.5f, 0.54f, 0.55f), T(0.38f, 0.45f, 0.49f));
                    p.Band = T(0.34f, 0.35f, 0.33f); p.Trim = T(0.28f, 0.31f, 0.28f); p.Frame = T(0.2f, 0.22f, 0.22f); p.Tile = T(0.42f, 0.45f, 0.45f); p.Accent = Also(T(0.8f, 0.45f, 0.16f), T(0.76f, 0.64f, 0.24f));
                    break;
                case HouseStyle.Barrack:
                    p.Wall = HouseSkin.Brick;
                    p.Body = Of(T(0.44f, 0.3f, 0.27f), T(0.5f, 0.38f, 0.33f)); p.Band = T(0.38f, 0.39f, 0.4f); p.Trim = T(0.62f, 0.62f, 0.6f); p.Frame = T(0.22f, 0.3f, 0.33f); p.Tile = T(0.3f, 0.32f, 0.34f); p.Accent = T(0.76f, 0.64f, 0.24f);
                    break;
                case HouseStyle.Bungalow:
                    p.Wall = HouseSkin.Wood; p.Roof = HouseSkin.Bark;
                    p.Body = Of(T(0.88f, 0.84f, 0.72f), T(0.58f, 0.78f, 0.76f), T(0.89f, 0.7f, 0.56f), T(0.84f, 0.86f, 0.84f));
                    p.Band = T(0.5f, 0.36f, 0.23f); p.Trim = T(0.72f, 0.56f, 0.33f); p.Frame = White; p.Tile = Also(T(0.68f, 0.57f, 0.37f), T(0.62f, 0.53f, 0.36f)); p.Accent = Also(T(0.16f, 0.5f, 0.52f), T(0.82f, 0.42f, 0.32f), T(0.2f, 0.4f, 0.6f));
                    break;
                case HouseStyle.Town:
                    p.Wall = HouseSkin.Brick;
                    // 집 이름(노란 집, 파란 집)에 맞는 칠을 벽돌 위에 얹는다
                    p.Body = b.Look == PlanLook.CreamHouse || b.Look == PlanLook.Villa ? Of(T(0.8f, 0.65f, 0.43f), T(0.84f, 0.73f, 0.55f)) : b.Look == PlanLook.BlueHouse ? Of(T(0.44f, 0.55f, 0.66f), T(0.52f, 0.61f, 0.68f)) : b.Look == PlanLook.GreenHouse ? Of(T(0.5f, 0.6f, 0.43f), T(0.57f, 0.65f, 0.5f)) : Of(T(0.64f, 0.34f, 0.26f), T(0.58f, 0.36f, 0.28f), T(0.68f, 0.42f, 0.31f));
                    p.Band = T(0.52f, 0.49f, 0.45f); p.Trim = White; p.Frame = White;
                    p.Tile = b.Look == PlanLook.BlueHouse ? T(0.27f, 0.31f, 0.38f) : b.Look == PlanLook.GreenHouse ? T(0.4f, 0.28f, 0.21f) : Of(T(0.55f, 0.27f, 0.2f), T(0.33f, 0.3f, 0.3f), T(0.48f, 0.25f, 0.2f));
                    p.Accent = Also(T(0.2f, 0.38f, 0.32f), T(0.55f, 0.18f, 0.17f), T(0.22f, 0.3f, 0.46f), T(0.44f, 0.28f, 0.16f));
                    break;
                case HouseStyle.Works:
                {
                    bool clean = place == MapLayout.Hospital || place == MapLayout.Resort;
                    p.Wall = HouseSkin.Brick;
                    p.Body = clean ? T(0.76f, 0.78f, 0.74f) : b.Look == PlanLook.Office ? Of(T(0.62f, 0.54f, 0.42f), T(0.56f, 0.5f, 0.44f)) : Of(T(0.5f, 0.25f, 0.19f), T(0.44f, 0.27f, 0.22f), T(0.55f, 0.31f, 0.22f));
                    p.Band = T(0.36f, 0.35f, 0.34f); p.Trim = clean ? T(0.5f, 0.56f, 0.56f) : T(0.4f, 0.36f, 0.33f); p.Frame = T(0.2f, 0.25f, 0.24f); p.Tile = T(0.3f, 0.29f, 0.3f); p.Accent = clean ? T(0.28f, 0.5f, 0.48f) : Also(T(0.78f, 0.58f, 0.16f), T(0.22f, 0.38f, 0.38f), T(0.62f, 0.26f, 0.16f));
                    break;
                }
                default:
                    p.Wall = b.Look == PlanLook.Brick ? HouseSkin.Brick : b.Look == PlanLook.Stone ? HouseSkin.Concrete : HouseSkin.Plaster;
                    p.Body = b.Look == PlanLook.Brick ? T(0.56f, 0.33f, 0.28f) : b.Look == PlanLook.Stone ? T(0.66f, 0.62f, 0.54f) : Of(T(0.8f, 0.72f, 0.58f), T(0.55f, 0.66f, 0.66f), T(0.78f, 0.55f, 0.48f), T(0.66f, 0.67f, 0.55f), T(0.72f, 0.71f, 0.7f));
                    p.Accent = Also(T(0.6f, 0.2f, 0.18f), T(0.16f, 0.38f, 0.37f), T(0.2f, 0.27f, 0.45f), T(0.68f, 0.47f, 0.17f), T(0.42f, 0.23f, 0.37f));
                    p.Band = p.Accent * 0.72f; p.Trim = T(0.79f, 0.74f, 0.64f); p.Frame = T(0.25f, 0.22f, 0.2f); p.Tile = T(0.31f, 0.29f, 0.3f);
                    break;
            }
            return p;
        }

        // ── 벽 한 토막 ─────────────────────

        static readonly Dictionary<HouseStyle, (HouseKind, int)[]> s_Mix = new Dictionary<HouseStyle, (HouseKind, int)[]>
        {
            [HouseStyle.Log] = new[] { (HouseKind.Firewood, 46), (HouseKind.Barrel, 18), (HouseKind.Ladder, 12), (HouseKind.Wheel, 10), (HouseKind.Hooks, 14) },
            [HouseStyle.Stone] = new[] { (HouseKind.Firewood, 24), (HouseKind.Wheel, 20), (HouseKind.Barrel, 18), (HouseKind.Crumble, 24), (HouseKind.Pots, 14) },
            [HouseStyle.Stilt] = new[] { (HouseKind.Oars, 28), (HouseKind.Floats, 28), (HouseKind.Barrel, 14), (HouseKind.Crumble, 18), (HouseKind.Hooks, 12) },
            [HouseStyle.Tin] = new[] { (HouseKind.Sandbags, 38), (HouseKind.Cans, 24), (HouseKind.Shovel, 24), (HouseKind.Crumble, 14) },
            [HouseStyle.Barrack] = new[] { (HouseKind.Shovel, 30), (HouseKind.Sandbags, 22), (HouseKind.Firewood, 24), (HouseKind.Crumble, 24) },
            [HouseStyle.Bungalow] = new[] { (HouseKind.Board, 32), (HouseKind.Pots, 34), (HouseKind.Hooks, 20), (HouseKind.Crates, 8), (HouseKind.Crumble, 6) },
            [HouseStyle.Town] = new[] { (HouseKind.Pots, 24), (HouseKind.Bike, 24), (HouseKind.Ladder, 12), (HouseKind.Hooks, 14), (HouseKind.Crumble, 16), (HouseKind.Barrel, 10) },
            [HouseStyle.Works] = new[] { (HouseKind.Pallet, 26), (HouseKind.Bottles, 22), (HouseKind.Tires, 20), (HouseKind.Crumble, 22), (HouseKind.Cans, 10) },
            [HouseStyle.Corner] = new[] { (HouseKind.Crates, 24), (HouseKind.Menu, 24), (HouseKind.Bike, 16), (HouseKind.Bottles, 12), (HouseKind.Pots, 12), (HouseKind.Crumble, 14) },
        };

        static (float w, float h, float deep, bool floor) SizeOf(HouseKind k, double a)
        {
            switch (k)
            {
                case HouseKind.Firewood: return (1.1f + (float)a * 0.9f, 1.02f, 0.3f, true);
                case HouseKind.Barrel: return (0.66f, 0.92f, 0.31f, true);
                case HouseKind.Ladder: return (0.56f, 2.3f, 0.3f, true);
                case HouseKind.Oars: return (0.7f, 2.2f, 0.24f, true);
                case HouseKind.Floats: return (0.95f + (float)a * 0.5f, 0.85f, 0.24f, false);
                case HouseKind.Sandbags: return (1.3f + (float)a * 0.8f, 0.66f, 0.32f, true);
                case HouseKind.Shovel: return (0.7f, 1.75f, 0.22f, true);
                case HouseKind.Cans: return (1f, 0.5f, 0.26f, true);
                case HouseKind.Board: return (0.56f, 2.25f, 0.26f, true);
                case HouseKind.Pots: return (1f, 0.74f, 0.32f, true);
                case HouseKind.Bike: return (1.64f, 1.06f, 0.26f, true);
                case HouseKind.Pallet: return (1.2f, 1.12f, 0.3f, true);
                case HouseKind.Bottles: return (0.62f, 1.3f, 0.3f, true);
                case HouseKind.Tires: return (1f, 0.72f, 0.26f, true);
                case HouseKind.Crates: return (0.9f, 0.84f, 0.32f, true);
                case HouseKind.Menu: return (0.58f, 1f, 0.24f, true);
                case HouseKind.Wheel: return (1.04f, 1.04f, 0.18f, true);
                case HouseKind.Hooks: return (0.9f, 0.44f, 0.24f, false);
                default: return (0.7f + (float)a * 0.8f, 0.6f + (float)a * 0.5f, 0.06f, false);
            }
        }

        /// <summary>벽 한 토막의 꾸밈을 정하고, 차지한 네모를 벽의 Taken 에 더한다 (벽 장식이 겹치지 않게). order 는 그 건물에서 몇 번째 토막인지.</summary>
        public static HouseFace Lay(FacadeWall w, HouseStyle style, HousePaint paint, float bandH, int order)
        {
            var f = new HouseFace { Wall = w, Style = style, Paint = paint, BandH = bandH, Seed = FacadeRules.SeedOf(w.Of, 3100 + order) };
            if (style == HouseStyle.None) return f;
            w.Planked = paint.Wall == HouseSkin.Wood || paint.Wall == HouseSkin.Metal;
            var r = new Random(f.Seed);
            float left = -w.Len * 0.5f, right = w.Len * 0.5f;
            var panes = w.Panes();
            bool tall = w.Windows == 2;
            foreach (var p in panes)
            {
                var v = new HouseWindow { Pane = p, Seed = r.Next(100000) };
                bool Side(float u0, float u1)
                {
                    if (tall || u0 < left + 0.05f || u1 > right - 0.05f) return false;
                    var q = new FacadeRect(u0, p.Y0 - 0.05f, u1, p.Y1 + 0.05f);
                    foreach (var t in w.Taken) if (t.Hits(q)) return false;
                    foreach (var o in panes) if (!o.Equals(p) && o.U0 - 0.5f < u1 && o.U1 + 0.5f > u0) return false;
                    return true;
                }
                v.Left = Side(p.U0 - Shutter, p.U0 - 0.1f);
                v.Right = Side(p.U1 + 0.1f, p.U1 + Shutter);
                int roll = r.Next(100);
                int rough = w.Place == MapLayout.Resort ? 5 : w.Place == MapLayout.Marsh || w.Place == MapLayout.Woods ? 20 : 13;
                v.Boarded = roll < rough;
                v.Cracked = !v.Boarded && roll < rough + 18;
                bool under = !tall;
                foreach (var t in w.Taken) if (t.Hits(new FacadeRect(p.U0, 0.6f, p.U1, p.Y0))) under = false;
                v.Flowers = under && !v.Boarded && !w.Snow && r.Next(100) < (style == HouseStyle.Bungalow ? 60 : style == HouseStyle.Town ? 45 : style == HouseStyle.Log || style == HouseStyle.Corner ? 22 : 0);
                v.Room = new FacadeRect(v.Left ? p.U0 - Shutter - 0.04f : p.U0 - 0.22f, p.Y0 - (v.Flowers ? 0.36f : 0.18f), v.Right ? p.U1 + Shutter + 0.04f : p.U1 + 0.22f, Math.Min(w.Height - 0.1f, p.Y1 + (style == HouseStyle.Corner ? 0.62f : 0.34f)));
                v.Awning = style == HouseStyle.Corner && !tall && w.Room > 1.6f && p.Y1 + 0.6f < w.Height - 0.1f && v.Seed % 3 > 0;
                f.Windows.Add(v);
            }
            var busy = new List<FacadeRect>(w.Taken);
            foreach (var v in f.Windows) { busy.Add(v.Room); w.Taken.Add(v.Room); }
            float from = left + (w.DoorLeft ? FacadeRules.DoorMargin : 0.5f), to = right - (w.DoorRight ? FacadeRules.DoorMargin : 0.5f);
            int want = w.Len < 2.4f || w.Room < 1.2f ? 0 : w.Len < 6f ? (r.Next(100) < 62 ? 1 : 0) : 1 + r.Next(2);
            var mix = s_Mix[style];
            for (int tries = 0; want > 0 && tries < 7; tries++)
            {
                int sum = 0;
                foreach (var e in mix) sum += e.Item2;
                int roll = r.Next(sum);
                var kind = mix[0].Item1;
                foreach (var e in mix) { roll -= e.Item2; if (roll < 0) { kind = e.Item1; break; } }
                if (f.Parts.Exists(o => o.Kind == kind)) continue;
                var (pw, ph, deep, floor) = SizeOf(kind, r.NextDouble());
                for (int t = 0; t < 10; t++)
                {
                    if (to - from < pw) break;
                    float u = from + pw * 0.5f + (float)r.NextDouble() * (to - from - pw), top = w.Height - 0.2f;
                    float y = floor ? ph * 0.5f : kind == HouseKind.Hooks ? 2.28f : bandH + 0.06f + ph * 0.5f + (float)r.NextDouble() * Math.Max(0f, Math.Min(top, 2.5f) - ph - bandH - 0.06f);
                    var q = FacadeRect.At(u, y, pw, ph);
                    if (q.Y1 > top) break;
                    bool free = true;
                    foreach (var o in busy) if (o.Hits(q)) { free = false; break; }
                    if (!free) continue;
                    f.Parts.Add(new HousePart { Kind = kind, U = u, Y = y, W = pw, H = ph, Deep = deep, Seed = r.Next(100000) });
                    // 기댄 것 위로 벽보나 배관이 걸치지 않게 조금 넉넉히 비운다
                    var keep = new FacadeRect(q.U0 - 0.1f, q.Y0, q.U1 + 0.1f, q.Y1 + 0.08f);
                    busy.Add(keep); w.Taken.Add(keep);
                    want--;
                    break;
                }
            }
            return f;
        }
    }
}
