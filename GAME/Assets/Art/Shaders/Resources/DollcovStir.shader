// 돌코프 움직이는 것의 겉면: 바람에 나부끼는 천과 깃발과 풍향 자루, 도는 환풍기 날개, 작은 짐승의 날갯짓과 꼬리. 움직임은 모두 정점에서 셈한다.
// 무늬 없이 정점 색만 쓰고, 빛은 겉면 셰이더(Dollcov/Surface)와 같게 받는다: 해와 그림자, 하늘빛, 구름 그림자, 밤의 등불.
// Systems/World/LivingMap.cs 에서 쓴다. uv0: 갈래(StirMesh 의 Stir), 정도, 때의 어긋남, 덧값. uv1.xyz: 매인 점. uv2: 축 (모두 물체 좌표).
Shader "Dollcov/Stir"
{
    SubShader
    {
        // 매인 점과 축이 물체 좌표라, 엔진이 작은 그물을 합치며 정점을 세계 좌표로 옮기면 날개와 천이 엉뚱한 데를 축으로 돈다
        Tags { "RenderType"="Opaque" "Queue"="Geometry" "DisableBatching"="True" }
        Cull Off

        CGINCLUDE
        #include "UnityCG.cginc"
        #ifdef _VEIL
        float _VeilHung;
        #define VEIL_OPEN _VeilHung
        #include "DollcovVeil.cginc"
        #endif
        float4 _LiveWind;   // xy: 바람이 부는 쪽, z: 세기, w: 쌓인 바람(초)

        struct appdata { float4 vertex : POSITION; float3 normal : NORMAL; fixed4 color : COLOR; float4 stir : TEXCOORD0; float4 pivot : TEXCOORD1; float3 axis : TEXCOORD2; };

        float3 TurnAbout(float3 v, float3 axis, float a)
        {
            float s = sin(a), c = cos(a);
            return v * c + cross(axis, v) * s + axis * dot(axis, v) * (1.0 - c);
        }

        void Stirred(inout float4 v, inout float3 n, float4 stir, float3 pivot, float3 axis)
        {
            float kind = stir.x, t = _Time.y, wind = _LiveWind.z;
            float3 p = v.xyz;
            if (kind < 0.5) return;
            if (kind < 1.5)
            {
                // 줄에 매달린 천: 줄을 축으로 밀렸다 돌아오고, 밑으로 갈수록 주름이 크게 진다
                float w = stir.y, loose = stir.w;
                float3 blow = mul((float3x3)unity_WorldToObject, float3(_LiveWind.x, 0, _LiveWind.y));
                float3 along = cross(float3(0, 1, 0), axis);
                float push = dot(blow, axis) * wind;
                float a = clamp(push * 0.9 + sin(t * 1.6 + stir.z) * (0.08 + 0.22 * wind) + sin(t * 2.7 + stir.z * 2.0) * 0.08 * wind, -1.25, 1.25) * loose;
                float wave = t * (2.4 + 2.6 * wind) + dot(p, along) * 4.5 - w * 3.0 + stir.z;
                float amp = (0.02 + 0.06 * wind) * saturate(w * 1.6) * loose;
                p += axis * (sin(a) * w + sin(wave) * amp) + float3(0, (1.0 - cos(a)) * w, 0);
                n = normalize(n + along * cos(wave) * amp * 4.0 + float3(0, sin(a), 0) * 0.5);
            }
            else if (kind < 2.5)
            {
                // 한쪽이 매인 것: 바람이 세면 쭉 펴지고 잔잔하면 축 늘어진다
                float s = stir.y;
                float3 up = float3(0, 1, 0), side = cross(up, axis), rest = p - pivot - axis * s;
                float a = lerp(1.3, 0.06, saturate(wind * 1.25)) * stir.w + sin(t * 0.9 + stir.z) * 0.07;
                float ca = cos(a), sa = sin(a), ry = rest.y;
                rest.y = 0.0;
                float wave = s * 5.0 - t * (3.5 + 6.0 * wind) + stir.z, amp = (0.05 + 0.1 * wind) * s;
                p = pivot + rest + up * (ry * ca - s * sa) + axis * (ry * sa + s * ca) + side * sin(wave) * amp;
                n = normalize(n + axis * cos(wave) * (0.25 + 0.4 * wind));
            }
            else if (kind < 3.5)
            {
                // 도는 것: 덧값이 1 이면 바람으로 돈다
                float a = (stir.w > 0.5 ? _LiveWind.w : t) * stir.y + stir.z;
                p = pivot + TurnAbout(p - pivot, axis, a);
                n = TurnAbout(n, axis, a);
            }
            else if (kind < 4.5)
            {
                // 날갯짓: 몸통에 붙은 쪽을 축으로 오르내린다
                float a = sin(t * stir.w + stir.z) * stir.y;
                p = pivot + TurnAbout(p - pivot, axis, a);
                n = TurnAbout(n, axis, a);
            }
            else p += axis * sin(t * stir.w + stir.z) * stir.y;
            v.xyz = p;
        }
        ENDCG

        Pass
        {
            Tags { "LightMode"="ForwardBase" }
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_fwdbase
            #pragma multi_compile_fog
            // 머리 위에 걸린 것의 재질에서만 켠다 (Systems/World/RaidOverhead.cs)
            #pragma multi_compile_local _ _VEIL
            #include "Lighting.cginc"
            #include "AutoLight.cginc"

            sampler2D _SkyNoise;
            float4 _CloudFlow;
            sampler2D _LampMap;
            float4 _LampArea;

            struct v2f
            {
                float4 pos : SV_POSITION;
                float3 n : TEXCOORD0;
                float3 wp : TEXCOORD1;
                fixed4 vc : TEXCOORD2;
                SHADOW_COORDS(3)
                UNITY_FOG_COORDS(4)
            };

            v2f vert (appdata v)
            {
                v2f o;
                UNITY_INITIALIZE_OUTPUT(v2f, o);
                Stirred(v.vertex, v.normal, v.stir, v.pivot.xyz, v.axis);
                o.pos = UnityObjectToClipPos(v.vertex);
                o.n = UnityObjectToWorldNormal(v.normal);
                o.wp = mul(unity_ObjectToWorld, v.vertex).xyz;
                o.vc = v.color;
                TRANSFER_SHADOW(o);
                UNITY_TRANSFER_FOG(o, o.pos);
                return o;
            }

            fixed4 frag (v2f i) : SV_Target
            {
                #ifdef _VEIL
                VeilClip(i.wp, i.pos.xy, 0.0);
                #endif
                // 천은 앞뒤가 같으므로 보는 쪽으로 면을 돌린다
                float3 n = normalize(i.n);
                n *= dot(n, _WorldSpaceCameraPos - i.wp) < 0.0 ? -1.0 : 1.0;
                float3 base = i.vc.rgb;
                float sh = SHADOW_ATTENUATION(i);
                if (_CloudFlow.w > 0.001) sh *= 1.0 - _CloudFlow.w * smoothstep(0.4, 0.62, tex2Dlod(_SkyNoise, float4((i.wp.xz - _CloudFlow.xy) * _CloudFlow.z, 0, 0)).r);
                float ndl = saturate(dot(n, normalize(_WorldSpaceLightPos0.xyz)));
                float3 col = base * (_LightColor0.rgb * ndl * sh + ShadeSH9(float4(n, 1)));
                if (_LampArea.y > 0.001)
                {
                    // 밤의 등불 (겉면 셰이더의 LampWash 를 줄인 것)
                    float4 k = tex2Dlod(_LampMap, float4((i.wp.xz + n.xz * 0.5) * _LampArea.x + 0.5, 0, 0));
                    float h = k.a * 8.0;
                    float side = max(0.35 * k.b, dot(n.xz, (k.rg * 255.0 - 128.0) / 127.0) + 0.2 * k.b);
                    float fade = 1.0 - smoothstep(0.0, lerp(2.6, 1.2, saturate(h / 6.0)), i.wp.y - h);
                    float3 tint = lerp(float3(1.0, 0.56, 0.24), float3(1.0, 0.8, 0.52), smoothstep(0.5, 1.0, h));
                    col += base * tint * (side * fade * _LampArea.y) * (1.0 - saturate(col));
                }
                fixed4 c = fixed4(col, 1);
                UNITY_APPLY_FOG(i.fogCoord, c);
                return c;
            }
            ENDCG
        }

        Pass
        {
            Name "SHADOWCASTER"
            Tags { "LightMode"="ShadowCaster" }
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_shadowcaster
            #pragma multi_compile_local _ _VEIL

            struct v2f
            {
                V2F_SHADOW_CASTER;
                #ifdef _VEIL
                float3 wp : TEXCOORD1;
                #endif
            };

            v2f vert (appdata v)
            {
                v2f o;
                Stirred(v.vertex, v.normal, v.stir, v.pivot.xyz, v.axis);
                #ifdef _VEIL
                o.wp = mul(unity_ObjectToWorld, v.vertex).xyz;
                #endif
                TRANSFER_SHADOW_CASTER_NORMALOFFSET(o)
                return o;
            }

            float4 frag (v2f i) : SV_Target
            {
                #ifdef _VEIL
                // 카메라의 깊이 그림(빛 치우침이 0)에서도 비운다: 남겨 두면 구멍 너머의 바닥이 제 그림자 대신 천의 자리에서 잰 그림자를 받는다
                if (!any(unity_LightShadowBias)) VeilClip(i.wp, i.pos.xy, 0.0);
                #endif
                SHADOW_CASTER_FRAGMENT(i)
            }
            ENDCG
        }
    }
}
