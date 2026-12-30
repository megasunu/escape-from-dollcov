using System.Collections.Generic;
using Dollcov.Core.Progress;
using UnityEngine;
using UnityEngine.Rendering;

namespace Dollcov.Game
{
    /// <summary>
    /// 은신처 화면·시작 화면 뒤의 방: 나무 마루, 판자 벽널과 줄무늬 벽지, 벽돌 옆벽, 들보 천장,
    /// 판자로 막은 창, 선반, 총 진열대와 작업대, 상자 더미, 침대, 안락의자, 깔개, 등과 꼬마전구.
    /// 모든 모양은 겉면 종류별 그물(<see cref="PropKit"/>)로 합쳐 그리고, 빛나는 부분(창 너머·등갓·전구)은
    /// 빛을 받지 않는 그물 하나, 빛무리·빛 웅덩이는 <c>Dollcov/Glow</c> 그물 하나로 그린다.
    /// 진짜 조명은 바닥 등 하나(화질 높음이면 작업대 등 하나 더). 그림자는 화질 단계를 따른다.
    /// 벽·바닥·창·빛은 거처 등급을, 가구는 놓아 둔 것을 따른다. 무엇을 어디에 보일지는 <see cref="HideoutBackdrop"/> 가 고르고
    /// 놓은 가구를 그리고 다시 짓는 부분은 HideoutRoom.Dress.cs 에 있다.
    /// </summary>
    /// <remarks>
    /// 카메라는 (0.15, 1.25, 3.4) 에서 -z 쪽을 본다 (화면 오른쪽이 -x). 인형은 원점에 선다.
    /// 은신처 탭의 두 판 사이로는 인형 뒤 벽(x -1.1~1.2)만 보이므로 그곳은 차분하게 두고,
    /// 시작 화면에서 보이는 오른쪽(-x)에 창·선반·등·의자를 모았다. 왼쪽(+x)은 판에 가려 대부분 어둡게 비친다.
    /// </remarks>
    public partial class HideoutRoom : MonoBehaviour
    {
        // 방 크기
        const float XR = HideoutBackdrop.Right;   // 화면 오른쪽 벽
        const float XL = HideoutBackdrop.Left;    // 화면 왼쪽 벽
        const float ZB = HideoutBackdrop.Back;    // 뒷벽 안쪽 면
        const float ZF = HideoutBackdrop.Front;   // 옆벽 앞 끝 (그 앞은 카메라 뒤)
        const float CH = HideoutBackdrop.Ceiling; // 천장 높이
        const float Rail = 1.0f;  // 벽널 높이

        // 창 (뒷벽, 화면 오른쪽)
        const float WinX = -1.6f, WinW = 1.0f, WinY0 = 1.15f, WinY1 = 2.1f;

        static readonly Color WoodDark = new Color(0.26f, 0.17f, 0.12f);
        static readonly Color WoodMid = new Color(0.42f, 0.28f, 0.19f);
        static readonly Color WoodPale = new Color(0.62f, 0.47f, 0.32f);
        static readonly Color Ceiling = new Color(0.32f, 0.29f, 0.27f);
        static readonly Color Gun = new Color(0.14f, 0.14f, 0.15f);
        static readonly Color GunWood = new Color(0.36f, 0.22f, 0.13f);
        static readonly Color Olive = new Color(0.3f, 0.34f, 0.22f);

        int m_Gfx = -1;

        // 짓는 중인 방의 도구
        PropKit k;
        SurfMesh m_Glow;            // 빛을 받지 않는 빛나는 부분
        GlowMesh m_Halo, m_Pool;    // 빛무리·빛 웅덩이
        System.Random m_Rng;

        float R(float a, float b) => a + (float)m_Rng.NextDouble() * (b - a);
        Color Vary(Color c, float v) { float f = 1f + R(-v, v); return new Color(c.r * f, c.g * f, c.b * f, 1f); }

        // ── 껍데기: 바닥·벽·천장 ─────────────────

        void Shell()
        {
            float w = XL - XR, cx = (XL + XR) * 0.5f, d = ZF - ZB, cz = (ZF + ZB) * 0.5f;
            Color wall = Mats.Hex(m_S.Wall), lower = Mats.Hex(m_S.LowerWall), trim = Mats.Hex(m_S.Trim), side = Mats.Hex(m_S.SideWall);
            Floor(w, cx, d, cz);

            // 뒷벽: 아래쪽(판자 벽널이나 칠) + 위쪽 벽지 (창 자리를 비운다)
            float wz = ZB - 0.06f;
            k.Box(new Vector3(cx, Rail * 0.5f, wz), new Vector3(w, Rail, 0.12f), Quaternion.identity, lower, m_S.Panels ? Surf.Wood : Surf.Plaster);
            if (m_S.Panels)
                // 벽널 세로 띠 (판자 이음)
                for (float x = XR + 0.3f; x < XL - 0.1f; x += 0.3f)
                    k.Box(new Vector3(x, Rail * 0.5f, ZB + 0.005f), new Vector3(0.025f, Rail - 0.1f, 0.01f), Quaternion.identity, trim, Surf.Wood, 0.3f);
            float wl = WinX - WinW * 0.5f, wr = WinX + WinW * 0.5f;
            PaperWall(XR, wl, Rail, CH, wall);
            PaperWall(wr, XL, Rail, CH, wall);
            PaperWall(wl, wr, Rail, WinY0, wall);
            PaperWall(wl, wr, WinY1, CH, wall);
            // 걸레받이, 벽 가운데 띠, 천장 밑 띠
            k.Box(new Vector3(cx, 0.07f, ZB + 0.02f), new Vector3(w, 0.14f, 0.04f), Quaternion.identity, trim, Surf.Wood, 0.4f);
            if (m_S.Panels) k.Box(new Vector3(cx, Rail + 0.02f, ZB + 0.025f), new Vector3(w, 0.06f, 0.05f), Quaternion.identity, trim, Surf.Wood, 0.4f);
            else if (!m_S.Damaged) k.Box(new Vector3(cx, Rail, ZB + 0.002f), new Vector3(w, 0.035f, 0.004f), Quaternion.identity, trim, Surf.Plaster, 0.4f);
            k.Box(new Vector3(cx, CH - 0.05f, ZB + 0.04f), new Vector3(w, 0.1f, 0.08f), Quaternion.identity, trim, Surf.Wood, 0.4f);
            if (m_S.Damaged) Scars();
            if (m_S.Gilded) Gilding(w, cx);

            // 옆벽: 벽돌, 또는 뒷벽과 같은 칠과 벽널 (아래 걸레받이)
            foreach (float x in new[] { XR - 0.06f, XL + 0.06f })
            {
                k.Box(new Vector3(x, CH * 0.5f, cz), new Vector3(0.12f, CH, d), Quaternion.identity, side, m_S.PaintedSides ? Surf.Plaster : Surf.Brick);
                float inner = x < 0 ? XR + 0.02f : XL - 0.02f;
                if (m_S.PaintedSides)
                {
                    k.Box(new Vector3(x < 0 ? XR + 0.005f : XL - 0.005f, Rail * 0.5f, cz), new Vector3(0.01f, Rail, d), Quaternion.identity, lower, Surf.Wood);
                    k.Box(new Vector3(inner, Rail + 0.02f, cz), new Vector3(0.04f, 0.06f, d), Quaternion.identity, trim, Surf.Wood, 0.4f);
                }
                k.Box(new Vector3(inner, 0.07f, cz), new Vector3(0.04f, 0.14f, d), Quaternion.identity, trim, Surf.Wood, 0.4f);
            }

            // 천장과 들보: 그림자를 드리우지 않는다 (앞에서 들어오는 빛을 막지 않게)
            k.Shadow = false;
            k.Box(new Vector3(cx, CH + 0.05f, cz), new Vector3(w, 0.1f, d), Quaternion.identity, Ceiling, Surf.Plaster);
            for (float z = ZB + 0.5f; z < ZF; z += 1.3f)
                k.Box(new Vector3(cx, CH - 0.08f, z), new Vector3(w, 0.16f, 0.18f), Quaternion.identity, trim, Surf.Wood);
            k.Shadow = true;
        }

        /// <summary>바닥: 금 간 시멘트, 나무 마루, 높은 등급은 가장자리에 띠를 두른 마루.</summary>
        void Floor(float w, float cx, float d, float cz)
        {
            var c = Mats.Hex(m_S.Floor);
            k.Box(new Vector3(cx, -0.05f, cz + 1f), new Vector3(w, 0.1f, d + 2f), Quaternion.identity, c, m_S.BareFloor ? Surf.Concrete : Surf.Wood);
            k.Shadow = false;
            if (m_S.BareFloor)
            {
                // 금: 짧은 조각을 꺾어 잇는다
                foreach (var a in new[] { new Vector3(-2.3f, 0, 0.9f), new Vector3(0.7f, 0, -1.7f), new Vector3(1.2f, 0, 1.1f) })
                {
                    var p = a;
                    float yaw = R(0f, 360f);
                    for (int i = 0; i < 6; i++)
                    {
                        yaw += R(-45f, 45f);
                        float len = R(0.12f, 0.26f);
                        var q = Quaternion.Euler(0, yaw, 0);
                        var mid = p + q * new Vector3(len * 0.5f, 0.002f, 0);
                        if (mid.x > XR + 0.15f && mid.x < XL - 0.15f && mid.z > ZB + 0.15f)
                            k.Box(mid, new Vector3(len, 0.004f, 0.012f), q, c * 0.55f, Surf.Concrete, 0.3f);
                        p += q * new Vector3(len, 0, 0);
                    }
                }
            }
            else if (m_S.PaintedSides)
            {
                // 벽을 따라 두른 짙은 띠 (거점은 안쪽에 금빛 가는 띠)
                void Border(float inset, float bw, Color col)
                {
                    k.Box(new Vector3(cx, 0.002f, ZB + inset), new Vector3(w - inset * 2f + bw, 0.004f, bw), Quaternion.identity, col, Surf.Wood, 0.6f);
                    foreach (float x in new[] { XR + inset, XL - inset })
                        k.Box(new Vector3(x, 0.002f, cz), new Vector3(bw, 0.004f, d - inset * 2f - bw), Quaternion.identity, col, Surf.Wood, 0.6f);
                }
                Border(0.3f, 0.09f, Mats.Hex(m_S.Trim));
                if (m_S.Gilded) Border(0.42f, 0.025f, Mats.Hex(m_S.RugTrim) * 0.75f);
            }
            k.Shadow = true;
        }

        /// <summary>벗겨진 회벽: 드러난 벽돌과 물 얼룩. 인형 바로 뒤는 차분하게 둔다.</summary>
        void Scars()
        {
            var brick = Mats.Hex(m_S.SideWall);
            foreach (var p in new[] { new Vector3(-0.85f, 0.5f, 0.42f), new Vector3(1.1f, 1.5f, 0.36f), new Vector3(2.75f, 0.7f, 0.6f), new Vector3(-2.55f, 2.35f, 0.5f) })
                for (int i = 0; i < 4; i++)
                    k.Box(new Vector3(Mathf.Clamp(p.x + R(-0.4f, 0.4f) * p.z, XR + p.z * 0.4f, XL - p.z * 0.4f), p.y + R(-0.35f, 0.35f) * p.z, ZB + 0.002f + i * 0.0006f),
                        new Vector3(p.z * R(0.4f, 0.75f), p.z * R(0.25f, 0.5f), 0.004f), Quaternion.identity, brick, Surf.Brick);
            var stain = Mats.Hex(m_S.Wall) * 0.93f;
            foreach (float x in new[] { -0.6f, 1.25f, 2.3f })
                k.Box(new Vector3(x, CH - 0.35f, ZB + 0.001f), new Vector3(R(0.12f, 0.3f), 0.5f, 0.002f), Quaternion.identity, stain, Surf.Plaster);
        }

        /// <summary>거점: 벽 가운데와 위의 가는 금빛 띠, 벽널 네모 테두리.</summary>
        void Gilding(float w, float cx)
        {
            var gold = Mats.Hex(m_S.RugTrim) * 0.8f;
            var ridge = Mats.Hex(m_S.LowerWall) * 1.25f;
            foreach (float y in new[] { Rail + 0.055f, CH - 0.11f })
                k.Box(new Vector3(cx, y, ZB + 0.05f), new Vector3(w, 0.012f, 0.012f), Quaternion.identity, gold, Surf.Plaster, 0f);
            for (float x = XR + 0.3f; x < XL - 0.5f; x += 0.6f)
            {
                foreach (float y in new[] { 0.25f, 0.85f })
                    k.Box(new Vector3(x + 0.3f, y, ZB + 0.012f), new Vector3(0.44f, 0.025f, 0.02f), Quaternion.identity, ridge, Surf.Wood, 0.3f);
                foreach (float sx in new[] { 0.09f, 0.51f })
                    k.Box(new Vector3(x + sx, 0.55f, ZB + 0.012f), new Vector3(0.025f, 0.6f, 0.02f), Quaternion.identity, ridge, Surf.Wood, 0.3f);
            }
        }

        /// <summary>벽지 한 조각 (x0~x1, y0~y1): 바탕과 옅은 세로 줄.</summary>
        void PaperWall(float x0, float x1, float y0, float y1, Color wall)
        {
            if (x1 - x0 < 0.01f || y1 - y0 < 0.01f) return;
            k.Box(new Vector3((x0 + x1) * 0.5f, (y0 + y1) * 0.5f, ZB - 0.06f), new Vector3(x1 - x0, y1 - y0, 0.12f), Quaternion.identity, wall, Surf.Plaster);
            if (m_S.WallStripe == m_S.Wall) return;
            var stripe = Mats.Hex(m_S.WallStripe);
            for (float x = Mathf.Ceil((x0 - XR) / 0.32f) * 0.32f + XR + 0.08f; x < x1 - 0.04f; x += 0.32f)
                k.Box(new Vector3(x, (y0 + y1) * 0.5f, ZB + 0.002f), new Vector3(0.07f, y1 - y0, 0.004f), Quaternion.identity, stripe, Surf.Plaster, 0.6f);
        }

        // ── 창: 저녁 창. 낮은 등급은 판자로 막고 높을수록 트인다 ─────────────

        void Window()
        {
            float cy = (WinY0 + WinY1) * 0.5f, h = WinY1 - WinY0;
            var frame = new Color(0.72f, 0.68f, 0.6f);
            // 창틀 (벽 두께를 덮는다)
            k.Box(new Vector3(WinX, WinY1 + 0.04f, ZB + 0.01f), new Vector3(WinW + 0.16f, 0.08f, 0.06f), Quaternion.identity, frame, Surf.Wood, 0.3f);
            k.Box(new Vector3(WinX, WinY0 - 0.03f, ZB + 0.05f), new Vector3(WinW + 0.22f, 0.06f, 0.14f), Quaternion.identity, frame, Surf.Wood, 0.3f);
            k.Box(new Vector3(WinX - WinW * 0.5f - 0.04f, cy, ZB + 0.01f), new Vector3(0.08f, h + 0.08f, 0.06f), Quaternion.identity, frame, Surf.Wood, 0.3f);
            k.Box(new Vector3(WinX + WinW * 0.5f + 0.04f, cy, ZB + 0.01f), new Vector3(0.08f, h + 0.08f, 0.06f), Quaternion.identity, frame, Surf.Wood, 0.3f);
            // 벽 두께 안쪽 면 (창 둘레 네 면)
            var reveal = new Color(0.36f, 0.32f, 0.3f);
            k.Box(new Vector3(WinX, WinY1 + 0.005f, ZB - 0.06f), new Vector3(WinW, 0.01f, 0.12f), Quaternion.identity, reveal, Surf.Plaster, 0.3f);
            k.Box(new Vector3(WinX, WinY0 - 0.005f, ZB - 0.06f), new Vector3(WinW, 0.01f, 0.12f), Quaternion.identity, reveal, Surf.Plaster, 0.3f);
            k.Box(new Vector3(WinX - WinW * 0.5f - 0.005f, cy, ZB - 0.06f), new Vector3(0.01f, h, 0.12f), Quaternion.identity, reveal, Surf.Plaster, 0.3f);
            k.Box(new Vector3(WinX + WinW * 0.5f + 0.005f, cy, ZB - 0.06f), new Vector3(0.01f, h, 0.12f), Quaternion.identity, reveal, Surf.Plaster, 0.3f);
            // 창살 (십자)
            k.Box(new Vector3(WinX, cy, ZB - 0.08f), new Vector3(0.04f, h, 0.03f), Quaternion.identity, frame, Surf.Wood, 0.2f);
            k.Box(new Vector3(WinX, cy + 0.05f, ZB - 0.08f), new Vector3(WinW, 0.04f, 0.03f), Quaternion.identity, frame, Surf.Wood, 0.2f);
            // 막아 둔 판자 (자리 높이, 기울기)와 못 머리
            Vector2[] boards = { new Vector2(-0.22f, 11f), new Vector2(0.2f, -8f), new Vector2(0.4f, 4f), new Vector2(-0.02f, -3f) };
            for (int i = 0; i < m_S.Boards && i < boards.Length; i++)
            {
                var q = Quaternion.Euler(0, 0, boards[i].y);
                var c = new Vector3(WinX, cy + boards[i].x, ZB + 0.045f + i * 0.004f);
                float len = WinW + 0.24f;
                k.Box(c, new Vector3(len, 0.13f, 0.025f), q, Vary(i % 2 == 0 ? WoodMid : WoodPale, 0.1f), Surf.Wood);
                foreach (float e in new[] { -0.46f, 0.46f })
                    k.Box(c + q * new Vector3(e * len, 0, 0.014f), new Vector3(0.02f, 0.02f, 0.01f), q, Gun, Surf.Plaster, 0f);
            }

            // 창 너머: 저녁 하늘 (위는 짙은 남색, 지평선은 주황) 과 먼 건물 그림자
            float bz = ZB - 0.3f;
            var skyTop = new Color(0.16f, 0.2f, 0.36f);
            var skyLow = new Color(0.86f, 0.52f, 0.36f);
            float x0 = WinX - WinW * 0.5f - 0.1f, x1 = WinX + WinW * 0.5f + 0.1f;
            QuadV(m_Glow, x0, x1, WinY0 - 0.2f, WinY1 + 0.2f, bz, skyLow, skyTop);
            var city = new Color(0.1f, 0.09f, 0.13f);
            float bx = x0;
            var homes = new List<Vector3>();
            while (bx < x1)
            {
                float bw = R(0.12f, 0.26f), bh = R(0.08f, 0.32f);
                m_Glow.Box(new Vector3(Mathf.Min(bx + bw * 0.5f, x1 - bw * 0.5f), WinY0 - 0.2f + (bh + 0.2f) * 0.5f, bz + 0.02f), new Vector3(bw, bh + 0.2f, 0.01f), city, 1f);
                homes.Add(new Vector3(bx, bw, bh));
                bx += bw;
            }
            // 불 켜진 집: 거처가 좋아질수록 이웃이 는다
            for (int i = 0; i < m_S.CityLights; i++)
            {
                var b = homes[(i * 3 + 1) % homes.Count];
                m_Glow.Box(new Vector3(Mathf.Min(b.x + b.y * R(0.2f, 0.8f), x1 - 0.03f), WinY0 + b.z * R(0.05f, 0.75f), bz + 0.03f), new Vector3(0.025f, 0.03f, 0.01f), new Color(1f, 0.8f, 0.45f), 1f);
            }
            // 창의 빛무리와 창 앞 바닥의 옅은 빛 (판자가 많을수록 약하다)
            float open = 1f - m_S.Boards * 0.2f;
            m_Halo.Quad(new Vector3(WinX, cy, ZB + 0.02f), Vector3.right * (WinW * 0.95f), Vector3.up * (h * 0.85f), new Color(0.6f, 0.62f, 0.85f, 0.6f * open));
            m_Pool.Quad(new Vector3(WinX + 0.05f, 0.012f, ZB + 0.85f), Vector3.right * 0.85f, Vector3.forward * 0.7f, new Color(0.55f, 0.6f, 0.9f, 0.6f * open));

            if (m_Plan.At(BackdropSlot.Curtain) == null && m_S.Curtains) Curtains();
        }

        void Curtains()
        {
            // 커튼 (봉, 양쪽 주름 천)
            k.Cyl(new Vector3(WinX, WinY1 + 0.16f, ZB + 0.1f), Quaternion.Euler(0, 0, 90f), WinW + 0.7f, 0.015f, 0.015f, 6, new Color(0.3f, 0.26f, 0.22f), Surf.Plaster, 0f);
            var cloth = Mats.Hex(m_S.Cloth);
            for (int side = -1; side <= 1; side += 2)
            {
                float sx = WinX + side * (WinW * 0.5f + 0.13f);
                float top = WinY1 + 0.14f, bot = WinY0 - 0.22f;
                for (int i = 0; i < 4; i++)
                {
                    float fx = sx + side * (i - 1.5f) * 0.055f;
                    float fz = ZB + 0.07f + (i % 2) * 0.025f;
                    k.Box(new Vector3(fx, (top + bot) * 0.5f, fz), new Vector3(0.065f, top - bot, 0.03f), Quaternion.identity, Vary(cloth, 0.08f) * (i % 2 == 0 ? 1f : 0.85f), Surf.Plaster, 0.35f);
                }
                // 묶은 끈
                k.Box(new Vector3(sx, WinY0 + 0.25f, ZB + 0.11f), new Vector3(0.26f, 0.04f, 0.04f), Quaternion.identity, new Color(0.75f, 0.62f, 0.3f), Surf.Plaster, 0f);
            }
        }

        // ── 선반 (뒤 오른쪽 구석) ──────────────

        void Shelf()
        {
            float x = XR + 0.62f, w = 1.0f, dp = 0.38f, h = 2.05f, z = ZB + dp * 0.5f + 0.02f;
            var wood = new Color(0.38f, 0.25f, 0.17f);
            k.Box(new Vector3(x - w * 0.5f + 0.02f, h * 0.5f, z), new Vector3(0.04f, h, dp), Quaternion.identity, wood, Surf.Wood);
            k.Box(new Vector3(x + w * 0.5f - 0.02f, h * 0.5f, z), new Vector3(0.04f, h, dp), Quaternion.identity, wood, Surf.Wood);
            k.Box(new Vector3(x, h * 0.5f, ZB + 0.025f), new Vector3(w, h, 0.02f), Quaternion.identity, WoodDark, Surf.Wood, 0.5f);
            float[] ys = { 0.08f, 0.5f, 0.92f, 1.34f, 1.72f, h - 0.02f };
            foreach (float y in ys)
                k.Box(new Vector3(x, y, z), new Vector3(w - 0.04f, 0.035f, dp), Quaternion.identity, wood, Surf.Wood);
            float inner = w - 0.1f, left = x - inner * 0.5f;

            // 맨 아래: 탄약 상자 둘
            AmmoCan(new Vector3(left + 0.2f, 0.1f, z), 0f);
            AmmoCan(new Vector3(left + 0.56f, 0.1f, z + 0.02f), 6f);
            // 둘째 칸: 책
            Books(left, left + 0.55f, 0.52f, z);
            k.Box(new Vector3(left + 0.75f, 0.62f, z), new Vector3(0.22f, 0.2f, 0.26f), Quaternion.Euler(0, 8f, 0), new Color(0.58f, 0.46f, 0.32f), Surf.Plaster, 0.4f); // 종이 상자
            // 셋째 칸: 병과 깡통
            for (int i = 0; i < 6; i++)
            {
                float px = left + 0.08f + i * 0.14f;
                bool jar = i % 3 != 1;
                var c = jar ? Vary(new Color(0.55f, 0.62f, 0.5f), 0.15f) : new Color(0.7f, 0.68f, 0.64f);
                float hh = jar ? R(0.14f, 0.2f) : 0.11f;
                k.Cyl(new Vector3(px, 0.94f + hh * 0.5f, z + R(-0.05f, 0.05f)), Quaternion.identity, hh, 0.045f, 0.045f, 8, c, Surf.Plaster, 0f, jar ? new Color(0.3f, 0.25f, 0.2f) : (Color?)null);
            }
            // 넷째 칸: 인형 머리와 책 몇 권
            Books(left + 0.45f, left + inner, 1.36f, z);
            k.Blob(new Vector3(left + 0.2f, 1.49f, z), new Vector3(0.22f, 0.24f, 0.22f), Quaternion.identity, new Color(0.95f, 0.88f, 0.84f), Surf.Plaster, 0f, 3, 0.02f, false);
            k.Blob(new Vector3(left + 0.2f, 1.56f, z + 0.03f), new Vector3(0.25f, 0.18f, 0.22f), Quaternion.identity, new Color(0.85f, 0.55f, 0.65f), Surf.Plaster, 0f, 5, 0.08f, false);
            // 맨 위: 바구니와 둘둘 만 천
            k.Box(new Vector3(left + 0.25f, 1.84f, z), new Vector3(0.38f, 0.2f, 0.3f), Quaternion.identity, new Color(0.62f, 0.5f, 0.32f), Surf.Wood, 0.6f);
            k.Cyl(new Vector3(left + 0.68f, 1.8f, z), Quaternion.Euler(0, 0, 90f), 0.3f, 0.07f, 0.07f, 8, new Color(0.36f, 0.4f, 0.48f), Surf.Plaster, 0.3f);
            // 선반 위 무전기
            k.Box(new Vector3(x + 0.15f, h + 0.1f, z), new Vector3(0.32f, 0.18f, 0.18f), Quaternion.identity, Olive, Surf.Plaster, 0f);
            k.Cyl(new Vector3(x + 0.27f, h + 0.38f, z), Quaternion.identity, 0.4f, 0.006f, 0.004f, 4, Gun, Surf.Plaster, 0f);
            m_Glow.Box(new Vector3(x + 0.08f, h + 0.13f, z - 0.091f), new Vector3(0.1f, 0.04f, 0.004f), new Color(0.5f, 0.95f, 0.6f), 1f);
        }

        void Books(float x0, float x1, float y, float z)
        {
            Color[] cols = { new Color(0.5f, 0.2f, 0.18f), new Color(0.2f, 0.3f, 0.45f), new Color(0.3f, 0.4f, 0.25f), new Color(0.6f, 0.5f, 0.3f), new Color(0.35f, 0.25f, 0.35f), new Color(0.7f, 0.66f, 0.58f) };
            float x = x0;
            while (x < x1 - 0.03f)
            {
                float bw = R(0.03f, 0.06f), bh = R(0.22f, 0.32f);
                bool lean = m_Rng.NextDouble() < 0.12;
                k.Box(new Vector3(x + bw * 0.5f, y + bh * 0.5f, z + R(-0.02f, 0.03f)), new Vector3(bw, bh, R(0.18f, 0.24f)),
                    Quaternion.Euler(0, 0, lean ? -12f : 0f), cols[m_Rng.Next(cols.Length)], Surf.Plaster, 0.15f);
                x += bw + 0.003f + (lean ? 0.04f : 0f);
            }
        }

        void AmmoCan(Vector3 p, float yaw)
        {
            var r = Quaternion.Euler(0, yaw, 0);
            k.Box(p + Vector3.up * 0.11f, new Vector3(0.3f, 0.22f, 0.16f), r, Olive, Surf.Plaster, 0.1f);
            k.Box(p + Vector3.up * 0.225f, new Vector3(0.31f, 0.02f, 0.17f), r, Olive * 0.8f, Surf.Plaster, 0f);
            k.Box(p + Vector3.up * 0.25f, new Vector3(0.12f, 0.02f, 0.02f), r, Gun, Surf.Plaster, 0f);
            k.Box(p + r * new Vector3(0, 0.12f, -0.081f), new Vector3(0.12f, 0.05f, 0.004f), r, new Color(0.8f, 0.72f, 0.3f), Surf.Plaster, 0f);
        }

        // ── 총 진열대 (뒤 왼쪽) ─────────────────

        void GunWall()
        {
            float x = BenchX, y0 = 1.2f, y1 = 2.2f, w = 1.5f;
            float z = ZB + 0.02f;
            // 구멍 판 (뒤판) 과 테두리
            k.Box(new Vector3(x, (y0 + y1) * 0.5f, z), new Vector3(w, y1 - y0, 0.03f), Quaternion.identity, new Color(0.56f, 0.46f, 0.34f), Surf.Wood, 0.5f);
            for (float yy = y0 + 0.08f; yy < y1 - 0.04f; yy += 0.1f)
                for (float xx = x - w * 0.5f + 0.08f; xx < x + w * 0.5f - 0.04f; xx += 0.1f)
                    k.Box(new Vector3(xx, yy, z + 0.016f), new Vector3(0.012f, 0.012f, 0.002f), Quaternion.identity, new Color(0.22f, 0.17f, 0.13f), Surf.Plaster, 0f);
            k.Box(new Vector3(x, y1 + 0.02f, z + 0.01f), new Vector3(w + 0.06f, 0.04f, 0.05f), Quaternion.identity, WoodDark, Surf.Wood, 0.4f);
            k.Box(new Vector3(x, y0 - 0.02f, z + 0.01f), new Vector3(w + 0.06f, 0.04f, 0.05f), Quaternion.identity, WoodDark, Surf.Wood, 0.4f);
            // 걸이 못과 총 세 자루 (위에서부터 소총·산탄총·기관단총)
            Rifle(new Vector3(x, 2.0f, z + 0.06f), 1.05f, true, false);
            Rifle(new Vector3(x + 0.05f, 1.72f, z + 0.06f), 0.95f, false, true);
            Rifle(new Vector3(x - 0.15f, 1.45f, z + 0.06f), 0.7f, true, false);
            // 권총 둘과 탄창
            Pistol(new Vector3(x + 0.42f, 1.42f, z + 0.05f));
            Pistol(new Vector3(x + 0.6f, 1.42f, z + 0.05f));
            for (int i = 0; i < 3; i++)
                k.Box(new Vector3(x - 0.6f + i * 0.06f, 1.32f, z + 0.03f), new Vector3(0.04f, 0.14f, 0.025f), Quaternion.Euler(0, 0, 8f), Gun * 1.3f, Surf.Plaster, 0f);
        }

        /// <summary>벽에 가로로 걸린 긴 총 (가운데 기준, 총구가 화면 오른쪽(-x)).</summary>
        void Rifle(Vector3 c, float len, bool mag, bool woodStock)
        {
            var stock = woodStock ? GunWood : Gun * 1.2f;
            float h = 0.07f;
            // 개머리 (+x 쪽), 몸통, 총열 덮개, 총열
            k.Box(c + new Vector3(len * 0.38f, -0.015f, 0), new Vector3(len * 0.26f, h * 1.1f, 0.04f), Quaternion.Euler(0, 0, -4f), stock, woodStock ? Surf.Wood : Surf.Plaster, woodStock ? 0.6f : 0f);
            k.Box(c + new Vector3(len * 0.08f, 0, 0), new Vector3(len * 0.36f, h, 0.05f), Quaternion.identity, Gun, Surf.Plaster, 0f);
            k.Box(c + new Vector3(-len * 0.2f, 0, 0), new Vector3(len * 0.22f, h * 0.75f, 0.045f), Quaternion.identity, woodStock ? GunWood : Gun * 1.4f, woodStock ? Surf.Wood : Surf.Plaster, woodStock ? 0.6f : 0f);
            k.Box(c + new Vector3(-len * 0.4f, 0.01f, 0), new Vector3(len * 0.2f, 0.018f, 0.018f), Quaternion.identity, Gun, Surf.Plaster, 0f);
            // 손잡이·탄창·조준경
            k.Box(c + new Vector3(len * 0.17f, -0.07f, 0), new Vector3(0.035f, 0.08f, 0.035f), Quaternion.Euler(0, 0, -15f), Gun, Surf.Plaster, 0f);
            if (mag) k.Box(c + new Vector3(len * 0.0f, -0.08f, 0), new Vector3(0.045f, 0.11f, 0.03f), Quaternion.Euler(0, 0, 10f), Gun * 1.3f, Surf.Plaster, 0f);
            if (!woodStock) k.Cyl(c + new Vector3(len * 0.05f, 0.06f, 0), Quaternion.Euler(0, 0, 90f), 0.18f, 0.018f, 0.018f, 6, Gun * 0.8f, Surf.Plaster, 0f);
            // 걸이 못 둘
            k.Box(c + new Vector3(len * 0.2f, -0.045f, -0.02f), new Vector3(0.02f, 0.02f, 0.08f), Quaternion.identity, new Color(0.6f, 0.58f, 0.55f), Surf.Plaster, 0f);
            k.Box(c + new Vector3(-len * 0.18f, -0.04f, -0.02f), new Vector3(0.02f, 0.02f, 0.08f), Quaternion.identity, new Color(0.6f, 0.58f, 0.55f), Surf.Plaster, 0f);
        }

        void Pistol(Vector3 c)
        {
            k.Box(c + new Vector3(0, 0.05f, 0), new Vector3(0.05f, 0.16f, 0.03f), Quaternion.identity, Gun, Surf.Plaster, 0f);
            k.Box(c + new Vector3(0.015f, -0.04f, 0), new Vector3(0.04f, 0.08f, 0.028f), Quaternion.Euler(0, 0, -12f), Gun * 1.4f, Surf.Plaster, 0f);
        }

        // ── 작업대 (총 진열대 밑) ───────────────

        void Workbench()
        {
            float x = BenchX, w = 1.6f, dp = 0.62f, top = 0.88f, z = ZB + dp * 0.5f + 0.03f;
            var wood = new Color(0.5f, 0.36f, 0.24f);
            k.Box(new Vector3(x, top - 0.03f, z), new Vector3(w, 0.06f, dp), Quaternion.identity, wood, Surf.Wood);
            foreach (float lx in new[] { x - w * 0.5f + 0.06f, x + w * 0.5f - 0.06f })
                foreach (float lz in new[] { z - dp * 0.5f + 0.06f, z + dp * 0.5f - 0.06f })
                    k.Box(new Vector3(lx, (top - 0.06f) * 0.5f, lz), new Vector3(0.07f, top - 0.06f, 0.07f), Quaternion.identity, WoodDark, Surf.Wood);
            k.Box(new Vector3(x, 0.2f, z), new Vector3(w - 0.1f, 0.03f, dp - 0.1f), Quaternion.identity, WoodDark, Surf.Wood);
            // 아래 칸: 연료통과 공구 상자
            k.Box(new Vector3(x - 0.45f, 0.36f, z), new Vector3(0.3f, 0.3f, 0.2f), Quaternion.Euler(0, 10f, 0), new Color(0.55f, 0.16f, 0.12f), Surf.Plaster, 0.1f);
            k.Box(new Vector3(x + 0.3f, 0.3f, z), new Vector3(0.5f, 0.18f, 0.3f), Quaternion.identity, Olive, Surf.Plaster, 0.1f);
            // 위: 바이스, 공구 상자, 분해한 총, 탄 상자, 잔
            k.Box(new Vector3(x + 0.6f, top + 0.06f, z - 0.2f), new Vector3(0.14f, 0.12f, 0.12f), Quaternion.identity, new Color(0.25f, 0.35f, 0.45f), Surf.Plaster, 0f);
            k.Box(new Vector3(x + 0.6f, top + 0.13f, z - 0.2f), new Vector3(0.2f, 0.03f, 0.03f), Quaternion.identity, Gun, Surf.Plaster, 0f);
            k.Box(new Vector3(x - 0.5f, top + 0.08f, z + 0.1f), new Vector3(0.42f, 0.16f, 0.2f), Quaternion.Euler(0, -6f, 0), new Color(0.7f, 0.2f, 0.16f), Surf.Plaster, 0.1f);
            k.Box(new Vector3(x - 0.5f, top + 0.18f, z + 0.1f), new Vector3(0.2f, 0.025f, 0.03f), Quaternion.Euler(0, -6f, 0), Gun, Surf.Plaster, 0f);
            k.Box(new Vector3(x + 0.05f, top + 0.02f, z - 0.05f), new Vector3(0.5f, 0.04f, 0.06f), Quaternion.Euler(0, 12f, 0), Gun, Surf.Plaster, 0f);
            k.Box(new Vector3(x - 0.1f, top + 0.015f, z - 0.17f), new Vector3(0.18f, 0.03f, 0.05f), Quaternion.Euler(0, -20f, 0), Gun * 1.4f, Surf.Plaster, 0f);
            k.Box(new Vector3(x + 0.3f, top + 0.04f, z + 0.15f), new Vector3(0.16f, 0.08f, 0.1f), Quaternion.Euler(0, 20f, 0), new Color(0.72f, 0.6f, 0.3f), Surf.Plaster, 0.2f);
            k.Cyl(new Vector3(x - 0.15f, top + 0.05f, z + 0.18f), Quaternion.identity, 0.1f, 0.04f, 0.04f, 10, new Color(0.85f, 0.85f, 0.8f), Surf.Plaster, 0f, new Color(0.25f, 0.15f, 0.1f));
            DeskLamp(top);
            // 작업대 앞 둥근 걸상 (그 구석에 가구를 놓았으면 치운다)
            if (m_Plan.At(BackdropSlot.Corner) == null) Stool(new Vector3(1.58f, 0, z + dp * 0.5f + 0.35f));
        }

        /// <summary>작업대 위 작은 탁상 등 (갓이 빛난다).</summary>
        void DeskLamp(float top)
        {
            var lp = new Vector3(BenchX - 0.05f, top, ZB + 0.54f);
            k.Cyl(lp + Vector3.up * 0.015f, Quaternion.identity, 0.03f, 0.07f, 0.07f, 10, Gun, Surf.Plaster, 0f);
            k.Box(lp + new Vector3(0.03f, 0.18f, 0), new Vector3(0.015f, 0.34f, 0.015f), Quaternion.Euler(0, 0, -12f), Gun, Surf.Plaster, 0f);
            m_Glow.Cyl(lp + new Vector3(-0.03f, 0.36f, -0.04f), Quaternion.Euler(20f, 0, 15f), 0.1f, 0.1f, 0.05f, 10, new Color(0.98f, 0.8f, 0.5f), 1f, null, true);
            m_Halo.Quad(lp + new Vector3(-0.03f, 0.34f, -0.06f), Vector3.right * 0.35f, Vector3.up * 0.35f, new Color(m_LampCol.r, m_LampCol.g, m_LampCol.b, 0.9f));
            m_Pool.Quad(new Vector3(lp.x - 0.05f, top + 0.003f, lp.z - 0.25f), Vector3.right * 0.6f, Vector3.forward * 0.35f, new Color(m_LampCol.r, m_LampCol.g, m_LampCol.b, 0.7f));
        }

        void Stool(Vector3 p)
        {
            k.Cyl(p + Vector3.up * 0.6f, Quaternion.identity, 0.05f, 0.17f, 0.17f, 12, WoodMid, Surf.Wood);
            for (int i = 0; i < 3; i++)
            {
                float a = i * 120f;
                var off = Quaternion.Euler(0, a, 0) * new Vector3(0.12f, 0, 0);
                k.Box(p + off + Vector3.up * 0.29f, new Vector3(0.035f, 0.6f, 0.035f), Quaternion.Euler(0, a, 0) * Quaternion.Euler(0, 0, 6f), WoodDark, Surf.Wood);
            }
        }

        // ── 상자 더미 (왼쪽 구석) ───────────────

        void Crates()
        {
            Crate(new Vector3(XL - 0.42f, 0, ZB + 0.95f), 0.62f, 4f);
            Crate(new Vector3(XL - 0.4f, 0.62f, ZB + 0.95f), 0.5f, -9f);
            if (m_Plan.At(BackdropSlot.Corner) != null) return;
            Crate(new Vector3(XL - 1.05f, 0, ZB + 1.05f), 0.5f, 14f);
            AmmoCan(new Vector3(XL - 1.05f, 0.5f, ZB + 1.05f), 20f);
        }

        void Crate(Vector3 p, float s, float yaw)
        {
            var r = Quaternion.Euler(0, yaw, 0);
            var c = Vary(WoodPale, 0.1f);
            k.Box(p + Vector3.up * s * 0.5f, Vector3.one * s, r, c, Surf.Wood);
            // 모서리 띠
            var e = c * 0.7f;
            for (int sx = -1; sx <= 1; sx += 2)
                for (int sz = -1; sz <= 1; sz += 2)
                    k.Box(p + r * new Vector3(sx * (s * 0.5f - 0.02f), s * 0.5f, sz * (s * 0.5f - 0.02f)), new Vector3(0.05f, s + 0.01f, 0.05f), r, e, Surf.Wood);
            k.Box(p + r * new Vector3(0, s * 0.5f, 0), new Vector3(s + 0.012f, 0.06f, s + 0.012f), r, e, Surf.Wood);
        }

        // ── 침대 (왼쪽 벽) ─────────────────────

        void Bed()
        {
            float x = XL - 0.55f, z = 0.35f, len = 1.9f, w = 0.95f;
            var r = Quaternion.identity;
            // 쇠 틀과 다리
            var frame = new Color(0.22f, 0.24f, 0.26f);
            k.Box(new Vector3(x, 0.3f, z), new Vector3(w, 0.06f, len), r, frame, Surf.Plaster, 0f);
            foreach (float sz in new[] { -1f, 1f })
            {
                k.Box(new Vector3(x, 0.45f + (sz < 0 ? 0.15f : 0f), z + sz * len * 0.5f), new Vector3(w, 0.04f, 0.04f), r, frame, Surf.Plaster, 0f);
                foreach (float sx in new[] { -1f, 1f })
                    k.Box(new Vector3(x + sx * (w * 0.5f - 0.02f), sz < 0 ? 0.38f : 0.3f, z + sz * len * 0.5f), new Vector3(0.04f, sz < 0 ? 0.76f : 0.6f, 0.04f), r, frame, Surf.Plaster, 0f);
            }
            // 요, 담요, 베개
            k.Box(new Vector3(x, 0.4f, z), new Vector3(w - 0.06f, 0.14f, len - 0.08f), r, new Color(0.78f, 0.74f, 0.68f), Surf.Plaster, 0.3f);
            k.Box(new Vector3(x - 0.02f, 0.49f, z + 0.25f), new Vector3(w - 0.02f, 0.06f, len * 0.68f), Quaternion.Euler(0, 0, 0), new Color(0.32f, 0.38f, 0.5f), Surf.Plaster, 0.45f);
            k.Box(new Vector3(x - 0.02f, 0.53f, z - 0.08f), new Vector3(w - 0.02f, 0.04f, 0.18f), r, new Color(0.38f, 0.45f, 0.58f), Surf.Plaster, 0.45f);
            k.Blob(new Vector3(x, 0.55f, z - len * 0.5f + 0.25f), new Vector3(0.55f, 0.14f, 0.32f), r, new Color(0.88f, 0.86f, 0.82f), Surf.Plaster, 0.2f, 8, 0.05f, false);
            // 베개 위 곰 인형
            var bear = new Color(0.62f, 0.44f, 0.3f);
            k.Blob(new Vector3(x + 0.18f, 0.66f, z - len * 0.5f + 0.32f), new Vector3(0.16f, 0.18f, 0.13f), r, bear, Surf.Plaster, 0.3f, 11, 0.04f, false);
            k.Blob(new Vector3(x + 0.18f, 0.81f, z - len * 0.5f + 0.32f), new Vector3(0.13f, 0.12f, 0.12f), r, bear, Surf.Plaster, 0.3f, 12, 0.04f, false);
        }

        // ── 안락의자와 작은 탁자 (앞 오른쪽) ─────

        void Armchair()
        {
            if (!m_S.Armchair)
            {
                // 첫 은신처: 의자 대신 엎어 놓은 상자
                Crate(new Vector3(-2.15f, 0, -0.75f), 0.48f, 24f);
                return;
            }
            var p = new Vector3(-2.2f, 0, -0.75f);
            var r = Quaternion.Euler(0, -128f, 0);   // 앉은 사람이 방 가운데(카메라 쪽)를 본다
            var fab = new Color(0.36f, 0.42f, 0.34f);
            Vector3 W(float x, float y, float z) => p + r * new Vector3(x, y, z);
            k.Box(W(0, 0.28f, 0), new Vector3(0.78f, 0.3f, 0.72f), r, fab, Surf.Plaster, 0.4f);                // 앉는 자리 바탕
            k.Box(W(0, 0.47f, -0.04f), new Vector3(0.6f, 0.1f, 0.62f), r, Vary(fab, 0.06f) * 1.1f, Surf.Plaster, 0.4f); // 방석
            k.Box(W(0, 0.62f, 0.31f), new Vector3(0.78f, 0.75f, 0.16f), r, fab * 0.95f, Surf.Plaster, 0.4f);      // 등받이
            foreach (float sx in new[] { -1f, 1f })
                k.Box(W(sx * 0.34f, 0.5f, 0), new Vector3(0.12f, 0.3f, 0.72f), r, fab * 0.9f, Surf.Plaster, 0.4f);   // 팔걸이
            foreach (float sx in new[] { -1f, 1f })
                foreach (float sz in new[] { -1f, 1f })
                    k.Box(W(sx * 0.33f, 0.065f, sz * 0.3f), new Vector3(0.05f, 0.13f, 0.05f), r, WoodDark, Surf.Wood);
            // 걸쳐 놓은 담요
            k.Box(W(0.1f, 0.85f, 0.33f), new Vector3(0.5f, 0.12f, 0.2f), r * Quaternion.Euler(0, 0, 5f), new Color(0.66f, 0.3f, 0.26f), Surf.Plaster, 0.5f);
        }

        void SideTable()
        {
            // 작은 둥근 탁자: 라디오, 잔, 양초
            var t = new Vector3(-1.6f, 0, 0.2f);
            k.Cyl(t + Vector3.up * 0.56f, Quaternion.identity, 0.04f, 0.26f, 0.26f, 14, WoodMid, Surf.Wood);
            k.Cyl(t + Vector3.up * 0.28f, Quaternion.identity, 0.54f, 0.03f, 0.03f, 8, WoodDark, Surf.Wood);
            k.Cyl(t + Vector3.up * 0.02f, Quaternion.identity, 0.04f, 0.16f, 0.16f, 10, WoodDark, Surf.Wood);
            k.Box(t + new Vector3(0.05f, 0.65f, -0.05f), new Vector3(0.22f, 0.14f, 0.1f), Quaternion.Euler(0, 25f, 0), new Color(0.55f, 0.35f, 0.22f), Surf.Wood, 0.4f);
            k.Box(t + new Vector3(0.05f, 0.65f, -0.05f) + Quaternion.Euler(0, 25f, 0) * new Vector3(-0.04f, 0, -0.051f), new Vector3(0.09f, 0.09f, 0.004f), Quaternion.Euler(0, 25f, 0), new Color(0.75f, 0.68f, 0.5f), Surf.Plaster, 0.2f);
            k.Cyl(t + new Vector3(-0.13f, 0.63f, 0.05f), Quaternion.identity, 0.09f, 0.035f, 0.035f, 10, new Color(0.62f, 0.25f, 0.2f), Surf.Plaster, 0f, new Color(0.2f, 0.12f, 0.08f));
            var candle = t + new Vector3(0.08f, 0.58f, 0.14f);
            k.Cyl(candle + Vector3.up * 0.05f, Quaternion.identity, 0.1f, 0.025f, 0.025f, 8, new Color(0.92f, 0.88f, 0.78f), Surf.Plaster, 0f);
            m_Glow.Blob(candle + Vector3.up * 0.125f, new Vector3(0.018f, 0.04f, 0.018f), Quaternion.identity, new Color(1f, 0.82f, 0.45f), 1f, 1, 0f, false, null, 3, 5);
            m_Halo.Quad(candle + new Vector3(0, 0.13f, 0.02f), Vector3.right * 0.12f, Vector3.up * 0.14f, new Color(1f, 0.7f, 0.4f, 0.9f));
            m_Pool.Quad(new Vector3(t.x, 0.582f, t.z), Vector3.right * 0.3f, Vector3.forward * 0.3f, new Color(1f, 0.7f, 0.4f, 0.5f));
        }

        // ── 깔개 (인형 밑) ─────────────────────

        void Rug()
        {
            var c = new Vector3(0.15f, 0f, -0.15f);
            Color main = Mats.Hex(m_S.Rug), trim = Mats.Hex(m_S.RugTrim), mark = Color.Lerp(main, Mats.Hex(m_S.Trim), 0.6f);
            k.Shadow = false;
            if (m_S.BareFloor)
            {
                // 첫 은신처: 무늬 없는 낡은 거적
                k.Box(c + Vector3.up * 0.005f, new Vector3(1.7f, 0.01f, 1.15f), Quaternion.Euler(0, 4f, 0), main, Surf.Plaster, 0.6f);
                foreach (float e in new[] { -0.7f, 0.7f })
                    k.Box(c + Quaternion.Euler(0, 4f, 0) * new Vector3(e, 0.011f, 0), new Vector3(0.05f, 0.002f, 1.13f), Quaternion.Euler(0, 4f, 0), trim, Surf.Plaster, 0.5f);
                k.Shadow = true;
                return;
            }
            float w = 2.5f, d = 1.8f;
            k.Box(c + Vector3.up * 0.006f, new Vector3(w, 0.012f, d), Quaternion.identity, main * 0.76f, Surf.Plaster, 0.5f);
            k.Box(c + Vector3.up * 0.013f, new Vector3(w - 0.2f, 0.002f, d - 0.2f), Quaternion.identity, trim, Surf.Plaster, 0.4f);
            k.Box(c + Vector3.up * 0.015f, new Vector3(w - 0.28f, 0.002f, d - 0.28f), Quaternion.identity, main, Surf.Plaster, 0.5f);
            // 가운데 마름모 무늬
            k.Box(c + Vector3.up * 0.017f, new Vector3(0.75f, 0.002f, 0.75f), Quaternion.Euler(0, 45f, 0), mark, Surf.Plaster, 0.4f);
            k.Box(c + Vector3.up * 0.019f, new Vector3(0.42f, 0.002f, 0.42f), Quaternion.Euler(0, 45f, 0), trim, Surf.Plaster, 0.4f);
            // 모서리 작은 무늬
            for (int sx = -1; sx <= 1; sx += 2)
                for (int sz = -1; sz <= 1; sz += 2)
                    k.Box(c + new Vector3(sx * (w * 0.5f - 0.38f), 0.017f, sz * (d * 0.5f - 0.38f)), new Vector3(0.18f, 0.002f, 0.18f), Quaternion.Euler(0, 45f, 0), mark, Surf.Plaster, 0.4f);
            // 술 (양 끝)
            for (int sx = -1; sx <= 1; sx += 2)
                for (float z = -d * 0.5f + 0.05f; z < d * 0.5f - 0.02f; z += 0.07f)
                    k.Box(c + new Vector3(sx * (w * 0.5f + 0.035f), 0.004f, z), new Vector3(0.07f, 0.006f, 0.025f), Quaternion.identity, new Color(0.82f, 0.74f, 0.6f), Surf.Plaster, 0f);
            k.Shadow = true;
        }

        // ── 바닥 등 (진짜 조명) ────────────────

        void FloorLamp()
        {
            var p = new Vector3(-1.0f, 0, -1.55f);
            k.Cyl(p + Vector3.up * 0.02f, Quaternion.identity, 0.04f, 0.17f, 0.15f, 12, new Color(0.3f, 0.26f, 0.2f), Surf.Plaster, 0f);
            k.Cyl(p + Vector3.up * 0.78f, Quaternion.identity, 1.5f, 0.015f, 0.015f, 6, new Color(0.3f, 0.26f, 0.2f), Surf.Plaster, 0f);
            var shade = p + Vector3.up * 1.6f;
            if (m_S.Damaged)
            {
                // 첫 은신처: 갓 없는 알전구
                k.Cyl(p + Vector3.up * 1.55f, Quaternion.identity, 0.08f, 0.028f, 0.028f, 8, Gun, Surf.Plaster, 0f);
                m_Glow.Blob(p + Vector3.up * 1.64f, new Vector3(0.1f, 0.13f, 0.1f), Quaternion.identity, new Color(1f, 0.88f, 0.62f), 1f, 1, 0f, false, null, 6, 10);
            }
            else
            {
                // 갓: 안쪽에서 빛이 비쳐 따뜻하게 빛난다 (위아래가 열린 원뿔대)
                m_Glow.Cyl(shade, Quaternion.identity, 0.3f, 0.25f, 0.16f, 16, new Color(1f, 0.72f, 0.42f), 1f);
                m_Glow.Cyl(shade + Vector3.down * 0.16f, Quaternion.identity, 0.02f, 0.255f, 0.255f, 16, new Color(0.7f, 0.42f, 0.22f), 1f);
            }
            LampGlow(shade);
        }

        // ── 인형 뒤 벽: 지도 게시판 ────────────

        void CorkBoard()
        {
            float x = 0.12f, y = 1.98f, w = 1.15f, h = 0.66f, z = ZB + 0.02f;
            k.Box(new Vector3(x, y, z), new Vector3(w + 0.08f, h + 0.08f, 0.03f), Quaternion.identity, WoodDark, Surf.Wood, 0.5f);
            k.Box(new Vector3(x, y, z + 0.017f), new Vector3(w, h, 0.004f), Quaternion.identity, new Color(0.58f, 0.43f, 0.28f), Surf.Plaster, 0.7f);
            // 지도 한 장 (길·강 줄)
            float mx = x - 0.15f, my = y + 0.02f, mw = 0.62f, mh = 0.48f;
            k.Box(new Vector3(mx, my, z + 0.021f), new Vector3(mw, mh, 0.003f), Quaternion.Euler(0, 0, 2f), new Color(0.78f, 0.75f, 0.64f), Surf.Plaster, 0.3f);
            k.Box(new Vector3(mx + 0.05f, my - 0.02f, z + 0.024f), new Vector3(0.05f, mh - 0.04f, 0.002f), Quaternion.Euler(0, 0, 18f), new Color(0.5f, 0.6f, 0.7f), Surf.Plaster, 0f);
            k.Box(new Vector3(mx, my + 0.06f, z + 0.024f), new Vector3(mw - 0.06f, 0.015f, 0.002f), Quaternion.Euler(0, 0, -6f), new Color(0.6f, 0.5f, 0.4f), Surf.Plaster, 0f);
            k.Box(new Vector3(mx - 0.12f, my - 0.08f, z + 0.024f), new Vector3(0.12f, 0.1f, 0.002f), Quaternion.identity, new Color(0.58f, 0.68f, 0.5f), Surf.Plaster, 0f);
            // 붉은 동그라미 표시와 핀
            k.Box(new Vector3(mx + 0.16f, my + 0.1f, z + 0.026f), new Vector3(0.06f, 0.06f, 0.002f), Quaternion.Euler(0, 0, 45f), new Color(0.75f, 0.2f, 0.2f), Surf.Plaster, 0f);
            // 쪽지와 사진
            k.Box(new Vector3(x + 0.38f, y + 0.14f, z + 0.021f), new Vector3(0.22f, 0.16f, 0.003f), Quaternion.Euler(0, 0, -5f), new Color(0.9f, 0.86f, 0.62f), Surf.Plaster, 0.2f);
            k.Box(new Vector3(x + 0.36f, y - 0.14f, z + 0.021f), new Vector3(0.2f, 0.22f, 0.003f), Quaternion.Euler(0, 0, 4f), new Color(0.86f, 0.86f, 0.84f), Surf.Plaster, 0.1f);
            k.Box(new Vector3(x + 0.36f, y - 0.12f, z + 0.024f), new Vector3(0.16f, 0.15f, 0.002f), Quaternion.Euler(0, 0, 4f), new Color(0.45f, 0.42f, 0.5f), Surf.Plaster, 0f);
            Color[] pins = { new Color(0.85f, 0.2f, 0.25f), new Color(0.95f, 0.75f, 0.2f), new Color(0.3f, 0.6f, 0.85f) };
            Vector2[] pp = { new Vector2(-0.4f, 0.22f), new Vector2(0.1f, 0.21f), new Vector2(0.38f, 0.21f), new Vector2(0.36f, -0.04f), new Vector2(0.01f, 0.12f), new Vector2(-0.25f, -0.1f) };
            for (int i = 0; i < pp.Length; i++)
                k.Box(new Vector3(x + pp[i].x, y + pp[i].y, z + 0.03f), new Vector3(0.022f, 0.022f, 0.015f), Quaternion.identity, pins[i % pins.Length], Surf.Plaster, 0f);
            // 핀 사이 붉은 실
            Thread(new Vector3(x + pp[4].x, y + pp[4].y, z + 0.035f), new Vector3(x + pp[5].x, y + pp[5].y, z + 0.035f));
            Thread(new Vector3(x + pp[4].x, y + pp[4].y, z + 0.035f), new Vector3(x + pp[3].x, y + pp[3].y, z + 0.035f));
        }

        void Thread(Vector3 a, Vector3 b)
        {
            var d = b - a;
            float ang = Mathf.Atan2(d.y, d.x) * Mathf.Rad2Deg;
            k.Box((a + b) * 0.5f, new Vector3(d.magnitude, 0.005f, 0.003f), Quaternion.Euler(0, 0, ang), new Color(0.8f, 0.15f, 0.15f), Surf.Plaster, 0f);
        }

        // ── 꼬마전구 줄 (뒷벽 위) ──────────────

        void StringLights()
        {
            if (!m_S.StringLights) return;
            float y = CH - 0.2f, z = ZB + 0.08f;
            float[] hooks = { XR + 0.15f, -1.05f, 0.75f, XL - 0.15f };
            var bulbs = new[] { new Color(1f, 0.82f, 0.5f), new Color(1f, 0.92f, 0.72f), new Color(1f, 0.62f, 0.4f) };
            int n = 0;
            k.Shadow = false;
            for (int h = 0; h + 1 < hooks.Length; h++)
            {
                float a = hooks[h], b = hooks[h + 1];
                int seg = Mathf.Max(4, Mathf.RoundToInt((b - a) / 0.22f));
                float sag = 0.07f + (b - a) * 0.06f;
                Vector3 prev = new Vector3(a, y, z);
                for (int i = 1; i <= seg; i++)
                {
                    float t = i / (float)seg;
                    var p = new Vector3(Mathf.Lerp(a, b, t), y - sag * 4f * t * (1f - t), z);
                    var d = p - prev;
                    k.Box((p + prev) * 0.5f, new Vector3(d.magnitude + 0.004f, 0.007f, 0.007f), Quaternion.Euler(0, 0, Mathf.Atan2(d.y, d.x) * Mathf.Rad2Deg), new Color(0.12f, 0.12f, 0.1f), Surf.Plaster, 0f);
                    if (i < seg)
                    {
                        var col = bulbs[n++ % bulbs.Length];
                        m_Glow.Blob(p + Vector3.down * 0.03f, new Vector3(0.03f, 0.045f, 0.03f), Quaternion.identity, col, 1f, n, 0f, false, null, 3, 5);
                        m_Halo.Quad(p + new Vector3(0, -0.03f, 0.03f), Vector3.right * 0.11f, Vector3.up * 0.11f, new Color(col.r, col.g, col.b, 0.8f));
                    }
                    prev = p;
                }
            }
            k.Shadow = true;
        }

        // ── 빛나는 그물·조명 ───────────────────

        static void QuadV(SurfMesh m, float x0, float x1, float y0, float y1, float z, Color bottom, Color top)
        {
            // 위아래 색이 다른 세운 사각형 (+z 를 본다): 아래·위 두 장으로 나눠 가운데 색을 섞는다
            var mid = Color.Lerp(bottom, top, 0.6f);
            float ym = Mathf.Lerp(y0, y1, 0.35f);
            m.Box(new Vector3((x0 + x1) * 0.5f, (y0 + ym) * 0.5f, z), new Vector3(x1 - x0, ym - y0, 0.01f), bottom, 1f, mid);
            m.Box(new Vector3((x0 + x1) * 0.5f, (ym + y1) * 0.5f, z), new Vector3(x1 - x0, y1 - ym, 0.01f), mid, 1f, top);
        }

        void BakeGlow()
        {
            if (m_Glow.VertexCount > 0)
            {
                var go = new GameObject("빛나는 부분");
                go.transform.SetParent(m_Next.Root.transform, false);
                var mesh = m_Glow.Bake("빛나는 부분");
                m_Next.Meshes.Add(mesh);
                go.AddComponent<MeshFilter>().sharedMesh = mesh;
                var mr = go.AddComponent<MeshRenderer>();
                mr.sharedMaterial = Mats.Unlit;
                mr.shadowCastingMode = ShadowCastingMode.Off;
                mr.receiveShadows = false;
                mr.lightProbeUsage = LightProbeUsage.Off;
                mr.reflectionProbeUsage = ReflectionProbeUsage.Off;
            }
            var sh = Shader.Find("Dollcov/Glow");
            if (sh == null) return;
            var pool = new Material(sh) { name = "방 빛 웅덩이" };
            pool.SetFloat("_Mul", 0.9f);
            pool.SetFloat("_Add", 0.04f);
            var halo = new Material(sh) { name = "방 빛무리" };
            halo.SetFloat("_Mul", 0f);
            halo.SetFloat("_Add", 0.32f);
            m_Next.Mats.Add(pool);
            m_Next.Mats.Add(halo);
            var gm = GlowMesh.Bake(m_Pool, m_Halo);
            m_Next.Meshes.Add(gm);
            var g = new GameObject("빛무리");
            g.transform.SetParent(m_Next.Root.transform, false);
            g.AddComponent<MeshFilter>().sharedMesh = gm;
            var r = g.AddComponent<MeshRenderer>();
            r.sharedMaterials = new[] { pool, halo };
            r.shadowCastingMode = ShadowCastingMode.Off;
            r.receiveShadows = false;
            r.lightProbeUsage = LightProbeUsage.Off;
            r.reflectionProbeUsage = ReflectionProbeUsage.Off;
        }

        void MakeLights()
        {
            m_Next.Lamp = MakeLight("바닥 등", m_LampPos, m_LampCol, m_S.LampRange, m_S.LampPower);
            m_Next.Bench = MakeLight("작업대 등", new Vector3(BenchX - 0.15f, 1.25f, ZB + 0.45f), new Color(1f, 0.78f, 0.52f), 2.6f, 1.1f);
        }

        Light MakeLight(string name, Vector3 pos, Color c, float range, float intensity)
        {
            var go = new GameObject(name);
            go.transform.SetParent(m_Next.Root.transform, false);
            go.transform.localPosition = pos;
            var l = go.AddComponent<Light>();
            l.type = LightType.Point;
            l.color = c;
            l.range = range;
            l.intensity = intensity;
            // 정점 조명으로 밀리면 큰 벽 그물이 네모나게 밝아지므로 늘 화소 단위로
            l.renderMode = LightRenderMode.ForcePixel;
            l.shadowBias = 0.05f;
            l.shadowNormalBias = 0.4f;
            return l;
        }

        /// <summary>화질 단계: 낮음·보통은 딱딱한 그림자, 높음은 부드러운 그림자와 작업대 등. (해 그림자는 높음에서만 켜므로 낮음에서도 등 그림자는 둔다.)</summary>
        void Apply()
        {
            m_Gfx = GameSettings.Graphics;
            if (m_Now?.Lamp != null) m_Now.Lamp.shadows = m_Gfx <= 1 ? LightShadows.Hard : LightShadows.Soft;
            if (m_Now?.Bench != null) m_Now.Bench.enabled = m_Gfx >= 2;
        }

        /// <summary>Dollcov/Glow 용 사각형 모음 (무늬 좌표 -1..1, 가운데에서 멀수록 옅다).</summary>
        sealed class GlowMesh
        {
            public readonly List<Vector3> V = new List<Vector3>();
            public readonly List<Color32> C = new List<Color32>();
            public readonly List<Vector2> UV = new List<Vector2>();
            public readonly List<int> T = new List<int>();

            /// <summary>가운데 c, 반너비 벡터 a·b 인 사각형.</summary>
            public void Quad(Vector3 c, Vector3 a, Vector3 b, Color col)
            {
                if (QualitySettings.activeColorSpace == ColorSpace.Linear) { float al = col.a; col = col.linear; col.a = al; }
                int i = V.Count;
                V.Add(c - a - b); UV.Add(new Vector2(-1, -1));
                V.Add(c - a + b); UV.Add(new Vector2(-1, 1));
                V.Add(c + a + b); UV.Add(new Vector2(1, 1));
                V.Add(c + a - b); UV.Add(new Vector2(1, -1));
                for (int n = 0; n < 4; n++) C.Add(col);
                T.Add(i); T.Add(i + 1); T.Add(i + 2);
                T.Add(i); T.Add(i + 2); T.Add(i + 3);
            }

            /// <summary>두 모음을 그물 하나의 두 조각으로 (0: 웅덩이, 1: 빛무리).</summary>
            public static Mesh Bake(GlowMesh pool, GlowMesh halo)
            {
                var v = new List<Vector3>(pool.V); v.AddRange(halo.V);
                var c = new List<Color32>(pool.C); c.AddRange(halo.C);
                var uv = new List<Vector2>(pool.UV); uv.AddRange(halo.UV);
                var t1 = new List<int>();
                foreach (int i in halo.T) t1.Add(i + pool.V.Count);
                var m = new Mesh { name = "방 빛무리" };
                m.SetVertices(v);
                m.SetColors(c);
                m.SetUVs(0, uv);
                m.subMeshCount = 2;
                m.SetTriangles(pool.T, 0);
                m.SetTriangles(t1, 1);
                m.RecalculateBounds();
                return m;
            }
        }
    }
}
