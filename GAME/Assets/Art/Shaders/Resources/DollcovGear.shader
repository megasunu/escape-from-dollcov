// 돌코프 총·칼·수류탄 겉면: Dollcov/Toon 과 같은 2단 음영과 외곽선에, 꼭짓점마다 다른 재질(광택, 쇠, 나뭇결, 오톨도톨)을 더한다.
// 재질은 첫째 그림 좌표의 네 값으로 받는다 (Rules/Gear/GearMesh.S). 한 총의 쇠·나무·고무를 재질 하나로 한 번에 그린다.
// 셈을 고치면 ETC/Tools/GunView/view.js 도 같이 고친다.
Shader "Dollcov/Gear"
{
    Properties
    {
        _Color ("기본 색", Color) = (1,1,1,1)
        _ShadeColor ("그늘 색 (곱함)", Color) = (0.75,0.66,0.78,1)
        _OutlineColor ("외곽선 색", Color) = (0.07,0.07,0.08,1)
        _Outline ("외곽선 굵기", Float) = 0.0024
        _Rim ("테두리 빛", Float) = 0.12
        _Step ("음영 경계", Float) = 0.46
        _Upright ("결이 위아래로 (칼·방망이)", Float) = 0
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
            half _Rim, _Step, _Upright;

            struct appdata { float4 vertex : POSITION; float3 normal : NORMAL; fixed4 color : COLOR; float4 uv : TEXCOORD0; };
            struct v2f
            {
                float4 pos : SV_POSITION;
                float3 n : TEXCOORD0;
                float3 wp : TEXCOORD1;
                fixed4 vc : TEXCOORD2;
                SHADOW_COORDS(3)
                UNITY_FOG_COORDS(4)
                half4 mat : TEXCOORD5;
                float3 op : TEXCOORD6;
            };

            v2f vert (appdata v)
            {
                v2f o;
                o.pos = UnityObjectToClipPos(v.vertex);
                o.n = UnityObjectToWorldNormal(v.normal);
                o.wp = mul(unity_ObjectToWorld, v.vertex).xyz;
                o.vc = v.color;
                o.mat = v.uv;
                o.op = lerp(v.vertex.xyz, v.vertex.xzy, _Upright);
                TRANSFER_SHADOW(o);
                UNITY_TRANSFER_FOG(o, o.pos);
                return o;
            }

            fixed4 frag (v2f i) : SV_Target
            {
                float3 n = normalize(i.n);
                float3 l = normalize(_WorldSpaceLightPos0.xyz);
                float3 v = normalize(_WorldSpaceCameraPos - i.wp);
                float3 base = _Color.rgb * i.vc.rgb;

                // 나뭇결과 오톨도톨한 무늬: 가까이서만 (멀면 자글거린다)
                float fade = saturate(1.8 - distance(_WorldSpaceCameraPos, i.wp));
                float3 q = i.op;
                float grain = sin((q.y + q.x * 0.6) * 850.0 + sin(q.z * 36.0) * 2.4 + sin(q.z * 13.0 + q.x * 70.0) * 3.0);
                base *= 1.0 - i.mat.z * fade * 0.26 * smoothstep(-0.3, 0.9, grain);
                base *= 1.0 + i.mat.w * fade * 0.3 * sin((q.y + q.x) * 2400.0) * sin(q.z * 2400.0);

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

                // 쇠: 밝은 하늘과 어두운 땅이 두 층으로 비친다. 광택: 햇빛 점
                float3 r = reflect(-v, n);
                float env = smoothstep(-0.2, 0.1, r.y) * 0.3 + smoothstep(0.25, 0.6, r.y) * 0.7;
                float glow = lerp(0.2, 1.0, lum);
                col += (base * 0.9 + 0.1) * i.mat.y * env * (0.35 + 0.65 * lit) * (0.25 + 0.45 * i.mat.x) * glow;
                col += smoothstep(0.93, 0.985, dot(n, normalize(l + v))) * i.mat.x * lit * 0.3 * glow;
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
            half _Outline;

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
                // 정점 색의 알파로 굵기를 줄인다 (작은 부품이 검게 뭉치지 않게)
                p.xy += off * _Outline * v.color.a * p.w;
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
    Fallback "Dollcov/Toon"
}
