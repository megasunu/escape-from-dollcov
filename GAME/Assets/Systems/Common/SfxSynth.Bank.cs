using System;
using System.Collections.Generic;

namespace Dollcov.Game
{
    /// <summary>효과음 목록: 총소리·재장전·탄피·맞은 자리·폭발·발소리·화면 소리.</summary>
    public static partial class SfxSynth
    {
        /// <summary>총 종류 이름 (DollVisual.GunKind 순서와 같다).</summary>
        public static readonly string[] GunNames = { "pistol", "mpistol", "smg", "carbine", "rifle", "dmr", "bolt", "shotgun", "lmg" };
        /// <summary>발소리 바닥 이름.</summary>
        public static readonly string[] StepNames = { "grass", "asphalt", "concrete", "dirt", "wood", "snow", "metal", "water" };
        /// <summary>맞은 자리 재질 이름.</summary>
        public static readonly string[] HitNames = { "concrete", "metal", "wood", "dirt", "doll", "armor" };
        public const int GunNearVariants = 3, StepVariants = 4, HitVariants = 2;

        /// <summary>소리 이름과 만드는 방법. 이름만 먼저 알고, 실제 합성은 필요할 때(또는 틈틈이) 한다.</summary>
        public struct Recipe
        {
            public string Name;
            public Func<Wave> Make;
            public Recipe(string name, Func<Wave> make) { Name = name; Make = make; }
        }

        /// <summary>시작할 때 만드는 효과음 전부 (화면 소리가 앞에 온다). 환경음은 지도에 들어갈 때 따로 만든다.</summary>
        public static List<Recipe> Recipes()
        {
            var o = new List<Recipe>(280);
            // 뒤 소리와 울림은 바로 앞에 만든 원래 소리에서 뽑는다 (차례대로 만들면 원래 소리를 두 번 합성하지 않는다)
            Wave held = null;
            Wave From(string n, Func<Wave> f) => held != null && held.Name == n ? held : held = f();
            void A(string n, Func<Wave> f) => o.Add(new Recipe(n, () => held = f()));
            // 자주 들리고 방향이 중요한 소리: 뒤 소리도 만든다. room 초가 있으면 건물 안 울림도 만든다
            void S(string n, Func<Wave> f, float room = 0f, float use = 0.3f, bool back = true)
            {
                A(n, f);
                if (back) o.Add(new Recipe(n + ".back", () => BackOf(From(n, f), 1500f, 0.2f, 0.4f)));
                if (room > 0f) o.Add(new Recipe(n + ".room", () => RoomOf(From(n, f), use, room)));
            }
            A("ui.hover", UiHover); A("ui.press", UiPress); A("ui.tab", UiTab); A("ui.pick", UiPick); A("ui.drop", UiDrop);
            A("ui.equip", UiEquip); A("ui.buy", UiBuy); A("ui.sell", UiSell); A("ui.deploy", UiDeploy); A("ui.extract", UiExtract);
            A("ui.fail", UiFail); A("ui.beep", UiBeep); A("ui.error", UiError); A("ui.heal", UiHeal); A("ui.loot", UiLoot);
            for (int s = 0; s < StepNames.Length; s++)
                for (int v = 0; v < StepVariants; v++) { int ss = s, vv = v; S("step." + StepNames[s] + "." + v, () => Step(ss, vv), v == 0 && (s == 2 || s == 4) ? 0.4f : 0f); }
            for (int k = 0; k < GunNames.Length; k++)
            {
                int kk = k;
                for (int v = 0; v < GunNearVariants; v++) { int vv = v; S("gun." + GunNames[k] + ".near." + v, () => GunNear(kk, vv), v == 0 ? 0.55f : 0f); }
                S("gun." + GunNames[k] + ".sup", () => GunSuppressed(kk), k == 4 ? 0.45f : 0f);
                string fn = "gun." + GunNames[k] + ".far";
                Func<Wave> far = () => GunFar(kk);
                A(fn, far);
                // 먼 소리는 본디 낮아서 더 낮은 데부터 깎아야 앞뒤가 다르게 들린다
                o.Add(new Recipe(fn + ".back", () => BackOf(From(fn, far), 380f, 0.25f, 0f)));
            }
            S("gun.boltcycle", BoltCycle, 0.35f, 0.45f); S("gun.pump", Pump, 0.35f, 0.45f);
            S("rl.magout.s", () => MagOut(true), 0.35f, 0.45f); S("rl.magout.l", () => MagOut(false), 0.35f, 0.45f);
            S("rl.magin.s", () => MagIn(true), 0.35f, 0.45f); S("rl.magin.l", () => MagIn(false), 0.35f, 0.45f);
            S("rl.slide", Slide, 0.35f, 0.45f); S("rl.charge", Charge, 0.35f, 0.45f); S("rl.boltopen", BoltOpen); S("rl.boltclose", BoltClose);
            S("rl.shell", ShellIn); A("rl.lidopen", LidOpen); A("rl.lidclose", LidClose); A("rl.dry", DryFire); A("rl.switch", Switch);
            A("casing.brass.0", () => Casing(false, false, 0)); A("casing.brass.1", () => Casing(false, false, 1));
            A("casing.brass.soft", () => Casing(false, true, 0));
            A("casing.shell.0", () => Casing(true, false, 0)); A("casing.shell.soft", () => Casing(true, true, 0));
            for (int m = 0; m < HitNames.Length; m++)
                for (int v = 0; v < HitVariants; v++) { int mm = m, vv = v; S("hit." + HitNames[m] + "." + v, () => Impact(mm, vv), v == 0 && (m == 0 || m == 2) ? 0.4f : 0f, 0.3f, false); }
            for (int v = 0; v < 3; v++) { int vv = v; A("hit.ricochet." + v, () => Ricochet(vv)); }
            for (int v = 0; v < 2; v++) { int vv = v; S("hit.flyby." + v, () => Flyby(vv)); }
            S("boom.near", ExplosionNear, 0.9f, 0.5f); A("boom.far", ExplosionFar); S("boom.flash", FlashBang, 0.8f, 0.4f); A("boom.crash", Crash);
            S("act.swish", Swish); A("act.throw", Throw); A("act.breath", Breath); S("act.death", Death, 0.4f, 0.55f); A("act.bombbeep", BombBeep);
            return o;
        }

        // ── 총소리 ────────────────────────────

        struct GunSpec
        {
            public float Crack, CrackHp, Sonic, Body, Lp0, Lp1, BodyDec, Thump, Th0, Th1, ThDec, Mech, MechHz, Tail, TailDec, TailLp, Slap, SlapDelay, Len, Loud, Drive, Res;
            public bool Auto;
        }

        static GunSpec G(float crack, float crackHp, float sonic, float body, float lp0, float lp1, float bodyDec,
            float thump, float th0, float th1, float thDec, float mech, float mechHz, bool auto,
            float tail, float tailDec, float tailLp, float slap, float slapDelay, float len, float loud, float drive, float res)
            => new GunSpec
            {
                Crack = crack, CrackHp = crackHp, Sonic = sonic, Body = body, Lp0 = lp0, Lp1 = lp1, BodyDec = bodyDec,
                Thump = thump, Th0 = th0, Th1 = th1, ThDec = thDec, Mech = mech, MechHz = mechHz, Auto = auto,
                Tail = tail, TailDec = tailDec, TailLp = tailLp, Slap = slap, SlapDelay = slapDelay, Len = len, Loud = loud, Drive = drive, Res = res,
            };

        // 권총은 짧고 높게, 소총은 날카로운 충격파와 굵은 몸통, 저격총·산탄총은 크고 긴 꼬리.
        static readonly GunSpec[] s_Gun =
        {
            //  시작음          초음속  몸통                       쿵                    기계음            꼬리                메아리       길이  크기  눌림  울림
            G(0.75f, 2600f, 0f,    1.0f, 5200f, 950f, 0.016f,  0.55f, 190f, 75f, 0.028f,  0.18f, 3400f, false, 0.20f, 0.11f, 1900f, 0.24f, 0.072f, 0.55f, 0.80f, 1.8f, 1150f), // 권총
            G(0.70f, 3000f, 0f,    0.9f, 6000f, 1150f, 0.012f, 0.40f, 220f, 95f, 0.020f,  0.24f, 3800f, true,  0.16f, 0.085f, 2100f, 0.20f, 0.068f, 0.45f, 0.72f, 1.6f, 1400f), // 기관권총
            G(0.65f, 2800f, 0f,    1.0f, 5600f, 1000f, 0.015f, 0.50f, 175f, 72f, 0.025f,  0.26f, 3000f, true,  0.19f, 0.10f, 1750f, 0.22f, 0.078f, 0.50f, 0.76f, 1.7f, 1050f), // 기관단총
            G(0.90f, 3000f, 0.55f, 1.0f, 6200f, 900f, 0.021f,  0.62f, 145f, 56f, 0.038f,  0.20f, 2800f, true,  0.30f, 0.16f, 1600f, 0.30f, 0.088f, 0.75f, 0.86f, 2.0f, 850f),  // 카빈
            G(1.00f, 3200f, 0.70f, 1.0f, 6600f, 820f, 0.025f,  0.75f, 125f, 48f, 0.048f,  0.18f, 2600f, true,  0.35f, 0.21f, 1500f, 0.33f, 0.098f, 0.90f, 0.90f, 2.2f, 760f),  // 돌격소총
            G(1.00f, 3300f, 0.85f, 1.1f, 7000f, 720f, 0.031f,  0.85f, 108f, 43f, 0.058f,  0.14f, 2400f, false, 0.40f, 0.27f, 1400f, 0.38f, 0.110f, 1.10f, 0.94f, 2.4f, 680f),  // 지정사수소총
            G(1.00f, 3500f, 1.00f, 1.2f, 7200f, 620f, 0.038f,  1.00f, 96f, 38f, 0.070f,   0.0f,  0f,    false, 0.46f, 0.34f, 1300f, 0.42f, 0.120f, 1.35f, 0.98f, 2.6f, 600f),  // 볼트액션
            G(0.55f, 2000f, 0f,    1.3f, 4600f, 480f, 0.044f,  1.10f, 88f, 34f, 0.080f,   0.0f,  0f,    false, 0.46f, 0.30f, 1200f, 0.40f, 0.110f, 1.20f, 0.98f, 2.8f, 420f),  // 산탄총
            G(0.95f, 3000f, 0.70f, 1.1f, 6200f, 760f, 0.029f,  0.85f, 112f, 45f, 0.054f,  0.26f, 2200f, true,  0.38f, 0.24f, 1400f, 0.35f, 0.100f, 0.95f, 0.93f, 2.4f, 640f),  // 경기관총
        };

        /// <summary>가까운 총소리: 날카로운 시작음(충격파·불꽃 터짐) + 몸통(굵은 쿵) + 기계음 + 꼬리와 짧은 메아리.</summary>
        static Wave GunNear(int kind, int variant)
        {
            var s = s_Gun[kind];
            var r = new Rng(1000 + kind * 37 + variant * 11);
            float v = r.R(0.9f, 1.1f), w = r.R(0.9f, 1.1f);
            var b = new Buf(s.Len, Rate);
            // 1. 시작음
            if (s.Sonic > 0f) NWave(b, 0.0003f, s.Sonic * 0.9f, 0.00042f * w);
            Noise(b, r, 0f, 0.014f, s.Crack * 1.4f, 0.00004f, 0.0017f * v, 1, s.CrackHp * w, s.CrackHp * 0.6f, 0.006f, 0.7f);
            // 2. 몸통: 밝게 터졌다가 빠르게 어두워지는 잡음 + 미끄러져 내려가는 낮은 쿵 + 총몸 울림
            Noise(b, r, 0.0003f, s.BodyDec * 9f, s.Body, 0.0004f, s.BodyDec * v, 0, s.Lp0 * w, s.Lp1 * v, s.BodyDec * 1.6f, 0.8f);
            Tone(b, 0.0004f, s.ThDec * 7f, s.Thump, s.Th0 * w, s.Th1, s.ThDec * 1.3f, 0.0012f, s.ThDec * v, 0f, 0f, 0.3f);
            Noise(b, r, 0.0008f, s.BodyDec * 8f, s.Body * 0.28f, 0.001f, s.BodyDec * 1.5f, 2, s.Res * v, s.Res * 0.8f, 0.05f, 1.5f);
            // 3. 기계음: 노리쇠가 뒤로 갔다 돌아오는 쇳소리
            if (s.Mech > 0f)
            {
                Ring(b, 0.003f, s.Mech, s.MechHz * w, 0.010f);
                if (s.Auto) Ring(b, r.R(0.038f, 0.052f), s.Mech * 0.55f, s.MechHz * 0.78f * v, 0.009f);
            }
            // 4. 꼬리: 공기에 퍼지며 점점 어두워지는 울림
            Noise(b, r, 0.004f, s.Len, s.Tail * 0.42f, 0.014f, s.TailDec * v, 0, s.TailLp * 1.7f, s.TailLp * 0.35f, s.TailDec * 1.2f, 0.7f);
            // 5. 가까운 벽·땅에서 되돌아오는 짧은 메아리
            var dry = b.Copy();
            Echo(b, dry, s.SlapDelay * r.R(0.85f, 1.15f), s.Slap, 2400f);
            Echo(b, dry, s.SlapDelay * r.R(1.8f, 2.4f), s.Slap * 0.42f, 1300f);
            Saturate(b, 1f + (s.Drive - 1f) * 0.5f);
            return Finish(b, "gun." + GunNames[kind] + ".near." + variant, s.Loud);
        }

        /// <summary>소음기를 단 총: 시작음이 거의 없고 '퍽' 하는 짧은 바람 소리와 기계음이 두드러진다.</summary>
        static Wave GunSuppressed(int kind)
        {
            var s = s_Gun[kind];
            var r = new Rng(2000 + kind * 13);
            var b = new Buf(0.42f, Rate);
            // 초음속 탄은 소음기를 달아도 날아가는 탄이 '딱' 하는 소리를 낸다
            if (s.Sonic > 0f)
            {
                NWave(b, 0.0004f, s.Sonic * 0.5f, 0.0004f);
                Noise(b, r, 0f, 0.008f, 0.25f, 0.00005f, 0.0012f, 1, 3500f, 3000f, 0f);
            }
            Noise(b, r, 0.0005f, 0.09f, 0.9f, 0.0015f, 0.011f, 0, 2600f, 650f, 0.012f, 0.8f);
            Noise(b, r, 0.0008f, 0.08f, 0.45f, 0.0015f, 0.018f, 2, 520f, 380f, 0.03f, 1.0f);
            Tone(b, 0.001f, 0.12f, 0.3f, s.Th0 * 0.9f, s.Th1, s.ThDec, 0.002f, s.ThDec * 0.6f);
            float mech = Math.Max(0.38f, s.Mech * 1.7f);
            Ring(b, 0.004f, mech, (s.MechHz > 0f ? s.MechHz : 2600f), 0.011f);
            if (s.Auto) Ring(b, r.R(0.04f, 0.05f), mech * 0.6f, s.MechHz * 0.78f, 0.009f);
            Noise(b, r, 0.005f, 0.4f, 0.14f, 0.01f, 0.07f, 0, 1200f, 500f, 0.08f);
            var dry = b.Copy();
            Echo(b, dry, 0.07f, 0.14f, 1800f);
            Saturate(b, 1.3f);
            return Finish(b, "gun." + GunNames[kind] + ".sup", s.Loud * 0.55f);
        }

        /// <summary>먼 총소리: 높은 소리가 사라진 둔한 쿵과 길게 끄는 울림, 건물·숲에 부딪혀 돌아오는 메아리.</summary>
        static Wave GunFar(int kind)
        {
            var s = s_Gun[kind];
            var r = new Rng(3000 + kind * 17);
            float heavy = (s.Loud - 0.7f) / 0.3f;
            var b = new Buf(1.6f + heavy * 0.8f, SlowRate);
            if (s.Sonic > 0f) Noise(b, r, 0f, 0.01f, 0.12f * s.Sonic, 0.0002f, 0.0015f, 1, 2600f, 2000f, 0f);
            Noise(b, r, 0.012f, 0.4f, 1f, 0.003f, s.BodyDec * 3.2f, 0, 1100f, 320f, s.BodyDec * 4f, 0.8f);
            Tone(b, 0.012f, 0.5f, s.Thump * 1.1f, s.Th1 * 1.25f, s.Th1 * 0.85f, 0.08f, 0.004f, s.ThDec * 2f);
            Noise(b, r, 0.03f, b.N / (float)b.Rate, s.Tail * 0.5f + 0.08f, 0.05f, s.TailDec * 1.6f + 0.1f, 0, 520f, 220f, 0.4f);
            var dry = b.Copy();
            Echo(b, dry, r.R(0.17f, 0.24f), 0.5f, 800f);
            Echo(b, dry, r.R(0.38f, 0.5f), 0.32f, 600f);
            Echo(b, dry, r.R(0.72f, 0.95f), 0.18f, 450f);
            Saturate(b, 1.3f);
            return Finish(b, "gun." + GunNames[kind] + ".far", 0.75f + 0.2f * heavy);
        }

        /// <summary>볼트액션 노리쇠 당기고 밀기 (쏜 뒤에 들린다).</summary>
        static Wave BoltCycle()
        {
            var r = new Rng(41);
            var b = new Buf(0.55f, Rate);
            Click(b, r, 0f, 0.6f);
            Ring(b, 0f, 0.35f, 2100f, 0.012f);
            Noise(b, r, 0.03f, 0.1f, 0.3f, 0.03f, 0.03f, 2, 2600f, 1800f, 0.05f, 1.2f);
            Click(b, r, 0.13f, 0.8f);
            Ring(b, 0.13f, 0.5f, 1700f, 0.015f);
            Noise(b, r, 0.22f, 0.1f, 0.3f, 0.03f, 0.03f, 2, 1900f, 2700f, 0.05f, 1.2f);
            Click(b, r, 0.31f, 0.9f);
            Ring(b, 0.31f, 0.6f, 1500f, 0.02f);
            Tone(b, 0.31f, 0.05f, 0.3f, 220f, 160f, 0.02f, 0.001f, 0.015f);
            Click(b, r, 0.37f, 0.5f);
            return Finish(b, "gun.boltcycle", 0.7f);
        }

        /// <summary>펌프 산탄총 앞손잡이 당기고 밀기 ('철컥철컥').</summary>
        static Wave Pump()
        {
            var r = new Rng(43);
            var b = new Buf(0.42f, Rate);
            Noise(b, r, 0f, 0.07f, 0.35f, 0.02f, 0.03f, 2, 1500f, 2200f, 0.04f, 1f);
            Click(b, r, 0.07f, 0.9f, 0.002f, 1500f);
            Ring(b, 0.07f, 0.6f, 1150f, 0.02f);
            Tone(b, 0.07f, 0.06f, 0.4f, 190f, 140f, 0.02f, 0.001f, 0.02f);
            Noise(b, r, 0.12f, 0.06f, 0.3f, 0.02f, 0.025f, 2, 2200f, 1500f, 0.04f, 1f);
            Click(b, r, 0.19f, 1f, 0.002f, 1500f);
            Ring(b, 0.19f, 0.7f, 1300f, 0.022f);
            Tone(b, 0.19f, 0.06f, 0.45f, 210f, 150f, 0.02f, 0.001f, 0.02f);
            return Finish(b, "gun.pump", 0.78f);
        }

        // ── 재장전 ────────────────────────────

        /// <summary>탄창 빼기: 멈춤쇠 딸깍 + 미끄러지는 소리.</summary>
        static Wave MagOut(bool small)
        {
            var r = new Rng(small ? 51 : 52);
            float p = small ? 1.35f : 1f;
            var b = new Buf(0.3f, Rate);
            Click(b, r, 0f, 0.6f);
            Ring(b, 0f, 0.35f, 2500f * p, 0.008f);
            Noise(b, r, 0.02f, 0.11f / p, 0.4f, 0.02f, 0.04f, 2, 1700f * p, 2600f * p, 0.06f, 1.1f);
            Click(b, r, 0.12f / p, 0.3f, 0.002f, 1800f);
            return Finish(b, small ? "rl.magout.s" : "rl.magout.l", 0.6f);
        }

        /// <summary>탄창 넣기: 밀어 넣는 소리 + 단단히 걸리는 딸깍.</summary>
        static Wave MagIn(bool small)
        {
            var r = new Rng(small ? 53 : 54);
            float p = small ? 1.3f : 1f;
            var b = new Buf(0.3f, Rate);
            Noise(b, r, 0f, 0.07f, 0.35f, 0.02f, 0.03f, 2, 2400f * p, 1600f * p, 0.05f, 1.1f);
            Click(b, r, 0.07f, 1f, 0.0018f, 2000f);
            Ring(b, 0.07f, 0.6f, 1600f * p, 0.014f);
            Tone(b, 0.07f, 0.05f, 0.4f, 230f * p, 170f * p, 0.02f, 0.001f, 0.015f);
            return Finish(b, small ? "rl.magin.s" : "rl.magin.l", 0.75f);
        }

        /// <summary>권총 슬라이드 당겼다 놓기.</summary>
        static Wave Slide()
        {
            var r = new Rng(55);
            var b = new Buf(0.25f, Rate);
            Click(b, r, 0f, 0.6f);
            Noise(b, r, 0.005f, 0.05f, 0.3f, 0.01f, 0.02f, 2, 2800f, 3400f, 0.03f, 1.2f);
            Click(b, r, 0.06f, 1f, 0.0016f, 2200f);
            Ring(b, 0.06f, 0.65f, 2100f, 0.016f);
            Tone(b, 0.06f, 0.04f, 0.3f, 280f, 200f, 0.015f, 0.001f, 0.012f);
            return Finish(b, "rl.slide", 0.75f);
        }

        /// <summary>소총 장전 손잡이 당겼다 놓기.</summary>
        static Wave Charge()
        {
            var r = new Rng(56);
            var b = new Buf(0.35f, Rate);
            Click(b, r, 0f, 0.5f);
            Noise(b, r, 0.005f, 0.08f, 0.32f, 0.02f, 0.03f, 2, 1900f, 2600f, 0.05f, 1.1f);
            Ring(b, 0.07f, 0.4f, 1800f, 0.012f);
            Click(b, r, 0.13f, 1f, 0.0018f, 1800f);
            Ring(b, 0.13f, 0.7f, 1500f, 0.02f);
            Tone(b, 0.13f, 0.05f, 0.4f, 210f, 150f, 0.02f, 0.001f, 0.015f);
            return Finish(b, "rl.charge", 0.78f);
        }

        static Wave BoltOpen()
        {
            var r = new Rng(57);
            var b = new Buf(0.25f, Rate);
            Click(b, r, 0f, 0.7f);
            Ring(b, 0f, 0.4f, 2000f, 0.01f);
            Noise(b, r, 0.04f, 0.1f, 0.3f, 0.03f, 0.03f, 2, 2500f, 1800f, 0.05f, 1.2f);
            Click(b, r, 0.13f, 0.5f);
            return Finish(b, "rl.boltopen", 0.62f);
        }

        static Wave BoltClose()
        {
            var r = new Rng(58);
            var b = new Buf(0.25f, Rate);
            Noise(b, r, 0f, 0.08f, 0.3f, 0.03f, 0.03f, 2, 1800f, 2600f, 0.05f, 1.2f);
            Click(b, r, 0.08f, 0.9f);
            Ring(b, 0.08f, 0.6f, 1600f, 0.016f);
            Click(b, r, 0.13f, 0.6f);
            Ring(b, 0.13f, 0.3f, 2200f, 0.01f);
            return Finish(b, "rl.boltclose", 0.72f);
        }

        /// <summary>산탄·볼트액션 탄 한 발 밀어 넣기.</summary>
        static Wave ShellIn()
        {
            var r = new Rng(59);
            var b = new Buf(0.14f, Rate);
            Noise(b, r, 0f, 0.04f, 0.3f, 0.01f, 0.015f, 2, 1300f, 900f, 0.03f, 1.3f);
            Click(b, r, 0.035f, 0.7f, 0.0015f, 1500f);
            Ring(b, 0.035f, 0.3f, 1250f, 0.01f);
            return Finish(b, "rl.shell", 0.6f);
        }

        /// <summary>경기관총 덮개 열기·닫기 (굵은 쇳소리 + 탄띠 짤랑).</summary>
        static Wave LidOpen()
        {
            var r = new Rng(60);
            var b = new Buf(0.4f, Rate);
            Click(b, r, 0f, 0.8f);
            Ring(b, 0f, 0.6f, 1050f, 0.03f);
            Ticks(b, r, 0.05f, 0.25f, 10, 0.25f, 2500f, 5500f, 0.003f, 0.08f);
            return Finish(b, "rl.lidopen", 0.7f);
        }

        static Wave LidClose()
        {
            var r = new Rng(61);
            var b = new Buf(0.35f, Rate);
            Click(b, r, 0f, 1f, 0.002f, 1500f);
            Ring(b, 0f, 0.8f, 900f, 0.035f);
            Tone(b, 0f, 0.08f, 0.5f, 170f, 120f, 0.03f, 0.001f, 0.025f);
            return Finish(b, "rl.lidclose", 0.8f);
        }

        /// <summary>빈 탄창에서 방아쇠: 공이만 '틱'.</summary>
        static Wave DryFire()
        {
            var r = new Rng(62);
            var b = new Buf(0.1f, Rate);
            Click(b, r, 0f, 0.8f, 0.001f, 3000f);
            Ring(b, 0f, 0.45f, 3100f, 0.006f);
            Click(b, r, 0.012f, 0.3f, 0.001f, 2000f);
            return Finish(b, "rl.dry", 0.6f);
        }

        /// <summary>무기 바꾸기: 천 스치는 소리 + 쇠 부딪힘.</summary>
        static Wave Switch()
        {
            var r = new Rng(63);
            var b = new Buf(0.32f, Rate);
            Noise(b, r, 0f, 0.15f, 0.35f, 0.04f, 0.05f, 2, 2600f, 1800f, 0.1f, 0.7f);
            Click(b, r, 0.14f, 0.6f);
            Ring(b, 0.14f, 0.4f, 1400f, 0.015f);
            Tone(b, 0.14f, 0.05f, 0.25f, 200f, 150f, 0.02f, 0.001f, 0.015f);
            return Finish(b, "rl.switch", 0.6f);
        }

        // ── 탄피 ──────────────────────────────

        static readonly float[] BrassR = { 1f, 1.58f, 2.33f, 3.11f };
        static readonly float[] BrassG = { 1f, 0.7f, 0.5f, 0.3f };

        /// <summary>떨어지는 탄피. 단단한 바닥은 '팅 팅 팅', 풀·흙은 둔한 '툭'. 산탄은 플라스틱 '톡'.</summary>
        static Wave Casing(bool shell, bool soft, int variant)
        {
            var r = new Rng(70 + (shell ? 10 : 0) + (soft ? 5 : 0) + variant);
            var b = new Buf(0.5f, Rate);
            float t = 0f, a = 1f;
            int bounces = soft ? 1 : r.I(3, 5);
            float gap = r.R(0.09f, 0.12f);
            for (int i = 0; i < bounces; i++)
            {
                if (soft)
                {
                    Noise(b, r, t, 0.03f, a, 0.0005f, 0.006f, 0, shell ? 900f : 1600f, 700f, 0.01f);
                    if (!shell) Ring(b, t, 0.12f, r.R(3800f, 4800f), 0.006f, BrassR, BrassG);
                }
                else if (shell)
                {
                    Noise(b, r, t, 0.03f, a * 0.8f, 0.0002f, 0.006f, 2, 1150f, 1000f, 0f, 2f);
                    Ring(b, t, a * 0.35f, r.R(2100f, 2400f), 0.01f, BrassR, BrassG);
                }
                else
                {
                    Click(b, r, t, a * 0.4f, 0.0008f, 4000f);
                    Ring(b, t, a, r.R(3900f, 5200f), r.R(0.025f, 0.04f), BrassR, BrassG);
                }
                t += gap;
                gap *= r.R(0.55f, 0.75f);
                a *= r.R(0.4f, 0.6f);
            }
            string n = "casing." + (shell ? "shell" : "brass") + (soft ? ".soft" : "." + variant);
            return Finish(b, n, soft ? 0.45f : 0.6f);
        }

        // ── 맞은 자리 ─────────────────────────

        /// <summary>총알이 맞은 자리. 0 콘크리트·벽돌, 1 쇠, 2 나무, 3 흙·풀, 4 인형(솜), 5 방어구.</summary>
        static Wave Impact(int mat, int variant)
        {
            var r = new Rng(100 + mat * 7 + variant);
            float v = r.R(0.9f, 1.1f);
            Buf b;
            float peak = 0.8f;
            switch (mat)
            {
                case 0:
                    b = new Buf(0.26f, Rate);
                    Click(b, r, 0f, 0.9f, 0.0012f, 2500f);
                    Noise(b, r, 0f, 0.1f, 0.8f, 0.0002f, 0.016f * v, 2, 1900f * v, 1400f, 0.03f, 1.1f);
                    Noise(b, r, 0f, 0.1f, 0.45f, 0.0005f, 0.025f, 0, 850f, 400f, 0.03f);
                    Ticks(b, r, 0.01f, 0.18f, 14, 0.28f, 2200f, 6500f, 0.0018f, 0.05f);
                    break;
                case 1:
                    b = new Buf(0.5f, Rate);
                    Click(b, r, 0f, 0.7f, 0.001f, 3000f);
                    Ring(b, 0f, 0.8f, r.R(1100f, 1700f), 0.11f * v);
                    Noise(b, r, 0f, 0.05f, 0.3f, 0.0002f, 0.008f, 1, 3000f, 3000f, 0f);
                    break;
                case 2:
                    b = new Buf(0.22f, Rate);
                    Click(b, r, 0f, 0.5f, 0.0012f, 1600f);
                    Ring(b, 0f, 0.7f, r.R(380f, 470f), 0.03f, new[] { 1f, 2.7f, 4.1f }, new[] { 1f, 0.5f, 0.3f });
                    Noise(b, r, 0f, 0.08f, 0.5f, 0.0003f, 0.018f, 2, 950f * v, 800f, 0.03f, 1.4f);
                    Ticks(b, r, 0.005f, 0.08f, 7, 0.2f, 1500f, 4000f, 0.002f, 0.03f);
                    break;
                case 3:
                    b = new Buf(0.38f, Rate);
                    Noise(b, r, 0f, 0.15f, 0.9f, 0.0006f, 0.028f * v, 0, 800f, 350f, 0.03f);
                    Tone(b, 0f, 0.1f, 0.4f, 130f, 70f, 0.03f, 0.001f, 0.03f);
                    Ticks(b, r, 0.02f, 0.3f, 20, 0.16f, 800f, 2600f, 0.003f, 0.08f);
                    peak = 0.7f;
                    break;
                case 4:
                    b = new Buf(0.22f, Rate);
                    Noise(b, r, 0f, 0.1f, 1f, 0.0006f, 0.017f * v, 0, 1300f, 600f, 0.02f);
                    Tone(b, 0f, 0.1f, 0.65f, 185f * v, 90f, 0.03f, 0.001f, 0.026f);
                    Noise(b, r, 0.002f, 0.1f, 0.22f, 0.003f, 0.03f, 2, 3200f, 2600f, 0.05f, 0.8f);
                    peak = 0.85f;
                    break;
                default:
                    b = new Buf(0.38f, Rate);
                    Click(b, r, 0f, 0.6f, 0.0012f, 2500f);
                    Ring(b, 0f, 0.7f, r.R(480f, 560f), 0.07f, new[] { 1f, 1.9f, 3.1f, 4.6f }, new[] { 1f, 0.7f, 0.45f, 0.25f });
                    Noise(b, r, 0f, 0.08f, 0.6f, 0.0004f, 0.02f, 0, 1500f, 700f, 0.03f);
                    Tone(b, 0f, 0.1f, 0.45f, 150f, 100f, 0.03f, 0.001f, 0.03f);
                    peak = 0.85f;
                    break;
            }
            return Finish(b, "hit." + HitNames[mat] + "." + variant, peak);
        }

        /// <summary>도탄: '피융' 하고 높이가 떨어지며 떨리는 소리.</summary>
        static Wave Ricochet(int variant)
        {
            var r = new Rng(130 + variant);
            var b = new Buf(0.45f, Rate);
            Click(b, r, 0f, 0.7f, 0.001f, 3000f);
            float f0 = r.R(2600f, 3800f);
            Tone(b, 0.004f, 0.42f, 0.5f, f0, f0 * r.R(0.45f, 0.6f), 0.18f, 0.008f, 0.12f, 0.025f, r.R(35f, 60f));
            Noise(b, r, 0.004f, 0.3f, 0.15f, 0.01f, 0.06f, 2, f0, f0 * 0.5f, 0.15f, 4f);
            return Finish(b, "hit.ricochet." + variant, 0.55f);
        }

        /// <summary>가까이 스쳐 가는 탄: '딱' + 바람 가르는 소리.</summary>
        static Wave Flyby(int variant)
        {
            var r = new Rng(140 + variant);
            var b = new Buf(0.3f, Rate);
            NWave(b, 0.001f, 0.9f, 0.0004f);
            Noise(b, r, 0f, 0.006f, 0.4f, 0.00005f, 0.001f, 1, 4000f, 4000f, 0f);
            Noise(b, r, 0f, 0.25f, 0.5f, 0.015f, 0.05f, 2, 3000f, 700f, 0.06f, 1.5f);
            return Finish(b, "hit.flyby." + variant, 0.8f);
        }

        // ── 폭발 ──────────────────────────────

        static Wave ExplosionNear()
        {
            var r = new Rng(150);
            var b = new Buf(2.8f, Rate);
            Noise(b, r, 0f, 0.02f, 1f, 0.0001f, 0.003f, 1, 1800f, 1200f, 0.01f);
            Noise(b, r, 0.001f, 1.2f, 1.4f, 0.002f, 0.22f, 0, 5000f, 160f, 0.18f, 0.9f);
            Tone(b, 0.001f, 1.2f, 1.3f, 75f, 28f, 0.25f, 0.004f, 0.4f, 0f, 0f, 0.35f);
            // 흩어져 떨어지는 파편과 흙
            Ticks(b, r, 0.15f, 1.7f, 70, 0.22f, 1800f, 6000f, 0.0025f, 0.5f);
            for (int i = 0; i < 6; i++) Noise(b, r, r.R(0.35f, 1.4f), 0.08f, r.R(0.15f, 0.3f), 0.002f, 0.02f, 0, 500f, 300f, 0.03f);
            // 길게 끄는 우르르
            Noise(b, r, 0.03f, 2.8f, 0.6f, 0.08f, 0.8f, 0, 320f, 140f, 1f);
            var dry = b.Copy();
            Echo(b, dry, 0.14f, 0.35f, 900f);
            Echo(b, dry, 0.33f, 0.22f, 600f);
            Saturate(b, 3f);
            return Finish(b, "boom.near", 0.97f);
        }

        static Wave ExplosionFar()
        {
            var r = new Rng(151);
            var b = new Buf(3.4f, SlowRate);
            Noise(b, r, 0.01f, 1.2f, 1.2f, 0.008f, 0.3f, 0, 600f, 140f, 0.3f);
            Tone(b, 0.01f, 1.5f, 1.2f, 55f, 26f, 0.3f, 0.01f, 0.55f);
            Noise(b, r, 0.05f, 3.4f, 0.7f, 0.15f, 0.9f, 0, 260f, 120f, 1.2f);
            var dry = b.Copy();
            Echo(b, dry, 0.26f, 0.5f, 400f);
            Echo(b, dry, 0.62f, 0.32f, 300f);
            Echo(b, dry, 1.1f, 0.18f, 250f);
            Saturate(b, 2f);
            return Finish(b, "boom.far", 0.95f);
        }

        static Wave FlashBang()
        {
            var r = new Rng(152);
            var b = new Buf(1.4f, Rate);
            NWave(b, 0f, 0.9f, 0.0006f);
            Noise(b, r, 0f, 0.03f, 1f, 0.0001f, 0.004f, 1, 2500f, 1500f, 0.01f);
            Noise(b, r, 0.001f, 0.5f, 1.2f, 0.001f, 0.06f, 0, 7000f, 900f, 0.05f);
            Tone(b, 0.001f, 0.4f, 0.8f, 120f, 45f, 0.08f, 0.002f, 0.1f);
            Noise(b, r, 0.02f, 1.4f, 0.4f, 0.03f, 0.35f, 0, 900f, 300f, 0.5f);
            var dry = b.Copy();
            Echo(b, dry, 0.12f, 0.35f, 1500f);
            Echo(b, dry, 0.3f, 0.2f, 900f);
            Saturate(b, 2.5f);
            return Finish(b, "boom.flash", 0.95f);
        }

        /// <summary>보급 상자가 땅에 떨어지는 소리 (쿵 + 나무 삐걱 + 쇠 짤랑).</summary>
        static Wave Crash()
        {
            var r = new Rng(153);
            var b = new Buf(1f, Rate);
            Noise(b, r, 0f, 0.3f, 1f, 0.002f, 0.06f, 0, 900f, 200f, 0.08f);
            Tone(b, 0f, 0.4f, 0.9f, 80f, 40f, 0.1f, 0.003f, 0.12f);
            Ring(b, 0.01f, 0.35f, 420f, 0.05f, new[] { 1f, 2.7f, 4.1f }, new[] { 1f, 0.5f, 0.3f });
            Ring(b, 0.04f, 0.25f, 1300f, 0.1f);
            Ticks(b, r, 0.05f, 0.6f, 25, 0.15f, 800f, 3000f, 0.003f, 0.2f);
            Saturate(b, 2f);
            return Finish(b, "boom.crash", 0.9f);
        }

        // ── 발소리 ────────────────────────────

        /// <summary>발소리 한 걸음: 뒤꿈치와 앞꿈치 두 번 닿는 소리. 바닥: 0 풀, 1 아스팔트, 2 콘크리트, 3 흙, 4 나무 바닥, 5 눈, 6 쇠, 7 얕은 물.</summary>
        static Wave Step(int surf, int variant)
        {
            var r = new Rng(200 + surf * 11 + variant);
            var b = new Buf(0.3f, Rate);
            float toe = r.R(0.035f, 0.065f), v = r.R(0.9f, 1.1f);
            for (int h = 0; h < 2; h++)
            {
                float t = h == 0 ? 0f : toe, g = h == 0 ? 1f : r.R(0.45f, 0.65f);
                switch (surf)
                {
                    case 0: // 풀: 낮은 '툭' 위에 사각거림
                        Noise(b, r, t, 0.08f, 0.45f * g, 0.002f, 0.022f, 0, 320f, 200f, 0.03f);
                        Ticks(b, r, t, 0.13f, 16, 0.12f * g, 3000f, 7500f, 0.0018f, 0.05f);
                        Noise(b, r, t, 0.12f, 0.22f * g, 0.012f, 0.035f, 1, 3600f * v, 3000f, 0.05f);
                        break;
                    case 1: // 아스팔트: 단단하고 거친 '척'
                        Noise(b, r, t, 0.06f, 0.7f * g, 0.0005f, 0.011f * v, 2, 1150f * v, 800f, 0.02f, 0.9f);
                        Noise(b, r, t, 0.06f, 0.45f * g, 0.0008f, 0.018f, 0, 380f, 220f, 0.02f);
                        Ticks(b, r, t, 0.07f, 6, 0.18f * g, 2200f, 5500f, 0.0014f, 0.03f);
                        if (h == 1) Noise(b, r, t, 0.08f, 0.16f, 0.012f, 0.025f, 2, 2500f, 2000f, 0.04f, 0.7f);
                        break;
                    case 2: // 콘크리트: 맑고 단단한 '탁' + 짧은 울림
                        Click(b, r, t, 0.45f * g, 0.0012f, 2000f);
                        Noise(b, r, t, 0.05f, 0.75f * g, 0.0003f, 0.010f * v, 2, 1300f * v, 1000f, 0.02f, 1.1f);
                        Noise(b, r, t, 0.06f, 0.45f * g, 0.0006f, 0.016f, 0, 420f, 250f, 0.02f);
                        break;
                    case 3: // 흙: 부드러운 '툭' + 자갈 부서지는 소리
                        Noise(b, r, t, 0.08f, 0.6f * g, 0.0015f, 0.022f, 0, 380f, 220f, 0.03f);
                        Ticks(b, r, t, 0.09f, 18, 0.24f * g, 1000f, 3200f, 0.0024f, 0.035f);
                        break;
                    case 5: // 눈: 눌리며 뽀드득 부서지는 소리
                        Noise(b, r, t, 0.1f, 0.4f * g, 0.004f, 0.03f, 0, 420f, 240f, 0.04f);
                        Ticks(b, r, t, 0.15f, 34, 0.2f * g, 1500f, 4600f, 0.003f, 0.07f);
                        Noise(b, r, t + 0.01f, 0.14f, 0.3f * g, 0.02f, 0.045f, 2, 2300f * v, 1700f, 0.06f, 1.4f);
                        break;
                    case 6: // 쇠: 짧게 떠는 '텅'
                        Click(b, r, t, 0.3f * g, 0.0012f, 2200f);
                        Ring(b, t, 0.6f * g, r.R(250f, 320f), 0.04f, new[] { 1f, 1.83f, 2.91f, 4.6f }, new[] { 1f, 0.7f, 0.5f, 0.3f }, 0.2f);
                        Noise(b, r, t, 0.05f, 0.5f * g, 0.0004f, 0.011f, 2, 1500f * v, 1100f, 0.02f, 1f);
                        break;
                    case 7: // 얕은 물: 찰박 튀고 물방울이 돌아와 닿는다
                        Noise(b, r, t, 0.07f, 0.4f * g, 0.0015f, 0.02f, 0, 420f, 240f, 0.03f);
                        Noise(b, r, t, 0.17f, 0.55f * g, 0.006f, 0.035f, 2, 1700f * v, 800f, 0.05f, 0.7f);
                        for (int k = 0; k < 4; k++)
                        {
                            float f = r.R(480f, 1100f);
                            Tone(b, t + r.R(0.03f, 0.15f), 0.05f, 0.16f * g, f, f * 1.6f, 0.02f, 0.003f, 0.012f);
                        }
                        break;
                    default: // 나무 바닥: 속 빈 '똑' 울림
                        Click(b, r, t, 0.35f * g, 0.0012f, 1500f);
                        Ring(b, t, 0.6f * g, r.R(165f, 215f), 0.045f, new[] { 1f, 2.1f, 3.3f }, new[] { 1f, 0.5f, 0.3f });
                        Noise(b, r, t, 0.06f, 0.5f * g, 0.0004f, 0.014f, 2, 620f * v, 500f, 0.02f, 1.2f);
                        break;
                }
            }
            if (surf == 2 || surf == 4)
            {
                var dry = b.Copy();
                Echo(b, dry, r.R(0.018f, 0.03f), 0.16f, 1500f);
            }
            // 나무 바닥은 가끔 삐걱
            if (surf == 4 && variant == 3) Tone(b, 0.03f, 0.16f, 0.12f, 430f, 380f, 0.1f, 0.03f, 0.05f, 0.04f, 31f, 0.5f, 0.3f);
            return Finish(b, "step." + StepNames[surf] + "." + variant, 0.8f);
        }

        // ── 화면 소리 ─────────────────────────

        static Wave UiHover()
        {
            var b = new Buf(0.04f, Rate);
            Tone(b, 0f, 0.035f, 0.6f, 2700f, 2700f, 0f, 0.0008f, 0.007f);
            Tone(b, 0f, 0.035f, 0.3f, 1350f, 1350f, 0f, 0.0008f, 0.01f);
            return Finish(b, "ui.hover", 0.25f);
        }

        static Wave UiPress()
        {
            var r = new Rng(301);
            var b = new Buf(0.09f, Rate);
            Click(b, r, 0f, 0.5f, 0.0008f, 3000f);
            Tone(b, 0f, 0.07f, 0.7f, 1500f, 950f, 0.015f, 0.0006f, 0.018f);
            Tone(b, 0f, 0.06f, 0.5f, 220f, 160f, 0.02f, 0.001f, 0.015f);
            return Finish(b, "ui.press", 0.5f);
        }

        static Wave UiTab()
        {
            var r = new Rng(302);
            var b = new Buf(0.1f, Rate);
            Click(b, r, 0f, 0.3f, 0.0008f, 2500f);
            Tone(b, 0f, 0.08f, 0.7f, 880f, 990f, 0.02f, 0.0008f, 0.025f, 0f, 0f, 0.3f);
            Tone(b, 0.012f, 0.07f, 0.35f, 1760f, 1760f, 0f, 0.001f, 0.015f);
            return Finish(b, "ui.tab", 0.45f);
        }

        static Wave UiPick()
        {
            var r = new Rng(303);
            var b = new Buf(0.14f, Rate);
            Noise(b, r, 0f, 0.1f, 0.4f, 0.01f, 0.03f, 2, 2800f, 3600f, 0.05f, 0.8f);
            Tone(b, 0f, 0.1f, 0.5f, 520f, 820f, 0.03f, 0.004f, 0.03f);
            return Finish(b, "ui.pick", 0.4f);
        }

        static Wave UiDrop()
        {
            var r = new Rng(304);
            var b = new Buf(0.15f, Rate);
            Noise(b, r, 0f, 0.1f, 0.6f, 0.001f, 0.022f, 0, 700f, 350f, 0.02f);
            Tone(b, 0f, 0.1f, 0.6f, 190f, 130f, 0.03f, 0.001f, 0.03f);
            Noise(b, r, 0.003f, 0.08f, 0.2f, 0.005f, 0.02f, 2, 2600f, 2000f, 0.03f, 0.8f);
            return Finish(b, "ui.drop", 0.5f);
        }

        static Wave UiEquip()
        {
            var r = new Rng(305);
            var b = new Buf(0.3f, Rate);
            Noise(b, r, 0f, 0.12f, 0.3f, 0.03f, 0.04f, 2, 2400f, 1800f, 0.08f, 0.7f);
            Click(b, r, 0.09f, 0.7f, 0.0015f, 2000f);
            Ring(b, 0.09f, 0.55f, 1600f, 0.018f);
            Tone(b, 0.09f, 0.06f, 0.35f, 230f, 160f, 0.02f, 0.001f, 0.02f);
            return Finish(b, "ui.equip", 0.55f);
        }

        static readonly float[] BellR = { 1f, 2.0f, 2.76f, 4.07f };
        static readonly float[] BellG = { 1f, 0.35f, 0.25f, 0.12f };

        static Wave UiBuy()
        {
            var r = new Rng(306);
            var b = new Buf(0.7f, Rate);
            Ticks(b, r, 0f, 0.12f, 6, 0.3f, 4000f, 7000f, 0.004f);
            Ring(b, 0.02f, 0.6f, 1568f, 0.12f, BellR, BellG);
            Ring(b, 0.1f, 0.7f, 2093f, 0.16f, BellR, BellG);
            return Finish(b, "ui.buy", 0.5f);
        }

        static Wave UiSell()
        {
            var r = new Rng(307);
            var b = new Buf(0.75f, Rate);
            for (int i = 0; i < 7; i++)
                Ring(b, i * r.R(0.035f, 0.06f), r.R(0.25f, 0.5f), r.R(2800f, 4600f), 0.04f, BrassR, BrassG);
            Ring(b, 0.3f, 0.55f, 1318f, 0.14f, BellR, BellG);
            return Finish(b, "ui.sell", 0.5f);
        }

        static Wave UiDeploy()
        {
            var r = new Rng(308);
            var b = new Buf(1.6f, Rate);
            Noise(b, r, 0f, 0.9f, 0.5f, 0.6f, 0.15f, 2, 300f, 2600f, 0.35f, 1.2f);
            Click(b, r, 0.62f, 0.4f, 0.002f, 2000f);
            Noise(b, r, 0.62f, 0.05f, 0.25f, 0.001f, 0.01f, 1, 2500f, 2500f, 0f);
            Tone(b, 0.62f, 0.9f, 0.9f, 90f, 42f, 0.2f, 0.004f, 0.25f, 0f, 0f, 0.4f);
            Noise(b, r, 0.62f, 0.9f, 0.4f, 0.005f, 0.2f, 0, 500f, 150f, 0.3f);
            Saturate(b, 1.6f);
            return Finish(b, "ui.deploy", 0.7f);
        }

        static Wave UiExtract()
        {
            var r = new Rng(309);
            var b = new Buf(1.3f, Rate);
            Noise(b, r, 0f, 0.07f, 0.3f, 0.002f, 0.03f, 1, 2500f, 2500f, 0f);
            float[] notes = { 523.25f, 659.25f, 783.99f, 1046.5f };
            for (int i = 0; i < notes.Length; i++)
                Tone(b, 0.08f + i * 0.11f, 0.9f, 0.5f, notes[i], notes[i], 0f, 0.006f, 0.28f, 0f, 0f, 0.25f, 0.1f);
            return Finish(b, "ui.extract", 0.55f);
        }

        static Wave UiFail()
        {
            var r = new Rng(310);
            var b = new Buf(1.4f, Rate);
            Noise(b, r, 0f, 0.3f, 0.5f, 0.002f, 0.08f, 0, 600f, 200f, 0.1f);
            float[] notes = { 392f, 329.63f, 261.63f };
            for (int i = 0; i < notes.Length; i++)
                Tone(b, 0.05f + i * 0.22f, 0.8f, 0.45f, notes[i], notes[i] * 0.98f, 0.5f, 0.01f, 0.3f, 0f, 0f, 0.35f, 0.15f);
            return Finish(b, "ui.fail", 0.5f);
        }

        static Wave UiBeep()
        {
            var b = new Buf(0.16f, Rate);
            Tone(b, 0f, 0.14f, 0.7f, 1046.5f, 1046.5f, 0f, 0.004f, 0.06f, 0f, 0f, 0.2f);
            return Finish(b, "ui.beep", 0.4f);
        }

        static Wave UiError()
        {
            var b = new Buf(0.22f, Rate);
            Tone(b, 0f, 0.07f, 0.6f, 220f, 210f, 0.1f, 0.003f, 0.05f, 0f, 0f, 0.5f, 0.3f);
            Tone(b, 0.1f, 0.08f, 0.6f, 185f, 175f, 0.1f, 0.003f, 0.05f, 0f, 0f, 0.5f, 0.3f);
            return Finish(b, "ui.error", 0.4f);
        }

        static Wave UiHeal()
        {
            var b = new Buf(0.7f, Rate);
            float[] notes = { 659.25f, 830.61f, 987.77f };
            for (int i = 0; i < notes.Length; i++)
                Tone(b, i * 0.08f, 0.5f, 0.5f, notes[i], notes[i], 0f, 0.008f, 0.15f, 0f, 0f, 0.2f);
            return Finish(b, "ui.heal", 0.4f);
        }

        static Wave UiLoot()
        {
            var r = new Rng(311);
            var b = new Buf(0.5f, Rate);
            Noise(b, r, 0f, 0.12f, 0.35f, 0.01f, 0.035f, 2, 3000f, 2200f, 0.05f, 0.8f);
            Ring(b, 0.03f, 0.5f, 1760f, 0.1f, BellR, BellG);
            Ring(b, 0.11f, 0.55f, 2637f, 0.12f, BellR, BellG);
            return Finish(b, "ui.loot", 0.45f);
        }

        // ── 몸 움직임 ─────────────────────────

        static Wave Swish()
        {
            var r = new Rng(320);
            var b = new Buf(0.26f, Rate);
            Noise(b, r, 0f, 0.24f, 0.8f, 0.1f, 0.04f, 2, 700f, 2600f, 0.08f, 1.2f);
            return Finish(b, "act.swish", 0.55f);
        }

        static Wave Throw()
        {
            var r = new Rng(321);
            var b = new Buf(0.4f, Rate);
            Click(b, r, 0f, 0.6f, 0.0012f, 3000f);
            Ring(b, 0f, 0.35f, 3300f, 0.01f);
            Noise(b, r, 0.08f, 0.3f, 0.7f, 0.12f, 0.05f, 2, 600f, 2200f, 0.1f, 1.2f);
            return Finish(b, "act.throw", 0.55f);
        }

        /// <summary>숨찬 소리: 들숨·날숨 두 번.</summary>
        static Wave Breath()
        {
            var r = new Rng(322);
            var b = new Buf(1.4f, Rate);
            for (int i = 0; i < 2; i++)
            {
                Noise(b, r, i * 0.65f, 0.3f, 0.35f, 0.15f, 0.07f, 2, 1400f, 1700f, 0.2f, 0.9f);
                Noise(b, r, i * 0.65f + 0.3f, 0.35f, 0.5f, 0.04f, 0.1f, 2, 1100f, 800f, 0.2f, 0.9f);
            }
            return Finish(b, "act.breath", 0.45f);
        }

        /// <summary>인형이 쓰러지는 소리: 솜 뭉치 '털썩' + 짧게 꺼지는 삑.</summary>
        static Wave Death()
        {
            var r = new Rng(323);
            var b = new Buf(0.8f, Rate);
            Tone(b, 0f, 0.35f, 0.4f, 640f, 300f, 0.12f, 0.01f, 0.12f, 0.02f, 9f, 0.3f);
            Noise(b, r, 0.28f, 0.25f, 0.9f, 0.003f, 0.05f, 0, 600f, 250f, 0.05f);
            Tone(b, 0.28f, 0.2f, 0.6f, 120f, 70f, 0.05f, 0.002f, 0.05f);
            Ticks(b, r, 0.3f, 0.25f, 8, 0.12f, 1500f, 3500f, 0.003f, 0.08f);
            return Finish(b, "act.death", 0.7f);
        }

        static Wave BombBeep()
        {
            var b = new Buf(0.1f, Rate);
            Tone(b, 0f, 0.08f, 0.7f, 1760f, 1760f, 0f, 0.002f, 0.04f, 0f, 0f, 0f, 0.3f);
            return Finish(b, "act.bombbeep", 0.55f);
        }
    }
}
