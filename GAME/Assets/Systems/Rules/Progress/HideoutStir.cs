using System;
using System.Collections.Generic;
using System.Numerics;
using Dollcov.Core.Items;
using Dollcov.Core.Nature;

namespace Dollcov.Core.Progress
{
    /// <summary>은신처에서 불이나 김이나 연기가 나는 것의 갈래.</summary>
    public enum HidePuff { Stove, Burner, Kettle, Chimney, Fireflies }

    /// <summary>불이나 김이 나는 자리 하나.</summary>
    public readonly struct HidePlume
    {
        public readonly HidePuff Kind;
        public readonly HidePoint At, Dir;
        public HidePlume(HidePuff kind, HidePoint at, HidePoint dir) { Kind = kind; At = at; Dir = dir; }
    }

    /// <summary>
    /// 은신처 한 층에서 움직이는 것을 모두 담는 그물 하나와, 불과 김이 나는 자리들. 움직임은 출격 지도와 같은 셰이더(Dollcov/Stir, Dollcov/Plume)가 셈한다.
    /// 세모마다 어느 벽 묶음에 달렸는지 적어 두어, 벽이 카메라를 가려 숨으면 그 벽의 커튼과 시곗바늘도 함께 뺄 수 있다. 그래도 그리기는 한 번이다.
    /// </summary>
    public sealed class HideoutStir
    {
        public readonly StirMesh Mesh = new StirMesh();
        /// <summary>세모의 자리(from ~ to)와 벽 묶음 (-1 은 벽과 상관없이 늘 보인다).</summary>
        public readonly List<(int from, int to, int group)> Parts = new List<(int, int, int)>();
        public readonly List<HidePlume> Plumes = new List<HidePlume>();
        /// <summary>은신처의 시각과, 그물을 만든 때의 셰이더 시각(초). 시곗바늘이 저장된 시각에서 출발하게 한다.</summary>
        readonly float m_Hour, m_Now;

        static readonly Vector3 s_Ink = new Vector3(0.1f, 0.09f, 0.09f), s_Brass = new Vector3(0.8f, 0.64f, 0.28f), s_Steel = new Vector3(0.5f, 0.52f, 0.54f);

        public HideoutStir(float hour, float now) { m_Hour = DayClock.Wrap(hour); m_Now = now; }

        /// <summary>같은 것을 담은 새 묶음. 벽과 마당의 것은 그대로 두고 가구의 것만 다시 더할 때 쓴다.</summary>
        public HideoutStir Copy()
        {
            var s = new HideoutStir(m_Hour, m_Now);
            s.Mesh.V.AddRange(Mesh.V); s.Mesh.N.AddRange(Mesh.N); s.Mesh.C.AddRange(Mesh.C); s.Mesh.Axis.AddRange(Mesh.Axis);
            s.Mesh.Move.AddRange(Mesh.Move); s.Mesh.Pivot.AddRange(Mesh.Pivot); s.Mesh.T.AddRange(Mesh.T);
            s.Parts.AddRange(Parts); s.Plumes.AddRange(Plumes);
            return s;
        }

        public static Vector3 N(HidePoint p) => new Vector3(p.X, p.Y, p.Z);
        public static Vector3 N(Tint c) => new Vector3(c.R, c.G, c.B);

        /// <summary>draw 가 더한 세모를 그 벽 묶음의 것으로 적는다.</summary>
        public void Add(int group, Action<StirMesh> draw)
        {
            int from = Mesh.T.Count;
            draw(Mesh);
            if (Mesh.T.Count > from) Parts.Add((from, Mesh.T.Count, group));
        }

        /// <summary>다른 그물을 옮겨 놓는다. turn 은 물건 좌표를 세계 방향으로 돌린다.</summary>
        public void Place(int group, StirMesh m, Vector3 at, Func<Vector3, Vector3> turn) => Add(group, _ =>
        {
            int b = Mesh.V.Count;
            for (int i = 0; i < m.V.Count; i++)
            {
                Mesh.V.Add(at + turn(m.V[i])); Mesh.N.Add(turn(m.N[i])); Mesh.C.Add(m.C[i]); Mesh.Move.Add(m.Move[i]); Mesh.Axis.Add(turn(m.Axis[i]));
                var p = m.Pivot[i]; Mesh.Pivot.Add(new Vector4(at + turn(new Vector3(p.X, p.Y, p.Z)), 0f));
            }
            foreach (int t in m.T) Mesh.T.Add(b + t);
        });

        /// <summary>y 축으로 yaw(도)만큼 돌리는 셈 (0 은 +z, 90 은 +x 를 본다).</summary>
        public static Func<Vector3, Vector3> Yaw(float yaw)
        {
            float a = yaw * MathF.PI / 180f, s = MathF.Sin(a), c = MathF.Cos(a);
            return v => new Vector3(v.X * c + v.Z * s, v.Y, -v.X * s + v.Z * c);
        }

        // ── 시계 ─────────────────────────────

        /// <summary>문자판 위의 바늘 셋. face 는 문자판이 바라보는 쪽. 시침과 분침은 저장된 시각에서, 초침은 실제 초로 돈다.</summary>
        public void Hands(int group, Vector3 at, Vector3 face, float r) => Add(group, m =>
        {
            float hour = m_Hour / 12f, minute = m_Hour - MathF.Floor(m_Hour);
            Hand(m, at + face * 0.004f, face, r * 0.52f, r * 0.1f, hour, 2f * MathF.PI / 43200f, s_Ink);
            Hand(m, at + face * 0.008f, face, r * 0.8f, r * 0.07f, minute, 2f * MathF.PI / 3600f, s_Ink);
            Hand(m, at + face * 0.012f, face, r * 0.84f, r * 0.03f, 0f, 2f * MathF.PI / 60f, new Vector3(0.7f, 0.18f, 0.15f));
        });

        /// <summary>바늘 하나: turn 은 12시에서 시계 방향으로 돌아간 정도(0~1).</summary>
        void Hand(StirMesh m, Vector3 at, Vector3 face, float length, float wide, float turn, float speed, Vector3 tone)
        {
            // 문자판을 마주 본 사람의 오른쪽. 셰이더가 face 를 축으로 도는 쪽도 시계 방향이다
            Vector3 up = Vector3.UnitY, right = Vector3.Cross(up, -face);
            float a = turn * 2f * MathF.PI, s = MathF.Sin(a), c = MathF.Cos(a);
            Vector3 d = up * c + right * s, w = right * c - up * s;
            float phase = -m_Now * speed;
            int P(Vector3 v) => m.Vert(v, face, tone, Stir.Spin, speed, phase, 0f, at, face);
            int p0 = P(at - d * length * 0.16f - w * wide * 0.5f), p1 = P(at - d * length * 0.16f + w * wide * 0.5f), p2 = P(at + d * length + w * wide * 0.2f), p3 = P(at + d * length - w * wide * 0.2f);
            m.Face(p0, p1, p2, face); m.Face(p0, p2, p3, face);
        }

        /// <summary>흔들리는 추.</summary>
        public void Pendulum(int group, Vector3 pivot, Vector3 face, float length) => Add(group, m =>
        {
            var right = Vector3.Cross(Vector3.UnitY, -face);
            int P(Vector3 v) => m.Vert(v, face, s_Brass, Stir.Flap, 0.13f, 0f, MathF.PI, pivot, face);
            int a = P(pivot - right * 0.008f), b = P(pivot + right * 0.008f), c = P(pivot + right * 0.008f - Vector3.UnitY * length), d = P(pivot - right * 0.008f - Vector3.UnitY * length);
            m.Face(a, b, c, face); m.Face(a, c, d, face);
            var mid = pivot - Vector3.UnitY * length + face * 0.004f; int hub = P(mid);
            const int Sides = 10;
            for (int i = 0; i <= Sides; i++) { float t = i * 2f * MathF.PI / Sides; P(mid + (right * MathF.Cos(t) + Vector3.UnitY * MathF.Sin(t)) * 0.055f); }
            for (int i = 0; i < Sides; i++) m.Face(hub, hub + 1 + i, hub + 2 + i, face);
        });

        // ── 가구 ─────────────────────────────

        /// <summary>물건 하나의 틀. HideoutProps.Frame 과 같다: 바닥 가운데, 오른쪽(x)과 뒤쪽(z), 너비와 깊이.</summary>
        public readonly struct Stand
        {
            public readonly Vector3 O, X, Z; public readonly float W, D;
            public Stand(float x, float z, float fwdX, float fwdZ, float sizeX, float sizeZ)
            {
                O = new Vector3(x, 0f, z); Z = new Vector3(-fwdX, 0f, -fwdZ); X = Vector3.Cross(Vector3.UnitY, Z);
                bool alongX = MathF.Abs(fwdX) > MathF.Abs(fwdZ); W = alongX ? sizeZ : sizeX; D = alongX ? sizeX : sizeZ;
            }
            public Vector3 P(float x, float y, float z) => O + X * x + Vector3.UnitY * y + Z * z;
        }

        static HidePoint H(Vector3 v) => new HidePoint(v.X, v.Y, v.Z);

        /// <summary>움직이는 모습을 따로 그리는 가구인지. 참이면 HideoutProps 는 멈춘 추와 천을 그리지 않는다.</summary>
        public static bool Moves(ItemDefinition d)
        {
            if (d?.Decor == null) return false;
            var k = HideoutBackdrop.KindOf(d);
            return k == BackdropKind.Clock || k == BackdropKind.Curtain || k == BackdropKind.Flag;
        }

        /// <summary>방에 놓인 가구의 움직이는 것: 괘종시계의 바늘과 추, 난로의 불과 그 위의 주전자, 커튼과 깃발.</summary>
        public void Furniture(ItemDefinition d, Stand s)
        {
            if (d?.Decor == null) return;
            var main = d.Color != 0 ? new Vector3((d.Color >> 16 & 255) / 255f, (d.Color >> 8 & 255) / 255f, (d.Color & 255) / 255f) : new Vector3(0.6f, 0.5f, 0.4f);
            var face = -s.Z;
            float w = s.W - 0.12f, depth = s.D - 0.12f, phase = MathF.Abs(s.O.X * 1.7f + s.O.Z * 2.3f) % 6f;
            switch (HideoutBackdrop.KindOf(d))
            {
                case BackdropKind.Clock:
                    Hands(-1, s.P(0f, 1.35f, -0.181f), face, 0.155f);
                    Pendulum(-1, s.P(0f, 1.02f, -0.171f), face, 0.5f);
                    break;
                case BackdropKind.Curtain:
                    Add(-1, m => m.Hang(s.P(-w * 0.5f, 2.06f, depth * 0.5f - 0.12f), s.P(w * 0.5f, 2.06f, depth * 0.5f - 0.12f), face, 1.95f, 16, 6, (u, v) => main * ((int)(u * 16f) % 2 == 0 ? 1f : 0.84f) * (v > 0.9f ? 1.12f : 1f), phase, 0.3f));
                    break;
                case BackdropKind.Flag:
                    Add(-1, m => m.Hang(s.P(0.04f, 2.05f, 0f), s.P(0.74f, 2.05f, 0f), face, 0.7f, 8, 5, (u, v) => MathF.Abs(v - 0.5f) < 0.11f ? new Vector3(0.9f, 0.85f, 0.5f) : main * (u > 0.94f || v > 0.94f ? 0.85f : 1f), phase, 0.6f));
                    break;
                case BackdropKind.Stove:
                {
                    Plumes.Add(new HidePlume(HidePuff.Stove, H(s.P(0f, 0.32f, -depth * 0.3f - 0.03f)), H(face)));
                    var at = s.P(-w * 0.16f, 0.89f, -depth * 0.1f);
                    Kettle(at, s.X);
                    break;
                }
            }
        }

        /// <summary>주둥이에서 김이 오르는 주전자.</summary>
        void Kettle(Vector3 at, Vector3 side)
        {
            var c = new Vector3(0.62f, 0.3f, 0.22f);
            Add(-1, m =>
            {
                m.Ball(at + Vector3.UnitY * 0.085f, new Vector3(0.11f, 0.085f, 0.11f), c, 10, 5);
                m.Ball(at + Vector3.UnitY * 0.175f, new Vector3(0.02f, 0.018f, 0.02f), s_Ink);
                m.Rod(at - side * 0.08f + Vector3.UnitY * 0.07f, at - side * 0.19f + Vector3.UnitY * 0.16f, 0.018f, c * 0.9f, 6);
                m.Rod(at - side * 0.07f + Vector3.UnitY * 0.15f, at - side * 0.03f + Vector3.UnitY * 0.24f, 0.009f, s_Ink, 4);
                m.Rod(at - side * 0.03f + Vector3.UnitY * 0.24f, at + side * 0.05f + Vector3.UnitY * 0.24f, 0.011f, s_Ink, 4);
                m.Rod(at + side * 0.05f + Vector3.UnitY * 0.24f, at + side * 0.08f + Vector3.UnitY * 0.14f, 0.009f, s_Ink, 4);
            });
            Plumes.Add(new HidePlume(HidePuff.Kettle, H(at - side * 0.2f + Vector3.UnitY * 0.17f), H(StirMesh.Unit(Vector3.UnitY - side * 0.5f))));
        }

        /// <summary>시설의 움직이는 것: 주방의 불과 김, 발전기의 바람개비, 재봉실의 걸린 천. 자리는 HideoutProps.Stations 의 모양과 같다.</summary>
        public void Station(StationType t, int level, Stand s)
        {
            if (level <= 0) return;
            if (t == StationType.Kitchen)
            {
                Plumes.Add(new HidePlume(HidePuff.Kettle, H(s.P(-0.36f, 1.13f, 0.08f)), new HidePoint(0f, 1f, 0f)));
                Plumes.Add(new HidePlume(HidePuff.Burner, H(s.P(-0.22f, 0.24f, -0.27f)), H(-s.Z)));
                if (level >= 2) Kettle(s.P(-0.08f, 0.965f, 0.08f), s.X);
            }
            else if (t == StationType.Generator) Add(-1, m => m.Fan(s.P(-0.79f, 0.46f, 0f), s.X, 0.21f, 0.11f, 4, s_Steel, 11f + level * 2f, 0f, false, 0.35f));
            else if (t == StationType.Tailor && level >= 2)
                Add(-1, m => m.Hang(s.P(-0.72f, 0.79f, -0.36f), s.P(-0.3f, 0.79f, -0.36f), -s.Z, 0.42f, 5, 4, (u, v) => new Vector3(0.6f, 0.3f, 0.36f) * ((int)(v * 8f) % 3 == 0 ? 1.35f : 1f), 1f, 0.35f));
        }

        static readonly PuffSet[][] s_Sets =
        {
            // 난로의 불 창: 낮은 불꽃과 바닥의 붉은 빛, 불티
            new[] { new PuffSet(PuffKind.Flame, 4, 0.065f, 0.24f, 1f, 1f, 0.52f, 0.15f, 0.9f, 0f, 0.1f), new PuffSet(PuffKind.Spark, 2, 0.01f, 0.35f, 1.6f, 1f, 0.55f, 0.18f, 0.8f, 0.05f, 0.05f) },
            // 화덕
            new[] { new PuffSet(PuffKind.Flame, 3, 0.045f, 0.16f, 1f, 1f, 0.5f, 0.16f, 0.8f, 0f, 0.12f) },
            // 주전자와 냄비의 김
            new[] { new PuffSet(PuffKind.Steam, 6, 0.09f, 0.55f, 2.3f, 0.95f, 0.96f, 1f, 0.2f, 0f, 0.015f) },
            // 이웃집 굴뚝
            new[] { new PuffSet(PuffKind.Smoke, 7, 0.34f, 3f, 6.5f, 0.6f, 0.6f, 0.63f, 0.15f, 0.05f, 0.04f) },
            // 여름밤의 반딧불
            new[] { new PuffSet(PuffKind.Firefly, 4, 0.05f, 1.3f, 1f, 0.75f, 1f, 0.35f, 0.9f, 0.7f, 1.8f) },
        };

        public static PuffSet[] Puffs(HidePuff k) => s_Sets[(int)k];
    }
}
