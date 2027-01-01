using System;
using System.Collections.Generic;

namespace Dollcov.Core.Items
{
    /// <summary>
    /// 칸 단위 가방 격자. 물건은 왼쪽 위 칸(X, Y)과 크기로 자리를 차지한다.
    /// </summary>
    public sealed class GridInventory
    {
        public readonly int Width;
        public readonly int Height;
        public readonly string Name;
        readonly List<ItemInstance> m_Items = new List<ItemInstance>();

        /// <summary>내용이 바뀔 때마다 증가. 화면 갱신 판단용.</summary>
        public int Revision { get; private set; }

        public IReadOnlyList<ItemInstance> Items => m_Items;

        public GridInventory(int width, int height, string name = "")
        {
            if (width <= 0 || height <= 0) throw new ArgumentException("격자 크기는 1 이상이어야 합니다.");
            Width = width;
            Height = height;
            Name = name;
        }

        public bool InBounds(int x, int y, int w, int h)
            => x >= 0 && y >= 0 && x + w <= Width && y + h <= Height;

        public ItemInstance GetAt(int x, int y)
        {
            foreach (var it in m_Items)
                if (x >= it.X && x < it.X + it.Width && y >= it.Y && y < it.Y + it.Height)
                    return it;
            return null;
        }

        /// <summary>이 격자에 넣을 수 있는 물건인지 (없으면 모두 허용).</summary>
        public Predicate<ItemInstance> Accept;

        public bool CanPlace(ItemInstance item, int x, int y, bool rotated, ItemInstance ignore = null)
        {
            if (Accept != null && !Accept(item)) return false;
            int w = rotated ? item.Def.Height : item.Def.Width;
            int h = rotated ? item.Def.Width : item.Def.Height;
            if (!InBounds(x, y, w, h)) return false;
            // 배낭을 자기 자신(또는 그 안쪽) 격자에 넣는 것 방지
            if (item.ContainsGrid(this)) return false;
            foreach (var other in m_Items)
            {
                if (other == item || other == ignore) continue;
                if (x < other.X + other.Width && x + w > other.X &&
                    y < other.Y + other.Height && y + h > other.Y)
                    return false;
            }
            return true;
        }

        public bool TryPlace(ItemInstance item, int x, int y, bool rotated)
        {
            if (!CanPlace(item, x, y, rotated)) return false;
            item.Owner?.Remove(item);
            item.X = x;
            item.Y = y;
            item.Rotated = rotated;
            item.Owner = this;
            m_Items.Add(item);
            Revision++;
            return true;
        }

        /// <summary>
        /// 이 물건이 (같은 종류 묶음에 합치는 것까지 쳐서) 통째로 들어가는가. 바꾸지는 않는다.
        /// TryAdd 는 일부만 합치고 실패할 수 있으므로, 일부만 들어가면 안 되는 곳(사기 등)은 이것을 먼저 본다.
        /// </summary>
        public bool CanFit(ItemInstance item)
        {
            if (item == null) return false;
            if (Accept != null && !Accept(item)) return false;
            if (item.Def.IsStackable)
            {
                int room = 0;
                foreach (var other in m_Items)
                    if (other != item && other.Def == item.Def && other.Count < other.Def.MaxStack) room += other.Def.MaxStack - other.Count;
                if (room >= item.Count) return true;
            }
            return FindFreeSpot(item, out _, out _, out _);
        }

        public bool FindFreeSpot(ItemInstance item, out int x, out int y, out bool rotated)
        {
            for (int pass = 0; pass < 2; pass++)
            {
                bool rot = pass == 1;
                if (rot && item.Def.Width == item.Def.Height) break;
                for (int yy = 0; yy < Height; yy++)
                for (int xx = 0; xx < Width; xx++)
                {
                    if (CanPlace(item, xx, yy, rot))
                    {
                        x = xx; y = yy; rotated = rot;
                        return true;
                    }
                }
            }
            x = y = 0;
            rotated = false;
            return false;
        }

        /// <summary>
        /// 같은 종류 묶음에 먼저 합치고, 남은 것은 빈 칸에 놓는다.
        /// 전부 들어가면 true. 일부만 들어간 경우 item.Count에 남은 수가 남는다.
        /// </summary>
        public bool TryAdd(ItemInstance item)
        {
            if (item == null) return false; // 모드가 지운 물건은 만들어지지 않는다
            if (item.Def.IsStackable)
            {
                foreach (var other in m_Items)
                {
                    if (other == item || other.Def != item.Def || other.Count >= other.Def.MaxStack) continue;
                    int move = Math.Min(item.Count, other.Def.MaxStack - other.Count);
                    other.Count += move;
                    item.Count -= move;
                    Revision++;
                    if (item.Count <= 0)
                    {
                        item.Owner?.Remove(item);
                        return true;
                    }
                }
            }
            if (FindFreeSpot(item, out int x, out int y, out bool rot))
                return TryPlace(item, x, y, rot);
            return false;
        }

        /// <summary>
        /// 새로 만든 물건 여럿을 모두 넣거나, 하나라도 못 넣으면 아무것도 바꾸지 않는다.
        /// (넣은 물건만 빼서 되돌리면 기존 묶음에 합쳐진 몫이 남아 물건이 불어난다)
        /// </summary>
        public bool TryAddAll(IList<ItemInstance> items)
        {
            var saved = Snapshot();
            var counts = new int[items.Count];
            for (int i = 0; i < counts.Length; i++) counts[i] = items[i].Count;
            foreach (var it in items)
            {
                if (TryAdd(it)) continue;
                Restore(saved);
                for (int i = 0; i < counts.Length; i++) items[i].Count = counts[i];
                return false;
            }
            return true;
        }

        List<(ItemInstance it, int x, int y, bool rot, int count)> Snapshot()
        {
            var saved = new List<(ItemInstance it, int x, int y, bool rot, int count)>();
            foreach (var it in m_Items) saved.Add((it, it.X, it.Y, it.Rotated, it.Count));
            return saved;
        }

        void Restore(List<(ItemInstance it, int x, int y, bool rot, int count)> saved)
        {
            Clear();
            foreach (var s in saved)
            {
                s.it.Count = s.count;
                s.it.X = s.x; s.it.Y = s.y; s.it.Rotated = s.rot;
                s.it.Owner = this;
                m_Items.Add(s.it);
            }
            Revision++;
        }

        public bool Remove(ItemInstance item)
        {
            if (!m_Items.Remove(item)) return false;
            item.Owner = null;
            Revision++;
            return true;
        }

        public void Clear()
        {
            foreach (var it in m_Items) it.Owner = null;
            m_Items.Clear();
            Revision++;
        }

        public void MarkChanged() => Revision++;

        /// <summary>
        /// 종류별로 정리한다 (묶음은 합친다). 큰 물건부터 빈틈없이 채운다.
        /// 다 넣지 못하면 원래대로 되돌리고 false.
        /// </summary>
        public bool Sort()
        {
            var saved = Snapshot();
            var order = new List<ItemInstance>(m_Items);
            order.Sort((a, b) =>
            {
                int c = a.Def.Category.CompareTo(b.Def.Category);
                if (c != 0) return c;
                c = (b.Def.Width * b.Def.Height).CompareTo(a.Def.Width * a.Def.Height);
                if (c != 0) return c;
                return string.CompareOrdinal(a.Def.Id, b.Def.Id);
            });
            Clear();
            bool ok = true;
            foreach (var it in order)
            {
                if (it.Count <= 0) continue;
                it.Rotated = false;
                if (!TryAdd(it)) { ok = false; break; }
            }
            if (ok) return true;
            Restore(saved);
            return false;
        }

        public int CountOf(string defId)
        {
            int n = 0;
            foreach (var it in m_Items)
            {
                if (it.Def.Id == defId) n += it.Count;
                if (it.Contents != null) n += it.Contents.CountOf(defId);
            }
            return n;
        }

        /// <summary>중첩된 격자까지 뒤져 최대 amount개를 소모한다. 실제 소모량을 돌려준다.</summary>
        public int Consume(string defId, int amount)
        {
            int taken = 0;
            for (int i = m_Items.Count - 1; i >= 0 && taken < amount; i--)
            {
                var it = m_Items[i];
                if (it.Contents != null)
                    taken += it.Contents.Consume(defId, amount - taken);
                if (taken >= amount) break;
                if (it.Def.Id != defId) continue;
                int t = Math.Min(it.Count, amount - taken);
                it.Count -= t;
                taken += t;
                if (it.Count <= 0) Remove(it);
                else Revision++;
            }
            return taken;
        }

        /// <summary>중첩 격자까지 포함해 조건에 맞는 첫 물건을 찾는다.</summary>
        public ItemInstance Find(Predicate<ItemInstance> match)
        {
            foreach (var it in m_Items)
            {
                if (match(it)) return it;
                if (it.Contents != null)
                {
                    var inner = it.Contents.Find(match);
                    if (inner != null) return inner;
                }
            }
            return null;
        }

        public int TotalValue()
        {
            int v = 0;
            foreach (var it in m_Items) v += it.Value;
            return v;
        }
    }
}
