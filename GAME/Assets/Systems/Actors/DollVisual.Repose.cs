using UnityEngine;

namespace Dollcov.Game
{
    /// <summary>
    /// 은신처의 하루에 맞춘 자세: 침대에 누워 담요를 덮고 자기, 앉거나 벽에 기대어 졸기, 찻잔을 들고 홀짝이기.
    /// 앉기와 만지기(DollVisual.Rest.cs)에 덧입히며, 세기가 모두 0 이면 아무것도 바꾸지 않는다.
    /// </summary>
    public partial class DollVisual
    {
        float m_LieW, m_DozeW, m_LeanWall, m_TeaW, m_BedTop;
        Vector3 m_Pillow, m_HeadWay;
        bool m_Reposed;
        GameObject m_Blanket, m_Cup;
        static Mesh s_Blanket, s_Cup;

        /// <summary>누운 정도(0~1)와 베개의 자리(세계 좌표), 머리가 향하는 쪽, 요 위의 높이.</summary>
        public void SetLying(float weight, Vector3 pillow, Vector3 headWay, float top)
        {
            m_LieW = Mathf.Clamp01(weight);
            m_Pillow = pillow; m_HeadWay = headWay; m_BedTop = top;
        }

        /// <summary>눈을 감고 조는 정도, 벽에 등을 기댄 정도, 찻잔을 든 정도.</summary>
        public void SetRepose(float doze, float lean, float tea)
        {
            m_DozeW = Mathf.Clamp01(doze); m_LeanWall = Mathf.Clamp01(lean); m_TeaW = Mathf.Clamp01(tea);
        }

        /// <summary>자는 얼굴을 할 때인지.</summary>
        bool Sleeping => m_LieW > 0.35f || m_DozeW > 0.35f;

        /// <summary>몸 전체의 자리를 먼저 잡는다: 팔과 손은 이 자리에서 다시 셈한다. PoseRest 앞에서 부른다.</summary>
        void PlaceRepose()
        {
            if (m_LieW <= 0f && m_LeanWall <= 0f)
            {
                if (m_Reposed) { m_Reposed = false; Model.localPosition = m_RestShift; }
                return;
            }
            m_Reposed = true;
            if (m_LieW > 0f)
            {
                // 걸터앉은 자리에서 다리를 올리며 등을 대고 눕는다
                float w = Smooth01(m_LieW);
                var home = Model.parent;
                var lie = Quaternion.LookRotation(Vector3.up, m_HeadWay);
                var at = m_Pillow - m_HeadWay * m_Sk.HeadY; at.y = m_BedTop + 0.11f * m_Sk.Height + Mathf.Sin(w * Mathf.PI) * 0.12f;
                Model.SetPositionAndRotation(Vector3.Lerp(home.position, at, w), Quaternion.Slerp(home.rotation, lie, w));
                return;
            }
            // 벽까지의 남은 틈만큼 등을 뒤로 옮긴다
            Model.localPosition = m_RestShift + new Vector3(0f, 0f, -0.13f * Smooth01(m_LeanWall));
        }

        /// <summary>고개와 팔을 덧입힌다. 앉기·이야기 자세를 잡은 뒤에 부른다.</summary>
        void PoseRepose()
        {
            float lie = Smooth01(m_LieW), doze = Smooth01(m_DozeW), lean = Smooth01(m_LeanWall), tea = Smooth01(m_TeaW) * (1f - lie);
            ShowBlanket(lie);
            ShowCup(tea > 0.02f);
            if (lie <= 0f && doze <= 0f && lean <= 0f && tea <= 0f) return;
            if (m_RestPhase < 0f) m_RestPhase = Random.value * 20f;
            float t = Time.time + m_RestPhase, breath = Mathf.Sin(t * 1.1f);
            float hip = m_Hips.localPosition.y;
            if (lie > 0f)
            {
                // 고개를 살짝 옆으로, 두 손은 배 위에 포갠다
                m_Spine.localRotation = Quaternion.Slerp(m_Spine.localRotation, Quaternion.identity, lie);
                m_Head.localRotation = Quaternion.Slerp(m_Head.localRotation, Quaternion.Euler(9f, m_RestPhase > 10f ? 14f : -14f, 0f), lie);
                Fold(new Vector3(0f, hip + 0.17f * m_Sk.Height, 0.13f + breath * 0.004f), lie);
                return;
            }
            if (lean > 0f)
            {
                // 등은 벽에, 발은 조금 앞에. 팔은 허리께에 모은다
                m_Spine.localRotation *= Quaternion.Euler(-5f * lean, 0f, 0f);
                m_LegL.localRotation *= Quaternion.Euler(-9f * lean, 0f, 0f); m_LegR.localRotation *= Quaternion.Euler(-13f * lean, 0f, 0f);
                m_KneeR.localRotation *= Quaternion.Euler(9f * lean, 0f, 0f);
                Fold(new Vector3(0f, hip + 0.16f * m_Sk.Height, 0.17f), lean);
            }
            if (doze > 0f)
            {
                // 꾸벅이는 고개: 천천히 숙였다가 조금 든다
                m_Spine.localRotation *= Quaternion.Euler((m_SitW > 0.5f ? -11f : 0f) * doze, 0f, 0f);
                float nod = 17f + breath * 1.5f + 5f * Mathf.Max(0f, Mathf.Sin(t * 0.23f));
                m_Head.localRotation = Quaternion.Slerp(m_Head.localRotation, Quaternion.Euler(nod, 0f, m_RestPhase > 10f ? 9f : -9f), doze);
            }
            if (tea > 0f) Sip(t, tea);
        }

        /// <summary>두 손을 at(모형 좌표)에 포갠다.</summary>
        void Fold(Vector3 at, float w)
        {
            BlendArm(m_ArmL, m_ElbowL, m_WristL, Model.TransformPoint(at + new Vector3(-0.07f, 0f, 0.01f)), Model.rotation * HandBasis(Vector3.back, new Vector3(1f, -0.1f, 0.05f)), new Vector3(-0.85f, -0.45f, -0.3f), w);
            BlendArm(m_ArmR, m_ElbowR, m_WristR, Model.TransformPoint(at + new Vector3(0.07f, 0.02f, 0.02f)), Model.rotation * HandBasis(Vector3.forward, new Vector3(-1f, -0.1f, 0.05f)), new Vector3(0.85f, -0.45f, -0.3f), w);
        }

        /// <summary>오른손의 찻잔: 가슴 앞에 들고 있다가 이따금 입가로 가져간다.</summary>
        void Sip(float t, float w)
        {
            float lift = Smooth01(Mathf.Clamp01(Mathf.Sin(t * 0.62f) * 3f - 1.7f));
            var spine = m_Spine.localPosition;
            float chin = m_Spine.InverseTransformPoint(m_Head.position).y;
            var rest = new Vector3(0.1f, Mathf.Lerp(0.14f, chin * 0.42f, 0.5f), 0.27f);
            var mouth = new Vector3(0.025f, chin + 0.01f, 0.2f);
            var cup = m_Spine.TransformPoint(Vector3.Lerp(rest, mouth, lift));
            var turn = m_Spine.rotation;
            // 손가락은 잔을 감싸며 앞 왼쪽으로, 손등은 바깥으로
            var hand = turn * HandBasis(new Vector3(0.9f, 0f, 0.35f), new Vector3(-0.35f, 0.25f, 1f));
            BlendArm(m_ArmR, m_ElbowR, m_WristR, cup - turn * new Vector3(-0.3f, 0.1f, 1f).normalized * (0.085f * m_HandScale), hand, new Vector3(0.75f, -0.8f, -0.1f), w);
            m_Head.localRotation *= Quaternion.Euler(-6f * lift * w, 0f, 0f);
            if (m_Cup == null) return;
            m_Cup.transform.SetPositionAndRotation(cup, turn * Quaternion.Euler(-32f * lift, 0f, 0f));
            m_Cup.transform.localScale = Vector3.one * Mathf.Clamp01(w * 2f);
        }

        void ShowCup(bool on)
        {
            if (!on) { if (m_Cup != null && m_Cup.activeSelf) m_Cup.SetActive(false); return; }
            if (m_Cup == null)
            {
                if (s_Cup == null) s_Cup = CupMesh();
                m_Cup = Loose("찻잔", s_Cup, new Color(0.9f, 0.87f, 0.8f));
            }
            if (!m_Cup.activeSelf) m_Cup.SetActive(true);
        }

        /// <summary>가슴 아래를 덮는 담요. 누울수록 펴지고, 일어나면 걷힌다.</summary>
        void ShowBlanket(float w)
        {
            if (w < 0.4f) { if (m_Blanket != null && m_Blanket.activeSelf) m_Blanket.SetActive(false); return; }
            if (m_Blanket == null)
            {
                if (s_Blanket == null) s_Blanket = BlanketMesh();
                m_Blanket = Loose("담요", s_Blanket, new Color(0.5f, 0.55f, 0.62f));
            }
            if (!m_Blanket.activeSelf) m_Blanket.SetActive(true);
            float grow = Smooth01((w - 0.4f) / 0.6f);
            // 머리 쪽 끝은 가슴 높이에 오고, 발끝을 넘어 덮는다
            var chest = m_Pillow - m_HeadWay * (0.36f * m_Sk.Height); chest.y = m_BedTop - 0.01f;
            float length = m_Sk.HeadY - 0.36f * m_Sk.Height + 0.14f;
            m_Blanket.transform.SetPositionAndRotation(chest, Quaternion.LookRotation(-m_HeadWay, Vector3.up));
            m_Blanket.transform.localScale = new Vector3(1f, 0.35f + 0.65f * grow + Mathf.Sin(Time.time * 1.1f + m_RestPhase) * 0.012f, length * Mathf.Lerp(0.5f, 1f, grow));
        }

        GameObject Loose(string name, Mesh mesh, Color color)
        {
            var go = new GameObject(name);
            go.transform.SetParent(Model.parent, false);
            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            var r = go.AddComponent<MeshRenderer>();
            r.sharedMaterial = Mats.Get(color);
            r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            r.lightProbeUsage = UnityEngine.Rendering.LightProbeUsage.Off;
            r.reflectionProbeUsage = UnityEngine.Rendering.ReflectionProbeUsage.Off;
            return go;
        }

        /// <summary>담요: 가로로 둥글게 솟고 발치로 갈수록 낮아지는 천. 길이(z)는 0~1, 너비 0.86m.</summary>
        static Mesh BlanketMesh()
        {
            const int NX = 12, NZ = 8;
            var v = new Vector3[(NX + 1) * (NZ + 1)];
            var t = new int[NX * NZ * 6];
            for (int j = 0; j <= NZ; j++)
                for (int i = 0; i <= NX; i++)
                {
                    float u = i / (float)NX * 2f - 1f, z = j / (float)NZ;
                    float body = Mathf.Exp(-u * u * 5.5f) * Mathf.Lerp(0.24f, 0.17f, z), toes = Mathf.Exp(-(z - 0.9f) * (z - 0.9f) * 160f) * Mathf.Exp(-u * u * 9f) * 0.07f;
                    float h = 0.03f + body + toes + Mathf.Sin(u * 9f + z * 7f) * 0.006f;
                    if (i == 0 || i == NX || j == NZ) h = -0.03f;   // 가장자리는 요에 붙는다
                    v[j * (NX + 1) + i] = new Vector3(u * 0.43f, h, z);
                }
            int n = 0;
            for (int j = 0; j < NZ; j++)
                for (int i = 0; i < NX; i++)
                {
                    int a = j * (NX + 1) + i, b = a + NX + 1;
                    t[n++] = a; t[n++] = b; t[n++] = a + 1; t[n++] = a + 1; t[n++] = b; t[n++] = b + 1;
                }
            var m = new Mesh { name = "담요", vertices = v, triangles = t };
            m.RecalculateNormals(); m.RecalculateBounds();
            return m;
        }

        /// <summary>손잡이 달린 작은 잔 (원점은 잔의 가운데).</summary>
        static Mesh CupMesh()
        {
            var v = new System.Collections.Generic.List<Vector3>(); var t = new System.Collections.Generic.List<int>();
            const int S = 12;
            void Ring(float r0, float y0, float r1, float y1, bool inward)
            {
                int b = v.Count;
                for (int i = 0; i <= S; i++) { float a = i * Mathf.PI * 2f / S; var d = new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a)); v.Add(d * r0 + Vector3.up * y0); v.Add(d * r1 + Vector3.up * y1); }
                for (int i = 0; i < S; i++)
                {
                    int k = b + i * 2;
                    if (inward) t.AddRange(new[] { k, k + 2, k + 1, k + 1, k + 2, k + 3 }); else t.AddRange(new[] { k, k + 1, k + 2, k + 2, k + 1, k + 3 });
                }
            }
            Ring(0.026f, -0.035f, 0.038f, 0.035f, false); Ring(0.034f, 0.035f, 0.024f, -0.028f, true);
            Ring(0.038f, 0.035f, 0.034f, 0.035f, false); Ring(0f, -0.035f, 0.026f, -0.035f, true); Ring(0.032f, 0.018f, 0f, 0.018f, false);
            var m = new Mesh { name = "찻잔" };
            m.SetVertices(v); m.SetTriangles(t, 0); m.RecalculateNormals(); m.RecalculateBounds();
            return m;
        }
    }
}
