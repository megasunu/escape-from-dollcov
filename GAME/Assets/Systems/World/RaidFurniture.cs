using System.Collections.Generic;
using Dollcov.Core.Progress;
using UnityEngine;

namespace Dollcov.Game
{
    /// <summary>
    /// 방 안 가구를 그린다. 모양은 <see cref="FurnitureForms"/> 에 있고 여기서는 그물에 담기만 한다.
    /// 낮은 가구는 소품 그물에 칸마다 합치고, 사람을 가리면 숨는 키 큰 가구는 모습이 같은 것끼리 그물을 나눠 쓴다.
    /// 손잡이 같은 잔손질은 작은 살림(RaidClutter)과 함께 주인공 둘레의 칸에서만 만든다.
    /// 충돌체는 예전과 같은 자리와 크기로 둔다.
    /// </summary>
    public partial class RaidWorld
    {
        static Color Paint(Tint t) => new Color(t.R, t.G, t.B);

        static Surf SurfOf(Stuff s)
        {
            switch (s)
            {
                case Stuff.Wood: return Surf.Wood;
                case Stuff.Metal: return Surf.Metal;
                case Stuff.Concrete: return Surf.Concrete;
                case Stuff.Leaf: return Surf.Leaf;
                default: return Surf.Plaster;
            }
        }

        /// <summary>소품 그물에 담는 붓. Plain 이면 무늬 없이 한 겉면에 모은다 (작은 살림과 같은 그물에 들어가게).</summary>
        sealed class KitPen : IFurniturePen
        {
            public PropKit Kit;
            public Fr F;
            public bool Plain;
            Surf Of(Stuff s) => Plain ? Surf.Plaster : SurfOf(s);
            public void Box(float x, float y, float z, float w, float h, float d, Tint c, Stuff s, float rx, float ry, float rz, float tex)
                => Kit.Box(F.W(x, y, z), new Vector3(w, h, d), F.R * Quaternion.Euler(rx, ry, rz), Paint(c), Of(s), Plain ? 0f : tex);
            public void Cyl(float x, float y, float z, float h, float r0, float r1, int sides, Tint c, Stuff s, float rx, float ry, float rz, Tint? top, bool bottom)
                => Kit.Cyl(F.W(x, y, z), F.R * Quaternion.Euler(rx, ry, rz), h, r0, r1, sides, Paint(c), Of(s), Plain ? 0f : 0.4f, top.HasValue ? Paint(top.Value) : (Color?)null, bottom);
            public void Ball(float x, float y, float z, float w, float h, float d, Tint c, Stuff s)
                => Kit.Blob(F.W(x, y, z), new Vector3(w, h, d), F.R, Paint(c), Of(s), Plain ? 0f : 0.3f, 3, 0f, false, Paint(c * 0.78f));
            public void Soft(float x, float y, float z, float w, float h, float d, float bevel, bool puff, Tint c, Stuff s, float rx, float ry, float rz, float tex)
                => Kit.Soft(F.W(x, y, z), new Vector3(w, h, d), F.R * Quaternion.Euler(rx, ry, rz), bevel, puff, Paint(c), Of(s), Plain ? 0f : tex);
            public void Sheet(float[] xyz, int nx, int nz, Tint c, Stuff s, bool both) => Kit.Sheet(F.P, F.R, xyz, nx, nz, Paint(c), Of(s), both);
            public void Blade(float x0, float y0, float z0, float x1, float y1, float z1, float sx, float sz, Tint root, Tint tip)
                => Kit.Blade(F.W(x0, y0, z0), F.W(x1, y1, z1), F.R * new Vector3(sx, 0, sz), Paint(root), Paint(tip), Surf.Leaf, 0.5f);
        }

        /// <summary>물건 기준의 자기 그물에 담는 붓.</summary>
        sealed class MeshPen : IFurniturePen
        {
            public readonly Dictionary<Surf, SurfMesh> Parts = new Dictionary<Surf, SurfMesh>();
            SurfMesh Of(Stuff s) { var k = SurfOf(s); if (!Parts.TryGetValue(k, out var m)) Parts[k] = m = new SurfMesh(); return m; }
            public void Box(float x, float y, float z, float w, float h, float d, Tint c, Stuff s, float rx, float ry, float rz, float tex)
                => Of(s).Box(new Vector3(x, y, z), new Vector3(w, h, d), Quaternion.Euler(rx, ry, rz), Paint(c), tex);
            public void Cyl(float x, float y, float z, float h, float r0, float r1, int sides, Tint c, Stuff s, float rx, float ry, float rz, Tint? top, bool bottom)
                => Of(s).Cyl(new Vector3(x, y, z), Quaternion.Euler(rx, ry, rz), h, r0, r1, sides, Paint(c), 0.4f, top.HasValue ? Paint(top.Value) : (Color?)null, bottom);
            public void Ball(float x, float y, float z, float w, float h, float d, Tint c, Stuff s)
                => Of(s).Blob(new Vector3(x, y, z), new Vector3(w, h, d), Quaternion.identity, Paint(c), 0.3f, 3, 0f, false, Paint(c * 0.78f));
            public void Soft(float x, float y, float z, float w, float h, float d, float bevel, bool puff, Tint c, Stuff s, float rx, float ry, float rz, float tex)
                => Of(s).Soft(new Vector3(x, y, z), new Vector3(w, h, d), Quaternion.Euler(rx, ry, rz), bevel, puff, Paint(c), tex);
            public void Sheet(float[] xyz, int nx, int nz, Tint c, Stuff s, bool both) => Of(s).Sheet(Vector3.zero, Quaternion.identity, xyz, nx, nz, Paint(c), 0.3f, both);
            public void Blade(float x0, float y0, float z0, float x1, float y1, float z1, float sx, float sz, Tint root, Tint tip)
                => Of(Stuff.Leaf).Blade(new Vector3(x0, y0, z0), new Vector3(x1, y1, z1), new Vector3(sx, 0, sz), Paint(root), Paint(tip), 0.5f);
        }

        KitPen m_KitPen;
        FurnitureForms m_KitForms, m_FarForms;
        readonly Dictionary<int, List<(Surf surf, Mesh mesh)>> m_Furnished = new Dictionary<int, List<(Surf, Mesh)>>(), m_FarFurnished = new Dictionary<int, List<(Surf, Mesh)>>();

        FurnitureLook LookOf(PlanItem i)
        {
            foreach (var b in Map.Plan.Buildings) if (i.X > b.X0 && i.X < b.X1 && i.Z > b.Z0 && i.Z < b.Z1) return FurnitureLook.Of(i, b);
            return FurnitureLook.Of(i, null);
        }

        FurnitureForms KitForms(PropKit kit, Fr f, bool plain, bool far = false)
        {
            if (m_KitForms == null) { m_KitForms = new FurnitureForms(m_KitPen = new KitPen()); m_FarForms = new FurnitureForms(new FarPen(m_KitPen)); }
            m_KitPen.Kit = kit; m_KitPen.F = f; m_KitPen.Plain = plain;
            return far ? m_FarForms : m_KitForms;
        }

        /// <summary>낮은 가구를 소품 그물에 담는다. 가구가 아니면 거짓.</summary>
        bool Furnish(Fr f, PlanItem i)
        {
            SkipOldDraws(i.Kind);
            return PlaceFurniture(f, i.Kind, LookOf(i));
        }

        /// <summary>키 큰 가구의 그물을 뿌리에 붙인다. 가구가 아니면 거짓.</summary>
        bool Dress(Transform g, Fr f, PlanItem i)
        {
            if (RaiseExhibit(g, f, i)) return true;
            if (!FurnitureLook.Tall(i.Kind)) return false;
            var look = LookOf(i).Shared();
            if (!Surfaces.Available) { m_Kit.At(f.P); return KitForms(m_Kit, f, false).Body(i.Kind, look); }
            int key = (int)i.Kind * 64 + look.Key;
            var (hall, turn) = HallPiece(i);
            if (hall != HallTheme.None) key += (((int)hall * 30) + turn % 30) * 100000;
            if (!m_Furnished.TryGetValue(key, out var list))
            {
                var pen = new MeshPen();
                new FurnitureForms(pen).Body(i.Kind, look);
                if (hall != HallTheme.None) TopTall(pen, i, hall, turn, false);
                m_Furnished[key] = list = BakeParts(pen.Parts, "가구 " + i.Kind);
                var far = new MeshPen();
                new FurnitureForms(new FarPen(far)).Body(i.Kind, look);
                if (hall != HallTheme.None) TopTall(far, i, hall, turn, true);
                m_FarFurnished[key] = BakeParts(far.Parts, "먼 가구 " + i.Kind);
            }
            foreach (var (surf, mesh) in list)
            {
                var go = new GameObject(surf.ToString());
                go.transform.SetParent(g, false);
                Skin(go, mesh, surf);
                SwapFar(go, surf, m_FarFurnished[key], f.P, 1f);
            }
            return true;
        }

        /// <summary>가까이에서만 보이는 잔손질. 작은 살림의 칸을 만들 때 부른다.</summary>
        void TrimFurniture(PlanItem i, PlanBuilding home)
        {
            // 키 큰 가구는 잔손질까지 제 그물에 들어 있다 (사람을 가릴 때 함께 숨도록)
            if (FurnitureLook.Tall(i.Kind)) return;
            m_Bits.At(new Vector3(i.X, 0f, i.Z));
            KitForms(m_Bits, new Fr(new Vector3(i.X, 0f, i.Z), i.Yaw), true).Trim(i.Kind, FurnitureLook.Of(i, home));
        }

        /// <summary>
        /// 예전 모양이 뽑던 만큼 겉모습 난수를 흘려보낸다. 나무와 바위가 같은 난수를 이어 쓰므로, 덜 뽑으면 그 모습과 충돌체가 달라져 미리 지은 길과 어긋난다.
        /// </summary>
        void SkipOldDraws(PlanProp kind)
        {
            int n = 0;
            switch (kind)
            {
                case PlanProp.Bed: n = 3; break;
                case PlanProp.Desk: n = 2; break;
                case PlanProp.Table: n = 5; break;
                case PlanProp.Boxes: n = 4; break;
                case PlanProp.Planter: n = 18; break;
                case PlanProp.Sofa: case PlanProp.Locker: case PlanProp.Fridge: case PlanProp.Wardrobe: n = 1; break;
                case PlanProp.Conveyor:
                    for (float x = -2.3f; x < 2.7f; x += 1.1f) if (!DC(0.35f)) n = DC(0.5f) ? Skip(1) : Skip(2);
                    break;
                case PlanProp.DollRack:
                    for (int k = 0; k < 15; k++) if (!DC(0.3f)) { Skip(1); if (DC(0.65f)) Skip(1); }
                    break;
                case PlanProp.Bookshelf:
                    for (int r = 0; r < 3; r++)
                        for (float x = -0.8f; x < 0.7f;)
                        {
                            float w = D(0.12f, 0.34f);
                            Skip(1);
                            if (!DC(0.2f)) Skip(2);
                            x += w + 0.02f;
                        }
                    break;
            }
            Skip(n);
        }

        int Skip(int n) { for (; n > 0; n--) m_Deco.NextDouble(); return 0; }

        /// <summary>그리지 않는 막는 상자 (물건 기준). 예전에 상자마다 두던 것과 같은 자리와 크기, 같은 겉면이다.</summary>
        static void Block(Transform g, Vector3 at, Vector3 size, Color tint, Surf surf)
        {
            var go = new GameObject("막음");
            go.transform.SetParent(g, false);
            go.transform.localPosition = at;
            go.transform.localScale = size;
            go.AddComponent<BoxCollider>();
            var tag = go.AddComponent<SurfaceTag>();
            tag.Surf = surf;
            tag.Tint = tint;
        }

        /// <summary>뿌리 하나에 통째로 붙이는 충돌 상자.</summary>
        static void Shell(Transform g, float w, float h, float d)
        {
            var box = g.gameObject.AddComponent<BoxCollider>();
            box.center = new Vector3(0, h * 0.5f, 0);
            box.size = new Vector3(w, h, d);
        }

        Transform Tallboy(Transform root, Fr f, PlanItem i, string name)
        {
            var g = Group(root, f, name);
            SkipOldDraws(i.Kind);
            Dress(g, f, i);
            return g;
        }

        void BuildLocker(Transform root, Fr f, PlanItem i) => Block(Tallboy(root, f, i, "사물함"), new Vector3(0, 0.95f, 0), new Vector3(1.8f, 1.9f, 0.5f), new Color(0.46f, 0.52f, 0.5f), Surf.Metal);

        /// <summary>병상 사이 천 칸막이. 시야만 가리는 얇은 가림막이지만 충돌은 있다.</summary>
        void BuildScreen(Transform root, Fr f, PlanItem i) => Shell(Tallboy(root, f, i, "칸막이"), 2f, 1.75f, 0.12f);

        void BuildDollRack(Transform root, Fr f, PlanItem i) => Shell(Tallboy(root, f, i, "인형 부품 선반"), 2.4f, 1.9f, 0.6f);

        void BuildBookshelf(Transform root, Fr f, PlanItem i) => Shell(Tallboy(root, f, i, "책장"), 1.8f, 1.9f, 0.4f);

        void BuildFridge(Transform root, Fr f, PlanItem i) => Block(Tallboy(root, f, i, "냉장고"), new Vector3(0, 0.925f, 0.02f), new Vector3(0.8f, 1.85f, 0.64f), new Color(0.74f, 0.74f, 0.68f), Surf.Metal);

        void BuildWardrobe(Transform root, Fr f, PlanItem i) => Block(Tallboy(root, f, i, "옷장"), new Vector3(0, 1f, 0), new Vector3(1.56f, 2f, 0.54f), new Color(0.5f, 0.35f, 0.24f), Surf.Wood);

        void BuildPress(Transform root, Fr f, PlanItem i)
        {
            var g = Tallboy(root, f, i, "찍는 기계");
            var green = new Color(0.32f, 0.44f, 0.38f);
            Block(g, new Vector3(0, 0.45f, 0), new Vector3(2.2f, 0.9f, 1.8f), green, Surf.Metal);
            foreach (float x in new[] { -0.9f, 0.9f }) Block(g, new Vector3(x, 1.35f, 0), new Vector3(0.35f, 0.9f, 1.2f), green * 0.85f, Surf.Metal);
            Block(g, new Vector3(0, 2.05f, 0), new Vector3(2.2f, 0.5f, 1.4f), green, Surf.Metal);
        }

        /// <summary>격리 장치: 푸른 유리통 안에 인형 그림자가 서 있다.</summary>
        void BuildCapsule(Transform root, Fr f, PlanItem i)
        {
            var g = Tallboy(root, f, i, "격리 장치");
            Block(g, new Vector3(0, 0.2f, 0), new Vector3(1.3f, 0.4f, 1.2f), s_Steel * 0.8f, Surf.Metal);
            Block(g, new Vector3(0, 1.2f, 0.05f), new Vector3(1f, 1.6f, 0.9f), new Color(0.36f, 0.62f, 0.64f), Surf.Plaster);
            Block(g, new Vector3(0, 2.15f, 0), new Vector3(1.3f, 0.3f, 1.2f), s_Steel * 0.8f, Surf.Metal);
        }

        void BuildRug(Fr f, PlanItem i)
        {
            m_Kit.At(f.P);
            m_Kit.Shadow = false;
            Furnish(f, i);
            m_Kit.Shadow = true;
        }
    }

    public sealed partial class PropKit
    {
        /// <summary>모서리를 둥글린 상자 (<see cref="SoftBox"/>).</summary>
        public void Soft(Vector3 c, Vector3 size, Quaternion r, float bevel, bool puff, Color col, Surf s, float tex)
        {
            if (m_Fallback != null) m_Fallback.Box(c, size, r, col);
            else Part(s, Mathf.Max(size.x, Mathf.Max(size.y, size.z))).Soft(c, size, r, bevel, puff, col, tex);
        }

        /// <summary>천. 질감 셰이더가 있을 때만 그린다.</summary>
        public void Sheet(Vector3 at, Quaternion r, float[] xyz, int nx, int nz, Color col, Surf s, bool both)
        {
            if (m_Fallback == null) Part(s).Sheet(at, r, xyz, nx, nz, col, 0.3f, both);
        }
    }

    public sealed partial class SurfMesh
    {
        static readonly float[] s_SoftAt = new float[SoftBox.Points * 3], s_SoftN = new float[SoftBox.Points * 3];

        /// <summary>모서리를 둥글린 상자. puff 가 아니면 윗면의 점을 따로 두어 평평하게 빛난다.</summary>
        public void Soft(Vector3 center, Vector3 size, Quaternion rot, float bevel, bool puff, Color color, float tex)
        {
            var col = Lin(color, tex);
            var turn = new Turn(rot);
            SoftBox.Fill(size.x, size.y, size.z, bevel, s_SoftAt, s_SoftN);
            Room(SoftBox.Points + 8, SoftBox.Index.Length);
            int b = m_Vn;
            for (int i = 0; i < SoftBox.Points * 3; i += 3) Vert(center + turn.Of(new Vector3(s_SoftAt[i], s_SoftAt[i + 1], s_SoftAt[i + 2])), turn.Of(new Vector3(s_SoftN[i], s_SoftN[i + 1], s_SoftN[i + 2])), col);
            int cap = 0;
            if (!puff)
            {
                cap = 8;
                var up = turn.Of(Vector3.up);
                for (int i = SoftBox.Points - 8; i < SoftBox.Points; i++) Vert(m_V[b + i], up, col);
            }
            var t = SoftBox.Index;
            for (int i = 0; i < t.Length; i += 3) { int o = b + (i >= SoftBox.CapStart ? cap : 0); Face(o + t[i], o + t[i + 1], o + t[i + 2]); }
        }

        /// <summary>점 (nx + 1) × (nz + 1) 개를 잇는 부드러운 천. both 면 뒷면도 만든다.</summary>
        public void Sheet(Vector3 at, Quaternion rot, float[] xyz, int nx, int nz, Color color, float tex, bool both)
        {
            var col = Lin(color, tex);
            var turn = new Turn(rot);
            int row = nx + 1, count = row * (nz + 1);
            Vector3 P(int i, int k) { int q = (k * row + i) * 3; return new Vector3(xyz[q], xyz[q + 1], xyz[q + 2]); }
            Room(both ? count * 2 : count, nx * nz * (both ? 12 : 6));
            int b = m_Vn;
            for (int side = 0; side < (both ? 2 : 1); side++)
                for (int k = 0; k <= nz; k++)
                    for (int i = 0; i <= nx; i++)
                    {
                        // 이웃한 점들로 기울기를 잰다
                        var n = Vector3.Cross(P(i, Mathf.Min(k + 1, nz)) - P(i, Mathf.Max(k - 1, 0)), P(Mathf.Min(i + 1, nx), k) - P(Mathf.Max(i - 1, 0), k)).normalized;
                        Vert(at + turn.Of(P(i, k)), turn.Of(side == 0 ? n : -n), col);
                    }
            for (int k = 0; k < nz; k++)
                for (int i = 0; i < nx; i++)
                {
                    int a = b + k * row + i;
                    Face(a, a + row, a + 1); Face(a + 1, a + row, a + row + 1);
                    if (!both) continue;
                    a += count;
                    Face(a, a + 1, a + row); Face(a + 1, a + row + 1, a + row);
                }
        }
    }
}
