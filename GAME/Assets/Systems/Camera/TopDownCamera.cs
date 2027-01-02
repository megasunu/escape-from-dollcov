using System.Collections.Generic;
using UnityEngine;

namespace Dollcov.Game
{
    /// <summary>
    /// 위에서 내려다보는 3인칭 카메라.
    /// Q/E: 45도씩 회전, 마우스 가운데 버튼 끌기: 자유 회전, 휠: 확대·축소, Space: 처음 각도·거리로.
    /// 최대로 당기면 캐릭터 어깨 너머 근접 시점이 된다.
    /// </summary>
    public partial class TopDownCamera : MonoBehaviour
    {
        public Transform Target;
        public bool InputEnabled = true;
        /// <summary>조준 방향으로 시선을 미는 거리 (주인공이 매 프레임 정한다).</summary>
        public Vector3 LookAhead;
        Vector3 m_LookAhead;

        public Camera Camera { get; private set; }

        float m_Yaw = 45f;
        float m_TargetYaw = 45f;
        /// <summary>'카메라 가운데로' 키가 돌아갈 각도 (처음 맞춘 각도).</summary>
        float m_HomeYaw = 45f;
        const float k_HomeZoom = 0.64f;
        /// <summary>카메라가 그리기 시작하는 가장 가까운 거리.</summary>
        const float k_Near = 0.1f;
        float m_Zoom = k_HomeZoom;
        float m_TargetZoom = k_HomeZoom;
        Vector3 m_Pivot;
        Vector3 m_PivotVel;
        /// <summary>흔들림 세기 (0~1, 제곱해서 쓴다).</summary>
        float m_Shake;
        /// <summary>쏠 때 화면이 살짝 밀리는 양 (세계 기준).</summary>
        Vector3 m_Kick;
        float m_ShakeSeed;

        /// <summary>지금 쓰는 출격 카메라 (폭발 흔들림용).</summary>
        public static TopDownCamera Active { get; private set; }

        readonly HashSet<Occluder> m_Hidden = new HashSet<Occluder>();
        readonly HashSet<Occluder> m_ThisFrame = new HashSet<Occluder>();
        static readonly RaycastHit[] s_Hits = new RaycastHit[32];

        /// <summary>0 = 가장 가까움, 1 = 가장 멂.</summary>
        public float Zoom => m_Zoom;

        public Vector3 FlatForward
        {
            get { var f = Quaternion.Euler(0, m_AimOn ? m_AimYaw : m_Yaw, 0) * Vector3.forward; return f; }
        }

        public Vector3 FlatRight
        {
            get { var r = Quaternion.Euler(0, m_AimOn ? m_AimYaw : m_Yaw, 0) * Vector3.right; return r; }
        }

        void Awake()
        {
            Camera = GetComponent<Camera>();
            m_ShakeSeed = Random.Range(0f, 100f);
        }

        void OnEnable() => Active = this;

        void OnDisable()
        {
            if (Active == this) Active = null;
            if (m_AimOn) { m_AimOn = false; GameInput.LockMouse(false); }
            m_AimBlend = m_ScopeBlend = 0f;
            RestoreLens();
            if (Camera != null) Camera.nearClipPlane = k_Near;
        }

        public void SnapTo(float yaw)
        {
            m_Yaw = m_TargetYaw = m_HomeYaw = Mathf.Round(yaw / 45f) * 45f;
            if (Target != null) m_Pivot = Target.position;
            m_PivotVel = Vector3.zero;
            LateUpdate();
        }

        /// <summary>화면을 흔든다 (0~1). 설정의 화면 흔들림 세기를 곱하고, 0 이면 흔들지 않는다.</summary>
        public void Shake(float amount)
        {
            if (GameSettings.ScreenShake <= 0f) return;
            m_Shake = Mathf.Clamp01(Mathf.Max(m_Shake, amount * GameSettings.ScreenShake));
        }

        /// <summary>쏠 때 화면을 겨눈 반대쪽으로 살짝 민다 (설정의 화면 흔들림을 따른다).</summary>
        public void Kick(Vector3 worldDir, float amount)
        {
            if (GameSettings.ScreenShake <= 0f) return;
            worldDir.y = 0f;
            m_Kick = Vector3.ClampMagnitude(m_Kick - worldDir.normalized * amount * GameSettings.ScreenShake, 0.25f);
        }

        /// <summary>pos 에서 일어난 폭발 같은 충격: 가까울수록 크게 흔든다.</summary>
        public static void ShakeAt(Vector3 pos, float amount, float radius)
        {
            var c = Active;
            if (c == null || c.Target == null) return;
            float d = Vector3.Distance(pos, c.Target.position);
            if (d >= radius) return;
            float k = 1f - d / radius;
            c.Shake(amount * k * k);
        }

        void LateUpdate()
        {
            if (Target == null) return;
            float dt = Time.unscaledDeltaTime;

            if (InputEnabled && Time.timeScale > 0f && !m_AimOn)
            {
                if (GameInput.RotateLeft) m_TargetYaw += 45f;
                if (GameInput.RotateRight) m_TargetYaw -= 45f;
                if (GameInput.CenterCamera)
                {
                    // 돌리거나 당긴 카메라를 처음 각도·거리로 되돌린다 (가까운 쪽으로 돌아감)
                    m_TargetYaw = m_TargetYaw + Mathf.DeltaAngle(m_TargetYaw, m_HomeYaw);
                    m_TargetZoom = k_HomeZoom;
                }
                if (GameInput.RotateDragHeld) m_TargetYaw += GameInput.MouseDelta.x * 0.25f * GameSettings.CameraRotateSpeed;
                else { _ = GameInput.MouseDelta; }
                float z = GameInput.Zoom;
                if (Mathf.Abs(z) > 0.01f) m_TargetZoom = Mathf.Clamp01(m_TargetZoom - z * 0.08f);
            }

            m_Yaw = Mathf.LerpAngle(m_Yaw, m_TargetYaw, 1f - Mathf.Exp(-dt * 10f));
            m_Zoom = Mathf.Lerp(m_Zoom, m_TargetZoom, 1f - Mathf.Exp(-dt * 8f));

            m_Pivot = Vector3.SmoothDamp(m_Pivot, Target.position, ref m_PivotVel, 0.08f, Mathf.Infinity, dt);
            // 가까이 볼 때(어깨 너머)는 밀지 않는다
            Vector3 wantAhead = m_Zoom >= 0.3f && Time.timeScale > 0f ? LookAhead * GameSettings.AimLookAhead : Vector3.zero;
            m_LookAhead = Vector3.Lerp(m_LookAhead, wantAhead, 1f - Mathf.Exp(-dt * 5f));

            // 멀수록 높이서 가파르게, 가까울수록 낮게 어깨 너머로
            float zc = m_Zoom * m_Zoom * (3f - 2f * m_Zoom);
            float dist = Mathf.Lerp(2.4f, 26f, zc);
            float pitch = Mathf.Lerp(8f, 58f, Mathf.Sqrt(m_Zoom));
            float lookHeight = Mathf.Lerp(1.45f, 0.6f, zc);
            float shoulder = Mathf.Lerp(0.5f, 0f, Mathf.Clamp01(m_Zoom * 3f));

            var rot = Quaternion.Euler(pitch, m_Yaw, 0);
            Vector3 focus = m_Pivot + m_LookAhead + Vector3.up * lookHeight + (rot * Vector3.right) * shoulder;
            Vector3 pos = focus - rot * Vector3.forward * dist;

            // 가까이 볼 때는 벽을 뚫지 않게 앞으로 당긴다
            if (m_Zoom < 0.3f && Physics.SphereCast(focus, 0.2f, pos - focus, out var hit, dist, Layers.ShotMask, QueryTriggerInteraction.Ignore))
                pos = focus + (pos - focus).normalized * Mathf.Max(0.5f, hit.distance - 0.1f);

            float gap = Vector3.Distance(focus, pos);
            BlendAim(ref pos, ref rot);
            // 멀리서 볼 때는 가까운 면을 밀어 깊이 눈금을 아낀다: 그대로 두면 1mm 남짓 띄워 겹친 보도블록과 차선이 번쩍인다
            if (!m_Lens) Camera.nearClipPlane = Mathf.Max(k_Near, gap * 0.08f);

            // 흔들림: 부드러운 잡음으로 위치와 기울기를 흔든다 (세기의 제곱이라 약한 흔들림은 아주 작다)
            var shakeRot = rot;
            if (Time.timeScale > 0f && (m_Shake > 0f || m_Kick.sqrMagnitude > 1e-6f))
            {
                // 1인칭에서는 조준점이 크게 벗어나지 않게 흔들림을 줄이고, 확대한 만큼 더 줄인다
                float calm = Mathf.Lerp(1f, 0.2f / Magnification, m_AimBlend);
                float tr = m_Shake * m_Shake * calm;
                float tt = Time.time * 22f;
                var n = new Vector3(Mathf.PerlinNoise(m_ShakeSeed, tt) - 0.5f, Mathf.PerlinNoise(m_ShakeSeed + 7.1f, tt) - 0.5f, Mathf.PerlinNoise(m_ShakeSeed + 13.7f, tt) - 0.5f) * 2f;
                pos += (rot * new Vector3(n.x, n.y, 0f)) * tr * 0.5f + m_Kick * calm;
                shakeRot = rot * Quaternion.Euler(n.y * tr * 1.5f, n.x * tr * 1.5f, n.z * tr * 3f);
                m_Shake = Mathf.MoveTowards(m_Shake, 0f, dt * 1.6f);
                m_Kick = Vector3.Lerp(m_Kick, Vector3.zero, 1f - Mathf.Exp(-dt * 14f));
            }

            transform.SetPositionAndRotation(pos, shakeRot);
            UpdateOcclusion(pos);
        }

        void UpdateOcclusion(Vector3 camPos)
        {
            m_ThisFrame.Clear();
            Vector3 head = Target.position + Vector3.up * 1.3f;
            Vector3 dir = head - camPos;
            float len = dir.magnitude;
            // 1인칭에서는 벽과 지붕을 감추지 않는다
            bool eye = m_AimBlend > 0.6f;
            if (m_Zoom >= 0.3f && !eye)
            {
                int n = Physics.SphereCastNonAlloc(camPos, 0.6f, dir / len, s_Hits, len - 0.4f, Layers.ShotMask, QueryTriggerInteraction.Ignore);
                for (int i = 0; i < n; i++)
                {
                    var occ = s_Hits[i].collider.GetComponentInParent<Occluder>();
                    if (occ != null && occ.GetComponent<Roof>() == null) m_ThisFrame.Add(occ);
                }
            }

            foreach (var roof in Roof.All)
            {
                bool hide = !eye && roof.Contains(Target.position);
                if (!hide && !eye && m_Zoom >= 0.3f)
                {
                    var ray = new Ray(camPos, dir / len);
                    if (roof.Area.IntersectRay(ray, out float d) && d < len) hide = true;
                    // 높은 건물 바로 뒤에 서면 머리는 보여도 몸이 지붕에 가린다: 발까지도 본다
                    Vector3 low = Target.position + Vector3.up * 0.1f - camPos;
                    if (!hide && roof.Area.IntersectRay(new Ray(camPos, low.normalized), out d) && d < low.magnitude) hide = true;
                }
                if (m_Zoom < 0.3f && !roof.Contains(Target.position)) hide = false;
                roof.SetHidden(hide);
            }

            foreach (var o in m_Hidden)
                if (o != null && !m_ThisFrame.Contains(o)) o.SetHidden(false);
            foreach (var o in m_ThisFrame) o.SetHidden(true);
            m_Hidden.Clear();
            foreach (var o in m_ThisFrame) m_Hidden.Add(o);
        }
    }
}
