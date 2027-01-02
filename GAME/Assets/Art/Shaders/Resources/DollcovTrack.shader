// 돌코프 지나간 자리: 바닥에 찍힌 발자국과 물에 퍼지는 동그라미. Systems/World/RaidTracks.cs 가 그물 하나에 모아 한 번에 그린다.
// 바닥 색에 곱하므로(0.5 가 그대로) 빛을 따로 셈하지 않아도 낮밤과 등불이 그대로 비친다.
// uv0: xy 귀퉁이(-1..1, y 는 발끝 쪽), z 찍힌 때, w 남는 시간. uv1: rgb 곱하는 색, a 가장자리의 밝기 (음수면 물결).
Shader "Dollcov/Track"
{
    SubShader
    {
        Tags { "Queue"="Transparent-15" "RenderType"="Transparent" "IgnoreProjector"="True" }
        Blend DstColor SrcColor
        ZWrite Off
        Cull Off
        Offset -1, -1

        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_fog
            #include "UnityCG.cginc"

            float _TrackNow;

            struct appdata { float4 vertex : POSITION; float4 uv : TEXCOORD0; float4 tint : TEXCOORD1; };
            struct v2f { float4 pos : SV_POSITION; float4 uv : TEXCOORD0; float4 tint : TEXCOORD1; UNITY_FOG_COORDS(2) }; // uv.z 짙기, uv.w 나이(0..1)

            v2f vert (appdata v)
            {
                v2f o;
                UNITY_INITIALIZE_OUTPUT(v2f, o);
                float age = (_TrackNow - v.uv.z) / max(v.uv.w, 0.001);
                // TrackRules.Fade 와 같은 셈: 한동안 그대로 있다가 서서히 옅어진다
                float a = v.tint.a < 0.0 ? 1.0 - age : 1.0 - smoothstep(0.55, 1.0, age);
                bool live = v.uv.w > 0.0 && age >= 0.0 && age < 1.0;
                o.pos = live ? mul(UNITY_MATRIX_VP, float4(v.vertex.xyz, 1)) : float4(2, 2, 2, 1);
                o.uv = float4(v.uv.xy, a, age);
                o.tint = v.tint;
                UNITY_TRANSFER_FOG(o, o.pos);
                return o;
            }

            fixed4 frag (v2f i) : SV_Target
            {
                float2 p = i.uv.xy;
                float3 k;
                if (i.tint.a < 0.0)
                {
                    // 두 겹의 동그라미가 퍼지며 밝은 마루와 어두운 골을 만든다
                    float r = length(p), at = 0.12 + 0.8 * sqrt(i.uv.w);
                    float wave = exp(-pow((r - at) * 11.0, 2.0)) + 0.55 * exp(-pow((r - at * 0.6) * 13.0, 2.0));
                    float dip = exp(-pow((r - at + 0.11) * 12.0, 2.0));
                    k = 1.0 + (wave * 1.5 * i.tint.rgb - dip * 0.3) * i.uv.z * saturate((1.0 - r) * 6.0);
                }
                else
                {
                    // 신발 바닥: 앞이 넓고 가운데가 잘록하며 뒤축이 좁다. 왼발은 네모를 뒤집어 만든다
                    float x = p.x + 0.1 * (p.y - 0.2);
                    float wide = lerp(0.46, 0.64, smoothstep(-0.5, 0.35, p.y)) - 0.15 * exp(-pow((p.y + 0.16) * 4.5, 2.0));
                    float y = p.y / 0.82;
                    float g = 1.0 - sqrt(x * x / (wide * wide) + y * y * y * y);
                    float sole = smoothstep(0.0, 0.26, g) * (1.0 - 0.45 * exp(-pow((p.y + 0.24) * 14.0, 2.0)));
                    float rim = smoothstep(-0.3, -0.08, g) * (1.0 - smoothstep(-0.06, 0.1, g));
                    k = lerp(1.0, i.tint.rgb, sole * i.uv.z) + rim * i.tint.a * i.uv.z;
                }
                fixed4 c = fixed4(k * 0.5, 1);
                UNITY_APPLY_FOG_COLOR(i.fogCoord, c, fixed4(0.5, 0.5, 0.5, 1));
                return c;
            }
            ENDCG
        }
    }
}
