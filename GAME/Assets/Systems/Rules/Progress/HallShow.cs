using System;
using System.Collections.Generic;

namespace Dollcov.Core.Progress
{
    /// <summary>따로 꾸미는 넓은 공공 건물의 갈래.</summary>
    public enum HallTheme { None, Nature, Gallery, Expo, Store, Terminal, Hangar, Ballroom, Clinic, Works, Depot, Gym, School, Station, Chapel, Lab }

    /// <summary>
    /// 같은 물건이 줄지어 서던 넓은 방을 자리마다 다르게 보이게 하는 꾸밈. 겉모습뿐이다: 설계도와 충돌체와 난수는 건드리지 않는다.
    /// 전시품은 <see cref="HallForms"/>, 바닥은 <see cref="GroundPaint"/> 의 Halls, 벽은 <see cref="InnerWallPaint"/> 의 Halls 가 그린다.
    /// </summary>
    public static class HallShow
    {
        /// <summary>바닥과 깃발의 빛깔: 가운데 돌 두 가지, 둘레 돌, 가는 띠, 깃발.</summary>
        public readonly struct Palette
        {
            public readonly Tint A, B, Rim, Line, Flag;
            public Palette(Tint a, Tint b, Tint rim, Tint line, Tint flag) { A = a; B = b; Rim = rim; Line = line; Flag = flag; }
        }

        /// <summary>바닥의 띠: 깃발과 막대의 빛깔을 둘레 돌 쪽으로 눌러, 뒤질 상자보다 눈에 띄지 않게 한다.</summary>
        public static Palette Floor(HallTheme t)
        {
            var p = Colors(t);
            return new Palette(p.A * 0.9f, p.B * 0.9f, p.Rim, Tint.Mix(Tint.Mix(p.Line, p.Rim, 0.35f), p.B, 0.35f), p.Flag);
        }

        static Tint T(float r, float g, float b) => new Tint(r, g, b);

        static readonly Dictionary<string, HallTheme> s_Names = new Dictionary<string, HallTheme>
        {
            ["자연사 박물관"] = HallTheme.Nature, ["시립 미술관"] = HallTheme.Gallery, ["전시장"] = HallTheme.Expo, ["남쪽 백화점"] = HallTheme.Store,
            ["여객 청사"] = HallTheme.Terminal, ["1호 격납고"] = HallTheme.Hangar, ["대연회장"] = HallTheme.Ballroom,
            ["병원 본관"] = HallTheme.Clinic, ["조립 공장"] = HallTheme.Works, ["자재 창고"] = HallTheme.Depot, ["마을 체육관"] = HallTheme.Gym,
            ["학교 강당"] = HallTheme.School, ["버스 터미널"] = HallTheme.Station, ["가라앉은 성당"] = HallTheme.Chapel, ["인형 연구소"] = HallTheme.Lab,
        };
        public static IEnumerable<string> Names => s_Names.Keys;

        public static HallTheme Of(PlanBuilding b) => b != null && s_Names.TryGetValue(b.Name, out var t) && !(t == HallTheme.Lab && b.Z0 > 100f) ? t : HallTheme.None;   // 리조트에도 이름이 같은 연구소가 있다

        /// <summary>바닥재를 그대로 두고 그 위에 줄만 긋는 곳.</summary>
        public static bool Keeps(HallTheme t) => t > HallTheme.Ballroom && t != HallTheme.Chapel;

        /// <summary>벽을 꾸미는 가장 작은 방의 넓이. 병원은 병동까지, 연구소는 실험실까지 든다.</summary>
        public static float Least(HallTheme t) => t == HallTheme.Clinic || t == HallTheme.Lab ? 60f : 200f;

        /// <summary>석상과 표본 장치까지 전시품으로 바꾸는 곳.</summary>
        public static bool Shows(HallTheme t) => t == HallTheme.Nature || t == HallTheme.Gallery || t == HallTheme.Expo;

        public static Palette Colors(HallTheme t)
        {
            switch (t)
            {
                case HallTheme.Nature: return new Palette(T(0.66f, 0.62f, 0.53f), T(0.5f, 0.47f, 0.41f), T(0.3f, 0.35f, 0.33f), T(0.62f, 0.47f, 0.24f), T(0.24f, 0.4f, 0.35f));
                case HallTheme.Gallery: return new Palette(T(0.7f, 0.68f, 0.65f), T(0.6f, 0.57f, 0.55f), T(0.4f, 0.26f, 0.25f), T(0.68f, 0.56f, 0.34f), T(0.5f, 0.2f, 0.22f));
                case HallTheme.Expo: return new Palette(T(0.58f, 0.61f, 0.62f), T(0.44f, 0.48f, 0.51f), T(0.25f, 0.29f, 0.35f), T(0.72f, 0.5f, 0.24f), T(0.22f, 0.36f, 0.5f));
                case HallTheme.Store: return new Palette(T(0.69f, 0.64f, 0.57f), T(0.57f, 0.48f, 0.42f), T(0.37f, 0.3f, 0.28f), T(0.66f, 0.42f, 0.3f), T(0.62f, 0.3f, 0.26f));
                case HallTheme.Terminal: return new Palette(T(0.58f, 0.6f, 0.6f), T(0.49f, 0.52f, 0.54f), T(0.28f, 0.34f, 0.4f), T(0.66f, 0.54f, 0.28f), T(0.24f, 0.38f, 0.5f));
                case HallTheme.Hangar: return new Palette(T(0.5f, 0.5f, 0.48f), T(0.45f, 0.455f, 0.45f), T(0.36f, 0.37f, 0.37f), T(0.56f, 0.46f, 0.24f), T(0.6f, 0.34f, 0.18f));
                case HallTheme.Clinic: return new Palette(T(0.6f, 0.64f, 0.6f), T(0.5f, 0.56f, 0.54f), T(0.34f, 0.42f, 0.42f), T(0.5f, 0.56f, 0.5f), T(0.28f, 0.46f, 0.44f));
                case HallTheme.Works: return new Palette(T(0.5f, 0.5f, 0.48f), T(0.44f, 0.45f, 0.44f), T(0.34f, 0.36f, 0.36f), T(0.62f, 0.5f, 0.22f), T(0.32f, 0.44f, 0.38f));
                case HallTheme.Depot: return new Palette(T(0.5f, 0.5f, 0.48f), T(0.44f, 0.45f, 0.46f), T(0.34f, 0.35f, 0.38f), T(0.6f, 0.44f, 0.24f), T(0.3f, 0.38f, 0.48f));
                case HallTheme.Gym: return new Palette(T(0.58f, 0.45f, 0.31f), T(0.5f, 0.37f, 0.26f), T(0.34f, 0.27f, 0.22f), T(0.64f, 0.52f, 0.28f), T(0.26f, 0.38f, 0.5f));
                case HallTheme.School: return new Palette(T(0.6f, 0.48f, 0.34f), T(0.5f, 0.39f, 0.28f), T(0.36f, 0.26f, 0.2f), T(0.64f, 0.52f, 0.3f), T(0.44f, 0.24f, 0.22f));
                case HallTheme.Station: return new Palette(T(0.52f, 0.52f, 0.5f), T(0.45f, 0.46f, 0.46f), T(0.32f, 0.35f, 0.38f), T(0.64f, 0.52f, 0.24f), T(0.24f, 0.38f, 0.48f));
                case HallTheme.Chapel: return new Palette(T(0.58f, 0.58f, 0.52f), T(0.44f, 0.46f, 0.42f), T(0.28f, 0.31f, 0.29f), T(0.54f, 0.47f, 0.3f), T(0.38f, 0.22f, 0.24f));
                case HallTheme.Lab: return new Palette(T(0.62f, 0.66f, 0.65f), T(0.5f, 0.55f, 0.56f), T(0.32f, 0.38f, 0.4f), T(0.6f, 0.52f, 0.26f), T(0.26f, 0.42f, 0.46f));
                default: return new Palette(T(0.7f, 0.63f, 0.52f), T(0.52f, 0.38f, 0.29f), T(0.34f, 0.19f, 0.17f), T(0.72f, 0.56f, 0.3f), T(0.46f, 0.18f, 0.2f));
            }
        }

        /// <summary>건물에서 가장 넓은 방 (금고방 따위는 그대로 둔다).</summary>
        public static GroundPaint.Room Main(List<GroundPaint.Room> rooms)
        {
            GroundPaint.Room best = null;
            foreach (var r in rooms) if (best == null || r.Area > best.Area) best = r;
            return best;
        }

        /// <summary>손보는 건물 안의 물건마다, 같은 것 가운데 몇째인지. 잇달아 놓인 것끼리 모습이 겹치지 않게 하는 수다.</summary>
        public static List<(PlanItem item, HallTheme theme, int turn)> Pieces(MapPlan plan)
        {
            var l = new List<(PlanItem, HallTheme, int)>();
            foreach (var b in plan.Buildings)
            {
                var t = Of(b);
                if (t == HallTheme.None) continue;
                var seen = new Dictionary<PlanProp, int>();
                foreach (var i in plan.Items)
                {
                    if (i.X <= b.X0 || i.X >= b.X1 || i.Z <= b.Z0 || i.Z >= b.Z1) continue;
                    seen.TryGetValue(i.Kind, out int n);
                    seen[i.Kind] = n + 1;
                    l.Add((i, t, n));
                }
            }
            return l;
        }
    }
}
