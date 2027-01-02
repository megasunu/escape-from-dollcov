using System.Collections.Generic;
using Dollcov.Core.Progress;
using UnityEngine;

namespace Dollcov.Game
{
    /// <summary>
    /// 일하는 탈것들(굴착기, 트랙터, 지게차, 눈썰매차, 기관차, 화물 열차)과, 충돌체를 상자로 따로 두는 탈것에 거푸집 그물을 다는 곳.
    /// </summary>
    public partial class RaidWorld
    {
        /// <summary>충돌체를 따로 두는 탈것의 거푸집.</summary>
        enum VehKind { Ambulance, Forklift, Boxcar, Ship }

        static void ShapeVehicle(Mold m, VehKind kind)
        {
            switch (kind)
            {
                case VehKind.Ambulance: ShapeAmbulance(m); break;
                case VehKind.Forklift: ShapeForklift(m); break;
                case VehKind.Boxcar: ShapeBoxcar(m); break;
                default: ShapeShip(m); break;
            }
        }

        /// <summary>갈래마다 한 번만 만든 그물을 물건에 단다.</summary>
        void HangVehicle(Transform g, VehKind kind, int v)
        {
            if (!Surfaces.Available) return;
            // 물건 거푸집(0 이상)과 컨테이너(-1 ~ -99)의 열쇠와 겹치지 않는 자리
            int key = -1000 - ((int)kind * 8 + v);
            if (!m_Molds.TryGetValue(key, out var list))
            {
                var m = new Mold { V = v };
                ShapeVehicle(m, kind);
                list = new List<(Surf, Mesh)>();
                foreach (var kv in m.Parts)
                {
                    var mesh = kv.Value.Bake("거푸집 탈것 " + kind);
                    mesh.UploadMeshData(true);
                    m_Meshes.Add(mesh);
                    list.Add((kv.Key, mesh));
                }
                m_Molds[key] = list;
            }
            foreach (var (s, mesh) in list)
            {
                var go = new GameObject(s.ToString());
                go.transform.SetParent(g, false);
                Skin(go, mesh, s);
            }
        }

        /// <summary>그리지 않고 막기만 하는 상자. 자리와 크기, 차례는 <see cref="Part"/> 의 막는 상자와 같다.</summary>
        void Block(Transform parent, Vector3 c, Vector3 size, Color col, Surf surf, Quaternion? turn = null)
        {
            if (!Surfaces.Available) { Part(parent, c, size, col, surf, true, turn); return; }
            var go = new GameObject("막음");
            go.transform.SetParent(parent, false);
            go.transform.localPosition = c;
            go.transform.localRotation = turn ?? Quaternion.identity;
            go.transform.localScale = size;
            go.AddComponent<BoxCollider>();
            var tag = go.AddComponent<SurfaceTag>();
            tag.Surf = surf;
            tag.Tint = col;
        }

        static void ShapeExcavator(Mold m)
        {
            var v = new Veh(m);
            int n = m.V;
            Color y = Of4(n, Rgb(0.76f, 0.57f, 0.16f), Rgb(0.72f, 0.42f, 0.16f)), dark = Rgb(0.13f, 0.13f, 0.14f);
            var coat = new Coat(y, 0.2f + n * 0.1f, n + 110);
            // 무한궤도: 둥근 띠와 디딤판, 굴림 바퀴
            foreach (float x in s_Sides)
            {
                var belt = new Vector2[17];
                for (int k = 0; k < 17; k++)
                {
                    // 앞바퀴 둘레(8칸) → 뒷바퀴 둘레
                    float a = k < 8 ? -90f + k * 180f / 7f : k < 16 ? 90f + (k - 8) * 180f / 7f : -90f, z = k < 8 || k == 16 ? 1.1f : -1.9f;
                    belt[k] = new Vector2(z + Mathf.Cos(a * Mathf.Deg2Rad) * 0.38f, 0.41f + Mathf.Sin(a * Mathf.Deg2Rad) * 0.38f);
                }
                v.Band(x * 1f - 0.27f, x * 1f + 0.27f, new Coat(dark, 0f, 1, 0.2f, 0.6f), true, belt);
                for (int k = 0; k < 11; k++) { float z = -1.9f + k * 0.3f; v.B(x, 0.8f, z, 0.56f, 0.04f, 0.1f, dark * 1.9f); v.B(x, 0.03f, z, 0.56f, 0.05f, 0.1f, dark * 1.9f); }
                for (int k = 0; k < 5; k++) { float a = (-60f + k * 30f) * Mathf.Deg2Rad; v.B(x, 0.41f + Mathf.Sin(a) * 0.39f, 1.1f + Mathf.Cos(a) * 0.39f, 0.56f, 0.1f, 0.04f, dark * 1.9f, Surf.Metal, -(-60f + k * 30f)); v.B(x, 0.41f + Mathf.Sin(a) * 0.39f, -1.9f - Mathf.Cos(a) * 0.39f, 0.56f, 0.1f, 0.04f, dark * 1.9f, Surf.Metal, -60f + k * 30f); }
                v.B(x, 0.42f, -0.4f, 0.4f, 0.34f, 2.9f, dark * 0.7f);
                foreach (float e in s_Sides) foreach (float z in new[] { -1.9f, 1.1f }) v.C(x + e * 0.24f, 0.41f, z, 0.05f, 0.27f, 0.27f, Veh.Dark * 3f, Surf.Metal, 0, 90, 10, null, true);
                for (int k = 0; k < 4; k++) v.C(x * 1.25f, 0.28f, -1.35f + k * 0.63f, 0.05f, 0.16f, 0.16f, Veh.Dark * 3f, Surf.Metal, 0, 90, 8, null, true);
                v.B(x * 1.26f, 0.5f, -0.4f, 0.04f, 0.16f, 2.2f, y * 0.7f);
            }
            v.B(0, 0.55f, -0.4f, 1.5f, 0.24f, 1.2f, dark * 2f); v.C(0, 0.76f, -0.5f, 0.2f, 0.72f, 0.72f, dark * 2.2f, Surf.Metal, 0, 0, 14);
            // 윗몸과 뒤의 둥근 무게추
            v.Stack(coat, true, new Tier(0.86f, 1.12f, -1.9f, 0.52f, 0.14f), new Tier(1.4f, 1.15f, -1.95f, 0.52f, 0.16f), new Tier(1.68f, 1.12f, -1.9f, 0.5f, 0.16f), new Tier(1.74f, 1.02f, -1.8f, 0.42f, 0.16f));
            v.Stack(new Coat(Rgb(0.27f, 0.27f, 0.28f), 0.2f, 3), true, new Tier(0.9f, 1.08f, -2.32f, -1.7f, 0.3f), new Tier(1.64f, 1.1f, -2.36f, -1.7f, 0.32f), new Tier(1.76f, 1f, -2.26f, -1.7f, 0.3f));
            for (int k = 0; k < 4; k++) v.Q(new Vector3(-0.9f + k * 0.5f, 1.15f, -2.365f), new Vector3(-0.65f + k * 0.5f, 1.15f, -2.365f), new Vector3(-0.45f + k * 0.5f, 1.4f, -2.365f), new Vector3(-0.7f + k * 0.5f, 1.4f, -2.365f), Vector3.back, y);
            v.Fx(1.157f, 1.25f, -1.1f, 0.5f, 1f, dark); for (int k = 0; k < 5; k++) v.Fx(1.16f, 1.06f + k * 0.095f, -1.1f, 0.03f, 0.94f, y * 0.7f);
            v.C(0.5f, 1.95f, -1.35f, 0.42f, 0.06f, 0.06f, Veh.Dark * 2.5f, Surf.Metal, 0, 0, 8, Veh.Gloom); v.B(0.3f, 1.78f, -0.9f, 0.8f, 0.06f, 0.8f, y * 0.85f);
            v.B(1.14f, 1.9f, -0.3f, 0.03f, 0.03f, 1.4f, dark * 2f); foreach (float z in new[] { -1f, 0.35f }) v.B(1.14f, 1.8f, z, 0.03f, 0.2f, 0.03f, dark * 2f);
            // 운전칸 (왼쪽)
            var cabCoat = new Coat(y, 0.15f, n + 120);
            var k0 = new Cabin(1.55f, 0.5f, -0.56f, 0.66f, 2.78f, 0.46f, -0.52f, 0.56f);
            CabAt(v, cabCoat, -0.6f, k0, n);
            // 팔: 굽은 큰팔과 작은팔, 기름 막대, 이 달린 삽
            Boom(v, coat, 0.45f, 0.19f, new Vector2(0.3f, 1.35f), new Vector2(1.15f, 2.45f), new Vector2(1.95f, 2.72f), 0.44f, 0.3f);
            Boom(v, coat, 0.45f, 0.15f, new Vector2(1.7f, 2.86f), new Vector2(2.3f, 1.75f), new Vector2(2.52f, 0.95f), 0.36f, 0.22f);
            v.Bar(new Vector3(0.45f, 1.3f, 0.75f), new Vector3(0.45f, 2.06f, 1.2f), 0.13f, dark * 2f); v.Bar(new Vector3(0.45f, 2f, 1.15f), new Vector3(0.45f, 2.3f, 1.34f), 0.07f, Veh.Chrome);
            v.Bar(new Vector3(0.45f, 2.68f, 1.05f), new Vector3(0.45f, 2.98f, 1.72f), 0.11f, dark * 2f); v.Bar(new Vector3(0.63f, 1.9f, 2.42f), new Vector3(0.63f, 1.15f, 2.62f), 0.06f, Veh.Chrome);
            foreach (var j in new[] { new Vector2(1.92f, 2.72f), new Vector2(2.52f, 0.95f) }) v.C(0.45f, j.y, j.x, 0.44f, 0.09f, 0.09f, dark * 2.5f, Surf.Metal, 0, 90, 8, null, true);
            var bucket = new Coat(Rgb(0.33f, 0.32f, 0.31f), 0.45f, 8);
            v.Band(0.02f, 0.88f, bucket, true, new Vector2(2.62f, 0.98f), new Vector2(2.72f, 0.7f), new Vector2(2.66f, 0.36f), new Vector2(2.4f, 0.16f), new Vector2(2.1f, 0.16f));
            foreach (float x in new[] { 0.03f, 0.87f }) { Side(x, 1f); Side(x, -1f); }
            for (int k = 0; k < 5; k++) v.B(0.1f + k * 0.175f, 0.15f, 2.02f, 0.07f, 0.06f, 0.2f, Veh.Chrome * 0.9f, Surf.Metal, 8f);
            v.Dial(1.157f, 1.58f, 0.2f, 0.07f, Veh.Lamp, Veh.Chrome);

            void Side(float x, float d)
            {
                var c = Rgb(0.3f, 0.29f, 0.28f);
                v.Q(new Vector3(x, 0.16f, 2.1f), new Vector3(x, 0.16f, 2.4f), new Vector3(x, 0.36f, 2.66f), new Vector3(x, 0.62f, 2.3f), Vector3.right * d, c); v.Q(new Vector3(x, 0.62f, 2.3f), new Vector3(x, 0.36f, 2.66f), new Vector3(x, 0.7f, 2.72f), new Vector3(x, 0.98f, 2.62f), Vector3.right * d, c * 1.1f);
            }
        }

        /// <summary>한쪽으로 치우친 네모난 운전칸: 창과 지붕 테.</summary>
        static void CabAt(Veh v, in Coat coat, float x, in Cabin k, int n)
        {
            // 기둥은 상자로 세우고 그 사이를 유리로 막는다
            var c = Color.Lerp(Rgb(0.3f, 0.3f, 0.3f), Rgb(0.76f, 0.57f, 0.16f), 0.75f);
            for (int s = 0; s < 4; s++)
            {
                var o = s == 0 ? Vector3.forward : s == 1 ? Vector3.back : s == 2 ? Vector3.left : Vector3.right;
                var at = new Vector3(x, 0, 0);
                v.Pane(k.On(s, 0f, 0f, 0f) + at, k.On(s, 1f, 0f, 0f) + at, k.On(s, 1f, 1f, 0f) + at, k.On(s, 0f, 1f, 0f) + at, o, n == 1 && s == 0 || n == 3 && s == 2, n + s);
                v.Bar(k.On(s < 2 ? s : 1 - (s - 2), s % 2 == 0 ? 0.02f : 0.98f, 0f, 0f) + at, k.On(s < 2 ? s : 1 - (s - 2), s % 2 == 0 ? 0.02f : 0.98f, 1f, 0f) + at, 0.08f, c);
            }
            v.Bar(k.On(2, 0.5f, 0f, 0.01f) + new Vector3(x, 0, 0), k.On(2, 0.5f, 1f, 0.01f) + new Vector3(x, 0, 0), 0.05f, c);
            v.B(x, k.Y1 + 0.05f, 0.02f, 1.06f, 0.1f, 1.28f, c); v.B(x, k.Y1 + 0.11f, -0.05f, 0.5f, 0.03f, 0.5f, Veh.GlassLow * 2f);
            foreach (float e in s_Sides) v.B(x + e * 0.36f, k.Y1 + 0.05f, 0.69f, 0.16f, 0.1f, 0.06f, Veh.Lamp, Surf.Metal, 0, 0, 0, 0f);
            v.B(x - 0.6f, 2.3f, 0.66f, 0.12f, 0.26f, 0.05f, Veh.Dark);
            v.Q(new Vector3(x - 0.2f, 1.72f, k.F0 + 0.03f), new Vector3(x - 0.17f, 1.7f, k.F0 + 0.03f), new Vector3(x + 0.2f, 2.3f, k.F0 - 0.02f), new Vector3(x + 0.17f, 2.32f, k.F0 - 0.02f), Vector3.forward, Veh.Dark * 0.5f);
        }

        /// <summary>한 번 굽은 팔 (z, y 세 점). 굽은 데가 가장 굵다.</summary>
        static void Boom(Veh v, in Coat coat, float x, float half, Vector2 a, Vector2 b, Vector2 c, float thick, float thin)
        {
            Vector2 d0 = Up(b.x - a.x, b.y - a.y), d2 = Up(c.x - b.x, c.y - b.y), d1 = Up(c.x - a.x, c.y - a.y);
            var p = new Vector3[20]; var q = new Color[20];
            for (int r = 0; r < 4; r++)
            {
                // 네 모서리를 도는 고리 (오른쪽 아래 → 오른쪽 위 → 왼쪽 위 → 왼쪽 아래)
                var o = r == 0 ? a : r == 3 ? c : b; var u = r == 0 ? d0 : r == 3 ? d2 : d1;
                if (r == 1) o = new Vector2(Mathf.Lerp(a.x, b.x, 0.9f), Mathf.Lerp(a.y, b.y, 0.9f)); else if (r == 2) o = new Vector2(Mathf.Lerp(b.x, c.x, 0.1f), Mathf.Lerp(b.y, c.y, 0.1f));
                float t = (r == 0 || r == 3 ? thin : thick) * 0.5f;
                for (int k = 0; k < 5; k++)
                {
                    float sx = k == 0 || k == 1 || k == 4 ? half : -half, sy = k == 1 || k == 2 ? t : -t;
                    p[r * 5 + k] = new Vector3(x + sx, o.y + u.y * sy, o.x + u.x * sy);
                    q[r * 5 + k] = coat.At(p[r * 5 + k].x, p[r * 5 + k].y + 0.8f, p[r * 5 + k].z);
                }
            }
            v.Sheet(p, q, 4, 5, true, false, 0.8f);

            static Vector2 Up(float z, float y) { float l = Mathf.Sqrt(z * z + y * y); return new Vector2(-y / l, z / l); }
        }

        static void ShapeTractor(Mold m)
        {
            var v = new Veh(m);
            int n = m.V;
            Color c = Of4(n, Rgb(0.6f, 0.2f, 0.15f), Rgb(0.24f, 0.42f, 0.3f), Rgb(0.28f, 0.4f, 0.54f), Rgb(0.7f, 0.52f, 0.2f)), iron = s_Iron, cream = Rgb(0.76f, 0.72f, 0.6f), seat = Rgb(0.15f, 0.14f, 0.13f);
            var coat = new Coat(c, 0.2f + n * 0.12f, n + 130);
            v.Stack(coat, true, new Tier(0.72f, 0.3f, -0.1f, 1.66f, 0.08f), new Tier(1.12f, 0.33f, -0.1f, 1.7f, 0.1f), new Tier(1.28f, 0.27f, -0.1f, 1.62f, 0.12f), new Tier(1.33f, 0.16f, 0f, 1.5f, 0.1f));
            v.B(0, 0.68f, 0.8f, 0.44f, 0.3f, 1.7f, iron * 0.7f); v.B(0, 0.75f, -0.65f, 0.62f, 0.42f, 1.1f, iron * 0.8f);
            v.Fz(0, 0.98f, 1.706f, 0.5f, 0.42f, 1f, Veh.Dark); for (int k = 0; k < 6; k++) v.Fz(-0.2f + k * 0.08f, 0.98f, 1.71f, 0.02f, 0.4f, 1f, cream * 0.8f);
            foreach (float x in s_Sides)
            {
                v.C(x * 0.44f, 1.08f, 1.5f, 0.16f, 0.06f, 0.12f, c * 0.8f, Surf.Metal, 90, 0, 10, Veh.Lamp); v.B(x * 0.36f, 1.02f, 1.48f, 0.1f, 0.03f, 0.04f, iron);
                v.Fx(x * 0.334f, 0.98f, 0.75f, 0.16f, 1.1f, cream, cream, 0.05f); for (int k = 0; k < 5; k++) v.Fx(x * 0.337f, 0.98f, 0.35f + k * 0.2f, 0.14f, 0.04f, Veh.Dark);
                // 뒷바퀴와 흙받기, 앞바퀴
                v.Wheel(x * 0.92f, 0.66f, -0.75f, 0.63f, 0.38f, true, n == 2 && x > 0f, cream, 16); v.Lugs(x * 0.92f, n == 2 && x > 0f ? 0.56f : 0.66f, -0.75f, 0.63f, 0.38f, 16);
                v.Guard(x * 0.94f, 0.66f, -0.75f, 0.76f, 0.44f, 30f, 168f, coat, 7);
                v.Wheel(x * 0.73f, 0.38f, 1.3f, 0.37f, 0.22f, true, n == 1 && x < 0f, cream, 12);
                v.B(x * 0.45f, 0.62f, 0.05f, 0.34f, 0.04f, 0.5f, iron * 1.2f);
                v.B(x * 0.5f, 1.66f, -0.95f, 0.05f, 1f, 0.05f, iron); v.B(x * 0.5f, 1.72f, 0.1f, 0.05f, 0.9f, 0.05f, iron);
                v.Fz(x * 0.7f, 1.3f, -1.27f, 0.12f, 0.1f, -1f, Veh.Tail);
            }
            v.B(0, 0.38f, 1.3f, 1.1f, 0.12f, 0.14f, iron); v.C(0, 0.66f, -0.75f, 1.2f, 0.1f, 0.1f, iron, Surf.Metal, 0, 90, 8);
            v.S(0, 1.12f, -0.72f, 0.56f, 0.2f, 0.52f, seat, Surf.Metal); v.B(0, 1.34f, -0.98f, 0.5f, 0.4f, 0.08f, seat, Surf.Metal, -10f); v.C(0, 0.98f, -0.72f, 0.2f, 0.05f, 0.05f, iron);
            v.C(0, 1.3f, -0.18f, 0.5f, 0.025f, 0.025f, iron, Surf.Metal, -32f); v.C(0, 1.5f, -0.3f, 0.035f, 0.2f, 0.2f, seat, Surf.Metal, -32f, 0, 12, seat * 2.2f, true);
            v.C(0.2f, 1.62f, 0.95f, 0.66f, 0.045f, 0.045f, iron, Surf.Metal, 0, 0, 8); v.C(0.2f, 1.98f, 0.96f, 0.12f, 0.055f, 0.07f, iron * 1.2f, Surf.Metal, 16f, 0, 8, Veh.Gloom);
            v.Stack(coat, true, new Tier(2.12f, 0.64f, -1.14f, 0.34f, 0.1f), new Tier(2.17f, 0.64f, -1.14f, 0.34f, 0.1f), new Tier(2.2f, 0.5f, -1f, 0.2f, 0.1f));
            v.Bar(new Vector3(0.25f, 0.6f, -1.15f), new Vector3(0.3f, 0.42f, -1.72f), 0.06f, iron * 1.2f); v.Bar(new Vector3(-0.25f, 0.6f, -1.15f), new Vector3(-0.3f, 0.42f, -1.72f), 0.06f, iron * 1.2f); v.B(0, 0.5f, -1.3f, 0.2f, 0.08f, 0.5f, iron);
            if (n % 2 == 1)
            {
                // 뒤에 단 쟁기
                v.B(0, 0.44f, -1.62f, 1.2f, 0.08f, 0.08f, s_Rusty); for (int k = 0; k < 4; k++) v.B(-0.45f + k * 0.3f, 0.24f, -1.66f, 0.04f, 0.42f, 0.14f, s_Rusty * 1.1f, Surf.Metal, -22f);
            }
            else v.B(0, 0.95f, -1.28f, 0.7f, 0.34f, 0.24f, c * 0.75f);
        }

        /// <summary>지게차. 충돌체 둘은 예전 상자와 같은 자리다.</summary>
        void BuildForklift(Transform root, Fr f)
        {
            var g = Group(root, f, "지게차");
            Block(g, new Vector3(0, 0.65f, -0.45f), new Vector3(1.2f, 0.8f, 1.6f), new Color(0.78f, 0.6f, 0.18f), Surf.Metal);
            Block(g, new Vector3(0, 1.05f, 0.45f), new Vector3(0.9f, 1.9f, 0.12f), new Color(0.17f, 0.18f, 0.19f), Surf.Metal);
            HangVehicle(g, VehKind.Forklift, new Dice(f.P).I(4));
        }

        static void ShapeForklift(Mold m)
        {
            var v = new Veh(m);
            int n = m.V;
            Color c = Of4(n, Rgb(0.78f, 0.58f, 0.18f), Rgb(0.72f, 0.38f, 0.16f), Rgb(0.78f, 0.58f, 0.18f), Rgb(0.34f, 0.46f, 0.5f)), dark = Rgb(0.17f, 0.18f, 0.19f), steel = s_Steel;
            var coat = new Coat(c, 0.16f + n * 0.1f, n + 140);
            // 몸통과 뒤의 무게추
            v.Stack(coat, true, new Tier(0.3f, 0.5f, -1.1f, 0.3f, 0.06f), new Tier(0.62f, 0.58f, -1.1f, 0.3f, 0.08f), new Tier(0.72f, 0.54f, -1.08f, 0.28f, 0.08f));
            v.Stack(new Coat(dark * 1.3f, 0.12f, 4), true, new Tier(0.28f, 0.52f, -1.24f, -0.82f, 0.2f), new Tier(0.9f, 0.58f, -1.28f, -0.78f, 0.24f), new Tier(1.05f, 0.5f, -1.2f, -0.8f, 0.2f));
            v.Stack(coat, true, new Tier(0.7f, 0.38f, -0.8f, -0.2f, 0.08f), new Tier(1.02f, 0.36f, -0.78f, -0.24f, 0.08f));
            for (int k = 0; k < 3; k++) v.Q(new Vector3(-0.42f + k * 0.28f, 0.55f, -1.285f), new Vector3(-0.28f + k * 0.28f, 0.55f, -1.285f), new Vector3(-0.14f + k * 0.28f, 0.78f, -1.285f), new Vector3(-0.28f + k * 0.28f, 0.78f, -1.285f), Vector3.back, c);
            v.S(0, 1.08f, -0.48f, 0.5f, 0.16f, 0.46f, dark * 0.8f, Surf.Metal); v.B(0, 1.3f, -0.73f, 0.46f, 0.42f, 0.09f, dark * 0.8f, Surf.Metal, -8f);
            v.C(0, 1f, 0.1f, 0.5f, 0.03f, 0.03f, dark, Surf.Metal, -24f); v.C(0, 1.24f, 0f, 0.03f, 0.16f, 0.16f, dark, Surf.Metal, -24f, 0, 12, dark * 2f, true); for (int k = 0; k < 3; k++) v.B(0.3f + k * 0.07f, 0.95f, 0.14f, 0.02f, 0.34f, 0.02f, steel);
            v.B(0, 0.86f, 0.24f, 0.9f, 0.34f, 0.06f, c * 0.95f);
            // 머리 위 지붕틀
            foreach (float x in s_Sides)
            {
                v.Bar(new Vector3(x * 0.52f, 0.7f, -1f), new Vector3(x * 0.48f, 2.03f, -0.86f), 0.06f, dark); v.Bar(new Vector3(x * 0.52f, 0.7f, 0.28f), new Vector3(x * 0.48f, 2.03f, 0.14f), 0.06f, dark); v.B(x * 0.48f, 2.05f, -0.36f, 0.06f, 0.06f, 1.06f, dark);
                v.B(x * 0.4f, 1.86f, 0.24f, 0.12f, 0.12f, 0.08f, Veh.Dark); v.Fz(x * 0.4f, 1.86f, 0.285f, 0.09f, 0.09f, 1f, Veh.Lamp);
                // 세움대: 바깥 기둥과 안 기둥, 사슬
                v.B(x * 0.39f, 1.05f, 0.45f, 0.1f, 1.94f, 0.13f, dark); v.B(x * 0.28f, 1.02f, 0.47f, 0.06f, 1.86f, 0.09f, dark * 1.6f); v.B(x * 0.1f, 1.02f, 0.45f, 0.025f, 1.8f, 0.03f, steel * 0.7f);
                // 발: ㄴ 자
                v.B(x * 0.27f, 0.42f, 0.57f, 0.13f, 0.62f, 0.045f, steel * 0.9f); v.B(x * 0.27f, 0.1f, 0.92f, 0.13f, 0.045f, 0.74f, steel);
            }
            for (int k = 0; k < 6; k++) v.B(0, 2.05f, -0.82f + k * 0.18f, 0.94f, 0.04f, 0.04f, dark);
            foreach (float y in new[] { 0.16f, 1.1f, 1.96f }) v.B(0, y, 0.45f, 0.86f, 0.08f, 0.1f, dark * 1.2f);
            v.C(0, 0.95f, 0.43f, 1.5f, 0.045f, 0.045f, steel, Surf.Metal, 0, 0, 8);
            foreach (float y in new[] { 0.3f, 0.66f }) v.B(0, y, 0.545f, 0.86f, 0.07f, 0.04f, dark * 1.5f);
            for (int k = 0; k < 5; k++) v.B(-0.36f + k * 0.18f, 0.94f, 0.55f, 0.03f, 0.5f, 0.03f, dark * 1.5f); v.B(0, 1.2f, 0.55f, 0.76f, 0.04f, 0.03f, dark * 1.5f);
            v.C(0.3f, 2.14f, -0.7f, 0.1f, 0.06f, 0.05f, Rgb(0.95f, 0.58f, 0.12f), Surf.Metal, 0, 0, 8);
            if (n == 1 || n == 2)
            {
                // 발에 걸린 빈 깔판
                for (int k = 0; k < 5; k++) v.B(0, 0.245f, 0.68f + k * 0.145f, 1f, 0.025f, 0.11f, s_Timber * (1.2f + k % 2 * 0.15f), Surf.Wood, 0, 3f); foreach (float x in new[] { -0.44f, 0f, 0.44f }) v.B(x, 0.18f, 0.96f, 0.09f, 0.1f, 0.68f, s_Timber, Surf.Wood, 0, 3f);
            }
            foreach (float x in s_Sides) { v.Wheel(x * 0.64f, 0.28f, 0.12f, 0.28f, 0.2f, true, false, c * 0.8f, 12); v.Wheel(x * 0.6f, 0.23f, -0.92f, 0.23f, 0.18f, true, n == 3 && x < 0f, c * 0.8f, 12); v.Guard(x * 0.66f, 0.28f, 0.12f, 0.34f, 0.22f, 10f, 170f, coat, 5); }
        }

        static void ShapeSnowmobile(Mold m)
        {
            var v = new Veh(m);
            int n = m.V;
            Color c = Of4(n, Rgb(0.62f, 0.24f, 0.2f), Rgb(0.24f, 0.42f, 0.52f), Rgb(0.7f, 0.58f, 0.26f), Rgb(0.32f, 0.46f, 0.34f)), dark = Rgb(0.11f, 0.11f, 0.12f), iron = s_Iron;
            var coat = new Coat(c, 0.08f + n * 0.05f, n + 150, 0.07f, 0f);
            // 궤도와 디딤판
            v.Band(-0.23f, 0.23f, new Coat(dark, 0f, 1, 0.2f, 0f), true, new Vector2(0.2f, 0.06f), new Vector2(0.34f, 0.2f), new Vector2(0.2f, 0.34f), new Vector2(-1.2f, 0.36f), new Vector2(-1.34f, 0.2f), new Vector2(-1.2f, 0.05f), new Vector2(0.2f, 0.06f));
            for (int k = 0; k < 9; k++) v.B(0, 0.06f, -1.2f + k * 0.17f, 0.46f, 0.05f, 0.04f, dark * 1.8f);
            // 등과 안장
            v.Stack(coat, true, new Tier(0.3f, 0.34f, -1.36f, 0.3f, 0.08f), new Tier(0.42f, 0.32f, -1.38f, 0.3f, 0.1f), new Tier(0.46f, 0.24f, -1.3f, 0.3f, 0.1f));
            v.Stack(new Coat(dark, 0f, 2, 0.1f, 0f), true, new Tier(0.44f, 0.2f, -1.2f, 0.1f, 0.06f), new Tier(0.62f, 0.2f, -1.16f, 0.06f, 0.08f), new Tier(0.68f, 0.14f, -1.1f, 0f, 0.08f)); v.B(0, 0.72f, -0.95f, 0.36f, 0.14f, 0.36f, dark, Surf.Metal, -4f);
            // 앞 덮개: 코가 낮은 물방울 꼴
            v.Tube(coat, 12, true, true, 0f, new Hoop(1.16f, 0.3f, 0.12f, 0.07f), new Hoop(1.04f, 0.34f, 0.25f, 0.14f), new Hoop(0.75f, 0.42f, 0.36f, 0.22f), new Hoop(0.4f, 0.5f, 0.38f, 0.28f), new Hoop(0.12f, 0.52f, 0.3f, 0.26f), new Hoop(-0.06f, 0.52f, 0.22f, 0.2f));
            v.Q(new Vector3(-0.27f, 0.7f, 0.46f), new Vector3(0.27f, 0.7f, 0.46f), new Vector3(0.18f, 0.98f, 0.22f), new Vector3(-0.18f, 0.98f, 0.22f), Vector3.forward, Veh.GlassLow * 1.6f, Veh.GlassHigh * 1.2f); v.Q(new Vector3(-0.27f, 0.7f, 0.45f), new Vector3(0.27f, 0.7f, 0.45f), new Vector3(0.18f, 0.98f, 0.21f), new Vector3(-0.18f, 0.98f, 0.21f), Vector3.back, Veh.GlassLow * 1.6f, Veh.GlassHigh * 1.2f);
            v.B(0, 0.86f, 0.1f, 0.72f, 0.035f, 0.035f, iron); v.C(0, 0.76f, 0.14f, 0.24f, 0.03f, 0.03f, iron, Surf.Metal, 20f);
            foreach (float x in s_Sides)
            {
                v.B(x * 0.34f, 0.86f, 0.08f, 0.12f, 0.05f, 0.05f, dark);
                v.Q(new Vector3(x * 0.07f, 0.5f, 1.02f), new Vector3(x * 0.2f, 0.47f, 0.98f), new Vector3(x * 0.19f, 0.56f, 0.86f), new Vector3(x * 0.06f, 0.6f, 0.88f), new Vector3(0, 0.4f, 1f), Veh.Lamp);
                v.B(x * 0.37f, 0.2f, -0.35f, 0.14f, 0.03f, 1.1f, dark * 1.8f);
                // 썰매 날: 앞이 휘어 올라간다
                v.Band(x * 0.44f - 0.07f, x * 0.44f + 0.07f, new Coat(dark * 1.6f, 0f, 1, 0.1f, 0f), true, new Vector2(1.42f, 0.24f), new Vector2(1.34f, 0.1f), new Vector2(1.18f, 0.04f), new Vector2(0.2f, 0.04f));
                v.Bar(new Vector3(x * 0.44f, 0.06f, 0.74f), new Vector3(x * 0.25f, 0.4f, 0.66f), 0.045f, iron); v.Bar(new Vector3(x * 0.44f, 0.06f, 0.5f), new Vector3(x * 0.25f, 0.36f, 0.56f), 0.035f, iron);
            }
            v.Fz(0, 0.38f, -1.385f, 0.3f, 0.06f, -1f, Veh.Tail);
            if (n == 1 || n == 3) { v.B(0, 0.52f, -1.26f, 0.5f, 0.03f, 0.24f, iron); v.B(0, 0.64f, -1.26f, 0.42f, 0.2f, 0.2f, Of4(n, s_BagCloth), Surf.Metal, 0, 4f); }
        }

        static void ShapeLocomotive(Mold m)
        {
            var v = new Veh(m);
            Color black = Rgb(0.19f, 0.2f, 0.21f), red = Rgb(0.54f, 0.2f, 0.16f), brass = Rgb(0.68f, 0.54f, 0.28f), iron = s_Iron, steel = s_Steel;
            var bc = new Coat(black, 0.28f, 160); var rc = new Coat(red, 0.25f, 161);
            v.B(0, 1f, 0, 2.3f, 0.26f, 9.6f, black); v.B2(1.16f, 1.02f, 0, 0.05f, 0.16f, 9.6f, red * 0.9f);
            // 보일러: 마디마다 띠, 둥근 앞문
            v.Tube(bc, 18, true, false, 0f, new Hoop(4.58f, 2.15f, 0.62f), new Hoop(4.54f, 2.15f, 0.84f), new Hoop(4.46f, 2.15f, 0.94f), new Hoop(4.3f, 2.15f, 0.98f), new Hoop(2.4f, 2.15f, 0.98f), new Hoop(0.4f, 2.15f, 0.98f), new Hoop(-1.6f, 2.15f, 1.02f));
            foreach (float z in new[] { -0.9f, 0.3f, 1.6f, 2.9f, 4.1f }) v.Tube(new Coat(brass, 0.12f, 9, 0.07f, 0f), 18, false, false, 0f, new Hoop(z + 0.04f, 2.15f, 1f), new Hoop(z - 0.04f, 2.15f, 1f));
            v.C(0, 2.15f, 4.62f, 0.08f, 0.16f, 0.12f, brass, Surf.Metal, 90, 0, 10); v.B(0, 2.15f, 4.66f, 0.7f, 0.05f, 0.04f, steel, Surf.Metal, 0, 0, 25f); for (int k = 0; k < 8; k++) { float a = k * 45f * Mathf.Deg2Rad; v.C(Mathf.Cos(a) * 0.76f, 2.15f + Mathf.Sin(a) * 0.76f, 4.58f, 0.05f, 0.05f, 0.05f, steel * 0.7f, Surf.Metal, 90, 0, 6); }
            // 굴뚝, 김 모으는 돔, 모래 상자, 종
            v.C(0, 3.2f, 3.6f, 0.3f, 0.36f, 0.25f, black, Surf.Metal, 0, 0, 14); v.C(0, 3.6f, 3.6f, 0.6f, 0.24f, 0.28f, black, Surf.Metal, 0, 0, 14); v.C(0, 3.98f, 3.6f, 0.18f, 0.28f, 0.38f, black * 1.3f, Surf.Metal, 0, 0, 14, Veh.Gloom);
            v.C(0, 3.16f, 1.6f, 0.34f, 0.36f, 0.34f, brass, Surf.Metal, 0, 0, 14); v.S(0, 3.33f, 1.6f, 0.68f, 0.4f, 0.68f, brass); v.S(0, 3.15f, 0.2f, 0.66f, 0.56f, 0.8f, black * 1.1f);
            v.C(0, 3.35f, 2.55f, 0.22f, 0.16f, 0.07f, brass, Surf.Metal, 0, 0, 10); v.B2(0.19f, 3.28f, 2.55f, 0.03f, 0.36f, 0.05f, iron);
            v.C(0, 2.95f, 4.72f, 0.24f, 0.2f, 0.24f, brass * 0.9f, Surf.Metal, 90, 0, 12, Veh.Lamp); v.B(0, 3.08f, 4.5f, 0.1f, 0.1f, 0.5f, black);
            // 운전칸
            v.Stack(rc, false, new Tier(1.14f, 1.33f, -3.7f, -1.5f, 0.06f), new Tier(2.4f, 1.35f, -3.7f, -1.5f, 0.06f), new Tier(3.66f, 1.35f, -3.7f, -1.5f, 0.06f));
            const int Cols = 9;
            var p = new Vector3[Cols * 2]; var q = new Color[Cols * 2];
            for (int r = 0; r < 2; r++) for (int k = 0; k < Cols; k++) { float a = Mathf.Lerp(-1f, 1f, k / 8f); p[r * Cols + k] = new Vector3(-a * 1.5f, 3.92f - a * a * 0.26f, r == 0 ? -1.2f : -4f); q[r * Cols + k] = bc.At(a, 3.8f, r * 2f); }
            v.Sheet(p, q, 2, Cols, false, true); v.Sheet(p, q, 2, Cols); foreach (float z in new[] { -1.22f, -3.98f }) v.B(0, 3.72f, z, 2.5f, 0.12f, 0.04f, black);
            foreach (float x in s_Sides)
            {
                for (int k = 0; k < 2; k++) v.Pane(new Vector3(x * 1.357f, 2.55f, -3.4f + k * 0.95f), new Vector3(x * 1.357f, 2.55f, -2.6f + k * 0.95f), new Vector3(x * 1.357f, 3.3f, -2.6f + k * 0.95f), new Vector3(x * 1.357f, 3.3f, -3.4f + k * 0.95f), Vector3.right * x, (m.V + k) % 3 == 0, k + m.V);
                v.Fx(x * 1.358f, 1.95f, -2.6f, 0.05f, 2f, brass); v.Fx(x * 1.358f, 1.35f, -2.6f, 0.05f, 2f, brass); v.Fx(x * 1.36f, 1.65f, -2.6f, 0.26f, 0.9f, brass * 0.9f); v.Fx(x * 1.362f, 1.65f, -2.6f, 0.16f, 0.76f, black);
                v.Pane(new Vector3(x * 1.12f - 0.14f, 2.9f, -1.49f), new Vector3(x * 1.12f + 0.14f, 2.9f, -1.49f), new Vector3(x * 1.12f + 0.14f, 3.4f, -1.49f), new Vector3(x * 1.12f - 0.14f, 3.4f, -1.49f), Vector3.forward);
                // 손잡이 줄, 걷는 판, 실린더와 기름 막대, 발판
                v.B(x * 1.02f, 2.55f, 1.4f, 0.04f, 0.04f, 5.6f, brass * 0.9f); v.B(x * 1.14f, 1.52f, 1.4f, 0.42f, 0.05f, 5.8f, black * 1.3f);
                v.C(x * 1.16f, 0.8f, 3.6f, 1f, 0.3f, 0.3f, black * 1.2f, Surf.Metal, 90, 0, 12, steel, true); v.Bar(new Vector3(x * 1.27f, 0.8f, 3.1f), new Vector3(x * 1.27f, 0.62f, 2.4f), 0.09f, steel); v.B(x * 1.27f, 0.6f, 0.75f, 0.07f, 0.13f, 3.6f, steel);
                for (int k = 0; k < 3; k++) v.B(x * 1.24f, 0.35f + k * 0.3f, -1.75f, 0.24f, 0.04f, 0.4f, iron);
                foreach (float z in new[] { -1f, 0.7f, 2.4f }) Spoked(v, x, 0.74f, z, 0.72f, red, steel, iron);
                foreach (float z in new[] { 3.95f, -3.4f, -4.4f }) Spoked(v, x, 0.42f, z, 0.41f, black * 1.3f, steel, iron);
                v.C(x * 0.8f, 0.95f, 4.95f, 0.3f, 0.09f, 0.09f, iron, Surf.Metal, 90, 0, 8); v.C(x * 0.8f, 0.95f, 5.1f, 0.05f, 0.19f, 0.19f, iron * 1.3f, Surf.Metal, 90, 0, 10);
            }
            // 탄수칸과 석탄
            v.Stack(bc, false, new Tier(1.14f, 1.28f, -5f, -3.82f, 0.08f), new Tier(2.3f, 1.3f, -5f, -3.82f, 0.08f)); v.S(0, 2.2f, -4.4f, 2.3f, 0.95f, 1.1f, Rgb(0.09f, 0.09f, 0.1f), Surf.Rock, 0.14f, true, 5);
            // 앞 쇠살 (짐승막이)
            for (int k = 0; k < 9; k++) { float x = -0.96f + k * 0.24f; v.Bar(new Vector3(x, 0.86f, 4.82f), new Vector3(x * 1.05f, 0.14f, 5.12f - Mathf.Abs(x) * 0.16f), 0.07f, red); } v.B(0, 0.88f, 4.84f, 2.3f, 0.2f, 0.12f, red);
        }

        /// <summary>살 달린 쇠바퀴.</summary>
        static void Spoked(Veh v, float side, float y, float z, float r, Color c, Color tire, Color iron)
        {
            float x = side * 1.12f;
            v.C(x, y, z, 0.13f, r, r, tire * 0.85f, Surf.Metal, 0, 90, 18, null, true);
            v.Dial(side * 1.188f, y, z, r * 0.9f, Veh.Gloom, Veh.Gloom, 18);
            for (int k = 0; k < 4; k++) v.B(side * 1.19f, y, z, 0.02f, r * 1.84f, 0.06f, c, Surf.Metal, k * 45f + z * 20f);
            v.C(side * 1.18f, y, z, 0.1f, r * 0.22f, r * 0.22f, iron, Surf.Metal, 0, 90, 10, null, true); v.B(side * 1.192f, y - r * 0.55f, z, 0.03f, r * 0.5f, r * 0.7f, c * 0.8f);
        }

        /// <summary>화물 열차 한 칸. 막는 상자는 예전과 같은 자리다.</summary>
        void BuildBoxcar(Transform root, Fr f)
        {
            var g = Group(root, f, "화물 열차");
            var c = PickD(s_BoxcarPaints);
            Block(g, new Vector3(0, 2.2f, 0), new Vector3(2.8f, 2.5f, 9.6f), c, Surf.Metal);
            Block(g, new Vector3(0, 0.8f, 0), new Vector3(2.4f, 0.4f, 10f), new Color(0.2f, 0.2f, 0.21f), Surf.Metal);
            foreach (float z in new[] { -3.4f, 3.4f }) Block(g, new Vector3(0, 0.42f, z), new Vector3(1.8f, 0.7f, 2f), new Color(0.15f, 0.15f, 0.16f), Surf.Metal);
            HangVehicle(g, VehKind.Boxcar, (c.r == s_BoxcarPaints[0].r ? 0 : 1) + new Dice(f.P).I(2) * 2);
        }

        static readonly Color[] s_BoxcarPaints = { new Color(0.5f, 0.28f, 0.22f), new Color(0.3f, 0.4f, 0.36f) };

        static void ShapeBoxcar(Mold m)
        {
            var v = new Veh(m);
            Color c = s_BoxcarPaints[m.V % 2], iron = Rgb(0.2f, 0.2f, 0.21f), pale = Rgb(0.78f, 0.75f, 0.66f);
            bool open = m.V >= 2;
            var coat = new Coat(c, 0.38f, m.V + 170, 0.12f);
            // 몸통은 앞뒤로 잘게 끊어 녹이 번진다
            const int Rows = 9, Cols = 11;
            float[] ax = { 1.4f, 1.4f, 1.4f, 1.36f, 0.8f, 0f, -0.8f, -1.36f, -1.4f, -1.4f, -1.4f }, ay = { 0.96f, 2f, 3.3f, 3.42f, 3.56f, 3.62f, 3.56f, 3.42f, 3.3f, 2f, 0.96f };
            var p = new Vector3[Rows * Cols]; var q = new Color[Rows * Cols];
            var roof = new Coat(c * 0.72f, 0.5f, m.V + 171, 0.12f);
            for (int r = 0; r < Rows; r++) for (int k = 0; k < Cols; k++) { var a = new Vector3(ax[k], ay[k], 4.8f - r * 1.2f); p[r * Cols + k] = a; q[r * Cols + k] = k > 2 && k < 8 ? roof.At(a.x, a.y, a.z) : coat.At(a.x, a.y, a.z); }
            v.Sheet(p, q, Rows, Cols, false, true);
            foreach (float d in s_Sides)
            {
                v.Fz(0, 2.18f, d * 4.795f, 2.8f, 2.46f, d, c * 0.85f, c, 0.12f); v.Q(new Vector3(-1.36f, 3.4f, d * 4.795f), new Vector3(1.36f, 3.4f, d * 4.795f), new Vector3(0.8f, 3.56f, d * 4.795f), new Vector3(-0.8f, 3.56f, d * 4.795f), Vector3.forward * d, c, c, 0.12f);
                foreach (float x in new[] { -1.34f, -0.45f, 0.45f, 1.34f }) v.B(x, 2.2f, d * 4.82f, 0.1f, 2.5f, 0.06f, c * 0.82f);
                // 사다리, 손 제동 바퀴, 이음쇠
                for (int k = 0; k < 6; k++) v.B(d * 0.95f, 1.15f + k * 0.38f, d * 4.88f, 0.5f, 0.035f, 0.035f, iron * 1.6f);
                v.C(-d * 0.9f, 2.5f, d * 4.9f, 0.04f, 0.26f, 0.26f, iron * 1.5f, Surf.Metal, 90, 0, 12, null, true); v.B(0, 0.78f, d * 5.02f, 0.22f, 0.2f, 0.3f, iron * 1.3f); foreach (float x in s_Sides) v.C(x * 0.85f, 0.85f, d * 4.98f, 0.2f, 0.17f, 0.17f, iron * 1.3f, Surf.Metal, 90, 0, 10, null, true);
                // 밑 바퀴틀
                float bz = d * 3.4f;
                v.B(0, 0.62f, bz, 1.7f, 0.22f, 0.5f, iron);
                foreach (float x in s_Sides)
                {
                    v.B(x * 1f, 0.48f, bz, 0.1f, 0.2f, 1.9f, iron * 1.4f); v.B(x * 1.02f, 0.4f, bz, 0.12f, 0.3f, 0.4f, iron * 1.1f); for (int k = 0; k < 3; k++) v.C(x * 1.04f, 0.42f, bz + (k - 1) * 0.13f, 0.26f, 0.05f, 0.05f, s_Rusty, Surf.Metal, 0, 0, 6);
                    foreach (float e in s_Sides) { v.C(x * 0.86f, 0.4f, bz + e * 0.66f, 0.13f, 0.4f, 0.4f, s_Steel * 0.75f, Surf.Metal, 0, 90, 14, s_Rusty, true); v.B(x * 1.06f, 0.42f, bz + e * 0.66f, 0.08f, 0.2f, 0.22f, iron * 1.7f); }
                }
            }
            v.B(0, 0.86f, 0, 2.5f, 0.2f, 9.7f, iron);
            foreach (float x in s_Sides)
            {
                for (int k = 0; k < 9; k++) { float z = -4.72f + k * 1.18f; if (Mathf.Abs(z) < 1.1f) continue; v.B(x * 1.42f, 2.14f, z, 0.07f, 2.32f, 0.09f, c * 0.84f); }
                v.B(x * 1.43f, 3.3f, 0, 0.08f, 0.1f, 9.6f, c * 0.7f); v.B(x * 1.43f, 1f, 0, 0.08f, 0.12f, 9.6f, c * 0.7f);
                // 미닫이문: 골 진 문짝과 길, 손잡이. 열린 갈래는 반쯤 밀려 안이 들여다보인다
                float slide = open && x > 0f ? 1.05f : 0f;
                if (slide > 0f) { v.Fx(x * 1.405f, 2.14f, -0.3f, 2.1f, 1.8f, Veh.Gloom, Veh.Gloom); v.B(x * 1.36f, 1.4f, -0.5f, 0.1f, 0.7f, 0.8f, s_Timber * 1.2f, Surf.Wood); }
                v.B(x * 1.46f, 2.14f, slide, 0.05f, 2.16f, 2.2f, c * 1.08f); for (int k = 0; k < 5; k++) v.B(x * 1.49f, 1.3f + k * 0.42f, slide, 0.03f, 0.06f, 2.1f, c * 0.85f); foreach (float e in s_Sides) v.B(x * 1.49f, 2.14f, slide + e * 1.06f, 0.04f, 2.16f, 0.07f, c * 0.8f);
                v.B(x * 1.48f, 3.27f, 0.6f, 0.05f, 0.06f, 3.6f, iron * 1.6f); v.B(x * 1.48f, 1.04f, 0.6f, 0.05f, 0.06f, 3.6f, iron * 1.6f); v.B(x * 1.52f, 1.95f, slide - 0.9f, 0.04f, 0.4f, 0.06f, Veh.Chrome);
                v.Fx(x * 1.404f, 2.55f, -3.6f, 0.3f, 1f, pale, pale); v.Fx(x * 1.404f, 2.1f, -3.7f, 0.1f, 0.8f, pale); v.Fx(x * 1.404f, 1.92f, -3.8f, 0.07f, 0.6f, pale);
            }
            v.B(0, 3.66f, 0, 0.5f, 0.04f, 9.4f, c * 0.55f); for (int k = 0; k < 8; k++) v.B(0, 3.61f, -4.2f + k * 1.2f, 1.7f, 0.05f, 0.06f, c * 0.62f);
        }
    }
}
