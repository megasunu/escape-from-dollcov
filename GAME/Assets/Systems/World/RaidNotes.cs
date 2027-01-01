using System.Collections.Generic;
using Dollcov.Core.Progress;
using UnityEngine;

namespace Dollcov.Game
{
    /// <summary>
    /// 전장에 놓인 쪽지. 충돌체가 없어 길과 상자, 총알을 막지 않고, 판의 난수도 쓰지 않는다.
    /// </summary>
    public partial class RaidWorld
    {
        /// <summary>이 지도에 놓은 쪽지들.</summary>
        public readonly List<NoteSheet> Notes = new List<NoteSheet>();

        /// <summary>바닥의 쪽지 위에 낙엽이나 살림이 겹치지 않게 그 자리를 비워 둔다.</summary>
        void KeepNotesClear(MapPlan plan)
        {
            foreach (var n in NoteDatabase.OfMap(Map.Id))
            {
                var s = NoteLogic.SpotOf(plan, n);
                if (s.OnFloor) Busy(s.X, s.Z, 0.4f);
            }
        }

        /// <summary>풀밭을 깔기 바로 앞에 부른다 (바닥의 쪽지 둘레는 긴 풀을 비운다). 길을 미리 지을 때는 보이지 않으니 건너뛴다.</summary>
        void PlaceNotes()
        {
            if (Map.Plan == null || !Application.isPlaying) return;
            var notes = NoteDatabase.OfMap(Map.Id);
            if (notes.Count == 0) return;
            Physics.SyncTransforms();
            foreach (var n in notes)
            {
                var s = NoteLogic.SpotOf(Map.Plan, n);
                var at = new Vector3(s.X, s.Y, s.Z);
                if (s.OnFloor)
                {
                    at = Uncovered(at);
                    m_Worn.Add(new Vector3(at.x, 0.7f, at.z));
                }
                Notes.Add(NoteSheet.Create(transform, this, n, at, s.Yaw, s.Look));
            }
        }

        /// <summary>설계도에 없는 소품(쓰레기봉투, 화분)이 바닥의 쪽지를 덮었으면 바로 곁의 빈 자리로 옮긴다.</summary>
        Vector3 Uncovered(Vector3 at)
        {
            bool Free(Vector3 p) => !Physics.CheckBox(p + Vector3.up * 0.4f, new Vector3(0.2f, 0.25f, 0.2f), Quaternion.identity, Layers.ShotMask, QueryTriggerInteraction.Ignore);
            if (Free(at)) return at;
            for (float r = 0.4f; r < 1.3f; r += 0.4f)
                for (int k = 0; k < 8; k++)
                {
                    var p = at + Quaternion.Euler(0, k * 45f, 0) * Vector3.forward * r;
                    if (Free(p) && !Map.Plan.Hits(p.x, p.z, 0.2f)) return p;
                }
            return at;
        }
    }

    /// <summary>쪽지 한 장의 모습: 받침 종이와 글줄이 있는 흰 종이. 읽은 것은 흐리고, 안 읽은 것 위에는 작은 표식이 뜬다.</summary>
    public sealed class NoteSheet : MonoBehaviour
    {
        /// <summary>표식이 보이는 거리 (m).</summary>
        const float MarkerRange = 11f;

        static readonly Color s_Back = new Color(0.5f, 0.33f, 0.2f), s_Paper = new Color(0.95f, 0.92f, 0.82f), s_Ink = new Color(0.25f, 0.24f, 0.28f),
            s_BackRead = new Color(0.34f, 0.3f, 0.27f), s_PaperRead = new Color(0.55f, 0.54f, 0.51f), s_InkRead = new Color(0.43f, 0.42f, 0.42f);
        static Material s_Mark;

        public RaidNote Note { get; private set; }
        RaidWorld m_World;
        float m_Look;
        Renderer m_Back, m_Paper;
        readonly List<Renderer> m_Lines = new List<Renderer>();
        Transform m_Marker;
        bool m_Dim;

        public static NoteSheet Create(Transform parent, RaidWorld world, RaidNote note, Vector3 at, float yaw, float look)
        {
            var go = new GameObject("쪽지 " + note.Title);
            go.transform.SetParent(parent, false);
            go.transform.SetPositionAndRotation(at, Quaternion.Euler(0, yaw, 0));
            var s = go.AddComponent<NoteSheet>();
            s.Note = note;
            s.m_World = world;
            s.m_Look = look;
            Renderer Box(float x, float y, float z, float w, float h, float d, Color c)
            {
                var r = Prim.Box(go.transform, new Vector3(x, y, z), new Vector3(w, h, d), c, false, "종이").GetComponent<Renderer>();
                r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                return r;
            }
            s.m_Back = Box(0, 0.005f, 0, 0.27f, 0.01f, 0.36f, s_Back);
            s.m_Paper = Box(0, 0.014f, 0, 0.23f, 0.008f, 0.32f, s_Paper);
            for (int k = 0; k < 5; k++)
            {
                float w = k == 0 ? 0.1f : k == 4 ? 0.12f : 0.18f;
                s.m_Lines.Add(Box(-0.09f + w * 0.5f, 0.0195f, 0.11f - k * 0.05f, w, 0.003f, 0.014f, s_Ink));
            }
            return s;
        }

        /// <summary>읽었으면 흐리게, 안 읽었으면 또렷하게.</summary>
        public void Show(bool read)
        {
            if (read == m_Dim) return;
            m_Dim = read;
            m_Back.sharedMaterial = Mats.Get(read ? s_BackRead : s_Back);
            m_Paper.sharedMaterial = Mats.Get(read ? s_PaperRead : s_Paper);
            foreach (var l in m_Lines) l.sharedMaterial = Mats.Get(read ? s_InkRead : s_Ink);
        }

        /// <summary>그 자리에 선 사람의 눈에서 쪽지까지 벽이나 물건에 가리지 않는지. 쪽지에 바싹 붙은 것은 가리는 것으로 치지 않는다.</summary>
        public bool VisibleFrom(Vector3 feet)
        {
            var at = transform.position;
            var target = new Vector3(at.x, m_Look, at.z);
            return !Physics.Linecast(feet + Vector3.up * NoteLogic.Eye, target, out var hit, Layers.ShotMask, QueryTriggerInteraction.Ignore) || (hit.point - target).sqrMagnitude < 0.2f * 0.2f;
        }

        void Update()
        {
            var player = m_World != null ? m_World.Player : null;
            bool near = player != null && !player.IsDead && !m_Dim && (player.transform.position - transform.position).sqrMagnitude < MarkerRange * MarkerRange;
            if (!near)
            {
                if (m_Marker != null && m_Marker.gameObject.activeSelf) m_Marker.gameObject.SetActive(false);
                return;
            }
            if (m_Marker == null)
            {
                // 상자의 노란 네모와 헷갈리지 않게 얇고 푸른 종이 모양
                if (s_Mark == null) s_Mark = new Material(Mats.Unlit) { color = new Color(0.62f, 0.86f, 1f, 0.95f) };
                var go = Prim.Box(transform, Vector3.zero, new Vector3(0.13f, 0.18f, 0.02f), Color.white, false, "쪽지 표식");
                var r = go.GetComponent<Renderer>();
                r.sharedMaterial = s_Mark;
                r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                m_Marker = go.transform;
            }
            if (!m_Marker.gameObject.activeSelf) m_Marker.gameObject.SetActive(true);
            float t = Time.time * 2f + transform.position.x;
            m_Marker.SetPositionAndRotation(transform.position + Vector3.up * (0.6f + Mathf.Sin(t) * 0.05f), Quaternion.Euler(0, Time.time * 70f, 12f));
        }
    }
}
