using System;
using System.Collections.Generic;
using System.Numerics;

namespace Dollcov.Core.Progress
{
    /// <summary>켜진 등 하나: 자리, 빛무리의 반지름, 빛깔.</summary>
    public readonly struct ExitLamp
    {
        public readonly Vector3 At;
        public readonly float Radius;
        public readonly Tint Color;
        public ExitLamp(Vector3 at, float radius, Tint color) { At = at; Radius = radius; Color = color; }
    }

    /// <summary>탈출 지점의 그림 한 벌: 그물과 켜진 등, 불과 김이 나는 자리.</summary>
    public sealed class ExitDrawing
    {
        public readonly LandMesh Mesh = new LandMesh();
        public readonly List<ExitLamp> Lamps = new List<ExitLamp>();
        /// <summary>사람을 가릴 만큼 높은 덩이 (가장 낮은 모서리, 가장 높은 모서리). 카메라와 사람 사이에 들면 그림 전체를 감춘다.</summary>
        public readonly List<(Vector3 lo, Vector3 hi)> Tall = new List<(Vector3, Vector3)>();
        public readonly List<(PlumeKind kind, Vector3 at)> Plumes = new List<(PlumeKind, Vector3)>();
    }

    /// <summary>
    /// 탈출 지점의 생김새. 원점이 탈출 구역의 가운데이고 +z 가 바깥쪽이라, 걸어 들어오는 사람은 -z 에서 온다. 바닥은 y = 0.
    /// 같은 자리가 두 모습을 가진다: 열리면 차단기가 오르고 문짝이 젖혀지고 등이 켜지며, 닫히면 막히고 꺼진다.
    /// 충돌체가 없으므로 걸어 다니는 자리에는 가는 기둥과 낮은 것만 두고, 덩치 큰 것은 담장의 틈과 그 너머에 둔다 (ExitTests 가 본다).
    /// </summary>
    public sealed partial class ExitForms
    {
        static readonly Tint Iron = new Tint(0.3f, 0.31f, 0.33f), Steel = new Tint(0.55f, 0.58f, 0.6f), White = new Tint(0.84f, 0.82f, 0.76f), Dark = new Tint(0.05f, 0.05f, 0.06f), Red = new Tint(0.7f, 0.2f, 0.15f),
            Gold = new Tint(0.82f, 0.62f, 0.2f), Green = new Tint(0.2f, 0.62f, 0.3f), Cement = new Tint(0.56f, 0.55f, 0.52f), Timber = new Tint(0.45f, 0.34f, 0.24f), Canvas = new Tint(0.4f, 0.4f, 0.28f), Water = new Tint(0.1f, 0.15f, 0.16f);
        static readonly Tint Warm = new Tint(1f, 0.78f, 0.46f), Cool = new Tint(0.8f, 0.92f, 1f), Go = new Tint(0.35f, 1f, 0.5f);
        const LandSurf M = LandSurf.Metal, Wd = LandSurf.Wood, K = LandSurf.Concrete, P = LandSurf.Plaster, Br = LandSurf.Brick, R = LandSurf.Rock;
        static readonly Vector3 In = -Vector3.UnitZ, Out = Vector3.UnitZ, Right = Vector3.UnitX, Left = -Vector3.UnitX, Up = Vector3.UnitY, Down = -Vector3.UnitY;
        static readonly float[] Two = { -1f, 1f };
        static Vector3 V3(float x, float y, float z) => new Vector3(x, y, z);

        readonly LandBrush m;
        readonly ExitSpot S;
        readonly ExitDrawing D;
        readonly bool Open;
        readonly float W, G;
        bool Far => m.Far;
        bool Snow => S.Zone == MapLayout.Snow;
        bool Wild => S.Zone == MapLayout.Woods || S.Zone == MapLayout.Marsh || S.Zone == MapLayout.Snow;
        int V => S.Seed;
        Tint Lit => S.Toll || S.Tight ? new Tint(1f, 0.8f, 0.3f) : Go;
        /// <summary>틈 바로 바깥 (담장의 두께를 지난 자리).</summary>
        float O => W + 1f;

        ExitForms(ExitSpot s, bool open, ExitDrawing to, bool far)
        {
            S = s; Open = open; D = to; W = s.Wall; G = s.Gap > 0f ? s.Gap : 3f;
            m = new LandBrush(to.Mesh, LandmarkForms.WearOf(s.Zone), (int)s.Kind * 8 + s.Seed, far) { Whole = M, Merge = q => q == P ? M : q == R || q == LandSurf.RoofTile ? K : q };
        }

        /// <summary>탈출 지점 하나를 그린다.</summary>
        public static ExitDrawing Draw(ExitSpot s, bool open, bool far = false)
        {
            var d = new ExitDrawing();
            var f = new ExitForms(s, open, d, far);
            f.Post();
            if (s.Gap > 0f) d.Tall.Add((V3(-s.Gap - 1.4f, 0f, s.Wall - 0.6f), V3(s.Gap + 1.4f, 6.4f, s.Wall + 6f)));
            switch (s.Kind)
            {
                case ExitKind.Checkpoint: f.Checkpoint(); break;
                case ExitKind.Gate: f.Gate(); break;
                case ExitKind.Road: f.BigRoad(); break;
                case ExitKind.Bridge: f.Bridge(); break;
                case ExitKind.Trail: f.Trail(); break;
                case ExitKind.Logging: f.Logging(); break;
                case ExitKind.Subway: f.Subway(); break;
                case ExitKind.Tunnel: f.Tunnel(); break;
                case ExitKind.Mine: f.Mine(); break;
                case ExitKind.Crypt: f.Crypt(); break;
                case ExitKind.Drain: f.Drain(); break;
                case ExitKind.Sluice: f.Sluice(); break;
                case ExitKind.Vent: f.Vent(); break;
                case ExitKind.Boat: f.Boat(); break;
                case ExitKind.Rail: f.Rail(); break;
                case ExitKind.Smuggler: f.Smuggler(); break;
                case ExitKind.Plane: f.Plane(); break;
                case ExitKind.Heli: f.Heli(); break;
                case ExitKind.Lift: f.Lift(); break;
                case ExitKind.BusStop: f.BusStop(); break;
                case ExitKind.Dock: f.Dock(); break;
            }
            return d;
        }

        // ── 두루 쓰는 조각 ─────────────────────────────

        /// <summary>깃대가 선 거리 (ExtractionPoint 의 막는 기둥과 같다).</summary>
        public const float Flag = 3.2f;

        bool Room(float x, float z, float r) => S.Free == null || S.Free(x, z, r);

        /// <summary>비어 있는 쪽 (-1, 1). 두 쪽 다 막혔으면 0. 먼저 볼 쪽은 씨앗이 정한다.</summary>
        float Side(float x, float z, float r)
        {
            float a = V % 2 == 0 ? 1f : -1f;
            return Room(a * x, z, r) ? a : Room(-a * x, z, r) ? -a : 0f;
        }

        void Shine(float x, float y, float z, float r, Tint c) { if (Open) D.Lamps.Add(new ExitLamp(V3(x, y, z), r, c)); }

        /// <summary>등 하나: 열린 곳이면 환한 알과 빛무리, 닫힌 곳이면 꺼진 알.</summary>
        void Bulb(float x, float y, float z, float size, Tint c, float halo = 1f)
        {
            m.Ball(x, y, z, size, size, size, Open ? Tint.Mix(c, new Tint(1f, 1f, 1f), 0.45f) * 1.2f : new Tint(0.16f, 0.16f, 0.17f), P, 3, 6);
            Shine(x, y, z, halo, c);
        }

        /// <summary>손에 드는 등: 지붕과 살, 유리 속의 불.</summary>
        void Lantern(float x, float y, float z, Tint frame, Tint? light = null)
        {
            m.Drum(x, y, z, new[] { 0.11f, 0f, 0.11f, 0.05f }, 6, frame, M, frame);
            m.Drum(x, y + 0.27f, z, new[] { 0.13f, 0f, 0.03f, 0.1f }, 6, frame, M);
            if (!Far) foreach (float a in Two) { m.Rod(V3(x + a * 0.09f, y + 0.05f, z), V3(x + a * 0.09f, y + 0.27f, z), 0.01f, frame, M, 3); m.Rod(V3(x, y + 0.05f, z + a * 0.09f), V3(x, y + 0.27f, z + a * 0.09f), 0.01f, frame, M, 3); }
            Bulb(x, y + 0.16f, z, 0.13f, light ?? Warm, 1.1f);
        }

        /// <summary>벽이나 처마에 다는 갓등.</summary>
        void Hood(float x, float y, float z, Tint c, Tint? light = null, float halo = 1.3f)
        {
            m.Drum(x, y, z, new[] { 0.26f, 0f, 0.07f, 0.17f }, 8, c, M, c);
            Bulb(x, y - 0.02f, z, 0.17f, light ?? Warm, halo);
        }

        /// <summary>네모 간판. 글자는 안쪽(-z)에서 읽힌다.</summary>
        void Board(string text, float x, float y, float z, float w, float h, Tint back, Tint ink, LandSurf s = M, bool both = true)
        {
            m.Box(x, y, z, w, h, 0.07f, back, s, tex: 0.3f);
            float size = Math.Min(h * 0.62f, w * 0.9f / (text.Length * 1.12f));
            m.Text(text, x, y, z - 0.045f, size, In, ink);
            if (both) m.Text(text, x, y, z + 0.045f, size, Out, ink);
        }

        /// <summary>붉고 흰 빗금 막대.</summary>
        void Striped(Vector3 a, Vector3 b, float h, Tint one, Tint two, int parts)
        {
            if (Far) parts = Math.Min(parts, 4);
            for (int i = 0; i < parts; i++) m.Beam(Vector3.Lerp(a, b, i / (float)parts), Vector3.Lerp(a, b, (i + 1) / (float)parts), 0.07f, h, i % 2 == 0 ? one : two, M, i == parts - 1);
        }

        void Chain(Vector3 a, Vector3 b, float sag, int links = 14)
        {
            if (Far) { m.Cable(a, b, sag, 0.035f, Iron, 2); return; }
            var prev = a;
            for (int i = 1; i <= links; i++)
            {
                float t = i / (float)links; var q = Vector3.Lerp(a, b, t) - Up * (sag * 4f * t * (1f - t));
                m.Beam(prev, q, i % 2 == 0 ? 0.07f : 0.025f, i % 2 == 0 ? 0.025f : 0.07f, Steel * 0.75f, M);
                prev = q;
            }
        }

        /// <summary>구멍을 막은 널 조각들 (가위표). z 는 널의 안쪽 면.</summary>
        void Boarded(float half, float y0, float y1, float z, int planks)
        {
            for (int i = 0; i < planks; i++)
            {
                float y = y0 + (y1 - y0) * (i + 0.5f) / planks, tilt = m.Next(-7f, 7f);
                m.Box(m.Next(-0.1f, 0.1f), y, z + (i % 2) * 0.05f, half * 2f + 0.5f, 0.24f, 0.05f, Timber * m.Next(0.85f, 1.3f), Wd, 0f, 0f, tilt);
                if (!Far) foreach (float s in Two) m.Mark(s * half * 0.94f, y + s * half * 0.94f * (float)Math.Tan(tilt * 0.0174533f), z - 0.03f, 0.05f, 0.05f, In, Iron, M);
            }
        }

        void Cross(float x, float y, float z, float size)
        {
            foreach (float s in Two) m.Box(x, y, z, size, size * 0.17f, 0.05f, Red, M, 0f, 0f, s * 45f, tex: 0.2f);
        }

        /// <summary>찻길을 막는 콘크리트 토막. 담장 곁(사람이 지나지 않는 자리)에만 쓴다.</summary>
        void Blocker(float x, float z, float w, float yaw, bool stripe)
        {
            m.Place(x, 0f, z, 0f, yaw);
            m.Box(0f, 0.15f, 0f, w, 0.3f, 0.6f, Cement, K, cut: 0.5f);
            m.Box(0f, 0.58f, 0f, w, 0.56f, 0.38f, Cement * 1.05f, K, top: 0.96f, cut: 0.5f);
            if (stripe) for (int i = 0; i < 3; i++) m.Box(-w * 0.32f + i * w * 0.32f, 0.6f, 0f, w * 0.16f, 0.3f, 0.41f, Red, P, tex: 0.3f);
            m.Place();
        }

        void Sack(float x, float y, float z, float yaw) => m.Ball(x, y, z, 0.62f, 0.24f, 0.36f, new Tint(0.56f, 0.5f, 0.36f) * m.Next(0.85f, 1.1f), P, 4, 7, 0f, yaw);

        void Sacks(float x, float z, float yaw, int across, int rows)
        {
            double a = yaw * Math.PI / 180;
            if (Far) { m.Box(x, rows * 0.1f, z, across * 0.56f, rows * 0.2f, 0.36f, new Tint(0.56f, 0.5f, 0.36f), P, 0f, yaw, top: 0.5f); return; }
            for (int r = 0; r < rows; r++)
                for (int i = 0; i < across - r; i++) { float u = (i - (across - r - 1) * 0.5f) * 0.56f; Sack(x + u * (float)Math.Cos(a), 0.12f + r * 0.2f, z - u * (float)Math.Sin(a), yaw + m.Next(-6f, 6f)); }
        }

        /// <summary>나무 궤짝.</summary>
        void Case(float x, float y, float z, float s, float yaw, Tint c)
        {
            m.Place(x, y, z, 0f, yaw);
            m.Box(0f, s * 0.38f, 0f, s, s * 0.76f, s * 0.8f, c, Wd, cut: 0.5f);
            if (!Far) foreach (float a in Two) { m.Box(a * s * 0.42f, s * 0.38f, 0f, s * 0.09f, s * 0.78f, s * 0.84f, c * 0.75f, Wd); m.Box(0f, s * (0.38f + a * 0.3f), 0f, s * 1.02f, s * 0.08f, s * 0.83f, c * 0.8f, Wd); }
            m.Place();
        }

        void Barrel(float x, float z, Tint c) => m.Drum(x, 0f, z, new[] { 0.29f, 0f, 0.29f, 0.28f, 0.31f, 0.3f, 0.29f, 0.32f, 0.29f, 0.56f, 0.31f, 0.58f, 0.29f, 0.6f, 0.29f, 0.88f }, 10, c, M, c * 0.7f);

        /// <summary>울퉁불퉁한 바위.</summary>
        void Boulder(float x, float y, float z, float w, float h, float d, float yaw) => m.Ball(x, y, z, w, h, d, Stone * m.Next(0.85f, 1.1f), R, Far ? 3 : 4, Far ? 5 : 6, m.Next(-14f, 14f), yaw, m.Next(-14f, 14f));
        Tint Stone => Snow ? new Tint(0.56f, 0.59f, 0.64f) : S.Zone == MapLayout.Marsh ? new Tint(0.42f, 0.45f, 0.37f) : new Tint(0.5f, 0.5f, 0.46f);

        /// <summary>이름을 적은 푯말과 작은 깃발, 통행료와 좁은 곳의 표시. 고리 바로 밖 빈 자리에 선다.</summary>
        void Post()
        {
            bool wood = Wild || S.Kind == ExitKind.Smuggler;
            var pole = wood ? Timber * 0.9f : Iron * 1.2f;
            // 깃대는 세계의 동쪽 3.2m 에 늘 서 있던 기둥(막는 자리) 그대로다. 그림 좌표로 옮겨 세운다
            double turn = S.Yaw * Math.PI / 180; float fx = Flag * (float)Math.Cos(turn), fz = Flag * (float)Math.Sin(turn);
            bool same = Math.Abs(fx) > 2f;   // 길 옆이면 이름판도 함께 단다
            m.Rod(V3(fx, 0f, fz), V3(fx, 3.3f, fz), 0.055f, pole, wood ? Wd : M, 6); m.Ball(fx, 3.33f, fz, 0.13f, 0.13f, 0.13f, Gold, M, 3, 6); m.Drum(fx, 0f, fz, new[] { 0.16f, 0f, 0.12f, 0.1f }, 8, Cement, K, Cement);
            // 깃발: 열리면 초록(조건이 있으면 노랑)으로 꼭대기에서 펴지고, 닫히면 붉게 내려 걸린다
            var flag = !Open ? Red * 0.75f : S.Toll || S.Tight ? Gold : Green; float dx = fx >= 0f ? 1f : -1f;
            if (Open) m.Leaf(V3(fx, 2.66f, fz), V3(fx, 3.24f, fz), V3(fx + dx * 0.95f, 3.1f, fz + 0.16f), V3(fx + dx * 0.88f, 2.6f, fz + 0.12f), In, flag, P);
            else m.Leaf(V3(fx + dx * 0.05f, 0.95f, fz), V3(fx + dx * 0.05f, 1.95f, fz), V3(fx + dx * 0.3f, 1.8f, fz + 0.05f), V3(fx + dx * 0.24f, 0.9f, fz + 0.06f), In, flag, P);

            float z = -0.6f, x = 4.3f, side;
            if (same) { z = 0f; side = Math.Sign(fx); x = Math.Abs(fx); }
            else
            {
                side = Side(x, z, 0.35f);
                if (side == 0f) { z = 2.6f; side = Side(x, z, 0.35f); }
                if (side == 0f) { z = -3.2f; side = Side(x, z, 0.35f); }
                if (side == 0f) { z = -0.6f; side = 1f; x = 3.9f; }
            }
            x *= side;
            if (!same) { if (wood) m.Beam(V3(x, 0f, z), V3(x + 0.03f, 2.3f, z), 0.11f, 0.11f, pole, Wd, true); else m.Rod(V3(x, 0f, z), V3(x, 2.3f, z), 0.05f, pole, M, 6); }
            // 이름판은 들어오는 사람을 본다
            float wide = Math.Min(2.1f, 0.5f + S.Name.Length * 0.19f), bx = x + side * (wide * 0.5f - 0.2f);
            Board(S.Name, bx, 2.02f, z - 0.08f, wide, 0.34f, wood ? Timber * 1.25f : Open ? new Tint(0.14f, 0.34f, 0.24f) : new Tint(0.28f, 0.28f, 0.29f), White, wood ? Wd : M);
            if (!Open) { m.Box(bx, 2.02f, z - 0.15f, wide * 1.05f, 0.09f, 0.03f, Red, Wd, 0f, 0f, 9f, tex: 0.2f); }
            float y = 1.58f;
            if (S.Toll)
            {
                float tx = x + side * 0.28f;
                m.Box(tx, y, z - 0.08f, 0.95f, 0.34f, 0.06f, Gold, M, tex: 0.2f);
                m.Text("통행료", tx + 0.13f, y, z - 0.12f, 0.17f, In, Dark);
                Coin(tx - 0.34f, y, z - 0.12f, 0.1f);
                TollBox(side * 4.35f, same ? 1.1f : z + 0.5f);
            }
            if (S.Tight) PackSign(x + side * 0.2f, y - 0.1f, z - 0.1f);
            // 고리 둘레의 낮은 등 둘
            foreach (float s in Two)
            {
                float gx = s * 3.95f, gz = s == side ? -2.6f : -0.6f;
                
                if (!Room(gx, gz, 0.2f)) continue;
                if (wood) { m.Beam(V3(gx, 0f, gz), V3(gx, 0.62f, gz), 0.09f, 0.09f, pole, Wd, true); Lantern(gx, 0.62f, gz, Iron, S.Toll || S.Tight ? Lit : (Tint?)null); }
                else { m.Drum(gx, 0f, gz, new[] { 0.09f, 0f, 0.07f, 0.7f }, 7, S.Toll || S.Tight ? Gold : Iron, M); Bulb(gx, 0.78f, gz, 0.15f, Lit, 0.9f); }
            }
        }

        void Coin(float x, float y, float z, float r)
        {
            if (Far) return;
            var l = new Vector3[10];
            for (int i = 0; i < 10; i++) { double a = i * Math.PI / 5; l[i] = V3(x + (float)Math.Cos(a) * r, y + (float)Math.Sin(a) * r, z); }
            m.Plate(l, In, new Tint(0.98f, 0.9f, 0.55f), M, 0.1f, false);
            m.Mark(x, y, z - 0.005f, r * 0.9f, r * 0.9f, In, Gold * 0.7f, M, 45f);
        }

        /// <summary>돈을 넣는 함: 궤짝 위의 금고와 저금통 구멍, 흩어진 동전.</summary>
        void TollBox(float x, float z)
        {
            m.Box(x, 0.3f, z, 0.56f, 0.6f, 0.4f, Timber, Wd, cut: 0.4f);
            m.Box(x, 0.75f, z, 0.4f, 0.28f, 0.3f, Open ? new Tint(0.3f, 0.42f, 0.34f) : Iron, M, rx: 0f, ry: 4f);
            if (Far) return;
            m.Mark(x, 0.78f, z - 0.165f, 0.18f, 0.035f, In, Dark, M);
            Coin(x, 0.69f, z - 0.166f, 0.05f);
            if (Open) for (int i = 0; i < 4; i++) m.Drum(x - 0.18f + i * 0.1f, 0.6f, z - 0.17f, new[] { 0.035f, 0f, 0.035f, 0.02f + i % 3 * 0.02f }, 6, new Tint(0.95f, 0.8f, 0.35f), M, new Tint(0.98f, 0.88f, 0.5f));
        }

        /// <summary>배낭에 붉은 줄을 그은 그림판과, 먼저 지나간 사람들이 벗어 두고 간 배낭.</summary>
        void PackSign(float x, float y, float z)
        {
            m.Box(x, y, z, 0.62f, 0.62f, 0.05f, White, M, tex: 0.2f);
            m.Mark(x, y - 0.04f, z - 0.03f, 0.3f, 0.34f, In, Iron, M); m.Mark(x, y + 0.17f, z - 0.03f, 0.2f, 0.08f, In, Iron, M); m.Mark(x, y - 0.09f, z - 0.034f, 0.2f, 0.13f, In, Steel, M);
            m.Mark(x, y, z - 0.04f, 0.76f, 0.07f, In, Red, M, 45f);
            float px = Math.Sign(x) * 4.6f, pz = z + 1.5f;
            if (!Room(px, pz, 0.4f)) return;
            for (int i = 0; i < 2; i++)
            {
                var c = i == 0 ? new Tint(0.34f, 0.38f, 0.25f) : new Tint(0.45f, 0.3f, 0.22f); float bx = px + i * 0.5f * Math.Sign(x), bz = pz + i * 0.3f;
                m.Box(bx, 0.22f, bz, 0.36f, 0.42f, 0.24f, c, P, i * 68f, i * 30f, 8f, tex: 0.3f); m.Box(bx, 0.17f, bz - 0.16f, 0.26f, 0.2f, 0.1f, c * 0.8f, P, 0f, i * 30f, 8f, tex: 0.3f);
            }
        }

        // ── 틈과 그 너머 ─────────────────────────────

        /// <summary>바닥에 깐 판 (y 는 지도의 땅과 겹쳐 번쩍이지 않을 높이).</summary>
        void Floor(float x0, float z0, float x1, float z1, float y, Tint a, Tint b, LandSurf s, int parts = 4)
        {
            if (Far) parts = 1;
            for (int i = 0; i < parts; i++)
            {
                float p = z0 + (z1 - z0) * i / parts, q = z0 + (z1 - z0) * (i + 1) / parts;
                m.Quad(V3(x0, y, p), V3(x0, y, q), V3(x1, y, q), V3(x1, y, p), Up, Tint.Mix(a, b, (i + 0.5f) / parts), s, 0f, 0.6f, false);
            }
        }

        /// <summary>담장의 틈 양쪽에 세우는 기둥.</summary>
        void Pillars(float half, float h, float w, Tint c, LandSurf s, Tint cap)
        {
            foreach (float q in Two)
            {
                m.Box(q * (half + w * 0.5f - 0.05f), h * 0.5f, W + 0.5f, w, h, 1.3f, c, s, cut: 0.9f);
                m.Box(q * (half + w * 0.5f - 0.05f), h + 0.08f, W + 0.5f, w + 0.2f, 0.18f, 1.5f, cap, s);
                m.Box(q * (half + w * 0.5f - 0.05f), 0.2f, W + 0.5f, w + 0.12f, 0.4f, 1.42f, cap * 0.8f, s);
            }
        }

        /// <summary>담장 밖으로 이어지는 길과 양옆의 둔덕, 먼 풍경.</summary>
        void Beyond(float half, int path, float length = 34f)
        {
            var c = path == 2 ? S.Tar : S.Dirt;
            if (path > 0)
            {
                Floor(-half, W + 0.1f, half, W + length, 0.035f, c, c * 0.85f, path == 2 ? K : R, 5);
                if (path == 2 && !Far)
                    for (float z = O + 1f; z < W + length - 2f; z += 4f) m.Mark(0f, 0.045f, z, 0.14f, 2f, Up, White * 0.8f, P);
                if (path == 1 && !Far) foreach (float s in Two) Floor(s * 0.75f - 0.22f, W + 0.1f, s * 0.75f + 0.22f, W + length * 0.8f, 0.045f, c * 0.75f, c * 0.7f, R, 3);
            }
            // 양옆의 둔덕: 길만 트여 보인다
            var turf = Snow ? new Tint(0.78f, 0.81f, 0.86f) : S.Ground;
            for (int i = 0; i < 3; i++)
                foreach (float s in Two)
                    m.Ball(s * (half + 5.4f + i * 0.8f), -0.5f, W + 6f + i * 9f, 7.5f + i, 3.6f + i * 0.9f + m.Next(0f, 0.8f), 11f, turf * m.Next(0.9f, 1.08f), R, Far ? 3 : 4, Far ? 6 : 8);
            Backdrop(half, W + length);
        }

        /// <summary>길 끝의 풍경: 숲은 바늘잎나무, 도심은 건물, 공장은 굴뚝, 늪은 갈대. 안개에 묻혀 윤곽만 보인다.</summary>
        void Backdrop(float half, float z)
        {
            if (S.Zone == MapLayout.Downtown || S.Zone == MapLayout.Residential || S.Zone == MapLayout.Hospital)
            {
                for (int i = 0; i < 4; i++)
                {
                    float s = Two[i % 2], h = (S.Zone == MapLayout.Downtown ? 11f : 5f) + m.Next(0f, 5f), x = s * (half + 6f + m.Next(0f, 3f)), d = W + 15f + i * 5f; var c = Tint.Mix(Cement, new Tint(0.44f, 0.4f, 0.4f), m.Next(0f, 1f)) * 0.8f;
                    m.Box(x, h * 0.5f, d, 7f, h, 6f, c, K, tex: 0.6f);
                    if (!Far) for (float y = 1.8f; y < h - 1f; y += 2.3f) for (int k = -1; k < 2; k++) { m.Mark(x + k * 2f, y, d - 3.02f, 1f, 1.2f, In, new Tint(0.12f, 0.15f, 0.18f), M); m.Mark(x - s * 3.52f, y, d + k * 1.9f, 1f, 1.2f, Right * -s, new Tint(0.12f, 0.15f, 0.18f), M); }
                }
                return;
            }
            if (S.Zone == MapLayout.Factory || S.Zone == MapLayout.Port)
            {
                for (int i = 0; i < 2; i++) { float s = Two[i], h = 13f + m.Next(0f, 5f); m.Drum(s * (half + 7f), 0f, z - 7f * i, new[] { 1.3f, 0f, 0.9f, h }, 9, Tint.Mix(new Tint(0.5f, 0.34f, 0.28f), Cement, i), Br, Dark); m.Box(s * (half + 9f), 2.6f, z - 12f, 9f, 5.2f, 7f, Steel * 0.7f, M, tex: 0.7f); }
                return;
            }
            bool marsh = S.Zone == MapLayout.Marsh;
            for (int i = 0; i < 9; i++)
            {
                float s = Two[i % 2], x = s * (half + 3.4f + m.Next(0f, 4.5f)), d = W + 5f + i * 3.1f, h = m.Next(4.2f, 8f); var c = (Snow ? new Tint(0.3f, 0.38f, 0.36f) : new Tint(0.19f, 0.28f, 0.17f)) * m.Next(0.85f, 1.15f);
                if (marsh)
                {
                    for (int k = 0; k < (Far ? 2 : 7); k++) { float a = x + (k - 3) * 0.22f * (k % 2 == 0 ? 1f : 1.7f), t = 1.5f + (k * 7 % 5) * 0.2f; m.Beam(V3(a, 0f, d + k % 3 * 0.3f), V3(a + 0.12f * (k % 3 - 1), t, d + k % 3 * 0.3f), 0.05f, 0.05f, new Tint(0.44f, 0.44f, 0.24f), Wd); if (k % 2 == 0) m.Drum(a + 0.12f * (k % 3 - 1), t, d + k % 3 * 0.3f, new[] { 0.05f, 0f, 0.05f, 0.24f }, 5, new Tint(0.3f, 0.2f, 0.13f), Wd); }
                    continue;
                }
                m.Rod(V3(x, 0f, d), V3(x, h * 0.3f, d), 0.16f, Timber * 0.7f, Wd, 5);
                for (int k = 0; k < 3; k++) { if (Far && k == 1) continue; float y = h * (0.2f + k * 0.24f), r = h * (0.24f - k * 0.055f); m.Drum(x, y, d, new[] { r, 0f, 0.02f, h * 0.38f }, 7, Snow && k > 0 ? Tint.Mix(c, White, 0.45f) : c * (0.85f + k * 0.12f), R); }
            }
        }

        /// <summary>문짝 둘. 열리면 바깥으로 젖혀지고 닫히면 맞닿는다. leaf 는 문짝 하나를 (경첩이 원점, +x 로 너비) 그린다.</summary>
        void Leaves(float half, Action<float> leaf, float z)
        {
            foreach (float s in Two)
            {
                // 왼쪽 문짝은 경첩이 -half 이고 +x 로, 오른쪽은 돌려서 -x 로 뻗는다
                float yaw = s < 0f ? (Open ? -80f : 0f) : (Open ? 260f : 180f);
                m.Place(s * half, 0f, z, 0f, yaw);
                leaf(s);
                m.Place();
            }
        }

        /// <summary>차단기: 기계 상자와 무게추, 빗금 막대. 열리면 하늘로 서고 닫히면 길을 가로지른다.</summary>
        void Boom(float z, float half)
        {
            float s = Side(half + 0.5f, z, 0.35f);
            if (s == 0f) { z += 1.6f; s = Side(half + 0.5f, z, 0.3f); }
            if (s == 0f) s = 1f;
            float x = s * (half + 0.5f), len = half * 2f + 0.7f;
            m.Box(x, 0.5f, z, 0.42f, 1f, 0.42f, Gold, M, cut: 0.4f); m.Box(x, 1.04f, z, 0.48f, 0.08f, 0.48f, Iron, M);
            if (!Far) { m.Mark(x, 0.5f, z - 0.215f, 0.3f, 0.5f, In, Gold * 0.75f, M); m.Box(x, 0.06f, z, 0.7f, 0.12f, 0.7f, Cement, K); }
            float a = (Open ? 82f : 0f) * (float)Math.PI / 180f; var d = V3(-s * (float)Math.Cos(a), (float)Math.Sin(a), 0f); var hub = V3(x, 1.02f, z - 0.27f);
            Striped(hub + d * 0.1f, hub + d * len, 0.13f, Red, White, 9);
            m.Beam(hub, hub - d * 0.6f, 0.1f, 0.26f, Iron, M, true); m.Rod(hub, hub + Out * 0.3f, 0.07f, Iron, M, 6);
            if (!Open)
            {
                // 막대 가운데의 둥근 멈춤 표지와 받침 기둥
                var c = hub + d * (len * 0.5f); m.Drum(c.X, c.Y - 0.05f, c.Z - 0.04f, new[] { 0.3f, 0f, 0.3f, 0.03f }, 10, Red, M, Red, -90f); m.Mark(c.X, c.Y - 0.05f, c.Z - 0.08f, 0.4f, 0.1f, In, White, P);
                float e = -s * (half + 0.25f); if (Room(e, z, 0.15f)) m.Beam(V3(e, 0f, z - 0.27f), V3(e, 0.95f, z - 0.27f), 0.08f, 0.08f, Iron, M, true);
            }
            m.Box(x, 1.2f, z, 0.1f, 0.24f, 0.1f, Iron, M); Bulb(x, 1.4f, z, 0.2f, Go, 1.2f);
        }

        /// <summary>둥근 대롱의 벽. inward 면 안쪽이 보인다. 각도는 도(0 이 +x, 90 이 위).</summary>
        void Tube(float cx, float cy, float z0, float z1, float rx, float ry, int sides, bool inward, Tint a, Tint b, LandSurf s, float from = 0f, float to = 360f, int cuts = 1)
        {
            if (Far) { sides = Math.Min(sides, 7); cuts = 1; }
            Vector3 At(int i, float z) { double t = (from + (to - from) * i / sides) * Math.PI / 180; return V3(cx + (float)Math.Cos(t) * rx, cy + (float)Math.Sin(t) * ry, z); }
            for (int c = 0; c < cuts; c++)
                for (int i = 0; i < sides; i++)
                {
                    float p = z0 + (z1 - z0) * c / cuts, q = z0 + (z1 - z0) * (c + 1) / cuts; double mid = (from + (to - from) * (i + 0.5f) / sides) * Math.PI / 180;
                    var n = V3((float)Math.Cos(mid) / rx, (float)Math.Sin(mid) / ry, 0f);
                    m.Quad(At(i, p), At(i + 1, p), At(i + 1, q), At(i, q), inward ? -n : n, Tint.Mix(a, b, (c + 0.5f) / cuts), s, 0f, 0.4f, false);
                }
        }

        /// <summary>구멍을 뚫은 네모 벽 (z 면 하나). 둥근 구멍의 가운데는 (cx, cy), 벽은 x0~x1, 0~top.</summary>
        void Holed(float x0, float x1, float top, float cx, float cy, float rx, float ry, float z, Tint c, LandSurf s, int sides = 16)
        {
            if (Far) sides = 8;
            Vector3 Rim(double t) { double a = Math.Cos(t), b = Math.Sin(t), k = 1 / Math.Sqrt(a * a / (rx * rx) + b * b / (ry * ry)); return V3(cx + (float)(a * k), Math.Max(0f, cy + (float)(b * k)), z); }
            Vector3 Edge(double t)
            {
                float a = (float)Math.Cos(t), b = (float)Math.Sin(t), k = 1e9f;
                if (a > 1e-4f) k = Math.Min(k, (x1 - cx) / a); else if (a < -1e-4f) k = Math.Min(k, (x0 - cx) / a);
                if (b > 1e-4f) k = Math.Min(k, (top - cy) / b); else if (b < -1e-4f) k = Math.Min(k, -cy / b);
                return V3(cx + a * k, cy + b * k, z);
            }
            var l = new List<double>();
            for (int i = 0; i < sides; i++) l.Add(i * 2 * Math.PI / sides);
            foreach (var q in new[] { (x1, top), (x0, top), (x0, 0f), (x1, 0f) }) { double t = Math.Atan2(q.Item2 - cy, q.Item1 - cx); l.Add(t < 0 ? t + 2 * Math.PI : t); }
            // 구멍이 땅에 닿는 자리에서 끊는다
            if (cy < ry) { double t = Math.Atan2(cy, rx * Math.Sqrt(1 - cy * cy / (ry * ry))); l.Add(Math.PI + t); l.Add(2 * Math.PI - t); }
            l.Sort();
            for (int i = 0; i < l.Count; i++)
            {
                double a = l[i], b = i + 1 < l.Count ? l[i + 1] : l[0] + 2 * Math.PI;
                if (b - a < 1e-4 || Rim((a + b) / 2).Y <= 0f) continue;
                m.Quad(Rim(a), Edge(a), Edge(b), Rim(b), In, c, s, 1.1f, 0.6f);
            }
        }

        void Water2(float x0, float z0, float x1, float z1, float y)
        {
            Floor(x0, z0, x1, z1, y, Water, Water * 1.3f, P, 2);
            if (Far) return;
            for (int i = 0; i < 9; i++) m.Mark(x0 + (x1 - x0) * m.Next(0.08f, 0.92f), y + 0.006f, z0 + (z1 - z0) * m.Next(0.05f, 0.95f), m.Next(0.7f, 2.2f), 0.05f, Up, new Tint(0.36f, 0.44f, 0.45f), P);
        }
    }
}
