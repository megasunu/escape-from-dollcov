using UnityEngine;

namespace Dollcov.Game
{
    /// <summary>
    /// 1인칭 정조준에서 카메라 앞에 보이는 총. 인형이 든 총과 같은 그물을 쓰고, 조준선이 화면 한가운데에 오게 놓는다.
    /// 배율 조준경으로 보는 동안에는 조준경 화면(RaidHud)이 대신하므로 감춘다.
    /// </summary>
    public class FirstPersonGun : MonoBehaviour
    {
        DollVisual m_Doll;
        MeshFilter m_Gun;
        MeshRenderer m_GunR;
        int m_Version = -1;
        float m_Kick, m_Lower, m_Reload, m_Bob;

        public Vector3 MuzzlePosition => transform.TransformPoint(m_Doll.Muzzle.localPosition);

        public static FirstPersonGun Create(Transform camera, DollVisual doll)
        {
            var go = new GameObject("1인칭 총");
            go.transform.SetParent(camera, false);
            var g = go.AddComponent<FirstPersonGun>();
            g.m_Doll = doll;
            g.m_Gun = Part(go, "총 모양", out g.m_GunR);
            go.SetActive(false);
            return g;
        }

        static MeshFilter Part(GameObject root, string name, out MeshRenderer r)
        {
            var go = new GameObject(name);
            go.transform.SetParent(root.transform, false);
            var f = go.AddComponent<MeshFilter>();
            r = go.AddComponent<MeshRenderer>();
            r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            r.lightProbeUsage = UnityEngine.Rendering.LightProbeUsage.Off;
            r.reflectionProbeUsage = UnityEngine.Rendering.ReflectionProbeUsage.Off;
            return f;
        }

        /// <summary>쏠 때 총이 뒤로 밀린다.</summary>
        public void Kick(float strength) => m_Kick = Mathf.Min(1.6f, m_Kick * 0.4f + strength);

        /// <summary>매 프레임: 보일지, 재장전 중인지, 총을 내릴지(근접 공격), 걷는 속도에 따른 흔들림.</summary>
        public void Tick(bool visible, bool reloading, bool lower, float speed)
        {
            if (m_Version != m_Doll.GunVersion)
            {
                m_Version = m_Doll.GunVersion;
                m_Gun.sharedMesh = m_Doll.GunMesh;
                if (m_Doll.GunMesh != null) m_GunR.sharedMaterial = m_Doll.GunMaterial;
            }
            float dt = Time.deltaTime;
            m_Kick = Mathf.MoveTowards(m_Kick, 0f, dt * (4f + 8f * m_Kick));
            m_Lower = Mathf.MoveTowards(m_Lower, lower ? 1f : 0f, dt * 5f);
            m_Reload = Mathf.MoveTowards(m_Reload, reloading ? 1f : 0f, dt * 4f);
            m_Bob += speed * dt * 2.6f;
            // 눈에서 조준기까지: 긴 총은 볼에 붙이고, 권총은 팔을 뻗어 든다
            float reach = m_Doll.LongGun ? 0.27f : 0.42f;
            float sway = Mathf.Min(1f, speed / 3f) * 0.0012f;
            var p = new Vector3(Mathf.Sin(m_Bob) * sway, -m_Doll.SightY - Mathf.Abs(Mathf.Cos(m_Bob)) * sway, reach - m_Doll.SightZ);
            float low = m_Lower * m_Lower * (3f - 2f * m_Lower);
            p += new Vector3(0.03f * low, -0.12f * low, -0.022f * m_Kick);
            // 재장전: 총을 비스듬히 세워 탄창이 빠지고 들어가는 옆면을 보인다
            float load = m_Reload * m_Reload * (3f - 2f * m_Reload) * (1f - low);
            p += (m_Doll.LongGun ? new Vector3(0.07f, -0.005f, 0.18f) : new Vector3(0.02f, 0.02f, 0f)) * load;
            var turn = (m_Doll.LongGun ? new Vector3(-22f, -38f, -28f) : new Vector3(-20f, -42f, -18f)) * load;
            transform.localPosition = p;
            transform.localRotation = Quaternion.Euler(low * 22f + turn.x, low * -14f + turn.y, low * 12f + turn.z);
            if (gameObject.activeSelf != visible) gameObject.SetActive(visible);
        }
    }
}
