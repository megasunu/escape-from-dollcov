#!/usr/bin/env python3
"""무료 배포 머리카락 모형(VRoid 머리 견본, CC0)을 해부 모형 머리에 맞춰 옮긴다.

뽑기 (원자료가 있을 때 한 번):
  python3 ETC/Tools/hair_vroid.py <HairSample_Female.vrm> <HairSample_Male.vrm>
  → ETC/Tools/data/vroid_hair_female.npz, vroid_hair_male.npz
    (머리카락 가닥과 견본 머리 겉면만. 둘 다 CC0 이라 저장소에 넣어 둔다)

맞추기: hair_gen.py 가 이 파일의 fit_style() 로 가닥을 우리 머리에 맞춰 옮기고 부분으로 나눈다.
  - 견본 머리 가운데에서 본 방향마다, 견본 두피에서 떨어진 거리를 우리 두피에서 같은 거리로 옮긴다
    (머리 크기 비율만큼 늘려서). 턱 아래로 내려간 가닥은 같은 비율의 닮은꼴 옮기기로 이어 간다.
  - 우리 두피 안으로 들어간 정점은 두피 겉 1mm 로 밀어낸다.
  - 가닥마다 뿌리(두피에 가장 가까운 끝)→끝 비율을 그림 좌표(V)로 매긴다 (머리 끝 색).
"""
import os, sys
import numpy as np

HERE = os.path.dirname(os.path.abspath(__file__))
DATA = os.path.join(HERE, "data")
G = np.array([1.0, 1.0, -1.0])  # VRM(glTF, 앞 = -z) → 게임 (앞 = +z), body_import.py 와 같다


def extract(vrm_path, out_path):
    sys.path.insert(0, HERE)
    from vrm_read import VRM
    v = VRM(vrm_path)
    meta = v.j["extensions"]["VRM"]["meta"]
    assert meta.get("licenseName") == "CC0", "사용 조건이 CC0 이 아닌 모형: %s" % meta.get("licenseName")
    head_tris, strands, mats = [], [], []
    for nd in v.j["nodes"]:
        if "mesh" not in nd: continue
        me = v.j["meshes"][nd["mesh"]]
        P = v.acc(me["primitives"][0]["attributes"]["POSITION"]).astype(np.float64) * G
        UV = v.acc(me["primitives"][0]["attributes"]["TEXCOORD_0"]).astype(np.float64)
        for pr in me["primitives"]:
            name = v.j["materials"][pr["material"]]["name"]
            F = v.acc(pr["indices"]).reshape(-1, 3).astype(np.int64)[:, [0, 2, 1]]  # z 뒤집기로 감김도 뒤집힘
            if name.endswith("_SKIN"):
                T = P[F]
                head_tris.append(T[T[:, :, 1].min(1) > 1.25])
            elif "_HAIR" in name:
                used = np.unique(F); remap = -np.ones(len(P), np.int64); remap[used] = np.arange(len(used))
                strands.append((P[used], UV[used, 1], remap[F])); mats.append(int(name.endswith("_02")))
    face = None
    for nd in v.j["nodes"]:
        if "mesh" not in nd: continue
        me = v.j["meshes"][nd["mesh"]]
        P = v.acc(me["primitives"][0]["attributes"]["POSITION"]).astype(np.float64) * G
        for pr in me["primitives"]:
            if v.j["materials"][pr["material"]]["name"].endswith("Face_00_SKIN"):
                F = v.acc(pr["indices"]).reshape(-1, 3)
                face = P[np.unique(F)] if face is None else np.vstack([face, P[np.unique(F)]])
    nv = np.array([len(s[0]) for s in strands]); nf = np.array([len(s[2]) for s in strands])
    np.savez_compressed(out_path, head=np.concatenate(head_tris).astype(np.float32), face=face.astype(np.float32),
                        V=np.concatenate([s[0] for s in strands]).astype(np.float32),
                        TV=np.concatenate([s[1] for s in strands]).astype(np.float32),
                        F=np.concatenate([s[2] for s in strands]).astype(np.int32), nv=nv, nf=nf, mat=np.array(mats),
                        title=meta.get("title", ""), author=meta.get("author", ""), license=meta.get("licenseName", ""))
    print("%s: 가닥 %d개, 정점 %d, 삼각형 %d → %s" % (os.path.basename(vrm_path), len(strands), nv.sum(), nf.sum(), out_path))


def load(name):
    d = np.load(os.path.join(DATA, "vroid_hair_%s.npz" % name))
    out = []; ov = of = 0
    for k, (a, b) in enumerate(zip(d["nv"], d["nf"])):
        out.append({"V": d["V"][ov:ov + a].astype(np.float64), "TV": d["TV"][ov:ov + a].astype(np.float64),
                    "F": d["F"][of:of + b].astype(np.int64), "mat": int(d["mat"][k])})
        ov += a; of += b
    return d["head"].astype(np.float64), d["face"].astype(np.float64), out


class SrcHead:
    """견본 머리: hair_gen.Head 와 같은 방향별 거리 표 (견본 머리 겉면 삼각형으로)."""

    def __init__(self, tris, face, Head):
        h = Head.__new__(Head)
        h.chin = face[:, 1].min()
        h.top = tris[:, :, 1].max()
        c = np.array([0.0, (h.chin + h.top) * 0.5, 0.0])
        h.tris = tris[tris[:, :, 1].min(1) > h.chin - 0.06]
        band = h.tris.reshape(-1, 3); band = band[np.abs(band[:, 1] - c[1]) < 0.02]
        c[2] = (band[:, 2].max() + band[:, 2].min()) * 0.5
        h.c = c
        h.az = np.arange(-180, 181, 3.0); h.el = np.arange(-90, 91, 3.0)
        from hair_gen import dir_of
        A, E = np.meshgrid(h.az, h.el, indexing="ij")
        h.r = h._cast(dir_of(A, E).reshape(-1, 3)).reshape(A.shape)
        self.h = h


def mean_radius(H):
    """머리 크기: 위쪽 반구(올려본 각 0 이상)의 평균 거리."""
    return H.r[:, H.el >= 0][H.r[:, H.el >= 0] > 0.02].mean()


def warp_points(P, Hs, Ho, s):
    """견본 머리 Hs 기준 점들을 우리 머리 Ho 로. s = 크기 비율."""
    from hair_gen import az_el
    q = P - Hs.c; r = np.linalg.norm(q, axis=1); d = q / (r[:, None] + 1e-12)
    rs = Hs.radius(d); ro = Ho.radius(d)
    rad = Ho.c + d * (ro + (r - rs) * s)[:, None]
    sim = Ho.c + q * s
    _, el = az_el(d)
    w = np.clip((el + 55) / 30, 0, 1)  # 올려본 각 -25° 위는 두피 따라, -55° 아래는 닮은꼴
    out = sim + (rad - sim) * w[:, None]
    return out


def push_out(P, Ho, m=0.001):
    from hair_gen import az_el
    q = P - Ho.c; r = np.linalg.norm(q, axis=1); d = q / (r[:, None] + 1e-12)
    ro = Ho.radius(d) + m
    _, el = az_el(d)
    inside = (r < ro) & (el > -40)
    P = P.copy(); P[inside] = Ho.c + d[inside] * ro[inside, None]
    return P, int(inside.sum())


def classify(st, Hs):
    """가닥 → 'front' | 'side' | 'back' | None(뺌) (견본 좌표). 가닥의 가장 낮은 끝이 어디에 있는지로 가른다.
    앞머리: 이마 앞(앞쪽 7cm 넘게)에서 끝나고 가운데에서 6cm 안. 옆머리: 머리 가운데보다 아래로 내려와 얼굴 옆(6~11cm)에서 끝남.
    나머지(두피를 덮는 층, 묶은 꼬리, 귀 위 볼륨)는 뒷머리. 머리 위로 솟아 늘어지지 않는 옆쪽 덩어리(동물 귀 모양)는 뺀다."""
    V = st["V"]; low = V[np.argmin(V[:, 1])] - Hs.c
    if V[:, 1].max() > Hs.top + 0.025 and low[1] > 0 and abs(low[0]) > 0.05: return None
    if low[2] > 0.07 and abs(low[0]) < 0.06: return "front"
    if low[1] < -0.015 and low[2] > -0.03 and 0.055 <= abs(low[0]) < 0.11: return "side"
    return "back"


def tip_ratio(st, Hs):
    """가닥 정점마다 뿌리(0)→끝(1): 그림 좌표 V 를 가닥 안에서 0~1 로, 뿌리 쪽이 0 이 되게."""
    from hair_gen import az_el
    V, tv = st["V"], st["TV"]
    t = (tv - tv.min()) / max(tv.max() - tv.min(), 1e-9)
    q = V - Hs.c; r = np.linalg.norm(q, axis=1); gap = r - Hs.radius(q / r[:, None])
    near = gap < np.quantile(gap, 0.15)
    if t[near].mean() > 0.5: t = 1 - t
    return t


def fit_style(name, Ho, body=None, drop_mat=(1,), report=print):
    """견본 하나를 우리 머리 Ho 에 맞춰 {'front': (V,T,F), 'side': …, 'back': …} 로."""
    from hair_gen import Head
    tris, face, strands = load(name)
    Hs = SrcHead(tris, face, Head).h
    s = mean_radius(Ho) / mean_radius(Hs)
    groups = {"front": [], "side": [], "back": []}
    pushed = 0
    for st in strands:
        k = classify(st, Hs)
        if k is None or st["mat"] in drop_mat: continue
        t = tip_ratio(st, Hs)
        P = warp_points(st["V"], Hs, Ho, s)
        P, n = push_out(P, Ho); pushed += n
        if body is not None:
            low = P[:, 1] < Ho.chin + 0.01
            for i in np.nonzero(low)[0]: P[i] = body.collide(P[i], "near", 0.004)
        groups[k].append((P, t, st["F"]))
    out = {}
    for k, L in groups.items():
        if not L: continue
        V, T, F, o = [], [], [], 0
        for P, t, f in L: V.append(P); T.append(t); F.append(f + o); o += len(P)
        out[k] = (np.concatenate(V), np.concatenate(T), np.concatenate(F))
    report("  견본 %s: 크기 비율 %.3f, 두피 밖으로 민 정점 %d, %s" % (
        name, s, pushed, ", ".join("%s 가닥 %d·삼각형 %d" % (k, len(groups[k]), len(out[k][2])) for k in out)))
    return out


if __name__ == "__main__":
    if len(sys.argv) < 3:
        print(__doc__); sys.exit(1)
    os.makedirs(DATA, exist_ok=True)
    extract(sys.argv[1], os.path.join(DATA, "vroid_hair_female.npz"))
    extract(sys.argv[2], os.path.join(DATA, "vroid_hair_male.npz"))
