#!/usr/bin/env python3
"""몸통 다듬기: 메이크휴먼 여성 몸(CC0)의 가슴·배꼽·윗몸 모양을 참고해 피부 몸통을 고친다 (body_import.py 가 부른다).

자료: MakeHuman 기본 몸 hm08 과 체형 조절 자료 (MPFB 2.0 묶음 data/), 2020년 9월부터 CC0.
      https://download.tuxfamily.org/makehuman/releases/  (mpfb-2.0.0-a2.zip)

하는 일
  1. 젊은 여성(가슴 컵·탄력, 배꼽 안으로) 몸을 만들고, 인형 몸이므로 젖꼭지 둘레를 매끈하게 편다.
  2. 높이 표지(가랑이·배꼽·가슴 끝·어깨관절·목)로 높이를 맞추고, 높이마다 몸통 단면의 너비·앞뒤 깊이를 우리 몸에 맞춘다.
  3. 우리 피부의 몸통 면을 두 번 잘게 나눈 뒤(배꼽 같은 작은 오목이 보이도록), 정점마다 법선 방향으로
     맞춘 참고 몸 겉면까지 옮긴다. 앞쪽은 거의 그대로 따르고, 등·팔·목·가랑이 쪽으로 갈수록 덜 따른다.
"""
import gzip, os
import numpy as np


# ── 메이크휴먼 몸 ───────────────────────────────────────────────────────────

def _target(data, rel):
    p = os.path.join(data, "targets", rel + ".target.gz")
    idx, dv = [], []
    for line in gzip.open(p, "rt"):
        s = line.split()
        if len(s) < 4 or line[0] == "#": continue
        idx.append(int(s[0])); dv.append([float(x) for x in s[1:4]])
    return np.array(idx, np.int64), np.array(dv)


def mh_female(data, cup=0.75, firm=0.7, navel_in=0.6):
    V, F, G = [], [], []
    grp = None
    for line in open(os.path.join(data, "3dobjs", "base.obj")):
        if line.startswith("v "): V.append([float(x) for x in line.split()[1:4]])
        elif line.startswith("g "): grp = line.split()[1]
        elif line.startswith("f "):
            F.append([int(p.split("/")[0]) - 1 for p in line.split()[1:]]); G.append(grp)
    V = np.array(V)
    def add(rel, w):
        nonlocal V
        if w == 0: return
        i, d = _target(data, rel)
        if len(i): V[i] += w * d
    add("macrodetails/universal-female-young-averagemuscle-averageweight", 1.0)
    add("macrodetails/asian-female-young", 0.5); add("macrodetails/caucasian-female-young", 0.5)
    add("breast/female-young-averagemuscle-averageweight-maxcup-averagefirmness", cup * (1 - firm))
    add("breast/female-young-averagemuscle-averageweight-maxcup-maxfirmness", cup * firm)
    add("stomach/stomach-navel-in", navel_in)
    joints = {}
    for f, g in zip(F, G):
        if g and g.startswith("joint-"): joints.setdefault(g, set()).update(f)
    J = {g: V[list(s)].mean(0) * 0.1 for g, s in joints.items()}
    tris = []
    for f, g in zip(F, G):
        if g != "body": continue
        for k in range(1, len(f) - 1): tris.append([f[0], f[k], f[k + 1]])
    T = np.array(tris)
    navel_idx, navel_d = _target(data, "stomach/stomach-navel-in")
    w = np.linalg.norm(navel_d, axis=1)
    navel = (V[navel_idx] * w[:, None]).sum(0) / w.sum() * 0.1
    return V * 0.1, T, J, navel   # 데시미터 → 미터


def _neighbors(T, n):
    e = np.concatenate([T[:, [0, 1]], T[:, [1, 2]], T[:, [2, 0]]]); e = np.concatenate([e, e[:, ::-1]])
    return e, np.bincount(e[:, 0], minlength=n).astype(float)


def smooth_spots(V, T, centers, radius, iters=40):
    """점 둘레(반지름 안)만 고르게 편다 (인형 몸: 젖꼭지 없앰)."""
    e, deg = _neighbors(T, len(V))
    m = np.zeros(len(V), bool)
    for c in centers: m |= np.linalg.norm(V - c, axis=1) < radius
    V = V.copy()
    for _ in range(iters):
        avg = np.stack([np.bincount(e[:, 0], weights=V[e[:, 1], k], minlength=len(V)) for k in range(3)], 1) / np.maximum(deg, 1)[:, None]
        V[m] = V[m] * 0.4 + avg[m] * 0.6
    return V


# ── 단면 맞추기 ─────────────────────────────────────────────────────────────

def slices(P, ys, h=0.012):
    """높이마다 (절반 너비, 앞 z, 뒤 z, 가운데 x)."""
    out = []
    for y in ys:
        s = P[np.abs(P[:, 1] - y) < h]
        if len(s) < 6: out.append((np.nan,) * 4); continue
        out.append((np.percentile(np.abs(s[:, 0]), 99), s[:, 2].max(), s[:, 2].min(), 0.0))
    A = np.array(out)
    for k in range(4):  # 빈 곳 채우고 고르게
        col = A[:, k]; ok = ~np.isnan(col)
        col = np.interp(ys, ys[ok], col[ok]); A[:, k] = np.convolve(np.pad(col, 2, mode="edge"), np.ones(5) / 5, mode="valid")
    return A


def align(mhV, mhT, mh_land, our_land, mh_torso, our_torso):
    """참고 몸 → 우리 몸: 높이 표지 사이를 선형으로 잇고, 높이마다 단면 너비·앞뒤 깊이를 맞춘다."""
    ky = sorted(mh_land); src = np.array([mh_land[k] for k in ky]); dst = np.array([our_land[k] for k in ky])
    o = np.argsort(src); src, dst = src[o], dst[o]
    def ymap(y):
        y = np.asarray(y, float)
        lo = dst[0] + (y - src[0]) * (dst[1] - dst[0]) / (src[1] - src[0])
        hi = dst[-1] + (y - src[-1]) * (dst[-1] - dst[-2]) / (src[-1] - src[-2])
        return np.where(y < src[0], lo, np.where(y > src[-1], hi, np.interp(y, src, dst)))
    Q = mhV.copy(); Q[:, 1] = ymap(mhV[:, 1])
    ys = np.arange(dst[0] - 0.06, dst[-1] + 0.06, 0.01)
    A = slices(Q[mh_torso], ys); B = slices(our_torso, ys)
    def at(S, y, k): return np.interp(y, ys, S[:, k])
    y = Q[:, 1]
    hwA, hwB = at(A, y, 0), at(B, y, 0)
    fA, bA, fB, bB = at(A, y, 1), at(A, y, 2), at(B, y, 1), at(B, y, 2)
    cA, cB = (fA + bA) / 2, (fB + bB) / 2
    R = Q.copy()
    R[:, 0] = Q[:, 0] * hwB / np.maximum(hwA, 1e-3)
    front = Q[:, 2] > cA
    R[:, 2] = np.where(front, cB + (Q[:, 2] - cA) * (fB - cB) / np.maximum(fA - cA, 1e-3),
                       cB + (Q[:, 2] - cA) * (cB - bB) / np.maximum(cA - bA, 1e-3))
    return R


# ── 잘게 나누기 ─────────────────────────────────────────────────────────────

def subdivide_all(meshes, select):
    """여러 부분을 함께 잘게 나눈다. select(V, G) → 나눌 정점 표시 (또는 select(V, G, F) → 나눌 면 표시).
    표시된 면은 넷으로 나누고, 그 이웃 면(다른 부분 포함, 위치로 같은 모서리)은 갈라진 모서리 수에 맞춰
    둘·셋·넷으로 나눠 T자 이음(틈)이 생기지 않게 한다. meshes: [[V, N, UV, F, G]]."""
    def key(a, b): return tuple(sorted((tuple(a), tuple(b))))
    q = lambda V: np.round(V / 2e-4).astype(np.int64)
    split = set()
    for V, N, UV, F, G in meshes:
        try: fm = select(V, G, F)
        except TypeError: fm = select(V, G)[F].all(1)
        K = q(V)
        for f in F[fm]:
            for a, b in ((f[0], f[1]), (f[1], f[2]), (f[2], f[0])): split.add(key(K[a], K[b]))
    out = []
    for V, N, UV, F, G in meshes:
        K = q(V); V, N, UV, G = list(V), list(N), list(UV), list(G)
        mid = {}
        def m(a, b):
            k = (min(a, b), max(a, b))
            if k not in mid:
                mid[k] = len(V)
                V.append((V[a] + V[b]) / 2); n = N[a] + N[b]; N.append(n / (np.linalg.norm(n) + 1e-12))
                UV.append((UV[a] + UV[b]) / 2); G.append(G[a])
            return mid[k]
        nf = []
        for a, b, c in F:
            s_ab, s_bc, s_ca = key(K[a], K[b]) in split, key(K[b], K[c]) in split, key(K[c], K[a]) in split
            n = s_ab + s_bc + s_ca
            if n == 0: nf.append([a, b, c])
            elif n == 3:
                ab, bc, ca = m(a, b), m(b, c), m(c, a)
                nf += [[a, ab, ca], [ab, b, bc], [ca, bc, c], [ab, bc, ca]]
            else:
                # 갈라진 모서리가 앞에 오도록 돌린다
                while not (key(K[a], K[b]) in split): a, b, c = b, c, a
                ab = m(a, b)
                if n == 1: nf += [[a, ab, c], [ab, b, c]]
                elif key(K[b], K[c]) in split:
                    bc = m(b, c); nf += [[a, ab, c], [ab, b, bc], [ab, bc, c]]
                else:
                    ca = m(c, a); nf += [[a, ab, ca], [ab, b, c], [ab, c, ca]]
        out.append([np.array(V), np.array(N), np.array(UV), np.array(nf), np.array(G)])
    return out


# ── 옮겨 붙이기 ─────────────────────────────────────────────────────────────

def transfer(parts, groups, data, our_land, our_shoulder_x, levels=2, report=print):
    from scipy.spatial import cKDTree
    mhV, mhT, mhJ, mh_navel = mh_female(data)
    used = np.unique(mhT)
    # 인형 몸: 가슴 끝(젖꼭지) 둘레를 매끈하게
    apex = []
    for s in (-1, 1):
        m = (mhV[:, 0] * s > 0.03) & (mhV[:, 1] > mh_navel[1] + 0.1) & (mhV[:, 1] < mhJ["joint-neck"][1]) & np.isin(np.arange(len(mhV)), used)
        i = np.where(m)[0][np.argmax(mhV[m, 2])]; apex.append(mhV[i])
    mhV = smooth_spots(mhV, mhT, apex, 0.022)
    # 참고 몸의 몸통 (팔·다리 빼기)
    sh = (abs(mhJ["joint-l-shoulder"][0]) + abs(mhJ["joint-r-shoulder"][0])) / 2
    ys = mhJ["joint-l-shoulder"][1]
    mid = mhV[used][np.abs(mhV[used, 0]) < 0.01]
    crotch_mh = mid[mid[:, 1] < mhJ["joint-pelvis"][1]][:, 1].min()
    x = np.abs(mhV[:, 0]); y = mhV[:, 1]
    arm = (x > sh - 0.02 + np.maximum(0, ys - y) * 0.55) & (y < ys + 0.06)
    mh_torso = np.isin(np.arange(len(mhV)), used) & ~arm & (y > crotch_mh - 0.04) & (y < mhJ["joint-neck"][1] + 0.02)
    mh_land = {"crotch": crotch_mh, "navel": mh_navel[1], "bust": np.mean([a[1] for a in apex]),
               "shoulder": ys, "neck": mhJ["joint-neck"][1]}
    # 우리 몸통 점들
    ours = np.concatenate([p[3][(groups[i] == "trunk")] for i, p in enumerate(parts) if p[0].endswith("_SKIN") and "Body" in p[0]])
    R = align(mhV, mhT, mh_land, our_land, mh_torso, ours)
    report("참고 몸 표지 (가랑이 %.3f, 배꼽 %.3f, 가슴 %.3f, 어깨 %.3f, 목 %.3f) → 우리 몸 (%s)" % (
        mh_land["crotch"], mh_land["navel"], mh_land["bust"], mh_land["shoulder"], mh_land["neck"],
        ", ".join("%.3f" % our_land[k] for k in ("crotch", "navel", "bust", "shoulder", "neck"))))
    # 맞춘 참고 몸 겉면: 촘촘한 점과 법선
    tri = mhT[mh_torso[mhT].all(1)]
    Tp = R[tri]; fn = np.cross(Tp[:, 1] - Tp[:, 0], Tp[:, 2] - Tp[:, 0]); fn /= np.linalg.norm(fn, axis=1, keepdims=True) + 1e-12
    pts, nrs = [], []
    for a, b in [(1 / 3, 1 / 3), (0.6, 0.2), (0.2, 0.6), (0.2, 0.2), (0, 0), (1, 0), (0, 1), (0.5, 0.5), (0.5, 0), (0, 0.5)]:
        pts.append(Tp[:, 0] * (1 - a - b) + Tp[:, 1] * a + Tp[:, 2] * b); nrs.append(fn)
    P = np.concatenate(pts); Nn = np.concatenate(nrs); tree = cKDTree(P)
    def ramp(v, a, b): t = np.clip((v - a) / (b - a), 0, 1); return t * t * (3 - 2 * t)
    # 1) 몸 부분마다 잘게 나누고, 옮길 양(참고 겉면까지 거리)과 따를 정도를 구한다
    work = {}
    body = [i for i, p in enumerate(parts) if p[0].endswith("_SKIN") and "Body" in p[0]]
    meshes = [[parts[i][3], parts[i][4], parts[i][5], parts[i][6], groups[i]] for i in body]
    sel = lambda V, G: (G == "trunk") & (V[:, 1] > our_land["crotch"] - 0.02) & (V[:, 1] < our_land["neck"] + 0.03)
    for _ in range(levels): meshes = subdivide_all(meshes, sel)
    for i, (V2, N2, UV2, F2, G2) in zip(body, meshes):
        dd, ii = tree.query(V2, k=6)
        q = P[ii].mean(1); qn = Nn[ii].mean(1); qn /= np.linalg.norm(qn, axis=1, keepdims=True) + 1e-12
        delta = np.clip(((q - V2) * qn).sum(1), -0.035, 0.035)
        yy = V2[:, 1]
        w = ramp(yy, our_land["crotch"] + 0.01, our_land["crotch"] + 0.07) * (1 - ramp(yy, our_land["shoulder"], our_land["neck"] + 0.02))
        w = w * (0.35 + 0.65 * ramp(V2[:, 2], -0.04, 0.02))
        w = w * (1 - ramp(np.abs(V2[:, 0]), our_shoulder_x - 0.05, our_shoulder_x + 0.01))
        w = w * (G2 == "trunk") * (dd[:, 0] < 0.05)
        work[i] = [V2, N2, UV2, F2, G2, delta * w]
    # 2) 부분 경계: 다른 부분에 같은 자리 정점이 없는 열린 모서리 정점(나눈 곳과 안 나눈 곳 사이 T자 이음)은 움직이지 않는다
    keys = {}
    for i, (V2, N2, UV2, F2, G2, d) in work.items():
        for k in map(tuple, np.round(V2 / 2e-4).astype(np.int64)): keys[k] = keys.get(k, 0) | (1 << (i % 60))
    fixed = []
    for i, (V2, N2, UV2, F2, G2, d) in work.items():
        e = np.sort(np.concatenate([F2[:, [0, 1]], F2[:, [1, 2]], F2[:, [2, 0]]]), 1)
        u, c = np.unique(e, axis=0, return_counts=True)
        ov = np.unique(u[c == 1])
        kk = np.round(V2[ov] / 2e-4).astype(np.int64)
        lone = np.array([bin(keys[tuple(k)]).count("1") < 2 for k in kk], bool)
        fixed.append(V2[ov[lone]])
    fixed = np.concatenate(fixed) if fixed else np.zeros((0, 3))
    arm = np.concatenate([w_[0][np.char.startswith(w_[4].astype(str), "arm") | (w_[4] == "head")] for w_ in work.values()])
    ft = cKDTree(fixed) if len(fixed) else None; at = cKDTree(arm) if len(arm) else None
    # 3) 부분을 묶은 그물에서 옮길 양을 고르게 (잡음 없애기), 고정점 둘레는 0 으로 이어지게
    allv = np.concatenate([w_[0] for w_ in work.values()])
    gid = np.unique(np.round(allv / 2e-4).astype(np.int64), axis=0, return_inverse=True)[1].reshape(-1)
    ng = gid.max() + 1; off = 0; edges = []; disp = np.zeros(ng); cnt = np.zeros(ng); gate = np.ones(ng)
    for i, w_ in work.items():
        V2, F2, d = w_[0], w_[3], w_[5]
        g = gid[off:off + len(V2)]; w_.append(g); off += len(V2)
        np.add.at(disp, g, d); np.add.at(cnt, g, 1)
        edges += [g[F2[:, [0, 1]]], g[F2[:, [1, 2]]], g[F2[:, [2, 0]]]]
        fall = np.ones(len(V2))
        if ft is not None: fall *= ramp(ft.query(V2)[0], 0.0, 0.02)
        if at is not None: fall *= ramp(at.query(V2)[0], 0.0, 0.035)
        np.minimum.at(gate, g, fall)
    disp /= np.maximum(cnt, 1)
    e = np.concatenate(edges); e = np.concatenate([e, e[:, ::-1]]); deg = np.bincount(e[:, 0], minlength=ng)
    for _ in range(12):
        avg = np.bincount(e[:, 0], weights=disp[e[:, 1]], minlength=ng) / np.maximum(deg, 1)
        disp = disp * 0.5 + avg * 0.5
    disp *= gate
    out, moved = [], 0
    new_groups = list(groups)
    for i, p in enumerate(parts):
        if i not in work: out.append(p); continue
        name, img, blend = p[0], p[1], p[2]
        V2, N2, UV2, F2, G2, d, g = work[i]
        dv = N2 * disp[g][:, None]
        # 가슴 골짜기 벽은 법선이 옆을 향해, 그대로 옮기면 양쪽 벽이 가운데 선을 넘어 엇갈린다 → 가운데 쪽으로는 원래 거리의 절반까지만
        nx = V2[:, 0] + dv[:, 0]; lim = np.abs(V2[:, 0]) * 0.5
        over = (np.sign(V2[:, 0]) * nx < lim) & (np.abs(V2[:, 0]) > 1e-4)
        dv[over, 0] = np.sign(V2[over, 0]) * lim[over] - V2[over, 0]
        V2 = V2 + dv
        moved += int((np.abs(disp[g]) > 1e-3).sum())
        out.append((name, img, blend, V2, N2, UV2, F2)); new_groups[i] = G2
    report("몸통 다듬기: 참고 몸을 따라 옮긴 정점 %d (고정한 이음 정점 %d)" % (moved, len(fixed)))
    return out, new_groups


# ── 발 ──────────────────────────────────────────────────────────────────────

def transfer_feet(parts, groups, data, ankle_y, slim=0.88, report=print):
    """발: 양말 모양 덩어리 대신 메이크휴먼 발(뒤꿈치·발등·발바닥 아치·발가락)을 맞춰 옮긴다. 조금 가늘게."""
    from scipy.spatial import cKDTree
    mhV, mhT, mhJ, _ = mh_female(data)
    used = np.isin(np.arange(len(mhV)), np.unique(mhT))
    ank_mh = (mhJ["joint-l-ankle"][1] + mhJ["joint-r-ankle"][1]) / 2
    def ramp(v, a, b): t = np.clip((v - a) / (b - a), 0, 1); return t * t * (3 - 2 * t)
    out = list(parts); moved = 0
    body = [i for i, p in enumerate(parts) if p[0].endswith("_SKIN") and "Body" in p[0]]
    ours_all = np.concatenate([parts[i][3] for i in body])
    gl = np.concatenate([groups[i] for i in body])
    for s in (-1, 1):
        # 우리 발 / 참고 발 범위
        mo = np.char.startswith(gl.astype(str), "leg") & (ours_all[:, 1] < ankle_y + 0.01) & (ours_all[:, 0] * s > 0)
        O = ours_all[mo]
        mm = used & (mhV[:, 1] < ank_mh + 0.01) & (mhV[:, 0] * s > 0)
        M = mhV[mm]
        if len(O) < 10 or len(M) < 10: continue
        o0, o1 = O.min(0), O.max(0); m0, m1 = M.min(0), M.max(0)
        oc = (o0 + o1) / 2; mc = (m0 + m1) / 2
        scale = (o1 - o0) / np.maximum(m1 - m0, 1e-6)
        scale[0] *= slim; scale[1] *= 0.96
        R = (mhV - mc) * scale + oc
        R[:, 1] += (o0[1] - ((m0 - mc) * scale + oc)[1])  # 발바닥 높이를 맞춘다
        tri = mhT[mm[mhT].all(1)]
        Tp = R[tri]; fn = np.cross(Tp[:, 1] - Tp[:, 0], Tp[:, 2] - Tp[:, 0]); fn /= np.linalg.norm(fn, axis=1, keepdims=True) + 1e-12
        pts, nrs = [], []
        for a, b in [(1 / 3, 1 / 3), (0.6, 0.2), (0.2, 0.6), (0.2, 0.2), (0, 0), (1, 0), (0, 1), (0.5, 0.5), (0.5, 0), (0, 0.5)]:
            pts.append(Tp[:, 0] * (1 - a - b) + Tp[:, 1] * a + Tp[:, 2] * b); nrs.append(fn)
        P = np.concatenate(pts); Nn = np.concatenate(nrs); tree = cKDTree(P)
        for i in body:
            p = out[i]; V, N = p[3].copy(), p[4]; g = groups[i]
            sel = np.char.startswith(g.astype(str), "leg") & (V[:, 0] * s > 0) & (V[:, 1] < ankle_y + 0.04)
            if not sel.any(): continue
            w = (1 - ramp(V[:, 1], ankle_y - 0.015, ankle_y + 0.03)) * sel
            # 발목 위 살짝 가늘게 이어지도록, 발은 참고 겉면 위 가장 가까운 점으로
            d, ii = tree.query(V[sel], k=8)
            q = P[ii].mean(1); qn = Nn[ii].mean(1); qn /= np.linalg.norm(qn, axis=1, keepdims=True) + 1e-12
            delta = np.clip(((q - V[sel]) * qn).sum(1), -0.025, 0.02)
            V[sel] = V[sel] + N[sel] * (delta * w[sel])[:, None]
            moved += int((w > 0.05).sum())
            out[i] = (p[0], p[1], p[2], V, N, p[5], p[6])
    report("발 모양: 참고 발을 따라 옮긴 정점 %d" % moved)
    return out


def _ring(pos_list, open_edges):
    """열린 모서리들을 이어 고리(점 위치 차례)로."""
    nxt = {}
    for a, b in open_edges: nxt.setdefault(a, []).append(b); nxt.setdefault(b, []).append(a)
    start = open_edges[0][0]; loop = [start]; prev = None; cur = start
    for _ in range(2000):
        cand = [c for c in nxt[cur] if c != prev]
        if not cand: break
        nx_ = cand[0]
        if nx_ == start: break
        loop.append(nx_); prev, cur = cur, nx_
    return loop


def _zip_rings(A, B, angA, angB):
    """두 고리(각 순서로 정렬된 번호)를 각을 따라 잇는 삼각형들 (A 다음 B 순서로 감김)."""
    oa, ob = np.argsort(angA), np.argsort(angB)
    A = [A[k] for k in oa]; B = [B[k] for k in ob]; ta = np.sort(angA); tb = np.sort(angB)
    tris = []; i = j = 0; na, nb = len(A), len(B)
    while i < na or j < nb:
        a0, a1 = A[i % na], A[(i + 1) % na]; b0, b1 = B[j % nb], B[(j + 1) % nb]
        ta1 = ta[(i + 1) % na] + (2 * np.pi if i + 1 >= na else 0)
        tb1 = tb[(j + 1) % nb] + (2 * np.pi if j + 1 >= nb else 0)
        if j >= nb or (i < na and ta1 <= tb1):
            tris.append([a0, a1, b0]); i += 1
        else:
            tris.append([a0, b1, b0]); j += 1
    return tris


def _zip_loops(A, B, PA, PB, c):
    """두 고리를 고리 순서 그대로, 같은 방향으로 돌려 맞추고 둘레 길이 비율을 따라 잇는다 (각 정렬보다 꼬임이 없다)."""
    def orient(L, P):
        d = P - c; area = np.sum(d[:, 0] * np.roll(d[:, 2], -1) - np.roll(d[:, 0], -1) * d[:, 2])
        return (L, P) if area > 0 else (L[::-1], P[::-1])
    A, PA = orient(list(A), PA); B, PB = orient(list(B), PB)
    a0 = np.arctan2(PA[0, 2] - c[2], PA[0, 0] - c[0])
    k = int(np.argmin(np.abs(np.angle(np.exp(1j * (np.arctan2(PB[:, 2] - c[2], PB[:, 0] - c[0]) - a0))))))
    B = B[k:] + B[:k]; PB = np.roll(PB, -k, 0)
    def param(P):
        l = np.linalg.norm(np.roll(P, -1, 0) - P, axis=1); return np.concatenate([[0], np.cumsum(l)]) / l.sum()
    ta, tb = param(PA), param(PB); na, nb = len(A), len(B); i = j = 0; tris = []
    while i < na or j < nb:
        if j >= nb or (i < na and ta[i + 1] <= tb[j + 1]):
            tris.append([A[i], A[(i + 1) % na], B[j % nb]]); i += 1
        else:
            tris.append([A[i % na], B[(j + 1) % nb], B[j]]); j += 1
    return tris


def _loops(edges):
    """열린 모서리 → 고리들 (점 번호 목록)."""
    nxt = {}
    for a, b in edges: nxt.setdefault(a, []).append(b); nxt.setdefault(b, []).append(a)
    seen = set(); out = []
    for st in list(nxt):
        if st in seen: continue
        loop = [st]; seen.add(st); prev = None; cur = st
        for _ in range(5000):
            cand = [c for c in nxt[cur] if c != prev and (c not in seen or c == st)]
            if not cand: break
            nx_ = cand[0]
            if nx_ == st: break
            loop.append(nx_); seen.add(nx_); prev, cur = cur, nx_
        out.append(loop)
    return out


def _open_edges(F):
    e = np.sort(np.concatenate([F[:, [0, 1]], F[:, [1, 2]], F[:, [2, 0]]]), 1)
    u, c = np.unique(e, axis=0, return_counts=True)
    return u[c == 1]


def replace_feet(parts, groups, data, ankle_y, slim=0.86, report=print):
    """발 바꾸기: 우리 피부의 발목 위(다리가 둥근 곳)에서 잘라내고, 발가락이 하나하나 있는 메이크휴먼 발(발목 포함)을
    크기를 맞춰 붙인다. 자른 고리와 참고 발 윗고리는 각을 따라 지퍼처럼 잇는다. 발 색은 잘린 곳 피부 그림 좌표를 쓴다."""
    mhV, mhT, mhJ, _ = mh_female(data)
    used = np.isin(np.arange(len(mhV)), np.unique(mhT))
    out = [list(p) for p in parts]
    body = [i for i, p in enumerate(parts) if p[0].endswith("_SKIN") and "Body" in p[0]]
    allv0 = np.concatenate([out[i][3] for i in body]); g_all = np.concatenate([groups[i] for i in body]).astype(str)
    sole = allv0[:, 1].min()
    cut = ankle_y + 0.03
    feet_box = {}
    for s in (-1, 1):
        m = np.char.startswith(g_all, "leg") & (allv0[:, 1] < ankle_y) & (allv0[:, 0] * s > 0)
        feet_box[s] = (allv0[m].min(0), allv0[m].max(0))
    for i in body:  # 자르기
        V, F = out[i][3], out[i][6]
        out[i][6] = F[~(V[F][:, :, 1] < cut + 1e-6).all(1)]
    allv = np.concatenate([out[i][3] for i in body])
    gid = np.unique(np.round(allv / 2e-4).astype(np.int64), axis=0, return_inverse=True)[1].reshape(-1)
    n = gid.max() + 1; pos = np.zeros((n, 3)); uvs = np.zeros((n, 2)); off = 0; FF = []
    for i in body:
        g = gid[off:off + len(out[i][3])]; off += len(out[i][3])
        pos[g] = out[i][3]; uvs[g] = out[i][5]; FF.append(g[out[i][6]])
    op = _open_edges(np.concatenate(FF))
    tgt_local = {}  # 전체 번호 → 붙일 부분(body[0])의 정점 번호 (고리를 복사하지 않고 원래 점에 잇는다)
    for li, g in enumerate(gid[:len(out[body[0]][3])]): tgt_local.setdefault(int(g), li)
    target = body[0]; added = 0
    for s in (-1, 1):
        mid = (pos[op[:, 0]] + pos[op[:, 1]]) / 2
        sel = op[(np.abs(mid[:, 1] - cut) < 0.02) & (mid[:, 0] * s > 0)]
        if len(sel) < 6: continue
        ring = max(_loops([tuple(e) for e in sel]), key=len)
        R = pos[ring]; rc = R.mean(0); report("  고리 %d점, 닫힘 %s" % (len(ring), ring[0] in set(sel[(sel == ring[-1]).any(1)].ravel())))
        # 참고 발: 같은 쪽, 발목 위 같은 높이까지
        side = used & (mhV[:, 0] * s > 0)
        ank_mh = mhJ["joint-l-ankle" if s > 0 else "joint-r-ankle"][1]
        sole_mh = mhV[side, 1].min()
        ys = (ankle_y - sole) / max(ank_mh - sole_mh, 1e-6)
        cut_mh = ank_mh + (cut - ankle_y) / ys
        # 윗가장자리가 톱니가 되지 않게: 한 점이라도 아래면 가져오고, 위로 나간 점은 자른 높이로 눌러 평평한 고리로
        ft = mhT[(side[mhT].all(1)) & (mhV[mhT][:, :, 1] < cut_mh).any(1)]
        fv = np.unique(ft); remap = -np.ones(len(mhV), int); remap[fv] = np.arange(len(fv))
        M = mhV[fv].copy(); FT = remap[ft]
        M[:, 1] = np.minimum(M[:, 1], cut_mh)
        P3 = M[FT]; ar = np.linalg.norm(np.cross(P3[:, 1] - P3[:, 0], P3[:, 2] - P3[:, 0]), axis=1)
        FT = FT[ar > 1e-12]
        foot = M[:, 1] < ank_mh
        o0, o1 = feet_box[s]; m0, m1 = M[foot].min(0), M[foot].max(0)
        sc = (o1 - o0) / np.maximum(m1 - m0, 1e-6); sc[0] *= slim; sc[1] = ys
        A = (M - (m0 + m1) / 2) * sc + (o0 + o1) / 2
        A[:, 1] = sole + (M[:, 1] - sole_mh) * ys
        loops = _loops([tuple(e) for e in _open_edges(FT)])
        top = max(loops, key=lambda L: A[L, 1].mean())
        T = A[top]; tc = T.mean(0); report("  참고 윗고리 %d점 (고리 %d개)" % (len(top), len(loops)))
        rr = np.median(np.linalg.norm((R - rc)[:, [0, 2]], axis=1)); tr = np.median(np.linalg.norm((T - tc)[:, [0, 2]], axis=1))
        # 발목 위쪽은 고리 크기·가운데를 자른 다리 고리에 맞춘다 (발목에서 0, 윗고리에서 1)
        h = np.clip((A[:, 1] - ankle_y) / max(cut - ankle_y, 1e-3), 0, 1)[:, None] ** 0.7
        Ax = A.copy()
        ax_s = (R - rc)[:, [0, 2]].std(0) / np.maximum((T - tc)[:, [0, 2]].std(0), 1e-6)  # 가로·앞뒤 따로
        Ax[:, [0, 2]] = (A[:, [0, 2]] - tc[[0, 2]]) * ax_s + rc[[0, 2]]
        A = A * (1 - h) + Ax * h
        A[top, 1] = cut - 0.012  # 잇는 띠가 서 있도록 조금 아래로
        V, N, UV, F = out[target][3], out[target][4], out[target][5], out[target][6]
        base = len(V); kf = len(A)
        # 발목 둘레 그림에는 지운 양말 자국이 남아 있을 수 있어, 정강이 앞 깨끗한 살 한 점의 색을 발 전체에 쓴다
        shin = np.argmin(np.linalg.norm(pos - (rc + [0, 0.12, rr]), axis=1))
        ruv = uvs[shin]
        own = [tgt_local.get(int(g)) for g in ring]
        if all(o is not None for o in own):
            ring_ids = own; extra = 0; V2 = np.vstack([V, A])
        else:
            ring_ids = list(range(base + kf, base + kf + len(R))); extra = len(R); V2 = np.vstack([V, A, R])
        N2 = np.vstack([N, np.zeros((kf + extra, 3)) + [0, 1, 0]])
        UV2 = np.vstack([UV, np.repeat(ruv[None], kf + extra, 0)])
        ang = lambda P, c: np.arctan2(P[:, 2] - c[2], P[:, 0] - c[0])
        zr = np.array(_zip_loops(ring_ids, [base + t for t in top], R, A[top], rc))
        foot_f = FT + base
        # 감는 방향: 참고 발은 덩어리째, 잇는 띠는 면마다 다리 축 바깥으로
        P3 = V2[foot_f]; fn = np.cross(P3[:, 1] - P3[:, 0], P3[:, 2] - P3[:, 0])
        cen = V2[base:base + kf].mean(0)
        if ((P3.mean(1) - cen) * fn).sum(1).mean() < 0: foot_f = foot_f[:, [0, 2, 1]]
        # 잇는 띠의 감김은 맞닿는 발 면과 반대 방향 모서리가 되도록 (띠가 거의 수평이라 바깥 방향 검사는 믿을 수 없다)
        fe = set()
        for f in foot_f: fe.update([(f[0], f[1]), (f[1], f[2]), (f[2], f[0])])
        agree = clash = 0
        for f in zr:
            for e in ((f[0], f[1]), (f[1], f[2]), (f[2], f[0])):
                if e in fe: clash += 1
                elif e[::-1] in fe: agree += 1
        if clash > agree: zr = zr[:, [0, 2, 1]]
        F2 = np.vstack([F, foot_f, zr])
        # 새 정점의 법선은 면에서 바로 구한다 (나중 법선 다시 구하기가 옛 법선과 너무 다르면 건너뛰므로)
        P3 = V2[F2]; fn = np.cross(P3[:, 1] - P3[:, 0], P3[:, 2] - P3[:, 0]); acc = np.zeros_like(V2)
        for k in range(3): np.add.at(acc, F2[:, k], fn)
        acc /= np.linalg.norm(acc, axis=1, keepdims=True) + 1e-12
        N2[base:] = acc[base:]
        report("  고리를 원래 점에 이음: %s" % (extra == 0))
        out[target][3], out[target][4], out[target][5], out[target][6] = V2, N2, UV2, F2
        groups[target] = np.concatenate([groups[target], np.array(["leg_l" if s < 0 else "leg_r"] * (kf + extra))])
        added += kf
    report("발 바꾸기: 메이크휴먼 발 정점 %d (자른 높이 %.3f)" % (added, cut))
    return [tuple(p) for p in out], groups
