using System;
using System.Collections.Generic;

namespace Dollcov.Core.Progress
{
    /// <summary>총알이나 파편이 닿았을 때 튀는 모습을 가르는 재질.</summary>
    public enum ImpactStuff
    {
        Stone, Brick, Plaster, Ceramic, Metal, Wood, Paper, Glass,
        Grass, Dirt, Sand, Leaf, Straw, Snow, Ice, Water, Cloth, Doll,
    }

    /// <summary>튀는 조각의 생김새.</summary>
    public enum ImpactBit { Chip, Splinter, Shard, Leaf, Rag, Fluff, Drop }

    /// <summary>한 재질의 튀는 모습: 불티, 먼지, 조각 두 가지, 자국의 크기.</summary>
    public sealed class ImpactLook
    {
        /// <summary>불티 수. 0 이면 번쩍임도 없다.</summary>
        public int Sparks;
        public int Puffs;
        /// <summary>먼지가 퍼지는 크기(m)와 짙기.</summary>
        public float PuffSize = 0.4f, PuffAlpha = 0.5f;
        /// <summary>먼지의 색 (빨강·초록·파랑).</summary>
        public float R, G, B;
        public ImpactBit Bit, Bit2;
        public int Bits, Bits2;
        /// <summary>조각의 크기(m), 튀는 빠르기(m/s), 떨어지는 정도(1 이 보통), 공기에 밀리는 정도.</summary>
        public float Size = 0.035f, Speed = 2.6f, Fall = 1f, Drag = 0.3f;
        /// <summary>조각의 색. 둘째 조각은 이보다 <see cref="Tone2"/> 배 밝다.</summary>
        public float Br, Bg, Bb, Tone2 = 1f;
        /// <summary>탄흔의 크기(m). 0 이면 자국이 남지 않는다.</summary>
        public float Hole = 0.075f;

        /// <summary>한 번에 만드는 조각의 수 (번쩍임과 물 동그라미 하나를 넣어서).</summary>
        public int Count => Sparks + Puffs + Bits + Bits2 + 1;
    }

    /// <summary>맞은 땅자리의 바닥: 깔린 바닥 그대로인지, 물·얼음·다리인지.</summary>
    public enum ImpactGround { Floor, Water, Ice, WoodBridge, StoneBridge }

    /// <summary>
    /// 맞은 것의 재질과 튀는 모습을 고르는 규칙. 겉모습에만 쓴다: 엄폐, 관통, 피해, 길찾기, 적의 눈과 귀는 이 값을 보지 않는다.
    /// </summary>
    public static class ImpactRules
    {
        /// <summary>겉면 질감의 이름 → 재질. 모르는 이름은 돌.</summary>
        public static ImpactStuff OfSurface(string surf)
        {
            switch (surf)
            {
                case "Grass": return ImpactStuff.Grass;
                case "Dirt": return ImpactStuff.Dirt;
                case "Plaster": return ImpactStuff.Plaster;
                case "Brick": case "RoofTile": return ImpactStuff.Brick;
                case "Wood": case "Bark": return ImpactStuff.Wood;
                case "Metal": return ImpactStuff.Metal;
                case "Leaf": return ImpactStuff.Leaf;
                default: return ImpactStuff.Stone;
            }
        }

        /// <summary>
        /// 지도 물건을 맞혔을 때의 재질. (x, y, z) 는 물건 기준 자리(m, 바닥 가운데가 0), top 은 윗면을 맞혔는지,
        /// plain 은 물건을 몰라도 아는 겉면의 재질. 창유리처럼 물건의 한 부분만 다른 것은 자리로 가른다.
        /// </summary>
        public static ImpactStuff OfProp(PlanProp kind, float x, float y, float z, bool top, ImpactStuff plain)
        {
            bool Band(float y0, float y1) => !top && y > y0 && y < y1;
            switch (kind)
            {
                // 탈것과 기계의 창
                case PlanProp.Car: return Band(1f, 1.46f) ? ImpactStuff.Glass : ImpactStuff.Metal;
                case PlanProp.Bus: return Band(1.47f, 2.43f) ? ImpactStuff.Glass : ImpactStuff.Metal;
                case PlanProp.Truck: return Band(1.85f, 2.55f) && z > 1.7f ? ImpactStuff.Glass : ImpactStuff.Metal;
                case PlanProp.FireTruck: return Band(1.64f, 2.26f) && z > 1.7f ? ImpactStuff.Glass : ImpactStuff.Metal;
                case PlanProp.SnowPlow: return Band(1.78f, 2.5f) && z > 0.5f && z < 2.2f ? ImpactStuff.Glass : ImpactStuff.Metal;
                case PlanProp.Excavator: return Band(1.58f, 2.82f) && x < 0f && Math.Abs(z) < 0.8f ? ImpactStuff.Glass : ImpactStuff.Metal;
                case PlanProp.Locomotive: return Band(2.5f, 3.3f) && z > -3.2f && z < -2f ? ImpactStuff.Glass : ImpactStuff.Metal;
                case PlanProp.Helicopter: return Band(0.9f, 2.2f) && z > 2f ? ImpactStuff.Glass : ImpactStuff.Metal;
                case PlanProp.PhoneBooth: return Band(0.25f, 2.15f) ? ImpactStuff.Glass : ImpactStuff.Metal;
                case PlanProp.Vending: return Band(0.6f, 1.8f) && z < -0.3f ? ImpactStuff.Glass : ImpactStuff.Metal;
                case PlanProp.Television: return Band(0.6f, 1.12f) ? ImpactStuff.Glass : ImpactStuff.Wood;
                case PlanProp.Arcade: return Band(1.08f, 1.6f) && z < -0.3f ? ImpactStuff.Glass : ImpactStuff.Wood;
                case PlanProp.Capsule: return Band(0.4f, 2f) ? ImpactStuff.Glass : ImpactStuff.Metal;
                case PlanProp.Aquarium: return Band(0.82f, 1.44f) ? ImpactStuff.Glass : top ? ImpactStuff.Water : ImpactStuff.Wood;

                // 천
                case PlanProp.Bed: case PlanProp.BunkBed: return y > 0.38f ? ImpactStuff.Cloth : ImpactStuff.Metal;
                case PlanProp.Sofa: case PlanProp.Tent: case PlanProp.Screen: case PlanProp.Crib: case PlanProp.FallenBalloon: case PlanProp.BigTop: return ImpactStuff.Cloth;
                case PlanProp.Billiard: return top ? ImpactStuff.Cloth : ImpactStuff.Wood;
                case PlanProp.Stall: return top || y > 2.1f ? ImpactStuff.Cloth : ImpactStuff.Wood;

                // 인형
                case PlanProp.Mannequin: case PlanProp.GiantDoll: case PlanProp.DollPile: case PlanProp.DollRack: return ImpactStuff.Doll;

                // 나머지
                case PlanProp.Scarecrow: case PlanProp.HayBale: return ImpactStuff.Straw;
                case PlanProp.Hedge: return ImpactStuff.Leaf;
                case PlanProp.GardenBed: return top ? ImpactStuff.Leaf : ImpactStuff.Wood;
                case PlanProp.Planter: return y > 0.5f ? ImpactStuff.Leaf : ImpactStuff.Ceramic;
                case PlanProp.Boxes: return ImpactStuff.Paper;
                case PlanProp.Bookshelf: return y > 0.15f && !top ? ImpactStuff.Paper : ImpactStuff.Wood;
                case PlanProp.Sandbags: case PlanProp.Sandbox: return ImpactStuff.Sand;
                case PlanProp.GardenWall: return plain == ImpactStuff.Dirt ? ImpactStuff.Sand : plain;   // 모래 자루로 쌓은 담
                case PlanProp.SnowPile: case PlanProp.Snowman: return ImpactStuff.Snow;
                case PlanProp.Toilet: case PlanProp.Sink: case PlanProp.Bathtub: return ImpactStuff.Ceramic;
                case PlanProp.Fountain: return top && y > 0.5f ? ImpactStuff.Water : ImpactStuff.Stone;
                default: return plain;
            }
        }

        /// <summary>넓은 공공 건물의 전시품(<see cref="HallForms"/> 의 v 번째 모습)을 맞혔을 때의 재질. 막는 자리는 예전 물건의 것이지만 보이는 것은 다르다.</summary>
        public static ImpactStuff OfExhibit(PlanProp kind, int v, float y, bool top, ImpactStuff plain)
        {
            switch (kind)
            {
                case PlanProp.Statue:
                    if (y < 1.21f) return plain;   // 밑단과 받침대
                    switch (v)
                    {
                        case 1: case 7: return ImpactStuff.Ceramic;
                        case 2: case 3: return ImpactStuff.Metal;
                        case 4: case 5: return ImpactStuff.Glass;
                        case 6: return ImpactStuff.Cloth;
                        default: return plain;
                    }
                case PlanProp.Capsule: return !top && y > 0.46f && y < 2f ? ImpactStuff.Glass : v % 3 == 0 ? ImpactStuff.Wood : ImpactStuff.Metal;
                // 물이 든 어항이 아니라 그림, 천을 씌운 것, 유리 상자다
                case PlanProp.Aquarium: return y < 0.8f || v == 3 ? ImpactStuff.Wood : v == 6 ? ImpactStuff.Cloth : ImpactStuff.Glass;
                case PlanProp.Mannequin: return v == 5 ? ImpactStuff.Cloth : ImpactStuff.Doll;
                default: return plain;
            }
        }

        /// <summary>맞은 땅자리의 바닥. 다리와 실내가 물보다 먼저다.</summary>
        public static ImpactGround GroundAt(MapPlan plan, float x, float z)
        {
            if (plan == null) return ImpactGround.Floor;
            foreach (var b in plan.Bridges)
                if (x > b.X0 && x < b.X1 && z > b.Z0 && z < b.Z1) return b.Stone ? ImpactGround.StoneBridge : ImpactGround.WoodBridge;
            if (plan.Indoors(x, z, 0f)) return ImpactGround.Floor;
            if (plan.OnIce(x, z, 0f)) return ImpactGround.Ice;
            return plan.InWater(x, z, 0f) ? ImpactGround.Water : ImpactGround.Floor;
        }

        /// <summary>
        /// 땅을 맞혔을 때의 재질. floor 는 깔린 바닥의 재질이다. 눈 지도의 맨땅은 눈이고, 치운 길과 실내는 깔린 바닥 그대로다.
        /// </summary>
        public static ImpactStuff OfGround(MapPlan plan, float x, float z, bool snowy, ImpactStuff floor)
        {
            switch (GroundAt(plan, x, z))
            {
                case ImpactGround.Water: return ImpactStuff.Water;
                case ImpactGround.Ice: return ImpactStuff.Ice;
                case ImpactGround.WoodBridge: return ImpactStuff.Wood;
                case ImpactGround.StoneBridge: return ImpactStuff.Stone;
            }
            bool bare = floor == ImpactStuff.Grass || floor == ImpactStuff.Dirt;
            if (snowy && bare && (plan == null || !plan.Indoors(x, z, 0f) && !plan.OnRoad(x, z, 0f) && !plan.OnPaved(x, z, 0f))) return ImpactStuff.Snow;
            return floor;
        }

        // ── 튀는 모습 ──

        static readonly ImpactLook[] s_Looks = MakeLooks();

        public static ImpactLook Look(ImpactStuff s) => s_Looks[(int)s];

        static ImpactLook[] MakeLooks()
        {
            var l = new ImpactLook[Enum.GetValues(typeof(ImpactStuff)).Length];
            l[(int)ImpactStuff.Stone] = new ImpactLook { Sparks = 4, Puffs = 2, R = 0.66f, G = 0.64f, B = 0.6f, Bit = ImpactBit.Chip, Bits = 5, Br = 0.5f, Bg = 0.49f, Bb = 0.46f };
            l[(int)ImpactStuff.Brick] = new ImpactLook { Sparks = 2, Puffs = 2, PuffAlpha = 0.6f, R = 0.66f, G = 0.45f, B = 0.36f, Bit = ImpactBit.Chip, Bits = 7, Size = 0.045f, Br = 0.56f, Bg = 0.32f, Bb = 0.24f };
            l[(int)ImpactStuff.Plaster] = new ImpactLook { Puffs = 3, PuffSize = 0.55f, PuffAlpha = 0.65f, R = 0.86f, G = 0.84f, B = 0.8f, Bit = ImpactBit.Chip, Bits = 5, Size = 0.04f, Speed = 2f, Br = 0.82f, Bg = 0.8f, Bb = 0.75f, Hole = 0.09f };
            l[(int)ImpactStuff.Ceramic] = new ImpactLook { Sparks = 1, Puffs = 1, PuffSize = 0.3f, R = 0.88f, G = 0.87f, B = 0.85f, Bit = ImpactBit.Shard, Bits = 8, Size = 0.05f, Speed = 3.2f, Br = 0.9f, Bg = 0.9f, Bb = 0.88f };
            l[(int)ImpactStuff.Metal] = new ImpactLook { Sparks = 11, Puffs = 1, PuffSize = 0.22f, PuffAlpha = 0.25f, R = 0.6f, G = 0.6f, B = 0.6f, Bit = ImpactBit.Chip, Bits = 1, Size = 0.02f, Speed = 4f, Br = 0.34f, Bg = 0.35f, Bb = 0.37f, Hole = 0.05f };
            l[(int)ImpactStuff.Wood] = new ImpactLook { Puffs = 1, PuffSize = 0.3f, PuffAlpha = 0.4f, R = 0.66f, G = 0.53f, B = 0.38f, Bit = ImpactBit.Splinter, Bits = 8, Size = 0.13f, Speed = 3.4f, Br = 0.72f, Bg = 0.54f, Bb = 0.34f, Bit2 = ImpactBit.Chip, Bits2 = 2, Tone2 = 0.7f, Hole = 0.07f };
            l[(int)ImpactStuff.Paper] = new ImpactLook { Puffs = 1, PuffSize = 0.25f, PuffAlpha = 0.25f, R = 0.78f, G = 0.7f, B = 0.56f, Bit = ImpactBit.Rag, Bits = 6, Size = 0.06f, Speed = 2f, Fall = 0.3f, Drag = 2.5f, Br = 0.8f, Bg = 0.69f, Bb = 0.52f, Hole = 0.05f };
            l[(int)ImpactStuff.Glass] = new ImpactLook { Sparks = 1, Puffs = 1, PuffSize = 0.2f, PuffAlpha = 0.3f, R = 0.82f, G = 0.9f, B = 0.94f, Bit = ImpactBit.Shard, Bits = 11, Size = 0.055f, Speed = 2.8f, Br = 0.72f, Bg = 0.88f, Bb = 0.94f, Hole = 0f };
            l[(int)ImpactStuff.Grass] = new ImpactLook { Puffs = 2, PuffSize = 0.45f, PuffAlpha = 0.55f, R = 0.46f, G = 0.38f, B = 0.27f, Bit = ImpactBit.Chip, Bits = 5, Size = 0.04f, Speed = 3f, Br = 0.3f, Bg = 0.23f, Bb = 0.16f, Bit2 = ImpactBit.Leaf, Bits2 = 4, Tone2 = 1.5f, Hole = 0.1f };
            l[(int)ImpactStuff.Dirt] = new ImpactLook { Puffs = 4, PuffSize = 0.6f, PuffAlpha = 0.6f, R = 0.56f, G = 0.46f, B = 0.34f, Bit = ImpactBit.Chip, Bits = 7, Size = 0.045f, Speed = 3.2f, Br = 0.36f, Bg = 0.28f, Bb = 0.2f, Hole = 0.11f };
            l[(int)ImpactStuff.Sand] = new ImpactLook { Puffs = 5, PuffSize = 0.5f, PuffAlpha = 0.7f, R = 0.78f, G = 0.68f, B = 0.48f, Bit = ImpactBit.Chip, Bits = 6, Size = 0.02f, Speed = 2.4f, Br = 0.76f, Bg = 0.65f, Bb = 0.45f, Hole = 0.08f };
            l[(int)ImpactStuff.Leaf] = new ImpactLook { Bit = ImpactBit.Leaf, Bits = 9, Size = 0.075f, Speed = 2f, Fall = 0.15f, Drag = 3f, Br = 0.34f, Bg = 0.48f, Bb = 0.2f, Hole = 0f };
            l[(int)ImpactStuff.Straw] = new ImpactLook { Puffs = 1, PuffSize = 0.35f, PuffAlpha = 0.35f, R = 0.78f, G = 0.68f, B = 0.42f, Bit = ImpactBit.Splinter, Bits = 10, Size = 0.15f, Speed = 2f, Fall = 0.35f, Drag = 2f, Br = 0.84f, Bg = 0.7f, Bb = 0.36f, Hole = 0f };
            l[(int)ImpactStuff.Snow] = new ImpactLook { Puffs = 5, PuffSize = 0.55f, PuffAlpha = 0.8f, R = 0.93f, G = 0.96f, B = 1f, Bit = ImpactBit.Fluff, Bits = 8, Size = 0.05f, Speed = 2.8f, Fall = 0.5f, Drag = 1.2f, Br = 0.96f, Bg = 0.98f, Bb = 1f, Hole = 0.08f };
            l[(int)ImpactStuff.Ice] = new ImpactLook { Puffs = 2, PuffSize = 0.4f, PuffAlpha = 0.5f, R = 0.86f, G = 0.94f, B = 1f, Bit = ImpactBit.Shard, Bits = 8, Size = 0.06f, Speed = 3.4f, Br = 0.74f, Bg = 0.9f, Bb = 1f, Bit2 = ImpactBit.Fluff, Bits2 = 4, Tone2 = 1.2f, Hole = 0.06f };
            l[(int)ImpactStuff.Water] = new ImpactLook { Puffs = 1, PuffSize = 0.35f, PuffAlpha = 0.35f, R = 0.8f, G = 0.88f, B = 0.92f, Bit = ImpactBit.Drop, Bits = 12, Size = 0.05f, Speed = 4f, Br = 0.78f, Bg = 0.88f, Bb = 0.94f, Hole = 0f };
            l[(int)ImpactStuff.Cloth] = new ImpactLook { Puffs = 1, PuffSize = 0.3f, PuffAlpha = 0.3f, R = 0.8f, G = 0.78f, B = 0.74f, Bit = ImpactBit.Rag, Bits = 5, Size = 0.07f, Speed = 1.8f, Fall = 0.25f, Drag = 3f, Br = 0.76f, Bg = 0.74f, Bb = 0.7f, Bit2 = ImpactBit.Fluff, Bits2 = 3, Tone2 = 1.25f, Hole = 0.045f };
            l[(int)ImpactStuff.Doll] = new ImpactLook { Puffs = 1, PuffSize = 0.25f, PuffAlpha = 0.35f, R = 0.94f, G = 0.88f, B = 0.84f, Bit = ImpactBit.Shard, Bits = 5, Size = 0.05f, Speed = 2.6f, Br = 0.92f, Bg = 0.8f, Bb = 0.74f, Bit2 = ImpactBit.Fluff, Bits2 = 4, Tone2 = 1.1f, Hole = 0.055f };
            return l;
        }

        // ── 얼마나 만들지 ──

        /// <summary>이보다 멀면(보통 시야로 본 거리, m) 만들지 않는다.</summary>
        public const float FarLimit = 90f;

        /// <summary>
        /// 조각을 얼마나 만들지 (0 은 건너뛰기, 1 은 모두). dist 는 카메라에서의 거리를 배율에 맞춰 줄인 것, onScreen 은 화면 안인지,
        /// load 는 효과 조각이 찬 정도(0~1), burst 는 이번 장면에서 이미 터뜨린 수.
        /// </summary>
        public static float Detail(float dist, bool onScreen, float load, int burst)
        {
            if (!onScreen || dist > FarLimit || load > 0.9f) return 0f;
            float k = dist < 30f ? 1f : dist < 55f ? 0.6f : 0.35f;
            if (load > 0.55f) k *= 0.5f;
            if (burst >= 10) k *= 0.3f; else if (burst >= 4) k *= 0.6f;
            return k;
        }

        /// <summary>조각 n 개를 detail 만큼 줄인 수. 있던 것이 아주 없어지지는 않는다.</summary>
        public static int Scale(int n, float detail) => n <= 0 || detail <= 0f ? 0 : Math.Max(1, (int)Math.Round(n * Math.Min(1f, detail)));

        // ── 물건 찾기 ──

        /// <summary>자리로 지도 물건을 찾는다. 그물과 충돌체는 물건 이름을 모르므로 설계도에서 되짚는다.</summary>
        public sealed class Finder
        {
            const float Cell = 8f;
            /// <summary>겉면에서 이만큼 벗어난 자리까지 그 물건으로 본다.</summary>
            const float Slack = 0.12f;
            readonly Dictionary<long, List<PlanItem>> m_Cells = new Dictionary<long, List<PlanItem>>();

            /// <summary>전시품으로 바꿔 그린 물건과 그 모습의 번호.</summary>
            readonly Dictionary<(PlanProp, float, float), int> m_Exhibits = new Dictionary<(PlanProp, float, float), int>();
            /// <summary>방금 <see cref="Find"/> 로 찾은 물건이 전시품이면 그 모습의 번호, 아니면 -1.</summary>
            public int Exhibit { get; private set; } = -1;

            static long Key(int x, int z) => ((long)x << 32) ^ (uint)z;
            static int At(float v) => (int)Math.Floor(v / Cell);

            public Finder(MapPlan plan)
            {
                foreach (var (i, theme, turn) in HallShow.Pieces(plan)) if (HallShow.Shows(theme) && HallForms.Kinds(i.Kind) > 0) m_Exhibits[(i.Kind, i.X, i.Z)] = HallForms.Pick(i.Kind, theme, turn);
                foreach (var i in plan.Items)
                {
                    var (w, h, d) = PlanItem.SizeOf(i.Kind);
                    if (h <= 0f) continue;
                    float r = (float)Math.Sqrt(w * w + d * d) * 0.5f + Slack;
                    for (int cx = At(i.X - r); cx <= At(i.X + r); cx++)
                        for (int cz = At(i.Z - r); cz <= At(i.Z + r); cz++)
                        {
                            if (!m_Cells.TryGetValue(Key(cx, cz), out var l)) m_Cells[Key(cx, cz)] = l = new List<PlanItem>();
                            l.Add(i);
                        }
                }
            }

            /// <summary>그 자리의 물건과 물건 기준 좌표. 겹치면 작은 물건을 고른다.</summary>
            public bool Find(float x, float y, float z, out PlanProp kind, out float lx, out float lz)
            {
                kind = default; lx = lz = 0f; Exhibit = -1;
                if (!m_Cells.TryGetValue(Key(At(x), At(z)), out var l)) return false;
                float best = float.MaxValue;
                foreach (var i in l)
                {
                    var (w, h, d) = PlanItem.SizeOf(i.Kind);
                    if (w * d >= best || y > h + 0.3f) continue;
                    double a = i.Yaw * Math.PI / 180.0, cos = Math.Cos(a), sin = Math.Sin(a);
                    float dx = x - i.X, dz = z - i.Z;
                    float px = (float)(dx * cos - dz * sin), pz = (float)(dx * sin + dz * cos);
                    if (Math.Abs(px) > w * 0.5f + Slack || Math.Abs(pz) > d * 0.5f + Slack) continue;
                    best = w * d; kind = i.Kind; lx = px; lz = pz; Exhibit = m_Exhibits.TryGetValue((i.Kind, i.X, i.Z), out int v) ? v : -1;
                }
                return best < float.MaxValue;
            }
        }
    }

    /// <summary>
    /// 창 하나를 창살로 나눈 유리 칸. 총알 한 발에 금이 가고, 금 간 칸이 다시 맞으면 깨진다. 가까운 폭발에는 바로 깨진다.
    /// 창은 벽에 그린 그림이라 깨져도 벽은 그대로 막는다.
    /// </summary>
    public sealed class WindowPanes
    {
        public enum Crack : byte { Whole, Cracked, Broken }

        /// <summary>창살 굵기.</summary>
        const float Bar = 0.05f;
        /// <summary>띠 창의 창살 사이.</summary>
        public const float StripStep = 0.65f;

        readonly List<(float Z0, float Y0, float Z1, float Y1)> m_Lites = new List<(float, float, float, float)>();
        readonly Crack[] m_State;
        /// <summary>처음 맞은 자리 (금이 퍼지는 곳).</summary>
        readonly (float Z, float Y)[] m_At;

        public int Count => m_Lites.Count;
        public Crack this[int i] => m_State[i];
        public (float Z0, float Y0, float Z1, float Y1) Rect(int i) => m_Lites[i];
        public (float Z, float Y) HitAt(int i) => m_At[i];

        /// <summary>너비 w, 높이 h 인 창 (가운데가 0). strip 은 창살이 세로로만 있는 띠 창, 아니면 네 칸 창.</summary>
        public WindowPanes(float w, float h, bool strip)
        {
            float x = w * 0.5f, y = h * 0.5f, b = Bar * 0.5f;
            if (strip)
            {
                float from = -x;
                for (float m = -x + StripStep; m < x - 0.1f; m += StripStep) { m_Lites.Add((from, -y, m - b, y)); from = m + b; }
                m_Lites.Add((from, -y, x, y));
            }
            else
            {
                float mid = h * 0.18f;
                foreach (var (z0, z1) in new[] { (-x, -b), (b, x) }) { m_Lites.Add((z0, -y, z1, mid - b)); m_Lites.Add((z0, mid + b, z1, y)); }
            }
            m_State = new Crack[m_Lites.Count];
            m_At = new (float, float)[m_Lites.Count];
        }

        /// <summary>그 자리의 유리 칸. 창살이나 창 밖이면 -1.</summary>
        public int At(float z, float y)
        {
            for (int i = 0; i < m_Lites.Count; i++)
            {
                var r = m_Lites[i];
                if (z >= r.Z0 && z <= r.Z1 && y >= r.Y0 && y <= r.Y1) return i;
            }
            return -1;
        }

        /// <summary>한 칸을 때린다. shatter 면 바로 깨진다. 달라졌으면 참.</summary>
        public bool Hit(int i, float z, float y, bool shatter)
        {
            if (m_State[i] == Crack.Broken) return false;
            if (m_State[i] == Crack.Whole) m_At[i] = (z, y);
            m_State[i] = shatter || m_State[i] == Crack.Cracked ? Crack.Broken : Crack.Cracked;
            return true;
        }
    }

    /// <summary>맞은 물건이 흔들리는 정도: 밀린 만큼 기울었다가 되돌아오며 잦아든다 (용수철).</summary>
    public struct Sway
    {
        public float Angle, Speed;

        /// <summary>한 걸음. freq 는 1초에 흔들리는 수, damp 는 잦아드는 빠르기, max 는 가장 크게 기우는 각도(도).</summary>
        public void Step(float dt, float freq, float damp, float max)
        {
            float w = freq * 2f * (float)Math.PI;
            // 느린 장면에서도 튀지 않게 잘게 나눈다
            int n = Math.Min(16, Math.Max(1, (int)Math.Ceiling(dt * w / 0.25f)));
            float h = Math.Min(dt / n, 0.25f / w);
            for (int i = 0; i < n; i++)
            {
                Speed += (-w * w * Angle - 2f * damp * Speed) * h;
                Angle += Speed * h;
                if (Angle > max) { Angle = max; Speed = Math.Min(Speed, 0f); }
                else if (Angle < -max) { Angle = -max; Speed = Math.Max(Speed, 0f); }
            }
        }

        public bool Still => Math.Abs(Angle) < 0.05f && Math.Abs(Speed) < 0.5f;
    }
}
