using Dollcov.Core.Gear;
using Dollcov.Core.Items;
using UnityEngine;

namespace Dollcov.Game
{
    /// <summary>
    /// 손에 든 근접 무기의 모양 (칼·둔기·대검·주먹). 가위 인형의 가위처럼 오른 손목에 달고 날은 손목 아래(-y)로 뻗는다.
    /// 총을 든 채 근접 무기 칸(3번)의 보조무기 근접 무기로 바로 휘두를 때는 잠깐 총을 감추고 근접 무기를 보여 준다(FlashMelee).
    /// </summary>
    public partial class DollVisual
    {
        GameObject m_MeleeHeld;
        ItemDefinition m_MeleeShown;
        /// <summary>손에 든 근접 무기 (잠깐 꺼내 휘두른 뒤 되돌아갈 모습).</summary>
        ItemDefinition m_MeleeInHand;
        float m_FlashUntil;

        /// <summary>근접 무기를 손에 든 모습 (null 이면 내려놓음).</summary>
        public void SetMelee(ItemDefinition def)
        {
            if (m_Dead) return;
            m_MeleeInHand = def?.Melee != null ? def : null;
            if (m_FlashUntil > 0f) return; // 잠깐 꺼낸 동안에는 끝난 뒤 맞춘다
            ShowMelee(m_MeleeInHand);
        }

        /// <summary>근접 무기를 잠깐 꺼내 휘두르는 모습 (총은 그동안 감춘다).</summary>
        public void FlashMelee(ItemDefinition def, float seconds)
        {
            if (m_Dead || def?.Melee == null) return;
            ShowMelee(def);
            if (m_Gun != null) m_Gun.SetActive(false);
            m_FlashUntil = Time.time + Mathf.Max(0.1f, seconds);
            Swing();
        }

        void TickMeleeFlash()
        {
            if (m_FlashUntil <= 0f || Time.time < m_FlashUntil) return;
            m_FlashUntil = 0f;
            ShowMelee(m_MeleeInHand);
            if (m_Gun != null) m_Gun.SetActive(m_Armed);
        }

        bool HoldingMelee => m_MeleeHeld != null && m_MeleeHeld.activeSelf;

        void ShowMelee(ItemDefinition def)
        {
            if (def == null)
            {
                if (m_MeleeHeld != null) m_MeleeHeld.SetActive(false);
                return;
            }
            if (def != m_MeleeShown || m_MeleeHeld == null)
            {
                if (m_MeleeHeld != null) Destroy(m_MeleeHeld);
                m_MeleeHeld = BuildMelee(def);
                m_MeleeShown = def;
            }
            m_MeleeHeld.SetActive(true);
        }

        /// <summary>성격과 길이로 근접 무기 모양을 만든다 (모드로 더한 근접 무기도 비슷한 모양이 된다). 모양은 규칙의 HandShape.</summary>
        GameObject BuildMelee(ItemDefinition def)
        {
            var go = GearView.Put(m_WristR, "근접 무기", GearView.Shared("근접 " + def.Id, () => HandShape.Melee(def)), true);
            go.transform.localPosition = new Vector3(0, -0.04f, 0.05f);
            return go;
        }
    }
}
