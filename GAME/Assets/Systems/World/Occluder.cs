using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace Dollcov.Game
{
    /// <summary>카메라와 플레이어 사이를 가리면 그림자만 남기고 숨는 물체 (벽, 나무 등).</summary>
    public class Occluder : MonoBehaviour
    {
        Renderer[] m_Renderers;
        /// <summary>본디 그림자를 드리우지 않는 것.</summary>
        bool[] m_Bare;
        bool m_Hidden;

        /// <summary>지금 숨겨져 있는지 (이 물체에 붙은 탄흔도 함께 숨긴다).</summary>
        public bool Hidden => m_Hidden;

        public void SetHidden(bool hidden)
        {
            if (hidden == m_Hidden) return;
            m_Hidden = hidden;
            // 처음 숨길 때 찾는다 (붙인 뒤에 그물을 다는 물체도 있으므로)
            if (m_Renderers == null)
            {
                m_Renderers = GetComponentsInChildren<Renderer>();
                m_Bare = new bool[m_Renderers.Length];
                for (int i = 0; i < m_Bare.Length; i++) m_Bare[i] = m_Renderers[i].shadowCastingMode == ShadowCastingMode.Off;
            }
            for (int i = 0; i < m_Renderers.Length; i++)
            {
                var r = m_Renderers[i];
                if (r == null) continue;
                // 본디 그림자가 없던 것(차양 자락, 표식, 불빛)은 숨는 동안에도, 다시 나타난 뒤에도 그림자를 드리우지 않는다
                if (m_Bare[i]) r.forceRenderingOff = hidden;
                else r.shadowCastingMode = hidden ? ShadowCastingMode.ShadowsOnly : ShadowCastingMode.On;
            }
        }
    }
}
