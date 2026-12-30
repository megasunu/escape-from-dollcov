using System;
using Dollcov.Core.Progress;

/// <summary>소리의 앞뒤와 건물 안 울림 규칙 검사.</summary>
static class SoundSpaceTests
{
    public static void Run(Action<bool, string> check)
    {
        check(!SoundSpace.Behind(0f, 10f), "소리: 앞에서 난 소리는 앞");
        check(SoundSpace.Behind(0f, -10f), "소리: 뒤에서 난 소리는 뒤");
        check(!SoundSpace.Behind(10f, 0f) && !SoundSpace.Behind(-10f, 0f), "소리: 바로 옆은 뒤가 아님");
        check(!SoundSpace.Behind(10f, -1f) && SoundSpace.Behind(10f, -4f), "소리: 옆보다 조금 더 넘어가야 뒤");
        check(SoundSpace.Behind(7f, -7f) && SoundSpace.Behind(-7f, -7f), "소리: 뒤쪽은 좌우가 같음");
        check(!SoundSpace.Behind(0f, -1f) && !SoundSpace.Behind(0f, 0f), "소리: 발밑은 앞뒤를 가르지 않음");

        var plan = new MapPlan();
        plan.Buildings.Add(new PlanBuilding("작은 집", default, 0f, 0f, 6f, 6f, 3f));
        plan.Buildings.Add(new PlanBuilding("창고", default, 20f, 0f, 60f, 40f, 8f));
        check(SoundSpace.Echo(plan, 10f, 3f, 3f, 3f, out _) == 0f, "소리: 밖에서 난 소리는 안에서 들어도 울리지 않음");
        float same = SoundSpace.Echo(plan, 2f, 2f, 4f, 4f, out float small);
        float outside = SoundSpace.Echo(plan, 2f, 2f, 10f, 4f, out _);
        float other = SoundSpace.Echo(plan, 2f, 2f, 30f, 4f, out _);
        SoundSpace.Echo(plan, 30f, 10f, 31f, 11f, out float big);
        check(same == 1f, "소리: 같은 건물 안이면 온전히 울림");
        check(outside > 0f && outside < same && other == outside, "소리: 밖이나 다른 건물에서 들으면 울림이 작음");
        check(small > 1f && big < 1f && big > 0.7f, "소리: 작은 방은 높고 짧게, 큰 창고는 낮고 길게");
        check(SoundSpace.Echo(null, 0f, 0f, 0f, 0f, out _) == 0f, "소리: 설계도가 없으면 울리지 않음");
    }
}
