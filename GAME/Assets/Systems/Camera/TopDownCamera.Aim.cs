using Dollcov.Core.Items;
using UnityEngine;

namespace Dollcov.Game
{
    /// <summary>
    /// 정조준 시점: 우클릭을 누르는 동안 위에서 보던 카메라가 주인공의 눈으로 내려와 1인칭이 되고, 조준경 배율만큼 확대된다.
    /// 마우스는 화면에 묶이고 움직인 만큼 시선을 돌린다. 놓으면 위에서 보던 시점으로 돌아가되,
    /// 겨누던 동안 돌아선 만큼 카메라도 돌려 놓아 캐릭터가 보던 쪽이 그대로 이어진다.
    /// </summary>
    public partial class TopDownCamera
    {
        /// <summary>1배율 1인칭의 세로 시야각.</summary>
        public const float FirstPersonFov = 55f;
        const float k_PitchUp = -70f, k_PitchDown = 65f;

        bool m_AimOn;
        float m_AimBlend;      // 0: 위에서 보기, 1: 눈 자리
        float m_ScopeBlend;    // 0: 1배, 1: 조준경 배율
        float m_AimZoom = 1f;
        float m_AimYaw, m_AimPitch, m_EntryYaw;
        float m_RecoilDebt, m_RecoilAt;
        Vector3 m_Eye;
        float m_EyeUp;
        int m_LookSkip;

        // 바꿔 둔 카메라·안개 값 (끝나면 되돌린다. 다른 곳에서 바꿨으면 건드리지 않는다)
        bool m_Lens;
        float m_BaseFov, m_BaseNear, m_SetFov, m_BaseFogStart, m_BaseFogEnd, m_SetFogEnd;

        /// <summary>정조준 시점으로 들어가는 중이거나 들어가 있다.</summary>
        public bool AimOn => m_AimOn;
        /// <summary>눈 자리로 다 내려와 1인칭으로 보고 있다.</summary>
        public bool FirstPerson => m_AimOn && m_AimBlend > 0.92f;
        /// <summary>시점이 바뀌는 중을 포함해 위에서 보는 화면이 아니다.</summary>
        public bool AimMoving => m_AimBlend > 0.001f;
        /// <summary>시점이 눈 자리로 옮겨 간 정도 0~1.</summary>
        public float AimBlend => m_AimBlend;
        /// <summary>조준경 화면이 보이는 정도 0~1 (배율 조준경만).</summary>
        public float ScopeBlend => m_AimZoom > 1f ? m_ScopeBlend : 0f;
        public float AimPitch => m_AimPitch;
        public Vector3 AimEye => m_Eye;
        public Vector3 AimForward => Quaternion.Euler(m_AimPitch, m_AimYaw, 0f) * Vector3.forward;
        public Ray AimRay => new Ray(m_Eye, AimForward);
        float Magnification => Mathf.Pow(Mathf.Max(1f, m_AimZoom), Smooth(m_ScopeBlend));

        static float Smooth(float t) => t * t * (3f - 2f * t);

        /// <summary>
        /// 주인공이 매 프레임 부른다. amount 는 정조준에 들어간 정도, zoom 은 지금 쓸 배율(재장전 중이면 1),
        /// toward 는 들어갈 때 바라볼 쪽 (위에서 보며 겨누던 방향).
        /// </summary>
        public void UpdateAimView(bool on, float amount, float zoom, Vector3 feet, float eyeUp, Vector3 toward)
        {
            float dt = Time.deltaTime;
            if (on && !m_AimOn) BeginAim(toward);
            else if (!on && m_AimOn) EndAim();

            m_EyeUp = m_AimBlend <= 0.001f ? eyeUp : Mathf.Lerp(m_EyeUp, eyeUp, 1f - Mathf.Exp(-dt * 12f));
            m_Eye = feet + Vector3.up * m_EyeUp;
            // 정조준 시간의 앞 3/4 동안 눈 자리로 내려오고, 거의 다 왔을 때 확대가 시작된다
            float want = on ? Mathf.Clamp01(amount / 0.75f) : 0f;
            m_AimBlend = on ? Mathf.Max(m_AimBlend, want) : Mathf.MoveTowards(m_AimBlend, 0f, dt / 0.16f);
            if (on && zoom != m_AimZoom && (zoom > 1f || m_ScopeBlend <= 0f)) m_AimZoom = zoom;
            bool scoped = on && zoom > 1f && amount >= 0.8f;
            m_ScopeBlend = Mathf.MoveTowards(m_ScopeBlend, scoped ? 1f : 0f, dt / (scoped ? 0.14f : 0.08f));
            if (!on || dt <= 0f) return;

            if (m_LookSkip > 0) { m_LookSkip--; _ = GameInput.LookDelta; }
            else
            {
                var look = GameInput.LookDelta * (1.2f * GameSettings.AimSensitivity / Magnification);
                m_AimYaw += look.x;
                m_AimPitch = Mathf.Clamp(m_AimPitch - look.y, k_PitchUp, k_PitchDown);
                // 아래로 끌어 반동을 누르면 그만큼은 저절로 돌아오지 않는다
                if (look.y < 0f) m_RecoilDebt = Mathf.Max(0f, m_RecoilDebt + look.y);
            }
            if (m_RecoilDebt > 0f && Time.time > m_RecoilAt + 0.07f)
            {
                float back = m_RecoilDebt * (1f - Mathf.Exp(-dt * 7f));
                m_RecoilDebt -= back;
                m_AimPitch = Mathf.Clamp(m_AimPitch + back, k_PitchUp, k_PitchDown);
            }
        }

        /// <summary>개발용 (화면 찍기 도구): 정조준 시선을 이 점으로 돌린다.</summary>
        public void LookToward(Vector3 point)
        {
            var e = Quaternion.LookRotation(point - m_Eye).eulerAngles;
            m_AimYaw = e.y;
            m_AimPitch = Mathf.Clamp(Mathf.DeltaAngle(0f, e.x), k_PitchUp, k_PitchDown);
        }

        void BeginAim(Vector3 toward)
        {
            m_AimOn = true;
            if (toward.sqrMagnitude < 0.01f) toward = FlatForward;
            var e = Quaternion.LookRotation(toward).eulerAngles;
            m_AimYaw = m_EntryYaw = e.y;
            // 발밑을 가리키고 있었어도 앞을 보며 시작한다
            m_AimPitch = Mathf.Clamp(Mathf.DeltaAngle(0f, e.x), -12f, 12f);
            m_RecoilDebt = 0f;
            m_LookSkip = 2;
            GameInput.LockMouse(true);
        }

        /// <summary>정조준을 끝낸다. 위에서 보는 카메라를 겨누는 동안 돌아선 만큼 돌려 놓는다.</summary>
        public void EndAim()
        {
            if (!m_AimOn) return;
            m_AimOn = false;
            float turned = Mathf.DeltaAngle(m_EntryYaw, m_AimYaw);
            m_Yaw += turned;
            m_TargetYaw = m_Yaw;
            GameInput.LockMouse(false);
        }

        /// <summary>서서히 돌아가지 않고 바로 위에서 보는 화면으로 (쓰러졌을 때).</summary>
        public void CutAim()
        {
            EndAim();
            m_AimBlend = m_ScopeBlend = 0f;
        }

        /// <summary>1인칭 반동: 시선이 위로 튀고 좌우로 조금 흔들린다. 자동 사격은 절반만, 한 발씩 쏘는 총은 모두 돌아온다.</summary>
        public void Recoil(float up, bool auto)
        {
            m_AimPitch = Mathf.Clamp(m_AimPitch - up, k_PitchUp, k_PitchDown);
            m_AimYaw += Random.Range(-0.4f, 0.4f) * up;
            m_RecoilDebt = Mathf.Min(12f, m_RecoilDebt + up * (auto ? 0.5f : 1f));
            m_RecoilAt = Time.time;
        }

        /// <summary>위에서 보는 카메라의 자리를 정조준 시점과 섞고, 시야각·가까운 면·안개를 맞춘다.</summary>
        void BlendAim(ref Vector3 pos, ref Quaternion rot)
        {
            if (m_AimBlend <= 0.001f && !m_AimOn) { RestoreLens(); return; }
            if (!m_Lens)
            {
                m_Lens = true;
                m_BaseFov = Camera.fieldOfView;
                m_BaseNear = Camera.nearClipPlane;
                m_BaseFogStart = RenderSettings.fogStartDistance;
                m_BaseFogEnd = RenderSettings.fogEndDistance;
            }
            float e = Smooth(m_AimBlend);
            pos = Vector3.Lerp(pos, m_Eye, e);
            rot = Quaternion.Slerp(rot, Quaternion.Euler(m_AimPitch, m_AimYaw, 0f), e);
            float mag = Magnification;
            Camera.fieldOfView = m_SetFov = Mathf.Lerp(m_BaseFov, WeaponRules.ZoomedFov(FirstPersonFov, mag), e);
            Camera.nearClipPlane = e > 0.5f ? 0.03f : m_BaseNear;
            // 배율이 높을수록 안개가 물러나 먼 곳이 보인다 (2배 1.2, 4배 1.6, 8배 2.4, 16배 3배)
            float clear = Mathf.Min(3f, 1f + 0.2f * (mag - 1f));
            RenderSettings.fogStartDistance = m_BaseFogStart * clear;
            RenderSettings.fogEndDistance = m_SetFogEnd = m_BaseFogEnd * clear;
        }

        void RestoreLens()
        {
            if (!m_Lens) return;
            m_Lens = false;
            if (Camera != null)
            {
                if (Mathf.Approximately(Camera.fieldOfView, m_SetFov)) Camera.fieldOfView = m_BaseFov;
                Camera.nearClipPlane = m_BaseNear;
            }
            if (Mathf.Approximately(RenderSettings.fogEndDistance, m_SetFogEnd))
            {
                RenderSettings.fogStartDistance = m_BaseFogStart;
                RenderSettings.fogEndDistance = m_BaseFogEnd;
            }
        }
    }
}
