using Dollcov.Core.Items;
using UnityEngine;

namespace Dollcov.Game
{
    /// <summary>1인칭 정조준 화면: 배율 조준경의 둥근 시야와 조준선, 레드닷·홀로그램의 빛 표시.</summary>
    public partial class RaidHud
    {
        static Texture2D s_ScopeMask, s_Dot, s_HoloRing;

        static Texture2D RoundTex(int n, System.Func<float, float> alpha, Color c)
        {
            var t = new Texture2D(n, n, TextureFormat.RGBA32, false) { hideFlags = HideFlags.HideAndDontSave, filterMode = FilterMode.Bilinear, wrapMode = TextureWrapMode.Clamp };
            var px = new Color[n * n];
            for (int y = 0; y < n; y++)
                for (int x = 0; x < n; x++)
                {
                    float dx = (x + 0.5f) / n * 2f - 1f, dy = (y + 0.5f) / n * 2f - 1f;
                    px[y * n + x] = new Color(c.r, c.g, c.b, Mathf.Clamp01(alpha(Mathf.Sqrt(dx * dx + dy * dy))));
                }
            t.SetPixels(px);
            t.Apply(false, true);
            return t;
        }

        /// <summary>배율 조준경: 둥근 시야 밖을 검게 덮는다. 다른 화면 정보보다 먼저 그려 정보는 위에 보이게 한다.</summary>
        void DrawScope(float W, float H)
        {
            var cam = Player.Cam;
            if (cam == null || Player.IsDead) return;
            float a = Mathf.Clamp01(cam.ScopeBlend * 2f);
            if (a <= 0f) return;
            // 가운데는 맑고 가장자리에서 부드럽게 어두워진다
            if (s_ScopeMask == null) s_ScopeMask = RoundTex(512, r => Mathf.SmoothStep(0f, 1f, (r - 0.9f) / 0.08f) + 0.35f * Mathf.Clamp01((r - 0.7f) / 0.25f), Color.black);
            float size = Mathf.Min(W, H) * 0.96f;
            var rc = new Rect((W - size) * 0.5f, (H - size) * 0.5f, size, size);
            var black = new Color(0f, 0f, 0f, a);
            UiStyle.Fill(new Rect(0, 0, W, rc.y), black);
            UiStyle.Fill(new Rect(0, rc.yMax, W, H - rc.yMax), black);
            UiStyle.Fill(new Rect(0, rc.y, rc.x, size), black);
            UiStyle.Fill(new Rect(rc.xMax, rc.y, W - rc.xMax, size), black);
            var saved = GUI.color;
            GUI.color = new Color(1f, 1f, 1f, a);
            GUI.DrawTexture(rc, s_ScopeMask);
            GUI.color = saved;
        }

        /// <summary>1인칭 조준 표시. gap 은 지금 탄이 퍼지는 넓이.</summary>
        void DrawReticle(Vector2 m, float gap)
        {
            var gun = Player.CurrentGun;
            if (gun == null) return;
            if (gun.IsReloading) return;
            if (Player.UnderActive)
            {
                // 하부 무기에는 따로 된 조준기가 없으므로 퍼지는 넓이를 그대로 보인다
                SpreadTicks(m, gap, 0.8f);
                return;
            }
            if (Player.Cam.ScopeBlend > 0.5f) { ScopeLines(m, gun.Stats.Zoom); return; }
            if (gun.Stats.Zoom > 1f) return; // 아직 조준경에 눈이 닿지 않았다
            var st = gun.Item.GetAttachment(AttachmentSlot.Optic)?.Def.Attachment;
            var saved = GUI.color;
            if (st != null && st.Kind == AttachmentKind.RedDot)
            {
                Dot(m, 17f, new Color(1f, 0.12f, 0.08f, 1f));
            }
            else if (st != null && st.Kind == AttachmentKind.Holo)
            {
                if (s_HoloRing == null) s_HoloRing = RoundTex(128, r => 1.4f - Mathf.Abs(r - 0.86f) * 22f, Color.white);
                GUI.color = new Color(1f, 0.16f, 0.1f, 0.95f);
                GUI.DrawTexture(new Rect(m.x - 34, m.y - 34, 68, 68), s_HoloRing);
                GUI.color = saved;
                var c = new Color(1f, 0.16f, 0.1f, 0.95f);
                UiStyle.Fill(new Rect(m.x - 1, m.y - 38, 2, 10), c);
                UiStyle.Fill(new Rect(m.x - 1, m.y + 28, 2, 10), c);
                UiStyle.Fill(new Rect(m.x - 38, m.y - 1, 10, 2), c);
                UiStyle.Fill(new Rect(m.x + 28, m.y - 1, 10, 2), c);
                Dot(m, 10f, new Color(1f, 0.16f, 0.1f, 1f));
            }
            // 움직이거나 연사해서 크게 퍼질 때만 옅게 알려 준다
            if (gap > 16f) SpreadTicks(m, gap, Mathf.Clamp01((gap - 16f) / 14f) * 0.45f);
            GUI.color = saved;
        }

        static void Dot(Vector2 m, float size, Color c)
        {
            if (s_Dot == null) s_Dot = RoundTex(32, r => r < 0.45f ? 1f : (1f - r) * 0.9f, Color.white);
            var saved = GUI.color;
            GUI.color = c;
            GUI.DrawTexture(new Rect(m.x - size * 0.5f, m.y - size * 0.5f, size, size), s_Dot);
            GUI.color = saved;
        }

        static void SpreadTicks(Vector2 m, float gap, float alpha)
        {
            var c = new Color(1f, 1f, 1f, alpha);
            var sh = new Color(0f, 0f, 0f, 0.4f * alpha);
            Tick(new Rect(m.x - 1, m.y - gap - 8, 2, 8), c, sh);
            Tick(new Rect(m.x - 1, m.y + gap, 2, 8), c, sh);
            Tick(new Rect(m.x - gap - 8, m.y - 1, 8, 2), c, sh);
            Tick(new Rect(m.x + gap, m.y - 1, 8, 2), c, sh);
        }

        /// <summary>배율마다 다른 조준선. 2배: 둥근 점과 짧은 선, 4배: 갈매기표와 눈금, 8배·16배: 가는 십자와 눈금.</summary>
        static void ScopeLines(Vector2 m, float zoom)
        {
            float R = Mathf.Min(UiStyle.Width, UiStyle.Height) * 0.48f * 0.9f;
            var ink = new Color(0f, 0f, 0f, 0.92f);
            var red = new Color(1f, 0.15f, 0.1f, 1f);
            if (zoom < 3f)
            {
                UiStyle.Fill(new Rect(m.x - R, m.y - 1.5f, R - 60f, 3), ink);
                UiStyle.Fill(new Rect(m.x + 60f, m.y - 1.5f, R - 60f, 3), ink);
                UiStyle.Fill(new Rect(m.x - 1.5f, m.y + 60f, 3, R - 60f), ink);
                Dot(m, 14f, red);
                return;
            }
            if (zoom < 6f)
            {
                UiStyle.Fill(new Rect(m.x - R, m.y - 1f, R - 46f, 2), ink);
                UiStyle.Fill(new Rect(m.x + 46f, m.y - 1f, R - 46f, 2), ink);
                UiStyle.Fill(new Rect(m.x - 1f, m.y + 26f, 2, R - 26f), ink);
                for (int i = 0; i < 16; i++) // 갈매기표: 끝이 조준점
                {
                    UiStyle.Fill(new Rect(m.x - i - 1.5f, m.y + i, 3, 3), red);
                    UiStyle.Fill(new Rect(m.x + i - 1.5f, m.y + i, 3, 3), red);
                }
                for (int i = 1; i <= 4; i++)
                {
                    float w = 34f - i * 5f;
                    UiStyle.Fill(new Rect(m.x - w * 0.5f, m.y + 26f + i * 40f, w, 2), ink);
                }
                return;
            }
            // 8배·16배: 바깥은 굵고 가운데는 가는 십자. 가운데 점은 붉다
            bool far = zoom >= 12f;
            float thin = far ? 1f : 1.5f, inner = R * 0.55f, hole = far ? 5f : 8f, step = far ? 26f : 38f;
            for (int s = -1; s <= 1; s += 2)
            {
                float x0 = s < 0 ? m.x - inner : m.x + hole, y0 = s < 0 ? m.y - inner : m.y + hole;
                UiStyle.Fill(new Rect(x0, m.y - thin * 0.5f, inner - hole, thin), ink);
                UiStyle.Fill(new Rect(m.x - thin * 0.5f, y0, thin, inner - hole), ink);
                float x1 = s < 0 ? m.x - R : m.x + inner, y1 = s < 0 ? m.y - R : m.y + inner;
                UiStyle.Fill(new Rect(x1, m.y - 2.5f, R - inner, 5), ink);
                UiStyle.Fill(new Rect(m.x - 2.5f, y1, 5, R - inner), ink);
                for (float d = step; d < inner; d += step)
                {
                    UiStyle.Fill(new Rect(m.x + s * d - thin * 0.5f, m.y - 5f, thin, 10f), ink);
                    UiStyle.Fill(new Rect(m.x - 5f, m.y + s * d - thin * 0.5f, 10f, thin), ink);
                }
            }
            Dot(m, far ? 5f : 6f, red);
        }
    }
}
