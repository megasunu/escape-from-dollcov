// 건물 안의 빛 자국. 밑에 깔린 바닥과 벽의 색에 곱해 밝히거나 어둡게 한다 (0.5 면 그대로, 1 이면 두 배, 0 이면 까맣게).
// 밝은 곳과 어두운 곳을 한 번에 그리려고 곱하기 하나만 쓴다. 벽이 주인공을 가려 비칠 때는 그 벽의 자국도 같은 점무늬로 비친다.
// Systems/World/RaidInnerLight.cs 에서 쓴다.
Shader "Dollcov/InnerLight"
{
    SubShader
    {
        Tags { "Queue"="Transparent-12" "RenderType"="Transparent" "IgnoreProjector"="True" }
        ZWrite Off
        Cull Back
        Lighting Off
        Offset -1, -1
        Pass
        {
            Blend DstColor SrcColor
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"
            #include "DollcovVeil.cginc"
            struct appdata { float4 vertex : POSITION; fixed4 color : COLOR; float2 fault : TEXCOORD0; };
            // 고장 난 가로등의 몫(fault.x 가 0 보다 크다)은 그 등과 함께 깜박인다 (Dollcov/Glow, LivingRules.cs 의 Flicker 와 같은 셈)
            float Flicker (float t, float seed)
            {
                if (seed <= 0.0 || sin(t * 0.61 + seed * 5.1) < 0.35) return 1.0;
                return sin(t * 19.0 + seed * 3.0) * sin(t * 7.3 + seed) > 0.22 ? 0.12 : 1.0;
            }
            struct v2f { float4 pos : SV_POSITION; fixed4 color : COLOR; float3 wp : TEXCOORD0; };
            v2f vert (appdata v)
            {
                v2f o;
                o.pos = UnityObjectToClipPos(v.vertex);
                o.color = v.color;
                o.color.rgb = lerp(0.5, o.color.rgb, Flicker(_Time.y, v.fault.x));
                o.wp = mul(unity_ObjectToWorld, v.vertex).xyz;
                return o;
            }
            fixed4 frag (v2f i) : SV_Target
            {
                VeilClip(i.wp, i.pos.xy, 0.0);
                return fixed4(i.color.rgb, 1);
            }
            ENDCG
        }
    }
}
