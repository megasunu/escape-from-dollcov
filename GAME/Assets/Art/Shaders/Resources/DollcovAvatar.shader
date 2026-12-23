// 돌코프 완성형 외형(무료 배포 모형) 음영: Dollcov/Toon 과 같은 2단 음영에 그림 + 투명 잘라내기 + 양면을 더했다.
// 색과 머리카락 빛은 그림에 이미 들어 있다 (Systems/Actors/AvatarLibrary).
Shader "Dollcov/Avatar"
{
    Properties
    {
        _MainTex ("그림", 2D) = "white" {}
        _AlphaTex ("투명 그림 (없으면 불투명)", 2D) = "white" {}
        _ShadeColor ("그늘 색 (곱함)", Color) = (0.75,0.66,0.78,1)
        _OutlineColor ("외곽선 색", Color) = (0.2,0.13,0.16,1)
        _Outline ("외곽선 굵기", Float) = 0.0016
        _Rim ("테두리 빛", Float) = 0.15
        _Step ("음영 경계", Float) = 0.42
    }
    SubShader
    {
        Tags { "RenderType"="TransparentCutout" "Queue"="AlphaTest" }

        Pass
        {
            Tags { "LightMode"="ForwardBase" }
            Cull Off
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_fwdbase
            #pragma multi_compile_fog
            #include "UnityCG.cginc"
            #include "Lighting.cginc"
            #include "AutoLight.cginc"

            fixed4 _ShadeColor;
            half _Rim, _Step;
            sampler2D _MainTex, _AlphaTex;

            struct appdata { float4 vertex : POSITION; float3 normal : NORMAL; float2 uv : TEXCOORD0; };
            struct v2f
            {
                float4 pos : SV_POSITION;
                float3 n : TEXCOORD0;
                float3 wp : TEXCOORD1;
                SHADOW_COORDS(3)
                UNITY_FOG_COORDS(4)
                float2 uv : TEXCOORD5;
            };

            v2f vert (appdata v)
            {
                v2f o;
                o.pos = UnityObjectToClipPos(v.vertex);
                o.n = UnityObjectToWorldNormal(v.normal);
                o.wp = mul(unity_ObjectToWorld, v.vertex).xyz;
                o.uv = v.uv;
                TRANSFER_SHADOW(o);
                UNITY_TRANSFER_FOG(o, o.pos);
                return o;
            }

            fixed4 frag (v2f i, fixed facing : VFACE) : SV_Target
            {
                clip(tex2D(_AlphaTex, i.uv).r - 0.5);
                float3 n = normalize(i.n) * (facing > 0 ? 1.0 : -1.0);
                float3 l = normalize(_WorldSpaceLightPos0.xyz);
                float3 v = normalize(_WorldSpaceCameraPos - i.wp);
                float3 base = tex2D(_MainTex, i.uv).rgb;

                float sh = SHADOW_ATTENUATION(i);
                float halfL = (dot(n, l) * 0.5 + 0.5) * lerp(0.55, 1.0, sh);
                float lit = smoothstep(_Step - 0.025, _Step + 0.025, halfL);
                float3 col = lerp(base * _ShadeColor.rgb, base, lit);
                float lum = saturate(dot(_LightColor0.rgb, float3(0.3, 0.59, 0.11)));
                float3 tint = lerp(float3(1,1,1), _LightColor0.rgb / max(0.001, max(_LightColor0.r, max(_LightColor0.g, _LightColor0.b))), 0.3);
                col *= lerp(0.5, 1.0, saturate(lum * 1.2)) * tint;
                col += base * UNITY_LIGHTMODEL_AMBIENT.rgb * 0.3;

                float fres = 1.0 - saturate(dot(n, v));
                col += smoothstep(0.62, 0.78, fres) * _Rim * (0.35 + 0.65 * lit) * lerp(0.35, 1.0, lum);

                // 너무 하얗게 날아가지 않도록 기본 색의 1.25배까지만
                col = min(col, max(base * 1.25, base + 0.12));
                fixed4 c = fixed4(col, 1);
                UNITY_APPLY_FOG(i.fogCoord, c);
                return c;
            }
            ENDCG
        }

        Pass
        {
            Name "OUTLINE"
            Tags { "LightMode"="Always" }
            Cull Front
            Offset 1, 1
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_fog
            #include "UnityCG.cginc"

            sampler2D _MainTex, _AlphaTex;
            fixed4 _OutlineColor;
            half _Outline;

            struct appdata { float4 vertex : POSITION; float3 normal : NORMAL; float2 uv : TEXCOORD0; };
            struct v2f { float4 pos : SV_POSITION; UNITY_FOG_COORDS(0) float2 uv : TEXCOORD1; };

            v2f vert (appdata v)
            {
                v2f o;
                float4 p = UnityObjectToClipPos(v.vertex);
                float3 vn = mul((float3x3)UNITY_MATRIX_IT_MV, v.normal);
                float2 off = mul((float2x2)UNITY_MATRIX_P, vn.xy);
                float len = length(off);
                off = len > 1e-5 ? off / len : float2(0, 0);
                off.x *= _ScreenParams.y / _ScreenParams.x;
                p.xy += off * _Outline * p.w;
                o.pos = p;
                o.uv = v.uv;
                UNITY_TRANSFER_FOG(o, o.pos);
                return o;
            }

            fixed4 frag (v2f i) : SV_Target
            {
                clip(tex2D(_AlphaTex, i.uv).r - 0.5);
                // 그 자리 그림색을 섞어 밝은 머리·옷의 외곽선이 거칠게 튀지 않게 한다
                fixed4 c = fixed4(lerp(_OutlineColor.rgb, tex2D(_MainTex, i.uv).rgb * 0.5, 0.75), 1);
                UNITY_APPLY_FOG(i.fogCoord, c);
                return c;
            }
            ENDCG
        }

        Pass
        {
            Tags { "LightMode"="ShadowCaster" }
            Cull Off
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_shadowcaster
            #include "UnityCG.cginc"

            sampler2D _AlphaTex;
            struct v2f { V2F_SHADOW_CASTER; float2 uv : TEXCOORD1; };

            v2f vert (appdata_base v)
            {
                v2f o;
                TRANSFER_SHADOW_CASTER_NORMALOFFSET(o)
                o.uv = v.texcoord.xy;
                return o;
            }

            float4 frag (v2f i) : SV_Target
            {
                clip(tex2D(_AlphaTex, i.uv).r - 0.5);
                SHADOW_CASTER_FRAGMENT(i)
            }
            ENDCG
        }
    }
    Fallback "Legacy Shaders/Diffuse"
}
