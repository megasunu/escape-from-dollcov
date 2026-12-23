using Dollcov.Core.Items;
using UnityEngine;

namespace Dollcov.Game
{
    /// <summary>
    /// 손에 든 근접 무기의 모양 (칼·둔기·대검·주먹). 가위 인형의 가위처럼 오른 손목에 달고 날은 손목 아래(-y)로 뻗는다.
    /// 총을 든 채 근접 무기 칸(3번)의 보조무기 근접 무기로 바로 휘두를 때는 잠깐 총을 감추고 근접 무기를 보여 준다(FlashMelee).
    /// </summary>
    public partial class DollVisual
    {
        GameObject m_MeleeHeld;
        ItemDefinition m_MeleeShown;
        /// <summary>손에 든 근접 무기 (잠깐 꺼내 휘두른 뒤 되돌아갈 모습).</summary>
        ItemDefinition m_MeleeInHand;
        float m_FlashUntil;

        /// <summary>근접 무기를 손에 든 모습 (null 이면 내려놓음).</summary>
        public void SetMelee(ItemDefinition def)
        {
            if (m_Dead) return;
            m_MeleeInHand = def?.Melee != null ? def : null;
            if (m_FlashUntil > 0f) return; // 잠깐 꺼낸 동안에는 끝난 뒤 맞춘다
            ShowMelee(m_MeleeInHand);
        }

        /// <summary>근접 무기를 잠깐 꺼내 휘두르는 모습 (총은 그동안 감춘다).</summary>
        public void FlashMelee(ItemDefinition def, float seconds)
        {
            if (m_Dead || def?.Melee == null) return;
            ShowMelee(def);
            if (m_Gun != null) m_Gun.SetActive(false);
            m_FlashUntil = Time.time + Mathf.Max(0.1f, seconds);
            Swing();
        }

        void TickMeleeFlash()
        {
            if (m_FlashUntil <= 0f || Time.time < m_FlashUntil) return;
            m_FlashUntil = 0f;
            ShowMelee(m_MeleeInHand);
            if (m_Gun != null) m_Gun.SetActive(m_Armed);
        }

        bool HoldingMelee => m_MeleeHeld != null && m_MeleeHeld.activeSelf;

        void ShowMelee(ItemDefinition def)
        {
            if (def == null)
            {
                if (m_MeleeHeld != null) m_MeleeHeld.SetActive(false);
                return;
            }
            if (def != m_MeleeShown || m_MeleeHeld == null)
            {
                if (m_MeleeHeld != null) Destroy(m_MeleeHeld);
                m_MeleeHeld = BuildMelee(def);
                m_MeleeShown = def;
            }
            m_MeleeHeld.SetActive(true);
            ToonPass(m_MeleeHeld.transform);
        }

        /// <summary>성격과 길이로 근접 무기 모양을 만든다 (모드로 더한 근접 무기도 비슷한 모양이 된다).</summary>
        GameObject BuildMelee(ItemDefinition def)
        {
            var m = def.Melee;
            var root = new GameObject("근접 무기");
            root.transform.SetParent(m_WristR, false);
            root.transform.localPosition = new Vector3(0, -0.04f, 0.05f);
            var col = Mats.Hex(def.Color);
            var steel = new Color(0.78f, 0.79f, 0.82f);
            var grip = Color.Lerp(col, new Color(0.1f, 0.1f, 0.1f), 0.3f);
            float len = m.Length > 0f ? m.Length : DefaultLength(m.Kind);
            switch (m.Kind)
            {
                case MeleeKind.Fist:
                    // 손등을 감싸는 쇠고리
                    Prim.Box(root.transform, new Vector3(0, 0.02f, 0.02f), new Vector3(0.1f, 0.035f, 0.05f), col, false, "너클");
                    for (int i = 0; i < 4; i++)
                        Prim.Make(PrimitiveType.Cylinder, root.transform, new Vector3(-0.036f + i * 0.024f, 0.04f, 0.02f), new Vector3(0.02f, 0.006f, 0.02f), steel, false, "돌기");
                    break;
                case MeleeKind.Blunt:
                    {
                        // 손잡이 쪽이 가늘고 끝이 굵은 방망이
                        float handle = len * 0.35f, head = len - handle;
                        Prim.Make(PrimitiveType.Cylinder, root.transform, new Vector3(0, -handle * 0.5f, 0), new Vector3(0.035f, handle * 0.5f, 0.035f), grip, false, "손잡이");
                        Prim.Make(PrimitiveType.Cylinder, root.transform, new Vector3(0, -handle - head * 0.5f, 0), new Vector3(0.06f, head * 0.5f, 0.06f), col, false, "몸통");
                        Prim.Make(PrimitiveType.Sphere, root.transform, new Vector3(0, -len, 0), new Vector3(0.06f, 0.04f, 0.06f), col, false, "끝");
                        break;
                    }
                default:
                    {
                        // 칼과 대검: 손잡이, 코등이, 날
                        bool great = m.Kind == MeleeKind.Greatsword;
                        float handle = great ? 0.26f : len > 0.7f ? 0.2f : 0.1f;
                        float blade = Mathf.Max(0.08f, len - handle);
                        float width = great ? 0.07f : len > 0.7f ? 0.032f : 0.04f;
                        var bladeCol = def.Id == "mel_rose" ? Color.Lerp(steel, col, 0.15f) : steel;
                        Prim.Box(root.transform, new Vector3(0, handle * 0.3f, 0), new Vector3(0.03f, handle, 0.03f), grip, false, "손잡이");
                        Prim.Box(root.transform, new Vector3(0, -0.01f, 0), new Vector3(great ? 0.2f : 0.07f, 0.02f, 0.035f), Color.Lerp(grip, steel, 0.4f), false, "코등이");
                        var b = Prim.Box(root.transform, new Vector3(0, -0.02f - blade * 0.5f, 0), new Vector3(width, blade, 0.008f), bladeCol, false, "날");
                        if (def.Id == "mel_katana") b.transform.localRotation = Quaternion.Euler(0, 0, 3f); // 살짝 휜 날
                        Prim.Box(root.transform, new Vector3(0, -0.02f - blade - 0.01f, 0), new Vector3(width * 0.5f, 0.03f, 0.008f), bladeCol, false, "날끝");
                        break;
                    }
            }
            return root;
        }

        static float DefaultLength(MeleeKind k)
        {
            switch (k)
            {
                case MeleeKind.Fist: return 0.1f;
                case MeleeKind.Blunt: return 0.85f;
                case MeleeKind.Greatsword: return 1.3f;
                default: return 0.32f;
            }
        }

        /// <summary>총에 단 총검 (총구 아래 앞으로 뻗은 날). 총 모양 만들기(SetWeapon)에서 부른다.</summary>
        static void BayonetShape(GunBuilder b, ItemDefinition knife, float muzzleY, float muzzleZ, bool suppressed)
        {
            var steel = new Color(0.78f, 0.79f, 0.82f);
            var col = Mats.Hex(knife.Color);
            float len = Mathf.Clamp(knife.Melee?.Length ?? 0.32f, 0.15f, 0.45f);
            // 굵은 소음기 통(반지름 0.023) 아래로 날이 지나가게 내린다
            float y = muzzleY - (suppressed ? 0.042f : 0.03f);
            if (suppressed)
                b.Box(new Vector3(0, muzzleY - 0.02f, muzzleZ - 0.03f), new Vector3(0.014f, 0.03f, 0.03f), col); // 총열과 잇는 고정쇠
            b.Box(new Vector3(0, y, muzzleZ - 0.03f), new Vector3(0.022f, 0.022f, 0.07f), col);          // 손잡이·고정쇠
            b.Box(new Vector3(0, y, muzzleZ + len * 0.5f), new Vector3(0.006f, 0.026f, len), steel, 0.3f); // 날
        }
    }
}
