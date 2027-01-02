// 돌코프 출격 지역 겉면: 바닥·벽·지붕용. 세계 좌표로 무늬를 입히므로 상자 크기와 상관없이 무늬 크기가 같다.
// 넓은 면에서 같은 무늬가 되풀이돼 보이지 않도록 큰 얼룩(두 크기의 잡음)으로 색과 무늬를 섞는다.
// 정점 색(알파 = 무늬 세기)을 쓰면 창문 유리·창틀처럼 무늬 없는 부분도 한 그물에 담을 수 있다.
// 기본 그리기 방식(내장 렌더링)용. Systems/World/Surfaces.cs 에서 재질을 만든다.
Shader "Dollcov/Surface"
{
    Properties
    {
        _Color ("기본 색", Color) = (1,1,1,1)
        _MainTex ("무늬 (밝기 약 0.8)", 2D) = "white" {}
        _Noise ("큰 얼룩 잡음", 2D) = "gray" {}
        _Scale ("무늬 한 장 크기 (m)", Float) = 4
        _Gain ("무늬 밝기 보정", Float) = 1.25
        _MacroScale ("큰 얼룩 크기 (m)", Float) = 30
        _MacroAmt ("큰 얼룩 세기", Float) = 1
        _MacroA ("얼룩 색 가", Color) = (0.85,0.85,0.85,1)
        _MacroB ("얼룩 색 나", Color) = (1.1,1.1,1.1,1)
        _UseVColor ("정점 색 사용", Float) = 0
        _Grime ("벽 아래 때", Float) = 0.15
        _Sway ("바람에 흔들림 (잎 재질만 1)", Float) = 0
        [HideInInspector] _DepthTest ("깊이 견주기 (4: 같아도 그린다, 2: 더 가까울 때만)", Float) = 4
    }
    SubShader
    {
        Tags { "RenderType"="Opaque" "Queue"="Geometry" }

        CGINCLUDE
        #include "UnityCG.cginc"
        #ifdef _VEIL
        #include "DollcovVeil.cginc"
        #endif
        sampler2D _MainTex, _Noise;
        fixed4 _Color, _MacroA, _MacroB;
        half _Scale, _Gain, _MacroScale, _MacroAmt, _UseVColor, _Grime, _Sway;

        // 바람 (World/RaidGroves.cs 의 GroveView 가 건다): xz 는 밀리는 쪽과 거리(m). 잎 재질이 아니거나 바람이 없으면 그대로다
        float4 _TreeWind;
        // 지나가는 인형 (World/RaidTracks.cs 가 건다): xy 자리, z 눌린 정도, w 지나간 뒤의 시간(지금 서 있는 인형은 -1)
        float4 _Tread[16];
        float _TreadCount;

        // w: 흔들리는 정도 (줄기 0, 잎 끝 1). 깊이·그림자 패스도 같은 자리를 쓰도록 물체 좌표로 돌려준다
        float4 Swayed(float4 v, float w)
        {
            if (_Sway * w <= 0.001) return v;
            float3 p = mul(unity_ObjectToWorld, v).xyz;
            float t = _Time.y;
            // 넓은 결로 밀려왔다 가는 바람에 잔떨림을 얹는다
            float gust = 0.35 + 0.65 * sin(t * 0.8 + p.x * 0.09 + p.z * 0.06);
            float flutter = sin(t * 2.1 + p.x * 0.7 + p.z * 0.5) * 0.5 + sin(t * 4.3 + p.x * 2.3 + p.z * 1.9 + p.y * 1.7) * 0.25;
            float2 push = _TreeWind.xz * (gust + flutter) * w * _Sway;
            // 덤불: 인형이 헤치면 옆으로 밀리고, 지나간 뒤에는 떨다가 멎는다 (키 큰 나무의 잎은 그대로)
            int treads = p.y < 1.9 ? (int)_TreadCount : 0;
            for (int n = 0; n < treads; n++)
            {
                float4 k = _Tread[n];
                float2 away = p.xz - k.xy;
                float d = length(away), shove = saturate(1.0 - d / 0.95) * k.z * w * _Sway;
                push += away / max(d, 0.05) * shove * (k.w < 0.0 ? 0.24 : 0.1 * sin(k.w * 15.0) * k.z);
            }
            p.xz += push;
            p.y -= dot(push, push) * 1.5;
            return mul(unity_WorldToObject, float4(p, 1.0));
        }

        // 면 방향에 따라 세계 좌표로 무늬 좌표를 고른다 (윗면: xz, 옆면: 벽을 따라가는 축과 높이)
        float2 SurfUV(float3 wp, float3 n)
        {
            float3 a = abs(n);
            // 기운 지붕면은 처마와 나란하게 줄이 가도록 돈다 (평평한 면은 xz)
            if (a.y > 0.6) return a.x > a.z ? wp.zx : wp.xz;
            return a.x > a.z ? wp.zy : wp.xy;
        }

        // 눈 덮인 지도: 눈 지도의 r 은 눈이 쌓이기 시작하는 높이(16m 를 1로), g 는 그보다 낮은 바닥에 드문드문 남은 눈, b 는 바람에 쓸린 무늬, a 는 물이나 발자국 길이라 맨땅에도 눈을 덮지 않는 자리
        sampler2D _SnowMask;
        float4 _SnowArea; // x: 1 / 지도 너비(m), y: 눈 세기 (0 이면 눈 없는 장면), z: 비에 젖은 정도

        float3 Snowed(float3 col, float3 wp, float3 n, float m2, float grain)
        {
            float4 k = tex2Dlod(_SnowMask, float4(wp.xz * _SnowArea.x + 0.5, 0, 0));
            // 되풀이되지 않는 큰 무늬에 잔무늬를 조금만 섞어 가장자리를 들쭉날쭉하게 한다
            float drift = k.b + (m2 - 0.5) * 0.22;
            float over = smoothstep(-0.06, -0.01, wp.y - k.r * 16.0);
            // 눈 지도의 칸이 굵어(약 0.7m) 포장과 건물 가장자리의 맨땅까지 눈이 걷혔다. 맨땅은 높이 0, 포장은 0.012 부터이므로 높이로 가려 덮는다
            over = max(over, step(wp.y, 0.005) * (1.0 - smoothstep(0.04, 0.24, k.a)));
            // 맨땅은 바람에 쓸린 자리마다 마른 풀이 비친다
            over *= 1.0 - 0.7 * smoothstep(0.62, 0.74, drift) * step(wp.y, 0.06);
            float left = k.g * smoothstep(0.55, 0.67, drift) * 0.85 * step(wp.y, 0.3);
            float up = smoothstep(0.42, 0.75, n.y + (m2 - 0.5) * 0.25);
            float3 snow = float3(0.8, 0.84, 0.9) * lerp(1.0, grain, 0.35);
            return lerp(col, snow, max(over, left) * up * _SnowArea.y);
        }

        // 비 오는 지도: 하늘이 보이는 윗면이 어둡게 젖고, 포장된 바닥에는 웅덩이가 고여 빗방울 물결이 인다
        float3 Wetted(float3 col, float3 wp, float3 n, float m2)
        {
            float3 k = tex2Dlod(_SnowMask, float4(wp.xz * _SnowArea.x + 0.5, 0, 0)).rgb;
            float open = smoothstep(-0.06, -0.01, wp.y - k.r * 16.0 + 0.3 * step(0.02, k.g)) * _SnowArea.z;
            float up = smoothstep(0.3, 0.9, n.y);
            col *= 1.0 - lerp(0.18, 0.32, step(0.3, k.g)) * open * (0.35 + 0.65 * up);
            float flat = step(0.97, n.y) * step(wp.y, 0.3) * open;
            float drift = k.b + (m2 - 0.5) * 0.16;
            float paved = step(0.3, k.g), brim = lerp(0.63, 0.56, paved);
            float pool = smoothstep(brim, brim + 0.05, drift) * flat * lerp(0.4, 1.0, paved);
            // 고인 물은 하늘을 비춰 젖은 바닥보다 밝다 (빛을 받기 전의 색이라 밤에는 함께 어두워진다)
            col = lerp(col, col * 0.4 + float3(0.25, 0.28, 0.32), pool * 0.8);
            // 칸마다 때를 달리해 번지는 동그라미
            float2 cell = floor(wp.xz * 1.6), q = frac(wp.xz * 1.6) - 0.5;
            float h = frac(sin(dot(cell, float2(12.99, 78.23))) * 4375.85);
            float t = frac(_Time.y * 1.1 + h);
            float2 off = (float2(frac(h * 7.3), frac(h * 13.7)) - 0.5) * 0.4;
            float ring = 1.0 - smoothstep(0.0, 0.035, abs(length(q - off) - t * 0.28));
            return col + ring * (1.0 - t) * flat * (0.05 + 0.14 * pool) * unity_FogColor.rgb;
        }

        // 밤 등불이 벽과 물건을 밝히는 빛 지도 (Rules/Progress/LampWash.cs): r·g 는 등이 있는 쪽(0.5 가 0), b 는 세기, a 는 등 높이(8m 를 1로)
        sampler2D _LampMap;
        float4 _LampArea; // x: 1 / 지도 너비(m), y: 세기 (0 이면 낮이라 읽지 않는다)

        float3 LampWash(float3 wp, float3 n)
        {
            // 면에서 반 미터 물러나 읽는다: 벽의 바깥 면은 마당의 빛을, 안쪽 면은 실내의 어둠을 읽는다
            float4 k = tex2Dlod(_LampMap, float4((wp.xz + n.xz * 0.5) * _LampArea.x + 0.5, 0, 0));
            float2 dir = (k.rg * 255.0 - 128.0) / 127.0;
            float h = k.a * 8.0, up = smoothstep(0.3, 0.7, n.y);
            float side = max(0.0, dot(n.xz, dir) + 0.2 * k.b);
            // 윗면: 땅은 빛 웅덩이가 이미 밝히므로 차나 상자 위만, 지붕은 빼고
            float top = 0.6 * k.b * smoothstep(0.3, 0.5, wp.y) * (1.0 - smoothstep(2.2, 2.8, wp.y)) * step(wp.y, h);
            // 등보다 높은 곳은 금방 어두워지고, 아래로는 천천히 옅어진다
            float over = wp.y - h, below = min(over, 0.0) / 7.0;
            float fade = (1.0 - smoothstep(0.0, lerp(2.6, 1.2, saturate(h / 6.0)), over)) / (1.0 + below * below);
            // 낮게 깔린 불은 모닥불뿐이라 높이로 불빛 색을 가른다
            float3 tint = lerp(float3(1.0, 0.56, 0.24), float3(1.0, 0.8, 0.52), smoothstep(0.5, 1.0, h));
            return tint * (lerp(side, top, up) * fade * _LampArea.y);
        }

        // 주인공이 든 큰 방 (World/RaidInnerLight.cs 가 건다): 네모는 x0 z0 x1 z1, 밝히는 몫 rgb 와 지붕 높이
        float4 _HallBox, _HallLift;

        // 바닥은 빛 자국의 그물이 밝히므로 그 위로 솟은 것만. 벽과 지붕으로 갈수록 옅어지고 방 밖은 0 이다
        float3 HallLift(float3 wp)
        {
            float2 a = wp.xz - _HallBox.xy, b = _HallBox.zw - wp.xz;
            float up = smoothstep(0.12, 0.3, wp.y) * (1.0 - smoothstep(_HallLift.w - 0.8, _HallLift.w - 0.2, wp.y));
            return _HallLift.rgb * (up * smoothstep(0.0, 2.2, min(min(a.x, a.y), min(b.x, b.y))));
        }

        // 하늘의 흐름 (World/SkyFx.cs 가 건다): 세기가 0 이면 아무것도 읽지 않는다
        sampler2D _SkyNoise;
        float4 _CloudFlow; // xy: 구름이 흘러간 거리(m), z: 1 / 구름 무늬 크기, w: 그림자 짙기
        float4 _MistFlow;  // x: 바람 쪽으로 흘러간 거리(m), y: 높이(m), z: 짙기
        float4 _MistSize;  // xy: 1 / 바람 쪽·옆쪽 무늬 크기, zw: 바람 쪽
        float4 _FarBolt;   // xyz: 먼 번개가 비추는 쪽, w: 세기

        // 구름 그림자: 해가 닿는 몫만 줄인다
        float CloudShade(float3 wp)
        {
            float2 p = (wp.xz - _CloudFlow.xy) * _CloudFlow.z;
            float c = tex2Dlod(_SkyNoise, float4(p, 0, 0)).r;
            return 1.0 - _CloudFlow.w * smoothstep(0.4, 0.62, c);
        }

        // 바닥을 훑고 가는 안개: 옅은 곳과 짙은 곳이 바람을 따라 흐른다. 주인공 둘레는 옅게 둔다
        float Mist(float3 wp)
        {
            // 바닥에 깔리므로 높은 곳은 읽지 않는다
            if (wp.y >= _MistFlow.y) return 0.0;
            float2 w = _MistSize.zw;
            float2 p = float2(dot(wp.xz, w) - _MistFlow.x, dot(wp.xz, float2(-w.y, w.x)));
            float m = tex2Dlod(_SkyNoise, float4(p * _MistSize.xy, 0, 0)).r;
            float far = saturate((distance(_WorldSpaceCameraPos, wp) - 12.0) * 0.05);
            return smoothstep(0.42, 0.72, m) * _MistFlow.z * lerp(0.6, 1.0, far) * (1.0 - wp.y / _MistFlow.y);
        }

        // 포장의 가는 줄눈 (Rules/Progress/GroundPaint.Yards.cs 의 Thin): 무늬 세기가 0.012 인 꼭짓점은 멀어질수록 바탕빛(rgb)으로 옅어져 번쩍이지 않는다. w 가 0 이면 쓰지 않는 장면
        float4 _GroundThin;
        fixed4 Thinned(fixed4 c, float3 wp)
        {
            float thin = _GroundThin.w * _UseVColor * step(abs(c.a - 0.012), 0.003);
            return lerp(c, fixed4(_GroundThin.rgb, 1), thin * smoothstep(24.0, 46.0, distance(_WorldSpaceCameraPos, wp)));
        }

        float _PlainSurf; // 1 이면 둘째 무늬를 읽지 않는다 (화질 낮음, Flow/SceneLighting.cs)

        // 무늬 + 큰 얼룩을 입힌 바탕 색
        float3 SurfBase(float3 wp, float3 n, fixed4 vc)
        {
            float4 v = lerp(float4(1,1,1,1), vc, _UseVColor);
            float2 uv = SurfUV(wp, n) / _Scale;
            float m1 = tex2D(_Noise, wp.xz / _MacroScale).r;
            float m2 = tex2D(_Noise, wp.xz / (_MacroScale * 0.37) + float2(0.31, 0.57)).r;
            float macro = saturate(m1 * 0.65 + m2 * 0.35);
            // 같은 무늬를 다른 크기·자리로 한 번 더 읽어 얼룩에 따라 섞는다 (되풀이 무늬 숨기기)
            float3 t1 = tex2D(_MainTex, uv).rgb;
            float3 t = t1;
            UNITY_BRANCH
            if (_PlainSurf < 0.5)
            {
                float3 t2 = tex2D(_MainTex, uv * 0.43 + float2(0.37, 0.71)).rgb;
                t = lerp(t1, t2, smoothstep(0.35, 0.65, m2) * 0.6);
            }
            t = lerp(float3(1, 1, 1), t * _Gain, v.a);
            float3 tint = lerp(float3(1,1,1), lerp(_MacroA.rgb, _MacroB.rgb, smoothstep(0.2, 0.8, macro)), _MacroAmt * v.a);
            float3 col = _Color.rgb * v.rgb * t * tint;
            // 세운 면은 땅에 가까울수록 살짝 때가 탄다
            float side = 1.0 - saturate(abs(n.y) * 2.0);
            col *= 1.0 - _Grime * side * v.a * (1.0 - saturate(wp.y / 1.1));
            // 채도를 살짝 눌러 기본 재질(옅은 반사광)과 어울리게
            col = lerp(dot(col, float3(0.3, 0.59, 0.11)).xxx, col, 0.85);
            if (_SnowArea.y > 0.001) col = Snowed(col, wp, n, m2, saturate(t1.g * _Gain));
            if (_SnowArea.z > 0.001) col = Wetted(col, wp, n, m2);
            return col;
        }
        ENDCG

        Pass
        {
            Tags { "LightMode"="ForwardBase" }
            // 뒤로 미룬 바닥(Surfaces.Later)은 위층부터 그리므로, 멀어서 깊이가 같아진 자리에서 먼저 그린 위층이 남아야 한다
            ZTest [_DepthTest]
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_fwdbase
            #pragma multi_compile_local _ _VEIL
            #pragma multi_compile_fog
            #include "Lighting.cginc"
            #include "AutoLight.cginc"

            struct appdata { float4 vertex : POSITION; float3 normal : NORMAL; fixed4 color : COLOR; float2 sway : TEXCOORD0; };
            struct v2f
            {
                float4 pos : SV_POSITION;
                float3 n : TEXCOORD0;
                float3 wp : TEXCOORD1;
                fixed4 vc : TEXCOORD2;
                SHADOW_COORDS(3)
                UNITY_FOG_COORDS(4)
                float3 sky : TEXCOORD5; // 하늘빛 (화소마다 셈하면 본 그림의 거의 1할을 쓴다. 면 안에서 고르게 바뀌므로 꼭짓점에서 셈한다)
            };

            v2f vert (appdata v)
            {
                v2f o;
                v.vertex = Swayed(v.vertex, v.sway.x);
                o.pos = UnityObjectToClipPos(v.vertex);
                o.n = UnityObjectToWorldNormal(v.normal);
                o.wp = mul(unity_ObjectToWorld, v.vertex).xyz;
                o.vc = Thinned(v.color, o.wp);
                o.sky = ShadeSH9(float4(o.n, 1));
                TRANSFER_SHADOW(o);
                UNITY_TRANSFER_FOG(o, o.pos);
                return o;
            }

            fixed4 frag (v2f i) : SV_Target
            {
                #ifdef _VEIL
                VeilClip(i.wp, i.pos.xy, 0.0);
                #endif
                float3 n = normalize(i.n);
                float3 base = SurfBase(i.wp, n, i.vc);
                float sh = SHADOW_ATTENUATION(i);
                float ndl = saturate(dot(n, _WorldSpaceLightPos0.xyz));
                if (_CloudFlow.w > 0.001) sh *= CloudShade(i.wp);
                float3 col = base * (_LightColor0.rgb * ndl * sh + i.sky);
                // 잎은 해를 비쳐 보인다: 우러러본 나무 밑면이 까맣게 죽지 않게 아래를 보는 면일수록 누르스름한 빛을 더한다
                if (_Sway > 0.001) col += base * _LightColor0.rgb * float3(0.44, 0.46, 0.24) * (0.5 - 0.5 * n.y);
                if (_HallLift.g > 0.001) col += col * HallLift(i.wp) * (1.0 - ndl * sh) * (1.0 - saturate(col));
                // 이미 밝은 면에는 덜 더해 하얗게 뜨지 않게 한다
                if (_LampArea.y > 0.001) col += base * LampWash(i.wp, n) * (1.0 - saturate(col));
                // 먼 번개: 그쪽을 바라보는 면만 푸르스름하게 드러난다
                if (_FarBolt.w > 0.001) col += base * float3(0.66, 0.78, 1.0) * (_FarBolt.w * (0.2 + saturate(dot(n, _FarBolt.xyz)))) * (1.0 - saturate(col));
                if (_MistFlow.z > 0.001) col = lerp(col, unity_FogColor.rgb, Mist(i.wp));
                fixed4 c = fixed4(col, 1);
                UNITY_APPLY_FOG(i.fogCoord, c);
                return c;
            }
            ENDCG
        }

        // 점 조명 (밤 지도의 건물 전등)
        Pass
        {
            Tags { "LightMode"="ForwardAdd" }
            Blend One One
            ZWrite Off
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_fwdadd
            #pragma multi_compile_local _ _VEIL
            #pragma multi_compile_fog
            #include "Lighting.cginc"
            #include "AutoLight.cginc"

            struct appdata { float4 vertex : POSITION; float3 normal : NORMAL; fixed4 color : COLOR; float2 sway : TEXCOORD0; };
            struct v2f
            {
                float4 pos : SV_POSITION;
                float3 n : TEXCOORD0;
                float3 wp : TEXCOORD1;
                fixed4 vc : TEXCOORD2;
                LIGHTING_COORDS(3, 4)
                UNITY_FOG_COORDS(5)
            };

            v2f vert (appdata v)
            {
                v2f o;
                v.vertex = Swayed(v.vertex, v.sway.x);
                o.pos = UnityObjectToClipPos(v.vertex);
                o.n = UnityObjectToWorldNormal(v.normal);
                o.wp = mul(unity_ObjectToWorld, v.vertex).xyz;
                o.vc = Thinned(v.color, o.wp);
                TRANSFER_VERTEX_TO_FRAGMENT(o);
                UNITY_TRANSFER_FOG(o, o.pos);
                return o;
            }

            fixed4 frag (v2f i) : SV_Target
            {
                #ifdef _VEIL
                VeilClip(i.wp, i.pos.xy, 0.0);
                #endif
                float3 n = normalize(i.n);
                float3 base = SurfBase(i.wp, n, i.vc);
                float3 l = normalize(_WorldSpaceLightPos0.xyz - i.wp * _WorldSpaceLightPos0.w);
                float atten = LIGHT_ATTENUATION(i);
                fixed4 c = fixed4(base * _LightColor0.rgb * saturate(dot(n, l)) * atten, 1);
                UNITY_APPLY_FOG_COLOR(i.fogCoord, c, fixed4(0, 0, 0, 0));
                return c;
            }
            ENDCG
        }

        // 그림자와 화면 깊이: 흔들린 잎과 같은 자리에 그려야 그림자가 어긋나지 않는다
        Pass
        {
            Name "SHADOWCASTER"
            Tags { "LightMode"="ShadowCaster" }
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_shadowcaster
            #pragma multi_compile_local _ _VEIL

            struct appdata { float4 vertex : POSITION; float3 normal : NORMAL; float2 sway : TEXCOORD0; };
            struct v2f
            {
                V2F_SHADOW_CASTER;
                #ifdef _VEIL
                float3 wp : TEXCOORD1;
                #endif
            };

            v2f vert (appdata v)
            {
                v2f o;
                v.vertex = Swayed(v.vertex, v.sway.x);
                #ifdef _VEIL
                o.wp = mul(unity_ObjectToWorld, v.vertex).xyz;
                #endif
                TRANSFER_SHADOW_CASTER_NORMALOFFSET(o)
                return o;
            }

            float4 frag (v2f i) : SV_Target
            {
                #ifdef _VEIL
                // 그림자는 온전히 드리우고, 카메라의 깊이 그림(빛 치우침이 0)에서만 비운다: 구멍 너머의 바닥이 제 그림자를 받는다
                if (!any(unity_LightShadowBias)) VeilClip(i.wp, i.pos.xy, 0.0);
                #endif
                SHADOW_CASTER_FRAGMENT(i)
            }
            ENDCG
        }
    }
    Fallback "Legacy Shaders/Diffuse"
}
