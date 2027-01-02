using Dollcov.Core.Progress;
using UnityEngine;

namespace Dollcov.Game
{
    /// <summary>싸움·움직임·화면에서 쓰는 소리 묶음.</summary>
    public static partial class Sfx
    {
        // ── 총소리 ────────────────────────────

        static Snd[] s_GunNear, s_GunSup, s_GunFar;

        static void BuildGunSnds()
        {
            if (s_GunNear != null) return;
            int n = SfxSynth.GunNames.Length;
            s_GunNear = new Snd[n]; s_GunSup = new Snd[n]; s_GunFar = new Snd[n];
            for (int k = 0; k < n; k++)
            {
                string g = "gun." + SfxSynth.GunNames[k];
                var keys = new string[SfxSynth.GunNearVariants];
                for (int v = 0; v < keys.Length; v++) keys[v] = g + ".near." + v;
                s_GunNear[k] = new Snd(keys) { Pitch = 0.035f, VolJitter = 0.07f, Ref = 10f, Max = 170f, Limit = 4, Priority = 3f };
                s_GunSup[k] = new Snd(g + ".sup") { Pitch = 0.04f, VolJitter = 0.08f, Ref = 4f, Max = 60f, Limit = 4, Priority = 2f, Room = "gun.rifle.sup" };
                s_GunFar[k] = new Snd(g + ".far") { Pitch = 0.05f, VolJitter = 0.1f, Ref = 12f, Max = 260f, Limit = 3, Priority = 2f };
            }
        }

        static readonly Snd s_BoltCycle = new Snd("gun.boltcycle") { Ref = 2f, Max = 25f, Limit = 2 };
        static readonly Snd s_Pump = new Snd("gun.pump") { Ref = 2f, Max = 30f, Limit = 2 };
        static readonly Snd s_CasingBrass = new Snd("casing.brass.0", "casing.brass.1") { Pitch = 0.12f, VolJitter = 0.2f, Ref = 1.5f, Max = 14f, Limit = 3, Priority = 0.3f };
        static readonly Snd s_CasingBrassSoft = new Snd("casing.brass.soft") { Pitch = 0.15f, VolJitter = 0.2f, Ref = 1.5f, Max = 10f, Limit = 2, Priority = 0.2f };
        static readonly Snd s_CasingShell = new Snd("casing.shell.0") { Pitch = 0.1f, VolJitter = 0.2f, Ref = 1.5f, Max = 14f, Limit = 2, Priority = 0.3f };
        static readonly Snd s_CasingShellSoft = new Snd("casing.shell.soft") { Pitch = 0.12f, VolJitter = 0.2f, Ref = 1.5f, Max = 10f, Limit = 2, Priority = 0.2f };

        /// <summary>
        /// 총을 쏜 소리. 가까우면 날카로운 소리, 멀어질수록(또는 벽 너머면) 미리 둔하게 만든 먼 소리 쪽으로 옮겨 간다.
        /// 소음기를 달면 작고 짧은 소리. own 이면 주인공 자신의 총 (가운데, 감쇠 없음).
        /// 탄피 떨어지는 소리와 볼트·펌프 당기는 소리도 예약한다.
        /// </summary>
        public static void Gunshot(DollVisual v, Vector3 pos, bool own, float fireInterval)
        {
            if (v == null) return;
            EnsureBuilt();
            BuildGunSnds();
            int k = Mathf.Clamp((int)v.Kind, 0, s_GunNear.Length - 1);
            bool sup = v.GunSuppressed;
            Vector3 ear = EarPos;
            float d = own ? 0f : Vector3.Distance(pos, ear);
            float far = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(18f, 60f, d));
            float muffle = 1f;
            if (!own && d > 5f && Physics.Linecast(ear, pos + Vector3.up * 0.2f, Layers.ShotMask, QueryTriggerInteraction.Ignore))
            {
                // 벽 너머: 높은 소리가 먹혀 둔하게 들린다
                far = Mathf.Min(1f, far + 0.45f);
                muffle = 0.7f;
            }
            if (own)
            {
                Emit(sup ? s_GunSup[k] : s_GunNear[k], (sup ? s_GunSup[k] : s_GunNear[k]).Pick(), pos, 1f, PitchOf(s_GunNear[k], -1f), 0.15f);
            }
            else if (sup)
            {
                var s = s_GunSup[k];
                float g = Atten(d, s.Ref, s.Max) * muffle;
                if (g > 0.004f) Emit(s, s.Pick(), pos, g, PitchOf(s, -1f) * (1f - 0.06f * far), 0.8f);
            }
            else
            {
                var near = s_GunNear[k];
                float gn = Atten(d, near.Ref, near.Max) * (1f - far) * muffle;
                if (gn > 0.004f) Emit(near, near.Pick(), pos, gn, PitchOf(near, -1f), 0.8f);
                var fs = s_GunFar[k];
                float gf = Atten(d, fs.Ref, fs.Max) * far * 1.25f * muffle;
                if (gf > 0.004f) Emit(fs, fs.Pick(), pos, gf, PitchOf(fs, -1f), 0.8f);
            }

            // 탄피 (가까울 때만)
            if (v.GunCasing >= 0 && d < 14f)
            {
                Vector3 drop = pos + v.transform.right * 0.9f;
                drop.y = v.transform.position.y;
                bool soft = IsSoft(GroundAt(drop + Vector3.up * 0.1f));
                bool shell = v.GunCasing == 2;
                var cs = shell ? (soft ? s_CasingShellSoft : s_CasingShell) : (soft ? s_CasingBrassSoft : s_CasingBrass);
                Later(Random.Range(shell ? 0.5f : 0.38f, shell ? 0.75f : 0.6f), cs, drop, own ? 0.55f : 0.7f, null, null, own);
            }
            // 볼트액션 노리쇠·펌프 산탄총 앞손잡이
            if (v.Kind == DollVisual.GunKind.Bolt) Later(Mathf.Min(0.45f, fireInterval * 0.35f), s_BoltCycle, pos, own ? 0.7f : 0.9f, v.transform, null, own);
            else if (v.Kind == DollVisual.GunKind.Shotgun && fireInterval >= 0.5f) Later(fireInterval * 0.35f, s_Pump, pos, own ? 0.75f : 0.9f, v.transform, null, own);
        }

        static bool IsSoft(Surf s) => s == Surf.Grass || s == Surf.Dirt || s == Surf.Leaf;

        // ── 재장전 ────────────────────────────

        static readonly Snd s_MagOutS = new Snd("rl.magout.s") { Ref = 2f, Max = 22f };
        static readonly Snd s_MagOutL = new Snd("rl.magout.l") { Ref = 2f, Max = 22f };
        static readonly Snd s_MagInS = new Snd("rl.magin.s") { Ref = 2f, Max = 22f };
        static readonly Snd s_MagInL = new Snd("rl.magin.l") { Ref = 2f, Max = 22f };
        static readonly Snd s_Slide = new Snd("rl.slide") { Ref = 2f, Max = 22f };
        static readonly Snd s_BoltOpen = new Snd("rl.boltopen") { Ref = 2f, Max = 22f };
        static readonly Snd s_BoltClose = new Snd("rl.boltclose") { Ref = 2f, Max = 22f };
        static readonly Snd s_Shell = new Snd("rl.shell") { Pitch = 0.07f, Ref = 2f, Max = 20f, Limit = 3 };
        static readonly Snd s_LidOpen = new Snd("rl.lidopen") { Ref = 2f, Max = 22f };
        static readonly Snd s_LidClose = new Snd("rl.lidclose") { Ref = 2f, Max = 22f };

        /// <summary>재장전 시작: 탄창 빼기·넣기(볼트액션·산탄총은 한 발씩) 를 재장전 시간에 맞춰 예약한다. 끝맺음은 <see cref="ReloadDone"/>.</summary>
        public static void Reload(Gun gun, DollVisual v, Transform who, bool own)
        {
            if (gun == null || v == null) return;
            v.WatchReload(gun); // 탄창이 빠지고 들어가는 모습도 이때부터 (DollVisual.GunMotion.cs)
            float dur = Mathf.Max(0.6f, gun.Stats.ReloadTime);
            float vol = own ? 0.75f : 0.9f;
            int missing = Mathf.Max(1, gun.Stats.MagazineSize - gun.Item.LoadedAmmo);
            switch (v.Kind)
            {
                case DollVisual.GunKind.Pistol:
                case DollVisual.GunKind.MachinePistol:
                    Later(0.08f, s_MagOutS, who.position, vol, who, gun, own);
                    Later(dur * 0.58f, s_MagInS, who.position, vol, who, gun, own);
                    break;
                case DollVisual.GunKind.Bolt:
                {
                    Later(0.05f, s_BoltOpen, who.position, vol, who, gun, own);
                    int n = Mathf.Min(missing, 5);
                    for (int i = 0; i < n; i++) Later(dur * Mathf.Lerp(0.25f, 0.78f, n > 1 ? i / (n - 1f) : 0.5f), s_Shell, who.position, vol, who, gun, own);
                    break;
                }
                case DollVisual.GunKind.Shotgun:
                {
                    int n = Mathf.Min(missing, 6);
                    for (int i = 0; i < n; i++) Later(dur * Mathf.Lerp(0.12f, 0.82f, n > 1 ? i / (n - 1f) : 0.5f), s_Shell, who.position, vol, who, gun, own);
                    break;
                }
                case DollVisual.GunKind.Lmg:
                    Later(0.08f, s_LidOpen, who.position, vol, who, gun, own);
                    Later(dur * 0.25f, s_MagOutL, who.position, vol, who, gun, own);
                    Later(dur * 0.55f, s_MagInL, who.position, vol, who, gun, own);
                    Later(dur * 0.8f, s_LidClose, who.position, vol, who, gun, own);
                    break;
                default:
                    Later(0.1f, s_MagOutL, who.position, vol, who, gun, own);
                    Later(dur * 0.6f, s_MagInL, who.position, vol, who, gun, own);
                    break;
            }
        }

        /// <summary>재장전 끝: 슬라이드·장전 손잡이·노리쇠·펌프로 마무리.</summary>
        public static void ReloadDone(DollVisual v, Vector3 pos, bool own)
        {
            if (v == null) return;
            Snd s;
            switch (v.Kind)
            {
                case DollVisual.GunKind.Pistol:
                case DollVisual.GunKind.MachinePistol: s = s_Slide; break;
                case DollVisual.GunKind.Bolt: s = s_BoltClose; break;
                case DollVisual.GunKind.Shotgun: s = s_Pump; break;
                default: s = Charge; break;
            }
            if (own) PlayOwn(s, pos, 0.75f);
            else Play(s, pos, 0.9f);
        }

        // ── 맞은 자리 ─────────────────────────

        static Snd[] s_Hit;
        static readonly Snd s_Ricochet = new Snd("hit.ricochet.0", "hit.ricochet.1", "hit.ricochet.2") { Pitch = 0.1f, Ref = 3f, Max = 45f, Limit = 2, Priority = 0.6f };
        static readonly Snd s_Flyby = new Snd("hit.flyby.0", "hit.flyby.1") { Pitch = 0.08f, Ref = 3f, Max = 10f, Limit = 2, Priority = 2.5f };

        static Snd HitSnd(int m)
        {
            if (s_Hit == null)
            {
                s_Hit = new Snd[SfxSynth.HitNames.Length];
                for (int i = 0; i < s_Hit.Length; i++)
                {
                    var keys = new string[SfxSynth.HitVariants];
                    for (int v = 0; v < keys.Length; v++) keys[v] = "hit." + SfxSynth.HitNames[i] + "." + v;
                    s_Hit[i] = new Snd(keys) { Pitch = 0.1f, VolJitter = 0.15f, Ref = 3f, Max = 45f, Limit = 5, Priority = 0.6f };
                    if (SfxSynth.HitNames[i] == "metal") s_Hit[i].Room = "hit.concrete.0";
                }
            }
            return s_Hit[m];
        }

        /// <summary>겉면 종류 → 맞은 자리 소리 (0 콘크리트, 1 쇠, 2 나무, 3 흙).</summary>
        static int HitMat(Surf s)
        {
            switch (s)
            {
                case Surf.Metal: return 1;
                case Surf.Wood: case Surf.Bark: return 2;
                case Surf.Grass: case Surf.Dirt: case Surf.Leaf: return 3;
                default: return 0;
            }
        }

        /// <summary>총알이 벽·바닥·소품에 맞은 소리. 맞은 물체의 겉면 종류로 콘크리트·쇠·나무·흙을 가른다.</summary>
        public static void Impact(Vector3 pos, Vector3 normal, Collider c)
        {
            Surf s;
            if (!SurfaceOf(c, pos, out s)) s = normal.y > 0.6f ? GroundAt(pos + Vector3.up * 0.05f) : Surf.Concrete;
            int m = HitMat(s);
            Play(HitSnd(m), pos, m == 3 ? 0.8f : 1f);
            if ((m == 0 || m == 1) && Random.value < 0.2f) Play(s_Ricochet, pos, 0.55f);
        }

        /// <summary>물체의 맞은 자리의 겉면 종류 (적어 둔 것이 없으면 거짓).</summary>
        internal static bool SurfaceOf(Collider c, Vector3 pos, out Surf s)
        {
            s = Surf.Concrete;
            if (c == null) return false;
            var tag = c.GetComponent<SurfaceTag>();
            if (tag != null) { s = tag.At != null ? tag.At(c.transform.InverseTransformPoint(pos)) : tag.Surf; return true; }
            var r = c.GetComponent<Renderer>();
            return r != null && Surfaces.SurfOf(r.sharedMaterial, out s);
        }

        /// <summary>인형이 맞은 소리 (방어구면 쇳소리).</summary>
        public static void ImpactDoll(Vector3 pos, bool armored)
        {
            Play(HitSnd(armored ? 5 : 4), pos, 1f);
        }

        /// <summary>탄이 주인공 가까이 스쳐 갔으면 '딱' 소리 (적이 쏜 탄만).</summary>
        public static void NearMiss(Actor shooter, Vector3 from, Vector3 to)
        {
            var w = RaidWorld.Current;
            if (w == null || w.Player == null || shooter == w.Player || w.Player.IsDead) return;
            Vector3 p = w.Player.ChestPosition;
            Vector3 seg = to - from;
            float len2 = seg.sqrMagnitude;
            if (len2 < 1f) return;
            float t = Vector3.Dot(p - from, seg) / len2;
            if (t <= 0.05f || t >= 1f) return; // 주인공 앞에서 멈췄거나 쏜 자리 바로 옆
            Vector3 c = from + seg * t;
            float miss = Vector3.Distance(c, p);
            if (miss > 2.4f || miss < 0.25f) return;
            Play(s_Flyby, c, Mathf.Lerp(1f, 0.4f, miss / 2.4f));
        }

        // ── 폭발 ──────────────────────────────

        static readonly Snd s_BoomNear = new Snd("boom.near") { Pitch = 0.06f, Ref = 12f, Max = 220f, Limit = 2, Priority = 5f };
        static readonly Snd s_BoomFar = new Snd("boom.far") { Pitch = 0.08f, Ref = 14f, Max = 320f, Limit = 2, Priority = 4f };
        static readonly Snd s_Flash = new Snd("boom.flash") { Pitch = 0.04f, Ref = 10f, Max = 180f, Limit = 2, Priority = 5f };

        /// <summary>예전 이름: 폭발 (가까운 소리).</summary>
        public static Snd Explosion => s_BoomNear;

        /// <summary>폭발: 가까우면 터지는 소리, 멀거나 벽 너머면 낮게 우르릉.</summary>
        public static void Blast(Vector3 pos, bool flash)
        {
            EnsureBuilt();
            Vector3 ear = EarPos;
            float d = Vector3.Distance(pos, ear);
            float far = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(20f, 80f, d));
            if (d > 6f && Physics.Linecast(ear, pos + Vector3.up * 0.3f, Layers.ShotMask, QueryTriggerInteraction.Ignore)) far = Mathf.Min(1f, far + 0.35f);
            var near = flash ? s_Flash : s_BoomNear;
            float gn = Atten(d, near.Ref, near.Max) * (1f - far);
            if (gn > 0.004f) Emit(near, near.Pick(), pos, gn, PitchOf(near, -1f), 0.7f);
            float gf = Atten(d, s_BoomFar.Ref, s_BoomFar.Max) * Mathf.Max(far, 0.15f) * (flash ? 0.6f : 1f);
            if (gf > 0.004f) Emit(s_BoomFar, s_BoomFar.Pick(), pos, gf, PitchOf(s_BoomFar, -1f) * (flash ? 1.15f : 1f), 0.7f);
        }

        // ── 발소리 ────────────────────────────

        static Snd[] s_Steps;

        const int MetalStep = 6, WaterStep = 7;

        /// <summary>발밑에 맞는 발소리. 물건 위 → 설계도의 다리·레일·물·얼음 → 깔린 바닥 차례로 본다.</summary>
        static Snd StepAt(Vector3 feet)
        {
            var w = RaidWorld.Current;
            if (w != null)
            {
                // 바닥보다 높은 데를 디뎠으면 (상자, 차 지붕, 계단) 밟은 물건의 겉면으로 고른다
                if (feet.y > 0.25f && Physics.Raycast(feet + Vector3.up * 0.2f, Vector3.down, out var hit, 0.6f, Layers.ShotMask, QueryTriggerInteraction.Ignore)
                    && SurfaceOf(hit.collider, hit.point, out var on)) return StepSnd(on);
                switch (StepRules.At(w.Map?.Plan, feet.x, feet.z, w.Map != null ? w.Map.Layout : MapLayout.Factory, w.Weather))
                {
                    case StepOn.Wood: return StepSnd(Surf.Wood);
                    case StepOn.Metal: return StepSnd(Surf.Metal);
                    case StepOn.Stone: return StepSnd(Surf.Concrete);
                    case StepOn.Water: StepSnd(Surf.Concrete); return s_Steps[WaterStep];
                }
            }
            return StepSnd(GroundAt(feet + Vector3.up * 0.1f));
        }

        static Snd StepSnd(Surf s)
        {
            if (s_Steps == null)
            {
                s_Steps = new Snd[SfxSynth.StepNames.Length];
                for (int i = 0; i < s_Steps.Length; i++)
                {
                    var keys = new string[SfxSynth.StepVariants];
                    for (int v = 0; v < keys.Length; v++) keys[v] = "step." + SfxSynth.StepNames[i] + "." + v;
                    s_Steps[i] = new Snd(keys) { Pitch = 0.06f, VolJitter = 0.12f, Ref = 2f, Max = 32f, Limit = 6, Priority = 0.5f };
                    // 단단한 바닥은 울림을 함께 쓴다 (풀·흙·눈은 울리지 않는다)
                    if (SfxSynth.StepNames[i] == "asphalt" || SfxSynth.StepNames[i] == "metal") s_Steps[i].Room = "step.concrete.0";
                }
            }
            int k;
            switch (s)
            {
                case Surf.Grass: case Surf.Leaf: k = SnowGround ? 5 : 0; break;
                case Surf.Asphalt: k = 1; break;
                case Surf.Dirt: k = 3; break;
                case Surf.Wood: case Surf.Bark: k = 4; break;
                case Surf.Metal: k = MetalStep; break;
                default: k = 2; break;
            }
            return s_Steps[k];
        }

        /// <summary>
        /// 발소리. loud 는 걸음 세기 (웅크리기 0.15, 조용히 걷기 0.25, 걷기 0.5, 달리기 0.9).
        /// 바닥 종류(풀·아스팔트·콘크리트·흙·나무·쇠·눈·얕은 물)에 맞는 소리를 낸다. own 이면 주인공 자신.
        /// </summary>
        public static void Footstep(Vector3 feet, float loud, bool own)
        {
            var s = StepAt(feet);
            float pitch = PitchOf(s, -1f) * (1f + (loud - 0.5f) * 0.08f);
            float vol = Mathf.Lerp(0.18f, 1f, Mathf.Clamp01(loud));
            if (own) { Emit(s, s.Pick(), feet, vol * 0.75f, pitch, 0.15f); return; }
            float g = Atten(Vector3.Distance(feet, EarPos), s.Ref, s.Max * Mathf.Lerp(0.5f, 1f, loud));
            if (g * vol > 0.004f) Emit(s, s.Pick(), feet, g * vol, pitch, 0.8f);
        }

        // ── 화면 단추 ─────────────────────────

        static int s_HoverKey, s_HoverFrame = -10;

        /// <summary>
        /// 단추 그리기 + 소리. 마우스가 새 단추에 올라가면 가벼운 '틱', 누르면 딸깍 (탭 모양이면 탭 소리).
        /// GUI.Button 과 똑같이 쓴다.
        /// </summary>
        public static bool Button(Rect r, string text, GUIStyle style) => Button(r, TempContent(text), style);

        static readonly GUIContent s_Temp = new GUIContent();
        static GUIContent TempContent(string t) { s_Temp.text = t; s_Temp.image = null; s_Temp.tooltip = null; return s_Temp; }

        public static bool Button(Rect r, GUIContent content, GUIStyle style)
        {
            bool pressed = GUI.Button(r, content, style);
            var e = Event.current;
            if (e.type == EventType.Repaint && GUI.enabled && style != null && style.hover.background != null && r.Contains(e.mousePosition))
            {
                Vector2 sp = GUIUtility.GUIToScreenPoint(r.position);
                int key = ((int)sp.x * 73856093) ^ ((int)sp.y * 19349663) ^ ((int)r.width * 83492791);
                if (s_HoverFrame < Time.frameCount - 1) s_HoverKey = 0;
                if (key != s_HoverKey) { s_HoverKey = key; Play2D(Hover, 0.55f); }
                s_HoverFrame = Time.frameCount;
            }
            if (pressed)
            {
                bool tab = style == UiStyle.Tab || style == UiStyle.TabOn;
                Play2D(tab ? Tab : UiClick);
                s_LastPress = Time.unscaledTime;
            }
            return pressed;
        }
    }

    /// <summary>그리지 않는 충돌체에 겉면 종류를 붙인다 (총알 맞은 소리용).</summary>
    public sealed class SurfaceTag : MonoBehaviour
    {
        public Surf Surf;
        /// <summary>자리마다 겉면이 다른 것만 적는다 (충돌체 기준의 자리로 묻는다).</summary>
        public System.Func<Vector3, Surf> At;
        /// <summary>맞은 자리에서 튀는 부스러기의 색 (그물이 다른 물체에 합쳐진 조각만 적는다).</summary>
        public Color? Tint;
    }
}
