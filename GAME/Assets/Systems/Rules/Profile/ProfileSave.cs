using System;
using System.Collections.Generic;
using Dollcov.Core.Items;
using Dollcov.Core.Progress;

namespace Dollcov.Core.Profile
{
    [Serializable]
    public class ItemSave
    {
        public int uid;
        public string id;
        public int count;
        public float durability;
        public int ammo;
        public string ammoId;
        public bool ins;
        public int uses;
        public int x;
        public int y;
        public bool rot;
        /// <summary>
        /// "stash", "pockets", "secure", "slot:번호" (EquipSlot 순서: 예전 0·1번 주무기·보조무기 칸은 1·2번 주무기 칸으로 읽는다.
        /// 판 1 저장의 6번 보조무기 칸은 빈 1·2번 칸이나 창고로, 7번 근접 무기 칸은 지금의 6번으로 옮긴다),
        /// "in:고유번호" (배낭 안), "att:고유번호" (총의 부착물·총검, 자리는 aslot), "room:방"
        /// </summary>
        public string where;
        /// <summary>부착물이면 달린 자리 번호 + 1 (AttachmentSlot). 0이면 정하지 않음 (예전 저장): 알맞은 자리를 다시 고른다.</summary>
        public int aslot;
    }

    [Serializable]
    public class KitSave
    {
        public int slot;
        public int att;
        /// <summary>부착물 자리 번호 + 1 (0이면 알맞은 자리를 고른다).</summary>
        public int aslot;
        public string id;
        public int count;
    }

    [Serializable]
    public class QuestSave
    {
        public string id;
        public int progress;
        public int status;
    }

    [Serializable]
    public class CompanionSave
    {
        public string id;
        public bool joined;
        public int trust;
        public bool story;
        public int talk = -1;
        public int gift = -1;
        public int craftRaid = -1;
        public int craftTrust;
        public int line;
    }

    [Serializable]
    public class ProfileSave
    {
        /// <summary>
        /// 저장 판. 1: 무기 칸 넷(6번 보조무기 칸, 7번 근접 무기 칸)이던 때와 그 이전, 2: 무기 칸 셋(6번 근접 무기 칸).
        /// 판 칸이 없는 예전 저장도 1로 읽힌다.
        /// </summary>
        public int version = 1;
        public string name;
        public long money;
        public int hair;
        public int outfit;
        public int hairStyle;
        public int eyes;
        /// <summary>예전 저장의 장식 번호. wear 가 비어 있을 때만 읽어 의상으로 옮긴다.</summary>
        public int accessory;
        /// <summary>입은 의상 (Outfit.ToText). 비어 있으면 예전 저장 파일이므로 기본 의상에 accessory 를 옮긴다.</summary>
        public string wear;
        /// <summary>육체 (BodyPreset.ToText). 비어 있으면 예전 저장 파일이므로 hair·hairStyle·eyes 를 옮긴다.</summary>
        public string body;
        public List<string> bodySlots = new List<string>();
        public int raids;
        public int survived;
        public int deaths;
        public int kills;
        public long earned;
        public int eliteKills;
        public int bossKills;
        public long bestHaul;
        public int operatorEscapes;
        public List<string> escapedMaps = new List<string>();
        public List<string> achievements = new List<string>();
        public int dailyDay = -1;
        public int dailyLevel = 1;
        public int[] dailyProgress = new int[3];
        public int dailyClaimed;
        /// <summary>저장할 때의 의뢰 이름표 (모드가 바뀌어 다른 의뢰가 되었는지 알아본다).</summary>
        public string[] dailyKeys;
        public long restockAt;
        public List<string> stockKeys = new List<string>();
        public List<int> stockCounts = new List<int>();
        public long xp;
        public long operatorReady;
        /// <summary>출격 지역의 시각 (0~24).</summary>
        public float worldHour = DayClock.FirstHour;
        /// <summary>길잡이에서 마친 단계 (비트). 이 칸이 없는 예전 저장은 -1 로 읽힌다.</summary>
        public int firstSteps = -1;
        public int[] skills = new int[4];
        public List<KitSave> kit = new List<KitSave>();
        public List<string> traderIds = new List<string>();
        public List<long> traderSpent = new List<long>();
        public int[] stations = new int[HideoutLogic.StationCount];
        public List<CompanionSave> companions = new List<CompanionSave>();
        public int gardenSince = -1;
        public List<string> rooms = new List<string>();
        public List<string> roomOwnerRooms = new List<string>();
        public List<string> roomOwnerIds = new List<string>();
        public int branch;
        public List<string> supportPicks = new List<string>();
        public List<string> pairIds = new List<string>();
        public List<int> pairRaid = new List<int>();
        public List<int> pairCount = new List<int>();
        public List<string> relics = new List<string>();
        /// <summary>읽은 쪽지. 이 칸이 없는 예전 저장은 빈 목록으로 읽힌다.</summary>
        public List<string> notes = new List<string>();
        public long generatorSince;
        public List<QuestSave> quests = new List<QuestSave>();
        public List<ItemSave> items = new List<ItemSave>();
    }

    /// <summary>
    /// 프로필을 평평한 목록으로 바꿔 저장한다. (중첩 구조를 피해 어떤 직렬화 도구로도 저장 가능)
    /// </summary>
    public static class ProfileSerializer
    {
        /// <summary>의상을 저장 글로. 전부 벗은 벌은 예전 저장(빈 칸)과 구별되게 "-" 로 쓴다.</summary>
        static string WearText(Dollcov.Core.Appearance.Outfit o)
        {
            string t = (o ?? Dollcov.Core.Appearance.Outfit.Default()).ToText();
            return t.Length == 0 ? "-" : t;
        }

        public static ProfileSave ToSave(PlayerProfile p)
        {
            var s = new ProfileSave
            {
                version = ProfileSerializer.CurrentVersion,
                name = p.Name, money = p.Money, hair = p.HairColorIndex, outfit = p.OutfitColorIndex,
                hairStyle = p.HairStyleIndex, eyes = p.EyeColorIndex, wear = WearText(p.Wear),
                raids = p.Stats.Raids, survived = p.Stats.Survived, deaths = p.Stats.Deaths,
                kills = p.Stats.Kills, earned = p.Stats.TotalEarned,
                eliteKills = p.Stats.EliteKills, bossKills = p.Stats.BossKills, bestHaul = p.Stats.BestHaul, operatorEscapes = p.Stats.OperatorEscapes,
                escapedMaps = new List<string>(p.Stats.EscapedMaps), achievements = new List<string>(p.Achievements),
                dailyDay = p.DailyDay, dailyLevel = p.DailyLevel, dailyProgress = (int[])p.DailyProgress.Clone(), dailyKeys = Dailies.KeysOf(p),
                dailyClaimed = (p.DailyClaimed[0] ? 1 : 0) | (p.DailyClaimed[1] ? 2 : 0) | (p.DailyClaimed[2] ? 4 : 0),
                restockAt = p.RestockAt, generatorSince = p.GeneratorSince, xp = p.Experience, operatorReady = p.OperatorReadyAt, worldHour = p.WorldHour,
                stations = (int[])p.StationLevels.Clone(),
                skills = (int[])p.SkillXp.Clone(),
                body = p.Body.ToText(),
                bodySlots = new List<string>(p.BodySlots),
            };
            s.firstSteps = p.FirstStepsDone;
            s.gardenSince = p.GardenSince;
            s.rooms = new List<string>(p.RestoredRooms);
            foreach (var kv in p.RoomOwner) { s.roomOwnerRooms.Add(kv.Key); s.roomOwnerIds.Add(kv.Value); }
            s.branch = p.Branch;
            s.supportPicks = new List<string>(p.SupportPicks);
            foreach (var kv in p.RoomItems)
                foreach (var it in kv.Value.Items) Write(s.items, it, "room:" + kv.Key);
            foreach (var kv in p.PairCount)
            {
                s.pairIds.Add(kv.Key); s.pairCount.Add(kv.Value);
                s.pairRaid.Add(p.PairRaid.TryGetValue(kv.Key, out var pr) ? pr : -1);
            }
            s.relics = new List<string>(p.ReadRelics);
            s.notes = new List<string>(p.ReadNotes);
            foreach (var c in p.Companions)
                s.companions.Add(new CompanionSave
                {
                    id = c.Id, joined = c.Joined, trust = c.Trust, story = c.StoryDone, talk = c.TalkRaid, gift = c.GiftRaid,
                    craftRaid = c.CraftRaid, craftTrust = c.CraftTrust, line = c.LineIndex,
                });
            s.quests.AddRange(p.MissingQuests);
            s.items.AddRange(p.MissingItems);
            foreach (var q in p.Quests) s.quests.Add(new QuestSave { id = q.Id, progress = q.Progress, status = (int)q.Status });
            foreach (var it in p.Stash.Items) Write(s.items, it, "stash");
            foreach (var k in p.LastKit) s.kit.Add(new KitSave { slot = k.Slot, att = k.AttachTo, aslot = k.AttachSlot + 1, id = k.Id, count = k.Count });
            foreach (var kv in p.TraderSpent) { s.traderIds.Add(kv.Key); s.traderSpent.Add(kv.Value); }
            foreach (var kv in p.StockBought) { s.stockKeys.Add(kv.Key); s.stockCounts.Add(kv.Value); }
            foreach (var it in p.Loadout.Pockets.Items) Write(s.items, it, "pockets");
            foreach (var it in p.Loadout.Secure.Items) Write(s.items, it, "secure");
            for (int i = 0; i < p.Loadout.Slots.Length; i++)
                if (p.Loadout.Slots[i] != null) Write(s.items, p.Loadout.Slots[i], "slot:" + i);
            return s;
        }

        static void Write(List<ItemSave> list, ItemInstance it, string where)
        {
            list.Add(new ItemSave
            {
                uid = it.Uid, id = it.Def.Id, count = it.Count, durability = it.Durability, ammo = it.LoadedAmmo, ammoId = it.LoadedAmmoId, ins = it.Insured,
                uses = it.UsesLeft, x = it.X, y = it.Y, rot = it.Rotated, where = where,
            });
            if (it.Contents != null)
                foreach (var inner in it.Contents.Items) Write(list, inner, "in:" + it.Uid);
            if (it.Attachments != null)
                for (int i = 0; i < it.Attachments.Length; i++)
                    if (it.Attachments[i] != null)
                    {
                        Write(list, it.Attachments[i], "att:" + it.Uid);
                        list[list.Count - 1 - CountNested(it.Attachments[i])].aslot = i + 1;
                    }
        }

        /// <summary>Write 가 이 물건 뒤에 더 적는 물건 수 (내용물·부착물).</summary>
        static int CountNested(ItemInstance it)
        {
            int n = 0;
            if (it.Contents != null) foreach (var x in it.Contents.Items) n += 1 + CountNested(x);
            if (it.Attachments != null) foreach (var a in it.Attachments) if (a != null) n += 1 + CountNested(a);
            return n;
        }

        /// <remarks>
        /// 예전 형식(빠진 칸)이나 일부가 망가진 저장(빈 목록·빈 칸·이상한 숫자)도 멈추지 않고 읽을 수 있는 만큼 읽는다.
        /// </remarks>
        /// <summary>상인 재고 기록의 열쇠("상인:물건:개수")에 든 옛 물건 이름표를 새 이름표로 바꾼다.</summary>
        static string ResolveStockKey(string key)
        {
            int a = key.IndexOf(':'), b = key.LastIndexOf(':');
            if (a < 0 || b <= a) return key;
            string item = key.Substring(a + 1, b - a - 1);
            string now = ItemDatabase.Resolve(item);
            return now == item ? key : key.Substring(0, a + 1) + now + key.Substring(b);
        }

        public static PlayerProfile FromSave(ProfileSave s)
        {
            if (s == null) throw new ArgumentNullException(nameof(s));
            var p = new PlayerProfile
            {
                Name = string.IsNullOrEmpty(s.name) ? "대원" : s.name, Money = s.money,
                HairColorIndex = s.hair, OutfitColorIndex = s.outfit,
                HairStyleIndex = s.hairStyle, EyeColorIndex = s.eyes,
            };
            // 의상: 예전 저장 파일(wear 없음)은 기본 의상 위에 예전 장식을 옮긴다. 전부 벗은 벌은 "-" 로 저장된다
            p.Wear = s.wear == null || s.wear.Length == 0 ? Dollcov.Core.Appearance.Outfit.FromLegacy(s.accessory)
                : Dollcov.Core.Appearance.Outfit.Parse(s.wear == "-" ? "" : s.wear);
            p.Body = string.IsNullOrEmpty(s.body)
                ? Dollcov.Core.Appearance.BodyPreset.FromLegacy(s.hair, s.hairStyle, s.eyes)
                : Dollcov.Core.Appearance.BodyPreset.Parse(s.body);
            if (s.bodySlots != null)
                for (int i = 0; i < s.bodySlots.Count && i < p.BodySlots.Length; i++) p.BodySlots[i] = string.IsNullOrEmpty(s.bodySlots[i]) ? null : s.bodySlots[i];
            p.FirstStepsDone = FirstSteps.FromSave(s.firstSteps, s.raids);
            p.Stats.Raids = s.raids; p.Stats.Survived = s.survived; p.Stats.Deaths = s.deaths;
            p.Stats.Kills = s.kills; p.Stats.TotalEarned = s.earned;
            p.Stats.EliteKills = s.eliteKills; p.Stats.BossKills = s.bossKills; p.Stats.BestHaul = s.bestHaul; p.Stats.OperatorEscapes = s.operatorEscapes;
            if (s.escapedMaps != null) foreach (var m in s.escapedMaps) if (m != null) p.Stats.EscapedMaps.Add(MapDatabase.Resolve(m));
            if (s.achievements != null) foreach (var a in s.achievements) if (a != null) p.Achievements.Add(a);
            p.RestockAt = s.restockAt;
            p.GeneratorSince = s.generatorSince;
            if (s.stockKeys != null && s.stockCounts != null)
                for (int i = 0; i < s.stockKeys.Count && i < s.stockCounts.Count; i++)
                    if (s.stockKeys[i] != null)
                    {
                        string key = ResolveStockKey(s.stockKeys[i]);
                        p.StockBought.TryGetValue(key, out int had);
                        p.StockBought[key] = had + s.stockCounts[i];
                    }
            p.DailyDay = s.dailyDay; p.DailyLevel = Math.Max(1, s.dailyLevel);
            for (int i = 0; i < Dailies.PerDay; i++)
            {
                p.DailyProgress[i] = s.dailyProgress != null && i < s.dailyProgress.Length ? s.dailyProgress[i] : 0;
                p.DailyClaimed[i] = (s.dailyClaimed & (1 << i)) != 0;
            }
            Dailies.DropChanged(p, s.dailyKeys);
            p.Experience = s.xp;
            p.OperatorReadyAt = s.operatorReady;
            p.WorldHour = DayClock.Wrap(s.worldHour);
            if (s.kit != null)
                foreach (var k in s.kit)
                {
                    if (k == null) continue;
                    string kid = ItemDatabase.Resolve(k.id);
                    if (ItemDatabase.Get(kid) != null) p.LastKit.Add(new KitEntry { Slot = k.slot, AttachTo = k.att, AttachSlot = k.aslot - 1, Id = kid, Count = Math.Max(1, k.count) });
                }
            if (s.version < 2) MigrateKitSlots(p.LastKit);
            if (s.skills != null)
                for (int i = 0; i < s.skills.Length && i < p.SkillXp.Length; i++) p.SkillXp[i] = s.skills[i];
            if (s.traderIds != null && s.traderSpent != null)
                for (int i = 0; i < s.traderIds.Count && i < s.traderSpent.Count; i++)
                    if (s.traderIds[i] != null) p.TraderSpent[s.traderIds[i]] = s.traderSpent[i];
            if (s.stations != null)
                for (int i = 0; i < s.stations.Length && i < p.StationLevels.Length; i++) p.StationLevels[i] = s.stations[i];
            p.ApplyStashSize();
            p.GardenSince = s.gardenSince;
            if (s.rooms != null) foreach (var r in s.rooms) if (r != null) p.RestoredRooms.Add(r);
            if (s.roomOwnerRooms != null && s.roomOwnerIds != null)
                for (int i = 0; i < s.roomOwnerRooms.Count && i < s.roomOwnerIds.Count; i++)
                    if (s.roomOwnerRooms[i] != null) p.RoomOwner[s.roomOwnerRooms[i]] = s.roomOwnerIds[i];
            p.Branch = s.branch;
            if (s.supportPicks != null) foreach (var sp in s.supportPicks) if (sp != null) p.SupportPicks.Add(sp);
            if (s.pairIds != null && s.pairCount != null && s.pairRaid != null)
                for (int i = 0; i < s.pairIds.Count && i < s.pairCount.Count && i < s.pairRaid.Count; i++)
                {
                    if (s.pairIds[i] == null) continue;
                    p.PairCount[s.pairIds[i]] = s.pairCount[i];
                    p.PairRaid[s.pairIds[i]] = s.pairRaid[i];
                }
            if (s.relics != null) foreach (var r in s.relics) if (r != null) p.ReadRelics.Add(r);
            if (s.notes != null) foreach (var n in s.notes) if (!string.IsNullOrEmpty(n)) p.ReadNotes.Add(n);
            if (s.companions != null)
                foreach (var c in s.companions)
                    if (c != null && !string.IsNullOrEmpty(c.id))
                        p.Companions.Add(new CompanionState
                        {
                            Id = c.id, Joined = c.joined, Trust = Math.Max(0, c.trust), StoryDone = c.story, TalkRaid = c.talk, GiftRaid = c.gift,
                            CraftRaid = c.craftRaid, CraftTrust = c.craftTrust, LineIndex = Math.Max(0, c.line),
                        });
            if (s.quests != null)
                foreach (var q in s.quests)
                {
                    if (q == null || string.IsNullOrEmpty(q.id)) continue;
                    var qd = QuestDatabase.Get(q.id);
                    if (qd == null) { p.MissingQuests.Add(q); continue; } // 모드를 켜면 마친 기록이 되살아난다
                    var st = new QuestState { Id = q.id, Progress = q.progress, Status = (QuestStatus)q.status };
                    // 필요한 수가 줄어 이미 다 채운 임무는 보상 받기로 (납품은 더 낼 것이 없어 멈춰 버린다)
                    if (st.Status == QuestStatus.Active && st.Progress >= qd.Count) { st.Progress = qd.Count; st.Status = QuestStatus.ReadyToClaim; }
                    p.Quests.Add(st);
                }
            QuestLogic.Refresh(p);

            var byUid = new Dictionary<int, ItemInstance>();
            var oldSidearm = new List<ItemInstance>();
            // 제자리에 둘 수 없는 물건과 먼저 넣어 볼 격자. 제자리가 있는 물건을 모두 놓은 뒤에 빈 곳을 찾는다
            var late = new List<KeyValuePair<GridInventory, ItemInstance>>();
            void Later(ItemInstance it, GridInventory first = null) => late.Add(new KeyValuePair<GridInventory, ItemInstance>(first, it));
            var pending = new List<KeyValuePair<ItemSave, ItemInstance>>();
            var atts = new List<KeyValuePair<ItemSave, ItemInstance>>();
            if (s.items != null)
                foreach (var e in s.items)
                {
                    if (e == null) continue;
                    var def = ItemDatabase.Get(ItemDatabase.Resolve(e.id)); // 이름표가 바뀐 물건은 새 이름표로
                    if (def == null)
                    {
                        // 지금은 없는 물건(모드를 꺼 둠): 버리지 않고 맡아 둔다. 안에 있던 것은 아래에서 창고로 가고, 돌아올 때는 창고로 온다
                        if (string.IsNullOrEmpty(e.id)) continue;
                        if (e.uid > 0) ItemInstance.ReserveUid(e.uid);
                        e.where = "stash";
                        p.MissingItems.Add(e);
                        continue;
                    }
                    var it = new ItemInstance(def, e.count)
                    {
                        LoadedAmmo = Math.Max(0, e.ammo), UsesLeft = e.uses, Insured = e.ins,
                        LoadedAmmoId = string.IsNullOrEmpty(e.ammoId) || ItemDatabase.Get(ItemDatabase.Resolve(e.ammoId)) == null ? null : ItemDatabase.Resolve(e.ammoId),
                    };
                    // 사용 횟수를 적지 않던 예전 저장은 새 물건 값으로 (다 쓴 물건은 저장에 남지 않는다)
                    if (def.Medical != null && e.uses <= 0) it.UsesLeft = def.Medical.Uses;
                    // 숫자가 아닌 내구도(망가진 저장)는 새 물건 값 그대로 둔다
                    if (!float.IsNaN(e.durability) && !float.IsInfinity(e.durability)) it.Durability = e.durability;
                    if (def.Weapon != null && !(e.durability > 0f)) it.Durability = Repair.GunMax; // 예전 저장 파일
                    // 옛 방어구가 새 방어구로 바뀌었으면 내구도를 새 최대치 안으로 (옛 방탄모 → 내구도 없는 머리 방어구)
                    if (def.Armor != null) it.Durability = Math.Max(0f, Math.Min(it.Durability, def.Armor.MaxDurability));
                    // 고유 번호가 겹치면 (망가진 저장) 뒤의 것은 새 번호를 받고, 다른 물건이 그 번호로 가리키지 못한다
                    if (e.uid > 0 && !byUid.ContainsKey(e.uid))
                    {
                        ItemInstance.ReserveUid(e.uid);
                        it.Uid = e.uid;
                        byUid[e.uid] = it;
                    }
                    pending.Add(new KeyValuePair<ItemSave, ItemInstance>(e, it));
                }

            foreach (var kv in pending)
            {
                var e = kv.Key;
                var it = kv.Value;
                GridInventory target = null;
                if (e.where == "stash") target = p.Stash;
                else if (e.where == "pockets") target = p.Loadout.Pockets;
                else if (e.where == "secure") target = p.Loadout.Secure;
                else if (e.where != null && e.where.StartsWith("slot:"))
                {
                    bool parsed = int.TryParse(e.where.Substring(5), out int slot);
                    if (parsed && s.version < 2)
                    {
                        // 판 1: 6번(옛 3번 보조무기 칸)은 나중에 빈 1·2번 칸이나 창고로, 7번(옛 4번 근접 무기 칸)은 새 3번 칸으로
                        if (slot == OldSidearmSlot) { oldSidearm.Add(it); continue; }
                        if (slot == OldMeleeSlot) slot = (int)EquipSlot.Melee;
                    }
                    if (parsed && slot >= 0 && slot < p.Loadout.Slots.Length
                        && Loadout.Accepts((EquipSlot)slot, it.Def))
                    {
                        if (p.Loadout.Slots[slot] == null) p.Loadout.Equip((EquipSlot)slot, it);
                        else Later(it); // 한 칸에 둘이 적힌 저장
                        continue;
                    }
                    Later(it); // 적힌 자리가 창고 자리가 아니므로 제자리 물건을 먼저 놓는다
                    continue;
                }
                else if (e.where != null && e.where.StartsWith("att:"))
                {
                    atts.Add(kv); // 총열 덮개가 부착물 1~4보다 먼저 붙도록 다 읽은 뒤 자리 순서대로 붙인다
                    continue;
                }
                else if (e.where != null && e.where.StartsWith("room:"))
                {
                    var room = DwellingDatabase.GetRoom(e.where.Substring(5));
                    if (room != null) target = DwellingLogic.GridOf(p, room);
                }
                else if (e.where != null && e.where.StartsWith("in:"))
                {
                    if (int.TryParse(e.where.Substring(3), out int parent) && byUid.TryGetValue(parent, out var bag))
                        target = bag.Contents;
                }
                if (target == null || !target.TryPlace(it, e.x, e.y, e.rot)) Later(it, target);
            }
            // 부착물: 자리 번호 순서대로 (총열 덮개 → 부착물 1~4). 자리를 모르는 예전 저장은 알맞은 빈 자리를 고른다
            atts.Sort((a, b) => (a.Key.aslot > 0 ? a.Key.aslot : 99).CompareTo(b.Key.aslot > 0 ? b.Key.aslot : 99));
            foreach (var kv in atts)
            {
                var e = kv.Key;
                var it = kv.Value;
                if (int.TryParse(e.where.Substring(4), out int gunUid) && byUid.TryGetValue(gunUid, out var gun))
                {
                    AttachmentSlot? slot = null;
                    if (e.aslot > 0 && e.aslot <= AttachmentSlots.Count && gun.GetAttachment((AttachmentSlot)(e.aslot - 1)) == null
                        && WeaponRules.CheckAt(gun, it, (AttachmentSlot)(e.aslot - 1)) == null)
                        slot = (AttachmentSlot)(e.aslot - 1);
                    else
                    {
                        var found = WeaponRules.FindSlot(gun, it, out _);
                        if (found.HasValue && gun.GetAttachment(found.Value) == null) slot = found;
                    }
                    if (slot.HasValue)
                    {
                        int ammo = gun.LoadedAmmo;
                        gun.AttachAt(it, slot.Value);
                        gun.LoadedAmmo = ammo; // 저장된 탄 수 그대로
                        gun.OverflowAmmo = 0;
                        continue;
                    }
                }
                Later(it);
            }
            // 옛 3번 보조무기 칸에 있던 것: 1·2번 칸이 비어 있으면 그리로, 아니면 창고, 창고가 차면 주머니·배낭
            foreach (var it in oldSidearm)
            {
                if (p.Loadout.Get(EquipSlot.Primary1) == null && Loadout.Accepts(EquipSlot.Primary1, it.Def)) p.Loadout.Equip(EquipSlot.Primary1, it);
                else if (p.Loadout.Get(EquipSlot.Primary2) == null && Loadout.Accepts(EquipSlot.Primary2, it.Def)) p.Loadout.Equip(EquipSlot.Primary2, it);
                else Later(it);
            }
            foreach (var kv in late) PlaceSomewhere(p, kv.Value, kv.Key);
            return p;
        }

        /// <summary>
        /// 자리를 잃은 물건: 원래 격자 → 창고 → 주머니·배낭 → 보안 상자 → 창고에 있는 가방 안. 어디에도 자리가 없으면 말없이 잃지 않게 값의 절반을 돈으로 준다
        /// (임시 대원 귀환·보험과 같은 셈).
        /// </summary>
        static void PlaceSomewhere(PlayerProfile p, ItemInstance it, GridInventory first)
        {
            if (first != null && first.TryAdd(it)) return;
            if (p.Stash.TryAdd(it) || p.Loadout.TryAddCarried(it) || p.Loadout.Secure.TryAdd(it)) return;
            foreach (var bag in p.Stash.Items)
                if (bag.Contents != null && bag.Contents.TryAdd(it)) return;
            p.Money += it.Value / 2;
        }

        /// <summary>지금 저장 판. 2: 무기 칸 셋 (1·2번 주무기 칸, 6번 = 3번 근접 무기 칸).</summary>
        public const int CurrentVersion = 2;
        /// <summary>판 1 저장의 6번(옛 3번 보조무기 칸)과 7번(옛 4번 근접 무기 칸).</summary>
        public const int OldSidearmSlot = 6, OldMeleeSlot = 7;

        /// <summary>
        /// 판 1 저장의 '지난 출격 장비' 칸 번호를 옮긴다: 옛 근접 무기 칸(7)은 새 3번(6)으로,
        /// 옛 보조무기 칸(6)은 목록에서 비어 있는 1·2번 칸으로 (둘 다 쓰였으면 주머니·배낭에 넣을 물건으로). 부착물도 따라간다.
        /// </summary>
        static void MigrateKitSlots(List<KitEntry> kit)
        {
            bool used0 = kit.Exists(k => k.Slot == (int)EquipSlot.Primary1);
            bool used1 = kit.Exists(k => k.Slot == (int)EquipSlot.Primary2);
            int sideTo = !used0 ? (int)EquipSlot.Primary1 : !used1 ? (int)EquipSlot.Primary2 : -1;
            foreach (var k in kit)
            {
                if (k.Slot == OldSidearmSlot) k.Slot = sideTo;
                else if (k.Slot == OldMeleeSlot) k.Slot = (int)EquipSlot.Melee;
                if (k.AttachTo == OldSidearmSlot) k.AttachTo = sideTo;
                else if (k.AttachTo == OldMeleeSlot) k.AttachTo = (int)EquipSlot.Melee;
            }
        }
    }
}
