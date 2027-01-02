using System.Collections.Generic;
using Dollcov.Core.Loot;
using UnityEngine;

namespace Dollcov.Game
{
    /// <summary>
    /// 뒤질 상자의 모습. 무기 상자는 길쭉한 국방색 쇠상자, 의료 상자는 붉은 십자를 두른 흰 가방, 금고는 다이얼과 손잡이가 달린 쇠문,
    /// 잡동사니는 나무 상자·공구함·뚜껑 달린 통 가운데 하나다. 뒤지면 뚜껑이나 문이 열린 채로 남는다.
    /// 충돌 상자는 예전과 같은 크기이고(<see cref="LootContainer.BodySize"/>), 앞은 +z 쪽이다.
    /// </summary>
    static class LootShapes
    {
        /// <summary>움직이는 부분: 축의 자리와, 다 열렸을 때의 돌림과 옮김.</summary>
        public struct Leaf
        {
            public Transform T;
            public Vector3 Shut, Slide, Turn;
        }

        enum Look { Guns, Medicine, Safe, Crate, Tools, Tub, Cache, Drop }

        static readonly Dictionary<int, List<(Surf surf, Mesh mesh)>> s_Meshes = new Dictionary<int, List<(Surf, Mesh)>>();
        static readonly Color s_Ink = new Color(0.1f, 0.1f, 0.11f), s_Steel = new Color(0.56f, 0.58f, 0.58f), s_Rust = new Color(0.42f, 0.25f, 0.15f), s_Pale = new Color(0.9f, 0.9f, 0.87f), s_Red = new Color(0.76f, 0.13f, 0.12f);

        static Color Rgb(float r, float g, float b) => new Color(r, g, b);

        /// <summary>막는 상자: 총알이 맞은 소리와 부스러기가 겉면을 따르게 한다.</summary>
        static void Solid(Transform root, Vector3 size, Surf surf, Color tint)
        {
            var go = new GameObject("막음");
            go.transform.SetParent(root, false);
            go.transform.localPosition = Vector3.up * size.y * 0.5f;
            go.AddComponent<BoxCollider>().size = size;
            var tag = go.AddComponent<SurfaceTag>();
            tag.Surf = surf;
            tag.Tint = tint;
        }

        /// <summary>뒤질 상자 하나를 짓는다. 질감 셰이더가 없으면 null 을 돌려주고 아무것도 만들지 않는다. 빛깔은 놓인 자리로 정한다.</summary>
        public static Leaf[] Build(Transform root, ContainerKind kind)
        {
            if (!Surfaces.Available) return null;
            var p = root.position;
            int v = Mathf.Abs(Mathf.RoundToInt(p.x * 5f) * 31 + Mathf.RoundToInt(p.z * 5f) * 17) % 6;
            var size = LootContainer.BodySize(kind);
            switch (kind)
            {
                case ContainerKind.Weapons: Solid(root, size, Surf.Metal, GunColor(v % 3)); return Make(root, Look.Guns, v % 3);
                case ContainerKind.Medical: Solid(root, size, Surf.Plaster, s_Pale); return Make(root, Look.Medicine, v % 2);
                case ContainerKind.Safe: Solid(root, size, Surf.Metal, SafeColor(v % 2)); return Make(root, Look.Safe, v % 2);
            }
            var look = v % 3 == 0 ? Look.Crate : v % 3 == 1 ? Look.Tools : Look.Tub;
            Solid(root, size, look == Look.Crate ? Surf.Wood : look == Look.Tools ? Surf.Metal : Surf.Plaster, look == Look.Crate ? Rgb(0.58f, 0.45f, 0.29f) : look == Look.Tools ? ToolColor(v / 3) : TubColor(v / 3));
            return Make(root, look, v / 3);
        }

        /// <summary>열쇠로 여는 보급고 (1.2 x 1.2 x 0.8m).</summary>
        public static Leaf[] BuildCache(Transform root)
        {
            if (!Surfaces.Available) return null;
            Solid(root, new Vector3(1.2f, 1.2f, 0.8f), Surf.Metal, Rgb(0.45f, 0.15f, 0.12f));
            return Make(root, Look.Cache, 0);
        }

        /// <summary>하늘에서 떨어지는 보급품 (한 변 1.3m, 높이 0.9m).</summary>
        public static Leaf[] BuildDrop(Transform root)
        {
            if (!Surfaces.Available) return null;
            Solid(root, new Vector3(1.3f, 0.9f, 1.3f), Surf.Metal, Rgb(0.25f, 0.32f, 0.5f));
            return Make(root, Look.Drop, 0);
        }

        /// <summary>바닥에 떨어뜨린 꾸러미: 끈으로 묶은 자루 (막지 않는다).</summary>
        public static bool BuildBundle(Transform root)
        {
            if (!Surfaces.Available) return false;
            if (!s_Meshes.TryGetValue(-1, out var l))
            {
                var parts = new Dictionary<Surf, SurfMesh>();
                var p = new StreetPen(parts, 5);
                var cloth = Rgb(0.44f, 0.4f, 0.29f);
                p.Sack(new Vector3(0, 0.12f, 0), new Vector3(0.48f, 0.25f, 0.34f), Quaternion.identity, cloth);
                foreach (float x in new[] { -0.1f, 0.1f }) p.Box(x, 0.13f, 0, 0.035f, 0.255f, 0.36f, cloth * 0.55f, Surf.Plaster);
                p.Rod(new Vector3(-0.1f, 0.25f, 0), new Vector3(0, 0.3f, 0), 0.014f, cloth * 0.5f, Surf.Plaster, 4); p.Rod(new Vector3(0, 0.3f, 0), new Vector3(0.1f, 0.25f, 0), 0.014f, cloth * 0.5f, Surf.Plaster, 4);
                l = s_Meshes[-1] = Bake(parts, "꾸러미");
            }
            Wear(root, l);
            return true;
        }

        // ── 그물 ─────────────────────────────

        /// <summary>같은 모습끼리 그물을 나눠 쓴다. 판이 끝나도 남겨 두고 다음 출격에서 다시 쓴다 (가짓수가 열댓 개뿐이다).</summary>
        static Leaf[] Make(Transform root, Look look, int v)
        {
            Wear(root, Part(look, v, 0));
            int n = look == Look.Cache ? 2 : 1;
            var l = new Leaf[n];
            for (int i = 0; i < n; i++)
            {
                var t = new GameObject("뚜껑").transform;
                t.SetParent(root, false);
                var (hinge, slide, turn) = Hinge(look, i);
                t.localPosition = hinge;
                Wear(t, Part(look, v, 1 + i));
                l[i] = new Leaf { T = t, Shut = hinge, Slide = slide, Turn = turn };
            }
            return l;
        }

        static (Vector3 hinge, Vector3 slide, Vector3 turn) Hinge(Look look, int leaf)
        {
            switch (look)
            {
                case Look.Guns: return (new Vector3(0, 0.42f, -0.34f), Vector3.zero, new Vector3(-82f, 0, 0));
                case Look.Medicine: return (new Vector3(0, 0.48f, -0.24f), Vector3.zero, new Vector3(-86f, 0, 0));
                case Look.Safe: return (new Vector3(-0.34f, 0, 0.33f), Vector3.zero, new Vector3(0, -105f, 0));
                case Look.Crate: return (new Vector3(0, 0.655f, 0), new Vector3(-0.3f, 0.02f, -0.24f), new Vector3(0, 24f, 0));
                case Look.Tools: return (new Vector3(0, 0.55f, -0.42f), Vector3.zero, new Vector3(-80f, 0, 0));
                case Look.Tub: return (new Vector3(0, 0.62f, 0), new Vector3(0.28f, 0.03f, -0.3f), new Vector3(0, -17f, 5f));
                case Look.Drop: return (new Vector3(0, 0.7f, -0.62f), Vector3.zero, new Vector3(-84f, 0, 0));
                default: return leaf == 0 ? (new Vector3(-0.58f, 0, 0.39f), Vector3.zero, new Vector3(0, -112f, 0)) : (new Vector3(0.58f, 0, 0.39f), Vector3.zero, new Vector3(0, 98f, 0));
            }
        }

        static List<(Surf surf, Mesh mesh)> Part(Look look, int v, int part)
        {
            int key = ((int)look * 8 + v) * 4 + part;
            if (s_Meshes.TryGetValue(key, out var l)) return l;
            var parts = new Dictionary<Surf, SurfMesh>();
            var p = new StreetPen(parts, (int)look * 8 + v, look == Look.Crate ? Surf.Wood : look == Look.Medicine || look == Look.Tub ? Surf.Plaster : Surf.Metal);
            switch (look)
            {
                case Look.Guns: Guns(p, v, part == 1); break;
                case Look.Medicine: Medicine(p, v, part == 1); break;
                case Look.Safe: Safe(p, v, part == 1); break;
                case Look.Crate: Crate(p, v, part == 1); break;
                case Look.Tools: Tools(p, v, part == 1); break;
                case Look.Tub: Tub(p, v, part == 1); break;
                case Look.Drop: Drop(p, part == 1); break;
                default: Cache(p, part); break;
            }
            return s_Meshes[key] = Bake(parts, "상자 " + look);
        }

        static List<(Surf, Mesh)> Bake(Dictionary<Surf, SurfMesh> parts, string name)
        {
            var l = new List<(Surf, Mesh)>();
            foreach (var kv in parts)
            {
                var mesh = kv.Value.Bake(name);
                mesh.UploadMeshData(true);
                l.Add((kv.Key, mesh));
            }
            return l;
        }

        static void Wear(Transform t, List<(Surf surf, Mesh mesh)> l)
        {
            foreach (var (surf, mesh) in l)
            {
                var go = new GameObject(surf.ToString());
                go.transform.SetParent(t, false);
                go.AddComponent<MeshFilter>().sharedMesh = mesh;
                var mr = go.AddComponent<MeshRenderer>();
                mr.sharedMaterial = Surfaces.Painted(surf);
                mr.lightProbeUsage = UnityEngine.Rendering.LightProbeUsage.Off;
                mr.reflectionProbeUsage = UnityEngine.Rendering.ReflectionProbeUsage.Off;
            }
        }

        // ── 모양: lid 가 참이면 축을 원점으로 한 뚜껑이나 문, 거짓이면 몸통 ─────────────────────────────

        /// <summary>속이 들여다보이는 통: 네 벽의 윗단과 어두운 바닥.</summary>
        static void Well(StreetPen p, float w, float h, float d, float wall, float deep, Color c, Color inside, Surf s, float foot = 0f, float tex = 0.35f)
        {
            float y = (h + foot) * 0.5f, tall = h - foot;
            foreach (float e in new[] { -1f, 1f })
            {
                p.Box(0, y, e * (d - wall) * 0.5f, w, tall, wall, c, s, tex: tex);
                p.Box(e * (w - wall) * 0.5f, y, 0, wall, tall, d - wall * 2f, c, s, tex: tex);
            }
            p.Mark(0, h - deep, 0, w - wall, d - wall, Vector3.up, inside, Surf.Plaster);
        }

        static Color GunColor(int v) => v == 0 ? Rgb(0.33f, 0.4f, 0.25f) : v == 1 ? Rgb(0.27f, 0.29f, 0.3f) : Rgb(0.54f, 0.48f, 0.33f);

        static void Guns(StreetPen p, int v, bool lid)
        {
            Color c = GunColor(v), edge = c * 0.66f, mark = v == 2 ? s_Ink : Rgb(0.84f, 0.78f, 0.5f);
            if (lid)
            {
                p.Ease(0, 0.09f, 0.34f, 1.4f, 0.18f, 0.7f, 0.05f, c, tex: 0.3f);
                // 덧댄 골, 노란 글자, 걸쇠의 윗짝
                foreach (float x in new[] { -0.42f, 0.42f }) p.Ease(x, 0.095f, 0.34f, 0.1f, 0.18f, 0.715f, 0.045f, edge);
                p.Mark(0, 0.1815f, 0.4f, 0.5f, 0.09f, Vector3.up, mark); p.Mark(-0.06f, 0.1815f, 0.26f, 0.34f, 0.05f, Vector3.up, mark);
                p.Disc(0.17f, 0.1815f, 0.26f, 0.045f, 3, Vector3.up, mark);
                foreach (float x in new[] { -0.42f, 0.42f }) p.Box(x, 0.02f, 0.7f, 0.1f, 0.1f, 0.03f, s_Steel);
                // 열었을 때 보이는 안쪽
                p.Mark(0, 0.004f, 0.34f, 1.3f, 0.6f, Vector3.down, Rgb(0.2f, 0.2f, 0.19f), Surf.Plaster);
                return;
            }
            foreach (float x in new[] { -0.5f, 0.5f }) p.Box(x, 0.025f, 0, 0.12f, 0.05f, 0.68f, edge);
            Well(p, 1.4f, 0.42f, 0.7f, 0.05f, 0.09f, c, Rgb(0.13f, 0.13f, 0.13f), Surf.Metal, 0.04f);
            foreach (float e in new[] { -1f, 1f })
            {
                p.Box(0, 0.4f, e * 0.352f, 1.41f, 0.035f, 0.02f, edge);
                foreach (float x in new[] { -0.69f, 0.69f }) p.Box(x, 0.22f, e * 0.34f, 0.07f, 0.34f, 0.06f, edge);
                // 양 끝의 손잡이
                p.Box(e * 0.71f, 0.3f, 0, 0.02f, 0.1f, 0.3f, edge);
                p.Rod(new Vector3(e * 0.745f, 0.27f, -0.12f), new Vector3(e * 0.745f, 0.27f, 0.12f), 0.018f, s_Ink, Surf.Metal, 5);
                foreach (float z in new[] { -0.12f, 0.12f }) p.Rod(new Vector3(e * 0.71f, 0.31f, z), new Vector3(e * 0.745f, 0.27f, z), 0.014f, s_Ink, Surf.Metal, 4);
            }
            foreach (float x in new[] { -0.42f, 0.42f }) p.Box(x, 0.33f, 0.362f, 0.08f, 0.13f, 0.03f, s_Steel);
            p.Mark(0, 0.22f, 0.352f, 0.4f, 0.08f, Vector3.forward, mark); p.Blot(0.5f, 0.12f, 0.353f, 0.18f, 0.1f, Vector3.forward, s_Rust);
            // 스펀지에 파인 총의 자리
            var gun = Rgb(0.05f, 0.05f, 0.055f);
            p.Mark(0.05f, 0.334f, 0.1f, 0.95f, 0.07f, Vector3.up, gun); p.Mark(-0.42f, 0.334f, 0.06f, 0.2f, 0.14f, Vector3.up, gun); p.Mark(0.02f, 0.334f, 0.01f, 0.08f, 0.16f, Vector3.up, gun);
            p.Mark(0.3f, 0.334f, -0.18f, 0.5f, 0.09f, Vector3.up, gun); p.Mark(-0.25f, 0.334f, -0.19f, 0.22f, 0.13f, Vector3.up, gun);
        }

        static void Cross(StreetPen p, float x, float y, float z, float size, Vector3 n, Color c)
        {
            p.Mark(x, y, z, size, size * 0.32f, n, c);
            foreach (float s in new[] { -1f, 1f }) { var v = (Mathf.Abs(n.y) > 0.5f ? Vector3.forward : Vector3.up) * (s * size * 0.33f); p.Mark(x + v.x, y + v.y, z + v.z, size * 0.32f, size * 0.34f, n, c); }
        }

        static void Medicine(StreetPen p, int v, bool lid)
        {
            Color c = Rgb(0.9f, 0.9f, 0.87f), trim = v == 0 ? s_Red : Rgb(0.2f, 0.5f, 0.5f), grey = Rgb(0.62f, 0.64f, 0.64f);
            if (lid)
            {
                p.Ease(0, 0.11f, 0.24f, 0.9f, 0.2f, 0.5f, 0.045f, c, Surf.Plaster, tex: 0.25f, worn: 0.05f);
                p.Box(0, 0.025f, 0.24f, 0.915f, 0.05f, 0.515f, trim, Surf.Plaster);
                p.Disc(0, 0.2115f, 0.24f, 0.17f, 14, Vector3.up, s_Pale); Cross(p, 0, 0.214f, 0.24f, 0.26f, Vector3.up, s_Red);
                foreach (float x in new[] { -0.3f, 0.3f }) p.Box(x, 0.02f, 0.505f, 0.09f, 0.1f, 0.025f, grey);
                p.Mark(0, 0.004f, 0.24f, 0.82f, 0.42f, Vector3.down, Rgb(0.72f, 0.76f, 0.76f), Surf.Plaster);
                foreach (float x in new[] { -0.2f, 0.16f }) p.Mark(x, 0.002f, 0.26f, 0.24f, 0.2f, Vector3.down, x < 0 ? trim : Rgb(0.5f, 0.6f, 0.62f), Surf.Plaster);
                return;
            }
            Well(p, 0.9f, 0.48f, 0.5f, 0.04f, 0.1f, c, Rgb(0.3f, 0.36f, 0.37f), Surf.Plaster, 0.03f, 0.25f);
            p.Box(0, 0.04f, 0, 0.92f, 0.08f, 0.52f, grey, Surf.Plaster);
            foreach (float e in new[] { -1f, 1f })
            {
                foreach (float x in new[] { -0.44f, 0.44f }) p.Box(x, 0.26f, e * 0.24f, 0.05f, 0.44f, 0.05f, grey, Surf.Plaster);
                Cross(p, 0, 0.27f, e * 0.2525f, 0.3f, new Vector3(0, 0, e), s_Red);
                p.Rod(new Vector3(e * 0.48f, 0.34f, -0.1f), new Vector3(e * 0.48f, 0.34f, 0.1f), 0.017f, grey * 0.7f, Surf.Metal, 5); p.Box(e * 0.46f, 0.36f, 0, 0.03f, 0.04f, 0.26f, grey, Surf.Plaster);
            }
            foreach (float x in new[] { -0.3f, 0.3f }) p.Box(x, 0.43f, 0.258f, 0.07f, 0.09f, 0.025f, grey);
            // 안의 붕대와 약병
            foreach (float x in new[] { -0.28f, -0.14f }) p.Post(x, 0.38f, 0.08f, 0.07f, 0.055f, 0.055f, s_Pale, Surf.Plaster, 9);
            p.Post(0.05f, 0.38f, 0.08f, 0.08f, 0.04f, 0.035f, Rgb(0.6f, 0.34f, 0.16f), Surf.Plaster, 8); p.Post(0.17f, 0.38f, 0.07f, 0.08f, 0.04f, 0.035f, Rgb(0.28f, 0.48f, 0.56f), Surf.Plaster, 8);
            p.Box(0.05f, 0.4f, -0.12f, 0.6f, 0.04f, 0.12f, trim * 0.9f, Surf.Plaster);
        }

        static Color SafeColor(int v) => v == 0 ? Rgb(0.27f, 0.31f, 0.34f) : Rgb(0.3f, 0.36f, 0.3f);

        static void Safe(StreetPen p, int v, bool door)
        {
            Color c = SafeColor(v), edge = c * 0.6f, brass = Rgb(0.74f, 0.6f, 0.3f);
            if (door)
            {
                // 축은 왼쪽 앞 모서리의 바닥
                p.Box(0.34f, 0.47f, 0.005f, 0.63f, 0.74f, 0.07f, c * 1.16f, tex: 0.25f);
                p.Mark(0.34f, 0.47f, 0.0415f, 0.55f, 0.66f, Vector3.forward, c * 0.95f, Surf.Metal);
                p.Mark(0.34f, 0.47f, 0.0425f, 0.52f, 0.63f, Vector3.forward, c * 1.12f, Surf.Metal);
                p.Turned(0.34f, 0.6f, 0.035f, new[] { new Vector2(0.1f, 0f), new Vector2(0.095f, 0.03f), new Vector2(0.05f, 0.035f), new Vector2(0.045f, 0.065f) }, 14, brass, Surf.Metal, brass * 0.8f, Quaternion.Euler(90, 0, 0));
                for (int k = 0; k < 3; k++) { float a = (k * 120f + 20f) * Mathf.Deg2Rad; p.Rod(new Vector3(0.34f, 0.34f, 0.085f), new Vector3(0.34f + Mathf.Cos(a) * 0.13f, 0.34f + Mathf.Sin(a) * 0.13f, 0.085f), 0.014f, s_Steel * 1.2f, Surf.Metal, 5); }
                p.Turned(0.34f, 0.34f, 0.035f, new[] { new Vector2(0.03f, 0f), new Vector2(0.03f, 0.065f) }, 7, s_Steel, Surf.Metal, s_Steel, Quaternion.Euler(90, 0, 0));
                // 문 안쪽의 빗장
                p.Mark(0.34f, 0.47f, -0.0315f, 0.5f, 0.6f, Vector3.back, c * 0.7f, Surf.Metal); foreach (float y in new[] { 0.3f, 0.47f, 0.64f }) p.Box(0.645f, y, 0, 0.05f, 0.05f, 0.045f, s_Steel * 1.1f);
                return;
            }
            foreach (float x in new[] { -0.3f, 0.3f }) foreach (float z in new[] { -0.27f, 0.27f }) p.Box(x, 0.03f, z, 0.1f, 0.06f, 0.1f, s_Ink);
            // 몸통은 앞이 트인 상자, 안에는 선반과 지폐 다발
            p.Ease(0, 0.875f, -0.01f, 0.75f, 0.05f, 0.68f, 0.02f, c, tex: 0.25f); p.Box(0, 0.08f, -0.01f, 0.75f, 0.05f, 0.68f, edge);
            foreach (float e in new[] { -1f, 1f }) p.Box(e * 0.345f, 0.47f, -0.01f, 0.06f, 0.76f, 0.68f, c, tex: 0.25f);
            p.Box(0, 0.47f, -0.32f, 0.64f, 0.76f, 0.06f, c, tex: 0.25f);
            p.Mark(0, 0.108f, 0, 0.62f, 0.6f, Vector3.up, s_Ink, Surf.Metal); p.Box(0, 0.5f, -0.04f, 0.63f, 0.025f, 0.52f, s_Steel * 0.7f);
            p.Box(-0.12f, 0.55f, 0.02f, 0.2f, 0.07f, 0.1f, Rgb(0.45f, 0.55f, 0.4f), Surf.Plaster); p.Box(0.12f, 0.535f, 0.03f, 0.2f, 0.04f, 0.1f, Rgb(0.48f, 0.57f, 0.42f), Surf.Plaster, 0, 12f);
            p.Box(0.05f, 0.15f, 0, 0.36f, 0.07f, 0.26f, Rgb(0.52f, 0.36f, 0.24f), Surf.Plaster, 0, -8f);
            foreach (float y in new[] { 0.24f, 0.7f }) p.Rod(new Vector3(-0.355f, y, 0.345f), new Vector3(-0.355f, y + 0.1f, 0.345f), 0.022f, edge, Surf.Metal, 6);
            p.Mark(0, 0.9015f, 0.05f, 0.24f, 0.1f, Vector3.up, brass * 0.8f, Surf.Metal); p.Blot(0.2f, 0.901f, -0.15f, 0.2f, 0.16f, Vector3.up, s_Rust);
        }

        static void Crate(StreetPen p, int v, bool lid)
        {
            Color wood = v == 0 ? Rgb(0.62f, 0.48f, 0.31f) : Rgb(0.52f, 0.46f, 0.37f), dark = wood * 0.68f;
            if (lid)
            {
                for (int k = 0; k < 5; k++) p.Ease(0, 0.025f, -0.37f + k * 0.185f, 0.94f, 0.04f, 0.17f, 0.01f, wood * p.Next(0.95f, 1.15f), Surf.Wood);
                foreach (float x in new[] { -0.3f, 0.3f }) p.Box(x, 0.035f, 0, 0.09f, 0.03f, 0.9f, dark, Surf.Wood);
                // 빛바랜 푸른 딱지: 길가의 나무 상자와 달리 뒤질 것이 들었다는 표시
                p.Mark(0, 0.0515f, 0.04f, 0.34f, 0.26f, Vector3.up, Rgb(0.84f, 0.8f, 0.68f)); p.Mark(0, 0.0525f, 0.1f, 0.34f, 0.07f, Vector3.up, Rgb(0.24f, 0.42f, 0.56f)); p.Mark(-0.03f, 0.0525f, 0f, 0.22f, 0.03f, Vector3.up, s_Ink);
                return;
            }
            Well(p, 0.86f, 0.64f, 0.86f, 0.04f, 0.16f, wood * 0.9f, Rgb(0.14f, 0.11f, 0.08f), Surf.Wood, 0f, 0.9f);
            foreach (float e in new[] { -1f, 1f })
            {
                foreach (float y in new[] { 0.07f, 0.58f }) { p.Box(0, y, e * 0.44f, 0.9f, 0.1f, 0.03f, dark, Surf.Wood); p.Box(e * 0.44f, y, 0, 0.03f, 0.1f, 0.86f, dark, Surf.Wood); }
                foreach (float z in new[] { -0.43f, 0.43f }) p.Box(e * 0.43f, 0.325f, z, 0.1f, 0.62f, 0.05f, dark * 1.1f, Surf.Wood);
                // 밧줄 손잡이
                Vector3 a = new Vector3(e * 0.46f, 0.47f, -0.14f), b = new Vector3(e * 0.49f, 0.36f, 0), c = new Vector3(e * 0.46f, 0.47f, 0.14f);
                p.Rod(a, b, 0.02f, Rgb(0.74f, 0.64f, 0.44f), Surf.Plaster, 5); p.Rod(b, c, 0.02f, Rgb(0.74f, 0.64f, 0.44f), Surf.Plaster, 5);
            }
            Junk(p, 0.48f, 0.3f);
        }

        /// <summary>속에 보이는 잡동사니: 깡통과 헝겊, 쇠막대.</summary>
        static void Junk(StreetPen p, float y, float r)
        {
            p.Sack(new Vector3(-r * 0.4f, y + 0.03f, r * 0.3f), new Vector3(0.36f, 0.14f, 0.26f), Quaternion.Euler(0, 30, 0), Rgb(0.4f, 0.46f, 0.5f));
            p.Post(r * 0.55f, y, r * 0.4f, 0.11f, 0.055f, 0.055f, Rgb(0.66f, 0.3f, 0.22f), Surf.Metal, 8); p.Post(r * 0.3f, y, -r * 0.2f, 0.1f, 0.05f, 0.05f, s_Steel, Surf.Metal, 8);
            p.Box(-r * 0.3f, y + 0.04f, -r * 0.6f, 0.3f, 0.08f, 0.16f, Rgb(0.7f, 0.58f, 0.34f), Surf.Plaster, 0, 15f); p.Rod(new Vector3(-r, y + 0.05f, -r * 0.1f), new Vector3(r * 0.9f, y + 0.09f, r * 0.05f), 0.018f, s_Rust, Surf.Metal, 5);
        }

        static Color ToolColor(int v) => v == 0 ? Rgb(0.66f, 0.2f, 0.16f) : Rgb(0.2f, 0.36f, 0.54f);

        static void Tools(StreetPen p, int v, bool lid)
        {
            Color c = ToolColor(v), edge = c * 0.62f;
            if (lid)
            {
                p.Ease(0, 0.075f, 0.42f, 0.9f, 0.15f, 0.86f, 0.05f, c, tex: 0.25f);
                p.Rod(new Vector3(-0.16f, 0.16f, 0.42f), new Vector3(0.16f, 0.16f, 0.42f), 0.02f, s_Steel, Surf.Metal, 5); foreach (float x in new[] { -0.16f, 0.16f }) p.Box(x, 0.15f, 0.42f, 0.04f, 0.04f, 0.06f, s_Steel);
                p.Box(0, 0.02f, 0.862f, 0.12f, 0.1f, 0.025f, s_Steel); p.Mark(0, 0.003f, 0.42f, 0.84f, 0.8f, Vector3.down, edge, Surf.Metal);
                p.Blot(0.25f, 0.1515f, 0.2f, 0.22f, 0.16f, Vector3.up, s_Rust);
                return;
            }
            foreach (float x in new[] { -0.36f, 0.36f }) foreach (float z in new[] { -0.34f, 0.34f }) p.Turned(x - 0.025f, 0.05f, z, new[] { new Vector2(0.05f, 0f), new Vector2(0.05f, 0.05f) }, 7, s_Ink, Surf.Metal, s_Steel, Quaternion.Euler(0, 0, -90));
            Well(p, 0.9f, 0.55f, 0.86f, 0.035f, 0.1f, c, s_Ink, Surf.Metal, 0.09f, 0.25f);
            // 서랍 셋
            for (int k = 0; k < 3; k++) { float y = 0.17f + k * 0.13f; p.Box(0, y, 0.44f, 0.8f, 0.115f, 0.03f, c * 1.1f, tex: 0.2f); p.Box(0, y + 0.03f, 0.462f, 0.46f, 0.022f, 0.02f, s_Steel); }
            foreach (float e in new[] { -1f, 1f }) { foreach (float z in new[] { -0.41f, 0.41f }) p.Box(e * 0.435f, 0.32f, z, 0.05f, 0.46f, 0.05f, edge); p.Rod(new Vector3(e * 0.48f, 0.42f, -0.14f), new Vector3(e * 0.48f, 0.42f, 0.14f), 0.018f, s_Steel, Surf.Metal, 5); }
            Junk(p, 0.45f, 0.3f);
        }

        static Color TubColor(int v) => v == 0 ? Rgb(0.24f, 0.44f, 0.6f) : Rgb(0.6f, 0.5f, 0.24f);

        static void Tub(StreetPen p, int v, bool lid)
        {
            Color c = TubColor(v), top = v == 0 ? Rgb(0.82f, 0.83f, 0.8f) : Rgb(0.2f, 0.21f, 0.21f);
            if (lid)
            {
                p.Ease(0, 0.03f, 0, 0.9f, 0.06f, 0.9f, 0.02f, top, Surf.Plaster, tex: 0.25f, worn: 0.1f); p.Ease(0, 0.065f, 0, 0.66f, 0.03f, 0.66f, 0.015f, top * 0.92f, Surf.Plaster, tex: 0.25f, worn: 0.1f);
                foreach (float e in new[] { -1f, 1f }) p.Box(e * 0.455f, -0.01f, 0, 0.03f, 0.11f, 0.22f, s_Ink, Surf.Plaster);
                return;
            }
            // 밑이 조금 좁은 통: 윗단만 벽을 세워 속이 보이게 한다
            p.Taper(0, 0.23f, 0, 0.74f, 0.46f, 0.74f, 1.12f, 1.12f, c, Surf.Plaster, 0f, 0.25f);
            Well(p, 0.86f, 0.62f, 0.86f, 0.035f, 0.14f, c * 1.06f, c * 0.3f, Surf.Plaster, 0.44f, 0.25f);
            foreach (float e in new[] { -1f, 1f })
            {
                foreach (float x in new[] { -0.24f, 0f, 0.24f }) { p.Box(x, 0.24f, e * 0.4f, 0.05f, 0.4f, 0.04f, c * 0.86f, Surf.Plaster, e * 5f); p.Box(e * 0.4f, 0.24f, x, 0.04f, 0.4f, 0.05f, c * 0.86f, Surf.Plaster, 0, 0, -e * 5f); }
                p.Mark(0, 0.54f, e * 0.4315f, 0.34f, 0.1f, new Vector3(0, 0, e), s_Pale); p.Mark(-0.04f, 0.54f, e * 0.4325f, 0.2f, 0.03f, new Vector3(0, 0, e), s_Ink);
            }
            Junk(p, 0.48f, 0.3f);
        }

        static void Cache(StreetPen p, int part)
        {
            Color c = Rgb(0.52f, 0.17f, 0.13f), edge = c * 0.6f, gold = Rgb(0.85f, 0.7f, 0.3f);
            if (part > 0)
            {
                // 문 두 짝: 축은 바깥 앞 모서리의 바닥
                float s = part == 1 ? 1f : -1f;
                p.Box(s * 0.285f, 0.62f, -0.005f, 0.56f, 1.06f, 0.05f, c * 1.1f, tex: 0.3f); p.Mark(s * 0.285f, 0.8f, 0.0215f, 0.42f, 0.46f, Vector3.forward, c * 0.9f, Surf.Metal); p.Mark(s * 0.285f, 0.33f, 0.0215f, 0.42f, 0.32f, Vector3.forward, c * 0.9f, Surf.Metal);
                p.Mark(s * 0.285f, 0.62f, -0.0315f, 0.5f, 0.98f, Vector3.back, edge, Surf.Metal);
                for (int k = 0; k < 4; k++) p.Mark(s * 0.285f, 0.9f + k * 0.04f, 0.0235f, 0.26f, 0.018f, Vector3.forward, s_Ink, Surf.Metal);
                foreach (float y in new[] { 0.3f, 0.95f }) p.Rod(new Vector3(0, y, 0.01f), new Vector3(0, y + 0.12f, 0.01f), 0.022f, s_Steel, Surf.Metal, 6);
                p.Box(s * 0.52f, 0.66f, 0.035f, 0.06f, 0.14f, 0.05f, s_Steel);
                if (part != 2) return;
                // 자물쇠는 오른쪽 문에 달렸다
                p.Ease(-0.575f, 0.56f, 0.065f, 0.15f, 0.15f, 0.06f, 0.015f, gold); p.Mark(-0.575f, 0.55f, 0.0965f, 0.025f, 0.05f, Vector3.forward, s_Ink);
                Vector3 a = new Vector3(-0.62f, 0.63f, 0.06f), b = new Vector3(-0.62f, 0.7f, 0.06f), e = new Vector3(-0.53f, 0.7f, 0.06f), g = new Vector3(-0.53f, 0.63f, 0.06f);
                p.Rod(a, b, 0.014f, s_Steel, Surf.Metal, 5); p.Rod(b, e, 0.014f, s_Steel, Surf.Metal, 5); p.Rod(e, g, 0.014f, s_Steel, Surf.Metal, 5);
                return;
            }
            p.Ease(0, 1.175f, 0, 1.2f, 0.05f, 0.8f, 0.02f, c, tex: 0.3f); p.Box(0, 0.045f, 0, 1.2f, 0.09f, 0.8f, edge);
            foreach (float e in new[] { -1f, 1f }) p.Box(e * 0.585f, 0.62f, 0, 0.03f, 1.07f, 0.78f, c, tex: 0.3f);
            p.Box(0, 0.62f, -0.385f, 1.14f, 1.07f, 0.03f, c, tex: 0.3f);
            p.Mark(0, 0.0915f, 0, 1.12f, 0.74f, Vector3.up, s_Ink, Surf.Metal);
            foreach (float y in new[] { 0.45f, 0.82f }) p.Box(0, y, -0.02f, 1.13f, 0.025f, 0.66f, s_Steel * 0.75f);
            // 선반의 탄통과 가방
            p.Box(-0.32f, 0.53f, 0.05f, 0.3f, 0.14f, 0.2f, Rgb(0.33f, 0.4f, 0.25f)); p.Box(0.1f, 0.52f, 0.05f, 0.24f, 0.12f, 0.2f, Rgb(0.33f, 0.4f, 0.25f), Surf.Metal, 0, 9f); p.Box(0.25f, 0.9f, 0, 0.36f, 0.14f, 0.24f, s_Pale, Surf.Plaster);
            p.Sack(new Vector3(-0.2f, 0.2f, 0), new Vector3(0.6f, 0.24f, 0.36f), Quaternion.identity, Rgb(0.42f, 0.4f, 0.3f)); p.Box(-0.3f, 0.88f, 0, 0.4f, 0.09f, 0.22f, Rgb(0.24f, 0.25f, 0.26f));
            p.Mark(0, 1.2015f, 0, 0.5f, 0.14f, Vector3.up, gold); p.Mark(0, 1.2025f, 0, 0.36f, 0.05f, Vector3.up, s_Ink);
        }

        static void Drop(StreetPen p, bool lid)
        {
            Color c = Rgb(0.26f, 0.34f, 0.52f), edge = Rgb(0.86f, 0.86f, 0.84f);
            if (lid)
            {
                p.Ease(0, 0.1f, 0.62f, 1.3f, 0.2f, 1.28f, 0.05f, c, tex: 0.3f);
                foreach (float x in new[] { -0.4f, 0.4f }) p.Ease(x, 0.103f, 0.62f, 0.12f, 0.2f, 1.3f, 0.05f, edge, Surf.Plaster);
                p.Mark(0, 0.2015f, 0.62f, 0.5f, 0.5f, Vector3.up, Rgb(0.86f, 0.5f, 0.16f)); p.Disc(0, 0.2025f, 0.62f, 0.17f, 3, Vector3.up, s_Pale);
                p.Mark(0, 0.003f, 0.62f, 1.2f, 1.18f, Vector3.down, c * 0.5f, Surf.Metal);
                return;
            }
            Well(p, 1.3f, 0.7f, 1.3f, 0.05f, 0.14f, c, s_Ink, Surf.Metal, 0.06f, 0.3f);
            p.Box(0, 0.05f, 0, 1.32f, 0.1f, 1.32f, c * 0.6f);
            foreach (float e in new[] { -1f, 1f })
            {
                foreach (float x in new[] { -0.4f, 0.4f }) { p.Box(x, 0.38f, e * 0.655f, 0.12f, 0.62f, 0.02f, edge, Surf.Plaster); foreach (float z in new[] { -0.64f, 0.64f }) p.Box(e * 0.64f, 0.38f, z, 0.06f, 0.64f, 0.06f, c * 0.7f); }
                p.Mark(0, 0.42f, e * 0.6525f, 0.44f, 0.24f, new Vector3(0, 0, e), Rgb(0.86f, 0.5f, 0.16f)); p.Rod(new Vector3(e * 0.69f, 0.5f, -0.2f), new Vector3(e * 0.69f, 0.5f, 0.2f), 0.02f, s_Ink, Surf.Metal, 5);
            }
            p.Ease(-0.28f, 0.6f, 0.1f, 0.5f, 0.1f, 0.7f, 0.02f, Rgb(0.33f, 0.4f, 0.25f)); p.Ease(0.32f, 0.6f, 0.2f, 0.44f, 0.1f, 0.34f, 0.02f, s_Pale, Surf.Plaster); p.Sack(new Vector3(0.3f, 0.62f, -0.28f), new Vector3(0.5f, 0.16f, 0.34f), Quaternion.identity, Rgb(0.5f, 0.45f, 0.32f));
        }
    }
}
