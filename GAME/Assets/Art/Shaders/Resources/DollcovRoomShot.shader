// 은신처 화면의 방을 미리 그려 둔 그림으로 칠한다. 방의 그물은 그대로 그리되(깊이와 가장자리가 그대로다),
// 질감과 빛을 화소마다 다시 셈하지 않고 같은 카메라로 그려 둔 그림에서 같은 화소의 색을 가져온다.
// Systems/World/HideoutRoom.Shot.cs 에서 쓴다.
Shader "Dollcov/RoomShot"
{
    Properties
    {
        _MainTex ("그려 둔 방", 2D) = "black" {}
    }
    SubShader
    {
        Tags { "RenderType"="Opaque" "Queue"="Geometry" }
        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"

            sampler2D _MainTex;

            struct appdata { float4 vertex : POSITION; };
            struct v2f { float4 pos : SV_POSITION; float4 sp : TEXCOORD0; };

            v2f vert (appdata v)
            {
                v2f o;
                o.pos = UnityObjectToClipPos(v.vertex);
                o.sp = ComputeScreenPos(o.pos);
                return o;
            }

            fixed4 frag (v2f i) : SV_Target
            {
                return fixed4(tex2D(_MainTex, i.sp.xy / i.sp.w).rgb, 1);
            }
            ENDCG
        }
    }
}
