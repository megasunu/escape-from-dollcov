using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace Dollcov.Game
{
    /// <summary>
    /// 은신처 화면의 방을 그림 한 장으로 그려 두고 쓴다. 방과 카메라와 등불은 가만히 있는데, 방의 넓은 면을
    /// 해와 바닥 등으로 두 번씩 화소마다 칠하는 데 프레임의 4분의 3이 들었다. 카메라가 멈추면 방만 한 번 그려 두고,
    /// 그 뒤로는 같은 그물을 그 그림의 색으로 칠한다 (깊이와 가장자리는 그대로라 인형과의 앞뒤도 그대로다).
    /// 빛나는 부분과 빛무리는 늘 하던 대로 그 위에 그린다.
    /// 카메라나 빛, 화면 크기가 바뀌면 곧바로 예전처럼 그리다가 멈춘 뒤 다시 찍는다.
    /// 화질 높음은 해 그림자가 있어 인형의 그림자가 방에 지므로 늘 예전처럼 그린다.
    /// </summary>
    public partial class HideoutRoom
    {
        /// <summary>방의 그물만 모은 층 (그려 둘 때 인형을 빼고 방만 보려고 쓴다). 다른 곳에서는 쓰지 않는다.</summary>
        const int RoomLayer = 30;
        /// <summary>이만큼 잇달아 그대로면 멈춘 것으로 본다 (장면 수).</summary>
        const int StillFrames = 3;

        static readonly int s_SnowArea = Shader.PropertyToID("_SnowArea"), s_LampArea = Shader.PropertyToID("_LampArea");

        /// <summary>방의 색을 정하는 것들. 하나라도 바뀌면 그려 둔 그림을 버린다.</summary>
        struct View
        {
            public Built Room;
            public Vector3 Pos;
            public Quaternion Rot;
            public float Fov;
            public int W, H, Samples;
            public Color Sky, Side, Ground;

            public bool Same(in View o) => Room == o.Room && W == o.W && H == o.H && Samples == o.Samples
                // 카메라는 목표로 조금씩 다가가며 멈추므로 화소보다 훨씬 작은 차이는 같다고 본다
                && (Pos - o.Pos).sqrMagnitude < 1e-8f && Mathf.Abs(Fov - o.Fov) < 1e-3f
                && Mathf.Abs(Rot.x - o.Rot.x) + Mathf.Abs(Rot.y - o.Rot.y) + Mathf.Abs(Rot.z - o.Rot.z) + Mathf.Abs(Rot.w - o.Rot.w) < 1e-4f
                && Sky == o.Sky && Side == o.Side && Ground == o.Ground;
        }

        /// <summary>방의 질감 그물과 원래 재질 (카메라가 움직이거나 화질 높음일 때를 위해 깊이를 먼저 그린다).</summary>
        readonly List<(Renderer r, Material[] mats)> m_Walls = new List<(Renderer, Material[])>();
        Camera m_Main, m_ShotCam;
        RenderTexture m_Shot;
        Material m_ShotMat;
        Material[] m_ShotMats;
        bool m_NoShot, m_Painted;
        View m_View;
        int m_Still;

        /// <summary>새로 지은 방의 질감 그물을 모은다. 옛 방의 그림은 버린다.</summary>
        void CollectWalls()
        {
            m_Walls.Clear();
            m_Painted = false;
            m_Still = 0;
            foreach (var mr in m_Now.Root.GetComponentsInChildren<MeshRenderer>(true))
            {
                var m = mr.sharedMaterial;
                if (m == null || m.renderQueue >= (int)RenderQueue.Transparent - 100) continue; // 빛나는 부분과 빛무리
                mr.gameObject.layer = RoomLayer;
                var mats = DepthFirst.With(m);
                mr.sharedMaterials = mats;
                m_Walls.Add((mr, mats));
            }
        }

        void LateUpdate()
        {
            if (m_Now == null || m_NoShot) return;
            if (m_Main == null) m_Main = Camera.main;
            if (m_Main == null || m_Gfx >= 2 || Shader.GetGlobalVector(s_SnowArea) != Vector4.zero || Shader.GetGlobalVector(s_LampArea) != Vector4.zero)
            {
                Paint(false);
                m_Still = 0;
                return;
            }
            var t = m_Main.transform;
            var v = new View
            {
                Room = m_Now, Pos = t.position, Rot = t.rotation, Fov = m_Main.fieldOfView,
                W = m_Main.pixelWidth, H = m_Main.pixelHeight, Samples = Mathf.Max(1, QualitySettings.antiAliasing),
                Sky = RenderSettings.ambientSkyColor, Side = RenderSettings.ambientEquatorColor, Ground = RenderSettings.ambientGroundColor,
            };
            if (!v.Same(m_View) || (m_Painted && !m_Shot.IsCreated())) // 그래픽 장치를 잃으면 그림도 사라진다
            {
                // 견주는 기준은 바뀐 때에만 옮긴다. 아주 천천히 움직여도 쌓이면 다시 찍는다
                m_View = v;
                m_Still = 0;
                Paint(false);
                return;
            }
            if (m_Painted || ++m_Still < StillFrames) return;
            if (TakeShot()) Paint(true);
        }

        /// <summary>지금 카메라 자리에서 방의 질감 그물만 그려 둔다.</summary>
        bool TakeShot()
        {
            if (m_ShotMat == null)
            {
                var sh = Shader.Find("Dollcov/RoomShot");
                if (sh == null || !sh.isSupported) { m_NoShot = true; return false; }
                m_ShotMat = new Material(sh) { name = "그려 둔 방" };
                m_ShotMats = new[] { m_ShotMat };
                var go = new GameObject("방 찍는 카메라");
                go.transform.SetParent(transform, false);
                m_ShotCam = go.AddComponent<Camera>();
                m_ShotCam.enabled = false; // 부를 때만 그린다
            }
            if (m_Shot == null || m_Shot.width != m_View.W || m_Shot.height != m_View.H || m_Shot.antiAliasing != m_View.Samples)
            {
                DropShot();
                m_Shot = new RenderTexture(m_View.W, m_View.H, 24)
                {
                    name = "그려 둔 방", antiAliasing = m_View.Samples, filterMode = FilterMode.Point, wrapMode = TextureWrapMode.Clamp, useMipMap = false,
                };
                m_ShotMat.mainTexture = m_Shot;
            }
            if (!m_Shot.IsCreated() && !m_Shot.Create()) { m_NoShot = true; return false; }
            m_ShotCam.CopyFrom(m_Main);
            m_ShotCam.enabled = false;
            m_ShotCam.targetTexture = m_Shot;
            m_ShotCam.cullingMask = 1 << RoomLayer;
            m_ShotCam.Render();
            m_ShotCam.targetTexture = null;
            return true;
        }

        /// <summary>방을 그려 둔 그림으로 칠하거나(참) 원래 재질로 되돌린다.</summary>
        void Paint(bool shot)
        {
            if (m_Painted == shot) return;
            m_Painted = shot;
            foreach (var (r, mats) in m_Walls) if (r != null) r.sharedMaterials = shot ? m_ShotMats : mats;
        }

        void DropShot()
        {
            if (m_Shot == null) return;
            m_Shot.Release();
            Destroy(m_Shot);
            m_Shot = null;
        }

        /// <summary>걸어 다니러 나가거나 출격하면 그림이 차지한 기억 자리를 돌려준다.</summary>
        void OnDisable()
        {
            Paint(false);
            m_Still = 0;
            DropShot();
        }
    }
}
