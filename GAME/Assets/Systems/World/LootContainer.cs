using System.Collections.Generic;
using Dollcov.Core.Items;
using Dollcov.Core.Loot;
using UnityEngine;

namespace Dollcov.Game
{
    /// <summary>뒤져서 물건을 꺼낼 수 있는 상자, 적 잔해, 떨어진 물건.</summary>
    public class LootContainer : MonoBehaviour
    {
        public static readonly List<LootContainer> All = new List<LootContainer>();

        public ContainerKind Kind;
        public GridInventory Grid;
        public string DisplayName;
        public bool Searched;
        /// <summary>아직 뒤지지 않아 "?"로 보이는 물건 (왼쪽 위부터 하나씩 드러난다).</summary>
        public readonly List<ItemInstance> Unrevealed = new List<ItemInstance>();
        /// <summary>지금 뒤지는 물건의 진행 시간(초). 창을 닫으면 멈췄다가 다시 열면 이어진다.</summary>
        public float RevealTimer;

        /// <summary>처음 열 때 부르면 안의 물건을 모두 가린다.</summary>
        public void BeginSearch()
        {
            if (Searched) return;
            Searched = true;
            Unrevealed.Clear();
            Unrevealed.AddRange(Grid.Items);
            Unrevealed.Sort((a, b) => a.Y != b.Y ? a.Y.CompareTo(b.Y) : a.X.CompareTo(b.X));
            RevealTimer = 0f;
        }

        /// <summary>물건 하나를 뒤지는 데 걸리는 시간. 귀한 것일수록 오래 걸린다.</summary>
        public static float SearchTime(ItemInstance it)
        {
            switch (it.Def.Tier)
            {
                case ItemTier.T1: return 0.45f;
                case ItemTier.T2: return 0.75f;
                case ItemTier.T3: return 1.15f;
                default: return (int)it.Def.Tier > 3 ? 1.6f : 0.45f;
            }
        }

        /// <summary>뒤지기를 dt초 진행한다. 드러난 물건이 있으면 돌려준다.</summary>
        public ItemInstance TickSearch(float dt)
        {
            Unrevealed.RemoveAll(x => x.Owner != Grid);
            if (Unrevealed.Count == 0) return null;
            RevealTimer += dt;
            var it = Unrevealed[0];
            if (RevealTimer < SearchTime(it)) return null;
            RevealTimer = 0f;
            Unrevealed.RemoveAt(0);
            return it;
        }

        /// <summary>-1: 보임, 0: 기다리는 중, 0~1: 지금 뒤지는 중.</summary>
        public float HiddenState(ItemInstance it)
        {
            int i = Unrevealed.IndexOf(it);
            if (i < 0) return -1f;
            if (i > 0) return 0f;
            return Mathf.Clamp(RevealTimer / SearchTime(it), 0.01f, 1f);
        }
        /// <summary>비면 저절로 사라지는지 (떨어진 물건).</summary>
        public bool RemoveWhenEmpty;
        /// <summary>열려면 필요한 열쇠. 없으면 잠기지 않은 상자.</summary>
        public string RequiredKey;
        public bool Locked => !string.IsNullOrEmpty(RequiredKey);

        void OnEnable() => All.Add(this);
        void OnDisable() => All.Remove(this);

        public void Init(ContainerKind kind, System.Random rng, float richness, bool fill = true, string name = null)
        {
            Kind = kind;
            LootTable.GridSize(kind, out int w, out int h);
            DisplayName = name ?? LootTable.KindName(kind);
            Grid = new GridInventory(w, h, DisplayName);
            if (fill && rng != null) LootTable.Fill(Grid, kind, rng, richness);
        }

        public bool VisibleFrom(Vector3 eye)
        {
            var target = transform.position + Vector3.up * 0.5f;
            if (!Physics.Linecast(eye, target, out var hit, Layers.ShotMask, QueryTriggerInteraction.Ignore)) return true;
            return hit.collider.GetComponentInParent<LootContainer>() == this;
        }

        Transform m_Marker;
        Renderer m_MarkerRenderer;
        static Material s_NewMat, s_SeenMat;

        void Update()
        {
            if (RemoveWhenEmpty && Grid != null && Grid.Items.Count == 0) { Destroy(gameObject); return; }
            UpdateMarker();
            if (Searched && m_Leaves != null && m_Open < 1f) ShowOpen(Mathf.Min(1f, m_Open + Time.deltaTime * 2.6f));
        }

        /// <summary>뚜껑이나 문 (없으면 null)과 열린 정도. 한번 뒤진 상자는 열린 채로 남아 멀리서도 가려 볼 수 있다.</summary>
        internal LootShapes.Leaf[] m_Leaves;
        float m_Open;

        void ShowOpen(float open)
        {
            m_Open = open;
            if (m_Leaves == null) return;
            float k = 1f - (1f - open) * (1f - open);
            foreach (var l in m_Leaves)
            {
                l.T.localPosition = l.Shut + l.Slide * k;
                l.T.localRotation = Quaternion.Euler(l.Turn * k);
            }
        }

        /// <summary>
        /// 가까이 있는 상자 위에 작은 표식을 띄운다. 안 뒤진 곳은 노랗게, 뒤졌지만 물건이 남은 곳은 회색으로.
        /// 위에서 내려다보는 시점이라 상자를 놓치기 쉬워서 넣었다.
        /// </summary>
        void UpdateMarker()
        {
            var world = RaidWorld.Current;
            var player = world != null ? world.Player : null;
            bool show = player != null && !player.IsDead && Grid != null && (!Searched || Grid.Items.Count > 0) && !RemoveWhenEmpty
                        && (player.transform.position - transform.position).sqrMagnitude < 14f * 14f;
            if (!show)
            {
                if (m_Marker != null && m_Marker.gameObject.activeSelf) m_Marker.gameObject.SetActive(false);
                return;
            }
            if (m_Marker == null)
            {
                var go = GameObject.CreatePrimitive(PrimitiveType.Cube);
                Destroy(go.GetComponent<Collider>());
                go.name = "상자 표식";
                m_Marker = go.transform;
                m_Marker.SetParent(transform, false);
                m_Marker.localScale = new Vector3(0.16f, 0.16f, 0.16f);
                m_MarkerRenderer = go.GetComponent<Renderer>();
                m_MarkerRenderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                if (s_NewMat == null) s_NewMat = new Material(Mats.Unlit) { color = new Color(1f, 0.85f, 0.35f, 0.95f) };
                if (s_SeenMat == null) s_SeenMat = new Material(Mats.Unlit) { color = new Color(0.75f, 0.75f, 0.8f, 0.7f) };
            }
            if (!m_Marker.gameObject.activeSelf) m_Marker.gameObject.SetActive(true);
            m_MarkerRenderer.sharedMaterial = Searched ? s_SeenMat : s_NewMat;
            float t = Time.time * 2f + transform.position.x;
            m_Marker.position = transform.position + Vector3.up * (1.35f + Mathf.Sin(t) * 0.08f);
            m_Marker.rotation = Quaternion.Euler(45f, Time.time * 90f, 45f);
        }

        /// <summary>상자 몸통(충돌체)의 크기.</summary>
        public static Vector3 BodySize(ContainerKind kind) => kind switch
        {
            ContainerKind.Weapons => new Vector3(1.4f, 0.6f, 0.7f),
            ContainerKind.Medical => new Vector3(0.9f, 0.7f, 0.5f),
            ContainerKind.Safe => new Vector3(0.75f, 0.9f, 0.7f),
            _ => new Vector3(0.9f, 0.7f, 0.9f),
        };

        public static LootContainer CreateCrate(Transform parent, Vector3 pos, float yaw, ContainerKind kind, System.Random rng, float richness)
        {
            var go = new GameObject(LootTable.KindName(kind));
            go.transform.SetParent(parent, false);
            go.transform.SetPositionAndRotation(pos, Quaternion.Euler(0, yaw, 0));
            var leaves = LootShapes.Build(go.transform, kind);
            if (leaves == null) Plain(go.transform, kind);
            var c = go.AddComponent<LootContainer>();
            c.Init(kind, rng, richness);
            c.m_Leaves = leaves;
            go.AddComponent<Occluder>();
            return c;
        }

        /// <summary>질감 셰이더가 없을 때의 단색 모양.</summary>
        static void Plain(Transform root, ContainerKind kind)
        {
            var body = BodySize(kind);
            switch (kind)
            {
                case ContainerKind.Weapons:
                    Prim.Box(root, Vector3.up * body.y * 0.5f, body, new Color(0.28f, 0.34f, 0.24f));
                    Prim.Box(root, new Vector3(0, 0.61f, 0), new Vector3(1.3f, 0.04f, 0.6f), new Color(0.2f, 0.25f, 0.18f), false);
                    break;
                case ContainerKind.Medical:
                    Prim.Box(root, Vector3.up * body.y * 0.5f, body, new Color(0.92f, 0.92f, 0.9f));
                    Prim.Box(root, new Vector3(0, 0.45f, 0.255f), new Vector3(0.3f, 0.09f, 0.01f), new Color(0.85f, 0.1f, 0.1f), false);
                    Prim.Box(root, new Vector3(0, 0.45f, 0.255f), new Vector3(0.09f, 0.3f, 0.01f), new Color(0.85f, 0.1f, 0.1f), false);
                    break;
                case ContainerKind.Safe:
                    Prim.Box(root, Vector3.up * body.y * 0.5f, body, new Color(0.25f, 0.27f, 0.3f));
                    Prim.Make(PrimitiveType.Cylinder, root, new Vector3(0, 0.5f, 0.36f), new Vector3(0.18f, 0.02f, 0.18f), new Color(0.7f, 0.65f, 0.4f), false)
                        .transform.localRotation = Quaternion.Euler(90, 0, 0);
                    break;
                default:
                    Prim.Box(root, Vector3.up * body.y * 0.5f, body, new Color(0.55f, 0.42f, 0.26f));
                    Prim.Box(root, new Vector3(0, 0.35f, 0), new Vector3(0.94f, 0.08f, 0.94f), new Color(0.4f, 0.3f, 0.18f), false);
                    break;
            }
        }

        /// <summary>열쇠로 여는 보급고. 좋은 물건이 잔뜩 들어 있다.</summary>
        public static LootContainer CreateCache(Transform parent, Vector3 pos, float yaw, System.Random rng, float richness)
        {
            var go = new GameObject("잠긴 보급고");
            go.transform.SetParent(parent, false);
            go.transform.SetPositionAndRotation(pos, Quaternion.Euler(0, yaw, 0));
            var leaves = LootShapes.BuildCache(go.transform);
            if (leaves == null)
            {
                Prim.Box(go.transform, new Vector3(0, 0.6f, 0), new Vector3(1.2f, 1.2f, 0.8f), new Color(0.45f, 0.15f, 0.12f));
                Prim.Box(go.transform, new Vector3(0, 0.6f, 0.405f), new Vector3(0.02f, 1.1f, 0.01f), new Color(0.15f, 0.05f, 0.05f), false);
                Prim.Box(go.transform, new Vector3(0.15f, 0.65f, 0.42f), new Vector3(0.14f, 0.18f, 0.06f), new Color(0.85f, 0.7f, 0.3f), false, "자물쇠");
            }
            var c = go.AddComponent<LootContainer>();
            c.Kind = ContainerKind.Weapons;
            c.DisplayName = "잠긴 보급고";
            c.Grid = new GridInventory(7, 5, c.DisplayName);
            LootTable.Fill(c.Grid, ContainerKind.Weapons, rng, richness);
            LootTable.Fill(c.Grid, ContainerKind.Safe, rng, richness);
            LootTable.Fill(c.Grid, ContainerKind.Medical, rng, richness);
            c.RequiredKey = "key_cache";
            c.m_Leaves = leaves;
            go.AddComponent<Occluder>();
            return c;
        }

        /// <summary>쓰러진 동료 인형. 몸을 뒤지면 핵심 장치가 나온다.</summary>
        public static LootContainer CreateRescue(Transform parent, Vector3 pos, float yaw, string companionName, ItemInstance core)
        {
            var go = new GameObject("쓰러진 인형 " + companionName);
            go.transform.SetParent(parent, false);
            go.transform.SetPositionAndRotation(pos, Quaternion.Euler(0, yaw, 0));
            var skin = new Color(0.92f, 0.85f, 0.8f);
            var cloth = new Color(0.35f, 0.45f, 0.6f);
            Prim.Box(go.transform, new Vector3(0, 0.15f, 0), new Vector3(0.45f, 0.25f, 0.8f), cloth, true, "몸");
            Prim.Make(PrimitiveType.Sphere, go.transform, new Vector3(0, 0.17f, 0.55f), new Vector3(0.28f, 0.28f, 0.28f), skin, false, "머리");
            Prim.Box(go.transform, new Vector3(0.32f, 0.08f, 0.15f), new Vector3(0.12f, 0.12f, 0.6f), skin, false, "팔");
            Prim.Box(go.transform, new Vector3(-0.3f, 0.08f, -0.05f), new Vector3(0.12f, 0.12f, 0.55f), skin, false, "팔");
            Prim.Box(go.transform, new Vector3(0.12f, 0.08f, -0.75f), new Vector3(0.14f, 0.14f, 0.7f), skin, false, "다리");
            Prim.Box(go.transform, new Vector3(-0.12f, 0.08f, -0.75f), new Vector3(0.14f, 0.14f, 0.7f), skin, false, "다리");
            // 가슴에서 깜빡이는 신호등
            Prim.Make(PrimitiveType.Sphere, go.transform, new Vector3(0, 0.3f, 0.15f), new Vector3(0.1f, 0.1f, 0.1f), new Color(0.4f, 0.9f, 1f), false, "신호");
            var c = go.AddComponent<LootContainer>();
            c.Kind = ContainerKind.EnemyBody;
            c.DisplayName = "쓰러진 인형 " + companionName;
            c.Grid = new GridInventory(3, 2, c.DisplayName);
            c.Grid.TryAdd(core);
            return c;
        }

        /// <summary>바닥에 떨어뜨린 물건 꾸러미.</summary>
        public static LootContainer CreateDropped(Vector3 pos, ItemInstance item)
        {
            var go = new GameObject("떨어진 물건");
            go.transform.position = pos;
            if (RaidWorld.Current != null) go.transform.SetParent(RaidWorld.Current.transform, true);
            if (!LootShapes.BuildBundle(go.transform)) Prim.Box(go.transform, new Vector3(0, 0.12f, 0), new Vector3(0.45f, 0.24f, 0.35f), new Color(0.35f, 0.32f, 0.25f), false);
            var c = go.AddComponent<LootContainer>();
            c.Kind = ContainerKind.Junk;
            c.DisplayName = "떨어진 물건";
            c.Grid = new GridInventory(8, 8, c.DisplayName);
            c.Grid.TryAdd(item);
            c.Searched = true;
            c.RemoveWhenEmpty = true;
            return c;
        }
    }
}
