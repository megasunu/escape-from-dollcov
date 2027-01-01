using System.Collections.Generic;
using Dollcov.Core.Progress;
using UnityEngine;

namespace Dollcov.Game
{
    /// <summary>
    /// 등불이 벽과 물건을 밝히는 빛 지도(<see cref="LampWash"/>)를 그려 겉면 셰이더에 건다. 조명이 아니라 그림 한 장이라
    /// 등이 몇 개든 그리는 비용이 같다. 어두워지기 시작할 때 처음 만들고, 낮에는 만들지도 읽지도 않는다.
    /// </summary>
    public partial class StreetLights
    {
        const int WashSize = 1024;
        /// <summary>판 도중에 해가 지면 한 장면에 이만큼(밀리초)씩만 그린다.</summary>
        const float WashBudget = 2f;
        const float WashLevel = 0.85f, WashLevelSnow = 0.6f;
        static readonly int s_LampMap = Shader.PropertyToID("_LampMap"), s_LampArea = Shader.PropertyToID("_LampArea");
        /// <summary>지금 빛 지도를 건 전장 (다음 전장이 먼저 지어진 뒤 앞 전장이 치워져도 끄지 않게).</summary>
        static StreetLights s_Washer;

        MapPlan m_Plan;
        float m_Area, m_WashPower;
        /// <summary>바닥 빛 웅덩이의 세기. 눈밭은 본디 밝아 그대로 비추면 하얗게 뜬다.</summary>
        float m_PoolSoft = 1f;
        LampWash m_Wash;
        IEnumerator<bool> m_WashSteps;
        Texture2D m_WashTex;

        /// <summary>빛 지도를 쓴다. 밤에 나서면 준비 화면에서 바로 다 그린다.</summary>
        public void Wash(MapPlan plan, float area, bool snowy, float darkness)
        {
            s_Washer = this;
            Shader.SetGlobalVector(s_LampArea, Vector4.zero);
            m_Plan = plan;
            m_Area = area;
            m_WashPower = snowy ? WashLevelSnow : WashLevel;
            m_PoolSoft = snowy ? 0.55f : 1f;
            if (darkness <= 0.02f) return;
            StartWash();
            if (m_WashSteps != null) PaintWash(float.MaxValue);
        }

        void StartWash()
        {
            // 설계도가 없는 지도는 건물 자리를 몰라 실내로 빛이 새므로 쓰지 않는다
            if (m_Plan == null || !Surfaces.Available || m_Heads.Count + m_Fires.Count == 0) return;
            m_Wash = new LampWash(WashSize, m_Area, m_Plan.Buildings);
            m_WashSteps = WashSteps();
        }

        IEnumerator<bool> WashSteps()
        {
            foreach (var h in m_Heads)
            {
                // 항구의 높은 투광등은 점 조명처럼 낮춰 셈하고 더 멀리 비춘다
                m_Wash.Add(h.x, h.z, Mathf.Min(h.y, 6.5f), h.y > 8f ? 14f : 11f, 1f);
                yield return true;
            }
            foreach (var f in m_Fires)
            {
                m_Wash.Add(f.x, f.z, f.y, Mathf.Min(Mathf.Abs(f.w) * 1.5f, 8f), 0.8f);
                yield return true;
            }
        }

        void PaintWash(float budget)
        {
            float from = Time.realtimeSinceStartup;
            while (m_WashSteps.MoveNext())
                if ((Time.realtimeSinceStartup - from) * 1000f > budget) return;
            m_WashSteps = null;
            m_WashTex = new Texture2D(WashSize, WashSize, TextureFormat.RGBA32, false, true) { name = "등불 빛 지도", wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Bilinear };
            m_WashTex.SetPixelData(m_Wash.Pixels, 0);
            m_WashTex.Apply(false, true);
            m_Wash.Release();
            ShowWash();
        }

        /// <summary>등의 밝기에 맞춰 벽의 빛을 켜고 끈다.</summary>
        void ShowWash()
        {
            if (s_Washer != this || m_WashTex == null) return;
            Shader.SetGlobalTexture(s_LampMap, m_WashTex);
            Shader.SetGlobalVector(s_LampArea, new Vector4(1f / m_Area, m_WashPower * Mathf.Max(0f, m_Level), 0f, 0f));
        }

        void DropWash()
        {
            if (s_Washer == this)
            {
                s_Washer = null;
                Shader.SetGlobalVector(s_LampArea, Vector4.zero);
            }
            if (m_WashTex != null) Destroy(m_WashTex);
        }
    }
}
