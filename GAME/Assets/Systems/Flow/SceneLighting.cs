using Dollcov.Core.Progress;
using UnityEngine;
using UnityEngine.Rendering;

namespace Dollcov.Game
{
    /// <summary>
    /// 조명 한곳 정리: 화질 단계별 그림자·계단 현상 처리, 지도별 해·하늘·주변광·안개.
    /// 장면은 "그림자가 필요한 거리"만 알려 주고, 실제 거리는 화질 단계가 정한다.
    /// </summary>
    public static class SceneLighting
    {
        /// <summary>장면이 바라는 그림자 거리 (보통 화질 기준).</summary>
        static float s_ShadowRange = 45f;
        static Light s_Sun;
        /// <summary>
        /// 해(달) 그림자를 켜는 가장 낮은 화질 단계. 은신처 방·시작 화면과 밤 지도는 높음(2)에서만 켠다
        /// (방은 바닥 등 그림자, 밤은 손전등 그림자가 있다). 브라우저판에서 해 그림자는 장면 깊이를 한 번 더 그려
        /// 그림자를 모으므로, 은신처에서는 그것만으로 프레임 시간이 두 배 넘게, 밤 지도 보통에서는 약 40% 늘었다.
        /// </summary>
        static int s_SunShadowFrom;

        /// <summary>장면이 필요로 하는 그림자 거리를 알려 준다. 화질 단계에 따라 줄이거나 늘린다.</summary>
        public static void SetShadowRange(float meters)
        {
            SetShadowRange(meters, s_SunShadowFrom);
        }

        /// <summary>그림자 거리와 함께 해 그림자를 켜는 가장 낮은 화질 단계(0: 늘 켬, 2: 높음에서만)를 정한다.</summary>
        public static void SetShadowRange(float meters, int sunShadowFrom)
        {
            s_SunShadowFrom = sunShadowFrom;
            s_ShadowRange = meters;
            ApplyQuality();
        }

        /// <summary>화질 단계(낮음·보통·높음)를 그림자·계단 현상 처리에 반영한다.</summary>
        public static void ApplyQuality()
        {
            int g = GameSettings.Graphics;
            // 카메라가 움직여도 그림자 가장자리가 반짝이지 않게 고정 맞춤
            QualitySettings.shadowProjection = ShadowProjection.StableFit;
            QualitySettings.shadowNearPlaneOffset = 3f;
            switch (g)
            {
                case 0:
                    // 낮음: 딱딱한 그림자 하나, 짧은 거리, 다중 표본 끔
                    QualitySettings.shadows = ShadowQuality.HardOnly;
                    QualitySettings.shadowResolution = ShadowResolution.Medium;
                    QualitySettings.shadowCascades = 1;
                    QualitySettings.shadowDistance = s_ShadowRange * 0.7f;
                    QualitySettings.antiAliasing = 0;
                    QualitySettings.pixelLightCount = 1;
                    QualitySettings.anisotropicFiltering = AnisotropicFiltering.Disable;
                    break;
                case 1:
                    // 보통: 딱딱한 해 그림자(ApplySunResolution), 두 단계 나눔, 다중 표본 2배
                    QualitySettings.shadows = ShadowQuality.All;
                    QualitySettings.shadowResolution = ShadowResolution.High;
                    QualitySettings.shadowCascades = 2;
                    QualitySettings.shadowCascade2Split = 0.3f;
                    QualitySettings.shadowDistance = s_ShadowRange;
                    QualitySettings.antiAliasing = 2;
                    QualitySettings.pixelLightCount = 3;
                    QualitySettings.anisotropicFiltering = AnisotropicFiltering.Enable;
                    break;
                default:
                    // 높음: 부드러운 그림자, 네 단계 나눔, 큰 그림자 지도, 다중 표본 4배
                    QualitySettings.shadows = ShadowQuality.All;
                    QualitySettings.shadowResolution = ShadowResolution.VeryHigh;
                    QualitySettings.shadowCascades = 4;
                    QualitySettings.shadowCascade4Split = new Vector3(0.12f, 0.3f, 0.6f);
                    QualitySettings.shadowDistance = s_ShadowRange * 1.3f;
                    QualitySettings.antiAliasing = 4;
                    QualitySettings.pixelLightCount = 6;
                    QualitySettings.anisotropicFiltering = AnisotropicFiltering.ForceEnable;
                    break;
            }
            ApplySunResolution();
        }

        static void ApplySunResolution()
        {
            if (s_Sun == null) return;
            // 보통은 딱딱한 그림자: 브라우저판(소프트웨어 그리기)에서 부드러운 그림자의 화면 전체 여러 번 표본 뜨기가
            // 프레임의 절반 가까이를 썼다. 딱딱하게 하면 해 그림자 비용이 약 3분의 1로 줄고, 단계 나눔·지도 크기·거리는 거의 영향이 없었다
            // (perfs 순서로 잰 값). 그림자 모양·자리는 같고 가장자리만 또렷해진다. 높음은 부드러운 그림자 그대로.
            s_Sun.shadows = GameSettings.Graphics < s_SunShadowFrom ? LightShadows.None
                : GameSettings.Graphics >= 2 ? LightShadows.Soft : LightShadows.Hard;
            // 화면 크기와 상관없이 단계별로 정한 크기의 그림자 지도를 쓴다 (브라우저판에서도 같은 결과)
            s_Sun.shadowCustomResolution = GameSettings.Graphics == 0 ? 1024 : GameSettings.Graphics == 1 ? 2048 : 4096;
        }

        /// <summary>해를 처음 만들 때 한 번 부른다.</summary>
        public static void InitSun(Light sun)
        {
            s_Sun = sun;
            sun.type = LightType.Directional;
            sun.shadows = LightShadows.Soft;
            // 그림자 여드름(줄무늬)과 떠 보이는 그림자 사이에서 맞춘 편향값
            sun.shadowBias = 0.06f;
            sun.shadowNormalBias = 0.4f;
            ApplySunResolution();
        }

        struct Look
        {
            public Vector3 SunAngle;
            public Color Sun;
            public float SunIntensity;
            public float ShadowStrength;
            public Color Sky, Equator, Ground;
            public bool Fog;
            public Color FogColor;
            public float FogStart, FogEnd;
            public Color Background;
        }

        static void Apply(Look k, Light sun, Camera cam)
        {
            sun.transform.rotation = Quaternion.Euler(k.SunAngle);
            sun.color = k.Sun;
            sun.intensity = k.SunIntensity;
            sun.shadows = LightShadows.Soft;
            sun.shadowStrength = k.ShadowStrength;
            // 위(하늘)·옆(지평선)·아래(땅)가 다른 주변광: 그늘 속 면도 방향마다 밝기가 달라 입체감이 난다
            RenderSettings.ambientMode = AmbientMode.Trilight;
            RenderSettings.ambientSkyColor = k.Sky;
            RenderSettings.ambientEquatorColor = k.Equator;
            RenderSettings.ambientGroundColor = k.Ground;
            RenderSettings.fog = k.Fog;
            RenderSettings.fogMode = FogMode.Linear;
            RenderSettings.fogColor = k.FogColor;
            RenderSettings.fogStartDistance = k.FogStart;
            RenderSettings.fogEndDistance = k.FogEnd;
            cam.backgroundColor = k.Background;
        }

        /// <summary>출격 지역 조명. 지도마다 시간대·날씨가 다르다.</summary>
        public static void Raid(MapDefinition map, Light sun, Camera cam, bool night = false)
        {
            Look k;
            if (night)
            {
                // 밤: 푸른 달빛, 어두운 안개 (시야가 좁다). 바닥·벽 무늬가 읽힐 만큼은 달빛과 주변광을 둔다
                var fog = new Color(0.05f, 0.065f, 0.1f);
                k = new Look
                {
                    SunAngle = new Vector3(55f, -120f, 0f), Sun = new Color(0.6f, 0.7f, 1f), SunIntensity = 0.42f, ShadowStrength = 0.6f,
                    Sky = new Color(0.2f, 0.22f, 0.32f), Equator = new Color(0.15f, 0.165f, 0.23f), Ground = new Color(0.07f, 0.07f, 0.095f),
                    Fog = true, FogColor = fog, FogStart = 28f, FogEnd = 90f, Background = fog,
                };
            }
            else if (map.Layout == MapLayout.Woods)
            {
                // 안개 낀 숲: 흐린 빛, 짙은 초록빛 안개
                var fog = new Color(0.6f, 0.66f, 0.62f);
                k = new Look
                {
                    SunAngle = new Vector3(58f, -40f, 0f), Sun = new Color(0.95f, 0.97f, 0.9f), SunIntensity = 0.8f, ShadowStrength = 0.6f,
                    Sky = new Color(0.5f, 0.56f, 0.55f), Equator = new Color(0.42f, 0.46f, 0.43f), Ground = new Color(0.2f, 0.23f, 0.19f),
                    Fog = true, FogColor = fog, FogStart = 14f, FogEnd = 66f, Background = fog,
                };
            }
            else if (map.Layout == MapLayout.Port)
            {
                // 흐린 바닷가: 해가 구름에 가려 그림자가 옅고, 회청색 바다 안개
                var fog = new Color(0.64f, 0.68f, 0.72f);
                k = new Look
                {
                    SunAngle = new Vector3(62f, 20f, 0f), Sun = new Color(0.9f, 0.94f, 1f), SunIntensity = 0.8f, ShadowStrength = 0.55f,
                    Sky = new Color(0.56f, 0.6f, 0.66f), Equator = new Color(0.47f, 0.49f, 0.52f), Ground = new Color(0.25f, 0.25f, 0.26f),
                    Fog = true, FogColor = fog, FogStart = 24f, FogEnd = 110f, Background = fog,
                };
            }
            else if (map.Layout == MapLayout.Residential)
            {
                // 늦은 오후: 낮게 비치는 주황빛 해, 긴 그림자, 따뜻한 먼지 안개
                var fog = new Color(0.76f, 0.7f, 0.64f);
                k = new Look
                {
                    SunAngle = new Vector3(40f, -62f, 0f), Sun = new Color(1f, 0.85f, 0.66f), SunIntensity = 1.1f, ShadowStrength = 0.8f,
                    Sky = new Color(0.46f, 0.5f, 0.64f), Equator = new Color(0.5f, 0.45f, 0.4f), Ground = new Color(0.23f, 0.19f, 0.16f),
                    Fog = true, FogColor = fog, FogStart = 28f, FogEnd = 120f, Background = fog,
                };
            }
            else if (map.Layout == MapLayout.Resort)
            {
                // 산속 휴양지의 맑은 오전: 밝은 해, 숲에서 번지는 옅은 푸른 안개
                var fog = new Color(0.7f, 0.77f, 0.78f);
                k = new Look
                {
                    SunAngle = new Vector3(48f, -48f, 0f), Sun = new Color(1f, 0.95f, 0.85f), SunIntensity = 1.1f, ShadowStrength = 0.78f,
                    Sky = new Color(0.5f, 0.59f, 0.7f), Equator = new Color(0.45f, 0.49f, 0.46f), Ground = new Color(0.23f, 0.25f, 0.2f),
                    Fog = true, FogColor = fog, FogStart = 28f, FogEnd = 120f, Background = fog,
                };
            }
            else if (map.Layout == MapLayout.Downtown)
            {
                // 도심: 먼지 낀 희뿌연 하늘, 빌딩 사이로 비스듬한 해
                var fog = new Color(0.7f, 0.71f, 0.72f);
                k = new Look
                {
                    SunAngle = new Vector3(52f, 28f, 0f), Sun = new Color(1f, 0.95f, 0.88f), SunIntensity = 1.02f, ShadowStrength = 0.74f,
                    Sky = new Color(0.52f, 0.56f, 0.64f), Equator = new Color(0.46f, 0.46f, 0.46f), Ground = new Color(0.24f, 0.23f, 0.22f),
                    Fog = true, FogColor = fog, FogStart = 28f, FogEnd = 125f, Background = fog,
                };
            }
            else if (map.Layout == MapLayout.Hospital)
            {
                // 비 갠 흐린 아침: 옅은 해, 서늘한 청록빛 그늘과 안개
                var fog = new Color(0.62f, 0.7f, 0.69f);
                k = new Look
                {
                    SunAngle = new Vector3(48f, 35f, 0f), Sun = new Color(0.98f, 0.97f, 0.9f), SunIntensity = 0.95f, ShadowStrength = 0.68f,
                    Sky = new Color(0.48f, 0.57f, 0.62f), Equator = new Color(0.43f, 0.48f, 0.48f), Ground = new Color(0.22f, 0.24f, 0.22f),
                    Fog = true, FogColor = fog, FogStart = 26f, FogEnd = 115f, Background = fog,
                };
            }
            else
            {
                // 맑은 낮 (공장지대 등): 따뜻한 해, 푸른 하늘빛 그늘, 옅은 아지랑이
                var fog = new Color(0.7f, 0.75f, 0.8f);
                k = new Look
                {
                    SunAngle = new Vector3(50f, -35f, 0f), Sun = new Color(1f, 0.94f, 0.84f), SunIntensity = 1.15f, ShadowStrength = 0.82f,
                    Sky = new Color(0.5f, 0.57f, 0.72f), Equator = new Color(0.46f, 0.47f, 0.46f), Ground = new Color(0.25f, 0.23f, 0.2f),
                    Fog = true, FogColor = fog, FogStart = 30f, FogEnd = 130f, Background = fog,
                };
            }
            Apply(k, sun, cam);
            // 안개가 다 덮는 거리 너머는 그리지 않는다 (큰 지도에서 보이지 않는 물체를 거른다)
            cam.farClipPlane = k.FogEnd + 40f;
            // 위에서 내려다보는 카메라가 보는 범위만 그림자를 그리면 같은 지도 크기로 훨씬 또렷하다
            SetShadowRange(45f, night ? 2 : 0);
        }

        /// <summary>은신처 방과 시작 화면: 따뜻한 등불 같은 해, 부드러운 그림자.</summary>
        public static void Hideout(Light sun, Camera cam)
        {
            cam.farClipPlane = 400f;
            Apply(new Look
            {
                SunAngle = new Vector3(34f, 148f, 0f), Sun = new Color(1f, 0.86f, 0.7f), SunIntensity = 0.85f, ShadowStrength = 0.72f,
                Sky = new Color(0.38f, 0.37f, 0.43f), Equator = new Color(0.34f, 0.3f, 0.29f), Ground = new Color(0.15f, 0.12f, 0.11f),
                Fog = false, Background = new Color(0.08f, 0.07f, 0.09f),
            }, sun, cam);
            // 방이 작아서 짧은 거리면 충분하다 (그만큼 그림자가 또렷하다)
            SetShadowRange(14f, 2);
        }
    }
}
