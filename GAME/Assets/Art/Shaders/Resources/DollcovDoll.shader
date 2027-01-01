// 돌코프 인형 몸: Dollcov/Toon 과 같은 계산이지만 조각마다 다른 재질 값을 정점에서 읽는다.
// 그래서 피부·옷·머리카락·장식을 그물 하나, 재질 하나로 그린다 (Systems/Actors/DollMesh.cs 가 정점 값을 채운다).
// 음영 식을 고치면 DollcovToon.shader 와 함께 고친다 (총·배낭·들고 있는 것은 Toon 을 쓰므로 두 그림이 나란히 보인다).
//   TEXCOORD0: 기본 색(정점 색까지 곱한 것, 그리기 색 공간) + 외곽선 굵기
//   TEXCOORD1: 외곽선 색(그리기 색 공간) + (종류 * 4 + 광택). 종류: 0 옷·장식, 1 피부, 2 머리카락
//   TEXCOORD2: 테두리 빛, 머리카락 빛 고리
Shader "Dollcov/Doll"
{
    Properties
    {
        _ShadeCloth ("옷 그늘 색 (곱함)", Color) = (0.72,0.66,0.8,1)
        _ShadeSkin ("피부 그늘 색 (곱함)", Color) = (0.97,0.8,0.78,1)
        _ShadeHair ("머리카락 그늘 색 (곱함)", Color) = (0.7,0.62,0.78,1)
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

            fixed4 _ShadeCloth, _ShadeSkin, _ShadeHair;

            struct appdata { float4 vertex : POSITION; float3 normal : NORMAL; float4 base : TEXCOORD0; float4 line_ : TEXCOORD1; float2 light : TEXCOORD2; };
            struct v2f
            {
                float4 pos : SV_POSITION;
                float3 n : TEXCOORD0;
                float3 wp : TEXCOORD1;
                float4 base : TEXCOORD2;   // rgb, 광택
                SHADOW_COORDS(3)
                UNITY_FOG_COORDS(4)
                float4 shade : TEXCOORD5;  // rgb, 테두리 빛
                float3 look : TEXCOORD6;   // 음영 경계, 경계 붉은 기, 머리카락 빛 고리
            };

            v2f vert (appdata v)
            {
                v2f o;
                o.pos = UnityObjectToClipPos(v.vertex);
                o.n = UnityObjectToWorldNormal(v.normal);
                o.wp = mul(unity_ObjectToWorld, v.vertex).xyz;
                float kind = floor(v.line_.w * 0.25 + 0.01);
                float skin = kind > 0.5 && kind < 1.5 ? 1.0 : 0.0, hair = kind > 1.5 ? 1.0 : 0.0;
                o.base = float4(v.base.rgb, v.line_.w - kind * 4.0);
                o.shade = float4(lerp(lerp(_ShadeCloth.rgb, _ShadeSkin.rgb, skin), _ShadeHair.rgb, hair), v.light.x);
                o.look = float3(lerp(0.46, 0.34, skin), skin * 0.5, v.light.y);
                TRANSFER_SHADOW(o);
                UNITY_TRANSFER_FOG(o, o.pos);
                return o;
            }

            fixed4 frag (v2f i) : SV_Target
            {
                float3 n = normalize(i.n);
                float3 l = normalize(_WorldSpaceLightPos0.xyz);
                float3 v = normalize(_WorldSpaceCameraPos - i.wp);
                float3 base = i.base.rgb;
                float step_ = i.look.x;

                float sh = SHADOW_ATTENUATION(i);
                float halfL = (dot(n, l) * 0.5 + 0.5) * lerp(0.55, 1.0, sh);
                float lit = smoothstep(step_ - 0.025, step_ + 0.025, halfL);
                float3 col = lerp(base * i.shade.rgb, base, lit);
                // 피부: 빛과 그늘 경계에 붉은 기 (살결 느낌)
                float term = smoothstep(step_ - 0.1, step_ - 0.02, halfL) * (1.0 - smoothstep(step_ + 0.01, step_ + 0.07, halfL));
                col = lerp(col, col * float3(1.06, 0.8, 0.8), term * i.look.y);

                float lum = saturate(dot(_LightColor0.rgb, float3(0.3, 0.59, 0.11)));
                float3 tint = lerp(float3(1,1,1), _LightColor0.rgb / max(0.001, max(_LightColor0.r, max(_LightColor0.g, _LightColor0.b))), 0.3);
                col *= lerp(0.5, 1.0, saturate(lum * 1.2)) * tint;
                col += base * UNITY_LIGHTMODEL_AMBIENT.rgb * 0.3;

                float fres = 1.0 - saturate(dot(n, v));
                col += smoothstep(0.62, 0.78, fres) * i.shade.w * (0.35 + 0.65 * lit) * lerp(0.35, 1.0, lum);

                float3 h = normalize(l + v);
                col += smoothstep(0.955, 0.97, dot(n, h)) * i.base.w * lit * 0.55;

                // 머리카락 빛 고리: 위쪽을 향한 면에 가는 밝은 띠
                float band = dot(n, normalize(v + float3(0, 1.4, 0)));
                col += base * smoothstep(0.86, 0.89, band) * (1.0 - smoothstep(0.91, 0.94, band)) * i.look.z * (0.4 + 0.6 * lit);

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

            struct appdata { float4 vertex : POSITION; float3 normal : NORMAL; float4 base : TEXCOORD0; float4 line_ : TEXCOORD1; };
            struct v2f { float4 pos : SV_POSITION; UNITY_FOG_COORDS(0) float3 col : TEXCOORD1; };

            v2f vert (appdata v)
            {
                v2f o;
                float4 p = UnityObjectToClipPos(v.vertex);
                float3 vn = mul((float3x3)UNITY_MATRIX_IT_MV, v.normal);
                float2 off = mul((float2x2)UNITY_MATRIX_P, vn.xy);
                float len = length(off);
                off = len > 1e-5 ? off / len : float2(0, 0);
                off.x *= _ScreenParams.y / _ScreenParams.x;
                p.xy += off * v.base.w * p.w;
                o.pos = p;
                o.col = v.line_.rgb;
                UNITY_TRANSFER_FOG(o, o.pos);
                return o;
            }

            fixed4 frag (v2f i) : SV_Target
            {
                fixed4 c = fixed4(i.col, 1);
                UNITY_APPLY_FOG(i.fogCoord, c);
                return c;
            }
            ENDCG
        }

        UsePass "Legacy Shaders/VertexLit/SHADOWCASTER"
    }
    Fallback "Legacy Shaders/Diffuse"
}
