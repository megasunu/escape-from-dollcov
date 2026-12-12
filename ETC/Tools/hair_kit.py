#!/usr/bin/env python3
"""무료 배포본 조각 잇기: 맞는 견본이 없는 뒷머리를 이미 우리 머리에 맞춘 견본 가닥(hair_vroid.STRANDS)을 자르고 옮기고 이어 만든다.
hair_gen.build_styles 가 hair_vroid.fit_all 뒤에 부른다. 땋은 줄기·번·묶는 끈만 절차적(hair_gen.Hair.braid·bun·tie)으로 만든다.

  long_straight  롱헤어 스트레이트  센다가야 시노 뒷머리를 허리 위에서 가지런히 자름
  long_wave      롱헤어 웨이브      시노 뒷머리에 귀 아래부터 물결
  hime           히메컷            스트레이트 + 견본 D 옆머리를 턱 높이에서 자른 덩어리
  twin           트윈테일          견본 G 의 사이드 포니테일 꼬리(리본 포함)를 거울로 비춰 양쪽으로
  pigtails       양갈래머리         여성 견본 짧은 트윈테일 꼬리를 귀 뒤 낮은 자리로 옮겨 길게 늘이고 어깨 앞으로
  braid          땋은머리          Seed-san 머리(꼬리 뺌) + 목덜미 묶은 자리에서 땋은 줄기
  side_braid     옆으로 땋은머리    Seed-san 머리(꼬리 뺌) + 귀 뒤에서 가슴 앞으로 땋은 줄기
  buns           똥머리            Micket 포니테일 머리(꼬리 뺌) + 묶은 자리에 감아 올린 번 (번만 절차적)
"""
import numpy as np


def _merge(L):
    V, T, F, o = [], [], [], 0
    for P, t, f in L:
        V.append(P); T.append(t); F.append(f + o); o += len(P)
    if not V: return np.zeros((0, 3)), np.zeros(0), np.zeros((0, 3), np.int64)
    return np.concatenate(V), np.concatenate(T), np.concatenate(F)


def _copy(L):
    return [(P.copy(), t.copy(), f.copy()) for P, t, f in L]


def _mirror(L):
    return [(P * [-1, 1, 1], t.copy(), f[:, [0, 2, 1]]) for P, t, f in L]


def _cut_faces(L, keep_fn):
    """면 가운데가 keep_fn 에 맞는 면만 남긴다 (쓰지 않는 정점은 그대로 둔다)."""
    out = []
    for P, t, f in L:
        k = keep_fn(P[f].mean(1))
        if k.any(): out.append((P, t, f[k]))
    return out


def _rot(axis, ang):
    a = np.asarray(axis, float); a /= np.linalg.norm(a)
    K = np.array([[0, -a[2], a[1]], [a[2], 0, -a[0]], [-a[1], a[0], 0]])
    return np.eye(3) + np.sin(ang) * K + (1 - np.cos(ang)) * K @ K


def _align(d0, d1):
    """d0 를 d1 로 돌리는 회전 행렬."""
    d0 = d0 / np.linalg.norm(d0); d1 = d1 / np.linalg.norm(d1)
    ax = np.cross(d0, d1); s = np.linalg.norm(ax)
    if s < 1e-8: return np.eye(3)
    return _rot(ax, np.arctan2(s, d0 @ d1))


def _blunt(L, y_cut, soft=0.012):
    """끝을 가지런히 자르기: y_cut 아래 정점을 y_cut 근처로 모은다 (끝이 한 줄로)."""
    out = []
    for P, t, f in L:
        P = P.copy(); m = P[:, 1] < y_cut
        P[m, 1] = y_cut - soft * (1 - np.exp((P[m, 1] - y_cut) / 0.05))
        out.append((P, t, f))
    return out


def _collide(L, body, H, pref, m=0.006):
    for P, t, f in L:
        for i in np.nonzero(P[:, 1] < H.chin + 0.01)[0]:
            P[i] = body.collide(P[i], pref, m)
    return L


def build(H, body, hr, report=print):
    import hair_vroid as hv
    from hair_gen import Mesh
    S = hv.STRANDS
    out = {}

    def put(name, L, tie=None):
        V, T, F = _merge(L)
        out[name] = (0, V, T, F)
        if tie:
            Vt, Tt, Ft = _merge(tie) if isinstance(tie, list) else tie
            if len(Ft): out[name + "__tie"] = (1, Vt, Tt, Ft)

    def mesh_tie(fn):
        m = Mesh(); fn(m); V, T, F = m.arrays(); return (V, T, F)

    # ── 시노: 스트레이트·웨이브·히메컷 ──
    shino_b, shino_s = S["shino"]["back"], S["shino"]["side"]
    y_cut = 1.16
    straight = _blunt(_copy(shino_b), y_cut)
    put("long_straight", straight)
    wave = _copy(shino_b)
    for P, t, f in wave:
        d = P - H.c; d[:, 1] = 0; d /= np.linalg.norm(d, axis=1, keepdims=True) + 1e-9
        s = np.clip((H.chin + 0.02 - P[:, 1]) / 0.06, 0, 1)
        ph = (H.chin - P[:, 1]) / 0.085 * 2 * np.pi
        side = np.cross(d, [0, 1, 0])
        P += d * (0.013 * s * (1 + np.sin(ph)))[:, None] + side * (0.006 * s * np.sin(ph + 1.3))[:, None]
    put("long_wave", _collide(wave, body, H, "back"))
    side_cut = _blunt(_copy(S["d"]["side"]), H.chin - 0.005, soft=0.004)  # 견본 D 의 굵은 옆머리를 턱에서 자름
    put("hime", straight + side_cut)

    # ── G: 트윈테일 (꼬리와 리본을 거울로) ──
    g_b, g_t = S["g"]["back"], S["g"]["tie"]
    T0 = np.concatenate([P for P, t, f in g_t]).mean(0)
    tail = [g for g in g_b if np.linalg.norm(g[0][np.argmax(g[0][:, 1])] - T0) < 0.09 and g[0][:, 0].mean() * np.sign(T0[0]) > 0.03]
    rest = [g for g in g_b if not any(g is x for x in tail)]
    put("twin", _copy(rest) + _copy(tail) + _mirror(tail), _copy(g_t) + _mirror(g_t))
    report("  조각 잇기 트윈테일: 꼬리 가닥 %d 를 거울로" % len(tail))

    # ── 여성 견본: 양갈래머리 (꼬리를 귀 뒤 낮게, 길게, 어깨 앞으로) ──
    f_b = S["female"]["back"]
    ftail = [g for g in f_b if abs(g[0][np.argmin(g[0][:, 1])][0]) > 0.11 and g[0][:, 1].min() < H.c[1] - 0.06]
    fbase = [g for g in f_b if not any(g is x for x in ftail)]
    L = _copy(fbase); ties = []
    for sgn in (-1, 1):
        side = [g for g in ftail if g[0][:, 0].mean() * sgn > 0]
        if not side: continue
        allp = np.concatenate([g[0] for g in side])
        top = allp[allp[:, 1] > allp[:, 1].max() - 0.03].mean(0)
        d0 = allp.mean(0) - top
        Tn = H.surf(sgn * 112, -6, 0.012)
        R = _align(d0, np.array([sgn * 0.25, -1.0, 0.45]))
        dn = R @ (d0 / np.linalg.norm(d0))
        for P, t, f in _copy(side):
            q = (P - top) @ R.T
            along = q @ dn
            q += dn[None] * (np.clip(along, 0, None) * 0.55)[:, None]  # 아래로 1.55배
            L.append((Tn + q, t, f))
        ties.append(mesh_tie(lambda m: hr.tie(m, Tn + dn * 0.006, dn, r=0.014)))
    put("pigtails", _collide(L, body, H, "front"), [x for x in ties])
    report("  조각 잇기 양갈래: 꼬리 가닥 %d" % len(ftail))

    # ── Seed-san 머리 + 땋은 줄기 ──
    s_b, s_t = S["seed"]["back"], S["seed"]["tie"]
    ST = np.concatenate([P for P, t, f in s_t]).mean(0)
    seed_base = _cut_faces(_copy(s_b), lambda C: ~((C[:, 1] < ST[1] - 0.004) & (C[:, 2] < ST[2] + 0.03)))
    m = Mesh(); tm = Mesh()
    end, tg = hr.braid(m, ST + [0, 0.004, -0.004], (0, -1, -0.25), 0.42)
    hr.tie(tm, ST, (0, -0.3, -1), r=0.013); hr.tie(tm, end, tg, r=0.012)
    hr.tail(m, end, tg, 0.05, n=6, spread=0.008, width=0.01)
    V, T, F = m.arrays()
    put("braid", seed_base + [(V, T, F)], mesh_tie(lambda mm: (mm.add(*tm.arrays()))))
    m = Mesh(); tm = Mesh()
    T2 = H.surf(118, -14, 0.012)
    end, tg = hr.braid(m, T2, (0.4, -1, 0.5), 0.3, pref="front")
    hr.tie(tm, T2, (0.5, -0.6, 0.6), r=0.013); hr.tie(tm, end, tg, r=0.011)
    hr.tail(m, end, tg, 0.045, n=6, spread=0.008, width=0.01, pref="front")
    V, T, F = m.arrays()
    put("side_braid", seed_base + [(V, T, F)], mesh_tie(lambda mm: (mm.add(*tm.arrays()))))

    # ── Micket 머리(꼬리 뺌) + E 의 번: 똥머리 ──
    mk = S["micket"]["back"]
    MT = np.array([0.0, 1.49, H.surf(180, np.degrees(np.arcsin((1.49 - H.c[1]) / 0.11)), 0)[2] - 0.004])
    mbase = _cut_faces(_copy(mk), lambda C: ~(((C[:, 1] < MT[1] + 0.005) & (C[:, 2] < MT[2] - 0.006))
                                             | ((C[:, 1] < MT[1] - 0.02) & (C[:, 2] < -0.04) & (np.abs(C[:, 0]) < 0.075))))
    # 번: 견본 E 의 옆 번 조각은 부채꼴 다발이라 둥근 번으로 쓸 수 없어, 묶은 자리에 감아 올린 번을 얹는다 (hair_gen.Hair.bun)
    od = np.array([0, 0.35, -1.0]); od /= np.linalg.norm(od)
    m = Mesh(); hr.bun(m, MT + od * 0.032, 0.04, od)
    L = [m.arrays()]
    ties = mesh_tie(lambda m: hr.tie(m, MT + np.array([0, 0.008, -0.006]), (0, 0.1, -1), r=0.02))
    put("buns", mbase + L, ties)
    report("  조각 잇기 똥머리: 꼬리 뺀 Micket 머리 + 번")
    return out
