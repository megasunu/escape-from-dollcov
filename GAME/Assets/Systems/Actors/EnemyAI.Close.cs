using Dollcov.Core.Enemies;
using Dollcov.Core.Items;
using UnityEngine;
using UnityEngine.AI;

namespace Dollcov.Game
{
    /// <summary>
    /// 주인공 코앞에서의 거리. 길찾기는 주인공을 비켜 가지 않아, 마지막으로 본 자리로 가거나 물러날 곳이 벽에 막혀
    /// 길이 주인공 쪽으로 나면 몸이 닿을 만큼 붙어 섰다. 셈은 규칙 쪽 <see cref="CloseQuarters"/> 가 한다.
    /// </summary>
    public partial class EnemyAI
    {
        static readonly float[] s_Room = new float[CloseQuarters.Ways];
        bool m_Backing, m_BackRoom;
        int m_BackWay = -1;
        float m_NextBackPick;
        /// <summary>이번 프레임에 물러나거나 비켜 가는 빠르기 (걷는 모습용).</summary>
        Vector3 m_BackStep;

        void KeepDistance(float dt)
        {
            m_BackStep = Vector3.zero;
            var player = RaidWorld.Current != null ? RaidWorld.Current.Player : null;
            bool close = false;
            if (player != null && !player.IsDead && m_Agent.isOnNavMesh && m_DodgeUntil <= 0f)
            {
                var to = player.transform.position - transform.position;
                if (Mathf.Abs(to.y) <= 1.2f)
                {
                    to.y = 0f;
                    float d = to.magnitude;
                    var toward = d > 0.02f ? to / d : -transform.right;
                    if (Current != State.Combat || !m_TargetVisible) PassBy(player, toward, d, dt);
                    else if (m_Target == player && m_Gun != null && Kind != EnemyKind.Rusher && Kind != EnemyKind.Bomber)
                        close = HoldOff(toward, d, dt);
                }
            }
            if (!close) { m_Backing = false; m_BackWay = -1; m_NextBackPick = 0f; }
        }

        /// <summary>맞서는 중: 지킬 거리 안으로는 들어가지 않고, 이미 안이면 뒷걸음친다. 물러나는 중이면 true.</summary>
        bool HoldOff(Vector3 toward, float d, float dt)
        {
            if (d > CloseQuarters.GunHold + 0.2f) return false;
            var melee = MeleeLogic.ForKey(m_Weapon, m_MeleeItem);
            float hold = CloseQuarters.Hold(melee != null ? melee.Range : 0f);
            BlockInward(toward, d, hold, dt);
            bool was = m_Backing;
            m_Backing = CloseQuarters.Backing(was, d, hold);
            if (!m_Backing) return false;
            if (!was && m_HasCover)
            {
                // 상대가 코앞이면 엄폐는 소용이 없다 (붙들고 있으면 물러났다 돌아오기를 되풀이한다)
                ReleaseCover();
                m_NextCoverSearch = Time.time + 1f;
                m_NextTactic = 0f;
            }
            if (Time.time >= m_NextBackPick)
            {
                m_NextBackPick = Time.time + 0.3f;
                for (int i = 0; i < s_Room.Length; i++) s_Room[i] = RoomTo(WayDir(toward, i));
                int pick = CloseQuarters.PickWay(s_Room, m_BackWay);
                m_BackRoom = pick >= 0;
                if (m_BackRoom) m_BackWay = pick; // 막혀도 앞서 가던 쪽은 기억한다
            }
            // 이미 제 길로 물러나는 중이면 더 밀지 않는다
            if (!m_BackRoom || Vector3.Dot(m_Agent.velocity, toward) < -1f) return true;
            Step(WayDir(toward, m_BackWay), CloseQuarters.StepSpeed, dt);
            return true;
        }

        /// <summary>알아차리지 못했거나 보이지 않을 때: 걸어가다 부딪치면 옆으로 비켜 간다. 서 있거나 앉아 있으면 그대로 둔다.</summary>
        void PassBy(Actor player, Vector3 toward, float d, float dt)
        {
            if (d > CloseQuarters.PassGap || !m_HasDest) return;
            if (!Ballistics.ClearLine(ChestPosition, player.ChestPosition)) return; // 벽 너머
            if (FlatDist(m_Dest, player.transform.position) < CloseQuarters.PassGap + 0.2f && m_Act == LifeAct.None)
            {
                // 가려던 자리에 주인공이 서 있다: 다 온 것으로 친다
                if (Current == State.Investigate) EnterSearch(); else StopMoving();
                return;
            }
            var ahead = m_Agent.velocity;
            ahead.y = 0f;
            if (!BlockInward(toward, d, CloseQuarters.PassGap, dt)) return;
            var side = Vector3.Cross(Vector3.up, toward);
            float right = RoomTo(side), left = RoomTo(-side);
            if (Mathf.Max(right, left) < CloseQuarters.MinRoom) return;
            // 가던 쪽에 가까운 옆으로, 그쪽이 막혔으면 반대로
            bool goRight = Vector3.Dot(ahead, side) >= 0f ? right >= CloseQuarters.MinRoom : left < CloseQuarters.MinRoom;
            Step(goRight ? side : -side, 1.2f, dt);
        }

        /// <summary>주인공 쪽으로 가는 빠르기를 없앤다. 막았으면 true (계속 막히면 CheckStuck 이 그 길을 버린다).</summary>
        bool BlockInward(Vector3 toward, float d, float hold, float dt)
        {
            var v = m_Agent.velocity;
            var flat = ToFlat(v);
            var kept = CloseQuarters.Block(flat, ToFlat(toward), d, hold);
            if (kept.X == flat.X && kept.Z == flat.Z) return false;
            m_Agent.velocity = new Vector3(kept.X, v.y, kept.Z);
            return true;
        }

        static Vector3 WayDir(Vector3 toward, int way)
        {
            var f = CloseQuarters.Way(new Flat(-toward.x, -toward.z), way);
            return new Vector3(f.X, 0f, f.Z);
        }

        /// <summary>그쪽으로 걸어갈 수 있는 길이 (벽과 다른 몸까지).</summary>
        float RoomTo(Vector3 dir)
        {
            var from = transform.position;
            float room = CloseQuarters.Probe;
            if (NavMesh.Raycast(from, from + dir * room, out var hit, NavMesh.AllAreas)) room = hit.distance;
            foreach (var a in All)
            {
                if (a == null || a == this || a.IsDead) continue;
                var to = a.transform.position - from;
                if (Mathf.Abs(to.y) > 1.2f) continue;
                to.y = 0f;
                float along = Vector3.Dot(to, dir);
                if (along > 0f && along - 0.6f < room && (to - dir * along).sqrMagnitude < 0.6f * 0.6f) room = Mathf.Max(0f, along - 0.6f);
            }
            return room;
        }

        void Step(Vector3 dir, float speed, float dt)
        {
            m_BackStep = dir * speed;
            m_Agent.Move(m_BackStep * dt);
        }
    }
}
