using System.Collections.Generic;
using Dollcov.Core.Health;
using UnityEngine;

namespace Dollcov.Game
{
    /// <summary>
    /// 인형의 자세와 동작.
    /// 몸을 아래몸(골반·치마·다리)과 윗몸(허리 위: 몸통·팔·머리·장비·총)으로 나눈다.
    /// 아래몸은 걷는 쪽으로 돌고, 윗몸은 겨눈 쪽을 본다 (옆걸음·뒷걸음).
    /// 다리는 보폭과 걸음 빠르기를 이동 속도에 맞춰 발이 덜 미끄러지게 하고, 디딘 발이 바닥에 닿도록 골반 높이를 맞춘다.
    /// 총을 들면 총을 먼저 놓고 두 팔을 손잡이·앞손잡이에 맞춰 푼다 (위팔·아래팔 두 마디, 팔꿈치 방향 힌트).
    /// </summary>
    public partial class DollVisual
    {
        struct FingerJoint
        {
            public Transform T;
            public Quaternion Base;
            public int Side, Seg;
            /// <summary>손바닥 쪽으로 굽는 회전 방향 (+1/-1).</summary>
            public float Dir;
        }

        Transform m_Hips, m_Spine, m_AnkleL, m_AnkleR;
        float m_HipsY, m_SpineY;
        Vector3 m_ArmBaseL, m_ArmBaseR;
        /// <summary>이동 방향 (모델 기준, 수평 단위 벡터).</summary>
        Vector3 m_MoveDir = Vector3.forward;
        bool m_AimTarget;
        float m_ReadyUntil;
        float m_AimW, m_RunW, m_LegYaw, m_PhaseDir = 1f, m_Stride;
        float m_Lean, m_Twist;
        bool m_LongGun;
        /// <summary>총 기준: 오른손바닥 가운데 자리, 왼손바닥 가운데 자리, 개머리 길이.</summary>
        Vector3 m_GripR, m_GripL;
        float m_StockLen;
        float m_HandScale = 1f;
        readonly List<FingerJoint> m_Fingers = new List<FingerJoint>();
        float m_CurlL = -1f, m_CurlR = -1f;

        /// <summary>손목에서 손바닥 가운데까지 (손 기준 -y).</summary>
        const float PalmDrop = 0.032f;

        static readonly HashSet<string> s_LowerParts = new HashSet<string> { "골반", "엉덩이", "치마", "치맛단", "바지 골반", "웃옷 자락", "작은 가방", "작은 가방 덮개", "권총집", "칼집" };
        static readonly HashSet<string> s_FootParts = new HashSet<string> { "구두", "복사뼈", "발뒤꿈치", "발가락", "발등", "인형 발", "신발", "신발 밑창" };

        /// <summary>만든 조각을 아래몸·윗몸 관절로 옮기고 발목 관절을 만든다 (모양은 그대로).</summary>
        void BuildRig(Skeleton sk)
        {
            m_HipsY = sk.HipY;
            m_SpineY = sk.T(0.88f);
            m_Hips = Pivot("아래몸", Model, new Vector3(0, m_HipsY, 0));
            m_Spine = Pivot("윗몸", Model, new Vector3(0, m_SpineY, 0));
            var kids = new List<Transform>();
            foreach (Transform c in Model)
                if (c != m_Hips && c != m_Spine) kids.Add(c);
            foreach (var c in kids)
            {
                bool lower = c == m_LegL || c == m_LegR || s_LowerParts.Contains(c.name) || c.name.EndsWith("허리띠"); // 허리띠에 단 것들
                var hb = c.GetComponent<Hitbox>();
                if (hb != null) lower = hb.Part == BodyPartType.Stomach;
                Rehang(c, lower ? m_Hips : m_Spine);
            }
            m_AnkleL = MakeAnkle(m_KneeL, sk);
            m_AnkleR = MakeAnkle(m_KneeR, sk);
            m_ArmBaseL = m_ArmL.localPosition;
            m_ArmBaseR = m_ArmR.localPosition;
            m_HeadBase = m_Head.localPosition;
        }

        static Transform MakeAnkle(Transform knee, Skeleton sk)
        {
            var a = Pivot("발목", knee, new Vector3(0, -sk.Calf, 0));
            var kids = new List<Transform>();
            foreach (Transform c in knee)
                if (s_FootParts.Contains(c.name)) kids.Add(c);
            foreach (var c in kids) Rehang(c, a);
            return a;
        }

        /// <summary>
        /// 같은 어미에 달린, 돌아가지 않은 관절 밑으로 옮긴다 (자리는 그대로). 세계 좌표를 거치지 않으므로 지도 어디에 서 있어도
        /// 값이 똑같다 (같은 차림의 인형이 합친 그물을 나눠 쓰려면 꼭 같아야 한다. DollVisual.Merge.cs).
        /// </summary>
        static void Rehang(Transform c, Transform joint)
        {
            c.SetParent(joint, false);
            c.localPosition -= joint.localPosition;
        }

        /// <summary>한 프레임의 자세. dt 가 0 이면 지금 상태 그대로 다시 맞춘다.</summary>
        void Pose(float dt)
        {
            if (m_Spine == null || m_Dead) return;
            float v = m_Speed;
            float amount = Mathf.Clamp01(v / 0.6f);
            m_Crouch = Mathf.MoveTowards(m_Crouch, m_CrouchTarget, dt * 6f);
            m_RunW = Mathf.MoveTowards(m_RunW, Mathf.Clamp01((v - 4.2f) / 1.2f), dt * 4f);
            bool ready = m_Armed && !m_Healing && (m_AimTarget || Time.time < m_ReadyUntil);
            m_HealW = Mathf.MoveTowards(m_HealW, m_Healing ? 1f : 0f, dt * 3f); // 총을 내리고 두 손을 옮기기까지 0.3초쯤
            m_AimW = Mathf.MoveTowards(m_AimW, ready ? 1f : 0f, dt * (ready ? 9f : 6f)); // 쏘면 조금 더 빨리 든다
            // 긴 총을 들면 오른 어깨를 뒤로 뺀다. 서 있을 땐 발도 같은 쪽으로 돌려 허리가 덜 비틀리게
            // 겨눌 때는 더 돌려(옆으로 선 자세) 왼 어깨가 앞으로 나와 앞손잡이에 손이 닿고 오른팔은 덜 접힌다.
            // 완성형 외형은 가슴 앞면이 두꺼워 총이 더 앞에 놓이므로 조금 더 돌려야 왼손이 닿는다
            float gunTwist = m_Armed && m_LongGun ? Mathf.Lerp(10f, m_Avatar != null ? 38f : 28f, m_AimW) * (1f - 0.5f * m_RunW) * (1f - HealGunW) : 0f;
            float drop = PoseLegs(dt, v, amount, gunTwist * 0.8f * (1f - amount));
            float s = Mathf.Sin(m_Phase);

            // ── 윗몸: 달리거나 웅크리면 앞으로 숙인다. 옆걸음일 땐 골반 쪽으로 조금 따라 돈다 ──
            m_Twist = gunTwist + s * 4f * amount * (1f - 0.7f * m_AimW) + m_LegYaw * 0.3f * (1f - 0.5f * m_AimW);
            m_Lean = 3f * amount + 9f * m_RunW + 22f * m_Crouch + (m_Armed && m_LongGun ? 4f * m_AimW : 0f) - m_Recoil * 3f;
            m_Spine.localPosition = new Vector3(0, m_SpineY - drop, 0);
            m_Spine.localRotation = Quaternion.Euler(m_Lean, m_Twist, 0f);

            bool nade = m_HeldNade != null && m_HeldNade.activeSelf;
            bool blade = (m_Blade != null && m_Blade.activeSelf) || HoldingMelee;
            if (m_Armed && !m_ShowHands && !nade && !blade) PoseGun(s, amount);
            else PoseFreeArms(s, amount, nade, blade);
            if (m_ShowHands || nade || blade) HideBandage();
            else PoseHeal(dt);
            PlaceRepose(); // 눕거나 기댄 몸의 자리 (DollVisual.Repose.cs)
            PoseRest(); // 앉기와 시설 만지기 (DollVisual.Rest.cs)
            PoseRestGun(); // 쉬는 적의 총과 이야기 (DollVisual.Idle.cs)
            PoseTalk();
            PoseRepose();
        }

        // ── 다리 ─────────────────────────────

        /// <summary>다리·발목·골반을 맞추고, 골반을 얼마나 내렸는지 돌려준다.</summary>
        float PoseLegs(float dt, float v, float amount, float stanceYaw)
        {
            // 걷는 쪽으로 골반을 돌린다. 뒤로 걸으면 다리를 거꾸로 움직인다
            float yaw = Mathf.Atan2(m_MoveDir.x, m_MoveDir.z) * Mathf.Rad2Deg;
            float dir = 1f;
            if (Mathf.Abs(yaw) > 105f)
            {
                yaw = Mathf.DeltaAngle(0f, yaw + 180f);
                dir = -1f;
            }
            float wantYaw = v > 0.3f ? Mathf.Clamp(yaw, -50f, 50f) : stanceYaw;
            m_LegYaw = Mathf.LerpAngle(m_LegYaw, wantYaw, 1f - Mathf.Exp(-dt * 10f));
            if (v > 0.3f) m_PhaseDir = dir;

            // 보폭(도)은 빠를수록 크게, 걸음 빠르기는 보폭과 다리 길이로 정해 발이 덜 미끄러지게
            float T = m_Sk.Thigh, C = m_Sk.Calf;
            float wantStride = Mathf.Min(10f + v * 6.5f, 40f) * amount * (1f - m_Crouch * 0.35f);
            m_Stride = Mathf.MoveTowards(m_Stride, wantStride, dt * 120f);
            float sinA = Mathf.Max(Mathf.Sin(m_Stride * Mathf.Deg2Rad), 0.12f);
            if (v > 0.05f) m_Phase += m_PhaseDir * dt * v * Mathf.PI * 2f / (4f * (T + C) * sinA) * 0.85f;
            else m_Phase += dt * 4f; // 머리카락 흔들림용 (멈춰 있으면 다리는 움직이지 않음)
            float s = Mathf.Sin(m_Phase), c = Mathf.Cos(m_Phase);

            // 각도: 넓적다리 + 는 뒤로, 무릎 + 는 정강이를 뒤로 굽힘
            float h0 = -60f * m_Crouch, k0 = 110f * m_Crouch;
            float flex = 10f * amount + 14f * m_RunW;
            float lift = (38f + 34f * m_RunW) * amount * (1f - 0.4f * m_Crouch);
            float hL = h0 + m_Stride * s, hR = h0 - m_Stride * s;
            float kL = k0 + flex + Mathf.Max(0f, -c) * lift;
            float kR = k0 + flex + Mathf.Max(0f, c) * lift;
            m_LegL.localRotation = Quaternion.Euler(hL, 0, 0);
            m_LegR.localRotation = Quaternion.Euler(hR, 0, 0);
            m_KneeL.localRotation = Quaternion.Euler(kL, 0, 0);
            m_KneeR.localRotation = Quaternion.Euler(kR, 0, 0);
            // 발은 바닥과 거의 나란하게 (뒤로 간 발은 발끝으로 살짝 민다)
            m_AnkleL.localRotation = Quaternion.Euler(Ankle(hL, kL, h0, k0), 0, 0);
            m_AnkleR.localRotation = Quaternion.Euler(Ankle(hR, kR, h0, k0), 0, 0);

            // 더 길게 뻗은 다리의 발이 바닥에 닿도록 골반을 내린다
            float extL = T * Mathf.Cos(hL * Mathf.Deg2Rad) + C * Mathf.Cos((hL + kL) * Mathf.Deg2Rad);
            float extR = T * Mathf.Cos(hR * Mathf.Deg2Rad) + C * Mathf.Cos((hR + kR) * Mathf.Deg2Rad);
            float drop = Mathf.Max(0f, T + C - Mathf.Max(extL, extR));
            m_Hips.localPosition = new Vector3(0, m_HipsY - drop, 0);
            m_Hips.localRotation = Quaternion.Euler(0, m_LegYaw - s * 5f * amount, 0);
            return drop;
        }

        static float Ankle(float h, float k, float h0, float k0)
        {
            float walk = (h - h0) + (k - k0);
            return Mathf.Clamp(-(h0 + k0) - walk * 0.8f + Mathf.Max(0f, h - h0) * 0.3f, -80f, 50f);
        }

        // ── 총을 든 팔 ─────────────────────────────

        void PoseGun(float s, float amount)
        {
            float w = m_AimW;
            float armLen = m_Sk.UpperArm + m_Sk.Forearm;
            var sh = m_ArmBaseR;
            // 겨눌 때 총은 모델 앞쪽(겨눈 쪽)으로 수평. 윗몸 기준으로 바꿔 둔다
            var aimRot = Quaternion.Inverse(m_Spine.localRotation);
            // 반동: 총구가 위로 튀고 좌우로 조금 흔들린다 (권총은 손목이 꺾여 더 크게)
            var kick = Quaternion.Euler(-m_Recoil * (m_LongGun ? 6f : 13f), m_RecoilYaw * m_Recoil * 2.5f, 0f);
            Vector3 lowPos, aimPos;
            Quaternion lowRot;
            float bob = Mathf.Sin(m_Phase * 2f) * 0.008f * amount;
            if (m_LongGun)
            {
                // 낮춰 든 자세: 총구를 왼쪽 앞아래로, 개머리는 오른 겨드랑이 밑
                lowRot = Quaternion.Euler(25f + 8f * m_RunW - 4f * m_Crouch, -50f, 0f);
                lowPos = new Vector3(0.06f * m_Sk.Width, sh.y - 0.14f - 0.03f * m_RunW + bob, 0.13f + m_Cloth + m_ChestGear);
                // 견착: 개머리 끝이 오른 어깨 안쪽 가슴 앞면(어깨 오목한 곳)에 닿는다. 앞면보다 뒤(몸속)에 대면
                // 손잡이가 어깨에 너무 가까워 오른 팔꿈치가 많이 접힌다. 완성형 외형은 옷까지 두꺼워 앞면이 더 앞에 있다
                // 웅크리면 윗몸이 숙어 손잡이가 어깨 쪽으로 올라오므로 조금 더 낮게 댄다
                float front = m_Avatar != null ? m_Avatar.FrontChest * 0.85f + m_ChestGear : 0.05f + m_Cloth * 0.7f + m_ChestGear;
                var butt = new Vector3(sh.x * 0.6f, sh.y - 0.08f - 0.03f * m_Crouch, sh.z + front);
                aimPos = butt + aimRot * new Vector3(0, -0.015f, m_StockLen);
            }
            else
            {
                // 권총 쉬는 자세: 오른손으로 허벅지 옆에 늘어뜨리고 총구는 앞아래
                float amp = (10f + 16f * m_RunW) * amount;
                var hang = Quaternion.Euler(-12f + s * amp, 0, 5f + ArmOut);
                lowRot = Quaternion.Euler(62f + s * amp, 0, 0);
                var wrist = sh + hang * new Vector3(0, -armLen * 0.95f, 0);
                var palm = wrist + RightGrip(lowRot) * new Vector3(0, -PalmDrop * m_HandScale, 0);
                lowPos = palm - lowRot * m_GripR;
                // 두 손으로 앞으로 뻗어 겨눈다
                aimPos = new Vector3(0.02f, sh.y - 0.08f, armLen * 0.7f);
            }
            var rot = Quaternion.Slerp(lowRot, aimRot, w) * kick;
            var pos = Vector3.Lerp(lowPos, aimPos, w) - rot * Vector3.forward * (m_Recoil * 0.04f) + Vector3.up * (m_LongGun ? 0f : m_Recoil * 0.012f);
            if (m_HealW > 0f)
            {
                // 응급 처치: 총을 허리 옆으로 내린다 (두 손은 뒤에 PoseHeal 이 옮긴다)
                HealGunRest(out var restPos, out var restRot);
                pos = Vector3.Lerp(pos, restPos, HealGunW);
                rot = Quaternion.Slerp(rot, restRot, HealGunW);
            }
            var gun = m_Gun.transform;
            gun.localPosition = pos;
            gun.localRotation = rot;

            float k = m_Spine.lossyScale.y;
            var gRot = gun.rotation;
            // 오른손: 손잡이를 쥔다. 팔꿈치는 아래 바깥으로
            var qR = RightGrip(gRot);
            var tR = gun.TransformPoint(m_GripR) - qR * new Vector3(0, -PalmDrop * m_HandScale * k, 0);
            // 긴 총을 겨누면 오른 어깨를 살짝 뒤·위로 젖힌다(견착한 어깨). 손잡이와 어깨 사이가 벌어져 팔꿈치가 덜 접힌다
            m_ArmR.localPosition = m_ArmBaseR + (m_LongGun ? new Vector3(0f, 0.008f, -0.025f) : new Vector3(-0.01f, 0, 0.015f)) * w;
            // 긴 총을 겨눌 때 팔꿈치는 바깥으로. 완성형 외형은 어깨가 좁고 옷이 두꺼워 더 들어야 위팔이 가슴 옆을 뚫지 않는다
            var poleAimR = m_LongGun ? new Vector3(0.85f, m_Avatar != null ? 0f : -0.3f, -0.1f) : new Vector3(0.75f, -0.65f, -0.1f);
            var poleR = Vector3.Lerp(m_LongGun ? new Vector3(0.6f, -0.8f, -0.3f) : new Vector3(0.25f, 0f, -1f), poleAimR, w);
            SolveArm(m_ArmR, m_ElbowR, m_WristR, tR, m_Spine.TransformDirection(poleR));
            m_WristR.rotation = LimitBend(m_ElbowR, qR);

            // 왼손: 긴 총은 앞손잡이 밑을 받치고, 권총은 겨눌 때만 오른손을 감싼다
            float on = m_LongGun ? 1f : w;
            // 긴 총을 겨누면 왼 어깨를 앞으로 내밀어 앞손잡이까지 팔이 닿게 한다
            m_ArmL.localPosition = m_ArmBaseL + new Vector3(0.02f, 0, 0.03f) * on + (m_LongGun ? new Vector3(0.015f, -0.01f, 0.045f) * w : Vector3.zero);
            var qS = m_LongGun ? LeftUnder(gRot) : LeftWrap(gRot);
            var tS = gun.TransformPoint(m_GripL) - qS * new Vector3(0, -PalmDrop * m_HandScale * k, 0);
            // 팔이 짧은 몸에 앞손잡이가 먼 총(산탄총 등)이면 총열 덮개의 조금 뒤쪽을 쥔다
            if (m_LongGun && w > 0f) tS -= gRot * Vector3.forward * (SlideBack(tS - m_ArmL.position, gRot * Vector3.forward, armLen * 0.95f * k) * w);
            Vector3 tL = tS;
            Quaternion qL = qS;
            if (on < 0.999f)
            {
                float amp = (14f + 20f * m_RunW) * amount;
                var hangLocal = Quaternion.Euler(-4f - s * amp, 0, -6f - ArmOut);
                var hangPos = m_ArmL.position + m_Spine.TransformVector(hangLocal * new Vector3(0, -armLen * 0.97f, 0));
                var hangRot = m_Spine.rotation * hangLocal;
                tL = Vector3.Lerp(hangPos, tS, on);
                qL = Quaternion.Slerp(hangRot, qS, on);
            }
            var poleL = Vector3.Lerp(new Vector3(-0.2f, 0f, -1f), new Vector3(-0.6f, -0.8f, 0f), on);
            SolveArm(m_ArmL, m_ElbowL, m_WristL, tL, m_Spine.TransformDirection(poleL));
            m_WristL.rotation = LimitBend(m_ElbowL, qL);
            SetCurl(Mathf.Lerp(1f, 0.75f, HealHandW), Mathf.Lerp(on, 0.6f, HealHandW));
        }

        /// <summary>
        /// 팔이 닿지 않으면 왼손을 총열 덮개를 따라 뒤로 얼마나 당겨 쥘지 (손은 총에 붙은 채, 많아야 7cm).
        /// to 는 어깨에서 손목 자리까지, fwd 는 총구 쪽, reach 는 팔을 뻗을 길이.
        /// </summary>
        static float SlideBack(Vector3 to, Vector3 fwd, float reach)
        {
            float along = Vector3.Dot(to, fwd);
            float side = to.sqrMagnitude - along * along;
            return Mathf.Clamp(along - Mathf.Sqrt(Mathf.Max(0f, reach * reach - side)), 0f, 0.07f);
        }

        /// <summary>손 방향: x 는 (오른손) 손등 / (왼손) 손바닥 쪽, 손가락이 가리키는 쪽이 -y.</summary>
        static Quaternion HandBasis(Vector3 x, Vector3 fingers)
        {
            var y = -fingers.normalized;
            x = (x - y * Vector3.Dot(x, y)).normalized;
            return Quaternion.LookRotation(Vector3.Cross(x, y), y);
        }

        /// <summary>오른손이 손잡이를 쥔 방향: 손등은 총 오른쪽, 손가락은 앞아래.</summary>
        static Quaternion RightGrip(Quaternion g)
        {
            Vector3 f = g * Vector3.forward, u = g * Vector3.up, r = g * Vector3.right;
            return HandBasis(r * 0.95f + u * 0.3f, f * 0.75f - u * 0.65f);
        }

        /// <summary>왼손이 앞손잡이 밑을 받친 방향: 손바닥은 위, 손가락은 앞 오른쪽으로 감싼다.</summary>
        static Quaternion LeftUnder(Quaternion g)
        {
            Vector3 f = g * Vector3.forward, u = g * Vector3.up, r = g * Vector3.right;
            return HandBasis(u, f * 0.6f + r * 0.8f);
        }

        /// <summary>왼손이 권총 쥔 오른손을 왼쪽 아래에서 감싼 방향.</summary>
        static Quaternion LeftWrap(Quaternion g)
        {
            Vector3 f = g * Vector3.forward, u = g * Vector3.up, r = g * Vector3.right;
            return HandBasis(r * 0.7f + u * 0.7f, f * 0.55f - u * 0.6f + r * 0.4f);
        }

        /// <summary>손목이 너무 꺾이지 않게 한다 (아래팔과 70도까지).</summary>
        static Quaternion LimitBend(Transform elbow, Quaternion want)
        {
            Vector3 hy = want * Vector3.up, fy = elbow.rotation * Vector3.up;
            float ang = Vector3.Angle(fy, hy);
            if (ang <= 70f) return want;
            var axis = Vector3.Cross(hy, fy);
            if (axis.sqrMagnitude < 1e-8f) return want;
            return Quaternion.AngleAxis(ang - 70f, axis.normalized) * want;
        }

        /// <summary>
        /// 두 마디 팔 풀이: 손목이 target 에 오도록 어깨와 팔꿈치를 돌린다. 팔꿈치는 pole 쪽으로 나온다.
        /// 팔꿈치는 경첩이라 아래팔이 위팔의 앞(+z)쪽으로만 굽는다.
        /// </summary>
        static void SolveArm(Transform shoulder, Transform elbow, Transform wrist, Vector3 target, Vector3 pole)
        {
            Vector3 S = shoulder.position;
            float a = (elbow.position - S).magnitude;
            float b = (wrist.position - elbow.position).magnitude;
            if (a < 1e-4f || b < 1e-4f) return;
            Vector3 toT = target - S;
            float d = toT.magnitude;
            Vector3 n = d > 1e-5f ? toT / d : Vector3.down;
            d = Mathf.Clamp(d, Mathf.Abs(a - b) + 1e-3f, (a + b) * 0.999f);
            Vector3 p = pole - n * Vector3.Dot(pole, n);
            if (p.sqrMagnitude < 1e-6f)
            {
                p = Vector3.Cross(n, Vector3.up);
                if (p.sqrMagnitude < 1e-6f) p = Vector3.Cross(n, Vector3.forward);
            }
            p.Normalize();
            float cosA = Mathf.Clamp((a * a + d * d - b * b) / (2f * a * d), -1f, 1f);
            float sinA = Mathf.Sqrt(1f - cosA * cosA);
            Vector3 E = S + n * (a * cosA) + p * (a * sinA);
            Vector3 T = S + n * d;
            Vector3 u = (E - S).normalized;
            Vector3 f = (T - E).normalized;
            Vector3 z = f - u * Vector3.Dot(f, u);
            if (z.sqrMagnitude < 1e-6f) z = -p - u * Vector3.Dot(-p, u);
            if (z.sqrMagnitude < 1e-6f) return;
            shoulder.rotation = Quaternion.LookRotation(z.normalized, -u);
            elbow.localRotation = Quaternion.Euler(-Vector3.Angle(u, f), 0, 0);
        }

        // ── 총 없는 팔 ─────────────────────────────

        void PoseFreeArms(float s, float amount, bool nade, bool blade)
        {
            m_ArmL.localPosition = m_ArmBaseL;
            m_ArmR.localPosition = m_ArmBaseR;
            Quaternion elbowL = Quaternion.identity, elbowR = Quaternion.identity;
            float curlR = 0.15f;
            if (m_ShowHands)
            {
                // 위팔은 앞아래로, 아래팔은 앞위로 접어 손이 가슴 앞에 오게 하고, 손등이 앞을 보게 손목을 돌린다
                float breathe = Mathf.Sin(Time.unscaledTime * 1.6f) * 2f;
                m_ArmL.localRotation = Quaternion.Euler(-45f + breathe, 40f, 0f);
                m_ArmR.localRotation = Quaternion.Euler(-45f + breathe, -40f, 0f);
                elbowL = elbowR = Quaternion.Euler(-95f, 0, 0);
                curlR = 0f;
            }
            else if (nade)
            {
                // 조준: 팔을 머리 위 뒤로 / 그냥 들기: 앞으로 살짝
                m_ArmR.localRotation = m_NadeAiming ? Quaternion.Euler(-160f + m_Recoil * 120f, 0, 8f) : Quaternion.Euler(-55f + m_Recoil * 40f, -6f, 4f);
                m_ArmL.localRotation = Quaternion.Euler(m_NadeAiming ? -70f : -20f, 20f, -6f);
                elbowR = Quaternion.Euler(m_NadeAiming ? -30f : -40f, 0, 0);
                elbowL = Quaternion.Euler(-20f, 0, 0);
                curlR = 0.7f;
            }
            else if (blade)
            {
                m_ArmR.localRotation = Quaternion.Euler(-30f - m_Recoil * 50f, 0, 10f);
                float swing = -s * (18f + 22f * m_RunW) * amount;
                m_ArmL.localRotation = Quaternion.Euler(swing, 0, -6f - ArmOut);
                elbowR = Quaternion.Euler(-25f, 0, 0);
                elbowL = Quaternion.Euler(-10f - 50f * m_RunW, 0, 0);
                curlR = 1f;
            }
            else
            {
                // 팔은 같은 쪽 다리와 반대로 흔든다. 달리면 크게 흔들고 팔꿈치를 굽힌다
                float amp = (20f + 24f * m_RunW) * amount;
                m_ArmR.localRotation = Quaternion.Euler(s * amp, 0, 6f + ArmOut);
                m_ArmL.localRotation = Quaternion.Euler(-s * amp, 0, -6f - ArmOut);
                elbowL = elbowR = Quaternion.Euler(-8f - 14f * amount - 55f * m_RunW, 0, 0);
            }
            m_ElbowL.localRotation = elbowL;
            m_ElbowR.localRotation = elbowR;
            m_WristL.localRotation = Quaternion.identity;
            m_WristR.localRotation = Quaternion.identity;
            if (m_ShowHands)
            {
                // 손가락은 위로, 손등(바깥쪽 면)은 몸 앞쪽(카메라)으로
                m_WristR.rotation = Quaternion.LookRotation(Model.right, -Model.up);
                m_WristL.rotation = Quaternion.LookRotation(-Model.right, -Model.up);
            }
            SetCurl(curlR, m_ShowHands ? 0f : 0.15f);
        }

        // ── 쓰러짐 ─────────────────────────────

        Vector3 m_DropVel, m_DropSpin;
        bool m_GunDropping;

        static float Smooth01(float x) { x = Mathf.Clamp01(x); return x * x * (3f - 2f * x); }

        /// <summary>
        /// 쓰러지는 동작: 무릎이 먼저 꺾이고(0~0.3초), 몸이 점점 빨라지며 맞은 쪽으로 넘어가(0.12~0.62초)
        /// 땅에 닿으면 살짝 튀고 먼지가 인다. 팔은 힘없이 벌어지고 고개가 꺾인다. 다 쓰러지면 더 계산하지 않는다.
        /// </summary>
        void UpdateDeath(float dt)
        {
            if (m_GunDropping) UpdateDroppedGun(dt);
            if (m_Spine == null || m_DeathT > 2f) return;
            m_DeathT += dt;
            float t = m_DeathT;
            float buckle = Smooth01(t / 0.3f) * (1f - 0.6f * Smooth01((t - 0.45f) / 0.4f));
            float u = Mathf.Clamp01((t - 0.12f) / 0.5f);
            float ang = 90f * u * u;
            if (u >= 1f)
            {
                float since = t - 0.62f;
                ang = 90f - 8f * Mathf.Exp(-since * 6f) * Mathf.Abs(Mathf.Sin(since * 14f));
                if (!m_DeathLanded)
                {
                    m_DeathLanded = true;
                    var parent = Model.parent != null ? Model.parent : Model;
                    var fall = parent.TransformDirection(Quaternion.AngleAxis(90f, m_DeathAxis) * Vector3.up);
                    Fx.Dust(parent.position + fall * 0.8f, 1f, new Color(0.62f, 0.58f, 0.52f));
                }
            }
            Model.localRotation = Quaternion.AngleAxis(ang, m_DeathAxis) * Quaternion.Euler(0f, m_DeathTwist * u, 0f);
            // 앉은 채 쓰러지면 의자에서 앞으로 미끄러져 내린다
            Model.localPosition = new Vector3(0, 0.16f * Smooth01(u), 0) + m_RestShift * (1f - Smooth01(t / 0.5f));

            m_Crouch = 0.7f * buckle;
            float drop = PoseLegs(dt, 0f, 0f, 0f);
            m_Spine.localPosition = new Vector3(0, m_SpineY - drop, 0);
            m_Spine.localRotation = Quaternion.Euler(28f * buckle - 12f * u, m_Twist * (1f - u), 0f);
            m_ArmL.localPosition = m_ArmBaseL;
            m_ArmR.localPosition = m_ArmBaseR;
            m_ArmL.localRotation = Quaternion.Euler(-10f * buckle - 30f * u, 10f * u, -(8f + 55f * u));
            m_ArmR.localRotation = Quaternion.Euler(-15f * buckle - 20f * u, -10f * u, 8f + 40f * u);
            m_ElbowL.localRotation = Quaternion.Euler(-12f - 25f * u, 0, 0);
            m_ElbowR.localRotation = Quaternion.Euler(-18f - 15f * u, 0, 0);
            m_WristL.localRotation = Quaternion.Euler(0, 0, -15f * u);
            m_WristR.localRotation = Quaternion.Euler(0, 0, 15f * u);
            m_Head.localPosition = m_HeadBase;
            m_Head.localRotation = Quaternion.Euler(22f * buckle - 30f * u, 0f, 18f * u);
            if (m_SkirtParts != null)
            {
                // 앉은 채 쓰러졌으면 앉은 자세에서 서서히 풀린다 (첫 장면에 벌떡 서지 않고, 눕힌 치마도 도로 내려온다)
                float twist = m_Twist;
                m_Lean = 28f * buckle - 12f * u;
                m_Twist = twist * (1f - u);
                PoseSitting(Core.Appearance.Poses.SitLeft(Smooth01(m_SitW), t));
                m_Twist = twist;
            }
            SetCurl(0.35f, 0.35f);
        }

        /// <summary>쓰러질 때 총을 놓친다: 몸에서 떼어 앞으로 떨어뜨리고, 땅에 닿으면 옆으로 눕힌다.</summary>
        void DropGun()
        {
            if (!m_Armed || m_Gun == null || !m_Gun.activeSelf || Model.parent == null) return;
            var gt = m_Gun.transform;
            gt.SetParent(Model.parent, true);
            m_DropVel = Model.parent.forward * Random.Range(0.4f, 1f) + Model.parent.right * Random.Range(-0.6f, 0.6f) + Vector3.up * Random.Range(0.8f, 1.6f);
            m_DropSpin = new Vector3(Random.Range(-200f, 200f), Random.Range(-300f, 300f), Random.Range(-200f, 200f));
            m_GunDropping = true;
        }

        void UpdateDroppedGun(float dt)
        {
            var gt = m_Gun.transform;
            float floor = Model.parent.position.y + 0.035f;
            m_DropVel.y -= 9.8f * dt;
            var p = gt.position + m_DropVel * dt;
            gt.Rotate(m_DropSpin * dt, Space.World);
            if (p.y <= floor)
            {
                p.y = floor;
                var e = gt.eulerAngles;
                gt.rotation = Quaternion.Euler(0f, e.y, 90f);
                m_GunDropping = false;
            }
            gt.position = p;
        }

        /// <summary>손가락을 쥔다 (0: 편 손, 1: 손잡이를 감싸 쥠). 바뀔 때만 돌린다.</summary>
        void SetCurl(float right, float left)
        {
            if (m_Fingers.Count == 0) return;
            if (Mathf.Abs(right - m_CurlR) < 0.02f && Mathf.Abs(left - m_CurlL) < 0.02f) return;
            m_CurlR = right;
            m_CurlL = left;
            for (int i = 0; i < m_Fingers.Count; i++)
            {
                var f = m_Fingers[i];
                if (f.T == null) continue;
                float amt = f.Side == 0 ? left : right;
                float deg = f.Seg == 0 ? 45f : f.Seg == 1 ? 55f : 30f;
                f.T.localRotation = f.Base * Quaternion.Euler(0, 0, f.Dir * deg * amt);
            }
        }
    }
}
