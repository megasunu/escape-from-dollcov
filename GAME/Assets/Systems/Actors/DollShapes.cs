using System.Collections.Generic;
using UnityEngine;

namespace Dollcov.Game
{
    /// <summary>
    /// 인형 그물에 넣을 기본 도형. 엔진의 공과 캡슐은 크기와 상관없이 정점이 500개가 넘어서,
    /// 손가락 마디나 주근깨처럼 작은 조각은 크기에 맞게 성긴 것으로 바꾼다 (모양과 크기는 같고, 매끈한 법선이라 음영도 같다).
    /// 큰 조각은 엔진 도형만큼 촘촘하다. 상자와 원기둥은 엔진 것과 같은 모양이다 (엔진 그물의 정점을 읽지 않아도 되게 함께 만든다).
    /// </summary>
    static class DollShapes
    {
        public sealed class Shape
        {
            public Vector3[] V, N;
            public int[] T;
        }

        static readonly Shape[] s_Ball = new Shape[3], s_Capsule = new Shape[3];
        static Shape s_Box, s_Cylinder;

        /// <summary>한 변이 1 인 상자.</summary>
        public static Shape Box => s_Box ?? (s_Box = MakeBox());

        /// <summary>엔진의 기본 도형 그물이면 놓이는 크기에 맞는 도형, 아니면 null (그물을 그대로 쓴다).</summary>
        public static Shape For(Mesh mesh, Matrix4x4 at)
        {
            if (mesh == Prim.MeshOf(PrimitiveType.Cube)) return Box;
            if (mesh == Prim.MeshOf(PrimitiveType.Cylinder)) return s_Cylinder ?? (s_Cylinder = MakeCylinder());
            bool ball = mesh == Prim.MeshOf(PrimitiveType.Sphere);
            if (!ball && mesh != Prim.MeshOf(PrimitiveType.Capsule)) return null;
            // 굵기(지름)로 고른다. 긴 캡슐도 곡면의 촘촘함은 굵기로 정해진다
            float size = Mathf.Max(at.GetColumn(0).magnitude, at.GetColumn(2).magnitude);
            if (ball) size = Mathf.Max(size, at.GetColumn(1).magnitude);
            int level = size < 0.008f ? 0 : size < 0.04f ? 1 : 2;
            var set = ball ? s_Ball : s_Capsule;
            return set[level] ?? (set[level] = Make(level == 0 ? 8 : level == 1 ? 16 : 24, level == 0 ? 6 : level == 1 ? 10 : 16, ball ? 0f : 0.5f));
        }

        /// <summary>지름 1 인 공. half 만큼 위아래 반구를 벌리면 캡슐 (엔진 캡슐은 반지름 0.5, 높이 2).</summary>
        static Shape Make(int lon, int lat, float half)
        {
            var v = new List<Vector3>();
            var n = new List<Vector3>();
            var t = new List<int>();
            void Ring(int y, float lift)
            {
                float th = y * Mathf.PI / lat;
                for (int x = 0; x <= lon; x++)
                {
                    float ph = x * Mathf.PI * 2f / lon;
                    var d = new Vector3(Mathf.Sin(th) * Mathf.Cos(ph), Mathf.Cos(th), Mathf.Sin(th) * Mathf.Sin(ph));
                    v.Add(d * 0.5f + new Vector3(0, lift, 0));
                    n.Add(d);
                }
            }
            for (int y = 0; y <= lat; y++)
            {
                if (y <= lat / 2) Ring(y, half);
                if (y > lat / 2 || (y == lat / 2 && half > 0f)) Ring(y, -half);
            }
            int rows = v.Count / (lon + 1);
            for (int y = 0; y < rows - 1; y++)
                for (int x = 0; x < lon; x++)
                {
                    int a = y * (lon + 1) + x, b = a + lon + 1;
                    if (y > 0) { t.Add(a); t.Add(a + 1); t.Add(b); }
                    if (y < rows - 2) { t.Add(a + 1); t.Add(b + 1); t.Add(b); }
                }
            return new Shape { V = v.ToArray(), N = n.ToArray(), T = t.ToArray() };
        }

        static Shape MakeBox()
        {
            var v = new List<Vector3>();
            var n = new List<Vector3>();
            var t = new List<int>();
            foreach (var d in new[] { Vector3.right, Vector3.left, Vector3.up, Vector3.down, Vector3.forward, Vector3.back })
            {
                var a = d.y != 0 ? Vector3.forward : Vector3.up;
                var b = Vector3.Cross(d, a);
                int i = v.Count;
                v.Add((d - a - b) * 0.5f); v.Add((d + a - b) * 0.5f); v.Add((d + a + b) * 0.5f); v.Add((d - a + b) * 0.5f);
                for (int k = 0; k < 4; k++) n.Add(d);
                t.Add(i); t.Add(i + 1); t.Add(i + 2); t.Add(i); t.Add(i + 2); t.Add(i + 3);
            }
            return new Shape { V = v.ToArray(), N = n.ToArray(), T = t.ToArray() };
        }

        /// <summary>엔진 원기둥처럼 지름 1, 높이 2, 스무 모.</summary>
        static Shape MakeCylinder()
        {
            const int S = 20;
            var v = new List<Vector3>();
            var n = new List<Vector3>();
            var t = new List<int>();
            for (int i = 0; i <= S; i++)
            {
                float a = i * Mathf.PI * 2f / S;
                var d = new Vector3(Mathf.Cos(a), 0, Mathf.Sin(a));
                v.Add(d * 0.5f + Vector3.up); n.Add(d);
                v.Add(d * 0.5f - Vector3.up); n.Add(d);
            }
            for (int i = 0; i < S; i++)
            {
                int a = i * 2;
                t.Add(a); t.Add(a + 2); t.Add(a + 1);
                t.Add(a + 1); t.Add(a + 2); t.Add(a + 3);
            }
            for (int cap = 0; cap < 2; cap++)
            {
                var up = cap == 0 ? Vector3.up : Vector3.down;
                int c = v.Count;
                for (int i = 0; i < S; i++)
                {
                    float a = i * Mathf.PI * 2f / S;
                    v.Add(new Vector3(Mathf.Cos(a) * 0.5f, up.y, Mathf.Sin(a) * 0.5f)); n.Add(up);
                }
                for (int i = 1; i < S - 1; i++)
                {
                    t.Add(c); t.Add(c + (cap == 0 ? i + 1 : i)); t.Add(c + (cap == 0 ? i : i + 1));
                }
            }
            return new Shape { V = v.ToArray(), N = n.ToArray(), T = t.ToArray() };
        }
    }
}
