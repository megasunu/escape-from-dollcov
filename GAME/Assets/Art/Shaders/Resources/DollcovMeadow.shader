// 돌코프 풀밭: 화면 가운데 둘레의 네모(_Span) 안에만 풀잎을 그린다. 자리는 네모를 넘어가면 반대쪽으로 되돌리므로 걸어도 풀이 따라 움직이지 않는다.
// Systems/World/RaidMeadow.cs 에서 쓴다. 정점: 풀 포기 자리(x, z), uv.x 잎의 좌우(-1·0·1), uv.y 잎의 높이(0 밑동, 1 끝), uv.z 잎이 기운 쪽, uv.w 포기마다 다른 수.
Shader "Dollcov/Meadow"
{
    SubShader
    {
        Tags { "RenderType"="Opaque" "Queue"="Geometry+10" "IgnoreProjector"="True" }
        Cull Off

        CGINCLUDE
        #include "UnityCG.cginc"
        sampler2D _MeadowMask;   // r: 풀이 나는 자리, g: 우거진 정도
        float4 _MeadowArea;      // x: 1 / 지도 너비(m)
        float4 _Center;          // xz: 네모 가운데, w: 네모 한 변
        float4 _Walker;          // 주인공 자리 (둘레의 풀이 눕는다)
        fixed4 _Root, _Tip, _Dry;

        struct appdata { float4 vertex : POSITION; float4 uv : TEXCOORD0; };

        // 풀잎 끝점의 세계 자리. 그리지 않을 풀이면 keep 이 0
        float3 Blade(appdata v, out float keep, out fixed3 col)
        {
            float span = _Center.w;
            float2 lo = _Center.xz - span * 0.5;
            float2 at = lo + frac((v.vertex.xz - lo) / span) * span;
            float2 m = tex2Dlod(_MeadowMask, float4(at * _MeadowArea.x + 0.5, 0, 0)).rg;
            float lush = smoothstep(0.36, 0.7, m.g);
            float2 e = abs(at - _Center.xz) / (span * 0.5);
            float edge = saturate((1.0 - max(e.x, e.y)) * 6.0);
            float r = v.uv.w;
            keep = step(0.6, m.r) * step(r, lerp(0.3, 1.0, lush)) * step(0.02, edge);
            float h = lerp(0.17, 0.7, lush) * (0.65 + 0.7 * frac(r * 17.3)) * edge;
            float2 dir = float2(cos(v.uv.z), sin(v.uv.z));
            float2 lean = dir * h * (0.35 + 0.4 * frac(r * 7.7));
            // 바람: 넓은 결로 함께 눕는다
            float wave = sin(_Time.y * 1.7 + at.x * 0.35 + at.y * 0.22) * 0.6 + sin(_Time.y * 3.1 + at.x * 1.1 + r * 6.0) * 0.25;
            lean += float2(0.8, 0.5) * wave * h * 0.22;
            // 주인공이 밟은 자리
            float2 away = at - _Walker.xz;
            float d = length(away);
            float press = saturate(1.0 - d / 0.75);
            lean += away / max(d, 0.05) * press * h * 0.9;
            h *= 1.0 - press * 0.65;
            float2 side = float2(-dir.y, dir.x) * v.uv.x * lerp(0.032, 0.058, lush);
            float t = v.uv.y;
            float2 xz = at + dir * 0.05 * frac(r * 31.1) + side + lean * t;
            fixed3 tip = lerp(_Tip.rgb, _Dry.rgb, smoothstep(0.55, 1.0, frac(r * 5.3)) * 0.7);
            col = lerp(_Root.rgb, tip, t);
            return float3(xz.x, h * t, xz.y);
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
            #include "Lighting.cginc"
            #include "AutoLight.cginc"

            // 구름 그림자 (DollcovSurface.shader 의 CloudShade 와 같은 무늬)
            sampler2D _SkyNoise;
            float4 _CloudFlow;
            float CloudShade(float2 xz)
            {
                float2 p = (xz - _CloudFlow.xy) * _CloudFlow.z;
                float c = tex2Dlod(_SkyNoise, float4(p, 0, 0)).r * 0.72 + tex2Dlod(_SkyNoise, float4(p * 2.6 + 0.37, 0, 0)).r * 0.28;
                return 1.0 - _CloudFlow.w * smoothstep(0.42, 0.58, c);
            }

            struct v2f
            {
                float4 pos : SV_POSITION;
                fixed4 col : TEXCOORD0;   // a: 구름 사이로 드는 해
                SHADOW_COORDS(1)
                UNITY_FOG_COORDS(2)
            };

            v2f vert (appdata v)
            {
                v2f o;
                UNITY_INITIALIZE_OUTPUT(v2f, o);
                float keep; fixed3 col;
                float3 wp = Blade(v, keep, col);
                v.vertex = float4(wp, 1);
                o.pos = keep > 0.5 ? mul(UNITY_MATRIX_VP, float4(wp, 1)) : float4(2, 2, 2, 1);
                o.col = fixed4(col, 1);
                if (_CloudFlow.w > 0.001) o.col.a = CloudShade(wp.xz);
                TRANSFER_SHADOW(o);
                UNITY_TRANSFER_FOG(o, o.pos);
                return o;
            }

            fixed4 frag (v2f i) : SV_Target
            {
                float sh = SHADOW_ATTENUATION(i);
                float ndl = saturate(_WorldSpaceLightPos0.y);
                fixed4 c = fixed4(i.col.rgb * (_LightColor0.rgb * ndl * sh * i.col.a + ShadeSH9(float4(0, 1, 0, 1))), 1);
                UNITY_APPLY_FOG(i.fogCoord, c);
                return c;
            }
            ENDCG
        }

        // 손전등·가로등
        Pass
        {
            Tags { "LightMode"="ForwardAdd" }
            Blend One One
            ZWrite Off
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_fwdadd
            #pragma multi_compile_fog
            #include "Lighting.cginc"
            #include "AutoLight.cginc"

            struct v2f
            {
                float4 pos : SV_POSITION;
                fixed3 col : TEXCOORD0;
                float3 wp : TEXCOORD1;
                LIGHTING_COORDS(2, 3)
                UNITY_FOG_COORDS(4)
            };

            v2f vert (appdata v)
            {
                v2f o;
                UNITY_INITIALIZE_OUTPUT(v2f, o);
                float keep; fixed3 col;
                float3 wp = Blade(v, keep, col);
                v.vertex = float4(wp, 1);
                o.pos = keep > 0.5 ? mul(UNITY_MATRIX_VP, float4(wp, 1)) : float4(2, 2, 2, 1);
                o.col = col;
                o.wp = wp;
                TRANSFER_VERTEX_TO_FRAGMENT(o);
                UNITY_TRANSFER_FOG(o, o.pos);
                return o;
            }

            fixed4 frag (v2f i) : SV_Target
            {
                float3 l = normalize(_WorldSpaceLightPos0.xyz - i.wp * _WorldSpaceLightPos0.w);
                // 잎은 얇아 옆에서 비춰도 밝다
                float k = saturate(l.y * 0.7 + 0.3) * LIGHT_ATTENUATION(i);
                fixed4 c = fixed4(i.col * _LightColor0.rgb * k, 1);
                UNITY_APPLY_FOG_COLOR(i.fogCoord, c, fixed4(0, 0, 0, 0));
                return c;
            }
            ENDCG
        }
    }
}
