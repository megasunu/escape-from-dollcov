using Dollcov.Core.Profile;
using UnityEngine;

namespace Dollcov.Game
{
    /// <summary>
    /// 은신처를 걸어 다니는 내 인형. 출격과 같은 이동 조작(이동·달리기·천천히 걷기)을 쓰지만
    /// 체력·무게·사격 같은 출격 규칙은 없다.
    /// </summary>
    [RequireComponent(typeof(CharacterController))]
    public class HideoutWalker : MonoBehaviour
    {
        const float WalkSpeed = 3.6f;
        const float SprintSpeed = 5.9f;
        const float SlowSpeed = 1.7f;

        public TopDownCamera Cam;
        public bool InputBlocked;
        public DollVisual Visual { get; private set; }

        CharacterController m_Cc;
        Vector3 m_Velocity;
        float m_VerticalVelocity;
        float m_StepTimer;

        public static HideoutWalker Spawn(Transform parent, Vector3 position, float yaw, PlayerProfile profile)
        {
            var go = new GameObject("걷는 인형");
            go.layer = Layers.IgnoreRaycast;
            go.transform.SetParent(parent, false);
            go.transform.SetPositionAndRotation(position, Quaternion.Euler(0, yaw, 0));
            var cc = go.AddComponent<CharacterController>();
            cc.center = new Vector3(0, 0.85f, 0);
            cc.height = 1.7f;
            cc.radius = 0.28f;
            cc.stepOffset = 0.35f;
            cc.slopeLimit = 50f;
            var w = go.AddComponent<HideoutWalker>();
            w.m_Cc = cc;
            Sfx.Ears = go.transform;
            w.Visual = DollVisual.Build(go.transform, null, profile.Body, DollVisual.PlayerPalette(profile.OutfitColorIndex, profile.Wear));
            foreach (var hb in w.Visual.Hitboxes) hb.GetComponent<Collider>().enabled = false;
            w.Visual.SetWeapon(null);
            var lo = profile.Loadout;
            w.Visual.SetWorn(lo.Get(EquipSlot.Backpack)?.Def, lo.Get(EquipSlot.Armor)?.Def, lo.Get(EquipSlot.Helmet)?.Def, lo.Get(EquipSlot.Boots)?.Def);
            return w;
        }

        /// <summary>순간 이동 (층을 옮길 때).</summary>
        public void Teleport(Vector3 pos, float yaw)
        {
            m_Cc.enabled = false;
            transform.SetPositionAndRotation(pos, Quaternion.Euler(0, yaw, 0));
            m_Cc.enabled = true;
            m_Velocity = Vector3.zero;
            m_VerticalVelocity = 0f;
        }

        void Update()
        {
            float dt = Time.deltaTime;
            Vector2 input = InputBlocked ? Vector2.zero : GameInput.Move;
            Vector3 fwd = Cam != null ? Cam.FlatForward : Vector3.forward;
            Vector3 right = Cam != null ? Cam.FlatRight : Vector3.right;
            Vector3 dir = fwd * input.y + right * input.x;
            bool moving = input.sqrMagnitude > 0.01f;
            bool sprint = !InputBlocked && GameInput.Sprint && moving;
            bool slow = !InputBlocked && GameInput.Walk;
            float speed = sprint ? SprintSpeed : slow ? SlowSpeed : WalkSpeed;

            m_Velocity = Vector3.MoveTowards(m_Velocity, dir * speed, dt * 30f);
            if (m_Cc.isGrounded && m_VerticalVelocity < 0) m_VerticalVelocity = -2f;
            m_VerticalVelocity += Physics.gravity.y * dt;
            m_Cc.Move((m_Velocity + Vector3.up * m_VerticalVelocity) * dt);

            var flat = new Vector3(m_Velocity.x, 0, m_Velocity.z);
            float horizontal = flat.magnitude;
            if (horizontal > 0.2f)
            {
                var want = Quaternion.LookRotation(flat / horizontal, Vector3.up);
                transform.rotation = Quaternion.Slerp(transform.rotation, want, 1f - Mathf.Exp(-dt * 12f));
            }
            Visual.SetMoveSpeed(horizontal);

            if (horizontal > 0.5f)
            {
                m_StepTimer -= dt * (horizontal / 3.6f);
                if (m_StepTimer <= 0f)
                {
                    m_StepTimer = 0.38f;
                    Sfx.Footstep(transform.position, sprint ? 0.9f : slow ? 0.25f : 0.5f, true);
                }
            }
        }
    }
}
