// 돌코프 불과 연기: 모닥불·드럼통의 불꽃과 불씨와 불티, 굴뚝 연기, 새는 김, 반딧불. 가까운 것들만 그물 하나에 모아 한 번에 그리고, 움직임은 모두 정점에서 셈한다.
// Systems/World/LivingMap.cs 에서 쓴다. 정점: 나는 자리. uv0: 귀퉁이(-1..1) 둘, 차례(0..1), 조각마다 다른 수.
// uv1: 갈래(LivingRules 의 PuffKind), 크기(m), 오르는 높이(m), 한 번 도는 시간(초). uv2: 뿜는 쪽. 정점 색: 빛깔과 짙기.
// 미리 곱한 알파로 섞는다: 연기는 덮고 불은 더한다.
Shader "Dollcov/Plume"
{
    Properties
    {
        _MainTex ("큰 얼룩 잡음", 2D) = "gray" {}
    }
    SubShader
    {
        Tags { "Queue"="Transparent+5" "RenderType"="Transparent" "IgnoreProjector"="True" }
        Blend One OneMinusSrcAlpha
        ZWrite Off
        Cull Off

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
            float4 _LiveWind;   // xy: 바람이 부는 쪽, z: 세기, w: 쌓인 바람(초)
            float4 _LiveEye;    // xyz: 주인공의 가슴, w: 보이는 거리(m)
            float4 _LiveFire;   // x: 불이 타는 정도, y: 연기가 보이는 정도

            struct appdata { float4 vertex : POSITION; fixed4 color : COLOR; float4 uv : TEXCOORD0; float4 set : TEXCOORD1; float3 dir : TEXCOORD2; };
            struct v2f
            {
                float4 pos : SV_POSITION;
                float4 col : TEXCOORD0;
                float4 uv : TEXCOORD1;  // xy 귀퉁이, z 조각마다 다른 수, w 갈래
                float age : TEXCOORD2;
                UNITY_FOG_COORDS(3)
            };

            v2f vert (appdata v)
            {
                v2f o;
                UNITY_INITIALIZE_OUTPUT(v2f, o);
                float t = _Time.y, rnd = v.uv.w, kind = v.set.x, size = v.set.y, rise = v.set.z;
                float3 p = v.vertex.xyz;
                float2 wind = _LiveWind.xy * _LiveWind.z, c = v.uv.xy;
                float k = frac(t / v.set.w + v.uv.z), a = v.color.a;
                float3 col = v.color.rgb;
                float2 wide = float2(1, 1);
                float flat = 0;
                // 멀리 있는 것은 스며들듯 나타난다
                a *= saturate((_LiveEye.w - distance(p.xz, _LiveEye.xz)) * 0.12);
                if (kind < 1.5)
                {
                    // 연기와 김: 오르며 퍼지고 바람에 눕는다
                    float steam = step(0.5, kind);
                    float lean = k * k * rise * 1.5;
                    if (steam > 0.5)
                    {
                        // 김은 뿜는 쪽으로 세차게 나왔다가 금방 흩어진다. 셌다 약해졌다 한다
                        p += v.dir * rise * 0.6 * (1.0 - (1.0 - k) * (1.0 - k)) + float3(0, rise * 0.45 * k * k, 0);
                        a *= (0.35 + 0.65 * smoothstep(-0.2, 0.6, sin(t * 0.55 + v.vertex.x * 1.7 + v.vertex.z))) * (1.0 - k);
                        size *= 0.25 + 1.5 * k;
                    }
                    else
                    {
                        p.y += rise * pow(k, 0.85) * lerp(1.0, 0.5, saturate(_LiveWind.z * 0.8));
                        a *= (1.0 - k) * (1.0 - 0.35 * k);
                        size *= 0.4 + 1.6 * k;
                    }
                    p.xz += wind * lean;
                    float turn = t * 0.7 + rnd * 40.0 + k * 5.0;
                    p.x += sin(turn) * size * 0.45 * k;
                    p.z += cos(turn * 0.83) * size * 0.45 * k;
                    a *= smoothstep(0.0, 0.14, k) * _LiveFire.y;
                    // 주인공과 눈 사이에서는 더 옅어진다
                    float3 see = _LiveEye.xyz - _WorldSpaceCameraPos;
                    float s = saturate(dot(p - _WorldSpaceCameraPos, see) / max(0.01, dot(see, see)));
                    a *= lerp(0.2, 1.0, smoothstep(0.6, 2.6, distance(p, _WorldSpaceCameraPos + see * s) - size));
                    // 눈앞을 덮지 않는다
                    a *= saturate(distance(p, _WorldSpaceCameraPos) - size - 1.0);
                    col *= _LightColor0.rgb * 0.5 + ShadeSH9(float4(0, 1, 0, 1)) * 0.9;
                }
                else if (kind < 2.5)
                {
                    // 불꽃: 밑동은 그대로이고 끝이 너울거린다
                    float beat = sin(t * (7.0 + 5.0 * rnd) + rnd * 50.0);
                    float tall = rise * lerp(0.3, 1.0, _LiveFire.x) * (0.72 + 0.28 * beat) * (0.7 + 0.6 * rnd);
                    wide = float2(0.75 + 0.35 * _LiveFire.x, 1.0);
                    float tip = c.y * 0.5 + 0.5;
                    p.y += tall * tip;
                    p.xz += (wind * 0.5 + float2(sin(t * 5.1 + rnd * 20.0), cos(t * 4.3 + rnd * 33.0)) * 0.12) * tall * tip;
                    c.y = 0.0;
                    a *= 0.75 + 0.25 * _LiveFire.x;
                }
                else if (kind < 3.5) flat = 1.0;
                else if (kind < 4.5)
                {
                    // 불티
                    p.y += rise * k;
                    p.xz += wind * rise * k * k * 1.2 + float2(sin(t * 3.0 + rnd * 60.0), cos(t * 2.6 + rnd * 47.0)) * 0.2 * k;
                    a *= saturate((1.0 - k) * 1.6) * smoothstep(0.35, 0.75, _LiveFire.x) * step(0.25, frac(rnd * 7.0 + floor(t / v.set.w + v.uv.z) * 0.37));
                }
                else
                {
                    // 반딧불: 천천히 떠돌며 켜졌다 꺼진다
                    float u = t * 0.35 + rnd * 70.0;
                    p += float3(sin(u), 0.35 * sin(u * 1.7 + 1.0), cos(u * 0.8)) * rise;
                    a *= smoothstep(0.1, 0.8, sin(t * 1.4 + rnd * 90.0));
                }
                float4 world = float4(p, 1);
                if (flat > 0.5) world.xz += c * size;
                float3 view = mul(UNITY_MATRIX_V, world).xyz;
                if (flat < 0.5) view.xy += c * size * wide;
                // 보이지 않는 조각은 한 점으로 접는다
                if (a <= 0.004) view = float3(0, 0, 10);
                o.pos = mul(UNITY_MATRIX_P, float4(view, 1));
                o.col = float4(col, a);
                o.uv = float4(v.uv.xy, rnd, kind);
                o.age = k;
                UNITY_TRANSFER_FOG(o, o.pos);
                return o;
            }

            fixed4 frag (v2f i) : SV_Target
            {
                float2 uv = i.uv.xy;
                float t = _Time.y, kind = i.uv.w, r2 = dot(uv, uv);
                float4 c;
                if (kind < 1.5)
                {
                    float n = tex2D(_MainTex, uv * 0.16 + i.uv.z * float2(7.3, 3.1) + float2(0, -i.age * 0.12)).r;
                    float f = saturate(1.0 - r2);
                    float a = i.col.a * f * saturate(f * 0.8 + n * 1.5 - 0.35);
                    c = float4(i.col.rgb * (0.82 + 0.36 * n) * a, a);
                }
                else if (kind < 2.5)
                {
                    float y = uv.y * 0.5 + 0.5;
                    float n = tex2D(_MainTex, float2(uv.x * 0.1 + i.uv.z * 5.0, y * 0.16 - t * 0.42)).r - 0.5;
                    // 밑은 둥글고 위로 갈수록 가는 혀
                    float w = sqrt(saturate(y * 5.0)) * pow(saturate(1.0 - y), 0.7);
                    float f = smoothstep(0.0, 0.45, w * (1.0 + n * 0.5) - abs(uv.x + n * 0.9 * y));
                    float hot = saturate(f * 1.5 - y * 0.9);
                    float3 fire = lerp(float3(0.85, 0.2, 0.04), i.col.rgb * 1.1, saturate(f * 1.2));
                    fire = lerp(fire, float3(1.0, 0.86, 0.5), hot * 0.75);
                    float a = f * i.col.a;
                    c = float4(fire * a, a * 0.55);
                }
                else if (kind < 3.5)
                {
                    // 불씨: 숯 사이로 붉은 빛이 숨 쉬듯 밝아졌다 어두워진다
                    float n = tex2D(_MainTex, uv * 0.62 + i.uv.z).r, m = tex2D(_MainTex, uv * 0.35 - t * 0.012).r;
                    float f = saturate(1.15 - r2 * 1.15);
                    float glow = smoothstep(0.42, 0.66, n + (m - 0.5) * 0.5) * f;
                    float ash = f * 0.5 * i.col.a;
                    c = float4(lerp(float3(0.9, 0.16, 0.03), float3(1.0, 0.62, 0.2), glow) * glow * i.col.a * (0.8 + 0.2 * sin(t * 1.3 + n * 9.0)), max(ash, glow * 0.7 * i.col.a));
                }
                else
                {
                    float f = saturate(1.0 - r2);
                    c = float4(i.col.rgb * f * f * i.col.a, 0);
                }
                UNITY_APPLY_FOG_COLOR(i.fogCoord, c, fixed4(unity_FogColor.rgb * c.a, 0));
                return c;
            }
            ENDCG
        }
    }
}
