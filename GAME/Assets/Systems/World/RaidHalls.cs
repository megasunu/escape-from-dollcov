using System.Collections.Generic;
using Dollcov.Core.Progress;
using UnityEngine;

namespace Dollcov.Game
{
    /// <summary>
    /// 넓은 공공 건물(박물관, 미술관, 전시장, 백화점, 청사, 격납고, 연회장)의 물건을 자리마다 다르게 그린다.
    /// 모습만 바꾼다: 충돌체와 숨는 단위는 예전 물건의 것 그대로이고, 겉면이 하나라 그리는 횟수는 늘지 않는다.
    /// </summary>
    public partial class RaidWorld
    {
        Dictionary<(PlanProp, float, float), (HallTheme theme, int turn)> m_Halls;

        (HallTheme theme, int turn) HallPiece(PlanItem i)
        {
            if (m_Halls == null)
            {
                m_Halls = new Dictionary<(PlanProp, float, float), (HallTheme, int)>();
                foreach (var (item, theme, turn) in HallShow.Pieces(Map.Plan)) m_Halls[(item.Kind, item.X, item.Z)] = (theme, turn);
            }
            return m_Halls.TryGetValue((i.Kind, i.X, i.Z), out var h) ? h : (HallTheme.None, 0);
        }

        /// <summary>전시품으로 바꿔 그릴 물건이면 그 모습의 번호, 아니면 -1.</summary>
        int ExhibitOf(PlanItem i)
        {
            if (!Surfaces.Available || HallForms.Kinds(i.Kind) == 0) return -1;
            var (theme, turn) = HallPiece(i);
            return HallShow.Shows(theme) ? HallForms.Pick(i.Kind, theme, turn) : -1;
        }

        /// <summary>따로 숨는 키 큰 전시품의 그물을 뿌리에 단다.</summary>
        bool RaiseExhibit(Transform g, Fr f, PlanItem i)
        {
            int v = ExhibitOf(i);
            if (v < 0) return false;
            int key = -1 - ((int)i.Kind * 16 + v);
            if (!m_Furnished.TryGetValue(key, out var list))
            {
                MeshPen near = new MeshPen(), far = new MeshPen();
                new HallForms(near).Exhibit(i.Kind, v);
                new HallForms(new FarPen(far)).Exhibit(i.Kind, v);
                m_Furnished[key] = list = BakeParts(near.Parts, "전시품 " + i.Kind);
                m_FarFurnished[key] = BakeParts(far.Parts, "먼 전시품 " + i.Kind);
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

        /// <summary>낮은 전시품을 소품 그물에 담는다.</summary>
        bool PourExhibit(Fr f, PlanItem i)
        {
            int v = ExhibitOf(i);
            return v >= 0 && new HallForms(new KitPen { Kit = m_Kit, F = f }).Exhibit(i.Kind, v);
        }

        /// <summary>낮은 가구 위의 천과 이름판. 작은 살림의 칸에 함께 담는다.</summary>
        void TopHall(PlanItem i)
        {
            if (FurnitureLook.Tall(i.Kind)) return;
            var (theme, turn) = HallPiece(i);
            if (theme == HallTheme.None) return;
            m_Bits.At(new Vector3(i.X, 0f, i.Z));
            new HallForms(new KitPen { Kit = m_Bits, F = new Fr(new Vector3(i.X, 0f, i.Z), i.Yaw), Plain = true }).Topper(i.Kind, theme, turn);
        }

        /// <summary>키 큰 가구는 얹은 것까지 제 그물에 담아 함께 숨는다. 이미 쓰는 겉면에 담으므로 그리기가 늘지 않는다.</summary>
        static void TopTall(MeshPen pen, PlanItem i, HallTheme theme, int turn, bool far)
        {
            var stuff = pen.Parts.ContainsKey(Surf.Plaster) ? Stuff.Plaster : pen.Parts.ContainsKey(Surf.Wood) ? Stuff.Wood : Stuff.Metal;
            new HallForms(far ? (IFurniturePen)new FarPen(pen) : pen, stuff).Topper(i.Kind, theme, turn);
        }
    }
}
