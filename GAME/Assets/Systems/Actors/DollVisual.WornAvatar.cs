using System.Collections.Generic;
using Dollcov.Core.Gear;
using UnityEngine;

namespace Dollcov.Game
{
    /// <summary>
    /// 완성형 외형에 장비를 걸칠 때 필요한 것: 모형의 그물을 재어 몸의 치수를 얻고, 머리 방어구와 배낭에 걸리는 머리카락을 옮긴다.
    /// 옮긴 그물은 그 인형만 쓰는 사본이고, 벗으면 본디 그물로 돌아간다.
    /// </summary>
    public partial class DollVisual
    {
        static readonly Dictionary<AvatarLibrary.Model, WornFit> s_AvatarFits = new Dictionary<AvatarLibrary.Model, WornFit>();
        Mesh m_PressedMesh;

        /// <summary>작은 쪽에서 part 만큼의 자리에 있는 값 (몇 안 되는 튀는 점을 빼려고).</summary>
        static float Most(List<float> v, float part, float none)
        {
            if (v.Count == 0) return none;
            v.Sort();
            return v[Mathf.Clamp((int)(v.Count * part), 0, v.Count - 1)];
        }

        static WornFit AvatarFit(AvatarLibrary.Model a, Skeleton sk)
        {
            if (s_AvatarFits.TryGetValue(a, out var have)) return have;
            var pos = a.Mesh.vertices;
            var bone = a.Mesh.boneWeights;
            var f = new WornFit
            {
                HipY = sk.HipY, Height = sk.Height, SpineY = sk.T(0.88f), HeadY = sk.HeadY, Calf = sk.Calf,
                Shoulder = new System.Numerics.Vector3(sk.ShoulderX, sk.T(1.26f), sk.ShoulderZ), ArmR = 0.045f,
            };

            // 몸통: 높이마다 옆, 앞, 뒤
            for (int r = 0; r < WornFit.Rows.Length; r++)
            {
                float y = f.T(WornFit.Rows[r]);
                List<float> x = new List<float>(), front = new List<float>(), back = new List<float>();
                for (int i = 0; i < pos.Length; i++)
                {
                    int b = bone[i].boneIndex0;
                    if (b != AvatarLibrary.Spine && b != AvatarLibrary.Hips || Mathf.Abs(pos[i].y - y) > 0.018f) continue;
                    x.Add(Mathf.Abs(pos[i].x));
                    if (Mathf.Abs(pos[i].x) < 0.075f) (pos[i].z > 0f ? front : back).Add(Mathf.Abs(pos[i].z));
                }
                f.X[r] = Most(x, 0.97f, r > 0 ? f.X[r - 1] * 0.85f : 0.1f) + 0.004f;
                f.Front[r] = Mathf.Max(0.055f, Most(front, 0.97f, r > 0 ? f.Front[r - 1] * 0.85f : 0.1f)) + 0.003f;
                f.Back[r] = Mathf.Max(0.05f, Most(back, 0.97f, r > 0 ? f.Back[r - 1] * 0.85f : 0.07f)) + 0.003f;
            }

            // 머리: 이마 높이에서 머리카락까지의 반지름과 꼭대기
            List<float> round = new List<float>(), top = new List<float>();
            var mid = Vector2.zero;
            int n = 0;
            for (int pass = 0; pass < 2; pass++)
            {
                for (int i = 0; i < pos.Length; i++)
                {
                    int b = bone[i].boneIndex0;
                    float y = pos[i].y - sk.HeadY;
                    if (b != AvatarLibrary.Head && b != AvatarLibrary.Hair) continue;
                    if (pass == 1 && Mathf.Abs(pos[i].x) < 0.03f) top.Add(y);
                    if (y < 0.02f || y > 0.07f) continue;
                    if (pass == 0) { mid += new Vector2(pos[i].x, pos[i].z); n++; }
                    else round.Add(new Vector2(pos[i].x, pos[i].z - mid.y).magnitude);
                }
                if (pass == 0 && n > 0) mid /= n;
            }
            f.HeadK = Mathf.Clamp((Most(round, 0.8f, 0.12f) + 0.004f) / 0.2f, 0.56f, 0.82f);
            f.HeadAt = new System.Numerics.Vector3(0f, Most(top, 0.97f, 0.115f) + 0.008f - 0.24f * f.HeadK, mid.y + 0.012f * f.HeadK);

            // 정강이와 발 (왼쪽)
            f.AnkleH = a.Joints[AvatarLibrary.AnkleL].y;
            var knee = a.Joints[AvatarLibrary.KneeL];
            for (int r = 0; r < f.CalfR.Length; r++)
            {
                float y = knee.y - sk.Calf * (0.25f + 0.25f * r);
                var d = new List<float>();
                for (int i = 0; i < pos.Length; i++)
                    if ((bone[i].boneIndex0 == AvatarLibrary.KneeL || bone[i].boneIndex0 == AvatarLibrary.AnkleL) && Mathf.Abs(pos[i].y - y) < 0.02f)
                        d.Add(new Vector2(pos[i].x - knee.x, pos[i].z - knee.z).magnitude);
                f.CalfR[r] = Most(d, 0.9f, 0.05f);
            }
            float x0 = 9f, x1 = -9f, z0 = 9f, z1 = -9f, up = 0f;
            for (int i = 0; i < pos.Length; i++)
            {
                if (bone[i].boneIndex0 != AvatarLibrary.AnkleL) continue;
                var p = pos[i] - a.Joints[AvatarLibrary.AnkleL];
                x0 = Mathf.Min(x0, p.x); x1 = Mathf.Max(x1, p.x); z0 = Mathf.Min(z0, p.z); z1 = Mathf.Max(z1, p.z);
                if (p.z > 0.03f && p.z < 0.06f) up = Mathf.Max(up, p.y + f.AnkleH);
            }
            if (x1 > x0)
            {
                f.FootW = (x1 - x0) * 0.5f; f.FootX = (x0 + x1) * 0.5f; f.FootBack = -z0; f.FootFront = z1;
                f.FootTop = Mathf.Max(0.05f, up) - f.AnkleH;
            }
            return s_AvatarFits[a] = f;
        }

        /// <summary>머리 방어구 밖의 머리카락은 안으로 누르고, 등 뒤로 늘어진 머리카락은 배낭을 타고 넘어 그 뒤로 떨어지게 한다.</summary>
        void PressHair(WornShape shape)
        {
            ReleasePressed();
            if (m_AvatarSkin == null || shape == null || (shape.Set.Helmet == 0 && !shape.Set.HasPack)) return;
            var src = m_Avatar.Mesh;
            var pos = src.vertices;
            var bone = src.boneWeights;
            bool moved = false;
            for (int i = 0; i < pos.Length; i++)
            {
                int b = bone[i].boneIndex0;
                if (b != AvatarLibrary.Head && b != AvatarLibrary.Hair) continue;
                var p = new System.Numerics.Vector3(pos[i].x, pos[i].y - m_Avatar.HeadY, pos[i].z);
                if (shape.Press(ref p)) { pos[i] = new Vector3(p.X, p.Y + m_Avatar.HeadY, p.Z); moved = true; }
                if (shape.Drape(pos[i].x, pos[i].y, ref pos[i].z)) moved = true;
            }
            if (!moved) return;
            m_PressedMesh = Instantiate(src);
            m_PressedMesh.name = src.name + " (누름)";
            m_PressedMesh.vertices = pos;
            m_AvatarSkin.sharedMesh = m_PressedMesh;
        }

        void ReleasePressed()
        {
            if (m_PressedMesh == null) return;
            if (m_AvatarSkin != null && m_Avatar != null) m_AvatarSkin.sharedMesh = m_Avatar.Mesh;
            Destroy(m_PressedMesh);
            m_PressedMesh = null;
        }
    }
}
