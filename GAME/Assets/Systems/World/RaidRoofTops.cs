using Dollcov.Core.Progress;
using UnityEngine;

namespace Dollcov.Game
{
    /// <summary>
    /// 평지붕의 갈래(<see cref="RoofTop"/>)를 지붕에 입힌다: 빛깔과 겉면을 고르고, 조각은 모두 지붕 그물(<see cref="OpenShell"/>)에 담는다.
    /// 그래서 그리는 횟수와 재질이 늘지 않고, 지붕이 숨거나 비치거나 먼 모습으로 바뀔 때 함께 바뀐다.
    /// </summary>
    public partial class RaidWorld
    {
        /// <summary>지붕을 만들기 바로 전에 부른다.</summary>
        void TopRoof(PlanBuilding b, Vector3 center, ref HouseLook look)
        {
            if (!look.Roof.Metal || !Surfaces.Available) return;
            var old = look.Roof;
            var top = new RoofTop(b, LayoutAt(center), Snowy);
            look.Roof = new RoofStyle { Metal = true, Top = top, Surf = top.Masonry ? Surf.Concrete : Surf.Metal, Color = old.Color, Eave = old.Eave, Edge = old.Edge };
            if (top.Cover == RoofCover.Glass) return;
            look.Roof.Color = new Color(top.Tone.R, top.Tone.G, top.Tone.B);
            if (top.Masonry) look.Roof.Edge = Color.Lerp(old.Edge, look.Roof.Color, 0.3f);
        }

        /// <summary>조각을 늘어놓고 담는다. 작은 집의 잔조각은 굽기 바로 전에 담아 먼 모습에서 빠지게 한다.</summary>
        void LayTop(RoofTop top, PlanBuilding b, float w, float d)
        {
            var taken = new System.Collections.Generic.List<(float, float, float, float)>();
            foreach (var v in m_RoofVents) taken.Add((v.x, v.z, 0.95f, 0.95f));
            // 너른 지붕의 나들문과 난간 화단 (DressRoof)
            if (!Works(b.Look) && w > 26f && d > 22f) taken.Add((w * 0.5f - 3.4f, d * 0.5f - 2.9f, 1.9f, 2.1f));
            if (b.Look == PlanLook.Hotel || b.Look == PlanLook.Glass || b.Look == PlanLook.Shop) taken.Add((0f, -d * 0.5f + 0.65f, w * 0.5f, 0.5f));
            top.Lay(taken);
            var m = m_ShellMesh;
            if (m_House == null) { PourTop(m, top, false); PourTop(m, top, true); return; }
            PourTop(m, top, false);
            m_HouseFine += () => PourTop(m, top, true);
        }

        static void PourTop(SurfMesh m, RoofTop top, bool fine)
        {
            const float Top = 0.15f;
            Color Of(Tint t) => new Color(t.R, t.G, t.B);
            int seed = 0;
            foreach (var p in top.Pieces)
            {
                seed++;
                if (p.Fine != fine) continue;
                var at = new Vector3(p.X, Top + p.Y, p.Z); var c = Of(p.Tone);
                var q = Quaternion.Euler(0f, p.Yaw, 0f);
                switch (p.Shape)
                {
                    case RoofShape.Sheet: case RoofShape.Fade:
                        Vector3 x = q * new Vector3(p.W * 0.5f, 0f, 0f), z = q * new Vector3(0f, 0f, p.D * 0.5f); var far = p.Shape == RoofShape.Fade ? Of(p.Tone2) : c;
                        m.Blend(at - x - z, at - x + z, at + x + z, at + x - z, Vector3.up, c, far, far, c, p.Tex);
                        break;
                    case RoofShape.Blot: m.Patch(at, p.W, p.D, p.Yaw, p.Sides, 0.2f, c, p.Tex, seed); break;
                    case RoofShape.Box: m.Box(at, new Vector3(p.W, p.H, p.D), q, c, p.Tex); break;
                    case RoofShape.Tube: m.Cyl(at, q, p.H, p.W, p.D, p.Sides, c, p.Tex); break;
                    case RoofShape.Pipe: m.Cyl(at, Quaternion.Euler(0f, 0f, 90f), p.W, p.D, p.D, p.Sides, c, p.Tex); break;
                    case RoofShape.Drift: m.Blob(at, new Vector3(p.W, p.H, p.D), q, c, 0.2f, seed, 0.12f, false, null, 4, 7); break;
                    case RoofShape.Swept: Sweep(m, at, q, p.W, p.D, c, seed); break;
                }
            }
        }

        /// <summary>바람이 눈을 쓸어 지붕이 드러난 자리. 법선을 눕혀 셰이더의 눈이 덮지 않게 하고 가장자리는 눈빛으로 번진다.</summary>
        static void Sweep(SurfMesh m, Vector3 c, Quaternion q, float rx, float rz, Color roof, int seed)
        {
            var lean = (Vector3.up * 0.3f - q * Vector3.forward).normalized;
            Color mid = Color.Lerp(roof, s_Snow, 0.3f), rim = Color.Lerp(roof, s_Snow, 0.88f); mid.a = 0.5f; rim.a = 0.1f;
            Vector3 At(int i, float k) { float a = i % 9 * 0.698f, j = 0.72f + ((i % 9) * 7 + seed * 5) % 11 * 0.05f; return c + q * new Vector3(Mathf.Cos(a) * rx * j * k, 0f, Mathf.Sin(a) * rz * j * k); }
            for (int i = 0; i < 9; i++)
            {
                Vector3 a = At(i, 0.55f), b = At(i + 1, 0.55f), o = At(i, 1f), p = At(i + 1, 1f);
                m.Shade(c, b, a, lean, mid, mid, mid); m.Shade(a, p, o, lean, mid, rim, rim); m.Shade(a, b, p, lean, mid, mid, rim);
            }
        }
    }
}
