using UnityEngine;

namespace Dollcov.Game
{
    /// <summary>
    /// 출격 지역의 적이 쉴 때 덧입히는 몸짓: 총을 무릎에 눕히거나 허리 옆에 늘어뜨리기, 이야기하며 한 손을 움직이기,
    /// 걸어갈 수 없는 의자 위로 몸만 옮기기. 세기가 모두 0 이면 아무것도 바꾸지 않는다.
    /// </summary>
    public partial class DollVisual
    {
        Vector3 m_RestShift;
        float m_TalkW, m_TalkSay;

        /// <summary>앉는 동안 모형만 옮긴 거리 (부모 기준). 길찾기 몸은 의자 앞에 그대로 서 있다. 쓰러지면 UpdateDeath 가 천천히 되돌린다.</summary>
        public void SetRestShift(Vector3 local)
        {
            if (m_Dead || local == m_RestShift) return;
            m_RestShift = local;
            Model.localPosition = local;
        }

        /// <summary>마주 서서 이야기하는 정도와, 지금 말하는 정도 (0~1).</summary>
        public void SetTalking(float weight, float saying)
        {
            m_TalkW = Mathf.Clamp01(weight);
            m_TalkSay = Mathf.Clamp01(saying);
        }

        /// <summary>두 손을 다른 데 쓰는 동안 총을 둘 자리. 앉기·만지기 자세를 잡은 뒤에 부른다.</summary>
        void PoseRestGun()
        {
            if (!m_Armed || m_Gun == null || m_HealW > 0f) return;
            float sit = Smooth01(m_SitW), work = Smooth01(m_WorkW);
            if (sit <= 0f && work <= 0f) return;
            var gun = m_Gun.transform;
            if (sit > 0f)
            {
                // 무릎 위에 가로로 눕힌다: 총구는 왼쪽, 손잡이는 배 쪽
                var along = new Vector3(-1f, 0f, 0.12f).normalized;
                float mid = (Muzzle.localPosition.z - (m_LongGun ? m_StockLen : 0f)) * 0.5f;
                var at = new Vector3(0f, m_Hips.localPosition.y + 0.075f, 0.2f) - along * mid;
                gun.position = Vector3.Lerp(gun.position, Model.TransformPoint(at), sit);
                gun.rotation = Quaternion.Slerp(gun.rotation, Model.rotation * Quaternion.LookRotation(along, Vector3.forward), sit);
                return;
            }
            HealGunRest(out var pos, out var rot);
            gun.localPosition = Vector3.Lerp(gun.localPosition, pos, work);
            gun.localRotation = Quaternion.Slerp(gun.localRotation, rot, work);
        }

        /// <summary>이야기: 말하는 쪽은 왼손을 들어 움직이고, 듣는 쪽은 고개를 끄덕인다. 총은 오른손에 든 채다.</summary>
        void PoseTalk()
        {
            if (m_TalkW <= 0f) return;
            if (m_RestPhase < 0f) m_RestPhase = Random.value * 20f;
            float t = Time.time + m_RestPhase;
            float nod = Mathf.Max(0f, Mathf.Sin(t * 0.9f)) * Mathf.Sin(t * 6f) * 5f * (1f - m_TalkSay);
            float sway = Mathf.Sin(t * 2.3f) * 4f * m_TalkSay;
            m_Head.localRotation = Quaternion.Euler((nod + Mathf.Sin(t * 3.7f) * 2.5f * m_TalkSay) * m_TalkW, sway * m_TalkW, sway * 0.6f * m_TalkW) * m_Head.localRotation;
            float w = Smooth01(m_TalkW * m_TalkSay);
            if (w <= 0f || m_ShowHands) return;
            float arm = m_Sk.UpperArm + m_Sk.Forearm;
            var at = m_ArmBaseL + new Vector3(0.05f + Mathf.Sin(t * 2.1f) * 0.12f, -0.5f + Mathf.Sin(t * 3.3f) * 0.1f, 0.6f + Mathf.Sin(t * 1.6f) * 0.06f) * arm;
            var turn = Quaternion.Euler(0f, 0f, Mathf.Sin(t * 2.6f) * 18f);
            BlendArm(m_ArmL, m_ElbowL, m_WristL, m_Spine.TransformPoint(at), m_Spine.rotation * turn * HandBasis(new Vector3(0.35f, 1f, -0.1f), new Vector3(0.2f, 0.25f, 1f)), new Vector3(-0.7f, -0.8f, -0.2f), w);
        }
    }
}
