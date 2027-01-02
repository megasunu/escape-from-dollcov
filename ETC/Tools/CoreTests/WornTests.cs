using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using Dollcov.Core.Gear;
using Dollcov.Core.Items;

/// <summary>걸친 장비(배낭, 몸통·머리 방어구, 신발)의 모양: 그물이 성한가, 몸에 맞는가, 눈과 팔을 막지 않는가, 너무 무겁지 않은가.</summary>
static class WornTests
{
    static WornFit Body(float w = 1f, float h = 1f, float waist = 1f, float chest = 1f, float limb = 1f)
    {
        float hip = 0.78f * h;
        return WornFit.Custom(hip, h, w, waist, chest, new Vector3(0.19f * w, hip + 0.48f * h, 0f), limb, hip + 0.69f * h, 0.36f * h, 0.04f * h, limb, Math.Clamp(limb, 0.75f, 1.15f)); // 발 크기는 0.85~1.15 까지 꾸밀 수 있다
    }

    public static void Run(Action<bool, string> check)
    {
        var bad = new List<string>();
        void Want(bool ok, string why) { if (!ok && bad.Count < 12) bad.Add(why); }

        var packs = ItemDatabase.All.Where(d => d.Backpack != null).ToList();
        var vests = ItemDatabase.All.Where(d => d.Armor != null && d.Armor.Slot == ArmorSlot.Body).ToList();
        var hats = ItemDatabase.All.Where(d => d.Armor != null && d.Armor.Slot == ArmorSlot.Head).ToList();
        var boots = ItemDatabase.All.Where(d => d.Armor != null && d.Armor.Slot == ArmorSlot.Feet).ToList();
        check(packs.Count >= 2 && vests.Count >= 3 && hats.Count >= 3 && boots.Count >= 3, "걸친 장비: 물건이 모두 있음");
        check(packs.Select(d => WornSet.Of(d, null, null, null).Pack).Distinct().Count() == packs.Count, "걸친 장비: 배낭마다 갈래가 다름");
        check(vests.Select(d => WornSet.Of(null, d, null, null).Vest).Distinct().Count() == 3 && hats.Select(d => WornSet.Of(null, null, d, null).Helmet).Distinct().Count() == 3
            && boots.Select(d => WornSet.Of(null, null, null, d).Boots).Distinct().Count() == 3, "걸친 장비: 방어구는 등급마다 모양이 다름");
        check(!WornSet.Of(null, null, null, null).Any && !WornSet.Of(null, hats[0], null, null).Any, "걸친 장비: 벗었거나 칸이 맞지 않으면 아무것도 없음");
        check(WornSet.Of(packs[0], vests[0], null, null).Equals(WornSet.Of(packs[0], vests[0], null, null)) && !WornSet.Of(packs[0], vests[0], null, null).Equals(WornSet.Of(packs[1], vests[0], null, null)), "걸친 장비: 같은 차림만 같다고 봄");

        var big = new ItemDefinition { Id = "시험", Color = 0x555555, Backpack = new BackpackStats { GridWidth = 8, GridHeight = 9 } };
        var tiny = new ItemDefinition { Id = "시험", Color = 0x555555, Backpack = new BackpackStats { GridWidth = 1, GridHeight = 1 } };
        var bodies = new[] { Body(), Body(0.92f, 0.95f, 0.77f, 0.83f, 0.8f), Body(1.07f, 1.05f, 1.12f, 1.12f, 1.25f), Body(0.92f, 1.05f, 1.12f, 0.83f, 0.85f) };
        int most = 0;
        for (int b = 0; b < bodies.Length; b++)
            for (int t = 0; t < 3; t++)
                foreach (bool fine in new[] { true, false })
                {
                    var pack = t == 0 ? packs[0] : t == 1 ? packs[1] : b % 2 == 0 ? big : tiny;
                    var f = bodies[b];
                    var s = new WornShape(WornSet.Of(pack, vests[t], hats[t], boots[t]), f, fine);
                    string name = $"몸 {b} 차림 {t + 1}{(fine ? "" : " 간단")}";
                    foreach (var (joint, mesh) in s.Parts) Sound(mesh, name + " " + joint, Want);
                    if (fine && pack != big && pack != tiny) most = Math.Max(most, s.Faces);
                    foreach (var (joint, mesh) in s.Parts)
                    {
                        if (joint == WornJoint.Spine)
                        {
                            // 늘어뜨린 팔이 지나는 자리를 넓게 막지 않는다 (배낭 옆 주머니까지)
                            Want(mesh.V.Max(v => MathF.Abs(v.X)) < f.Shoulder.X + 0.02f, name + " 팔 자리를 막음 " + mesh.V.Max(v => MathF.Abs(v.X)));
                            // 얼굴보다 낮다 (턱은 머리 가운데에서 0.16 아래)
                            Want(mesh.V.Where(v => v.Z > 0.02f).Max(v => v.Y) + f.SpineY < f.HeadY - 0.1f, name + " 앞이 턱까지 올라옴");
                            Want(mesh.V.Min(v => v.Z) >= s.PackBackZ - 0.03f, name + " 배낭 깊이가 적힌 것과 다름");
                            Want(mesh.V.Min(v => v.Y) + f.SpineY > f.T(0.79f), name + " 치마까지 내려옴");
                        }
                        else if (joint == WornJoint.Head)
                            // 눈과 눈썹은 트여 있다 (보안경과 가리개는 올려 썼다)
                            Want(!mesh.V.Any(v => v.Z > 0.08f && v.Y < 0.06f && MathF.Abs(v.X) < 0.12f), name + " 눈을 가림");
                        else if (joint == WornJoint.AnkleL || joint == WornJoint.AnkleR)
                        {
                            float low = mesh.V.Min(v => v.Y) + f.AnkleH;
                            Want(low > -0.001f && low < 0.006f, name + $" 밑창 높이 {low:0.000}");
                            Want(mesh.V.Max(v => MathF.Abs(v.X)) < 0.075f, name + " 두 신발이 겹침");
                        }
                    }
                    Want(s.ChestDepth > 0f && s.ChestDepth < 0.05f, name + " 가슴 두께");
                    // 총을 두는 거리보다 앞으로 나온 것은 주머니뿐이다
                    Press(s, f, name, Want);
                }
        check(bad.Count == 0, "걸친 장비: " + string.Join(" / ", bad));
        check(most < 11000, $"걸친 장비: 모두 걸친 면 수 {most}");
    }

    static void Press(WornShape s, WornFit f, string name, Action<bool, string> want)
    {
        for (int i = 0; i < 400; i++)
        {
            float a = i * 2.39996f, y = -0.2f + i % 20 * 0.03f, r = 0.05f + i % 7 * 0.05f;
            var p = new Vector3(MathF.Sin(a) * r, y, MathF.Cos(a) * r);
            var q = p;
            bool moved = s.Press(ref q);
            want(moved || q == p, name + " 누르지 않은 머리카락이 움직임");
            want(q.Length() <= p.Length() + 0.03f && q.Y <= p.Y + 1e-5f, name + " 누른 머리카락이 밖으로 나감");
            if (moved) want(new Vector2(q.X, q.Z).Length() < 0.215f && q.Y < 0.245f, name + " 머리카락이 덮개를 뚫음");
            if (y < 0f) want(!moved, name + " 테 아래의 머리카락을 누름");
            float z = p.Z, z2;
            bool over = s.Drape(p.X, f.HeadY + y * 2f, ref z);
            z2 = z;
            want(z <= p.Z && (over || z == p.Z), name + " 머리카락을 배낭 쪽으로 당김");
            if (over && !s.Drape(p.X, f.HeadY + y * 2f, ref z2)) want(z < 0f, name + " 배낭 위로 넘기지 못함");
        }
    }

    /// <summary>그물이 성한가: 수가 맞고, 법선의 길이가 1 이고, 색이 0~1 이고, 세모가 법선 쪽을 본다.</summary>
    static void Sound(GearMesh m, string name, Action<bool, string> want)
    {
        bool ok = m.T.Length > 0 && m.N.Length == m.V.Length && m.C.Length == m.V.Length && m.S.Length == m.V.Length && m.V.Length < 65000;
        for (int i = 0; i < m.V.Length && ok; i++)
            ok = float.IsFinite(m.V[i].LengthSquared()) && MathF.Abs(m.N[i].Length() - 1f) < 0.01f && m.C[i].X >= 0f && m.C[i].X <= 1f && m.C[i].Y <= 1f && m.C[i].Z <= 1f && m.C[i].W >= 0f && m.C[i].W <= 1f;
        want(ok, name + " 꼭짓점이 상함");
        int bad = 0;
        for (int i = 0; i < m.T.Length; i += 3)
        {
            int a = m.T[i], b = m.T[i + 1], c = m.T[i + 2];
            if (Vector3.Dot(Vector3.Cross(m.V[b] - m.V[a], m.V[c] - m.V[a]), m.N[a] + m.N[b] + m.N[c]) <= 0f) bad++;
        }
        want(bad == 0, name + $" 뒤집힌 세모 {bad}");
    }
}
