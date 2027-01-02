using System.Collections.Generic;
using UnityEngine;

namespace Dollcov.Game
{
    /// <summary>
    /// 은신처에서 쉬는 몸짓: 의자·소파·침대 가장자리에 걸터앉기와 시설을 두 손으로 만지기.
    /// 자리를 옮기는 일은 규칙(CompanionRoamer)이 하고, 여기서는 그 자리에서의 자세만 맞춘다.
    /// 여느 자세를 다 잡은 뒤에 덧입히므로 세기가 0 이면 아무것도 바꾸지 않는다.
    /// </summary>
    public partial class DollVisual
    {
        float m_SitW, m_SeatY, m_SeatInset, m_SitLook;
        float m_WorkW, m_WorkY, m_WorkReach;
        float m_RestPhase = -1f;

        struct SkirtPart
        {
            public Transform T;
            public Vector3 Pos, Scale;
            public Quaternion Rot;
        }
        List<SkirtPart> m_SkirtParts;

        /// <summary>앉은 정도(0~1), 앉는 면의 높이, 엉덩이가 가구 앞 가장자리에서 들어간 깊이, 고개를 돌린 각도(도).</summary>
        public void SetSitting(float weight, float seatHeight, float inset, float lookYaw)
        {
            m_SitW = Mathf.Clamp01(weight);
            m_SeatY = seatHeight;
            m_SeatInset = inset;
            m_SitLook = lookYaw;
        }

        /// <summary>두 손을 시설에 얹은 정도(0~1), 얹을 면의 높이, 몸 가운데에서 그 면까지의 거리. 낮은 시설은 몸을 낮춘다.</summary>
        public void SetWorking(float weight, float height, float reach)
        {
            m_WorkW = Mathf.Clamp01(weight);
            m_WorkY = height;
            m_WorkReach = reach;
            m_CrouchTarget = m_WorkW > 0.01f && height < 0.7f ? 0.55f : 0f;
        }

        void PoseRest()
        {
            if (m_SitW <= 0f && m_WorkW <= 0f && m_SkirtParts == null) return;
            if (m_RestPhase < 0f) m_RestPhase = Random.value * 20f;
            PoseSitting(Smooth01(m_SitW) * (1f - Smooth01(m_LieW)));
            if (m_WorkW > 0f) PoseWorking(Smooth01(m_WorkW));
        }

        // ── 앉기 ─────────────────────────────

        void PoseSitting(float w)
        {
            TuckSkirt(w);
            if (w <= 0f) return;
            float t = Time.time + m_RestPhase;
            float T = m_Sk.Thigh, C = m_Sk.Calf, foot = m_HipsY - T - C;

            // 아래몸: 엉덩이를 방석에 내리고, 발은 가장자리 바로 앞 바닥에 둔다. 인형 다리에는 높은 자리라 뒤꿈치가 뜬다
            float hip = Mathf.Min(m_Hips.localPosition.y, Mathf.Lerp(m_Hips.localPosition.y, m_SeatY + 0.09f * m_Sk.Height, w));
            m_Hips.localPosition = new Vector3(0, hip, 0);
            m_Hips.localRotation = Quaternion.Slerp(m_Hips.localRotation, Quaternion.identity, w);
            // 낮추는 것보다 발이 먼저 나가야 다리가 가구 앞면을 뚫지 않는다
            float ahead = (m_SeatInset + 0.13f) * Smooth01(w * 1.8f);
            float heel = Mathf.Clamp(m_SeatY - 0.4f, 0f, 0.12f) * 0.5f * w;
            float blend = Mathf.Clamp01(w * 5f);
            // 가끔 한쪽 발을 살짝 흔든다
            float swing = Mathf.Max(0f, Mathf.Sin(t * 0.31f)) * Mathf.Sin(t * 2.6f) * w;
            SitLeg(m_LegL, m_KneeL, m_AnkleL, hip - foot - heel - 0.012f * Mathf.Max(0f, swing), ahead + 0.035f * Mathf.Max(0f, swing), heel, -5f * w, blend);
            SitLeg(m_LegR, m_KneeR, m_AnkleR, hip - foot - heel, ahead - 0.02f, heel, 4f * w, blend);

            // 윗몸: 앉고 일어설 때 앞으로 숙였다가, 앉으면 거의 곧게. 보는 쪽으로 조금 돌린다
            float lean = 24f * Mathf.Sin(Mathf.PI * w) + (12f + Mathf.Sin(t * 1.3f) * 0.8f) * w;
            float twist = m_SitLook * 0.28f * w;
            m_Lean += lean;
            m_Twist = Mathf.Lerp(m_Twist, 0f, w) + twist;
            m_Spine.localPosition = new Vector3(0, hip + m_SpineY - m_HipsY, 0);
            m_Spine.localRotation = Quaternion.Euler(m_Lean, m_Twist, 0f);
            // 고개는 UpdateLife 가 윗몸이 비틀린 만큼 되돌려 두므로, 보는 각도를 그대로 더한다
            m_Head.localRotation = Quaternion.Euler(0f, m_SitLook * 0.85f * w, 0f) * m_Head.localRotation;

            // 두 손은 무릎 위에 포갠다
            var lap = new Vector3(0f, hip + 0.1f, 0.15f);
            var handL = lap + new Vector3(-0.065f, 0f, 0.01f);
            var handR = lap + new Vector3(0.06f, 0.018f, 0f);
            BlendArm(m_ArmL, m_ElbowL, m_WristL, Model.TransformPoint(handL), Model.rotation * HandBasis(Vector3.down, new Vector3(0.55f, -0.35f, 0.75f)), new Vector3(-0.8f, -0.3f, -0.5f), w);
            BlendArm(m_ArmR, m_ElbowR, m_WristR, Model.TransformPoint(handR), Model.rotation * HandBasis(Vector3.up, new Vector3(-0.55f, -0.35f, 0.75f)), new Vector3(0.8f, -0.3f, -0.5f), w);
        }

        /// <summary>엉덩이 관절에서 down 아래, ahead 앞에 발목이 오도록 무릎을 앞위로 굽힌다.</summary>
        void SitLeg(Transform leg, Transform knee, Transform ankle, float down, float ahead, float heel, float spread, float blend)
        {
            float T = m_Sk.Thigh, C = m_Sk.Calf;
            float d = Mathf.Clamp(Mathf.Sqrt(down * down + ahead * ahead), Mathf.Abs(T - C) + 0.01f, (T + C) * 0.999f);
            float toFoot = -Mathf.Atan2(ahead, down) * Mathf.Rad2Deg;
            float a = Mathf.Acos(Mathf.Clamp((T * T + d * d - C * C) / (2f * T * d), -1f, 1f)) * Mathf.Rad2Deg;
            float bend = 180f - Mathf.Acos(Mathf.Clamp((T * T + C * C - d * d) / (2f * T * C), -1f, 1f)) * Mathf.Rad2Deg;
            float h = toFoot - a;
            leg.localRotation = Quaternion.Slerp(leg.localRotation, Quaternion.Euler(h, spread, 0), blend);
            knee.localRotation = Quaternion.Slerp(knee.localRotation, Quaternion.Euler(bend, 0, 0), blend);
            ankle.localRotation = Quaternion.Slerp(ankle.localRotation, Quaternion.Euler(Mathf.Clamp(-(h + bend) + heel * 420f, -80f, 50f), 0, 0), blend);
        }

        /// <summary>앉으면 통짜 치마를 넓적다리 위로 눕히고 앞뒤로 눌러, 뒷자락이 방석에 박히거나 앞자락이 들리지 않게 한다.</summary>
        void TuckSkirt(float w)
        {
            if (m_SkirtParts == null)
            {
                if (w <= 0f) return;
                m_SkirtParts = new List<SkirtPart>();
                foreach (Transform c in m_Hips)
                    if (IsSkirt(c)) m_SkirtParts.Add(new SkirtPart { T = c, Pos = c.localPosition, Rot = c.localRotation, Scale = c.localScale });
            }
            if (m_SkirtParts.Count == 0) return;
            // 허리선을 축으로 함께 돌려 단이 치마 끝에 그대로 붙어 있게 한다
            var waist = m_SkirtParts[0].Pos;
            foreach (var p in m_SkirtParts) if (p.Pos.y > waist.y) waist = p.Pos;
            var tilt = Quaternion.Euler(-48f * w, 0, 0);
            var press = new Vector3(1f, 1f, Mathf.Lerp(1f, 0.6f, w));
            foreach (var p in m_SkirtParts)
            {
                if (p.T == null) continue;
                p.T.localPosition = waist + tilt * (p.Pos - waist);
                p.T.localRotation = tilt * p.Rot;
                p.T.localScale = Vector3.Scale(p.Scale, press);
            }
        }

        // ── 시설 만지기 ─────────────────────────────

        void PoseWorking(float w)
        {
            float t = Time.time + m_RestPhase;
            float arm = (m_Sk.UpperArm + m_Sk.Forearm) * 0.96f;
            // 높은 시설은 앞면을 가슴 높이에서 짚고, 낮은 시설은 윗면에 손을 얹는다
            bool face = m_WorkY > 1.2f * m_Sk.Height;
            float y = face ? m_Spine.localPosition.y + 0.26f * m_Sk.Height : Mathf.Max(m_WorkY, 0.45f) + 0.045f;
            float z = m_WorkReach + (face ? -0.03f : 0.05f);

            // 손이 닿을 만큼만 윗몸을 숙인다
            var shoulder = (m_ArmBaseL + m_ArmBaseR) * 0.5f;
            float lean = m_Lean, most = m_Lean + 34f;
            for (; lean < most; lean += 2f)
            {
                var s = m_Spine.localPosition + Quaternion.Euler(lean, 0, 0) * shoulder;
                if ((new Vector2(s.y - y, s.z - z)).magnitude < arm) break;
            }
            m_Lean = Mathf.Lerp(m_Lean, lean, w);
            m_Twist = Mathf.Lerp(m_Twist, Mathf.Sin(t * 0.7f) * 3f, w);
            m_Spine.localRotation = Quaternion.Euler(m_Lean, m_Twist, 0f);
            m_Head.localRotation = Quaternion.Euler(18f * w, Mathf.Sin(t * 0.55f) * 8f * w, 0f) * m_Head.localRotation;

            // 한 손은 짚고 다른 손은 작게 돌리거나 톡톡 건드린다. 몇 초마다 손을 바꾼다
            float turn = Smooth01(Mathf.Sin(t * 0.9f) * 1.5f + 0.5f);
            WorkHand(m_ArmR, m_ElbowR, m_WristR, 1f, y, z, t * 5.2f, turn, face, w);
            WorkHand(m_ArmL, m_ElbowL, m_WristL, -1f, y, z, t * 4.6f + 1f, 1f - turn, face, w);
            SetCurl(0.3f, 0.3f);
        }

        void WorkHand(Transform shoulder, Transform elbow, Transform wrist, float side, float y, float z, float phase, float busy, bool face, float w)
        {
            float a = Mathf.Sin(phase) * busy, b = Mathf.Cos(phase) * busy;
            // 면에 나란한 작은 원과, 면에서 떼었다 붙이는 움직임
            var at = new Vector3(side * 0.13f + a * 0.045f, y, z);
            float lift = Mathf.Max(0f, Mathf.Sin(phase * 0.5f)) * busy * 0.03f;
            at += face ? new Vector3(0f, b * 0.05f, -lift) : new Vector3(0f, lift, b * 0.035f);
            // 손등은 몸 쪽(앞면) 또는 위(윗면). HandBasis 의 x 는 오른손이면 손등, 왼손이면 손바닥 쪽
            var back = face ? new Vector3(0f, 0.2f, -1f) : new Vector3(0f, 1f, -0.15f);
            var fingers = face ? new Vector3(-side * 0.2f, 1f, 0.1f) : new Vector3(-side * 0.3f, -0.15f, 1f);
            BlendArm(shoulder, elbow, wrist, Model.TransformPoint(at), Model.rotation * HandBasis(back * side, fingers), new Vector3(side * 0.85f, -0.6f, -0.2f), w);
        }
    }
}
