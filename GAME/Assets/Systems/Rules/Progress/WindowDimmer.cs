using System;

namespace Dollcov.Core.Progress
{
    /// <summary>불 켜진 창의 밝기: 가로등보다 조금 늦게, 어두워지는 만큼 서서히 켜진다.</summary>
    public sealed class WindowDimmer
    {
        /// <summary>지금 밝기 (0~1). 아직 정하지 않았으면 -1.</summary>
        public float Level { get; private set; } = -1f;
        /// <summary>창을 그리는 중인지. 지도를 나눠 짓는 동안 뒤늦게 더하는 창도 이 값을 따라야 한다.</summary>
        public bool On => Level > 0f;

        public static float LevelAt(float darkness) => Math.Max(0f, Math.Min(1f, (darkness - 0.35f) / 0.55f));

        /// <summary>어두운 정도에 맞춘다. 밝기가 눈에 띄게 달라졌으면 참.</summary>
        public bool Follow(float darkness)
        {
            float level = LevelAt(darkness);
            if (Math.Abs(level - Level) < 0.01f && (level > 0f || Level == 0f)) return false;
            Level = level;
            return true;
        }
    }
}
