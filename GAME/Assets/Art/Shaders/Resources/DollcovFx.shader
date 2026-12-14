// 돌코프 짧은 효과(불꽃·연기·파편·탄흔)용. 모든 효과 조각을 그물 하나로 한 번에 그린다.
// 미리 곱한 알파로 섞으므로 한 재질 안에서 덮어 그리기(연기·탄흔)와 더해 그리기(불꽃·궤적)를 함께 쓴다.
// 무늬 좌표의 z 가 1 이면 덮어 그리기, 0 이면 더해 그리기. Systems/Common/Fx.cs 에서 쓴다.
Shader "Dollcov/Fx"
{
    Properties
    {
        _MainTex ("효과 무늬 모음", 2D) = "white" {}
    }
    SubShader
    {
        Tags { "Queue"="Transparent" "RenderType"="Transparent" "IgnoreProjector"="True" }
        Blend One OneMinusSrcAlpha
        ZWrite Off
        Cull Off
        Lighting Off

        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"

            sampler2D _MainTex;

            struct appdata { float4 vertex : POSITION; fixed4 color : COLOR; float3 uv : TEXCOORD0; };
            struct v2f { float4 pos : SV_POSITION; fixed4 color : COLOR; float3 uv : TEXCOORD0; };

            v2f vert (appdata v)
            {
                v2f o;
                o.pos = UnityObjectToClipPos(v.vertex);
                o.color = v.color;
                o.uv = v.uv;
                return o;
            }

            fixed4 frag (v2f i) : SV_Target
            {
                fixed4 c = tex2D(_MainTex, i.uv.xy) * i.color;
                c.rgb *= c.a;
                c.a *= i.uv.z;
                return c;
            }
            ENDCG
        }
    }
}
