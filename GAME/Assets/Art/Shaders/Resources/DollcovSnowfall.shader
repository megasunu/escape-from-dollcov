// 돌코프 내리는 눈: 눈송이 자리를 시간에 따라 흘려보내고, 주인공 둘레의 네모(_Box) 안으로 되돌린다.
// 비는 같은 점을 떨어지는 쪽으로 길게 늘여 그린다.
// Systems/World/RaidSnow.cs 의 Snowfall 에서 쓴다. 정점마다 uv.xy 는 네모 귀퉁이, z 는 크기, w 는 흔들림 박자.
Shader "Dollcov/Snowfall"
{
    SubShader
    {
        Tags { "Queue"="Transparent+20" "RenderType"="Transparent" "IgnoreProjector"="True" }
        Blend SrcAlpha OneMinusSrcAlpha
        ZWrite Off
        Cull Off

        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"

            float4 _Center, _Box, _Drift, _Shift, _Streak; // _Streak: xyz 늘이는 쪽, w 크기 배수
            fixed4 _Color;

            struct appdata { float4 vertex : POSITION; float4 uv : TEXCOORD0; };
            struct v2f { float4 pos : SV_POSITION; float3 uv : TEXCOORD0; };

            v2f vert (appdata v)
            {
                v2f o;
                float t = _Time.y;
                float3 p = v.vertex.xyz + _Drift.xyz * t + _Shift.xyz + _Drift.w;
                p.x += sin(t * 0.9 + v.uv.w) * 0.35;
                p.z += cos(t * 0.7 + v.uv.w * 1.7) * 0.35;
                float3 lo = float3(_Center.x - _Box.x * 0.5, 0, _Center.z - _Box.z * 0.5);
                p = lo + frac((p - lo) / _Box.xyz) * _Box.xyz;
                // 네모 가장자리에서 튀지 않게 옅어진다
                float2 e = abs(p.xz - _Center.xz) / (_Box.xz * 0.5);
                float fade = saturate((1.0 - max(e.x, e.y)) * 5.0) * saturate(p.y * 3.0) * saturate((_Box.y - p.y) * 0.6);
                float4 view = mul(UNITY_MATRIX_V, float4(p + _Streak.xyz * v.uv.y, 1));
                view.xy += v.uv.xy * v.uv.z * _Streak.w;
                o.pos = mul(UNITY_MATRIX_P, view);
                o.uv = float3(v.uv.xy, fade * _Center.w);
                return o;
            }

            fixed4 frag (v2f i) : SV_Target
            {
                float a = saturate(1.35 - dot(i.uv.xy, i.uv.xy) * 1.35);
                return fixed4(_Color.rgb, a * i.uv.z * _Color.a);
            }
            ENDCG
        }
    }
}
