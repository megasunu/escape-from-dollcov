using System;
using Dollcov.Core.Items;

namespace Dollcov.Core.Icons
{
    /// <summary>귀중품, 유물, 재료, 열쇠의 그림.</summary>
    public static partial class ItemPicture
    {
        static IconCanvas Finds(string name, ItemDefinition def, float k)
        {
            IconCanvas c;
            Ink col = def.Color, gold = Ink.Of(Gold), wood = 0xA8703C;
            switch (name)
            {
                case "key": // 머리 구멍이 꽃잎인 굵은 열쇠
                    c = new IconCanvas(76, 48, k);
                    c.Box(34f, 19f, 73f, 27f, 1.5f, col.Mix(Gold, 0.4f).Bar(0.9f)); c.Box(57f, 25f, 63f, 38f, 1f, col.Mix(Gold, 0.4f).Bevel(2f, 0.6f)); c.Box(66f, 25f, 72f, 42f, 1f, col.Mix(Gold, 0.4f).Bevel(2f, 0.6f));
                    c.Oval(20f, 23f, 18f, 18f, col.Mix(Gold, 0.4f).Bevel(5f, 0.8f)); c.Oval(18f, 23f, 7.5f, 7.5f, Ink.Hole); c.Box(36f, 16f, 41f, 30f, 1f, col.Mix(Gold, 0.4f).Bevel(2f, 0.6f));
                    return c;
                case "crown":
                    c = new IconCanvas(106, 84, k);
                    c.Oval(53f, 62f, 42f, 10f, 0x7A1E2C);
                    c.Poly(2f, gold.Bevel(4f, 0.8f), 11f, 74f, 5f, 24f, 27f, 46f, 36f, 14f, 53f, 40f, 70f, 14f, 79f, 46f, 101f, 24f, 95f, 74f);
                    c.Box(9f, 62f, 97f, 79f, 4f, gold.Dim(0.9f).Bar(0.8f));
                    float[] cx = { 5f, 36f, 70f, 101f }, cy = { 20f, 10f, 10f, 20f };
                    for (int i = 0; i < 4; i++) c.Oval(cx[i] + (i == 0 ? 2f : i == 3 ? -2f : 0f), cy[i], 6f, 6f, Ink.Of(i % 3 == 0 ? 0x58B8F0 : 0xF0F0F8).Ball(1f));
                    c.Oval(53f, 70f, 7f, 7f, Ink.Of(0xE02848).Ball(1f)); c.Oval(28f, 70f, 5f, 5f, Ink.Of(0x3090F0).Ball(1f)); c.Oval(78f, 70f, 5f, 5f, Ink.Of(0x3090F0).Ball(1f));
                    return c;
                case "dollhead": // 금이 간 도자기 얼굴
                    c = new IconCanvas(74, 54, k);
                    c.Oval(37f, 22f, 23f, 20f, Ink.Of(0x8A5A38).Ball(0.4f)); c.Oval(15f, 34f, 7f, 11f, Ink.Of(0x8A5A38).Ball(0.4f)); c.Oval(59f, 34f, 7f, 11f, Ink.Of(0x8A5A38).Ball(0.4f));
                    c.Box(31f, 43f, 43f, 53f, 2f, Ink.Of(0xE8D4C6).Column(0.5f));
                    c.Oval(37f, 30f, 18f, 18f, Ink.Of(0xFBEDE4).Ball(0.5f)); c.Poly(3f, 0x8A5A38, 20f, 24f, 26f, 13f, 48f, 13f, 54f, 24f, 46f, 19f, 37f, 22f, 28f, 19f);
                    for (int s = -1; s <= 1; s += 2) { c.Oval(37f + s * 7.5f, 31f, 3.6f, 4.6f, 0x3A70B8); c.Oval(36f + s * 7.5f, 29.5f, 1.4f, 1.6f, White); c.Oval(37f + s * 11f, 38f, 3f, 2f, Ink.Of(0xF09090).Alpha(0.7f)); }
                    c.Line(34.5f, 41f, 39.5f, 41f, 2f, 2f, 0xD04848); c.Path(1.3f, 0x5A4A44, 52f, 27f, 47f, 32f, 50f, 36f, 46f, 41f);
                    return c;
                case "musicbox": // 열린 상자에서 도는 인형
                    c = new IconCanvas(104, 54, k);
                    c.Poly(2f, wood.Dim(0.75f).Bevel(3f), 14f, 29f, 20f, 5f, 74f, 5f, 80f, 29f); c.Poly(1f, 0xB03050, 20f, 28f, 25f, 9f, 69f, 9f, 74f, 28f);
                    c.Poly(1f, 0xF8C0D0, 47f, 15f, 38f, 30f, 56f, 30f); c.Oval(47f, 12f, 4.4f, 4.4f, Ink.Of(Skin).Ball()); c.Path(2.4f, Skin, 40f, 13f, 47f, 18f, 54f, 13f);
                    c.Box(10f, 29f, 84f, 52f, 2f, wood.Bevel(3f, 0.4f)); c.Box(15f, 34f, 79f, 47f, 2f, wood.Dim(1.2f)); for (int i = 0; i < 4; i++) c.Oval(24f + i * 15.3f, 40.5f, 3.6f, 3.6f, gold.Ball(0.8f));
                    c.Box(84f, 38f, 92f, 43f, 0f, 0xB0B6BE); c.Arc(96f, 35f, 4f, 3f, 0f, 360f, gold); c.Arc(96f, 46f, 4f, 3f, 0f, 360f, gold);
                    return c;
                case "necklace":
                    c = new IconCanvas(74, 54, k);
                    for (int i = 0; i <= 14; i++) { float a = MathF.PI * (i / 14f), x = 37f - MathF.Cos(a) * 31f, y = 5f + MathF.Sin(a) * 27f; c.Oval(x, y, 3.6f, 3.6f, gold.Dim(i % 2 == 0 ? 1f : 0.82f).Ball(0.9f)); }
                    c.Poly(1.5f, gold.Bevel(3f, 0.8f), 37f, 27f, 49f, 37f, 37f, 52f, 25f, 37f); c.Poly(1f, Ink.Of(0xE82C50).Bevel(3f, 1f), 37f, 32f, 43.5f, 37.5f, 37f, 46f, 30.5f, 37.5f);
                    return c;
                case "core": // 빛나는 심장 같은 동력 핵
                    c = new IconCanvas(74, 54, k);
                    c.Oval(37f, 27f, 26f, 26f, Ink.Of(0x40C8F8).Alpha(0.35f));
                    c.Box(8f, 18f, 66f, 36f, 4f, Ink.Of(0x7A828E).Bar(0.6f)); c.Oval(37f, 27f, 21f, 21f, Ink.Of(0x8A929E).Bevel(5f, 0.6f)); c.Oval(37f, 27f, 15f, 15f, col.Mix(0x30B8F8, 0.4f).Ball(0.8f)); c.Oval(37f, 27f, 8f, 8f, 0xB8F4FF); c.Oval(37f, 27f, 4f, 4f, 0xFFFFFF);
                    for (int i = 0; i < 3; i++) { c.Turn(i * 120f, 37f, 27f); c.Box(34.5f, 3f, 39.5f, 15f, 1f, Ink.Of(0x50565E).Bevel(1.5f)); }
                    c.Turn();
                    return c;
                case "board":
                    c = new IconCanvas(106, 52, k);
                    c.Box(24f, 42f, 76f, 51f, 0f, gold); for (int i = 0; i < 8; i++) c.Box(28f + i * 6f, 43f, 29.6f + i * 6f, 51f, 0f, 0x6E5410);
                    c.Box(8f, 3f, 104f, 45f, 2f, col.Mix(0x20A050, 0.4f).Bevel(2f)); c.Box(2f, 1f, 9f, 50f, 1f, Ink.Of(0xC8CED6).Bevel(2f));
                    c.Path(1.6f, 0x9CE8A8, 52f, 14f, 62f, 14f, 66f, 9f, 100f, 9f); c.Path(1.6f, 0x9CE8A8, 52f, 33f, 60f, 33f, 64f, 39f, 100f, 39f); c.Path(1.6f, 0x9CE8A8, 13f, 39f, 22f, 39f, 26f, 34f);
                    c.Box(23f, 10f, 53f, 38f, 2f, Ink.Of(0x34383E).Bevel(3f, 0.4f)); c.Box(30f, 16f, 46f, 32f, 1f, 0xA8B0BA); c.Oval(80f, 24f, 12f, 12f, 0x1C2024); for (int i = 0; i < 6; i++) { c.Turn(i * 60f, 80f, 24f); c.Poly(1f, 0x7E8894, 79f, 22f, 78f, 14f, 84f, 15f); }
                    c.Turn(); c.Oval(80f, 24f, 3.4f, 3.4f, 0xD8DEE6);
                    return c;
                case "camera":
                    c = new IconCanvas(92, 54, k);
                    c.Box(30f, 2f, 62f, 16f, 3f, Ink.Of(0xC0C6CE).Bevel(3f, 0.5f)); c.Box(72f, 6f, 82f, 14f, 2f, Ink.Of(0xC0C6CE).Column(0.5f)); c.Box(8f, 7f, 20f, 14f, 1f, Ink.Of(0x6E747C).Bevel(2f));
                    c.Box(3f, 12f, 89f, 52f, 5f, Ink.Of(0xC8CED6).Bevel(3f, 0.5f)); c.Box(3f, 21f, 89f, 45f, 0f, Ink.Of(0x40352E).On);
                    c.Oval(46f, 32f, 19f, 19f, Ink.Of(0xB0B8C0).Bevel(4f, 0.7f)); c.Oval(46f, 32f, 14f, 14f, 0x202226); c.Oval(46f, 32f, 10f, 10f, Ink.Of(0x4068B8).Ball(1f)); c.Oval(42f, 28f, 3f, 3f, 0xD8ECFF);
                    c.Box(38f, 5f, 54f, 12f, 1f, 0x283848); c.Oval(79f, 27f, 3f, 3f, 0xE84838);
                    return c;
                case "dress":
                    c = new IconCanvas(56, 78, k);
                    c.Arc(28f, 6f, 4f, 2f, 150f, 400f, 0xB8BEC8);
                    for (int s = -1; s <= 1; s += 2) c.Oval(28f + s * 14f, 21f, 8f, 7f, col.Mix(0xF080B0, 0.5f).Ball());
                    c.Poly(2f, col.Mix(0xE86CA0, 0.5f).Bevel(4f), 19f, 13f, 37f, 13f, 36f, 34f, 52f, 68f, 4f, 68f, 20f, 34f);
                    for (int i = 0; i < 6; i++) c.Oval(7f + i * 8.4f, 70f, 5f, 5f, Ink.Of(White).Ball());
                    c.Path(1.8f, 0xB04878, 24f, 40f, 17f, 64f); c.Path(1.8f, 0xB04878, 32f, 40f, 39f, 64f); c.Box(19f, 33f, 37f, 38f, 1f, White);
                    c.Poly(1f, 0xE03050, 28f, 18f, 20f, 13f, 20f, 23f); c.Poly(1f, 0xE03050, 28f, 18f, 36f, 13f, 36f, 23f); c.Oval(28f, 18f, 2.6f, 2.6f, 0xA81C38);
                    return c;
                case "eyebox":
                    c = new IconCanvas(74, 52, k);
                    c.Box(2f, 6f, 72f, 50f, 4f, Ink.Of(0x7A4A30).Bevel(4f, 0.3f)); c.Box(7f, 11f, 67f, 45f, 2f, 0x3A1E34);
                    for (int i = 0; i < 2; i++) { float x = 22.5f + i * 29f; c.Oval(x, 28f, 13f, 13f, Ink.Of(0xFBFBFB).Ball(0.8f)); c.Oval(x, 28f, 8f, 8f, i == 0 ? Ink.Of(0x2E88E0) : Ink.Of(0x8A48D0)); c.Oval(x, 28f, 3.8f, 3.8f, 0x10121A); c.Oval(x - 3f, 24.5f, 2.4f, 2.4f, 0xFFFFFF); }
                    return c;

                // ── 유물 ──
                case "photo": // 사진틀 속 세 식구
                    c = new IconCanvas(74, 52, k);
                    c.Turn(-5f, 37f, 26f);
                    c.Box(6f, 3f, 68f, 49f, 1.5f, Ink.Of(0xF4EAD4).Bevel(2f)); c.Box(11f, 8f, 63f, 43f, 0f, 0xB89A6C); c.Box(11f, 30f, 63f, 43f, 0f, 0x8A7048);
                    float[] px = { 24f, 49f, 37f }, py = { 19f, 18f, 27f }, pr = { 5.5f, 5.5f, 4.2f };
                    for (int i = 0; i < 3; i++) { c.Poly(3f, i == 0 ? Ink.Of(0x4A3C54) : i == 1 ? Ink.Of(0x6E3A34) : Ink.Of(0x3E5650), px[i] - pr[i], 42f, px[i] - pr[i] * 0.7f, py[i] + pr[i] + 3f, px[i] + pr[i] * 0.7f, py[i] + pr[i] + 3f, px[i] + pr[i], 42f); c.Oval(px[i], py[i], pr[i], pr[i], 0xF0D8B0); c.Arc(px[i], py[i] - 0.5f, pr[i] - 1f, 3f, 190f, 350f, 0x4A3424); }
                    c.Poly(0f, 0x6E5838, 60f, 2f, 69f, 2f, 69f, 11f); c.Turn();
                    return c;
                case "letter":
                    c = new IconCanvas(74, 52, k);
                    c.Box(4f, 7f, 70f, 48f, 2f, col.Mix(0xF4E6C0, 0.4f).Bevel(2.5f)); c.Path(1.6f, 0xB49C6C, 5f, 47f, 28f, 27f); c.Path(1.6f, 0xB49C6C, 69f, 47f, 46f, 27f);
                    c.Poly(1f, Ink.Of(0xFFF6DC).Bevel(2f), 5f, 8f, 69f, 8f, 37f, 33f); c.Path(1.8f, 0xB49C6C, 5f, 8f, 37f, 33f, 69f, 8f); c.Oval(37f, 31f, 8f, 8f, Ink.Of(0xC82838).Ball(0.5f)); c.Oval(37f, 31f, 4f, 4f, 0x941A28);
                    return c;
                case "train":
                    c = new IconCanvas(100, 54, k);
                    c.Box(27f, 20f, 84f, 40f, 4f, col.Mix(0xE04038, 0.5f).Bar(0.6f)); c.Box(6f, 5f, 34f, 40f, 2f, Ink.Of(0x3A78C8).Bevel(3f)); c.Box(2f, 2f, 38f, 9f, 2f, Ink.Of(0xE04038).Bevel(2f)); c.Box(12f, 13f, 27f, 25f, 1.5f, 0xFFE8A0);
                    c.Poly(1f, Ink.Of(0x3C4048).Column(0.4f), 66f, 21f, 66f, 10f, 62f, 5f, 80f, 5f, 76f, 10f, 76f, 21f); c.Oval(49f, 19f, 6f, 6f, gold.Ball(0.8f)); c.Poly(1f, 0x50565E, 84f, 34f, 97f, 44f, 84f, 44f); c.Box(6f, 38f, 88f, 43f, 1f, 0x3C4048);
                    for (int i = 0; i < 4; i++) { float r = i == 0 ? 9f : 7f, x = 17f + i * 20f + (i == 0 ? 0f : 3f); c.Oval(x, 52f - r, r, r, gold.Bevel(2.5f, 0.5f)); c.Oval(x, 52f - r, 2.6f, 2.6f, 0x6E4A10); }
                    c.Oval(55f, 30f, 2.6f, 2.6f, 0xC8CED6); c.Oval(85f, 29f, 3.4f, 5f, 0xFFF0A0);
                    return c;
                case "picturebook":
                    c = new IconCanvas(56, 76, k);
                    c.Box(8f, 6f, 54f, 74f, 2f, Ink.Of(0xF4ECD8).Bevel(2f)); for (int i = 0; i < 3; i++) c.Line(50f + i * 1.5f, 8f, 50f + i * 1.5f, 72f, 0.7f, 0.7f, 0xB8AC90);
                    c.Box(3f, 2f, 49f, 71f, 3f, col.Mix(0x58A0E8, 0.5f).Bevel(3f)); c.Box(3f, 2f, 10f, 71f, 2f, Ink.Of(0x2E5EA0));
                    c.Oval(36f, 17f, 7f, 7f, 0xFFE060); c.Oval(29f, 64f, 20f, 14f, Ink.Of(0x58B848).On); c.Poly(0f, 0xF4F0E0, 20f, 54f, 20f, 38f, 38f, 38f, 38f, 54f); c.Poly(1f, 0xE04838, 17f, 39f, 29f, 27f, 41f, 39f); c.Box(26f, 45f, 32f, 54f, 0f, 0x8A5630);
                    return c;
                case "ringbox":
                    c = new IconCanvas(74, 54, k);
                    c.Poly(3f, Ink.Of(0x8A2038).Bevel(3f), 13f, 24f, 17f, 4f, 57f, 4f, 61f, 24f); c.Poly(1f, 0xF4E8E0, 19f, 24f, 22f, 9f, 52f, 9f, 55f, 24f);
                    c.Box(9f, 33f, 65f, 52f, 3f, Ink.Of(0xA82844).Bevel(3f, 0.3f)); c.Poly(1f, 0xF8F0E8, 13f, 33f, 17f, 26f, 57f, 26f, 61f, 33f);
                    c.Arc(37f, 27f, 9f, 3.6f, 150f, 390f, col.Mix(Gold, 0.5f).Bevel(1.6f, 0.8f)); c.Poly(0.6f, Ink.Of(0xB8F0FF).Bevel(2.5f, 1f), 31f, 11f, 34f, 7f, 40f, 7f, 43f, 11f, 37f, 18f);
                    return c;
                case "tape":
                    c = new IconCanvas(76, 50, k);
                    c.Box(2f, 3f, 74f, 48f, 4f, Ink.Of(0x4A4C60).Bevel(3f, 0.4f)); c.Box(8f, 8f, 68f, 33f, 2f, 0xF0E6CC); c.Box(8f, 8f, 68f, 13f, 1f, 0xE07030); c.Box(17f, 17f, 59f, 31f, 6f, 0x2A2C38);
                    for (int i = 0; i < 2; i++) { float x = 25f + i * 26f; c.Oval(x, 24f, 5.6f, 5.6f, White); c.Oval(x, 24f, 2.4f, 2.4f, 0x2A2C38); }
                    c.Box(32f, 20f, 44f, 28f, 0f, 0x7A5030); c.Poly(1f, Ink.Of(0x383A4A).Bevel(2f), 20f, 47f, 23f, 37f, 53f, 37f, 56f, 47f); c.Oval(29f, 42f, 1.8f, 1.8f, 0xA0A4B0); c.Oval(47f, 42f, 1.8f, 1.8f, 0xA0A4B0);
                    return c;
                case "diary":
                    c = new IconCanvas(56, 76, k);
                    c.Box(8f, 6f, 53f, 74f, 2f, Ink.Of(0xE8E0C8).Bevel(2f)); c.Box(3f, 2f, 50f, 71f, 4f, col.Mix(0x4A6478, 0.5f).Bevel(3f, 0.2f)); c.Box(38f, 2f, 43f, 71f, 0f, Ink.Of(0xC84838).On);
                    c.Box(9f, 13f, 33f, 29f, 1.5f, 0xF0EAD6); for (int i = 0; i < 3; i++) c.Line(12f, 17f + i * 4f, i == 2 ? 24f : 30f, 17f + i * 4f, 1.4f, 1.4f, 0x58606A);
                    c.Path(2f, 0xD8E4EC, 17f, 40f, 17f, 47f, 10f, 60f, 32f, 60f, 25f, 47f, 25f, 40f); c.Poly(0f, 0x58D0C0, 14f, 54f, 28f, 54f, 31f, 59f, 11f, 59f);
                    return c;
                case "recorder": // 옥빛 화면이 살아 있는 손바닥 장치
                    c = new IconCanvas(74, 54, k);
                    c.Line(60f, 14f, 68f, 2f, 3f, 2f, 0xB8C0C8); c.Oval(68f, 3f, 2.6f, 2.6f, 0xFF6050);
                    c.Box(5f, 10f, 69f, 52f, 7f, Ink.Of(0x5A6670).Bevel(4f, 0.5f)); c.Box(11f, 16f, 51f, 46f, 3f, 0x0E3A38);
                    c.Path(2.8f, col.Mix(0x70FFE0, 0.5f), 13f, 31f, 19f, 31f, 23f, 21f, 29f, 41f, 34f, 25f, 38f, 34f, 41f, 31f, 49f, 31f); c.Oval(60f, 22f, 4.5f, 4.5f, Ink.Of(0xF05040).Ball(0.6f)); for (int i = 0; i < 2; i++) c.Box(55f, 32f + i * 7f, 65f, 36f + i * 7f, 1.5f, 0xA8B4BE);
                    return c;

                // ── 재료 ──
                case "bolts":
                    c = new IconCanvas(74, 54, k);
                    Bolt(c, 24f, 27f, -22f); Bolt(c, 50f, 29f, 28f);
                    Nut(c, 37f, 43f, 10f);
                    return c;
                case "wire": // 감은 구리선
                    c = new IconCanvas(74, 54, k);
                    for (int i = 0; i < 4; i++) c.Arc(34f, 27f, 11f + i * 4.2f, 4.2f, 0f, 360f, Ink.Of(i % 2 == 0 ? 0xE08A48 : 0xC06A30).Bevel(1.8f, 0.7f));
                    c.Path(4.2f, Ink.Of(0xE08A48).Bevel(1.8f, 0.7f), 34f, 50f, 54f, 50f, 64f, 42f, 70f, 46f); c.Box(5f, 23f, 23f, 31f, 2f, Ink.Of(0x3A6EC0).Bevel(2f)); c.Box(45f, 23f, 63f, 31f, 2f, Ink.Of(0x3A6EC0).Bevel(2f));
                    return c;
                case "battery": // 단자 둘과 번개
                    c = new IconCanvas(54, 76, k);
                    c.Box(9f, 3f, 20f, 13f, 1f, Ink.Of(0xE04838).Column(0.5f)); c.Box(34f, 3f, 45f, 13f, 1f, Ink.Of(0x9AA2AC).Column(0.5f));
                    c.Box(3f, 11f, 51f, 73f, 4f, Ink.Of(0x50565E).Bevel(4f, 0.3f)); c.Box(3f, 11f, 51f, 24f, 3f, Ink.Of(0xF0B830).Bevel(3f, 0.3f));
                    c.Line(11f, 17.5f, 18f, 17.5f, 2.6f, 2.6f, 0x302810); c.Line(14.5f, 14f, 14.5f, 21f, 2.6f, 2.6f, 0x302810); c.Line(36f, 17.5f, 43f, 17.5f, 2.6f, 2.6f, 0x302810);
                    c.Poly(1f, 0xFFE050, 32f, 28f, 15f, 51f, 26f, 51f, 21f, 69f, 39f, 45f, 28f, 45f);
                    return c;
                case "fuel": // 붉은 기름통
                    c = new IconCanvas(92, 88, k);
                    c.Path(7f, Ink.Of(0x50565E).Bevel(3f), 68f, 18f, 80f, 6f, 88f, 9f); c.Box(60f, 12f, 76f, 24f, 2f, Ink.Of(Gold).Bevel(2.5f));
                    c.Path(6.5f, col.Mix(0xC83028, 0.5f).Dim(0.8f).Bevel(2.5f), 18f, 24f, 20f, 9f, 50f, 9f, 52f, 24f);
                    c.Poly(5f, col.Mix(0xE03830, 0.6f).Bevel(5f, 0.4f), 10f, 24f, 62f, 24f, 78f, 34f, 78f, 81f, 10f, 81f);
                    c.Path(3.4f, 0x8A1814, 20f, 36f, 68f, 74f); c.Path(3.4f, 0x8A1814, 68f, 36f, 20f, 74f); c.Oval(44f, 55f, 15f, 15f, 0xF8E8C0); Flame(c, 44f, 67f, 1.05f);
                    return c;
                case "powder": // 터진 봉지에서 쏟아진 검은 가루
                    c = new IconCanvas(74, 54, k);
                    c.Poly(2f, Ink.Of(0x2C2C32).Bevel(3f), 38f, 51f, 48f, 41f, 57f, 38f, 68f, 46f, 72f, 51f);
                    c.Poly(3f, Ink.Of(0xB09468).Bevel(5f), 8f, 14f, 42f, 14f, 50f, 34f, 48f, 50f, 6f, 50f, 3f, 32f); c.Poly(1.5f, Ink.Of(0x8E7448).Bevel(2f), 12f, 13f, 7f, 3f, 44f, 3f, 39f, 13f); c.Box(10f, 11f, 41f, 16f, 2f, 0xB83830);
                    c.Poly(1f, 0x2A2420, 26f, 20f, 40f, 44f, 12f, 44f); c.Poly(0.5f, 0xFFB830, 26f, 26f, 35.5f, 42f, 16.5f, 42f); c.Line(26f, 31f, 26f, 36.5f, 2.4f, 2f, 0x2A2420); c.Oval(26f, 39.7f, 1.3f, 1.3f, 0x2A2420);
                    return c;
                case "cloth": // 접어 쌓은 천
                    c = new IconCanvas(74, 52, k);
                    int[] dye = { 0x88B0D8, 0xF2ECDC, 0xE8A8A8 };
                    for (int i = 0; i < 3; i++) { float y = 36f - i * 12f; c.Box(6f, y, 68f, y + 14f, 6f, Ink.Of(dye[i]).Bar(0.1f)); c.Path(1.4f, Ink.Of(dye[i]).Dim(0.6f), 66f, y + 7f, 14f, y + 7f); c.Arc(62f, y + 7f, 3.4f, 1.4f, -90f, 90f, Ink.Of(dye[i]).Dim(0.6f)); }
                    return c;
                case "flask":
                    c = new IconCanvas(74, 54, k);
                    c.Box(29f, 1f, 45f, 9f, 2f, Ink.Of(0x9A6A40).Column()); c.Poly(3f, Ink.Of(0xD8ECF0).Column(0.8f), 32f, 9f, 42f, 9f, 42f, 22f, 59f, 47f, 15f, 47f, 32f, 22f);
                    c.Poly(2f, col.Mix(0x30C8B0, 0.4f).Column(0.6f), 29f, 30f, 45f, 30f, 57f, 47f, 17f, 47f); c.Oval(33f, 38f, 3f, 3f, 0xB8FFF0); c.Oval(43f, 42f, 2.2f, 2.2f, 0xB8FFF0); c.Oval(39f, 33f, 1.8f, 1.8f, 0xB8FFF0); c.Line(30f, 26f, 20f, 42f, 2f, 2f, Ink.Of(0xFFFFFF).Alpha(0.6f));
                    return c;
                case "joint": // 공 모양 관절과 두 팔
                    c = new IconCanvas(74, 54, k);
                    c.Line(33f, 26f, 8f, 42f, 15f, 12f, Ink.Of(0xF0DCCE).Bevel(5f, 0.4f)); c.Line(43f, 26f, 67f, 42f, 15f, 12f, Ink.Of(0xF0DCCE).Bevel(5f, 0.4f));
                    c.Oval(38f, 20f, 16f, 16f, Ink.Of(0xB8C0CA).Ball(0.9f)); c.Arc(38f, 20f, 10f, 2f, 0f, 360f, 0x6E767E); c.Oval(38f, 20f, 4f, 4f, Ink.Of(Gold).Ball(0.8f)); c.Oval(8f, 42f, 3f, 3f, 0x8A6A58); c.Oval(67f, 42f, 3f, 3f, 0x8A6A58);
                    return c;
            }
            return null;
        }

        /// <summary>인형의 심장 장치: 쇠테 안의 하트는 그 인형의 머리 빛깔, 가운데 불빛은 눈 빛깔이다.</summary>
        static IconCanvas Heart(int color, int eye, float k)
        {
            var c = new IconCanvas(74, 54, k);
            c.Path(3.4f, 0x50565E, 57f, 20f, 67f, 16f, 70f, 6f); c.Path(3f, 0xD05040, 57f, 30f, 67f, 32f, 71f, 42f); c.Path(3.4f, 0x50565E, 17f, 24f, 6f, 20f, 4f, 9f);
            Pair(5f, Ink.Of(0xBCC4CE).Bevel(4f, 0.7f));
            Pair(0f, Ink.Of(color).Mix(0xFFFFFF, 0.12f).Bevel(7f, 0.8f));
            c.Oval(37f, 24f, 11f, 11f, 0x2C3038); c.Oval(37f, 24f, 9f, 9f, Ink.Of(eye).Ball(0.9f)); c.Oval(34.5f, 21.5f, 2.6f, 2.6f, 0xFFFFFF);
            return c;

            void Pair(float grow, Ink ink) => c.Poly(4f + grow, ink, 37f, 15f, 32f, 9f, 25f, 9f, 21f, 14f, 21f, 22f, 37f, 42f, 53f, 22f, 53f, 14f, 49f, 9f, 42f, 9f);
        }

        static void Bolt(IconCanvas c, float x, float y, float turn)
        {
            c.Turn(turn, x, y);
            c.Box(x - 5f, y - 16f, x + 5f, y + 24f, 1f, Ink.Of(0xB4BAC4).Column(0.8f));
            for (int i = 0; i < 6; i++) c.Line(x - 5f, y - 5f + i * 4.8f, x + 5f, y - 7f + i * 4.8f, 1.5f, 1.5f, Ink.Of(0x5C626C).On);
            c.Poly(1f, Ink.Of(0xC8CED6).Column(0.8f), x - 11f, y - 23f, x + 11f, y - 23f, x + 11f, y - 12f, x - 11f, y - 12f);
            c.Box(x - 4.5f, y - 23f, x - 3f, y - 12f, 0f, 0x7A828C); c.Box(x + 3f, y - 23f, x + 4.5f, y - 12f, 0f, 0x7A828C);
            c.Turn();
        }

        static void Nut(IconCanvas c, float x, float y, float r)
        {
            var p = new float[12];
            for (int i = 0; i < 6; i++) { float a = i * MathF.PI / 3f; p[i * 2] = x + MathF.Cos(a) * r; p[i * 2 + 1] = y + MathF.Sin(a) * r; }
            c.Poly(0.5f, Ink.Of(0xE0B858).Bevel(3f, 0.6f), p); c.Oval(x, y, r * 0.45f, r * 0.45f, 0x30343A);
        }
    }
}
