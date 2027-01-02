using System.Collections.Generic;
using Dollcov.Core.Progress;
using UnityEngine;
using UnityEngine.Rendering;

namespace Dollcov.Game
{
    /// <summary>
    /// 지도 가장자리 너머의 먼 풍경과 하늘. 눈높이와 정조준에서 지평선 위가 보일 때만 그물 하나를 한 번 그린다.
    /// 겉모습뿐이다: 충돌도 그림자도 없고, 위에서 내려다보는 화면과 안개 낀 날과 눈보라에서는 그리지 않는다.
    /// 빛깔은 조명(<see cref="SceneLighting"/>)이 정한 안개 빛깔과 하늘빛을 그대로 받아 시각과 날씨와 번개를 함께 따른다.
    /// </summary>
    public sealed class RaidHorizon : MonoBehaviour
    {
        /// <summary>바깥 땅과 바다가 담장 너머로 뻗는 거리. 배율 조준경으로 안개가 가장 멀리 물러났을 때(430m)도 끝이 드러나지 않는다.</summary>
        public const float Reach = 450f;

        static readonly int s_Low = Shader.PropertyToID("_Low"), s_High = Shader.PropertyToID("_High"), s_Lit = Shader.PropertyToID("_Lit"),
            s_OrbCol = Shader.PropertyToID("_OrbCol"), s_Glow = Shader.PropertyToID("_Glow"), s_CloudCol = Shader.PropertyToID("_CloudCol"),
            s_Mood = Shader.PropertyToID("_Mood"), s_Orb = Shader.PropertyToID("_Orb"), s_Cloud = Shader.PropertyToID("_Cloud"),
            s_Under = Shader.PropertyToID("_Under"), s_Band = Shader.PropertyToID("_Band"), s_Puff = Shader.PropertyToID("_Puff");

        public RaidWorld World;

        Mesh m_Mesh;
        Material m_Mat;
        GameObject m_Go;
        Camera m_Cam;
        Light m_Sun;

        /// <summary>전장에 먼 풍경을 단다.</summary>
        public static void Attach(RaidWorld world, Camera cam)
        {
            var h = world.gameObject.AddComponent<RaidHorizon>();
            h.World = world;
            h.m_Cam = cam;
        }

        void Start()
        {
            var sh = Shader.Find("Dollcov/Horizon");
            if (sh == null || !sh.isSupported || m_Cam == null) { enabled = false; return; }
            m_Mat = new Material(sh) { name = "먼 풍경" };
            m_Mesh = Bake(HorizonShapes.Build(World.Map.Layout, World.Map.Plan != null && World.Map.Plan.OpenSea));
            // 그리기 항목을 끄고 켜는 개발용 도구(TestToggle)가 이 이름으로 찾는다
            m_Go = new GameObject("먼 풍경");
            m_Go.transform.SetParent(transform, false);
            m_Go.AddComponent<MeshFilter>().sharedMesh = m_Mesh;
            var r = m_Go.AddComponent<MeshRenderer>();
            r.sharedMaterial = m_Mat;
            r.shadowCastingMode = ShadowCastingMode.Off;
            r.receiveShadows = false;
            r.lightProbeUsage = LightProbeUsage.Off;
            r.reflectionProbeUsage = ReflectionProbeUsage.Off;
            m_Go.SetActive(false);
        }

        void OnDestroy()
        {
            if (m_Mesh != null) Destroy(m_Mesh);
            if (m_Mat != null) Destroy(m_Mat);
        }

        static Mesh Bake(HorizonShapes.Shape s)
        {
            bool linear = QualitySettings.activeColorSpace == ColorSpace.Linear;
            int n = s.Points.Count;
            var at = new List<Vector3>(n); var uv = new List<Vector4>(n); var corner = new List<Vector2>(n); var col = new List<Color32>(n);
            foreach (var p in s.Points)
            {
                at.Add(new Vector3(p.X, p.Y, p.Z));
                uv.Add(new Vector4(p.Rank, p.Kind, p.Ink, p.Seed));
                corner.Add(new Vector2(p.CornerX, p.CornerY));
                var c = new Color(p.R, p.G, p.B, 1f);
                col.Add(linear ? c.linear : c);
            }
            var m = new Mesh { name = "먼 풍경" };
            m.SetVertices(at); m.SetUVs(0, uv); m.SetUVs(1, corner); m.SetColors(col);
            m.SetTriangles(s.Tris, 0, false);
            // 자리는 셰이더가 카메라 둘레로 옮기므로 어디에서든 걸러지지 않게 한다
            m.bounds = new Bounds(Vector3.zero, Vector3.one * 20000f);
            m.UploadMeshData(true);
            return m;
        }

        /// <summary>그리기 바로 앞에서 카메라를 본다 (카메라가 이번 장면의 자리로 옮겨진 뒤라야 처음 보이는 장면도 비지 않는다).</summary>
        void OnEnable() => Camera.onPreCull += Follow;
        void OnDisable() => Camera.onPreCull -= Follow;

        void Follow(Camera cam)
        {
            if (m_Go == null || cam != m_Cam) return;
            float show = HorizonRules.Show(World.Weather);
            float pitch = -Mathf.Asin(Mathf.Clamp(cam.transform.forward.y, -1f, 1f)) * Mathf.Rad2Deg;
            SceneLighting.EyeView = SkyPaint.Eye(pitch);   // 맑은 날 눈높이의 안개. 지평선의 빛깔을 읽기 앞에 맞춘다
            bool on = show > 0f && RenderSettings.fog && HorizonRules.InView(pitch, cam.fieldOfView);
            if (m_Go.activeSelf != on) m_Go.SetActive(on);
            if (on) Tint(cam, show);
        }

        void Tint(Camera cam, float show)
        {
            if (m_Sun == null) m_Sun = FindSun();
            var w = World.Weather;
            float dark = World.Darkness, glow = DayClock.Glow(World.Hour) * SkyRules.GlowThrough(w);
            Color low = cam.backgroundColor, sky = RenderSettings.ambientSkyColor;
            var sun = m_Sun != null ? m_Sun.color : Color.white;
            float power = m_Sun != null ? m_Sun.intensity : 0f;
            m_Mat.SetColor(s_Low, Solid(low));
            var p = SkyPaint.Of(w, dark, glow, ToTint(low), ToTint(sky), ToTint(sun));
            m_Mat.SetColor(s_High, ToColor(p.High));
            // 밤의 실루엣은 하늘보다 어둡다
            m_Mat.SetColor(s_Lit, Solid((RenderSettings.ambientEquatorColor + sun * (power * 0.5f)) * Mathf.Lerp(1f, 0.32f, dark)));
            m_Mat.SetColor(s_OrbCol, Solid(dark > 0.5f ? new Color(0.72f, 0.76f, 0.8f) : Color.Lerp(Color.white, sun, 0.6f) * 0.8f));
            m_Mat.SetColor(s_Glow, Solid(dark > 0.5f ? new Color(0.06f, 0.07f, 0.1f) : sun * p.Glow));
            m_Mat.SetColor(s_CloudCol, ToColor(p.Cloud));
            m_Mat.SetColor(s_Under, ToColor(p.Under));
            m_Mat.SetVector(s_Band, new Vector4(p.Band.R, p.Band.G, p.Band.B, p.Scale));
            m_Mat.SetVector(s_Puff, new Vector4(p.Edge, p.Shade, p.Reach, p.Rise));
            // 배율을 올려도 별은 화면에서 비슷한 크기로 남는다
            float fine = Mathf.Tan(cam.fieldOfView * 0.5f * Mathf.Deg2Rad) / 360f;
            m_Mat.SetVector(s_Mood, new Vector4(show, HorizonRules.Stars(w, dark), HorizonRules.Orb(w, dark), fine * 1.7f));
            var to = m_Sun != null ? -m_Sun.transform.forward : Vector3.up;
            m_Mat.SetVector(s_Orb, new Vector4(to.x, to.y, to.z, dark > 0.5f ? 0.02f : 0.024f));
            float drift = Time.time * 0.0012f * SkyRules.Wind(w);
            m_Mat.SetVector(s_Cloud, new Vector4(p.Ink, p.From, -SkyRules.WindX * drift, -SkyRules.WindZ * drift));
        }

        static Light FindSun()
        {
            foreach (var l in FindObjectsByType<Light>(FindObjectsSortMode.None)) if (l.type == LightType.Directional) return l;
            return null;
        }

        static Tint ToTint(Color c) => new Tint(c.r, c.g, c.b);
        static Color ToColor(Tint c) => new Color(c.R, c.G, c.B, 1f);
        static Color Solid(Color c) { c.a = 1f; return c; }
    }
}
