using System;

namespace Dollcov.Core.Progress
{
    /// <summary>
    /// 출격 지역의 하루. 출격하는 동안 시간이 흘러 해가 지고 뜨며, 판이 끝난 시각은 저장되어 다음 출격으로 이어진다.
    /// 지도는 낮밤으로 나누지 않는다. 화면·소리·적의 눈은 모두 여기서 나온 어두운 정도(0~1)를 쓴다.
    /// </summary>
    public static class DayClock
    {
        /// <summary>하루가 흐르는 실제 시간(초). 40분짜리 판 하나에 열여섯 시간이 흘러 해가 한 번은 바뀐다.</summary>
        public const float SecondsPerDay = 3600f;
        /// <summary>새로 시작한 대원과 시각이 없는 예전 저장의 첫 시각.</summary>
        public const float FirstHour = 9f;
        /// <summary>판이 끝나고 다음 출격까지 은신처에서 쉬는 시간.</summary>
        public const float RestHours = 5f;

        /// <summary>날이 새기 시작하는 때와 다 밝은 때, 어두워지기 시작하는 때와 다 어두운 때.</summary>
        public const float DawnFrom = 4.5f, DawnTo = 6.5f, DuskFrom = 18.5f, DuskTo = 20.5f;
        /// <summary>해와 달이 바뀌는 때 (밝기가 꼭 절반).</summary>
        public const float SunRise = (DawnFrom + DawnTo) * 0.5f, SunSet = (DuskFrom + DuskTo) * 0.5f;

        /// <summary>0 이상 24 미만으로 맞춘다. 숫자가 아니면 첫 시각.</summary>
        public static float Wrap(float hour)
        {
            if (float.IsNaN(hour) || float.IsInfinity(hour)) return FirstHour;
            hour %= 24f;
            if (hour < 0f) hour += 24f;
            return hour >= 24f ? 0f : hour;
        }

        public static float Advance(float hour, float seconds) => Wrap(hour + seconds * 24f / SecondsPerDay);

        /// <summary>판이 끝난 시각에서 다음 출격 시각.</summary>
        public static float AfterRaid(float hour) => Wrap(hour + RestHours);

        /// <summary>어두운 정도: 0 한낮, 1 한밤.</summary>
        public static float Darkness(float hour)
        {
            hour = Wrap(hour);
            return hour < 12f ? 1f - Smooth(DawnFrom, DawnTo, hour) : Smooth(DuskFrom, DuskTo, hour);
        }

        public static bool IsNight(float hour) => Darkness(hour) > 0.5f;

        /// <summary>노을빛의 짙기 (0~1): 해가 뜨고 질 무렵에만 짙다.</summary>
        public static float Glow(float hour)
        {
            hour = Wrap(hour);
            return hour < 12f ? Smooth(DawnFrom, 6f, hour) * (1f - Smooth(6f, 8.5f, hour))
                : Smooth(16f, 19f, hour) * (1f - Smooth(19f, DuskTo, hour));
        }

        /// <summary>해(낮) 또는 달(밤)이 하늘을 지난 정도: 0 동쪽에서 뜸, 0.5 남쪽 한가운데, 1 서쪽으로 짐.</summary>
        public static float SkyPath(float hour)
        {
            hour = Wrap(hour);
            if (hour >= SunRise && hour < SunSet) return (hour - SunRise) / (SunSet - SunRise);
            float since = hour >= SunSet ? hour - SunSet : hour + 24f - SunSet;
            return since / (24f - (SunSet - SunRise));
        }

        /// <summary>다음에 낮밤이 바뀔 때까지 남은 실제 시간(초).</summary>
        public static float SecondsToChange(float hour)
        {
            hour = Wrap(hour);
            float to = hour < SunRise ? SunRise - hour : hour < SunSet ? SunSet - hour : 24f - hour + SunRise;
            return to * SecondsPerDay / 24f;
        }

        public static string PhaseName(float hour)
        {
            hour = Wrap(hour);
            return hour < DawnFrom || hour >= DuskTo ? "밤" : hour < DawnTo ? "새벽" : hour < 11f ? "아침" : hour < 17f ? "낮" : hour < DuskFrom ? "늦은 오후" : "해 질 녘";
        }

        /// <summary>하루 가운데 몇 분째인지 (글을 새로 만들지 정하는 열쇠). 화면에는 10분 단위로 보인다.</summary>
        public static int Minutes(float hour) => Math.Min(1439, (int)(Wrap(hour) * 60f + 0.01f)) / 10 * 10;

        public static string Text(float hour)
        {
            int m = Minutes(hour);
            return $"{m / 60:00}:{m % 60:00} {PhaseName(hour)}";
        }

        static float Smooth(float a, float b, float x)
        {
            float t = Math.Max(0f, Math.Min(1f, (x - a) / (b - a)));
            return t * t * (3f - 2f * t);
        }
    }
}
