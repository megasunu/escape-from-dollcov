using System;
using System.Collections.Generic;

namespace Dollcov.Core.Appearance
{
    /// <summary>머리카락 가닥의 단면들 (엔진과 무관한 순수 계산). 그물로 잇는 일은 MeshKit.Strand 가 한다.</summary>
    public static class StrandShape
    {
        /// <summary>단면 하나: 곡선을 따라간 비율, 곡선이 끝난 뒤 더 나간 거리, 폭과 두께의 절반.</summary>
        public struct Ring
        {
            public float T, Beyond, HalfWide, HalfThick;
        }

        /// <summary>
        /// 뿌리는 조금 부풀고 끝은 뾰족한 가닥. 마지막 단면은 한 점으로 모아 끝을 막는다.
        /// 막지 않으면 끝이 얇은 대롱처럼 뚫려, 윤곽을 그리는 그물(뒷면만 짙게 칠한다)의 안쪽 벽이 그 구멍으로 비쳐 가닥마다 검은 점이 보인다.
        /// </summary>
        public static List<Ring> Rings(float width, float thick, int segs, float tipTaper)
        {
            var l = new List<Ring>(segs + 2);
            for (int i = 0; i <= segs; i++)
            {
                float t = i / (float)segs;
                float prof = (1f + (tipTaper - 1f) * (float)Math.Pow(t, 1.4)) * (1f + 0.15f * (float)Math.Sin(t * Math.PI * 0.8));
                l.Add(new Ring { T = t, HalfWide = width * 0.5f * prof, HalfThick = thick * 0.5f * (1f - 0.5f * t) });
            }
            var end = l[segs];
            l.Add(new Ring { T = 1f, Beyond = Math.Min(end.HalfWide, end.HalfThick) });
            return l;
        }
    }
}
