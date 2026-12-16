using System;
using System.Collections;
using System.Collections.Generic;
using System.Globalization;
using System.Reflection;
using Dollcov.Core.Appearance;
using Dollcov.Core.Enemies;
using Dollcov.Core.Items;
using Dollcov.Core.Loot;
using Dollcov.Core.Profile;
using Dollcov.Core.Progress;

namespace Dollcov.Core
{
    /// <summary>
    /// 모드 자료 한 줄. 종류(Op):
    ///   set    — Table 의 Id 항목에서 Field 값을 Value 로 바꾼다. 예) Field "Weapon.Damage", "Offers[2].Price", "Offers[+].ItemId", "Offers[last].Price", "CategoryRates[Medical]"
    ///   copy   — From 항목을 통째로 복사해 Id 라는 새 항목으로 등록한다 (새 물건·지도·임무를 만들 때).
    ///   remove — Id 항목을 지운다.
    /// </summary>
    public sealed class ModPatch
    {
        public string Op;
        public string Table;
        public string Id;
        public string From;
        public string Field;
        public string Value;
    }

    /// <summary>모드 자료를 등록부에 적용한다. 엔진이 필요 없어 규칙 검사로 시험할 수 있다.</summary>
    public static class DataPatcher
    {
        /// <summary>모드가 고칠 수 있는 표 이름.</summary>
        public static readonly string[] Tables = { "items", "maps", "quests", "traders", "recipes", "stations", "containers", "enemies", "hair", "eyes", "outfits",
            "skin", "lips", "sclera", "nails", "body_shapes", BodyDatabase.NailPatterns, BodyDatabase.NailFinishes, BodyDatabase.NailCharms,
            "outfit_pieces" };

        /// <summary>적용한다. 실패하면 이유를, 성공하면 null 을 돌려준다.</summary>
        public static string Apply(ModPatch p)
        {
            if (p == null) return "빈 줄";
            string table = (p.Table ?? "").Trim().ToLowerInvariant();
            string op = (p.Op ?? "set").Trim().ToLowerInvariant();
            try
            {
                switch (op)
                {
                    case "set":
                        {
                            var target = Find(table, p.Id);
                            if (target == null) return $"{table} 표에 '{p.Id}' 가 없음";
                            return SetPath(target, p.Field, p.Value);
                        }
                    case "copy":
                        {
                            var src = Find(table, p.From);
                            if (src == null) return $"{table} 표에 복사할 '{p.From}' 가 없음";
                            if (string.IsNullOrEmpty(p.Id)) return "새 이름표(Id)가 비어 있음";
                            var copy = DeepClone(src);
                            var idField = copy.GetType().GetField("Id");
                            if (idField == null) return $"{table} 표는 새 항목을 더할 수 없음 (종류가 코드로 정해져 있음)";
                            idField.SetValue(copy, p.Id);
                            return Register(table, copy);
                        }
                    case "remove":
                        return Remove(table, p.Id) ? null : $"{table} 표에서 '{p.Id}' 를 지울 수 없음";
                    default:
                        return $"알 수 없는 종류 '{p.Op}'";
                }
            }
            catch (Exception e)
            {
                return e.GetType().Name + ": " + e.Message;
            }
        }

        public static object Find(string table, string id)
        {
            if (id == null) return null;
            switch (table)
            {
                case "items": return ItemDatabase.Get(id);
                case "maps": return MapDatabase.Find(id);
                case "quests": return QuestDatabase.Get(id);
                case "traders": return TraderDatabase.Get(id);
                case "recipes": return HideoutDatabase.GetRecipe(id);
                case "stations": return TryEnum(id, out StationType st) ? HideoutDatabase.Get(st) : null;
                case "companions": return CompanionDatabase.Get(id);
                case "rooms": return DwellingDatabase.GetRoom(id);
                case "containers":
                    foreach (var c in ContainerDatabase.All) if (Same(c.Kind.ToString(), id)) return c;
                    return null;
                case "enemies":
                    foreach (var e in EnemyDatabase.All) if (Same(e.Kind.ToString(), id)) return e;
                    return null;
                case "hair": return LookDatabase.Get(LookSlot.Hair, id);
                case "eyes": return LookDatabase.Get(LookSlot.Eyes, id);
                case "outfits": return LookDatabase.Get(LookSlot.Outfit, id);
                case "skin": return LookDatabase.Get(LookSlot.Skin, id);
                case "lips": return LookDatabase.Get(LookSlot.Lips, id);
                case "sclera": return LookDatabase.Get(LookSlot.Sclera, id);
                case "nails": return LookDatabase.Get(LookSlot.Nail, id);
                case "body_shapes": return BodyDatabase.Get(id);
                case "outfit_pieces": return OutfitDatabase.Get(id);
                case BodyDatabase.NailPatterns:
                case BodyDatabase.NailFinishes:
                case BodyDatabase.NailCharms: return BodyDatabase.Option(table, id);
            }
            return null;
        }

        static string Register(string table, object o)
        {
            switch (table)
            {
                case "items": ItemDatabase.Register((ItemDefinition)o); return null;
                case "maps": MapDatabase.Register((MapDefinition)o); return null;
                case "quests": QuestDatabase.Register((QuestDefinition)o); return null;
                case "traders": TraderDatabase.Register((Trader)o); return null;
                case "recipes": HideoutDatabase.RegisterRecipe((Recipe)o); return null;
                case "companions": CompanionDatabase.Register((CompanionDefinition)o); return null;
                case "rooms": DwellingDatabase.RegisterRoom((RoomDefinition)o); return null;
                case "hair": LookDatabase.Register(LookSlot.Hair, (ColorOption)o); return null;
                case "eyes": LookDatabase.Register(LookSlot.Eyes, (ColorOption)o); return null;
                case "outfits": LookDatabase.Register(LookSlot.Outfit, (ColorOption)o); return null;
                case "skin": LookDatabase.Register(LookSlot.Skin, (ColorOption)o); return null;
                case "lips": LookDatabase.Register(LookSlot.Lips, (ColorOption)o); return null;
                case "sclera": LookDatabase.Register(LookSlot.Sclera, (ColorOption)o); return null;
                case "nails": LookDatabase.Register(LookSlot.Nail, (ColorOption)o); return null;
                case "body_shapes": BodyDatabase.Register((BodyShape)o); return null;
                case "outfit_pieces": OutfitDatabase.Register((OutfitPiece)o); return null;
                case BodyDatabase.NailPatterns:
                case BodyDatabase.NailFinishes:
                case BodyDatabase.NailCharms: BodyDatabase.RegisterOption(table, (NamedOption)o); return null;
            }
            return $"{table} 표는 새 항목을 더할 수 없음";
        }

        static bool Remove(string table, string id)
        {
            switch (table)
            {
                case "items": return ItemDatabase.Remove(id);
                case "maps": return MapDatabase.All.Count > 1 && MapDatabase.Remove(id);
                case "quests": return QuestDatabase.Remove(id);
                case "traders": return TraderDatabase.Remove(id);
                case "recipes": return HideoutDatabase.RemoveRecipe(id);
                case "companions": return CompanionDatabase.Remove(id);
                case "rooms": return DwellingDatabase.RemoveRoom(id);
                case "outfit_pieces": return OutfitDatabase.Remove(id);
                // 부위마다 모양이 하나는 남아야 한다
                case "body_shapes":
                    {
                        var sh = BodyDatabase.Get(id);
                        return sh != null && BodyDatabase.ShapesOf(sh.Region, false).Count > 1 && BodyDatabase.Remove(id);
                    }
                case BodyDatabase.NailPatterns:
                case BodyDatabase.NailFinishes:
                case BodyDatabase.NailCharms: return BodyDatabase.Options(table).Count > 1 && BodyDatabase.RemoveOption(table, id);
            }
            return false;
        }

        static bool Same(string a, string b) => string.Equals(a, b, StringComparison.OrdinalIgnoreCase);

        static bool TryEnum<T>(string s, out T v) where T : struct => Enum.TryParse(s, true, out v);

        // ── 값 바꾸기 ─────────────────────────────

        /// <summary>"A.B[3].C" 같은 경로의 값을 바꾼다. 중간이 비어 있으면 새로 만든다.</summary>
        public static string SetPath(object root, string path, string value)
        {
            if (string.IsNullOrEmpty(path)) return "바꿀 칸(Field)이 비어 있음";
            string[] parts = path.Split('.');
            object cur = root;
            for (int i = 0; i < parts.Length; i++)
            {
                bool last = i == parts.Length - 1;
                string name = parts[i];
                string index = null;
                int lb = name.IndexOf('[');
                if (lb >= 0)
                {
                    int rb = name.IndexOf(']', lb);
                    if (rb < 0) return $"'{parts[i]}' 의 [ ] 가 닫히지 않음";
                    index = name.Substring(lb + 1, rb - lb - 1);
                    name = name.Substring(0, lb);
                }
                // 예전 모드 파일의 희귀도 칸은 등급 칸으로 읽는다
                if (cur is ItemDefinition && string.Equals(name, "Rarity", StringComparison.OrdinalIgnoreCase)) name = "Tier";
                var f = cur.GetType().GetField(name, BindingFlags.Public | BindingFlags.Instance | BindingFlags.IgnoreCase);
                if (f == null) return $"'{cur.GetType().Name}' 에 '{name}' 칸이 없음";

                if (index == null)
                {
                    if (last) return Assign(cur, f, value);
                    object next = f.GetValue(cur);
                    if (next == null)
                    {
                        next = Activator.CreateInstance(f.FieldType);
                        f.SetValue(cur, next);
                    }
                    cur = next;
                    continue;
                }

                object coll = f.GetValue(cur);
                if (coll is IDictionary dict)
                {
                    var args = f.FieldType.GetGenericArguments();
                    object key = Convert(index, args[0], out string kerr);
                    if (kerr != null) return kerr;
                    if (last)
                    {
                        object v = Convert(value, args[1], out string verr);
                        if (verr != null) return verr;
                        dict[key] = v;
                        return null;
                    }
                    if (!dict.Contains(key) || dict[key] == null) dict[key] = Activator.CreateInstance(args[1]);
                    cur = dict[key];
                    continue;
                }
                if (coll is IList list)
                {
                    var elem = f.FieldType.IsArray ? f.FieldType.GetElementType() : f.FieldType.GetGenericArguments()[0];
                    // [+] 는 끝에 새 줄, [last] 는 마지막 줄 (방금 더한 줄을 이어서 고칠 때)
                    int n;
                    string ix = index.Trim().ToLowerInvariant();
                    if (ix == "+") n = list.Count;
                    else if (ix == "last") n = list.Count - 1;
                    else if (!int.TryParse(ix, NumberStyles.Integer, CultureInfo.InvariantCulture, out n)) n = -1;
                    if (n < 0 || n > list.Count)
                        return $"'{name}[{index}]' 번호가 범위를 벗어남 (0~{list.Count}, + 또는 last)";
                    if (n == list.Count)
                    {
                        if (f.FieldType.IsArray) return $"'{name}' 는 끝에 더할 수 없음";
                        list.Add(elem == typeof(string) ? (object)"" : Activator.CreateInstance(elem));
                    }
                    if (last)
                    {
                        object v = Convert(value, elem, out string verr);
                        if (verr != null) return verr;
                        list[n] = v;
                        return null;
                    }
                    if (list[n] == null) list[n] = Activator.CreateInstance(elem);
                    cur = list[n];
                    continue;
                }
                return $"'{name}' 는 목록이 아님";
            }
            return null;
        }

        static string Assign(object owner, FieldInfo f, string value)
        {
            var t = f.FieldType;
            // 문자열·이름표 목록은 쉼표로 나눠 통째로 바꾼다. 예) "Medical, Food"
            if (t.IsGenericType && t.GetGenericTypeDefinition() == typeof(List<>))
            {
                var elem = t.GetGenericArguments()[0];
                if (elem == typeof(string) || elem.IsEnum)
                {
                    var list = (IList)(f.GetValue(owner) ?? Activator.CreateInstance(t));
                    list.Clear();
                    foreach (var piece in (value ?? "").Split(','))
                    {
                        if (piece.Trim().Length == 0) continue;
                        object v = Convert(piece.Trim(), elem, out string err);
                        if (err != null) return err;
                        list.Add(v);
                    }
                    if (f.GetValue(owner) == null) f.SetValue(owner, list);
                    return null;
                }
            }
            object val = Convert(value, t, out string error);
            if (error != null) return error;
            f.SetValue(owner, val);
            return null;
        }

        /// <summary>글자를 칸의 형식에 맞는 값으로 바꾼다.</summary>
        public static object Convert(string s, Type t, out string error)
        {
            error = null;
            s = s ?? "";
            var inv = CultureInfo.InvariantCulture;
            if (t == typeof(string)) return s;
            // 비워 둘 수 있는 칸 (예: Weapon.Role, Weapon.BayonetMount): "기본"·"null"·빈 글자는 기본값으로 되돌린다
            var under = Nullable.GetUnderlyingType(t);
            if (under != null)
            {
                string x = s.Trim().ToLowerInvariant();
                if (x.Length == 0 || x == "null" || x == "기본" || x == "default") return null;
                return Convert(s, under, out error);
            }
            if (t == typeof(WeaponRole))
            {
                if (WeaponRoles.TryParse(s, out var role)) return role;
                error = $"'{s}' 는 무기 성격 값이 아님 (주무기·보조무기 또는 Primary·Secondary)";
                return null;
            }
            if (t == typeof(MeleeKind))
            {
                switch (s.Trim())
                {
                    case "칼": return MeleeKind.Blade;
                    case "둔기": return MeleeKind.Blunt;
                    case "대검": return MeleeKind.Greatsword;
                    case "주먹": return MeleeKind.Fist;
                }
            }
            if (t == typeof(ItemTier))
            {
                if (ItemTiers.TryParse(s, out var tier)) return tier;
                error = $"'{s}' 는 등급 값이 아님 (1, 2, 3 또는 T1, T2, T3)";
                return null;
            }
            if (t.IsEnum)
            {
                try { return Enum.Parse(t, s.Trim(), true); }
                catch { error = $"'{s}' 는 {t.Name} 값이 아님 ({string.Join(", ", Enum.GetNames(t))})"; return null; }
            }
            if (t == typeof(int))
            {
                string x = s.Trim();
                if (x.StartsWith("0x", StringComparison.OrdinalIgnoreCase)
                    && int.TryParse(x.Substring(2), NumberStyles.HexNumber, inv, out int hx)) return hx;
                if (x.StartsWith("#") && int.TryParse(x.Substring(1), NumberStyles.HexNumber, inv, out int hc)) return hc;
                if (int.TryParse(x, NumberStyles.Integer, inv, out int i)) return i;
            }
            else if (t == typeof(long) && long.TryParse(s.Trim(), NumberStyles.Integer, inv, out long l)) return l;
            else if (t == typeof(float) && float.TryParse(s.Trim(), NumberStyles.Float, inv, out float fl)) return fl;
            else if (t == typeof(double) && double.TryParse(s.Trim(), NumberStyles.Float, inv, out double d)) return d;
            else if (t == typeof(bool))
            {
                string x = s.Trim().ToLowerInvariant();
                if (x == "true" || x == "1" || x == "예") return true;
                if (x == "false" || x == "0" || x == "아니오") return false;
            }
            else if (t.IsGenericType && t.GetGenericTypeDefinition() == typeof(KeyValuePair<,>))
            {
                // "이름표:개수" 형식
                var args = t.GetGenericArguments();
                int colon = s.LastIndexOf(':');
                if (colon > 0)
                {
                    object k = Convert(s.Substring(0, colon).Trim(), args[0], out string ke);
                    object v = Convert(s.Substring(colon + 1).Trim(), args[1], out string ve);
                    if (ke == null && ve == null) return Activator.CreateInstance(t, k, v);
                }
                error = $"'{s}' 는 '이름표:개수' 형식이 아님";
                return null;
            }
            else
            {
                error = $"{t.Name} 칸은 글자로 바꿀 수 없음";
                return null;
            }
            error = $"'{s}' 를 {t.Name} 값으로 읽을 수 없음";
            return null;
        }

        // ── 통째로 복사 ─────────────────────────────

        /// <summary>정의 객체를 안쪽 목록·수치 묶음까지 통째로 복사한다.</summary>
        public static object DeepClone(object src)
        {
            if (src == null) return null;
            var t = src.GetType();
            if (t.IsPrimitive || t.IsEnum || t == typeof(string) || t == typeof(decimal) || t.IsValueType || src is Delegate)
                return src;
            if (src is IList list)
            {
                if (t.IsArray)
                {
                    var arr = (Array)src;
                    var copy = Array.CreateInstance(t.GetElementType(), arr.Length);
                    for (int i = 0; i < arr.Length; i++) copy.SetValue(DeepClone(arr.GetValue(i)), i);
                    return copy;
                }
                var nl = (IList)Activator.CreateInstance(t);
                foreach (var x in list) nl.Add(DeepClone(x));
                return nl;
            }
            if (src is IDictionary dict)
            {
                var nd = (IDictionary)Activator.CreateInstance(t);
                foreach (DictionaryEntry e in dict) nd[e.Key] = DeepClone(e.Value);
                return nd;
            }
            var obj = Activator.CreateInstance(t, true);
            for (var tt = t; tt != null && tt != typeof(object); tt = tt.BaseType)
            {
                foreach (var f in tt.GetFields(BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance | BindingFlags.DeclaredOnly))
                {
                    var v = DeepClone(f.GetValue(src));
                    if (f.IsInitOnly && v is IList vl && f.GetValue(obj) is IList target)
                    {
                        target.Clear();
                        foreach (var x in vl) target.Add(x);
                    }
                    else if (f.IsInitOnly && v is IDictionary vd && f.GetValue(obj) is IDictionary td)
                    {
                        td.Clear();
                        foreach (DictionaryEntry e in vd) td[e.Key] = e.Value;
                    }
                    else f.SetValue(obj, v);
                }
            }
            return obj;
        }
    }
}
