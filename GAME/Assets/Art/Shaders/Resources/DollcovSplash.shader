// 돌코프 비의 작은 물: 바닥에 튀는 물방울과 처마에서 떨어지는 물. 조각마다 아주 작은 네모 하나라 겹쳐 그리는 넓이가 거의 없다.
// Systems/World/SkyFx.cs 에서 쓴다. 정점: y 가 0 이면 바닥에 튀는 물(자리는 주인공 둘레의 네모 안에서 되풀이), 0 보다 크면 그 높이의 처마에서 떨어지는 물.
// uv.xy 네모 귀퉁이(-1..1), uv.z 크기, uv.w 조각마다 다른 수.
Shader "Dollcov/Splash"
{
    SubShader
    {
        Tags { "Queue"="Transparent+15" "RenderType"="Transparent" "IgnoreProjector"="True" }
        Blend SrcAlpha OneMinusSrcAlpha
        ZWrite Off
        Cull Off

        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"

            sampler2D _SnowMask;
            float4 _SnowArea;
            float4 _Center; // xz: 네모 가운데, w: 짙기
            float _Span;
            fixed4 _Color;

            struct appdata { float4 vertex : POSITION; float4 uv : TEXCOORD0; };
            struct v2f { float4 pos : SV_POSITION; float4 uv : TEXCOORD0; }; // xy 귀퉁이, z 짙기, w 튄 물이면 1

            float Rnd(float a) { return frac(sin(a * 91.37) * 4373.13); }

            v2f vert (appdata v)
            {
                v2f o;
                float id = v.uv.w, size = v.uv.z;
                float3 p = v.vertex.xyz;
                float splash = 1.0, age, a = _Center.w;
                float2 wide = float2(1.0, 1.0);
                if (p.y < 0.01)
                {
                    float t = _Time.y * 2.6 + id * 31.0;
                    float turn = fmod(floor(t), 512.0);
                    age = frac(t);
                    float2 lo = _Center.xz - _Span * 0.5;
                    float2 at = p.xz + float2(Rnd(id + turn * 0.013), Rnd(id * 1.7 + turn * 0.021)) * _Span;
                    p.xz = lo + frac((at - lo) / _Span) * _Span;
                    float4 k = tex2Dlod(_SnowMask, float4(p.xz * _SnowArea.x + 0.5, 0, 0));
                    // 지붕 밑에는 튀지 않고, 포장된 바닥에서 크게 튄다
                    a *= step(k.r, 0.05) * lerp(0.5, 1.0, step(0.3, k.g)) * step(0.5, _SnowArea.z);
                    size *= lerp(0.6, 1.0, step(0.3, k.g));
                    float2 e = abs(p.xz - _Center.xz) / (_Span * 0.5);
                    a *= saturate((1.0 - max(e.x, e.y)) * 5.0);
                    p.y = 0.03;
                }
                else
                {
                    // 처마 끝에서 맺혔다가 떨어져 바닥에서 튄다
                    float fall = sqrt(p.y / 4.9), beat = fall + 0.4 + 0.9 * Rnd(id * 3.1);
                    float s = frac(_Time.y / beat + id * 7.0) * beat;
                    age = saturate((s - fall) / 0.28);
                    splash = step(fall, s);
                    a *= step(s, fall + 0.28);
                    p.y = lerp(p.y - 4.9 * s * s, 0.13, splash);
                    // 빠를수록 길게 늘어난다
                    if (splash < 0.5) wide = float2(0.26, 0.5 + s * 1.6);
                }
                if (splash > 0.5) { wide = float2(0.55 + 0.75 * age, 0.45 + 1.1 * age * (1.4 - age)); a *= 1.0 - age; }
                float3 view = mul(UNITY_MATRIX_V, float4(p, 1)).xyz;
                view.xy += (v.uv.xy + float2(0, splash)) * size * wide * step(0.004, a);
                o.pos = mul(UNITY_MATRIX_P, float4(view, 1));
                o.uv = float4(v.uv.xy, a, splash);
                return o;
            }

            fixed4 frag (v2f i) : SV_Target
            {
                // 튄 물: 아래에서 양옆으로 벌어지는 작은 왕관. 떨어지는 물: 가늘고 긴 방울
                float up = i.uv.y * 0.5 + 0.5, x = abs(i.uv.x);
                float crown = saturate(1.0 - abs(x - 0.12 - 0.62 * up) * 4.5) * (1.0 - up * up) + saturate(1.0 - length(float2(x, up * 2.2)) * 2.2) * 0.7;
                float drop = saturate(1.35 - dot(i.uv.xy, i.uv.xy) * 1.35);
                return fixed4(_Color.rgb, saturate(lerp(drop, crown, i.uv.w)) * i.uv.z * _Color.a);
            }
            ENDCG
        }
    }
}
