using System.Collections.Generic;
using Dollcov.Core.Progress;
using UnityEngine;

namespace Dollcov.Game
{
    /// <summary>소리 크기 설정 갈래.</summary>
    public enum SfxBus { Effects, Ambience, Ui }

    /// <summary>
    /// 소리 한 종류 (여러 갈래 중 하나를 골라 낸다). 높낮이·크기를 조금씩 흔들고,
    /// 같은 갈래가 연달아 나오지 않게 해 되풀이가 덜 티 나게 한다.
    /// </summary>
    public sealed class Snd
    {
        public readonly string[] Keys;
        public SfxBus Bus = SfxBus.Effects;
        public float Volume = 1f;
        /// <summary>높낮이 흔들기 (±).</summary>
        public float Pitch = 0.05f;
        /// <summary>크기 흔들기 (±, 비율).</summary>
        public float VolJitter = 0.08f;
        /// <summary>이 거리까지는 줄지 않는다.</summary>
        public float Ref = 3f;
        /// <summary>이 거리에서 들리지 않는다.</summary>
        public float Max = 40f;
        /// <summary>동시에 낼 수 있는 수 (넘으면 가장 오래된 것을 끊는다).</summary>
        public int Limit = 4;
        /// <summary>목소리가 모자랄 때 남길 순위 (크기와 곱한다).</summary>
        public float Priority = 1f;
        /// <summary>건물 안에서 같이 틀 울림을 빌려 올 소리 이름 (비우면 자기 첫 갈래).</summary>
        public string Room;
        int m_Last = -1;

        public Snd(params string[] keys) { Keys = keys; }

        /// <summary>낼 갈래의 이름을 고른다.</summary>
        internal string Pick()
        {
            int i = 0;
            if (Keys.Length > 1)
            {
                i = Random.Range(0, Keys.Length - (m_Last >= 0 ? 1 : 0));
                if (m_Last >= 0 && i >= m_Last) i++;
            }
            m_Last = i;
            return Keys[i];
        }

        string[] m_Back;
        string m_Room;

        /// <summary>뒤에서 난 소리로 만든 판의 이름. 없으면 원래 이름 (이름 글을 매번 새로 만들지 않게 적어 둔다).</summary>
        internal string BackKey(string key)
        {
            if (m_Back == null)
            {
                m_Back = new string[Keys.Length];
                for (int i = 0; i < Keys.Length; i++) m_Back[i] = Sfx.Has(Keys[i] + ".back") ? Keys[i] + ".back" : Keys[i];
            }
            int k = System.Array.IndexOf(Keys, key);
            return k >= 0 ? m_Back[k] : key;
        }

        /// <summary>건물 안 울림의 이름. 따로 정하지 않으면 첫 갈래의 울림을 쓴다. 없으면 빈 글.</summary>
        internal string RoomKey
        {
            get
            {
                if (m_Room == null)
                {
                    string k = (Room ?? Keys[0]) + ".room";
                    m_Room = Sfx.Has(k) ? k : "";
                }
                return m_Room;
            }
        }
    }

    /// <summary>
    /// 소리 파일 없이 코드로 만든 효과음을 내는 곳.
    /// 합성은 <see cref="SfxSynth"/> 가 하고, 여기서는 소리 자료(AudioClip) 만들기, 목소리(AudioSource) 나눠 쓰기,
    /// 거리에 따른 크기, 좌우 위치, 설정의 소리 크기, 나중에 낼 소리 예약을 맡는다.
    /// 브라우저판은 엔진의 소리 걸러 내기(저역 통과 등)와 울림을 쓸 수 없어서 먼 소리·뒤 소리·실내 울림은 미리 만든 판을 따로 쓴다.
    /// </summary>
    public static partial class Sfx
    {
        // ── 자주 쓰는 소리 ────────────────────

        public static readonly Snd Hover = new Snd("ui.hover") { Bus = SfxBus.Ui, Pitch = 0.03f, Limit = 2, Volume = 0.8f };
        public static readonly Snd UiClick = new Snd("ui.press") { Bus = SfxBus.Ui, Pitch = 0.03f, Limit = 3 };
        public static readonly Snd Tab = new Snd("ui.tab") { Bus = SfxBus.Ui, Pitch = 0.02f, Limit = 2 };
        public static readonly Snd PickUp = new Snd("ui.pick") { Bus = SfxBus.Ui, Pitch = 0.04f, Limit = 2 };
        public static readonly Snd Drop = new Snd("ui.drop") { Bus = SfxBus.Ui, Pitch = 0.05f, Limit = 2 };
        public static readonly Snd Equip = new Snd("ui.equip") { Bus = SfxBus.Ui, Pitch = 0.04f, Limit = 2 };
        public static readonly Snd Buy = new Snd("ui.buy") { Bus = SfxBus.Ui, Pitch = 0f, Limit = 2 };
        public static readonly Snd Sell = new Snd("ui.sell") { Bus = SfxBus.Ui, Pitch = 0.02f, Limit = 2 };
        public static readonly Snd Deploy = new Snd("ui.deploy") { Bus = SfxBus.Ui, Pitch = 0f, Limit = 1 };
        public static readonly Snd Extract = new Snd("ui.extract") { Bus = SfxBus.Ui, Pitch = 0f, Limit = 1 };
        public static readonly Snd Fail = new Snd("ui.fail") { Bus = SfxBus.Ui, Pitch = 0f, Limit = 1 };
        public static readonly Snd Beep = new Snd("ui.beep") { Bus = SfxBus.Ui, Pitch = 0f, Limit = 2 };
        public static readonly Snd Error = new Snd("ui.error") { Bus = SfxBus.Ui, Pitch = 0f, Limit = 1 };
        public static readonly Snd Heal = new Snd("ui.heal") { Pitch = 0.02f, Limit = 2 };
        /// <summary>좋은 물건을 주웠을 때.</summary>
        public static readonly Snd Pickup = new Snd("ui.loot") { Bus = SfxBus.Ui, Pitch = 0.02f, Limit = 2 };

        public static readonly Snd Empty = new Snd("rl.dry") { Volume = 0.8f, Ref = 2f, Max = 20f };
        public static readonly Snd Switch = new Snd("rl.switch") { Volume = 0.7f, Ref = 2f, Max = 20f };
        public static readonly Snd Charge = new Snd("rl.charge") { Volume = 0.8f, Ref = 2f, Max = 25f };
        public static readonly Snd Swish = new Snd("act.swish") { Ref = 2f, Max = 25f };
        public static readonly Snd Throw = new Snd("act.throw") { Ref = 2f, Max = 25f };
        public static readonly Snd Breath = new Snd("act.breath") { Pitch = 0.03f, Limit = 1 };
        public static readonly Snd Death = new Snd("act.death") { Ref = 4f, Max = 45f, Priority = 1.5f };
        public static readonly Snd BombBeep = new Snd("act.bombbeep") { Pitch = 0f, Ref = 4f, Max = 35f, Limit = 2, Priority = 2f };
        public static readonly Snd Crash = new Snd("boom.crash") { Ref = 6f, Max = 90f, Limit = 1, Priority = 2f };
        public static readonly Snd Smoke = new Snd("act.swish") { Pitch = 0.1f, Ref = 3f, Max = 30f };

        /// <summary>예전 이름 (총 바꾸기 소리).</summary>
        public static Snd ReloadStart => Switch;
        /// <summary>예전 이름 (장전 손잡이 소리).</summary>
        public static Snd ReloadEnd => Charge;

        // ── 설정 ──────────────────────────────

        /// <summary>한 번에 낼 수 있는 소리 수.</summary>
        const int MaxVoices = 26;
        /// <summary>한 프레임에 합성할 시간 (밀리초). 시작 화면에서 틈틈이 나머지 소리를 만든다.</summary>
        const float BuildBudgetMs = 6f;

        /// <summary>듣는 자리 (주인공). 없으면 출격 중 주인공, 그것도 없으면 카메라.</summary>
        public static Transform Ears;
        /// <summary>바닥 종류를 못 찾았을 때의 발소리 바닥.</summary>
        public static Surf DefaultGround = Surf.Concrete;
        /// <summary>눈 덮인 지도: 맨땅의 발소리가 눈 밟는 소리다.</summary>
        public static bool SnowGround;

        static float BusVolume(SfxBus b)
            => b == SfxBus.Ui ? GameSettings.UiVolume : b == SfxBus.Ambience ? GameSettings.AmbienceVolume : GameSettings.EffectsVolume;

        // ── 소리 자료 ─────────────────────────

        static readonly Dictionary<string, SfxSynth.Recipe> s_Recipes = new Dictionary<string, SfxSynth.Recipe>();
        static readonly Dictionary<string, AudioClip> s_Clips = new Dictionary<string, AudioClip>();
        static readonly Queue<string> s_ToBuild = new Queue<string>();
        static bool s_Built;
        static SfxRunner s_Runner;

        /// <summary>처음 한 번: 화면 소리만 바로 만들고 나머지는 프레임마다 조금씩 만든다 (시작이 늦어지지 않게).</summary>
        public static void EnsureBuilt()
        {
            if (!s_Built)
            {
                s_Built = true;
                foreach (var rc in SfxSynth.Recipes())
                {
                    s_Recipes[rc.Name] = rc;
                    if (rc.Name.StartsWith("ui.")) Clip(rc.Name);
                    else s_ToBuild.Enqueue(rc.Name);
                }
            }
            if (s_Runner == null)
            {
                var go = new GameObject("효과음");
                Object.DontDestroyOnLoad(go);
                s_Runner = go.AddComponent<SfxRunner>();
                s_Voices.Clear();
            }
        }

        internal static bool Has(string name)
        {
            if (!s_Built) EnsureBuilt();
            return s_Recipes.ContainsKey(name);
        }

        /// <summary>이름으로 소리 자료를 얻는다. 아직 안 만들었으면 지금 만든다.</summary>
        public static AudioClip Clip(string name)
        {
            if (s_Clips.TryGetValue(name, out var c) && c != null) return c;
            if (!s_Built) EnsureBuilt();
            if (name.StartsWith("amb.")) s_AmbUsed[name] = Time.unscaledTime;
            Wave w;
            if (s_Recipes.TryGetValue(name, out var rc)) w = rc.Make();
            else if (name.StartsWith("amb.")) w = AmbienceWave(name);
            else { Debug.LogWarning("없는 소리: " + name); return null; }
            if (w == null) return null;
            return Keep(name, w);
        }

        static AudioClip Keep(string name, Wave w)
        {
            if (name.StartsWith("amb.")) MakeRoom(w.Data.Length);
            var c = AudioClip.Create(name, w.Data.Length, 1, w.Rate, false);
            c.SetData(w.Data, 0);
            s_Clips[name] = c;
            s_Info[c] = Measure(w);
            return c;
        }

        // ── 환경음 자료 ───────────────────────
        // 지도마다 쓰는 것이 달라 필요할 때 조금씩 만들고, 모인 것이 한도를 넘으면 오래 안 쓴 것부터 버린다.

        /// <summary>환경음 자료를 모아 두는 한도 (표본 수. 32비트 실수로 8MB). 지금 울리는 것은 넘어도 버리지 않는다.</summary>
        const int AmbienceSamples = 2 * 1024 * 1024;

        static readonly Dictionary<string, float> s_AmbUsed = new Dictionary<string, float>();
        static readonly List<string> s_AmbWanted = new List<string>();
        static string s_AmbName;
        static IEnumerator<Wave> s_AmbSteps;

        /// <summary>환경음이 준비됐는지. 아직이면 틈틈이 만들도록 부탁해 두고 거짓을 돌려준다.</summary>
        internal static bool Ready(string name)
        {
            s_AmbUsed[name] = Time.unscaledTime;
            if (s_Clips.TryGetValue(name, out var c) && c != null) return true;
            EnsureBuilt();
            if (!s_AmbWanted.Contains(name)) s_AmbWanted.Add(name);
            return false;
        }

        /// <summary>부탁받은 환경음을 한 조각 만든다. 바탕 소리는 여러 장면에 나눠 만든다.</summary>
        static void BuildAmbience()
        {
            if (s_AmbSteps == null)
            {
                string next = s_AmbWanted[0];
                if (next.Split('.').Length != 2) { s_AmbWanted.RemoveAt(0); Clip(next); return; }
                s_AmbName = next;
                s_AmbSteps = SfxSynth.BedSteps(next.Substring(4)).GetEnumerator();
            }
            Wave done = s_AmbSteps.MoveNext() ? s_AmbSteps.Current : null;
            if (done == null) return;
            s_AmbSteps.Dispose();
            s_AmbSteps = null;
            s_AmbWanted.Remove(s_AmbName);
            if (!s_Clips.TryGetValue(s_AmbName, out var c) || c == null) Keep(s_AmbName, done);
        }

        static void MakeRoom(int coming)
        {
            while (true)
            {
                long total = coming;
                string oldest = null;
                foreach (var kv in s_Clips)
                {
                    if (kv.Value == null || !kv.Key.StartsWith("amb.")) continue;
                    total += kv.Value.samples;
                    if (Sounding(kv.Value)) continue;
                    if (oldest == null || UsedAt(kv.Key) < UsedAt(oldest)) oldest = kv.Key;
                }
                if (total <= AmbienceSamples || oldest == null) return;
                var c = s_Clips[oldest];
                s_Clips.Remove(oldest);
                s_Info.Remove(c);
                Object.Destroy(c);
            }
        }

        static float UsedAt(string name) => s_AmbUsed.TryGetValue(name, out float t) ? t : 0f;

        static bool Sounding(AudioClip c)
        {
            foreach (var b in s_Loops) if (b != null && b.clip == c) return true;
            foreach (var l in s_Leaving) if (l.Src != null && l.Src.clip == c) return true;
            foreach (var v in s_Voices) if (v.Src != null && v.Src.clip == c && v.Src.isPlaying) return true;
            return false;
        }

        // ── 되풀이하는 소리 ───────────────────

        struct Fading { public AudioSource Src; public float From, Rate, Left; }

        static readonly List<AudioSource> s_Loops = new List<AudioSource>();
        static readonly List<Fading> s_Leaving = new List<Fading>();

        /// <summary>되풀이하는 소리를 소리 없이 틀기 시작한다. 크기는 부른 쪽이 정하고, 끝낼 때는 <see cref="LetGo"/>.</summary>
        internal static AudioSource Loop(string name)
        {
            EnsureBuilt();
            var go = new GameObject("바탕 소리");
            go.transform.SetParent(s_Runner.transform, false);
            var src = go.AddComponent<AudioSource>();
            src.playOnAwake = false;
            src.dopplerLevel = 0f;
            src.rolloffMode = AudioRolloffMode.Linear;
            src.minDistance = 500f;
            src.maxDistance = 1000f;
            src.spatialBlend = 0f;
            src.clip = Clip(name);
            src.loop = true;
            src.volume = 0f;
            src.priority = 32;
            // 처음 자리를 흩어 둬서 여러 바탕이 늘 같은 박자로 겹치지 않게
            if (src.clip != null) { src.time = Random.Range(0f, src.clip.length * 0.9f); src.Play(); }
            s_Loops.Add(src);
            return src;
        }

        /// <summary>되풀이하는 소리를 seconds 초에 걸쳐 줄인 뒤 없앤다 (뚝 끊겨 튀지 않게).</summary>
        internal static void LetGo(AudioSource src, float seconds)
        {
            s_Loops.Remove(src);
            if (src != null) s_Leaving.Add(new Fading { Src = src, From = src.volume, Rate = 1f / Mathf.Max(0.05f, seconds), Left = 1f });
        }

        static void FadeLeaving()
        {
            // 지도를 짓느라 한 장면이 길어져도 한 번에 꺼지지 않게 시간을 자른다
            float dt = Mathf.Min(0.05f, Time.unscaledDeltaTime);
            for (int i = s_Leaving.Count - 1; i >= 0; i--)
            {
                var l = s_Leaving[i];
                l.Left -= dt * l.Rate;
                if (l.Src == null || l.Left <= 0f)
                {
                    if (l.Src != null) Object.Destroy(l.Src.gameObject);
                    s_Leaving.RemoveAt(i);
                    continue;
                }
                l.Src.volume = l.From * l.Left;
                s_Leaving[i] = l;
            }
        }

        /// <summary>소리 하나의 가장 큰 값과 소리가 대부분 끝나는 시간 (겹침 크기 어림용).</summary>
        struct ClipInfo { public float Peak, Tau; }

        static readonly Dictionary<AudioClip, ClipInfo> s_Info = new Dictionary<AudioClip, ClipInfo>();

        static ClipInfo Measure(Wave w)
        {
            float peak = 0f; double total = 0;
            var d = w.Data;
            for (int i = 0; i < d.Length; i++) { float a = Mathf.Abs(d[i]); if (a > peak) peak = a; total += a * a; }
            // 힘의 63% 가 나올 때까지의 시간
            double acc = 0, goal = total * 0.63; int k = 0;
            while (k < d.Length && acc < goal) { acc += d[k] * d[k]; k++; }
            return new ClipInfo { Peak = peak, Tau = Mathf.Max(0.03f, (float)k / w.Rate) };
        }

        internal static float PeakOf(AudioClip c) => c != null && s_Info.TryGetValue(c, out var i) ? i.Peak : 0f;

        static Wave AmbienceWave(string name)
        {
            // amb.<이름> (반복 바탕) 또는 amb.<이름>.<갈래> (끼어드는 소리)
            var parts = name.Split('.');
            if (parts.Length == 2) return SfxSynth.Bed(parts[1]);
            return SfxSynth.Event(parts[1], parts.Length > 2 ? int.Parse(parts[2]) : 0);
        }

        static void BuildSome()
        {
            if (s_ToBuild.Count == 0 && s_AmbWanted.Count == 0) return;
            float start = Time.realtimeSinceStartup;
            while ((s_ToBuild.Count > 0 || s_AmbWanted.Count > 0) && (Time.realtimeSinceStartup - start) * 1000f < BuildBudgetMs)
            {
                if (s_ToBuild.Count > 0) Clip(s_ToBuild.Dequeue());
                else BuildAmbience();
            }
        }

        // ── 목소리 ────────────────────────────

        sealed class Voice
        {
            public AudioSource Src;
            public Snd Snd;
            public float Prio, Start;
            public float Base, Amp, Tau;
        }

        // ── 전체 크기 누르기 ──────────────────
        // 총소리·폭발이 한꺼번에 겹치면 합이 1을 넘어 소리가 깨진다.
        // 울리는 소리들의 크기를 어림해 넘칠 것 같으면 모두를 같이 줄이고 천천히 되돌린다.

        static float s_Gain = 1f;

        static float Level(Voice extra)
        {
            float now = Time.unscaledTime, sum = 0f;
            for (int i = 0; i < s_Voices.Count; i++)
            {
                var v = s_Voices[i];
                if (v == extra || v.Src == null || !v.Src.isPlaying) continue;
                sum += v.Amp * Mathf.Exp(-(now - v.Start) / v.Tau);
            }
            if (extra != null) sum += extra.Amp;
            // 환경음 몫
            return sum + LoopLevel + SmallLevel;
        }

        /// <summary>지금 울리는 바탕 소리들이 차지하는 크기의 어림 (<see cref="SfxAmbience"/> 가 적는다).</summary>
        internal static float LoopLevel;
        /// <summary>가까이에서 되풀이하는 작은 소리들의 몫 (<see cref="SmallSoundView"/> 가 적는다).</summary>
        internal static float SmallLevel;

        static float TargetGain(Voice extra)
        {
            float headroom = 0.92f / Mathf.Max(0.05f, GameSettings.MasterVolume);
            float lv = Level(extra);
            return lv > headroom ? headroom / lv : 1f;
        }

        static void ApplyGain(float g)
        {
            s_Gain = g;
            for (int i = 0; i < s_Voices.Count; i++)
            {
                var v = s_Voices[i];
                if (v.Src != null && v.Src.isPlaying) v.Src.volume = Mathf.Min(1f, v.Base * g);
            }
        }

        static readonly List<Voice> s_Voices = new List<Voice>();
        static AudioListener s_Listener;
        static int s_Frame;
        static int s_FrameCount;

        /// <summary>듣는 자리.</summary>
        public static Vector3 EarPos
        {
            get
            {
                if (Ears != null && Ears.gameObject.activeInHierarchy) return Ears.position + Vector3.up * 1.4f;
                var w = RaidWorld.Current;
                if (w != null && w.Player != null) return w.Player.transform.position + Vector3.up * 1.4f;
                var l = Listener;
                return l != null ? l.transform.position : Vector3.zero;
            }
        }

        static AudioListener Listener
        {
            get
            {
                if (s_Listener == null || !s_Listener.isActiveAndEnabled) s_Listener = Object.FindFirstObjectByType<AudioListener>();
                return s_Listener;
            }
        }

        /// <summary>거리에 따른 크기 (ref 안쪽은 그대로, 바깥은 거리에 거의 반비례, max 근처에서 0).</summary>
        public static float Atten(float d, float refDist, float maxDist)
        {
            if (d >= maxDist) return 0f;
            float g = d <= refDist ? 1f : Mathf.Pow(refDist / d, 0.85f);
            float k = Mathf.InverseLerp(maxDist * 0.7f, maxDist, d);
            return g * (1f - k * k * (3f - 2f * k));
        }

        static Voice GetVoice(Snd snd, float prio)
        {
            EnsureBuilt();
            // 같은 소리가 한도를 넘으면 가장 오래된 것을 끊어 쓴다 (빠른 연사)
            int same = 0;
            Voice oldestSame = null, free = null, weakest = null;
            for (int i = 0; i < s_Voices.Count; i++)
            {
                var v = s_Voices[i];
                if (v.Src == null) { s_Voices.RemoveAt(i--); continue; }
                if (!v.Src.isPlaying) { if (free == null) free = v; continue; }
                if (v.Snd == snd)
                {
                    same++;
                    if (oldestSame == null || v.Start < oldestSame.Start) oldestSame = v;
                }
                // 오래 울린 소리일수록 덜 중요하게 본다
                if (weakest == null || Score(v) < Score(weakest)) weakest = v;
            }
            if (same >= snd.Limit && oldestSame != null) return oldestSame;
            if (free != null) return free;
            if (s_Voices.Count < MaxVoices)
            {
                var go = new GameObject("소리");
                go.transform.SetParent(s_Runner.transform, false);
                var a = go.AddComponent<AudioSource>();
                a.playOnAwake = false;
                a.dopplerLevel = 0f;
                // 거리에 따른 크기는 직접 계산한다 (엔진 감쇠는 끈다)
                a.rolloffMode = AudioRolloffMode.Linear;
                a.minDistance = 500f;
                a.maxDistance = 1000f;
                var nv = new Voice { Src = a };
                s_Voices.Add(nv);
                return nv;
            }
            return weakest != null && Score(weakest) < prio ? weakest : null;
        }

        static float Score(Voice v) => v.Prio / (1f + (Time.unscaledTime - v.Start) * 2f);

        /// <summary>
        /// 소리를 낸다. world 가 없으면 화면 소리(가운데). gain 은 거리 감쇠까지 곱한 크기.
        /// pan 은 좌우로 퍼지는 정도 (0 가운데, 1 소리 나는 쪽으로).
        /// 뒤(화면 아래쪽)에서 난 소리는 어둡게 만든 판을 틀고, 건물 안에서 난 소리는 울림을 작게 함께 튼다.
        /// </summary>
        static void Emit(Snd snd, string key, Vector3? world, float gain, float pitch, float pan)
        {
            if (snd == null) return;
            float bus = BusVolume(snd.Bus);
            float vol = gain * snd.Volume * bus * (1f + Random.Range(-snd.VolJitter, snd.VolJitter));
            if (vol < 0.003f) return;
            // 한 프레임에 같은 소리가 너무 많이 겹치지 않게 (산탄 여러 알이 동시에 맞을 때)
            if (Time.frameCount != s_Frame) { s_Frame = Time.frameCount; s_FrameCount = 0; }
            if (++s_FrameCount > 12) return;
            // 주인공 자신의 소리(pan 이 작다)는 앞뒤를 가르지 않는다
            if (world.HasValue && pan >= 0.5f && IsBehind(world.Value)) key = snd.BackKey(key);
            if (!Start(snd, Clip(key), world, vol, pitch, pan) || !world.HasValue || snd.Bus != SfxBus.Effects) return;
            string room = snd.RoomKey;
            if (room.Length == 0) return;
            float echo = EchoAt(world.Value, out float tone);
            // 울림은 방 전체에서 오므로 좌우로 덜 치우친다. 방향은 먼저 나는 원래 소리가 알려 준다
            if (vol * echo >= 0.01f) Start(RoomSnd(room, snd), Clip(room), world, vol * echo, pitch * tone, pan * 0.5f);
        }

        // ── 앞뒤와 실내 ───────────────────────

        static readonly Dictionary<string, Snd> s_Rooms = new Dictionary<string, Snd>();

        /// <summary>울림이 쓰는 소리 종류. 중요도가 낮아 목소리가 모자라면 원래 소리에 자리를 내준다.</summary>
        static Snd RoomSnd(string room, Snd of)
        {
            if (!s_Rooms.TryGetValue(room, out var s)) s_Rooms[room] = s = new Snd(room) { Limit = 3, Priority = of.Priority * 0.25f };
            return s;
        }

        /// <summary>소리가 화면 기준 어느 쪽에서 나는지 (x 오른쪽, y 위쪽 = 앞, 미터).</summary>
        static Vector2 Bearing(Transform listener, Vector3 world)
        {
            Vector3 off = world - EarPos;
            Vector3 right = listener.right; right.y = 0f; right.Normalize();
            return new Vector2(Vector3.Dot(off, right), Vector3.Dot(off, Vector3.Cross(right, Vector3.up)));
        }

        static bool IsBehind(Vector3 world)
        {
            var l = Listener;
            if (l == null) return false;
            var b = Bearing(l.transform, world);
            return SoundSpace.Behind(b.x, b.y);
        }

        static float EchoAt(Vector3 world, out float tone)
        {
            var w = RaidWorld.Current;
            // 출격 중이 아니면 걷는 은신처다 (지붕 있는 방)
            if (w == null) { tone = 1.05f; return 0.8f; }
            Vector3 ear = EarPos;
            return SoundSpace.Echo(w.Map?.Plan, world.x, world.z, ear.x, ear.z, out tone);
        }

        /// <summary>목소리 하나를 골라 튼다. vol 은 설정과 흔들기까지 곱한 크기. 자리가 없으면 거짓.</summary>
        static bool Start(Snd snd, AudioClip clip, Vector3? world, float vol, float pitch, float pan)
        {
            if (clip == null) return false;
            var v = GetVoice(snd, vol * snd.Priority);
            if (v == null) return false;
            var src = v.Src;
            if (src.isPlaying) src.Stop(); // 빼앗아 쓰는 목소리만 멈춘다
            src.clip = clip;
            v.Base = Mathf.Min(1f, vol);
            s_Info.TryGetValue(clip, out var info);
            v.Amp = v.Base * (info.Peak > 0f ? info.Peak : 1f);
            v.Tau = info.Tau > 0f ? info.Tau / Mathf.Max(0.1f, pitch) : 0.2f;
            v.Start = Time.unscaledTime;
            // 넘칠 것 같으면 바로 줄인다 (되돌리기는 Tick 에서 천천히)
            float tg = TargetGain(v);
            if (tg < s_Gain) ApplyGain(tg);
            src.volume = Mathf.Min(1f, v.Base * s_Gain);
            src.pitch = pitch;
            src.loop = false;
            if (world.HasValue) Aim(src, world.Value, pan);
            else src.spatialBlend = 0f;
            src.Play();
            v.Snd = snd;
            v.Prio = vol * snd.Priority;
            return true;
        }

        /// <summary>소리가 세계의 한 자리 쪽에서 들리게 놓는다.</summary>
        internal static void Aim(AudioSource src, Vector3 world, float pan)
        {
            var l = Listener;
            if (l == null) { src.spatialBlend = 0f; return; }
            // 위에서 내려다보는 카메라라 실제 거리 대신 화면 기준 좌우·앞뒤 방향으로 가까이 놓아 위치감만 준다
            var lt = l.transform;
            var b = Bearing(lt, world);
            float x = b.x, z = b.y;
            float h = Mathf.Sqrt(x * x + z * z);
            Vector3 dir = h > 0.01f ? (lt.right * (x / h) + lt.forward * (z / h)) : lt.forward;
            src.transform.position = lt.position + dir * 3f;
            src.spatialBlend = pan * Mathf.SmoothStep(0f, 1f, h / 6f);
        }

        static float PitchOf(Snd s, float pitchJitter) => 1f + Random.Range(-1f, 1f) * (pitchJitter >= 0f ? pitchJitter : s.Pitch);

        /// <summary>세계의 한 자리에서 소리를 낸다 (거리만큼 작아지고 좌우로 들린다).</summary>
        public static void Play(Snd snd, Vector3 pos, float volume = 1f, float pitchJitter = -1f, float maxDistance = -1f)
        {
            if (snd == null) return;
            float d = Vector3.Distance(pos, EarPos);
            float g = Atten(d, snd.Ref, maxDistance > 0f ? maxDistance : snd.Max);
            if (g * volume < 0.004f) return;
            Emit(snd, snd.Pick(), pos, g * volume, PitchOf(snd, pitchJitter), 0.75f);
        }

        /// <summary>화면 소리 (위치 없음).</summary>
        public static void Play2D(Snd snd, float volume = 1f)
        {
            if (snd == null) return;
            // 단추를 누른 소리가 막 났으면 같은 뜻의 딸깍은 겹쳐 내지 않는다
            if (snd == UiClick && Time.unscaledTime - s_LastPress < 0.1f) return;
            if (snd == UiClick) s_LastPress = Time.unscaledTime;
            Emit(snd, snd.Pick(), null, volume, PitchOf(snd, -1f), 0f);
        }

        static float s_LastPress = -1f;

        // ── 예약 ──────────────────────────────

        struct Pending
        {
            public float At;
            public Snd Snd;
            public Vector3 Pos;
            public Transform Follow;
            public float Volume;
            public Gun NeedReload;
            public bool Flat;
        }

        static readonly List<Pending> s_Pending = new List<Pending>();

        /// <summary>delay 초 뒤에 소리를 낸다. follow 가 있으면 그 자리에서, needReload 가 있으면 그 총이 아직 재장전 중일 때만.</summary>
        public static void Later(float delay, Snd snd, Vector3 pos, float volume, Transform follow = null, Gun needReload = null, bool flat = false)
        {
            EnsureBuilt();
            s_Pending.Add(new Pending { At = Time.time + delay, Snd = snd, Pos = pos, Follow = follow, Volume = volume, NeedReload = needReload, Flat = flat });
        }

        internal static void Tick()
        {
            BuildSome();
            FadeLeaving();
            {
                float tg = TargetGain(null);
                float g = tg < s_Gain ? tg : Mathf.MoveTowards(s_Gain, tg, Time.unscaledDeltaTime * 1.5f);
                if (g != s_Gain) ApplyGain(g);
            }
            for (int i = s_Pending.Count - 1; i >= 0; i--)
            {
                var p = s_Pending[i];
                if (Time.time < p.At) continue;
                s_Pending.RemoveAt(i);
                if (p.NeedReload != null && !p.NeedReload.IsReloading) continue;
                if (p.Follow == null && p.Flat) { Play2D(p.Snd, p.Volume); continue; }
                Vector3 at = p.Follow != null ? p.Follow.position : p.Pos;
                if (p.Flat) PlayOwn(p.Snd, at, p.Volume);
                else Play(p.Snd, at, p.Volume);
            }
            // 예약한 물체가 사라졌으면 (장면이 바뀜) 버린다
            if (s_Pending.Count > 64) s_Pending.RemoveRange(0, s_Pending.Count - 64);
        }

        /// <summary>주인공 자신의 소리: 거의 가운데에서 거리 감쇠 없이.</summary>
        static void PlayOwn(Snd snd, Vector3 pos, float volume)
        {
            Emit(snd, snd.Pick(), pos, volume, PitchOf(snd, -1f), 0.25f);
        }

        /// <summary>장면이 바뀔 때: 예약을 비우고 울리던 소리를 멈춘다 (화면 소리는 그대로).</summary>
        public static void StopWorld()
        {
            s_Pending.Clear();
            foreach (var v in s_Voices)
                if (v.Src != null && v.Snd != null && v.Snd.Bus != SfxBus.Ui) v.Src.Stop();
        }

        // ── 바닥 종류 ─────────────────────────

        struct Ground
        {
            public Renderer R;
            public Surf S;
        }

        static readonly List<Ground> s_Ground = new List<Ground>();

        /// <summary>얇은 바닥 상자(도로·흙길·건물 바닥…)를 발소리용으로 등록한다 (질감 칠할 때 부른다).</summary>
        public static void RegisterGround(GameObject go, Surf s)
        {
            if (go == null) return;
            if (s != Surf.Grass && s != Surf.Asphalt && s != Surf.Dirt && s != Surf.Concrete && s != Surf.Wood && s != Surf.Metal) return;
            var r = go.GetComponent<Renderer>();
            if (r == null || r.bounds.size.y > 0.3f) return;
            s_Ground.Add(new Ground { R = r, S = s });
        }

        /// <summary>그 자리 바닥 종류. 겹친 바닥 중 발에 가장 가까운 윗면을 고른다.</summary>
        public static Surf GroundAt(Vector3 p)
        {
            Surf best = DefaultGround;
            float bestTop = float.MinValue;
            for (int i = s_Ground.Count - 1; i >= 0; i--)
            {
                var g = s_Ground[i];
                if (g.R == null) { s_Ground.RemoveAt(i); continue; }
                if (!g.R.gameObject.activeInHierarchy) continue;
                var b = g.R.bounds;
                if (p.x < b.min.x || p.x > b.max.x || p.z < b.min.z || p.z > b.max.z) continue;
                float top = b.max.y;
                if (top > p.y + 0.4f || top < p.y - 0.7f || top <= bestTop) continue;
                bestTop = top;
                best = g.S;
            }
            return best;
        }
    }

    /// <summary>효과음 예약·틈틈이 합성을 매 프레임 돌린다.</summary>
    public sealed class SfxRunner : MonoBehaviour
    {
        void Update() => Sfx.Tick();
    }
}
