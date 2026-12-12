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
    # VRoid 가 아닌 모형 (GLB: 블렌더 파일은 hair_glb.py 로 바꿔 둔다). 한 덩어리 곡면이라 연결된 조각으로 가닥을 나누고,
    # 앞·옆머리를 따로 쓰지 않고 뒷머리에 합친다 ("merge"). head/face/hair 는 "마디 이름|재질 이름" 에 맞추는 정규식.
    "seed": {"glb": "Seed-san.vrm", "hair": r"^hair(_tail)?\|hair$", "tie": r"^hair\|huku_bake$", "head": r"^head\|body_bake$",
             "merge": True, "drape": True, "names": {"back": "low_tail", "tie": "low_tail__tie"}},
    "quechan": {"glb": "quechan.glb", "hair": r"\|hair$", "head": r"^body\|(skin|face)$", "face": r"^body\|face$",
                "merge": True, "names": {"back": "bob_side"}},
    "schoolgirl": {"glb": "schoolgirl02.glb", "hair": r"\|hair$", "head": r"^body\|(skin\.001|face)$", "face": r"^body\|face$",
                   "merge": True, "names": {"back": "medium"}},
    "dor": {"glb": "dorpose.glb", "hair": r"^hair\|", "head": r"^face\|", "face": r"^face\|", "merge": True,
            "names": {"back": "half_up"}},
    "micket": {"glb": "ponytail.glb", "hair": r".", "headless": True, "lift": 0.004, "merge": True, "names": {"back": "pony"}},
}
REF_RADIUS = 0.1128  # VRoid 견본 머리의 평균 반지름 (m). 다른 모형은 이 크기로 맞춰 둔다 (나누는 기준 길이가 같게)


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


def _glb(path):
    """GLB(또는 VRM) → [(마디 이름, 재질 이름, 세계 좌표 V, UV 의 v, F)] (스킨 없는 마디는 마디 변환을 곱한다)."""
    import json, struct
    CT = {5120: np.int8, 5121: np.uint8, 5122: np.int16, 5123: np.uint16, 5125: np.uint32, 5126: np.float32}
    NC = {"SCALAR": 1, "VEC2": 2, "VEC3": 3, "VEC4": 4, "MAT4": 16}
    b = open(path, "rb").read(); n = struct.unpack("<I", b[12:16])[0]; j = json.loads(b[20:20 + n]); off = 20 + n
    bl = struct.unpack("<I", b[off:off + 4])[0]; bin_ = b[off + 8:off + 8 + bl]
    def acc(k):
        a = j["accessors"][k]; bv = j["bufferViews"][a["bufferView"]]; dt = np.dtype(CT[a["componentType"]]); nc = NC[a["type"]]
        o = bv.get("byteOffset", 0) + a.get("byteOffset", 0); st = bv.get("byteStride", 0)
        if st and st != dt.itemsize * nc:
            raw = np.frombuffer(bin_, np.uint8, st * a["count"], o).reshape(a["count"], st)
            return raw[:, :dt.itemsize * nc].copy().view(dt).reshape(a["count"], nc)
        return np.frombuffer(bin_, dt, a["count"] * nc, o).reshape(a["count"], nc).copy()
    def local(nd):
        if "matrix" in nd: return np.array(nd["matrix"]).reshape(4, 4).T
        t = nd.get("translation", [0, 0, 0]); x, y, z, w = nd.get("rotation", [0, 0, 0, 1]); sc = nd.get("scale", [1, 1, 1])
        R = np.array([[1 - 2 * (y * y + z * z), 2 * (x * y - z * w), 2 * (x * z + y * w)], [2 * (x * y + z * w), 1 - 2 * (x * x + z * z), 2 * (y * z - x * w)],
                      [2 * (x * z - y * w), 2 * (y * z + x * w), 1 - 2 * (x * x + y * y)]])
        M = np.eye(4); M[:3, :3] = R * np.array(sc); M[:3, 3] = t; return M
    par = {c: i for i, nd in enumerate(j["nodes"]) for c in nd.get("children", [])}
    def world(i):
        M = local(j["nodes"][i])
        while i in par: i = par[i]; M = local(j["nodes"][i]) @ M
        return M
    out = []
    for i, nd in enumerate(j["nodes"]):
        if "mesh" not in nd: continue
        M = np.eye(4) if "skin" in nd else world(i)
        for pr in j["meshes"][nd["mesh"]]["primitives"]:
            if "indices" not in pr: continue
            P = acc(pr["attributes"]["POSITION"]).astype(np.float64) @ M[:3, :3].T + M[:3, 3]
            uv = acc(pr["attributes"]["TEXCOORD_0"])[:, 1].astype(np.float64) if "TEXCOORD_0" in pr["attributes"] else np.zeros(len(P))
            F = acc(pr["indices"]).reshape(-1, 3).astype(np.int64)
            mat = j["materials"][pr["material"]]["name"] if "material" in pr else ""
            out.append((nd.get("name", ""), mat, P, uv, F))
    return out


def _components(V, F):
    """위치로 묶은 그물에서 서로 이어진 조각마다 면 번호."""
    from scipy.sparse import coo_matrix
    from scipy.sparse.csgraph import connected_components
    _, key = np.unique(np.round(V / 1e-5).astype(np.int64), axis=0, return_inverse=True); key = key.ravel()
    E = np.concatenate([F[:, [0, 1]], F[:, [1, 2]]]); E = key[E]
    n = key.max() + 1
    _, lab = connected_components(coo_matrix((np.ones(len(E)), (E[:, 0], E[:, 1])), shape=(n, n)), directed=False)
    fl = lab[key[F[:, 0]]]
    return [np.nonzero(fl == c)[0] for c in np.unique(fl)]


def extract_glb(src, path):
    """VRoid 가 아닌 GLB: 머리카락 곡면을 이어진 조각(가닥)으로 나누고, 머리 겉면·턱을 찾아(없으면 머리카락 안쪽에 맞춘 공으로)
    견본 머리 반지름이 REF_RADIUS 가 되게 크기를 맞춰 저장한다. 뿌리→끝 비율은 조각마다 높이로 매긴다."""
    import re
    cfg = SOURCES[src]
    prims = _glb(path)
    hair, tie, head, face = [], [], [], []
    for nn, mat, P, uv, F in prims:
        key = nn + "|" + mat
        if cfg.get("tie") and re.search(cfg["tie"], key): tie.append((P, F))
        elif re.search(cfg["hair"], key): hair.append((P, F))
        elif cfg.get("head") and re.search(cfg["head"], key): head.append(P[F])
        if cfg.get("face") and re.search(cfg["face"], key): face.append(P[np.unique(F)])
    HV = np.concatenate([P[np.unique(F)] for P, F in hair])
    if cfg.get("headless"):
        # 단위가 미터가 아닐 수 있어, 위쪽 머리카락 폭이 18cm 가 되게 먼저 맞춘다
        top0 = HV[:, 1].max(); w0 = np.ptp(HV[HV[:, 1] > top0 - 0.35 * np.ptp(HV[:, 0])][:, 0])
        k0 = 0.18 / w0; HV = HV * k0; hair = [(P * k0, F) for P, F in hair]; tie = [(P * k0, F) for P, F in tie]
        # 머리 없는 머리카락: 귀 높이 위 머리카락 폭으로 공 모양 머리를 만든다
        top = HV[:, 1].max(); cap = HV[HV[:, 1] > top - 0.35 * (HV[:, 0].max() - HV[:, 0].min())]
        R = 0.42 * (cap[:, 0].max() - cap[:, 0].min()); c = np.array([cap[:, 0].mean(), top - R * 1.05, cap[:, 2].mean() + 0.1 * R])
        u, v = np.meshgrid(np.linspace(0, np.pi, 72), np.linspace(0, 2 * np.pi, 48), indexing="ij")
        S = c + R * np.stack([np.sin(u) * np.sin(v), np.cos(u), np.sin(u) * np.cos(v)], -1).reshape(-1, 3)
        T = []
        for a in range(71):
            for b in range(48):
                i0, i1, i2, i3 = a * 48 + b, a * 48 + (b + 1) % 48, (a + 1) * 48 + b, (a + 1) * 48 + (b + 1) % 48
                T += [[i0, i2, i1], [i1, i2, i3]]
        head_tris = np.concatenate([P[F] for P, F in hair]); facev = S[S[:, 1] < c[1] - 0.9 * R]
        facev = np.vstack([facev, c + [0, -1.25 * R, 0]])
    else:
        head_tris = np.concatenate(head)
        top = head_tris[:, :, 1].max()
        facev = np.concatenate(face) if face else None
        if facev is None:  # 얼굴 재질이 따로 없으면: 머리 꼭대기에서 머리 폭의 1.2배 아래를 턱으로
            P = head_tris.reshape(-1, 3); band = P[np.abs(P[:, 1] - (top - 0.1 * (P[:, 1].max() - P[:, 1].min()))) < 1e9]
            W = np.ptp(P[P[:, 1] > top - 0.5 * np.ptp(P[:, 0][P[:, 1] > top - 0.3])][:, 0])
            facev = np.array([[0, top - 1.2 * W, P[:, 2].max()]])
        chin = facev[:, 1].min()
        head_tris = head_tris[head_tris[:, :, 1].min(1) > chin - 0.3 * (top - chin)]
    from hair_gen import Head
    Hs = SrcHead(head_tris, facev, Head, inner=bool(cfg.get("headless"))).h
    k = REF_RADIUS / mean_radius(Hs)
    strands = []
    for P, F in hair:
        for idx in _components(P, F):
            if cfg.get("headless") and len(idx) < 40: continue  # 머리만 있는 모형: 아주 작은 조각(구슬·떨어진 면)은 뺀다
            f = F[idx]; used = np.unique(f); remap = -np.ones(len(P), np.int64); remap[used] = np.arange(len(used))
            V = P[used] * k
            t = (V[:, 1].max() - V[:, 1]) / max(np.ptp(V[:, 1]), 1e-9)
            strands.append([V, t, remap[f], "hair", False])
    for P, F in tie:
        used = np.unique(F); remap = -np.ones(len(P), np.int64); remap[used] = np.arange(len(used))
        strands.append([P[used] * k, np.zeros(len(used)), remap[F], "tie", False])
    tot = sum(len(s_[2]) for s_ in strands if s_[3] == "hair")
    ratio = min(1.0, TARGET_TRI / max(tot, 1))
    for s_ in strands:
        if s_[3] == "hair" and ratio < 1:
            V2, F2, jj = _decimate(s_[0], s_[2], ratio); s_[0], s_[1], s_[2] = V2, s_[1][jj], F2
    nv = np.array([len(s_[0]) for s_ in strands]); nf = np.array([len(s_[2]) for s_ in strands])
    out = os.path.join(DATA, "vroid_hair_%s.npz" % src)
    np.savez_compressed(out, head=(head_tris * k).astype(np.float32), face=(facev * k).astype(np.float32),
                        V=np.concatenate([s_[0] for s_ in strands]).astype(np.float32),
                        TV=np.concatenate([s_[1] for s_ in strands]).astype(np.float32),
                        F=np.concatenate([s_[2] for s_ in strands]).astype(np.int32), nv=nv, nf=nf,
                        tie=np.array([s_[3] == "tie" for s_ in strands]), hb=np.array([s_[4] for s_ in strands]),
                        title=os.path.basename(path), author="")
    print("%s: 가닥 %d개, 삼각형 %d → %d, 크기 %.3f배 → %s" % (os.path.basename(path), len(strands), tot, nf.sum(), k, out))


def load(name):
    d = np.load(os.path.join(DATA, "vroid_hair_%s.npz" % name))
    out = []; ov = of = 0
    for k, (a, b) in enumerate(zip(d["nv"], d["nf"])):
        out.append({"V": d["V"][ov:ov + a].astype(np.float64), "TV": d["TV"][ov:ov + a].astype(np.float64),
                    "F": d["F"][of:of + b].astype(np.int64), "tie": bool(d["tie"][k]), "hb": bool(d["hb"][k])})
        ov += a; of += b
    return d["head"].astype(np.float64), d["face"].astype(np.float64), out


def _cast_min(h, D):
    """가운데에서 방향마다 가장 가까운 면까지 거리 (맞지 않으면 0)."""
    T = h.tris; o = h.c
    v0, e1, e2 = T[:, 0], T[:, 1] - T[:, 0], T[:, 2] - T[:, 0]
    out = np.zeros(len(D))
    for i in range(0, len(D), 128):
        d = D[i:i + 128][:, None, :]
        p = np.cross(d, e2[None]); det = (e1[None] * p).sum(-1)
        ok = np.abs(det) > 1e-12; inv = np.where(ok, 1 / np.where(ok, det, 1), 0)
        s_ = (o - v0)[None]; u = (s_ * p).sum(-1) * inv
        q = np.cross(s_, e1[None]); v = (d * q).sum(-1) * inv
        t = (e2[None] * q).sum(-1) * inv
        hit = ok & (u >= 0) & (v >= 0) & (u + v <= 1) & (t > 0) & (t < 0.25)
        tt = np.where(hit, t, 9.0).min(1)
        out[i:i + 128] = np.where(tt < 9, tt, 0)
    return out


class SrcHead:
    """견본 머리: hair_gen.Head 와 같은 방향별 거리 표 (견본 머리 겉면 삼각형으로)."""

    def __init__(self, tris, face, Head, inner=False):
        """inner: 머리 겉면 대신 머리카락 곡면을 받아, 방향마다 가장 안쪽 면까지 거리를 쓴다 (머리가 없는 머리카락 모형)."""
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
        h.r = (_cast_min(h, dir_of(A, E).reshape(-1, 3)) if inner else h._cast(dir_of(A, E).reshape(-1, 3))).reshape(A.shape)
        # 광선이 머리에 맞지 않은 방향(눈·귀 구멍, 얇은 곳)은 가까운 맞은 방향 값으로 메운다
        # (메우지 않으면 기본값 9cm 로 읽혀, 그쪽 머리카락이 바깥으로 크게 튀어 나간다)
        bad = h.r <= 0.02
        if bad.any() and (~bad).any():
            from scipy.ndimage import distance_transform_edt
            _, (ia, ie) = distance_transform_edt(bad, return_indices=True)
            h.r = h.r[ia, ie]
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


STRANDS = {}  # 견본 이름 → {'front'|'side'|'back'|'tie': [(P, T, F) 가닥마다]} (우리 머리에 맞춘 뒤)


def fit_style(name, Ho, body=None, report=print):
    """견본 하나를 우리 머리 Ho 에 맞춰 {'front'|'side'|'back'|'tie': (V,T,F)} 로."""
    from hair_gen import Head
    tris, face, strands = load(name)
    Hs = SrcHead(tris, face, Head, inner=bool(SOURCES[name].get("headless"))).h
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
        if SOURCES[name].get("merge") and k in ("front", "side"): k = "back"
        t = st["TV"] if "glb" in SOURCES[name] else tip_ratio(st, Hs)
        P = warp_points(st["V"], Hs, Ho, s)
        if SOURCES[name].get("lift"):  # 머리카락 안쪽 면을 두피로 옮긴 모형: 두피가 비치지 않게 조금 띄운다
            q = P - Ho.c; P = P + q / np.linalg.norm(q, axis=1, keepdims=True) * SOURCES[name]["lift"]
        P, n = push_out(P, Ho); pushed += n
        if body is not None:
            low = P[:, 1] < Ho.chin + 0.01
            for i in np.nonzero(low)[0]: P[i] = body.collide(P[i], "near", 0.004)
        groups[k].append((P, t, st["F"]))
    if SOURCES[name].get("drape") and groups["tie"]:
        # 원래 모형의 등(배낭)에 얹혀 뒤로 뜬 꼬리: 묶은 자리 아래 정점을 묶은 자리를 축으로 통째로 돌려 우리 등을 따라 내린다
        T0 = np.concatenate([g[0] for g in groups["tie"]]).mean(0)
        allp = np.concatenate([g[0] for g in groups["back"]])
        tail = allp[(allp[:, 1] < T0[1] - 0.02) & (allp[:, 2] < T0[2] + 0.03)]
        d0 = (tail - T0).mean(0); d0[0] = 0; d0 /= np.linalg.norm(d0)
        d1 = np.array([0, -1.0, -0.12]); d1 /= np.linalg.norm(d1)
        ang = np.arctan2(d0[2], -d0[1]) - np.arctan2(d1[2], -d1[1])
        c_, s_ = np.cos(ang), np.sin(ang)
        for g in groups["back"]:
            P = g[0]; m = (P[:, 1] < T0[1] - 0.005) & (P[:, 2] < T0[2] + 0.03)
            w = np.clip((T0[1] - 0.005 - P[:, 1]) / 0.03, 0, 1)[m]
            y, z = P[m, 1] - T0[1], P[m, 2] - T0[2]
            ny, nz = y * c_ - z * s_, y * s_ + z * c_
            P[m, 1] = T0[1] + y + (ny - y) * w; P[m, 2] = T0[2] + z + (nz - z) * w
            if body is not None:
                for i in np.nonzero(m)[0]: P[i] = body.collide(P[i], "back", 0.006)
    STRANDS[name] = groups  # 조각 잇기(hair_kit.py)가 가닥 단위로 다시 쓴다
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
    only = sys.argv[2:]
    for src, cfg in SOURCES.items():
        if only and src not in only: continue
        fn = cfg.get("vrm") or cfg.get("glb")
        if fn not in found:
            print("없음: %s" % fn); continue
        (extract if "vrm" in cfg else extract_glb)(src, found[fn])
