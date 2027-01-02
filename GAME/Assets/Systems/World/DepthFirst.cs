using System.Collections.Generic;
using UnityEngine;

namespace Dollcov.Game
{
    /// <summary>
    /// 질감 겉면의 깊이를 먼저 그리게 한다. 가구와 벽이 겹친 자리를 뒤에서부터 칠하고 또 칠하던 것을 막아,
    /// 눈에 보이는 화소만 한 번 칠한다 (걸어 다니는 은신처에서는 칠하던 화소의 절반 가까이가 덮이는 것이었다).
    /// 그물 조각보다 재질이 하나 더 많으면 엔진이 마지막 조각을 그 재질로 한 번 더 그리는 것을 이용한다.
    /// 출격 지도는 벽과 물건을 지을 때 <see cref="With"/> 로 바로 붙인다 (바닥 판은 대신 <see cref="Surfaces.Later"/>).
    /// 걸어 다니는 은신처는 물체에 붙인다: 손자 물체까지 새로 생긴 것을 찾아 처리한다 (층을 옮기거나 가구를 다시 지어도 따라간다).
    /// </summary>
    public sealed class DepthFirst : MonoBehaviour
    {
        /// <summary>들고 있는 가구(HideoutWalk)는 놓을 수 없을 때 비치는 붉은 재질로 바뀌므로 깊이를 채우지 않는다.</summary>
        const string Ghost = "들고 있는 가구";

        static Material s_Mat;
        static bool s_Tried;
        static readonly List<MeshRenderer> s_Found = new List<MeshRenderer>();

        readonly HashSet<Transform> m_Seen = new HashSet<Transform>();

        static Material Mat
        {
            get
            {
                if (s_Tried) return s_Mat;
                s_Tried = true;
                var sh = Shader.Find("Dollcov/DepthFirst");
                if (sh != null && sh.isSupported) s_Mat = new Material(sh) { name = "깊이 먼저" };
                return s_Mat;
            }
        }

        /// <summary>깊이만 그리는 재질인지.</summary>
        internal static bool Is(Material m) => s_Mat != null && m == s_Mat;

        static readonly Dictionary<Material, Material[]> s_With = new Dictionary<Material, Material[]>();

        /// <summary>깊이를 먼저 그리는 재질을 덧붙인 재질 목록 (셰이더가 없으면 원래 재질만).</summary>
        public static Material[] With(Material m)
        {
            if (m == null) return new[] { m };
            // 출격 지도는 벽과 물건마다 부르므로 같은 목록을 돌려쓴다 (엔진이 받을 때 베낀다)
            if (!s_With.TryGetValue(m, out var list)) s_With[m] = list = Mat != null ? new[] { m, Veils.IsTwin(m) ? Veils.Of(Mat) : Mat } : new[] { m };
            return list;
        }

        void LateUpdate()
        {
            if (Mat == null) { enabled = false; return; }
            for (int i = 0; i < transform.childCount; i++)
            {
                var c = transform.GetChild(i);
                for (int j = 0; j < c.childCount; j++)
                {
                    var g = c.GetChild(j);
                    if (m_Seen.Add(g) && g.name != Ghost) Fill(g);
                }
            }
        }

        static void Fill(Transform root)
        {
            root.GetComponentsInChildren(true, s_Found);
            foreach (var r in s_Found)
            {
                var m = r.sharedMaterial;
                if (Surfaces.SurfOf(m, out _)) r.sharedMaterials = With(m);
            }
            s_Found.Clear();
        }
    }
}
