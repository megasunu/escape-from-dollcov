using Dollcov.Core.Progress;
using UnityEngine;

namespace Dollcov.Game
{
    /// <summary>
    /// 넓은 지도의 풀밭. 풀이 나는 자리 지도를 한 번 만들어 두고, 화면 가운데 둘레에만 풀잎을 그린다.
    /// 겉모습뿐이라 숨거나 막는 구실은 하지 않는다.
    /// </summary>
    public partial class RaidWorld
    {
        const int MeadowSize = 1024;
        Texture2D m_MeadowMask;

        void SowMeadow()
        {
            var plan = Map.Plan;
            if (plan == null || Snowy || HalfSize <= 100f || !Surfaces.Available) return;
            float area = HalfSize * 2f, cell = area / MeadowSize;
            var px = new Color32[MeadowSize * MeadowSize];
            float seed = plan.LookSeed % 89 * 2.7f;
            for (int z = 0; z < MeadowSize; z++)
                for (int x = 0; x < MeadowSize; x++)
                {
                    float u = x * cell, v = z * cell;
                    float n = Mathf.PerlinNoise(u * 0.045f + seed, v * 0.045f) * 0.65f + Mathf.PerlinNoise(u * 0.19f, v * 0.19f + seed) * 0.35f;
                    px[z * MeadowSize + x] = new Color32(255, (byte)Mathf.Clamp(Mathf.RoundToInt(n * 255f), 0, 255), 0, 255);
                }
            void Bare(float x0, float z0, float x1, float z1)
            {
                int I(float v) => Mathf.Clamp(Mathf.RoundToInt((v + HalfSize) / cell), 0, MeadowSize);
                int ax = I(x0), bx = I(x1), az = I(z0), bz = I(z1);
                for (int z = az; z < bz; z++)
                    for (int x = ax; x < bx; x++) px[z * MeadowSize + x].r = 0;
            }
            foreach (var q in plan.Paved) Bare(q.X0, q.Z0, q.X1, q.Z1);
            // 찻길에는 인도가 붙는다
            foreach (var q in plan.Roads) { float pad = q.Dirt ? 0.2f : q.Asphalt ? 2.4f : 0.3f; Bare(q.X0 - pad, q.Z0 - pad, q.X1 + pad, q.Z1 + pad); }
            foreach (var q in plan.Rails) Bare(q.X0, q.Z0, q.X1, q.Z1);
            foreach (var q in plan.Waters) Bare(q.X0 - 0.5f, q.Z0 - 0.5f, q.X1 + 0.5f, q.Z1 + 0.5f);
            foreach (var q in plan.Bridges) Bare(q.X0, q.Z0, q.X1, q.Z1);
            foreach (var q in plan.Marks) if (q.X1 - q.X0 > 1f && q.Z1 - q.Z0 > 1f) Bare(q.X0, q.Z0, q.X1, q.Z1);
            foreach (var b in plan.Buildings) Bare(b.X0 - 0.4f, b.Z0 - 0.4f, b.X1 + 0.4f, b.Z1 + 0.4f);
            // 바깥문 앞의 디딤돌 (RaidFacade.DressDoor 와 같은 크기에 풀잎이 눕는 만큼 더한다)
            foreach (var b in plan.Buildings)
                foreach (var w in b.Walls)
                {
                    if (!w.Outer) continue;
                    bool high = w.Line > (w.AlongX ? b.Z0 + b.Z1 : b.X0 + b.X1) * 0.5f;
                    float near = w.Line + (high ? 0f : -1.5f), far = w.Line + (high ? 1.5f : 0f);
                    foreach (var d in w.Doors)
                    {
                        float r = d.Width * 0.5f + 0.5f;
                        if (w.AlongX) Bare(d.At - r, near, d.At + r, far); else Bare(near, d.At - r, far, d.At + r);
                    }
                }
            // 쓰레기봉투와 상자 더미 같은 작은 소품도 풀잎이 뚫고 나오지 않게
            foreach (var q in m_Props) { float r = Mathf.Min(q.z, 1.1f) * 0.75f; Bare(q.x - r, q.y - r, q.x + r, q.y + r); }
            foreach (var q in m_Worn) { float r = q.y * 0.75f; Bare(q.x - r, q.z - r, q.x + r, q.z + r); }
            // 물건을 뚫고 나오지 않게: 긴 것은 길이를 따라 작은 네모 여러 개로 비운다
            foreach (var i in plan.Items)
            {
                var (w, h, d) = PlanItem.SizeOf(i.Kind);
                if (h <= 0f) continue;
                float thin = Mathf.Min(w, d), length = Mathf.Max(w, d), r = thin * 0.45f;
                var dir = Quaternion.Euler(0, i.Yaw, 0) * (w > d ? Vector3.right : Vector3.forward);
                int n = Mathf.Max(1, Mathf.CeilToInt(length / Mathf.Max(thin, 0.6f)));
                for (int k = 0; k < n; k++)
                {
                    var c = dir * ((k + 0.5f) / n - 0.5f) * length;
                    Bare(i.X + c.x - r, i.Z + c.z - r, i.X + c.x + r, i.Z + c.z + r);
                }
            }
            m_MeadowMask = new Texture2D(MeadowSize, MeadowSize, TextureFormat.RGBA32, false, true) { name = "풀밭 지도", wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Bilinear };
            m_MeadowMask.SetPixels32(px);
            m_MeadowMask.Apply(false, true);
            var meadow = gameObject.AddComponent<Meadow>();
            meadow.World = this;
            meadow.Mask = m_MeadowMask;
            meadow.Area = area;
            meadow.Grass = m_Look.Grass;
        }
    }

    /// <summary>화면 둘레의 풀잎을 그린다. 화질 단계에 따라 촘촘한 정도가 다르다.</summary>
    public sealed class Meadow : MonoBehaviour
    {
        const float Span = 46f;
        /// <summary>묶음 넷, 묶음마다 풀 포기 수와 포기마다 잎 수. 낮음은 한 묶음, 보통은 두 묶음, 높음은 모두 그린다.</summary>
        const int Groups = 4, Tufts = 1700, Blades = 5;

        public RaidWorld World;
        public Texture2D Mask;
        public float Area;
        public Color Grass;
        readonly Mesh[] m_Mesh = new Mesh[Groups];
        Material m_Mat;

        void Start()
        {
            var sh = Shader.Find("Dollcov/Meadow");
            if (sh == null || Mask == null) { enabled = false; return; }
            m_Mat = new Material(sh);
            m_Mat.SetTexture("_MeadowMask", Mask);
            m_Mat.SetVector("_MeadowArea", new Vector4(1f / Area, 0, 0, 0));
            Color Solid(Color c) { c.a = 1f; return c; }
            m_Mat.SetColor("_Root", Solid(Grass * 0.66f));
            m_Mat.SetColor("_Tip", Solid(Grass * 1.5f));
            m_Mat.SetColor("_Dry", Solid(Color.Lerp(Grass * 1.5f, new Color(0.7f, 0.64f, 0.4f), 0.65f)));
            var rng = new System.Random(41);
            float R() => (float)rng.NextDouble();
            for (int g = 0; g < Groups; g++)
            {
                var v = new Vector3[Tufts * Blades * 3];
                var uv = new Vector4[v.Length];
                var t = new int[v.Length];
                int n = 0;
                for (int i = 0; i < Tufts; i++)
                {
                    var p = new Vector3(R() * Span, 0f, R() * Span);
                    float turn = R() * 6.28f, id = R();
                    for (int b = 0; b < Blades; b++)
                    {
                        float a = turn + b * 6.28f / Blades + R() * 0.7f;
                        for (int k = 0; k < 3; k++, n++)
                        {
                            v[n] = p;
                            uv[n] = new Vector4(k - 1f, k == 1 ? 1f : 0f, a, id);
                            t[n] = n;
                        }
                    }
                }
                var m = new Mesh { name = "풀잎", vertices = v, triangles = t };
                m.SetUVs(0, uv);
                m.bounds = new Bounds(Vector3.zero, Vector3.one * 4000f);
                m.UploadMeshData(true);
                m_Mesh[g] = m;
            }
        }

        void OnDestroy()
        {
            foreach (var m in m_Mesh) if (m != null) Destroy(m);
            if (m_Mat != null) Destroy(m_Mat);
            if (Mask != null) Destroy(Mask);
        }

        void LateUpdate()
        {
            if (m_Mat == null || World == null || World.Player == null) return;
            var cam = Camera.main;
            if (cam == null) return;
            // 화면 한가운데가 닿는 땅을 네모의 가운데로 삼는다 (조준경으로 먼 곳을 볼 때도 거기에 풀이 있다)
            var at = cam.transform.position;
            var look = cam.transform.forward;
            if (look.y < -0.05f) at += look * (at.y / -look.y);
            var walker = World.Player.transform.position;
            m_Mat.SetVector("_Center", new Vector4(at.x, 0, at.z, Span));
            m_Mat.SetVector("_Walker", new Vector4(walker.x, 0, walker.z, 0));
            int groups = GameSettings.Graphics <= 0 ? 1 : GameSettings.Graphics == 1 ? 2 : Groups;
            for (int g = 0; g < groups; g++)
                Graphics.DrawMesh(m_Mesh[g], Matrix4x4.identity, m_Mat, 0, null, 0, null, UnityEngine.Rendering.ShadowCastingMode.Off, true);
        }
    }
}
