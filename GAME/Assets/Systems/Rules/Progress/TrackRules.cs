using System;

namespace Dollcov.Core.Progress
{
    /// <summary>발이 닿은 땅의 갈래 (자국과 먼지와 물결을 고른다).</summary>
    public enum TrackGround { None, Snow, Mud, Sand, Soil, Grass, Hard, Water }

    /// <summary>자국 하나의 모습: 짙기(0 이면 남기지 않는다)와 남아 있는 시간(초).</summary>
    public readonly struct TrackMark
    {
        public readonly float Depth, Life;
        public TrackMark(float depth, float life) { Depth = depth; Life = life; }
    }

    /// <summary>
    /// 지나간 자리의 셈: 걸음 사이 거리, 땅마다의 자국, 젖은 신발, 옅어지는 때, 누운 풀이 일어나는 때.
    /// 겉모습에만 쓴다: 소리와 적의 눈과 귀는 이 값을 읽지 않는다.
    /// </summary>
    public static class TrackRules
    {
        /// <summary>물에서 나온 뒤 젖은 발자국이 이어지는 걸음 수와, 걷지 않아도 마르는 시간(초).</summary>
        public const int WetSteps = 16;
        public const float DrySeconds = 25f;
        /// <summary>누운 풀이 그대로 있는 시간과 다 일어날 때까지의 시간(초).</summary>
        public const float GrassHold = 0.7f, GrassRise = 3.4f;
        /// <summary>자국이 옅어지기 시작하는 때 (남는 시간의 비율). 셰이더 Dollcov/Track 이 같은 셈을 한다.</summary>
        public const float FadeFrom = 0.55f;

        /// <summary>두 발자국 사이의 거리(m). 인형의 다리 동작(DollVisual.PoseLegs)과 같은 보폭이라 발 빠르기와 어울린다.</summary>
        public static float Stride(float speed, float crouch)
        {
            speed = Math.Max(0f, speed); crouch = Math.Min(1f, Math.Max(0f, crouch));
            float degrees = Math.Min(10f + speed * 6.5f, 40f) * (1f - crouch * 0.35f);
            // 다리 길이 0.85m 로 한 번에 내딛는 거리. 다리 동작도 발이 미끄러져 보이지 않게 같은 비율(0.85)로 늦추므로 서로 지워진다
            return 2f * (float)Math.Sin(degrees * Math.PI / 180.0);
        }

        /// <summary>그 자리의 땅. 발소리(<see cref="StepRules.At"/>)와 같은 판단에서 시작해 눈과 모래와 흙을 더 가른다.</summary>
        public static TrackGround GroundAt(MapPlan plan, float x, float z, MapLayout layout, Weather weather)
        {
            bool snowy = layout == MapLayout.Snow, rain = weather == Weather.Rain;
            if (plan == null) return snowy ? TrackGround.Snow : layout == MapLayout.Port ? TrackGround.Hard : TrackGround.Grass;
            switch (StepRules.At(plan, x, z, layout, weather))
            {
                case StepOn.Water: return TrackGround.Water;
                case StepOn.Floor: break;
                default: return TrackGround.Hard;
            }
            if (plan.Indoors(x, z, 0f)) return TrackGround.Hard;
            foreach (var k in plan.Marks) if (k.Look == MarkLook.Sand && InRound(k, x, z)) return TrackGround.Sand;
            bool dirt = false;
            if (plan.OnPaved(x, z, 0f)) return TrackGround.Hard;
            if (plan.OnRoad(x, z, 0f))
            {
                foreach (var r in plan.Roads)
                {
                    if (!r.Contains(x, z, 0f)) continue;
                    if (!r.Dirt) return TrackGround.Hard;
                    dirt = true;
                }
            }
            // 치운 흙길의 눈은 얼룩으로만 남으므로 흙으로 친다
            if (snowy && !dirt) return TrackGround.Snow;
            bool marsh = layout == MapLayout.Marsh;
            if (dirt || plan.OnPath(x, z, MapPlan.PathHalf)) return rain || marsh ? TrackGround.Mud : TrackGround.Soil;
            return marsh ? TrackGround.Mud : TrackGround.Grass;
        }

        /// <summary>발이 찰박이는 자리에 물낯이 있는지: 기슭의 얕은 물과, 비 오는 포장 바닥의 웅덩이. 질퍽한 풀밭은 아니다.</summary>
        public static bool Pooled(MapPlan plan, float x, float z)
            => plan != null && (plan.InWater(x, z, 0.7f) || plan.OnRoad(x, z, 0f) || plan.OnPaved(x, z, 0f));

        /// <summary>모래판은 네모 안에 둥글게 그린다.</summary>
        static bool InRound(PlanMark k, float x, float z)
        {
            float u = (x - (k.X0 + k.X1) * 0.5f) / Math.Max(0.1f, (k.X1 - k.X0) * 0.47f), v = (z - (k.Z0 + k.Z1) * 0.5f) / Math.Max(0.1f, (k.Z1 - k.Z0) * 0.47f);
            return u * u + v * v < 1f;
        }

        /// <summary>그 땅에 남는 자국. wet 은 신발이 젖은 정도(0~1)로, 단단한 바닥에서만 본다.</summary>
        public static TrackMark MarkOn(TrackGround g, float wet)
        {
            switch (g)
            {
                case TrackGround.Snow: return new TrackMark(0.95f, 70f);
                case TrackGround.Mud: return new TrackMark(0.8f, 45f);
                case TrackGround.Sand: return new TrackMark(0.75f, 35f);
                case TrackGround.Soil: return new TrackMark(0.4f, 22f);
                // 물이 적을수록 옅고 빨리 마른다
                case TrackGround.Hard: return wet > 0.02f ? new TrackMark(0.25f + 0.55f * Math.Min(1f, wet), 4f + 8f * Math.Min(1f, wet)) : default;
                default: return default;
            }
        }

        /// <summary>한 걸음 딛고 난 뒤 신발이 젖은 정도. 비 오는 바깥을 걸어도 젖는다.</summary>
        public static float WetAfterStep(float wet, TrackGround g, bool rainOn)
            => g == TrackGround.Water ? 1f : rainOn ? Math.Max(wet, 0.7f) : Math.Max(0f, wet - 1f / WetSteps);

        /// <summary>자국의 짙기: 한동안 그대로 있다가 서서히 사라진다.</summary>
        public static float Fade(float age, float life)
        {
            if (life <= 0f || age < 0f || age >= life) return 0f;
            return 1f - Ease((age / life - FadeFrom) / (1f - FadeFrom));
        }

        /// <summary>밟힌 풀이 누운 정도 (1 누움, 0 다 일어남).</summary>
        public static float Pressed(float age) => age < 0f ? 0f : 1f - Ease((age - GrassHold) / (GrassRise - GrassHold));

        /// <summary>화질마다 남기는 발자국 수.</summary>
        public static int Capacity(int graphics) => graphics <= 0 ? 90 : graphics == 1 ? 220 : 360;

        /// <summary>마른 땅에서 먼지가 이는 정도 (0~1): 걷는 것보다 달릴 때 많이 인다.</summary>
        public static float DustOf(TrackGround g, Weather weather, float speed)
        {
            if (weather == Weather.Rain || g != TrackGround.Soil && g != TrackGround.Sand) return 0f;
            return 0.25f + 0.75f * Ease((speed - 2f) / 3f) - (speed < 1.5f ? 0.25f : 0f);
        }

        static float Ease(float t) { t = Math.Min(1f, Math.Max(0f, t)); return t * t * (3f - 2f * t); }
    }
}
