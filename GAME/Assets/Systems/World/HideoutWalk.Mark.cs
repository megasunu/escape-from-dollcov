using UnityEngine;
using UnityEngine.Rendering;

namespace Dollcov.Game
{
    /// <summary>상호작용할 수 있는 자리를 알리는 바닥의 옅은 고리. 안팎 가장자리가 스며들 듯 사라지고 가운데는 비어 바닥이 보인다.</summary>
    public partial class HideoutWalk
    {
        Mesh m_RingMesh;

        /// <summary>지름 1 인 고리 (한 겹이라 겹쳐 칠해져 진해지지 않는다).</summary>
        Transform RingMark(Transform under)
        {
            const int Sides = 48;
            var r = new[] { 0.4f, 0.455f, 0.475f, 0.5f };
            var a = new[] { 0f, 0.55f, 1f, 0f };
            var v = new Vector3[(Sides + 1) * 4];
            var c = new Color[v.Length];
            var t = new int[Sides * 18];
            for (int i = 0; i <= Sides; i++)
                for (int k = 0; k < 4; k++)
                {
                    float w = i * Mathf.PI * 2f / Sides;
                    v[i * 4 + k] = new Vector3(Mathf.Sin(w) * r[k], 0f, Mathf.Cos(w) * r[k]);
                    c[i * 4 + k] = new Color(1f, 1f, 1f, a[k]);
                }
            for (int i = 0, n = 0; i < Sides; i++)
                for (int k = 0; k < 3; k++)
                {
                    int p = i * 4 + k;
                    t[n++] = p; t[n++] = p + 1; t[n++] = p + 4; t[n++] = p + 4; t[n++] = p + 1; t[n++] = p + 5;
                }
            m_RingMesh = new Mesh { name = "고리", vertices = v, colors = c, triangles = t };
            m_RingMesh.RecalculateBounds();
            var go = new GameObject("고리");
            go.transform.SetParent(under, false);
            go.AddComponent<MeshFilter>().sharedMesh = m_RingMesh;
            go.AddComponent<MeshRenderer>().receiveShadows = false;
            return go.transform;
        }
    }
}
