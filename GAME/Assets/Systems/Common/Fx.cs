using System.Collections.Generic;
using UnityEngine;

namespace Dollcov.Game
{
    /// <summary>총알 궤적, 총구 불꽃, 피격 불꽃 같은 짧은 시각 효과.</summary>
    public class Fx : MonoBehaviour
    {
        static Fx s_Instance;

        struct Tracer
        {
            public LineRenderer Line;
            public float Until;
            public float Duration;
        }

        struct Flash
        {
            public GameObject Go;
            public float Until;
        }

        readonly List<Tracer> m_Tracers = new List<Tracer>();
        readonly Stack<LineRenderer> m_FreeLines = new Stack<LineRenderer>();
        readonly List<Flash> m_Flashes = new List<Flash>();

        static Fx Instance
        {
            get
            {
                if (s_Instance == null) s_Instance = new GameObject("효과").AddComponent<Fx>();
                return s_Instance;
            }
        }

        public static void Shot(Vector3 from, Vector3 to, Color color)
        {
            var fx = Instance;
            var line = fx.m_FreeLines.Count > 0 ? fx.m_FreeLines.Pop() : fx.NewLine();
            line.gameObject.SetActive(true);
            line.SetPosition(0, from);
            line.SetPosition(1, to);
            line.startColor = color;
            line.endColor = new Color(color.r, color.g, color.b, color.a * 0.3f);
            fx.m_Tracers.Add(new Tracer { Line = line, Until = Time.time + 0.06f, Duration = 0.06f });
        }

        public static void MuzzleFlash(Vector3 pos)
        {
            var go = new GameObject("총구 불꽃");
            go.transform.position = pos;
            var l = go.AddComponent<Light>();
            l.type = LightType.Point;
            l.color = new Color(1f, 0.8f, 0.45f);
            l.range = 6f;
            l.intensity = 3f;
            Instance.m_Flashes.Add(new Flash { Go = go, Until = Time.time + 0.045f });

            // 눈에 보이는 불꽃 (빛만으로는 밝은 낮에 잘 안 보인다)
            var ball = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            Object.DestroyImmediate(ball.GetComponent<Collider>());
            ball.name = "총구 불꽃 모양";
            ball.transform.position = pos;
            ball.transform.rotation = Random.rotation;
            float sz = Random.Range(0.18f, 0.28f);
            ball.transform.localScale = new Vector3(sz, sz * 0.55f, sz * 0.55f);
            var r = ball.GetComponent<Renderer>();
            r.sharedMaterial = FlashMat;
            r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            Instance.m_Flashes.Add(new Flash { Go = ball, Until = Time.time + 0.04f });
        }

        static Material s_FlashMat;
        static Material FlashMat
        {
            get
            {
                if (s_FlashMat == null) s_FlashMat = new Material(Mats.Unlit) { color = new Color(1f, 0.88f, 0.5f, 0.95f) };
                return s_FlashMat;
            }
        }

        public static void Impact(Vector3 pos, Vector3 normal, Color color)
        {
            var go = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            Object.DestroyImmediate(go.GetComponent<Collider>());
            go.transform.position = pos + normal * 0.02f;
            go.transform.localScale = Vector3.one * 0.12f;
            go.GetComponent<Renderer>().sharedMaterial = Mats.Get(color);
            Instance.m_Flashes.Add(new Flash { Go = go, Until = Time.time + 0.09f });
        }

        public static void Explosion(Vector3 pos, float radius)
        {
            var go = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            Object.DestroyImmediate(go.GetComponent<Collider>());
            go.transform.position = pos;
            go.transform.localScale = Vector3.one * radius * 0.6f;
            go.GetComponent<Renderer>().sharedMaterial = Mats.Get(new Color(1f, 0.75f, 0.35f));
            var l = go.AddComponent<Light>();
            l.type = LightType.Point;
            l.color = new Color(1f, 0.7f, 0.4f);
            l.range = radius * 3f;
            l.intensity = 6f;
            Instance.m_Flashes.Add(new Flash { Go = go, Until = Time.time + 0.18f });
        }

        LineRenderer NewLine()
        {
            var go = new GameObject("궤적");
            go.transform.SetParent(transform, false);
            var line = go.AddComponent<LineRenderer>();
            line.positionCount = 2;
            line.startWidth = 0.05f;
            line.endWidth = 0.02f;
            line.sharedMaterial = Mats.Unlit;
            line.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            line.receiveShadows = false;
            return line;
        }

        void Update()
        {
            float now = Time.time;
            for (int i = m_Tracers.Count - 1; i >= 0; i--)
            {
                var t = m_Tracers[i];
                if (now >= t.Until)
                {
                    t.Line.gameObject.SetActive(false);
                    m_FreeLines.Push(t.Line);
                    m_Tracers.RemoveAt(i);
                }
            }
            for (int i = m_Flashes.Count - 1; i >= 0; i--)
            {
                if (now >= m_Flashes[i].Until)
                {
                    if (m_Flashes[i].Go != null) Destroy(m_Flashes[i].Go);
                    m_Flashes.RemoveAt(i);
                }
            }
        }

        public static void ClearAll()
        {
            if (s_Instance == null) return;
            foreach (var f in s_Instance.m_Flashes) if (f.Go != null) Destroy(f.Go);
            s_Instance.m_Flashes.Clear();
            foreach (var t in s_Instance.m_Tracers) { t.Line.gameObject.SetActive(false); s_Instance.m_FreeLines.Push(t.Line); }
            s_Instance.m_Tracers.Clear();
        }
    }
}
