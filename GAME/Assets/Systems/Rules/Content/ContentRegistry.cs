using System.Collections.Generic;
using Dollcov.Core.Appearance;
using Dollcov.Core.Enemies;
using Dollcov.Core.Items;
using Dollcov.Core.Loot;
using Dollcov.Core.Profile;
using Dollcov.Core.Progress;

namespace Dollcov.Core
{
    /// <summary>
    /// 모든 등록부를 한곳에서 다룬다.
    /// 불러오는 순서: 모두 비우기 → 기본 자료(Data) → 모드 자료(Mods) 순서대로.
    /// </summary>
    public static class ContentRegistry
    {
        public static void ClearAll()
        {
            ItemDatabase.Clear();
            ContainerDatabase.Clear();
            MapDatabase.Clear();
            NoteDatabase.Clear();
            EnemyDatabase.Clear();
            EnemyWardrobe.Clear();
            QuestDatabase.Clear();
            HideoutDatabase.Clear();
            CompanionDatabase.Clear();
            DwellingDatabase.Clear();
            TraderDatabase.Clear();
            LookDatabase.Clear();
            BodyDatabase.Clear();
            OutfitDatabase.Clear();
            AvatarDatabase.Clear();
        }

        /// <summary>
        /// 모드가 물건이나 지역을 지운 뒤, 그것을 가리키던 자료를 정리한다: 파는 목록과 제작법은 지우고, 시설·동료·방이 달라던 것은 빼고,
        /// 마칠 수 없게 된 임무는 지운다. 모드를 모두 적용한 다음 한 번 부른다. 정리한 것을 한 줄씩 돌려준다 (모드 기록에 남긴다).
        /// </summary>
        public static List<string> Tidy()
        {
            var notes = new List<string>();
            bool Gone(string id) => ItemDatabase.Get(id) == null;
            bool NoMap(string id) => !string.IsNullOrEmpty(id) && MapDatabase.Find(id) == null;
            void Drop(List<KeyValuePair<string, int>> items, string what)
            {
                for (int i = items.Count - 1; i >= 0; i--)
                    if (Gone(items[i].Key)) { notes.Add(what + "에서 없어진 물건 '" + items[i].Key + "' 을(를) 뺌"); items.RemoveAt(i); }
            }

            foreach (var t in TraderDatabase.All)
                for (int i = t.Offers.Count - 1; i >= 0; i--)
                    if (Gone(t.Offers[i].ItemId)) { notes.Add("상인 " + t.Name + " 의 판매 목록에서 없어진 물건 '" + t.Offers[i].ItemId + "' 을(를) 뺌"); t.Offers.RemoveAt(i); }
            foreach (var r in new List<Recipe>(HideoutDatabase.Recipes))
                if (Gone(r.OutputId) || r.Inputs.Exists(kv => Gone(kv.Key))) { notes.Add("없어진 물건을 쓰는 제작법 '" + r.Id + "' 을(를) 지움"); HideoutDatabase.RemoveRecipe(r.Id); }
            foreach (var s in HideoutDatabase.Stations)
                foreach (var l in s.Levels) Drop(l.Items, "시설 " + s.Name);
            foreach (var q in new List<QuestDefinition>(QuestDatabase.All))
            {
                if ((q.Goal == QuestGoal.Deliver && Gone(q.ItemId)) || NoMap(q.MapId)) { notes.Add("마칠 수 없게 된 임무 '" + q.Id + "' 을(를) 지움"); QuestDatabase.Remove(q.Id); continue; }
                Drop(q.RewardItems, "임무 " + q.Title + " 보상");
            }
            foreach (var c in CompanionDatabase.All)
            {
                Drop(c.JoinItems, "동료 " + c.Name + " 합류 조건");
                Drop(c.StoryItems, "동료 " + c.Name + " 전용 의뢰");
                if (NoMap(c.RequiredMap)) { notes.Add("동료 " + c.Name + " 의 조건에서 없어진 지역 '" + c.RequiredMap + "' 을(를) 뺌"); c.RequiredMap = null; }
            }
            foreach (var r in DwellingDatabase.Rooms) Drop(r.Items, "방 " + r.Name);
            return notes;
        }
    }
}
