using System;
using System.Numerics;

namespace Dollcov.Core.Progress
{
    /// <summary>
    /// 이정표가 되는 큰 건축물의 생김새. 자리와 크기(<see cref="PlanItem.SizeOf"/>), 충돌체는 그대로이고 겉모습만 여기서 정한다.
    /// 지도(구역)마다 칠 빛깔과 낡은 정도가 다르고, 갈래(0~3)마다 부서진 자리와 글씨가 다르다. 설계도의 난수는 쓰지 않는다.
    /// 앞은 -z, 바닥은 y = 0. 사람 키보다 낮은 부분은 물건 크기의 네모를 거의 벗어나지 않는다 (LandmarkTests 가 본다).
    /// </summary>
    public sealed partial class LandmarkForms
    {
        static readonly Tint Iron = new Tint(0.3f, 0.31f, 0.33f), Steel = new Tint(0.55f, 0.58f, 0.6f), Rust = new Tint(0.44f, 0.26f, 0.16f), White = new Tint(0.82f, 0.8f, 0.74f), Dark = new Tint(0.08f, 0.08f, 0.09f),
            Red = new Tint(0.62f, 0.22f, 0.17f), Gold = new Tint(0.72f, 0.56f, 0.26f), Cement = new Tint(0.56f, 0.55f, 0.52f), Timber = new Tint(0.45f, 0.34f, 0.24f), Skin = new Tint(0.9f, 0.8f, 0.74f), Lamp = new Tint(0.95f, 0.86f, 0.6f);
        const LandSurf M = LandSurf.Metal, W = LandSurf.Wood, K = LandSurf.Concrete, P = LandSurf.Plaster, Br = LandSurf.Brick, R = LandSurf.Rock, T = LandSurf.RoofTile;
        static readonly float[] Two = { -1f, 1f };
        static readonly Vector3 Front = -Vector3.UnitZ, Back = Vector3.UnitZ, Right = Vector3.UnitX, Left = -Vector3.UnitX, Up = Vector3.UnitY, Down = -Vector3.UnitY;
        static Vector3 V3(float x, float y, float z) => new Vector3(x, y, z);

        readonly LandBrush m;
        readonly MapLayout Zone;
        readonly int V;
        bool Far => m.Far;
        bool Wild => Zone == MapLayout.Woods || Zone == MapLayout.Marsh;

        LandmarkForms(LandBrush brush, MapLayout zone, int v) { m = brush; Zone = zone; V = v; }

        /// <summary>이 파일이 새 모습을 그리는 물건인지.</summary>
        public static bool Has(PlanProp k)
        {
            switch (k)
            {
                case PlanProp.Crane: case PlanProp.WaterTower: case PlanProp.RadioTower: case PlanProp.Chimney: case PlanProp.Kiln: case PlanProp.WatchTower: case PlanProp.ControlTower: case PlanProp.RadarDish:
                case PlanProp.CoalBunker: case PlanProp.Tank: case PlanProp.LiftPylon: case PlanProp.Billboard: case PlanProp.FuelCanopy: case PlanProp.BoardingStairs:
                case PlanProp.FerrisWheel: case PlanProp.Carousel: case PlanProp.SlideTower: case PlanProp.Swing: case PlanProp.Slide: case PlanProp.JungleGym: case PlanProp.BusStop: case PlanProp.MovieScreen:
                case PlanProp.Statue: case PlanProp.Fountain: case PlanProp.Obelisk: case PlanProp.Lighthouse: case PlanProp.Windmill: case PlanProp.Gazebo: return true;
                default: return false;
            }
        }

        /// <summary>돌거나 떠 있어 따로 그리는 부분이 있는지.</summary>
        public static bool Spins(PlanProp k) => k == PlanProp.FerrisWheel || k == PlanProp.Carousel || k == PlanProp.Windmill;

        /// <summary>구역마다의 낡은 빛깔: 공장과 항구는 녹, 늪과 숲은 이끼, 고원은 서리에 바랜 칠, 도심은 그을음.</summary>
        public static LandWear WearOf(MapLayout zone)
        {
            var w = new LandWear();
            void Set(LandSurf s, Tint c, float age) { w.Stain[(int)s] = c; w.Age[(int)s] = age; }
            Tint rust = new Tint(0.42f, 0.24f, 0.14f), moss = new Tint(0.27f, 0.33f, 0.18f), soot = new Tint(0.2f, 0.19f, 0.19f), pale = new Tint(0.68f, 0.69f, 0.68f);
            float metal, other; Tint stain = soot;
            switch (zone)
            {
                case MapLayout.Factory: metal = 0.72f; other = 0.55f; break;
                case MapLayout.Port: metal = 0.8f; other = 0.5f; rust = new Tint(0.47f, 0.25f, 0.13f); stain = new Tint(0.36f, 0.37f, 0.32f); w.Soil = new Tint(0.36f, 0.35f, 0.32f); break;
                case MapLayout.Woods: metal = 0.6f; other = 0.72f; stain = moss; break;
                case MapLayout.Marsh: metal = 0.9f; other = 0.85f; rust = new Tint(0.36f, 0.23f, 0.14f); stain = new Tint(0.24f, 0.31f, 0.17f); w.Soil = new Tint(0.2f, 0.22f, 0.14f); break;
                case MapLayout.Snow: metal = 0.58f; other = 0.5f; stain = pale; w.Soil = new Tint(0.7f, 0.73f, 0.77f); break;
                case MapLayout.Resort: metal = 0.32f; other = 0.3f; stain = new Tint(0.45f, 0.42f, 0.34f); break;
                case MapLayout.Hospital: metal = 0.4f; other = 0.4f; stain = new Tint(0.36f, 0.4f, 0.37f); break;
                case MapLayout.Downtown: metal = 0.45f; other = 0.55f; break;
                default: metal = 0.5f; other = 0.42f; stain = new Tint(0.34f, 0.33f, 0.26f); break;
            }
            Set(LandSurf.Metal, rust, metal); Set(LandSurf.Wood, Tint.Mix(stain, new Tint(0.45f, 0.43f, 0.4f), 0.5f), other); Set(LandSurf.Concrete, stain, other); Set(LandSurf.Plaster, stain, other * 0.7f);
            Set(LandSurf.Brick, Tint.Mix(stain, soot, 0.4f), other * 0.9f); Set(LandSurf.Rock, stain, other); Set(LandSurf.RoofTile, stain, other);
            return w;
        }

        /// <summary>쇠로 된 뼈대의 칠: 지도마다 다르다.</summary>
        Tint Paint
        {
            get
            {
                switch (Zone)
                {
                    case MapLayout.Port: return new Tint(0.78f, 0.55f, 0.16f);
                    case MapLayout.Woods: return new Tint(0.3f, 0.38f, 0.28f);
                    case MapLayout.Marsh: return new Tint(0.36f, 0.4f, 0.34f);
                    case MapLayout.Snow: return new Tint(0.66f, 0.34f, 0.2f);
                    case MapLayout.Resort: return new Tint(0.72f, 0.72f, 0.66f);
                    case MapLayout.Downtown: return new Tint(0.32f, 0.42f, 0.46f);
                    case MapLayout.Hospital: return new Tint(0.62f, 0.7f, 0.67f);
                    case MapLayout.Residential: return new Tint(0.42f, 0.52f, 0.5f);
                    default: return new Tint(0.42f, 0.44f, 0.42f);
                }
            }
        }

        /// <summary>놀이 기구의 칠 둘: 지도마다 다르고 갈래마다 바뀐다.</summary>
        (Tint a, Tint b) Toy()
        {
            var l = Zone == MapLayout.Snow ? new[] { new Tint(0.5f, 0.58f, 0.66f), new Tint(0.68f, 0.3f, 0.24f) } : Zone == MapLayout.Woods || Zone == MapLayout.Marsh ? new[] { new Tint(0.5f, 0.42f, 0.22f), new Tint(0.3f, 0.42f, 0.36f) }
                : Zone == MapLayout.Downtown ? new[] { new Tint(0.24f, 0.44f, 0.56f), new Tint(0.78f, 0.6f, 0.2f) } : Zone == MapLayout.Resort ? new[] { new Tint(0.34f, 0.6f, 0.62f), new Tint(0.84f, 0.5f, 0.36f) }
                : new[] { new Tint(0.68f, 0.27f, 0.22f), new Tint(0.76f, 0.62f, 0.26f) };
            return V % 2 == 0 ? (l[0], l[1]) : (l[1], l[0]);
        }

        /// <summary>돌의 빛깔: 지도마다 다르다.</summary>
        Tint Stone => Zone == MapLayout.Snow ? new Tint(0.6f, 0.63f, 0.67f) : Zone == MapLayout.Marsh ? new Tint(0.48f, 0.52f, 0.44f) : Zone == MapLayout.Woods ? new Tint(0.55f, 0.56f, 0.5f) : Zone == MapLayout.Resort ? new Tint(0.76f, 0.71f, 0.62f)
            : Zone == MapLayout.Downtown ? new Tint(0.63f, 0.62f, 0.6f) : Zone == MapLayout.Residential ? new Tint(0.66f, 0.62f, 0.55f) : Zone == MapLayout.Hospital ? new Tint(0.7f, 0.72f, 0.68f) : new Tint(0.57f, 0.55f, 0.51f);

        Tint StainOf => WearOf(Zone).Stain[(int)LandSurf.Metal];

        /// <summary>그 칠 위로 흘러내린 녹물의 빛깔.</summary>
        Tint Drip(Tint body) => Tint.Mix(body, StainOf, 0.5f);

        /// <summary>건축물 하나를 그린다. moving 이면 도는 부분만. 그리는 물건이 아니면 거짓.</summary>
        public static bool Draw(PlanProp kind, MapLayout zone, int v, LandMesh to, bool far = false, bool moving = false)
        {
            if (!Has(kind)) return false;
            var brush = new LandBrush(to, WearOf(zone), (int)kind * 8 + v, far) { Moving = moving, Whole = moving || kind != PlanProp.Carousel ? WholeOf(kind) : W };
            var f = new LandmarkForms(brush, zone, v);
            switch (kind)
            {
                case PlanProp.Crane: f.Crane(); break;
                case PlanProp.WaterTower: f.WaterTower(); break;
                case PlanProp.RadioTower: f.RadioTower(); break;
                case PlanProp.Chimney: f.Chimney(); break;
                case PlanProp.Kiln: f.Kiln(); break;
                case PlanProp.WatchTower: f.WatchTower(); break;
                case PlanProp.ControlTower: f.ControlTower(); break;
                case PlanProp.RadarDish: f.RadarDish(); break;
                case PlanProp.CoalBunker: f.CoalBunker(); break;
                case PlanProp.Tank: f.Tank(); break;
                case PlanProp.LiftPylon: f.LiftPylon(); break;
                case PlanProp.Billboard: f.Billboard(); break;
                case PlanProp.FuelCanopy: f.FuelCanopy(); break;
                case PlanProp.BoardingStairs: f.BoardingStairs(); break;
                case PlanProp.FerrisWheel: if (moving) f.BigWheel(); else f.WheelStand(); break;
                case PlanProp.Carousel: if (moving) f.CarouselTop(); else f.CarouselBase(); break;
                case PlanProp.SlideTower: f.SlideTower(); break;
                case PlanProp.Swing: f.Swing(); break;
                case PlanProp.Slide: f.Slide(); break;
                case PlanProp.JungleGym: f.JungleGym(); break;
                case PlanProp.BusStop: f.BusStop(); break;
                case PlanProp.MovieScreen: f.MovieScreen(); break;
                case PlanProp.Statue: f.Statue(); break;
                case PlanProp.Fountain: f.Fountain(); break;
                case PlanProp.Obelisk: f.Obelisk(); break;
                case PlanProp.Lighthouse: f.Lighthouse(); break;
                case PlanProp.Windmill: if (moving) f.Sails(); else f.Windmill(); break;
                case PlanProp.Gazebo: f.Gazebo(); break;
            }
            return true;
        }

        /// <summary>멀리서 모든 조각을 모을 겉면.</summary>
        static LandSurf WholeOf(PlanProp k)
        {
            switch (k)
            {
                case PlanProp.Statue: case PlanProp.Obelisk: case PlanProp.Fountain: return R;
                case PlanProp.Chimney: case PlanProp.Kiln: return Br;
                case PlanProp.WatchTower: case PlanProp.Windmill: case PlanProp.Gazebo: return W;
                case PlanProp.ControlTower: case PlanProp.Lighthouse: return K;
                case PlanProp.MovieScreen: return P;
                default: return M;
            }
        }

        /// <summary>교회 지붕 한가운데에 얹는 종루. 바닥은 지붕판, rise 는 용마루의 높이. zone 마다 낡은 정도가 다르다.</summary>
        public static void Belfry(LandMesh to, MapLayout zone, float rise, bool far)
            => new LandmarkForms(new LandBrush(to, WearOf(zone), 77, far) { Whole = P }, zone, 0).BellTower(rise);

        /// <summary>돌다리의 난간 한 줄 (x 를 따라 길이 len, 가운데가 원점). 지도마다 기둥 꼭대기의 장식이 다르다.</summary>
        public static void Parapet(LandMesh to, MapLayout zone, float len, int seed) => new LandmarkForms(new LandBrush(to, WearOf(zone), seed, false), zone, seed % 4).BridgeWall(len);
    }
}
