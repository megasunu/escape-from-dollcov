using System;
using System.Collections.Generic;

namespace Dollcov.Core.Progress
{
    /// <summary>안벽의 꾸밈을 받아 그리는 쪽: 게임에서는 벽마다의 그물에 담고, 검사에서는 면을 세고 자리를 잰다.</summary>
    public interface ILiningPen
    {
        /// <summary>이제부터 벽의 어느 쪽 면을 그리는지 (+1 또는 -1).</summary>
        void Turn(float side);
        /// <summary>네모 하나 (면 2). facing 쪽을 보고, 색은 꼭짓점마다 따로 준다.</summary>
        void Quad(WallPoint a, WallPoint b, WallPoint c, WallPoint d, WallPoint facing, Tint ca, Tint cb, Tint cc, Tint cd, float tex);
    }

    /// <summary>지도의 성격: 벽의 빛깔과 낡은 모양.</summary>
    public sealed class WallMood
    {
        /// <summary>벽지 (바탕, 무늬), 칠 (위, 아래), 타일 (바탕, 띠), 판자, 목재와 문.</summary>
        public (Tint a, Tint b)[] Papers, Paints, Tiles;
        public Tint[] Woods, Doors;
        /// <summary>벽 하나에 낡은 자리가 얼마나 드는지 (1 이 보통).</summary>
        public float Wear;
        /// <summary>낡은 모양의 비중.</summary>
        public (WallWear kind, int weight)[] Scars;
        /// <summary>창에 걸린 것의 비중: 커튼, 가림살, 판자, 종이.</summary>
        public int Curtains, Blinds, Boards, Sheets;

        static Tint T(float r, float g, float b) => new Tint(r, g, b);
        static (Tint, Tint) P(float r, float g, float b, float r2, float g2, float b2) => (T(r, g, b), T(r2, g2, b2));

        static readonly Dictionary<MapLayout, WallMood> s_All = new Dictionary<MapLayout, WallMood>
        {
            // 바랜 꽃무늬 벽지와 누런 회칠
            [MapLayout.Residential] = new WallMood
            {
                Papers = new[] { P(0.79f, 0.68f, 0.6f, 0.62f, 0.34f, 0.33f), P(0.76f, 0.7f, 0.5f, 0.5f, 0.45f, 0.24f), P(0.62f, 0.7f, 0.64f, 0.34f, 0.47f, 0.42f), P(0.82f, 0.74f, 0.6f, 0.6f, 0.42f, 0.3f), P(0.64f, 0.66f, 0.76f, 0.38f, 0.4f, 0.56f) },
                Paints = new[] { P(0.78f, 0.72f, 0.58f, 0.46f, 0.5f, 0.38f), P(0.74f, 0.7f, 0.64f, 0.5f, 0.34f, 0.28f), P(0.7f, 0.74f, 0.7f, 0.36f, 0.48f, 0.5f) },
                Tiles = new[] { P(0.76f, 0.78f, 0.74f, 0.34f, 0.5f, 0.56f), P(0.8f, 0.72f, 0.66f, 0.62f, 0.32f, 0.3f), P(0.68f, 0.76f, 0.68f, 0.3f, 0.46f, 0.36f) },
                Woods = new[] { T(0.5f, 0.36f, 0.24f), T(0.42f, 0.29f, 0.2f) }, Doors = new[] { T(0.46f, 0.3f, 0.19f), T(0.72f, 0.68f, 0.58f), T(0.36f, 0.46f, 0.44f) },
                Wear = 1f, Scars = new[] { (WallWear.Peel, 30), (WallWear.Brick, 16), (WallWear.Crack, 22), (WallWear.Ghost, 14), (WallWear.Stain, 14), (WallWear.Scrawl, 8) }, Curtains = 55, Blinds = 8, Boards = 12, Sheets = 14,
            },
            // 잿빛 사무실과 짙은 청록
            [MapLayout.Downtown] = new WallMood
            {
                Papers = new[] { P(0.56f, 0.6f, 0.62f, 0.32f, 0.4f, 0.46f), P(0.72f, 0.68f, 0.58f, 0.5f, 0.42f, 0.28f), P(0.4f, 0.48f, 0.48f, 0.64f, 0.58f, 0.4f), P(0.66f, 0.56f, 0.52f, 0.44f, 0.28f, 0.3f) },
                Paints = new[] { P(0.74f, 0.75f, 0.74f, 0.3f, 0.38f, 0.44f), P(0.7f, 0.68f, 0.62f, 0.34f, 0.44f, 0.42f), P(0.76f, 0.73f, 0.66f, 0.56f, 0.36f, 0.24f) },
                Tiles = new[] { P(0.78f, 0.78f, 0.76f, 0.24f, 0.26f, 0.3f), P(0.56f, 0.66f, 0.66f, 0.26f, 0.38f, 0.42f), P(0.78f, 0.74f, 0.64f, 0.58f, 0.4f, 0.22f) },
                Woods = new[] { T(0.4f, 0.28f, 0.2f), T(0.54f, 0.42f, 0.3f) }, Doors = new[] { T(0.5f, 0.38f, 0.26f), T(0.36f, 0.4f, 0.44f), T(0.3f, 0.2f, 0.16f) },
                Wear = 0.9f, Scars = new[] { (WallWear.Crack, 24), (WallWear.Peel, 18), (WallWear.Scrawl, 16), (WallWear.Ghost, 16), (WallWear.Brick, 12), (WallWear.Stain, 10) }, Curtains = 18, Blinds = 48, Boards = 6, Sheets = 16,
            },
            // 흰 벽과 박하색
            [MapLayout.Hospital] = new WallMood
            {
                Papers = new[] { P(0.74f, 0.78f, 0.72f, 0.5f, 0.62f, 0.56f), P(0.78f, 0.74f, 0.66f, 0.56f, 0.52f, 0.44f) },
                Paints = new[] { P(0.78f, 0.81f, 0.77f, 0.42f, 0.6f, 0.54f), P(0.8f, 0.78f, 0.7f, 0.48f, 0.58f, 0.64f), P(0.72f, 0.78f, 0.78f, 0.36f, 0.5f, 0.56f) },
                Tiles = new[] { P(0.8f, 0.82f, 0.79f, 0.34f, 0.56f, 0.5f), P(0.7f, 0.79f, 0.75f, 0.36f, 0.5f, 0.48f), P(0.78f, 0.79f, 0.8f, 0.4f, 0.5f, 0.62f) },
                Woods = new[] { T(0.52f, 0.42f, 0.32f) }, Doors = new[] { T(0.66f, 0.74f, 0.69f), T(0.5f, 0.6f, 0.62f), T(0.6f, 0.5f, 0.38f) },
                Wear = 1.1f, Scars = new[] { (WallWear.Peel, 34), (WallWear.Stain, 24), (WallWear.Crack, 20), (WallWear.Mold, 10), (WallWear.Brick, 8), (WallWear.Scrawl, 8) }, Curtains = 30, Blinds = 36, Boards = 5, Sheets = 12,
            },
            // 기름때 묻은 풀빛 칠과 시멘트 벽돌
            [MapLayout.Factory] = new WallMood
            {
                Papers = new[] { P(0.66f, 0.62f, 0.52f, 0.48f, 0.44f, 0.34f), P(0.58f, 0.62f, 0.56f, 0.4f, 0.46f, 0.38f) },
                Paints = new[] { P(0.66f, 0.66f, 0.58f, 0.32f, 0.43f, 0.35f), P(0.62f, 0.6f, 0.54f, 0.5f, 0.39f, 0.2f), P(0.6f, 0.64f, 0.62f, 0.28f, 0.36f, 0.4f) },
                Tiles = new[] { P(0.7f, 0.71f, 0.66f, 0.32f, 0.4f, 0.36f), P(0.66f, 0.64f, 0.56f, 0.48f, 0.36f, 0.24f) },
                Woods = new[] { T(0.44f, 0.34f, 0.24f) }, Doors = new[] { T(0.38f, 0.44f, 0.4f), T(0.56f, 0.42f, 0.18f), T(0.4f, 0.4f, 0.4f) },
                Wear = 1.3f, Scars = new[] { (WallWear.Soot, 28), (WallWear.Rust, 26), (WallWear.Peel, 20), (WallWear.Crack, 12), (WallWear.Brick, 10), (WallWear.Scrawl, 4) }, Curtains = 6, Blinds = 20, Boards = 12, Sheets = 20,
            },
            // 바다 빛과 녹물
            [MapLayout.Port] = new WallMood
            {
                Papers = new[] { P(0.62f, 0.68f, 0.7f, 0.36f, 0.48f, 0.56f), P(0.72f, 0.68f, 0.58f, 0.36f, 0.44f, 0.52f) },
                Paints = new[] { P(0.74f, 0.74f, 0.68f, 0.25f, 0.4f, 0.5f), P(0.68f, 0.71f, 0.7f, 0.56f, 0.27f, 0.2f), P(0.66f, 0.7f, 0.66f, 0.24f, 0.44f, 0.43f) },
                Tiles = new[] { P(0.72f, 0.77f, 0.77f, 0.2f, 0.38f, 0.5f), P(0.76f, 0.75f, 0.7f, 0.56f, 0.3f, 0.22f) },
                Woods = new[] { T(0.5f, 0.43f, 0.34f), T(0.4f, 0.36f, 0.32f) }, Doors = new[] { T(0.25f, 0.38f, 0.47f), T(0.56f, 0.29f, 0.21f), T(0.46f, 0.38f, 0.28f) },
                Wear = 1.2f, Scars = new[] { (WallWear.Rust, 34), (WallWear.Peel, 24), (WallWear.Stain, 18), (WallWear.Crack, 10), (WallWear.Brick, 10), (WallWear.Mold, 6) }, Curtains = 14, Blinds = 14, Boards = 22, Sheets = 12,
            },
            // 이끼 낀 판자
            [MapLayout.Woods] = new WallMood
            {
                Papers = new[] { P(0.66f, 0.66f, 0.5f, 0.36f, 0.44f, 0.26f), P(0.72f, 0.64f, 0.48f, 0.48f, 0.36f, 0.2f), P(0.56f, 0.62f, 0.54f, 0.3f, 0.4f, 0.32f) },
                Paints = new[] { P(0.66f, 0.67f, 0.58f, 0.34f, 0.42f, 0.29f), P(0.7f, 0.66f, 0.56f, 0.44f, 0.35f, 0.25f) },
                Tiles = new[] { P(0.68f, 0.73f, 0.66f, 0.3f, 0.42f, 0.32f), P(0.74f, 0.72f, 0.64f, 0.46f, 0.4f, 0.28f) },
                Woods = new[] { T(0.47f, 0.35f, 0.24f), T(0.39f, 0.31f, 0.23f), T(0.54f, 0.42f, 0.28f) }, Doors = new[] { T(0.4f, 0.29f, 0.19f), T(0.32f, 0.38f, 0.27f) },
                Wear = 1.1f, Scars = new[] { (WallWear.Moss, 34), (WallWear.Crack, 16), (WallWear.Stain, 18), (WallWear.Peel, 16), (WallWear.Ghost, 8), (WallWear.Brick, 8) }, Curtains = 24, Blinds = 4, Boards = 34, Sheets = 8,
            },
            // 상앗빛과 포도주빛, 금빛 무늬
            [MapLayout.Resort] = new WallMood
            {
                Papers = new[] { P(0.52f, 0.24f, 0.24f, 0.76f, 0.58f, 0.32f), P(0.83f, 0.77f, 0.62f, 0.68f, 0.5f, 0.26f), P(0.3f, 0.42f, 0.4f, 0.7f, 0.6f, 0.36f), P(0.78f, 0.72f, 0.7f, 0.56f, 0.34f, 0.4f) },
                Paints = new[] { P(0.84f, 0.79f, 0.67f, 0.5f, 0.29f, 0.24f), P(0.8f, 0.8f, 0.72f, 0.36f, 0.46f, 0.4f) },
                Tiles = new[] { P(0.84f, 0.81f, 0.73f, 0.66f, 0.5f, 0.28f), P(0.64f, 0.76f, 0.74f, 0.26f, 0.44f, 0.46f) },
                Woods = new[] { T(0.44f, 0.26f, 0.17f), T(0.56f, 0.38f, 0.24f) }, Doors = new[] { T(0.42f, 0.24f, 0.16f), T(0.8f, 0.75f, 0.64f) },
                Wear = 0.55f, Scars = new[] { (WallWear.Ghost, 26), (WallWear.Crack, 24), (WallWear.Peel, 24), (WallWear.Stain, 18), (WallWear.Scrawl, 6) }, Curtains = 72, Blinds = 6, Boards = 4, Sheets = 6,
            },
            // 차가운 푸른빛, 서리 앉은 구석
            [MapLayout.Snow] = new WallMood
            {
                Papers = new[] { P(0.66f, 0.72f, 0.76f, 0.4f, 0.5f, 0.6f), P(0.74f, 0.66f, 0.58f, 0.54f, 0.32f, 0.28f), P(0.64f, 0.68f, 0.62f, 0.36f, 0.46f, 0.44f) },
                Paints = new[] { P(0.7f, 0.75f, 0.77f, 0.3f, 0.41f, 0.5f), P(0.72f, 0.72f, 0.68f, 0.36f, 0.42f, 0.36f), P(0.68f, 0.72f, 0.74f, 0.56f, 0.34f, 0.24f) },
                Tiles = new[] { P(0.76f, 0.81f, 0.83f, 0.3f, 0.44f, 0.56f), P(0.72f, 0.75f, 0.73f, 0.38f, 0.46f, 0.46f) },
                Woods = new[] { T(0.54f, 0.41f, 0.28f), T(0.47f, 0.36f, 0.27f) }, Doors = new[] { T(0.36f, 0.45f, 0.52f), T(0.54f, 0.38f, 0.24f), T(0.56f, 0.28f, 0.22f) },
                Wear = 0.95f, Scars = new[] { (WallWear.Frost, 44), (WallWear.Crack, 18), (WallWear.Peel, 16), (WallWear.Rust, 10), (WallWear.Ghost, 8) }, Curtains = 34, Blinds = 14, Boards = 20, Sheets = 8,
            },
            // 물에 잠겼던 자국과 곰팡이
            [MapLayout.Marsh] = new WallMood
            {
                Papers = new[] { P(0.6f, 0.6f, 0.44f, 0.38f, 0.38f, 0.22f), P(0.58f, 0.56f, 0.5f, 0.4f, 0.28f, 0.26f), P(0.5f, 0.58f, 0.52f, 0.28f, 0.38f, 0.34f) },
                Paints = new[] { P(0.62f, 0.62f, 0.5f, 0.35f, 0.38f, 0.27f), P(0.58f, 0.6f, 0.56f, 0.3f, 0.38f, 0.38f) },
                Tiles = new[] { P(0.64f, 0.68f, 0.58f, 0.3f, 0.4f, 0.34f), P(0.66f, 0.64f, 0.54f, 0.42f, 0.34f, 0.22f) },
                Woods = new[] { T(0.5f, 0.41f, 0.29f), T(0.44f, 0.4f, 0.31f), T(0.54f, 0.47f, 0.35f) }, Doors = new[] { T(0.35f, 0.29f, 0.2f), T(0.3f, 0.37f, 0.33f) },
                Wear = 1.5f, Scars = new[] { (WallWear.Mold, 36), (WallWear.Peel, 24), (WallWear.Moss, 12), (WallWear.Stain, 16), (WallWear.Brick, 8), (WallWear.Crack, 8) }, Curtains = 20, Blinds = 4, Boards = 40, Sheets = 10,
            },
        };

        public static WallMood Of(MapLayout l) => s_All.TryGetValue(l, out var m) ? m : s_All[MapLayout.Residential];
    }

    /// <summary>벽의 낡은 자리.</summary>
    public enum WallWear { Peel, Brick, Crack, Stain, Rust, Soot, Mold, Moss, Frost, Ghost, Scrawl }

    /// <summary>
    /// 안벽 한 토막을 그린다: 마감, 걸레받이와 몰딩, 문틀과 문짝, 창 둘레, 낡은 자리, 벽에 달린 것, 윗면.
    /// 총알 자국은 벽 겉면에서 1.2cm 앞에 찍히므로 마감과 얼룩은 모두 그 뒤에 둔다. 창유리는 가리지 않는다.
    /// </summary>
    public sealed partial class InnerWallPaint
    {
        /// <summary>벽 겉면에서의 거리: 바탕, 무늬, 얼룩, 얼룩 위의 잔 것. 아래 띠 높이에서는 띠의 두께만큼 더 나온다.</summary>
        const float BaseO = 0.003f, MotifO = 0.0055f, WearO = 0.008f, FineO = 0.0102f, BandO = 0.031f;
        /// <summary>벽에 달린 것이 튀어나오는 한도. 사람 키 아래에서는 지나가는 사람에게 닿지 않을 만큼만.</summary>
        public const float Reach = 0.2f;
        const float Floor = 0.1f;

        readonly InnerWalls m_In;
        readonly WallMood m_Mood;
        readonly float m_H, m_Top;
        ILiningPen m_Pen;
        InnerPiece m_P;
        InnerSpan m_S;
        Random m_R;
        /// <summary>방마다 정해지는 빛깔과 무늬.</summary>
        Tint m_A, m_B, m_Dado, m_Trim, m_Wood, m_Door;
        int m_Style;
        float m_Band;

        public InnerWallPaint(InnerWalls inner)
        {
            m_In = inner; m_Mood = WallMood.Of(inner.Place); m_H = inner.Of.Height; m_Top = m_H - 0.11f;
        }

        public void Draw(InnerPiece p, ILiningPen pen)
        {
            m_Pen = pen; m_P = p;
            m_R = new Random(InnerWalls.Seed((int)Math.Round(p.Mid * 10f), (int)Math.Round(p.Wall.Line * 10f), (p.Wall.AlongX ? 1 : 2) + (p.Lintel ? 4 : 0)));
            foreach (var s in p.Spans)
            {
                m_S = s;
                pen.Turn(s.Side);
                Tone(s);
                if (p.Lintel) { Finish(InnerWalls.DoorTop); Header(); Molding(InnerWalls.DoorTop); continue; }
                Finish(Floor);
                Scars();
                Base();
                Molding(Floor);
                Jambs();
                foreach (var q in s.Panes) Window(q);
                Hall();
                Fittings();
                RoomNotice();
            }
            pen.Turn(1f);
            if (p.Spans.Count > 0) Ends(p);
            Cap(p);
        }

        void Tone(InnerSpan s)
        {
            int k = InnerWalls.SeedOf(m_In.Of, s.Room, 31);
            T1 Pick<T1>(T1[] l, int salt) => l[InnerWalls.SeedOf(m_In.Of, s.Room, salt) % l.Length];
            m_Style = k / 7 % 4;
            m_Wood = Pick(m_Mood.Woods, 32);
            m_Door = m_Mood.Doors[InnerWalls.Seed((int)Math.Round(m_In.Of.X0), (int)Math.Round(m_In.Of.Z0), 33) % m_Mood.Doors.Length];
            var c = s.Finish == WallFinish.Paper ? Pick(m_Mood.Papers, 34) : s.Finish == WallFinish.Tile ? Pick(m_Mood.Tiles, 35) : Pick(m_Mood.Paints, 36);
            m_A = c.a; m_B = c.b;
            if (s.Finish == WallFinish.Planks) { m_A = m_Wood; m_B = m_Wood * 0.5f; }
            if (s.Finish == WallFinish.Stone) { m_A = Tint.Mix(m_A, new Tint(0.72f, 0.69f, 0.62f), 0.6f); m_B = m_A * 0.72f; }
            bool plain = s.Finish == WallFinish.Block || s.Finish == WallFinish.Sheet || s.Use == RoomUse.Works || s.Use == RoomUse.Store;
            bool white = s.Use == RoomUse.Ward || s.Use == RoomUse.Lab || s.Use == RoomUse.Bath;
            m_Trim = plain ? new Tint(0.34f, 0.35f, 0.34f) : white ? new Tint(0.84f, 0.85f, 0.81f) : s.Finish == WallFinish.Planks ? m_Wood * 0.62f : k % 3 == 0 ? new Tint(0.82f, 0.78f, 0.68f) : m_Wood * 0.9f;
            m_Dado = s.Finish == WallFinish.Paper ? (k % 2 == 0 ? m_Wood : Tint.Mix(m_Trim, m_B, 0.35f)) : s.Finish == WallFinish.Tile ? m_A * 0.96f : s.Finish == WallFinish.Stone ? m_A * 0.84f : s.Finish == WallFinish.Planks ? m_Wood * 0.72f : m_B;
            m_Band = m_P.Lintel ? 0f : m_In.Look.BandH;
        }

        // ── 그리는 바탕 ─────────────────────────

        static readonly WallPoint s_Front = new WallPoint(0f, 0f, 1f);

        /// <summary>바닥에 가까울수록 살짝 어둡다: 고른 빛 아래에서도 벽이 서 보인다. 높이에 고르게 비례해야 네모를 어떻게 잘라도 층이 지지 않는다.</summary>
        Tint Dim(Tint c, float y) => c * (0.87f + 0.13f * Math.Max(0f, y) / m_H);

        void Put(float u0, float y0, float u1, float y1, float o, Tint c, float tex)
        {
            Tint lo = Dim(c, y0), hi = Dim(c, y1);
            m_Pen.Quad(new WallPoint(u0, y0, o), new WallPoint(u0, y1, o), new WallPoint(u1, y1, o), new WallPoint(u1, y0, o), s_Front, lo, hi, hi, lo, tex);
        }

        /// <summary>벽에 바짝 붙은 네모. 이 면의 끝과 창에서 잘리고, 아래 띠에서는 띠 앞으로 나온다.</summary>
        void Fill(float u0, float y0, float u1, float y1, float o, Tint c, float tex)
        {
            u0 = Math.Max(u0, m_S.U0); u1 = Math.Min(u1, m_S.U1); y1 = Math.Min(y1, m_Top);
            if (u1 - u0 < 0.002f || y1 - y0 < 0.002f) return;
            if (m_Band > 0f && y0 < m_Band - 0.001f)
            {
                Cut(u0, y0, u1, Math.Min(y1, m_Band), o + BandO, c, tex, 0);
                if (y1 <= m_Band + 0.001f) return;
                y0 = m_Band;
            }
            Cut(u0, y0, u1, y1, o, c, tex, 0);
        }

        void Cut(float u0, float y0, float u1, float y1, float o, Tint c, float tex, int from)
        {
            for (int i = from; i < m_S.Panes.Count; i++)
            {
                var q = m_S.Panes[i];
                if (q.U0 >= u1 || q.U1 <= u0 || q.Y0 >= y1 || q.Y1 <= y0) continue;
                if (q.U0 > u0) Cut(u0, y0, q.U0, y1, o, c, tex, i + 1);
                if (q.U1 < u1) Cut(q.U1, y0, u1, y1, o, c, tex, i + 1);
                float a = Math.Max(u0, q.U0), b = Math.Min(u1, q.U1);
                if (q.Y0 > y0) Cut(a, y0, b, q.Y0, o, c, tex, i + 1);
                if (q.Y1 < y1) Cut(a, q.Y1, b, y1, o, c, tex, i + 1);
                return;
            }
            Put(u0, y0, u1, y1, o, c, tex);
        }

        /// <summary>벽에서 튀어나온 상자 (뒷면 없음, 면 10). 벽에 단 것은 모두 이것으로 짓는다.</summary>
        void Box(float u, float y, float wide, float high, float o0, float o1, Tint c, float tex = 0.4f, bool sides = true)
        {
            float a = u - wide * 0.5f, b = u + wide * 0.5f, l = y - high * 0.5f, t = y + high * 0.5f;
            Put(a, l, b, t, o1, c, tex);
            var s = Dim(c * 0.8f, y); var h = Dim(c * 1.12f, y);
            m_Pen.Quad(new WallPoint(a, t, o0), new WallPoint(a, t, o1), new WallPoint(b, t, o1), new WallPoint(b, t, o0), new WallPoint(0f, 1f, 0f), h, h, h, h, tex);
            if (!sides) return;
            m_Pen.Quad(new WallPoint(a, l, o0), new WallPoint(a, l, o1), new WallPoint(b, l, o1), new WallPoint(b, l, o0), new WallPoint(0f, -1f, 0f), s, s, s, s, tex);
            m_Pen.Quad(new WallPoint(a, l, o0), new WallPoint(a, t, o0), new WallPoint(a, t, o1), new WallPoint(a, l, o1), new WallPoint(-1f, 0f, 0f), s, s, s, s, tex);
            m_Pen.Quad(new WallPoint(b, l, o0), new WallPoint(b, t, o0), new WallPoint(b, t, o1), new WallPoint(b, l, o1), new WallPoint(1f, 0f, 0f), s, s, s, s, tex);
        }

        /// <summary>기운 네모판 (라디안).</summary>
        void Panel(float u, float y, float wide, float high, float o, Tint c, float lean = 0f, float tex = 0.3f)
        {
            float cs = (float)Math.Cos(lean), sn = (float)Math.Sin(lean), w = wide * 0.5f, h = high * 0.5f;
            WallPoint P(float x, float v) => new WallPoint(u + x * cs - v * sn, y + x * sn + v * cs, o);
            c = Dim(c, y);
            m_Pen.Quad(P(-w, -h), P(-w, h), P(w, h), P(w, -h), s_Front, c, c, c, c, tex);
        }

        /// <summary>두 점을 잇는 납작한 줄.</summary>
        void Line(float u0, float y0, float u1, float y1, float w0, float w1, float o, Tint c)
        {
            float dx = u1 - u0, dy = y1 - y0, l = (float)Math.Sqrt(dx * dx + dy * dy);
            if (l < 1e-4f) return;
            float nx = -dy / l * 0.5f, ny = dx / l * 0.5f;
            m_Pen.Quad(new WallPoint(u0 - nx * w0, y0 - ny * w0, o), new WallPoint(u0 + nx * w0, y0 + ny * w0, o), new WallPoint(u1 + nx * w1, y1 + ny * w1, o), new WallPoint(u1 - nx * w1, y1 - ny * w1, o), s_Front, c, c, c, c, 0.1f);
        }



        float Rnd(float a, float b) => a + (float)m_R.NextDouble() * (b - a);
        bool Odds(int percent) => m_R.Next(100) < percent;
        T1 Any<T1>(params T1[] l) => l[m_R.Next(l.Length)];
        /// <summary>무늬가 벽 토막마다 새로 시작하지 않게 세계 좌표의 눈금에 맞춘다.</summary>
        float Snap(float step, float shift = 0f) => (float)Math.Ceiling((m_S.U0 + m_P.Mid - shift) / step) * step + shift - m_P.Mid;
        bool Clear(float u0, float y0, float u1, float y1)
        {
            if (u0 < m_S.U0 || u1 > m_S.U1 || y1 > m_Top - 0.1f) return false;
            var r = new FacadeRect(u0, y0, u1, y1);
            foreach (var q in m_S.Panes) if (new FacadeRect(q.U0 - 0.1f, q.Y0 - 0.1f, q.U1 + 0.1f, q.Y1 + 0.1f).Hits(r)) return false;
            return true;
        }

        // ── 마감 ─────────────────────────────

        void Finish(float y0)
        {
            float u0 = m_S.U0 - (m_S.Free0 ? 0.075f : 0f), u1 = m_S.U1 + (m_S.Free1 ? 0.075f : 0f), up = Math.Max(y0, m_Band);
            Under(y0);
            switch (m_S.Finish)
            {
                case WallFinish.Paper: Fill(u0, up, u1, m_Top, BaseO, m_A, 0.35f); Paper(up); break;
                case WallFinish.Paint: Fill(u0, up, u1, m_Top, BaseO, m_A, 0.7f); Paint(up, u0, u1); break;
                case WallFinish.Tile: Tile(up, u0, u1); break;
                case WallFinish.Planks: Planks(up, u0, u1); break;
                case WallFinish.Block: Block(up, u0, u1); break;
                case WallFinish.Sheet: Sheet(up, u0, u1); break;
                default: Stone(up, u0, u1); break;
            }
        }

        /// <summary>바탕 밑에 한 겹 더: 네모들이 맞닿은 이음매로 바깥과 같은 빛깔의 벽이 점점이 비치지 않게 한다. 이음매의 자리는 위의 것과 어긋난다.</summary>
        void Under(float y0)
        {
            const float O = 0.0015f, Over = 0.03f;
            float a = m_S.U0 - (m_P.Lintel ? Over : m_S.Free0 ? 0.075f : 0f), b = m_S.U1 + (m_P.Lintel ? Over : m_S.Free1 ? 0.075f : 0f), y = Math.Max(y0, m_Band - 0.02f), at = a;
            var c = m_A * 0.9f;
            foreach (var q in m_S.Panes)
            {
                // 창틀(9cm) 밑으로 조금 들어간 구멍
                float l = q.U0 - 0.03f, r = q.U1 + 0.03f;
                Put(at, y, l, m_Top, O, c, 0.3f);
                if (q.Y0 - 0.03f > y) Put(l, y, r, q.Y0 - 0.03f, O, c, 0.3f);
                if (q.Y1 + 0.03f < m_Top) Put(l, q.Y1 + 0.03f, r, m_Top, O, c, 0.3f);
                at = r;
            }
            Put(at, y, b, m_Top, O, c, 0.3f);
        }

        void Paper(float y0)
        {
            float top = m_Top - 0.28f;
            var soft = Tint.Mix(m_A, m_B, 0.45f);
            // 넓은 방은 무늬도 크다 (면을 아낀다)
            float k = m_S.Room.Area > 200f ? 2f : m_S.Room.Area > 70f ? 1.5f : 1f;
            switch (m_Style)
            {
                case 0: // 굵고 가는 줄무늬
                    for (float u = Snap(0.4f * k); u < m_S.U1; u += 0.4f * k) { Fill(u, y0, u + 0.15f * k, m_Top, MotifO, soft, 0.35f); Fill(u + 0.255f * k, y0, u + 0.285f * k, m_Top, MotifO, m_B, 0.2f); }
                    break;
                case 1: // 꽃송이
                    for (int row = 0; y0 + (0.34f + row * 0.42f) * k < top; row++)
                        for (float u = Snap(0.56f * k, (row & 1) * 0.28f * k); u < m_S.U1 - 0.1f; u += 0.56f * k)
                        {
                            float y = y0 + (0.24f + row * 0.42f) * k;
                            if (!Clear(u - 0.11f * k, y - 0.16f * k, u + 0.11f * k, y + 0.1f * k)) continue;
                            Panel(u, y, 0.14f * k, 0.14f * k, MotifO, m_B, 0.785f); Panel(u, y, 0.055f * k, 0.055f * k, WearO, m_A * 1.2f);
                            Line(u, y - 0.08f * k, u + 0.05f * k, y - 0.14f * k, 0.02f * k, 0.035f * k, MotifO, Tint.Mix(m_B, new Tint(0.34f, 0.42f, 0.26f), 0.7f));
                        }
                    break;
                case 2: // 마름모 그물과 매듭
                {
                    float c = 0.25f * k;
                    for (int row = 0; y0 + 0.02f + (row + 1) * 2f * c < top + 0.1f; row++)
                        for (float u = Snap(2f * c); u < m_S.U1; u += 2f * c)
                        {
                            float y = y0 + 0.02f + c + row * 2f * c;
                            if (!Clear(u - c, y - c, u + c, y + c)) continue;
                            Line(u - c, y, u, y + c, 0.022f, 0.022f, MotifO, soft); Line(u, y + c, u + c, y, 0.022f, 0.022f, MotifO, soft);
                            Line(u - c, y, u, y - c, 0.022f, 0.022f, MotifO, soft); Line(u, y - c, u + c, y, 0.022f, 0.022f, MotifO, soft);
                            Panel(u, y, 0.1f * k, 0.13f * k, MotifO, m_B, 0.785f);
                        }
                    break;
                }
                default: // 단추 점무늬
                    for (int row = 0; y0 + (0.24f + row * 0.3f) * k < top; row++)
                        for (float u = Snap(0.36f * k, (row & 1) * 0.18f * k); u < m_S.U1 - 0.05f; u += 0.36f * k)
                            if (Clear(u - 0.05f * k, y0 + (0.13f + row * 0.3f) * k, u + 0.05f * k, y0 + (0.23f + row * 0.3f) * k)) Panel(u, y0 + (0.18f + row * 0.3f) * k, 0.075f * k, 0.075f * k, MotifO, m_B, row % 3 * 0.5f);
                    break;
            }
            // 벽지 위쪽의 띠
            if (m_Top - y0 < 0.5f) return;
            Fill(m_S.U0, m_Top - 0.25f, m_S.U1, m_Top - 0.1f, WearO, m_B, 0.3f);
            for (float u = Snap(0.3f); u < m_S.U1 - 0.05f; u += 0.3f) if (u - 0.05f > m_S.U0) Panel(u, m_Top - 0.175f, 0.07f, 0.07f, FineO, m_A * 1.08f, 0.785f);
        }

        void Paint(float y0, float u0, float u1)
        {
            if (m_P.Lintel) return;
            // 아래 띠가 낮으면 허리 높이까지 다른 빛깔로 칠한다
            float to = m_Band >= 0.55f ? m_Band : 1.15f;
            if (to > y0 + 0.01f) Fill(u0, y0, u1, to, MotifO, m_B, 0.6f);
            bool works = m_S.Use == RoomUse.Works || m_S.Use == RoomUse.Store || m_S.Use == RoomUse.Guard;
            Fill(u0, to, u1, to + 0.05f, WearO, works ? new Tint(0.76f, 0.6f, 0.2f) : m_B * 0.62f, 0.3f);
            // 덧칠한 자리: 빛깔이 조금 어긋난다
            for (int k = m_R.Next(0, 3); k > 0; k--) { float u = Rnd(u0, u1), w = Rnd(0.4f, 1.1f), y = Rnd(to + 0.15f, m_Top - 0.9f); Fill(u, y, u + w, y + Rnd(0.3f, 0.7f), MotifO, m_A * Rnd(0.9f, 1.07f), 0.7f); }
        }

        void Tile(float y0, float u0, float u1)
        {
            bool low = m_P.Lintel;
            float to = m_S.Use == RoomUse.Kitchen || m_S.Use == RoomUse.Lab || m_S.Use == RoomUse.Ward ? 1.5f : 2.1f, s = 0.25f;
            to = Math.Min(to, m_Top - 0.3f);
            var upper = m_S.Use == RoomUse.Bath ? Tint.Mix(m_A, m_B, 0.25f) : Tint.Mix(m_A, new Tint(0.8f, 0.77f, 0.68f), 0.5f);
            if (low) { Fill(u0, y0, u1, m_Top, BaseO, upper, 0.7f); return; }
            Fill(u0, to, u1, m_Top, BaseO, upper, 0.7f);
            Fill(u0, y0, u1, to, BaseO, m_A, 0.15f);
            var seam = m_A * 0.62f;
            for (float u = Snap(s); u < u1; u += s) Fill(u - 0.008f, Floor, u + 0.008f, to, MotifO, seam, 0f);
            int rows = (int)Math.Floor((to - Floor) / s);
            for (int i = 1; i <= rows; i++) Fill(u0, to - i * s - 0.008f, u1, to - i * s + 0.008f, MotifO, seam, 0f);
            Fill(u0, to, u1, to + 0.09f, MotifO, m_B, 0.2f);
            // 빛깔이 다른 타일과 떨어져 나간 자리
            for (int n = (int)((u1 - u0) * 1.7f); n > 0; n--)
            {
                float u = Snap(s) + m_R.Next(0, Math.Max(1, (int)((u1 - u0) / s))) * s, y = to - m_R.Next(1, Math.Max(2, rows)) * s;
                if (u + s > u1 || y < Math.Max(m_Band, Floor) + 0.01f || !Clear(u, y, u + s, y + s)) continue;
                int k = m_R.Next(10);
                if (k < 4) Fill(u + 0.008f, y + 0.008f, u + s - 0.008f, y + s - 0.008f, WearO, m_B * 1.1f, 0.15f);
                else if (k < 7) Fill(u + 0.008f, y + 0.008f, u + s - 0.008f, y + s - 0.008f, WearO, m_A * 0.86f, 0.15f);
                else
                {
                    Fill(u + 0.004f, y + 0.004f, u + s - 0.004f, y + s - 0.004f, WearO, new Tint(0.5f, 0.48f, 0.43f), 1f);
                    for (int q = 0; q < 3; q++) Fill(u + 0.03f + q * 0.075f, y + 0.03f, u + 0.05f + q * 0.075f, y + s - 0.03f, FineO, new Tint(0.4f, 0.38f, 0.34f), 0.4f);
                }
            }
        }

        void Planks(float y0, float u0, float u1)
        {
            Fill(u0, y0, u1, m_Top, BaseO, m_B, 0.4f);
            bool flat = m_Style < 2;
            if (flat)
                for (float y = y0; y < m_Top - 0.02f; y += 0.26f)
                {
                    // 널 하나가 2~4m 씩 이어진다
                    for (float u = u0; u < u1;) { float e = Math.Min(u1, u + Rnd(2f, 4.2f)); if (u1 - e < 0.4f) e = u1; Fill(u + 0.006f, y + 0.008f, e - 0.006f, Math.Min(m_Top, y + 0.252f), MotifO, m_A * Rnd(0.8f, 1.16f), 0.8f); u = e; }
                }
            else
                for (float u = Snap(0.24f) - 0.24f; u < u1; u += 0.24f) Fill(Math.Max(u0, u + 0.006f), y0, Math.Min(u1, u + 0.234f), m_Top, MotifO, m_A * Rnd(0.8f, 1.16f), 0.8f);
            // 옹이
            for (int n = (int)((u1 - u0) * 0.9f); n > 0; n--) { float u = Rnd(u0 + 0.06f, u1 - 0.06f), y = Rnd(y0 + 0.1f, m_Top - 0.2f); if (Clear(u - 0.05f, y - 0.05f, u + 0.05f, y + 0.05f)) Panel(u, y, flat ? 0.075f : 0.035f, flat ? 0.035f : 0.075f, WearO, m_A * 0.5f, 0.3f, 0.1f); }
        }

        void Block(float y0, float u0, float u1)
        {
            const float L = 0.6f, H = 0.3f;
            Fill(u0, y0, u1, m_Top, BaseO, m_A * 0.66f, 0.5f);
            int row = 0;
            for (float y = m_Band > 0f && !m_P.Lintel ? m_Band : y0; y < m_Top - 0.03f; y += H, row++)
                for (float u = Snap(L, (row & 1) * L * 0.5f) - L; u < u1; u += L)
                {
                    if (u + L < u0 + 0.03f) continue;
                    Fill(Math.Max(u0, u + 0.009f), y + 0.009f, Math.Min(u1, u + L - 0.009f), Math.Min(m_Top, y + H - 0.009f), MotifO, (y + H * 0.5f < 1.3f ? m_B : m_A) * Rnd(0.9f, 1.07f), 1f);
                }
        }

        void Sheet(float y0, float u0, float u1)
        {
            var c = Tint.Mix(m_A, new Tint(0.56f, 0.58f, 0.57f), 0.6f);
            Fill(u0, y0, u1, m_Top, BaseO, c, 0.8f);
            for (float u = Snap(0.34f); u < u1; u += 0.34f) { Fill(u, y0, u + 0.05f, m_Top, MotifO, c * 0.66f, 0.3f); Fill(u + 0.05f, y0, u + 0.095f, m_Top, MotifO, c * 1.24f, 0.3f); }
            if (m_P.Lintel) return;
            // 가로 들보와 못
            foreach (float y in new[] { 1.5f, m_Top - 0.45f })
            {
                if (y < y0 + 0.3f || !Clear(u0 + 0.01f, y - 0.06f, u1 - 0.01f, y + 0.06f) || Blocked(u0, y - 0.06f, u1, y + 0.06f)) continue;
                Box((u0 + u1) * 0.5f, y, u1 - u0, 0.1f, 0f, 0.05f, new Tint(0.42f, 0.35f, 0.3f), 0.5f);
                for (float u = Snap(0.68f); u < u1 - 0.03f; u += 0.68f) if (u > u0 + 0.03f) Panel(u, y, 0.04f, 0.04f, 0.053f, new Tint(0.62f, 0.6f, 0.55f), 0.785f);
            }
        }

        void Stone(float y0, float u0, float u1)
        {
            const float L = 0.96f, H = 0.5f;
            Fill(u0, y0, u1, m_Top, BaseO, m_B, 0.4f);
            int row = 0;
            for (float y = m_P.Lintel ? y0 : Math.Max(y0, m_Band); y < m_Top - 0.03f; y += H, row++)
                for (float u = Snap(L, (row & 1) * L * 0.5f) - L; u < u1; u += L)
                    if (u + L > u0 + 0.03f) Fill(Math.Max(u0, u + 0.01f), y + 0.01f, Math.Min(u1, u + L - 0.01f), Math.Min(m_Top, y + H - 0.01f), MotifO, m_A * Rnd(0.91f, 1.06f), 1f);
        }

        // ── 걸레받이, 허리 몰딩, 위 몰딩 ─────────────

        void Base()
        {
            float u0 = m_S.U0 + (m_S.Door0 ? InnerWalls.Casing : m_S.Free0 ? -0.07f : 0f), u1 = m_S.U1 - (m_S.Door1 ? InnerWalls.Casing : m_S.Free1 ? -0.07f : 0f), mid = (u0 + u1) * 0.5f, w = u1 - u0;
            if (w < 0.03f) return;
            bool rough = m_S.Finish == WallFinish.Block || m_S.Finish == WallFinish.Sheet;
            bool tall = m_Band >= 0.55f;
            if (m_Band > 0f)
            {
                // 띠는 바깥과 같은 빛깔이라 방의 빛깔로 덮는다
                if (m_S.Finish != WallFinish.Tile) Fill(m_S.U0 - (m_S.Free0 ? 0.075f : 0f), Floor, m_S.U1 + (m_S.Free1 ? 0.075f : 0f), m_Band, BaseO, tall ? m_Dado : m_Trim, 0.6f);
                else Fill(m_S.U0, Floor, m_S.U1, m_Band, BaseO, m_A, 0.15f);
                if (tall && m_S.Finish == WallFinish.Paper)
                    // 허리 높이의 나무 틀
                    for (float a = u0 + 0.1f, step = Math.Max(0.5f, (w - 0.1f) / Math.Max(1f, (float)Math.Round(w / 0.8f))); a + step - 0.1f < u1 + 0.01f; a += step)
                    {
                        float e = a + step - 0.1f, lo = Floor + 0.2f, hi = m_Band - 0.1f;
                        if (e - a < 0.2f || hi - lo < 0.15f) break;
                        Fill(a, lo, e, hi, MotifO, m_Dado * 0.7f, 0.5f); Fill(a + 0.03f, lo + 0.03f, e - 0.03f, hi - 0.03f, WearO, m_Dado * 1.12f, 0.5f);
                    }
                else if (tall && m_S.Finish == WallFinish.Planks) for (float a = Snap(0.24f); a < m_S.U1; a += 0.24f) Fill(a - 0.006f, Floor, a + 0.006f, m_Band, MotifO, m_B, 0.3f);
                // 띠 윗모서리를 덮는 몰딩
                var rail = rough ? m_Dado * 0.72f : m_S.Finish == WallFinish.Tile ? m_B : m_Trim;
                Box(mid, m_Band, w, tall ? 0.07f : 0.05f, 0f, 0.05f, rail, 0.4f, false);
            }
            // 걸레받이
            var foot = rough ? m_Dado * 0.6f : m_S.Finish == WallFinish.Tile ? m_B * 0.85f : m_Trim * 0.82f;
            Box(mid, Floor + 0.07f, w, 0.14f, 0f, BandO + 0.018f, foot, 0.4f, false);
            // 사람 손이 타는 높이의 때와 바닥의 긁힌 자국
            for (int k = (int)(w * 0.7f); k > 0; k--) { float u = Rnd(u0, u1 - 0.1f), l = Rnd(0.1f, 0.5f); Fill(u, Floor + 0.15f + Rnd(0f, 0.1f), Math.Min(u1, u + l), Floor + 0.27f + Rnd(0f, 0.06f), FineO, (tall ? m_Dado : m_Band > 0f ? m_Trim : m_A) * 0.78f, 0.6f); }
        }

        /// <summary>칸막이끼리 만나는 모서리의 기둥과, 방 가운데에서 끝나는 칸막이의 마구리.</summary>
        void Ends(InnerPiece p)
        {
            float half = (p.To - p.From) * 0.5f;
            void Post(float u, float deep)
            {
                float a = u - deep, b = u + deep, o = 0.047f, back = -PlanBuilding.WallThickness - o;
                Tint c = m_Trim, lo = c * 0.82f;
                foreach (float f in new[] { o, back }) m_Pen.Quad(new WallPoint(a, Floor, f), new WallPoint(a, m_Top, f), new WallPoint(b, m_Top, f), new WallPoint(b, Floor, f), new WallPoint(0f, 0f, f), lo, c, c, lo, 0.4f);
                foreach (float e in new[] { a, b }) m_Pen.Quad(new WallPoint(e, Floor, back), new WallPoint(e, m_Top, back), new WallPoint(e, m_Top, o), new WallPoint(e, Floor, o), new WallPoint(e - u, 0f, 0f), lo, c, c, lo, 0.4f);
                // 기둥머리
                m_Pen.Quad(new WallPoint(a, m_Top, back), new WallPoint(a, m_Top, o), new WallPoint(b, m_Top, o), new WallPoint(b, m_Top, back), new WallPoint(0f, 1f, 0f), c, c, c, c, 0.4f);
            }
            const float Wide = PlanBuilding.WallThickness * 0.5f + 0.047f;
            if (p.Corner0) Post(-half, Wide); if (p.Corner1) Post(half, Wide);
            if (p.Loose0) Post(-half - 0.045f, 0.046f); if (p.Loose1) Post(half + 0.045f, 0.046f);
        }

        void Molding(float y0)
        {
            float w = m_S.U1 - m_S.U0, mid = (m_S.U0 + m_S.U1) * 0.5f;
            if (w < 0.03f || m_Top - y0 < 0.2f) return;
            bool rough = m_S.Finish == WallFinish.Block || m_S.Finish == WallFinish.Sheet;
            // 벽 윗테두리(4cm 튀어나옴)의 앞면과 그 밑의 몰딩
            Put(m_S.U0, m_Top, m_S.U1, m_H - 0.004f, 0.043f, m_Trim, 0.4f);
            Box(mid, m_Top - 0.045f, w, rough ? 0.05f : 0.09f, 0f, rough ? 0.024f : 0.032f, m_Trim * 0.9f, 0.4f, false);
        }

        // ── 윗면 ─────────────────────────────

        /// <summary>지붕이 걷혔을 때 위에서 보이는 벽의 단면: 벽돌, 나무 뼈대, 시멘트와 철근, 철판 사이의 틀.</summary>
        void Cap(InnerPiece p)
        {
            float a = p.Cap0, b = p.Cap1;
            if (b - a < 0.06f) return;
            // 벽끼리 만나는 자리가 번쩍이지 않게 방향과 안팎에 따라 높이를 조금씩 달리한다
            float y = m_H + 0.0125f + (p.Wall.AlongX ? 0f : 0.003f) + (p.Wall.Outer ? 0.006f : 0f);
            var up = new WallPoint(0f, 1f, 0f);
            void Flat(float u0, float u1, float o0, float o1, float lift, Tint c, float tex)
            {
                u0 = Math.Max(u0, a); u1 = Math.Min(u1, b);
                if (u1 - u0 < 0.004f) return;
                m_Pen.Quad(new WallPoint(u0, y + lift, -o0), new WallPoint(u1, y + lift, -o0), new WallPoint(u1, y + lift, -o1), new WallPoint(u0, y + lift, -o1), up, c, c, c, c, tex);
            }
            const float T = PlanBuilding.WallThickness, F = 0.0011f;
            var look = m_In.Of.Look;
            float Step(float s) => (float)Math.Ceiling((a + p.Mid) / s) * s - p.Mid - s;
            switch (look)
            {
                case PlanLook.Cabin:
                case PlanLook.CreamHouse when m_In.Place == MapLayout.Marsh || m_In.Place == MapLayout.Woods:
                case PlanLook.GreenHouse when m_In.Place == MapLayout.Marsh || m_In.Place == MapLayout.Woods:
                {
                    // 판자 두 겹 사이의 기둥과 톱밥
                    var wood = m_Mood.Woods[0];
                    Flat(a, b, 0f, T, 0f, new Tint(0.6f, 0.5f, 0.34f), 1f);
                    Flat(a, b, 0f, 0.055f, F, wood * 1.1f, 0.8f); Flat(a, b, T - 0.055f, T, F, wood, 0.8f);
                    for (float u = Step(0.6f); u < b; u += 0.6f) Flat(u, u + 0.09f, 0.055f, T - 0.055f, F, wood * 0.8f, 0.8f);
                    break;
                }
                case PlanLook.Factory: case PlanLook.Metal: case PlanLook.Glass:
                {
                    Flat(a, b, 0f, T, 0f, new Tint(0.21f, 0.22f, 0.23f), 0.3f);
                    Flat(a, b, 0f, 0.045f, F, new Tint(0.56f, 0.58f, 0.57f), 0.4f); Flat(a, b, T - 0.045f, T, F, new Tint(0.5f, 0.52f, 0.52f), 0.4f);
                    for (float u = Step(0.8f); u < b; u += 0.8f) { Flat(u, u + 0.035f, 0.045f, T - 0.045f, F, new Tint(0.5f, 0.42f, 0.35f), 0.4f); Flat(u, u + 0.12f, 0.045f, 0.075f, F, new Tint(0.5f, 0.42f, 0.35f), 0.4f); Flat(u, u + 0.12f, T - 0.075f, T - 0.045f, F, new Tint(0.5f, 0.42f, 0.35f), 0.4f); }
                    break;
                }
                case PlanLook.Stone: case PlanLook.Chapel:
                {
                    var c = new Tint(0.66f, 0.63f, 0.56f);
                    Flat(a, b, 0f, T, 0f, c * 0.6f, 0.5f);
                    for (float u = Step(0.9f); u < b; u += 0.9f) { float k = Rnd(0.35f, 0.55f); Flat(u + 0.012f, u + k, 0.02f, T - 0.02f, F, c * Rnd(0.9f, 1.08f), 1f); Flat(u + k + 0.02f, u + 0.888f, 0.02f, T - 0.02f, F, c * Rnd(0.9f, 1.08f), 1f); }
                    break;
                }
                case PlanLook.Hospital: case PlanLook.Lab: case PlanLook.Office: case PlanLook.Hotel:
                {
                    // 시멘트 벽돌의 빈 속과 철근, 양쪽의 회칠
                    var c = new Tint(0.55f, 0.55f, 0.52f);
                    Flat(a, b, 0f, T, 0f, c, 1f);
                    Flat(a, b, 0f, 0.03f, F, new Tint(0.8f, 0.79f, 0.74f), 0.5f); Flat(a, b, T - 0.03f, T, F, new Tint(0.8f, 0.79f, 0.74f), 0.5f);
                    for (float u = Step(0.6f); u < b; u += 0.6f)
                    {
                        Flat(u - 0.006f, u + 0.006f, 0.03f, T - 0.03f, F, c * 0.6f, 0.3f);
                        Flat(u + 0.07f, u + 0.26f, 0.09f, T - 0.09f, F, c * 0.42f, 0.3f); Flat(u + 0.34f, u + 0.53f, 0.09f, T - 0.09f, F, c * 0.42f, 0.3f);
                        if (((int)Math.Round((u + p.Mid) / 0.6f) & 1) == 0) Flat(u + 0.145f, u + 0.185f, T * 0.5f - 0.02f, T * 0.5f + 0.02f, F * 2f, new Tint(0.5f, 0.3f, 0.2f), 0.3f);
                    }
                    break;
                }
                default:
                {
                    // 두 줄로 쌓은 벽돌. 넷에 한 켜는 마구리로 놓는다
                    var brick = look == PlanLook.Manor || look == PlanLook.Brick ? new Tint(0.56f, 0.32f, 0.25f) : new Tint(0.58f, 0.4f, 0.31f);
                    Flat(a, b, 0f, T, 0f, new Tint(0.62f, 0.59f, 0.53f), 0.7f);
                    for (float u = Step(0.24f); u < b; u += 0.24f)
                    {
                        if (((int)Math.Round((u + p.Mid) / 0.24f) & 3) == 0) { Flat(u + 0.008f, u + 0.116f, 0.022f, T - 0.022f, F, brick * Rnd(0.82f, 1.14f), 1f); Flat(u + 0.128f, u + 0.232f, 0.022f, T - 0.022f, F, brick * Rnd(0.82f, 1.14f), 1f); continue; }
                        Flat(u + 0.008f, u + 0.232f, 0.022f, T * 0.5f - 0.007f, F, brick * Rnd(0.82f, 1.14f), 1f); Flat(u + 0.008f, u + 0.232f, T * 0.5f + 0.007f, T - 0.022f, F, brick * Rnd(0.82f, 1.14f), 1f);
                    }
                    break;
                }
            }
            // 이가 빠진 자리와 모래
            for (int n = (int)((b - a) * 0.3f); n > 0; n--) { float u = Rnd(a, b), w = Rnd(0.06f, 0.2f); bool near = Odds(50); Flat(u, u + w, near ? 0f : T - 0.07f, near ? 0.07f : T, F * 3f, new Tint(0.3f, 0.28f, 0.25f), 0.8f); }
        }
    }
}
