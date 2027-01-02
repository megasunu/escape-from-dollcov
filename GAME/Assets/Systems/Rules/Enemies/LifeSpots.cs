using System;
using System.Collections.Generic;
using Dollcov.Core.Progress;

namespace Dollcov.Core.Enemies
{
    /// <summary>적이 쉬거나 무언가를 할 자리 하나.</summary>
    public sealed class LifeSpot
    {
        public LifeAct Act;
        public PlanProp On;
        /// <summary>걸어가 설 자리, 바라볼 방향(도), 몸이 놓일 자리 (앉을 때만 선 자리와 다르다).</summary>
        public float X, Z, Yaw, AtX, AtZ;
        /// <summary>앉거나 손을 얹을 면의 높이, 그 면까지의 깊이 (DollVisual.SetSitting·SetWorking 에 그대로 준다).</summary>
        public float Height, Reach;
        /// <summary>지붕 밑.</summary>
        public bool Covered;
        /// <summary>밤에 켜지는 모닥불이거나 그 곁.</summary>
        public bool Lit;
        /// <summary>이 판에서 길이 닿지 않는 것으로 드러난 자리.</summary>
        public bool Bad;
        /// <summary>지금 쓰는 이 (게임 쪽이 채운다).</summary>
        public object User;
    }

    /// <summary>설계도에 이미 놓인 불·의자·책상·지붕에서 적이 머물 자리를 찾는다. 설계도는 바꾸지 않는다.</summary>
    public static class LifeSpots
    {
        /// <summary>물건 앞면에서 이만큼 떨어져 선다 (길찾기 일꾼의 반지름 0.35 보다 조금 넉넉히).</summary>
        public const float Stand = 0.42f;
        /// <summary>자리를 고를 때 비어 있어야 하는 몸의 반지름.</summary>
        public const float Body = 0.3f;
        /// <summary>앉을 자리가 이 안에 켜진 불을 두면 불 곁이다.</summary>
        const float FireSide = 4.5f;

        /// <summary>자리마다 꺼진 불이 있다 (RaidWorld.SmallFires, DenseKit 과 같은 셈).</summary>
        public static bool FireLit(float x, float z)
            => Math.Abs((int)Math.Round(x * 5f) * 7 + (int)Math.Round(z * 5f) * 13) % 4 != 0;

        /// <summary>앉는 물건: 가운데에서 본 양옆 자리, 앞 가장자리, 엉덩이가 들어간 깊이, 높이, 뒤쪽에도 앉는지.</summary>
        static bool Seat(PlanProp k, out float side, out float edge, out float inset, out float height, out bool both)
        {
            both = false; inset = 0.24f; side = 0f; edge = 0f; height = 0f;
            switch (k)
            {
                case PlanProp.Bench: side = 0.6f; edge = 0.3f; height = 0.49f; return true;
                case PlanProp.Sofa: side = 0.46f; edge = 0.43f; height = 0.54f; return true;
                case PlanProp.PicnicTable: side = 0.5f; edge = 0.89f; inset = 0.14f; height = 0.48f; both = true; return true;
                default: return false;
            }
        }

        /// <summary>서서 만지는 물건: 손을 얹을 높이, 뒤쪽에서도 쓰는지, 옆으로 비켜 설 거리.</summary>
        static bool Desk(PlanProp k, out float height, out bool both, out float side)
        {
            both = false; side = 0f; height = 0f;
            switch (k)
            {
                case PlanProp.Desk: height = 0.8f; both = true; return true;
                case PlanProp.Workbench: height = 0.91f; return true;
                case PlanProp.Table: height = 0.78f; both = true; return true;
                case PlanProp.SewingTable: height = 0.77f; return true;
                case PlanProp.Kitchen: height = 0.94f; side = 0.6f; return true;
                case PlanProp.CashDesk: height = 0.96f; both = true; side = 0.45f; return true;
                case PlanProp.Counter: height = 1.1f; both = true; side = 1.5f; return true;
                case PlanProp.OpTable: height = 0.95f; both = true; return true;
                case PlanProp.Generator: height = 1.3f; return true;
                case PlanProp.Machine: height = 1.5f; return true;
                default: return false;
            }
        }

        /// <summary>물건 기준 (lx, lz) 를 지도 좌표로 (유니티의 y 회전과 같은 방향).</summary>
        static void Turn(PlanItem i, float lx, float lz, out float x, out float z)
        {
            double a = i.Yaw * Math.PI / 180.0;
            float c = (float)Math.Cos(a), s = (float)Math.Sin(a);
            x = i.X + lx * c + lz * s;
            z = i.Z - lx * s + lz * c;
        }

        static float YawTo(float dx, float dz) => (float)(Math.Atan2(dx, dz) * 180.0 / Math.PI);

        /// <summary>설계도의 모든 자리. 벽이나 다른 물건에 막힌 자리와 물 위는 뺀다.</summary>
        public static List<LifeSpot> Of(MapPlan plan)
        {
            var l = new List<LifeSpot>();
            if (plan == null) return l;
            var fires = new List<PlanItem>();
            foreach (var i in plan.Items) if (i.Kind == PlanProp.Campfire) fires.Add(i);

            void Add(PlanItem i, LifeAct act, float lx, float lz, float atx, float atz, float yaw, float height, float reach, bool lit)
            {
                Turn(i, lx, lz, out float x, out float z);
                if (plan.Hits(x, z, Body)) return;
                Turn(i, atx, atz, out float ax, out float az);
                l.Add(new LifeSpot { Act = act, On = i.Kind, X = x, Z = z, AtX = ax, AtZ = az, Yaw = yaw, Height = height, Reach = reach, Lit = lit, Covered = Covered(plan, x, z) });
            }

            foreach (var i in plan.Items)
            {
                if (i.Kind == PlanProp.Campfire)
                {
                    // 꺼진 불에는 손을 쬐지 않는다. 켜진 불은 낮에도 불씨와 낮은 불꽃이 보인다 (World/LivingMap.cs)
                    if (!FireLit(i.X, i.Z)) continue;
                    // 둘러놓은 돌의 네 면마다 둘씩, 불을 마주 본다
                    for (int k = 0; k < 8; k++)
                    {
                        float off = k % 2 == 0 ? 0.5f : -0.5f, away = 0.7f + Stand + 0.05f;
                        float lx = k < 2 ? off : k < 4 ? away : k < 6 ? -off : -away, lz = k < 2 ? away : k < 4 ? -off : k < 6 ? -away : off;
                        Turn(i, lx, lz, out float x, out float z);
                        Add(i, LifeAct.Warm, lx, lz, lx, lz, YawTo(i.X - x, i.Z - z), 0.5f, 0.38f, true);
                    }
                    continue;
                }
                if (Seat(i.Kind, out float side, out float edge, out float inset, out float height, out bool both))
                {
                    bool lit = fires.Exists(f => FireLit(f.X, f.Z) && (f.X - i.X) * (f.X - i.X) + (f.Z - i.Z) * (f.Z - i.Z) < FireSide * FireSide);
                    for (int k = 0; k < (both ? 4 : 2); k++)
                    {
                        // 등받이는 +z 쪽이므로 -z 쪽을 보고 앉는다
                        float dz = k < 2 ? -1f : 1f, lx = k % 2 == 0 ? side : -side;
                        Add(i, LifeAct.Sit, lx, dz * (edge + Stand), lx, dz * (edge - inset), i.Yaw + (dz < 0f ? 180f : 0f), height, inset, lit);
                    }
                    continue;
                }
                if (Desk(i.Kind, out height, out both, out side))
                {
                    var (w, _, d) = PlanItem.SizeOf(i.Kind);
                    // 수술대처럼 긴 것은 긴 옆면에 선다
                    bool flank = d > w * 1.5f;
                    float half = (flank ? w : d) * 0.5f + Stand;
                    for (int k = 0; k < (both ? 2 : 1); k++)
                        for (int m = 0; m < (side > 0f ? 2 : 1); m++)
                        {
                            float n = k == 0 ? -half : half, t = m == 0 ? side : -side;
                            float yaw = i.Yaw + (flank ? (k == 0 ? 90f : -90f) : (k == 0 ? 0f : 180f));
                            Add(i, LifeAct.Work, flank ? n : t, flank ? t : n, flank ? n : t, flank ? t : n, yaw, height, Stand, false);
                        }
                }
            }
            return l;
        }

        /// <summary>벽 없이 지붕만 있는 것의 반지름 (없으면 0).</summary>
        static float Canopy(PlanProp k) => k == PlanProp.Gazebo ? 3.2f : k == PlanProp.FuelCanopy ? 3.2f : k == PlanProp.BigTop ? 8f : 0f;

        /// <summary>비를 맞지 않는 자리인지.</summary>
        public static bool Covered(MapPlan plan, float x, float z)
        {
            if (plan.Indoors(x, z, -0.3f)) return true;
            foreach (var c in Canopies(plan))
                if ((c.X - x) * (c.X - x) + (c.Z - z) * (c.Z - z) < Canopy(c.Kind) * Canopy(c.Kind)) return true;
            return false;
        }

        static MapPlan s_CanopyPlan;
        static int s_CanopySeen;
        static readonly List<PlanItem> s_Canopies = new List<PlanItem>();

        static List<PlanItem> Canopies(MapPlan plan)
        {
            if (s_CanopyPlan == plan && s_CanopySeen == plan.Items.Count) return s_Canopies;
            s_CanopyPlan = plan; s_CanopySeen = plan.Items.Count;
            s_Canopies.Clear();
            foreach (var i in plan.Items) if (Canopy(i.Kind) > 0f) s_Canopies.Add(i);
            return s_Canopies;
        }

        /// <summary>(x, z) 에서 range 안의 지붕 밑 빈자리 하나. 가까운 지붕부터 몇 군데 찔러 본다.</summary>
        public static bool Shelter(MapPlan plan, float x, float z, float range, Random rng, out float sx, out float sz)
        {
            sx = sz = 0f;
            PlanBuilding near = null;
            float best = range;
            foreach (var b in plan.Buildings)
            {
                float dx = Math.Max(0f, Math.Max(b.X0 - x, x - b.X1)), dz = Math.Max(0f, Math.Max(b.Z0 - z, z - b.Z1));
                float d = (float)Math.Sqrt(dx * dx + dz * dz);
                if (d < best) { best = d; near = b; }
            }
            foreach (var c in Canopies(plan))
            {
                float d = (float)Math.Sqrt((c.X - x) * (c.X - x) + (c.Z - z) * (c.Z - z)) - Canopy(c.Kind);
                if (d >= best) continue;
                for (int k = 0; k < 6; k++)
                {
                    double a = rng.NextDouble() * Math.PI * 2.0, r = (0.4 + 0.5 * rng.NextDouble()) * Canopy(c.Kind);
                    float px = c.X + (float)(Math.Cos(a) * r), pz = c.Z + (float)(Math.Sin(a) * r);
                    if (plan.Hits(px, pz, Body + 0.1f) || Away(x, z, px, pz) > range) continue;
                    sx = px; sz = pz; best = d; near = null;
                    break;
                }
            }
            if (near == null) return best < range;
            for (int k = 0; k < 16; k++)
            {
                // 들어온 쪽에 가까운 자리를 먼저 본다 (깊은 방까지 들어가지 않게)
                float px = Clamp(x, near.X0, near.X1) + ((float)rng.NextDouble() - 0.5f) * (4f + k), pz = Clamp(z, near.Z0, near.Z1) + ((float)rng.NextDouble() - 0.5f) * (4f + k);
                if (px < near.X0 + 0.7f || px > near.X1 - 0.7f || pz < near.Z0 + 0.7f || pz > near.Z1 - 0.7f) continue;
                if (plan.Hits(px, pz, Body + 0.1f) || Away(x, z, px, pz) > range) continue;
                sx = px; sz = pz;
                return true;
            }
            return false;
        }

        static float Away(float x, float z, float px, float pz) => (float)Math.Sqrt((px - x) * (px - x) + (pz - z) * (pz - z));
        static float Clamp(float v, float a, float b) => v < a ? a : v > b ? b : v;
    }
}
