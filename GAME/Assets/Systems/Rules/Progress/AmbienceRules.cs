using System;
using System.Collections.Generic;

namespace Dollcov.Core.Progress
{
    /// <summary>되풀이하는 바탕 소리 하나. 크기는 밖에 있을 때와 지붕 아래에 있을 때를 따로 적는다.</summary>
    public readonly struct AmbienceBed
    {
        public readonly string Name;
        public readonly float Open, Covered;
        public AmbienceBed(string name, float open, float covered) { Name = name; Open = open; Covered = covered; }
    }

    /// <summary>이따금 끼어드는 짧은 소리 하나 (간격은 초).</summary>
    public readonly struct AmbienceEvent
    {
        public readonly string Name;
        public readonly int Variants;
        public readonly float MinGap, MaxGap, Volume;
        public AmbienceEvent(string name, int variants, float minGap, float maxGap, float volume) { Name = name; Variants = variants; MinGap = minGap; MaxGap = maxGap; Volume = volume; }
    }

    /// <summary>한 자리의 환경음 묶음.</summary>
    public sealed class AmbienceMix
    {
        public readonly List<AmbienceBed> Beds = new List<AmbienceBed>();
        public readonly List<AmbienceEvent> Events = new List<AmbienceEvent>();
        /// <summary>지붕 아래에서 끼어드는 소리에 곱하는 값.</summary>
        public float CoveredEvents = AmbienceRules.Covered;
    }

    /// <summary>
    /// 자리·낮밤·날씨에 맞는 환경음 고르기. 발소리와 총소리를 듣고 판단하는 놀이라 바탕을 작게 둔다:
    /// 모든 묶음에서 적의 발소리가 묻히지 않는지 효과음 검사(ETC/Tools/SfxCheck)가 재어 본다.
    /// 사람 귀에 들려주는 소리일 뿐이고, 적이 소리를 듣는 규칙(<see cref="WeatherRules.Hearing"/>, 소음 반경)과는 상관없다.
    /// </summary>
    public static class AmbienceRules
    {
        /// <summary>지붕 아래에서 바깥 소리에 곱하는 값.</summary>
        public const float Covered = 0.35f;
        /// <summary>출격 지도의 바탕 전체에 곱하는 값. 키우면 적의 발소리가 묻힌다 (효과음 검사가 잰다).</summary>
        const float Soft = 0.62f;
        /// <summary>바로 곁에서 들리는 물가와 모닥불의 크기.</summary>
        public const float WaterNear = 0.2f, FireNear = 0.26f;

        public static AmbienceMix Raid(MapLayout layout, bool night, Weather weather)
        {
            var m = new AmbienceMix();
            bool rain = weather == Weather.Rain, storm = weather == Weather.Blizzard, fog = weather == Weather.Fog;
            // 비와 눈보라는 저마다의 바탕이 있으므로 본래 바탕은 뒤로 물러난다. 안개 낀 날은 조금 먹먹하다
            float back = Soft * (rain ? 0.5f : storm ? 0.45f : fog ? 0.85f : 1f);
            void Bed(string name, float day, float dark) { float v = (night ? dark : day) * back; if (v > 0f) m.Beds.Add(new AmbienceBed(name, v, v * Covered)); }
            void Ev(string name, int variants, float min, float max, float volume)
            {
                // 눈비가 오면 새들은 숨고, 안개 속에서는 드물게 운다
                bool bird = name == "bird" || name == "crow" || name == "gull" || name == "woodpecker" || name == "owl";
                if (bird && (rain || storm)) return;
                float gap = bird && fog ? 1.7f : 1f;
                m.Events.Add(new AmbienceEvent(name, variants, min * gap, max * gap, volume));
            }
            void Day(string name, int variants, float min, float max, float volume) { if (!night) Ev(name, variants, min, max, volume); }
            float bugs = 0f;
            switch (layout)
            {
                case MapLayout.Port:
                    // 부두: 파도와 갯바람, 갈매기, 뱃고동, 삐걱대는 배
                    Bed("waves", 0.28f, 0.25f);
                    Bed("wind", 0.24f, 0.2f);
                    Day("gull", 2, 5f, 14f, 0.55f);
                    Ev("bell", 1, 20f, 45f, 0.4f);
                    Ev("clank", 2, 14f, 32f, 0.35f);
                    Ev("creak", 2, 22f, 50f, 0.3f);
                    Ev("foghorn", 1, fog ? 25f : 45f, fog ? 50f : 95f, 0.45f);
                    bugs = 0.12f;
                    break;
                case MapLayout.Woods:
                    Bed("forest", 0.41f, 0.25f);
                    Day("bird", 3, 3.5f, 10f, 0.5f);
                    Day("woodpecker", 1, 18f, 42f, 0.4f);
                    Day("crow", 2, 14f, 36f, 0.38f);
                    Ev("twig", 2, 8f, 20f, 0.35f);
                    Ev("leaves", 1, 10f, 24f, 0.4f);
                    bugs = 0.26f;
                    break;
                case MapLayout.Residential:
                    Bed("breeze", 0.5f, 0.36f);
                    Day("bird", 3, 3f, 9f, 0.45f);
                    Day("crow", 2, 18f, 42f, 0.35f);
                    Ev("dog", 1, 25f, 60f, 0.32f);
                    Ev("leaves", 1, 14f, 30f, 0.32f);
                    Ev("door", 1, 30f, 70f, 0.26f);
                    bugs = 0.24f;
                    break;
                case MapLayout.Resort:
                    Bed("wind", 0.3f, 0.26f);
                    Bed("forest", 0.24f, 0.16f);
                    Day("bird", 3, 6f, 15f, 0.42f);
                    Ev("bell", 1, 35f, 80f, 0.25f);
                    Ev("leaves", 1, 10f, 24f, 0.35f);
                    bugs = 0.22f;
                    break;
                case MapLayout.Downtown:
                    // 도심: 빈 건물 사이를 도는 낮은 울림
                    Bed("hollow", 0.43f, 0.41f);
                    Bed("wind", 0.22f, 0.18f);
                    Day("crow", 2, 14f, 34f, 0.38f);
                    Ev("clank", 2, 14f, 34f, 0.32f);
                    Ev("creak", 2, 26f, 60f, 0.24f);
                    Ev("bell", 1, 40f, 90f, 0.25f);
                    Ev("leaves", 1, 16f, 34f, 0.3f);
                    bugs = 0.09f;
                    break;
                case MapLayout.Marsh:
                    // 늪지: 찰랑이는 물과 풀벌레, 개구리, 멀리서 우는 성당 종
                    Bed("marsh", 0.42f, 0.34f);
                    Bed("breeze", 0.24f, 0.18f);
                    Ev("frog", 3, rain ? 2f : 3f, rain ? 6f : 9f, night || rain ? 0.5f : 0.36f);
                    Day("crow", 2, 18f, 44f, 0.34f);
                    Ev("twig", 2, 12f, 28f, 0.32f);
                    Ev("bell", 1, 45f, 100f, 0.28f);
                    bugs = 0.26f;
                    break;
                case MapLayout.Snow:
                    // 눈 덮인 고원: 바람, 삐걱대는 쇠, 멀리서 우는 까마귀
                    Bed("wind", 0.43f, 0.39f);
                    Day("crow", 2, 26f, 60f, 0.28f);
                    Ev("clank", 2, 16f, 38f, 0.34f);
                    Ev("creak", 2, 24f, 55f, 0.28f);
                    Ev("bell", 1, 50f, 110f, 0.2f);
                    break;
                case MapLayout.Hospital:
                    // 버려진 병원: 바람 사이로 까마귀와 종, 혼자 여닫히는 문
                    Bed("wind", 0.32f, 0.28f);
                    Bed("breeze", 0.28f, 0.22f);
                    Day("crow", 2, 10f, 26f, 0.4f);
                    Ev("bell", 1, 40f, 90f, 0.3f);
                    Ev("door", 1, 18f, 44f, 0.32f);
                    Ev("clank", 2, 28f, 60f, 0.24f);
                    Ev("leaves", 1, 12f, 28f, 0.35f);
                    bugs = 0.18f;
                    break;
                default: // 공장: 먼 기계와 삐걱대는 철골
                    Bed("machine", 0.5f, 0.34f);
                    Bed("wind", 0.3f, 0.24f);
                    Ev("creak", 2, 10f, 26f, 0.4f);
                    Ev("clank", 2, 10f, 24f, 0.42f);
                    Ev("hammer", 1, 24f, 50f, 0.38f);
                    Day("bird", 3, 10f, 24f, 0.32f);
                    Day("crow", 2, 25f, 50f, 0.32f);
                    bugs = 0.12f;
                    break;
            }
            if (night && layout != MapLayout.Snow)
            {
                if (!rain && !storm) m.Beds.Add(new AmbienceBed("crickets", bugs * back, bugs * back * Covered));
                if (layout != MapLayout.Downtown && layout != MapLayout.Factory && layout != MapLayout.Port) Ev("owl", 1, 14f, 36f, 0.4f);
            }
            if (rain)
            {
                // 밖에서는 쏴 하는 비, 지붕 아래에서는 지붕을 두드리는 둔한 소리
                m.Beds.Add(new AmbienceBed("rain", 0.2f, 0.035f));
                m.Beds.Add(new AmbienceBed("roofrain", 0f, 0.16f));
            }
            else if (storm) m.Beds.Add(new AmbienceBed("blizzard", 0.32f, 0.11f));
            return m;
        }

        /// <summary>은신처의 층마다 다른 소리. 방 안이라 바깥보다 훨씬 작다.</summary>
        public static AmbienceMix Hideout(Floor floor, bool night, Weather weather = Weather.Clear)
        {
            var m = new AmbienceMix { CoveredEvents = 1f };
            void Bed(string name, float v) => m.Beds.Add(new AmbienceBed(name, v, v));
            if (floor == Floor.Roof)
            {
                Bed("breeze", 0.34f);
                if (weather == Weather.Rain) { Bed("rain", 0.3f); return m; }
                if (weather == Weather.Blizzard) return m;
                if (night) { Bed("crickets", 0.22f); m.Events.Add(new AmbienceEvent("owl", 1, 20f, 50f, 0.3f)); }
                else { m.Events.Add(new AmbienceEvent("bird", 3, 7f, 20f, 0.3f)); m.Events.Add(new AmbienceEvent("crow", 2, 30f, 70f, 0.25f)); }
                return m;
            }
            bool low = floor == Floor.Basement;
            Bed("vent", low ? 0.4f : 0.28f);
            if (!low && weather == Weather.Rain) Bed("roofrain", 0.22f);
            m.Events.Add(low ? new AmbienceEvent("drip", 2, 4f, 12f, 0.3f) : new AmbienceEvent("door", 1, 50f, 120f, 0.14f));
            if (low) m.Events.Add(new AmbienceEvent("creak", 2, 40f, 90f, 0.14f));
            return m;
        }
    }

    /// <summary>지도에서 가까이 가면 소리가 나는 자리 (물가와 켜진 모닥불)를 찾는다.</summary>
    public sealed class SoundSpots
    {
        const float SeaReach = 55f, WaterReach = 20f, FireReach = 14f;
        readonly MapPlan m_Plan;
        readonly List<PlanPoint> m_Fires = new List<PlanPoint>();

        public SoundSpots(MapPlan plan)
        {
            m_Plan = plan;
            if (plan == null) return;
            foreach (var i in plan.Items)
                if (i.Kind == PlanProp.Campfire && FireLit(i.X, i.Z)) m_Fires.Add(new PlanPoint(i.X, i.Z));
            m_OfPlan = m_Fires.Count;
        }

        /// <summary>설계도에 있는 불의 수 (목록의 앞쪽).</summary>
        readonly int m_OfPlan;

        public IReadOnlyList<PlanPoint> Fires => m_Fires;
        /// <summary>이 지도의 물이 파도치는 바다인지.</summary>
        public bool Sea => m_Plan != null && m_Plan.OpenSea;
        public bool HasWater => m_Plan != null && m_Plan.Waters.Count > 0;

        /// <summary>모닥불은 자리에 따라 넷에 하나가 꺼져 있다 (RaidWorld.SmallFires, DenseKit.Unlit 과 같은 셈).</summary>
        public static bool FireLit(float x, float z) => Math.Abs((int)Math.Round(x * 5f) * 7 + (int)Math.Round(z * 5f) * 13) % 4 != 0;

        /// <summary>가까울수록 큰 값 (0~1). near 안쪽은 1, reach 밖은 0.</summary>
        static float Fall(float d, float near, float reach)
        {
            if (d <= near) return 1f;
            if (d >= reach) return 0f;
            float k = 1f - (d - near) / (reach - near);
            return k * k;
        }

        /// <summary>물소리의 크기(0~1)와 가장 크게 들리는 물가 자리. 작은 웅덩이와 분수는 가까이 가야 들린다.</summary>
        public float Water(float x, float z, out PlanPoint at)
        {
            at = new PlanPoint(x, z);
            float best = 0f;
            if (m_Plan == null) return 0f;
            foreach (var w in m_Plan.Waters)
            {
                float px = Math.Max(w.X0, Math.Min(w.X1, x)), pz = Math.Max(w.Z0, Math.Min(w.Z1, z));
                float d2 = (px - x) * (px - x) + (pz - z) * (pz - z);
                if (d2 >= SeaReach * SeaReach) continue;
                float side = (float)Math.Sqrt(Math.Max(0f, (w.X1 - w.X0) * (w.Z1 - w.Z0)));
                float reach = Sea && side > 12f ? SeaReach : Math.Max(5f, Math.Min(WaterReach, side * 1.5f));
                float v = Fall((float)Math.Sqrt(d2), 1.5f, reach) * Math.Min(1f, 0.45f + side * 0.05f);
                if (v > best) { best = v; at = new PlanPoint(px, pz); }
            }
            return best;
        }

        /// <summary>가장 가까운 켜진 모닥불의 소리 크기(0~1)와 자리.</summary>
        public float Fire(float x, float z, out PlanPoint at)
        {
            at = new PlanPoint(x, z);
            float best = FireReach;
            foreach (var f in m_Fires)
            {
                float d = f.To(new PlanPoint(x, z));
                if (d < best) { best = d; at = f; }
            }
            return Fall(best, 1.5f, FireReach);
        }

        /// <summary>지도를 지으며 불을 피운 드럼통처럼 설계도에 없는 불. 출격마다 새로 바꿔 넣으므로 쌓이지 않는다.</summary>
        public void OtherFires(IEnumerable<PlanPoint> fires)
        {
            m_Fires.RemoveRange(m_OfPlan, m_Fires.Count - m_OfPlan);
            m_Fires.AddRange(fires);
        }

        /// <summary>모닥불이 타는 정도: 낮에는 불씨만 나직이 타닥거리고, 해 질 녘에 불빛과 함께 살아나며, 비가 오면 작아진다. 보이는 불꽃과 같은 셈이다.</summary>
        public static float FireLevel(float darkness, Weather w) => LivingRules.Burn(darkness, w);
    }

    /// <summary>바닥 상자만으로 알 수 없는 발밑.</summary>
    public enum StepOn { Floor, Wood, Metal, Stone, Water }

    /// <summary>
    /// 설계도로 고르는 발밑의 소리: 다리와 널마루, 철로의 레일, 얼음, 얕은 물과 빗물 웅덩이.
    /// 들려주는 소리만 정하고 적이 발소리를 듣는 거리는 바꾸지 않는다.
    /// </summary>
    public static class StepRules
    {
        /// <summary>눈금 한 칸(1.6m)이 젖은 자리인지. 같은 자리는 늘 같다.</summary>
        static bool Puddle(float x, float z, int percent)
        {
            uint h = unchecked((uint)((int)Math.Floor(x / 1.6f) * 73856093) ^ (uint)((int)Math.Floor(z / 1.6f) * 19349663));
            h ^= h >> 15; h = unchecked(h * 2246822519u); h ^= h >> 13;
            return h % 100u < percent;
        }

        /// <summary>그 자리를 밟는 소리. <see cref="StepOn.Floor"/> 면 깔린 바닥의 재질을 따른다.</summary>
        public static StepOn At(MapPlan plan, float x, float z, MapLayout layout, Weather weather)
        {
            if (plan == null) return StepOn.Floor;
            foreach (var b in plan.Bridges)
                if (x > b.X0 && x < b.X1 && z > b.Z0 && z < b.Z1) return b.Stone ? StepOn.Stone : StepOn.Wood;
            if (plan.Indoors(x, z, 0f)) return StepOn.Floor;
            bool road = plan.OnRoad(x, z, 0f), paved = plan.OnPaved(x, z, 0f);
            // 물은 걸어 들어갈 수 없지만 기슭은 찰박인다 (턱을 두른 부두와 수영장은 아니다)
            if (!plan.OpenSea && !road && !paved && plan.InWater(x, z, 0.7f)) return StepOn.Water;
            if (plan.OnIce(x, z, 0f)) return StepOn.Stone;
            if (plan.OnRail(x, z, 0f))
                foreach (var r in plan.Rails)
                {
                    if (!r.Contains(x, z, 0f)) continue;
                    // 레일 두 줄은 가운데에서 0.75m 떨어져 있다
                    float across = r.X1 - r.X0 > r.Z1 - r.Z0 ? z - (r.Z0 + r.Z1) * 0.5f : x - (r.X0 + r.X1) * 0.5f;
                    if (Math.Abs(Math.Abs(across) - 0.75f) < 0.18f) return StepOn.Metal;
                }
            bool rain = weather == Weather.Rain, marsh = layout == MapLayout.Marsh;
            int wet = marsh && !road && !paved ? (rain ? 40 : 18) : rain ? (road || paved ? 30 : 15) : 0;
            return wet > 0 && Puddle(x, z, wet) ? StepOn.Water : StepOn.Floor;
        }
    }
}
