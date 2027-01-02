using System;
using System.Collections.Generic;
using System.Numerics;
using Dollcov.Core.Nature;

namespace Dollcov.Core.Progress
{
    /// <summary>
    /// 밤의 작은 불빛: 머리 위의 등 줄과 늪의 등잔, 진지의 등불, 도심지 가게 간판에 남은 글자. 조명이 아니라 빛나는 면과 바닥에 얹는 번짐뿐이고,
    /// 지도 전체가 그물 하나다 (셰이더 Dollcov/Glow). 꺼진 등과 켜진 등은 자리로 정해 판마다 같다. 적의 눈과 밤의 규칙은 이것을 읽지 않는다.
    /// </summary>
    public sealed class NightGlow
    {
        /// <summary>가로등의 세기: 바닥에 곱하는 정도, 그냥 더하는 정도, 등 둘레 빛무리, 번짐의 반지름. 작은 불빛은 늘 이보다 약하다.</summary>
        public const float StreetPool = 1.5f, StreetAdd = 0.09f, StreetHalo = 0.9f, StreetRadius = 6.5f;
        /// <summary>바닥 번짐에 그냥 더하는 몫 (곱하는 몫이 1 일 때).</summary>
        public const float PoolAdd = 0.06f;
        /// <summary>번짐을 까는 높이. 널마루(0.1m) 위에서도 묻히지 않는다.</summary>
        public const float PoolY = 0.125f;

        static readonly Vector3 s_Bulb = new Vector3(1f, 0.82f, 0.5f), s_Oil = new Vector3(1f, 0.68f, 0.28f), s_Camp = new Vector3(1f, 0.62f, 0.26f);
        static readonly Vector3[] s_Neon = { new Vector3(1f, 0.36f, 0.42f), new Vector3(0.36f, 0.9f, 0.82f), new Vector3(1f, 0.72f, 0.34f) };

        public readonly List<Vector3> V = new List<Vector3>(), C = new List<Vector3>();
        public readonly List<Vector2> Uv = new List<Vector2>();
        /// <summary>x: 깜박임의 씨앗(고장 난 등은 양수, 흔들리는 불꽃은 음수), y: 0 이면 바닥의 번짐, 크면 빛나는 면의 세기(<see cref="PoolAdd"/> 의 몇 배).</summary>
        public readonly List<Vector2> Fault = new List<Vector2>();
        /// <summary>줄과 함께 흔들리는 정도: 미는 쪽(x, z), 줄에서 처진 깊이, 때의 어긋남.</summary>
        public readonly List<Vector4> Sway = new List<Vector4>();
        public readonly List<int> T = new List<int>();
        /// <summary>바닥의 번짐: 자리(x, z), 반지름, 세기.</summary>
        public readonly List<Vector4> Pools = new List<Vector4>();
        /// <summary>불이 남은 간판: 자리와 깜박임의 씨앗(w). 지직거리는 소리(<see cref="SmallSounds"/>)가 쓴다.</summary>
        public readonly List<Vector4> Neon = new List<Vector4>();
        public int Faces => T.Count / 3;
        /// <summary>켜진 전구, 등잔, 진지의 등불, 간판의 글자.</summary>
        public int Bulbs, Lanterns, Camps, Letters;

        readonly MapPlan m_Plan;
        readonly float m_Spread, m_Dim, m_Soft;

        /// <param name="snowy">눈밭은 본디 밝아 바닥의 번짐을 줄인다.</param>
        public NightGlow(MapPlan plan, Weather weather, bool snowy)
        {
            m_Plan = plan;
            m_Spread = SpreadOf(weather); m_Dim = DimOf(weather); m_Soft = snowy ? 0.55f : 1f;
        }

        /// <summary>가로등과 같은 때에 켜지고 꺼진다. 0 이면 그리지 않는다.</summary>
        public static float LevelAt(float darkness) => Math.Max(0f, Math.Min(1f, (darkness - 0.25f) / 0.6f));
        /// <summary>안개와 비에는 번짐이 커지고 옅어진다.</summary>
        public static float SpreadOf(Weather w) => w == Weather.Fog ? 1.4f : w == Weather.Rain || w == Weather.Blizzard ? 1.25f : 1f;
        public static float DimOf(Weather w) => w == Weather.Fog ? 0.7f : w == Weather.Rain || w == Weather.Blizzard ? 0.8f : 1f;

        // ── 등 줄과 등잔 ───────────────────────────

        public void Line(OverheadLine l)
        {
            bool oil = l.Kind == OverheadKind.Lantern;
            if (!oil && l.Kind != OverheadKind.Lamps) return;
            // 모양을 그리는 차례를 그대로 밟아 깨지거나 꺼진 것을 가린다
            var lit = new List<Vector3>();
            OverheadShapes.Draw(new StirMesh(), l, lit);
            var along = StirMesh.Unit(new Vector3(l.B.X - l.A.X, 0f, l.B.Z - l.A.Z));
            float flat = Vector3.Dot(l.B - l.A, along);
            foreach (var p in lit)
            {
                float deep = Math.Max(0f, l.Chord(Vector3.Dot(p - l.A, along) / flat).Y - p.Y);
                var sway = new Vector4(-along.Z, along.X, deep, l.Seed % 628 * 0.01f);
                float seed = oil ? Waver(p.X, p.Z) : LivingRules.Faulty(p.X, p.Z);
                if (oil) { Lanterns++; Shine(p, 0.062f, 0.085f, 0.62f, 0.42f, 0.24f, s_Oil, seed, sway, along); Pool(p.X, PoolY, p.Z, 2.3f, 0.42f, s_Oil, seed); }
                else { Bulbs++; Shine(p, 0.062f, 0.05f, 0.66f, 0.34f, 0.2f, s_Bulb, seed, sway, along); Pool(p.X, PoolY, p.Z, 1.9f, 0.3f, s_Bulb, seed); }
            }
        }

        // ── 진지의 등불 ───────────────────────────

        /// <summary>바닥에 놓인 등불 (유리의 가운데). 다섯에 하나는 꺼져 있다.</summary>
        public void Camp(float x, float y, float z)
        {
            if (LivingRules.Pick(x, z, 61, 5) == 0) return;
            Camps++;
            float seed = Waver(x, z);
            Shine(new Vector3(x, y, z), 0.045f, 0.045f, 0.6f, 0.3f, 0.22f, s_Camp, seed, default, Vector3.UnitX);
            // 나란히 놓인 등불은 번짐 하나를 나눈다
            foreach (var p in m_CampPools) if ((p.X - x) * (p.X - x) + (p.Y - z) * (p.Y - z) < 2.25f) return;
            m_CampPools.Add(new Vector2(x, z));
            Pool(x, Math.Max(PoolY, y - 0.05f), z, 2f, 0.5f, s_Camp, seed);
        }
        readonly List<Vector2> m_CampPools = new List<Vector2>();

        // ── 간판 ────────────────────────────────

        /// <summary>불이 남은 간판인지. 셋에 하나쯤이다.</summary>
        public static bool SignLit(float x, float z) => LivingRules.Pick(x, z, 67, 100) < 34;

        /// <summary>간판에 남은 한두 글자. 벽의 자리는 <see cref="OverheadRules.Note"/> 와 같고, skin 은 벽에 덧댄 널의 두께다.</summary>
        public void Sign(PlanWall wall, float mid, float side, FacadeMark k, float skin)
        {
            if (k.Kind != FacadeKind.Sign || string.IsNullOrEmpty(k.Text)) return;
            var along = wall.AlongX ? new Vector3(side, 0f, 0f) : new Vector3(0f, 0f, side);
            var away = wall.AlongX ? new Vector3(0f, 0f, -side) : new Vector3(side, 0f, 0f);
            Vector3 foot = wall.AlongX ? new Vector3(mid, 0f, wall.Line) : new Vector3(wall.Line, 0f, mid);
            Vector3 At(float u, float y, float o) => foot + along * u + Vector3.UnitY * y + away * (PlanBuilding.WallThickness * 0.5f + skin + o);
            var mid3 = At(k.U, k.Y, 0f);
            if (!SignLit(mid3.X, mid3.Z)) return;
            int n = k.Text.Length, one = LivingRules.Pick(mid3.X, mid3.Z, 71, n), two = n > 2 && LivingRules.Pick(mid3.X, mid3.Z, 73, 2) == 0 ? (one + 1 + LivingRules.Pick(mid3.X, mid3.Z, 79, n - 1)) % n : -1;
            var tone = s_Neon[LivingRules.Pick(mid3.X, mid3.Z, 83, s_Neon.Length)];
            float high = k.H - 0.16f, step = high * 1.06f, tall = high * 0.92f, wide = tall * 0.88f;
            bool noted = false;
            foreach (int i in new[] { one, two })
            {
                if (i < 0 || k.Text[i] == ' ') continue;
                Letters++;
                // 글자의 자리는 FacadeShapes 의 간판과 같다
                float u = k.U + (k.H - 0.1f) * 0.5f + (i - (n - 1) * 0.5f) * step, seed = 1f + LivingRules.Pick(mid3.X, mid3.Z, 89 + i, 100) * 0.061f;
                if (!noted) { noted = true; var n3 = At(u, k.Y, 0.125f); Neon.Add(new Vector4(n3.X, n3.Y, n3.Z, seed)); }
                foreach (var s in FacadeText.Of(k.Text[i]))
                {
                    float u0 = u + (s.X0 - 0.5f) * wide, y0 = k.Y + (s.Y0 - 0.5f) * tall, u1 = u + (s.X1 - 0.5f) * wide, y1 = k.Y + (s.Y1 - 0.5f) * tall;
                    float du = u1 - u0, dy = y1 - y0, len = (float)Math.Sqrt(du * du + dy * dy), half = high * 0.1f * s.Weight;
                    if (len < 0.004f) continue;
                    float su = -dy / len * half, sy = du / len * half;
                    Quad(At(u0 - su, y0 - sy, 0.122f), At(u0 + su, y0 + sy, 0.122f), At(u1 + su, y1 + sy, 0.122f), At(u1 - su, y1 - sy, 0.122f), new Vector2(-1f, 0f), new Vector2(1f, 0f), new Vector2(1f, 0f), new Vector2(-1f, 0f), tone, seed, 0.62f * m_Dim, default);
                }
                float r = high * 0.95f * m_Spread;
                Quad(At(u - r, k.Y - r, 0.125f), At(u - r, k.Y + r, 0.125f), At(u + r, k.Y + r, 0.125f), At(u + r, k.Y - r, 0.125f), new Vector2(-1f, -1f), new Vector2(-1f, 1f), new Vector2(1f, 1f), new Vector2(1f, -1f), tone, seed, 0.2f * m_Dim, default);
                var g = At(u, 0f, 0.7f);
                Pool(g.X, PoolY, g.Z, 1.7f, 0.22f, tone, seed);
            }
        }

        // ── 면 ──────────────────────────────────

        static float Waver(float x, float z) => -1f - LivingRules.Pick(x, z, 59, 100) * 0.061f;

        /// <summary>등 하나: 유리를 두른 네 면과 윗면, 그 둘레의 빛무리.</summary>
        void Shine(Vector3 p, float half, float tall, float power, float halo, float soft, Vector3 tone, float seed, Vector4 sway, Vector3 along)
        {
            Vector3 a = along * half, b = new Vector3(-along.Z, 0f, along.X) * half, up = Vector3.UnitY * tall;
            Vector3[] ring = { -a - b, a - b, a + b, -a + b };
            // 가장자리까지 고르게 밝고 살짝만 옅어진다
            Vector2 u0 = new Vector2(-0.45f, -0.45f), u1 = new Vector2(-0.45f, 0.45f), u2 = new Vector2(0.45f, 0.45f), u3 = new Vector2(0.45f, -0.45f);
            for (int i = 0; i < 4; i++) { var q = ring[i]; var s = ring[(i + 1) % 4]; Quad(p + q - up, p + q + up, p + s + up, p + s - up, u0, u1, u2, u3, tone, seed, power * m_Dim, sway); }
            if (sway.Z > 0f && tall < 0.06f) Quad(p + ring[0] + up, p + ring[3] + up, p + ring[2] + up, p + ring[1] + up, u0, u1, u2, u3, tone, seed, power * m_Dim, sway);
            float r = halo * m_Spread;
            Quad(p + new Vector3(-r, 0f, -r), p + new Vector3(-r, 0f, r), p + new Vector3(r, 0f, r), p + new Vector3(r, 0f, -r), new Vector2(-1f, -1f), new Vector2(-1f, 1f), new Vector2(1f, 1f), new Vector2(1f, -1f), tone, seed, soft * m_Dim, sway);
        }

        void Quad(Vector3 a, Vector3 b, Vector3 c, Vector3 d, Vector2 ua, Vector2 ub, Vector2 uc, Vector2 ud, Vector3 tone, float seed, float shine, Vector4 sway)
        {
            int n = V.Count;
            V.Add(a); V.Add(b); V.Add(c); V.Add(d);
            Uv.Add(ua); Uv.Add(ub); Uv.Add(uc); Uv.Add(ud);
            for (int i = 0; i < 4; i++) { C.Add(tone); Fault.Add(new Vector2(seed, shine / PoolAdd)); Sway.Add(sway); }
            T.Add(n); T.Add(n + 1); T.Add(n + 2); T.Add(n); T.Add(n + 2); T.Add(n + 3);
        }

        /// <summary>바닥의 둥근 번짐. 벽 너머로는 새지 않게 잘라 낸다.</summary>
        void Pool(float x, float y, float z, float r, float power, Vector3 tone, float seed)
        {
            r *= m_Spread; power *= m_Dim * m_Soft;
            float x0 = x - r, x1 = x + r, z0 = z - r, z1 = z + r;
            foreach (var b in m_Plan.Buildings)
            {
                if (b.X0 >= x1 || b.X1 <= x0 || b.Z0 >= z1 || b.Z1 <= z0) continue;
                if (x > b.X0 && x < b.X1 && z > b.Z0 && z < b.Z1)
                {
                    x0 = Math.Max(x0, b.X0); x1 = Math.Min(x1, b.X1); z0 = Math.Max(z0, b.Z0); z1 = Math.Min(z1, b.Z1);
                    foreach (var w in b.Walls)
                    {
                        if (w.Outer) continue;
                        float s = w.AlongX ? x : z;
                        bool shut = false;
                        foreach (var (from, to) in w.Solids()) shut |= s >= from && s <= to;
                        if (!shut) continue;
                        if (w.AlongX) { if (w.Line > z) z1 = Math.Min(z1, w.Line); else z0 = Math.Max(z0, w.Line); }
                        else if (w.Line > x) x1 = Math.Min(x1, w.Line); else x0 = Math.Max(x0, w.Line);
                    }
                    continue;
                }
                // 밖의 등: 건물에서 더 멀리 떨어진 쪽의 선에서 자른다
                float dx = Math.Max(b.X0 - x, x - b.X1), dz = Math.Max(b.Z0 - z, z - b.Z1);
                if (dx > dz) { if (x < b.X0) x1 = Math.Min(x1, b.X0); else x0 = Math.Max(x0, b.X1); }
                else if (z < b.Z0) z1 = Math.Min(z1, b.Z0); else z0 = Math.Max(z0, b.Z1);
            }
            Pools.Add(new Vector4(x, z, r, power));
            Vector2 U(float px, float pz) => new Vector2((px - x) / r, (pz - z) / r);
            Quad(new Vector3(x0, y, z0), new Vector3(x0, y, z1), new Vector3(x1, y, z1), new Vector3(x1, y, z0), U(x0, z0), U(x0, z1), U(x1, z1), U(x1, z0), tone * power, seed, 0f, default);
        }
    }
}
