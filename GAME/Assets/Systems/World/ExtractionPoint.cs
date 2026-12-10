using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace Dollcov.Game
{
    /// <summary>탈출 지점.</summary>
    public class ExtractionPoint : MonoBehaviour
    {
        public string DisplayName;
        public float Radius = 3.5f;
        public bool Active;
        /// <summary>탈출할 때 내야 하는 돈 (0이면 없음).</summary>
        public int Cost;
        /// <summary>배낭을 메고는 지나갈 수 없다.</summary>
        public bool NoBackpack;
        GameObject m_Beacon;

        public bool Conditional => Cost > 0 || NoBackpack;

        /// <summary>조건 설명 (없으면 빈 문자열).</summary>
        public string ConditionText => Cost > 0 ? $"통행료 {Cost:N0}" : NoBackpack ? "배낭 불가" : "";

        /// <summary>지금 이 대원이 이곳으로 나갈 수 없는 까닭 (나갈 수 있으면 null).</summary>
        public string BlockReason(PlayerController p, long money)
        {
            if (NoBackpack && p.Loadout.Get(Core.Profile.EquipSlot.Backpack) != null) return "배낭을 메고는 지나갈 수 없습니다";
            if (Cost > 0 && money < Cost) return $"통행료 {Cost:N0}이(가) 모자랍니다";
            return null;
        }

        public static ExtractionPoint Create(Transform parent, Vector3 pos, string name)
        {
            var go = new GameObject("탈출 지점 " + name);
            go.transform.SetParent(parent, false);
            go.transform.position = pos;
            var e = go.AddComponent<ExtractionPoint>();
            e.DisplayName = name;
            var ring = Prim.Make(PrimitiveType.Cylinder, go.transform, new Vector3(0, 0.02f, 0), new Vector3(e.Radius * 2, 0.01f, e.Radius * 2),
                new Color(0.2f, 0.6f, 0.3f), false, "탈출 구역");
            ring.GetComponent<Renderer>().shadowCastingMode = ShadowCastingMode.Off;
            Prim.Make(PrimitiveType.Cylinder, go.transform, new Vector3(e.Radius - 0.3f, 1.5f, 0), new Vector3(0.12f, 1.5f, 0.12f), new Color(0.8f, 0.8f, 0.8f), true, "깃대");
            e.m_Beacon = Prim.Box(go.transform, new Vector3(e.Radius - 0.3f + 0.35f, 2.7f, 0), new Vector3(0.6f, 0.4f, 0.03f), new Color(0.2f, 0.9f, 0.3f), false, "깃발");
            var lightGo = new GameObject("불빛");
            lightGo.transform.SetParent(go.transform, false);
            lightGo.transform.localPosition = new Vector3(0, 2f, 0);
            var l = lightGo.AddComponent<Light>();
            l.type = LightType.Point;
            l.color = new Color(0.3f, 1f, 0.4f);
            l.range = 9f;
            l.intensity = 1.5f;
            return e;
        }

        public void SetActive(bool active)
        {
            Active = active;
            var col = !active ? new Color(0.6f, 0.2f, 0.2f) : Conditional ? new Color(1f, 0.8f, 0.2f) : new Color(0.2f, 0.9f, 0.3f);
            if (m_Beacon != null) m_Beacon.GetComponent<Renderer>().sharedMaterial = Mats.Get(col);
            var l = GetComponentInChildren<Light>();
            if (l != null) { l.enabled = active; if (Conditional) l.color = new Color(1f, 0.85f, 0.35f); }
        }

        public bool Inside(Vector3 p)
        {
            var d = p - transform.position;
            d.y = 0;
            return d.magnitude <= Radius;
        }
    }
}
