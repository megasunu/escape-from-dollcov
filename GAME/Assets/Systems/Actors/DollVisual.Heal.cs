using UnityEngine;

namespace Dollcov.Game
{
    /// <summary>
    /// 응급 처치 동작: 총을 오른 허리 옆에 총구를 아래로 늘어뜨리고, 왼 아래팔을 가슴 앞에 가로로 뻗은 뒤
    /// 오른손에 쥔 붕대 뭉치로 그 둘레를 감는다. 멀리서도 보이게 붕대는 실제보다 조금 크게 만든다.
    /// 붕대는 치료하는 동안에만 보인다 (끊기거나 끝나거나 쓰러지면 SetHealing·SetDead 가 곧바로 감춘다).
    /// </summary>
    public partial class DollVisual
    {
        bool m_Healing;
        /// <summary>치료 자세로 옮겨 간 정도. 앞 절반은 총을 내리고, 뒤 절반은 두 손을 가슴 앞으로 옮긴다 (끝나면 거꾸로).</summary>
        float m_HealW;
        /// <summary>붕대를 감은 시간 (감긴 폭이 이만큼 넓어진다).</summary>
        float m_WrapTime;
        GameObject m_WrapRoll, m_WrapBand, m_WrapStrip;

        const float WrapRollDia = 0.09f;
        /// <summary>감은 붕대의 지름. 두꺼운 소매 위에서는 그만큼 굵다.</summary>
        float WrapBandDia => 0.09f + m_SleeveCloth * 2f;

        float HealGunW => Smooth01(m_HealW * 2f);
        float HealHandW => Smooth01(m_HealW * 2f - 1f);

        /// <summary>응급 처치 동작: 총을 내리고 두 손으로 왼팔에 붕대를 감는다.</summary>
        public void SetHealing(bool on)
        {
            m_Healing = on && !m_Dead;
            if (!m_Healing) HideBandage();
        }

        /// <summary>치료 자세를 곧바로 끝낸다 (쓰러지거나 바로 쏠 때).</summary>
        void EndHealPose()
        {
            m_Healing = false;
            m_HealW = 0f;
            HideBandage();
        }

        void HideBandage()
        {
            m_WrapTime = 0f;
            if (m_WrapRoll == null || !m_WrapRoll.activeSelf) return;
            m_WrapRoll.SetActive(false);
            m_WrapBand.SetActive(false);
            m_WrapStrip.SetActive(false);
        }

        void ShowBandage()
        {
            if (m_WrapRoll == null)
            {
                var cloth = new Color(0.97f, 0.96f, 0.92f);
                m_WrapRoll = Prim.Make(PrimitiveType.Cylinder, m_Spine, Vector3.zero, new Vector3(WrapRollDia, 0.03f, WrapRollDia), cloth, false, "붕대 뭉치");
                // 뭉치 가운데 심 (양옆으로 살짝 나온다)
                Prim.Make(PrimitiveType.Cylinder, m_WrapRoll.transform, Vector3.zero, new Vector3(0.35f, 1.06f, 0.35f), new Color(0.72f, 0.6f, 0.45f), false, "붕대 심");
                m_WrapBand = Prim.Make(PrimitiveType.Cylinder, m_ElbowL, new Vector3(0, -m_Sk.Forearm * 0.6f, 0), new Vector3(WrapBandDia, 0.02f, WrapBandDia), cloth, false, "감은 붕대");
                m_WrapStrip = Prim.Box(m_Spine, Vector3.zero, new Vector3(0.05f, 0.005f, 0.06f), cloth, false, "풀린 붕대");
                ToonPass(m_WrapRoll.transform);
                ToonPass(m_WrapBand.transform);
                ToonPass(m_WrapStrip.transform);
            }
            if (m_WrapRoll.activeSelf) return;
            m_WrapRoll.SetActive(true);
            m_WrapBand.SetActive(true);
            m_WrapStrip.SetActive(true);
        }

        /// <summary>내려 둔 총의 자리 (윗몸 기준): 오른 허리 옆, 총구는 앞아래. 긴 총도 땅에 박히지 않을 만큼만 숙인다.</summary>
        void HealGunRest(out Vector3 pos, out Quaternion rot)
        {
            var hip = new Vector3(m_Sk.ShoulderX + 0.07f, m_Spine.localPosition.y + 0.05f, 0f);
            float down = Mathf.Clamp((hip.y - 0.08f) / Mathf.Max(0.1f, Muzzle.localPosition.z), 0.2f, 0.97f);
            var toSpine = Quaternion.Inverse(m_Spine.localRotation);
            pos = toSpine * (hip - m_Spine.localPosition);
            rot = toSpine * Quaternion.Euler(Mathf.Asin(down) * Mathf.Rad2Deg, 0f, 0f);
        }

        /// <summary>총을 든 팔이나 빈 팔을 맞춘 뒤에 불러, 두 손을 붕대 감는 자세로 옮긴다.</summary>
        void PoseHeal(float dt)
        {
            float w = HealHandW;
            if (w <= 0f) return;
            float k = m_Spine.lossyScale.y;
            float armLen = m_Sk.UpperArm + m_Sk.Forearm;

            // 왼 아래팔: 가슴 앞에서 오른쪽으로 가로 뻗는다
            var wristL = m_ArmBaseL + new Vector3(0.65f, -0.45f, 0.5f) * armLen;
            var fingersL = m_Spine.TransformDirection(new Vector3(0.87f, -0.16f, 0.47f));
            var qL = HandBasis(m_Spine.TransformDirection(new Vector3(0f, -0.2f, -1f)), fingersL);
            BlendArm(m_ArmL, m_ElbowL, m_WristL, m_Spine.TransformPoint(wristL), qL, new Vector3(-0.8f, -0.6f, -0.1f), w);

            // 오른손: 왼 아래팔을 축으로 돌며 감는다. 가슴 쪽으로 지날 때는 조금 바짝 붙는다
            Vector3 elbow = m_Spine.InverseTransformPoint(m_ElbowL.position), wrist = m_Spine.InverseTransformPoint(m_WristL.position);
            var axis = (wrist - elbow).normalized;
            var center = Vector3.Lerp(elbow, wrist, 0.6f);
            var up = (Vector3.up - axis * axis.y).normalized;
            var front = Vector3.Cross(axis, up);
            if (front.z < 0f) front = -front;
            float turn = Time.time * 6.5f, fwd = Mathf.Sin(turn);
            var radial = up * Mathf.Cos(turn) + front * (fwd * (fwd > 0f ? 1f : 0.75f));
            var roll = center + radial * ((WrapBandDia + WrapRollDia) * 0.5f + 0.025f);
            // 손등은 바깥쪽, 손가락은 앞 왼쪽으로 뭉치를 감싼다
            var qLocal = HandBasis(radial + new Vector3(0.2f, 0.3f, 0.6f), new Vector3(0f, -0.1f, 0.6f) - axis * 0.7f);
            var inHand = new Vector3(-0.035f, -0.045f, 0f);
            BlendArm(m_ArmR, m_ElbowR, m_WristR, m_Spine.TransformPoint(roll - qLocal * inHand), m_Spine.rotation * qLocal, new Vector3(0.85f, -0.5f, -0.1f), w);

            // 붕대: 두 손이 거의 자리를 잡은 뒤에만
            if (!m_Healing || w < 0.4f) { HideBandage(); return; }
            ShowBandage();
            m_WrapTime += dt;
            var worldAxis = m_Spine.TransformDirection(axis);
            var rt = m_WrapRoll.transform;
            rt.position = m_WristR.TransformPoint(inHand);
            rt.rotation = Quaternion.FromToRotation(Vector3.up, worldAxis);
            m_WrapBand.transform.localScale = new Vector3(WrapBandDia, Mathf.Lerp(0.02f, 0.05f, m_WrapTime / 3f), WrapBandDia);
            // 풀린 끈: 감은 자리에서 뭉치까지 곧게 이어진다
            Vector3 from = m_Spine.TransformPoint(center + radial * (WrapBandDia * 0.45f)), to = rt.position;
            var dir = to - from;
            float len = dir.magnitude;
            m_WrapStrip.SetActive(len > 1e-3f);
            if (len <= 1e-3f) return;
            var st = m_WrapStrip.transform;
            st.position = (from + to) * 0.5f;
            st.rotation = Quaternion.LookRotation(dir, Vector3.Cross(dir, worldAxis));
            st.localScale = new Vector3(0.05f, 0.005f, len / k);
        }

        /// <summary>지금 팔 자세에서 want 자세로 w 만큼 옮긴다 (손목 자리와 방향은 세계 기준, 팔꿈치 쪽은 윗몸 기준).</summary>
        void BlendArm(Transform shoulder, Transform elbow, Transform wrist, Vector3 want, Quaternion wantRot, Vector3 pole, float w)
        {
            var nowRot = wrist.rotation;
            var target = Vector3.Lerp(wrist.position, want, w);
            var nowPole = elbow.position - (shoulder.position + wrist.position) * 0.5f;
            SolveArm(shoulder, elbow, wrist, target, Vector3.Lerp(nowPole.normalized, m_Spine.TransformDirection(pole), w));
            wrist.rotation = LimitBend(elbow, Quaternion.Slerp(nowRot, wantRot, w));
        }
    }
}
