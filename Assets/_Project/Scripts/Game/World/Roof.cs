using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace Dollcov.Game
{
    /// <summary>건물 지붕. 플레이어가 건물 안에 있거나 시야를 가리면 숨는다.</summary>
    public class Roof : MonoBehaviour
    {
        public static readonly List<Roof> All = new List<Roof>();
        public Bounds Area;
        Occluder m_Occ;

        void OnEnable() { All.Add(this); m_Occ = GetComponent<Occluder>(); }
        void OnDisable() => All.Remove(this);

        public bool Contains(Vector3 p)
        {
            return p.x > Area.min.x && p.x < Area.max.x && p.z > Area.min.z && p.z < Area.max.z;
        }

        public void SetHidden(bool hidden)
        {
            if (m_Occ == null) m_Occ = GetComponent<Occluder>();
            m_Occ.SetHidden(hidden);
        }
    }
}
