using System;

namespace Dollcov.Core.Progress
{
    /// <summary>
    /// 걸어 다니는 은신처의 시각과 날씨: 창밖의 하늘빛, 마당의 밝기, 창으로 드는 빛의 빛깔과 기울기, 등이 켜진 정도.
    /// 저장된 시각(WorldHour)과 지금까지의 출격 수만 보고 정하므로 저장에 적는 것이 없고, 같은 저장이면 늘 같은 모습이다.
    /// 보기만 하는 값이다: 시설과 경제와 걷는 자리는 이것을 읽지 않는다.
    /// </summary>
    public sealed class HideoutSky
    {
        /// <summary>잠자는 때의 시작과 끝. 이때는 침실과 거실의 등을 끄고 머리맡 불만 남긴다.</summary>
        public const float BedTime = 22.5f, WakeTime = 5.5f;

        public readonly float Hour;
        public readonly Weather Weather;
        /// <summary>어두운 정도(0 한낮, 1 한밤), 노을의 짙기, 날이 갠 정도(1 맑음).</summary>
        public readonly float Dark, Glow, Fair;
        public readonly bool Dawn, Asleep;
        /// <summary>안에서 내다본 유리의 아래쪽과 위쪽 빛깔.</summary>
        public readonly Tint GlassLow, GlassHigh;
        /// <summary>해(밤에는 달)가 가는 쪽 (x, z, 길이 1)과, 1m 내려오는 동안 옆으로 가는 거리.</summary>
        public readonly float SunX, SunZ, Slant;
        /// <summary>창으로 곧게 드는 빛줄기와, 하늘에서 번져 드는 빛의 빛깔과 세기.</summary>
        public readonly Tint Beam, Soft;
        public readonly float BeamPower, SoftPower;
        /// <summary>먼 마당이 잠기는 빛깔.</summary>
        public readonly Tint Haze;
        readonly Tint m_Yard;
        readonly float m_Lit;

        /// <summary>이번에 은신처에서 보는 날씨. 출격을 한 번 마칠 때마다 바뀐다. 눈보라는 여기서 조용히 내리는 눈이다.</summary>
        public static Weather WeatherOf(int raids)
        {
            unchecked
            {
                uint h = (uint)raids * 2654435761u + 7u;
                h ^= h >> 15; h *= 2246822519u; h ^= h >> 13;
                int roll = (int)(h % 100u);
                // 처음 몇 번은 맑은 날로 시작한다
                return raids < 2 || roll < 50 ? Weather.Clear : roll < 66 ? Weather.Cloudy : roll < 73 ? Weather.Fog : roll < 89 ? Weather.Rain : Weather.Blizzard;
            }
        }

        static Tint C(float r, float g, float b) => new Tint(r, g, b);

        public HideoutSky(float hour, Weather weather)
        {
            Hour = DayClock.Wrap(hour); Weather = weather;
            Dark = DayClock.Darkness(Hour); Dawn = Hour < 12f; Asleep = Hour >= BedTime || Hour < WakeTime;
            Fair = weather == Weather.Clear ? 1f : weather == Weather.Cloudy ? 0.5f : weather == Weather.Fog ? 0.2f : weather == Weather.Rain ? 0.12f : 0.25f;
            Glow = DayClock.Glow(Hour) * SkyRules.GlowThrough(weather);
            float path = DayClock.SkyPath(Hour), blue = SkyRules.BlueHour(Hour);
            bool night = DayClock.IsNight(Hour);

            // 해는 동쪽(+x)에서 떠 남쪽(-z)을 지나 서쪽으로 진다: 빛은 그 맞은편으로 간다
            double yaw = (-100.0 + 200.0 * path) * Math.PI / 180.0;
            SunX = (float)Math.Sin(yaw); SunZ = (float)Math.Cos(yaw);
            float high = (float)Math.Sin(path * Math.PI), height = night ? 32f + 24f * high : SkyRules.SunHeight(high, 58f);
            Slant = 1f / (float)Math.Tan(height * Math.PI / 180.0);

            Tint grey = weather == Weather.Blizzard ? C(0.82f, 0.85f, 0.9f) : weather == Weather.Fog ? C(0.76f, 0.79f, 0.8f) : C(0.56f, 0.61f, 0.67f);
            Tint low = Tint.Mix(grey, C(0.66f, 0.76f, 0.84f), Fair), top = Tint.Mix(grey * 1.12f, C(0.88f, 0.95f, 1f), Fair);
            low = Tint.Mix(low, Dawn ? C(0.98f, 0.76f, 0.62f) : C(0.98f, 0.58f, 0.34f), Glow); top = Tint.Mix(top, Dawn ? C(0.72f, 0.78f, 0.92f) : C(0.72f, 0.5f, 0.6f), Glow * 0.9f);
            Tint nl = Tint.Mix(C(0.13f, 0.14f, 0.18f), C(0.1f, 0.13f, 0.23f), Fair), nt = Tint.Mix(C(0.1f, 0.11f, 0.15f), C(0.05f, 0.07f, 0.16f), Fair);
            GlassLow = Tint.Mix(Tint.Mix(low, nl, Dark), C(0.3f, 0.42f, 0.66f), blue * 0.5f); GlassHigh = Tint.Mix(Tint.Mix(top, nt, Dark), C(0.22f, 0.33f, 0.6f), blue * 0.5f);

            // 해가 뜨고 지는 순간에는 해도 달도 빛이 없다 (출격 지역의 해와 같다)
            float shine = Math.Abs(1f - 2f * Dark);
            Beam = night ? C(0.46f, 0.6f, 1f) : Tint.Mix(C(1f, 0.95f, 0.83f), Dawn ? C(1f, 0.78f, 0.6f) : C(1f, 0.56f, 0.28f), DayClock.Glow(Hour) * 0.9f);
            BeamPower = shine * (weather == Weather.Clear ? 1f : weather == Weather.Cloudy ? 0.45f : 0f) * (night ? 0.42f : 0.95f);
            Soft = Tint.Mix(GlassHigh, C(0.86f, 0.93f, 1f), 0.25f);
            SoftPower = 0.1f + 0.3f * (1f - Dark);

            m_Lit = Math.Max(Clamp((Dark - 0.2f) * 2.5f), weather == Weather.Rain || weather == Weather.Fog ? 0.75f : weather == Weather.Blizzard ? 0.6f : 0f);
            // 마당은 집 안보다 어두워 방이 도드라진다. 낮에는 환하고 밤에는 푸르게 잠긴다
            m_Yard = Tint.Mix(Tint.Mix(Tint.Mix(C(0.74f, 0.78f, 0.84f), C(1f, 1f, 0.96f), Fair), C(0.9f, 0.76f, 0.72f), Glow * 0.7f), C(0.3f, 0.4f, 0.64f), Dark);
            Haze = Tint.Mix(Tint.Mix(Tint.Mix(grey * 0.5f, C(0.5f, 0.58f, 0.64f), Fair), Dawn ? C(0.6f, 0.53f, 0.56f) : C(0.6f, 0.46f, 0.44f), Glow), C(0.05f, 0.07f, 0.125f), Dark);
            if (weather == Weather.Fog) Haze = Tint.Mix(Haze, C(0.4f, 0.42f, 0.43f), (1f - Dark) * 0.5f);
        }

        /// <summary>마당에 놓인 것의 빛깔. 하늘빛을 띠고, 멀수록(0~1) 하늘에 잠긴다.</summary>
        public Tint Outdoors(Tint c, float far)
        {
            float k = Weather == Weather.Fog ? 0.35f + 0.65f * far : 0.1f + 0.85f * far;
            if (Weather == Weather.Rain) c *= 0.8f;
            return Tint.Mix(C(c.R * m_Yard.R, c.G * m_Yard.G, c.B * m_Yard.B), Haze, k);
        }

        public bool Snowy => Weather == Weather.Blizzard;
        /// <summary>눈이 덮인 윗면의 빛깔. k 는 덮인 정도.</summary>
        public Tint Snow(Tint c, float k) => Snowy ? Tint.Mix(c, C(0.86f, 0.89f, 0.94f), Clamp(k)) : c;
        /// <summary>빨래를 널고 새가 나는 날인지.</summary>
        public bool Dry => Weather == Weather.Clear || Weather == Weather.Cloudy;
        /// <summary>새가 깨어 있는 밝은 때인지.</summary>
        public bool Birds => Dry && Dark < 0.35f;

        /// <summary>등이 켜진 정도 (0 꺼짐, 1 다 켜짐). 지하는 볕이 들지 않아 늘 켜 두고, 잘 때는 복도와 머리맡만 남긴다.</summary>
        public float Lamp(RoomUse use, bool basement, bool corridor)
        {
            if (basement) return Asleep && !corridor ? 0.55f : 1f;
            if (Asleep) return corridor ? 0.5f : use == RoomUse.Bed || use == RoomUse.Home || use == RoomUse.Cabin ? 0.16f : use == RoomUse.Works ? 0.34f : 0f;
            return m_Lit;
        }

        /// <summary>방 안을 비추는 큰 빛: 낮에는 해, 밤에는 천장 등. 각도(도), 빛깔, 세기, 그림자의 짙기.</summary>
        public void Room(Floor floor, out float pitch, out float yaw, out Tint color, out float power, out float shadow, out Tint ambient)
        {
            float path = DayClock.SkyPath(Hour);
            bool night = DayClock.IsNight(Hour);
            yaw = -100f + 200f * path;
            // 지하에는 해가 들지 않으니 천장 등이 고루 비춘다
            if (floor == Floor.Basement) { pitch = 66f; yaw = -28f; color = C(1f, 0.85f, 0.64f); power = Asleep ? 0.46f : 0.66f; shadow = 0.55f; ambient = Asleep ? C(0.28f, 0.27f, 0.32f) : C(0.35f, 0.33f, 0.35f); return; }
            float shine = Math.Abs(1f - 2f * Dark), dull = 0.62f + 0.38f * Fair;
            if (floor == Floor.Roof)
            {
                // 옥상은 바깥이다
                pitch = night ? 50f : Math.Max(30f, SkyRules.SunHeight((float)Math.Sin(path * Math.PI), 60f));
                color = night ? C(0.6f, 0.7f, 1f) : Beam;
                power = night ? 0.5f * shine : 1.1f * shine * dull; shadow = night ? 0.5f : 0.8f * (0.4f + 0.6f * Fair);
                ambient = Tint.Mix(Tint.Mix(C(0.5f, 0.52f, 0.58f), C(0.56f, 0.44f, 0.46f), Glow * 0.7f), C(0.2f, 0.23f, 0.34f), Dark);
                return;
            }
            // 지붕을 걷어 낸 방이라 해가 너무 낮으면 온통 벽 그늘이 된다
            pitch = night ? 68f : Math.Max(46f, 32f + 28f * (float)Math.Sin(path * Math.PI));
            if (night) yaw = -28f;
            var lamp = Asleep ? C(0.78f, 0.78f, 0.95f) : C(1f, 0.8f, 0.56f);
            color = night ? lamp : Tint.Mix(C(1f, 0.92f, 0.82f), Dawn ? C(1f, 0.82f, 0.68f) : C(1f, 0.68f, 0.45f), Glow * 0.85f);
            power = night ? (Asleep ? 0.42f : 0.58f) * (0.35f + 0.65f * shine) : 0.85f * (0.35f + 0.65f * shine) * dull;
            shadow = (night ? 0.45f : 0.8f) * (0.45f + 0.55f * Fair);
            ambient = Tint.Mix(Tint.Mix(C(0.4f, 0.38f, 0.42f), C(0.42f, 0.34f, 0.35f), Glow * 0.7f), Asleep ? C(0.21f, 0.22f, 0.31f) : C(0.3f, 0.26f, 0.28f), Dark);
        }

        static float Clamp(float v) => v < 0f ? 0f : v > 1f ? 1f : v;
    }
}
