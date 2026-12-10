using System.Collections.Generic;
using UnityEngine;

namespace Dollcov.Game
{
    /// <summary>
    /// 색만 다른 재질을 만들어 재사용한다. 그리기 방식(기본/범용)에 상관없이
    /// 기본 도형의 재질을 본으로 삼는다.
    /// </summary>
    public static class Mats
    {
        static Material s_Template;
        static Material s_Unlit;
        static readonly Dictionary<int, Material> s_Cache = new Dictionary<int, Material>();

        static Material Template
        {
            get
            {
                if (s_Template == null)
                {
                    var go = GameObject.CreatePrimitive(PrimitiveType.Cube);
                    s_Template = go.GetComponent<Renderer>().sharedMaterial;
                    Object.Destroy(go);
                }
                return s_Template;
            }
        }

        public static Material Get(Color c, float smoothness = 0.1f)
        {
            Color32 c32 = c;
            int key = (c32.r << 24) | (c32.g << 16) | (c32.b << 8) | (int)(Mathf.Clamp01(smoothness) * 255f);
            if (s_Cache.TryGetValue(key, out var m) && m != null) return m;
            m = new Material(Template) { color = c };
            if (m.HasProperty("_Glossiness")) m.SetFloat("_Glossiness", smoothness);
            if (m.HasProperty("_Smoothness")) m.SetFloat("_Smoothness", smoothness);
            s_Cache[key] = m;
            return m;
        }

        public static Material Get(int rgb) => Get(Hex(rgb));

        public static Color Hex(int rgb) => new Color(((rgb >> 16) & 255) / 255f, ((rgb >> 8) & 255) / 255f, (rgb & 255) / 255f);

        /// <summary>빛의 영향을 받지 않는 재질 (총알 궤적, 표식 등).</summary>
        public static Material Unlit
        {
            get
            {
                if (s_Unlit == null)
                {
                    var sh = Shader.Find("Sprites/Default");
                    s_Unlit = sh != null ? new Material(sh) : new Material(Template);
                }
                return s_Unlit;
            }
        }
    }

    public static class Prim
    {
        /// <summary>기본 도형을 만든다. collider가 false면 충돌체를 없앤다.</summary>
        public static GameObject Make(PrimitiveType type, Transform parent, Vector3 localPos, Vector3 localScale,
            Color color, bool collider = true, string name = null)
        {
            var go = GameObject.CreatePrimitive(type);
            if (name != null) go.name = name;
            go.transform.SetParent(parent, false);
            go.transform.localPosition = localPos;
            go.transform.localScale = localScale;
            go.GetComponent<Renderer>().sharedMaterial = Mats.Get(color);
            if (!collider) Object.DestroyImmediate(go.GetComponent<Collider>());
            return go;
        }

        public static GameObject Box(Transform parent, Vector3 localPos, Vector3 size, Color color, bool collider = true, string name = null)
            => Make(PrimitiveType.Cube, parent, localPos, size, color, collider, name);
    }

    public static class Layers
    {
        public const int Default = 0;
        public const int IgnoreRaycast = 2;
        /// <summary>총알·시야 판정에 쓰는 충돌 대상 (몸통 충돌체 제외).</summary>
        public const int ShotMask = ~(1 << IgnoreRaycast);
    }
}
