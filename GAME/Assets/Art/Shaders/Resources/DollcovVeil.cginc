// 주인공을 가리는 겉면을 점무늬로 비우는 셈. 셈과 수는 Systems/Rules/Progress/SeeThrough.cs 와 같아야 한다.
// _VEIL 을 켠 재질(Systems/World/Veils.cs)에서만 쓴다. 평소의 재질에는 잘라 내기가 아예 들어가지 않아 느려지지 않는다.
#ifndef DOLLCOV_VEIL
#define DOLLCOV_VEIL

// 구멍이 열린 정도를 다른 값으로 읽을 셰이더(Dollcov/Stir)는 넣기 전에 VEIL_OPEN 을 정한다
#ifndef VEIL_OPEN
#define VEIL_OPEN _VeilAt.w
#endif

float4 _VeilAt;    // xyz: 주인공의 가슴, w: 구멍이 열린 정도
float4 _VeilRing;  // x·y: 안쪽·바깥 반지름, z: 가장 많이 비치는 정도, w: 가슴 높이
float4 _VeilFoot;  // x·y: 비치기 시작하는 높이와 다 비치는 높이, z·w: 함께 걷히는 것이 벽에서 나온 거리와 높이
float _VeilFade;   // 통째로 걷히는 정도 (지붕)
float _VeilJut;    // 벽에서 튀어나온 것만 걷히는 정도 (현관 지붕, 차양)
float4 _VeilBox;   // 건물의 네모: 가운데 xz, 반너비 xz

float VeilCut(float3 wp)
{
    float3 to = _VeilAt.xyz - _WorldSpaceCameraPos, v = wp - _WorldSpaceCameraPos;
    float len = max(length(to), 0.01);
    to /= len;
    float t = dot(v, to);
    float ring = 1.0 - smoothstep(_VeilRing.x, _VeilRing.y, length(v - to * t) * len / max(t, 0.01));
    float2 flat = to.xz / max(length(to.xz), 0.001);
    float front = smoothstep(0.0, 0.3, dot(_VeilAt.xz - wp.xz, flat));
    float foot = smoothstep(_VeilFoot.x, _VeilFoot.y, wp.y - _VeilAt.y + _VeilRing.w);
    float cut = ring * front * foot * step(0.0, t) * _VeilRing.z * VEIL_OPEN;
    float2 off = abs(wp.xz - _VeilBox.xy) - _VeilBox.zw;
    float jut = step(_VeilFoot.z, max(off.x, off.y)) * step(_VeilFoot.w, wp.y) * _VeilJut;
    return max(cut, max(_VeilFade, jut));
}

// pos: 화소 자리 (SV_POSITION). more: 깊이 단계는 살짝 더 비워, 깊이만 남고 색이 없는 점이 생기지 않게 한다
void VeilClip(float3 wp, float2 pos, float more)
{
    // 뒤집어 그리는 화면(깊이 그림)에서도 같은 점이 남게 한다
    if (_ProjectionParams.x < 0.0) pos.y = _ScreenParams.y - pos.y;
    float2 p = fmod(floor(pos), 4.0);
    float2 a = fmod(p, 2.0), b = floor(p * 0.5);
    // 네 칸 네모의 차례 (0~15): 2x2 무늬를 두 번 겹친 것
    float2 w = float2(abs(a.x - a.y), abs(b.x - b.y));
    float order = 4.0 * (2.0 * w.x + a.y) + 2.0 * w.y + b.y;
    float cut = VeilCut(wp);
    clip((order + 0.5) / 16.0 - cut - more * step(0.001, cut));
}
#endif
