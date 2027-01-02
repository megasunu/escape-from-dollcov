// 돌코프 먼 풍경과 하늘: 지도 너머의 실루엣, 천정에서 지평선으로 바뀌는 하늘, 옅은 구름, 별, 해와 달을 그물 하나로 그린다.
// Systems/World/RaidHorizon.cs 에서 쓰고 모양은 Rules/Progress/HorizonShapes.cs 가 만든다.
// 불투명한 것을 다 그린 뒤에 가장 먼 깊이로 그려, 벽과 땅이 가린 자리는 칠하지 않는다. 빛깔은 모두 정점에서 셈하고 화소는 구름 무늬만 두 번 읽는다 (덮는 자리, 빛 쪽의 두께).
// 정점: 보는 이에게서 뻗은 쪽. uv0: 깊이의 차례, 갈래(0 땅, 1 하늘, 2 별, 3 해와 달), 드러나는 정도, 별마다 다른 수. uv1: 별의 귀퉁이.
Shader "Dollcov/Horizon"
{
    Properties
    {
        _Low ("지평선 (안개 빛깔)", Color) = (0.7, 0.75, 0.8, 1)
        _High ("천정", Color) = (0.5, 0.6, 0.75, 1)
        _Lit ("실루엣이 받는 빛", Color) = (1, 1, 1, 1)
        _OrbCol ("해와 달", Color) = (1, 1, 1, 1)
        _Glow ("해 둘레의 빛", Color) = (0, 0, 0, 1)
        _CloudCol ("구름", Color) = (1, 1, 1, 1)
        _Mood ("드러남, 별, 해와 달, 별의 크기", Vector) = (1, 0, 1, 0.002)
        _Orb ("해와 달이 있는 쪽, 크기", Vector) = (0, 1, 0, 0.02)
        _Cloud ("짙기, 시작, 흐름", Vector) = (0.4, 0.5, 0, 0)
        _Under ("구름의 밑", Color) = (1, 1, 1, 1)
        _Band ("지평선과 천정 사이에 더하는 빛, 구름의 잘기", Vector) = (0, 0, 0, 1)
        _Puff ("구름: 또렷함, 밑의 어둠, 빛 쪽으로 더듬는 거리, 드러나는 높이", Vector) = (2.8, 0, 0, 0.22)
    }
    SubShader
    {
        Tags { "Queue"="Geometry+490" "RenderType"="Background" "IgnoreProjector"="True" "DisableBatching"="True" }
        Cull Off
        Lighting Off
        ZWrite On
        ZTest LEqual

        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"

            sampler2D _SkyNoise;
            fixed4 _Low, _High, _Lit, _OrbCol, _Glow, _CloudCol, _Under;
            float4 _Mood, _Orb, _Cloud, _Band, _Puff;

            struct appdata { float4 vertex : POSITION; fixed4 color : COLOR; float4 uv : TEXCOORD0; float2 corner : TEXCOORD1; };
            struct v2f { float4 pos : SV_POSITION; fixed3 color : COLOR; float3 uv : TEXCOORD0; float2 lit : TEXCOORD1; };   // z: 구름이 덮는 정도, lit: 빛 쪽(위와 해)으로 옮긴 자리

            float3 SkyAt (float3 d)
            {
                float t = saturate((d.y - 0.04) / 0.8);
                t *= 2.0 - t;
                float3 c = lerp(_Low.rgb, _High.rgb, t) + _Band.rgb * (t * (1.0 - t) * 4.0);
                // 해 둘레와 노을: 지평선에서는 안개 빛깔과 맞물리게 사라진다
                float g = saturate(dot(d, _Orb.xyz));
                g *= g; g *= g;
                return c + _Glow.rgb * (g * g * saturate(d.y * 9.0) * _Mood.x);
            }

            v2f vert (appdata v)
            {
                v2f o;
                float kind = v.uv.y;
                float3 d = v.vertex.xyz, more = 0;
                if (kind > 2.5)
                {
                    float3 side = normalize(cross(float3(0, 1, 0.001), _Orb.xyz)), up = cross(_Orb.xyz, side);
                    d = normalize(_Orb.xyz + (side * d.x + up * d.y) * (_Orb.w * step(0.01, _Mood.z)));
                    more = _OrbCol.rgb * _Mood.z;
                }
                else if (kind > 1.5)
                {
                    float shine = _Mood.y * v.uv.z * (0.8 + 0.2 * sin(_Time.y * (1.0 + 2.0 * v.uv.w) + v.uv.w * 40.0));
                    float3 side = normalize(cross(float3(0, 1, 0.001), d)), up = cross(d, side);
                    d += (side * v.corner.x + up * v.corner.y) * (_Mood.w * (0.6 + 0.6 * v.uv.z) * step(0.01, _Mood.y));
                    more = float3(0.8, 0.88, 1.0) * shine;
                }
                float3 c = SkyAt(d) + more;
                if (kind < 0.5) c = lerp(c, v.color.rgb * _Lit.rgb, v.uv.z * _Mood.x);
                o.color = saturate(c);
                o.uv = float3(d.xz / (max(d.y, 0.0) + 0.22) * (0.16 * _Band.w) + _Cloud.zw, _Cloud.x * step(0.5, kind) * smoothstep(0.03, _Puff.w, d.y));
                o.lit = o.uv.xy + (_Orb.xz * 0.5 - d.xz) * _Puff.z;
                o.pos = mul(UNITY_MATRIX_VP, float4(_WorldSpaceCameraPos + d * 50.0, 1.0));
                // 가장 먼 면 바로 앞: 가까운 겹일수록 아주 조금 앞이라 뒤의 겹과 하늘을 거른다
                float lift = (v.uv.x + 1.0) * 5e-7;
                #if defined(UNITY_REVERSED_Z)
                o.pos.z = o.pos.w * lift;
                #else
                o.pos.z = o.pos.w * (1.0 - lift * 2.0);
                #endif
                return o;
            }

            fixed4 frag (v2f i) : SV_Target
            {
                fixed n = tex2D(_SkyNoise, i.uv.xy).r;
                fixed m = tex2D(_SkyNoise, i.lit).r;
                fixed3 puff = lerp(_CloudCol.rgb, _Under.rgb, saturate((m - _Cloud.y) * _Puff.y));
                return fixed4(lerp(i.color, puff, saturate((n - _Cloud.y) * _Puff.x) * i.uv.z), 1);
            }
            ENDCG
        }
    }
}
