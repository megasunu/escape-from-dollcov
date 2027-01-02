using System.Collections.Generic;
using Dollcov.Core.Progress;
using UnityEngine;

namespace Dollcov.Game
{
    /// <summary>
    /// 건물 지붕. 주인공이 안에 들어서면 처마와 지붕 위의 것, 바깥벽에 달린 현관 지붕과 차양까지 함께 걷히고 함께 돌아온다.
    /// 밖에서 가리기만 할 때는 주인공 둘레만 비친다.
    /// </summary>
    public class Roof : MonoBehaviour
    {
        public static readonly List<Roof> All = new List<Roof>();
        public Bounds Area;
        /// <summary>벽 없이 기둥만 선 지붕(주유소, 정자, 천막): 밑에 들어서도 통째로 걷지 않고 주인공 둘레만 비친다.</summary>
        public bool Open;
        Occluder m_Occ;
        List<Occluder> m_Juts;

        void OnEnable() { All.Add(this); m_Occ = GetComponent<Occluder>(); }
        void OnDisable() => All.Remove(this);

        public bool Contains(Vector3 p)
        {
            return p.x > Area.min.x && p.x < Area.max.x && p.z > Area.min.z && p.z < Area.max.z;
        }

        /// <summary>천장 높이 (<see cref="Area"/> 는 벽 높이보다 반 미터 높다).</summary>
        public float Ceiling => Area.max.y - 0.5f;

        public Occluder Occ => m_Occ != null ? m_Occ : m_Occ = GetComponent<Occluder>();

        public Vector4 Box => new Vector4(Area.center.x, Area.center.z, Area.extents.x, Area.extents.z);

        /// <summary>바깥벽과 문 위 가운데 현관 지붕이나 차양이 달린 것.</summary>
        public List<Occluder> Juts
        {
            get
            {
                if (m_Juts != null) return m_Juts;
                m_Juts = new List<Occluder>();
                if (Open || transform.parent == null) return m_Juts;
                const float Far = 0.55f;   // 창턱과 배수관은 이만큼 나오지 않는다
                foreach (Transform t in transform.parent)
                {
                    if (t == transform || !t.TryGetComponent(out Occluder o) || !t.TryGetComponent(out Renderer r)) continue;
                    var b = r.bounds;
                    if (b.max.y < SeeThrough.JutUp || !Area.Intersects(b)) continue;
                    if (b.min.x < Area.min.x - Far || b.max.x > Area.max.x + Far || b.min.z < Area.min.z - Far || b.max.z > Area.max.z + Far) m_Juts.Add(o);
                }
                return m_Juts;
            }
        }
    }
}
