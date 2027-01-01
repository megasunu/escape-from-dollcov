// 돌코프 바람에 날리는 잎: 주인공 둘레의 네모(_Box) 안에서 되풀이해 흘려보낸다. 마름모 하나라 반투명이 없다.
// Systems/World/SkyFx.cs 에서 쓴다. 정점: 네모 안의 자리, uv.xy 마름모 귀퉁이, uv.z 몇째 잎인지(0..1), uv.w 잎마다 다른 수.
Shader "Dollcov/Leaves"
{
    SubShader
    {
        Tags { "RenderType"="Opaque" "Queue"="Geometry+20" "IgnoreProjector"="True" }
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

            float4 _Center, _Box;   // _Center.w: 그리는 잎의 몫 (0..1)
            float4 _Travel;         // xz: 바람에 흘러간 거리(m)
            fixed4 _LeafA, _LeafB;

            struct appdata { float4 vertex : POSITION; float4 uv : TEXCOORD0; };
            struct v2f { float4 pos : SV_POSITION; fixed3 col : TEXCOORD0; UNITY_FOG_COORDS(1) };

            v2f vert (appdata v)
            {
                v2f o;
                UNITY_INITIALIZE_OUTPUT(v2f, o);
                float id = v.uv.w, t = _Time.y;
                // 다섯에 둘은 땅을 구르고 나머지는 떠서 내려온다
                float low = step(frac(id * 5.3), 0.4);
                float3 p = v.vertex.xyz;
                p.xz += _Travel.xz * (0.7 + 0.6 * frac(id * 11.7)) * lerp(1.0, 0.55, low);
                p.x += sin(t * 1.3 + id * 40.0) * 0.45;
                p.z += cos(t * 1.1 + id * 57.0) * 0.45;
                p.y -= t * (0.25 + 0.3 * frac(id * 3.9));
                float3 lo = float3(_Center.x - _Box.x * 0.5, 0, _Center.z - _Box.z * 0.5);
                p = lo + frac((p - lo) / _Box.xyz) * _Box.xyz;
                p.y = lerp(p.y + 0.05, 0.05 + abs(sin(t * 2.1 + id * 23.0)) * 0.1, low);
                float2 e = abs(p.xz - _Center.xz) / (_Box.xz * 0.5);
                // 나타나고 사라질 때는 짙기 대신 크기를 줄인다
                float size = saturate((1.0 - max(e.x, e.y)) * 5.0) * saturate(lerp((_Box.y - p.y) * 1.5, 1.0, low)) * saturate((_Center.w - v.uv.z) * 12.0);
                size *= 0.07 + 0.05 * frac(id * 31.0);
                // 뒤집히며 돈다
                float a = t * (1.2 + 2.0 * frac(id * 2.3)) + id * 44.0, b = t * (1.7 + 2.6 * frac(id * 9.1)) + id * 19.0;
                float tip = sin(b) * lerp(1.0, 0.45, low);
                float3 along = normalize(float3(cos(a), tip * 0.8, sin(a)));
                float3 across = normalize(cross(along, float3(0.25 * cos(b), 1.0, 0.25 * sin(b))));
                float3 n = cross(along, across);
                float3 wp = p + (along * v.uv.y + across * v.uv.x) * size;
                o.pos = mul(UNITY_MATRIX_VP, float4(wp, 1));
                fixed3 leaf = lerp(_LeafA.rgb, _LeafB.rgb, frac(id * 7.3)) * (0.8 + 0.4 * frac(id * 13.1));
                o.col = leaf * (_LightColor0.rgb * (0.25 + 0.5 * abs(dot(n, normalize(_WorldSpaceLightPos0.xyz)))) + ShadeSH9(float4(0, 1, 0, 1)));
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
    }
}
