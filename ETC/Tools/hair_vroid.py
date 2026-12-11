#!/usr/bin/env python3
"""무료 배포 머리카락 모형(VRoid 견본, CC0)을 해부 모형 머리에 맞춰 옮긴다.

원자료: OpenGameArt "VRoid Studio CC0 models" (VRoid 가 CC0 으로 공개한 견본 모음).
뽑기 (원자료가 있을 때 한 번):
  python3 ETC/Tools/hair_vroid.py <VRM 들이 있는 폴더>      (fetch_body_data.sh 가 받아 둔 ref/x 폴더)
  → ETC/Tools/data/vroid_hair_<이름>.npz : 머리카락 가닥(줄인 것)과 견본 머리 겉면. CC0 이라 저장소에 넣어 둔다.

맞추기: hair_gen.py 가 fit_all() 로 가닥을 우리 머리에 맞춰 옮기고 꾸미기 부위 모양 이름으로 나눈다.
  - 견본 머리 가운데에서 본 방향마다, 견본 두피에서 떨어진 거리를 우리 두피에서 같은 거리로 옮긴다
    (머리 크기 비율만큼 늘려서). 턱 아래로 내려간 가닥은 같은 비율의 닮은꼴 옮기기로 이어 간다.
  - 우리 두피 안으로 들어간 정점은 두피 겉 1mm 로, 어깨 아래는 몸 깊이 지도로 밀어낸다.
  - 가닥마다 뿌리(두피에 가장 가까운 끝)→끝 비율을 그림 좌표(V)로 매긴다 (머리 끝 색).
  - 장식(핀·리본·뿔)은 재질 이름으로 가려 빼거나 묶는 끈(__tie)으로 쓴다.
"""
import os, sys
import numpy as np

HERE = os.path.dirname(os.path.abspath(__file__))
DATA = os.path.join(HERE, "data")
G = np.array([1.0, 1.0, -1.0])  # VRM(glTF, 앞 = -z) → 게임 (앞 = +z), body_import.py 와 같다
TARGET_TRI = 9000  # 견본 하나(앞·옆·뒷머리 합)의 삼각형 수 목표 (가닥마다 같은 비율로 줄인다)

# 견본 → VRM 파일 이름, 재질 역할(기본은 머리카락), 옆머리로 볼 가로 범위, 꾸미기 모양 이름 (없으면 뺀다)
SOURCES = {
    "female": {"vrm": "HairSample_Female.vrm", "roles": {"HAIR_02": "drop"},
               "names": {"front": "front_soft", "side": "side_frame", "back": "short_twin"}},
    "male": {"vrm": "HairSample_Male.vrm", "names": {"front": "front_messy", "side": "side_messy", "back": "short"}},
    "d": {"vrm": "AvatarSample_D.vrm", "roles": {"HAIR_02": "drop"},
          "names": {"front": "front_swept", "side": "side_short", "back": "bob"}},
    "e": {"vrm": "AvatarSample_E.vrm", "roles": {"HAIR_03": "tie"},
          "names": {"side": "side_ear", "back": "odango", "tie": "odango__tie"}},
    "f": {"vrm": "AvatarSample_F.vrm", "roles": {"HAIR_03": "drop"}, "names": {"front": "front_parted", "back": "shag"}},
    "g": {"vrm": "AvatarSample_G.vrm", "roles": {"HAIR_03": "tie"},
          "names": {"front": "front_straight", "back": "side_pony", "tie": "side_pony__tie"}},
    "sakurada": {"vrm": "Sakurada Fumiriya.vrm", "names": {"front": "front_spiky", "back": "wolf"}},
    "shino": {"vrm": "Sendagaya Shino.vrm", "roles": {"HAIR_02": "drop"}, "side_x": 0.2,
              "names": {"side": "side_long", "back": "long"}},
}


def _role(src, mat):
    for k, r in SOURCES[src].get("roles", {}).items():
        if mat.endswith(k): return r
    return "drop" if mat.endswith("HAIR_03") else "hair"


def _decimate(V, F, ratio):
    """가닥 하나를 ratio 만큼 줄인다 (가장자리 고리는 지킨다). 그림 좌표는 가장 가까운 원래 점에서."""
    import pyfqmr
    n = max(8, int(len(F) * ratio))
    if n >= len(F): return V, F, np.arange(len(V))
    sp = pyfqmr.Simplify(); sp.setMesh(V, F)
    sp.simplify_mesh(target_count=n, aggressiveness=7, preserve_border=True, verbose=False)
    V2, F2, _ = sp.getMesh()
    from scipy.spatial import cKDTree
    _, j = cKDTree(V).query(V2)
    return V2.astype(np.float64), F2.astype(np.int64), j


def extract(src, vrm_path):
    """VRM 에서 머리카락 가닥(재질·그림 좌표 V 포함)과 견본 머리 겉면을 뽑아 줄여서 저장한다."""
    sys.path.insert(0, HERE)
    from vrm_read import VRM
    v = VRM(vrm_path)
    meta = v.j["extensions"]["VRM"]["meta"]
    head_tris, strands, face = [], [], []
    for nd in v.j["nodes"]:
        if "mesh" not in nd: continue
        me = v.j["meshes"][nd["mesh"]]
        P = v.acc(me["primitives"][0]["attributes"]["POSITION"]).astype(np.float64) * G
        UV = v.acc(me["primitives"][0]["attributes"]["TEXCOORD_0"]).astype(np.float64)
        for pr in me["primitives"]:
            name = v.j["materials"][pr["material"]]["name"]
            F = v.acc(pr["indices"]).reshape(-1, 3).astype(np.int64)[:, [0, 2, 1]]  # z 뒤집기로 감김도 뒤집힘
            if name.endswith("_SKIN"):
                T = P[F]; head_tris.append(T[T[:, :, 1].min(1) > T[:, :, 1].max() - 0.45])
                if name.endswith("Face_00_SKIN"): face.append(P[np.unique(F)])
            elif "_HAIR" in name:
                role = _role(src, name)
                if role == "drop": continue
                used = np.unique(F); remap = -np.ones(len(P), np.int64); remap[used] = np.arange(len(used))
                strands.append([P[used], UV[used, 1], remap[F], role, "HairBack" in name])
    face = np.concatenate(face)
    tot = sum(len(s[2]) for s in strands if s[3] == "hair")
    ratio = min(1.0, TARGET_TRI / max(tot, 1))
    for s in strands:
        if s[3] == "hair" and ratio < 1:
            V2, F2, j = _decimate(s[0], s[2], ratio); s[0], s[1], s[2] = V2, s[1][j], F2
    nv = np.array([len(s[0]) for s in strands]); nf = np.array([len(s[2]) for s in strands])
    out = os.path.join(DATA, "vroid_hair_%s.npz" % src)
    np.savez_compressed(out, head=np.concatenate(head_tris).astype(np.float32), face=face.astype(np.float32),
                        V=np.concatenate([s[0] for s in strands]).astype(np.float32),
                        TV=np.concatenate([s[1] for s in strands]).astype(np.float32),
                        F=np.concatenate([s[2] for s in strands]).astype(np.int32), nv=nv, nf=nf,
                        tie=np.array([s[3] == "tie" for s in strands]), hb=np.array([s[4] for s in strands]),
                        title=meta.get("title", ""), author=meta.get("author", ""))
    print("%s (%s): 가닥 %d개, 삼각형 %d → %d → %s" % (os.path.basename(vrm_path), meta.get("title", ""), len(strands), tot, nf.sum(), out))


def load(name):
    d = np.load(os.path.join(DATA, "vroid_hair_%s.npz" % name))
    out = []; ov = of = 0
    for k, (a, b) in enumerate(zip(d["nv"], d["nf"])):
        out.append({"V": d["V"][ov:ov + a].astype(np.float64), "TV": d["TV"][ov:ov + a].astype(np.float64),
                    "F": d["F"][of:of + b].astype(np.int64), "tie": bool(d["tie"][k]), "hb": bool(d["hb"][k])})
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
    # 깊이 들어간 점(목·어깨 쪽으로 늘어진 견본의 뒷목 층 등)은 머리 표가 목 아래를 가리켜 멀리 튕겨 나가므로, 2cm 안쪽만 민다
    inside = (r < ro) & (el > -40) & (ro - r < 0.02)
    P = P.copy(); P[inside] = Ho.c + d[inside] * ro[inside, None]
    return P, int(inside.sum())


def classify(st, Hs, side_x=0.11):
    """가닥 → 'front' | 'side' | 'back' | None(뺌) (견본 좌표). 가닥의 가장 낮은 끝이 어디에 있는지로 가른다.
    앞머리: 이마 앞(앞쪽 7cm 넘게)에서 끝나고 가운데에서 6cm 안. 옆머리: 머리 가운데보다 아래로 내려와 얼굴 옆(6cm~side_x)에서
    머리 앞뒤 가운데보다 앞쪽에 끝남. 나머지(두피를 덮는 층, 묶은 꼬리, 귀 위 볼륨)는 뒷머리.
    머리 위로 솟아 늘어지지 않는 옆쪽 덩어리(동물 귀 모양)는 뺀다."""
    V = st["V"]; low = V[np.argmin(V[:, 1])] - Hs.c
    if V[:, 1].max() > Hs.top + 0.025 and low[1] > 0 and abs(low[0]) > 0.05: return None
    if low[2] > 0.07 and abs(low[0]) < 0.06: return "front"
    if low[1] < -0.015 and low[2] > -0.03 and 0.055 <= abs(low[0]) < side_x: return "side"
    return "back"


def tip_ratio(st, Hs):
    """가닥 정점마다 뿌리(0)→끝(1): 그림 좌표 V 를 가닥 안에서 0~1 로, 뿌리 쪽이 0 이 되게."""
    from hair_gen import az_el
    V, tv = st["V"], st["TV"]
    t = (tv - tv.min()) / max(tv.max() - tv.min(), 1e-9)
    q = V - Hs.c; r = np.linalg.norm(q, axis=1); gap = r - Hs.radius(q / r[:, None])
    near = gap <= np.quantile(gap, 0.15)
    if t[near].mean() > 0.5: t = 1 - t
    return t


def fit_style(name, Ho, body=None, report=print):
    """견본 하나를 우리 머리 Ho 에 맞춰 {'front'|'side'|'back'|'tie': (V,T,F)} 로."""
    from hair_gen import Head
    tris, face, strands = load(name)
    Hs = SrcHead(tris, face, Head).h
    s = mean_radius(Ho) / mean_radius(Hs)
    groups = {"front": [], "side": [], "back": [], "tie": []}
    pushed = 0
    for st in strands:
        if st["hb"]:  # 뒷머리 바탕 층: 귀 아래에서 목을 감싸는 띠는 우리 목에서 떠 보여 잘라낸다
            C = st["V"][st["F"]].mean(1)
            keep = ~((C[:, 1] < Hs.c[1] - 0.05) & (np.hypot(C[:, 0], C[:, 2] - Hs.c[2]) < 0.065))
            if not keep.any(): continue
            st = dict(st, F=st["F"][keep])
        k = "tie" if st["tie"] else classify(st, Hs, SOURCES[name].get("side_x", 0.11))
        if k is None: continue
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


def fit_all(Ho, body=None, report=print):
    """모든 견본 → {꾸미기 모양 이름: (종류 0=머리카락 1=끈, V, T, F)}. 이름이 없는 부분은 뺀다."""
    res = {}
    for src, cfg in SOURCES.items():
        for k, (V, T, F) in fit_style(src, Ho, body, report).items():
            nm = cfg["names"].get(k)
            if nm: res[nm] = (1 if k == "tie" else 0, V, T, F)
    return res


if __name__ == "__main__":
    if len(sys.argv) < 2:
        print(__doc__); sys.exit(1)
    os.makedirs(DATA, exist_ok=True)
    found = {}
    for root, _, files in os.walk(sys.argv[1]):
        for f in files: found[f] = os.path.join(root, f)
    for src, cfg in SOURCES.items():
        if cfg["vrm"] not in found:
            print("없음: %s" % cfg["vrm"]); continue
        extract(src, found[cfg["vrm"]])
