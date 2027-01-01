using System;
using Dollcov.Core.Appearance;
using Dollcov.Core.Health;

/// <summary>잠깐 덮어쓰는 표정의 우선순위와 되돌아옴 검사.</summary>
static class ExpressionTests
{
    public static void Run(Action<bool, string> check)
    {
        check(Expressions.Pick(new MoodCue()) == Mood.None, "표정: 아무 일도 없으면 기본 표정");

        // 앞선 상황부터 하나씩 끝나면 그 다음 표정이 드러나고, 모두 끝나면 기본 표정으로 돌아온다
        var all = new MoodCue { Down = true, Hit = true, Treating = true, Reloading = true, Aiming = true, Joyful = true, Smiling = true, Weary = true };
        check(Expressions.Pick(all) == Mood.Down, "표정: 쓰러지면 무엇보다 눈을 감음");
        all.Down = false;
        check(Expressions.Pick(all) == Mood.Pain, "표정: 맞으면 하던 일보다 찡그림이 먼저");
        all.Hit = false;
        check(Expressions.Pick(all) == Mood.Treat, "표정: 치료가 재장전·조준보다 먼저");
        all.Treating = false;
        check(Expressions.Pick(all) == Mood.Reload, "표정: 겨눈 채 재장전하면 재장전 표정");
        all.Reloading = false;
        check(Expressions.Pick(all) == Mood.Focus, "표정: 다쳤어도 겨누면 집중");
        all.Aiming = false;
        check(Expressions.Pick(all) == Mood.Joy, "표정: 선물의 웃음이 대화의 웃음보다 먼저");
        all.Joyful = false;
        check(Expressions.Pick(all) == Mood.Smile, "표정: 잠깐 웃는 것이 이어지는 힘겨움보다 먼저");
        all.Smiling = false;
        check(Expressions.Pick(all) == Mood.Weary, "표정: 다른 일이 없으면 힘겨움");
        all.Weary = false;
        check(Expressions.Pick(all) == Mood.None, "표정: 모두 끝나면 기본 표정으로 돌아옴");

        var none = Expressions.Look(Mood.None);
        check(none.Eyes == EyeArt.Open && none.Open == 1f && none.BrowTilt == 0f && none.BrowLift == 0f && none.Mouth == null && none.LidOnly == 0f && none.Blinks,
            "표정: 기본 표정은 저장된 얼굴에서 아무것도 바꾸지 않고 깜빡임만 함");
        bool whole = true, blink = true;
        foreach (Mood m in Enum.GetValues(typeof(Mood)))
        {
            var k = Expressions.Look(m);
            whole &= k != null && k.Open > 0.5f && k.Open <= 1f && k.LidOnly >= 0f && k.LidOnly <= 1f;
            blink &= k != null && (k.Eyes == EyeArt.Open || !k.Blinks);
        }
        check(whole, "표정: 모든 표정에 모양이 있음");
        check(blink, "표정: 이미 감은 눈은 깜빡이지 않음");
        check(Expressions.Look(Mood.Down).Eyes == EyeArt.Closed && Expressions.Look(Mood.Down).LidOnly == 1f, "표정: 쓰러지면 완성형 외형도 눈을 다 감음");
        check(Expressions.PainTime(1f) > Expressions.PainTime(0.2f) && Expressions.PainTime(9f) == Expressions.PainTime(1f) && Expressions.PainTime(1f) < 1f,
            "표정: 세게 맞으면 더 오래 찡그리되 1초를 넘지 않음");

        var h = new HealthModel();
        check(!Expressions.IsWeary(h, false) && !Expressions.IsWeary(null, true), "표정: 멀쩡하거나 체력이 없는 인형은 힘겹지 않음");
        h[BodyPartType.LeftArm].Bleeding = BleedLevel.Light;
        check(Expressions.IsWeary(h, false), "표정: 피를 흘리면 힘겨움");
        h[BodyPartType.LeftArm].Bleeding = BleedLevel.None;
        check(!Expressions.IsWeary(h, true), "표정: 피가 멎으면 풀림");
        var chest = h[BodyPartType.Chest];
        chest.Current = chest.Max * 0.3f;
        check(Expressions.IsWeary(h, false), "표정: 가슴을 크게 다치면 힘겨움");
        chest.Current = chest.Max * 0.44f;
        check(Expressions.IsWeary(h, true) && !Expressions.IsWeary(h, false), "표정: 경계에서는 짓던 표정을 지킴");
        chest.Current = chest.Max;
        check(!Expressions.IsWeary(h, true), "표정: 다 나으면 풀림");
        h.ApplyDamage(BodyPartType.Head, 999f, () => 1f);
        check(h.IsDead && !Expressions.IsWeary(h, true), "표정: 쓰러진 뒤에는 힘겨움을 따지지 않음");
    }
}
