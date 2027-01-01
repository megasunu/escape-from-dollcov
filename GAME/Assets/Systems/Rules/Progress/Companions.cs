using System.Collections.Generic;
using Dollcov.Core.Appearance;
using Dollcov.Core.Items;
using Dollcov.Core.Profile;

namespace Dollcov.Core.Progress
{
    /// <summary>동료 인형이 은신처에 들어오는 방식.</summary>
    public enum CompanionJoin
    {
        /// <summary>출격 지역에서 고장 난 채 발견해 데려와 고친다.</summary>
        Rescue,
        /// <summary>스스로 살아가는 인형을 만나 조건을 채우면 합류한다.</summary>
        Recruit,
    }

    /// <summary>
    /// 동료 인형 한 명. 각자 맡은 시설이 있고, 합류하면 그 시설의 4단계가,
    /// 신뢰도를 끝까지 올리고 전용 의뢰를 마치면 5단계가 열린다. 목록은 Data/Hideout 에 있다.
    /// </summary>
    public sealed class CompanionDefinition
    {
        public string Id;
        public string Name;
        /// <summary>역할 이름 (요리사, 정비사 …).</summary>
        public string Role;
        /// <summary>전쟁 전 용도.</summary>
        public string Origin;
        public string Description;
        public StationType Station;
        public CompanionJoin Join;

        // ── 합류 조건 ──
        public int RequiredLevel = 1;
        /// <summary>살아서 탈출한 횟수.</summary>
        public int RequiredSurvived;
        /// <summary>살아서 탈출해 본 지역 (비우면 조건 없음).</summary>
        public string RequiredMap;
        /// <summary>맡을 시설이 이 단계 이상이어야 한다.</summary>
        public int RequiredStationLevel;
        public int JoinMoney;
        /// <summary>합류할 때 건네는 물건 (구조라면 수리 부품).</summary>
        public List<KeyValuePair<string, int>> JoinItems = new List<KeyValuePair<string, int>>();
        /// <summary>합류 전 안내 문구 (어디서 만나는지).</summary>
        public string Hint;
        /// <summary>합류할 때 하는 말.</summary>
        public string JoinLine;

        // ── 모습 (은신처에서 3차원으로 세워 볼 때) ──
        /// <summary>머리색 (0xRRGGBB, 0이면 기본).</summary>
        public int HairColor;
        /// <summary>눈동자색 (0xRRGGBB, 0이면 기본).</summary>
        public int IrisColor;
        /// <summary>살갗색 (0xRRGGBB, 0이면 기본).</summary>
        public int SkinColor;
        /// <summary>뒷머리 모양 (twin, pony, bob, long, buns).</summary>
        public string HairStyle = "bob";
        /// <summary>옷 색 번호.</summary>
        public int Outfit;
        /// <summary>장신구 번호 (예전 방식: 0 없음, 1 큰 리본, 2 고양이 귀, 3 안경, 4 꽃 머리핀). Wear 가 비었을 때 기본 의상에 얹는다.</summary>
        public int Accessory;
        /// <summary>입은 의상 (Appearance.Outfit.ToText). 비면 기본 의상 + Accessory.</summary>
        public string Wear;

        /// <summary>이 동료가 입는 의상 한 벌.</summary>
        public Dollcov.Core.Appearance.Outfit WearSet()
            => string.IsNullOrEmpty(Wear) ? Dollcov.Core.Appearance.Outfit.FromLegacy(Accessory) : Dollcov.Core.Appearance.Outfit.Parse(Wear);

        // ── 관계 ──
        /// <summary>대화할 때 돌아가며 하는 말.</summary>
        public List<string> Lines = new List<string>();
        /// <summary>좋아하는 선물 (물건 이름표).</summary>
        public List<string> LikedGifts = new List<string>();
        /// <summary>개인 방에서 좋아하는 꾸미기 주제 (DwellingDatabase.Themes).</summary>
        public string LikedTheme;

        // ── 전용 의뢰 (신뢰도 최대에서 열림) ──
        public string StoryTitle;
        public string StoryText;
        public List<KeyValuePair<string, int>> StoryItems = new List<KeyValuePair<string, int>>();
        public string StoryDoneLine;

        /// <summary>구조형 동료: 출격 지역에서 회수해야 하는 핵심 장치 (합류 물건에도 들어 있다).</summary>
        public string RescueItem;

        // ── 출격 지원 (신뢰도 2단계부터) ──
        public string SupportItem;
        public int SupportCount = 1;
    }

    /// <summary>프로필에 저장되는 동료 한 명의 상태.</summary>
    public sealed class CompanionState
    {
        public string Id;
        public bool Joined;
        public int Trust;
        public bool StoryDone;
        /// <summary>마지막으로 대화·선물한 출격 번호 (출격 한 번에 한 번씩).</summary>
        public int TalkRaid = -1;
        public int GiftRaid = -1;
        /// <summary>이번 귀환 동안 제작으로 얻은 신뢰도.</summary>
        public int CraftRaid = -1;
        public int CraftTrust;
        public int LineIndex;
    }

    /// <summary>두 동료 사이의 관계. 둘 다 합류하면 은신처에서 짧은 대화 사건이 생긴다.</summary>
    public sealed class CompanionPair
    {
        public string Id;
        public string A;
        public string B;
        /// <summary>관계 한 줄 설명.</summary>
        public string Relation;
        /// <summary>대화 사건들. 한 사건은 여러 줄이며 "이름: 말" 꼴로 쓴다.</summary>
        public List<string[]> Talks = new List<string[]>();
    }

    public static class CompanionDatabase
    {
        static readonly List<CompanionDefinition> s_All = new List<CompanionDefinition>();
        static readonly List<CompanionPair> s_Pairs = new List<CompanionPair>();

        public static IReadOnlyList<CompanionPair> Pairs => s_Pairs;
        public static CompanionPair GetPair(string id)
        {
            foreach (var x in s_Pairs) if (x.Id == id) return x;
            return null;
        }
        public static void RegisterPair(CompanionPair x) => Registry.Put(s_Pairs, x, v => v.Id);

        public static IReadOnlyList<CompanionDefinition> All => s_All;

        public static CompanionDefinition Get(string id)
        {
            foreach (var c in s_All) if (c.Id == id) return c;
            return null;
        }

        /// <summary>이 시설을 맡는 동료 (없으면 null).</summary>
        public static CompanionDefinition ForStation(StationType t)
        {
            foreach (var c in s_All) if (c.Station == t) return c;
            return null;
        }

        public static void Register(CompanionDefinition c) => Registry.Put(s_All, c, x => x.Id);
        public static bool Remove(string id) => s_All.RemoveAll(c => c.Id == id) > 0;
        public static void Clear()
        {
            s_All.Clear();
            s_Pairs.Clear();
        }
    }

    public static class CompanionLogic
    {
        /// <summary>동료 인형의 몸 (기본 몸에 동료의 머리·눈·살갗을 입힌다).</summary>
        public static BodyPreset LookOf(CompanionDefinition c)
        {
            var b = BodyPreset.PlayerDefault();
            if (c == null) return b;
            if (c.HairColor != 0) b.Colors[BodyColors.Hair] = c.HairColor;
            if (c.IrisColor != 0) b.Colors[BodyColors.Iris] = c.IrisColor;
            if (c.SkinColor != 0) b.Colors[BodyColors.Skin] = c.SkinColor;
            if (!string.IsNullOrEmpty(c.HairStyle)) b.Shapes[BodyRegions.HairBack] = c.HairStyle;
            return b;
        }

        /// <summary>신뢰도 단계별 누적 점수. [1]이 1단계.</summary>
        public static readonly int[] TrustSteps = { 0, 100, 300, 600, 1000, 1500 };
        public const int MaxTrustLevel = 5;
        public static readonly string[] TrustNames = { "낯섦", "경계 풀림", "익숙함", "믿음", "깊은 믿음", "가족" };

        public const int TalkTrust = 10;
        public const int LikedGiftTrust = 30;
        public const int GiftTrust = 10;
        public const int CraftTrustEach = 2;
        public const int CraftTrustCap = 20;
        /// <summary>출격 지원을 시작하는 신뢰도 단계.</summary>
        public const int SupportLevel = 2;
        /// <summary>한 번 출격할 때 지원을 받는 동료 수.</summary>
        public const int MaxSupporters = 3;

        public enum Result { Ok, NotMet, NoMoney, NoItems, AlreadyJoined, NotJoined, AlreadyToday, NotLiked, NoBond, AlreadyDone }

        public static CompanionState StateOf(PlayerProfile p, string id)
        {
            foreach (var s in p.Companions) if (s.Id == id) return s;
            var n = new CompanionState { Id = id };
            p.Companions.Add(n);
            return n;
        }

        static CompanionState Find(PlayerProfile p, string id)
        {
            foreach (var s in p.Companions) if (s.Id == id) return s;
            return null;
        }

        public static bool IsJoined(PlayerProfile p, string id) => Find(p, id)?.Joined == true;

        public static int TrustLevel(int trust)
        {
            int lv = 0;
            while (lv < MaxTrustLevel && trust >= TrustSteps[lv + 1]) lv++;
            return lv;
        }

        public static int TrustLevelOf(PlayerProfile p, string id) => TrustLevel(Find(p, id)?.Trust ?? 0);

        /// <summary>신뢰도 최대 + 전용 의뢰 완료.</summary>
        public static bool IsBonded(PlayerProfile p, string id)
        {
            var s = Find(p, id);
            return s != null && s.Joined && s.StoryDone && TrustLevel(s.Trust) >= MaxTrustLevel;
        }

        public static int JoinedCount(PlayerProfile p)
        {
            int n = 0;
            foreach (var s in p.Companions) if (s.Joined && CompanionDatabase.Get(s.Id) != null) n++;
            return n;
        }

        /// <summary>시설을 맡은 동료가 합류해 있는가. 맡은 동료가 없는 시설은 항상 true.</summary>
        public static bool StationHasCompanion(PlayerProfile p, StationType t)
        {
            var c = CompanionDatabase.ForStation(t);
            return c == null || IsJoined(p, c.Id);
        }

        public static bool StationBonded(PlayerProfile p, StationType t)
        {
            var c = CompanionDatabase.ForStation(t);
            return c == null || IsBonded(p, c.Id);
        }

        /// <summary>
        /// 이 지역 출격에 고장 난 동료 인형을 놓을지: 구조형이고, 아직 합류 전이고, 등급이 되고,
        /// 핵심 장치를 아직 창고나 몸에 지니지 않았을 때.
        /// </summary>
        public static bool ShouldPlaceRescue(PlayerProfile p, CompanionDefinition c, string mapId)
        {
            if (c.Join != CompanionJoin.Rescue || string.IsNullOrEmpty(c.RescueItem) || c.RequiredMap != mapId) return false;
            if (IsJoined(p, c.Id) || p.Level < c.RequiredLevel) return false;
            if (p.Stash.CountOf(c.RescueItem) > 0 || p.Loadout.CountCarried(c.RescueItem) > 0) return false;
            return ItemDatabase.Get(c.RescueItem) != null;
        }

        public static List<CompanionDefinition> RescuesFor(PlayerProfile p, string mapId)
        {
            var l = new List<CompanionDefinition>();
            foreach (var c in CompanionDatabase.All) if (ShouldPlaceRescue(p, c, mapId)) l.Add(c);
            return l;
        }

        /// <summary>합류 조건 가운데 돈과 물건을 뺀 것 (만날 수 있는가).</summary>
        public static bool CanMeet(PlayerProfile p, CompanionDefinition c)
        {
            if (p.Level < c.RequiredLevel) return false;
            if (p.Stats.Survived < c.RequiredSurvived) return false;
            if (!string.IsNullOrEmpty(c.RequiredMap) && !p.Stats.EscapedMaps.Contains(c.RequiredMap)) return false;
            if (HideoutLogic.LevelOf(p, c.Station) < c.RequiredStationLevel) return false;
            return true;
        }

        public static Result CanJoin(PlayerProfile p, CompanionDefinition c)
        {
            if (IsJoined(p, c.Id)) return Result.AlreadyJoined;
            if (!CanMeet(p, c)) return Result.NotMet;
            if (p.Money < c.JoinMoney) return Result.NoMoney;
            foreach (var kv in c.JoinItems) if (p.Stash.CountOf(kv.Key) < kv.Value) return Result.NoItems;
            return Result.Ok;
        }

        public static Result Join(PlayerProfile p, CompanionDefinition c)
        {
            var r = CanJoin(p, c);
            if (r != Result.Ok) return r;
            p.Money -= c.JoinMoney;
            foreach (var kv in c.JoinItems) p.Stash.Consume(kv.Key, kv.Value);
            StateOf(p, c.Id).Joined = true;
            return Result.Ok;
        }

        /// <summary>다른 체계(개인 방 등)에서 신뢰도를 줄 때.</summary>
        public static void GiveTrust(PlayerProfile p, string id, int amount)
        {
            var s = Find(p, id);
            if (s != null && s.Joined) AddTrust(s, amount);
        }

        static int Scaled(PlayerProfile p, int amount) => (int)System.Math.Round(amount * DwellingLogic.TrustMultiplier(p));

        static void AddTrust(CompanionState s, int amount)
        {
            s.Trust = System.Math.Min(TrustSteps[MaxTrustLevel], s.Trust + System.Math.Max(0, amount));
        }

        /// <summary>대화. 출격 한 번에 한 번 신뢰도가 오른다. 하는 말을 돌려준다.</summary>
        public static Result Talk(PlayerProfile p, CompanionDefinition c, out string line)
        {
            line = null;
            var s = Find(p, c.Id);
            if (s == null || !s.Joined) return Result.NotJoined;
            if (c.Lines.Count > 0)
            {
                line = c.Lines[s.LineIndex % c.Lines.Count];
                s.LineIndex++;
            }
            if (s.TalkRaid == p.Stats.Raids) return Result.AlreadyToday;
            s.TalkRaid = p.Stats.Raids;
            AddTrust(s, Scaled(p, TalkTrust + (DwellingLogic.CozyLevel(p) >= 1 ? 2 : 0)));
            return Result.Ok;
        }

        public static bool Likes(CompanionDefinition c, string itemId) => c.LikedGifts.Contains(itemId);

        /// <summary>창고의 물건 하나를 선물한다. 출격 한 번에 한 번.</summary>
        public static Result Gift(PlayerProfile p, CompanionDefinition c, ItemInstance item, out int gained)
        {
            gained = 0;
            var s = Find(p, c.Id);
            if (s == null || !s.Joined) return Result.NotJoined;
            if (s.GiftRaid == p.Stats.Raids) return Result.AlreadyToday;
            if (item == null || item.Owner != p.Stash) return Result.NoItems;
            gained = Scaled(p, Likes(c, item.Def.Id) ? LikedGiftTrust : GiftTrust);
            if (item.Count > 1) item.Count--;
            else p.Stash.Remove(item);
            s.GiftRaid = p.Stats.Raids;
            AddTrust(s, gained);
            return Result.Ok;
        }

        /// <summary>창고에 바로 놓인 것 중 이 동료가 좋아하는 물건 하나 (없으면 null). 가방 속 물건은 Gift 가 받지 않으므로 보지 않는다.</summary>
        public static ItemInstance FindLikedGift(PlayerProfile p, CompanionDefinition c)
        {
            foreach (var it in p.Stash.Items)
                if (c.LikedGifts.Contains(it.Def.Id) && it.Contents == null) return it;
            return null;
        }

        /// <summary>맡은 시설에서 제작하면 조금씩 신뢰도가 오른다 (귀환 한 번에 상한).</summary>
        public static void OnCrafted(PlayerProfile p, StationType t)
        {
            var c = CompanionDatabase.ForStation(t);
            if (c == null) return;
            var s = Find(p, c.Id);
            if (s == null || !s.Joined) return;
            if (s.CraftRaid != p.Stats.Raids) { s.CraftRaid = p.Stats.Raids; s.CraftTrust = 0; }
            int add = System.Math.Min(CraftTrustEach, CraftTrustCap - s.CraftTrust);
            if (add <= 0) return;
            s.CraftTrust += add;
            AddTrust(s, add);
        }

        /// <summary>협업 제작에 함께한 동료도 같은 규칙으로 신뢰도가 오른다.</summary>
        public static void OnCraftedBy(PlayerProfile p, string companionId)
        {
            var c = CompanionDatabase.Get(companionId);
            if (c != null) OnCrafted(p, c.Station);
        }

        public static bool StoryOpen(PlayerProfile p, CompanionDefinition c)
        {
            var s = Find(p, c.Id);
            return s != null && s.Joined && !s.StoryDone && TrustLevel(s.Trust) >= MaxTrustLevel;
        }

        /// <summary>전용 의뢰 완료: 물건을 건네면 시설 5단계가 열린다.</summary>
        public static Result CompleteStory(PlayerProfile p, CompanionDefinition c)
        {
            var s = Find(p, c.Id);
            if (s == null || !s.Joined) return Result.NotJoined;
            if (s.StoryDone) return Result.AlreadyDone;
            if (TrustLevel(s.Trust) < MaxTrustLevel) return Result.NoBond;
            foreach (var kv in c.StoryItems) if (p.Stash.CountOf(kv.Key) < kv.Value) return Result.NoItems;
            foreach (var kv in c.StoryItems) p.Stash.Consume(kv.Key, kv.Value);
            s.StoryDone = true;
            return Result.Ok;
        }

        /// <summary>제작 추가 생산 배율: 맡은 동료가 있으면 1.1배, 유대가 끝까지 깊으면 1.2배.</summary>
        public static float CraftBonus(PlayerProfile p, StationType t)
        {
            var c = CompanionDatabase.ForStation(t);
            if (c == null || !IsJoined(p, c.Id)) return 1f;
            return IsBonded(p, c.Id) ? 1.2f : 1.1f;
        }

        public static int BonusCount(int baseCount, float mul)
            => baseCount <= 1 ? baseCount : (int)System.Math.Floor(baseCount * mul + 0.0001);

        // ── 동료 사이의 대화 사건 ──

        public const int PairTrust = 5;
        /// <summary>이만큼 대화를 들으면 두 동료가 친해져 협업 제작이 더 나온다.</summary>
        public const int FriendTalks = 3;

        public static int PairHeard(PlayerProfile p, string pairId) => p.PairCount.TryGetValue(pairId, out var n) ? n : 0;
        public static bool PairFriends(PlayerProfile p, string a, string b)
        {
            foreach (var x in CompanionDatabase.Pairs)
                if ((x.A == a && x.B == b) || (x.A == b && x.B == a)) return PairHeard(p, x.Id) >= FriendTalks;
            return false;
        }

        /// <summary>이번 귀환에 들을 수 있는 대화 사건들 (두 동료 모두 합류, 아직 안 들음).</summary>
        public static List<CompanionPair> AvailableTalks(PlayerProfile p)
        {
            var l = new List<CompanionPair>();
            foreach (var x in CompanionDatabase.Pairs)
            {
                if (x.Talks.Count == 0 || !IsJoined(p, x.A) || !IsJoined(p, x.B)) continue;
                if (p.PairRaid.TryGetValue(x.Id, out var r) && r == p.Stats.Raids) continue;
                l.Add(x);
            }
            return l;
        }

        /// <summary>다음에 들을 대화 사건 (여러 번 들으면 돌아가며 나온다).</summary>
        public static string[] NextTalk(PlayerProfile p, CompanionPair x) => x.Talks[PairHeard(p, x.Id) % x.Talks.Count];

        /// <summary>대화 사건을 듣는다. 두 동료 신뢰도가 조금씩 오른다.</summary>
        public static Result HearPair(PlayerProfile p, CompanionPair x)
        {
            if (!IsJoined(p, x.A) || !IsJoined(p, x.B)) return Result.NotJoined;
            if (p.PairRaid.TryGetValue(x.Id, out var r) && r == p.Stats.Raids) return Result.AlreadyToday;
            p.PairRaid[x.Id] = p.Stats.Raids;
            p.PairCount[x.Id] = PairHeard(p, x.Id) + 1;
            AddTrust(StateOf(p, x.A), Scaled(p, PairTrust));
            AddTrust(StateOf(p, x.B), Scaled(p, PairTrust));
            return Result.Ok;
        }

        public static bool CanSupport(PlayerProfile p, CompanionDefinition c)
        {
            var s = Find(p, c.Id);
            return s != null && s.Joined && TrustLevel(s.Trust) >= SupportLevel && !string.IsNullOrEmpty(c.SupportItem);
        }

        /// <summary>출격 지원 동료로 고르거나 뺀다. 고른 수가 한도를 넘으면 가장 먼저 고른 동료가 빠진다.</summary>
        public static bool TogglePick(PlayerProfile p, CompanionDefinition c)
        {
            if (p.SupportPicks.Remove(c.Id)) return false;
            if (!CanSupport(p, c)) return false;
            // 모드가 지운 동료처럼 이제 지원할 수 없는 이름은 자리를 차지하지 않게 뺀다
            p.SupportPicks.RemoveAll(id => { var x = CompanionDatabase.Get(id); return x == null || !CanSupport(p, x); });
            p.SupportPicks.Add(c.Id);
            while (p.SupportPicks.Count > SupporterLimit(p)) p.SupportPicks.RemoveAt(0);
            return true;
        }

        /// <summary>한 번에 지원받을 수 있는 동료 수: 기본 3명, 아늑함 5단계와 은신처 5등급에서 한 명씩 더.</summary>
        public static int SupporterLimit(PlayerProfile p)
            => MaxSupporters + (DwellingLogic.CozyLevel(p) >= 5 ? 1 : 0) + (DwellingLogic.Grade(p) >= DwellingLogic.MaxGrade ? 1 : 0);

        /// <summary>이번 출격에 지원하는 동료 (신뢰도가 높은 순으로 최대 3명).</summary>
        public static List<CompanionDefinition> Supporters(PlayerProfile p)
        {
            var list = new List<KeyValuePair<CompanionDefinition, int>>();
            foreach (var s in p.Companions)
            {
                if (!s.Joined || TrustLevel(s.Trust) < SupportLevel) continue;
                var c = CompanionDatabase.Get(s.Id);
                if (c == null || string.IsNullOrEmpty(c.SupportItem) || ItemDatabase.Get(c.SupportItem) == null) continue;
                list.Add(new KeyValuePair<CompanionDefinition, int>(c, s.Trust));
            }
            // 고른 동료가 먼저, 그다음 신뢰도 순
            list.Sort((a, b) =>
            {
                int pa = p.SupportPicks.IndexOf(a.Key.Id), pb = p.SupportPicks.IndexOf(b.Key.Id);
                if ((pa >= 0) != (pb >= 0)) return pa >= 0 ? -1 : 1;
                if (pa >= 0) return pa.CompareTo(pb);
                return b.Value.CompareTo(a.Value);
            });
            var res = new List<CompanionDefinition>();
            int limit = SupporterLimit(p);
            for (int i = 0; i < list.Count && i < limit; i++) res.Add(list[i].Key);
            return res;
        }

        /// <summary>출격 지원품을 주머니나 배낭에 넣는다. 받은 동료 이름 목록.</summary>
        public static List<string> GiveSupport(PlayerProfile p)
        {
            var names = new List<string>();
            foreach (var c in Supporters(p))
                if (p.Loadout.TryAddCarried(ItemDatabase.Create(c.SupportItem, System.Math.Max(1, c.SupportCount))))
                    names.Add(c.Name);
            return names;
        }
    }
}
