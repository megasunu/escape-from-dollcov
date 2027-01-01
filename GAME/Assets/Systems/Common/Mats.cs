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
                    Object.DestroyImmediate(go); // 빌드 때(편집 상태)도 불리므로 바로 지운다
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

        /// <summary>만화풍 재질의 그늘 색 (본디 색에 곱한다): 옷·장식, 피부, 머리카락. Dollcov/Doll 도 같은 색을 쓴다.</summary>
        public static readonly Color ShadeCloth = new Color(0.72f, 0.66f, 0.8f), ShadeSkin = new Color(0.97f, 0.8f, 0.78f), ShadeHair = new Color(0.7f, 0.62f, 0.78f);

        static Shader s_Toon;
        static bool s_ToonTried;
        static readonly Dictionary<string, Material> s_ToonCache = new Dictionary<string, Material>();

        /// <summary>만화풍 음영 재질이 있는가 (셰이더가 빌드에 들어 있지 않으면 기본 재질을 쓴다).</summary>
        public static bool HasToon
        {
            get
            {
                if (!s_ToonTried) { s_ToonTried = true; s_Toon = Shader.Find("Dollcov/Toon"); }
                return s_Toon != null;
            }
        }

        /// <summary>
        /// 캐릭터용 만화풍 재질. outline 은 화면 기준 외곽선 굵기(0이면 없음), gloss 는 광택 점, hair 는 머리카락 빛 고리.
        /// skin 이면 그늘을 따뜻한 살구색으로, 아니면 보랏빛으로 진다. vcolor 면 모델의 정점 색을 곱한다.
        /// </summary>
        public static Material Toon(Color c, float outline = 0.003f, float gloss = 0f, bool skin = false, bool hair = false, bool vcolor = false, float rim = 0.35f, Color? line = null)
        {
            if (!HasToon) return Get(c, gloss > 0 ? 0.8f : 0.1f);
            Color32 k = c;
            string key = k.r + "," + k.g + "," + k.b + "|" + outline.ToString("0.####") + "|" + gloss + skin + hair + vcolor + rim + (line.HasValue ? ((Color32)line.Value).ToString() : "");
            if (s_ToonCache.TryGetValue(key, out var m) && m != null) return m;
            m = new Material(s_Toon);
            m.SetColor("_Color", c);
            m.SetColor("_ShadeColor", skin ? ShadeSkin : hair ? ShadeHair : ShadeCloth);
            var lc = line ?? Color.Lerp(c * 0.42f, new Color(0.22f, 0.12f, 0.14f), skin ? 0.55f : 0.35f);
            lc.a = 1f;
            m.SetColor("_OutlineColor", lc);
            m.SetFloat("_Outline", outline);
            m.SetFloat("_Gloss", gloss);
            m.SetFloat("_Rim", skin ? rim * 0.45f : hair ? rim * 0.6f : rim);
            m.SetFloat("_HairBand", hair ? 0.45f : 0f);
            m.SetFloat("_UseVColor", vcolor ? 1f : 0f);
            m.SetFloat("_Step", skin ? 0.34f : 0.46f);
            m.SetFloat("_Terminator", skin ? 0.5f : 0f);
            s_ToonCache[key] = m;
            return m;
        }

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
            GameObject go;
            if (collider)
            {
                go = GameObject.CreatePrimitive(type);
                if (name != null) go.name = name;
            }
            else
            {
                // 엔진이 만드는 기본 도형에는 늘 충돌체가 붙어 나온다. 붙였다 바로 지우는 대신 그물만 가져다 쓴다
                go = new GameObject(name ?? type.ToString());
                go.AddComponent<MeshFilter>().sharedMesh = MeshOf(type);
                go.AddComponent<MeshRenderer>();
            }
            go.transform.SetParent(parent, false);
            go.transform.localPosition = localPos;
            go.transform.localScale = localScale;
            go.GetComponent<Renderer>().sharedMaterial = Mats.Get(color);
            return go;
        }

        static readonly Dictionary<PrimitiveType, Mesh> s_Meshes = new Dictionary<PrimitiveType, Mesh>();

        /// <summary>엔진의 기본 도형 그물 (한 번만 꺼내 돌려 쓴다).</summary>
        public static Mesh MeshOf(PrimitiveType type)
        {
            if (s_Meshes.TryGetValue(type, out var m) && m != null) return m;
            var go = GameObject.CreatePrimitive(type);
            m = go.GetComponent<MeshFilter>().sharedMesh;
            Object.DestroyImmediate(go);
            return s_Meshes[type] = m;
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
