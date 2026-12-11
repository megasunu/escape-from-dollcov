#!/usr/bin/env python3
"""머리카락 만들기: 해부 모형(피부 층)의 머리와 몸에 맞춰 머리 모양을 가닥 다발로 만든다.

  python3 ETC/Tools/hair_gen.py            (body_import.py 를 돌린 뒤)

입력: GAME/Assets/Art/Body/Resources/HumanBody.bytes (피부)
출력: GAME/Assets/Art/Body/Resources/HumanHair.bytes (부분마다 곡면, 정점마다 뿌리→끝 비율)

부분 이름은 꾸미기 부위 모양 이름과 같다.
  cap                두피를 덮는 바탕 머리
  front_*            앞머리 (일자, 옆으로 넘긴, 갈라진, 삐친)
  side_*             옆머리 (짧은, 귀 덮는, 가슴까지)
  <뒷머리 모양>       롱헤어, 포니테일, 트윈테일 … (묶는 끈은 <이름>__tie)
  front_soft, side_frame, short_twin / front_messy, side_messy, short
                     무료 배포 머리 견본(VRoid 여성·남성, CC0)을 우리 머리에 맞춰 옮긴 것 (hair_vroid.py)

가닥 하나는 가운데 선을 따라 납작한 렌즈 모양 단면을 이어 붙인 것이다. 가운데 선은
뿌리에서 두피를 따라 흐르다가 중력으로 떨어지고, 머리·몸에 부딪히면 밖으로 밀린다.
"""
import math, os, struct, sys
import numpy as np

ROOT = os.path.join(os.path.dirname(os.path.abspath(__file__)), "..", "..")
BODY = os.path.join(ROOT, "GAME", "Assets", "Art", "Body", "Resources", "HumanBody.bytes")
OUT = os.path.join(ROOT, "GAME", "Assets", "Art", "Body", "Resources", "HumanHair.bytes")
RNG = np.random.default_rng(7)


# ── 피부 읽기 ───────────────────────────────────────────────────────────────

def read_skin(path):
    b = open(path, "rb").read(); o = [4]
    def rd(f):
        r = struct.unpack_from(f, b, o[0]); o[0] += struct.calcsize(f); return r
    def rs():
        n = rd("<i")[0]; s = b[o[0]:o[0] + n].decode(); o[0] += n; return s
    for _ in range(rd("<i")[0]):
        rs(); vc, ic = rd("<ii"); o[0] += vc * 12 + ic * 2
    parts = []
    for _ in range(rd("<i")[0]):
        nm = rs(); rs(); bl, vc, ic = rd("<iii")
        V = np.frombuffer(b, "<f4", vc * 3, o[0]).reshape(-1, 3).astype(np.float64); o[0] += vc * 32
        F = np.frombuffer(b, "<u2", ic, o[0]).reshape(-1, 3).astype(np.int64); o[0] += ic * 2
        parts.append((nm, V, F))
    return parts


def az_el(d):
    """방향 → (앞에서 몸 오른쪽으로 돈 각, 올려본 각), 도."""
    return np.degrees(np.arctan2(d[..., 0], d[..., 2])), np.degrees(np.arcsin(np.clip(d[..., 1], -1, 1)))


def dir_of(az, el):
    a, e = np.radians(az), np.radians(el)
    return np.stack([np.sin(a) * np.cos(e), np.sin(e) * np.ones_like(a), np.cos(a) * np.cos(e)], -1)


class Head:
    """머리 가운데에서 본 방향별 머리 겉면까지 거리 (광선 쏘기로 만든 표)."""

    def __init__(self, parts):
        face = np.concatenate([V for n, V, F in parts if "Face_00_SKIN" in n])
        self.chin = face[:, 1].min()
        top = max(V[:, 1].max() for n, V, F in parts if n.endswith("_SKIN"))
        c = np.array([0.0, (self.chin + top) * 0.5, 0.0])
        tris = []
        for n, V, F in parts:
            if not n.endswith("_SKIN"): continue
            T = V[F]; m = (T[:, :, 1].min(1) > self.chin - 0.06)
            tris.append(T[m])
        self.tris = np.concatenate(tris)
        # 앞뒤 가운데: 얼굴 앞 끝과 뒤통수 끝의 가운데
        band = self.tris.reshape(-1, 3); band = band[np.abs(band[:, 1] - c[1]) < 0.02]
        c[2] = (band[:, 2].max() + band[:, 2].min()) * 0.5
        self.c = c
        self.top = top
        self.az = np.arange(-180, 181, 3.0); self.el = np.arange(-90, 91, 3.0)
        A, E = np.meshgrid(self.az, self.el, indexing="ij")
        D = dir_of(A, E).reshape(-1, 3)
        self.r = self._cast(D).reshape(A.shape)
        fz = face[:, 2].max()
        self.eye_y = face[np.argsort(-face[:, 2])[:60], 1].mean() + 0.025  # 코끝 무리보다 조금 위 ≈ 눈높이
        self.front_z = fz

    def _cast(self, D):
        T = self.tris; o = self.c
        v0, e1, e2 = T[:, 0], T[:, 1] - T[:, 0], T[:, 2] - T[:, 0]
        out = np.zeros(len(D))
        for i in range(0, len(D), 256):
            d = D[i:i + 256][:, None, :]
            p = np.cross(d, e2[None]); det = (e1[None] * p).sum(-1)
            ok = np.abs(det) > 1e-12; inv = np.where(ok, 1 / np.where(ok, det, 1), 0)
            s = (o - v0)[None]; u = (s * p).sum(-1) * inv
            q = np.cross(s, e1[None]); v = (d * q).sum(-1) * inv
            t = (e2[None] * q).sum(-1) * inv
            hit = ok & (u >= 0) & (v >= 0) & (u + v <= 1) & (t > 0) & (t < 0.25)
            out[i:i + 256] = np.where(hit, t, 0).max(1)
        return out

    def radius(self, d):
        """방향(들) → 머리 겉면 거리 (표를 두 방향으로 보간)."""
        az, el = az_el(d)
        fa = (az - self.az[0]) / 3.0; fe = (el - self.el[0]) / 3.0
        ia = np.clip(np.floor(fa).astype(int), 0, len(self.az) - 2); ie = np.clip(np.floor(fe).astype(int), 0, len(self.el) - 2)
        ta = np.clip(fa - ia, 0, 1); te = np.clip(fe - ie, 0, 1)
        r = self.r
        r0 = r[ia, ie] * (1 - ta) + r[ia + 1, ie] * ta
        r1 = r[ia, ie + 1] * (1 - ta) + r[ia + 1, ie + 1] * ta
        out = r0 * (1 - te) + r1 * te
        return np.where(out > 0.02, out, 0.09)

    def surf(self, az, el, off=0.0):
        d = dir_of(np.asarray(az, float), np.asarray(el, float))
        return self.c + d * (self.radius(d) + off)[..., None]


class Body:
    """몸(머리 아래)의 앞뒤 깊이 지도: 격자 (x, y) 마다 몸 앞면·뒷면 z."""

    def __init__(self, parts, neck_y):
        self.x0, self.x1, self.y0, self.y1, self.h = -0.32, 0.32, 0.55, neck_y, 0.004
        nx = int((self.x1 - self.x0) / self.h) + 1; ny = int((self.y1 - self.y0) / self.h) + 1
        zf = np.full((nx, ny), -9.0); zb = np.full((nx, ny), 9.0)
        for n, V, F in parts:
            if not n.endswith("_SKIN"): continue
            T = V[F]
            # 삼각형을 촘촘한 점으로 바꿔 격자에 찍는다
            for a, b in [(i / 6, j / 6) for i in range(7) for j in range(7 - i)]:
                P = T[:, 0] * (1 - a - b) + T[:, 1] * a + T[:, 2] * b
                ix = np.round((P[:, 0] - self.x0) / self.h).astype(int); iy = np.round((P[:, 1] - self.y0) / self.h).astype(int)
                ok = (ix >= 0) & (ix < nx) & (iy >= 0) & (iy < ny)
                np.maximum.at(zf, (ix[ok], iy[ok]), P[ok, 2]); np.minimum.at(zb, (ix[ok], iy[ok]), P[ok, 2])
        self.zf, self.zb, self.nx, self.ny = zf, zb, nx, ny

    def collide(self, p, pref, m):
        ix = int(round((p[0] - self.x0) / self.h)); iy = int(round((p[1] - self.y0) / self.h))
        if not (0 <= ix < self.nx and 0 <= iy < self.ny): return p
        f, b = self.zf[ix, iy], self.zb[ix, iy]
        if f < -1 or not (b - m < p[2] < f + m): return p
        q = p.copy()
        if pref == "front" or (pref == "near" and f - p[2] < p[2] - b): q[2] = f + m
        else: q[2] = b - m
        return q


# ── 가닥 ────────────────────────────────────────────────────────────────────

class Mesh:
    def __init__(self):
        self.v, self.t, self.f = [], [], []
        self.n = 0

    def add(self, V, T, F):
        self.v.append(V); self.t.append(T); self.f.append(F + self.n); self.n += len(V)

    def arrays(self):
        if not self.v: return np.zeros((0, 3)), np.zeros(0), np.zeros((0, 3), np.int64)
        return np.concatenate(self.v), np.concatenate(self.t), np.concatenate(self.f)


def lock(mesh, P, W, Th, up, seg=6, maxn=30):
    """가운데 선 P 를 따라 너비 W, 두께 Th 인 납작한 가닥. up 은 가닥 납작면이 향할 방향(머리 바깥)."""
    P = np.asarray(P, float); n = len(P)
    if n < 2: return
    if n > maxn:  # 점이 너무 많으면 고르게 줄인다 (파일 크기)
        idx = np.unique(np.round(np.linspace(0, n - 1, maxn)).astype(int))
        P, W, Th = P[idx], np.asarray(W)[idx], np.asarray(Th)[idx]
        if np.ndim(up) == 2: up = np.asarray(up)[idx]
        n = len(P)
    tg = np.gradient(P, axis=0); tg /= np.linalg.norm(tg, axis=1, keepdims=True) + 1e-12
    up = np.asarray(up, float)
    if up.ndim == 1: up = np.repeat(up[None], n, 0)
    side = np.cross(tg, up); side /= np.linalg.norm(side, axis=1, keepdims=True) + 1e-12
    nrm = np.cross(side, tg)
    ang = np.linspace(0, 2 * np.pi, seg, endpoint=False)
    ca, sa = np.cos(ang), np.sin(ang)
    V = (P[:, None, :] + side[:, None, :] * (W[:, None, None] * ca[None, :, None])
         + nrm[:, None, :] * (Th[:, None, None] * sa[None, :, None])).reshape(-1, 3)
    t = np.repeat(np.linspace(0, 1, n), seg)
    F = []
    for i in range(n - 1):
        for k in range(seg):
            a, b = i * seg + k, i * seg + (k + 1) % seg
            F += [[a, a + seg, b], [b, a + seg, b + seg]]
    # 뿌리 마개
    c0 = len(V); V = np.vstack([V, P[0]]); t = np.append(t, 0)
    F += [[c0, (k + 1) % seg, k] for k in range(seg)]
    mesh.add(V, t, np.array(F))


def taper(n, root=0.15, tip=0.35, tipw=0.0, blunt=False):
    """너비 비율: 뿌리에서 조금 커지고 끝에서 가늘어진다 (blunt 면 끝을 자른 듯이)."""
    s = np.linspace(0, 1, n)
    w = np.clip(s / root, 0.55, 1.0)
    if blunt: w = w * np.where(s > 0.96, 0.7, 1.0)
    else: w = w * np.clip((1 - s) / tip, tipw, 1.0) ** 0.8
    return w


def hairline(az):
    """머리카락이 나는 경계 (방향별 올려본 각): 이마 위, 귀 위, 목덜미."""
    a = np.abs((np.asarray(az) + 180) % 360 - 180)
    return np.interp(a, [0, 40, 75, 100, 130, 180], [30, 26, 16, 2, -18, -42])


class Hair:
    def __init__(self, head, body):
        self.H, self.B = head, body

    def push_head(self, p, m):
        q = p - self.H.c; r = np.linalg.norm(q)
        if r < 1e-6: return p
        d = q / r; rh = self.H.radius(d[None])[0] + m
        return self.H.c + d * rh if r < rh else p

    def grow(self, root, d0, length=None, y_end=None, step=0.006, stiff=0.86, m=0.006, pref="back",
             wave=0.0, wl=0.09, flip=0.0, curl=0.0, bend=None, maxn=220):
        """뿌리에서 중력으로 늘어지는 가운데 선. y_end 아래로 내려가거나 length 를 다 쓰면 멈춘다."""
        p = np.array(root, float); d = np.asarray(d0, float); d /= np.linalg.norm(d)
        pts = [p.copy()]; L = 0.0
        g = np.array([0, -1.0, 0])
        while len(pts) < maxn:
            if bend is not None: d = d + bend * 0.15
            d = d * stiff + g * (1 - stiff); d /= np.linalg.norm(d)
            q = p + d * step
            q = self.push_head(q, m)
            if q[1] < self.H.chin + 0.01: q = self.B.collide(q, pref, m)
            d = (q - p); dl = np.linalg.norm(d)
            if dl < 1e-6: break
            d /= dl; p = q; pts.append(p.copy()); L += dl
            if length is not None and L >= length: break
            if y_end is not None and p[1] <= y_end: break
        P = np.array(pts)
        if wave or flip or curl:
            n = len(P); s = np.linspace(0, 1, n)
            out = P - self.H.c; out[:, 1] = 0; out /= np.linalg.norm(out, axis=1, keepdims=True) + 1e-9
            if wave:  # 머리에서 떨어진 뒤 옆으로 물결
                tg = np.gradient(P, axis=0); sd = np.cross(tg, out); sd /= np.linalg.norm(sd, axis=1, keepdims=True) + 1e-9
                arc = np.concatenate([[0], np.cumsum(np.linalg.norm(np.diff(P, axis=0), axis=1))])
                amp = wave * np.clip((P[0, 1] - P[:, 1] - 0.06) / 0.1, 0, 1)
                P = P + sd * (amp * 0.35 * np.sin(arc / wl * 2 * np.pi))[:, None] + out * (amp * (1 + np.sin(arc / wl * 2 * np.pi + 1.2)))[:, None] 
            if flip:  # 끝이 바깥으로 뻗침
                P = P + out * (flip * np.clip((s - 0.75) / 0.25, 0, 1) ** 2)[:, None]
            if curl:  # 끝이 안으로 말림 (단발)
                P = P - out * (curl * np.clip((s - 0.7) / 0.3, 0, 1) ** 2)[:, None] + np.array([0, 1, 0]) * (curl * 0.6 * np.clip((s - 0.8) / 0.2, 0, 1) ** 2)[:, None]
        return P

    def outward(self, P):
        o = P - self.H.c; return o / (np.linalg.norm(o, axis=1, keepdims=True) + 1e-9)

    def strand(self, mesh, P, w, th, blunt=False, tipw=0.0, tip=0.35, up=None, maxn=30):
        n = len(P)
        tp = taper(n, tip=tip, tipw=tipw, blunt=blunt)
        lock(mesh, P, w * tp, th * np.clip(tp, 0.35, 1), self.outward(P) if up is None else up, maxn=maxn)

    def scalp_path(self, a0, e0, a1, e1, off, n=14):
        """두피를 따라 (a0,e0) → (a1,e1) 로 가는 선."""
        s = np.linspace(0, 1, n)
        d0, d1 = dir_of(a0, e0), dir_of(a1, e1)
        om = math.acos(np.clip(d0 @ d1, -1, 1))
        if om < 1e-4: D = np.repeat(d0[None], n, 0)
        else: D = (np.sin((1 - s) * om)[:, None] * d0 + np.sin(s * om)[:, None] * d1) / math.sin(om)
        return self.H.c + D * (self.H.radius(D) + off)[:, None]

    # ── 바탕 머리 (두피 덮개) ───────────────────────────────────────────────
    def cap(self, mesh, off=0.0045):
        A = np.arange(-180, 181, 4.0); V, T, idx = [], [], {}
        rows = []
        for i, a in enumerate(A):
            e0 = hairline(a); E = np.linspace(e0, 89.0, 22)
            P = self.H.surf(np.full_like(E, a), E, off)
            rows.append(P)
        R = np.array(rows); na, ne = R.shape[:2]
        Vv = R.reshape(-1, 3); Tt = np.repeat(np.linspace(0, 0, na), ne) * 0
        F = []
        for i in range(na - 1):
            for j in range(ne - 1):
                a, b, c, d = i * ne + j, (i + 1) * ne + j, i * ne + j + 1, (i + 1) * ne + j + 1
                F += [[a, c, b], [b, c, d]]
        F = np.array(F)
        # 바깥을 향하도록 감기
        fn = np.cross(Vv[F[:, 1]] - Vv[F[:, 0]], Vv[F[:, 2]] - Vv[F[:, 0]])
        if ((Vv[F].mean(1) - self.H.c) * fn).sum(1).mean() < 0: F = F[:, [0, 2, 1]]
        mesh.add(Vv, np.zeros(len(Vv)), F)

    # ── 앞머리 ─────────────────────────────────────────────────────────────
    def front(self, mesh, kind):
        H = self.H; brow = H.eye_y + 0.03
        if kind == "front_none": return
        n = 13
        for i in range(n):
            u = (i / (n - 1)) * 2 - 1                         # -1(몸 왼쪽) .. 1(오른쪽)
            a = u * 52
            if kind == "front_parted" and abs(u) < 0.08: continue
            root = H.surf(a * 0.5, 58, 0.006)
            tgt_y = brow + (0.0 if kind != "front_swept" else 0.012 * u) + (abs(u) ** 2) * (0.02 if kind != "front_straight" else 0.0)
            if kind == "front_spiky": tgt_y += RNG.uniform(-0.012, 0.012)
            # 이마를 따라 내려오게: 두피 경로(뿌리→이마선) + 앞으로 떨어짐
            sweep = {"front_swept": 22.0, "front_parted": 30.0 * np.sign(u)}.get(kind, 0.0)
            P1 = self.scalp_path(a * 0.5, 58, a + sweep * (1 - abs(u)) * 0.6, 32, 0.007, 10)
            d0 = P1[-1] - P1[-2]
            P2 = self.grow(P1[-1], d0, y_end=tgt_y, step=0.004, stiff=0.9, m=0.007, pref="front")
            P = np.vstack([P1, P2[1:]])
            w = 0.017 if kind != "front_spiky" else 0.015
            self.strand(mesh, P, w, 0.004, blunt=(kind == "front_straight"), tip=0.25 if kind == "front_spiky" else 0.4)

    # ── 옆머리 ─────────────────────────────────────────────────────────────
    def side(self, mesh, kind, hime=False):
        H = self.H
        if kind == "side_none" and not hime: return
        y_end = {"side_short": H.eye_y - 0.045, "side_ear": H.chin + 0.03, "side_long": 1.16}.get(kind, H.chin)
        if hime: y_end = H.chin - 0.005
        for sgn in (-1, 1):
            cnt = 6 if not hime else 8
            for k in range(cnt):
                a = sgn * (60 + k * (30 / cnt)); e = 34 - k * 2
                root = H.surf(a, e, 0.007)
                d0 = np.array([sgn * 0.15, -1.0, 0.25])
                ye = y_end - (k % 3) * 0.006 * (0 if hime else 1)
                P = self.grow(root, d0, y_end=ye, step=0.005, stiff=0.93, m=0.012 + (k % 3) * 0.003, pref="front")
                self.strand(mesh, P, 0.021 if not hime else 0.024, 0.0045, blunt=hime, tip=0.3)

    # ── 뒷머리 ─────────────────────────────────────────────────────────────
    def back_fall(self, mesh, y_end, az_range=(95, 265), els=(48, 22, 2), w=0.03, th=0.006, **kw):
        H = self.H
        blunt = kw.pop("blunt", False); vary = kw.pop("vary", 0.03); mx = kw.pop("maxn_lock", 30)
        flip0 = kw.pop("flip", 0.0); tipk = kw.pop("tipk", None)
        for li, e in enumerate(els):
            step_a = 11 if li == 0 else 13
            for a in np.arange(az_range[0], az_range[1] + 0.1, step_a):
                root = H.surf(a, e, 0.006 + li * 0.003)
                out = (root - H.c); out[1] = 0; out /= np.linalg.norm(out)
                d0 = out * 0.5 + np.array([0, -1.0, 0]) + np.array([0, 0, -0.6]) * max(0.0, 1 - abs(abs(a) - 90) / 35) * (abs(a) < 125)
                ye = y_end + (0 if blunt else RNG.uniform(-vary, vary * 0.5))
                back = max(0.0, -math.cos(math.radians(a)))  # 등 가운데일수록 1
                P = self.grow(root, d0, y_end=ye, m=0.008 + li * 0.006, flip=flip0 * back ** 2, **kw)
                self.strand(mesh, P, w, th, blunt=blunt, tip=0.12 if blunt else (tipk or 0.3), maxn=mx)

    def gathered(self, mesh, T_az, T_el, roots=None, off=0.006):
        """두피 여러 곳의 머리를 묶는 자리(T)로 빗어 올린 가닥."""
        H = self.H
        if roots is None:
            roots = [(a, e) for e in (8, 28, 50, 70) for a in np.arange(-180, 180, 18 if e < 60 else 30)]
        for a, e in roots:
            aa = abs(((a + 180) % 360) - 180)
            if aa < 50 and e > 25: continue           # 앞머리 자리
            if e < hairline(a) + 4: continue          # 얼굴·귀 쪽 (머리카락이 나지 않는 곳)
            P = self.scalp_path(a, e, T_az, T_el, off + 0.001 * (e / 30), 16)
            self.strand(mesh, P, 0.026, 0.003, tipw=0.4, tip=0.2)

    def tail(self, mesh, T, d0, length, n=12, spread=0.025, width=0.024, pref="back", wave=0.0, stiff=0.9):
        """묶은 자리 T 에서 늘어지는 꼬리 다발."""
        d0 = np.asarray(d0, float); d0 /= np.linalg.norm(d0)
        a1 = np.cross(d0, [0, 1, 0]); a1 = a1 / (np.linalg.norm(a1) + 1e-9) if np.linalg.norm(a1) > 1e-3 else np.array([1.0, 0, 0])
        a2 = np.cross(d0, a1)
        # 가운데 줄기를 먼저 기르고, 가닥들은 줄기 둘레에 부풀었다 모이는 모양으로 둔다 (꼬리 부피)
        C = self.grow(T, d0, length=length, step=0.006, stiff=stiff, m=0.012 + spread * 0.6, pref=pref, wave=wave)
        m = len(C); s = np.linspace(0, 1, m)
        tg = np.gradient(C, axis=0); tg /= np.linalg.norm(tg, axis=1, keepdims=True) + 1e-9
        b1 = np.cross(tg, [0, 1, 0.001]); b1 /= np.linalg.norm(b1, axis=1, keepdims=True) + 1e-9
        b2 = np.cross(tg, b1)
        rad = 0.006 + spread * np.sin(np.clip(s * 1.15, 0, 1) * np.pi) ** 0.7 + spread * 0.3 * (1 - s)
        for ring, (cnt, f) in enumerate(((n, 1.0), (max(4, n // 2), 0.45))):
            for k in range(cnt):
                ang = 2 * np.pi * (k + 0.5 * ring) / cnt + RNG.uniform(-0.2, 0.2)
                off = (b1 * np.cos(ang) + b2 * np.sin(ang)) * (rad * f * RNG.uniform(0.8, 1.1))[:, None]
                cut = int(m * RNG.uniform(0.82, 1.0))
                P = C[:cut] + off[:cut]
                up = b1[:cut] * np.cos(ang) + b2[:cut] * np.sin(ang)
                n_ = len(P); tp = taper(n_, root=0.08, tip=0.5)
                lock(mesh, P, width * tp, 0.006 * np.clip(tp, 0.35, 1), up)

    def tie(self, mesh, T, axis, r=0.014):
        axis = np.asarray(axis, float); axis /= np.linalg.norm(axis)
        a1 = np.cross(axis, [0, 1, 0]); a1 = a1 / np.linalg.norm(a1) if np.linalg.norm(a1) > 1e-3 else np.array([1.0, 0, 0])
        a2 = np.cross(axis, a1)
        ang = np.linspace(0, 2 * np.pi, 25)
        P = T + (a1[None] * np.cos(ang)[:, None] + a2[None] * np.sin(ang)[:, None]) * r
        lock(mesh, P, np.full(len(P), 0.007), np.full(len(P), 0.0065), np.repeat(axis[None], len(P), 0))

    def braid(self, mesh, T, d0, length, pref="back"):
        C = self.grow(T, d0, length=length, step=0.006, stiff=0.92, m=0.016, pref=pref)
        n = len(C); tg = np.gradient(C, axis=0); tg /= np.linalg.norm(tg, axis=1, keepdims=True)
        out = self.outward(C); sd = np.cross(tg, out); sd /= np.linalg.norm(sd, axis=1, keepdims=True); nn = np.cross(sd, tg)
        arc = np.concatenate([[0], np.cumsum(np.linalg.norm(np.diff(C, axis=0), axis=1))])
        amp = 0.011 * np.clip(1 - arc / arc[-1] * 0.45, 0, 1)
        for k in range(3):
            ph = arc / 0.045 * 2 * np.pi + k * 2 * np.pi / 3
            P = C + sd * (amp * np.sin(ph))[:, None] + nn * (amp * 0.55 * np.sin(2 * ph))[:, None]
            w = np.full(n, 0.011) * np.clip(1 - arc / arc[-1] * 0.4, 0.5, 1)
            lock(mesh, P, w, w * 0.8, nn)
        return C[-1], tg[-1]

    def bun(self, mesh, B, r=0.04, axis=(0, 0, -1)):
        axis = np.asarray(axis, float); axis /= np.linalg.norm(axis)
        a1 = np.cross(axis, [0, 1, 0]); a1 = a1 / np.linalg.norm(a1) if np.linalg.norm(a1) > 1e-3 else np.array([1.0, 0, 0])
        a2 = np.cross(axis, a1)
        for k in range(7):
            tilt = (k - 3) * 0.42
            ang = np.linspace(0, 2 * np.pi * 1.1, 40)
            ring = (a1[None] * np.cos(ang)[:, None] + a2[None] * np.sin(ang)[:, None]) * np.cos(tilt) + axis[None] * np.sin(tilt)
            P = B + ring * r
            w = np.full(len(P), r * 0.5) * np.clip(np.sin(ang / ang[-1] * np.pi) * 1.4, 0.3, 1)
            lock(mesh, P, w, np.full(len(P), r * 0.16), ring)


def build_styles(H, Bd):
    hr = Hair(H, Bd)
    out = {}
    def mk(name, fn):
        m = Mesh(); tie = Mesh(); fn(m, tie); out[name] = (0, *m.arrays())
        if tie.n: out[name + "__tie"] = (1, *tie.arrays())

    m = Mesh(); hr.cap(m); out["cap"] = (0, *m.arrays())
    for k in ("front_straight", "front_swept", "front_parted", "front_spiky"):
        m = Mesh(); hr.front(m, k); out[k] = (0, *m.arrays())
    for k in ("side_short", "side_ear", "side_long"):
        m = Mesh(); hr.side(m, k); out[k] = (0, *m.arrays())

    waist, mid, chest = 1.0, 1.12, 1.2
    back_T = lambda az, el: H.surf(az, el, 0.01)

    def long(m, t): hr.back_fall(m, waist, flip=0.03)
    def long_straight(m, t): hr.back_fall(m, waist - 0.02, blunt=True, stiff=0.9, w=0.028)
    def long_wave(m, t): hr.back_fall(m, waist, wave=0.012, wl=0.15, w=0.034, maxn_lock=60, tipk=0.2)
    def hime(m, t):
        hr.back_fall(m, waist - 0.02, az_range=(112, 248), blunt=True, stiff=0.9, w=0.03); hr.side(m, "side_ear", hime=True)
    def bob(m, t): hr.back_fall(m, H.chin + 0.005, az_range=(80, 280), curl=0.018, w=0.03, vary=0.008)
    def pony(m, t):
        T = back_T(180, 32); hr.gathered(m, 180, 32); hr.tail(m, T, (0, 0.35, -1), 0.42, n=14, spread=0.028, pref="back"); hr.tie(t, T, (0, 0.35, -1))
    def side_pony(m, t):
        T = back_T(112, 24); hr.gathered(m, 112, 24); d = (0.8, 0.1, -0.35)
        hr.tail(m, T, d, 0.38, n=13, spread=0.026, pref="near"); hr.tie(t, T, d)
    def twin(m, t):
        for s in (-1, 1):
            T = back_T(s * 120, 38); hr.gathered(m, s * 120, 38, roots=[(a, e) for e in (10, 30, 52, 70) for a in (np.arange(0, 180, 20) * s)])
            d = (s * 0.9, 0.35, -0.4); hr.tail(m, T, d, 0.55, n=12, spread=0.026, pref="back"); hr.tie(t, T, d)
    def pigtails(m, t):
        for s in (-1, 1):
            T = back_T(s * 128, -8); hr.gathered(m, s * 128, -8, roots=[(a, e) for e in (8, 30, 52, 70) for a in (np.arange(0, 180, 20) * s)])
            d = (s * 0.55, -0.5, 0.55); hr.tail(m, T, d, 0.3, n=11, spread=0.02, pref="front", width=0.02); hr.tie(t, T, d)
    def braid(m, t):
        T = back_T(180, -22); hr.gathered(m, 180, -22)
        end, tg = hr.braid(m, T, (0, -1, -0.3), 0.42); hr.tie(t, end, tg, r=0.012)
        hr.tail(m, end, tg, 0.05, n=6, spread=0.008, width=0.01)
    def buns(m, t):
        T = back_T(180, 62); hr.gathered(m, 180, 62)
        out_d = (T - H.c) / np.linalg.norm(T - H.c); hr.bun(m, T + out_d * 0.03, 0.042, out_d); hr.tie(t, T + out_d * 0.004, out_d, r=0.02)
    def odango(m, t):
        for s in (-1, 1):
            T = back_T(s * 62, 52); hr.gathered(m, s * 62, 52, roots=[(a, e) for e in (10, 30, 52, 72) for a in (np.arange(0, 180, 20) * s)])
            od = (T - H.c) / np.linalg.norm(T - H.c); hr.bun(m, T + od * 0.026, 0.034, od); hr.tie(t, T + od * 0.002, od, r=0.016)
    def half_up(m, t):
        T = back_T(180, 26)
        hr.gathered(m, 180, 26, roots=[(a, e) for e in (34, 52, 70) for a in np.arange(-180, 180, 20)])
        hr.tail(m, T, (0, 0.2, -1), 0.14, n=8, width=0.02); hr.tie(t, T, (0, 0.2, -1), r=0.012)
        hr.back_fall(m, waist + 0.04, els=(16, 0), flip=0.02)
    def side_braid(m, t):
        T = back_T(118, -12); hr.gathered(m, 118, -12)
        end, tg = hr.braid(m, T, (0.4, -1, 0.5), 0.3, pref="front"); hr.tie(t, end, tg, r=0.011)
        hr.tail(m, end, tg, 0.045, n=6, spread=0.008, width=0.01, pref="front")

    styles = {"long": long, "long_straight": long_straight, "long_wave": long_wave, "hime": hime, "bob": bob,
              "pony": pony, "side_pony": side_pony, "twin": twin, "pigtails": pigtails, "braid": braid, "side_braid": side_braid,
              "buns": buns, "odango": odango, "half_up": half_up}
    for k, fn in styles.items():
        mk(k, fn)

    # 무료 배포 머리 견본(VRoid, CC0)을 우리 머리에 맞춰 옮긴 모양 (hair_vroid.py)
    import hair_vroid
    names = {"female": {"front": "front_soft", "side": "side_frame", "back": "short_twin"},
             "male": {"front": "front_messy", "side": "side_messy", "back": "short"}}
    for src, nm in names.items():
        for k, (V, T, F) in hair_vroid.fit_style(src, H, Bd).items():
            out[nm[k]] = (0, V, T, F)
    return out


def main():
    parts = read_skin(BODY)
    H = Head(parts)
    Bd = Body(parts, H.chin + 0.01)
    print("머리 가운데 (%.3f, %.3f, %.3f), 턱 %.3f, 눈 %.3f, 정수리 %.3f" % (*H.c, H.chin, H.eye_y, H.top))
    out = build_styles(H, Bd)
    tri = 0
    with open(OUT, "wb") as f:
        f.write(b"DCHR"); f.write(struct.pack("<i", len(out)))
        for name, (kind, V, T, F) in out.items():
            nb = name.encode(); f.write(struct.pack("<i", len(nb))); f.write(nb)
            f.write(struct.pack("<iii", kind, len(V), F.size))
            f.write(V.astype("<f4").tobytes()); f.write(T.astype("<f4").tobytes())
            f.write(F.astype("<u4").reshape(-1).tobytes())
            tri += len(F)
            print("  %-16s 삼각형 %6d" % (name, len(F)))
    print("부분 %d개, 삼각형 %d개, 파일 %.1fMB" % (len(out), tri, os.path.getsize(OUT) / 1e6))
    return 0


if __name__ == "__main__":
    sys.exit(main())
