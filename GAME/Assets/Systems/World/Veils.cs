using System.Collections.Generic;
using Dollcov.Core.Progress;
using UnityEngine;

namespace Dollcov.Game
{
    /// <summary>
    /// 점무늬로 비치는 재질. 겉면 재질마다 잘라 내기를 켠 짝을 하나씩 두고, 가리는 동안에만 바꿔 건다 (<see cref="Occluder"/>).
    /// 짝은 겉면 종류와 깊이 먼저 그리기를 그대로 잇는다.
    /// </summary>
    public static class Veils
    {
        const string Key = "_VEIL";
        static readonly int s_At = Shader.PropertyToID("_VeilAt"), s_Ring = Shader.PropertyToID("_VeilRing"), s_Foot = Shader.PropertyToID("_VeilFoot"),
            s_Fade = Shader.PropertyToID("_VeilFade"), s_Jut = Shader.PropertyToID("_VeilJut"), s_Box = Shader.PropertyToID("_VeilBox");
        static readonly Dictionary<Material, Material> s_Twin = new Dictionary<Material, Material>(), s_Plain = new Dictionary<Material, Material>();
        static MaterialPropertyBlock s_Block;
        static readonly int s_Hung = Shader.PropertyToID("_VeilHung");
        static Vector3 s_Cam, s_Chest;

        /// <summary>구멍이 열린 정도 0~1.</summary>
        public static float Strength { get; private set; }

        /// <summary>카메라가 매 장면 건다.</summary>
        public static void Aim(Vector3 cam, Vector3 feet, float strength)
        {
            s_Cam = cam; s_Chest = feet + Vector3.up * SeeThrough.Chest;
            Strength = strength;
            Shader.SetGlobalVector(s_At, new Vector4(s_Chest.x, s_Chest.y, s_Chest.z, strength));
            Shader.SetGlobalVector(s_Ring, new Vector4(SeeThrough.Inner, SeeThrough.Outer, SeeThrough.Most, SeeThrough.Chest));
            Shader.SetGlobalVector(s_Foot, new Vector4(SeeThrough.FootLow, SeeThrough.FootHigh, SeeThrough.JutOut, SeeThrough.JutUp));
        }

        /// <summary>머리 위의 줄과 거기 걸린 것(<see cref="OverheadView"/>)에 늘 열어 두는 구멍. 충돌체가 없어 가렸는지 따로 재지 않는다.</summary>
        public static void AimHung(float strength) => Shader.SetGlobalFloat(s_Hung, strength);

        static System.Numerics.Vector3 N(Vector3 v) => new System.Numerics.Vector3(v.x, v.y, v.z);

        /// <summary>그 자리가 지금 비치는 정도.</summary>
        public static float CutAt(Vector3 p) => SeeThrough.Cut(N(s_Cam), N(s_Chest), Strength, N(p));

        /// <summary>비칠 수 있는 재질인지 (질감 겉면뿐이다).</summary>
        public static bool Can(Material m) => Surfaces.SurfOf(m, out _);

        /// <summary>점무늬로 비치는 짝. 비칠 수 없는 재질이면 그대로 돌려준다.</summary>
        public static Material Of(Material m)
        {
            if (m == null || s_Plain.ContainsKey(m) || !Can(m) && !DepthFirst.Is(m)) return m;
            if (s_Twin.TryGetValue(m, out var twin) && twin != null) return twin;
            twin = new Material(m) { name = m.name + " 비침", renderQueue = m.renderQueue };
            twin.EnableKeyword(Key);
            Surfaces.SameSurf(m, twin);
            s_Plain[twin] = m;
            return s_Twin[m] = twin;
        }

        public static bool IsTwin(Material m) => m != null && s_Plain.ContainsKey(m);

        /// <summary>그리는 물체의 재질을 모두 짝으로(또는 본디 재질로) 바꾼다.</summary>
        public static void Wear(Renderer r, bool veil)
        {
            var mats = r.sharedMaterials;
            for (int i = 0; i < mats.Length; i++)
                if (veil) mats[i] = Of(mats[i]);
                else if (mats[i] != null && s_Plain.TryGetValue(mats[i], out var plain)) mats[i] = plain;
            r.sharedMaterials = mats;
        }

        /// <summary>그 물체만의 걷힌 정도. 둘 다 0 이면 지운다.</summary>
        public static void Mark(Renderer r, float fade, float jut, Vector4 box)
        {
            if (fade <= 0f && jut <= 0f) { r.SetPropertyBlock(null); return; }
            s_Block ??= new MaterialPropertyBlock();
            s_Block.SetFloat(s_Fade, fade);
            s_Block.SetFloat(s_Jut, jut);
            s_Block.SetVector(s_Box, box);
            r.SetPropertyBlock(s_Block);
        }
    }
}
