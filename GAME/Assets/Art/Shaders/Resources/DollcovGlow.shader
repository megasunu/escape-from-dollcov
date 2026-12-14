// 돌코프 빛 웅덩이(밤 가로등). 점 조명 없이 바닥에 깐 네모 하나로 둥근 불빛을 그린다.
// 첫 패스는 바닥 색에 곱해 더하고(어두운 바닥은 조금, 밝은 바닥은 많이 밝아져 실제로 비춘 듯하다),
// 둘째 패스는 옅은 빛을 그냥 더해 아주 어두운 곳에서도 웅덩이가 보이게 한다.
// 무늬 좌표 (-1..1) 의 가운데에서 멀어질수록 부드럽게 옅어진다. Systems/World/StreetLights.cs 에서 쓴다.
Shader "Dollcov/Glow"
{
    Properties
    {
        _Mul ("곱해 밝히기", Float) = 1.6
        _Add ("그냥 더하기", Float) = 0.1
    }
    SubShader
    {
        Tags { "Queue"="Transparent-10" "RenderType"="Transparent" "IgnoreProjector"="True" }
        ZWrite Off
        Cull Off
        Lighting Off
        Offset -1, -1

        CGINCLUDE
        #include "UnityCG.cginc"
        float _Mul, _Add;
        struct appdata { float4 vertex : POSITION; fixed4 color : COLOR; float2 uv : TEXCOORD0; };
        struct v2f { float4 pos : SV_POSITION; fixed4 color : COLOR; float2 uv : TEXCOORD0; };
        v2f vert (appdata v)
        {
            v2f o;
            o.pos = UnityObjectToClipPos(v.vertex);
            o.color = v.color;
            o.uv = v.uv;
            return o;
        }
        float Falloff (float2 uv)
        {
            float f = saturate(1.0 - dot(uv, uv));
            return f * f;
        }
        ENDCG

        Pass
        {
            Blend DstColor One
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            fixed4 frag (v2f i) : SV_Target
            {
                return fixed4(i.color.rgb * (Falloff(i.uv) * i.color.a * _Mul), 1);
            }
            ENDCG
        }
        Pass
        {
            Blend One One
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            fixed4 frag (v2f i) : SV_Target
            {
                return fixed4(i.color.rgb * (Falloff(i.uv) * i.color.a * _Add), 1);
            }
            ENDCG
        }
    }
}
