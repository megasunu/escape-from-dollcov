using System;
using Dollcov.Core.Health;

namespace Dollcov.Core.Appearance
{
    /// <summary>잠깐 덮어쓰는 표정. None 이면 저장된 기본 표정 그대로다.</summary>
    public enum Mood
    {
        None,
        /// <summary>힘겨움: 체력이 낮거나 피를 흘린다.</summary>
        Weary,
        /// <summary>웃음: 은신처의 대화.</summary>
        Smile,
        /// <summary>활짝 웃음 (눈웃음): 선물을 받았다.</summary>
        Joy,
        /// <summary>집중: 겨누거나 쏘거나 휘두른다.</summary>
        Focus,
        /// <summary>재장전: 손을 내려다본다.</summary>
        Reload,
        /// <summary>치료: 이를 악문다.</summary>
        Treat,
        /// <summary>찡그림: 방금 맞았다.</summary>
        Pain,
        /// <summary>쓰러짐: 눈을 감는다.</summary>
        Down,
        /// <summary>잠: 은신처의 밤에 고이 눈을 감는다.</summary>
        Sleep,
    }

    /// <summary>눈 그림 가운데 어느 것을 쓸지.</summary>
    public enum EyeArt { Open, Closed, Wince, Happy }

    /// <summary>표정을 고를 때 보는 지금 상황.</summary>
    public struct MoodCue
    {
        public bool Down, Hit, Treating, Reloading, Aiming, Joyful, Smiling, Weary, Asleep;
    }

    /// <summary>표정 하나의 모양. 저장된 얼굴에 더하는 값만 담는다 (기본값은 아무것도 바꾸지 않는다).</summary>
    public sealed class MoodLook
    {
        public EyeArt Eyes = EyeArt.Open;
        /// <summary>뜬 눈의 세로 비율 (1 은 그대로, 작을수록 가늘게 뜬다).</summary>
        public float Open = 1f;
        /// <summary>눈썹 기울기에 더하는 각도 (+ 는 안쪽이 내려가 매섭고, - 는 안쪽이 올라가 괴롭다).</summary>
        public float BrowTilt;
        /// <summary>눈썹 높이에 더하는 값 (미터).</summary>
        public float BrowLift;
        /// <summary>입 그림 이름. null 이면 저장된 기본 표정의 입.</summary>
        public string Mouth;
        /// <summary>눈 감기 변형만 있는 완성형 외형이 눈을 감는 정도 (0~1).</summary>
        public float LidOnly;
        /// <summary>이 표정을 짓는 동안에도 눈을 깜빡인다.</summary>
        public bool Blinks = true;
    }

    /// <summary>
    /// 상황에 따라 잠깐 덮어쓰는 표정의 규칙. 저장된 기본 표정(BodyRegions.Expression)은 읽지도 바꾸지도 않는다.
    /// 앞선 것이 이긴다: 쓰러짐, 맞음, 치료, 재장전, 조준·사격, 잠, 선물, 대화, 힘겨움, 기본 표정.
    /// </summary>
    public static class Expressions
    {
        /// <summary>이보다 줄면 힘겨워하고, 이보다 차야 풀린다 (경계에서 표정이 떨리지 않게 둘로 나눈다).</summary>
        public const float WearyBelow = 0.4f, WearyUntil = 0.48f;

        /// <summary>눈 깜빡임 사이의 시간(초)과 감고 있는 시간(초).</summary>
        public const float BlinkMin = 2.2f, BlinkMax = 5.5f, BlinkTime = 0.11f, WearyBlinkTime = 0.22f;

        static readonly MoodLook[] s_Looks = Build();

        static MoodLook[] Build()
        {
            var a = new MoodLook[Enum.GetValues(typeof(Mood)).Length];
            a[(int)Mood.None] = new MoodLook();
            a[(int)Mood.Weary] = new MoodLook { Open = 0.72f, BrowTilt = -14f, BrowLift = 0.002f, Mouth = "face_pant", LidOnly = 0.35f };
            a[(int)Mood.Smile] = new MoodLook { BrowLift = 0.004f, Mouth = "expr_smile" };
            a[(int)Mood.Joy] = new MoodLook { Eyes = EyeArt.Happy, BrowLift = 0.007f, Mouth = "expr_smile", Blinks = false };
            a[(int)Mood.Focus] = new MoodLook { Open = 0.8f, BrowTilt = 15f, BrowLift = -0.005f, Mouth = "expr_pout", LidOnly = 0.22f, Blinks = false };
            a[(int)Mood.Reload] = new MoodLook { Open = 0.66f, BrowTilt = 6f, BrowLift = -0.002f, Mouth = "expr_neutral", LidOnly = 0.35f };
            a[(int)Mood.Treat] = new MoodLook { Open = 0.7f, BrowTilt = -10f, Mouth = "face_grit", LidOnly = 0.35f };
            a[(int)Mood.Pain] = new MoodLook { Eyes = EyeArt.Wince, BrowTilt = 18f, BrowLift = -0.006f, Mouth = "face_grit", LidOnly = 0.9f, Blinks = false };
            a[(int)Mood.Down] = new MoodLook { Eyes = EyeArt.Closed, BrowTilt = -6f, Mouth = "face_slack", LidOnly = 1f, Blinks = false };
            a[(int)Mood.Sleep] = new MoodLook { Eyes = EyeArt.Closed, LidOnly = 1f, Blinks = false };
            return a;
        }

        public static MoodLook Look(Mood m) => s_Looks[(int)m];

        public static Mood Pick(in MoodCue c)
        {
            if (c.Down) return Mood.Down;
            if (c.Hit) return Mood.Pain;
            if (c.Treating) return Mood.Treat;
            if (c.Reloading) return Mood.Reload;
            if (c.Aiming) return Mood.Focus;
            if (c.Asleep) return Mood.Sleep;
            if (c.Joyful) return Mood.Joy;
            if (c.Smiling) return Mood.Smile;
            if (c.Weary) return Mood.Weary;
            return Mood.None;
        }

        /// <summary>맞았을 때 찡그리는 시간(초). 세게 맞을수록 길다 (strength 는 0~1).</summary>
        public static float PainTime(float strength) => 0.35f + 0.35f * Math.Max(0f, Math.Min(1f, strength));

        /// <summary>힘겨운지: 피를 흘리거나, 온몸·머리·가슴 가운데 하나라도 체력이 낮다. was 는 지금까지 힘겨웠는지.</summary>
        public static bool IsWeary(HealthModel h, bool was)
        {
            if (h == null || h.IsDead) return false;
            if (h.IsBleeding) return true;
            float worst = h.Total / h.TotalMax;
            foreach (var p in h.Parts)
                if (p.IsVital) worst = Math.Min(worst, p.Current / p.Max);
            return worst < (was ? WearyUntil : WearyBelow);
        }
    }
}
