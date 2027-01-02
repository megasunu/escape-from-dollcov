using System.Collections.Generic;
using Dollcov.Core.Progress;
using UnityEngine;
using UnityEngine.Rendering;

namespace Dollcov.Game
{
    /// <summary>
    /// 움직이는 물: 수면 위의 물비늘과 기슭을 핥는 거품(Dollcov/Wave). 물가를 꾸밀 때(RaidShores) 재어 둔 '물인 정도'를 정점에 담아,
    /// 셰이더가 그 등고선을 따라 거품을 밀었다 당긴다. 물가 꾸밈과 같은 칸에 달려 가까이에서만 만들어지고 멀어지면 함께 버려진다.
    /// </summary>
    public partial class RaidWorld
    {
        static Material s_WaveMat;
        static bool s_WaveTried;

        static Material WaveMat
        {
            get
            {
                if (s_WaveMat != null || s_WaveTried) return s_WaveMat;
                s_WaveTried = true;
                var sh = Shader.Find("Dollcov/Wave");
                if (sh == null || !Surfaces.Available) return null;
                s_WaveMat = new Material(sh) { name = "물결" };
                s_WaveMat.mainTexture = Surfaces.Noise;
                s_WaveMat.SetColor("_Color", new Color(0.8f, 0.88f, 0.9f, 0.9f));
                return s_WaveMat;
            }
        }

        readonly List<Vector3> m_WaveV = new List<Vector3>();
        readonly List<Vector4> m_WaveUv = new List<Vector4>();
        readonly List<Vector2> m_WaveEdge = new List<Vector2>();
        readonly List<int> m_WaveT = new List<int>();

        /// <summary>방금 적신 눈(m_Wet)에서 한 칸의 물결 판을 모은다. natural 이면 들쭉날쭉한 기슭이다.</summary>
        IEnumerable<int> StirWater(MapPlan plan, List<PlanRoad> waters, bool natural)
        {
            if (WaveMat == null) yield break;
            const float y = 0.0597f;   // 얕은 물(0.0585)과 물비늘 줄(0.0605) 사이
            float edge = natural ? WetEdge : 0.57f;
            var known = new Brine?[waters.Count];
            for (int x = WetPad; x < WetPad + WetSpan; x++)
            {
                if (x % 12 == 0) yield return x;
                for (int z = WetPad; z < WetPad + WetSpan; z++)
                {
                    if (Mathf.Max(Wet(x, z), Wet(x, z + 1), Wet(x + 1, z), Wet(x + 1, z + 1)) < edge - 0.06f) continue;
                    // 깊은 물은 길게 이어 네모 하나로 그린다
                    int to = z + 1;
                    bool deep = Deep(x, z);
                    while (deep && to < WetPad + WetSpan && (to - WetPad) % 20 != 0 && Deep(x, to)) to++;
                    Quad(x, z, to, deep);
                    z = to - 1;
                }
            }

            float Wet(int i, int j) => m_Wet[i * WetSize + j];
            bool Deep(int i, int j) => Mathf.Min(Wet(i, j), Wet(i, j + 1), Mathf.Min(Wet(i + 1, j), Wet(i + 1, j + 1))) > 0.985f;

            void Quad(int x, int z0, int z1, bool deep)
            {
                float wx = m_WetX + x * WetStep, wz = m_WetZ + z0 * WetStep;
                var kind = BrineOf(plan, waters, false, known, wx + WetStep * 0.5f, wz + WetStep * 0.5f);
                // 강은 흘러가고, 늪은 거의 멈춰 있으며, 바다는 거품이 세다
                float flow = kind == Brine.River ? 0.38f : kind == Brine.Sea ? 0.12f : 0f;
                float foam = kind == Brine.Sea ? 1f : kind == Brine.River || kind == Brine.Lake ? 0.75f : kind == Brine.Swamp ? 0.3f : 0.2f;
                float glint = kind == Brine.Swamp ? 0.5f : kind == Brine.Pool ? 1.25f : kind == Brine.Basin ? 0.6f : 1f;
                int b = m_WaveV.Count;
                for (int k = 0; k < 4; k++)
                {
                    int i = x + (k > 1 ? 1 : 0), j = k == 1 || k == 2 ? z1 : z0;
                    float px = m_WetX + i * WetStep, pz = m_WetZ + j * WetStep, v = Wet(i, j);
                    if (natural && !deep) v = Ragged(v, px, pz);
                    m_WaveV.Add(new Vector3(px, y, pz)); m_WaveUv.Add(new Vector4(v, flow, -flow, foam)); m_WaveEdge.Add(new Vector2(edge, glint));
                }
                m_WaveT.Add(b); m_WaveT.Add(b + 1); m_WaveT.Add(b + 2); m_WaveT.Add(b); m_WaveT.Add(b + 2); m_WaveT.Add(b + 3);
            }
        }

        /// <summary>모은 물결 판을 그 칸에 단다.</summary>
        void HangWater(Transform root)
        {
            if (m_WaveV.Count > 0 && root != null)
            {
                var mesh = new Mesh { name = "물결" };
                if (m_WaveV.Count > 65000) mesh.indexFormat = IndexFormat.UInt32;
                mesh.SetVertices(m_WaveV); mesh.SetUVs(0, m_WaveUv); mesh.SetUVs(1, m_WaveEdge);
                mesh.SetTriangles(m_WaveT, 0);
                mesh.RecalculateBounds();
                mesh.UploadMeshData(true);
                m_Meshes.Add(mesh);
                var go = new GameObject("물결");
                go.transform.SetParent(root, false);
                go.AddComponent<MeshFilter>().sharedMesh = mesh;
                var mr = go.AddComponent<MeshRenderer>();
                mr.sharedMaterial = WaveMat;
                mr.shadowCastingMode = ShadowCastingMode.Off;
                mr.receiveShadows = false;
                mr.lightProbeUsage = LightProbeUsage.Off;
                mr.reflectionProbeUsage = ReflectionProbeUsage.Off;
            }
            m_WaveV.Clear(); m_WaveUv.Clear(); m_WaveEdge.Clear(); m_WaveT.Clear();
        }

        /// <summary>물고기가 살 만한 물인지: 바다와 못과 강이고, 기슭에서 떨어졌으며 다리 밑이 아니다.</summary>
        internal bool FishWater(float x, float z)
        {
            var plan = Map.Plan;
            if (plan == null || Snowy || !plan.InWater(x, z, -0.7f) || OnBridge(plan, x, z, 0.5f) || plan.HitsItem(x, z, 0.7f)) return false;
            if (plan.OpenSea) return true;
            foreach (var w in plan.Waters) if (w.Contains(x, z, 0f)) return IsNatural(plan, w);
            return false;
        }
    }
}
