// 돌코프 얼굴 그림: 눈·눈썹·입·홍조를 그린 그림을 얼굴 위에 붙인다 (반투명, 양면).
// 빛을 조금만 받아 애니메이션처럼 또렷하게 보인다 (Systems/Common/FacePaint).
Shader "Dollcov/Face"
{
    Properties
    {
        _MainTex ("그림", 2D) = "white" {}
        _Tint ("색 곱하기", Color) = (1,1,1,1)
    }
    SubShader
    {
        Tags { "Queue"="Transparent" "RenderType"="Transparent" "IgnoreProjector"="True" }
        Blend SrcAlpha OneMinusSrcAlpha
        ZWrite Off
        Cull Off
        Offset -1, -1

        Pass
        {
            Tags { "LightMode"="ForwardBase" }
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_fog
            #include "UnityCG.cginc"
            #include "Lighting.cginc"

            sampler2D _MainTex;
            float4 _MainTex_ST;
            fixed4 _Tint;

            struct v2f { float4 pos : SV_POSITION; float2 uv : TEXCOORD0; UNITY_FOG_COORDS(1) };

            v2f vert (appdata_base v)
            {
                v2f o;
                o.pos = UnityObjectToClipPos(v.vertex);
                o.uv = TRANSFORM_TEX(v.texcoord, _MainTex);
                UNITY_TRANSFER_FOG(o, o.pos);
                return o;
            }

            fixed4 frag (v2f i) : SV_Target
            {
                fixed4 t = tex2D(_MainTex, i.uv) * _Tint;
                float lum = saturate(dot(_LightColor0.rgb, float3(0.3, 0.59, 0.11)));
                t.rgb *= lerp(0.55, 1.0, saturate(lum * 1.2));
                UNITY_APPLY_FOG(i.fogCoord, t);
                return t;
            }
            ENDCG
        }
    }
}
