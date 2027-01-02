using System;
using Dollcov.Core.Items;

namespace Dollcov.Core.Icons
{
    /// <summary>총 부착물의 그림. 총구는 오른쪽이다. 검은 쇠붙이뿐이라 윤곽과 눈에 띄는 한 곳(유리, 불빛, 구멍)으로 가른다.</summary>
    public static partial class ItemPicture
    {
        static readonly Ink s_Metal = 0x6E747E, s_Dark = 0x464A52, s_Deep = 0x24262C, s_Light = 0xA2A8B2, s_Glass = 0x62B4EE;

        /// <summary>눕힌 조준경: 몸통 굵기, 앞 유리 통, 뒤 눈 통, 조절 나사.</summary>
        static IconCanvas Scope(float w, float front, float body, int knobs, int marks, Ink ring, float k)
        {
            var c = new IconCanvas(w, 52, k);
            float y = 24f, f = front * 0.5f, b = body * 0.5f;
            for (int s = 0; s < 2; s++) { float x = w * (s == 0 ? 0.34f : 0.62f); c.Box(x - 5f, y, x + 5f, 48f, 1f, s_Dark.Bevel(2f)); }
            c.Box(w * 0.26f, 43f, w * 0.7f, 50f, 1f, s_Dark.Bevel(2f));
            c.Box(w * 0.18f, y - b, w * 0.8f, y + b, 1f, s_Metal.Bar(0.5f));
            c.Poly(1f, s_Metal.Bar(0.5f), w * 0.72f, y - b, w * 0.8f, y - f, w - 6f, y - f, w - 6f, y + f, w * 0.8f, y + f, w * 0.72f, y + b);
            c.Poly(1f, s_Dark.Bar(0.3f), 5f, y - b - 3.5f, w * 0.2f, y - b - 3f, w * 0.25f, y - b, w * 0.25f, y + b, w * 0.2f, y + b + 3f, 5f, y + b + 3.5f);
            c.Oval(w - 6f, y, 5f, f + 1f, s_Deep); c.Oval(w - 5.5f, y, 3.6f, f - 1.5f, s_Glass.Ball(1f)); // 푸른 유리
            c.Oval(5f, y, 2.6f, b + 2.5f, s_Deep);
            for (int i = 0; i < knobs; i++) { float x = w * 0.48f + (i - (knobs - 1) * 0.5f) * 16f; c.Box(x - 6f, y - b - 9f, x + 6f, y - b + 1f, 1.5f, s_Dark.Column(0.4f)); for (int j = 0; j < 3; j++) c.Box(x - 4f + j * 3.5f, y - b - 8f, x - 3f + j * 3.5f, y - b, 0f, s_Light); }
            for (int i = 0; i < marks; i++) c.Box(w * 0.82f + i * 5f, y - f, w * 0.82f + 2.6f + i * 5f, y + f, 0f, ring.Bar(0.6f));
            return c;
        }

        static void Teeth(IconCanvas c, float x0, float x1, float y, float h, Ink k)
        {
            for (float x = x0; x + 4f <= x1; x += 7f) c.Box(x, y, x + 4f, y + h, 0.5f, k.Bevel(1f));
        }

        /// <summary>구멍 뚫린 총열 덮개. 길이와 구멍 수가 길수록 많다.</summary>
        static IconCanvas Guard(float w, int holes, Ink body, float k)
        {
            var c = new IconCanvas(w, 46, k);
            c.Box(1f, 18f, w - 1f, 28f, 1f, s_Deep.Bar(0.4f));
            Teeth(c, 7f, w - 6f, 2f, 7f, body.Dim(0.9f)); Teeth(c, 7f, w - 6f, 37f, 7f, body.Dim(0.75f));
            c.Box(6f, 6f, w - 6f, 40f, 3f, body.Bar(0.4f));
            float step = (w - 20f) / holes;
            for (int i = 0; i < holes; i++) c.Box(10f + i * step + 2f, 17f, 10f + (i + 1) * step - 2f, 28f, 4f, s_Deep);
            return c;
        }

        static IconCanvas Tube(float w, float d, Ink body, float k)
        {
            var c = new IconCanvas(w, 50, k);
            c.Box(2f, 25f - d * 0.5f, w - 2f, 25f + d * 0.5f, 2f, body.Bar(0.6f));
            return c;
        }

        static IconCanvas Gear(string name, ItemDefinition def, float k)
        {
            IconCanvas c;
            Ink col = def.Color, body = s_Metal.Mix(col, 0.25f);
            switch (name)
            {
                case "iron": // 가늠구멍과 가늠쇠
                    c = new IconCanvas(74, 50, k);
                    c.Box(4f, 40f, 70f, 48f, 1f, s_Dark.Bevel(2f)); Teeth(c, 8f, 68f, 37f, 5f, s_Metal);
                    c.Box(13f, 28f, 27f, 42f, 1f, s_Metal.Bevel(2f)); c.Arc(20f, 17f, 11f, 6f, 0f, 360f, s_Metal.Bevel(2.4f, 0.4f));
                    c.Poly(1f, s_Metal.Bevel(2f), 50f, 42f, 53f, 26f, 61f, 26f, 64f, 42f); c.Path(3.4f, s_Metal, 48f, 8f, 50f, 27f, 64f, 27f, 66f, 8f); c.Line(57f, 27f, 57f, 9f, 4f, 4f, s_Light); c.Oval(57f, 9f, 3f, 3f, 0x58F080);
                    return c;
                case "reddot": // 낮은 몸에 세운 둥근 유리와 붉은 점
                    c = new IconCanvas(74, 52, k);
                    c.Box(8f, 38f, 64f, 50f, 2f, s_Dark.Bevel(2f)); c.Box(4f, 34f, 40f, 44f, 3f, s_Metal.Bevel(3f)); c.Box(10f, 29f, 20f, 36f, 2f, s_Dark.Bevel(2f));
                    c.Oval(46f, 21f, 20f, 20f, s_Metal.Bevel(4f, 0.4f)); c.Oval(46f, 21f, 14.5f, 14.5f, Ink.Of(0x243A52)); c.Oval(46f, 21f, 14.5f, 14.5f, Ink.Of(0x6090C0).Alpha(0.5f).Ball(0.9f));
                    c.Oval(46f, 21f, 7f, 7f, Ink.Of(0xFF3020).Alpha(0.35f)); c.Oval(46f, 21f, 4f, 4f, 0xFF4030); c.Oval(46f, 21f, 1.6f, 1.6f, 0xFFE0D0);
                    return c;
                case "holo": // 네모 창과 초록 고리 점
                    c = new IconCanvas(74, 52, k);
                    c.Box(4f, 37f, 70f, 50f, 2f, s_Dark.Bevel(2f)); c.Oval(13f, 43f, 3f, 3f, s_Light); c.Oval(61f, 43f, 3f, 3f, s_Light);
                    c.Box(11f, 2f, 63f, 40f, 5f, s_Metal.Bevel(3f, 0.3f)); c.Box(17f, 8f, 57f, 35f, 2f, 0x1E4038);
                    c.Poly(0f, Ink.Of(0x8CE0C0).Alpha(0.35f), 20f, 8f, 33f, 8f, 23f, 35f, 17f, 35f, 17f, 16f);
                    c.Arc(38f, 21.5f, 9f, 2.4f, 0f, 360f, 0x50FF90); c.Oval(38f, 21.5f, 2.2f, 2.2f, 0xC0FFD8); c.Line(38f, 8.5f, 38f, 13f, 2f, 2f, 0x50FF90); c.Line(38f, 30f, 38f, 34.5f, 2f, 2f, 0x50FF90);
                    return c;
                case "scope2": return Scope(74f, 24f, 19f, 1, 0, Gold, k);
                case "scope4": return Scope(100f, 27f, 14f, 1, 1, 0xE8E8E8, k);
                case "scope8": return Scope(118f, 33f, 15f, 2, 2, Gold, k);
                case "scope16": return Scope(160f, 40f, 17f, 3, 3, 0xE04838, k);

                case "stockfixed": // 통짜 개머리판
                    c = new IconCanvas(104, 52, k);
                    c.Box(70f, 10f, 102f, 20f, 2f, s_Dark.Bar(0.5f));
                    c.Poly(3f, body.Mix(0x8A7658, 0.35f).Bevel(5f), 10f, 7f, 74f, 7f, 76f, 21f, 44f, 27f, 24f, 46f, 10f, 46f);
                    c.Box(3f, 4f, 12f, 50f, 3f, s_Deep.Bevel(2f)); c.Box(24f, 14f, 50f, 19f, 2f, s_Deep.Alpha(0.6f));
                    return c;
                case "stockfold": // 가는 쇠틀과 경첩
                    c = new IconCanvas(74, 52, k);
                    c.Path(5f, s_Light.Bevel(2.2f, 0.5f), 64f, 12f, 12f, 8f, 12f, 46f, 64f, 24f); c.Line(12f, 6f, 12f, 48f, 8f, 8f, s_Dark.Bevel(3f));
                    c.Box(56f, 6f, 72f, 30f, 2f, s_Dark.Bevel(3f)); c.Oval(64f, 18f, 4.5f, 4.5f, Ink.Of(Gold).Ball(0.6f)); c.Arc(37f, 30f, 13f, 2.6f, 20f, 120f, 0xFFC850); c.Poly(0.5f, 0xFFC850, 47f, 27f, 54f, 35f, 44f, 37f);
                    return c;
                case "stockcheek": // 높이 세운 뺨받침
                    c = new IconCanvas(104, 52, k);
                    c.Box(70f, 18f, 102f, 27f, 2f, s_Dark.Bar(0.5f));
                    c.Poly(3f, body.Bevel(4f), 12f, 16f, 76f, 16f, 76f, 28f, 52f, 31f, 44f, 44f, 12f, 47f); c.Poly(2f, Ink.Hole, 24f, 31f, 42f, 31f, 37f, 38f, 24f, 39f);
                    c.Box(3f, 12f, 13f, 50f, 3f, s_Deep.Bevel(2f)); c.Box(28f, 10f, 32f, 20f, 0f, s_Light); c.Box(56f, 10f, 60f, 20f, 0f, s_Light);
                    c.Box(20f, 2f, 70f, 13f, 5f, Ink.Of(0xB08A5C).Bevel(4f)); // 가죽 받침
                    return c;
                case "maglong": // 굽은 긴 탄창, 위로 보이는 탄
                case "magquick": // 짧고 당김 고리가 달린 탄창
                {
                    bool quick = name == "magquick";
                    c = quick ? new IconCanvas(74, 52, k) : new IconCanvas(50, 76, k);
                    float x = quick ? 22f : 6f, h = quick ? 36f : 70f, bend = quick ? 2f : 11f;
                    c.Line(x + 4f, 5f, x + 23f, 4f, 5.5f, 4f, Ink.Of(Brass).Bevel(2f, 0.7f)); c.Line(x + 23f, 4f, x + 29f, 4.5f, 4f, 1.5f, Ink.Of(Copper).Bevel(1.5f));
                    c.Poly(1.5f, body.Bevel(4f, 0.3f), x + 1f, 8f, x + 27f, 8f, x + 27f, h * 0.45f, x + 27f + bend, h - 1f, x + 1f + bend, h + 2f, x + 1f, h * 0.5f);
                    for (int i = 0; i < (quick ? 2 : 4); i++) { float t = (quick ? 17f : 20f) + i * (quick ? 8f : 12f), s = MathF.Max(0f, t / h - 0.45f) * bend * 1.6f; c.Line(x + 6f + s, t + 0.6f, x + 23f + s, t, 2.4f, 2.4f, s_Deep); }
                    c.Poly(2f, s_Dark.Bevel(2f), x - 1f + bend, h, x + 29f + bend, h - 2.5f, x + 29f + bend, h + 1f, x - 1f + bend, h + 3f);
                    if (!quick) return c;
                    c.Arc(x + 16f, 42f, 7f, 3.6f, 0f, 180f, Ink.Of(0xF08A28).Bevel(1.6f)); // 당김 고리와 빠름 표시
                    for (int i = 0; i < 2; i++) c.Path(3.2f, 0xFFC850, 56f + i * 8f, 14f, 62f + i * 8f, 21f, 56f + i * 8f, 28f);
                    return c;
                }
                case "magdrum":
                    c = new IconCanvas(104, 84, k);
                    c.Line(38f, 6f, 60f, 5f, 6f, 5f, Ink.Of(Brass).Bevel(2f, 0.7f)); c.Line(60f, 5f, 67f, 5.5f, 5f, 1.5f, Ink.Of(Copper).Bevel(2f));
                    c.Box(36f, 9f, 68f, 40f, 2f, body.Bevel(4f, 0.3f)); c.Oval(52f, 51f, 31f, 31f, body.Dim(0.95f).Bevel(6f, 0.5f)); c.Arc(52f, 51f, 21f, 2f, 0f, 360f, s_Deep);
                    for (int i = 0; i < 8; i++) { c.Turn(i * 45f, 52f, 51f); c.Box(50f, 26f, 54f, 40f, 1.5f, s_Dark); }
                    c.Turn(); c.Oval(52f, 51f, 8f, 8f, s_Light.Ball(0.7f));
                    return c;
                case "griprubber": // 굵고 오톨도톨하다
                case "gripslim": // 가늘고 매끈하다
                {
                    bool slim = name == "gripslim";
                    c = new IconCanvas(74, 52, k);
                    c.Box(16f, 2f, 56f, 11f, 2f, s_Light.Bevel(2f));
                    if (slim) { c.Poly(2f, Ink.Of(0x9A8468).Bevel(4f, 0.4f), 31f, 11f, 46f, 11f, 41f, 48f, 24f, 48f); c.Line(36f, 16f, 30f, 44f, 2f, 2f, 0x5E4E3A); return c; }
                    c.Poly(3f, Ink.Of(0x4E5058).Bevel(4f), 27f, 11f, 50f, 11f, 50f, 20f, 47f, 24f, 47f, 32f, 42f, 36f, 42f, 47f, 16f, 47f);
                    for (int i = 0; i < 4; i++) for (int j = 0; j < 3; j++) c.Oval(28f + j * 6f - i * 2f, 17f + i * 7.5f, 1.7f, 1.7f, 0x9CA0AA);
                    return c;
                }
                case "barrelshort": c = Tube(84f, 15f, s_Light, k); c.Box(2f, 12f, 22f, 38f, 2f, body.Bar(0.5f)); c.Oval(81f, 25f, 2.8f, 7f, s_Deep); return c;
                case "barrellong":
                    c = Tube(168f, 13f, s_Light, k); c.Box(2f, 12f, 24f, 38f, 2f, body.Bar(0.5f)); c.Box(24f, 15f, 54f, 35f, 1f, body.Dim(1.1f).Bar(0.5f));
                    for (int i = 0; i < 4; i++) c.Box(60f + i * 9f, 19f, 65f + i * 9f, 31f, 0f, s_Dark.Bar(0.4f));
                    c.Box(112f, 14f, 122f, 31f, 1f, s_Dark.Bevel(2f)); c.Oval(165f, 25f, 2.6f, 6f, s_Deep);
                    return c;
                case "suppressor":
                    c = Tube(112f, 28f, Ink.Of(0x565A64), k); c.Box(0.5f, 17f, 9f, 33f, 1f, s_Light.Bar(0.6f)); c.Box(12f, 11f, 18f, 39f, 0f, s_Dark.Bar(0.3f));
                    for (int i = 0; i < 3; i++) c.Box(24f + i * 5f, 11f, 26f + i * 5f, 39f, 0f, s_Deep.Bar(0.2f));
                    c.Box(98f, 11f, 100f, 39f, 0f, s_Deep); c.Oval(109.5f, 25f, 3.4f, 13.5f, s_Dark); c.Oval(110f, 25f, 1.8f, 5f, 0x0C0C0E);
                    return c;
                case "comp": // 넓은 구멍 둘
                    c = Tube(70f, 30f, s_Metal, k); c.Box(2f, 15f, 12f, 35f, 1f, s_Light.Bar(0.5f));
                    for (int i = 0; i < 2; i++) { c.Turn(14f, 29f + i * 19f, 25f); c.Box(23f + i * 19f, 13f, 34f + i * 19f, 37f, 3f, s_Deep); }
                    c.Turn(); c.Path(3f, 0xFFC850, 24f, 6f, 29f, 1.5f, 34f, 6f); c.Path(3f, 0xFFC850, 43f, 6f, 48f, 1.5f, 53f, 6f);
                    return c;
                case "flashhider": // 앞으로 갈라진 살
                    c = new IconCanvas(74, 50, k);
                    c.Box(2f, 14f, 28f, 36f, 2f, s_Light.Bar(0.6f));
                    for (int i = 0; i < 3; i++) { float y = 10f + i * 15f; c.Line(26f, 18f + i * 7f, 70f, y, 7f, 8f, s_Metal.Bevel(3f, 0.5f)); }
                    c.Box(26f, 13f, 34f, 37f, 1f, s_Dark.Bar(0.4f));
                    return c;
                case "choke": // 좁아지는 테
                    c = new IconCanvas(74, 50, k);
                    c.Poly(2f, s_Metal.Bar(0.6f), 4f, 6f, 40f, 6f, 64f, 15f, 64f, 35f, 40f, 44f, 4f, 44f);
                    for (int i = 0; i < 6; i++) c.Box(8f + i * 5f, 5f, 10.4f + i * 5f, 45f, 0f, s_Deep.On);
                    c.Box(40f, 5f, 45f, 45f, 0f, Ink.Of(Gold).Bar(0.6f).On); c.Oval(66f, 25f, 4.5f, 12f, s_Light); c.Oval(66.5f, 25f, 2.6f, 7.5f, s_Deep);
                    return c;
                case "duckbill": // 위에서 본 납작한 부리
                    c = new IconCanvas(74, 52, k);
                    c.Box(2f, 15f, 26f, 37f, 2f, s_Light.Bar(0.5f));
                    c.Poly(2f, s_Metal.Bevel(4f, 0.4f), 24f, 15f, 56f, 3f, 70f, 3f, 70f, 49f, 56f, 49f, 24f, 37f);
                    c.Box(63f, 7f, 69f, 45f, 2f, s_Deep); c.Oval(44f, 18f, 3.6f, 3.6f, s_Deep); c.Oval(44f, 34f, 3.6f, 3.6f, s_Deep);
                    return c;
                case "guardshort": return Guard(70f, 2, body, k);
                case "guard": return Guard(104f, 3, body, k);
                case "guardlong": return Guard(168f, 6, body, k);
                case "gripvert":
                    c = new IconCanvas(50, 76, k);
                    c.Box(4f, 3f, 46f, 13f, 2f, s_Light.Bevel(2f)); Teeth(c, 8f, 44f, 1f, 4f, s_Metal);
                    c.Poly(5f, body.Column(0.3f), 15f, 14f, 35f, 14f, 37f, 30f, 35f, 48f, 36f, 68f, 14f, 68f, 15f, 48f, 13f, 30f);
                    for (int i = 0; i < 5; i++) c.Box(12f, 24f + i * 8f, 38f, 27f + i * 8f, 1f, s_Deep.On);
                    return c;
                case "gripangle":
                    c = new IconCanvas(74, 50, k);
                    c.Box(4f, 3f, 70f, 11f, 2f, s_Light.Bevel(2f)); Teeth(c, 8f, 68f, 1f, 4f, s_Metal);
                    c.Poly(3f, body.Bevel(5f, 0.3f), 8f, 13f, 66f, 13f, 32f, 45f, 14f, 45f); c.Poly(1f, Ink.Hole, 22f, 20f, 42f, 20f, 27f, 34f);
                    for (int i = 0; i < 3; i++) c.Line(41f + i * 6f, 34f - i * 6f, 36f + i * 6f, 29f - i * 6f, 2f, 2f, s_Deep);
                    return c;
                case "bipod":
                    c = new IconCanvas(96, 52, k);
                    for (int s = -1; s <= 1; s += 2) { c.Line(48f + s * 8f, 13f, 48f + s * 36f, 45f, 6.5f, 5f, s_Metal.Bevel(2.6f, 0.4f)); c.Line(48f + s * 20f, 27f, 48f + s * 36f, 45f, 4f, 4f, s_Light.Bevel(1.8f, 0.5f)); c.Box(48f + s * 38f - 7f, 43f, 48f + s * 38f + 7f, 50f, 2.5f, s_Deep.Bevel(2f)); }
                    c.Box(32f, 3f, 64f, 15f, 3f, s_Dark.Bevel(3f)); c.Oval(48f, 9f, 3.6f, 3.6f, s_Light.Ball(0.6f));
                    return c;
                case "laser":
                    c = new IconCanvas(76, 50, k);
                    c.Line(46f, 22f, 75f, 22f, 7f, 7f, Ink.Of(0xFF3020).Alpha(0.45f)); c.Line(46f, 22f, 75f, 22f, 2.6f, 2.6f, 0xFF8070);
                    c.Box(6f, 37f, 42f, 46f, 1f, s_Dark.Bevel(2f)); c.Box(2f, 8f, 46f, 38f, 4f, Ink.Of(0x6A3E40).Bevel(4f, 0.3f)); c.Box(44f, 13f, 51f, 31f, 2f, s_Dark.Bevel(2f));
                    c.Box(9f, 14f, 32f, 24f, 1.5f, 0xF2C83C); c.Poly(0.3f, 0x302008, 20.5f, 15.5f, 26f, 23f, 15f, 23f); c.Oval(37f, 30f, 3f, 3f, 0xFF4030);
                    return c;
                case "light":
                    c = new IconCanvas(76, 52, k);
                    c.Poly(0f, Ink.Of(0xFFF2A0).Alpha(0.55f), 50f, 14f, 75f, 3f, 75f, 47f, 50f, 36f);
                    c.Box(12f, 36f, 34f, 46f, 1f, s_Dark.Bevel(2f)); c.Box(2f, 15f, 38f, 35f, 3f, body.Bar(0.6f)); c.Poly(1.5f, s_Metal.Bar(0.6f), 34f, 16f, 42f, 9f, 52f, 9f, 52f, 41f, 42f, 41f, 34f, 34f);
                    for (int i = 0; i < 4; i++) c.Box(8f + i * 6f, 15f, 10.5f + i * 6f, 35f, 0f, s_Deep.On);
                    c.Oval(53f, 25f, 4f, 15f, 0xFFFBD8);
                    return c;
                case "launcher": // 굵은 통과 유탄 머리
                    c = new IconCanvas(112, 52, k);
                    c.Box(18f, 1f, 96f, 9f, 1f, s_Dark.Bevel(2f)); c.Poly(2f, s_Dark.Bevel(3f), 18f, 24f, 32f, 24f, 26f, 49f, 13f, 49f);
                    c.Oval(98f, 22f, 12f, 12f, Ink.Of(0xE0B83C).Ball(0.6f));
                    c.Box(12f, 7f, 96f, 37f, 3f, Ink.Of(0x6E7C50).Bar(0.4f)); c.Box(88f, 5f, 98f, 39f, 2f, s_Metal.Bar(0.6f)); for (int i = 0; i < 4; i++) c.Box(50f + i * 8f, 8f, 53f + i * 8f, 36f, 0f, 0x3A442A);
                    c.Arc(40f, 38f, 7f, 2.8f, 0f, 180f, s_Metal);
                    return c;
                case "undershotgun": // 가는 통과 붉은 산탄
                    c = new IconCanvas(112, 52, k);
                    c.Box(10f, 2f, 70f, 9f, 1f, s_Dark.Bevel(2f)); c.Box(40f, 10f, 110f, 23f, 1f, s_Light.Bar(0.6f)); c.Box(40f, 25f, 98f, 34f, 1f, s_Metal.Bar(0.5f));
                    c.Box(6f, 8f, 48f, 34f, 3f, body.Mix(0x8A6848, 0.4f).Bevel(4f, 0.3f)); c.Box(58f, 21f, 88f, 38f, 3f, Ink.Of(0x9A6A42).Bar(0.2f)); for (int i = 0; i < 4; i++) c.Box(62f + i * 6f, 22f, 64.5f + i * 6f, 37f, 0f, 0x5E3E24);
                    c.Box(18f, 14f, 38f, 24f, 1f, s_Deep); c.Box(23f, 15.5f, 37f, 22.5f, 1f, Ink.Of(0xD03A34).Bar(0.4f)); c.Box(19f, 15.5f, 24f, 22.5f, 0f, Ink.Of(Brass).Bar(0.6f));
                    c.Poly(2f, s_Dark.Bevel(3f), 8f, 33f, 21f, 33f, 15f, 49f, 4f, 49f);
                    return c;
            }
            return null;
        }
    }
}
