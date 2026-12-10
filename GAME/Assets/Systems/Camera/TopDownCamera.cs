using System.Collections.Generic;
using UnityEngine;

namespace Dollcov.Game
{
    /// <summary>
    /// 위에서 내려다보는 3인칭 카메라.
    /// Q/E: 45도씩 회전, 마우스 가운데 버튼 끌기: 자유 회전, 휠: 확대·축소.
    /// 최대로 당기면 캐릭터 어깨 너머 근접 시점이 된다.
    /// </summary>
    public class TopDownCamera : MonoBehaviour
    {
        public Transform Target;
        public bool InputEnabled = true;
        /// <summary>조준 방향으로 시선을 미는 거리 (주인공이 매 프레임 정한다).</summary>
        public Vector3 LookAhead;
        Vector3 m_LookAhead;

        public Camera Camera { get; private set; }

        float m_Yaw = 45f;
        float m_TargetYaw = 45f;
        float m_Zoom = 0.64f;
        float m_TargetZoom = 0.64f;
        Vector3 m_Pivot;
        Vector3 m_PivotVel;
        float m_Shake;

        readonly HashSet<Occluder> m_Hidden = new HashSet<Occluder>();
        readonly HashSet<Occluder> m_ThisFrame = new HashSet<Occluder>();
        static readonly RaycastHit[] s_Hits = new RaycastHit[32];

        /// <summary>0 = 가장 가까움, 1 = 가장 멂.</summary>
        public float Zoom => m_Zoom;

        public Vector3 FlatForward
        {
            get { var f = Quaternion.Euler(0, m_Yaw, 0) * Vector3.forward; return f; }
        }

        public Vector3 FlatRight
        {
            get { var r = Quaternion.Euler(0, m_Yaw, 0) * Vector3.right; return r; }
        }

        void Awake()
        {
            Camera = GetComponent<Camera>();
        }

        public void SnapTo(float yaw)
        {
            m_Yaw = m_TargetYaw = Mathf.Round(yaw / 45f) * 45f;
            if (Target != null) m_Pivot = Target.position;
            m_PivotVel = Vector3.zero;
            LateUpdate();
        }

        public void Shake(float amount) => m_Shake = Mathf.Max(m_Shake, amount * GameSettings.ScreenShake);

        void LateUpdate()
        {
            if (Target == null) return;
            float dt = Time.unscaledDeltaTime;

            if (InputEnabled && Time.timeScale > 0f)
            {
                if (GameInput.RotateLeft) m_TargetYaw += 45f;
                if (GameInput.RotateRight) m_TargetYaw -= 45f;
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

            if (m_Shake > 0f)
            {
                pos += Random.insideUnitSphere * m_Shake * 0.15f;
                m_Shake = Mathf.MoveTowards(m_Shake, 0f, dt * 2.5f);
            }

            transform.SetPositionAndRotation(pos, rot);
            UpdateOcclusion(pos);
        }

        void UpdateOcclusion(Vector3 camPos)
        {
            m_ThisFrame.Clear();
            Vector3 head = Target.position + Vector3.up * 1.3f;
            Vector3 dir = head - camPos;
            float len = dir.magnitude;
            if (m_Zoom >= 0.3f)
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
                bool hide = roof.Contains(Target.position);
                if (!hide && m_Zoom >= 0.3f)
                {
                    var ray = new Ray(camPos, dir / len);
                    if (roof.Area.IntersectRay(ray, out float d) && d < len) hide = true;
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
