using System;
using System.Numerics;
using Dollcov.Core.Items;

namespace Dollcov.Core.Gear
{
    /// <summary>부착물과 조준기의 모양. 총구가 늘어나는 길이, 조준선 높이, 레이저 자리는 정해진 값이다.</summary>
    public sealed partial class GunShape
    {
        static readonly Finish Black = new Finish(0x2A2A2D, 0.35f, 0.4f);
        static readonly Finish Glass = new Finish(0x5A86B8, 1f, 1f);

        void BuildAttachments(ItemInstance inst)
        {
            float y = Place.MuzzleY;
            // 총열: 긴 총열은 총구 앞으로 더 뻗고, 짧은 총열은 총구 끝에 굵은 마디만 보인다
            var barrel = inst?.GetAttachment(AttachmentSlot.Barrel)?.Def.Attachment;
            if (barrel != null)
            {
                float d = Long ? 0.024f : 0.018f;
                if (barrel.Kind == AttachmentKind.LongBarrel)
                {
                    float ext = Long ? 0.11f : 0.05f;
                    g.Pipe(0, y, MuzzleZ - 0.004f, MuzzleZ + ext, d, Barrel);
                    g.Pipe(0, y, MuzzleZ - 0.004f, MuzzleZ + 0.012f, d + 0.006f, Steel, 0.4f);
                    MuzzleZ += ext;
                    g.Pipe(0, y, MuzzleZ - 0.014f, MuzzleZ - 0.001f, d + 0.0035f, Steel, 0.4f);
                    g.Hole(P(0, y, MuzzleZ), Vector3.UnitZ, d * 0.55f, Dark, 10);
                }
                else
                {
                    g.Pipe(0, y, MuzzleZ - 0.022f, MuzzleZ, Long ? 0.031f : 0.022f, new Finish(0x5A5A5E, 0.7f, 0.9f), 0.4f);
                    g.Hole(P(0, y, MuzzleZ), Vector3.UnitZ, d * 0.6f, Dark, 10);
                }
            }
            float sightFront = MuzzleZ - 0.03f;
            Laser = Vector3.Zero;
            RailParts(inst);
            if (m_Stock != null && !Long) AttachedPistolStock();
            var muzzle = inst?.GetAttachment(AttachmentSlot.Muzzle);
            Suppressed = muzzle?.Def.Attachment != null && muzzle.Def.Attachment.NoiseMul < 0.6f;
            // 총검: 소음기·제어기 길이를 더하기 전의 맨 총구 아래에 단다
            var knife = WeaponRules.BayonetOf(inst);
            if (knife != null) Bayonet(knife.Def, y, MuzzleZ);
            if (muzzle != null) MuzzleDevice(muzzle.Def.AttachKindOf, y);
            Sights(inst?.GetAttachment(AttachmentSlot.Optic)?.Def.Attachment, sightFront);
            if (Laser == Vector3.Zero) Laser = P(0, y, MuzzleZ);
        }

        void AttachedPistolStock()
        {
            // 권총에 다는 접이식 개머리판
            g.Box(0, 0.006f, -0.053f, 0.022f, 0.022f, 0.012f, Steel, 0.5f, 0.0015f);
            g.Tube(P(0, 0.011f, -0.055f), P(0, 0.022f, -0.19f), 0.0085f, 0.0085f, Steel, 0.5f);
            g.Tube(P(0, 0.0f, -0.055f), P(0, -0.032f, -0.19f), 0.0085f, 0.0085f, Steel, 0.5f);
            ButtPad(-0.2f, 0.036f, -0.044f, 0.028f);
        }

        void MuzzleDevice(AttachmentKind kind, float y)
        {
            float z = MuzzleZ;
            if (Suppressed)
            {
                // 소음기: 앞뒤 마개가 다른 굵은 통과 얕은 고리 홈
                float len = Long ? 0.19f : 0.13f, d = Long ? 0.046f : 0.036f;
                var f = new Finish(0x2B2B2E, 0.15f, 0.2f);
                int s = g.Fine ? 18 : 0;
                g.Pipe(0, y, z - 0.006f, z + 0.016f, d * 0.8f, Steel, 0.5f, s);
                g.Pipe(0, y, z + 0.012f, z + len - 0.012f, d, f, 1f, s);
                g.Pipe(0, y, z + len - 0.013f, z + len, d * 0.9f, Steel, 0.5f, s);
                g.Hole(P(0, y, z + len), Vector3.UnitZ, d * 0.3f, Dark, 12);
                if (g.Fine)
                {
                    for (int i = 0; i < 3; i++) g.Ring(P(0, y, z + 0.03f + i * 0.006f), d * 0.4f, d * 0.5f + 0.0005f, 0.0018f, Dark, 0f, 18);
                    for (int i = 0; i < 6; i++) { g.Push(P(0, y, 0), 0, 0, i * 60f); g.Top(-0.0018f, 0.0018f, z - 0.003f, z + 0.01f, d * 0.4f, Dark); g.Pop(); }
                }
                MuzzleZ = z + len;
                return;
            }
            switch (kind)
            {
                case AttachmentKind.FlashHider:
                {
                    // 소염기: 가는 목과 앞으로 갈라진 네 갈래 살
                    g.Pipe(0, y, z - 0.004f, z + 0.024f, 0.026f, Steel);
                    for (int i = 0; i < 4; i++)
                    {
                        g.Push(P(0, y, 0), 0, 0, 45f + i * 90f);
                        g.Side(0.0085f, 0.0012f, Steel, 0.4f, 0f, z + 0.02f, 0.0068f, z + 0.067f, 0.0098f, z + 0.067f, 0.0138f, z + 0.02f, 0.0128f);
                        g.Pop();
                    }
                    MuzzleZ = z + 0.067f;
                    return;
                }
                case AttachmentKind.Choke:
                {
                    // 초크: 총열 끝을 감싼 통과 오톨도톨한 테
                    g.Pipe(0, y, z - 0.004f, z + 0.044f, 0.036f, Black);
                    g.Pipe(0, y, z + 0.043f, z + 0.053f, 0.031f, Bright, 0.4f);
                    for (int i = 0; i < 12 && g.Fine; i++) { g.Push(P(0, y, 0), 0, 0, i * 30f); g.Top(-0.0014f, 0.0014f, z + 0.006f, z + 0.03f, 0.0178f, Dark); g.Pop(); }
                    g.Hole(P(0, y, z + 0.053f), Vector3.UnitZ, 0.02f, Dark, 12);
                    MuzzleZ = z + 0.053f;
                    return;
                }
                case AttachmentKind.Duckbill:
                {
                    // 덕빌: 옆으로 넓어지는 납작한 부리
                    g.Pipe(0, y, z - 0.004f, z + 0.026f, 0.036f, Black);
                    g.Extrude(new[] { new Vector2(-0.017f, z + 0.022f), new Vector2(0.017f, z + 0.022f), new Vector2(0.036f, z + 0.06f), new Vector2(0.036f, z + 0.078f), new Vector2(-0.036f, z + 0.078f), new Vector2(-0.036f, z + 0.06f) },
                        P(0, y, 0), Vector3.UnitX, Vector3.UnitZ, Vector3.UnitY, 0.022f, 0.0035f, Black, 0.7f);
                    if (g.Fine) g.Quad(P(-0.03f, y - 0.0045f, z + 0.0784f), P(0.03f, y - 0.0045f, z + 0.0784f), P(0.03f, y + 0.0045f, z + 0.0784f), P(-0.03f, y + 0.0045f, z + 0.0784f), Vector3.UnitZ, Dark);
                    for (int s = -1; s <= 1; s += 2) g.Hole(P(0.018f * s, y + 0.011f, z + 0.05f), Vector3.UnitY, 0.006f, Dark);
                    MuzzleZ = z + 0.079f;
                    return;
                }
                default:
                {
                    // 반동 제어기: 옆으로 넓은 덩어리에 비스듬한 가스 구멍
                    g.Long(z - 0.002f, z + 0.06f, 0.0025f, Steel, 0.9f, -0.0105f, y - 0.0145f, 0.0105f, y - 0.0145f, 0.0165f, y - 0.0075f, 0.0165f, y + 0.0075f, 0.0105f, y + 0.0145f, -0.0105f, y + 0.0145f, -0.0165f, y + 0.0075f, -0.0165f, y - 0.0075f);
                    for (int s = -1; s <= 1; s += 2)
                        for (int i = 0; i < 2; i++) g.Mark(s, 0.0165f, z + 0.012f + i * 0.021f, z + 0.024f + i * 0.021f, y - 0.006f, y + 0.006f, Dark, 0.0015f, -0.004f);
                    for (int i = 0; i < 2; i++) g.Top(-0.0065f, 0.0065f, z + 0.015f + i * 0.021f, z + 0.022f + i * 0.021f, y + 0.0145f, Dark);
                    g.Hole(P(0, y, z + 0.06f), Vector3.UnitZ, 0.012f, Dark, 12);
                    MuzzleZ = z + 0.06f;
                    return;
                }
            }
        }

        /// <summary>아래·왼쪽·오른쪽·위 자리의 부착물. 왼손 자리를 총열 아래의 기준으로 삼는다.</summary>
        void RailParts(ItemInstance inst)
        {
            if (inst?.Attachments == null) return;
            float my = Place.MuzzleY, frontZ = Long ? MathF.Max(0.12f, Place.GripL.Z) : 0.09f;
            float underY = Long ? MathF.Min(Place.GripL.Y + 0.01f, my - 0.035f) : -0.006f;
            for (int i = 0; i < AttachmentSlots.RailMax; i++)
            {
                var slot = AttachmentSlot.Rail1 + i;
                var it = inst.GetAttachment(slot);
                var st = it?.Def.Attachment;
                if (st == null) continue; // 총검은 Bayonet
                var f = new Finish(Vector3.Lerp(Finish.Hex(it.Def.Color), Finish.Hex(0x303033), 0.35f), 0.25f, 0.25f);
                Vector3 c; Vector3 toGun;
                switch (slot)
                {
                    case AttachmentSlot.Rail1: c = P(0, underY, frontZ); toGun = Vector3.UnitY; break;
                    case AttachmentSlot.Rail2: c = P(-0.034f, my, frontZ + 0.04f); toGun = Vector3.UnitX; break;
                    case AttachmentSlot.Rail3: c = P(0.034f, my, frontZ + 0.04f); toGun = -Vector3.UnitX; break;
                    default: c = P(0, MathF.Max(my + 0.035f, Place.OpticY - 0.01f), frontZ + 0.06f); toGun = -Vector3.UnitY; break;
                }
                bool under = slot == AttachmentSlot.Rail1;
                // 총에 무는 집게
                var k = c + toGun * 0.01f;
                if (under) g.Box(0, c.Y + 0.003f, c.Z, 0.027f, 0.009f, 0.036f, Steel, 0.3f, 0.0015f);
                else g.Box(k.X, k.Y, c.Z + 0.012f, toGun.X != 0f ? 0.014f : 0.02f, toGun.X != 0f ? 0.02f : 0.014f, 0.026f, Steel, 0.3f, 0.0015f);
                switch (st.Kind)
                {
                    case AttachmentKind.Foregrip:
                        if (st.AimTimeMul < 1f)
                        {
                            // 각진 손잡이: 앞으로 갈수록 내려가는 쐐기
                            g.Side(0.025f, 0.004f, f, 0.9f, 0f, c.Z - 0.05f, c.Y, c.Z + 0.045f, c.Y, c.Z + 0.042f, c.Y - 0.012f, c.Z + 0.022f, c.Y - 0.034f, c.Z + 0.008f, c.Y - 0.036f);
                            for (int s = -1; s <= 1; s += 2) for (int r = 0; r < 4; r++) g.Mark(s, 0.0125f, c.Z - 0.008f + r * 0.009f, c.Z - 0.0035f + r * 0.009f, c.Y - 0.022f, c.Y - 0.007f, f.Shade(0.55f), 0f, 0.004f);
                        }
                        else
                        {
                            // 수직 손잡이: 가로 홈이 난 둥근 막대
                            g.Tube(P(0, c.Y, c.Z), P(0, c.Y - 0.066f, c.Z), 0.027f, 0.0235f, f, 0.9f);
                            g.Tube(P(0, c.Y - 0.064f, c.Z), P(0, c.Y - 0.073f, c.Z), 0.0265f, 0.0265f, Rubber, 0.5f);
                            for (int r = 0; r < 5 && g.Fine; r++) g.Tube(P(0, c.Y - 0.014f - r * 0.0095f, c.Z), P(0, c.Y - 0.0175f - r * 0.0095f, c.Z), 0.0284f - r * 0.0005f, 0.0284f - r * 0.0005f, f.Shade(0.65f), 0f);
                        }
                        break;
                    case AttachmentKind.Bipod:
                        g.Box(0, c.Y - 0.006f, c.Z + 0.02f, 0.031f, 0.013f, 0.032f, f, 0.6f, 0.002f);
                        for (int s = -1; s <= 1; s += 2)
                        {
                            g.Tube(P(0.0125f * s, c.Y - 0.01f, c.Z + 0.02f), P(0.0125f * s, c.Y - 0.01f, c.Z + 0.12f), 0.0095f, 0.0095f, Steel, 0.4f);
                            g.Tube(P(0.0125f * s, c.Y - 0.01f, c.Z + 0.11f), P(0.0125f * s, c.Y - 0.01f, c.Z + 0.172f), 0.007f, 0.007f, Bright, 0.3f);
                            g.Tube(P(0.0125f * s, c.Y - 0.01f, c.Z + 0.17f), P(0.0125f * s, c.Y - 0.01f, c.Z + 0.183f), 0.0115f, 0.009f, Rubber, 0.3f);
                        }
                        break;
                    case AttachmentKind.GrenadeLauncher:
                    {
                        float y = c.Y - 0.03f;
                        g.Pipe(0, y, c.Z - 0.03f, c.Z + 0.14f, 0.05f, f, 1f, g.Fine ? 18 : 8);
                        g.Hole(P(0, y, c.Z + 0.14f), Vector3.UnitZ, 0.04f, Dark, 16);
                        g.Side(0.046f, 0.004f, Steel, 0.7f, 0f, c.Z - 0.062f, c.Y + 0.002f, c.Z - 0.01f, c.Y + 0.002f, c.Z - 0.01f, y - 0.025f, c.Z - 0.05f, y - 0.025f, c.Z - 0.062f, y - 0.01f);
                        for (int r = 0; r < 6 && g.Fine; r++) g.Ring(P(0, y, c.Z + 0.03f + r * 0.012f), 0.022f, 0.0262f, 0.005f, Rubber.Shade(1.2f), 0f, 18);
                        g.Side(0.02f, 0.003f, Poly, 0.6f, 0f, c.Z - 0.02f, y - 0.022f, c.Z - 0.045f, y - 0.022f, c.Z - 0.057f, c.Y - 0.096f, c.Z - 0.034f, c.Y - 0.098f);
                        break;
                    }
                    case AttachmentKind.UnderShotgun:
                    {
                        float y = c.Y - 0.025f;
                        g.Pipe(0, y, c.Z - 0.02f, c.Z + 0.18f, 0.032f, Steel, 1f, g.Fine ? 14 : 0);
                        g.Hole(P(0, y, c.Z + 0.18f), Vector3.UnitZ, 0.023f, Dark, 14);
                        g.Box(0, y, c.Z - 0.05f, 0.038f, 0.042f, 0.062f, f, 0.9f, 0.004f);
                        g.Mark(1, 0.019f, c.Z - 0.07f, c.Z - 0.034f, y - 0.006f, y + 0.01f, Dark, 0.002f);
                        g.Pipe(0, y, c.Z + 0.035f, c.Z + 0.105f, 0.04f, Poly, 0.6f, g.Fine ? 14 : 0);
                        g.Box(0, y - 0.03f, c.Z - 0.05f, 0.022f, 0.026f, 0.034f, Shell.Shade(0.7f), 0.5f, 0.002f);
                        break;
                    }
                    case AttachmentKind.Flashlight:
                        // 전등: 가는 몸통, 굵은 머리, 밝은 앞알
                        g.Pipe(c.X, c.Y, c.Z - 0.018f, c.Z + 0.034f, 0.021f, f, 0.8f);
                        g.Tube(P(c.X, c.Y, c.Z + 0.03f), P(c.X, c.Y, c.Z + 0.042f), 0.021f, 0.029f, f, 0.8f);
                        g.Pipe(c.X, c.Y, c.Z + 0.041f, c.Z + 0.058f, 0.029f, f, 0.8f);
                        g.Hole(P(c.X, c.Y, c.Z + 0.058f), Vector3.UnitZ, 0.0235f, new Finish(0xFFF6D0), 14);
                        g.Pipe(c.X, c.Y, c.Z - 0.024f, c.Z - 0.017f, 0.0165f, Rubber.Shade(1.5f), 0.3f);
                        for (int r = 0; r < 3 && g.Fine; r++) g.Ring(P(c.X, c.Y, c.Z - 0.004f + r * 0.009f), 0.01f, 0.0114f, 0.004f, f.Shade(0.7f), 0f, 14);
                        break;
                    case AttachmentKind.Laser:
                        g.Box(c.X, c.Y, c.Z + 0.01f, 0.024f, 0.024f, 0.048f, f, 0.7f, 0.003f);
                        g.Pipe(c.X, c.Y, c.Z + 0.032f, c.Z + 0.038f, 0.012f, Steel, 0.2f);
                        g.Hole(P(c.X, c.Y, c.Z + 0.038f), Vector3.UnitZ, 0.008f, new Finish(0xFF3A3A));
                        g.Top(c.X - 0.006f, c.X + 0.006f, c.Z - 0.008f, c.Z + 0.008f, c.Y + 0.012f, Rubber.Shade(1.6f));
                        g.Back(c.X - 0.006f, c.X + 0.006f, c.Y - 0.006f, c.Y + 0.006f, c.Z - 0.014f, new Finish(0xC8A030));
                        break;
                    default:
                        g.Box(c.X, c.Y, c.Z, 0.02f, 0.02f, 0.04f, f, 0.6f, 0.002f);
                        break;
                }
                if (st.Laser) Laser = c + P(0, 0, 0.04f);
            }
        }

        /// <summary>총에 단 총검: 총구 아래 앞으로 뻗은 날.</summary>
        void Bayonet(ItemDefinition knife, float my, float z)
        {
            float len = Math.Clamp(knife.Melee?.Length ?? 0.32f, 0.15f, 0.45f);
            float y = my - (Suppressed ? 0.042f : 0.03f); // 굵은 소음기 통 아래로 날이 지나가게 내린다
            var grip = new Finish(Finish.Hex(knife.Color), 0.15f, 0.2f);
            g.Ring(P(0, my, z - 0.012f), 0.0105f, 0.0155f, 0.01f, Steel, 0.3f, 12);
            g.Box(0, (my + y) * 0.5f - 0.004f, z - 0.02f, 0.012f, my - y, 0.026f, Steel, 0.3f, 0.0015f);
            g.Box(0, y, z - 0.035f, 0.021f, 0.022f, 0.075f, grip, 0.9f, 0.003f);
            g.Box(0, y + 0.004f, z + 0.005f, 0.018f, 0.036f, 0.006f, Steel, 0.4f, 0.0012f);
            Blade(z + 0.006f, z + len, y, 0.026f);
        }

        /// <summary>앞으로 뻗은 날: 등은 두껍고 배는 얇으며, 가운데에 홈이 있다.</summary>
        void Blade(float z0, float z1, float y, float h)
        {
            float tip = h * 1.5f;
            g.Side(0.0055f, 0.0018f, new Finish(0xB9BBC0, 1f, 1f), 0.4f, 0f, z0, y - h * 0.5f, z1 - tip, y - h * 0.5f, z1 - tip * 0.35f, y - h * 0.18f, z1, y + h * 0.28f, z1 - tip * 0.5f, y + h * 0.5f, z0, y + h * 0.5f);
            for (int s = -1; s <= 1; s += 2) g.Mark(s, 0.00275f, z0 + 0.008f, z1 - tip * 1.4f, y + h * 0.1f, y + h * 0.26f, new Finish(0x7C7E84, 0.6f, 1f));
        }

        // ── 조준기 ─────────────────────────────

        /// <summary>조준기를 놓고 조준선 높이를 정한다. 무배율 조준기와 본디 달린 가늠자는 들여다보는 길이 뚫려 있다.</summary>
        void Sights(AttachmentStats st, float frontZ)
        {
            float oy = Place.OpticY, oz = Place.OpticZ, my = Place.MuzzleY;
            bool lid = Form == GunForm.Lmg; // 윗덮개에 얹힌 것은 덮개와 함께 열린다
            if (lid) g.To(GearPart.Action);
            if (st == null) { NotchSight(oy, frontZ, oy + 0.022f); return; }
            float y = oy + 0.03f, zoom = WeaponRules.ZoomOf(st);
            if (st.Kind == AttachmentKind.IronSight)
            {
                SightY = y = oy + 0.024f;
                g.Box(0, oy + 0.003f, oz, 0.021f, 0.011f, 0.026f, Black, 0.5f, 0.0015f);
                g.Box(0, oy + 0.0095f, oz, 0.012f, 0.006f, 0.01f, Black, 0.3f);
                g.Ring(P(0, y, oz), 0.0075f, 0.0112f, 0.0055f, Black, 0.4f, g.Fine ? 20 : 10);
                g.Pin(0.0105f, 0.017f, oy + 0.004f, oz, 0.011f, Steel, 0.2f, 10);
                g.To(GearPart.Body);
                FrontTower(frontZ, y - 0.008f);
                g.Box(0, y - 0.004f, frontZ, 0.0026f, 0.008f, 0.003f, Black, 0.15f);
                for (int s = -1; s <= 1; s += 2) g.Box(0.012f * s, y - 0.002f, frontZ, 0.0025f, 0.018f, 0.01f, Black, 0.3f);
                return;
            }
            SightY = y;
            int n = g.Fine ? 18 : 8;
            if (zoom > 1f)
            {
                // 배율 조준경: 배율이 높을수록 길고 앞알이 굵다
                float big = Math.Clamp(MathF.Log(zoom, 2f) / 4f, 0f, 1f);
                float len = 0.05f + 0.12f * big, front = 0.038f + 0.018f * big, h = len * 0.5f;
                for (int s = -1; s <= 1; s += 2)
                {
                    float z = oz + s * MathF.Max(0.012f, h * 0.55f);
                    g.Box(0, oy + 0.005f, z, 0.022f, 0.012f, 0.012f, Black, 0.5f, 0.0015f);
                    g.Ring(P(0, y, z), 0.0155f, 0.0192f, 0.01f, Black, 0.4f, n);
                    g.Screw(1, 0.0185f, y, z, 0.005f, Bright);
                }
                g.Pipe(0, y, oz - h, oz + h, 0.032f, Black, 1f, n);
                g.Tube(P(0, y, oz + h - 0.008f), P(0, y, oz + h + 0.006f), 0.032f, front, Black, 0.8f, n);
                g.Pipe(0, y, oz + h + 0.005f, oz + h + 0.035f, front, Black, 1f, n);
                g.Hole(P(0, y, oz + h + 0.035f), Vector3.UnitZ, front * 0.84f, Glass, n);
                g.Tube(P(0, y, oz - h - 0.004f), P(0, y, oz - h + 0.01f), 0.04f, 0.032f, Black, 0.8f, n);
                g.Pipe(0, y, oz - h - 0.03f, oz - h - 0.003f, 0.04f, Rubber.Shade(1.2f), 1f, n);
                g.Hole(P(0, y, oz - h - 0.03f), -Vector3.UnitZ, 0.031f, Glass.Shade(0.35f), n);
                // 위와 오른쪽의 조절 꼭지
                g.Tube(P(0, y + 0.012f, oz), P(0, y + 0.027f, oz), 0.017f, 0.0155f, Steel, 0.5f);
                g.Tube(P(0.012f, y, oz), P(0.0265f, y, oz), 0.017f, 0.0155f, Steel, 0.5f);
                if (g.Fine) for (int i = 0; i < 3; i++) g.Ring(P(0, y, oz - h - 0.008f - i * 0.006f), 0.019f, 0.0208f, 0.0025f, Dark, 0f, n);
                if (zoom >= 8f) g.Tube(P(-0.012f, y, oz), P(-0.0245f, y, oz), 0.0185f, 0.0175f, Steel, 0.4f);
                g.To(GearPart.Body);
                return;
            }
            if (st.Kind == AttachmentKind.Holo)
            {
                // 홀로그램: 넓은 몸통 위에 네모난 창틀과 그것을 감싼 지붕
                g.Side(0.037f, 0.0025f, Black, 0.6f, 0f, oz - 0.0375f, oy - 0.001f, oz + 0.0375f, oy - 0.001f, oz + 0.0375f, oy + 0.011f, oz + 0.03f, oy + 0.013f, oz - 0.03f, oy + 0.013f, oz - 0.0375f, oy + 0.008f);
                for (int s = -1; s <= 1; s += 2)
                {
                    g.Side(0.004f, 0.001f, Black, 0.4f, 0.0205f * s, oz - 0.006f, oy + 0.004f, oz + 0.032f, oy + 0.004f, oz + 0.03f, y + 0.018f, oz - 0.0015f, y + 0.018f);
                    g.Screw(s, 0.0225f, oy + 0.014f, oz + 0.02f, 0.006f, Bright);
                    g.Mark(s, 0.0185f, oz - 0.03f, oz - 0.012f, oy + 0.001f, oy + 0.008f, Rubber.Shade(1.5f), 0.002f);
                }
                g.Box(0, y + 0.0185f, oz + 0.0145f, 0.045f, 0.004f, 0.034f, Black, 0.4f, 0.001f);
                for (int i = 0; i < 2; i++) { g.Back(-0.011f + i * 0.014f, -0.003f + i * 0.014f, oy + 0.001f, oy + 0.006f, oz - 0.0375f, Rubber.Shade(1.9f)); }
                g.Pin(-0.026f, -0.016f, oy + 0.001f, oz - 0.014f, 0.01f, Steel, 0.2f, 10);
                g.To(GearPart.Body);
                return;
            }
            // 레드닷: 받침 위의 짧고 뚫린 둥근 통
            g.Box(0, oy + 0.004f, oz, 0.0225f, 0.013f, 0.036f, Black, 0.5f, 0.0015f);
            g.Ring(P(0, y, oz), 0.0155f, 0.0185f, 0.04f, Black, 0.4f, g.Fine ? 24 : 10);
            g.Ring(P(0, y, oz - 0.019f), 0.0155f, 0.0193f, 0.005f, Rubber.Shade(1.3f), 0.2f, g.Fine ? 24 : 10);
            g.Ring(P(0, y, oz + 0.0185f), 0.0155f, 0.0195f, 0.006f, Steel, 0.2f, g.Fine ? 24 : 10);
            g.Pin(0.016f, 0.0245f, y - 0.003f, oz, 0.0125f, Steel, 0.3f, 12); // 밝기 꼭지
            g.Pin(0.009f, 0.0155f, oy + 0.003f, oz - 0.008f, 0.008f, Bright, 0.1f);
            g.To(GearPart.Body);
        }

        /// <summary>가늠쇠를 받치는 기둥: 총열을 감싼 고리에서 위로 좁아진다.</summary>
        void FrontTower(float z, float top)
        {
            float my = Place.MuzzleY, half = Form == GunForm.Shotgun ? 0.0165f : Long ? 0.0125f : 0.006f;
            float from = MathF.Min(my + half - 0.003f, top - 0.002f);
            if (Long) g.Pipe(0, my, z - 0.009f, z + 0.009f, half * 2f + 0.003f, Steel, 0.5f);
            g.Side(0.0105f, 0.0012f, Black, 0.5f, 0f, z - 0.0085f, from, z + 0.0095f, from, z + 0.0055f, top, z - 0.0055f, top);
        }

        /// <summary>총에 본디 달린 가늠자: 뒤는 홈 파인 가늠자, 앞은 가늠쇠 하나. 조준선은 홈 가운데와 가늠쇠 끝을 지난다.</summary>
        void NotchSight(float oy, float frontZ, float y)
        {
            SightY = y;
            float z = Long ? Place.OpticZ : -0.02f; // 권총은 미끄럼쇠 뒤쪽에 (조준선은 같다)
            if (!Long) { g.To(GearPart.Sight); Motion.SightBase = 0.0475f; }
            float low = Long ? oy - 0.004f : 0.047f, mid = y - 0.0105f;
            g.Side(0.024f, 0.0015f, Black, 0.3f, 0f, z - 0.0075f, low, z + 0.0085f, low, z + 0.0045f, mid, z - 0.0045f, mid);
            for (int s = -1; s <= 1; s += 2)
            {
                g.Box(0.0085f * s, y - 0.005f, z, 0.007f, 0.011f, 0.006f, Black, 0.2f);
                g.Hole(P(0.0085f * s, y - 0.005f, z - 0.003f), -Vector3.UnitZ, 0.0032f, new Finish(0xDAD8CC), 8); // 어두울 때 맞추는 흰 점
            }
            if (Long) g.Pin(0.011f, 0.0165f, oy + 0.004f, z, 0.0085f, Steel, 0.1f, 10);
            if (Long) g.To(GearPart.Body);
            // 가늠쇠: 기둥 위의 얇은 판, 양옆 귀는 조준선보다 낮다
            if (!Long) frontZ = MathF.Min(frontZ, 0.122f);
            if (Long) FrontTower(frontZ, y - 0.011f);
            float from = Long ? y - 0.0115f : 0.047f;
            g.Box(0, (from + y) * 0.5f, frontZ, 0.004f, y - from, 0.008f, Black, 0.2f);
            g.Back(-0.0011f, 0.0011f, y - 0.0036f, y - 0.0014f, frontZ - 0.004f, Form == GunForm.Shotgun ? Brass : new Finish(0xE8E2C8));
            if (Long)
            {
                // 귀는 눈에서 볼 때 가늠자의 양쪽 기둥 뒤로 숨는 자리에 둔다 (홈 안에는 가늠쇠 하나만 보이게)
                g.Box(0, y - 0.0175f, frontZ, 0.0354f, 0.0055f, 0.012f, Black, 0.3f, 0.0012f);
                for (int s = -1; s <= 1; s += 2)
                    g.Side(0.0028f, 0f, Black, 0.2f, 0.0163f * s, frontZ - 0.006f, y - 0.0165f, frontZ + 0.006f, y - 0.0165f, frontZ + 0.004f, y - 0.002f, frontZ - 0.004f, y - 0.002f);
            }
            g.To(GearPart.Body);
        }
    }
}
