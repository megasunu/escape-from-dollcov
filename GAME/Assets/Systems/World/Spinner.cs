using UnityEngine;

namespace Dollcov.Game
{
    /// <summary>바람에 천천히 도는 것: 풍차 날개, 회전목마, 관람차. 바람이 세졌다 약해지듯 빠르기가 바뀐다. 보기만 하는 것이라 충돌은 움직이지 않는다.</summary>
    public class Spinner : MonoBehaviour
    {
        public Vector3 Axis = Vector3.up;
        /// <summary>1초에 도는 각도.</summary>
        public float Speed = 10f;
        public float Seed;
        /// <summary>함께 돌되 늘 똑바로 서 있는 것 (관람차 객실).</summary>
        public Transform[] Upright;

        void Update()
        {
            float wind = 0.35f + 0.9f * Mathf.PerlinNoise(Time.time * 0.07f, Seed);
            transform.Rotate(Axis, Speed * wind * Time.deltaTime, Space.Self);
            if (Upright != null) foreach (var t in Upright) t.rotation = transform.parent.rotation;
        }
    }
}
