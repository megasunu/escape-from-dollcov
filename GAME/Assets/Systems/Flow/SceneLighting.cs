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
        /// 해(달) 그림자를 켜는 가장 낮은 화질 단계. 은신처 방·시작 화면과 밤은 높음(2)에서만 켠다
        /// (방은 바닥 등 그림자, 밤은 손전등 그림자가 있다). 브라우저판에서 해 그림자는 장면 깊이를 한 번 더 그려
        /// 그림자를 모으므로, 은신처에서는 그것만으로 프레임 시간이 두 배 넘게, 밤 보통에서는 약 40% 늘었다.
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
            // 낮음: 무늬의 되풀이를 숨기려고 한 번 더 읽는 것을 뺀다 (Dollcov/Surface)
            Shader.SetGlobalFloat("_PlainSurf", g <= 0 ? 1f : 0f);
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
            s_FlashNow = 0f;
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

        static Look s_Day;
        static Camera s_Cam;
        static float s_FogStart, s_FogEnd, s_FogClear = 1f;
        static bool s_Night;

        /// <summary>안개를 이 배수만큼 멀리 물린다 (배율 조준경). 시간이 흘러 안개가 바뀌어도 함께 지켜진다.</summary>
        public static float FogClear
        {
            get => s_FogClear;
            set
            {
                if (Mathf.Approximately(s_FogClear, value)) return;
                s_FogClear = value;
                ApplyFog();
            }
        }

        static float s_EyeView, s_Dark, s_Glow;

        /// <summary>눈높이로 보는 정도 (<see cref="SkyPaint.Eye"/>). 맑은 낮의 안개만 이만큼 멀고 푸르게 물러난다. 겉모습뿐이라 적의 눈은 바뀌지 않는다.</summary>
        public static float EyeView
        {
            set
            {
                if (s_Cam == null || Mathf.Approximately(s_EyeView, value)) return;
                s_EyeView = value;
                Flash(s_FlashNow);
                ApplyFog();
            }
        }

        static void ApplyFog()
        {
            if (s_Cam == null) return;
            float breath = SkyRules.Breath(s_Weather, Time.time);
            float start = s_FogStart * s_FogClear * breath, end = s_FogEnd * s_FogClear * breath;
            SkyPaint.Push(ref start, ref end, SkyPaint.Thin(s_Weather, s_Dark, s_EyeView));
            RenderSettings.fogStartDistance = start;
            RenderSettings.fogEndDistance = end;
            // 안개가 다 덮는 거리 너머는 그리지 않는다 (큰 지도에서 보이지 않는 물체를 거른다)
            s_Cam.farClipPlane = s_FogEnd * s_FogClear * breath + SkyPaint.FarMargin;
        }

        /// <summary>출격 지역 조명을 그 시각으로 맞춘다. 흐르는 시간은 <see cref="SetHour"/> 가 이어 간다.</summary>
        public static void Raid(MapDefinition map, Light sun, Camera cam, float hour)
        {
            s_Day = DayLook(map);
            s_SnowField = map.Layout == MapLayout.Snow;
            s_Cam = cam;
            s_FogClear = 1f;
            s_EyeView = 0f;
            s_FlashNow = s_FarNow = 0f;
            s_Weather = Weather.Clear;   // 전장이 지어지기 시작하면 SetWeather 가 정한다
            Apply(s_Day, sun, cam);
            s_Night = DayClock.IsNight(hour);
            // 위에서 내려다보는 카메라가 보는 범위만 그림자를 그리면 같은 지도 크기로 훨씬 또렷하다
            SetShadowRange(45f, s_Night ? 2 : 0);
            SetHour(hour);
        }

        // 밤: 푸른 달빛, 어두운 안개 (시야가 좁다). 바닥·벽 무늬가 읽힐 만큼은 달빛과 주변광을 둔다
        static readonly Color s_MoonLight = new Color(0.6f, 0.7f, 1f), s_NightFog = new Color(0.05f, 0.065f, 0.1f);
        static readonly Color s_NightSky = new Color(0.2f, 0.22f, 0.32f), s_NightEquator = new Color(0.15f, 0.165f, 0.23f), s_NightGround = new Color(0.07f, 0.07f, 0.095f);
        // 눈밭의 밤: 눈에 되비친 빛이 벽과 처마 밑까지 올라온다 (없으면 눈은 환한데 벽만 새까맣다)
        static readonly Color s_SnowNightEquator = new Color(0.32f, 0.345f, 0.44f), s_SnowNightGround = new Color(0.17f, 0.185f, 0.25f);
        // 새벽: 서리 낀 듯한 푸른빛에 옅은 복숭앗빛 해. 해 질 녘: 낮게 깔리는 붉은 해와 보랏빛 그늘
        static readonly Color s_DawnSun = new Color(1f, 0.76f, 0.62f), s_DuskSun = new Color(1f, 0.52f, 0.27f);
        static readonly Color s_DawnSky = new Color(0.43f, 0.5f, 0.7f), s_DuskSky = new Color(0.68f, 0.47f, 0.58f);
        static readonly Color s_DawnSide = new Color(0.43f, 0.45f, 0.54f), s_DuskSide = new Color(0.62f, 0.42f, 0.35f);
        static readonly Color s_DawnGround = new Color(0.2f, 0.2f, 0.24f), s_DuskGround = new Color(0.24f, 0.17f, 0.15f);
        static readonly Color s_DawnFog = new Color(0.6f, 0.64f, 0.74f), s_DuskFog = new Color(0.8f, 0.52f, 0.4f);
        /// <summary>푸른 어스름에 하늘과 옆에 더하는 빛, 그때의 안개 빛깔.</summary>
        static readonly Color s_BlueLift = new Color(0.035f, 0.065f, 0.13f), s_BlueFog = new Color(0.22f, 0.3f, 0.45f);
        static bool s_SnowField;
        static Weather s_Weather;

        /// <summary>
        /// 시각에 따라 해·달의 자리와 빛, 하늘빛, 안개를 바꾼다. 한낮은 지도마다 정한 모습 그대로이고,
        /// 해가 낮아질수록 노을빛이 섞이며, 어두워지면 모든 지도가 같은 달밤으로 모인다.
        /// 해와 달은 등 하나를 나눠 쓴다: 바뀌는 순간에는 둘 다 빛이 없어 그림자가 튀지 않는다.
        /// </summary>
        public static void SetHour(float hour)
        {
            if (s_Sun == null || s_Cam == null) return;
            float dark = DayClock.Darkness(hour), glow = DayClock.Glow(hour), path = DayClock.SkyPath(hour);
            bool night = DayClock.IsNight(hour);
            if (night != s_Night)
            {
                s_Night = night;
                SetShadowRange(s_ShadowRange, night ? 2 : 0);
            }
            float high = Mathf.Sin(path * Mathf.PI), yaw = Mathf.Lerp(-100f, 100f, path), blue = SkyRules.BlueHour(hour);
            bool dawn = hour < 12f;
            glow *= SkyRules.GlowThrough(s_Weather);
            s_Dark = dark; s_Glow = glow;
            if (night)
            {
                s_Sun.transform.rotation = Quaternion.Euler(32f + 26f * high, yaw, 0f);
                s_Sun.color = s_MoonLight;
                s_Sun.intensity = 0.42f * (dark * 2f - 1f);
                // 구름 낀 밤은 달그림자가 옅다 (달빛은 줄이지 않아 맑은 밤보다 어두워지지 않는다)
                s_Sun.shadowStrength = s_Weather == Weather.Clear ? 0.6f : 0.35f;
            }
            else
            {
                float height = SkyRules.SunHeight(high, Mathf.Max(58f, s_Day.SunAngle.x));
                s_Sun.transform.rotation = Quaternion.Euler(height, yaw, 0f);
                s_Sun.color = Color.Lerp(s_Day.Sun, dawn ? s_DawnSun : s_DuskSun, glow * 0.9f);
                s_Sun.intensity = s_Day.SunIntensity * (1f - dark * 2f) * SkyRules.LowSunGain(height);
                s_Sun.shadowStrength = Mathf.Lerp(s_Day.ShadowStrength, 0.9f, glow * 0.6f);
            }
            Color Mix(Color day, Color dusk, Color deep) => Color.Lerp(Color.Lerp(day, dusk, glow * 0.75f), deep, dark);
            // 안개와 구름이 낀 밤: 달빛이 번져 하늘과 안개가 조금 밝고 잿빛이다
            float haze = s_Weather == Weather.Blizzard ? 1.8f : s_Weather == Weather.Fog ? 1f : s_Weather == Weather.Clear ? 0f : 0.45f;
            var nightSky = s_NightSky + new Color(0.03f, 0.028f, 0.015f) * haze;
            var nightFog = s_NightFog + new Color(0.06f, 0.062f, 0.055f) * haze;
            s_SkyNow = Mix(s_Day.Sky, dawn ? s_DawnSky : s_DuskSky, nightSky) + s_BlueLift * blue;
            s_SideNow = Mix(s_Day.Equator, dawn ? s_DawnSide : s_DuskSide, s_SnowField ? s_SnowNightEquator : s_NightEquator) + s_BlueLift * (blue * 0.7f);
            s_SunNow = s_Sun.intensity;
            RenderSettings.ambientGroundColor = Mix(s_Day.Ground, dawn ? s_DawnGround : s_DuskGround, s_SnowField ? s_SnowNightGround : s_NightGround);
            s_FogNow = Color.Lerp(Mix(s_Day.FogColor, dawn ? s_DawnFog : s_DuskFog, nightFog), s_BlueFog, blue * 0.5f);
            Flash(s_FlashNow);
            s_FogStart = s_Day.FogStart;
            s_FogEnd = Mathf.Lerp(s_Day.FogEnd, Mathf.Min(s_Day.FogEnd, 90f), dark);
            ApplyFog();
        }

        static Color s_SkyNow, s_SideNow, s_FogNow;
        static float s_FlashNow, s_FarNow, s_SunNow;

        /// <summary>번개: 0 이면 평소, 1 이면 하늘이 가장 하얗게 번쩍인 때.</summary>
        public static void Flash(float k)
        {
            // 전장은 은신처로 바꾼 장면이 끝날 때 치워지므로, 그 사이의 마지막 번개가 은신처의 빛을 전장 것으로 덮지 않게 한다
            if (s_Cam == null) { s_FlashNow = 0f; return; }
            s_FlashNow = k;
            var white = new Color(0.8f, 0.86f, 1f);
            RenderSettings.ambientSkyColor = Color.Lerp(s_SkyNow, white, Mathf.Max(k, s_FarNow * 0.12f));
            RenderSettings.ambientEquatorColor = Color.Lerp(s_SideNow, white * 0.8f, k);
            if (s_Sun != null) s_Sun.intensity = s_SunNow + k * 1.3f;
            // 비안개도 번개를 받아 희끗해진다
            var haze = SkyPaint.Fog(new Tint(s_FogNow.r, s_FogNow.g, s_FogNow.b), SkyPaint.Thin(s_Weather, s_Dark, s_EyeView), s_Glow);
            var fog = Color.Lerp(new Color(haze.R, haze.G, haze.B), white * 0.7f, Mathf.Max(k * 0.35f, s_FarNow * 0.3f));
            fog.a = 1f;
            RenderSettings.fogColor = fog;
            s_Cam.backgroundColor = fog;
        }

        /// <summary>먼 번개: 하늘가와 안개만 희미하게 밝아진다 (0~1). 벽에 비치는 빛은 <see cref="SkyFx"/> 가 셰이더에 건다.</summary>
        public static void FarFlash(float k)
        {
            if (s_Cam == null || (k <= 0f && s_FarNow <= 0f)) return;
            s_FarNow = Mathf.Max(0f, k);
            Flash(s_FlashNow);
        }

        /// <summary>번쩍이던 중에 비가 그치거나 판이 끝나면 되돌린다 (이미 다른 장면의 빛으로 바뀌었으면 건드리지 않는다).</summary>
        public static void EndFlash() { if (s_FlashNow > 0f) Flash(0f); }

        /// <summary>날씨에 맞춰 한낮의 모습을 바꾼다: 구름은 해와 그림자를 옅게 (지나가는 구름 그림자가 나머지를 가린다), 안개·비·눈보라는 먼 곳을 가린다.</summary>
        public static void SetWeather(MapDefinition map, Weather w, float hour)
        {
            s_Weather = w;
            var k = DayLook(map);
            float sun = 1f, shade = 1f, far = 1f, near = 1f, grey = 0f;
            var tone = Color.white;
            switch (w)
            {
                case Weather.Cloudy: sun = 0.88f; shade = 0.72f; grey = 0.5f; tone = new Color(0.97f, 0.98f, 1f); break;
                case Weather.Fog: sun = 0.62f; shade = 0.45f; far = 0.56f; near = 0.4f; grey = 0.5f; tone = new Color(1.02f, 1.03f, 1.05f); break;
                case Weather.Rain: sun = 0.64f; shade = 0.45f; far = 0.78f; near = 0.75f; grey = 0.55f; tone = new Color(0.92f, 0.96f, 1.02f); break;
                case Weather.Blizzard: sun = 0.62f; shade = 0.4f; far = 0.6f; near = 0.4f; grey = 0.4f; tone = new Color(1f, 1.01f, 1.03f); break;
            }
            Color Dull(Color c)
            {
                float g = c.grayscale;
                c = Color.Lerp(c, new Color(g, g, g), grey) * tone;
                c.a = 1f;
                return c;
            }
            k.Sun = Dull(k.Sun);
            k.SunIntensity *= sun;
            k.ShadowStrength *= shade;
            k.Sky = Dull(k.Sky); k.Equator = Dull(k.Equator); k.Ground = Dull(k.Ground);
            k.FogColor = k.Background = Dull(k.FogColor);
            // 카메라가 위에 떠 있으므로 너무 가까이서 시작하면 발밑까지 뿌옇다
            k.FogStart = Mathf.Min(k.FogStart, Mathf.Max(k.FogStart * near, 13f));
            k.FogEnd = Mathf.Max(k.FogEnd * far, 54f);
            s_Day = k;
            SetHour(hour);
        }

        /// <summary>지도마다 다른 한낮의 날씨.</summary>
        static Look DayLook(MapDefinition map)
        {
            Look k;
            if (map.Layout == MapLayout.Woods)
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
            else if (map.Layout == MapLayout.Marsh)
            {
                // 늪지: 물안개에 번진 누런 해, 눅눅한 풀빛 안개
                var fog = new Color(0.66f, 0.67f, 0.54f);
                k = new Look
                {
                    SunAngle = new Vector3(38f, -52f, 0f), Sun = new Color(1f, 0.92f, 0.72f), SunIntensity = 0.95f, ShadowStrength = 0.7f,
                    Sky = new Color(0.5f, 0.54f, 0.5f), Equator = new Color(0.46f, 0.45f, 0.37f), Ground = new Color(0.21f, 0.21f, 0.16f),
                    Fog = true, FogColor = fog, FogStart = 20f, FogEnd = 92f, Background = fog,
                };
            }
            else if (map.Layout == MapLayout.Snow)
            {
                // 눈 내리는 고원: 구름에 가린 차가운 해, 희뿌연 눈안개
                var fog = new Color(0.72f, 0.77f, 0.83f);
                k = new Look
                {
                    SunAngle = new Vector3(42f, -30f, 0f), Sun = new Color(0.96f, 0.95f, 0.98f), SunIntensity = 0.72f, ShadowStrength = 0.6f,
                    Sky = new Color(0.5f, 0.56f, 0.66f), Equator = new Color(0.44f, 0.48f, 0.55f), Ground = new Color(0.32f, 0.34f, 0.38f),
                    Fog = true, FogColor = fog, FogStart = 20f, FogEnd = 95f, Background = fog,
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
            return k;
        }

        /// <summary>은신처 방과 시작 화면: 따뜻한 등불 같은 해, 부드러운 그림자.</summary>
        public static void Hideout(Light sun, Camera cam)
        {
            s_Cam = null;   // 출격 시각을 더 따르지 않는다
            s_FogClear = 1f;
            s_FarNow = 0f;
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
