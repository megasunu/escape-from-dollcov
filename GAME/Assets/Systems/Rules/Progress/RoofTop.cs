using System;
using System.Collections.Generic;

namespace Dollcov.Core.Progress
{
    /// <summary>평지붕의 갈래: 골판, 방수 칠, 흰 칠(병원), 자갈, 콘크리트 판, 온실 유리.</summary>
    public enum RoofCover { Tin, Paint, White, Gravel, Slab, Glass }

    /// <summary>채광창 한 줄. 좌표는 지붕 가운데가 원점이다. Saw 면 톱니처럼 한쪽(+x)만 가파른 유리이고 반대쪽은 골판이다.</summary>
    public struct RoofLight
    {
        /// <summary>유리의 반 너비. 둘레의 테두리는 이보다 0.1 넓다.</summary>
        public const float Half = 0.7f;
        public float X, Len;
        public bool Saw;
        public int Cells => Math.Max(2, (int)Math.Round(Len / 1.25f));
        public float Step => Len / Cells;
        /// <summary>용마루의 자리(X 에서 옆으로)와 높이.</summary>
        public float Ridge => Saw ? 0.08f : 0f;
        public float Rise => Saw ? 0.72f : 0.34f;
        /// <summary>칸의 상태: 0 이면 깨져 나가 빛이 그대로 들고, 1 이면 판자로 막혔고, 나머지는 유리의 밝기를 가른다.</summary>
        public int State(int cell, float side) => Math.Abs((int)Math.Round(X * 13f) + cell * 37 + (side > 0f ? 17 : 0) + Cells * 5) % 23;
        public bool Glazed(float side) => !Saw || side > 0f;
        public float Z(int cell) => -Len * 0.5f + Step * cell;
    }

    /// <summary>
    /// Sheet: 위를 보는 네모(W×D). Fade: 네모인데 Tone2 가 반대쪽 z 끝의 빛깔. Blot: 들쭉날쭉한 얼룩(반지름 W, D). Box: 상자. Tube: 선 원기둥(H, 반지름 W 에서 D 로). Pipe: x 를 따라 누운 관(길이 W, 반지름 D).
    /// Swept: 바람이 눈을 쓸어 지붕이 드러난 자리(반지름 W, D). Drift: 쌓인 눈더미(W×H×D).
    /// </summary>
    public enum RoofShape { Sheet, Fade, Blot, Box, Tube, Pipe, Swept, Drift }

    /// <summary>지붕에 놓는 조각 하나. Y 는 지붕판의 높이에서 잰 것이다(겉판이 0.01 에 깔려 있다. 상자와 관은 가운데).</summary>
    public struct RoofPiece
    {
        public RoofShape Shape;
        public float X, Y, Z, W, H, D, Yaw, Tex;
        public Tint Tone, Tone2;
        public int Sides;
        /// <summary>멀리서 보이지 않는 작은 것 (작은 집의 먼 모습에서 뺀다).</summary>
        public bool Fine;
        public int Faces => Shape == RoofShape.Sheet || Shape == RoofShape.Fade ? 2 : Shape == RoofShape.Blot ? Sides : Shape == RoofShape.Box ? 12 : Shape == RoofShape.Tube ? Sides * (D > 0.01f ? 3 : 2) : Shape == RoofShape.Pipe ? Sides * 3 : Shape == RoofShape.Swept ? 45 : 42;
        /// <summary>바닥에 붙은 무늬인지.</summary>
        public bool Flat => Shape <= RoofShape.Blot;
    }

    /// <summary>
    /// 평지붕 하나의 모습: 건물의 쓰임과 지도로 갈래를 고르고 채광창의 자리를 정하며(건물 안의 빛 <see cref="InnerLight"/> 도 이것을 쓴다),
    /// 지붕의 무늬와 낡은 자국, 옥상 살림을 조각으로 늘어놓는다. 난수는 건물의 자리로만 정해 설계도와 다른 꾸밈의 난수를 건드리지 않는다.
    /// </summary>
    public sealed class RoofTop
    {
        public readonly RoofCover Cover;
        public readonly Tint Tone;
        /// <summary>처마까지의 크기.</summary>
        public readonly float W, D;
        public readonly List<RoofLight> Lights;
        /// <summary>내려앉는 자리 (네모난 테두리의 반 너비). 없으면 0.</summary>
        public readonly float PadX, Pad;
        public readonly List<RoofPiece> Pieces = new List<RoofPiece>();
        /// <summary>골판과 유리가 아니면 콘크리트 겉면을 쓴다.</summary>
        public bool Masonry => Cover != RoofCover.Tin && Cover != RoofCover.Glass;
        public int Faces { get { int n = 0; foreach (var p in Pieces) n += p.Faces; return n; } }

        readonly PlanBuilding m_B;
        readonly bool m_Snow, m_Wet, m_Town;
        readonly Random m_R;
        /// <summary>다른 것이 놓인 자리: 가운데와 반지름.</summary>
        readonly List<(float x, float z, float rx, float rz)> m_Taken = new List<(float, float, float, float)>();

        static readonly Tint s_Rust = new Tint(0.45f, 0.28f, 0.19f), s_Moss = new Tint(0.25f, 0.3f, 0.17f), s_Soot = new Tint(0.16f, 0.15f, 0.15f), s_Iron = new Tint(0.3f, 0.32f, 0.33f), s_Leaf = new Tint(0.4f, 0.29f, 0.17f), s_White = new Tint(0.68f, 0.69f, 0.67f);

        static bool Has(string name, params string[] l) { if (name != null) foreach (var s in l) if (name.Contains(s)) return true; return false; }

        /// <summary>쓰임은 겉모습의 갈래와 이름에서 읽는다 (병원 모습을 빌려 쓴 아파트가 있다).</summary>
        public static RoofCover CoverOf(PlanBuilding b)
        {
            if (b.Look == PlanLook.Glasshouse) return RoofCover.Glass;
            if (Has(b.Name, "아파트")) return RoofCover.Paint;
            if (Has(b.Name, "학교")) return RoofCover.Gravel;
            if (Has(b.Name, "미술관", "박물관", "도서관", "관청", "경찰서", "파출소")) return FacadeRules.SeedOf(b, 6601) % 2 == 0 ? RoofCover.Gravel : RoofCover.Slab;
            switch (b.Look)
            {
                case PlanLook.Factory: case PlanLook.Metal: return RoofCover.Tin;
                case PlanLook.Hospital: return RoofCover.White;
                case PlanLook.Stone: return FacadeRules.SeedOf(b, 6601) % 2 == 0 ? RoofCover.Gravel : RoofCover.Slab;
                default: return RoofCover.Paint;
            }
        }

        static float PadOf(PlanBuilding b) => b.Look == PlanLook.Hospital && Has(b.Name, "병원", "요양원") && b.X1 - b.X0 > 15f && b.Z1 - b.Z0 > 15f ? Math.Min(4.4f, (b.Z1 - b.Z0) * 0.25f) : 0f;

        /// <summary>채광창의 줄. 폭 7 마다 한 줄이고 가운데 0.6 을 차지한다. 내려앉는 자리가 있으면 가운데에 가까운 한 줄을 비운다.</summary>
        public static List<RoofLight> LightsOf(PlanBuilding b, out float padX)
        {
            float w = b.X1 - b.X0 + 0.6f, d = b.Z1 - b.Z0 + 0.6f;
            int n = Math.Max(1, (int)Math.Floor(w / 7f)), skip = PadOf(b) > 0f ? n / 2 : -1;
            bool saw = b.Look == PlanLook.Factory && w > 12f || b.Look == PlanLook.Metal && CoverOf(b) == RoofCover.Tin && w > 24f && FacadeRules.SeedOf(b, 6602) % 5 < 2;
            var l = new List<RoofLight>();
            padX = 0f;
            for (int i = 0; i < n; i++)
            {
                float x = -w * 0.5f + w * (i + 0.5f) / n;
                // 두 줄뿐이면 비운 자리가 난간에 붙지 않게 남은 줄 쪽으로 조금 옮긴다
                if (i == skip) { padX = n == 2 ? x - 1.1f : x; continue; }
                l.Add(new RoofLight { X = x, Len = d * 0.6f, Saw = saw });
            }
            return l;
        }

        public RoofTop(PlanBuilding b, MapLayout zone, bool snow)
        {
            m_B = b; m_Snow = snow; m_Wet = zone == MapLayout.Woods || zone == MapLayout.Marsh; m_Town = zone == MapLayout.Downtown || zone == MapLayout.Residential;
            W = b.X1 - b.X0 + 0.6f; D = b.Z1 - b.Z0 + 0.6f;
            Cover = CoverOf(b); Lights = LightsOf(b, out PadX); Pad = PadOf(b);
            m_R = new Random(FacadeRules.SeedOf(b, 6603));
            Tint[] l;
            switch (Cover)
            {
                case RoofCover.Tin: l = new[] { new Tint(0.47f, 0.51f, 0.52f), new Tint(0.48f, 0.45f, 0.42f), new Tint(0.42f, 0.47f, 0.44f) }; break;
                case RoofCover.Paint: l = new[] { new Tint(0.34f, 0.43f, 0.36f), new Tint(0.46f, 0.47f, 0.47f), new Tint(0.48f, 0.34f, 0.29f) }; break;
                case RoofCover.White: l = new[] { new Tint(0.66f, 0.68f, 0.66f) }; break;
                case RoofCover.Gravel: l = new[] { new Tint(0.5f, 0.48f, 0.44f), new Tint(0.47f, 0.47f, 0.46f) }; break;
                case RoofCover.Slab: l = new[] { new Tint(0.54f, 0.53f, 0.5f), new Tint(0.5f, 0.5f, 0.49f) }; break;
                default: l = new[] { new Tint(0.6f, 0.72f, 0.69f) }; break;
            }
            Tone = l[FacadeRules.SeedOf(b, 6604) % l.Length];
            if (m_Wet && Cover != RoofCover.Glass) Tone = Tint.Mix(Tone, s_Moss, 0.14f);
        }

        // ── 붓 ─────────────────────────────

        float Rnd(float a, float b) => a + (float)m_R.NextDouble() * (b - a);
        bool Luck(float p) => m_R.NextDouble() < p;
        int Many(float per, int most) => Math.Min(most, (int)Math.Round(W * D / 100f * per + Rnd(0f, 0.9f)));

        void Sheet(float x, float z, float w, float d, float y, Tint c, float yaw = 0f, bool fine = false, float tex = 0.8f) => Pieces.Add(new RoofPiece { Shape = RoofShape.Sheet, X = x, Y = y, Z = z, W = w, D = d, Yaw = yaw, Tone = c, Tex = tex, Fine = fine });
        void Fade(float x, float z, float w, float d, float y, Tint near, Tint far, float yaw = 0f) => Pieces.Add(new RoofPiece { Shape = RoofShape.Fade, X = x, Y = y, Z = z, W = w, D = d, Yaw = yaw, Tone = near, Tone2 = far, Tex = 0.8f });
        int m_Blots;
        /// <summary>얼룩. 겹쳐도 번쩍이지 않게 조금씩 올려 놓는다.</summary>
        void Blot(float x, float z, float rx, float rz, Tint c, int sides = 9, bool fine = false)
        {
            // 난간을 넘지 않게 안으로 당긴다 (둘레가 들쭉날쭉해 반지름보다 조금 더 나간다)
            float far = Math.Max(rx, rz) * 1.2f, ex = Math.Max(0f, W * 0.5f - 0.3f - far), ez = Math.Max(0f, D * 0.5f - 0.3f - far);
            x = Math.Max(-ex, Math.Min(ex, x)); z = Math.Max(-ez, Math.Min(ez, z));
            Pieces.Add(new RoofPiece { Shape = RoofShape.Blot, X = x, Y = 0.056f + m_Blots++ % 12 * 0.0006f, Z = z, W = rx, D = rz, Yaw = Rnd(0f, 90f), Tone = c, Tex = 0.9f, Sides = sides, Fine = fine });
        }
        void Box(float x, float y, float z, float w, float h, float d, Tint c, float yaw = 0f, bool fine = false) => Pieces.Add(new RoofPiece { Shape = RoofShape.Box, X = x, Y = y, Z = z, W = w, H = h, D = d, Yaw = yaw, Tone = c, Tex = 0.3f, Fine = fine });
        void Tube(float x, float y, float z, float h, float r0, float r1, int sides, Tint c, bool fine = false) => Pieces.Add(new RoofPiece { Shape = RoofShape.Tube, X = x, Y = y, Z = z, W = r0, H = h, D = r1, Sides = sides, Tone = c, Tex = 0.25f, Fine = fine });

        // ── 자리 ────────────────────────────

        /// <summary>난간, 채광창, 내려앉는 자리, 이미 놓인 것을 비켜 반 크기 rx, rz 인 것을 놓을 만한지.</summary>
        public bool Free(float x, float z, float rx, float rz)
        {
            if (Math.Abs(x) + rx > W * 0.5f - 0.4f || Math.Abs(z) + rz > D * 0.5f - 0.4f) return false;
            foreach (var l in Lights) if (Math.Abs(z) - rz < l.Len * 0.5f + 0.2f && Math.Abs(x - l.X) < rx + RoofLight.Half + 0.25f) return false;
            if (Pad > 0f && Math.Abs(x - PadX) < Pad + rx + 0.3f && Math.Abs(z) < Pad + rz + 0.3f) return false;
            foreach (var t in m_Taken) if (Math.Abs(x - t.x) < rx + t.rx && Math.Abs(z - t.z) < rz + t.rz) return false;
            return true;
        }

        bool Spot(float rx, float rz, out float x, out float z)
        {
            x = z = 0f;
            for (int i = 0; i < 12; i++)
            {
                x = Rnd(-0.5f, 0.5f) * (W - 0.9f - rx * 2f); z = Rnd(-0.5f, 0.5f) * (D - 0.9f - rz * 2f);
                if (!Free(x, z, rx, rz)) continue;
                Take(x, z, rx + 0.15f, rz + 0.15f);
                return true;
            }
            return false;
        }

        void Take(float x, float z, float rx, float rz) { m_Taken.Add((x, z, rx, rz)); Placed.Add((x, z, rx, rz)); }
        /// <summary>이번에 새로 놓은 것의 자리 (뒤이어 꾸미는 쪽이 비켜 간다).</summary>
        public readonly List<(float x, float z, float rx, float rz)> Placed = new List<(float, float, float, float)>();

        /// <summary>조각을 늘어놓는다. taken 은 이미 놓인 설비의 자리.</summary>
        public void Lay(IEnumerable<(float x, float z, float rx, float rz)> taken = null)
        {
            if (taken != null) m_Taken.AddRange(taken);
            if (Cover == RoofCover.Glass) return;
            if (Masonry) Living();
            if (m_Snow) { Snow(); return; }
            float hx = W * 0.5f - 0.32f, hz = D * 0.5f - 0.32f;
            switch (Cover)
            {
                case RoofCover.Tin: Tin(hx, hz); break;
                case RoofCover.Gravel: Gravel(hx, hz); break;
                case RoofCover.Slab: Slabs(hx, hz); break;
                default: Painted(hx, hz); break;
            }
            if (Pad > 0f) Landing();
            Grime(hx, hz);
            if (m_Wet) Wild(hx, hz);
        }

        // ── 바탕의 무늬 ───────────────────────

        /// <summary>골판: 덧대거나 갈아 끼운 판과, 이음에서 번진 녹.</summary>
        void Tin(float hx, float hz)
        {
            const float Row = 2.2f, Col = 1.1f;
            int cols = (int)(hx * 2f / Col), rows = (int)((hz * 2f - 1.1f) / Row);
            if (cols < 2 || rows < 1) return;
            var used = new HashSet<(int, int)>();
            for (int k = Many(1.5f, 16); k > 0; k--)
            {
                int c = m_R.Next(cols), r = m_R.Next(rows), wide = 1 + m_R.Next(3);
                if (c + wide > cols) wide = cols - c;
                bool clash = false;
                for (int i = 0; i < wide; i++) clash |= used.Contains((c + i, r));
                if (clash) continue;
                for (int i = 0; i < wide; i++) used.Add((c + i, r));
                int kind = m_R.Next(5);
                var tone = kind < 2 ? Tint.Mix(Tone, s_Rust, Rnd(0.3f, 0.6f)) : kind == 2 ? Tone * Rnd(1.1f, 1.18f) : Tone * Rnd(0.82f, 0.92f);
                Sheet(-hx + Col * (c + wide * 0.5f), -hz + 1.1f + Row * (r + 0.5f), Col * wide - 0.04f, Row - 0.06f, 0.016f, tone, 0f, false, 1f);
            }
            var run = new HashSet<(int, int)>();
            for (int k = Many(3.2f, 36); k > 0; k--)
            {
                int c = m_R.Next(cols), r = m_R.Next(rows);
                if (!run.Add((c, r))) continue;
                float len = Rnd(0.7f, 2f), z = -hz + 1.1f + Row * (r + 1);
                var under = Tone;
                Fade(-hx + Col * (c + Rnd(0.25f, 0.75f)), z - len * 0.5f - 0.03f, Rnd(0.14f, 0.42f), len, 0.028f, Tint.Mix(under, s_Rust, 0.08f), Tint.Mix(under, s_Rust, Rnd(0.4f, 0.75f)));
            }
        }

        /// <summary>방수 칠: 두 방향의 이음 줄, 새로 덧칠한 데와 바랜 데, 갈라져 검게 때운 금.</summary>
        void Painted(float hx, float hz)
        {
            // 나중에 덧칠한 너른 자리 하나
            if (W > 11f)
            {
                float w = Rnd(0.24f, 0.42f) * W, x = Luck(0.5f) ? -hx + w * 0.5f : hx - w * 0.5f;
                Sheet(x, 0f, w, hz * 2f, 0.016f, Tone * (Luck(0.5f) ? 1.1f : 0.9f), 0f, false, 1f);
            }
            Seams(hx, hz, 3.3f, 3.3f, 0.06f, 0.82f);
            for (int k = Many(0.8f, 8); k > 0; k--) Blot(Rnd(-hx + 1.4f, hx - 1.4f), Rnd(-hz + 1f, hz - 1f), Rnd(0.5f, 1.3f), Rnd(0.35f, 0.9f), Tint.Mix(Tone, new Tint(0.55f, 0.54f, 0.51f), Rnd(0.2f, 0.45f)), 8);
            Cracks(hx, hz);
        }

        void Seams(float hx, float hz, float stepX, float stepZ, float thick, float dark)
        {
            int nx = Math.Max(1, (int)Math.Round(hx * 2f / stepX)), nz = Math.Max(1, (int)Math.Round(hz * 2f / stepZ));
            for (int i = 1; i < nx; i++) Sheet(-hx + hx * 2f * i / nx, 0f, thick, hz * 2f, 0.02f, Tone * dark);
            for (int i = 1; i < nz; i++) Sheet(0f, -hz + hz * 2f * i / nz, hx * 2f, thick, 0.02f, Tone * dark);
        }

        /// <summary>갈라진 금을 검은 것으로 길게 때운 자국.</summary>
        void Cracks(float hx, float hz)
        {
            for (int k = Many(0.55f, 6); k > 0; k--)
            {
                float x = Rnd(-hx + 2f, hx - 2f), z = Rnd(-hz + 1.5f, hz - 1.5f), turn = Rnd(0f, 180f);
                for (int i = 0; i < 4; i++)
                {
                    float len = Rnd(0.5f, 1.1f), a = turn * (float)Math.PI / 180f, nx = x + (float)Math.Cos(a) * len, nz = z - (float)Math.Sin(a) * len;
                    if (Math.Abs(nx) > hx - 0.5f || Math.Abs(nz) > hz - 0.5f) break;
                    Sheet((x + nx) * 0.5f, (z + nz) * 0.5f, len + 0.05f, 0.085f, 0.031f + i * 0.0006f, Tone * 0.68f, turn, true);
                    x = nx; z = nz; turn += Rnd(-38f, 38f);
                }
            }
        }

        /// <summary>자갈: 얼룩덜룩한 결과, 그 위를 지나는 디딤판 줄.</summary>
        void Gravel(float hx, float hz)
        {
            for (int k = Many(1.5f, 16); k > 0; k--) Blot(Rnd(-hx + 1.7f, hx - 1.7f), Rnd(-hz + 1.3f, hz - 1.3f), Rnd(0.7f, 1.5f), Rnd(0.5f, 1.1f), Tone * (Luck(0.6f) ? Rnd(0.84f, 0.93f) : Rnd(1.05f, 1.12f)), 8);
            float side = Luck(0.5f) ? 1f : -1f, z = side * (D * 0.3f + 0.75f);
            if (Math.Abs(z) + 0.4f > hz) return;
            float step = Math.Max(0.85f, hx * 2f / 44f);
            for (float x = -hx + 0.6f; x < hx - 0.4f; x += step)
                if (Luck(0.9f)) Sheet(x, z + Rnd(-0.04f, 0.04f), 0.62f, 0.62f, 0.065f, Tone * Rnd(1.1f, 1.18f), Rnd(-4f, 4f), false, 0.5f);
        }

        /// <summary>콘크리트 판: 바둑판 이음, 빛깔이 다른 판, 들려 나간 자리.</summary>
        void Slabs(float hx, float hz)
        {
            int nx = Math.Max(2, (int)Math.Round(hx * 2f / 1.9f)), nz = Math.Max(2, (int)Math.Round(hz * 2f / 1.9f));
            float sx = hx * 2f / nx, sz = hz * 2f / nz;
            var used = new HashSet<(int, int)>();
            for (int k = Many(3.4f, 34); k > 0; k--)
            {
                int i = m_R.Next(nx), j = m_R.Next(nz);
                if (used.Add((i, j))) Sheet(-hx + sx * (i + 0.5f), -hz + sz * (j + 0.5f), sx, sz, 0.016f, Tone * (Luck(0.12f) ? 0.7f : Luck(0.5f) ? Rnd(0.86f, 0.94f) : Rnd(1.06f, 1.12f)), 0f, false, 0.7f);
            }
            for (int i = 1; i < nx; i++) Sheet(-hx + sx * i, 0f, 0.05f, hz * 2f, 0.02f, Tone * 0.76f);
            for (int i = 1; i < nz; i++) Sheet(0f, -hz + sz * i, hx * 2f, 0.05f, 0.02f, Tone * 0.76f);
            // 이음에서 돋은 풀
            for (int k = Many(0.8f, 8); k > 0; k--) Blot(-hx + sx * m_R.Next(1, nx), Rnd(-hz + 0.6f, hz - 0.6f), 0.1f, Rnd(0.2f, 0.5f), Tint.Mix(Tone, s_Moss, 0.6f), 6, true);
        }

        /// <summary>구조 헬기가 내려앉는 자리: 바랜 네모 테두리와 가운데 글자. 탈출 지점은 둥근 점선이므로 둥근 금은 쓰지 않는다.</summary>
        void Landing()
        {
            var c = Tint.Mix(Tone, new Tint(0.36f, 0.47f, 0.47f), 0.5f);
            const float T = 0.26f, Y = 0.028f;
            Sheet(PadX, 0f, Pad * 2f, Pad * 2f, 0.024f, Tone * 0.94f);
            foreach (float s in new[] { -1f, 1f })
            {
                // 테두리는 한 변마다 한 군데가 닳아 끊겼다
                float gap = Rnd(-0.5f, 0.5f) * Pad, cut = Rnd(0.2f, 0.5f), e = Pad - T * 0.5f;
                void Run(float from, float to, bool x) { float m = (from + to) * 0.5f, l = to - from; if (x) Sheet(PadX + m, s * e, l, T, Y, c); else Sheet(PadX + s * e, m, T, l, Y, c); }
                Run(-Pad, gap - cut, true); Run(gap + cut, Pad, true);
                Run(-Pad + T, -gap - cut, false); Run(-gap + cut, Pad - T, false);
                Sheet(PadX + s * Pad * 0.3f, 0f, Pad * 0.17f, Pad * 1.05f, Y, c);
            }
            Sheet(PadX, 0f, Pad * 0.43f, Pad * 0.17f, Y, c);
            Blot(PadX + Rnd(-0.5f, 0.5f) * Pad, Rnd(-0.5f, 0.5f) * Pad, 0.9f, 0.6f, Tone * 0.88f);
        }

        /// <summary>난간 밑에 낀 때와, 물이 고였다 마른 자국.</summary>
        void Grime(float hx, float hz)
        {
            var dark = Tone * 0.7f; float deep = Math.Min(0.8f, Math.Min(hx, hz) * 0.25f);
            foreach (float s in new[] { -1f, 1f })
            {
                Fade(0f, s * (hz - deep * 0.5f), hx * 2f, deep, 0.024f, s < 0f ? dark : Tone, s < 0f ? Tone : dark);
                Fade(s * (hx - deep * 0.5f), 0f, hz * 2f - deep * 2f, deep, 0.024f, s > 0f ? Tone : dark, s > 0f ? dark : Tone, 90f);
            }
            for (int k = Many(0.5f, 6); k > 0; k--)
            {
                float rx = Rnd(0.6f, 1.5f), rz = rx * Rnd(0.45f, 0.8f), x = Rnd(-hx + 2f, hx - 2f), z = Rnd(0.05f, 0.95f) * (hz - 1.7f) * (Luck(0.7f) ? 1f : -1f);
                int at = Pieces.Count; float turn;
                Blot(x, z, rx, rz, Tone * 0.8f, 8); turn = Pieces[at].Yaw;
                Blot(x, z, rx * 0.72f, rz * 0.72f, Tint.Mix(Tone * 0.86f, new Tint(0.4f, 0.45f, 0.48f), 0.25f), 8);
                var q = Pieces[at + 1]; q.Yaw = turn; Pieces[at + 1] = q;
            }
        }

        /// <summary>늪과 숲: 번진 이끼와 썩은 잎, 구멍 난 자리.</summary>
        void Wild(float hx, float hz)
        {
            float pale = Cover == RoofCover.White ? 0.36f : 1f;   // 흰 지붕에서는 옅게 (도드라지지 않게)
            for (int k = Math.Max(2, Many(1f, 10)); k > 0; k--)
            {
                float rx = Rnd(0.7f, 1.7f), rz = rx * Rnd(0.5f, 0.9f), x = Rnd(-hx + 2f, hx - 2f), z = Luck(0.6f) ? Rnd(-hz + 1.4f, -hz * 0.3f) : Rnd(-hz + 1.5f, hz - 1.5f);
                if (k % 3 == 0) { Blot(x, z, rx, rz * 0.7f, Tint.Mix(Tone, s_Leaf, 0.5f * pale), 7); continue; }
                Blot(x, z, rx, rz, Tint.Mix(Tone, s_Moss, 0.45f * pale), 7); Blot(x + Rnd(-0.2f, 0.2f), z, rx * 0.6f, rz * 0.6f, Tint.Mix(Tone, s_Moss, 0.75f * pale), 7);
            }
            int holes = W * D > 90f ? 1 + Many(0.15f, 2) : Luck(0.4f) ? 1 : 0;
            for (; holes > 0; holes--)
            {
                float r = W * D > 90f ? Rnd(0.55f, 0.95f) : 0.45f;
                if (!Spot(r, r * 0.8f, out float x, out float z)) continue;
                // 들뜬 가장자리, 어두운 속, 드러난 장선
                Blot(x, z, r, r * 0.8f, Tone * 0.76f, 8); Blot(x, z, r * 0.72f, r * 0.56f, s_Soot, 8);
                foreach (float s in new[] { -0.22f, 0.2f }) Sheet(x + s * r, z, 0.09f, r * 0.95f, 0.065f, new Tint(0.33f, 0.25f, 0.18f), 0f, true);
            }
        }

        // ── 옥상 살림 ──────────────────────────

        /// <summary>계단 뚜껑 집, 칸을 가르는 낮은 벽, 물탱크, 실외기 무리, 평상과 화분. 살림은 사람이 살거나 장사하던 집에만 있다.</summary>
        void Living()
        {
            bool big = W > 14f && D > 14f, home = Has(m_B.Name, "아파트"), trade = m_B.Look == PlanLook.Shop || m_B.Look == PlanLook.Office || m_B.Look == PlanLook.Glass || m_B.Look == PlanLook.Hotel;
            var wall = Tint.Mix(Tone, new Tint(0.6f, 0.59f, 0.56f), 0.6f);
            // 너른 지붕(폭 26, 깊이 22 가 넘는 것)에는 나들문이 이미 있다
            if (big && (W <= 26f || D <= 22f) && Spot(1.35f, 1.15f, out float x, out float z))
            {
                Box(x, 1.05f, z, 2.3f, 2.1f, 1.9f, wall); Box(x, 2.16f, z, 2.6f, 0.12f, 2.2f, wall * 0.84f); Box(x, 0.92f, z - 0.96f, 0.9f, 1.8f, 0.05f, s_Iron, 0f, true);
            }
            if (W > 20f && Cover != RoofCover.White && Lights.Count > 1)
                for (int k = W > 34f ? 2 : 1; k > 0; k--)
                {
                    // 채광창 두 줄의 한가운데에만 선다
                    float at = (Lights[m_R.Next(Lights.Count - 1)].X) + W / Math.Max(1, (int)Math.Floor(W / 7f)) * 0.5f, half = D * 0.5f - 0.45f;
                    if (!Free(at, 0f, 0.15f, half)) continue;
                    Take(at, 0f, 0.3f, half); Box(at, 0.16f, 0f, 0.2f, 0.32f, half * 2f, wall * 0.95f);
                }
            if ((home || trade && m_Town) && big && Spot(1f, 1f, out x, out z))
            {
                var c = Tint.Mix(Luck(0.5f) ? new Tint(0.3f, 0.41f, 0.5f) : new Tint(0.55f, 0.47f, 0.3f), Tone, 0.25f);
                Box(x, 0.16f, z, 1.5f, 0.32f, 1.5f, wall * 0.8f); Tube(x, 1f, z, 1.36f, 0.78f, 0.72f, 11, c); Tube(x, 1.74f, z, 0.14f, 0.3f, 0.26f, 8, c * 0.8f); Box(x + 0.82f, 0.7f, z, 0.07f, 1.4f, 0.07f, s_Iron, 0f, true);
            }
            if (trade || Cover == RoofCover.White)
                for (int k = Math.Max(big ? 1 : 0, Many(m_Town ? 0.3f : 0.18f, 4)); k > 0; k--) Coolers();
            if (!home && !(m_Town && trade)) return;
            if (big && Spot(1.1f, 0.85f, out x, out z))
            {
                // 평상: 다리는 어두워 떠 보이고, 돗자리 한 장이 깔렸다
                var oak = new Tint(0.43f, 0.33f, 0.23f);
                Box(x, 0.38f, z, 1.9f, 0.08f, 1.4f, oak); foreach (float s in new[] { -0.8f, 0.8f }) Box(x + s, 0.17f, z, 0.1f, 0.34f, 1.3f, oak * 0.6f); Sheet(x - 0.3f, z, 1f, 1.1f, 0.43f, new Tint(0.52f, 0.46f, 0.32f), 4f, true, 0.3f);
            }
            for (int k = big ? 1 + m_R.Next(2) : 1; k > 0; k--)
                if (Spot(0.95f, 0.3f, out x, out z))
                    for (int i = 0; i < 4; i++)
                    {
                        float r = Rnd(0.12f, 0.17f), a = x - 0.66f + i * 0.44f, h = Rnd(0.3f, 0.5f);
                        Tube(a, 0.14f, z, 0.28f, r * 0.75f, r, 6, new Tint(0.46f, 0.31f, 0.24f) * Rnd(0.85f, 1.1f), true);
                        Tube(a, 0.28f + h * 0.5f, z, h, r * 1.25f, 0f, 5, m_Snow ? new Tint(0.42f, 0.37f, 0.26f) : new Tint(0.28f, 0.37f, 0.2f) * Rnd(0.85f, 1.15f), true);
                    }
        }

        /// <summary>나란히 선 실외기와 그것을 잇는 관.</summary>
        void Coolers()
        {
            int n = 3 + m_R.Next(3); float half = n * 0.5f + 0.1f;
            if (!Spot(half, 0.45f, out float x, out float z)) { n = 2; half = 1.1f; if (!Spot(half, 0.45f, out x, out z)) return; }
            for (int i = 0; i < n; i++)
            {
                float a = x + (i - (n - 1) * 0.5f);
                Box(a, 0.42f, z, 0.82f, 0.62f, 0.36f, s_White * Rnd(0.82f, 1f)); Box(a, 0.42f, z - 0.19f, 0.5f, 0.46f, 0.02f, s_Iron, 0f, true);
            }
            foreach (float s in new[] { -0.12f, 0.12f }) Box(x, 0.06f, z + s, n, 0.1f, 0.07f, s_Iron, 0f, true);
            Pieces.Add(new RoofPiece { Shape = RoofShape.Pipe, X = x, Y = 0.18f, Z = z + 0.32f, W = n + 0.1f, D = 0.055f, Sides = 6, Tone = s_White * 0.78f, Tex = 0.2f });
        }

        // ── 눈 ─────────────────────────────

        /// <summary>한쪽으로 부는 바람에 눈이 쓸려 지붕이 드러난 줄과, 채광창 뒤에 쌓인 눈.</summary>
        void Snow()
        {
            float wind = 20f + Rnd(-6f, 6f);
            for (int k = Many(0.8f, 9); k > 0; k--)
            {
                float rx = Math.Min(Rnd(1.4f, 3f), W * 0.2f), rz = rx * Rnd(0.2f, 0.34f);
                Pieces.Add(new RoofPiece { Shape = RoofShape.Swept, X = Rnd(-0.5f, 0.5f) * (W - 1.2f - rx * 2.8f), Y = 0.019f + k * 0.0012f, Z = Rnd(-0.5f, 0.5f) * (D - 1.2f - rx * 1.6f), W = rx, D = rz, Yaw = wind, Tone = Tone, Sides = 9 });
            }
            int left = 5;
            foreach (var l in Lights)
            {
                if (left-- == 0) break;
                float len = Rnd(0.3f, 0.6f) * l.Len, z = Rnd(-0.5f, 0.5f) * (l.Len - len);
                Pieces.Add(new RoofPiece { Shape = RoofShape.Drift, X = l.X + 1.15f, Y = 0.02f, Z = z, W = 1.1f, H = Rnd(0.3f, 0.5f), D = len, Tone = s_White, Sides = 7 });
            }
        }
    }
}
