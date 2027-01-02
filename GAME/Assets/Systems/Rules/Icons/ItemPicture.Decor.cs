using System;
using Dollcov.Core.Items;

namespace Dollcov.Core.Icons
{
    /// <summary>은신처에 놓는 가구의 그림.</summary>
    public static partial class ItemPicture
    {
        static IconCanvas Decor(string name, ItemDefinition def, float k)
        {
            IconCanvas c;
            Ink col = def.Color, wood = Ink.Of(0xA8703C), iron = Ink.Of(0x50565E);
            switch (name)
            {
                case "table": // 식탁과 꽃병
                    c = new IconCanvas(108, 84, k);
                    for (int s = -1; s <= 1; s += 2) { c.Box(54f + s * 30f - 4f, 34f, 54f + s * 30f + 4f, 66f, 1f, col.Dim(0.6f)); c.Box(54f + s * 42f - 5f, 40f, 54f + s * 42f + 5f, 82f, 1f, col.Dim(0.95f).Column()); }
                    c.Box(8f, 42f, 100f, 52f, 1f, col.Dim(0.8f).Bevel(2f)); c.Poly(1f, col.Dim(1.15f).Bevel(3f, 0.3f), 20f, 24f, 88f, 24f, 105f, 42f, 3f, 42f);
                    c.Poly(1f, Ink.Of(0x58A0D0).Column(0.7f), 49f, 20f, 59f, 20f, 62f, 35f, 46f, 35f); Leaf(c, 54f, 20f, 14f, 6f, -35f, 0x58B040); Leaf(c, 54f, 20f, 14f, 6f, 35f, 0x58B040); c.Oval(54f, 8f, 6f, 6f, Ink.Of(0xF06878).Ball()); c.Oval(54f, 8f, 2.4f, 2.4f, 0xFFE060);
                    return c;
                case "sofa":
                    c = new IconCanvas(150, 86, k);
                    c.Box(18f, 72f, 26f, 84f, 1f, 0x5A3A22); c.Box(124f, 72f, 132f, 84f, 1f, 0x5A3A22);
                    c.Box(15f, 4f, 135f, 56f, 12f, col.Mix(0xC05A58, 0.4f).Bevel(7f)); c.Line(75f, 8f, 75f, 48f, 2f, 2f, 0x6E3030);
                    for (int i = 0; i < 2; i++) c.Box(22f + i * 53f, 42f, 75f + i * 53f, 62f, 6f, col.Mix(0xD87470, 0.5f).Bevel(5f));
                    c.Box(14f, 58f, 136f, 76f, 4f, col.Mix(0xA84A48, 0.4f).Bevel(4f)); for (int s = -1; s <= 1; s += 2) c.Box(75f + s * 62f - 11f, 30f, 75f + s * 62f + 11f, 77f, 9f, col.Mix(0xC86260, 0.4f).Bevel(6f));
                    c.Turn(-14f, 40f, 36f); c.Box(29f, 24f, 53f, 46f, 5f, Ink.Of(0xF0D8A0).Bevel(5f)); c.Turn();
                    return c;
                case "clock":
                    c = new IconCanvas(74, 54, k);
                    c.Oval(37f, 27f, 25f, 25f, Ink.Of(0x9A6434).Bevel(5f, 0.4f)); c.Oval(37f, 27f, 19.5f, 19.5f, 0xFBF4E0);
                    for (int i = 0; i < 12; i++) { c.Turn(i * 30f, 37f, 27f); c.Box(36f, 9.5f, 38f, i % 3 == 0 ? 14f : 12f, 0f, 0x503820); }
                    c.Turn(); c.Line(37f, 27f, 29f, 20f, 3.4f, 2.6f, 0x2A2420); c.Line(37f, 27f, 46f, 15f, 2.6f, 2f, 0x2A2420); c.Oval(37f, 27f, 2.8f, 2.8f, 0xC83830);
                    return c;
                case "cot": // 엇갈린 다리의 야전 침대
                    c = new IconCanvas(150, 52, k);
                    for (int i = 0; i < 3; i++) { float x = 26f + i * 49f; c.Line(x - 13f, 22f, x + 13f, 50f, 4f, 4f, 0xA0A8B0); c.Line(x + 13f, 22f, x - 13f, 50f, 4f, 4f, 0xC8D0D8); }
                    c.Box(3f, 16f, 147f, 28f, 4f, col.Mix(0x7A9060, 0.5f).Bevel(4f)); c.Box(7f, 4f, 38f, 19f, 6f, Ink.Of(0xE8E4D4).Bevel(5f)); c.Poly(2f, Ink.Of(0x566A44).Bevel(3f), 70f, 11f, 144f, 11f, 145f, 26f, 66f, 26f);
                    return c;
                case "ammocrate":
                    c = new IconCanvas(106, 54, k);
                    c.Box(4f, 8f, 102f, 52f, 2f, col.Mix(0x7E8A4C, 0.5f).Bevel(4f)); c.Box(2f, 4f, 104f, 16f, 2f, col.Mix(0x8E9A58, 0.5f).Bevel(3f)); c.Line(5f, 34f, 101f, 34f, 1.6f, 1.6f, 0x464E28);
                    c.Box(16f, 12f, 24f, 24f, 1f, Ink.Of(0xB0B6BE).Bevel(2f)); c.Box(82f, 12f, 90f, 24f, 1f, Ink.Of(0xB0B6BE).Bevel(2f));
                    for (int i = 0; i < 3; i++) { float x = 42f + i * 11f; c.Box(x - 3.4f, 30f, x + 3.4f, 46f, 0f, 0xF0D890); c.Oval(x, 30f, 3.4f, 7f, 0xF0D890); }
                    return c;
                case "flag":
                    c = new IconCanvas(56, 78, k);
                    c.Box(4f, 2f, 9f, 77f, 1f, Ink.Of(0xB88850).Column()); c.Oval(6.5f, 4f, 4f, 4f, Ink.Of(Gold).Ball(0.8f));
                    c.Poly(1f, col.Mix(0x4468C0, 0.5f).Bevel(3f), 9f, 9f, 24f, 12f, 38f, 8f, 53f, 11f, 53f, 56f, 42f, 48f, 31f, 58f, 20f, 52f, 9f, 56f); c.Oval(31f, 30f, 12f, 12f, Gold); c.Poly(0.5f, 0x2C4488, 31f, 20f, 33.5f, 27f, 41f, 27.3f, 35f, 32f, 37f, 39f, 31f, 35f, 25f, 39f, 27f, 32f, 21f, 27.3f, 28.5f, 27f);
                    return c;
                case "bench": // 바이스와 망치가 놓인 작업대
                    c = new IconCanvas(150, 86, k);
                    for (int s = -1; s <= 1; s += 2) c.Box(75f + s * 58f - 6f, 44f, 75f + s * 58f + 6f, 84f, 1f, col.Dim(0.9f).Column()); c.Box(18f, 66f, 132f, 73f, 1f, col.Dim(0.7f).Bevel(2f)); c.Box(30f, 46f, 74f, 62f, 1f, col.Dim(0.85f).Bevel(3f)); c.Oval(52f, 54f, 3f, 3f, 0xD8DEE6);
                    c.Box(3f, 32f, 147f, 46f, 2f, col.Dim(1.15f).Bevel(3f, 0.2f)); c.Line(4f, 39f, 145f, 38f, 1.2f, 1.2f, col.Dim(0.65f));
                    c.Box(104f, 12f, 120f, 32f, 2f, Ink.Of(0x4A78A8).Bevel(3f, 0.4f)); c.Box(124f, 12f, 136f, 26f, 2f, Ink.Of(0x4A78A8).Bevel(3f, 0.4f)); c.Line(136f, 20f, 146f, 20f, 3f, 3f, 0xB8C0C8);
                    c.Line(26f, 27f, 68f, 27f, 6f, 5f, Ink.Of(0xD0A060).Bevel(2f)); c.Box(62f, 14f, 73f, 33f, 2f, Ink.Of(0x8A929C).Bevel(3f, 0.5f));
                    return c;
                case "tools": // 판에 걸린 망치, 스패너, 톱
                    c = new IconCanvas(106, 54, k);
                    c.Box(2f, 2f, 104f, 52f, 2f, Ink.Of(0xC09058).Bevel(3f)); for (int i = 0; i < 11; i++) for (int j = 0; j < 5; j++) c.Oval(8f + i * 9f, 8f + j * 9.5f, 1f, 1f, 0x7A5630);
                    c.Line(20f, 14f, 20f, 47f, 5f, 5f, Ink.Of(0xC83830).Bevel(2f)); c.Box(9f, 7f, 32f, 17f, 2f, Ink.Of(0x9AA2AC).Bevel(3f, 0.5f));
                    c.Line(48f, 18f, 48f, 42f, 6f, 6f, Ink.Of(0xC8CED6).Bevel(2f, 0.5f)); c.Arc(48f, 13f, 5f, 5f, -40f, 220f, Ink.Of(0xC8CED6).Bevel(2f, 0.5f)); c.Arc(48f, 43f, 4f, 4f, 0f, 360f, Ink.Of(0xC8CED6).Bevel(2f, 0.5f));
                    c.Poly(0.5f, Ink.Of(0xD8DEE6).Bevel(2f, 0.5f), 62f, 16f, 97f, 10f, 97f, 32f, 92f, 29f, 89f, 32f, 85f, 28f, 82f, 31f, 78f, 27f, 75f, 30f, 71f, 26f, 62f, 27f); c.Box(88f, 8f, 101f, 36f, 4f, Ink.Of(0x3A78C0).Bevel(3f));
                    return c;
                case "lamp": // 목이 꺾인 작업등
                    c = new IconCanvas(74, 54, k);
                    c.Poly(0f, Ink.Of(0xFFF2A0).Alpha(0.5f), 42f, 24f, 61f, 15f, 73f, 46f, 42f, 52f); c.Oval(18f, 49f, 15f, 4f, Ink.Of(0x50565E).Ball()); c.Path(4.4f, Ink.Of(0x9AA2AC).Bevel(2f, 0.5f), 18f, 47f, 9f, 26f, 36f, 9f);
                    c.Oval(9f, 26f, 4f, 4f, 0x50565E); c.Turn(-26f, 46f, 14f); c.Poly(2f, col.Mix(0xF8B820, 0.6f).Bevel(4f, 0.5f), 40f, 5f, 50f, 5f, 59f, 21f, 31f, 21f); c.Oval(45f, 22f, 13f, 3f, 0xFFFBD8); c.Turn();
                    return c;
                case "showcase":
                    c = new IconCanvas(92, 86, k);
                    c.Box(6f, 2f, 86f, 84f, 3f, Ink.Of(0x9A6A48).Bevel(4f, 0.3f)); c.Box(12f, 9f, 80f, 66f, 1f, 0x8CB8D0); c.Box(12f, 36f, 80f, 40f, 0f, 0xE8F4FA);
                    for (int i = 0; i < 3; i++) { float x = 24f + i * 22f; c.Poly(1f, Ink.Of(i == 0 ? 0xF080A8 : i == 1 ? 0x6078D0 : 0xF0C060), x, 20f, x - 7f, 35f, x + 7f, 35f); c.Oval(x, 17f, 5f, 5f, Skin); c.Arc(x, 16f, 4f, 3f, 180f, 360f, i == 1 ? 0xE0B050 : 0x6A4028); }
                    c.Oval(28f, 56f, 8f, 9f, Ink.Of(0xA87848).Ball()); c.Oval(28f, 46f, 6f, 6f, Ink.Of(0xA87848).Ball()); c.Box(46f, 50f, 72f, 65f, 2f, Ink.Of(0xD85868).Bevel(2f)); c.Box(57f, 50f, 61f, 65f, 0f, Gold);
                    c.Line(70f, 12f, 52f, 64f, 5f, 5f, Ink.Of(0xFFFFFF).Alpha(0.35f)); c.Line(46f, 9f, 46f, 66f, 2f, 2f, 0x9A6A48); c.Oval(46f, 75f, 3f, 3f, Gold);
                    return c;
                case "mannequin":
                    c = new IconCanvas(50, 78, k);
                    c.Box(23f, 50f, 27f, 72f, 0f, Ink.Of(0x8A5A34).Column()); c.Oval(25f, 73f, 16f, 4f, Ink.Of(0x8A5A34).Ball()); c.Box(21f, 2f, 29f, 11f, 2f, Ink.Of(0x8A5A34).Column(0.5f));
                    c.Poly(3f, col.Mix(0xF0D4BC, 0.5f).Column(0.3f), 20f, 11f, 30f, 11f, 41f, 18f, 39f, 29f, 34f, 37f, 40f, 53f, 10f, 53f, 16f, 37f, 11f, 29f, 9f, 18f); c.Line(25f, 12f, 25f, 55f, 1.2f, 1.2f, 0xA88468); c.Path(3.4f, 0xF0D040, 17f, 14f, 15f, 33f, 20f, 46f); c.Path(3.4f, 0xF0D040, 33f, 14f, 36f, 30f);
                    return c;
                case "curtain":
                    c = new IconCanvas(106, 54, k);
                    c.Box(18f, 8f, 88f, 48f, 0f, 0xA8D4F0);
                    for (int s = -1; s <= 1; s += 2) { c.Poly(1f, col.Mix(0xFBF0FA, 0.5f).Bevel(3f), 53f + s * 46f, 6f, 53f + s * 4f, 6f, 53f + s * 18f, 26f, 53f + s * 33f, 34f, 53f + s * 27f, 51f, 53f + s * 46f, 51f); for (int i = 0; i < 3; i++) c.Path(1.3f, 0xC4A8C8, 53f + s * (42f - i * 9f), 8f, 53f + s * (41f - i * 4f), 32f, 53f + s * (43f - i * 5f), 50f); c.Box(53f + s * 39f - 7f, 31f, 53f + s * 39f + 7f, 36f, 2f, 0xF080B0); }
                    for (int i = 0; i < 10; i++) c.Oval(9f + i * 9.8f, 9f, 5f, 5.5f, 0xF8E8F6); c.Box(3f, 1f, 103f, 7f, 3f, Ink.Of(Gold).Bar(0.6f));
                    return c;
                case "stove":
                    c = new IconCanvas(84, 88, k);
                    c.Box(36f, 1f, 50f, 26f, 1f, iron.Column(0.4f)); c.Box(17f, 74f, 25f, 87f, 1f, iron.Dim(0.7f)); c.Box(61f, 74f, 69f, 87f, 1f, iron.Dim(0.7f));
                    c.Box(11f, 26f, 75f, 78f, 8f, iron.Mix(0x5E5450, 0.5f).Bevel(6f, 0.4f)); c.Box(6f, 22f, 80f, 31f, 3f, iron.Dim(1.2f).Bevel(3f, 0.4f)); c.Box(22f, 37f, 64f, 68f, 5f, 0x241612); c.Box(22f, 50f, 64f, 68f, 4f, 0xA83810); Flame(c, 34f, 67f, 1.05f); Flame(c, 51f, 67f, 1.15f);
                    for (int i = 0; i < 3; i++) c.Box(31f + i * 11f, 37f, 33f + i * 11f, 68f, 0f, 0x2A2A2E); c.Oval(69f, 52f, 3f, 3f, Ink.Of(Gold).Ball());
                    return c;
                case "rug":
                    c = new IconCanvas(106, 80, k);
                    c.Poly(4f, col.Mix(0xD0AC84, 0.5f).Bevel(5f), 20f, 16f, 30f, 6f, 44f, 14f, 62f, 14f, 76f, 6f, 86f, 16f, 98f, 24f, 88f, 38f, 90f, 54f, 100f, 66f, 84f, 70f, 70f, 66f, 53f, 74f, 36f, 66f, 22f, 70f, 6f, 66f, 16f, 54f, 18f, 38f, 8f, 24f);
                    c.Oval(53f, 40f, 25f, 19f, Ink.Of(0xF2E2C8).Bevel(6f)); for (int i = 0; i < 16; i++) { float a = i * MathF.PI / 8f; c.Line(53f + MathF.Cos(a) * 31f, 40f + MathF.Sin(a) * 23f, 53f + MathF.Cos(a) * 36f, 40f + MathF.Sin(a) * 27f, 1.8f, 1f, 0x8E6C48); }
                    return c;
                case "firewood":
                    c = new IconCanvas(74, 54, k);
                    for (int i = 0; i < 5; i++) { float x = 13f + i * 12f; c.Turn(-24f + i * 12f, x, 30f); c.Box(x - 5f, 8f - (i % 2) * 5f, x + 5f, 36f, 2f, Ink.Of(0x8A5A34).Column()); c.Oval(x, 8f - (i % 2) * 5f, 5f, 3.4f, 0xE8C48C); c.Oval(x, 8f - (i % 2) * 5f, 2.4f, 1.6f, 0xB08450); }
                    c.Turn(); c.Poly(3f, Ink.Of(0xC89A5C).Bevel(4f), 5f, 29f, 69f, 29f, 62f, 50f, 12f, 50f); for (int j = 0; j < 3; j++) for (int i = 0; i < 6; i++) c.Box(9f + i * 10f + (j % 2) * 5f, 31f + j * 6.5f, 15f + i * 10f + (j % 2) * 5f, 34f + j * 6.5f, 1f, Ink.Of(0x8A6434).On);
                    return c;
                case "plant":
                    c = new IconCanvas(56, 80, k);
                    for (int i = 0; i < 5; i++) Leaf(c, 28f, 54f, i == 2 ? 50f : 38f, 16f, -64f + i * 32f, i % 2 == 0 ? col.Mix(0x48A848, 0.5f) : Ink.Of(0x74CC60));
                    c.Poly(2f, Ink.Of(0xC86E44).Column(0.3f), 12f, 56f, 44f, 56f, 39f, 77f, 17f, 77f); c.Box(8f, 51f, 48f, 60f, 2f, Ink.Of(0xDC8254).Column(0.3f));
                    return c;
                case "arch":
                    c = new IconCanvas(96, 86, k);
                    c.Arc(48f, 46f, 36f, 7f, 180f, 360f, wood.Bevel(3f)); c.Box(8.5f, 46f, 15.5f, 85f, 1f, wood.Column()); c.Box(80.5f, 46f, 87.5f, 85f, 1f, wood.Column());
                    for (int i = 0; i < 17; i++) { float t = i / 16f, x, y; if (t < 0.25f) { x = 12f; y = 80f - t * 136f; } else if (t > 0.75f) { x = 84f; y = 80f - (1f - t) * 136f; } else { float a = MathF.PI * (t - 0.25f) * 2f; x = 48f - MathF.Cos(a) * 36f; y = 46f - MathF.Sin(a) * 36f; } c.Oval(x + (i % 2 == 0 ? 3f : -3f), y, 7.5f, 6.5f, Ink.Of(i % 3 == 0 ? 0x6CC850 : 0x469C3C).Ball()); if (i % 4 == 1) { c.Oval(x, y, 4.2f, 4.2f, 0xF088B0); c.Oval(x, y, 1.6f, 1.6f, 0xFFF0A0); } }
                    return c;
                case "cage":
                    c = new IconCanvas(74, 56, k);
                    c.Arc(37f, 5f, 3.4f, 2f, 0f, 360f, Gold); c.Arc(37f, 28f, 19f, 3f, 180f, 360f, Gold); for (int i = 0; i < 5; i++) { float x = 20f + i * 8.5f; c.Line(x, i == 0 || i == 4 ? 22f : i == 2 ? 9f : 12f, x, 47f, 2.6f, 2.6f, col.Mix(Gold, 0.6f)); }
                    c.Line(18f, 28f, 56f, 28f, 2.4f, 2.4f, Gold); c.Box(14f, 46f, 60f, 53f, 2f, Ink.Of(0xC89030).Bar(0.5f)); c.Line(28f, 38f, 46f, 38f, 3f, 3f, 0x8A5A34);
                    return c;
                case "bookshelf":
                    c = new IconCanvas(92, 86, k);
                    c.Box(4f, 2f, 88f, 84f, 2f, col.Mix(0x9A6238, 0.5f).Bevel(4f, 0.2f)); int[] spine = { 0xC84840, 0x4878C0, 0xE0B040, 0x58A050, 0x8A58A8, 0xE8DCC0, 0x38888C };
                    for (int row = 0; row < 3; row++) { float y = 9f + row * 25f; c.Box(10f, y, 82f, y + 20f, 0f, 0x38220F); float x = 11f; for (int i = 0; i < 9 && x < 74f; i++) { float w = 6f + (i * 5 + row * 3) % 4, h = 14f + (i * 7 + row * 5) % 6; c.Box(x, y + 20f - h, x + w, y + 20f, 0.5f, Ink.Of(spine[(i * 3 + row * 2) % 7]).Column()); x += w + 0.8f; } }
                    return c;
                case "armchair":
                    c = new IconCanvas(92, 58, k);
                    c.Box(18f, 50f, 24f, 57f, 0f, 0x5A3A22); c.Box(68f, 50f, 74f, 57f, 0f, 0x5A3A22); c.Box(18f, 2f, 74f, 44f, 11f, col.Mix(0xA83A4C, 0.5f).Bevel(7f)); for (int i = 0; i < 3; i++) c.Oval(33f + i * 13f, 16f, 2f, 2f, 0x5E1A28);
                    c.Box(24f, 31f, 68f, 45f, 5f, col.Mix(0xC85468, 0.5f).Bevel(5f)); c.Box(14f, 42f, 78f, 53f, 3f, col.Mix(0x983044, 0.5f).Bevel(3f)); for (int s = -1; s <= 1; s += 2) c.Box(46f + s * 33f - 9f, 22f, 46f + s * 33f + 9f, 53f, 8f, col.Mix(0xB04458, 0.5f).Bevel(5f));
                    return c;
                case "globe":
                    c = new IconCanvas(74, 56, k);
                    c.Box(34f, 44f, 40f, 52f, 0f, Ink.Of(0x9A6434).Column()); c.Box(23f, 50f, 51f, 55f, 2f, Ink.Of(0x9A6434).Bevel(2f)); c.Arc(37f, 24f, 22f, 3.6f, -60f, 130f, Ink.Of(Gold).Bevel(1.6f, 0.6f)); c.Oval(37f, 24f, 18.5f, 18.5f, Ink.Of(0x3C8CE0).Ball(0.8f));
                    c.Poly(2f, Ink.Of(0x66BC58).On, 24f, 15f, 33f, 9f, 40f, 13f, 36f, 19f, 33f, 26f, 26f, 23f); c.Poly(2f, Ink.Of(0x66BC58).On, 41f, 24f, 50f, 20f, 53f, 29f, 45f, 38f, 41f, 32f); c.Oval(31f, 35f, 4f, 2.6f, Ink.Of(0x66BC58).On);
                    return c;
            }
            return null;
        }
    }
}
