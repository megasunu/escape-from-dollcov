using System;
using System.Collections.Generic;
using System.Numerics;
using Dollcov.Core.Nature;

namespace Dollcov.Core.Progress
{
    /// <summary>
    /// 살아 있는 은신처: 시각과 날씨에 맞는 창빛과 등, 벽시계와 커튼, 마당의 빨래와 새와 굴뚝 연기, 단계가 오를수록 늘어나는 시설 둘레의 물건.
    /// Sky 를 주지 않으면 예전과 같은 한낮의 모습 그대로이고, Stir 를 주지 않으면 움직이는 것을 만들지 않는다.
    /// </summary>
    public sealed partial class HideoutDecor
    {
        /// <summary>시각과 날씨 (없으면 정해진 한낮).</summary>
        public HideoutSky Sky;
        /// <summary>벽과 선반에 내보일 것 (없으면 비운다).</summary>
        public HideoutKeep Keep;
        /// <summary>움직이는 것을 담을 곳.</summary>
        public HideoutStir Stir;
        /// <summary>시설의 단계 (없으면 둘레를 꾸미지 않는다).</summary>
        public Func<StationType, int> LevelOf;

        static Vector3 N(HidePoint p) => HideoutStir.N(p);

        // ── 등 ─────────────────────────────

        float LampOn(RoomUse use, bool corridor) => Sky == null ? 1f : Sky.Lamp(use, m_Base, corridor);

        static readonly Tint s_Off = C(0.62f, 0.61f, 0.57f);
        static Tint Bulb(float on) => Tint.Mix(s_Off, s_Bulb, Math.Min(1f, on * 1.6f));

        /// <summary>고장 난 등의 씨앗: 낡은 거처(2등급까지)의 복도 첫 등과 방의 등 몇 개만 이따금 툭툭 끊긴다.</summary>
        float FaultOf(float x, float z) => Sky == null || Grade > 2 || z * z > 0.01f && LivingRules.Pick(x, z, 71, 100) >= 15 || z * z <= 0.01f && Math.Abs(x - Plan.CorridorX0) > 3.4f ? 0f : 1f + LivingRules.Pick(x, z, 73, 90) * 0.06f;

        /// <summary>등 하나의 빛: 바닥에 고인 빛과 전구 둘레의 달무리.</summary>
        void Shine(float x, float y, float z, float on)
        {
            if (Sky == null) { m_Pen.Glow(new HidePoint(x, 0.035f, z), new HidePoint(2.1f, 0f, 0f), new HidePoint(0f, 0f, 2.1f), s_Warm, m_Base ? 0.6f : 0.34f, 0f); return; }
            if (on < 0.02f) return;
            float fault = FaultOf(x, z);
            // 낮의 등은 볕에 묻히고, 밤에는 바닥까지 환하다
            m_Pen.Glow(new HidePoint(x, 0.035f, z), new HidePoint(2.3f, 0f, 0f), new HidePoint(0f, 0f, 2.3f), s_Warm, (m_Base ? 0.9f : 0.3f + 0.36f * Sky.Dark) * on, fault);
            m_Pen.Glow(new HidePoint(x, y - 0.44f, z), new HidePoint(0.5f, 0f, 0f), new HidePoint(0f, 0f, 0.5f), s_Warm, 0.55f * on, fault);
        }

        // ── 창으로 드는 빛 ──────────────────────

        /// <summary>
        /// 창 하나로 드는 빛. (wx, wz) 는 창 밑 벽면의 자리, (inX, inZ) 는 방 안쪽, wide 는 창의 반너비, room 은 벽 안쪽 면의 네모.
        /// 해가 그 창을 비추면 기울기만큼 비껴 든 빛줄기가, 아니면 하늘빛만 창가에 번진다.
        /// </summary>
        void WindowLight(float wx, float wz, float inX, float inZ, float wide, float low, float high, FacadeRect room)
        {
            float sx = Math.Abs(inZ), sz = Math.Abs(inX);   // 벽을 따라가는 쪽
            m_Pen.Glow(new HidePoint(wx + inX * 0.7f, 0.03f, wz + inZ * 0.7f), new HidePoint(sx * (wide + 0.5f) + inX * 0f, 0f, sz * (wide + 0.5f)), new HidePoint(inX * 0.8f, 0f, inZ * 0.8f), Sky.Soft, Sky.SoftPower, 0f);
            float into = Sky.SunX * inX + Sky.SunZ * inZ;
            if (into < 0.12f || Sky.BeamPower < 0.03f) return;
            float mid = (low + high) * 0.5f, run = Sky.Slant;
            // 방 맞은편 벽에 닿기 전까지만 바닥에 떨어진다
            float deep = (inX != 0f ? room.U1 - room.U0 : room.Y1 - room.Y0) - 0.5f, go = Math.Min(run * mid, (deep - 0.35f) / into);
            float half = Math.Min(run * (high - low) * 0.5f, go * 0.8f) + 0.3f;
            float cx = wx + Sky.SunX * go, cz = wz + Sky.SunZ * go;
            cx = Math.Max(room.U0 + 0.5f, Math.Min(room.U1 - 0.5f, cx)); cz = Math.Max(room.Y0 + 0.5f, Math.Min(room.Y1 - 0.5f, cz));
            m_Pen.Glow(new HidePoint(cx, 0.032f, cz), new HidePoint(sx * (wide + 0.32f), 0f, sz * (wide + 0.32f)), new HidePoint(Sky.SunX * half, 0f, Sky.SunZ * half), Sky.Beam, Sky.BeamPower * Math.Min(1f, 0.35f + into), 0f);
        }

        /// <summary>안에서 내다본 유리의 빛깔.</summary>
        Tint GlassLow => Sky?.GlassLow ?? C(0.66f, 0.76f, 0.84f);
        Tint GlassHigh => Sky?.GlassHigh ?? C(0.88f, 0.95f, 1f);

        // ── 커튼과 벽시계 ───────────────────────

        /// <summary>안벽 그리기가 비워 둔 커튼을 흔들리는 천으로 단다.</summary>
        void Drapes(int g, List<LooseCurtain> l, Func<float, float, float, HidePoint> at, HidePoint face)
        {
            if (Stir == null) return;
            foreach (var q in l)
            {
                Vector3 c = HideoutStir.N(q.C), hem = new Vector3(0.74f, 0.69f, 0.58f);
                var a = N(at(q.U0, q.Top, 0.145f)); var b = N(at(q.U1, q.Top, 0.145f));
                Stir.Add(g, m => m.Hang(a, b, N(face), q.Top - q.Low, 10, 6, (u, v) => v > 0.86f && v < 0.95f ? hem : c * ((int)(u * 10f) % 2 == 0 ? 1.08f : 0.8f) * (1f - 0.16f * v), q.Phase, 0.32f));
            }
        }

        /// <summary>벽에 건 둥근 시계. 바늘은 저장된 시각을 가리키며 간다.</summary>
        void WallClock(int g, Face f, float u, float y, float r)
        {
            if (Stir == null) return;
            var rim = Grade >= 4 ? s_Gold : s_Dark * 1.6f; var dial = C(0.9f, 0.87f, 0.78f);
            Round(g, f, u, y, 0.03f, r * 1.16f, 16, rim); Round(g, f, u, y, 0.036f, r, 16, dial);
            for (int i = 0; i < 12; i++)
            {
                double a = i * Math.PI / 6.0; float du = (float)Math.Sin(a) * r * 0.86f, dy = (float)Math.Cos(a) * r * 0.86f, s = i % 3 == 0 ? r * 0.07f : r * 0.035f;
                Put(g, f, u + du - s, y + dy - s, u + du + s, y + dy + s, 0.039f, s_Dark * 0.6f, 0f);
            }
            Stir.Hands(g, N(f.At(u, y, 0.041f)), N(f.Way(0f, 0f, 1f)), r);
        }

        /// <summary>벽에 붙은 납작한 원.</summary>
        void Round(int g, Face f, float u, float y, float o, float r, int sides, Tint c)
        {
            sides &= ~1;
            HidePoint P(int i) { double a = i * Math.PI * 2.0 / sides; return f.At(u + (float)Math.Cos(a) * r, y + (float)Math.Sin(a) * r, o); }
            for (int i = 0; i < sides; i += 2) Quad(HideLayer.Lining, g, f.At(u, y, o), P(i), P(i + 1), P(i + 2), f.Way(0f, 0f, 1f), c, 0f);
        }

        // ── 마당 ─────────────────────────────

        readonly List<HidePoint> m_Perches = new List<HidePoint>(), m_Chimneys = new List<HidePoint>();

        /// <summary>마당의 빨래와 새, 저녁 짓는 이웃집의 연기, 반딧불.</summary>
        void Alive(float y)
        {
            if (Sky == null || Stir == null) return;
            if (Sky.Dry && Plan.Level <= 1 && Free(4.4f, 7f, 2.1f, out float x, out float z))
            {
                // 걷지 않은 빨래: 기둥 둘과 줄, 바람을 마주 보게 넌다
                float yaw = (float)(Math.Atan2(SkyRules.WindX, SkyRules.WindZ) * 180.0 / Math.PI) + 180f;
                var turn = HideoutStir.Yaw(yaw); var at = new Vector3(x, y, z); var wood = HideoutStir.N(Sky.Outdoors(C(0.5f, 0.38f, 0.26f), 0.1f));
                var m = ClothShapes.Laundry(Plan.Level + 1);
                for (int i = 0; i < m.C.Count; i++) { var c = Sky.Outdoors(new Tint(m.C[i].X, m.C[i].Y, m.C[i].Z), 0f); m.C[i] = HideoutStir.N(c * 1.25f); }
                foreach (float s in new[] { -1.9f, 1.9f }) m.Rod(new Vector3(s, 0f, 0f), new Vector3(s, 1.9f, 0f), 0.045f, wood);
                m.Rod(new Vector3(-1.9f, 1.82f, 0f), new Vector3(1.9f, 1.82f, 0f), 0.008f, wood * 1.3f, 3);
                Stir.Place(-1, m, at, turn);
            }
            if (Sky.Birds)
            {
                // 하늘을 맴도는 새 셋과 담장에 앉은 참새
                var hub = new Vector3((Plan.MinX + Plan.MaxX) * 0.5f, 0f, Plan.MaxZ + 13.5f);
                for (int i = 0; i < 3; i++)
                {
                    float r = 4.2f + i * 1.1f, a = i * 2.3f, high = 2.2f + i * 0.45f;
                    var bird = CritterShapes.Make(Critter.Gull, true, i);
                    var spot = hub + new Vector3(MathF.Sin(a) * r, high, MathF.Cos(a) * r);
                    // 도는 쪽(위에서 보아 시계 방향)으로 머리를 두고 안쪽으로 기운다
                    var turn = HideoutStir.Yaw(a * 180f / MathF.PI + 90f);
                    int from = Stir.Mesh.V.Count;
                    Stir.Place(-1, bird, spot, v => { float b = 0.3f; v = new Vector3(v.X * MathF.Cos(b) + v.Y * MathF.Sin(b), v.Y * MathF.Cos(b) - v.X * MathF.Sin(b), v.Z) * 1.35f; return turn(v); });
                    for (int k = from; k < Stir.Mesh.V.Count; k++) { Stir.Mesh.N[k] = StirMesh.Unit(Stir.Mesh.N[k]); Stir.Mesh.Move[k] = new Vector4((int)Nature.Stir.Spin, 0.34f - i * 0.04f, 0f, 0f); Stir.Mesh.Pivot[k] = new Vector4(hub, 0f); Stir.Mesh.Axis[k] = Vector3.UnitY; }
                }
                int n = 0;
                for (int i = 0; i < m_Perches.Count && n < 4; i += 3)
                {
                    var p = m_Perches[i]; n++;
                    var bird = CritterShapes.Make(Critter.Sparrow, false, i % 3);
                    for (int k = 0; k < bird.Move.Count; k++) { bird.Move[k] = new Vector4((int)Nature.Stir.Wriggle, 0.012f, i, 3.2f + i % 3); bird.Axis[k] = Vector3.UnitY; }
                    Stir.Place(-1, bird, N(p), HideoutStir.Yaw(i * 97f));
                }
            }
            // 밥 짓고 불 때는 아침저녁과 추운 날에는 굴뚝에서 연기가 난다
            if (Sky.Snowy || Sky.Hour > 5.5f && Sky.Hour < 9.5f || Sky.Hour > 16.5f && Sky.Hour < 22f)
                for (int i = 0; i < m_Chimneys.Count && i < 3; i++) Stir.Plumes.Add(new HidePlume(HidePuff.Chimney, m_Chimneys[i], new HidePoint(0f, 1f, 0f)));
            if (Sky.Dark > 0.7f && Sky.Weather == Weather.Clear && Plan.Level <= 1)
                for (int i = 0; i < 4; i++) if (Free(2.5f, 7f, 0.6f, out float fx, out float fz)) Stir.Plumes.Add(new HidePlume(HidePuff.Fireflies, new HidePoint(fx, y, fz), new HidePoint(0f, 1f, 0f)));
        }

        /// <summary>옥상 난간에 꽂은 바람개비.</summary>
        void Pinwheels(int g, float u0, float u1, float z, float inw)
        {
            if (Stir == null) return;
            var dyes = new[] { new Vector3(0.8f, 0.34f, 0.3f), new Vector3(0.86f, 0.68f, 0.28f), new Vector3(0.3f, 0.5f, 0.66f) };
            for (int i = 0; i < 3; i++)
            {
                float u = u0 + (u1 - u0) * (i + 0.7f) / 3.4f; var tip = new Vector3(u, WallH + 0.46f, z); var dye = dyes[i]; float ph = i * 1.3f;
                Stir.Add(g, m => { m.Rod(new Vector3(u, WallH, z), tip, 0.012f, new Vector3(0.7f, 0.66f, 0.58f), 4); m.Fan(tip + new Vector3(0f, 0f, -inw * 0.03f), new Vector3(0f, 0f, -inw), 0.17f, 0.13f, 6, dye, 4.2f + ph, ph, true, 0.5f); });
            }
        }

        // ── 시설 둘레 ──────────────────────────

        /// <summary>
        /// 시설의 단계만큼 둘레에 늘어나는 것: 1 바닥 깔개, 2 벽 밑에 기대 둔 것, 3 그 위에 쌓은 것, 4 벽에 건 표지, 5 시설 위의 꼬마전구.
        /// 벽에서 0.33m 안에만 두어 걷는 자리에 들어오지 않는다.
        /// </summary>
        void Around(StationPlot st, int level, float hz)
        {
            if (level <= 0) return;
            m_R = new Random(6100 + (int)st.Type * 37);
            float s = st.North ? 1f : -1f, wall = s * hz, x = st.X + 1.4f;
            var tone = new[] { C(0.5f, 0.34f, 0.2f), C(0.42f, 0.44f, 0.3f), C(0.36f, 0.56f, 0.58f), C(0.3f, 0.4f, 0.6f), C(0.72f, 0.56f, 0.2f), C(0.64f, 0.34f, 0.26f), C(0.34f, 0.5f, 0.28f), C(0.62f, 0.5f, 0.28f), C(0.56f, 0.34f, 0.5f), C(0.44f, 0.56f, 0.66f), C(0.42f, 0.28f, 0.32f) }[(int)st.Type % 11];
            // 바닥 깔개: 시설 앞. 단계가 오르면 테두리가 생긴다
            float f0 = Math.Min(st.Z - s * 0.86f, st.Z - s * 1.5f), f1 = Math.Max(st.Z - s * 0.86f, st.Z - s * 1.5f);
            Flat(HideLayer.Bare, -1, st.X - 0.85f, f0, st.X + 0.85f, f1, 0.009f, tone * 0.62f, 0.6f);
            if (level >= 3) foreach (float e in new[] { f0 + 0.04f, f1 - 0.04f }) Flat(HideLayer.Bare, -1, st.X - 0.82f, e - 0.015f, st.X + 0.82f, e + 0.015f, 0.012f, tone * 1.35f, 0.3f);
            // 벽 밑: 이웃 시설과의 사이
            void Box(float u0, float y0, float u1, float y1, float deep, Tint c, float tex = 0.6f) { float a = wall, b = wall - s * deep; Cube(HideLayer.Trifles, -1, x + u0, y0, Math.Min(a, b) + 0.02f * (s > 0f ? 0f : 1f), x + u1, y1, Math.Max(a, b) - 0.02f * (s > 0f ? 1f : 0f), c, tex); }
            void Can(float u, float y0, float y1, float r, Tint c, Tint top) => Drum(HideLayer.Trifles, -1, x + u, y0, y1, wall - s * (r + 0.03f), r, r, 9, c, top, 0.2f);
            if (level >= 2)
                switch (st.Type)
                {
                    case StationType.Workbench: for (int i = 0; i < 4; i++) { var a = new HidePoint(x - 0.22f + i * 0.13f, 0f, wall - s * 0.26f); Beam(HideLayer.Trifles, -1, a, new HidePoint(a.X + Rnd(-0.03f, 0.03f), Rnd(0.9f, 1.25f), wall - s * 0.05f), 0.1f, 0.025f, s_Board * Rnd(0.85f, 1.25f), 1f); } break;
                    case StationType.Storage: Box(-0.3f, 0f, 0.28f, 0.34f, 0.3f, s_Board); Box(-0.24f, 0.34f, 0.2f, 0.6f, 0.27f, s_Board * 1.2f); break;
                    case StationType.Infirmary: Can(-0.14f, 0f, 0.92f, 0.1f, C(0.3f, 0.5f, 0.42f), C(0.7f, 0.72f, 0.7f)); Can(0.14f, 0f, 0.36f, 0.13f, C(0.82f, 0.82f, 0.8f), C(0.6f, 0.2f, 0.18f)); break;
                    case StationType.Training: for (int i = 0; i < 3; i++) Can(-0.2f + i * 0.2f, 0f, 0.1f, 0.13f - i * 0.02f, C(0.16f, 0.16f, 0.17f), C(0.3f, 0.3f, 0.31f)); Box(-0.26f, 0.1f, 0.24f, 0.13f, 0.08f, s_Metal * 1.5f, 0f); break;
                    case StationType.Generator: Can(-0.15f, 0f, 0.42f, 0.13f, C(0.62f, 0.2f, 0.16f), C(0.5f, 0.16f, 0.13f)); Can(0.16f, 0f, 0.42f, 0.13f, C(0.32f, 0.4f, 0.3f), C(0.26f, 0.33f, 0.24f)); break;
                    case StationType.Kitchen: Box(-0.28f, 0f, 0.02f, 0.4f, 0.26f, C(0.76f, 0.66f, 0.48f)); Box(0.05f, 0f, 0.3f, 0.3f, 0.24f, C(0.7f, 0.58f, 0.42f)); break;
                    case StationType.Garden: for (int i = 0; i < 2; i++) { Can(-0.15f + i * 0.3f, 0f, 0.24f, 0.12f, C(0.62f, 0.36f, 0.24f), C(0.24f, 0.17f, 0.12f)); for (int k = 0; k < 4; k++) Lump(HideLayer.Trifles, x - 0.15f + i * 0.3f + Rnd(-0.05f, 0.05f), 0.26f + k * 0.08f, wall - s * 0.16f, 0.16f, 0.08f, 0.14f, k, 0.3f, C(0.28f, 0.46f, 0.22f) * Rnd(0.8f, 1.35f), 0.3f); } break;
                    case StationType.Exchange: Box(-0.28f, 0f, 0.12f, 0.28f, 0.3f, C(0.62f, 0.48f, 0.3f)); Box(-0.2f, 0.28f, 0.1f, 0.48f, 0.25f, C(0.7f, 0.56f, 0.36f)); break;
                    case StationType.Tailor: for (int i = 0; i < 4; i++) Can(-0.24f + i * 0.16f, 0f, Rnd(0.7f, 1.05f), 0.065f, Any(C(0.66f, 0.3f, 0.34f), C(0.34f, 0.46f, 0.6f), C(0.72f, 0.6f, 0.34f), C(0.44f, 0.56f, 0.4f)) * Rnd(0.85f, 1.15f), C(0.84f, 0.8f, 0.7f)); break;
                    case StationType.Lab: Can(-0.12f, 0f, 0.95f, 0.1f, C(0.44f, 0.5f, 0.66f), C(0.62f, 0.62f, 0.6f)); Box(0.06f, 0f, 0.3f, 0.3f, 0.24f, C(0.72f, 0.75f, 0.74f), 0.2f); break;
                    default: for (int i = 0; i < 5; i++) Box(-0.24f + Rnd(-0.03f, 0.03f), i * 0.07f, 0.14f + Rnd(-0.03f, 0.05f), i * 0.07f + 0.065f, 0.26f, Any(C(0.5f, 0.24f, 0.2f), C(0.24f, 0.34f, 0.46f), C(0.36f, 0.42f, 0.28f), C(0.62f, 0.52f, 0.34f)), 0.1f); break;
                }
            if (level >= 3)
                switch (st.Type)
                {
                    case StationType.Workbench: Box(0.14f, 0f, 0.32f, 0.2f, 0.3f, C(0.64f, 0.2f, 0.17f), 0.1f); break;
                    case StationType.Storage: Box(-0.16f, 0.6f, 0.16f, 0.82f, 0.24f, C(0.4f, 0.44f, 0.3f), 0.3f); break;
                    case StationType.Infirmary: Box(0.05f, 0.36f, 0.24f, 0.5f, 0.2f, C(0.86f, 0.85f, 0.82f), 0.1f); Box(0.12f, 0.39f, 0.17f, 0.47f, 0.205f, C(0.7f, 0.2f, 0.18f), 0f); break;
                    case StationType.Training: Box(0.02f, 0.13f, 0.28f, 0.34f, 0.22f, C(0.7f, 0.66f, 0.58f), 0.5f); break;
                    case StationType.Generator: for (int i = 0; i < 3; i++) Can(0f, 0.42f + i * 0.05f, 0.46f + i * 0.05f, 0.13f - i * 0.015f, C(0.1f, 0.1f, 0.11f), C(0.16f, 0.16f, 0.17f)); break;
                    case StationType.Kitchen: for (int i = 0; i < 3; i++) Can(-0.2f + i * 0.09f, 0.4f, 0.52f, 0.045f, Any(C(0.7f, 0.3f, 0.2f), C(0.72f, 0.6f, 0.26f)), s_Metal * 1.6f); break;
                    case StationType.Garden: Can(0.3f, 0f, 0.26f, 0.09f, C(0.4f, 0.52f, 0.56f), C(0.2f, 0.28f, 0.3f)); break;
                    case StationType.Exchange: Box(0.14f, 0f, 0.32f, 0.5f, 0.2f, C(0.3f, 0.34f, 0.38f), 0.2f); Box(0.18f, 0.2f, 0.28f, 0.3f, 0.21f, s_Gold, 0f); break;
                    case StationType.Tailor: Box(0.1f, 0f, 0.32f, 0.16f, 0.3f, C(0.7f, 0.58f, 0.42f), 0.6f); break;
                    case StationType.Lab: for (int i = 0; i < 3; i++) Can(0.1f + i * 0.085f, 0.3f, 0.42f + i % 2 * 0.05f, 0.035f, Any(C(0.3f, 0.7f, 0.44f), C(0.4f, 0.56f, 0.84f), C(0.84f, 0.5f, 0.3f)), s_Dark); break;
                    default: for (int i = 0; i < 4; i++) Box(0.16f + i * 0.035f, 0f, 0.19f + i * 0.035f, 0.26f + i % 2 * 0.05f, 0.22f, Any(C(0.5f, 0.24f, 0.2f), C(0.24f, 0.34f, 0.46f), C(0.62f, 0.52f, 0.34f)), 0.1f); break;
                }
            const int G = 3;
            var wf = new Face(true, wall, -s);
            if (level >= 4)
            {
                // 벽에 건 표지: 시설 빛깔의 판과 별
                Trim(G, wf, x - 0.24f, 2.06f, x + 0.24f, 2.3f, 0.03f, tone * 0.7f, 0.4f); Put(G, wf, x - 0.21f, 2.09f, x + 0.21f, 2.27f, 0.033f, tone * 1.25f, 0.3f);
                for (int i = 0; i < level; i++) { float u = x + (i - (level - 1) * 0.5f) * 0.075f; Put(G, wf, u - 0.022f, 2.158f, u + 0.022f, 2.202f, 0.036f, C(0.94f, 0.88f, 0.7f), 0f); }
            }
            if (level >= 5)
            {
                // 시설 위로 늘어진 꼬마전구
                float on = Math.Max(0.35f, LampOn(RoomUse.Works, false)); HidePoint last = default;
                for (int i = 0; i <= 8; i++)
                {
                    float k = i / 8f, sag = (float)Math.Sin(k * Math.PI) * 0.12f; var p = wf.At(st.X - 1f + k * 2f, WallH - 0.06f - sag, 0.06f);
                    if (i > 0) Wire(HideLayer.Lining, G, last, p, 0.012f, C(0.1f, 0.09f, 0.09f));
                    last = p;
                    Cube(HideLayer.Lining, G, p.X - 0.022f, p.Y - 0.07f, p.Z - 0.022f, p.X + 0.022f, p.Y - 0.015f, p.Z + 0.022f, Bulb(on), 0f, 63);
                }
                m_Pen.Glow(new HidePoint(st.X, 0.03f, st.Z - s * 1.1f), new HidePoint(1.3f, 0f, 0f), new HidePoint(0f, 0f, 0.8f), s_Warm, 0.3f * on, 0f);
            }
        }
    }

    /// <summary>안벽 그리기가 천 대신 자리만 적어 둔 커튼 한 짝 (벽 기준).</summary>
    public readonly struct LooseCurtain
    {
        public readonly float U0, U1, Low, Top, Phase;
        public readonly Tint C;
        public LooseCurtain(float u0, float u1, float low, float top, float phase, Tint c) { U0 = u0; U1 = u1; Low = low; Top = top; Phase = phase; C = c; }
    }
}
