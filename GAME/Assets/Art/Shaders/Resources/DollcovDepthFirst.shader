// 깊이만 먼저 그린다. 질감 겉면은 화소마다 무늬를 네 번 읽어 비싼데, 나중에 그린 것에 덮일 화소까지 칠하곤 했다.
// 깊이를 먼저 채워 두면 눈에 보이는 면만 한 번 칠한다 (그림은 그대로다). Systems/World/DepthFirst.cs 에서 쓴다.
// 그림자 패스도 물려받는 셰이더도 두지 않는다: 그림자 지도와 화면 깊이 그림에는 원래 재질만 그린다.
Shader "Dollcov/DepthFirst"
{
    SubShader
    {
        Tags { "Queue"="Geometry-100" "IgnoreProjector"="True" }
        Pass
        {
            ColorMask 0
            ZWrite On
            // 살짝 뒤로 물려, 뒤이어 칠하는 같은 면이 셈 오차로 가려지지 않게 한다
            Offset 1, 1
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            // 주인공을 가려 비치는 동안에만 켠다: 본 그림과 똑같이 잘라 내야 구멍 너머가 보인다
            #pragma multi_compile_local _ _VEIL
            #include "UnityCG.cginc"

            #ifdef _VEIL
            #include "DollcovVeil.cginc"
            struct v2f { float4 pos : SV_POSITION; float3 wp : TEXCOORD0; };
            v2f vert (float4 vertex : POSITION)
            {
                v2f o;
                o.pos = UnityObjectToClipPos(vertex);
                o.wp = mul(unity_ObjectToWorld, vertex).xyz;
                return o;
            }
            fixed4 frag (v2f i) : SV_Target { VeilClip(i.wp, i.pos.xy, 0.01); return 0; }
            #else
            float4 vert (float4 vertex : POSITION) : SV_POSITION { return UnityObjectToClipPos(vertex); }
            fixed4 frag () : SV_Target { return 0; }
            #endif
            ENDCG
        }
    }
}
