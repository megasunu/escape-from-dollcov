namespace Dollcov.Core.Progress
{
    /// <summary>
    /// 탈출 판정 규칙: 조건부 탈출구(통행료·배낭 불가)를 지날 수 있는지, 탈출이 끝났는지, 통행료를 낸 뒤의 돈.
    /// 출격 장면(ExtractionPoint·RaidWorld)이 이 규칙을 그대로 쓴다.
    /// </summary>
    public static class Extraction
    {
        /// <summary>탈출 지점 안에서 이만큼 버티면 탈출한다 (초).</summary>
        public const float Seconds = 7f;

        /// <summary>조건부 탈출구의 통행료 (지도 위험도에 따라).</summary>
        public static int TollFor(int danger) => 5000 + 2500 * danger;

        /// <summary>조건 설명 (조건이 없으면 빈 글).</summary>
        public static string ConditionText(int cost, bool noBackpack)
            => cost > 0 ? "통행료 " + cost.ToString("N0") : noBackpack ? "배낭 불가" : "";

        /// <summary>지금 이곳으로 나갈 수 없는 까닭 (나갈 수 있으면 null).</summary>
        public static string BlockReason(int cost, bool noBackpack, bool wearingBackpack, long money)
        {
            if (noBackpack && wearingBackpack) return "배낭을 메고는 지나갈 수 없습니다";
            if (cost > 0 && money < cost) return "통행료 " + cost.ToString("N0") + "이(가) 모자랍니다";
            return null;
        }

        /// <summary>안에서 버틴 시간으로 탈출이 끝났는가.</summary>
        public static bool Done(float timeInside) => timeInside >= Seconds;

        /// <summary>탈출이 끝날 때 통행료를 낸 뒤의 돈. 그 사이에 돈이 모자라졌으면 탈출할 수 없다 (false).</summary>
        public static bool TryPay(long money, int cost, out long after)
        {
            after = money;
            if (cost <= 0) return true;
            if (money < cost) return false;
            after = money - cost;
            return true;
        }
    }
}
