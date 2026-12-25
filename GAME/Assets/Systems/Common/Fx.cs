using UnityEngine;

namespace Dollcov.Game
{
    /// <summary>
    /// 총알 궤적, 총구 불꽃, 탄피, 맞은 자리 불꽃·먼지·탄흔, 폭발 같은 짧은 시각 효과.
    /// 모든 조각은 미리 잡아 둔 배열에서 꺼내 쓰고(개수 상한), 한 그물에 모아 한 번에 그린다.
    /// 불빛은 몇 개만 미리 만들어 돌려 쓴다. 브라우저판에서도 그리기 횟수가 늘지 않는다.
    /// </summary>
    [DefaultExecutionOrder(500)]
    public class Fx : MonoBehaviour
    {
        static Fx s_Instance;

        // ── 무늬 칸 (4×4 모음) ─────────────────────────────
        const int CellSoft = 0, CellPuff = 1, CellSpark = 2, CellStar = 3, CellHole = 4, CellScorch = 5, CellChip = 6, CellRing = 7,
            CellFlame = 8, CellCasing = 9, CellFluff = 10;

        enum Mode : byte
        {
            /// <summary>카메라를 보는 네모 (Rot 만큼 돈다).</summary>
            Billboard,
            /// <summary>날아가는 쪽으로 늘어난 줄 (불티).</summary>
            Stretch,
            /// <summary>Pos 에서 Axis(끝점)까지 잇는 줄. Travel 이 있으면 그 빠르기로 날아가는 짧은 줄.</summary>
            Beam,
            /// <summary>면에 붙은 네모 (Axis 가 면 방향).</summary>
            Flat,
            /// <summary>굴러가며 도는 작은 막대 (탄피).</summary>
            Spin,
        }

        struct P
        {
            public Vector3 Pos, Vel, Axis;
            public float Age, Life, Size0, Size1, Drag, Grav, Rot, RotVel, Len, FloorY, Travel, FadeIn;
            public Color32 C0, C1;
            public byte Cell;
            public Mode Mode;
            public bool Add, Bounce;
            /// <summary>그려진 횟수. 만든 프레임에는 나이를 먹지 않아 느린 컴퓨터에서도 한 번은 보인다.</summary>
            public int Frames;
        }

        const int MaxParticles = 640;
        const int MaxDecals = 48;
        /// <summary>뒤 칸은 그을음 몫 (탄흔이 많아도 밀려나지 않게).</summary>
        const int MaxScorches = 6;
        const int MaxQuads = MaxParticles + MaxDecals;
        const int MaxLights = 3;

        readonly P[] m_P = new P[MaxParticles];
        int m_Count;
        readonly P[] m_D = new P[MaxDecals];
        /// <summary>탄흔이 붙은 물체 (사람을 가릴 때 숨는 벽·지붕이면 숨는 동안 탄흔도 그리지 않는다).</summary>
        readonly Occluder[] m_DOwner = new Occluder[MaxDecals];
        int m_DecalNext, m_ScorchNext;
        static P s_Dummy;

        readonly Vector3[] m_V = new Vector3[MaxQuads * 4];
        readonly Color32[] m_C = new Color32[MaxQuads * 4];
        readonly Vector3[] m_UV = new Vector3[MaxQuads * 4];
        readonly int[] m_T = new int[MaxQuads * 6];
        Mesh m_Mesh;

        struct FxLight
        {
            public Light L;
            public float Start, Until, Intensity;
        }
        readonly FxLight[] m_Lights = new FxLight[MaxLights];

        static Material s_Mat;
        static Texture2D s_Atlas;

        static Fx Instance
        {
            get
            {
                if (s_Instance == null) s_Instance = new GameObject("효과").AddComponent<Fx>();
                return s_Instance;
            }
        }

        void Awake()
        {
            m_Mesh = new Mesh { name = "효과 조각" };
            m_Mesh.MarkDynamic();
            for (int q = 0; q < MaxQuads; q++)
            {
                int v = q * 4, t = q * 6;
                m_T[t] = v; m_T[t + 1] = v + 1; m_T[t + 2] = v + 2;
                m_T[t + 3] = v; m_T[t + 4] = v + 2; m_T[t + 5] = v + 3;
            }
            for (int i = 0; i < MaxLights; i++)
            {
                var go = new GameObject("효과 불빛");
                go.transform.SetParent(transform, false);
                var l = go.AddComponent<Light>();
                l.type = LightType.Point;
                l.shadows = LightShadows.None;
                l.enabled = false;
                m_Lights[i].L = l;
            }
        }

        void OnDestroy()
        {
            if (m_Mesh != null) Destroy(m_Mesh);
            if (s_Instance == this) s_Instance = null;
        }

        static Material Mat
        {
            get
            {
                if (s_Mat != null) return s_Mat;
                var sh = Shader.Find("Dollcov/Fx");
                s_Mat = sh != null ? new Material(sh) : new Material(Mats.Unlit);
                s_Mat.mainTexture = Atlas;
                s_Mat.renderQueue = 3000;
                return s_Mat;
            }
        }

        // ── 조각 만들기 ─────────────────────────────

        static ref P Spawn(Mode mode, int cell, Vector3 pos, float life)
        {
            var fx = Instance;
            if (fx.m_Count >= MaxParticles) { s_Dummy = default; return ref s_Dummy; }
            ref var p = ref fx.m_P[fx.m_Count++];
            p = default;
            p.Mode = mode;
            p.Cell = (byte)cell;
            p.Pos = pos;
            p.Life = Mathf.Max(0.01f, life);
            return ref p;
        }

        static ref P SpawnDecal(int cell, Vector3 pos, Vector3 normal, float size, Color32 c, float life, Collider on = null)
        {
            var fx = Instance;
            int slot;
            if (cell == CellScorch) { slot = MaxDecals - MaxScorches + fx.m_ScorchNext; fx.m_ScorchNext = (fx.m_ScorchNext + 1) % MaxScorches; }
            else { slot = fx.m_DecalNext; fx.m_DecalNext = (fx.m_DecalNext + 1) % (MaxDecals - MaxScorches); }
            fx.m_DOwner[slot] = on != null ? on.GetComponentInParent<Occluder>() : null;
            ref var p = ref fx.m_D[slot];
            p = default;
            p.Mode = Mode.Flat;
            p.Cell = (byte)cell;
            // 맨땅 위에는 길·인도가 몇 센티미터 두께로 깔려 있다 (충돌은 땅만). 그 위로 올려야 자국이 묻히지 않는다
            p.Pos = pos + normal * (normal.y > 0.95f && Mathf.Abs(pos.y) < 0.02f ? 0.07f : 0.012f);
            p.Axis = normal;
            p.Size0 = p.Size1 = size;
            p.Rot = Random.Range(0f, 360f);
            p.C0 = p.C1 = c;
            p.Life = life;
            return ref p;
        }

        static Color32 A(Color c, float a) { c.a = a; return c; }

        /// <summary>불빛을 잠깐 켠다. 남는 불빛이 없으면 force 일 때만 가장 오래된 것을 빼앗는다.</summary>
        static void Flash(Vector3 pos, Color color, float range, float intensity, float duration, bool force)
        {
            var fx = Instance;
            int pick = -1;
            float oldest = float.MaxValue;
            for (int i = 0; i < MaxLights; i++)
            {
                if (!fx.m_Lights[i].L.enabled) { pick = i; break; }
                if (fx.m_Lights[i].Start < oldest) { oldest = fx.m_Lights[i].Start; if (force) pick = i; }
            }
            if (pick < 0) return;
            ref var l = ref fx.m_Lights[pick];
            l.L.transform.position = pos;
            l.L.color = color;
            l.L.range = range;
            l.L.intensity = intensity;
            l.L.enabled = true;
            l.Start = Time.time;
            l.Until = Time.time + duration;
            l.Intensity = intensity;
        }

        // ── 총 ─────────────────────────────

        /// <summary>총알 궤적: 잠깐 보이는 옅은 줄과 날아가는 밝은 짧은 줄.</summary>
        public static void Shot(Vector3 from, Vector3 to, Color color, bool bright = false)
        {
            if (bright)
            {
                // 예광탄: 굵고 길게, 조금 느리게 날아가며 오래 남는다
                float d2 = Vector3.Distance(from, to);
                if (d2 < 0.05f) return;
                ref var ta = ref Spawn(Mode.Beam, CellSpark, from, 0.12f);
                ta.Axis = to;
                ta.Size0 = 0.035f; ta.Size1 = 0.014f;
                ta.C0 = A(color, 0.55f); ta.C1 = A(color, 0f);
                ta.Add = true;
                ref var tb = ref Spawn(Mode.Beam, CellSpark, from, Mathf.Min(0.6f, d2 / 180f + 0.06f));
                tb.Axis = to;
                tb.Travel = 180f;
                tb.Len = Mathf.Min(4f, d2);
                tb.Size0 = tb.Size1 = 0.09f;
                tb.C0 = A(Color.Lerp(color, Color.white, 0.25f), 1f); tb.C1 = A(color, 0.85f);
                tb.Add = true;
                return;
            }
            float dist = Vector3.Distance(from, to);
            if (dist < 0.05f) return;
            ref var a = ref Spawn(Mode.Beam, CellSpark, from, 0.05f);
            a.Axis = to;
            a.Size0 = 0.022f; a.Size1 = 0.008f;
            a.C0 = A(color, color.a * 0.45f); a.C1 = A(color, 0f);
            a.Add = true;

            ref var b = ref Spawn(Mode.Beam, CellSpark, from, Mathf.Min(0.35f, dist / 300f + 0.03f));
            b.Axis = to;
            b.Travel = 300f;
            b.Len = Mathf.Min(2.4f, dist);
            b.Size0 = b.Size1 = 0.055f;
            b.C0 = A(Color.Lerp(color, Color.white, 0.4f), 1f); b.C1 = A(color, 0.6f);
            b.Add = true;
        }

        /// <summary>총구 불꽃 (방향 없이).</summary>
        public static void MuzzleFlash(Vector3 pos) => MuzzleFlash(pos, Vector3.forward, 1f, false, false);

        /// <summary>
        /// 총구 불꽃: 짧은 빛, 별 모양 불꽃, 앞으로 뿜는 불길, 옅은 연기.
        /// power 는 총의 세기(권총 0.7, 소총 1, 산탄총 1.4), suppressed 면 불꽃이 작고 연기가 남는다.
        /// flash 는 불꽃·불빛 크기 배율 (소염기). 불빛은 남는 것이 있을 때만 켜고, forceLight 면 가장 오래된 불빛을 빼앗아서라도 켠다.
        /// </summary>
        public static void MuzzleFlash(Vector3 pos, Vector3 dir, float power, bool suppressed, bool forceLight, float flash = 1f, bool firstPerson = false)
        {
            dir = dir.sqrMagnitude > 1e-4f ? dir.normalized : Vector3.forward;
            float k = (suppressed ? 0.35f : 1f) * flash;
            bool small = suppressed || flash < 0.6f;
            var hot = new Color(1f, 0.93f, 0.65f);
            var warm = new Color(1f, 0.6f, 0.2f);

            ref var star = ref Spawn(Mode.Billboard, CellStar, pos + dir * 0.03f, 0.05f);
            star.Size0 = (0.26f + 0.08f * power) * k * Random.Range(0.85f, 1.15f);
            star.Size1 = star.Size0 * 1.15f;
            star.Rot = Random.Range(0f, 360f);
            star.C0 = A(hot, 1f); star.C1 = A(warm, 0f);
            star.Add = true;

            ref var flame = ref Spawn(Mode.Beam, CellFlame, pos, 0.045f);
            flame.Axis = pos + dir * (0.22f + 0.2f * power) * k * Random.Range(0.8f, 1.2f);
            flame.Size0 = (0.11f + 0.05f * power) * k; flame.Size1 = flame.Size0 * 0.7f;
            flame.C0 = A(hot, 1f); flame.C1 = A(warm, 0f);
            flame.Add = true;

            // 옆으로 터지는 작은 불길 두 개 (총구 앞 십자 모양)
            if (!small)
            {
                var side = Vector3.Cross(dir, Vector3.up);
                if (side.sqrMagnitude < 1e-4f) side = Vector3.right;
                side.Normalize();
                for (int s = -1; s <= 1; s += 2)
                {
                    ref var f = ref Spawn(Mode.Beam, CellFlame, pos + dir * 0.05f, 0.035f);
                    f.Axis = f.Pos + (side * s + dir * 0.6f).normalized * 0.09f * power;
                    f.Size0 = 0.05f * power; f.Size1 = 0.03f;
                    f.C0 = A(hot, 0.9f); f.C1 = A(warm, 0f);
                    f.Add = true;
                }
            }

            int sparks = flash < 0.6f ? 0 : power > 1.25f ? 6 : suppressed ? 0 : 2;
            for (int i = 0; i < sparks; i++)
            {
                ref var sp = ref Spawn(Mode.Stretch, CellSpark, pos, Random.Range(0.08f, 0.16f));
                sp.Vel = (dir + Random.insideUnitSphere * 0.35f).normalized * Random.Range(8f, 16f);
                sp.Size0 = sp.Size1 = 0.018f;
                sp.Len = 0.08f;
                sp.Drag = 6f;
                sp.C0 = A(hot, 1f); sp.C1 = A(warm, 0f);
                sp.Add = true;
            }

            // 1인칭에서는 눈앞의 연기가 조준을 가리므로 내지 않는다
            int puffs = firstPerson ? 0 : suppressed ? 3 : 2;
            for (int i = 0; i < puffs; i++)
            {
                ref var sm = ref Spawn(Mode.Billboard, CellPuff, pos + dir * Random.Range(0.02f, 0.15f), Random.Range(0.6f, 1.1f));
                sm.Vel = dir * Random.Range(0.4f, 1.2f) + Vector3.up * Random.Range(0.25f, 0.5f) + Random.insideUnitSphere * 0.15f;
                sm.Drag = 2.5f;
                sm.Size0 = 0.08f * power; sm.Size1 = Random.Range(0.35f, 0.5f) * Mathf.Sqrt(power);
                sm.Rot = Random.Range(0f, 360f); sm.RotVel = Random.Range(-40f, 40f);
                var g = new Color(0.82f, 0.82f, 0.8f);
                sm.C0 = A(g, suppressed ? 0.3f : 0.22f); sm.C1 = A(g, 0f);
                sm.FadeIn = 0.06f;
            }

            Flash(pos + dir * 0.1f, new Color(1f, 0.78f, 0.42f), (suppressed ? 3.5f : 7f) * Mathf.Sqrt(flash), (suppressed ? 1.2f : 2.6f * Mathf.Min(1.3f, power)) * flash, 0.06f, forceLight);
        }

        /// <summary>탄피가 오른쪽 위로 튀어 바닥에 굴러 떨어진다. kind 0: 권총탄, 1: 소총탄, 2: 산탄(붉은 통).</summary>
        public static void Casing(Vector3 pos, Vector3 right, float floorY, int kind)
        {
            ref var c = ref Spawn(Mode.Spin, CellCasing, pos, Random.Range(1.6f, 2.4f));
            c.Vel = right * Random.Range(1.6f, 2.6f) + Vector3.up * Random.Range(1.4f, 2.2f) + Random.insideUnitSphere * 0.3f;
            c.Grav = 9.8f;
            c.Drag = 0.4f;
            c.Bounce = true;
            c.FloorY = floorY + 0.012f;
            c.Rot = Random.Range(0f, 6.28f);
            c.RotVel = Random.Range(18f, 30f) * (Random.value < 0.5f ? -1f : 1f);
            float len = kind == 1 ? 0.06f : kind == 2 ? 0.07f : 0.04f;
            c.Len = len;
            c.Size0 = c.Size1 = kind == 2 ? 0.03f : 0.018f;
            var col = kind == 2 ? new Color(0.75f, 0.18f, 0.15f) : new Color(0.95f, 0.75f, 0.32f);
            c.C0 = A(col, 1f); c.C1 = A(col, 0f);
        }

        /// <summary>
        /// 벽·바닥에 맞은 자리: 불티, 먼지, 작은 파편, 탄흔. dust 는 맞은 면의 색 (먼지 색).
        /// </summary>
        public static void ImpactSurface(Vector3 pos, Vector3 normal, Vector3 dir, Color dust, bool decal, Collider on = null)
        {
            if (normal.sqrMagnitude < 1e-4f) normal = -dir;
            normal.Normalize();
            var refl = Vector3.Reflect(dir.normalized, normal);
            var hot = new Color(1f, 0.85f, 0.45f);

            ref var fl = ref Spawn(Mode.Billboard, CellStar, pos + normal * 0.03f, 0.05f);
            fl.Size0 = 0.16f; fl.Size1 = 0.2f;
            fl.Rot = Random.Range(0f, 360f);
            fl.C0 = A(hot, 0.95f); fl.C1 = A(hot, 0f);
            fl.Add = true;

            int n = Random.Range(3, 6);
            for (int i = 0; i < n; i++)
            {
                ref var s = ref Spawn(Mode.Stretch, CellSpark, pos + normal * 0.02f, Random.Range(0.12f, 0.28f));
                s.Vel = (refl * 0.6f + normal * 0.5f + Random.insideUnitSphere * 0.6f).normalized * Random.Range(4f, 9f);
                s.Grav = 9.8f;
                s.Drag = 2f;
                s.Size0 = s.Size1 = 0.016f;
                s.Len = 0.05f;
                s.C0 = A(hot, 1f); s.C1 = A(new Color(1f, 0.45f, 0.1f), 0f);
                s.Add = true;
            }

            var dc = Color.Lerp(dust, new Color(0.72f, 0.68f, 0.62f), 0.45f);
            for (int i = 0; i < 2; i++)
            {
                ref var d = ref Spawn(Mode.Billboard, CellPuff, pos + normal * 0.05f, Random.Range(0.5f, 0.9f));
                d.Vel = (normal + Random.insideUnitSphere * 0.5f) * Random.Range(0.6f, 1.4f);
                d.Drag = 3f;
                d.Grav = -0.15f;
                d.Size0 = 0.08f; d.Size1 = Random.Range(0.3f, 0.45f);
                d.Rot = Random.Range(0f, 360f); d.RotVel = Random.Range(-60f, 60f);
                d.C0 = A(dc, 0.55f); d.C1 = A(dc, 0f);
                d.FadeIn = 0.04f;
            }

            for (int i = 0; i < 3; i++)
            {
                ref var ch = ref Spawn(Mode.Billboard, CellChip, pos + normal * 0.03f, Random.Range(0.4f, 0.7f));
                ch.Vel = (normal * 0.8f + Random.insideUnitSphere * 0.7f).normalized * Random.Range(1.5f, 3.5f);
                ch.Grav = 9.8f;
                ch.Bounce = true;
                ch.FloorY = normal.y > 0.5f ? pos.y : pos.y - 1.1f;
                ch.Size0 = ch.Size1 = Random.Range(0.025f, 0.045f);
                ch.Rot = Random.Range(0f, 360f); ch.RotVel = Random.Range(-600f, 600f);
                var cc = Color.Lerp(dust, Color.black, Random.Range(0.1f, 0.4f));
                ch.C0 = A(cc, 1f); ch.C1 = A(cc, 0f);
            }

            if (decal) SpawnDecal(CellHole, pos, normal, Random.Range(0.06f, 0.09f), A(Color.white, 0.9f), 14f, on);
        }

        /// <summary>인형에 맞은 자리: 충격 고리, 솜·천 조각 (방어구면 푸른 불티와 쇳조각).</summary>
        public static void ImpactDoll(Vector3 pos, Vector3 dir, bool armored)
        {
            dir = dir.sqrMagnitude > 1e-4f ? dir.normalized : Vector3.forward;
            var back = -dir;
            ref var ring = ref Spawn(Mode.Billboard, CellRing, pos + back * 0.05f, 0.12f);
            ring.Size0 = 0.08f; ring.Size1 = 0.42f;
            var rc = armored ? new Color(0.7f, 0.85f, 1f) : new Color(1f, 0.95f, 0.9f);
            ring.C0 = A(rc, 0.9f); ring.C1 = A(rc, 0f);
            ring.Add = true;

            if (armored)
            {
                for (int i = 0; i < 6; i++)
                {
                    ref var s = ref Spawn(Mode.Stretch, CellSpark, pos, Random.Range(0.1f, 0.22f));
                    s.Vel = (back + Random.insideUnitSphere * 0.9f).normalized * Random.Range(4f, 8f);
                    s.Grav = 6f; s.Drag = 3f;
                    s.Size0 = s.Size1 = 0.016f; s.Len = 0.05f;
                    s.C0 = A(new Color(0.85f, 0.93f, 1f), 1f); s.C1 = A(new Color(0.4f, 0.6f, 1f), 0f);
                    s.Add = true;
                }
                for (int i = 0; i < 2; i++)
                {
                    ref var ch = ref Spawn(Mode.Billboard, CellChip, pos, 0.5f);
                    ch.Vel = (back + Random.insideUnitSphere).normalized * Random.Range(1.5f, 3f);
                    ch.Grav = 9.8f;
                    ch.Size0 = ch.Size1 = 0.03f;
                    ch.Rot = Random.Range(0f, 360f); ch.RotVel = Random.Range(-700f, 700f);
                    var mc = new Color(0.35f, 0.38f, 0.4f);
                    ch.C0 = A(mc, 1f); ch.C1 = A(mc, 0f);
                }
                return;
            }

            // 인형 속 솜이 터져 나와 천천히 떨어진다
            for (int i = 0; i < 4; i++)
            {
                ref var f = ref Spawn(Mode.Billboard, CellFluff, pos, Random.Range(0.6f, 1.1f));
                f.Vel = (back * 0.7f + dir * 0.3f * Random.value + Random.insideUnitSphere * 0.7f).normalized * Random.Range(0.8f, 2.4f);
                f.Grav = 1.2f; f.Drag = 3.5f;
                f.Size0 = Random.Range(0.05f, 0.08f); f.Size1 = f.Size0 * 1.4f;
                f.Rot = Random.Range(0f, 360f); f.RotVel = Random.Range(-90f, 90f);
                var w = new Color(0.98f, 0.96f, 0.92f);
                f.C0 = A(w, 1f); f.C1 = A(w, 0f);
            }
            for (int i = 0; i < 3; i++)
            {
                ref var ch = ref Spawn(Mode.Billboard, CellChip, pos, Random.Range(0.35f, 0.6f));
                ch.Vel = (dir * 0.6f + Random.insideUnitSphere).normalized * Random.Range(1.5f, 3.2f);
                ch.Grav = 9.8f;
                ch.Size0 = ch.Size1 = Random.Range(0.02f, 0.035f);
                ch.Rot = Random.Range(0f, 360f); ch.RotVel = Random.Range(-700f, 700f);
                var cc = new Color(0.95f, 0.8f, 0.75f);
                ch.C0 = A(cc, 1f); ch.C1 = A(cc, 0f);
            }
        }

        /// <summary>쓰러진 몸이 땅에 닿을 때 같은 낮은 먼지.</summary>
        public static void Dust(Vector3 pos, float size, Color color)
        {
            for (int i = 0; i < 5; i++)
            {
                float a = i * 1.2566f + Random.value;
                var d = new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a));
                ref var p = ref Spawn(Mode.Billboard, CellPuff, pos + d * size * 0.3f + Vector3.up * 0.05f, Random.Range(0.6f, 1f));
                p.Vel = d * Random.Range(0.8f, 1.6f) * size + Vector3.up * 0.2f;
                p.Drag = 3f;
                p.Size0 = 0.15f * size; p.Size1 = Random.Range(0.45f, 0.7f) * size;
                p.Rot = Random.Range(0f, 360f); p.RotVel = Random.Range(-40f, 40f);
                p.C0 = A(color, 0.45f); p.C1 = A(color, 0f);
                p.FadeIn = 0.05f;
            }
        }

        // ── 폭발 ─────────────────────────────

        /// <summary>파편 수류탄 폭발: 큰 빛, 불덩이, 파편과 불티, 퍼지는 먼지 고리, 솟는 연기, 바닥 그을음.</summary>
        public static void Explosion(Vector3 pos, float radius)
        {
            float k = Mathf.Clamp(radius / 6f, 0.4f, 1.6f);
            float ground = pos.y - 0.2f;
            Vector3 up = Vector3.up;
            if (Physics.Raycast(pos + Vector3.up * 0.3f, Vector3.down, out var gh, 4f, Layers.ShotMask, QueryTriggerInteraction.Ignore))
            {
                ground = gh.point.y;
                up = gh.normal;
                SpawnDecal(CellScorch, gh.point, gh.normal, radius * 0.75f, A(Color.white, 0.85f), 30f, gh.collider);
            }
            // 불빛: 너무 넓고 세면 빛이 닿는 끝이 바닥에 둥근 테로 보여서 범위와 세기를 줄였다
            Flash(pos + Vector3.up * 0.8f, new Color(1f, 0.66f, 0.32f), radius * 2.6f, 4.5f, 0.35f, true);

            var hot = new Color(1f, 0.92f, 0.6f);
            var fire = new Color(1f, 0.5f, 0.12f);
            // 번쩍
            ref var st = ref Spawn(Mode.Billboard, CellStar, pos + Vector3.up * 0.3f, 0.12f);
            st.Size0 = 2.6f * k; st.Size1 = 3.4f * k;
            st.Rot = Random.Range(0f, 360f);
            st.C0 = A(Color.white, 1f); st.C1 = A(hot, 0f);
            st.Add = true;
            // 둘레를 물들이는 큰 빛무리
            ref var glow = ref Spawn(Mode.Billboard, CellSoft, pos + Vector3.up * 0.6f, 0.28f);
            glow.Size0 = 3.5f * k; glow.Size1 = 5.5f * k;
            glow.C0 = A(fire, 0.55f); glow.C1 = A(fire, 0f);
            glow.Add = true;
            // 불덩이 몸통: 덮어 그리는 주황 덩어리라 밝은 땅 위에서도 묽게 바래지 않고, 식으며 검붉은 연기로 바뀐다
            var ember = new Color(0.95f, 0.42f, 0.1f);
            var soot = new Color(0.22f, 0.15f, 0.12f);
            for (int i = 0; i < 9; i++)
            {
                ref var f = ref Spawn(Mode.Billboard, CellPuff, pos + Random.insideUnitSphere * 0.6f * k + Vector3.up * 0.7f, Random.Range(0.5f, 0.8f));
                f.Vel = (Random.insideUnitSphere * 0.8f + Vector3.up * 1f) * Random.Range(2f, 4.2f) * k;
                f.Drag = 4.5f;
                f.Size0 = 1f * k; f.Size1 = Random.Range(2.4f, 3.3f) * k;
                f.Rot = Random.Range(0f, 360f); f.RotVel = Random.Range(-90f, 90f);
                f.C0 = A(ember, 0.95f); f.C1 = A(soot, 0f);
            }
            // 뜨거운 속불 (더해 그려 환하게)
            for (int i = 0; i < 9; i++)
            {
                ref var f = ref Spawn(Mode.Billboard, CellPuff, pos + Random.insideUnitSphere * 0.4f * k + Vector3.up * 0.6f, Random.Range(0.3f, 0.55f));
                f.Vel = (Random.insideUnitSphere + Vector3.up * 0.7f) * Random.Range(2f, 4.5f) * k;
                f.Drag = 5f;
                f.Size0 = 0.8f * k; f.Size1 = Random.Range(1.8f, 2.7f) * k;
                f.Rot = Random.Range(0f, 360f); f.RotVel = Random.Range(-120f, 120f);
                f.C0 = A(hot, 1f); f.C1 = A(fire, 0f);
                f.Add = true;
            }
            // 퍼지는 충격 고리
            ref var ring = ref Spawn(Mode.Flat, CellRing, new Vector3(pos.x, ground + 0.06f, pos.z), 0.35f);
            ring.Axis = up;
            ring.Size0 = 0.5f; ring.Size1 = radius * 2.2f;
            ring.C0 = A(new Color(1f, 0.9f, 0.75f), 0.7f); ring.C1 = A(Color.white, 0f);
            ring.Add = true;
            // 파편과 흙
            for (int i = 0; i < 22; i++)
            {
                ref var d = ref Spawn(Mode.Billboard, CellChip, pos + Vector3.up * 0.15f, Random.Range(0.6f, 1.2f));
                var dir = Random.insideUnitSphere; dir.y = Mathf.Abs(dir.y) * 1.4f + 0.2f;
                d.Vel = dir.normalized * Random.Range(4f, 10f) * Mathf.Sqrt(k);
                d.Grav = 9.8f;
                d.Bounce = true;
                d.FloorY = ground + 0.02f;
                d.Size0 = d.Size1 = Random.Range(0.04f, 0.09f);
                d.Rot = Random.Range(0f, 360f); d.RotVel = Random.Range(-720f, 720f);
                var dc = Color.Lerp(new Color(0.25f, 0.2f, 0.16f), new Color(0.1f, 0.09f, 0.08f), Random.value);
                d.C0 = A(dc, 1f); d.C1 = A(dc, 0f);
            }
            for (int i = 0; i < 18; i++)
            {
                ref var s = ref Spawn(Mode.Stretch, CellSpark, pos + Vector3.up * 0.2f, Random.Range(0.25f, 0.6f));
                s.Vel = (Random.insideUnitSphere + Vector3.up * 0.4f).normalized * Random.Range(8f, 18f);
                s.Grav = 9.8f; s.Drag = 2f;
                s.Size0 = s.Size1 = 0.03f; s.Len = 0.15f;
                s.C0 = A(hot, 1f); s.C1 = A(fire, 0f);
                s.Add = true;
            }
            // 바닥을 따라 퍼지는 먼지
            for (int i = 0; i < 8; i++)
            {
                float a = i * Mathf.PI * 2f / 8f + Random.value * 0.5f;
                var d = new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a));
                ref var p = ref Spawn(Mode.Billboard, CellPuff, new Vector3(pos.x, ground + 0.25f, pos.z) + d * 0.4f, Random.Range(1.2f, 1.8f));
                p.Vel = d * Random.Range(4f, 7f) * k + Vector3.up * 0.3f;
                p.Drag = 2.8f;
                p.Size0 = 0.5f * k; p.Size1 = Random.Range(1.6f, 2.3f) * k;
                p.Rot = Random.Range(0f, 360f); p.RotVel = Random.Range(-30f, 30f);
                var dc = new Color(0.55f, 0.5f, 0.44f);
                p.C0 = A(dc, 0.55f); p.C1 = A(dc, 0f);
                p.FadeIn = 0.08f;
            }
            // 솟아오르는 검은 연기 (늦게 사라진다)
            for (int i = 0; i < 12; i++)
            {
                ref var p = ref Spawn(Mode.Billboard, CellPuff, pos + Random.insideUnitSphere * 0.6f * k + Vector3.up * 0.4f, Random.Range(2.4f, 4f));
                p.Vel = new Vector3(Random.Range(-0.6f, 0.6f), Random.Range(1.2f, 2.6f), Random.Range(-0.6f, 0.6f)) * k;
                p.Drag = 0.9f;
                p.Size0 = 0.6f * k; p.Size1 = Random.Range(2.2f, 3.2f) * k;
                p.Rot = Random.Range(0f, 360f); p.RotVel = Random.Range(-25f, 25f);
                var sc = Color.Lerp(new Color(0.16f, 0.15f, 0.14f), new Color(0.38f, 0.36f, 0.34f), Random.value);
                p.C0 = A(sc, 0.7f); p.C1 = A(sc, 0f);
                p.FadeIn = 0.25f;
            }
        }

        /// <summary>섬광탄: 하얀 큰 번쩍임과 불티, 옅은 연기.</summary>
        public static void FlashBang(Vector3 pos)
        {
            Flash(pos + Vector3.up * 0.5f, new Color(0.9f, 0.95f, 1f), 14f, 8f, 0.35f, true);
            ref var st = ref Spawn(Mode.Billboard, CellStar, pos, 0.2f);
            st.Size0 = 3.2f; st.Size1 = 4f;
            st.Rot = Random.Range(0f, 360f);
            st.C0 = A(Color.white, 1f); st.C1 = A(new Color(0.8f, 0.9f, 1f), 0f);
            st.Add = true;
            ref var g = ref Spawn(Mode.Billboard, CellSoft, pos, 0.3f);
            g.Size0 = 2.5f; g.Size1 = 5f;
            g.C0 = A(Color.white, 0.9f); g.C1 = A(Color.white, 0f);
            g.Add = true;
            for (int i = 0; i < 12; i++)
            {
                ref var s = ref Spawn(Mode.Stretch, CellSpark, pos, Random.Range(0.2f, 0.4f));
                s.Vel = Random.onUnitSphere * Random.Range(6f, 12f);
                s.Grav = 6f; s.Drag = 2f;
                s.Size0 = s.Size1 = 0.025f; s.Len = 0.1f;
                s.C0 = A(Color.white, 1f); s.C1 = A(new Color(0.7f, 0.85f, 1f), 0f);
                s.Add = true;
            }
            for (int i = 0; i < 5; i++)
            {
                ref var p = ref Spawn(Mode.Billboard, CellPuff, pos + Random.insideUnitSphere * 0.3f, Random.Range(1.5f, 2.5f));
                p.Vel = Random.insideUnitSphere * 1.2f + Vector3.up * 0.6f;
                p.Drag = 1.5f;
                p.Size0 = 0.4f; p.Size1 = Random.Range(1.2f, 1.8f);
                p.Rot = Random.Range(0f, 360f); p.RotVel = Random.Range(-30f, 30f);
                var c = new Color(0.85f, 0.86f, 0.88f);
                p.C0 = A(c, 0.4f); p.C1 = A(c, 0f);
                p.FadeIn = 0.15f;
            }
        }

        /// <summary>총을 쏜 모습 한 번: 총구 불꽃·연기와 탄피. forceLight 면 총구 불빛을 꼭 켠다 (주인공).</summary>
        public static void FireWeapon(DollVisual v, bool forceLight)
        {
            if (v == null || v.Muzzle == null) return;
            v.SnapReady();
            var m = v.Muzzle;
            MuzzleFlash(m.position, m.forward, v.GunPower, v.GunSuppressed, forceLight, v.GunFlash);
            if (v.GunCasing >= 0)
            {
                v.EjectPort(out var port, out var right);
                float floor = v.transform.parent != null ? v.transform.parent.position.y : 0f;
                Casing(port, right, floor, v.GunCasing);
            }
        }

        /// <summary>1인칭 정조준에서 쏜 모습: 눈앞의 총구에서 작은 불꽃만. 배율 조준경으로 볼 때는 화면을 덮으므로 내지 않는다.</summary>
        public static void FireFirstPerson(DollVisual v, FirstPersonGun gun, Vector3 forward, bool scoped)
        {
            if (v == null || gun == null || scoped) return;
            MuzzleFlash(gun.MuzzlePosition, forward, v.GunPower * 0.6f, v.GunSuppressed, true, v.GunFlash * 0.45f, true);
            if (v.GunCasing < 0) return;
            var t = gun.transform;
            float floor = v.transform.parent != null ? v.transform.parent.position.y : 0f;
            Casing(t.TransformPoint(v.EjectLocal), (t.right * 0.9f + t.up * 0.3f - t.forward * 0.15f).normalized, floor, v.GunCasing);
        }

        // ── 매 프레임 ─────────────────────────────

        void LateUpdate()
        {
            float dt = Time.deltaTime;
            float now = Time.time;
            for (int i = 0; i < MaxLights; i++)
            {
                ref var l = ref m_Lights[i];
                if (!l.L.enabled) continue;
                if (now >= l.Until) { l.L.enabled = false; continue; }
                float t = (now - l.Start) / Mathf.Max(0.001f, l.Until - l.Start);
                l.L.intensity = l.Intensity * (1f - t * t);
            }

            if (dt > 0f) Simulate(dt);
            for (int i = 0; i < MaxDecals; i++)
                if (m_D[i].Life > 0f && dt > 0f) m_D[i].Age += dt;
            Build();
        }

        void Simulate(float dt)
        {
            for (int i = m_Count - 1; i >= 0; i--)
            {
                ref var p = ref m_P[i];
                if (p.Frames == 0) continue;
                p.Age += dt;
                if (p.Age >= p.Life)
                {
                    m_P[i] = m_P[--m_Count];
                    continue;
                }
                if (p.Mode == Mode.Beam || p.Mode == Mode.Flat && p.Vel == Vector3.zero) continue;
                p.Vel.y -= p.Grav * dt;
                if (p.Drag > 0f) p.Vel *= 1f / (1f + p.Drag * dt);
                p.Pos += p.Vel * dt;
                p.Rot += p.RotVel * dt;
                if (p.Bounce && p.Pos.y < p.FloorY)
                {
                    p.Pos.y = p.FloorY;
                    if (p.Vel.y < 0f)
                    {
                        p.Vel.y = -p.Vel.y * 0.3f;
                        p.Vel.x *= 0.45f; p.Vel.z *= 0.45f;
                        p.RotVel *= 0.4f;
                        if (p.Vel.y < 0.35f) { p.Vel = Vector3.zero; p.Grav = 0f; p.RotVel = 0f; }
                    }
                }
            }
        }

        Camera m_Cam;

        void Build()
        {
            if (m_Cam == null || !m_Cam.isActiveAndEnabled) m_Cam = Camera.main;
            int live = m_Count;
            for (int i = 0; i < MaxDecals; i++) if (DecalShown(i)) live++;
            if (m_Cam == null || live == 0) return;
            var ct = m_Cam.transform;
            Vector3 camPos = ct.position, R = ct.right, U = ct.up;
            int q = 0;
            for (int i = 0; i < MaxDecals; i++)
            {
                if (!DecalShown(i)) continue;
                Quad(ref m_D[i], q++, camPos, R, U);
            }
            for (int i = 0; i < m_Count; i++) { Quad(ref m_P[i], q++, camPos, R, U); m_P[i].Frames++; }

            m_Mesh.Clear(true);
            m_Mesh.SetVertices(m_V, 0, q * 4);
            m_Mesh.SetColors(m_C, 0, q * 4);
            m_Mesh.SetUVs(0, m_UV, 0, q * 4);
            m_Mesh.SetIndices(m_T, 0, q * 6, MeshTopology.Triangles, 0, false);
            m_Mesh.bounds = new Bounds(camPos, Vector3.one * 4000f);
            Graphics.DrawMesh(m_Mesh, Matrix4x4.identity, Mat, 0, null, 0, null, false, false);
        }

        /// <summary>살아 있고, 붙은 물체가 숨어 있지 않은 탄흔.</summary>
        bool DecalShown(int i)
        {
            ref var d = ref m_D[i];
            if (d.Life <= 0f || d.Age >= d.Life) return false;
            var o = m_DOwner[i];
            return ReferenceEquals(o, null) || (o != null && !o.Hidden);
        }

        void Quad(ref P p, int q, Vector3 camPos, Vector3 R, Vector3 U)
        {
            float t = p.Age / p.Life;
            float grow = 1f - (1f - t) * (1f - t);
            float size = Mathf.Lerp(p.Size0, p.Size1, grow);
            Color32 c = Color32.Lerp(p.C0, p.C1, t);
            if (p.FadeIn > 0f && p.Age < p.FadeIn) c.a = (byte)(c.a * (p.Age / p.FadeIn));
            // 탄흔·그을음은 마지막 3초 동안 옅어진다
            if (p.Mode == Mode.Flat && p.Life > 5f) c.a = (byte)(c.a * Mathf.Clamp01((p.Life - p.Age) / 3f));

            Vector3 a, b, cc, d; // 무늬 (0,0) (0,1) (1,1) (1,0) 자리
            switch (p.Mode)
            {
                case Mode.Billboard:
                {
                    float r = p.Rot * Mathf.Deg2Rad, cs = Mathf.Cos(r), sn = Mathf.Sin(r);
                    Vector3 x = (R * cs + U * sn) * (size * 0.5f), y = (U * cs - R * sn) * (size * 0.5f);
                    a = p.Pos - x - y; b = p.Pos - x + y; cc = p.Pos + x + y; d = p.Pos + x - y;
                    break;
                }
                case Mode.Flat:
                {
                    var n = p.Axis;
                    var t1 = Vector3.Cross(n, Mathf.Abs(n.y) > 0.9f ? Vector3.forward : Vector3.up).normalized;
                    t1 = Quaternion.AngleAxis(p.Rot, n) * t1;
                    var t2 = Vector3.Cross(n, t1);
                    t1 *= size * 0.5f; t2 *= size * 0.5f;
                    a = p.Pos - t1 - t2; b = p.Pos - t1 + t2; cc = p.Pos + t1 + t2; d = p.Pos + t1 - t2;
                    break;
                }
                default:
                {
                    Vector3 tail, head;
                    if (p.Mode == Mode.Beam)
                    {
                        Vector3 seg = p.Axis - p.Pos;
                        float L = seg.magnitude;
                        Vector3 dir = L > 1e-5f ? seg / L : Vector3.forward;
                        if (p.Travel > 0f)
                        {
                            float h = Mathf.Min(p.Age * p.Travel + p.Len * 0.5f, L);
                            head = p.Pos + dir * h;
                            tail = p.Pos + dir * Mathf.Max(0f, h - p.Len);
                        }
                        else { tail = p.Pos; head = p.Axis; }
                    }
                    else if (p.Mode == Mode.Spin)
                    {
                        var dir = new Vector3(Mathf.Cos(p.Rot), Mathf.Sin(p.Rot * 0.6f) * 0.6f, Mathf.Sin(p.Rot));
                        if (p.Vel == Vector3.zero) dir.y = 0f;
                        dir = dir.normalized * (p.Len * 0.5f);
                        tail = p.Pos - dir; head = p.Pos + dir;
                    }
                    else
                    {
                        float sp = p.Vel.magnitude;
                        Vector3 dir = sp > 1e-3f ? p.Vel / sp : Vector3.up;
                        head = p.Pos;
                        tail = p.Pos - dir * (p.Len + sp * 0.025f);
                    }
                    Vector3 along = head - tail;
                    Vector3 side = Vector3.Cross(along, camPos - (head + tail) * 0.5f);
                    if (side.sqrMagnitude < 1e-10f) side = R;
                    side = side.normalized * (size * 0.5f);
                    a = tail - side; b = tail + side; cc = head + side; d = head - side;
                    break;
                }
            }

            int v = q * 4;
            m_V[v] = a; m_V[v + 1] = b; m_V[v + 2] = cc; m_V[v + 3] = d;
            m_C[v] = m_C[v + 1] = m_C[v + 2] = m_C[v + 3] = c;
            float u0 = (p.Cell % 4) * 0.25f + 0.002f, v0 = (p.Cell / 4) * 0.25f + 0.002f, s = 0.246f;
            float blend = p.Add ? 0f : 1f;
            m_UV[v] = new Vector3(u0, v0, blend);
            m_UV[v + 1] = new Vector3(u0, v0 + s, blend);
            m_UV[v + 2] = new Vector3(u0 + s, v0 + s, blend);
            m_UV[v + 3] = new Vector3(u0 + s, v0, blend);
        }

        public static void ClearAll()
        {
            if (s_Instance == null) return;
            s_Instance.m_Count = 0;
            for (int i = 0; i < MaxDecals; i++) { s_Instance.m_D[i] = default; s_Instance.m_DOwner[i] = null; }
            for (int i = 0; i < MaxLights; i++) if (s_Instance.m_Lights[i].L != null) s_Instance.m_Lights[i].L.enabled = false;
        }

        // ── 무늬 모음 (처음 한 번 그린다) ─────────────────────────────

        static Texture2D Atlas
        {
            get
            {
                if (s_Atlas != null) return s_Atlas;
                const int N = 64, W = N * 4;
                var px = new Color32[W * W];
                for (int cell = 0; cell < 16; cell++)
                {
                    int ox = (cell % 4) * N, oy = (cell / 4) * N;
                    for (int y = 0; y < N; y++)
                        for (int x = 0; x < N; x++)
                        {
                            // u: 0..1 (왼→오), x,y: -1..1
                            float u = (x + 0.5f) / N, w = (y + 0.5f) / N;
                            float fx = u * 2f - 1f, fy = w * 2f - 1f;
                            px[(oy + y) * W + ox + x] = CellPixel(cell, u, w, fx, fy);
                        }
                }
                s_Atlas = new Texture2D(W, W, TextureFormat.RGBA32, true) { name = "효과 무늬", wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Bilinear };
                s_Atlas.SetPixels32(px);
                s_Atlas.Apply(true, true);
                return s_Atlas;
            }
        }

        static float Noise(float x, float y, float f, float seed)
            => Mathf.PerlinNoise(x * f + seed, y * f + seed * 1.7f);

        static Color32 Px(float g, float a) { byte b = (byte)(Mathf.Clamp01(g) * 255f); return new Color32(b, b, b, (byte)(Mathf.Clamp01(a) * 255f)); }

        static Color32 CellPixel(int cell, float u, float w, float x, float y)
        {
            float r = Mathf.Sqrt(x * x + y * y);
            float edge = Mathf.Clamp01((1f - r) * 6f); // 칸 가장자리는 투명하게
            switch (cell)
            {
                case CellSoft:
                    return Px(1f, Mathf.Pow(Mathf.Clamp01(1f - r), 1.6f));
                case CellPuff:
                {
                    float n = Noise(u, w, 5f, 3.1f) * 0.6f + Noise(u, w, 11f, 7.3f) * 0.4f;
                    float a = Mathf.Pow(Mathf.Clamp01(1f - r * (0.75f + 0.5f * n)), 1.3f) * (0.65f + 0.35f * n);
                    return Px(0.82f + 0.12f * n + 0.08f * y, a * edge);
                }
                case CellSpark:
                {
                    float d = Mathf.Sqrt(x * x * 0.9f + y * y * 9f);
                    float a = Mathf.Pow(Mathf.Clamp01(1f - d), 1.2f);
                    return Px(1f, a);
                }
                case CellStar:
                {
                    float ang = Mathf.Atan2(y, x);
                    float rays = Mathf.Pow(Mathf.Abs(Mathf.Cos(ang * 2.5f)), 10f) * Mathf.Clamp01(1f - r) * 1.2f;
                    float rays2 = Mathf.Pow(Mathf.Abs(Mathf.Cos(ang * 2.5f + 0.63f)), 14f) * Mathf.Clamp01(1f - r * 1.5f) * 0.8f;
                    float core = Mathf.Pow(Mathf.Clamp01(1f - r * 2.2f), 0.8f);
                    float glow = Mathf.Pow(Mathf.Clamp01(1f - r), 3f) * 0.5f;
                    return Px(1f, Mathf.Clamp01(core + rays + rays2 + glow) * edge);
                }
                case CellHole:
                {
                    float n = Noise(u, w, 9f, 1.3f);
                    float rr = r * (0.85f + 0.3f * n);
                    if (rr < 0.28f) return Px(0.04f, 1f);
                    float a = Mathf.Pow(Mathf.Clamp01(1f - (rr - 0.28f) / 0.6f), 1.8f) * 0.85f;
                    return Px(Mathf.Lerp(0.12f, 0.35f, (rr - 0.28f) / 0.6f), a * edge);
                }
                case CellScorch:
                {
                    float n = Noise(u, w, 4f, 5.5f) * 0.6f + Noise(u, w, 12f, 2.2f) * 0.4f;
                    float a = Mathf.Pow(Mathf.Clamp01(1f - r * (0.7f + 0.6f * n)), 0.9f) * 0.92f;
                    return Px(0.05f + 0.08f * n, a * edge);
                }
                case CellChip:
                {
                    float ang = Mathf.Atan2(y, x);
                    // 각진 다각형 (다섯 꼭짓점)
                    float seg = Mathf.PI * 2f / 5f;
                    float local = Mathf.Repeat(ang + 0.3f, seg) - seg * 0.5f;
                    float lim = 0.72f * Mathf.Cos(seg * 0.5f) / Mathf.Cos(local) * (0.85f + 0.15f * Mathf.Sin(ang * 3f));
                    float a = r < lim ? 1f : 0f;
                    return Px(x + y > 0f ? 1f : 0.7f, a);
                }
                case CellRing:
                {
                    float d = (r - 0.74f) / 0.14f;
                    return Px(1f, Mathf.Exp(-d * d) * edge);
                }
                case CellFlame:
                {
                    // u: 총구(0)에서 끝(1)으로. 가운데가 부풀고 끝이 가늘어지는 불길
                    float width = Mathf.Sin(Mathf.PI * Mathf.Pow(u, 0.55f)) * 0.95f + 0.05f;
                    float d = Mathf.Abs(y) / width;
                    float a = Mathf.Pow(Mathf.Clamp01(1f - d), 1.1f) * Mathf.Clamp01((1f - u) * 4f) * Mathf.Clamp01(u * 12f + 0.2f);
                    return Px(1f - 0.25f * d, a);
                }
                case CellCasing:
                {
                    // u: 길이, y: 둘레. 위쪽이 밝게 빛나는 원통, 끝에 뇌관 자리
                    float a = Mathf.Abs(y) < 0.55f && Mathf.Abs(x) < 0.94f ? 1f : 0f;
                    float g = 0.55f + 0.45f * Mathf.Clamp01(1f - Mathf.Abs(y + 0.2f) / 0.5f);
                    if (x < -0.8f) g *= 0.6f;
                    return Px(g, a);
                }
                case CellFluff:
                {
                    float n = Noise(u, w, 7f, 9.1f);
                    float a = Mathf.Clamp01((n * 1.4f - r * 1.1f) * 3f) * edge;
                    return Px(0.9f + 0.1f * n, a);
                }
            }
            return new Color32(0, 0, 0, 0);
        }
    }
}
