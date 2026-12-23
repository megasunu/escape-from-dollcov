using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text;

namespace Dollcov.Core.Appearance
{
    /// <summary>꾸미기 화면의 큰 묶음 (탭).</summary>
    public enum BodyGroup
    {
        Head,
        Upper,
        Lower,
        Skin,
    }

    /// <summary>부위 하나에서 조절할 수 있는 수치.</summary>
    public sealed class BodyParam
    {
        /// <summary>저장 이름. "부위.수치" (예: eyes.size)</summary>
        public string Key;
        public string Name;
        public float Min, Max, Default;
        /// <summary>정해진 칸 중 고르는 수치면 칸 이름 (값은 0, 1, 2 …). 비면 연속 수치.</summary>
        public string[] Labels;

        public float Clamp(float v)
        {
            if (Labels != null) return Math.Max(0, Math.Min(Labels.Length - 1, (float)Math.Round(v)));
            return Math.Max(Min, Math.Min(Max, v));
        }
    }

    /// <summary>몸의 자리 하나 (예: 앞머리). 모양 목록은 BodyDatabase 에 있다.</summary>
    public sealed class BodyRegion
    {
        public string Id;
        public string Name;
        public BodyGroup Group;
        public BodyParam[] Params = new BodyParam[0];
    }

    /// <summary>부위·수치 이름표 모음. 저장 파일과 모드가 이 이름을 쓰므로 바꾸지 않는다.</summary>
    public static class BodyRegions
    {
        // 머리
        public const string Skull = "skull", Face = "face", Eyes = "eyes", Iris = "iris", Lashes = "lashes", Brows = "brows",
            Nose = "nose", Mouth = "mouth", Ears = "ears", HairFront = "hair_front", HairSide = "hair_side", HairBack = "hair_back",
            HairTuft = "hair_tuft", Expression = "expression";
        // 상체
        public const string Neck = "neck", Shoulders = "shoulders", Chest = "chest", Waist = "waist", UpperArm = "upper_arm",
            Forearm = "forearm", Hands = "hands", Nails = "nails";
        // 하체
        public const string Hips = "hips", Thigh = "thigh", Knee = "knee", Calf = "calf", Feet = "feet";
        // 피부·체형
        public const string Build = "build", SkinMat = "skin_mat", Joints = "joints", Blush = "blush", Freckles = "freckles", Marks = "marks";

        static BodyParam P(string key, string name, float min, float max, float def = 1f)
            => new BodyParam { Key = key, Name = name, Min = min, Max = max, Default = def };

        static BodyRegion R(string id, string name, BodyGroup g, params BodyParam[] ps)
            => new BodyRegion { Id = id, Name = name, Group = g, Params = ps };

        public static readonly string[] MarkPlaces = { "볼", "목", "어깨", "손등", "허벅지" };

        /// <summary>모든 부위. 꾸미기 화면은 이 순서대로 보여 준다.</summary>
        public static readonly BodyRegion[] All =
        {
            R(Skull, "두상", BodyGroup.Head, P("skull.size", "크기", 0.95f, 1.05f)),
            R(Face, "얼굴형", BodyGroup.Head, P("face.jaw", "턱 길이", 0.85f, 1.15f), P("face.cheek", "볼 통통함", 0.85f, 1.15f)),
            R(Eyes, "눈", BodyGroup.Head, P("eyes.size", "크기", 0.85f, 1.2f), P("eyes.gap", "간격", 0.9f, 1.12f),
                P("eyes.tilt", "기울기", -12f, 12f, 0f), P("eyes.height", "높이", -0.015f, 0.015f, 0f)),
            R(Iris, "눈동자", BodyGroup.Head),
            R(Lashes, "속눈썹", BodyGroup.Head),
            R(Brows, "눈썹", BodyGroup.Head, P("brows.height", "높이", -0.012f, 0.012f, 0f), P("brows.tilt", "기울기", -15f, 15f, 0f)),
            R(Nose, "코", BodyGroup.Head, P("nose.size", "크기", 0.7f, 1.3f), P("nose.height", "높이", -0.01f, 0.01f, 0f)),
            R(Mouth, "입", BodyGroup.Head, P("mouth.size", "크기", 0.75f, 1.3f), P("mouth.height", "높이", -0.012f, 0.012f, 0f)),
            R(Ears, "귀", BodyGroup.Head, P("ears.size", "크기", 0.8f, 1.25f)),
            R(HairFront, "앞머리", BodyGroup.Head, P("hair_front.length", "길이", 0.8f, 1.3f)),
            R(HairSide, "옆머리", BodyGroup.Head, P("hair_side.length", "길이", 0.8f, 1.3f)),
            R(HairBack, "뒷머리", BodyGroup.Head, P("hair_back.length", "길이", 0.8f, 1.3f), P("hair_back.tie", "묶은 높이", -0.06f, 0.06f, 0f)),
            R(HairTuft, "바보털", BodyGroup.Head),
            R(Expression, "기본 표정", BodyGroup.Head),

            R(Neck, "목", BodyGroup.Upper, P("neck.length", "길이", 0.8f, 1.3f), P("neck.width", "굵기", 0.85f, 1.15f)),
            R(Shoulders, "어깨", BodyGroup.Upper, P("shoulders.width", "폭", 0.92f, 1.08f)),
            R(Chest, "가슴", BodyGroup.Upper, P("chest.size", "크기", 0.9f, 1.12f)),
            R(Waist, "허리", BodyGroup.Upper, P("waist.width", "굵기", 0.85f, 1.12f)),
            R(UpperArm, "위팔", BodyGroup.Upper, P("upper_arm.width", "굵기", 0.85f, 1.2f)),
            R(Forearm, "아래팔", BodyGroup.Upper, P("forearm.width", "굵기", 0.85f, 1.2f)),
            R(Hands, "손", BodyGroup.Upper, P("hands.size", "크기", 0.85f, 1.15f)),
            R(Nails, "손톱", BodyGroup.Upper, P("nails.length", "길이", 0.7f, 1.6f)),

            R(Hips, "골반", BodyGroup.Lower, P("hips.width", "폭", 0.9f, 1.12f)),
            R(Thigh, "허벅지", BodyGroup.Lower, P("thigh.width", "굵기", 0.85f, 1.2f)),
            R(Knee, "무릎", BodyGroup.Lower),
            R(Calf, "종아리", BodyGroup.Lower, P("calf.width", "굵기", 0.85f, 1.2f)),
            R(Feet, "발", BodyGroup.Lower, P("feet.size", "크기", 0.85f, 1.15f)),

            R(Build, "체형", BodyGroup.Skin, P("body.height", "키", 0.95f, 1.05f), P("body.head", "머리 크기", 0.95f, 1.1f),
                P("body.arm", "팔 길이", 0.97f, 1.03f), P("body.leg", "다리 길이", 0.97f, 1.05f)),
            R(SkinMat, "피부 재질", BodyGroup.Skin),
            R(Joints, "관절 표현", BodyGroup.Skin),
            R(Blush, "홍조", BodyGroup.Skin),
            R(Freckles, "주근깨·점", BodyGroup.Skin),
            R(Marks, "표식", BodyGroup.Skin, new BodyParam { Key = "marks.place", Name = "위치", Min = 0, Max = MarkPlaces.Length - 1, Default = 0, Labels = MarkPlaces }),
        };

        public static readonly string[] GroupNames = { "머리", "상체", "하체", "피부·체형" };

        public static BodyRegion Get(string id)
        {
            foreach (var r in All) if (r.Id == id) return r;
            return null;
        }

        public static BodyParam Param(string key)
        {
            foreach (var r in All)
                foreach (var p in r.Params)
                    if (p.Key == key) return p;
            return null;
        }

        public static IEnumerable<BodyRegion> InGroup(BodyGroup g)
        {
            foreach (var r in All) if (r.Group == g) yield return r;
        }
    }

    /// <summary>공용 색 자리 이름표. 값은 0xRRGGBB, -1 은 "따라가기"(눈썹·속눈썹은 머리색, 끝색은 머리색).</summary>
    public static class BodyColors
    {
        public const string Skin = "skin", Hair = "hair", HairTip = "hair_tip", Iris = "iris", Iris2 = "iris2", Sclera = "sclera",
            Lips = "lips", Brow = "brow", Lash = "lash";
        public const int Follow = -1;
    }

    /// <summary>부위에 끼우는 모양 하나.</summary>
    public sealed class BodyShape
    {
        public string Id;
        public string Name;
        public string Region;
        /// <summary>표시: player(플레이어가 고를 수 있음), enemy(적이 쓸 수 있음), locked(아직 잠김).</summary>
        public List<string> Tags = new List<string> { "player", "enemy" };

        public bool Has(string tag) => Tags != null && Tags.Contains(tag);
    }

    /// <summary>이름과 이름표만 있는 목록 항목 (손톱 무늬, 마감, 장식).</summary>
    public sealed class NamedOption
    {
        public string Id;
        public string Name;
    }

    /// <summary>손톱 하나의 꾸밈.</summary>
    public sealed class NailArt
    {
        /// <summary>매니큐어 바탕색. -1 이면 칠하지 않은 맨 손톱.</summary>
        public int Base = -1;
        public string Pattern = "solid";
        public int PatternColor = 0xFFFFFF;
        public string Finish = "gloss";
        /// <summary>붙이는 장식. 비면 없음.</summary>
        public string Charm = "";

        public NailArt Clone() => (NailArt)MemberwiseClone();

        public bool SameAs(NailArt o) => o != null && Base == o.Base && Pattern == o.Pattern && PatternColor == o.PatternColor && Finish == o.Finish && Charm == o.Charm;
    }

    /// <summary>눈동자 한 쪽.</summary>
    public sealed class IrisLook
    {
        public int Color;
        public int Color2;
        /// <summary>눈동자 무늬 모양 (iris 부위의 모양 아이디).</summary>
        public string Pattern;

        public IrisLook Clone() => (IrisLook)MemberwiseClone();
    }

    /// <summary>
    /// 한 캐릭터의 완성된 육체. 저장 파일에는 글자 한 줄(ToText)로 들어간다.
    /// 의상·장신구는 여기 넣지 않는다.
    /// </summary>
    public sealed class BodyPreset
    {
        public const int FingerCount = 10;
        public static readonly string[] HandNames = { "왼손", "오른손" };
        public static readonly string[] FingerNames = { "엄지", "검지", "중지", "약지", "소지" };

        public readonly Dictionary<string, string> Shapes = new Dictionary<string, string>();
        public readonly Dictionary<string, float> Params = new Dictionary<string, float>();
        public readonly Dictionary<string, int> Colors = new Dictionary<string, int>();
        /// <summary>오드아이: 켜면 오른쪽 눈동자를 따로 쓴다.</summary>
        public bool OddEye;
        /// <summary>오른쪽 눈동자. OddEye 가 꺼져 있으면 null.</summary>
        public IrisLook IrisRight;
        /// <summary>손가락마다 손톱 꾸밈. 0~4 왼손 엄지~소지, 5~9 오른손 엄지~소지.</summary>
        public readonly NailArt[] Nails = new NailArt[FingerCount];

        public BodyPreset()
        {
            for (int i = 0; i < FingerCount; i++) Nails[i] = new NailArt();
        }

        public static int Finger(int hand, int finger) => hand * 5 + finger;

        // ── 읽기 ─────────────────────────────

        /// <summary>그 부위의 모양. 없거나 지워진 모양이면 부위 기본 모양.</summary>
        public string Shape(string region)
        {
            if (Shapes.TryGetValue(region, out var id) && BodyDatabase.Get(id) != null) return id;
            return BodyDatabase.DefaultShape(region)?.Id;
        }

        public float Param(string key)
        {
            var def = BodyRegions.Param(key);
            if (Params.TryGetValue(key, out float v)) return def != null ? def.Clamp(v) : v;
            return def != null ? def.Default : 1f;
        }

        public int Color(string slot, int fallback)
        {
            return Colors.TryGetValue(slot, out int c) && c >= 0 ? c : fallback;
        }

        public int HairColor => Color(BodyColors.Hair, 0xFAA8C7);
        public int HairTipColor => Color(BodyColors.HairTip, HairColor);
        public int BrowColor => Color(BodyColors.Brow, HairColor);
        public int LashColor => Color(BodyColors.Lash, Darken(HairColor, 0.55f));

        public IrisLook IrisLeft => new IrisLook
        {
            Color = Color(BodyColors.Iris, 0x4C8CF2),
            Color2 = Color(BodyColors.Iris2, Darken(Color(BodyColors.Iris, 0x4C8CF2), 0.5f)),
            Pattern = Shape(BodyRegions.Iris),
        };

        /// <summary>오른쪽 눈동자. 오드아이가 꺼져 있으면 왼쪽과 같다.</summary>
        public IrisLook IrisRightEffective => OddEye && IrisRight != null ? IrisRight : IrisLeft;

        // ── 바꾸기 ─────────────────────────────

        public void SetShape(string region, string id) => Shapes[region] = id;

        public void SetParam(string key, float v)
        {
            var def = BodyRegions.Param(key);
            Params[key] = def != null ? def.Clamp(v) : v;
        }

        /// <summary>오드아이 켜기/끄기. 켜면 오른쪽이 왼쪽을 복사해서 시작하고, 끄면 오른쪽 값은 지운다.</summary>
        public void SetOddEye(bool on)
        {
            if (on && !OddEye) IrisRight = IrisLeft;
            if (!on) IrisRight = null;
            OddEye = on;
        }

        /// <summary>오드아이일 때 왼쪽과 오른쪽 눈동자를 맞바꾼다.</summary>
        public void SwapIris()
        {
            if (!OddEye || IrisRight == null) return;
            var left = IrisLeft;
            Colors[BodyColors.Iris] = IrisRight.Color;
            Colors[BodyColors.Iris2] = IrisRight.Color2;
            Shapes[BodyRegions.Iris] = IrisRight.Pattern;
            IrisRight = left;
        }

        /// <summary>한쪽 눈동자를 바꾼다. side 0 = 왼쪽(오드아이가 꺼져 있으면 양쪽), 1 = 오른쪽.</summary>
        public void SetIris(int side, int? color = null, int? color2 = null, string pattern = null)
        {
            if (side == 1 && OddEye)
            {
                if (IrisRight == null) IrisRight = IrisLeft;
                if (color.HasValue) IrisRight.Color = color.Value;
                if (color2.HasValue) IrisRight.Color2 = color2.Value;
                if (pattern != null) IrisRight.Pattern = pattern;
                return;
            }
            if (color.HasValue) Colors[BodyColors.Iris] = color.Value;
            if (color2.HasValue) Colors[BodyColors.Iris2] = color2.Value;
            if (pattern != null) Shapes[BodyRegions.Iris] = pattern;
        }

        public void PaintAll(NailArt art)
        {
            for (int i = 0; i < FingerCount; i++) Nails[i] = art.Clone();
        }

        public void PaintHand(int hand, NailArt art)
        {
            for (int f = 0; f < 5; f++) Nails[Finger(hand, f)] = art.Clone();
        }

        /// <summary>한 손의 꾸밈을 반대 손 같은 손가락에 거울처럼 복사한다.</summary>
        public void MirrorNails(int fromHand)
        {
            int to = 1 - fromHand;
            for (int f = 0; f < 5; f++) Nails[Finger(to, f)] = Nails[Finger(fromHand, f)].Clone();
        }

        /// <summary>완성형 외형 이름표 (AvatarDatabase). 비면 자작 캐릭터. 꾸민 육체는 그대로 남아 있어 언제든 돌아갈 수 있다.</summary>
        public string Avatar = "";

        public BodyPreset Clone() => Parse(ToText());

        // ── 적 식별 규칙 ─────────────────────────────

        static bool IsReddish(int rgb)
        {
            float r = ((rgb >> 16) & 255) / 255f, g = ((rgb >> 8) & 255) / 255f, b = (rgb & 255) / 255f;
            return r > 0.6f && g < 0.42f && b < 0.42f;
        }

        public bool HasRedGlowEye
        {
            get
            {
                var l = IrisLeft;
                var r = IrisRightEffective;
                return (l.Pattern == "glow" && IsReddish(l.Color)) || (r.Pattern == "glow" && IsReddish(r.Color));
            }
        }

        public bool HasPorcelainSkin => Shape(BodyRegions.SkinMat) == "porcelain";
        public bool HasBallJoints => Shape(BodyRegions.Joints) == "ball" || Shape(BodyRegions.Knee) == "knee_ball";

        /// <summary>적의 상징 (붉게 빛나는 눈, 도자기 피부, 구체 관절) 중 몇 개를 가졌나.</summary>
        public int EnemyMarks => (HasRedGlowEye ? 1 : 0) + (HasPorcelainSkin ? 1 : 0) + (HasBallJoints ? 1 : 0);

        /// <summary>플레이어가 쓸 수 없는 조합이면 이유를, 괜찮으면 null.</summary>
        public string PlayerViolation()
        {
            if (EnemyMarks >= 2) return "붉게 빛나는 눈·도자기 피부·구체 관절은 적의 상징이라 둘 이상 함께 고를 수 없습니다";
            foreach (var kv in Shapes)
            {
                var s = BodyDatabase.Get(kv.Value);
                if (s != null && !s.Has("player")) return "'" + s.Name + "' 은(는) 적 전용 모양입니다";
            }
            if (OddEye && IrisRight != null)
            {
                var s = BodyDatabase.Get(IrisRight.Pattern);
                if (s != null && !s.Has("player")) return "'" + s.Name + "' 은(는) 적 전용 모양입니다";
            }
            return null;
        }

        // ── 저장 글자 ─────────────────────────────
        // 형식: 칸;칸;칸 … 각 칸은 "이름=값".
        //   s.부위=모양  p.수치=숫자  c.색자리=RRGGBB(또는 -1)  odd=1  ir=색,둘째색,무늬  n0~n9=바탕,무늬,무늬색,마감,장식  av=완성형 외형

        static string Hex(int c) => c < 0 ? "-1" : c.ToString("X6", CultureInfo.InvariantCulture);

        static int ReadColor(string s, int fallback)
        {
            s = (s ?? "").Trim();
            if (s == "-1") return -1;
            return int.TryParse(s, NumberStyles.HexNumber, CultureInfo.InvariantCulture, out int v) ? v : fallback;
        }

        public string ToText()
        {
            var sb = new StringBuilder();
            void Add(string k, string v) { if (sb.Length > 0) sb.Append(';'); sb.Append(k).Append('=').Append(v); }
            if (!string.IsNullOrEmpty(Avatar)) Add("av", Avatar);
            foreach (var kv in Sorted(Shapes)) Add("s." + kv.Key, kv.Value);
            foreach (var kv in Sorted(Params)) Add("p." + kv.Key, kv.Value.ToString("0.###", CultureInfo.InvariantCulture));
            foreach (var kv in Sorted(Colors)) Add("c." + kv.Key, Hex(kv.Value));
            if (OddEye && IrisRight != null) { Add("odd", "1"); Add("ir", Hex(IrisRight.Color) + "," + Hex(IrisRight.Color2) + "," + IrisRight.Pattern); }
            for (int i = 0; i < FingerCount; i++)
            {
                var n = Nails[i];
                if (n.Base < 0 && string.IsNullOrEmpty(n.Charm)) continue;
                Add("n" + i, Hex(n.Base) + "," + n.Pattern + "," + Hex(n.PatternColor) + "," + n.Finish + "," + n.Charm);
            }
            return sb.ToString();
        }

        /// <summary>
        /// 저장 글(<see cref="ToText"/>)이 같으면 같은 수. 글을 만들지 않고 바뀌었는지 볼 때 쓴다 (매 프레임 비교용).
        /// 수치는 저장 글처럼 소수 셋째 자리까지만 본다.
        /// </summary>
        public long Fingerprint()
        {
            // 사전은 순서가 정해져 있지 않으므로 항목마다 섞은 값을 더한다 (순서와 상관없는 합)
            long h = string.IsNullOrEmpty(Avatar) ? 0 : Mix(5, Str(Avatar), 0);
            foreach (var kv in Shapes) h += Mix(1, Str(kv.Key), Str(kv.Value));
            foreach (var kv in Params) h += Mix(2, Str(kv.Key), (long)System.Math.Round(kv.Value * 1000.0));
            foreach (var kv in Colors) h += Mix(3, Str(kv.Key), kv.Value);
            if (OddEye && IrisRight != null) h += Mix(4, IrisRight.Color, (long)IrisRight.Color2 * 31 + Str(IrisRight.Pattern));
            for (int i = 0; i < FingerCount; i++)
            {
                var n = Nails[i];
                if (n.Base < 0 && string.IsNullOrEmpty(n.Charm)) continue;
                h += Mix(10 + i, (long)n.Base * 131 + n.PatternColor, Str(n.Pattern) * 7 + Str(n.Finish) * 3 + Str(n.Charm));
            }
            return h;
        }

        static long Str(string s)
        {
            if (s == null) return 0;
            ulong h = 14695981039346656037UL;
            for (int i = 0; i < s.Length; i++) { h ^= s[i]; h *= 1099511628211UL; }
            return (long)h;
        }

        static long Mix(long tag, long a, long b)
        {
            ulong x = unchecked((ulong)tag * 0x9E3779B97F4A7C15UL) ^ (ulong)a;
            x ^= x >> 33; x *= 0xff51afd7ed558ccdUL; x ^= x >> 33;
            x += (ulong)b * 0xc4ceb9fe1a85ec53UL;
            x ^= x >> 29; x *= 0xc4ceb9fe1a85ec53UL; x ^= x >> 32;
            return (long)x;
        }

        static List<KeyValuePair<string, T>> Sorted<T>(Dictionary<string, T> d)
        {
            var l = new List<KeyValuePair<string, T>>(d);
            l.Sort((a, b) => string.CompareOrdinal(a.Key, b.Key));
            return l;
        }

        /// <summary>저장 글자를 읽는다. 모르는 칸은 건너뛴다.</summary>
        public static BodyPreset Parse(string text)
        {
            var p = new BodyPreset();
            if (string.IsNullOrEmpty(text)) return p;
            foreach (var piece in text.Split(';'))
            {
                int eq = piece.IndexOf('=');
                if (eq <= 0) continue;
                string k = piece.Substring(0, eq).Trim(), v = piece.Substring(eq + 1).Trim();
                if (k == "av") p.Avatar = v;
                else if (k.StartsWith("s.")) p.Shapes[k.Substring(2)] = v;
                else if (k.StartsWith("p."))
                {
                    if (float.TryParse(v, NumberStyles.Float, CultureInfo.InvariantCulture, out float f)) p.SetParam(k.Substring(2), f);
                }
                else if (k.StartsWith("c.")) p.Colors[k.Substring(2)] = ReadColor(v, -1);
                else if (k == "odd") p.OddEye = v == "1";
                else if (k == "ir")
                {
                    var a = v.Split(',');
                    if (a.Length >= 3) p.IrisRight = new IrisLook { Color = ReadColor(a[0], 0x4C8CF2), Color2 = ReadColor(a[1], 0x264679), Pattern = a[2] };
                }
                else if (k.Length >= 2 && k[0] == 'n' && int.TryParse(k.Substring(1), out int idx) && idx >= 0 && idx < FingerCount)
                {
                    var a = v.Split(',');
                    if (a.Length >= 5)
                        p.Nails[idx] = new NailArt { Base = ReadColor(a[0], -1), Pattern = a[1], PatternColor = ReadColor(a[2], 0xFFFFFF), Finish = a[3], Charm = a[4] };
                }
            }
            if (p.OddEye && p.IrisRight == null) p.IrisRight = p.IrisLeft;
            if (!p.OddEye) p.IrisRight = null;
            return p;
        }

        public static int Darken(int rgb, float k)
        {
            int r = (int)(((rgb >> 16) & 255) * k), g = (int)(((rgb >> 8) & 255) * k), b = (int)((rgb & 255) * k);
            return (r << 16) | (g << 8) | b;
        }

        // ── 예전 저장 파일 ─────────────────────────────

        /// <summary>예전 머리 모양 번호 (양갈래, 포니테일, 단발, 긴 생머리, 똥머리) → 뒷머리 모양.</summary>
        public static readonly string[] LegacyHairBack = { "twin", "pony", "bob", "long", "buns" };

        /// <summary>예전 저장 파일의 순서 번호를 육체로 바꾼다.</summary>
        public static BodyPreset FromLegacy(int hairColorIndex, int hairStyleIndex, int eyeColorIndex)
        {
            var p = PlayerDefault();
            var hair = LookDatabase.Colors(LookSlot.Hair);
            if (hair.Count > 0) p.Colors[BodyColors.Hair] = hair[Math.Abs(hairColorIndex) % hair.Count].Rgb;
            var eyes = LookDatabase.Colors(LookSlot.Eyes);
            if (eyes.Count > 0) p.Colors[BodyColors.Iris] = eyes[Math.Abs(eyeColorIndex) % eyes.Count].Rgb;
            p.Shapes[BodyRegions.HairBack] = LegacyHairBack[Math.Abs(hairStyleIndex) % LegacyHairBack.Length];
            return p;
        }

        /// <summary>새 대원의 기본 육체 (지금까지의 기본 모습과 같게).</summary>
        public static BodyPreset PlayerDefault()
        {
            var p = new BodyPreset();
            p.Colors[BodyColors.Skin] = 0xFFE3D1;
            p.Colors[BodyColors.Hair] = 0xFAA8C7;
            p.Colors[BodyColors.Iris] = 0x4C8CF2;
            p.Colors[BodyColors.Sclera] = 0xFFFFFF;
            p.Colors[BodyColors.Lips] = 0xD9727F;
            p.Shapes[BodyRegions.HairBack] = "twin";
            p.Shapes[BodyRegions.SkinMat] = "human";
            return p;
        }
    }

    /// <summary>
    /// 적이 육체를 뽑는 규칙. 모드에서 고치기 쉽도록 목록은 글자로 적는다.
    ///   Fixed[부위]      = 모양
    ///   Pools[부위]      = "모양:가중치, 모양:가중치"
    ///   ColorPools[색자리] = "#RRGGBB, #RRGGBB"
    ///   ParamPools[수치]  = "최소~최대"
    /// </summary>
    public sealed class BodyRule
    {
        public Dictionary<string, string> Fixed = new Dictionary<string, string>();
        public Dictionary<string, string> Pools = new Dictionary<string, string>();
        public Dictionary<string, string> ColorPools = new Dictionary<string, string>();
        public Dictionary<string, string> ParamPools = new Dictionary<string, string>();
        /// <summary>오드아이 오른쪽 눈동자를 고정한다 ("색,둘째색,무늬"). 비면 오드아이 아님.</summary>
        public string RightIris = "";

        public BodyPreset Roll(Random rng)
        {
            var p = new BodyPreset();
            foreach (var kv in Pools)
            {
                string pick = PickWeighted(kv.Value, rng);
                if (pick != null) p.Shapes[kv.Key] = pick;
            }
            foreach (var kv in ColorPools)
            {
                var list = new List<int>();
                foreach (var s in kv.Value.Split(','))
                {
                    string t = s.Trim().TrimStart('#');
                    if (int.TryParse(t, NumberStyles.HexNumber, CultureInfo.InvariantCulture, out int c)) list.Add(c);
                }
                if (list.Count > 0) p.Colors[kv.Key] = list[rng.Next(list.Count)];
            }
            foreach (var kv in ParamPools)
            {
                var a = kv.Value.Split('~');
                if (a.Length == 2 && float.TryParse(a[0].Trim(), NumberStyles.Float, CultureInfo.InvariantCulture, out float lo)
                    && float.TryParse(a[1].Trim(), NumberStyles.Float, CultureInfo.InvariantCulture, out float hi))
                    p.SetParam(kv.Key, lo + (float)rng.NextDouble() * (hi - lo));
            }
            foreach (var kv in Fixed) p.Shapes[kv.Key] = kv.Value;
            if (!string.IsNullOrEmpty(RightIris))
            {
                var a = RightIris.Split(',');
                if (a.Length >= 3)
                {
                    p.SetOddEye(true);
                    p.IrisRight = new IrisLook
                    {
                        Color = int.TryParse(a[0].Trim().TrimStart('#'), NumberStyles.HexNumber, CultureInfo.InvariantCulture, out int c1) ? c1 : 0xFF2619,
                        Color2 = int.TryParse(a[1].Trim().TrimStart('#'), NumberStyles.HexNumber, CultureInfo.InvariantCulture, out int c2) ? c2 : 0x400000,
                        Pattern = a[2].Trim(),
                    };
                }
            }
            return p;
        }

        static string PickWeighted(string text, Random rng)
        {
            var ids = new List<string>();
            var ws = new List<int>();
            int total = 0;
            foreach (var s in (text ?? "").Split(','))
            {
                var t = s.Trim();
                if (t.Length == 0) continue;
                int colon = t.LastIndexOf(':');
                int w = 1;
                string id = t;
                if (colon > 0 && int.TryParse(t.Substring(colon + 1).Trim(), out int pw)) { w = Math.Max(0, pw); id = t.Substring(0, colon).Trim(); }
                ids.Add(id);
                ws.Add(w);
                total += w;
            }
            if (total <= 0) return ids.Count > 0 ? ids[0] : null;
            int r = rng.Next(total);
            for (int i = 0; i < ids.Count; i++)
            {
                if (r < ws[i]) return ids[i];
                r -= ws[i];
            }
            return ids[ids.Count - 1];
        }
    }

    /// <summary>육체 모양과 손톱 꾸밈 목록 등록부. 목록은 Data/Appearance/BaseBody 에 있다.</summary>
    public static class BodyDatabase
    {
        static readonly List<BodyShape> s_Shapes = new List<BodyShape>();
        static readonly Dictionary<string, List<NamedOption>> s_Options = new Dictionary<string, List<NamedOption>>();

        public const string NailPatterns = "nail_patterns", NailFinishes = "nail_finishes", NailCharms = "nail_charms";

        public static int Version { get; private set; }

        public static IReadOnlyList<BodyShape> All => s_Shapes;

        public static BodyShape Get(string id)
        {
            if (id == null) return null;
            foreach (var s in s_Shapes) if (s.Id == id) return s;
            return null;
        }

        public static void Register(BodyShape s)
        {
            Registry.Put(s_Shapes, s, x => x.Id);
            Version++;
        }

        public static bool Remove(string id)
        {
            int n = s_Shapes.RemoveAll(s => s.Id == id);
            Version++;
            return n > 0;
        }

        /// <summary>부위의 모양 목록. forPlayer 면 플레이어가 고를 수 있는 것만.</summary>
        public static List<BodyShape> ShapesOf(string region, bool forPlayer)
        {
            var l = new List<BodyShape>();
            foreach (var s in s_Shapes)
                if (s.Region == region && (!forPlayer || s.Has("player"))) l.Add(s);
            return l;
        }

        /// <summary>부위의 첫 모양이 기본 모양이다.</summary>
        public static BodyShape DefaultShape(string region)
        {
            foreach (var s in s_Shapes) if (s.Region == region) return s;
            return null;
        }

        public static List<NamedOption> Options(string table)
        {
            if (!s_Options.TryGetValue(table, out var l)) s_Options[table] = l = new List<NamedOption>();
            return l;
        }

        public static NamedOption Option(string table, string id)
        {
            foreach (var o in Options(table)) if (o.Id == id) return o;
            return null;
        }

        public static void RegisterOption(string table, NamedOption o)
        {
            Registry.Put(Options(table), o, x => x.Id);
            Version++;
        }

        public static bool RemoveOption(string table, string id)
        {
            int n = Options(table).RemoveAll(o => o.Id == id);
            Version++;
            return n > 0;
        }

        public static void Clear()
        {
            s_Shapes.Clear();
            s_Options.Clear();
            Version++;
        }
    }
}
