using System;
using System.Numerics;

namespace Dollcov.Core.Gear
{
    /// <summary>움직이는 부분 하나의 자리: 축을 중심으로 돌리고 옮긴다.</summary>
    public struct PartPose : IEquatable<PartPose>
    {
        public Vector3 Move, Pivot;
        /// <summary>x 축과 z 축으로 돌린 각도.</summary>
        public float Pitch, Roll;
        /// <summary>보이지 않음 (빠진 탄창).</summary>
        public bool Hidden;
        /// <summary>Pivot 높이부터 위아래로 얼마나 눌렀는가 (0 이면 그대로, 1 이면 납작).</summary>
        public float Squash;

        public bool Equals(PartPose o) => Move == o.Move && Pivot == o.Pivot && Pitch == o.Pitch && Roll == o.Roll && Hidden == o.Hidden && Squash == o.Squash;
    }

    /// <summary>
    /// 총의 움직이는 부분(노리쇠·미끄럼쇠, 펌프·윗덮개, 탄창)이 지금 어디 있는가. 쏜 뒤 지난 시간과 재장전 진행도만으로 정한다.
    /// 때는 재장전 소리(Sfx.Reload)와 맞춘다.
    /// </summary>
    public sealed class GunMotion
    {
        /// <summary>이보다 느린 산탄총은 쏠 때마다 펌프질을 한다 (소리도 같은 기준).</summary>
        public const float PumpInterval = 0.5f;

        public GunForm Form;
        public bool Auto;
        /// <summary>노리쇠가 물러나는 길이.</summary>
        public float Travel;
        /// <summary>볼트액션의 손잡이를 드는 각도와 축.</summary>
        public float BoltRoll;
        public Vector3 BoltAxis;
        public float ActionTravel;
        /// <summary>경기관총 윗덮개를 여는 각도와 축.</summary>
        public float Lid;
        public Vector3 LidAxis;
        public float MagDrop, MagLean;
        /// <summary>탄창 대신 한 발씩 넣는가. 넣는 탄은 LooseFrom 만큼 떨어진 데서 제자리로 들어온다.</summary>
        public bool Loose;
        public Vector3 LooseFrom;
        /// <summary>권총 가늠자가 얹힌 높이.</summary>
        public float SightBase;

        /// <summary>쏜 뒤 다음 발 전까지 움직임이 끝나는 시간.</summary>
        public float Cycle(float interval)
        {
            if (Form == GunForm.Bolt) return BoltAt(interval) + 0.55f;
            if (ActionTravel > 0f) return PumpAt(interval) + 0.34f;
            return MathF.Min(0.12f, interval * 0.9f);
        }

        static float BoltAt(float interval) => MathF.Min(0.45f, interval * 0.35f) - 0.06f;
        static float PumpAt(float interval) => interval * 0.35f - 0.04f;

        /// <summary>탄이 떨어지면 노리쇠가 물러난 채 걸리는가.</summary>
        bool LocksOpen => Form != GunForm.Lmg && ActionTravel <= 0f;

        /// <param name="sinceShot">마지막으로 쏜 뒤 지난 시간 (쏜 적이 없으면 큰 값)</param>
        /// <param name="reload">재장전 진행도 0~1, 재장전 중이 아니면 음수</param>
        /// <param name="rounds">한 발씩 넣는 총이 넣을 발 수</param>
        /// <param name="eye">1인칭으로 겨누는 중 (권총의 가늠자를 조준선 높이까지 세운다)</param>
        public void Pose(float sinceShot, float interval, bool empty, float reload, int rounds, bool eye, PartPose[] to)
        {
            for (int i = 0; i < to.Length; i++) to[i] = default;
            float back = 0f, lift = 0f, pump = 0f;
            if (Form == GunForm.Bolt)
            {
                float t = sinceShot - BoltAt(interval);
                lift = Ramp(t, 0f, 0.13f) - Ramp(t, 0.43f, 0.55f);
                back = Ramp(t, 0.12f, 0.27f) - Ramp(t, 0.29f, 0.44f);
                if (empty && t > 0.27f) { lift = 1f; back = 1f; } // 마지막 발 뒤에는 연 채로 둔다
            }
            else if (ActionTravel > 0f)
            {
                float t = sinceShot - PumpAt(interval);
                pump = Ramp(t, 0f, 0.14f) - Ramp(t, 0.18f, 0.34f);
                back = pump;
            }
            else
            {
                float u = sinceShot / Cycle(interval);
                back = u < 0.35f ? Ramp(u, 0f, 0.35f) : empty && LocksOpen ? 1f : 1f - Ramp(u, 0.4f, 1f);
            }

            ref var mag = ref to[(int)GearPart.Mag];
            mag.Hidden = Loose;
            float lid = 0f;
            if (reload >= 0f)
            {
                if (Loose)
                {
                    if (Form == GunForm.Bolt)
                    {
                        // 노리쇠를 열어 두고 위에서 한 발씩 넣은 뒤 닫는다
                        float open = empty ? 1f : Ramp(reload, 0.05f, 0.14f);
                        back = open * (1f - Ramp(reload, 0.86f, 0.95f));
                        lift = (empty ? 1f : Ramp(reload, 0.01f, 0.05f)) * (1f - Ramp(reload, 0.95f, 1f));
                    }
                    else pump = back = Ramp(reload, 0.9f, 0.95f) - Ramp(reload, 0.96f, 1f);
                    bool bolt = Form == GunForm.Bolt;
                    int n = Math.Max(1, Math.Min(rounds, bolt ? 5 : 6));
                    for (int i = 0; i < n; i++)
                    {
                        float at = n > 1 ? (bolt ? 0.25f : 0.12f) + (bolt ? 0.53f : 0.7f) * i / (n - 1f) : bolt ? 0.515f : 0.47f;
                        float s = (reload - at) / 0.07f + 1f; // 소리가 날 때 다 들어간다
                        if (s < 0f || s > 1.1f) continue;
                        mag.Hidden = false;
                        mag.Move = LooseFrom * (1f - Ramp(s, 0f, 1f));
                    }
                    if (!bolt) back = MathF.Max(back, 0f);
                }
                else
                {
                    bool belt = Form == GunForm.Lmg;
                    float o0 = belt ? 0.2f : 0.03f, o1 = belt ? 0.32f : 0.16f, i0 = 0.42f, i1 = belt ? 0.55f : 0.59f;
                    float drop;
                    if (reload < i0) { float u = Math.Clamp((reload - o0) / (o1 - o0), 0f, 1f); drop = u * u; mag.Hidden = u >= 1f; }
                    else drop = 1f - Ramp(reload, i0, i1);
                    float a = MagLean * MathF.PI / 180f;
                    mag.Move = new Vector3(0f, -MathF.Cos(a), -MathF.Sin(a)) * (drop * MagDrop);
                    if (belt) lid = Ramp(reload, 0.02f, 0.1f) - Ramp(reload, 0.76f, 0.82f);
                    // 새 탄창을 넣은 뒤 노리쇠를 당겼다 놓는다. 비어서 이미 걸려 있으면 끝에서 놓기만 한다
                    back = empty && LocksOpen ? 1f - Ramp(reload, 0.96f, 1f) : Ramp(reload, 0.84f, 0.93f) - Ramp(reload, 0.95f, 1f);
                }
            }

            ref var b = ref to[(int)GearPart.Bolt];
            b.Move = new Vector3(0f, 0f, -Travel * back);
            b.Pivot = BoltAxis;
            b.Roll = BoltRoll * lift;
            ref var act = ref to[(int)GearPart.Action];
            act.Move = new Vector3(0f, 0f, -ActionTravel * pump);
            act.Pivot = LidAxis;
            act.Pitch = Lid * lid;
            ref var sight = ref to[(int)GearPart.Sight];
            sight.Move = b.Move;
            sight.Pivot = new Vector3(0f, SightBase, 0f);
            sight.Squash = eye ? 0f : 0.72f;
        }

        /// <summary>a 에서 0, b 에서 1 로 부드럽게.</summary>
        static float Ramp(float t, float a, float b)
        {
            t = Math.Clamp((t - a) / (b - a), 0f, 1f);
            return t * t * (3f - 2f * t);
        }

        /// <summary>부분 하나의 꼭짓점과 법선을 옮겨 v, n 에 적는다.</summary>
        public static void Apply(GearMesh m, int part, in PartPose p, Vector3[] v, Vector3[] n)
        {
            int a = m.Start[part], z = m.Start[part + 1];
            if (p.Hidden) { for (int i = a; i < z; i++) v[i] = p.Pivot; return; }
            if (p.Squash > 0f)
            {
                for (int i = a; i < z; i++) { v[i] = m.V[i] + p.Move; v[i].Y -= (m.V[i].Y - p.Pivot.Y) * p.Squash; n[i] = m.N[i]; }
                return;
            }
            if (p.Pitch == 0f && p.Roll == 0f)
            {
                for (int i = a; i < z; i++) { v[i] = m.V[i] + p.Move; n[i] = m.N[i]; }
                return;
            }
            const float R = MathF.PI / 180f;
            var r = Matrix4x4.CreateRotationZ(p.Roll * R) * Matrix4x4.CreateRotationX(p.Pitch * R);
            for (int i = a; i < z; i++)
            {
                v[i] = Vector3.Transform(m.V[i] - p.Pivot, r) + p.Pivot + p.Move;
                n[i] = Vector3.TransformNormal(m.N[i], r);
            }
        }
    }
}
