using System;
using System.Collections.Generic;

namespace Dollcov.Core.Progress
{
    /// <summary>바깥벽에 붙는 장식의 갈래.</summary>
    public enum FacadeKind
    {
        /// <summary>벽에 붙인 간판</summary>
        Sign,
        /// <summary>길 쪽으로 내민 세로 간판</summary>
        Blade,
        /// <summary>벽에 바로 칠한 글자</summary>
        Stencil,
        /// <summary>벽보 여러 장</summary>
        Poster,
        /// <summary>경고판</summary>
        Notice,
        /// <summary>낙서</summary>
        Graffiti,
        /// <summary>금</summary>
        Crack,
        /// <summary>벗겨진 칠</summary>
        Peel,
        /// <summary>흘러내린 물때와 녹물</summary>
        Stain,
        /// <summary>벽을 타는 배관</summary>
        Pipes,
        /// <summary>환풍구</summary>
        Vent,
        /// <summary>지붕까지 오르는 네모난 풍관</summary>
        Duct,
        /// <summary>지붕에 오르는 사다리</summary>
        Ladder,
        /// <summary>높은 벽의 바깥 계단</summary>
        FireStair,
        Ivy,
        /// <summary>얼어붙은 배관에 달린 고드름</summary>
        Icicles,
        /// <summary>벽 아래에서 번져 오른 서리와 쌓인 눈</summary>
        Frost,
        /// <summary>냉방기 바깥 기계</summary>
        Cooler,
        /// <summary>벽에 난 구멍을 막은 판자</summary>
        Planks,
        /// <summary>창 위의 얕은 차양</summary>
        Hood,
        /// <summary>덩굴장미를 올린 나무 격자</summary>
        Trellis,
        /// <summary>널어 둔 그물</summary>
        Net,
        /// <summary>물에 잠겼던 자국</summary>
        Tide,
        /// <summary>문패와 우편함</summary>
        Plate,
        /// <summary>늘어진 전선</summary>
        Cable,
        /// <summary>세로로 건 깃발 천</summary>
        Banner,
    }

    /// <summary>벽 위의 네모. 좌표는 밖에서 벽을 볼 때 벽 가운데에서 오른쪽(U)과 땅에서의 높이(Y).</summary>
    public readonly struct FacadeRect
    {
        public readonly float U0, Y0, U1, Y1;
        public FacadeRect(float u0, float y0, float u1, float y1) { U0 = u0; Y0 = y0; U1 = u1; Y1 = y1; }
        public static FacadeRect At(float u, float y, float w, float h) => new FacadeRect(u - w * 0.5f, y - h * 0.5f, u + w * 0.5f, y + h * 0.5f);
        public bool Hits(FacadeRect o) => U0 < o.U1 && U1 > o.U0 && Y0 < o.Y1 && Y1 > o.Y0;
    }

    /// <summary>장식 하나: 차지하는 네모, 벽에서 튀어나온 거리, 모양을 가르는 씨앗, 글.</summary>
    public sealed class FacadeMark
    {
        public FacadeKind Kind;
        public float U, Y, W, H, Deep;
        public int Seed;
        public string Text;
        public FacadeRect Rect => FacadeRect.At(U, Y, W, H);
        /// <summary>이웃한 것과 견줄 모양 번호.</summary>
        public int Variant => Seed % 5;
    }

    /// <summary>밤에 불빛이 비치는 창.</summary>
    public readonly struct FacadeGlow
    {
        public readonly float U, Y, W, H, Power;
        public readonly int Tone;
        public FacadeGlow(float u, float y, float w, float h, float power, int tone) { U = u; Y = y; W = w; H = h; Power = power; Tone = tone; }
    }

    /// <summary>꾸밀 바깥벽 한 토막 (문 사이의 막힌 구간).</summary>
    public sealed class FacadeWall
    {
        public PlanBuilding Of;
        public MapLayout Place;
        public bool Snow;
        public float Len, Height;
        /// <summary>널이나 함석으로 두른 벽: 회벽이 벗겨지거나 금이 가지 않는다 (작은 집의 HouseRules 가 켠다).</summary>
        public bool Planked;
        /// <summary>1 보통 창, 2 높이 달린 띠 창, 0 창 없음 (RaidWorld.WallWindows 와 같은 뜻).</summary>
        public int Windows;
        /// <summary>왼쪽·오른쪽 끝이 문인지 (아니면 건물 모서리).</summary>
        public bool DoorLeft, DoorRight;
        /// <summary>벽 바깥에 트인 거리. 좁은 골목이면 튀어나온 것을 달지 않는다.</summary>
        public float Room = 9f;
        /// <summary>칸막이가 만나 창을 내지 않는 자리 (U 와 벽에서 떨어진 거리).</summary>
        public readonly List<(float u, float off)> Blind = new List<(float, float)>();
        /// <summary>이미 다른 것이 차지한 네모: 먼저 단 꾸밈, 벽 앞의 상자와 가구.</summary>
        public readonly List<FacadeRect> Taken = new List<FacadeRect>();

        List<FacadeRect> m_Panes;

        /// <summary>유리 자리. 게임에서 창을 내는 셈(RaidWorld.WallWindows)과 같다.</summary>
        public List<FacadeRect> Panes()
        {
            if (m_Panes != null) return m_Panes;
            m_Panes = new List<FacadeRect>();
            bool strip = Windows == 2;
            if (Windows == 0 || !strip && Height < 2.8f) return m_Panes;
            float ww = strip ? 2.6f : 1.15f, wh = strip ? (Height >= 4.5f ? 1f : 0.7f) : 1.2f, bottom = strip ? Height - wh - (Height >= 4.5f ? 0.6f : 0.5f) : 0.95f, spacing = strip ? 4.6f : 3.3f;
            int n = (int)Math.Floor((Len - 0.8f) / spacing);
            if (n < 1 && Len >= ww + 1.2f) n = 1;
            if (n < 1) return m_Panes;
            ww = Math.Min(ww, Len / n - 0.9f);
            if (ww < 0.7f) return m_Panes;
            for (int i = 0; i < n; i++)
            {
                float u = -Len * 0.5f + Len * (i + 0.5f) / n;
                bool skip = false;
                foreach (var p in Blind) if (Math.Sqrt((p.u - u) * (p.u - u) + p.off * p.off) < ww * 0.5f + 0.5f) skip = true;
                if (!skip) m_Panes.Add(FacadeRect.At(u, bottom + wh * 0.5f, ww, wh));
            }
            return m_Panes;
        }
    }

    /// <summary>한 건물의 벽들을 꾸미는 동안 이어 쓰는 것: 이미 단 간판 수와 갈래마다 쓴 횟수.</summary>
    public sealed class FacadeState
    {
        public int Signs, Glows, Serial;
        public readonly Dictionary<FacadeKind, int> Used = new Dictionary<FacadeKind, int>();
        public readonly HashSet<string> Words = new HashSet<string>();
    }

    /// <summary>
    /// 바깥벽 장식의 자리 정하기. 충돌체가 없는 겉모습뿐이고 설계도의 목록을 바꾸지 않는다.
    /// 창과 문, 벽 앞의 상자를 가리지 않는 자리만 고르고, 건물의 쓰임새와 지도의 성격에 따라 다른 것을 단다.
    /// </summary>
    public static class FacadeRules
    {
        /// <summary>이보다 튀어나온 것은 창 바로 위에도, 사람이 걷는 높이에도 달지 않는다 (위에서 내려다보면 아래를 가린다).</summary>
        public const float Shallow = 0.32f, Overhead = 2.25f;
        /// <summary>문 둘레에는 차양·문등·현관 지붕이 있다.</summary>
        public const float DoorMargin = 1.1f;
        /// <summary>켜진 창의 세기. 등 둘레 빛무리(0.9)의 절반도 안 된다.</summary>
        public const float GlowMax = 0.4f;

        public static bool Homely(PlanLook k) => k == PlanLook.CreamHouse || k == PlanLook.BlueHouse || k == PlanLook.GreenHouse || k == PlanLook.Villa || k == PlanLook.Cabin || k == PlanLook.Manor;
        public static bool Works(PlanLook k) => k == PlanLook.Factory || k == PlanLook.Metal;
        static bool Civic(PlanLook k) => k == PlanLook.Stone || k == PlanLook.Chapel || k == PlanLook.Glass;

        /// <summary>창과 창틀, 창에 달린 것(덧창·꽃 상자·천 차양)까지 비워 둘 네모.</summary>
        public static FacadeRect Around(FacadeRect p, FacadeWall w)
        {
            if (w.Windows == 2) return new FacadeRect(p.U0 - 0.2f, p.Y0 - 0.14f, p.U1 + 0.2f, p.Y1 + 0.16f);
            var look = w.Of.Look;
            if (Homely(look)) return new FacadeRect(p.U0 - 0.52f, p.Y0 - 0.3f, p.U1 + 0.52f, p.Y1 + 0.13f);
            if (look == PlanLook.Shop || look == PlanLook.Hotel) return new FacadeRect(Math.Min(p.U0 - 0.2f, (p.U0 + p.U1) * 0.5f - 0.84f), p.Y0 - 0.14f, Math.Max(p.U1 + 0.2f, (p.U0 + p.U1) * 0.5f + 0.84f), 2.62f);
            return new FacadeRect(p.U0 - 0.2f, p.Y0 - 0.14f, p.U1 + 0.2f, p.Y1 + 0.13f);
        }

        // ── 지도와 쓰임새에 따른 비중 ─────────────────────

        static readonly Dictionary<MapLayout, (FacadeKind, int)[]> s_Mix = new Dictionary<MapLayout, (FacadeKind, int)[]>
        {
            [MapLayout.Factory] = new[] { (FacadeKind.Pipes, 22), (FacadeKind.Vent, 14), (FacadeKind.Stain, 14), (FacadeKind.Notice, 11), (FacadeKind.Stencil, 9), (FacadeKind.Ladder, 8), (FacadeKind.Duct, 9), (FacadeKind.Crack, 8), (FacadeKind.Peel, 7), (FacadeKind.Cable, 8), (FacadeKind.FireStair, 8), (FacadeKind.Graffiti, 3), (FacadeKind.Cooler, 5) },
            [MapLayout.Port] = new[] { (FacadeKind.Stain, 20), (FacadeKind.Pipes, 14), (FacadeKind.Stencil, 13), (FacadeKind.Net, 12), (FacadeKind.Notice, 9), (FacadeKind.Peel, 9), (FacadeKind.Vent, 8), (FacadeKind.Ladder, 8), (FacadeKind.Cable, 6), (FacadeKind.FireStair, 6), (FacadeKind.Graffiti, 4) },
            [MapLayout.Hospital] = new[] { (FacadeKind.Peel, 18), (FacadeKind.Crack, 14), (FacadeKind.Cooler, 12), (FacadeKind.Pipes, 12), (FacadeKind.Notice, 11), (FacadeKind.Vent, 10), (FacadeKind.Poster, 8), (FacadeKind.Stain, 9), (FacadeKind.Ivy, 7), (FacadeKind.FireStair, 5), (FacadeKind.Graffiti, 3) },
            [MapLayout.Residential] = new[] { (FacadeKind.Poster, 15), (FacadeKind.Graffiti, 14), (FacadeKind.Ivy, 13), (FacadeKind.Crack, 10), (FacadeKind.Hood, 11), (FacadeKind.Cooler, 8), (FacadeKind.Pipes, 9), (FacadeKind.Peel, 9), (FacadeKind.Trellis, 7), (FacadeKind.Cable, 5), (FacadeKind.Vent, 4), (FacadeKind.Planks, 5) },
            [MapLayout.Downtown] = new[] { (FacadeKind.Poster, 19), (FacadeKind.Graffiti, 13), (FacadeKind.Cooler, 13), (FacadeKind.Blade, 15), (FacadeKind.FireStair, 13), (FacadeKind.Duct, 8), (FacadeKind.Cable, 9), (FacadeKind.Vent, 7), (FacadeKind.Banner, 8), (FacadeKind.Stain, 6), (FacadeKind.Crack, 5), (FacadeKind.Pipes, 6) },
            [MapLayout.Woods] = new[] { (FacadeKind.Ivy, 28), (FacadeKind.Planks, 17), (FacadeKind.Stain, 9), (FacadeKind.Ladder, 10), (FacadeKind.Crack, 9), (FacadeKind.Hood, 8), (FacadeKind.Trellis, 6), (FacadeKind.Notice, 5), (FacadeKind.Pipes, 5), (FacadeKind.Graffiti, 3), (FacadeKind.Peel, 5) },
            [MapLayout.Resort] = new[] { (FacadeKind.Trellis, 22), (FacadeKind.Banner, 15), (FacadeKind.Hood, 14), (FacadeKind.Ivy, 15), (FacadeKind.Cooler, 7), (FacadeKind.Peel, 7), (FacadeKind.Vent, 6), (FacadeKind.Poster, 5), (FacadeKind.Crack, 6), (FacadeKind.Pipes, 4) },
            [MapLayout.Snow] = new[] { (FacadeKind.Icicles, 28), (FacadeKind.Frost, 24), (FacadeKind.Pipes, 14), (FacadeKind.Stencil, 8), (FacadeKind.Notice, 7), (FacadeKind.Vent, 8), (FacadeKind.Ladder, 7), (FacadeKind.Duct, 5), (FacadeKind.Cable, 5), (FacadeKind.Crack, 5), (FacadeKind.Planks, 5), (FacadeKind.FireStair, 3) },
            [MapLayout.Marsh] = new[] { (FacadeKind.Tide, 24), (FacadeKind.Net, 17), (FacadeKind.Planks, 15), (FacadeKind.Ivy, 13), (FacadeKind.Stain, 10), (FacadeKind.Ladder, 8), (FacadeKind.Peel, 8), (FacadeKind.Crack, 6), (FacadeKind.Notice, 4), (FacadeKind.Graffiti, 3), (FacadeKind.Hood, 4) },
        };

        static int Weight(FacadeKind k, int w, PlanLook look)
        {
            bool home = Homely(look), cabin = look == PlanLook.Cabin;
            switch (k)
            {
                case FacadeKind.Notice: case FacadeKind.Duct: case FacadeKind.FireStair: case FacadeKind.Stencil: return home || look == PlanLook.Chapel ? 0 : Works(look) ? w * 2 : w;
                case FacadeKind.Banner: return home || Works(look) || look == PlanLook.Brick ? 0 : w;
                case FacadeKind.Blade: return look == PlanLook.Shop || look == PlanLook.Hotel || look == PlanLook.Brick || look == PlanLook.Office ? w : 0;
                case FacadeKind.Cooler: return cabin || look == PlanLook.Chapel || look == PlanLook.Stone ? 0 : w;
                case FacadeKind.Hood: return look == PlanLook.Shop || look == PlanLook.Hotel || Works(look) || Civic(look) ? 0 : w;
                case FacadeKind.Trellis: return Works(look) || look == PlanLook.Glass ? 0 : w;
                case FacadeKind.Peel: return cabin || look == PlanLook.Glass ? 0 : w;
                case FacadeKind.Crack: return cabin || Works(look) || look == PlanLook.Glass ? 0 : w;
                case FacadeKind.Planks: return cabin || home ? w * 2 : w;
                case FacadeKind.Graffiti: case FacadeKind.Poster: return look == PlanLook.Chapel ? 0 : w;
                case FacadeKind.Ivy: return look == PlanLook.Glass || Works(look) ? w / 3 : w;
                default: return w;
            }
        }

        // ── 글: 모두 지어낸 이름이다 ─────────────────────

        static readonly (string key, string[] words)[] s_Trades =
        {
            ("이발", new[] { "솜털이발소", "민둥인형이발" }), ("세탁", new[] { "비눗방울세탁", "뽀얀솜세탁" }), ("구두", new[] { "또각또각구두" }), ("전파", new[] { "지지직전파사" }),
            ("의류", new[] { "바늘귀양장" }), ("옷", new[] { "바늘귀옷방", "누비솜옷방" }), ("재봉", new[] { "바늘귀재봉소", "박음질방" }), ("책방", new[] { "종이벌레책방" }), ("도서관", new[] { "도서관" }),
            ("약국", new[] { "꿰맴약국", "솜뭉치약국" }), ("약", new[] { "꿰맴약방" }), ("의원", new[] { "꿰맴의원" }), ("진료", new[] { "꿰맴의원" }), ("병원", new[] { "인형병원", "응급실" }), ("요양", new[] { "새솜요양원" }), ("의료", new[] { "인형치료실" }),
            ("전당", new[] { "은단추전당포" }), ("은행", new[] { "단추은행" }), ("증권", new[] { "단추거래소" }), ("호텔", new[] { "태엽호텔", "자장가여관" }), ("여관", new[] { "자장가여관" }), ("객실", new[] { "태엽호텔" }), ("본관", new[] { "태엽쉼터" }),
            ("분식", new[] { "솜방망이분식", "호호솜분식" }), ("식당", new[] { "헝겊냄비식당" }), ("찻집", new[] { "헝겊찻잔" }), ("꽃집", new[] { "종이꽃집" }), ("사진", new[] { "유리눈사진관" }), ("오락", new[] { "태엽오락실" }), ("유희", new[] { "태엽놀이방" }), ("놀이방", new[] { "태엽놀이방" }),
            ("백화점", new[] { "태엽백화점", "단추백화점" }), ("방송", new[] { "태엽방송국" }), ("언론", new[] { "종이새신문" }), ("극장", new[] { "꼭두극장" }), ("영사", new[] { "꼭두극장" }), ("복덕방", new[] { "헝겊집복덕방" }), ("인쇄", new[] { "먹물인쇄소" }),
            ("주유", new[] { "기름한방울" }), ("터미널", new[] { "타는곳" }), ("버스", new[] { "타는곳" }), ("택시", new[] { "차고" }), ("경찰", new[] { "경찰서" }), ("파출", new[] { "파출소" }), ("소방", new[] { "소방서" }), ("우체", new[] { "우체국" }), ("학교", new[] { "학교" }), ("유치원", new[] { "꼬마인형반" }),
            ("미끼", new[] { "지렁이있음", "미끼단추" }), ("어시장", new[] { "은비늘어시장" }), ("대여", new[] { "빌려드립니다" }), ("기념품", new[] { "꼬마인형선물" }), ("장난감", new[] { "장난감나라" }), ("목욕", new[] { "김모락목욕탕" }), ("온천", new[] { "김모락온천" }), ("찜질", new[] { "김모락찜질방" }), ("탈의", new[] { "갈아입는곳" }),
            ("미술", new[] { "헝겊미술관" }), ("박물", new[] { "옛인형박물관" }), ("시장", new[] { "단추시장" }), ("상가", new[] { "솜틀상회", "단추상회", "실타래잡화" }), ("상점", new[] { "실타래상점" }), ("가게", new[] { "실타래가게", "단추가게" }), ("잡화", new[] { "실타래잡화" }), ("식료", new[] { "통조림천국" }), ("매점", new[] { "솜사탕매점", "꿀단지매점" }),
            ("인형 공장", new[] { "인형공장" }), ("공장", new[] { "제3공장", "태엽부품" }), ("조선", new[] { "종이배조선소" }), ("정비", new[] { "태엽정비소" }), ("연구", new[] { "연구동", "관계자만" }), ("천문", new[] { "별보는집" }), ("기상", new[] { "바람재는집" }), ("관측", new[] { "관측소" }), ("청사", new[] { "타는곳" }), ("사령부", new[] { "작전실" }),
            ("아파트", new[] { "가동", "나동", "다동" }), ("관청", new[] { "민원실" }), ("회관", new[] { "마을회관" }), ("사무", new[] { "실타래빌딩", "솜구름빌딩", "태엽빌딩" }), ("관리", new[] { "관리실" }), ("경비", new[] { "경비실" }), ("숙소", new[] { "숙소" }), ("기숙사", new[] { "기숙사" }),
        };
        public static readonly string[] Blades = { "꿰맴", "헌솜", "단추", "태엽", "실과바늘", "새눈", "오락", "찻잔", "여관", "수선", "만두", "국수" };
        public static readonly string[] Notices = { "출입금지", "위험", "고압주의", "소독구역", "관계자만", "머리조심", "화기엄금" }, SnowNotices = { "결빙주의", "낙설주의", "출입금지", "고압주의" }, WetNotices = { "깊은물", "출입금지", "미끄럼", "붕괴위험" };
        public static readonly string[] Posters = { "찾습니다", "인형극", "헌솜삽니다", "배급안내", "통행금지", "새눈드림", "무료수선", "축제", "이사갑니다" };
        public static readonly string[] Scrawls = { "실을끊어", "솜은따뜻해", "돌아와", "여기살았음", "웃어라", "우린인형", "다녀감", "잘자", "배고파", "쉬어가" };

        /// <summary>건물 이름에서 알아낸 간판 글. 살림집이면 null.</summary>
        public static string SignFor(PlanBuilding b, int seed)
        {
            foreach (var (key, words) in s_Trades) if (b.Name.Contains(key)) return words[seed % words.Length];
            if (b.Look == PlanLook.Shop) return new[] { "솜틀상회", "단추상회", "실타래잡화" }[seed % 3];
            if (b.Look == PlanLook.Glass) return "솜구름빌딩";
            return null;
        }

        /// <summary>검사가 훑을 글 전부.</summary>
        public static IEnumerable<string> AllWords()
        {
            foreach (var (_, words) in s_Trades) foreach (var w in words) yield return w;
            foreach (var l in new[] { Blades, Notices, SnowNotices, WetNotices, Posters, Scrawls }) foreach (var w in l) yield return w;
        }

        static string StencilFor(PlanBuilding b, Random r)
            => b.Name.Contains("창고") ? "제" + (1 + r.Next(9)) + "창고" : b.Name.Contains("격납") ? r.Next(1, 5) + "호" : r.Next(3) == 0 ? "안전제일" : r.Next(2) == 0 ? r.Next(10, 99).ToString() : "제" + (1 + r.Next(6)) + "동";

        // ── 자리 정하기 ─────────────────────

        public static int SeedOf(PlanBuilding b, int serial)
        {
            unchecked
            {
                int h = (int)Math.Round(b.X0 * 10f) * 73856093 ^ (int)Math.Round(b.Z0 * 10f) * 19349663 ^ serial * 83492791;
                return (h ^ (h >> 15)) & 0x7fffffff;
            }
        }

        /// <summary>벽 한 토막에 달 것을 정한다. 한 건물의 벽들은 같은 state 로 차례대로 부른다.</summary>
        public static List<FacadeMark> Lay(FacadeWall w, FacadeState s)
        {
            var marks = new List<FacadeMark>();
            var b = w.Of;
            int serial = s.Serial++;
            if (w.Len < 1.2f || w.Height < 2.6f || b.Look == PlanLook.Glasshouse) return marks;
            var r = new Random(SeedOf(b, serial));
            var busy = new List<FacadeRect>(w.Taken);
            var panes = w.Panes();
            foreach (var p in panes) busy.Add(Around(p, w));
            float left = -w.Len * 0.5f, right = w.Len * 0.5f, top = w.Height - 0.16f;
            float from = left + (w.DoorLeft ? DoorMargin : 0.48f), to = right - (w.DoorRight ? DoorMargin : 0.48f);
            if (to - from < 0.4f) return marks;

            bool Free(FacadeRect q, float deep)
            {
                if (q.U0 < from || q.U1 > to || q.Y0 < 0f || q.Y1 > top + 0.001f) return false;
                foreach (var t in busy) if (t.Hits(q)) return false;
                if (deep <= Shallow) return true;
                if (q.Y0 < Overhead || deep > w.Room - 0.4f) return false;
                // 깊이 튀어나온 것 아래에는 창이 없어야 한다
                foreach (var p in panes) if (p.U0 - 0.1f < q.U1 && p.U1 + 0.1f > q.U0 && p.Y0 < q.Y0) return false;
                return true;
            }
            FacadeMark Put(FacadeKind k, float wide, float high, float y0, float y1, float deep, string text = null, float? at = null)
            {
                if (deep > w.Room - 0.1f) return null;
                for (int t = 0; t < (at.HasValue ? 3 : 14); t++)
                {
                    float u = at ?? from + wide * 0.5f + (float)r.NextDouble() * Math.Max(0f, to - from - wide), y = y0 + (float)r.NextDouble() * Math.Max(0f, y1 - y0);
                    var q = FacadeRect.At(u, y, wide, high);
                    if (!Free(q, deep)) continue;
                    bool twin = false;
                    foreach (var o in marks) if (o.Kind == k && Math.Abs(o.U - u) < 5f) twin = true;
                    if (twin) continue;
                    var m = new FacadeMark { Kind = k, U = u, Y = y, W = wide, H = high, Deep = deep, Text = text, Seed = r.Next(100000) };
                    // 숨 쉴 틈을 조금 두고 막는다
                    busy.Add(new FacadeRect(q.U0 - 0.1f, q.Y0 - 0.06f, q.U1 + 0.1f, q.Y1 + 0.06f));
                    marks.Add(m);
                    s.Used[k] = (s.Used.TryGetValue(k, out int n) ? n : 0) + 1;
                    return m;
                }
                return null;
            }
            float Rnd(float a, float c) => a + (float)r.NextDouble() * (c - a);
            string Word(string[] l) { for (int i = 0; i < 6; i++) { var t = l[r.Next(l.Length)]; if (s.Words.Add(t)) return t; } return l[r.Next(l.Length)]; }

            // 간판: 문이 있는 벽부터. 살림집은 문패만
            bool door = w.DoorLeft || w.DoorRight;
            var name = SignFor(b, SeedOf(b, 7));
            int most = b.Look == PlanLook.Shop || w.Place == MapLayout.Downtown && name != null ? 3 : 2;
            if (name != null && s.Signs < most && (door || w.Len > 12f) && !(Homely(b.Look) && name.Length <= 2))
            {
                bool shopFront = b.Look == PlanLook.Shop || b.Look == PlanLook.Hotel;
                float low = panes.Count > 0 && w.Windows == 1 ? (shopFront ? 2.66f : 2.32f) : 2.1f;
                // 좁으면 글자를 줄여 가며 맞춘다
                foreach (float k in new[] { 1f, 0.82f, 0.66f })
                {
                    float high = Math.Min(top - low - 0.02f, w.Height > 4.4f ? 0.86f : 0.58f) * k;
                    if (high < 0.34f) break;
                    float wide = name.Length * (high - 0.16f) * 1.06f + 0.34f + (high - 0.1f);
                    if (Put(FacadeKind.Sign, wide, high, low + high * 0.5f, Math.Min(top - high * 0.5f, low + high * 0.5f + (w.Height > 4.4f ? 0.9f : 0.3f)), 0.16f, name) == null) continue;
                    s.Signs++;
                    break;
                }
            }
            if (Homely(b.Look) && door && !s.Used.ContainsKey(FacadeKind.Plate))
                Put(FacadeKind.Plate, 0.5f, 0.7f, 1.35f, 1.45f, 0.2f, null, w.DoorLeft ? from + 0.28f : to - 0.28f);
            if (w.Snow && w.Len > 3f && r.Next(100) < 45) Put(FacadeKind.Frost, Rnd(1f, Math.Min(2.6f, w.Len - 1.4f)), 0.72f, 0.36f, 0.36f, 0.3f);
            if (w.Place == MapLayout.Marsh && w.Len > 3f && r.Next(100) < 60) Put(FacadeKind.Tide, Math.Min(w.Len - 1.6f, Rnd(2.4f, 6f)), 0.6f, 0.31f, 0.31f, 0.06f);

            if (!s_Mix.TryGetValue(w.Place, out var mix)) mix = s_Mix[MapLayout.Residential];
            int want = Math.Max(1, Math.Min(7, (int)Math.Round((w.Len - 1f) / 2.7f)));
            if (w.Len > 4f && r.Next(5) == 0) want--;   // 가끔은 성긴 벽
            for (int tries = want * 3; want > 0 && tries > 0; tries--)
            {
                // 이 건물에서 많이 쓴 것일수록 덜 뽑는다
                int sum = 0;
                int Of((FacadeKind k, int w) e) => w.Planked && (e.k == FacadeKind.Peel || e.k == FacadeKind.Crack) ? 0 : Weight(e.k, e.w, b.Look) * 12 / (1 + 2 * (s.Used.TryGetValue(e.k, out int n) ? n : 0));
                foreach (var e in mix) sum += Of(e);
                if (sum <= 0) break;
                int roll = r.Next(sum);
                var kind = FacadeKind.Crack;
                foreach (var e in mix) { roll -= Of(e); if (roll < 0) { kind = e.Item1; break; } }
                if (Add(kind)) want--;
            }

            bool Add(FacadeKind k)
            {
                float h = w.Height;
                switch (k)
                {
                    case FacadeKind.Blade: { var t = Word(Blades); float high = Math.Min(top - 2.3f, t.Length * 0.36f + 0.2f); return high >= t.Length * 0.24f + 0.12f && Put(k, 0.24f, high, 2.3f + high * 0.5f, top - high * 0.5f, 0.66f, t) != null; }
                    case FacadeKind.Stencil: { var t = StencilFor(b, r); float high = Math.Min(h * 0.2f, Rnd(0.5f, 0.95f)); return Put(k, t.Length * high * 1.08f + 0.1f, high + 0.1f, 1.1f, h > 4.4f ? 2.6f : 1.7f, 0.05f, t) != null; }
                    case FacadeKind.Poster: { var t = Word(Posters); return Put(k, Rnd(0.8f, 2f), 1.15f, 1.3f, 1.55f, 0.05f, t) != null || Put(k, 0.78f, 1.05f, 1.3f, 1.5f, 0.05f, t) != null; }
                    case FacadeKind.Notice: { var t = Word(w.Snow ? SnowNotices : w.Place == MapLayout.Marsh ? WetNotices : Notices); return Put(k, t.Length * 0.27f + 0.24f, 0.62f, 1.5f, 1.85f, 0.07f, t) != null; }
                    case FacadeKind.Graffiti: { var t = Word(Scrawls); return Put(k, r.Next(2) == 0 ? t.Length * 0.44f + 0.5f : 1.3f, 1.15f, 0.85f, 1.5f, 0.05f, t) != null || Put(k, 0.9f, 1.05f, 0.85f, 1.4f, 0.05f, "") != null; }
                    case FacadeKind.Crack: { float high = Rnd(1.1f, Math.Min(2.4f, top - 0.1f)); return Put(k, Rnd(0.6f, 1f), high, high * 0.5f, top - high * 0.5f, 0.05f) != null; }
                    case FacadeKind.Peel: { float high = Rnd(0.5f, 1.25f); return Put(k, Rnd(0.6f, 1.5f), high, high * 0.5f + 0.05f, top - high * 0.5f, 0.06f) != null; }
                    case FacadeKind.Stain: { float high = Rnd(0.9f, 1.9f); return Put(k, Rnd(0.4f, 1.1f), high, top - high * 0.5f, top - high * 0.5f, 0.05f) != null; }
                    case FacadeKind.Pipes: { bool full = r.Next(3) > 0; return Put(k, Rnd(0.4f, 1.1f), full ? top : 1.9f, full ? top * 0.5f : 0.95f, full ? top * 0.5f : 0.95f, 0.26f) != null; }
                    case FacadeKind.Vent: return Put(k, Rnd(0.5f, 0.95f), 0.8f, 0.5f, top - 0.45f, 0.2f) != null;
                    case FacadeKind.Duct: return Put(k, 0.72f, top - 1.1f, (top + 1.1f) * 0.5f, (top + 1.1f) * 0.5f, 0.3f) != null;
                    case FacadeKind.Ladder: return !s.Used.ContainsKey(k) && Put(k, 0.62f, top - 0.3f, (top + 0.3f) * 0.5f, (top + 0.3f) * 0.5f, 0.24f) != null;
                    case FacadeKind.FireStair: return h >= 5.3f && (s.Used.TryGetValue(k, out int n) ? n : 0) < 2 && Put(k, Rnd(2.6f, 3.4f), top - 2.5f, (top + 2.5f) * 0.5f, (top + 2.5f) * 0.5f, 0.8f) != null;
                    case FacadeKind.Ivy: { float high = Rnd(0.55f, 1f) * (top - 0.05f); return Put(k, Rnd(0.8f, 1.7f), high, high * 0.5f, high * 0.5f, 0.16f) != null || Put(k, 0.62f, high, high * 0.5f, high * 0.5f, 0.16f) != null; }
                    case FacadeKind.Icicles: return Put(k, Rnd(0.8f, 2.4f), 0.66f, top - 0.34f, top - 0.34f, 0.22f) != null || Put(k, 0.7f, 0.66f, 1.6f, top - 0.34f, 0.22f) != null;
                    case FacadeKind.Frost: return Put(k, Rnd(0.8f, 2f), 0.72f, 0.36f, 0.36f, 0.3f) != null;
                    case FacadeKind.Cooler: return Put(k, 1f, 0.84f, r.Next(3) == 0 ? 0.5f : 2.2f, r.Next(3) == 0 ? 0.6f : top - 0.44f, Shallow) != null;
                    case FacadeKind.Planks: return Put(k, Rnd(0.8f, 1.4f), Rnd(0.8f, 1.3f), 0.95f, 1.6f, 0.11f) != null;
                    case FacadeKind.Hood:
                        foreach (var p in panes)
                        {
                            if (w.Windows != 1 || r.Next(2) == 0) continue;
                            if (Put(k, 1.5f, 0.26f, p.Y1 + 0.28f, p.Y1 + 0.28f, 0.3f, null, (p.U0 + p.U1) * 0.5f) != null) return true;
                        }
                        return false;
                    case FacadeKind.Trellis: return Put(k, Rnd(0.75f, 1.25f), Math.Min(2.3f, top - 0.1f), 1.25f, 1.3f, 0.2f) != null || Put(k, 0.6f, 2f, 1.1f, 1.2f, 0.2f) != null;
                    case FacadeKind.Net: return Put(k, Rnd(1f, 2f), 1.3f, 1.1f, 1.6f, 0.18f) != null || Put(k, 0.8f, 1.3f, 1.1f, 1.6f, 0.18f) != null;
                    case FacadeKind.Tide: return Put(k, Rnd(1.4f, 3f), 0.6f, 0.31f, 0.31f, 0.06f) != null;
                    case FacadeKind.Cable: return Put(k, Rnd(1.6f, Math.Min(5f, Math.Max(1.7f, w.Len - 1.2f))), 0.44f, 2.55f, top - 0.24f, 0.14f) != null;
                    case FacadeKind.Banner: { float high = Math.Min(top - 0.9f, 2.2f); return Put(k, 0.74f, high, top - high * 0.5f, top - high * 0.5f, 0.16f) != null; }
                    default: return false;
                }
            }
            return marks;
        }

        // ── 밤의 창 ─────────────────────

        static int LivedIn(MapLayout p) => p == MapLayout.Residential || p == MapLayout.Downtown ? 36 : p == MapLayout.Resort ? 30 : p == MapLayout.Hospital || p == MapLayout.Snow ? 24 : p == MapLayout.Woods || p == MapLayout.Marsh ? 22 : 18;

        /// <summary>
        /// 밤에 불빛이 비치는 창. 건물 자리로만 정하므로 적이 어디 있는지와 아무 상관이 없고, 적이 없는 건물에도 똑같이 켜진다.
        /// 셋에 하나도 안 되는 건물에서 한둘만 켠다 (긴 건물은 넷까지).
        /// </summary>
        public static List<FacadeGlow> Glow(FacadeWall w, FacadeState s)
        {
            var l = new List<FacadeGlow>();
            var b = w.Of;
            if (b.Look == PlanLook.Glasshouse) return l;
            if (SeedOf(b, 911) % 100 >= LivedIn(w.Place)) return l;
            int most = Math.Min(4, 1 + (int)((b.X1 - b.X0 + b.Z1 - b.Z0) / 30f));
            var r = new Random(SeedOf(b, 400 + s.Serial));
            foreach (var p in w.Panes())
            {
                if (s.Glows >= most) break;
                if (r.Next(100) >= 26) continue;
                s.Glows++;
                l.Add(new FacadeGlow((p.U0 + p.U1) * 0.5f, (p.Y0 + p.Y1) * 0.5f, p.U1 - p.U0, p.Y1 - p.Y0, GlowMax * (0.55f + 0.45f * (float)r.NextDouble()), r.Next(100)));
            }
            return l;
        }
    }
}
