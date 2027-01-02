using System.Collections.Generic;
using Dollcov.Core.Progress;
using UnityEngine;
using UnityEngine.Rendering;

namespace Dollcov.Game
{
    /// <summary>
    /// 카메라와 주인공 사이를 가리면 비켜 주는 물체 (벽, 나무, 지붕, 큰 건축물). 그림자는 늘 남는다.
    /// 구멍(<see cref="Hole"/>): 주인공 둘레만 점무늬로 비치고 나머지는 그대로 선다.
    /// 통째(<see cref="Whole"/>): 안에 들어선 건물의 지붕과 은신처의 벽은 점점이 걷혀 다 사라진다.
    /// 튀어나온 것(<see cref="Trim"/>): 지붕이 걷힐 때 바깥벽에 달린 현관 지붕과 차양만 함께 걷힌다.
    /// 질감 겉면이 아닌 것은 비칠 수 없어, 정말로 가릴 때만 그것만 숨긴다. 충돌체는 건드리지 않는다.
    /// </summary>
    public class Occluder : MonoBehaviour
    {
        sealed class Part
        {
            public Renderer R;
            /// <summary>본디 그림자를 드리우지 않는 것.</summary>
            public bool Bare;
            public ShadowCastingMode Cast;
            /// <summary>점무늬로 비칠 수 있는지.</summary>
            public bool Soft;
            public bool Veiled, Off, Marked;
        }

        List<Part> m_Parts;
        bool m_Whole, m_Hole, m_Block, m_Trim, m_Hard;
        float m_Fade, m_Jut;
        Vector4 m_Box;
        Ray m_Ray;
        float m_Len;

        /// <summary>통째로 걷혀 보이지 않는지.</summary>
        public bool Hidden => m_Fade >= 1f;
        /// <summary>너머가 보이는지 (구멍이 뚫렸거나 걷히는 중이거나 걷혔거나).</summary>
        public bool Clear => m_Fade > 0f || m_Hole;
        /// <summary>그 자리에 붙은 것(탄흔)도 숨겨야 하는지.</summary>
        public bool Hides(Vector3 p) => m_Fade > 0.5f || m_Hole && Veils.CutAt(p) > 0.4f;

        static Part PartOf(Renderer r) => new Part { R = r, Cast = r.shadowCastingMode, Bare = r.shadowCastingMode == ShadowCastingMode.Off, Soft = Veils.Can(r.sharedMaterial) };

        /// <summary>처음 쓸 때 찾는다 (붙인 뒤에 그물을 다는 물체도 있으므로).</summary>
        List<Part> Parts
        {
            get
            {
                if (m_Parts != null) return m_Parts;
                m_Parts = new List<Part>();
                foreach (var r in GetComponentsInChildren<Renderer>()) Keep(r);
                return m_Parts;
            }
        }

        void Keep(Renderer r)
        {
            foreach (var p in m_Parts) if (p.R == r) return;
            var part = PartOf(r);
            m_Parts.Add(part);
            m_Hard |= !part.Soft;
        }

        /// <summary>자식이 아닌 것(안벽의 꾸밈, 깨진 유리)도 늘 함께 비치고 함께 숨게 한다.</summary>
        public void Follow(Renderer r)
        {
            _ = Parts;
            m_Parts.RemoveAll(p => p.R == null);
            Keep(r);
            m_Seen = null;
            Show();
        }

        /// <summary>따르던 것을 놓아주고 본디 모습으로 되돌린다.</summary>
        public void Leave(Renderer r)
        {
            if (m_Parts == null) return;
            for (int i = m_Parts.Count - 1; i >= 0; i--)
                if (m_Parts[i].R == r) { if (r != null) Show(m_Parts[i], false, 0f, 0f, false); m_Parts.RemoveAt(i); }
        }

        /// <summary>통째로 걷을지.</summary>
        public void Whole(bool on) => m_Whole = on;

        /// <summary>주인공 둘레의 구멍에 들지. block: 카메라와 주인공을 잇는 줄에 정말로 걸렸는지.</summary>
        public void Hole(bool on, bool block, in Ray ray, float len) { m_Hole = on; m_Block = on && block; m_Ray = ray; m_Len = len; }

        /// <summary>건물의 네모(가운데 xz, 반너비 xz) 바깥으로 튀어나온 것만 걷을지.</summary>
        public void Trim(bool on, Vector4 box) { m_Trim = on; if (on) m_Box = box; }

        /// <summary>한 장면만큼 옮긴다. 다 제자리로 돌아와 더 볼 것이 없으면 거짓. snap 이면 기다리지 않는다.</summary>
        public bool Tick(float dt, bool snap)
        {
            m_Fade = snap ? (m_Whole ? 1f : 0f) : SeeThrough.Step(m_Fade, m_Whole, dt);
            m_Jut = snap ? (m_Trim ? 1f : 0f) : SeeThrough.Step(m_Jut, m_Trim, dt);
            Show();
            return m_Whole || m_Hole || m_Trim || m_Fade > 0f || m_Jut > 0f;
        }

        /// <summary>바로 본디 모습으로.</summary>
        public void Restore()
        {
            m_Whole = m_Hole = m_Block = m_Trim = false;
            Tick(0f, true);
        }

        void Show()
        {
            foreach (var p in Parts)
            {
                if (p.R == null) continue;
                bool off = !p.Soft && (m_Fade > 0.5f || m_Hard && m_Block && Covers(p.R));
                Show(p, m_Hole, m_Fade, m_Jut, off);
            }
        }

        bool Covers(Renderer r)
        {
            var b = r.bounds;
            b.Expand(1.5f);   // 구멍 안에 간판이나 불빛만 떠 있지 않게 넉넉히 본다
            return b.IntersectRay(m_Ray, out float d) && d < m_Len;
        }

        void Show(Part p, bool hole, float fade, float jut, bool off)
        {
            bool gone = off || fade >= 1f, veil = p.Soft && !gone && (hole || fade > 0f || jut > 0f);
            if (p.Veiled != veil) { p.Veiled = veil; Veils.Wear(p.R, veil); }
            bool mark = veil && (fade > 0f || jut > 0f);
            if (mark || p.Marked) { p.Marked = mark; Veils.Mark(p.R, mark ? fade : 0f, mark ? jut : 0f, m_Box); }
            if (p.Off == gone) return;
            p.Off = gone;
            // 본디 그림자가 없던 것(차양 자락, 표식, 불빛)은 숨는 동안에도, 다시 나타난 뒤에도 그림자를 드리우지 않는다
            if (p.Bare) p.R.forceRenderingOff = gone;
            else p.R.shadowCastingMode = gone ? ShadowCastingMode.ShadowsOnly : p.Cast;
        }

        // ── 충돌체보다 훨씬 큰 것 ─────────────────────────────

        /// <summary>뼈대만 막거나 팔을 뻗은 높은 건축물: 충돌체로는 가리는지 알 수 없어 보이는 크기로 잰다.</summary>
        public static readonly List<Occluder> Tall = new List<Occluder>();
        Bounds? m_Seen;
        List<Bounds> m_Boxes;

        /// <summary>boxes(이 물체 기준): 빈 마당까지 넓게 차지하는 것은 정말로 가리는 높은 덩이만 적는다. 없으면 보이는 크기 통째로 잰다.</summary>
        public void Tower(List<Bounds> boxes = null) { m_Boxes = boxes; if (!Tall.Contains(this)) Tall.Add(this); }

        /// <summary>카메라와 주인공을 잇는 줄을 정말로 가리는지.</summary>
        public bool Blocks(in Ray ray, float len)
        {
            if (m_Boxes == null) return Seen.IntersectRay(ray, out float far) && far < len;
            var own = new Ray(transform.InverseTransformPoint(ray.origin), transform.InverseTransformDirection(ray.direction));
            foreach (var b in m_Boxes) if (b.IntersectRay(own, out float d) && d < len) return true;
            return false;
        }

        void OnDestroy() => Tall.Remove(this);

        /// <summary>보이는 크기 (처음 물을 때 잰다).</summary>
        public Bounds Seen
        {
            get
            {
                if (m_Seen.HasValue) return m_Seen.Value;
                var b = new Bounds(transform.position, Vector3.zero);
                foreach (var p in Parts) if (p.R != null) b.Encapsulate(p.R.bounds);
                m_Seen = b;
                return b;
            }
        }
    }
}
