using System;

namespace Dollcov.Core.Progress
{
    /// <summary>병원, 공장, 창고, 체육관, 강당, 터미널, 성당, 연구소의 가구 위에 얹는 것. 살림을 늘어놓는 자리(가운데와 앞쪽)는 비켜 둔다.</summary>
    public sealed partial class HallForms
    {
        static readonly Tint Leather = new Tint(0.44f, 0.3f, 0.2f), Green = new Tint(0.3f, 0.46f, 0.38f);

        void Bottle(float x, float y, float z, float s, Tint c) { C(x, y + 0.07f * s, z, 0.14f * s, 0.04f * s, 0.04f * s, c, 8); C(x, y + 0.155f * s, z, 0.03f * s, 0.022f * s, 0.022f * s, Paper, 6); C(x, y + 0.07f * s, z, 0.06f * s, 0.042f * s, 0.042f * s, Paper, 8); }
        void Papers(float x, float y, float z, int n, float yaw) { for (int k = 0; k < n; k++) B(x + k % 2 * 0.015f, y + 0.006f + k * 0.008f, z, 0.21f, 0.008f, 0.29f, Paper * (0.88f + k % 3 * 0.06f), 0f, yaw + k * 7f); for (int k = 0; k < 3; k++) B(x, y + 0.004f + n * 0.008f, z + (k - 1) * 0.07f, 0.13f, 0.003f, 0.012f, Dark * 2.4f, 0f, yaw + (n - 1) * 7f); }
        void Books(float x, float y, float z, int n, int v) { for (int k = 0; k < n; k++) { B(x, y + 0.022f + k * 0.044f, z, 0.26f - k % 2 * 0.03f, 0.04f, 0.19f, s_Dyes[(v + k) % 6], 0f, k * 9f - 9f); B(x, y + 0.022f + k * 0.044f, z - 0.004f, 0.235f - k % 2 * 0.03f, 0.028f, 0.192f, Paper, 0f, k * 9f - 9f); } }
        void Ball(float x, float y, float z, float r, Tint c) { S(x, y + r, z, r * 2f, r * 2f, r * 2f, c); C(x, y + r, z, 0.008f, r * 1.01f, r * 1.01f, c * 0.5f, 12); }
        /// <summary>둥근 초록 표가 붙은 약 상자.</summary>
        void Remedy(float x, float y, float z, float s, float yaw) { B(x, y + 0.11f * s, z, 0.36f * s, 0.22f * s, 0.24f * s, Paper * 0.95f, 0f, yaw); B(x, y + 0.11f * s, z, 0.365f * s, 0.05f * s, 0.245f * s, Green, 0f, yaw); }
        void Tools(float x, float y, float z, float s)
        {
            // 손잡이 달린 연장통과 옆에 놓인 스패너
            B(x, y + 0.08f * s, z, 0.42f * s, 0.16f * s, 0.2f * s, s_Dyes[0] * 0.9f); B(x, y + 0.25f * s, z, 0.34f * s, 0.025f * s, 0.03f * s, Steel); foreach (float q in new[] { -1f, 1f }) B(x + q * 0.17f * s, y + 0.2f * s, z, 0.025f * s, 0.11f * s, 0.03f * s, Steel);
        }
        void Wrench(float x, float y, float z, float yaw) { B(x, y + 0.01f, z, 0.24f, 0.018f, 0.03f, Steel, 0f, yaw); double a = yaw * Math.PI / 180.0; foreach (float q in new[] { -1f, 1f }) B(x + q * (float)Math.Cos(a) * 0.12f, y + 0.011f, z - q * (float)Math.Sin(a) * 0.12f, 0.055f, 0.02f, 0.06f, Steel * 0.9f, 0f, yaw + 20f); }
        void Case(float x, float y, float z, float s, Tint c) { B(x, y + 0.14f * s, z, 0.5f * s, 0.28f * s, 0.2f * s, c); foreach (float q in new[] { -1f, 1f }) B(x + q * 0.14f * s, y + 0.14f * s, z, 0.03f * s, 0.285f * s, 0.206f * s, c * 0.6f); B(x, y + 0.3f * s, z, 0.12f * s, 0.025f * s, 0.03f * s, Dark); }
        void Candle(float x, float y, float z, float h) { C(x, y + 0.01f, z, 0.02f, 0.06f, 0.05f, Brass * 0.8f, 8); C(x, y + 0.02f + h * 0.5f, z, h, 0.024f, 0.022f, Paper, 7); B(x, y + 0.03f + h, z, 0.006f, 0.025f, 0.006f, Dark); }

        bool Ware(PlanProp kind, HallTheme t, int turn, int v, float y, float w, float d)
        {
            bool tall = y > 1.5f, load = kind == PlanProp.Boxes || kind == PlanProp.PalletStack;
            if (load)
            {
                // 묶은 띠 둘과 꼬리표. 셋째 것은 덮개
                if (v == 2) { var c = t == HallTheme.Depot || t == HallTheme.Works ? Green * 0.85f : Cloth * 0.75f; B(0, y + 0.008f, 0, w * 0.94f, 0.016f, d * 0.94f, c); for (int q = -1; q < 2; q += 2) { B(0.03f, y - 0.12f, q * d * 0.485f, w * 0.9f, 0.26f, 0.016f, c * 0.85f, 0f, 0f, q * 2f); B(q * w * 0.485f, y - 0.1f, 0, 0.016f, 0.22f, d * 0.9f, c * 0.78f); } return true; }
                for (int q = -1; q < 2; q += 2) B(q * w * 0.2f, y + 0.005f, 0, 0.05f, 0.012f, d * 0.98f, Dark * 1.6f);
                Papers(-0.02f, y + 0.008f, d * 0.1f, 1 + v % 2, turn * 37f % 60f);
                return true;
            }
            if (tall)
            {
                float z = 0f, a = -w * 0.24f, b = w * 0.24f;
                switch (t)
                {
                    case HallTheme.Clinic: case HallTheme.Lab:
                        Remedy(a, y, z, 1f, 9f); if (v == 1) Remedy(a + 0.03f, y + 0.22f, z, 0.7f, -14f);
                        for (int k = 0; k < (w > 1f ? 4 : 2); k++) Bottle(b - 0.14f + k * 0.11f, y, k % 2 * 0.09f - 0.04f, 1f + k % 3 * 0.25f, k % 2 == 0 ? new Tint(0.42f, 0.28f, 0.16f) : s_Glaze[0]);
                        return true;
                    case HallTheme.Works: case HallTheme.Depot:
                        Tools(a, y, z, 1f); if (w > 1f) { if (v == 1) Gear(b, y + 0.17f, 0f, 0.18f, 0.06f, Steel * 0.8f); else for (int k = 0; k < 3; k++) { C(b + (k - 1) * 0.17f, y + 0.09f, k % 2 * 0.1f - 0.05f, 0.18f, 0.07f, 0.07f, s_Dyes[(turn + k) % 6] * 0.9f, 10); } }
                        return true;
                    case HallTheme.Gym:
                        Ball(a, y, z, 0.12f, new Tint(0.56f, 0.34f, 0.2f)); if (w > 1f) { Ball(b, y, z, 0.105f, Paper); Ball(b - 0.26f, y, 0.03f, 0.11f, s_Dyes[1]); }
                        return true;
                    case HallTheme.School:
                        Books(a, y, z, 3 + v, turn); if (w > 1f) { C(b, y + 0.02f, 0, 0.04f, 0.09f, 0.07f, Oak, 10); C(b, y + 0.09f, 0, 0.12f, 0.015f, 0.015f, Brass, 6); S(b, y + 0.27f, 0, 0.27f, 0.27f, 0.27f, s_Glaze[0]); S(b + 0.03f, y + 0.3f, -0.03f, 0.22f, 0.16f, 0.22f, s_Glaze[3]); }
                        return true;
                    case HallTheme.Station:
                        Case(a, y, z, w > 1f ? 1f : 0.7f, Leather); if (w > 1f) Case(b, y, z, v == 1 ? 0.85f : 1.05f, s_Dyes[(turn + 1) % 6] * 0.8f);
                        return true;
                    default:
                        Books(a, y, z, 2 + v, turn + 2); if (w > 1f) for (int k = 0; k < 3; k++) Candle(b + (k - 1) * 0.15f, y, 0f, 0.12f + (k + v) % 3 * 0.06f);
                        return true;
                }
            }
            // 낮은 것: 긴 의자는 가운데, 상판은 뒤쪽 귀퉁이. 살림을 놓는 점들을 비킨 자리다
            bool seat = kind == PlanProp.Bench;
            float px = seat ? -0.1f : kind == PlanProp.Workbench ? w * 0.42f : kind == PlanProp.CashDesk ? -w * 0.32f : -w * 0.36f, pz = seat ? 0f : kind == PlanProp.Table ? d * 0.3f : -d * 0.24f;
            if (kind == PlanProp.Workbench) { px = 0.94f; }
            switch (t)
            {
                case HallTheme.Clinic: case HallTheme.Lab: if (v == 1) Papers(px, y, pz, 3, 12f); else { Bottle(px - 0.05f, y, pz, 1f, new Tint(0.42f, 0.28f, 0.16f)); Bottle(px + 0.06f, y, pz + 0.04f, 0.8f, s_Glaze[0]); } return true;
                case HallTheme.Works: case HallTheme.Depot: if (v == 1) Wrench(px, y, pz, 70f); else Papers(px, y, pz, 2, -8f); return true;
                case HallTheme.Gym: if (v == 3 && seat) return false; if (v == 0 && seat) Ball(px, y, pz, 0.11f, new Tint(0.56f, 0.34f, 0.2f)); else { for (int k = 0; k < 2; k++) B(px, y + 0.02f + k * 0.035f, pz, 0.24f - k * 0.02f, 0.035f, 0.19f, k == 0 ? s_Dyes[(turn + 1) % 6] : Paper, 0f, 6f + k * 8f); } return true;
                case HallTheme.School: if (v % 2 == 0) Papers(px, y, pz, 1 + v, 14f); else Books(px, y, pz, 2, turn); return true;
                case HallTheme.Station: if (seat && v == 1) Case(px, y, 0f, 0.8f, Leather); else Papers(px, y, pz, 2, 20f); return true;
                default: if (v == 1 && !seat) Candle(px, y, pz, 0.14f); else Books(px, y, pz, 1 + v % 2, turn); return true;
            }
        }
    }
}
