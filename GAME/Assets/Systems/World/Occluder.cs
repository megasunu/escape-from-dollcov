using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace Dollcov.Game
{
    /// <summary>카메라와 플레이어 사이를 가리면 그림자만 남기고 숨는 물체 (벽, 나무 등).</summary>
    public class Occluder : MonoBehaviour
    {
        Renderer[] m_Renderers;
        bool m_Hidden;

        void Awake() => m_Renderers = GetComponentsInChildren<Renderer>();

        public void SetHidden(bool hidden)
        {
            if (hidden == m_Hidden) return;
            m_Hidden = hidden;
            if (m_Renderers == null) m_Renderers = GetComponentsInChildren<Renderer>();
            foreach (var r in m_Renderers)
                if (r != null) r.shadowCastingMode = hidden ? ShadowCastingMode.ShadowsOnly : ShadowCastingMode.On;
        }
    }
}
