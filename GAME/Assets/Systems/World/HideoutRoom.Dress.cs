using System.Collections.Generic;
using Dollcov.Core.Profile;
using Dollcov.Core.Progress;
using UnityEngine;

namespace Dollcov.Game
{
    /// <summary>
    /// 배경 방 짓기와 다시 짓기, 놓은 가구 그리기. 거처 등급이나 놓은 가구가 바뀌면 새 방을 숨긴 채
    /// 여러 장면에 나눠 짓고, 다 지은 순간 옛 방과 바꾼다 (화면이 멈추거나 비지 않는다).
    /// </summary>
    public partial class HideoutRoom
    {
        /// <summary>작업대와 총 진열대의 가운데.</summary>
        const float BenchX = 2.16f;
        /// <summary>바뀐 것을 살피는 간격, 바뀐 뒤 기다리는 시간 (가구를 잇달아 옮길 때마다 짓지 않게).</summary>
        const float CheckEvery = 0.25f, Settle = 0.3f;
        /// <summary>다시 지을 때 한 장면에 쓰는 시간(초).</summary>
        const float StepBudget = 0.003f;

        /// <summary>지은 방 하나와 그것이 가진 그물·재질.</summary>
        sealed class Built
        {
            public string Key;
            public GameObject Root;
            public Light Lamp, Bench;
            public readonly List<Mesh> Meshes = new List<Mesh>();
            public readonly List<Material> Mats = new List<Material>();

            public void Dispose()
            {
                if (Root != null) { Root.SetActive(false); Destroy(Root); }
                foreach (var m in Meshes) if (m != null) Destroy(m);
                foreach (var m in Mats) if (m != null) Destroy(m);
            }
        }

        System.Func<PlayerProfile> m_Profile;
        Built m_Now, m_Next;
        IEnumerator<float> m_Steps;
        BackdropPlan m_Plan, m_Want;
        BackdropStyle m_S;
        Color m_LampCol;
        Vector3 m_LampPos;
        float m_CheckAt, m_WantSince;

        /// <summary>방을 만들어 root 아래에 둔다. profile 은 지금 저장을 주는 함수 (처음부터 다시 하면 저장이 바뀐다).</summary>
        public static HideoutRoom Build(Transform root, System.Func<PlayerProfile> profile)
        {
            var r = root.gameObject.AddComponent<HideoutRoom>();
            r.m_Profile = profile;
            r.Begin(HideoutBackdrop.Plan(profile()));
            while (r.m_Steps.MoveNext()) { }
            r.Finish();
            return r;
        }

        void Begin(BackdropPlan plan)
        {
            m_Steps?.Dispose();
            m_Next?.Dispose();
            m_Want = null;
            m_Next = new Built { Key = plan.Key, Root = new GameObject("방") };
            m_Next.Root.SetActive(false);
            m_Next.Root.transform.SetParent(transform, false);
            m_Steps = Make(plan).GetEnumerator();
        }

        void Finish()
        {
            m_Steps = null;
            m_Now?.Dispose();
            m_Now = m_Next;
            m_Next = null;
            CollectWalls();
            Apply();
            m_Now.Root.SetActive(true);
        }

        void Update()
        {
            if (GameSettings.Graphics != m_Gfx) Apply();
            Watch();
            if (m_Steps == null) return;
            float t = Time.realtimeSinceStartup;
            do
            {
                if (!m_Steps.MoveNext()) { Finish(); return; }
            }
            while (Time.realtimeSinceStartup - t < StepBudget);
        }

        /// <summary>거처 등급이나 놓은 가구가 바뀌었는지 가끔 살핀다.</summary>
        void Watch()
        {
            float now = Time.unscaledTime;
            if (now < m_CheckAt) return;
            m_CheckAt = now + CheckEvery;
            var plan = HideoutBackdrop.Plan(m_Profile());
            if (plan.Key == (m_Next ?? m_Now).Key) { m_Want = null; return; }
            if (m_Want == null || m_Want.Key != plan.Key) { m_Want = plan; m_WantSince = now; }
            else if (now - m_WantSince >= Settle) Begin(plan);
        }

        void OnDestroy()
        {
            m_Steps?.Dispose();
            m_Now?.Dispose();
            m_Next?.Dispose();
            if (m_ShotMat != null) Destroy(m_ShotMat);
        }

        /// <summary>방 하나를 조금씩 짓는다. 부분마다 난수를 새로 뿌려, 한 가구를 바꿔도 나머지 모양은 그대로다.</summary>
        IEnumerable<float> Make(BackdropPlan plan)
        {
            m_Plan = plan;
            m_S = plan.Style;
            m_LampCol = Mats.Hex(m_S.LampColor);
            k = new PropKit(m_Next.Root.transform);
            m_Glow = new SurfMesh();
            m_Halo = new GlowMesh();
            m_Pool = new GlowMesh();
            m_NoCols = new MeshBatch();

            // 놓은 가구가 차지한 자리에는 원래 있던 것을 두지 않는다
            int seed = 20240611;
            foreach (var (slot, draw) in new (BackdropSlot?, System.Action)[]
            {
                (null, Shell), (null, Window), (null, GunWall), (null, Crates), (null, CorkBoard), (null, Pendants),
                (BackdropSlot.Shelf, Shelf), (BackdropSlot.Bench, Workbench), (BackdropSlot.Bed, Bed), (BackdropSlot.Chair, Armchair),
                (BackdropSlot.Table, SideTable), (BackdropSlot.Rug, Rug), (BackdropSlot.Lamp, FloorLamp), (null, StringLights),
            })
            {
                seed += 101;
                if (slot.HasValue && plan.At(slot.Value) != null) continue;
                m_Rng = new System.Random(seed);
                draw();
                yield return 0f;
            }
            foreach (var p in plan.Pieces)
            {
                Piece(p);
                yield return 0f;
            }
            foreach (float f in k.BakeSteps(m_Next.Meshes)) yield return f;
            BakeGlow();
            MakeLights();
            m_NoCols = null;
        }

        // ── 놓은 가구 ──────────────────────────

        /// <summary>가구 하나를 정해진 자리에. 모양은 걸어 다니는 은신처와 같다 (충돌체는 쓰지 않는다).</summary>
        void Piece(BackdropPiece p)
        {
            var face = new Vector3(p.Place.FaceX, 0, p.Place.FaceZ);
            if (p.Kind == BackdropKind.Curtain)
            {
                // 창 양옆에 한 폭씩, 창틀 위까지 올려 단다
                foreach (float side in new[] { -1f, 1f })
                    Draw(p, new Vector3(WinX + side * (WinW * 0.5f + 0.16f), 0.17f, ZB + 0.12f), face, 0.36f, 0.18f);
                return;
            }
            // 자리보다 얕은 가구는 벽 쪽으로 붙인다
            var at = new Vector3(p.Place.X, 0, p.Place.Z) - face * ((p.Place.MaxD - p.D) * 0.5f);
            // 깃대는 모양의 한쪽 끝에 있어 천까지 자리 안에 들어오게 옮긴다
            if (p.Kind == BackdropKind.Flag) at += Quaternion.LookRotation(-face) * new Vector3(-0.38f, 0, 0);
            if (p.Kind != BackdropKind.Lamp || p.Place.Slot != BackdropSlot.Lamp) { Draw(p, at, face, p.W, p.D); }
            else
            {
                // 등: 갓이 안쪽 빛을 가로막지 않게 그림자를 끄고, 켜진 갓을 덧그린다
                k.Shadow = false;
                Draw(p, at, face, p.W, p.D);
                k.Shadow = true;
                var c = Color.Lerp(p.Item.Color != 0 ? Mats.Hex(p.Item.Color) : m_LampCol, m_LampCol, 0.5f);
                m_Glow.Cyl(at + Vector3.up * 1.38f, Quaternion.identity, 0.24f, 0.215f, 0.135f, 14, c, 1f);
                LampGlow(at + Vector3.up * 1.4f);
            }
            if (p.Kind == BackdropKind.Bench) DeskLamp(0.9f);
            if (p.Kind == BackdropKind.Stove)
                // 난로 불빛은 앞 바닥에만 옅게
                m_Pool.Quad(at + new Vector3(0, 0.011f, 0) + face * 0.6f, Vector3.right * 0.6f, Vector3.forward * 0.4f, new Color(1f, 0.55f, 0.25f, 0.5f));
        }

        void Draw(BackdropPiece p, Vector3 at, Vector3 face, float w, float d)
            => HideoutProps.Furniture(k, m_NoCols, p.Item, new HideoutProps.Frame
            {
                // 모양은 틀보다 0.12 작게 그려진다
                Origin = at, Rot = Quaternion.LookRotation(-face, Vector3.up), Width = w + 0.12f, Depth = d + 0.12f,
            });

        /// <summary>충돌체를 받아 두기만 하고 굽지 않는 통. 지을 때마다 새로 쓴다 (한 통을 이어 쓰면 다시 꾸밀 때마다 쌓인다).</summary>
        MeshBatch m_NoCols;

        // ── 빛 ────────────────────────────────

        /// <summary>바닥 등의 빛무리·빛 웅덩이와 진짜 조명 자리.</summary>
        void LampGlow(Vector3 shade)
        {
            m_Halo.Quad(shade + new Vector3(0, -0.02f, 0.3f), Vector3.right * 0.85f, Vector3.up * 0.8f, new Color(m_LampCol.r, m_LampCol.g, m_LampCol.b, 0.75f));
            m_Pool.Quad(new Vector3(shade.x, 0.01f, shade.z + 0.3f), Vector3.right * 1.6f, Vector3.forward * 1.4f, new Color(m_LampCol.r, m_LampCol.g, m_LampCol.b, 0.55f));
            m_LampPos = shade + Vector3.down * 0.05f;
        }

        /// <summary>높은 등급: 천장에서 내린 갓등. 화면 가운데(인형과 판의 글 뒤)는 피한다.</summary>
        void Pendants()
        {
            for (int i = 0; i < m_S.Pendants; i++)
            {
                var p = new Vector3(i == 0 ? -1.95f : 2.05f, 2.05f, -0.9f);
                k.Shadow = false;
                k.Cyl(new Vector3(p.x, (p.y + CH) * 0.5f, p.z), Quaternion.identity, CH - p.y, 0.008f, 0.008f, 4, Gun, Surf.Plaster, 0f);
                k.Cyl(p + Vector3.up * 0.05f, Quaternion.identity, 0.14f, 0.17f, 0.05f, 14, Mats.Hex(m_S.Cloth), Surf.Plaster, 0.2f);
                k.Shadow = true;
                m_Glow.Cyl(p + Vector3.down * 0.025f, Quaternion.identity, 0.015f, 0.155f, 0.155f, 14, new Color(1f, 0.82f, 0.55f), 1f, null, true);
                m_Halo.Quad(p + new Vector3(0, -0.06f, 0.2f), Vector3.right * 0.38f, Vector3.up * 0.3f, new Color(m_LampCol.r, m_LampCol.g, m_LampCol.b, 0.6f));
            }
        }
    }
}
