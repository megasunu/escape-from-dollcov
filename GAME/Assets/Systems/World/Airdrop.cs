using Dollcov.Core.Items;
using Dollcov.Core.Loot;
using UnityEngine;

namespace Dollcov.Game
{
    /// <summary>
    /// 출격 도중 하늘에서 떨어지는 보급품. 낙하산을 달고 천천히 내려오며, 땅에 닿으면 뒤질 수 있다.
    /// 붉은 연기 기둥이 멀리서도 보이고, 근처 적들이 몰려온다.
    /// </summary>
    public class Airdrop : MonoBehaviour
    {
        const float FallSpeed = 5f;

        public LootContainer Crate { get; private set; }
        public bool Landed { get; private set; }

        Vector3 m_Ground;
        GameObject m_Chute;
        Transform m_Smoke;
        float m_SmokeT;

        public static Airdrop Create(Transform parent, Vector3 ground, System.Random rng, float richness)
        {
            var go = new GameObject("보급품");
            go.transform.SetParent(parent, false);
            go.transform.position = ground + Vector3.up * 45f;
            var a = go.AddComponent<Airdrop>();
            a.m_Ground = ground;

            var leaves = LootShapes.BuildDrop(go.transform);
            if (leaves == null)
            {
                Prim.Box(go.transform, new Vector3(0, 0.45f, 0), new Vector3(1.3f, 0.9f, 1.3f), new Color(0.25f, 0.32f, 0.5f));
                Prim.Box(go.transform, new Vector3(0, 0.45f, 0), new Vector3(1.34f, 0.12f, 1.34f), new Color(0.85f, 0.85f, 0.85f), false);
            }
            a.m_Chute = new GameObject("낙하산");
            a.m_Chute.transform.SetParent(go.transform, false);
            Prim.Make(PrimitiveType.Sphere, a.m_Chute.transform, new Vector3(0, 4.2f, 0), new Vector3(4.5f, 1.4f, 4.5f), new Color(0.9f, 0.45f, 0.2f), false);
            for (int i = 0; i < 4; i++)
            {
                var corner = new Vector3(i < 2 ? -0.6f : 0.6f, 0.9f, i % 2 == 0 ? -0.6f : 0.6f);
                var top = new Vector3(corner.x * 3f, 3.8f, corner.z * 3f);
                var line = Prim.Box(a.m_Chute.transform, (corner + top) / 2f, new Vector3(0.03f, 0.03f, Vector3.Distance(corner, top)), Color.white, false);
                line.transform.localRotation = Quaternion.LookRotation(top - corner);
            }

            var c = go.AddComponent<LootContainer>();
            c.Kind = ContainerKind.Weapons;
            c.DisplayName = "보급품 상자";
            c.m_Leaves = leaves;
            c.Grid = new GridInventory(6, 5, c.DisplayName);
            LootTable.Fill(c.Grid, ContainerKind.Weapons, rng, richness);
            LootTable.Fill(c.Grid, ContainerKind.Medical, rng, richness);
            if (rng.NextDouble() < 0.6) LootTable.Fill(c.Grid, ContainerKind.Safe, rng, richness * 0.7f);
            a.Crate = c;
            return a;
        }

        void Update()
        {
            if (!Landed)
            {
                var p = transform.position;
                p.y = Mathf.MoveTowards(p.y, m_Ground.y, FallSpeed * Time.deltaTime);
                transform.position = p;
                transform.rotation = Quaternion.Euler(0, Time.time * 12f, Mathf.Sin(Time.time * 1.3f) * 4f);
                if (p.y <= m_Ground.y + 0.01f) Land();
            }
            else if (m_Smoke != null)
            {
                // 연기 기둥이 천천히 일렁이다가 1분 뒤 사라진다
                m_SmokeT += Time.deltaTime;
                float s = Mathf.Clamp01(1f - (m_SmokeT - 50f) / 10f);
                m_Smoke.localScale = new Vector3(1.6f + Mathf.Sin(m_SmokeT * 2f) * 0.2f, 14f * s, 1.6f + Mathf.Cos(m_SmokeT * 1.7f) * 0.2f);
                if (s <= 0f) { Destroy(m_Smoke.GetComponent<Renderer>().sharedMaterial); Destroy(m_Smoke.gameObject); m_Smoke = null; }
            }
        }

        void OnDestroy()
        {
            // 연기가 가시기 전에 출격이 끝나면 재질이 남는다
            if (m_Smoke != null) Destroy(m_Smoke.GetComponent<Renderer>().sharedMaterial);
        }

        void Land()
        {
            Landed = true;
            transform.rotation = Quaternion.Euler(0, transform.eulerAngles.y, 0);
            if (m_Chute != null) Destroy(m_Chute);
            gameObject.AddComponent<Occluder>();
            Sfx.Play(Sfx.Crash, transform.position, 1f);

            var smoke = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            Object.DestroyImmediate(smoke.GetComponent<Collider>());
            smoke.name = "연기";
            smoke.transform.SetParent(transform, false);
            smoke.transform.localPosition = new Vector3(0, 14f, 0);
            var mat = new Material(Mats.Unlit) { color = new Color(0.9f, 0.2f, 0.15f, 0.35f) };
            var r = smoke.GetComponent<Renderer>();
            r.sharedMaterial = mat;
            r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            m_Smoke = smoke.transform;

            // 근처 적들이 보급품을 노리고 몰려온다
            foreach (var a in Actor.All)
                if (a is EnemyAI e && !e.IsDead && Vector3.Distance(e.transform.position, transform.position) < 55f)
                    e.Investigate(transform.position + Random.insideUnitSphere * 4f);
        }
    }
}
