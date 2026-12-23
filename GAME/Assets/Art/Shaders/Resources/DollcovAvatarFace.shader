// 돌코프 완성형 외형의 얼굴 그림(속눈썹·눈썹·눈 빛): 살 위에 겹치는 반투명 부분. 투명은 따로 된 그림에서 읽는다 (Systems/Actors/AvatarLibrary).
Shader "Dollcov/AvatarFace"
{
    Properties
    {
        _MainTex ("그림", 2D) = "white" {}
        _AlphaTex ("투명 그림", 2D) = "white" {}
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

            sampler2D _MainTex, _AlphaTex;

            struct v2f { float4 pos : SV_POSITION; float2 uv : TEXCOORD0; UNITY_FOG_COORDS(1) };

            v2f vert (appdata_base v)
            {
                v2f o;
                o.pos = UnityObjectToClipPos(v.vertex);
                o.uv = v.texcoord.xy;
                UNITY_TRANSFER_FOG(o, o.pos);
                return o;
            }

            fixed4 frag (v2f i) : SV_Target
            {
                fixed4 t = fixed4(tex2D(_MainTex, i.uv).rgb, tex2D(_AlphaTex, i.uv).r);
                float lum = saturate(dot(_LightColor0.rgb, float3(0.3, 0.59, 0.11)));
                t.rgb *= lerp(0.55, 1.0, saturate(lum * 1.2));
                UNITY_APPLY_FOG(i.fogCoord, t);
                return t;
            }
            ENDCG
        }
    }
}
