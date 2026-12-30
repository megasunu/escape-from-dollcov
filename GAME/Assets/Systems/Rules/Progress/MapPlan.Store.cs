using System;
using System.Collections.Generic;
using System.IO;

namespace Dollcov.Core.Progress
{
    /// <summary>
    /// 다 그린 설계도의 저장과 되읽기. 흩뿌리는 물건과 나무는 "놓을 수 있으면 놓는다" 를 난수로 거듭하는데, 실수 끝자리가 기계마다 달라
    /// 한 번만 판정이 갈려도 그 뒤가 모두 밀린다. 그래서 빌드할 때 그린 설계도를 적어 넣고 게임은 그것을 읽어, 미리 지은 길과 늘 맞게 한다.
    /// 그리는 일은 코드 검사와 같은 실행기로 한다(ETC/Tools/PlanDraw): 그래야 검사한 지도가 그대로 실린다.
    /// 탈출구와 출발 자리, 다리처럼 손으로 적은 것은 갈릴 일이 없어 담지 않는다. 난수로 놓는 것을 새로 만들면 반드시 여기에도 담는다.
    /// </summary>
    public sealed partial class MapPlan
    {
        const int StoreMark = 0x44504C33;
        List<PlanPoint> m_Trees;

        /// <summary>저장해 둔 설계도를 읽어 들였는지.</summary>
        public bool Restored { get; private set; }

        List<PlanRoad>[] Areas => new[] { Roads, NoTrees, Rails, Paved, Keep, Ice, Waters };
        List<PlanPoint>[] Points => new[] { NightLamps, Lamps, EnemySpots, EliteSpots, CacheSpots, RescueSpots };

        public byte[] Save()
        {
            using var stream = new MemoryStream();
            using (var w = new BinaryWriter(stream))
            {
                w.Write(StoreMark); w.Write(LookSeed); w.Write(Buildings.Count);
                foreach (var l in Areas)
                {
                    w.Write(l.Count);
                    foreach (var r in l) { w.Write(r.X0); w.Write(r.Z0); w.Write(r.X1); w.Write(r.Z1); w.Write(r.Asphalt); w.Write(r.Dirt); }
                }
                foreach (var l in Points) Write(w, l);
                Write(w, Trees());
                w.Write(Paths.Count);
                foreach (var l in Paths) Write(w, l);
                w.Write(Marks.Count);
                foreach (var k in Marks) { w.Write((int)k.Look); w.Write(k.X0); w.Write(k.Z0); w.Write(k.X1); w.Write(k.Z1); }
                w.Write(Items.Count);
                foreach (var i in Items) { w.Write((short)i.Kind); w.Write(i.X); w.Write(i.Z); w.Write(i.Yaw); }
                w.Write(Crates.Count);
                foreach (var c in Crates) { w.Write((int)c.Kind); w.Write(c.X); w.Write(c.Z); w.Write(c.Yaw); w.Write(c.Chance); w.Write(c.Richness); }
                w.Write(Labels.Count);
                foreach (var l in Labels) { w.Write(l.Text); w.Write(l.At.X); w.Write(l.At.Z); w.Write(l.Major); }
                // 빈틈을 채우는 작은 집은 난수로 자리를 정하므로 건물도 통째로 적는다
                foreach (var b in Buildings)
                {
                    w.Write(b.Name); w.Write((int)b.Look); w.Write(b.X0); w.Write(b.Z0); w.Write(b.X1); w.Write(b.Z1); w.Write(b.Height); w.Write(b.Walls.Count);
                    foreach (var q in b.Walls)
                    {
                        w.Write(q.AlongX); w.Write(q.Outer); w.Write(q.Line); w.Write(q.From); w.Write(q.To); w.Write(q.Doors.Length);
                        foreach (var d in q.Doors) { w.Write(d.At); w.Write(d.Width); }
                    }
                }
                w.Write(StoreMark);
            }
            return stream.ToArray();
        }

        /// <summary>저장한 설계도로 바꾼다. 다른 설계도의 것이거나 깨졌으면 아무것도 바꾸지 않고 거짓을 돌려준다.</summary>
        public bool Restore(byte[] data)
        {
            var areas = new List<List<PlanRoad>>();
            var points = new List<List<PlanPoint>>();
            List<PlanPoint> trees;
            var paths = new List<List<PlanPoint>>();
            var marks = new List<PlanMark>();
            var items = new List<PlanItem>();
            var crates = new List<PlanCrate>();
            var labels = new List<PlanLabel>();
            var buildings = new List<PlanBuilding>();
            try
            {
                using var r = new BinaryReader(new MemoryStream(data));
                if (r.ReadInt32() != StoreMark || r.ReadInt32() != LookSeed) return false;
                int built = r.ReadInt32();   // 난수로 놓은 집은 기계마다 수까지 다를 수 있으니 견주지 않고 적힌 대로 읽는다
                for (int k = Areas.Length; k > 0; k--)
                {
                    var l = new List<PlanRoad>();
                    for (int n = r.ReadInt32(); n > 0; n--) l.Add(new PlanRoad(r.ReadSingle(), r.ReadSingle(), r.ReadSingle(), r.ReadSingle(), r.ReadBoolean(), r.ReadBoolean()));
                    areas.Add(l);
                }
                for (int k = Points.Length; k > 0; k--) points.Add(Read(r));
                trees = Read(r);
                for (int n = r.ReadInt32(); n > 0; n--) paths.Add(Read(r));
                for (int n = r.ReadInt32(); n > 0; n--) marks.Add(new PlanMark((MarkLook)r.ReadInt32(), r.ReadSingle(), r.ReadSingle(), r.ReadSingle(), r.ReadSingle()));
                for (int n = r.ReadInt32(); n > 0; n--) items.Add(new PlanItem((PlanProp)r.ReadInt16(), r.ReadSingle(), r.ReadSingle(), r.ReadSingle()));
                for (int n = r.ReadInt32(); n > 0; n--) crates.Add(new PlanCrate((Loot.ContainerKind)r.ReadInt32(), r.ReadSingle(), r.ReadSingle(), r.ReadSingle(), r.ReadSingle(), r.ReadSingle()));
                for (int n = r.ReadInt32(); n > 0; n--) labels.Add(new PlanLabel(r.ReadString(), r.ReadSingle(), r.ReadSingle(), r.ReadBoolean()));
                for (int n = built; n > 0; n--)
                {
                    var b = new PlanBuilding(r.ReadString(), (PlanLook)r.ReadInt32(), r.ReadSingle(), r.ReadSingle(), r.ReadSingle(), r.ReadSingle(), r.ReadSingle());
                    for (int k = r.ReadInt32(); k > 0; k--)
                    {
                        var q = new PlanWall { AlongX = r.ReadBoolean(), Outer = r.ReadBoolean(), Line = r.ReadSingle(), From = r.ReadSingle(), To = r.ReadSingle() };
                        var doors = new PlanDoor[r.ReadInt32()];
                        for (int i = 0; i < doors.Length; i++) doors[i] = new PlanDoor(r.ReadSingle(), r.ReadSingle());
                        q.Doors = doors;
                        b.Walls.Add(q);
                    }
                    buildings.Add(b);
                }
                if (r.ReadInt32() != StoreMark) return false;
            }
            catch (Exception e) when (e is IOException || e is ArgumentException) { return false; }
            for (int k = 0; k < areas.Count; k++) Swap(Areas[k], areas[k]);
            for (int k = 0; k < points.Count; k++) Swap(Points[k], points[k]);
            Swap(Marks, marks); Swap(Items, items); Swap(Crates, crates); Swap(Labels, labels); Swap(Paths, paths); Swap(Buildings, buildings);
            m_Trees = trees;
            m_Cells = null;
            m_PathCells = null;
            m_RoadCells = new RectCells(); m_RailCells = new RectCells(); m_PavedCells = new RectCells(); m_IceCells = new RectCells(); m_KeepCells = new RectCells();
            return Restored = true;
        }

        /// <summary>저장한 설계도의 지문 (여덟 글자). 검사한 지도와 게임에 실린 지도가 같은지 기록으로 견준다.</summary>
        public static string Seal(byte[] data)
        {
            uint h = 2166136261;
            foreach (byte b in data) h = unchecked((h ^ b) * 16777619);
            return h.ToString("x8");
        }

        static void Swap<T>(List<T> to, List<T> from) { to.Clear(); to.AddRange(from); }

        static void Write(BinaryWriter w, List<PlanPoint> l)
        {
            w.Write(l.Count);
            foreach (var p in l) { w.Write(p.X); w.Write(p.Z); }
        }

        static List<PlanPoint> Read(BinaryReader r)
        {
            var l = new List<PlanPoint>();
            for (int n = r.ReadInt32(); n > 0; n--) l.Add(new PlanPoint(r.ReadSingle(), r.ReadSingle()));
            return l;
        }
    }
}
