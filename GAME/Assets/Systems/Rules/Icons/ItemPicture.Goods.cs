using System;
using Dollcov.Core.Items;
using Dollcov.Core.Progress;

namespace Dollcov.Core.Icons
{
    /// <summary>탄, 약, 먹을 것, 방어구, 배낭의 그림. 1×1 칸은 74×50 판에 그린다 (칸에서 이름 띠를 뺀 자리의 비율).</summary>
    public static partial class ItemPicture
    {
        const int Brass = 0xD2A23E, Copper = 0xC07844, Lead = 0x8C9098, White = 0xF2F0E8, Skin = 0xF0D9C4, Gold = 0xF0C040, Steel = 0xA9AFB8, Black = 0x3A3C42;

        static IconCanvas Draw(string name, ItemDefinition def, float k)
        {
            if (name.StartsWith("round")) return Rounds(name.Substring(5), k);
            if (name.StartsWith("heart:")) 
            {
                var who = CompanionDatabase.Get(name.Substring(6));
                return Heart(who?.HairColor ?? def.Color, who?.IrisColor ?? 0x30C8F0, k);
            }
            return Goods(name, def, k) ?? Gear(name, def, k) ?? Finds(name, def, k) ?? Decor(name, def, k);
        }

        // ── 탄 ─────────────────────────────

        static IconCanvas Rounds(string what, float k)
        {
            int cut = what.IndexOf(':');
            string cal = what.Substring(0, cut);
            Enum.TryParse(what.Substring(cut + 1), out AmmoKind kind);
            var c = new IconCanvas(74, 52, k);
            Ink shell = Brass, tip = Copper, band = 0;
            bool banded = false;
            switch (kind)
            {
                case AmmoKind.Scrap: shell = 0x7E6A55; tip = 0x6E6A66; break;
                case AmmoKind.ArmorPiercing: shell = 0xB9C0CA; tip = 0x30343E; band = 0x5C93E6; banded = true; break;
                case AmmoKind.Piercing: tip = 0x3FA860; band = 0xE8F0E0; banded = true; break;
                case AmmoKind.Tracer: tip = 0xE8352E; break;
                case AmmoKind.Incendiary: shell = 0xA8643A; tip = 0xFF8A1E; band = 0x40200E; banded = true; break;
                case AmmoKind.Cooling: shell = 0xC9D6E2; tip = 0x58BDF4; break;
            }
            // 구경마다 굵기와 키와 목이 다르다: 권총탄은 짧고 둥글고, 소총탄은 목이 졸리고 끝이 뾰족하다
            bool lone = kind == AmmoKind.Standard || kind == AmmoKind.Scrap || kind == AmmoKind.ArmorPiercing; // 옆에 표시가 없는 탄
            int n = cal == "762" || cal == "9" && !lone ? 2 : 3;
            float w = cal == "9" ? 15f : cal == "762" ? 16.5f : 11f, gap = cal == "9" ? 2.5f : 3f, h = cal == "9" ? 31f : cal == "762" ? 49f : 45f;
            for (int i = 0; i < n; i++)
            {
                float x = 2f + w * 0.5f + i * (w + gap), low = 50f, tall = h;
                if (kind == AmmoKind.Scrap) { tall -= i == 1 ? 5f : i * 1.5f; c.Turn(i == 2 || n == 2 && i == 1 ? 9f : 0f, x, low); }
                Round(c, x, low, w, tall, cal != "9", shell.Dim(kind == AmmoKind.Scrap && i == 1 ? 1.25f : 1f), tip, band, banded);
                if (kind == AmmoKind.Scrap) c.Oval(x - 1f, low - 11f, w * 0.24f, 3f, Ink.Of(0x4E6A58).Alpha(0.8f).On); // 녹
                c.Turn();
            }
            float ex = n * (w + gap) + 2f;
            switch (kind)
            {
                case AmmoKind.Incendiary: Flame(c, ex + 9f, 24f, 1f); break;
                case AmmoKind.Cooling: Flake(c, ex + 9.5f, 12f, 8.5f); break;
                case AmmoKind.Tracer: // 빛나며 날아가는 궤적
                    c.Line(ex + 1f, 25f, ex + 13f, 6f, 1f, 5f, Ink.Of(0xFF6A3A).Alpha(0.9f));
                    c.Oval(ex + 13.5f, 5.5f, 4f, 4f, 0xFFF0B0);
                    break;
                case AmmoKind.Piercing: // 판을 뚫고 나간 화살
                    c.Box(ex + 6f, 2f, ex + 10f, 24f, 1f, Ink.Of(Steel).Bevel(1.5f));
                    c.Line(ex, 13f, ex + 15f, 13f, 3.4f, 3.4f, 0x6BE08C);
                    c.Poly(0.5f, 0x6BE08C, ex + 12f, 7f, ex + 20f, 13f, ex + 12f, 19f);
                    break;
            }
            return c;
        }

        static void Round(IconCanvas c, float x, float low, float w, float h, bool rifle, Ink shell, Ink tip, Ink band, bool banded)
        {
            float r = w * 0.5f, top = low - h;
            if (rifle)
            {
                float neck = r * 0.66f, body = low - h * 0.56f, collar = low - h * 0.68f;
                c.Poly(0.6f, tip.Column(0.6f), x - neck + 0.6f, collar + 2f, x - neck + 0.6f, top + h * 0.17f, x - neck * 0.5f, top + h * 0.06f, x, top + 0.6f, x + neck * 0.5f, top + h * 0.06f, x + neck - 0.6f, top + h * 0.17f, x + neck - 0.6f, collar + 2f);
                if (banded) c.Box(x - neck, collar - h * 0.11f, x + neck, collar - h * 0.045f, 0f, band.Column());
                c.Poly(0f, shell.Column(0.8f), x - r, low - 1f, x - r, body, x - neck - 0.5f, collar, x + neck + 0.5f, collar, x + r, body, x + r, low - 1f);
            }
            else
            {
                float mouth = low - h * 0.58f;
                c.Oval(x, mouth, r * 0.88f, mouth - top, tip.Ball(0.7f));
                if (banded) c.Box(x - r * 0.84f, mouth - 5f, x + r * 0.84f, mouth - 2.2f, 0f, band.Column());
                c.Box(x - r, mouth, x + r, low - 1f, 0.8f, shell.Column(0.8f));
            }
            c.Box(x - r, low - 6.2f, x + r, low - 4.6f, 0f, shell.Dim(0.45f)); // 뇌관 쪽 홈
            c.Box(x - r - 0.5f, low - 4.6f, x + r + 0.5f, low, 0.8f, shell.Dim(1.08f).Column(0.8f));
        }

        static void Flame(IconCanvas c, float x, float low, float s)
        {
            c.Poly(1.2f * s, 0xF2561D, x - 7f * s, low - 7f * s, x - 5f * s, low - 13f * s, x - 2.5f * s, low - 10.5f * s, x + 0.5f * s, low - 21f * s, x + 5f * s, low - 13.5f * s, x + 7f * s, low - 7f * s, x + 4f * s, low - 1.5f * s, x - 4f * s, low - 1.5f * s);
            c.Poly(1f * s, 0xFFD34A, x - 3f * s, low - 5f * s, x + 0.5f * s, low - 12f * s, x + 3.4f * s, low - 5f * s, x + 1.5f * s, low - 2f * s, x - 1.5f * s, low - 2f * s);
        }

        static void Flake(IconCanvas c, float x, float y, float r)
        {
            for (int i = 0; i < 3; i++)
            {
                c.Turn(i * 60f, x, y);
                c.Line(x, y - r, x, y + r, 2.6f, 2.6f, 0xC8F0FF);
                for (int s = -1; s <= 1; s += 2) c.Path(1.8f, 0xC8F0FF, x - 3f, y + s * (r - 0.5f), x, y + s * (r - 3.8f), x + 3f, y + s * (r - 0.5f));
            }
            c.Turn();
        }

        /// <summary>산탄총 탄: 색 통과 놋쇠 밑동.</summary>
        static void Shell(IconCanvas c, float x, float low, float w, float h, Ink tube, bool slug)
        {
            float r = w * 0.5f;
            if (slug) c.Oval(x, low - h + 7f, r * 0.72f, 8f, Ink.Of(0xB4B8C0).Ball(0.8f));
            c.Box(x - r, low - h + (slug ? 6f : 0f), x + r, low - 8f, 1.6f, tube.Column(0.5f));
            if (!slug) c.Box(x - r + 1.5f, low - h + 1.2f, x + r - 1.5f, low - h + 3.6f, 1f, tube.Dim(0.55f));
            c.Box(x - r - 0.6f, low - 12f, x + r + 0.6f, low, 1f, Ink.Of(Brass).Column(0.9f));
            c.Box(x - r - 0.6f, low - 4f, x + r + 0.6f, low - 2.8f, 0f, 0x80601E);
        }

        // ── 약과 먹을 것과 입는 것 ─────────────────────────────

        static void Cross(IconCanvas c, float x, float y, float r, Ink k)
        {
            float t = r * 0.36f;
            c.Box(x - t, y - r, x + t, y + r, 0.5f, k); c.Box(x - r, y - t, x + r, y + t, 0.5f, k);
        }

        /// <summary>그릇: 타원 입과 둥근 몸.</summary>
        static void Bowl(IconCanvas c, float x, float y, float rx, float ry, float deep, Ink k, Ink food)
        {
            c.Poly(3f, k.Bevel(6f, 0.3f), x - rx + 3f, y, x - rx * 0.62f, y + deep - 3f, x + rx * 0.62f, y + deep - 3f, x + rx - 3f, y);
            c.Oval(x, y, rx, ry, k.Dim(1.15f));
            c.Oval(x, y, rx - 3f, ry - 2f, food);
        }

        static void Steam(IconCanvas c, float x, float low, float h)
        {
            c.Path(2.4f, Ink.Of(0xF4F4F4).Alpha(0.75f), x, low, x - 2.5f, low - h * 0.25f, x + 1.5f, low - h * 0.6f, x - 1f, low - h);
        }

        static void Plate(IconCanvas c, float x, float y, float rx, float ry, Ink k)
        {
            c.Oval(x, y + 2.5f, rx, ry, k.Dim(0.72f));
            c.Oval(x, y, rx, ry, k.Bevel(3f, 0.3f));
            c.Oval(x, y, rx * 0.72f, ry * 0.7f, k.Dim(0.9f));
        }

        static void Leaf(IconCanvas c, float x, float y, float l, float w, float turn, Ink k)
        {
            c.Turn(turn, x, y);
            c.Poly(0.6f, k.Bevel(w * 0.45f), x, y, x - w * 0.5f, y - l * 0.35f, x - w * 0.38f, y - l * 0.7f, x, y - l, x + w * 0.38f, y - l * 0.7f, x + w * 0.5f, y - l * 0.35f);
            c.Line(x, y - 1f, x, y - l * 0.8f, 1.2f, 0.6f, k.Dim(0.62f));
            c.Turn();
        }

        static IconCanvas Goods(string name, ItemDefinition def, float k)
        {
            IconCanvas c;
            Ink col = def.Color;
            switch (name)
            {
                case "shell":
                    c = new IconCanvas(74, 52, k);
                    for (int i = 0; i < 3; i++) Shell(c, 12f + i * 19f, 50f, 16f, 46f, Ink.Of(0xD03A34), false);
                    return c;
                case "slug":
                    c = new IconCanvas(74, 52, k);
                    for (int i = 0; i < 3; i++) Shell(c, 12f + i * 19f, 50f, 16f, 48f, Ink.Of(0x3BA344), true);
                    return c;
                case "grenade40":
                    c = new IconCanvas(74, 52, k);
                    for (int i = 0; i < 2; i++)
                    {
                        float x = 17f + i * 29f;
                        c.Oval(x, 20f, 11f, 18f, Ink.Of(0xE0B83C).Ball(0.5f));
                        c.Box(x - 12f, 18f, x + 12f, 32f, 1f, Ink.Of(0x76803E).Column(0.3f));
                        c.Box(x - 12f, 21f, x + 12f, 23.5f, 0f, Ink.Of(0xE8E0B0).Column());
                        c.Box(x - 11f, 31f, x + 11f, 50f, 1f, Ink.Of(0xC9CDD2).Column(0.8f));
                        c.Box(x - 12f, 45f, x + 12f, 50f, 1f, Ink.Of(0xB0B4BA).Column(0.8f));
                    }
                    return c;

                // ── 약 ──
                case "bandage": // 풀린 끝이 늘어진 두루마리
                    c = new IconCanvas(74, 52, k);
                    c.Poly(1f, Ink.Of(0xE2DDCC).Bevel(2f), 26f, 40f, 66f, 40f, 71f, 48f, 26f, 49f);
                    c.Box(8f, 8f, 50f, 49f, 4f, Ink.Of(White).Bar(0.1f));
                    for (int i = 0; i < 3; i++) c.Line(13f, 17f + i * 9f, 49f, 15f + i * 9f, 1f, 1f, Ink.Of(0xBDB7A4).On);
                    c.Oval(10f, 28.5f, 7.5f, 20.5f, Ink.Of(0xDAD4C2));
                    c.Oval(10f, 28.5f, 5f, 14f, 0xB4AD98); c.Oval(10f, 28.5f, 2.6f, 7.5f, 0x6E6858);
                    Cross(c, 33f, 28f, 8.5f, Ink.Of(0xD8403C).On);
                    return c;
                case "tourniquet": // 검은 띠와 감는 막대, 주황 끝
                    c = new IconCanvas(74, 52, k);
                    c.Arc(30f, 29f, 17f, 9f, 0f, 360f, Ink.Of(0x4A4D55).Bevel(3f));
                    c.Arc(30f, 29f, 17f, 1.4f, 0f, 360f, 0x8A8E98);
                    c.Line(40f, 44f, 68f, 47f, 9f, 9f, Ink.Of(0x4A4D55).Bevel(3f));
                    c.Box(60f, 42f, 72f, 51f, 2f, Ink.Of(0xF08A28).Bevel(2f));
                    c.Box(18f, 6f, 42f, 18f, 2f, Ink.Of(0xF08A28).Bevel(3f));
                    c.Line(7f, 16f, 53f, 7f, 5.5f, 5.5f, Ink.Of(0xD5D9DE).Bevel(2.6f, 0.4f));
                    return c;
                case "splint": // 나무판 둘을 붕대로 동여맸다
                    c = new IconCanvas(74, 52, k);
                    c.Turn(-14f, 37f, 26f);
                    for (int i = 0; i < 2; i++)
                    {
                        c.Box(3f, 9f + i * 18f, 71f, 24f + i * 18f, 5f, Ink.Of(0xD29C5C).Bevel(3f));
                        c.Path(1f, Ink.Of(0xA06E38).On, 6f, 14f + i * 18f, 30f, 15.5f + i * 18f, 68f, 14f + i * 18f);
                        c.Path(1f, Ink.Of(0xA06E38).On, 6f, 19f + i * 18f, 40f, 18f + i * 18f, 68f, 19.5f + i * 18f);
                    }
                    for (int i = 0; i < 2; i++) { c.Box(15f + i * 30f, 5.5f, 28f + i * 30f, 46f, 2f, Ink.Of(White).Bar()); c.Line(16f + i * 30f, 18f, 27f + i * 30f, 15f, 1f, 1f, 0xB8B2A0); c.Line(16f + i * 30f, 34f, 27f + i * 30f, 31f, 1f, 1f, 0xB8B2A0); }
                    c.Turn();
                    return c;
                case "medkit":
                    c = new IconCanvas(52, 74, k);
                    c.Arc(26f, 12f, 9f, 4.5f, 180f, 360f, Ink.Of(0x8E1E1E).Bevel(2f));
                    c.Box(2f, 12f, 50f, 72f, 6f, col.Mix(0xE03A36, 0.6f).Bevel(4f, 0.3f));
                    c.Box(2f, 27f, 50f, 29f, 0f, Ink.Of(0x7A1818).On);
                    c.Box(9f, 24f, 15f, 32f, 1f, Ink.Of(Steel).Bevel(1.5f)); c.Box(37f, 24f, 43f, 32f, 1f, Ink.Of(Steel).Bevel(1.5f));
                    c.Oval(26f, 50f, 16f, 16f, White); Cross(c, 26f, 50f, 11f, 0xD83330);
                    return c;
                case "surgery": // 접어 펼친 파란 주머니에 꽂힌 가위·칼·집게
                    c = new IconCanvas(106, 52, k);
                    c.Box(3f, 12f, 103f, 50f, 4f, col.Mix(0x3E8CC8, 0.5f).Bevel(3f));
                    c.Turn(-4f, 20f, 26f); // 수술칼
                    c.Poly(0.6f, Ink.Of(0xE4EAF0).Bevel(2f, 0.8f), 16f, 24f, 15.5f, 10f, 19f, 3f, 23f, 10f, 23f, 24f);
                    c.Box(16f, 23f, 23f, 44f, 1.5f, Ink.Of(0xA8B0BA).Bevel(2f, 0.6f)); c.Turn();
                    for (int s = -1; s <= 1; s += 2) // 가위
                    {
                        c.Line(48f + s * 5f, 30f, 48f - s * 4f, 3f, 5f, 1.6f, Ink.Of(0xD4DAE2).Bevel(1.6f, 0.8f));
                        c.Arc(48f + s * 7f, 37f, 5.2f, 3.4f, 0f, 360f, Ink.Of(0xC2C9D2).Bevel(1.5f, 0.6f));
                    }
                    c.Oval(48f, 22f, 2f, 2f, 0x5A626C);
                    for (int s = -1; s <= 1; s += 2) c.Path(3.6f, Ink.Of(0xD4DAE2).Bevel(1.6f, 0.8f), 79f + s * 1f, 4f, 79f + s * 5.5f, 24f, 79f + s * 2f, 44f); // 집게
                    c.Box(3f, 32f, 103f, 50f, 4f, col.Mix(0x3478B0, 0.5f).Bevel(3f));
                    c.Line(5f, 35f, 101f, 35f, 1.2f, 1.2f, Ink.Of(0xBFE0F8).Alpha(0.8f));
                    Cross(c, 92f, 42.5f, 5.5f, White);
                    return c;
                case "pills": // 알약 통과 흘러나온 알약
                    c = new IconCanvas(74, 52, k);
                    c.Box(8f, 14f, 36f, 50f, 4f, Ink.Of(0xF09030).Column(0.6f));
                    c.Box(5f, 3f, 39f, 15f, 2.5f, Ink.Of(White).Column(0.3f));
                    for (int i = 0; i < 5; i++) c.Box(9f + i * 6f, 4f, 10f + i * 6f, 14f, 0f, 0xC2BEB2);
                    c.Box(8f, 21f, 36f, 42f, 0f, Ink.Of(White).Column(0.1f));
                    Cross(c, 22f, 31.5f, 7f, 0x38A860);
                    c.Turn(-35f, 52f, 41f);
                    c.Box(42f, 36f, 52f, 47f, 5.4f, Ink.Of(0x38B068).Bar(0.7f)); c.Box(52f, 36f, 63f, 47f, 5.4f, Ink.Of(White).Bar(0.7f)); c.Box(48f, 36f, 55.5f, 47f, 0f, Ink.Of(White).Bar(0.7f)); c.Box(47f, 36f, 52f, 47f, 0f, Ink.Of(0x38B068).Bar(0.7f));
                    c.Turn();
                    c.Oval(57f, 20f, 7f, 7f, Ink.Of(White).Ball(0.3f)); c.Line(53f, 20f, 61f, 20f, 1.2f, 1.2f, 0xB0AC9E);
                    return c;
                case "syringe":
                    c = new IconCanvas(74, 52, k);
                    c.Turn(-32f, 37f, 26f);
                    c.Line(52f, 26f, 76f, 26f, 2.4f, 1.2f, 0xD8DEE6);
                    c.Box(48f, 22f, 55f, 30f, 1f, Ink.Of(0x8A94A0).Bar());
                    c.Box(-4f, 24f, 20f, 28f, 0f, Ink.Of(0xD0D6DC).Bar()); c.Box(-6f, 17f, -1f, 35f, 1.5f, Ink.Of(0xF0F2F4).Bevel(2f));
                    c.Box(14f, 15f, 18f, 37f, 1f, Ink.Of(0xF0F2F4).Bevel(2f));
                    c.Box(18f, 18f, 49f, 34f, 2f, Ink.Of(0xE6F4FA).Bar(0.8f));
                    c.Box(27f, 19.5f, 48f, 32.5f, 1f, col.Mix(0x30C8E8, 0.6f).Bar(0.9f));
                    for (int i = 0; i < 4; i++) c.Line(30f + i * 5f, 19f, 30f + i * 5f, 24f, 1.2f, 1.2f, 0x28505E);
                    c.Turn();
                    return c;
                case "nano": // 빛나는 회로가 흐르는 흰 장치
                    c = new IconCanvas(52, 74, k);
                    c.Box(4f, 6f, 48f, 72f, 9f, Ink.Of(0xDDE6EA).Bevel(5f, 0.5f));
                    c.Box(15f, 2f, 37f, 10f, 3f, Ink.Of(0x5A6A72).Bevel(2f));
                    c.Box(10f, 14f, 42f, 46f, 4f, 0x123A38);
                    c.Poly(0f, col.Mix(0x50FFD0, 0.5f), 26f, 18f, 37f, 24f, 37f, 36f, 26f, 42f, 15f, 36f, 15f, 24f);
                    Cross(c, 26f, 30f, 7.5f, 0x0C4A42);
                    for (int i = 0; i < 3; i++) c.Oval(15f + i * 11f, 58f, 3.6f, 3.6f, i == 0 ? Ink.Of(0x3CF0B0) : Ink.Of(0x8CA0A8));
                    return c;

                // ── 먹을 것 ──
                case "bar":
                    c = new IconCanvas(74, 52, k);
                    c.Turn(-16f, 37f, 26f);
                    c.Box(44f, 13f, 70f, 39f, 2f, Ink.Of(0x7A4A28).Bevel(4f, 0.2f)); // 드러난 속
                    for (int i = 0; i < 5; i++) c.Oval(52f + (i * 7) % 14, 18f + i * 4f, 2f, 1.6f, 0xD8A868);
                    c.Poly(0.5f, col.Mix(0xF0A028, 0.6f).Bevel(4f, 0.5f), 4f, 11f, 50f, 11f, 46f, 16f, 51f, 21f, 46f, 26f, 51f, 31f, 46f, 36f, 50f, 41f, 4f, 41f);
                    for (int i = 0; i < 6; i++) c.Poly(0f, Ink.Of(0xF8D890), 4.5f, 11f + i * 5f, 0f, 13.5f + i * 5f, 4.5f, 16f + i * 5f);
                    c.Box(11f, 19f, 41f, 33f, 2f, 0xC83828); c.Poly(0.5f, 0xFFE25A, 29f, 17f, 18f, 27.5f, 25f, 27.5f, 22f, 36f, 34f, 24.5f, 27f, 24.5f);
                    c.Turn();
                    return c;
                case "can": // 고기 그림 이름표의 낮은 통조림
                    c = new IconCanvas(74, 52, k);
                    c.Box(10f, 9f, 64f, 44f, 1f, Ink.Of(0xC4CAD0).Column(0.8f)); c.Oval(37f, 43f, 27f, 7.5f, Ink.Of(0xA8AEB6).Column(0.5f));
                    c.Poly(0f, col.Mix(0xC8402C, 0.65f).Column(0.2f), 10f, 17f, 20f, 20f, 37f, 21.5f, 54f, 20f, 64f, 17f, 64f, 39f, 54f, 42.5f, 37f, 44f, 20f, 42.5f, 10f, 39f);
                    c.Oval(37f, 9.5f, 27f, 7.5f, Ink.Of(0xE2E6EA)); c.Oval(37f, 9.5f, 22f, 5.2f, 0xB4BAC2); c.Oval(37f, 10f, 17f, 3.6f, 0xCDD3D9);
                    c.Arc(45f, 8.5f, 3.4f, 1.8f, 0f, 360f, 0x70767E);
                    c.Oval(33f, 32f, 9.5f, 7.5f, Ink.Of(0xF0B090).Bevel(3f)); c.Line(41f, 32f, 51f, 28f, 4f, 4f, White); c.Oval(51f, 27f, 2.8f, 2.8f, White); c.Oval(31f, 31f, 3f, 2.4f, 0xC8604A);
                    return c;
                case "water":
                    c = new IconCanvas(42, 78, k);
                    c.Box(14f, 2f, 28f, 11f, 2f, Ink.Of(0x2E6FD0).Column(0.4f));
                    c.Poly(2f, col.Mix(0xA8DCF8, 0.7f).Column(0.8f), 16f, 12f, 26f, 12f, 27f, 17f, 36f, 26f, 36f, 74f, 6f, 74f, 6f, 26f, 15f, 17f);
                    c.Box(4f, 34f, 38f, 54f, 0f, Ink.Of(0x2E7CD8).Column(0.3f));
                    c.Poly(1f, White, 21f, 36f, 26f, 44f, 25f, 49f, 21f, 51f, 17f, 49f, 16f, 44f); // 물방울
                    for (int i = 0; i < 2; i++) c.Line(6f, 60f + i * 7f, 36f, 60f + i * 7f, 1.2f, 1.2f, Ink.Of(0x5CA8D8).On);
                    c.Line(10f, 28f, 10f, 72f, 2f, 2f, Ink.Of(0xFFFFFF).Alpha(0.6f).On);
                    return c;
                case "soda":
                    c = new IconCanvas(74, 54, k);
                    c.Box(20f, 4f, 52f, 52f, 5f, Ink.Of(0xC8CCD2).Column(0.9f));
                    c.Box(18f, 9f, 54f, 46f, 2f, col.Mix(0xE03030, 0.5f).Column(0.8f));
                    c.Poly(0.5f, Ink.Of(White).On, 18f, 32f, 30f, 24f, 42f, 29f, 54f, 19f, 54f, 27f, 42f, 37f, 30f, 32f, 18f, 40f);
                    c.Oval(36f, 5.5f, 14f, 3.6f, 0xE8ECF0); c.Oval(38f, 5f, 4f, 1.5f, 0x7E858E);
                    c.Oval(60f, 14f, 3.4f, 3.4f, Ink.Of(0xF8C8C8).Ball()); c.Oval(65f, 5f, 2.4f, 2.4f, Ink.Of(0xF8C8C8).Ball());
                    return c;
                case "bread":
                    c = new IconCanvas(74, 52, k);
                    c.Box(4f, 12f, 70f, 46f, 15f, Ink.Of(0xD08A3E).Bevel(10f, 0.3f));
                    for (int i = 0; i < 3; i++) c.Line(19f + i * 17f, 31f, 26f + i * 17f, 18f, 5f, 5f, Ink.Of(0xF6DCA4));
                    return c;
                case "veg": // 묶은 잎채소와 당근
                    c = new IconCanvas(74, 52, k);
                    c.Turn(38f, 42f, 30f); c.Poly(1f, Ink.Of(0xF08428).Column(0.3f), 37f, 20f, 47f, 20f, 43f, 52f, 41f, 52f); c.Line(38f, 29f, 43f, 30f, 1.2f, 1.2f, 0xB85A14); c.Line(41f, 37f, 45f, 36f, 1.2f, 1.2f, 0xB85A14); c.Turn();
                    Leaf(c, 50f, 24f, 22f, 9f, 20f, 0x4C9C38); Leaf(c, 50f, 24f, 22f, 9f, 55f, 0x5CB044);
                    c.Poly(1f, Ink.Of(0xE8F0D0).Bevel(3f), 12f, 50f, 15f, 32f, 29f, 32f, 32f, 50f);
                    for (int i = 0; i < 4; i++) c.Oval(10f + i * 8f, i == 0 || i == 3 ? 22f : 13f, 9f, 12f, col.Mix(0x58B83C, 0.5f).Dim(i % 2 == 0 ? 0.85f : 1.1f).Bevel(5f));
                    c.Oval(22f, 24f, 9f, 11f, Ink.Of(0x8CD65C).Bevel(5f));
                    c.Box(12f, 35f, 32f, 40f, 1f, 0xC84838);
                    return c;
                case "fruit":
                    c = new IconCanvas(74, 52, k);
                    c.Oval(25f, 33f, 17f, 17f, col.Mix(0xE03A2C, 0.5f).Ball(0.9f)); c.Oval(50f, 36f, 14.5f, 14.5f, Ink.Of(0xF08A30).Ball(0.9f));
                    c.Path(2.6f, 0x6E4420, 25f, 18f, 27f, 10f, 33f, 4f); c.Path(2.4f, 0x6E4420, 50f, 23f, 49f, 14f);
                    Leaf(c, 29f, 11f, 18f, 9f, 75f, 0x5AB040);
                    return c;
                case "herb":
                    c = new IconCanvas(74, 52, k);
                    c.Line(37f, 50f, 37f, 14f, 3f, 2f, 0x2F7448);
                    for (int i = 0; i < 3; i++) { Leaf(c, 37f, 44f - i * 11f, 27f - i * 4f, 11f, -62f + i * 10f, col.Mix(0x3CB878, 0.4f)); Leaf(c, 37f, 44f - i * 11f, 27f - i * 4f, 11f, 62f - i * 10f, col.Mix(0x58D090, 0.4f)); }
                    Leaf(c, 37f, 20f, 18f, 9f, 0f, 0x74E0A0);
                    return c;
                case "spice": // 보랏빛 가루가 든 마개 병
                    c = new IconCanvas(74, 54, k);
                    c.Box(27f, 2f, 47f, 13f, 2f, Ink.Of(0xB58450).Column());
                    c.Box(19f, 12f, 55f, 52f, 7f, Ink.Of(0xDCE8EE).Column(0.9f));
                    c.Poly(3f, col.Mix(0xD040A0, 0.4f).Column(0.3f), 24f, 29f, 35f, 24f, 50f, 30f, 50f, 47f, 24f, 47f);
                    c.Poly(0.5f, 0xFFD860, 37f, 29f, 39.5f, 35f, 46f, 35.5f, 41f, 39.5f, 43f, 46f, 37f, 42.5f, 31f, 46f, 33f, 39.5f, 28f, 35.5f, 34.5f, 35f);
                    c.Line(22.5f, 18f, 22.5f, 46f, 2f, 2f, Ink.Of(0xFFFFFF).Alpha(0.7f));
                    return c;
                case "stirfry": // 프라이팬에 볶은 채소
                    c = new IconCanvas(76, 52, k);
                    c.Line(48f, 24f, 74f, 8f, 6f, 7f, Ink.Of(0x6A4630).Bevel(2f));
                    c.Oval(30f, 34f, 28f, 16f, Ink.Of(0x3C3E44).Bevel(3f, 0.4f)); c.Oval(30f, 31f, 24f, 12f, 0x24262A);
                    c.Oval(20f, 28f, 9f, 6f, Ink.Of(0x6CC044).Ball()); c.Oval(37f, 26f, 9f, 6f, Ink.Of(0x58A838).Ball()); c.Oval(28f, 35f, 10f, 5.5f, Ink.Of(0x98D850).Ball());
                    c.Line(24f, 24f, 32f, 29f, 4.5f, 4.5f, Ink.Of(0xF08428).Bevel(1.5f)); c.Line(38f, 36f, 45f, 32f, 4.5f, 4.5f, Ink.Of(0xF08428).Bevel(1.5f)); c.Oval(15f, 34f, 3.5f, 2.6f, 0xE84838);
                    return c;
                case "garden": // 접시 위의 꽃 장식 요리
                    c = new IconCanvas(100, 52, k);
                    Plate(c, 50f, 34f, 47f, 14f, White);
                    c.Oval(50f, 27f, 23f, 13f, col.Mix(0xF0A050, 0.5f).Ball(0.6f));
                    for (int i = 0; i < 4; i++) Leaf(c, 26f + i * 16f, 36f, 16f, 8f, -60f + i * 40f, i % 2 == 0 ? 0x58B040 : 0x86D058);
                    for (int i = 0; i < 5; i++) { c.Turn(i * 72f, 50f, 15f); c.Oval(50f, 9f, 4f, 5f, 0xF078A8); }
                    c.Turn(); c.Oval(50f, 15f, 3.6f, 3.6f, 0xFFE060);
                    return c;
                case "soup":
                    c = new IconCanvas(52, 74, k);
                    Steam(c, 17f, 30f, 24f); Steam(c, 27f, 28f, 26f); Steam(c, 37f, 30f, 24f);
                    Bowl(c, 26f, 42f, 24f, 9f, 28f, 0x6AA0C8, 0xF0B850);
                    c.Oval(17f, 41f, 4.5f, 3f, 0xF07830); c.Oval(28f, 44f, 4.5f, 2.8f, 0xFFE8B8); c.Oval(36f, 40f, 4f, 2.6f, 0x68B040);
                    return c;
                case "stew": // 손잡이 둘 달린 뚝배기
                    c = new IconCanvas(56, 74, k);
                    Steam(c, 20f, 28f, 22f); Steam(c, 36f, 28f, 22f);
                    c.Box(1f, 43f, 55f, 51f, 3f, Ink.Of(0x3E3432).Bevel(2f));
                    c.Box(5f, 38f, 51f, 72f, 8f, Ink.Of(0x5A4844).Column(0.5f));
                    c.Oval(28f, 39f, 24f, 9f, Ink.Of(0x6E5A54)); c.Oval(28f, 39f, 20f, 6.5f, 0xD8401E);
                    c.Box(14f, 34f, 24f, 41f, 1.5f, Ink.Of(0xF4B8A0).Bevel(2f)); c.Box(30f, 36f, 40f, 43f, 1.5f, Ink.Of(0xF8F0E0).Bevel(2f)); c.Line(24f, 42f, 30f, 35f, 3f, 3f, 0x5CB040);
                    return c;
                case "lunch": // 보자기로 묶은 도시락
                    c = new IconCanvas(74, 54, k);
                    c.Box(7f, 20f, 67f, 52f, 7f, col.Mix(0xE85878, 0.75f).Bevel(5f));
                    for (int i = 0; i < 6; i++) c.Oval(15f + (i * 19) % 48, 29f + (i % 3) * 8.5f, 2.6f, 2.6f, 0xFFE8EC);
                    c.Poly(1.5f, Ink.Of(0xF07890).Bevel(3f), 37f, 21f, 15f, 4f, 11f, 16f); c.Poly(1.5f, Ink.Of(0xF07890).Bevel(3f), 37f, 21f, 59f, 4f, 63f, 16f);
                    c.Oval(37f, 20f, 7f, 6f, Ink.Of(0xD04868).Ball());
                    return c;
                case "meal": // 쟁반에 밥, 국, 반찬
                    c = new IconCanvas(108, 82, k);
                    c.Box(3f, 12f, 105f, 80f, 9f, Ink.Of(0x9A5E34).Bevel(4f, 0.2f)); c.Box(8f, 17f, 100f, 75f, 6f, 0xB87444);
                    c.Oval(50f, 30f, 17f, 10f, Ink.Of(White).Bevel(2f)); c.Oval(43f, 29f, 7f, 5f, 0x62B040); c.Oval(57f, 29f, 7f, 5f, 0xE05838);
                    c.Oval(85f, 30f, 13f, 9f, Ink.Of(White).Bevel(2f)); c.Oval(85f, 29f, 8f, 5f, 0xF2C840);
                    Bowl(c, 31f, 50f, 21f, 8f, 21f, 0xF0F0EA, 0xFFFFFF); c.Oval(31f, 46f, 17f, 9f, Ink.Of(0xFFFFFF).Ball());
                    Bowl(c, 74f, 50f, 20f, 8f, 21f, 0x3A3030, 0xD89040); c.Oval(70f, 49f, 4f, 2.6f, 0xF8F0E0); c.Oval(79f, 51f, 4f, 2.4f, 0x60A840);
                    Steam(c, 31f, 34f, 26f); Steam(c, 74f, 38f, 28f);
                    return c;
                case "feast": // 은쟁반의 통구이와 촛대
                    c = new IconCanvas(108, 84, k);
                    c.Box(84f, 34f, 92f, 64f, 1f, Ink.Of(White).Column()); c.Poly(1f, 0xFFB030, 88f, 18f, 92.5f, 28f, 88f, 33f, 83.5f, 28f); c.Oval(88f, 28f, 2f, 3.5f, 0xFFF0A0); c.Oval(88f, 64f, 10f, 4f, Ink.Of(Gold).Ball());
                    Plate(c, 52f, 66f, 50f, 14f, 0xDCE2E8);
                    for (int i = 0; i < 5; i++) c.Oval(14f + i * 18f, 65f + (i % 2) * 3f, 8f, 5f, i % 2 == 0 ? Ink.Of(0x62B444).Ball() : Ink.Of(0xE8503C).Ball(0.6f));
                    c.Oval(46f, 46f, 31f, 21f, Ink.Of(0xC8742C).Ball(0.8f));
                    c.Line(68f, 46f, 86f, 32f, 15f, 6f, Ink.Of(0xD08034).Bevel(5f, 0.6f)); c.Line(85f, 33f, 92f, 27f, 4f, 4f, White); c.Oval(93f, 25f, 3.4f, 3.4f, White);
                    c.Oval(36f, 50f, 15f, 9f, Ink.Of(0xB4601E).Ball(0.6f));
                    return c;

                // ── 입는 것 ──
                // 모양과 빛깔은 입은 모습(WornShape)과 맞춘다
                case "helmet1": // 귀덮개를 접어 올린 누빈 챙 모자
                    c = new IconCanvas(106, 78, k);
                    c.Poly(3f, col.Mix(0x8C8C62, 0.55f).Bevel(14f, 0.1f), 14f, 54f, 15f, 34f, 24f, 16f, 40f, 7f, 58f, 7f, 74f, 16f, 83f, 34f, 84f, 54f);
                    for (int i = 0; i < 4; i++) { float x = 26f + i * 15.5f; c.Path(1.6f, Ink.Of(0xD9C79A).Alpha(0.75f).On, 49f + (x - 49f) * 0.25f, 7f, 49f + (x - 49f) * 0.8f, 24f, x, 50f); }
                    c.Poly(3f, col.Mix(0x7A7A54, 0.55f).Bevel(3f), 52f, 50f, 88f, 50f, 103f, 60f, 101f, 65f, 78f, 61f, 52f, 61f); // 챙
                    c.Box(9f, 42f, 50f, 64f, 7f, Ink.Of(0xE2D4B0).Bevel(5f)); c.Box(13f, 46f, 46f, 60f, 5f, Ink.Of(0xD0BE94).Bevel(3f)); // 털 안감
                    c.Oval(49f, 6f, 4f, 3f, 0xA89A6E); c.Box(60f, 33f, 73f, 44f, 2f, Ink.Of(0xB85C42).Bevel(2f));
                    return c;
                case "helmet2": // 천을 씌운 철모와 이마에 올린 보안경
                    c = new IconCanvas(106, 78, k);
                    c.Path(3.6f, 0x3A3A30, 28f, 54f, 42f, 74f, 64f, 73f, 76f, 54f);
                    c.Poly(3f, col.Mix(0x6E7C58, 0.6f).Bevel(16f, 0.2f), 8f, 54f, 10f, 34f, 22f, 15f, 42f, 5f, 60f, 5f, 80f, 15f, 92f, 34f, 97f, 54f);
                    c.Poly(2f, col.Mix(0xA89060, 0.6f).Bevel(3f), 24f, 20f, 38f, 15f, 41f, 27f, 28f, 31f); // 기운 자리
                    c.Box(6f, 50f, 99f, 57f, 3f, Ink.Of(0x3A3A30).Bevel(2f)); c.Box(9f, 41f, 60f, 46f, 1f, Ink.Of(0x4A4A3A).On); c.Box(28f, 37f, 38f, 50f, 2f, Ink.Of(0xB8A070).Bevel(2f));
                    c.Box(54f, 25f, 97f, 46f, 9f, Ink.Of(0x6A5238).Bevel(3f)); c.Box(58f, 29f, 74f, 42f, 5f, Ink.Of(0xF0A838).Bevel(3f, 0.9f)); c.Box(77f, 29f, 93f, 42f, 5f, Ink.Of(0xF0A838).Bevel(3f, 0.9f));
                    return c;
                case "helmet3": // 덧판과 귀마개와 레일, 이마 위로 올린 가리개
                {
                    Ink body = col.Mix(0x66706C, 0.6f), dark = 0x33373A;
                    c = new IconCanvas(106, 82, k);
                    c.Path(4f, dark, 30f, 58f, 44f, 79f, 70f, 78f, 82f, 52f);
                    c.Poly(3f, body.Bevel(14f, 0.3f), 8f, 48f, 10f, 30f, 23f, 13f, 43f, 6f, 62f, 7f, 80f, 15f, 91f, 32f, 94f, 49f, 77f, 50f, 68f, 54f, 65f, 68f, 30f, 68f, 24f, 58f, 9f, 58f);
                    c.Poly(3f, body.Dim(1.2f).Bevel(4f, 0.4f), 20f, 17f, 42f, 5f, 62f, 5f, 74f, 12f, 64f, 15f, 44f, 15f, 26f, 24f); // 정수리 덧판
                    c.Box(20f, 33f, 62f, 40f, 1.5f, dark.Bevel(2f)); for (int i = 0; i < 4; i++) c.Box(24f + i * 9f, 34.5f, 29f + i * 9f, 38.5f, 0.5f, dark.Dim(1.9f));
                    c.Oval(46f, 56f, 13f, 13f, dark.Bevel(4f, 0.3f)); c.Oval(46f, 56f, 7f, 7f, dark.Dim(1.7f).Bevel(2f)); c.Box(42f, 54.5f, 50f, 57.5f, 0.5f, 0xC8A030);
                    c.Poly(3f, Ink.Of(0x5E93AC).Bevel(5f, 0.9f), 68f, 14f, 94f, 20f, 102f, 40f, 72f, 40f); c.Line(77f, 19f, 81f, 35f, 3f, 2f, Ink.Of(0xD8F4FF).Alpha(0.8f).On); // 올린 가리개
                    c.Poly(2f, dark.Bevel(2f), 68f, 40f, 102f, 40f, 102f, 46f, 68f, 46f); c.Oval(68f, 42f, 5f, 5f, Ink.Of(0x8A8C8E).Ball(0.5f));
                    return c;
                }
                case "vest1": // 누빈 조끼
                case "vest2": // 판과 탄창 주머니
                case "vest3": // 목 보호대와 어깨 덮개
                {
                    int lv = name[4] - '0';
                    Ink cloth = col.Mix(lv == 1 ? 0x8C9468 : lv == 2 ? 0x5C7454 : 0x56605A, 0.65f), strap = cloth.Dim(0.62f), plate = lv == 3 ? Ink.Of(0x77807C) : cloth.Dim(1.12f);
                    c = new IconCanvas(118, 116, k);
                    if (lv == 3) for (int s = -1; s <= 1; s += 2) c.Poly(5f, cloth.Dim(0.9f).Bevel(7f), 59f + s * 30f, 16f, 59f + s * 49f, 24f, 59f + s * 52f, 46f, 59f + s * 38f, 47f);
                    c.Poly(3f, strap.Bevel(3f), 30f, 8f, 88f, 8f, 84f, 34f, 34f, 34f); // 안쪽 등판
                    c.Oval(59f, 6f, 17f, 13f, Ink.Hole);
                    c.Poly(4f, cloth.Bevel(6f), 24f, 10f, 40f, 7f, 45f, 26f, 73f, 26f, 78f, 7f, 94f, 10f, 92f, 40f, 101f, 52f, 101f, 104f, 17f, 104f, 17f, 52f, 26f, 40f);
                    if (lv == 1)
                    {
                        for (int i = 0; i < 9; i++) c.Path(1.5f, strap.Alpha(0.7f).On, 23f + i * 9f, 14f, 23f + i * 9f, 106f); // 누빈 골
                        c.Box(55f, 26f, 63f, 108f, 1f, Ink.Of(0xC2A878).Bevel(2f));
                        for (int i = 0; i < 5; i++) c.Box(51f, 33f + i * 15f, 67f, 38f + i * 15f, 2.5f, Ink.Of(0x7A5030).Bevel(2f, 0.3f)); // 나무 단추
                        for (int s = -1; s <= 1; s += 2) { c.Box(59f + s * 25f - 13f, 72f, 59f + s * 25f + 13f, 98f, 3f, cloth.Mix(0x9A8A58, 0.4f).Bevel(3f)); c.Box(59f + s * 25f - 14f, 70f, 59f + s * 25f + 14f, 79f, 2f, cloth.Dim(0.85f).Bevel(2f)); c.Path(2.6f, 0xC2A878, 59f + s * 44f, 62f, 59f + s * 39f, 66f, 59f + s * 44f, 70f); }
                        c.Box(70f, 42f, 91f, 58f, 2f, cloth.Mix(0x9A8A58, 0.4f).Bevel(3f));
                        return c;
                    }
                    c.Poly(3f, plate.Bevel(5f, lv == 3 ? 0.5f : 0.1f), 37f, 32f, 81f, 32f, 87f, 42f, 87f, 64f, 31f, 64f, 31f, 42f);
                    for (int s = -1; s <= 1; s += 2) { c.Box(59f + s * 27f - 6f, 9f, 59f + s * 27f + 6f, 32f, 1.5f, strap.Bevel(2f)); c.Box(59f + s * 27f - 7.5f, 22f, 59f + s * 27f + 7.5f, 28f, 1.5f, 0x26282A); }
                    if (lv == 2)
                    {
                        for (int i = 0; i < 2; i++) c.Box(34f, 48f + i * 8f, 84f, 51f + i * 8f, 0f, Ink.Of(0x8F8A62));
                        c.Box(38f, 37f, 55f, 45f, 1f, Ink.Of(0xD8D2BE).Bevel(1.5f)); c.Box(66f, 34f, 79f, 57f, 2f, Ink.Of(0x2C2E30).Bevel(2f)); c.Box(69f, 38f, 76f, 43f, 0.5f, 0x8FB0A0); c.Line(76f, 35f, 77f, 20f, 2f, 1.6f, 0x2C2E30); // 이름표와 무전기
                        for (int i = 0; i < 3; i++) { float x = 33f + i * 26f; c.Box(x - 11f, 70f, x + 11f, 102f, 2f, cloth.Dim(1.15f).Bevel(3f)); c.Box(x - 6f, 64f, x + 6f, 74f, 1f, Ink.Of(0x34363A).Bevel(2f)); c.Box(x - 11.5f, 76f, x + 11.5f, 83f, 1.5f, strap.Bevel(1.5f)); }
                        return c;
                    }
                    c.Box(37f, 38f, 54f, 46f, 1f, Ink.Of(0xC8A030).Bevel(1.5f)); c.Box(67f, 35f, 80f, 58f, 2f, Ink.Of(0x2C2E30).Bevel(2f)); c.Box(70f, 39f, 77f, 44f, 0.5f, 0x8FB0A0); // 노란 표식과 무전기
                    c.Poly(4f, cloth.Dim(1.15f).Bevel(4f), 40f, 1f + 9f, 48f, 22f, 70f, 22f, 78f, 10f, 76f, 24f, 68f, 31f, 50f, 31f, 42f, 24f); // 목 가리개
                    for (int i = 0; i < 4; i++) { float x = 29f + i * 20f; c.Box(x - 9f, 69f, x + 9f, 90f, 2f, Ink.Of(0x626C68).Bevel(3f)); c.Box(x - 9.5f, 73f, x + 9.5f, 78f, 1f, strap); }
                    c.Poly(4f, plate.Bevel(5f, 0.5f), 36f, 95f, 82f, 95f, 74f, 111f, 44f, 111f);
                    return c;
                }
                case "boots1": // 발목이 낮고 밑창이 두꺼운 달리기 신발
                case "boots2": // 끈을 정강이 절반까지 맨 가죽 군화
                case "boots3": // 정강이 덮개와 띠 두 줄
                {
                    int lv = name[5] - '0';
                    Ink hide = col.Mix(lv == 1 ? 0x94795A : lv == 2 ? 0x6E4E34 : 0x66605A, 0.6f), sole = lv == 1 ? Ink.Of(0xE4DAC2) : lv == 2 ? Ink.Of(0x2E2620) : Ink.Of(0x6A645C), lace = lv == 2 ? Ink.Of(0xD6C69C) : Ink.Of(0xE6DFCC);
                    c = new IconCanvas(102, 82, k);
                    for (int b = 0; b < 2; b++) // 뒤의 한 짝은 어둡게
                    {
                        float x = b == 0 ? 26f : 0f, y = b == 0 ? -4f : 0f, top = (lv == 1 ? 34f : lv == 2 ? 6f : 10f) + y, d = b == 0 ? 0.62f : 1f;
                        var h = hide.Dim(d);
                        c.Poly(4f, h.Bevel(7f, lv == 2 ? 0.5f : 0.15f), x + 9f, top + 4f, x + 31f, top + 4f, x + 34f, y + 42f, x + 52f, y + 50f, x + 64f, y + 58f, x + 65f, y + 66f, x + 8f, y + 66f);
                        if (lv == 1) c.Poly(4f, sole.Dim(d).Bevel(3f), x + 7f, y + 68f, x + 67f, y + 66f, x + 68f, y + 73f, x + 7f, y + 76f);
                        else { c.Box(x + 3f, y + 67f, x + 71f, y + 75f, 3f, sole.Dim(d).Bevel(2f)); c.Box(x + 3f, y + 70f, x + 22f, y + 80f, 1.5f, sole.Dim(d).Bevel(2f)); for (int i = 0; i < 4; i++) c.Box(x + 28f + i * 10f, y + 74f, x + 34f + i * 10f, y + 79f, 1f, sole.Dim(d)); }
                        if (b == 0) continue;
                        c.Box(5f, top, 35f, top + 7f, 3f, h.Dim(0.72f).Bevel(2f));
                        if (lv == 1)
                        {
                            for (int i = 0; i < 2; i++) c.Line(19f + i * 10f, 65f, 27f + i * 10f, 50f, 5f, 5f, Ink.Of(0xCC6C40)); // 옆의 빗금
                            c.Poly(3f, Ink.Of(0xCC6C40).Bevel(2f), 57f, 58f, 64f, 61f, 65f, 66f, 54f, 66f);
                        }
                        else c.Path(1.4f, h.Dim(0.5f), 44f, 65f, 45f, 55f, 52f, 50f);
                        if (lv < 3) for (int i = 0; i < (lv == 1 ? 3 : 4); i++) { float ly = lv == 1 ? 51f - i * 4f : 42f - i * 7.5f, lx = lv == 1 ? 15f - i * 6f : i > 1 ? -3f : 0f; c.Line(25f + (lv == 1 ? lx : 0f), ly + 2f, 38f + lx, ly - 1f, 2.6f, 2.6f, lace); }
                        else
                        {
                            c.Poly(4f, Ink.Of(0x8E8A80).Bevel(4f, 0.4f), 22f, 15f, 35f, 15f, 38f, 42f, 26f, 44f); // 정강이 덮개
                            for (int i = 0; i < 2; i++) { c.Box(6f, 22f + i * 13f, 37f + i * 2f, 27f + i * 13f, 1.5f, Ink.Of(0x35342C).Bevel(1.5f)); c.Box(12f, 21f + i * 13f, 19f, 28f + i * 13f, 1f, Ink.Of(0xC8A030).Bevel(1.5f)); }
                        }
                    }
                    return c;
                }
                case "bagsmall": // 가죽 덮개와 버클, 옆에 물병을 꽂은 등가방
                    c = new IconCanvas(118, 118, k);
                    c.Arc(56f, 14f, 10f, 4.5f, 180f, 360f, 0x6B3F22);
                    c.Box(95f, 46f, 109f, 62f, 3f, Ink.Of(0xE2E0D4).Column(0.4f)); c.Box(92f, 57f, 112f, 104f, 5f, Ink.Of(0x6FA0B4).Column(0.7f)); c.Box(88f, 78f, 114f, 108f, 5f, col.Mix(0x8A6C44, 0.6f).Bevel(4f));
                    c.Box(14f, 14f, 98f, 114f, 20f, col.Mix(0xB08A52, 0.6f).Bevel(9f));
                    c.Poly(6f, col.Mix(0x7A5030, 0.65f).Bevel(5f), 20f, 20f, 92f, 20f, 94f, 46f, 74f, 56f, 38f, 56f, 18f, 46f);
                    c.Box(26f, 74f, 86f, 108f, 6f, col.Mix(0xBC965E, 0.6f).Bevel(5f)); c.Line(29f, 84f, 83f, 84f, 1.6f, 1.6f, 0x6E5232);
                    c.Box(51f, 42f, 61f, 82f, 1.5f, Ink.Of(0x6B3F22).Bevel(2f)); c.Box(47f, 64f, 65f, 76f, 2f, Ink.Of(0xD8AE4E).Bevel(2f, 0.6f)); c.Box(52f, 68f, 60f, 72f, 0f, 0x6B3F22);
                    c.Turn(-9f, 32f, 96f); c.Box(23f, 89f, 41f, 103f, 1.5f, Ink.Of(0x7C8A6A).Bevel(2f)); for (int i = 0; i < 4; i++) c.Box(25f + i * 4.4f, 87.5f, 26.6f + i * 4.4f, 91f, 0f, 0xD9C79A); c.Turn(); // 기운 자리
                    return c;
                case "bagbig": // 옆 주머니와 말아 맨 깔개가 있는 전술 배낭
                    c = new IconCanvas(148, 156, k);
                    c.Arc(74f, 26f, 11f, 5f, 180f, 360f, 0x2C3226);
                    for (int s = -1; s <= 1; s += 2) c.Box(74f + s * 54f - 14f, 64f, 74f + s * 54f + 14f, 124f, 7f, col.Mix(0x56683E, 0.6f).Bevel(6f));
                    c.Box(26f, 24f, 122f, 134f, 18f, col.Mix(0x6E8450, 0.6f).Bevel(9f));
                    c.Poly(5f, col.Mix(0x7E9660, 0.6f).Bevel(6f), 33f, 30f, 115f, 30f, 119f, 58f, 29f, 58f);
                    for (int s = -1; s <= 1; s += 2) { c.Box(74f + s * 26f - 4f, 32f, 74f + s * 26f + 4f, 90f, 1f, Ink.Of(0x38422C).Bevel(1.5f)); c.Box(74f + s * 26f - 7f, 64f, 74f + s * 26f + 7f, 74f, 2f, Ink.Of(0x1E2018).Bevel(2f)); }
                    c.Box(38f, 84f, 110f, 126f, 6f, col.Mix(0x7A925A, 0.6f).Bevel(5f));
                    for (int i = 0; i < 3; i++) { c.Box(44f, 94f + i * 10f, 104f, 98f + i * 10f, 0f, 0x4A5838); for (int j = 0; j < 4; j++) c.Box(50f + j * 15f, 93f + i * 10f, 52f + j * 15f, 99f + i * 10f, 0f, 0x8CA46C); }
                    c.Box(62f, 36f, 86f, 49f, 1.5f, Ink.Of(0xB7422F).Bevel(2f)); c.Box(66f, 41f, 82f, 44f, 0f, 0xE8DFC8); // 헝겊 이름표
                    c.Box(20f, 130f, 128f, 152f, 10f, Ink.Of(0xA39268).Bar(0.1f)); c.Oval(22f, 141f, 6f, 10.5f, 0x8A7850); c.Oval(22f, 141f, 3f, 5.5f, 0x5E5034);
                    for (int s = -1; s <= 1; s += 2) c.Box(74f + s * 30f - 4f, 128f, 74f + s * 30f + 4f, 154f, 1f, Ink.Of(0x38422C).Bar());
                    return c;
            }
            return null;
        }
    }
}
