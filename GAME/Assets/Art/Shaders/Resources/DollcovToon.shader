// 돌코프 만화풍 음영: 2단 음영(부드러운 경계) + 테두리 빛 + 광택 점 + 머리카락 빛 고리 + 화면 기준 외곽선.
// 기본 그리기 방식(내장 렌더링)용. 캐릭터 모델에 쓴다 (Systems/Common/Mats.Toon).
Shader "Dollcov/Toon"
{
    Properties
    {
        _Color ("기본 색", Color) = (1,1,1,1)
        _MainTex ("그림 (피부 등, 없으면 흰색)", 2D) = "white" {}
        _ShadeColor ("그늘 색 (곱함)", Color) = (0.75,0.66,0.78,1)
        _OutlineColor ("외곽선 색", Color) = (0.2,0.13,0.16,1)
        _Outline ("외곽선 굵기", Float) = 0.003
        _Rim ("테두리 빛", Float) = 0.35
        _Gloss ("광택", Float) = 0
        _HairBand ("머리카락 빛 고리", Float) = 0
        _UseVColor ("정점 색 사용", Float) = 0
        _Step ("음영 경계", Float) = 0.46
        _Terminator ("경계 붉은 기 (피부)", Float) = 0
    }
    SubShader
    {
        Tags { "RenderType"="Opaque" "Queue"="Geometry" }

        Pass
        {
            Tags { "LightMode"="ForwardBase" }
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_fwdbase
            #pragma multi_compile_fog
            #include "UnityCG.cginc"
            #include "Lighting.cginc"
            #include "AutoLight.cginc"

            fixed4 _Color, _ShadeColor;
            half _Rim, _Gloss, _HairBand, _UseVColor, _Step, _Terminator;
            sampler2D _MainTex;
            float4 _MainTex_ST;

            struct appdata { float4 vertex : POSITION; float3 normal : NORMAL; fixed4 color : COLOR; float2 uv : TEXCOORD0; };
            struct v2f
            {
                float4 pos : SV_POSITION;
                float3 n : TEXCOORD0;
                float3 wp : TEXCOORD1;
                fixed4 vc : TEXCOORD2;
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
                o.vc = v.color;
                o.uv = TRANSFORM_TEX(v.uv, _MainTex);
                TRANSFER_SHADOW(o);
                UNITY_TRANSFER_FOG(o, o.pos);
                return o;
            }

            fixed4 frag (v2f i) : SV_Target
            {
                float3 n = normalize(i.n);
                float3 l = normalize(_WorldSpaceLightPos0.xyz);
                float3 v = normalize(_WorldSpaceCameraPos - i.wp);
                float3 base = _Color.rgb * lerp(float3(1,1,1), i.vc.rgb, _UseVColor) * tex2D(_MainTex, i.uv).rgb;

                float sh = SHADOW_ATTENUATION(i);
                float halfL = (dot(n, l) * 0.5 + 0.5) * lerp(0.55, 1.0, sh);
                float lit = smoothstep(_Step - 0.025, _Step + 0.025, halfL);
                float3 col = lerp(base * _ShadeColor.rgb, base, lit);
                // 피부: 빛과 그늘 경계에 붉은 기 (살결 느낌)
                float term = smoothstep(_Step - 0.1, _Step - 0.02, halfL) * (1.0 - smoothstep(_Step + 0.01, _Step + 0.07, halfL));
                col = lerp(col, col * float3(1.06, 0.8, 0.8), term * _Terminator);

                float lum = saturate(dot(_LightColor0.rgb, float3(0.3, 0.59, 0.11)));
                float3 tint = lerp(float3(1,1,1), _LightColor0.rgb / max(0.001, max(_LightColor0.r, max(_LightColor0.g, _LightColor0.b))), 0.3);
                col *= lerp(0.5, 1.0, saturate(lum * 1.2)) * tint;
                col += base * UNITY_LIGHTMODEL_AMBIENT.rgb * 0.3;

                float fres = 1.0 - saturate(dot(n, v));
                col += smoothstep(0.62, 0.78, fres) * _Rim * (0.35 + 0.65 * lit) * lerp(0.35, 1.0, lum);

                float3 h = normalize(l + v);
                col += smoothstep(0.955, 0.97, dot(n, h)) * _Gloss * lit * 0.55;

                // 머리카락 빛 고리: 위쪽을 향한 면에 가는 밝은 띠
                float band = dot(n, normalize(v + float3(0, 1.4, 0)));
                col += base * smoothstep(0.86, 0.89, band) * (1.0 - smoothstep(0.91, 0.94, band)) * _HairBand * (0.4 + 0.6 * lit);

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
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_fog
            #include "UnityCG.cginc"

            fixed4 _OutlineColor;
            half _Outline, _UseVColor;

            struct appdata { float4 vertex : POSITION; float3 normal : NORMAL; fixed4 color : COLOR; };
            struct v2f { float4 pos : SV_POSITION; UNITY_FOG_COORDS(0) };

            v2f vert (appdata v)
            {
                v2f o;
                float4 p = UnityObjectToClipPos(v.vertex);
                float3 vn = mul((float3x3)UNITY_MATRIX_IT_MV, v.normal);
                float2 off = mul((float2x2)UNITY_MATRIX_P, vn.xy);
                float len = length(off);
                off = len > 1e-5 ? off / len : float2(0, 0);
                off.x *= _ScreenParams.y / _ScreenParams.x;
                // 정점 색의 알파로 굵기를 줄인다 (머리카락 끝이 뭉치지 않게)
                p.xy += off * _Outline * lerp(1.0, v.color.a, _UseVColor) * p.w;
                o.pos = p;
                UNITY_TRANSFER_FOG(o, o.pos);
                return o;
            }

            fixed4 frag (v2f i) : SV_Target
            {
                fixed4 c = _OutlineColor;
                UNITY_APPLY_FOG(i.fogCoord, c);
                return c;
            }
            ENDCG
        }

        UsePass "Legacy Shaders/VertexLit/SHADOWCASTER"
    }
    Fallback "Legacy Shaders/Diffuse"
}
