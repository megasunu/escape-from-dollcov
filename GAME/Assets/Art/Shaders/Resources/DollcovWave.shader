// 돌코프 물의 움직임: 수면에 어른거리는 잔물결과, 기슭을 핥고 물러나는 거품. 수면 바로 위에 얹는 얇은 판이라 물빛은 그대로 비친다.
// Systems/World/LivingWater.cs 에서 쓴다. uv0: 물인 정도(기슭 0.5 … 깊은 물 1), 물이 흐르는 쪽과 빠르기(m/초), 거품의 세기. uv1: 거품이 닿는 금, 잔물결의 세기.
Shader "Dollcov/Wave"
{
    Properties
    {
        _MainTex ("큰 얼룩 잡음", 2D) = "gray" {}
    }
    SubShader
    {
        Tags { "Queue"="Transparent-20" "RenderType"="Transparent" "IgnoreProjector"="True" }
        Blend SrcAlpha OneMinusSrcAlpha
        ZWrite Off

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
            fixed4 _Color;

            struct appdata { float4 vertex : POSITION; float4 uv : TEXCOORD0; float2 edge : TEXCOORD1; };
            struct v2f
            {
                float4 pos : SV_POSITION;
                float4 uv : TEXCOORD0;
                float4 at : TEXCOORD1;  // xy: 세계 좌표, zw: 거품의 금, 잔물결
                float3 light : TEXCOORD2;
                UNITY_FOG_COORDS(3)
            };

            v2f vert (appdata v)
            {
                v2f o;
                UNITY_INITIALIZE_OUTPUT(v2f, o);
                float3 wp = mul(unity_ObjectToWorld, v.vertex).xyz;
                o.pos = UnityObjectToClipPos(v.vertex);
                o.uv = v.uv;
                o.at = float4(wp.xz, v.edge);
                o.light = _LightColor0.rgb * 0.45 * saturate(_WorldSpaceLightPos0.y * 2.0) + ShadeSH9(float4(0, 1, 0, 1)) * 0.8;
                UNITY_TRANSFER_FOG(o, o.pos);
                return o;
            }

            fixed4 frag (v2f i) : SV_Target
            {
                float t = _Time.y;
                float2 run = i.uv.yz * t * 0.09, blow = _LiveWind.xy * _LiveWind.w * 0.05;
                float a = tex2D(_MainTex, i.at.xy * 0.085 - run - blow).r;
                float b = tex2D(_MainTex, i.at.yx * 0.117 + float2(0.37, 0.11) + float2(t * 0.011, -t * 0.014)).r;
                // 두 잡음이 만나는 가는 줄이 물비늘이 된다
                float glint = saturate(1.0 - abs(a - b) * 11.0);
                glint *= glint * smoothstep(0.45, 0.72, a * 0.6 + b * 0.4 + 0.12 * _LiveWind.z);
                float show = glint * i.at.w * (0.16 + 0.26 * saturate(_LiveWind.z));
                // 기슭: 거품 줄이 천천히 밀려왔다 물러난다
                float beat = sin(t * 0.85 + a * 7.0 + (i.at.x + i.at.y) * 0.22);
                float line0 = i.at.z + 0.055 + 0.055 * beat, d = i.uv.x - line0;
                float foam = (1.0 - smoothstep(0.0, 0.03 + 0.03 * b, abs(d))) * smoothstep(0.32, 0.55, b + 0.12 * beat);
                // 물러난 자리에 남는 옅은 막
                float film = smoothstep(0.1, 0.0, d) * step(0.0, d) * 0.22 * (0.5 - 0.5 * beat);
                show = max(show, (foam * 0.6 + film) * i.uv.w) * smoothstep(i.at.z - 0.03, i.at.z + 0.01, i.uv.x);
                fixed4 c = fixed4(_Color.rgb * i.light, saturate(show) * _Color.a);
                UNITY_APPLY_FOG(i.fogCoord, c);
                return c;
            }
            ENDCG
        }
    }
}
