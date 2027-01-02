using System.Collections.Generic;
using Dollcov.Core.Progress;
using UnityEngine;

namespace Dollcov.Game
{
    /// <summary>
    /// 이정표가 되는 큰 건축물을 세운다. 모양은 <see cref="LandmarkForms"/> 에 있고 여기서는 그물에 담아 걸기만 한다.
    /// 종류·구역·갈래가 같으면 그물을 나눠 쓰고, 카메라에서 멀면 한 겉면으로 모은 간단한 그물로 바꿔 걸어 (<see cref="LookSwap"/>) 면과 그리는 물체를 함께 줄인다.
    /// 충돌체는 예전과 같은 자리·크기·겉면이며, 난수는 쓰지 않는다.
    /// </summary>
    public partial class RaidWorld
    {
        static readonly Surf[] s_LandSurfs = { Surf.Metal, Surf.Wood, Surf.Concrete, Surf.Plaster, Surf.Brick, Surf.Rock, Surf.RoofTile };
        readonly Dictionary<int, (List<(Surf surf, Mesh mesh)> near, List<(Surf surf, Mesh mesh)> far)> m_Landmarks = new Dictionary<int, (List<(Surf, Mesh)>, List<(Surf, Mesh)>)>();

        List<(Surf surf, Mesh mesh)> BakeLand(LandMesh m, string name)
        {
            var parts = new Dictionary<Surf, SurfMesh>();
            for (int s = 0; s < LandMesh.Surfs; s++)
            {
                if (m[(LandSurf)s] == null) continue;
                var sm = new SurfMesh();
                sm.Add(m[(LandSurf)s], Vector3.zero, Quaternion.identity);
                parts[s_LandSurfs[s]] = sm;
            }
            return BakeParts(parts, name);
        }

        /// <summary>그물을 겉면마다 하나씩 매단다. at·reach 는 먼 모습으로 바꿀 거리를 재는 자리와 반지름.</summary>
        void HangLand(int key, string name, System.Action<LandMesh, bool> draw, Transform to, Vector3 offset, Vector3 at, float reach)
        {
            if (!m_Landmarks.TryGetValue(key, out var made))
            {
                LandMesh near = new LandMesh(), far = new LandMesh();
                draw(near, false); draw(far, true);
                m_Landmarks[key] = made = (BakeLand(near, "건축물 " + name), BakeLand(far, "먼 건축물 " + name));
            }
            foreach (var (surf, mesh) in made.near)
            {
                var go = new GameObject(surf.ToString());
                go.transform.SetParent(to, false);
                go.transform.localPosition = offset;
                Skin(go, mesh, surf);
                SwapFar(go, surf, made.far, at, reach);
            }
        }

        /// <summary>건축물이면 뿌리 g 에 그물을 달고 참을 돌려준다. 도는 부분은 wheel 에 단다.</summary>
        bool Raise(Transform g, Transform wheel, Fr f, PlanProp kind, int v)
        {
            if (!LandmarkForms.Has(kind) || !Surfaces.Available) return false;
            var zone = LayoutAt(f.P);
            var (w, _, d) = PlanItem.SizeOf(kind);
            float reach = Mathf.Max(w, d) * 0.5f;
            int key = (((int)kind * 16 + (int)zone) * 4 + v) * 2;
            HangLand(key, kind.ToString(), (m, far) => LandmarkForms.Draw(kind, zone, v, m, far), g, Vector3.zero, f.P, reach);
            if (wheel == null) return true;
            HangLand(key + 1, kind + " 도는 부분", (m, far) => LandmarkForms.Draw(kind, zone, v, m, far, true), wheel, -wheel.localPosition, f.P, reach);
            if (kind != PlanProp.FerrisWheel) return true;
            // 객실 여덟: 테에 매달려 바퀴가 돌아도 늘 똑바로 선다
            var cabins = new Transform[8];
            for (int k = 0; k < cabins.Length; k++)
            {
                float a = (k * 45f + 22.5f) * Mathf.Deg2Rad;
                var t = cabins[k] = new GameObject("객실").transform;
                t.SetParent(wheel, false);
                t.localPosition = new Vector3(Mathf.Cos(a) * 6.2f, Mathf.Sin(a) * 6.2f, 0);
                int look = k % 4;
                HangLand(-1 - look - (int)zone * 4, "객실", (m, far) => LandmarkForms.Cabin(m, zone, look, far), t, Vector3.zero, f.P, reach);
            }
            wheel.GetComponent<Spinner>().Upright = cabins;
            return true;
        }

        /// <summary>갈래는 자리로 정한다 (<see cref="BuildMolded"/> 와 같은 식).</summary>
        static int LandForm(Vector3 p) => Mathf.Abs(Mathf.RoundToInt(p.x * 7f) * 31 + Mathf.RoundToInt(p.z * 7f) * 17) % 4;

        /// <summary>충돌체를 따로 세우는 건축물의 뿌리. 사람을 가리면 그 둘레만 비친다.</summary>
        Transform Landmark(Transform root, Fr f, PlanProp kind, string name)
        {
            var g = Group(root, f, name);
            Raise(g, null, f, kind, LandForm(f.P));
            if (kind == PlanProp.Crane || PlanItem.SizeOf(kind).h > 4f) g.GetComponent<Occluder>().Tower();
            return g;
        }

        /// <summary>막는 상자. 질감을 쓸 수 없으면 예전처럼 상자 자체가 보인다.</summary>
        void Bar(Transform g, Vector3 at, Vector3 size, Color tint, Surf surf, Quaternion? turn = null)
        {
            if (!Surfaces.Available) { Part(g, at, size, tint, surf, true, turn); return; }
            Block(g, at, size, tint, surf);
            if (turn.HasValue) g.GetChild(g.childCount - 1).localRotation = turn.Value;
        }

        void BuildKiln(Transform root, Fr f)
        {
            var g = Landmark(root, f, PlanProp.Kiln, "가마");
            var brick = new Color(0.62f, 0.36f, 0.27f);
            Bar(g, new Vector3(0, 1f, 0), new Vector3(3.2f, 2f, 3.2f), brick, Surf.Brick);
            Bar(g, new Vector3(0, 2.25f, 0), new Vector3(2.4f, 0.5f, 2.4f), brick * 0.85f, Surf.Brick);
        }

        void BuildChimney(Transform root, Fr f, float h)
        {
            var g = Landmark(root, f, PlanProp.Chimney, "굴뚝");
            var brick = new Color(0.58f, 0.34f, 0.27f);
            Bar(g, new Vector3(0, 0.8f, 0), new Vector3(2.6f, 1.6f, 2.6f), brick * 0.85f, Surf.Brick);
            Bar(g, new Vector3(0, h * 0.5f, 0), new Vector3(1.8f, h, 1.8f), brick, Surf.Brick);
        }

        /// <summary>망루: 밑동은 엄폐물이 되고, 네 기둥도 막는다.</summary>
        void BuildWatchTower(Transform root, Fr f)
        {
            var g = Landmark(root, f, PlanProp.WatchTower, "망루");
            var wood = new Color(0.44f, 0.33f, 0.23f);
            foreach (float x in new[] { -1.15f, 1.15f })
                foreach (float z in new[] { -1.15f, 1.15f }) Bar(g, new Vector3(x, 2.6f, z), new Vector3(0.2f, 5.2f, 0.2f), wood * 0.85f, Surf.Wood);
            Bar(g, new Vector3(0, 0.6f, 0), new Vector3(2.5f, 1.2f, 2.5f), wood, Surf.Wood);
        }

        /// <summary>부두 크레인: 다리 넷만 막는다. 팔은 바다(-z) 쪽으로 뻗는다.</summary>
        void BuildCrane(Transform root, Fr f)
        {
            var g = Landmark(root, f, PlanProp.Crane, "크레인");
            foreach (float x in new[] { -3.5f, 3.5f })
                foreach (float z in new[] { -2.5f, 2.5f })
                {
                    Bar(g, new Vector3(x, 6f, z), new Vector3(0.6f, 12f, 0.6f), new Color(0.8f, 0.6f, 0.17f), Surf.Metal);
                    Bar(g, new Vector3(x, 0.3f, z), new Vector3(0.8f, 0.6f, 0.8f), new Color(0.22f, 0.22f, 0.24f), Surf.Metal);
                }
        }

        void BuildSwing(Transform root, Fr f)
        {
            var g = Landmark(root, f, PlanProp.Swing, "그네");
            var red = new Color(0.68f, 0.27f, 0.22f);
            Bar(g, new Vector3(0, 2.25f, 0), new Vector3(3.4f, 0.1f, 0.1f), red, Surf.Metal);
            foreach (float x in new[] { -1.6f, 1.6f })
                foreach (float s in new[] { -1f, 1f }) Bar(g, new Vector3(x, 1.12f, s * 0.33f), new Vector3(0.09f, 2.3f, 0.09f), red, Surf.Metal, Quaternion.Euler(-s * 16f, 0, 0));
            foreach (float x in new[] { -0.75f, 0.75f }) Bar(g, new Vector3(x, 0.55f, 0), new Vector3(0.55f, 0.06f, 0.26f), s_Timber, Surf.Wood);
            // 걸어서 지나가지 못하게 통째로 막되, 총알은 뼈대에만 맞는다
            FootBlock(g, new Vector3(3.4f, 0.5f, 1.4f));
        }

        void BuildSlide(Transform root, Fr f)
        {
            var g = Landmark(root, f, PlanProp.Slide, "미끄럼틀");
            Bar(g, new Vector3(0, 1.35f, 1.3f), new Vector3(0.95f, 0.1f, 1f), new Color(0.3f, 0.48f, 0.6f), Surf.Metal);
            Bar(g, new Vector3(0, 0.76f, -0.55f), new Vector3(0.8f, 0.07f, 2.9f), new Color(0.8f, 0.64f, 0.26f), Surf.Metal, Quaternion.Euler(-24f, 0, 0));
            FootBlock(g, new Vector3(1f, 0.5f, 4f));
        }

        void BuildBusStop(Transform root, Fr f)
        {
            var g = Landmark(root, f, PlanProp.BusStop, "버스 정류장");
            var frame = new Color(0.27f, 0.36f, 0.36f);
            Bar(g, new Vector3(0, 2.42f, 0), new Vector3(3.6f, 0.12f, 1.4f), frame, Surf.Metal);
            Bar(g, new Vector3(0, 1.25f, 0.62f), new Vector3(3.5f, 1.8f, 0.06f), new Color(0.6f, 0.7f, 0.68f), Surf.Metal);
            foreach (float x in new[] { -1.72f, 1.72f })
                foreach (float z in new[] { -0.6f, 0.62f }) Bar(g, new Vector3(x, 1.2f, z), new Vector3(0.1f, 2.4f, 0.1f), frame, Surf.Metal);
            Bar(g, new Vector3(-0.3f, 0.47f, 0.3f), new Vector3(2.3f, 0.09f, 0.45f), s_Timber, Surf.Wood);
            FootBlock(g, new Vector3(3.6f, 0.5f, 1.4f));
        }

        void BuildStatue(Transform root, Fr f, PlanItem i)
        {
            Transform g;
            if (ExhibitOf(i) >= 0) RaiseExhibit(g = Group(root, f, "전시품"), f, i);
            else g = Landmark(root, f, PlanProp.Statue, "인형 추모상");
            var stone = new Color(0.62f, 0.64f, 0.61f);
            Bar(g, new Vector3(0, 0.2f, 0), new Vector3(2f, 0.4f, 2f), stone * 0.8f, Surf.Rock);
            Bar(g, new Vector3(0, 0.8f, 0), new Vector3(1.2f, 0.8f, 1.2f), stone * 0.9f, Surf.Rock);
            Bar(g, new Vector3(0, 1.6f, 0), new Vector3(0.8f, 0.8f, 0.6f), stone, Surf.Rock);
        }

        // ── 소품 그물에 합치는 것 ─────────────────────────────

        void Pour(LandMesh m, Vector3 at, Quaternion turn)
        {
            m_Kit.At(at);
            for (int s = 0; s < LandMesh.Surfs; s++)
                if (m[(LandSurf)s] != null) m_Kit.Into(s_LandSurfs[s], float.MaxValue)?.Add(m[(LandSurf)s], at, turn);
        }

        /// <summary>낮은 건축물(분수)을 소품 그물에 담는다. 충돌체는 부르는 쪽이 놓는다.</summary>
        void PourLandmark(PlanProp kind, Fr f)
        {
            if (!Surfaces.Available)
            {
                // 질감 셰이더가 없으면 소품 그물이 그물을 받지 못한다: 막는 자리만 남고 보이지 않는 일이 없게 통으로 그린다
                m_Kit.At(f.P);
                m_Kit.Cyl(f.W(0, 0.28f, 0), f.R, 0.56f, 1.5f, 1.45f, 16, m_Look.Concrete, Surf.Concrete);
                m_Kit.Cyl(f.W(0, 0.95f, 0), f.R, 0.8f, 0.3f, 0.5f, 10, m_Look.Concrete, Surf.Concrete);
                return;
            }
            var m = new LandMesh();
            LandmarkForms.Draw(kind, LayoutAt(f.P), LandForm(f.P), m);
            Pour(m, f.P, f.R);
        }

        /// <summary>돌다리 난간 한 줄. 막는 것은 양옆의 물이다.</summary>
        void PourParapet(Vector3 at, bool alongX, float len)
        {
            if (!Surfaces.Available)
            {
                m_Kit.At(at);
                m_Kit.Box(at + Vector3.up * 0.45f, alongX ? new Vector3(len, 0.9f, 0.5f) : new Vector3(0.5f, 0.9f, len), Quaternion.identity, new Color(0.52f, 0.51f, 0.47f), Surf.Rock);
                return;
            }
            var m = new LandMesh();
            LandmarkForms.Parapet(m, LayoutAt(at), len, LandForm(at));
            Pour(m, at, Quaternion.Euler(0, alongX ? 0f : 90f, 0));
        }

        /// <summary>닳아 빛나는 레일 윗면과, 토막을 잇는 덧판.</summary>
        void DressRail(System.Func<float, float, float, Vector3> at, Quaternion turn, float x, float from, float len)
        {
            m_Kit.Box(at(x, 0.193f, from + len * 0.5f), new Vector3(0.05f, 0.008f, len), turn, new Color(0.64f, 0.63f, 0.61f), Surf.Metal, 0.2f);
            m_Kit.Box(at(x, 0.135f, from), new Vector3(0.14f, 0.07f, 0.6f), turn, new Color(0.34f, 0.25f, 0.2f), Surf.Metal, 0.4f);
        }

        /// <summary>교회 지붕 한가운데에 종루를 얹는다. 지붕의 자식이라 안에 들어서면 지붕과 함께 숨는다.</summary>
        void RaiseBelfry(GameObject roof, PlanBuilding b, float w, float d)
        {
            if (b.Look != PlanLook.Chapel || !Surfaces.Available || !(b.Name.EndsWith("교회") || b.Name.EndsWith("성당") || b.Name.EndsWith("예배당"))) return;
            var zone = LayoutAt(roof.transform.position);
            float rise = 0.15f + Mathf.Min(w, d) * 0.16f;   // 용마루 높이 (MakeRoof 와 같은 식)
            HangLand(-1000 - (int)zone * 1000 - Mathf.RoundToInt(rise * 100f), "종루", (m, far) => LandmarkForms.Belfry(m, zone, rise, far), roof.transform, Vector3.zero, roof.transform.position, 2f);
        }
    }

    public sealed partial class SurfMesh
    {
        /// <summary>규칙 쪽에서 만든 점과 면을 그대로 담는다.</summary>
        public void Add(LandMesh.Part p, Vector3 at, Quaternion rot)
        {
            var turn = new Turn(rot);
            Room(p.V.Count, p.T.Count);
            int b = m_Vn;
            for (int i = 0; i < p.V.Count; i++)
            {
                var v = p.V[i]; var n = p.N[i]; var c = p.C[i];
                Vert(at + turn.Of(new Vector3(v.X, v.Y, v.Z)), turn.Of(new Vector3(n.X, n.Y, n.Z)), Lin(new Color(c.R, c.G, c.B), p.Tex[i]));
            }
            for (int i = 0; i < p.T.Count; i += 3) Face(b + p.T[i], b + p.T[i + 1], b + p.T[i + 2]);
        }
    }
}
