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
            #include "UnityCG.cginc"

            float4 vert (float4 vertex : POSITION) : SV_POSITION { return UnityObjectToClipPos(vertex); }
            fixed4 frag () : SV_Target { return 0; }
            ENDCG
        }
    }
}
