#!/usr/bin/env python3
"""뼈대 위에 근육과 피부를 입히는 도구 (해부 모형: 뼈 → 근육 → 피부).

자료
  근육: BodyParts3D 4.0 (isa_BP3D_4.0_obj_99.zip, isa_element_parts.txt)
        (c) The Database Center for Life Science, CC Attribution 4.0 International
        https://dbarchive.biosciencedbc.jp/en/bodyparts3d/
  피부: VRoid 기본 여성 몸 (Base_Female.vrm, VRoid 프로젝트, CC0)
        https://opengameart.org/content/vroid-studio-cc0-models

하는 일
  1. 뼈와 똑같은 좌표·배율로 근육 조각을 가져와 근육별로 합치고 줄인다.
  2. 기본 여성 몸의 관절(엉덩이·무릎·어깨·손가락 마디 …)을 게임 뼈대의 실제 관절 자리로 옮기고,
     피부 무게(어느 정점이 어느 마디를 따르는지)로 피부 전체를 뼈대에 맞게 늘이고 돌린다.
  3. 피부 밖으로 튀어나온 근육은 피부 안쪽으로 밀어 넣고, 뼈가 튀어나오는 곳은 피부를 부풀린다.
  4. 결과를 씀:
       GAME/Assets/Art/Body/Resources/HumanBody.bytes   (근육 + 피부 + 피부·얼굴 그림 PNG, 이진)
       GAME/Assets/Systems/Rules/Anatomy/HumanBodyInfo.cs (근육 수, 삼각형 수)

사용법
  python3 ETC/Tools/body_import.py <partof OBJ 폴더> <partof_element_parts.txt> <isa OBJ 폴더> <isa_element_parts.txt> \\
                                   <skeleton.json> <Base_Female.vrm> [MPFB data 폴더]
  (MPFB data 폴더 또는 환경 변수 MH_DATA 를 주면 메이크휴먼 여성 몸을 참고해 몸통을 다듬는다: torso_ref.py)
"""
import collections, io, json, os, re, struct, sys
import numpy as np

sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
from bone_import import ROOT, load_elem, load_part, load_bones, frame, decimate  # noqa: E402
from vrm_read import VRM  # noqa: E402

OUT_DIR = os.path.join(ROOT, "GAME", "Assets", "Art", "Body", "Resources")
OUT_BYTES = os.path.join(OUT_DIR, "HumanBody.bytes")
OUT_CS = os.path.join(ROOT, "GAME", "Assets", "Systems", "Rules", "Anatomy", "HumanBodyInfo.cs")
POSE_CS = os.path.join(ROOT, "GAME", "Assets", "Systems", "Rules", "Anatomy", "HumanSkeletonPose.cs")
BONES_BYTES = os.path.join(ROOT, "GAME", "Assets", "Art", "Bones", "Resources", "HumanBones.bytes")

MUSCLE_GROUPS = {"muscle organ", "head of muscle organ", "zone of muscle organ"}
# 몸속 깊이 있어 겉모양과 상관없는 근육 무리 (후두·인두·혀·눈알·회음)
MUSCLE_SKIP = {"muscle of larynx", "extra-ocular muscle", "muscle of pharynx", "muscle of tongue",
               "muscle of soft palate", "muscle of perineum", "muscle of pelvic diaphragm", "intrinsic muscle of larynx",
               "muscle of auditory ossicle"}
SKIN_MARGIN = 0.0025   # 근육이 피부 안쪽으로 들어가 있어야 하는 최소 깊이 (미터)
BONE_MARGIN = 0.0015   # 뼈 위 피부 최소 두께


# ── 뼈대 자료 읽기 ───────────────────────────────────────────────────────────

def read_pose():
    s = open(POSE_CS, encoding="utf-8").read()
    num = r"(-?[\d.]+)f"
    v3 = r"new V3\(%s, %s, %s\)" % (num, num, num)
    bones, joints = {}, {}
    for m in re.finditer(r'\["([a-z0-9_]+)"\] = \(%s, %s, %s\)' % (v3, v3, num), s):
        g = [float(x) for x in m.groups()[1:]]
        bones[m.group(1)] = (np.array(g[0:3]), np.array(g[3:6]), g[6])
    for m in re.finditer(r'\["([a-z0-9_>]+)"\] = %s,' % v3, s):
        joints[m.group(1)] = np.array([float(x) for x in m.groups()[1:]])
    return bones, joints


def read_bone_meshes():
    out = {}
    b = open(BONES_BYTES, "rb").read()
    assert b[:4] == b"DCBN"
    n = struct.unpack_from("<i", b, 4)[0]
    o = 8
    for _ in range(n):
        ln = struct.unpack_from("<i", b, o)[0]; o += 4
        bid = b[o:o + ln].decode(); o += ln
        vc, ic = struct.unpack_from("<ii", b, o); o += 8
        v = np.frombuffer(b, "<f4", vc * 3, o).reshape(-1, 3).astype(np.float64); o += vc * 12
        dt = "<u2" if vc < 65536 else "<u4"
        f = np.frombuffer(b, dt, ic, o).reshape(-1, 3).astype(np.int64); o += ic * np.dtype(dt).itemsize
        out[bid] = (v, f)
    return out


# ── 근육 ────────────────────────────────────────────────────────────────────

def load_muscles(obj_dir, elem_path, origin, s):
    rows = [l.split("\t") for l in open(elem_path, encoding="utf-8").read().splitlines()[1:]]
    cnt = collections.Counter(r[1] for r in rows)
    names_of = collections.defaultdict(set)
    for _, n, f in rows: names_of[f].add(n)
    picked = collections.defaultdict(list)
    for f, names in names_of.items():
        if not (names & MUSCLE_GROUPS) or (names & MUSCLE_SKIP): continue
        specific = sorted(names, key=lambda n: (cnt[n], -len(n)))[0]
        picked[specific].append(f)
    muscles = {}
    for name, files in sorted(picked.items()):
        v, f = load_part(obj_dir, files)
        v = (v - origin) * s
        diag = np.linalg.norm(v.max(0) - v.min(0))
        budget = int(np.clip(diag * 2600, 100, 1100))
        muscles[name] = decimate(v, f, budget)
    return muscles


# ── 피부 맞추기 ──────────────────────────────────────────────────────────────

G = np.array([1.0, 1.0, -1.0])  # VRM(glTF, 앞 = -z) → 게임 (앞 = +z)


def basis(a, ref):
    e1 = a / np.linalg.norm(a)
    e2 = ref - (ref @ e1) * e1
    if np.linalg.norm(e2) < 1e-6:
        e2 = np.cross(e1, [1.0, 0, 0]) if abs(e1[0]) < 0.9 else np.cross(e1, [0, 0, 1.0])
    e2 /= np.linalg.norm(e2)
    return np.stack([e1, e2, np.cross(e1, e2)], 1)   # 열 = 축


def min_rot(a, b):
    a = a / np.linalg.norm(a); b = b / np.linalg.norm(b)
    v = np.cross(a, b); c = a @ b
    if np.linalg.norm(v) < 1e-9: return np.eye(3)
    K = np.array([[0, -v[2], v[1]], [v[2], 0, -v[0]], [-v[1], v[0], 0]])
    return np.eye(3) + K + K @ K / (1 + c)


def rot_lerp(R0, R1, t):
    """두 회전 사이 (구면 보간)."""
    def q(R):
        w = np.sqrt(max(0, 1 + R[0, 0] + R[1, 1] + R[2, 2])) / 2
        x = np.copysign(np.sqrt(max(0, 1 + R[0, 0] - R[1, 1] - R[2, 2])) / 2, R[2, 1] - R[1, 2])
        y = np.copysign(np.sqrt(max(0, 1 - R[0, 0] + R[1, 1] - R[2, 2])) / 2, R[0, 2] - R[2, 0])
        z = np.copysign(np.sqrt(max(0, 1 - R[0, 0] - R[1, 1] + R[2, 2])) / 2, R[1, 0] - R[0, 1])
        return np.array([w, x, y, z])
    a, b = q(R0), q(R1)
    if a @ b < 0: b = -b
    r = a * (1 - t) + b * t; r /= np.linalg.norm(r)
    w, x, y, z = r
    return np.array([[1 - 2 * (y * y + z * z), 2 * (x * y - z * w), 2 * (x * z + y * w)],
                     [2 * (x * y + z * w), 1 - 2 * (x * x + z * z), 2 * (y * z - x * w)],
                     [2 * (x * z - y * w), 2 * (y * z + x * w), 1 - 2 * (x * x + y * y)]])


def landmarks(vrm, bm):
    """머리 맞추기용 표지: 실제 머리뼈(눈확 가운데 높이, 턱끝, 코뼈 끝)와 기본 몸 얼굴(턱끝, 코끝)."""
    lac = np.concatenate([bm[k][0] for k in ("lacrimal_l", "lacrimal_r") if k in bm])
    mand = bm["mandible"][0]
    nasal = np.concatenate([bm[k][0] for k in ("nasal_l", "nasal_r") if k in bm])
    face = None
    for nd in vrm.j["nodes"]:
        if nd.get("name") == "Face":
            pr = vrm.j["meshes"][nd["mesh"]]["primitives"]
            face = np.concatenate([vrm.acc(q["attributes"]["POSITION"]) for q in pr]) * G
    front = face[face[:, 2] > np.percentile(face[:, 2], 50)]
    return {"eye_y": float(lac[:, 1].mean()), "menton_y": float(mand[:, 1].min()), "face_z": float(nasal[:, 2].max()),
            "chin_y_v": float(front[:, 1].min()), "face_z_v": float(face[:, 2].max())}


class SkinFit:
    """VRM 마디 → 게임 뼈대 관절. 마디마다 (목표 위치, 3x3 변환)을 만든다."""

    def __init__(self, vrm, bones, joints, radial, land):
        self.v = vrm
        self.radial = radial
        self.land = land
        self.node = {nd["name"]: i for i, nd in enumerate(vrm.j["nodes"])}
        self.P = {n: vrm.pos(i) * G for n, i in self.node.items()}
        self.T = self.targets(bones, joints)
        self.A = {}
        self.build()

    def p(self, n): return self.P[n]

    def targets(self, B, J):
        T = {}
        sides = (("L", "_l"), ("R", "_r"))
        for S, x in sides:
            T[f"J_Bip_{S}_UpperLeg"] = J[f"hipbone{x}>femur{x}"]
            T[f"J_Bip_{S}_LowerLeg"] = J[f"femur{x}>tibia{x}"]
            T[f"J_Bip_{S}_Foot"] = J[f"tibia{x}>talus{x}"]
            T[f"J_Bip_{S}_ToeBase"] = np.mean([J[f"metatarsal{i}{x}>toe{i}_1{x}"] for i in range(1, 6)], 0)
            T[f"J_Bip_{S}_ToeBase_end"] = np.mean([B[f"toe1_2{x}"][1]] + [B[f"toe{i}_3{x}"][1] for i in range(2, 6)], 0)
            T[f"J_Bip_{S}_UpperArm"] = J[f"scapula{x}>humerus{x}"]
            T[f"J_Bip_{S}_LowerArm"] = (J[f"humerus{x}>ulna{x}"] + J[f"humerus{x}>radius{x}"]) * 0.5
            T[f"J_Bip_{S}_Hand"] = (J[f"radius{x}>scaphoid{x}"] + J[f"radius{x}>lunate{x}"]) * 0.5
            for k, f in (("Index", 2), ("Middle", 3), ("Ring", 4), ("Little", 5)):
                T[f"J_Bip_{S}_{k}1"] = J[f"metacarpal{f}{x}>phalanx{f}_1{x}"]
                T[f"J_Bip_{S}_{k}2"] = J[f"phalanx{f}_1{x}>phalanx{f}_2{x}"]
                T[f"J_Bip_{S}_{k}3"] = J[f"phalanx{f}_2{x}>phalanx{f}_3{x}"]
                T[f"J_Bip_{S}_{k}3_end"] = B[f"phalanx{f}_3{x}"][1]
            T[f"J_Bip_{S}_Thumb1"] = J[f"trapezium{x}>metacarpal1{x}"] * 0.6 + J[f"metacarpal1{x}>phalanx1_1{x}"] * 0.4
            T[f"J_Bip_{S}_Thumb2"] = J[f"metacarpal1{x}>phalanx1_1{x}"]
            T[f"J_Bip_{S}_Thumb3"] = J[f"phalanx1_1{x}>phalanx1_2{x}"]
            T[f"J_Bip_{S}_Thumb3_end"] = B[f"phalanx1_2{x}"][1]
        # 몸통: 골반 가운데(엉덩관절 사이) ~ 어깨 가운데(어깨관절 사이) 비율로 옮기고, 앞뒤 깊이는 원래 몸을 따른다
        pm, PM = self.mid("UpperLeg", T)
        sm, SM = self.mid("UpperArm", T)
        h, H = self.p("J_Bip_C_Head"), J["c1>occipital"]
        T["J_Bip_C_Head"] = H
        for n in ("J_Bip_C_Hips", "J_Bip_C_Spine", "J_Bip_C_Chest", "J_Bip_C_UpperChest", "J_Bip_L_Shoulder", "J_Bip_R_Shoulder"):
            q = self.p(n)
            t = (q[1] - pm[1]) / (sm[1] - pm[1])
            base, Base = pm + t * (sm - pm), PM + t * (SM - PM)
            T[n] = Base + (q - base)
        for S, x in sides:  # 빗장뼈 안쪽 끝 너비를 따른다
            T[f"J_Bip_{S}_Shoulder"][0] = J[f"sternum>clavicle{x}"][0] * 1.4
        for n, dz in self.radial.get("ShiftZ", {}).items():  # 몸통 마디를 앞뒤로 옮김 (등 쪽 살 두께)
            T["J_Bip_C_" + n] = T["J_Bip_C_" + n] + np.array([0, 0, dz])
        q = self.p("J_Bip_C_Neck")
        t = (q[1] - sm[1]) / (h[1] - sm[1])
        T["J_Bip_C_Neck"] = SM + t * (H - SM) + (q - (sm + t * (h - sm)))
        return T

    def mid(self, k, T):
        a = (self.p(f"J_Bip_L_{k}") + self.p(f"J_Bip_R_{k}")) * 0.5
        b = (T[f"J_Bip_L_{k}"] + T[f"J_Bip_R_{k}"]) * 0.5
        return a, b

    CHAIN = {}

    def child(self, n):
        for c in ("2", "3", "3_end"):
            pass
        m = re.match(r"J_Bip_([LR])_(Index|Middle|Ring|Little|Thumb)(\d)$", n)
        if m:
            k = int(m.group(3))
            return f"J_Bip_{m.group(1)}_{m.group(2)}{k + 1}" if k < 3 else n + "_end"
        m = re.match(r"J_Bip_([LR])_(\w+)$", n)
        if m:
            S, k = m.groups()
            nxt = {"Shoulder": "UpperArm", "UpperArm": "LowerArm", "LowerArm": "Hand", "Hand": "Middle1",
                   "UpperLeg": "LowerLeg", "LowerLeg": "Foot", "Foot": "ToeBase", "ToeBase": "ToeBase_end"}.get(k)
            return f"J_Bip_{S}_{nxt}" if nxt else None
        return {"J_Bip_C_Hips": "J_Bip_C_Spine", "J_Bip_C_Spine": "J_Bip_C_Chest", "J_Bip_C_Chest": "J_Bip_C_UpperChest",
                "J_Bip_C_UpperChest": "J_Bip_C_Neck", "J_Bip_C_Neck": "J_Bip_C_Head"}.get(n)

    def seg(self, n, c, ref_v, ref_t, twist=1.0, radial=(1.0, 1.0)):
        a, b = self.p(c) - self.p(n), self.T[c] - self.T[n]
        Bv, Bt = basis(a, ref_v), basis(b, ref_t)
        R = Bt @ Bv.T
        if twist < 1.0: R = rot_lerp(min_rot(a, b), R, twist)
        sa = np.linalg.norm(b) / np.linalg.norm(a)
        Bv2 = basis(a, ref_v)
        A = R @ (Bv2 @ np.diag([sa, radial[0], radial[1]]) @ Bv2.T)
        return A

    def build(self):
        fwd = np.array([0, 0, 1.0])
        for S in "LR":
            hv = self.p(f"J_Bip_{S}_Index1") - self.p(f"J_Bip_{S}_Little1")
            ht = self.T[f"J_Bip_{S}_Index1"] - self.T[f"J_Bip_{S}_Little1"]
            r = self.radial
            for k in ("UpperLeg", "LowerLeg"):
                n = f"J_Bip_{S}_{k}"; self.A[n] = self.seg(n, self.child(n), fwd, fwd, radial=r.get(k, (1, 1)))
            for k in ("Foot", "ToeBase"):
                n = f"J_Bip_{S}_{k}"; up = np.array([0, 1.0, 0])
                self.A[n] = self.seg(n, self.child(n), up, up, radial=r.get(k, (1, 1)))
            n = f"J_Bip_{S}_Shoulder"; self.A[n] = self.seg(n, self.child(n), fwd, fwd, radial=r.get("Shoulder", (1, 1)))
            n = f"J_Bip_{S}_UpperArm"; self.A[n] = self.seg(n, self.child(n), hv, ht, twist=0.5, radial=r.get("UpperArm", (1, 1)))
            n = f"J_Bip_{S}_LowerArm"; self.A[n] = self.seg(n, self.child(n), hv, ht, radial=r.get("LowerArm", (1, 1)))
            n = f"J_Bip_{S}_Hand"; self.A[n] = self.seg(n, self.child(n), hv, ht, radial=r.get("Hand", (1, 1)))
            for k in ("Index", "Middle", "Ring", "Little", "Thumb"):
                for i in (1, 2, 3):
                    n = f"J_Bip_{S}_{k}{i}"
                    self.A[n] = self.seg(n, self.child(n), hv, ht, radial=r.get("Finger", (1, 1)))
        for n in ("J_Bip_C_Hips", "J_Bip_C_Spine", "J_Bip_C_Chest", "J_Bip_C_UpperChest", "J_Bip_C_Neck"):
            self.A[n] = self.seg(n, self.child(n), fwd, fwd, radial=self.radial.get(n[8:], (1, 1)))
        # 머리: 애니메이션 얼굴의 눈높이·턱끝을 실제 머리뼈의 눈확 가운데·턱끝에 맞춘다 (세로 배율과 위치),
        # 가로·앞뒤는 머리뼈를 감싸도록 배율을 준다. 얼굴 앞면은 코뼈 끝보다 조금 앞.
        L = self.land
        eye_v = (self.p("J_Adj_L_FaceEye")[1] + self.p("J_Adj_R_FaceEye")[1]) * 0.5
        sy = (L["eye_y"] - L["menton_y"]) / (eye_v - L["chin_y_v"])
        hs = self.radial.get("Head", (1.0, 1.0))
        A = np.diag([sy * hs[0], sy, sy * hs[1]])
        hp = self.p("J_Bip_C_Head")
        t = np.zeros(3)
        t[0] = 0.0
        t[1] = L["eye_y"] - sy * (eye_v - hp[1])
        t[2] = L["face_z"] + 0.012 - A[2, 2] * (L["face_z_v"] - hp[2])
        self.A["J_Bip_C_Head"] = A
        self.T["J_Bip_C_Head"] = t
        # 나머지 마디(눈, 가슴, 치마, 끝 마디, 뿌리)는 부모를 따른다
        for n, i in self.node.items():
            if n in self.A: continue
            j = i
            while j in self.v.parent and self.v.j["nodes"][j]["name"] not in self.A:
                j = self.v.parent[j]
            pn = self.v.j["nodes"][j]["name"]
            if pn not in self.A: pn = "J_Bip_C_Hips"
            self.A[n] = self.A[pn]
            if n not in self.T: self.T[n] = self.T[pn] + self.A[pn] @ (self.P[n] - self.P[pn])
        # 가슴: 가슴 마디(J_Sec_*_Bust)를 따르는 살을 그 마디를 가운데로 키운다
        bs = self.radial.get("Bust", 1.0)
        for n in self.node:
            if "_Bust" in n: self.A[n] = self.A[n] * bs

    def apply(self, pos, nrm, joints, weights, skin):
        names = [self.v.j["nodes"][i]["name"] for i in self.v.j["skins"][skin]["joints"]]
        out = np.zeros_like(pos); on = np.zeros_like(nrm)
        for k in range(4):
            for ji in np.unique(joints[:, k]):
                m = (joints[:, k] == ji) & (weights[:, k] > 0)
                if not m.any(): continue
                n = names[ji]
                A = self.A[n]
                w = weights[m, k][:, None]
                out[m] += w * (self.T[n] + (pos[m] - self.P[n]) @ A.T)
                on[m] += w * (nrm[m] @ np.linalg.inv(A))
        on /= np.linalg.norm(on, axis=1, keepdims=True) + 1e-12
        return out, on


def load_skin(vrm, fit):
    """피부·얼굴 부분을 뼈대에 맞춰 돌려준다: [(재질 이름, 그림 번호, 반투명?, V, N, UV, F)]."""
    parts = []
    for ni, nd in enumerate(vrm.j["nodes"]):
        if "mesh" not in nd: continue
        mesh = vrm.j["meshes"][nd["mesh"]]
        for pr in mesh["primitives"]:
            mat = vrm.j["materials"][pr["material"]]
            mname = mat["name"]
            if not (mname.endswith("_SKIN") or "_EYE" in mname or "Face" in mname): continue
            at = pr["attributes"]
            pos = vrm.acc(at["POSITION"]).astype(np.float64) * G
            nrm = vrm.acc(at["NORMAL"]).astype(np.float64) * G
            uv = vrm.acc(at["TEXCOORD_0"]).astype(np.float64)
            jn = vrm.acc(at["JOINTS_0"]).astype(np.int64)
            wt = vrm.acc(at["WEIGHTS_0"]).astype(np.float64)
            wt /= wt.sum(1, keepdims=True) + 1e-12
            F = vrm.acc(pr["indices"]).reshape(-1, 3).astype(np.int64)
            used = np.unique(F)
            remap = -np.ones(len(pos), np.int64); remap[used] = np.arange(len(used))
            pos, nrm, uv, jn, wt, F = pos[used], nrm[used], uv[used], jn[used], wt[used], remap[F]
            V, N = fit.apply(pos, nrm, jn, wt, nd["skin"])
            # 감는 방향: 면 방향이 정점 법선과 같도록
            fn = np.cross(V[F[:, 1]] - V[F[:, 0]], V[F[:, 2]] - V[F[:, 0]])
            if (np.einsum("ij,ij->i", fn, N[F].mean(1)) < 0).mean() > 0.5: F = F[:, [0, 2, 1]]
            tex = mat.get("pbrMetallicRoughness", {}).get("baseColorTexture", {}).get("index", -1)
            img = vrm.j["textures"][tex]["source"] if tex >= 0 else -1
            blend = mat.get("alphaMode", "OPAQUE") != "OPAQUE"
            parts.append((mname, img, blend, V, N, uv, F))
            names = [vrm.j["nodes"][i]["name"] for i in vrm.j["skins"][nd["skin"]]["joints"]]
            dom = np.array([names[j] for j in jn[np.arange(len(jn)), wt.argmax(1)]])
            TORSO_MASKS.append(np.isin(dom, ["J_Bip_C_Hips", "J_Bip_C_Spine", "J_Bip_C_Chest", "J_Bip_C_UpperChest"]))
            GROUPS.append(np.array([skin_group(n) for n in dom]))
    return parts


TORSO_MASKS = []  # load_skin 이 부분마다 채운다: 몸통 마디를 가장 많이 따르는 정점
GROUPS = []       # 정점마다 몸 부위 (trunk, head, arm_l, arm_r, leg_l, leg_r)


def skin_group(joint):
    m = re.match(r"J_\w+?_([LR])_(\w+)", joint)
    if m:
        S, k = m.groups()
        if re.match(r"(UpperArm|LowerArm|Hand|Index|Middle|Ring|Little|Thumb)", k): return "arm_" + S.lower()
        if re.match(r"(UpperLeg|LowerLeg|Foot|Toe|Skirt)", k): return "leg_" + S.lower()
        if k.startswith("FaceEye"): return "head"
        return "trunk"
    return "head" if "Head" in joint else "trunk"


def bone_group(bid):
    base = re.sub(r"_[lr]$", "", bid); side = bid[-1] if bid[-2:] in ("_l", "_r") else ""
    arm = ("humerus", "radius", "ulna", "scaphoid", "lunate", "triquetrum", "pisiform", "trapezium", "trapezoid",
           "capitate", "hamate", "metacarpal", "phalanx")
    leg = ("femur", "patella", "tibia", "fibula", "talus", "calcaneus", "navicular", "cuboid", "cuneiform", "metatarsal", "toe")
    head = ("occipital", "frontal", "parietal", "temporal", "sphenoid", "ethmoid", "vomer", "mandible", "maxilla", "nasal",
            "lacrimal", "zygomatic", "palatine", "concha", "malleus", "incus", "stapes")
    if base.startswith(arm): return ("arm_" + side,)
    if base.startswith(leg): return ("leg_" + side,)
    if base.startswith(head): return ("head",)
    if base == "hipbone": return ("trunk", "leg_" + side)
    if base in ("c1", "c2", "hyoid"): return ("trunk", "head")
    return ("trunk",)


# ── 자료에 없는 근육 채우기 ──────────────────────────────────────────────────
# BodyParts3D 4.0 에는 넓은등근·배곧은근·깨물근·관자근이 없다. 넓은 판 모양 근육은 피부 안쪽 면을,
# 턱 근육은 머리뼈 겉면을 본떠 두께를 준 판으로 만든다.

def shell(V, N, F, vmask, inset, thick):
    """정점 표시(vmask) 안의 면을 법선 반대쪽으로 inset 만큼 들인 판(두께 thick)으로 만든다 (닫힌 곡면)."""
    fm = vmask[F].all(1)
    if not fm.any(): return None
    F = F[fm]
    used = np.unique(F); remap = -np.ones(len(V), np.int64); remap[used] = np.arange(len(used))
    F = remap[F]; V = V[used]; N = N[used]
    outer = V - N * inset
    inner = V - N * (inset + thick)
    n = len(V)
    faces = [F, F[:, [0, 2, 1]] + n]
    edges = np.concatenate([F[:, [0, 1]], F[:, [1, 2]], F[:, [2, 0]]])
    key = np.sort(edges, 1)
    _, inv, cnt = np.unique(key, axis=0, return_inverse=True, return_counts=True)
    border = edges[cnt[inv.reshape(-1)] == 1]
    if len(border):
        a, b = border[:, 0], border[:, 1]
        faces.append(np.stack([b, a, a + n], 1)); faces.append(np.stack([b, a + n, b + n], 1))
    return np.concatenate([outer, inner]), np.concatenate(faces)


def vertex_normals(v, f):
    fn = np.cross(v[f[:, 1]] - v[f[:, 0]], v[f[:, 2]] - v[f[:, 0]])
    n = np.zeros_like(v)
    for k in range(3): np.add.at(n, f[:, k], fn)
    return n / (np.linalg.norm(n, axis=1, keepdims=True) + 1e-12)


def missing_muscles(parts, bm):
    out = {}
    body = [(p, m) for p, m in zip(parts, TORSO_MASKS) if p[0].endswith("_SKIN") and "Body" in p[0]]
    t7 = bm["t7"][0][:, 1].mean(); crest = bm["hipbone_r"][0][:, 1].max()
    pubis = bm["hipbone_r"][0][np.abs(bm["hipbone_r"][0][:, 0]) < 0.03][:, 1].max()
    xiph = bm["sternum"][0][:, 1].min()
    for side, sx in (("left", -1), ("right", 1)):
        lat, rect = [], []
        for (name, img, blend, V, N, uv, F), torso in body:
            x = V[:, 0] * sx
            # 넓은등근: 등과 옆구리, 엉덩뼈 능선 ~ 일곱째 등뼈, 옆으로 갈수록 겨드랑이까지 올라간다
            top = t7 + np.clip((x - 0.03) / 0.12, 0, 1) * 0.05
            m = torso & (x > 0.012) & (V[:, 1] > crest - 0.03) & (V[:, 1] < top) & (N[:, 2] < 0.35) & (x < 0.2)
            r = shell(V, N, F, m, 0.004, 0.006)
            if r: lat.append(r)
            # 배곧은근: 두덩뼈 ~ 칼돌기 위 (다섯째 갈비 연골), 가운데선에서 6cm
            m = torso & (x > 0.004) & (x < 0.06) & (V[:, 1] > pubis) & (V[:, 1] < xiph + 0.05) & (N[:, 2] > 0.45)
            r = shell(V, N, F, m, 0.004, 0.008)
            if r: rect.append(r)
        for nm, lst in (("latissimus dorsi", lat), ("rectus abdominis", rect)):
            if not lst: continue
            vs, fs, off = [], [], 0
            for v, f in lst: vs.append(v); fs.append(f + off); off += len(v)
            out[f"{side} {nm}"] = (np.concatenate(vs), np.concatenate(fs))
        # 관자근: 머리뼈 옆면 (광대활 위 ~ 관자선), 겉으로 2~6mm
        sk = [k for k in ("frontal", "parietal" + ("_l" if sx < 0 else "_r"), "temporal" + ("_l" if sx < 0 else "_r"), "sphenoid")]
        vs, fs, off = [], [], 0
        zy = bm["zygomatic" + ("_l" if sx < 0 else "_r")][0]
        arch = zy[:, 1].max() - 0.02
        for k in sk:
            v, f = bm[k]; n = vertex_normals(v, f)
            m = (v[:, 0] * sx > 0.03) & (n[:, 0] * sx > 0.45) & (v[:, 1] > arch) & (v[:, 1] < arch + 0.075) & (v[:, 2] > -0.05) & (v[:, 2] < 0.06)
            r = shell(v, -n, f, m, 0.002, 0.004)  # -n: 겉으로
            if r: vs.append(r[0]); fs.append(r[1] + off); off += len(r[0])
        if vs: out[f"{side} temporalis"] = (np.concatenate(vs), np.concatenate(fs))
        # 깨물근: 아래턱가지 바깥면 + 광대활 아랫면을 감싸는 덩어리
        from scipy.spatial import ConvexHull
        md = bm["mandible"][0]
        ram = md[(md[:, 0] * sx > 0.035) & (md[:, 2] < 0.05) & (md[:, 1] > md[:, 1].min() + 0.012)]
        zl = zy[(zy[:, 1] < zy[:, 1].min() + 0.012) & (zy[:, 2] < 0.065)]
        pts = np.concatenate([ram, zl])
        if len(pts) > 8:
            c = pts.mean(0)
            pts = pts + (pts - c) * 0.08 + np.array([sx * 0.004, 0, 0])
            h = ConvexHull(pts)
            f = h.simplices.copy()
            fn = np.cross(pts[f[:, 1]] - pts[f[:, 0]], pts[f[:, 2]] - pts[f[:, 0]])
            flip = ((pts[f].mean(1) - c) * fn).sum(1) < 0
            f[flip] = f[flip][:, [0, 2, 1]]
            u = np.unique(f); rm = -np.ones(len(pts), np.int64); rm[u] = np.arange(len(u))
            out[f"{side} masseter"] = (pts[u], rm[f])
    return out


# ── 피부 안팎 판정 ───────────────────────────────────────────────────────────

class Surface:
    """피부 곡면 위 촘촘한 점과 바깥 방향. 점이 피부 안쪽으로 얼마나 들어가 있는지(+) 잰다."""

    def __init__(self, parts, groups=None, want=None):
        from scipy.spatial import cKDTree
        pts, nrs = [], []
        for pi, (name, img, blend, V, N, uv, F) in enumerate(parts):
            if not name.endswith("_SKIN"): continue
            if want is not None:
                F = F[np.isin(groups[pi][F], want).all(1)]
                if not len(F): continue
            T = V[F]
            fn = np.cross(T[:, 1] - T[:, 0], T[:, 2] - T[:, 0]); area = np.linalg.norm(fn, axis=1)
            fn /= area[:, None] + 1e-12
            for a, b in ((1 / 3, 1 / 3), (0.6, 0.2), (0.2, 0.6), (0.2, 0.2), (0.0, 0.0), (1.0, 0.0), (0.0, 1.0), (0.5, 0.5), (0.5, 0.0), (0.0, 0.5)):
                pts.append(T[:, 0] * (1 - a - b) + T[:, 1] * a + T[:, 2] * b); nrs.append(fn)
        self.p = np.concatenate(pts); self.n = np.concatenate(nrs)
        self.tree = cKDTree(self.p)

    def depth(self, x, k=6):
        """피부 안쪽 깊이 (음수면 피부 밖)와 가장 가까운 피부 점, 바깥 방향."""
        d, i = self.tree.query(x, k=k)
        nn = self.n[i].mean(1); nn /= np.linalg.norm(nn, axis=1, keepdims=True) + 1e-12
        q = self.p[i[:, 0]]
        return ((q - x) * nn).sum(1), q, nn


def push_inside(v, surf, margin):
    """피부 밖(또는 너무 가까운) 정점을 피부 안쪽으로 민다."""
    dep, q, nn = surf.depth(v)
    bad = dep < margin
    v = v.copy()
    v[bad] = v[bad] + nn[bad] * (dep[bad] - margin)[:, None]
    return v, int(bad.sum())


def smooth_push(v, f, surf, margin, iters=3):
    """민 자리가 울퉁불퉁하지 않게 이웃 평균과 섞어 가며 몇 번 반복."""
    total = 0
    for _ in range(iters):
        v, n = push_inside(v, surf, margin)
        total = max(total, n)
        if n == 0: break
        acc = np.zeros_like(v); cnt = np.zeros(len(v))
        for a, b in ((0, 1), (1, 2), (2, 0)):
            np.add.at(acc, f[:, a], v[f[:, b]]); np.add.at(cnt, f[:, a], 1)
            np.add.at(acc, f[:, b], v[f[:, a]]); np.add.at(cnt, f[:, b], 1)
        avg = acc / np.maximum(cnt, 1)[:, None]
        dep, _, _ = surf.depth(v)
        near = dep < margin * 3
        v[near] = v[near] * 0.5 + avg[near] * 0.5
    v, n = push_inside(v, surf, margin)
    return v, total


def bone_margin(bid):
    """뼈 위 살 두께 (미터): 갈비·어깨뼈·척추 뒤는 근육이 두껍고, 빗장뼈·정강이·머리뼈는 얇다."""
    base = re.sub(r"_[lr]$", "", bid)
    if base.startswith("rib") or base == "scapula": return 0.009
    if base[0] in "tl" and base[1:].isdigit(): return 0.007
    if base == "hipbone": return -0.02   # 골반뼈는 피부를 밀어내지 않는다 (엉덩이 옆이 각지게 튀어나오지 않도록; 피부 층에서는 뼈가 안 보임)
    if base in ("sacrum", "femur", "humerus"): return 0.008
    if base in ("clavicle", "sternum", "tibia", "patella", "ulna"): return 0.0025
    return 0.003


GROUP_NAMES = ("trunk", "head", "arm_l", "arm_r", "leg_l", "leg_r")


def grouped_points(meshes, group_of):
    """부위 이름 → 그 부위에 드는 뼈 이름 목록."""
    out = {}
    for g in GROUP_NAMES:
        ks = [k for k in meshes if g in group_of(k)]
        if ks: out[g] = ks
    return out


def bone_reach(bid):
    """부풀림이 퍼지는 거리: 손·발·얼굴은 좁게, 몸통은 넓게."""
    g = bone_group(bid)[0]
    base = re.sub(r"_[lr]$", "", bid)
    if base.startswith(("metacarpal", "phalanx", "scaphoid", "lunate", "triquetrum", "pisiform", "trapez", "capitate", "hamate",
                        "toe", "metatarsal")): return 0.012
    if g == "head": return 0.025
    if g == "trunk": return 0.06
    return 0.035


def weld(parts):
    """피부 부분들의 정점을 위치로 묶는다 (부분 경계가 벌어지지 않게). (전체 위치, 부분별 전체 번호, 이웃 목록)."""
    allv = np.concatenate([p[3] for p in parts])
    key = np.round(allv / 2e-4).astype(np.int64)
    _, gid, = np.unique(key, axis=0, return_inverse=True)[:2]
    gid = gid.reshape(-1)
    ids, off = [], 0
    for p in parts:
        ids.append(gid[off:off + len(p[3])]); off += len(p[3])
    n = gid.max() + 1
    edges = []
    for p, g in zip(parts, ids):
        F = g[p[6]]
        edges += [F[:, [0, 1]], F[:, [1, 2]], F[:, [2, 0]]]
    e = np.concatenate(edges); e = np.concatenate([e, e[:, ::-1]])
    return n, ids, e


def inflate_over_bones(parts, bone_meshes, iters=5, smooth=12):
    """뼈 위 살이 모자란 곳: 같은 부위 피부를 법선 방향으로 부풀린다 (뼈는 진짜이므로 피부가 맞춘다).
    부풀림 양은 피부 전체에 걸쳐 이웃과 고르게 섞어 경계가 찢어지거나 울퉁불퉁하지 않게 한다."""
    from scipy.spatial import cKDTree
    out = [[n, i, b, V.copy(), N, uv, F] for n, i, b, V, N, uv, F in parts]
    skin_idx = [i for i, p in enumerate(out) if p[0].endswith("_SKIN") or "_EYE" in p[0] or "Face" in p[0]]
    n, ids, e = weld([out[i] for i in skin_idx])
    deg = np.bincount(e[:, 0], minlength=n).astype(np.float64)
    groups = GROUP_NAMES
    for it in range(iters):
        push = np.zeros(n)   # 전체 정점별 바깥으로 밀 양
        for g, keys in grouped_points(bone_meshes, bone_group).items():
            pts = np.concatenate([bone_meshes[k][0] for k in keys])
            marg = np.concatenate([np.full(len(bone_meshes[k][0]), bone_margin(k)) for k in keys])
            reach = np.concatenate([np.full(len(bone_meshes[k][0]), bone_reach(k)) for k in keys])
            surf = Surface([tuple(p) for p in out], GROUPS, [g])
            dep, q, nn = surf.depth(pts)
            bad = dep < marg
            if bad.sum() < 10: continue
            tree = cKDTree(pts[bad]); need = np.minimum((marg - dep)[bad], 0.03); rch = reach[bad]
            for si, pi in enumerate(skin_idx):
                sel = GROUPS[pi] == g
                if not sel.any(): continue
                d, i = tree.query(out[pi][3][sel], k=32, distance_upper_bound=0.06)
                ok = np.isfinite(d); i = np.where(ok, i, 0)
                t = 1 - np.clip(np.where(ok, d, 1.0) / rch[i], 0, 1)
                val = (need[i] * t * t * (3 - 2 * t)).max(1)
                gi = ids[si][sel]
                np.maximum.at(push, gi, val)
        if push.max() < 5e-4: break
        for _ in range(smooth):  # 이웃 평균과 섞되, 필요한 양보다 줄지는 않게
            avg = np.bincount(e[:, 0], weights=push[e[:, 1]], minlength=n) / np.maximum(deg, 1)
            push = np.maximum(push * 0.5 + avg * 0.5, push * 0.85)
        for si, pi in enumerate(skin_idx):
            out[pi][3] += out[pi][4] * push[ids[si]][:, None] * 0.7
    recompute_normals(out, skin_idx, ids, n)
    return [tuple(p) for p in out], int((push > 1e-4).sum())


def recompute_normals(out, skin_idx, ids, n, force_body=False):
    """피부 법선을 다시 (묶은 정점 기준이라 그림 경계에서도 매끈하다).
    force_body: 몸 피부는 옛 법선과 많이 달라도 새 법선으로 (접힌 곳에 옛 법선이 남으면 게임에서 얼룩진다)."""
    acc = np.zeros((n, 3))
    for si, pi in enumerate(skin_idx):
        V, F = out[pi][3], out[pi][6]
        if not out[pi][0].endswith("_SKIN"): continue
        fn = np.cross(V[F[:, 1]] - V[F[:, 0]], V[F[:, 2]] - V[F[:, 0]])
        for k in range(3): np.add.at(acc, ids[si][F[:, k]], fn)
    acc /= np.linalg.norm(acc, axis=1, keepdims=True) + 1e-12
    for si, pi in enumerate(skin_idx):
        if not out[pi][0].endswith("_SKIN"): continue
        nn = acc[ids[si]]
        ok = (nn * out[pi][4]).sum(1) > 0.2
        if force_body and "Body" in out[pi][0]: ok[:] = True
        out[pi][4] = np.where(ok[:, None], nn, out[pi][4])


def refine_feet(parts, cut_y, report=print):
    """붙인 발(자른 높이 아래)을 한 번 더 잘게 나눈다 (참고 발은 면이 굵어 뒤꿈치·발등이 각져 보인다)."""
    import torso_ref
    body = [i for i, p in enumerate(parts) if p[0].endswith("_SKIN") and "Body" in p[0]]
    meshes = [[parts[i][3], parts[i][4], parts[i][5], parts[i][6], GROUPS[i]] for i in body]
    sel = lambda V, G, F: (V[F][:, :, 1] < cut_y - 0.002).all(1)
    meshes = torso_ref.subdivide_all(meshes, sel)
    out = list(parts); n0 = sum(len(parts[i][6]) for i in body); n1 = 0
    for i, (V, N, UV, F, G) in zip(body, meshes):
        F = np.asarray(F, dtype=np.int64).reshape(-1, 3)
        p = parts[i]; out[i] = (p[0], p[1], p[2], V, N, UV, F); GROUPS[i] = G
        TORSO_MASKS[i] = (G == "trunk"); n1 += len(F)
    report("발 잘게 나누기: 몸 삼각형 %d → %d" % (n0, n1))
    return out


def round_heels(parts, cut_y, report=print):
    """뒤꿈치 둥글리기: 발 뒤쪽 아래 모서리를 발마다 단면 타원에 가깝게 끌어당기고 고르게 편다."""
    out = [list(p) for p in parts]
    idx = [i for i, p in enumerate(out) if p[0].endswith("_SKIN") and "Body" in p[0]]
    allv = np.concatenate([out[i][3] for i in idx])
    sole = allv[:, 1].min(); n = 0
    for s in (-1, 1):
        m = (allv[:, 1] < cut_y) & (allv[:, 0] * s > 0)
        if not m.any(): continue
        z0 = allv[m, 2].min()
        for i in idx:
            V = out[i][3].copy()
            k = (V[:, 1] < cut_y) & (V[:, 0] * s > 0)
            # 뒤꿈치: 뒤쪽 4cm, 바닥에서 4cm 위까지. 뒤 아래 모서리 정점을 둥근 모서리(반지름 2cm) 위로
            h = V[:, 1] - sole; b = V[:, 2] - z0
            w = k & (b < 0.04) & (h < 0.04)
            R = 0.02
            cy, cz = sole + R, z0 + R
            d = np.stack([V[:, 1] - cy, V[:, 2] - cz], 1)
            corner = w & (V[:, 1] < cy) & (V[:, 2] < cz)
            r = np.linalg.norm(d, axis=1) + 1e-9
            pull = np.clip(r - R, 0, None)
            t = np.where(corner, np.clip(pull / 0.01, 0, 1), 0)[:, None] * 0.8
            V[:, [1, 2]] -= d / r[:, None] * (pull[:, None] * t)
            n += int(corner.sum()); out[i][3] = V
    report("뒤꿈치 둥글리기: 정점 %d" % n)
    res = [tuple(p) for p in out]
    heel = lambda V: ((V[:, 1] < sole + 0.05) & (V[:, 1] < cut_y)).astype(float) * 0.6
    return smooth_region(res, heel, 8, taubin=True)


def carve_navel(parts, ny, R=0.011, depth=0.0055, report=print):
    """배꼽: 둘레를 한 번 더 잘게 나누고 세로로 긴 작은 오목을 판다 (애니메이션 그림체의 배꼽)."""
    import torso_ref
    body = [i for i, p in enumerate(parts) if p[0].endswith("_SKIN") and "Body" in p[0]]
    meshes = [[parts[i][3], parts[i][4], parts[i][5], parts[i][6], GROUPS[i]] for i in body]
    def near(V, G, F):
        c = V[F].mean(1)
        return (np.abs(c[:, 0]) < R * 2.2) & (np.abs(c[:, 1] - ny) < R * 2.8) & (c[:, 2] > 0)
    for _ in range(2): meshes = torso_ref.subdivide_all(meshes, near)
    out = list(parts); n = 0
    for i, (V, N, UV, F, G) in zip(body, meshes):
        V = V.copy()
        r = np.sqrt((V[:, 0] / 0.62) ** 2 + (V[:, 1] - ny) ** 2) / R   # 가로로 좁은 타원
        front = V[:, 2] > 0.03
        k = np.where((r < 1) & front, (1 - r ** 2) ** 2, 0.0)
        V -= N * (depth * k)[:, None]
        n += int((k > 0.05).sum())
        p = parts[i]; out[i] = (p[0], p[1], p[2], V, N, UV, F); GROUPS[i] = G
        TORSO_MASKS[i] = (G == "trunk")
    report("배꼽 오목: 정점 %d" % n)
    return out


def untangle(parts, ref_normals, rounds=30, report=print, keep=None):
    """접힌 곳 펴기: 면 방향이 원래(ref_normals: 부분마다 정점 법선)와 거꾸로 된 면 둘레를 고르게 펴서 겹침을 없앤다.
    부분들을 위치로 묶은 그물에서 움직인다 (그림 경계에서 갈라진 같은 점이 따로 움직여 틈이 생기지 않게)."""
    out = [list(p) for p in parts]
    idx = [pi for pi in range(len(out)) if pi in ref_normals and len(out[pi][6])]
    if not idx: return [tuple(p) for p in out]
    n, ids, e = weld([out[pi] for pi in idx])
    V = np.zeros((n, 3)); N0 = np.zeros((n, 3))
    for si, pi in enumerate(idx): V[ids[si]] = out[pi][3]; np.add.at(N0, ids[si], ref_normals[pi])
    F = np.concatenate([ids[si][out[pi][6]] for si, pi in enumerate(idx)])
    deg = np.bincount(e[:, 0], minlength=n).astype(float)
    fixed = keep(V) if keep is not None else np.zeros(n, bool)
    def bad_faces():
        fn = np.cross(V[F[:, 1]] - V[F[:, 0]], V[F[:, 2]] - V[F[:, 0]])
        return (fn * N0[F].sum(1)).sum(1) < 0
    first = int(bad_faces().sum())
    for r in range(rounds):
        bad = bad_faces()
        if not bad.any(): break
        m = np.zeros(n, bool); m[F[bad].ravel()] = True
        for _ in range(2):  # 둘레까지 넓힌다
            m2 = m.copy(); m2[e[:, 0][m[e[:, 1]]]] = True; m = m2
        m &= ~fixed  # 일부러 만든 오목한 곳(배꼽)은 그대로
        avg = np.stack([np.bincount(e[:, 0], weights=V[e[:, 1], k], minlength=n) for k in range(3)], 1) / np.maximum(deg, 1)[:, None]
        V[m] = V[m] * 0.4 + avg[m] * 0.6
    left = int(bad_faces().sum())
    for si, pi in enumerate(idx): out[pi][3] = V[ids[si]]
    report("접힌 면 펴기: 처음 거꾸로 된 면 %d, 남은 면 %d" % (first, left))
    return [tuple(p) for p in out]


def smooth_neck(parts, land, report=print):
    """목과 머리 이음: 뒤통수 아래가 잘록하게 조이고, 목 앞 위가 턱 아래로 턱(층)처럼 튀어나온다 → 목 윗부분을 고르게.
    얼굴 부분과 맞닿은 점은 붙잡아 틈이 생기지 않게 한다."""
    from scipy.spatial import cKDTree
    face = np.concatenate([p[3] for p in parts if p[0].endswith("_SKIN") and "Face" in p[0]])
    tree = cKDTree(face); y0 = land["neck"] + 0.065
    def w(V):
        d, _ = tree.query(V)
        band = np.clip(1 - np.abs(V[:, 1] - y0) / 0.05, 0, 1) * np.clip(1 - (np.abs(V[:, 0]) - 0.05) / 0.03, 0, 1)
        return band * np.clip((d - 0.003) / 0.01, 0, 1)
    parts = smooth_region(parts, w, iters=10)
    parts = smooth_region(parts, w, iters=30, taubin=True)
    report("목 이음 고르기")
    return parts


def keep_neck_round(parts, land, report=print):
    """목 윗부분이 아래보다 가늘어지지 않게: 고르게 펴기는 원통을 오그라뜨려 뒤통수 아래(머리와 몸 목의 이음)가
    옆·뒤에서 잘록해진다. 목 아래(ya) 단면의 방향별 반지름을 위로 이어, 그보다 안쪽에 있는 점만 바깥으로 민다
    (턱 아래 얼굴과 맞닿은 곳은 건드리지 않는다)."""
    from scipy.spatial import cKDTree
    out = [[n, i, b, V.copy(), N, uv, F] for n, i, b, V, N, uv, F in parts]
    idx = [i for i, p in enumerate(out) if p[0].endswith("_SKIN") and "Body" in p[0]]
    n, ids, e = weld([out[i] for i in idx])
    pos = np.zeros((n, 3))
    for si, pi in enumerate(idx): pos[ids[si]] = out[pi][3]
    face = np.concatenate([p[3] for p in parts if p[0].endswith("_SKIN") and "Face" in p[0]])
    ya = land["neck"] + 0.025; yb = land["neck"] + 0.1
    ring = pos[np.abs(pos[:, 1] - ya) < 0.004]
    cz = (ring[:, 2].max() + ring[:, 2].min()) / 2
    ang = lambda P: np.degrees(np.arctan2(P[:, 0], P[:, 2] - cz))
    rad = lambda P: np.hypot(P[:, 0], P[:, 2] - cz)
    bins = np.arange(-180, 181, 10.0); ra = np.zeros(len(bins))
    a0, r0 = ang(ring), rad(ring)
    for k, b in enumerate(bins):
        m = np.abs(((a0 - b + 180) % 360) - 180) < 10
        ra[k] = r0[m].max() if m.any() else 0
    band = (pos[:, 1] > ya) & (pos[:, 1] < yb)
    d, _ = cKDTree(face).query(pos)
    w = np.clip((pos[:, 1] - ya) / 0.01, 0, 1) * np.clip((yb - pos[:, 1]) / 0.015, 0, 1) * np.clip((d - 0.004) / 0.01, 0, 1) * band
    rt = np.interp(ang(pos), bins, ra)
    r = rad(pos); push = np.clip(rt - r, 0, None) * w
    dirv = np.stack([pos[:, 0], np.zeros(n), pos[:, 2] - cz], 1) / (r[:, None] + 1e-9)
    pos += dirv * push[:, None]
    for si, pi in enumerate(idx): out[pi][3] = pos[ids[si]]
    report("목 굵기 잇기: 민 정점 %d, 가장 많이 %.1fcm" % (int((push > 1e-4).sum()), push.max() * 100))
    res = [tuple(p) for p in out]
    return smooth_region(res, lambda V: np.clip(1 - np.abs(V[:, 1] - (ya + yb) / 2) / 0.05, 0, 1) * 0.5, iters=8, taubin=True)


def fix_folds(parts, rounds=120, ref_smooth=40, report=print, keep=None, rings=2):
    """남은 접힘 펴기: 지금 법선은 접힌 면에 끌려가 기준이 못 되므로, 그물을 크게 고르게 편 사본의 법선을 기준으로
    그와 거꾸로 된 면 둘레를 펴 나간다 (겨드랑이·사타구니 아래·목 이음처럼 깊게 접힌 곳)."""
    out = [list(p) for p in parts]
    idx = [i for i, p in enumerate(out) if p[0].endswith("_SKIN") and "Body" in p[0] and len(p[6])]
    n, ids, e = weld([out[i] for i in idx])
    V = np.zeros((n, 3))
    for si, pi in enumerate(idx): V[ids[si]] = out[pi][3]
    F = np.concatenate([ids[si][out[pi][6]] for si, pi in enumerate(idx)])
    deg = np.maximum(np.bincount(e[:, 0], minlength=n), 1)[:, None]
    lap = lambda X: np.stack([np.bincount(e[:, 0], weights=X[e[:, 1], k], minlength=n) for k in range(3)], 1) / deg
    S = V.copy()
    for _ in range(ref_smooth): S = S * 0.5 + lap(S) * 0.5
    fs = np.cross(S[F[:, 1]] - S[F[:, 0]], S[F[:, 2]] - S[F[:, 0]]); R = np.zeros((n, 3))
    for k in range(3): np.add.at(R, F[:, k], fs)
    fixed = keep(V) if keep is not None else np.zeros(n, bool)
    def bad():
        fn = np.cross(V[F[:, 1]] - V[F[:, 0]], V[F[:, 2]] - V[F[:, 0]])
        return (fn * R[F].sum(1)).sum(1) < 0
    first = int(bad().sum())
    for r in range(rounds):
        b = bad()
        if not b.any(): break
        m = np.zeros(n, bool); m[F[b].ravel()] = True
        for _ in range(rings):
            m2 = m.copy(); m2[e[:, 0][m[e[:, 1]]]] = True; m = m2
        m &= ~fixed
        V[m] = V[m] * 0.4 + lap(V)[m] * 0.6
    left = int(bad().sum())
    for si, pi in enumerate(idx): out[pi][3] = V[ids[si]]
    report("남은 접힘 펴기: 거꾸로 된 면 %d → %d" % (first, left))
    return [tuple(p) for p in out]


def clean_faces(parts, report=print):
    """넓이 없는 면(같은 점이 두 번 들어간 면)과 서로 거꾸로 겹친 면 쌍(두께 없는 지느러미)을 지운다.
    지느러미가 있으면 그 모서리에 면이 넷 달려 법선이 꺾이고 외곽선이 비친다 (가슴 아래·엉덩이 골·가랑이 끝)."""
    out = [list(p) for p in parts]
    idx = [i for i, p in enumerate(out) if p[0].endswith("_SKIN") and "Body" in p[0] and len(p[6])]
    n, ids, e = weld([out[i] for i in idx])
    allF = [(si, k, ids[si][out[pi][6][k]]) for si, pi in enumerate(idx) for k in range(len(out[pi][6]))]
    keys = {}
    for si, k, f in allF:
        keys.setdefault(tuple(sorted(f)), []).append((si, k, f))
    drop = {si: set() for si in range(len(idx))}; nd = nf = 0
    for key, L in keys.items():
        if len(set(key)) < 3:
            for si, k, f in L: drop[si].add(k); nd += 1
        elif len(L) > 1:
            for si, k, f in L: drop[si].add(k); nf += 1
    for si, pi in enumerate(idx):
        if drop[si]:
            keep = np.ones(len(out[pi][6]), bool); keep[list(drop[si])] = False; out[pi][6] = out[pi][6][keep]
    report("면 청소: 넓이 없는 면 %d, 겹친 면 %d 지움" % (nd, nf))
    return [tuple(p) for p in out]


def _groin(V, land):
    """사타구니·허벅지 윗부분 (허벅지와 골반이 맞닿는 접힘)."""
    y = V[:, 1]; c = land["crotch"]
    return np.clip(1 - np.abs(y - (c + 0.035)) / 0.06, 0, 1) * np.clip(1 - (np.abs(V[:, 0]) - 0.1) / 0.04, 0, 1)


def hide_groin_overlap(parts, land, m=0.004, report=print):
    """사타구니: 허벅지 안쪽 윗면이 골반 피부 앞으로 비어져 나온 곳을 골반 피부 뒤로 넣는다.
    밀 양을 이웃과 부드럽게 섞어(뾰족한 접힘 없이) 둘레까지 함께 민다."""
    c = land["crotch"]; x0, x1, y0, y1, h = -0.14, 0.14, c - 0.04, c + 0.1, 0.002
    nx, ny = int((x1 - x0) / h) + 1, int((y1 - y0) / h) + 1
    zf = np.full((nx, ny), -9.0)
    body = [i for i, p in enumerate(parts) if p[0].endswith("_SKIN") and "Body" in p[0]]
    for i in body:  # 몸통 면의 앞 깊이
        V, F = parts[i][3], parts[i][6]; T = V[F[(GROUPS[i][F] == "trunk").all(1)]]
        for a, b in [(u / 5, v / 5) for u in range(6) for v in range(6 - u)]:
            P = T[:, 0] * (1 - a - b) + T[:, 1] * a + T[:, 2] * b
            ix = np.round((P[:, 0] - x0) / h).astype(int); iy = np.round((P[:, 1] - y0) / h).astype(int)
            ok = (ix >= 0) & (ix < nx) & (iy >= 0) & (iy < ny)
            np.maximum.at(zf, (ix[ok], iy[ok]), P[ok, 2])
    out = [list(p) for p in parts]
    n, ids, e = weld([out[i] for i in body])
    pos = np.zeros((n, 3)); leg = np.zeros(n, bool)
    for si, i in enumerate(body):
        pos[ids[si]] = out[i][3]; leg[ids[si]] |= np.char.startswith(GROUPS[i].astype(str), "leg")
    ix = np.round((pos[:, 0] - x0) / h).astype(int); iy = np.round((pos[:, 1] - y0) / h).astype(int)
    ok = leg & (ix >= 0) & (ix < nx) & (iy >= 0) & (iy < ny) & (pos[:, 1] > c - 0.01)
    z = np.full(n, -9.0); z[ok] = zf[ix[ok], iy[ok]]
    push = np.where(ok & (z > -1), np.maximum(pos[:, 2] - (z - m), 0), 0)
    deg = np.bincount(e[:, 0], minlength=n).astype(float)
    for _ in range(25):
        avg = np.bincount(e[:, 0], weights=push[e[:, 1]], minlength=n) / np.maximum(deg, 1)
        push = np.maximum(push * 0.5 + avg * 0.5, push * 0.9) * leg
    pos[:, 2] -= push
    for si, i in enumerate(body): out[i][3] = pos[ids[si]]
    report("사타구니 겹침 숨김: 허벅지 정점 %d (가장 많이 민 양 %.1fmm)" % (int((push > 1e-4).sum()), push.max() * 1000))
    return [tuple(p) for p in out]


def fair_legs(parts, y_top, y_bot, sigma=0.045, report=print, sides=(("leg_l",), ("leg_r",)), clamp=0.15):
    """다리 굵기 고르기: 다리마다 높이·방향별 굵기를 높이 방향으로 부드럽게 이어, 무릎·정강이 고리 자국 없이 매끈하게 가늘어지게 한다."""
    body = [i for i, p in enumerate(parts) if p[0].endswith("_SKIN") and "Body" in p[0]]
    out = [list(p) for p in parts]
    for side in sides:
        pts = np.concatenate([out[i][3][np.isin(GROUPS[i], side)] for i in body])
        if len(pts) < 50: continue
        yb = np.arange(y_bot - 0.03, y_top + 0.03, 0.01)
        cx = np.array([pts[np.abs(pts[:, 1] - y) < 0.01][:, [0, 2]].mean(0) if (np.abs(pts[:, 1] - y) < 0.01).sum() > 3 else [np.nan, np.nan] for y in yb])
        ok = ~np.isnan(cx[:, 0])
        cx = np.stack([np.interp(yb, yb[ok], cx[ok, k]) for k in range(2)], 1)
        k = np.exp(-0.5 * (np.arange(-8, 9) * 0.01 / 0.03) ** 2); k /= k.sum()
        cx = np.stack([np.convolve(np.pad(cx[:, j], 8, mode="edge"), k, mode="valid") for j in range(2)], 1)
        def polar(P):
            c = np.stack([np.interp(P[:, 1], yb, cx[:, 0]), np.interp(P[:, 1], yb, cx[:, 1])], 1)
            d = P[:, [0, 2]] - c
            return c, d, np.linalg.norm(d, axis=1), np.arctan2(d[:, 1], d[:, 0])
        _, _, r, th = polar(pts)
        na = 24; ai = ((th + np.pi) / (2 * np.pi) * na).astype(int) % na
        yi = np.clip(((pts[:, 1] - yb[0]) / 0.01).astype(int), 0, len(yb) - 1)
        S = np.zeros((len(yb), na)); C = np.zeros((len(yb), na))
        np.add.at(S, (yi, ai), r); np.add.at(C, (yi, ai), 1)
        R = np.where(C > 0, S / np.maximum(C, 1), np.nan)
        for a in range(na):  # 빈 칸 채우기
            col = R[:, a]; m = ~np.isnan(col)
            R[:, a] = np.interp(np.arange(len(yb)), np.where(m)[0], col[m]) if m.any() else 0
        ks = np.exp(-0.5 * (np.arange(-12, 13) * 0.01 / sigma) ** 2); ks /= ks.sum()
        Rs = np.stack([np.convolve(np.pad(R[:, a], 12, mode="edge"), ks, mode="valid") for a in range(na)], 1)
        Rs = (Rs + np.roll(Rs, 1, 1) + np.roll(Rs, -1, 1)) / 3
        ratio = np.where(R > 1e-4, Rs / np.maximum(R, 1e-4), 1.0)
        for i in body:
            V = out[i][3].copy(); sel = np.isin(GROUPS[i], side)
            if not sel.any(): continue
            c, d, r_, t_ = polar(V[sel])
            fy = np.clip((V[sel, 1] - yb[0]) / 0.01 - 0.5, 0, len(yb) - 1.001)
            fa = (t_ + np.pi) / (2 * np.pi) * na - 0.5
            y0 = np.floor(fy).astype(int); a0 = np.floor(fa).astype(int)
            ty, ta = fy - y0, fa - a0
            y1 = np.minimum(y0 + 1, len(yb) - 1); a0m, a1m = a0 % na, (a0 + 1) % na
            f = (ratio[y0, a0m] * (1 - ty) * (1 - ta) + ratio[y1, a0m] * ty * (1 - ta)
                 + ratio[y0, a1m] * (1 - ty) * ta + ratio[y1, a1m] * ty * ta)
            w = np.clip((y_top - V[sel, 1]) / 0.04, 0, 1) * np.clip((V[sel, 1] - y_bot) / 0.03, 0, 1)
            f = 1 + (np.clip(f, 1 - clamp, 1 + clamp) - 1) * w
            V[sel, 0] = c[:, 0] + d[:, 0] * f; V[sel, 2] = c[:, 1] + d[:, 1] * f
            out[i][3] = V
    report("다리 굵기 고르기")
    return [tuple(p) for p in out]


def _underbust(V, land):
    """가슴 아래 접힘 (가슴 밑면과 배가 만나는 곳)."""
    x, y, z = V[:, 0], V[:, 1], V[:, 2]
    return np.clip(1 - np.abs(y - (land["bust"] - 0.065)) / 0.035, 0, 1) * (z > 0.02) * np.clip(1 - (np.abs(x) - 0.12) / 0.03, 0, 1) * 0.7


def _ring_bands(V, land):
    """뒤에서 보이는 가로 줄: 엉덩이 위쪽(허리 좁힘과 골반 부풀림이 만나는 곳)과 무릎 뒤 고리."""
    c = land["crotch"]
    hip = np.clip(1 - np.abs(V[:, 1] - (c + 0.096)) / 0.045, 0, 1) * np.clip(-V[:, 2] / 0.03 + 0.7, 0, 1)
    knee = np.clip(1 - np.abs(V[:, 1] - (c - 0.357)) / 0.04, 0, 1) * (np.abs(V[:, 0]) > 0.01)
    return np.maximum(hip, knee)


def _hip_points(V, land):
    """골반 앞 위 뼈끝(허리 옆 아래)에 남는 두 혹."""
    y0 = land["crotch"] + 0.16
    r = np.sqrt(((np.abs(V[:, 0]) - 0.125) / 0.07) ** 2 + ((V[:, 1] - y0) / 0.08) ** 2)
    return np.clip(1 - r, 0, 1) * np.clip(V[:, 2] / 0.02 + 0.5, 0, 1)


def symmetrize_region(parts, weight_fn, report=print):
    """좌우 맞추기: 표시된 곳의 점을 거울 쪽 가장 가까운 점과 평균 내 좌우 같은 모양으로 (메운 곳이 한쪽만 꺼져 보이지 않게)."""
    from scipy.spatial import cKDTree
    out = [[n, i, b, V.copy(), N, uv, F] for n, i, b, V, N, uv, F in parts]
    idx = [i for i, p in enumerate(out) if p[0].endswith("_SKIN") and "Body" in p[0]]
    n, ids, e = weld([out[i] for i in idx])
    pos = np.zeros((n, 3))
    for si, pi in enumerate(idx): pos[ids[si]] = out[pi][3]
    w = np.clip(weight_fn(pos), 0, 1); sel = np.where(w > 0.01)[0]
    tree = cKDTree(pos); mir = pos[sel] * [-1, 1, 1]
    d, j = tree.query(mir)
    ok = d < 0.03
    target = (pos[sel] + pos[j] * [-1, 1, 1]) / 2
    new = pos.copy(); new[sel[ok]] = pos[sel[ok]] + (target[ok] - pos[sel[ok]]) * w[sel[ok]][:, None]
    for si, pi in enumerate(idx): out[pi][3] = new[ids[si]]
    report("좌우 맞추기: 정점 %d (짝 찾음 %d)" % (len(sel), int(ok.sum())))
    return [tuple(p) for p in out]


def _cleavage(V, land):
    """가슴 사이 골: 두 가슴 안쪽이 맞닿아 위로 날카로운 접힘 줄이 생긴다 → 가운데 앞쪽을 고르게."""
    b = land["bust"]
    return (np.clip(1 - np.abs(V[:, 0]) / 0.06, 0, 1) * np.clip(1 - np.abs(V[:, 1] - (b + 0.04)) / 0.11, 0, 1)
            * np.clip(V[:, 2] / 0.03, 0, 1))


def round_cleavage(parts, land, W=0.05, lift=0.45, F0=0.3, report=print):
    """가슴 사이 골을 얕고 둥근 U 모양으로: 높이마다 골 바닥을 골 가장자리(가운데에서 W 떨어진 곳) 깊이 쪽으로 lift 만큼 올리고,
    가장자리까지 포물선(가운데 기울기 0)으로 잇는다. 골이 좁고 깊은 V 모양이면 한쪽 가슴 안쪽 면의 외곽선 껍질이 맞은쪽 면 밖으로
    비쳐 짧은 외곽선이 보였다. 올리기만 한다 (안쪽으로는 파지 않는다)."""
    out = [[n, i, b, V.copy(), N, uv, F] for n, i, b, V, N, uv, F in parts]
    idx = [i for i, p in enumerate(out) if p[0].endswith("_SKIN") and "Body" in p[0]]
    n, ids, e = weld([out[i] for i in idx])
    pos = np.zeros((n, 3))
    for si, pi in enumerate(idx): pos[ids[si]] = out[pi][3]
    b = land["bust"]; y0, y1 = b - 0.075, b + 0.1
    front = pos[:, 2] > 0.05
    ys = np.arange(y0, y1 + 1e-9, 0.005); ze = []; zf = []
    for y in ys:
        m = front & (np.abs(pos[:, 1] - y) < 0.004)
        edge = m & (np.abs(np.abs(pos[:, 0]) - W) < 0.005)
        mid = m & (np.abs(pos[:, 0]) < 0.005)
        ze.append(pos[edge, 2].mean() if edge.any() else np.nan); zf.append(pos[mid, 2].max() if mid.any() else np.nan)
    ze, zf = np.array(ze), np.array(zf); ok = ~np.isnan(ze) & ~np.isnan(zf)
    ze = np.interp(pos[:, 1], ys[ok], ze[ok]); zf = np.interp(pos[:, 1], ys[ok], zf[ok])
    floor = zf + lift * np.clip(ze - zf, 0, None)
    # 바닥 가운데 F0 비율은 가로로 평평하게: 포물선 바닥은 가운데 한 줄에서 법선이 좌우로 뒤집혀
    # (외곽선은 화면에서 법선 방향으로 일정 굵기만큼 미는 방식이라) 가운데 좁은 면이 뒤집혀 짧은 점으로 비친다
    u = np.clip((np.abs(pos[:, 0]) / W - F0) / (1 - F0), 0, 1)
    zt = floor + (ze - floor) * u ** 2
    wy = np.clip((pos[:, 1] - y0) / 0.03, 0, 1) * np.clip((y1 - pos[:, 1]) / 0.03, 0, 1)
    sel = front & (np.abs(pos[:, 0]) < W) & (pos[:, 1] > y0) & (pos[:, 1] < y1)
    dz = np.where(sel, np.clip(zt - pos[:, 2], 0, None) * wy, 0)
    pos[:, 2] += dz
    for si, pi in enumerate(idx): out[pi][3] = pos[ids[si]]
    report("가슴 골 둥글리기: 올린 정점 %d, 가장 많이 %.1fcm" % (int((dz > 1e-4).sum()), dz.max() * 100))
    res = [tuple(p) for p in out]
    blend = lambda V: _cleavage(V, land) * np.clip(1 - (np.abs(V[:, 0]) - W) / 0.02, 0, 1)
    res = smooth_region(res, blend, iters=15)
    res = smooth_region(res, blend, iters=20, taubin=True)
    # 가운데 선(좌우 그림이 만나는 이음): 복장뼈 위·가슴 아래 가운데에 1~2mm 짜리 지그재그 골·마루가 남아 짧은 줄로 보인다
    mid = lambda V: (np.clip(1 - np.abs(V[:, 0]) / 0.016, 0, 1) * np.clip(V[:, 2] / 0.03, 0, 1)
                     * np.clip(1 - np.abs(V[:, 1] - (b + 0.015)) / 0.11, 0, 1))
    return smooth_region(res, mid, iters=10, taubin=True)


def _design_regions(V, land, ankle, extra=False):
    """캐릭터 디자인처럼 매끈하게 펼 곳과 세기 (0~1)."""
    x, y, z = V[:, 0], V[:, 1], V[:, 2]
    def band(v, c, h): return np.clip(1 - np.abs(v - c) / h, 0, 1)
    under = band(y, land["bust"] - 0.06, 0.06) * (z > 0.0) * np.clip(1 - (np.abs(x) - 0.13) / 0.03, 0, 1)
    hips = band(y, (land["navel"] + land["crotch"]) / 2, 0.13) * np.clip((np.abs(x) - 0.05) / 0.05, 0, 1)
    groin = band(y, land["crotch"] + 0.03, 0.06) * np.clip(1 - (np.abs(x) - 0.1) / 0.04, 0, 1)
    legs = np.clip((land["crotch"] - 0.02 - y) / 0.05, 0, 1) * np.clip((y - (ankle - 0.03)) / 0.04, 0, 1)
    feet = np.clip((ankle + 0.05 - y) / 0.03, 0, 1) * 0.8
    if extra:  # 무릎·정강이·발목 고리 자국과 가슴 아래 주름은 한 번 더
        knee = np.clip((land["crotch"] - 0.25 - y) / 0.06, 0, 1) * np.clip((y - (ankle - 0.02)) / 0.03, 0, 1)
        return np.clip(np.maximum.reduce([knee, feet, under]), 0, 1)
    return np.clip(np.maximum.reduce([under, hips, groin * 0.8, legs, feet]), 0, 1)


def _zip_strip(th):
    """긴 띠 모양 구멍: 띠 양 끝(각이 가장 작은 점과 가장 큰 점)에서 고리를 두 줄로 나누고, 각을 따라 지퍼처럼 잇는다."""
    k = len(th); a = int(np.argmin(th)); b = int(np.argmax(th))
    def chain(s, e):
        out = [s]
        while out[-1] != e: out.append((out[-1] + 1) % k)
        return out
    A = chain(a, b); B = chain(b, a)[::-1]  # 둘 다 a → b 방향
    tris = []; i = j = 0
    while i < len(A) - 1 or j < len(B) - 1:
        if j >= len(B) - 1 or (i < len(A) - 1 and th[A[i + 1]] <= th[B[j + 1]]):
            tris.append([A[i], A[i + 1], B[j]]); i += 1
        else:
            tris.append([A[i], B[j + 1], B[j]]); j += 1
    return [t for t in tris if len(set(t)) == 3]


def _fill_slit(P, th):
    """긴 띠 모양 구멍을 격자로 메운다: 띠 양 끝에서 고리를 두 줄(A, B)로 나누고, 두 줄 사이에 줄을 여러 개 끼워
    (둘레 길이 비율로 맞춘 점) 줄끼리 잇는다. 각이 오르내려도 꼬이지 않는다. → (새 안쪽 점 위치, 삼각형; 번호는 고리 0..k-1, 새 점 k..)"""
    k = len(P); a = int(np.argmin(th)); b = int(np.argmax(th))
    def chain(s, e):
        out = [s]
        while out[-1] != e: out.append((out[-1] + 1) % k)
        return out
    A = chain(a, b); B = chain(b, a)[::-1]
    def param(C):
        l = np.linalg.norm(np.diff(P[C], axis=0), axis=1); c = np.concatenate([[0], np.cumsum(l)]); return c / max(c[-1], 1e-9)
    ta, tb = param(A), param(B)
    edge = np.median(np.linalg.norm(P - np.roll(P, 1, 0), axis=1))
    M = max(len(A), len(B))
    ts = np.linspace(0, 1, M)[1:-1]
    sa = np.stack([np.interp(ts, ta, P[A, d]) for d in range(3)], 1)
    sb = np.stack([np.interp(ts, tb, P[B, d]) for d in range(3)], 1)
    width = np.median(np.linalg.norm(sa - sb, axis=1))
    R = int(np.clip(np.ceil(width / max(edge, 1e-4)) - 1, 1, 12))  # 끼울 줄 수
    pts = []; rows = []
    for r in range(1, R + 1):
        f = r / (R + 1); row_pts = sa * (1 - f) + sb * f
        rows.append([a] + list(range(k + len(pts), k + len(pts) + len(ts))) + [b]); pts.extend(row_pts)
    tsr = np.concatenate([[0], ts, [1]])
    def zipc(C1, t1, C2, t2):
        tris = []; i = j = 0
        while i < len(C1) - 1 or j < len(C2) - 1:
            if j >= len(C2) - 1 or (i < len(C1) - 1 and t1[i + 1] <= t2[j + 1]):
                tris.append([C1[i], C1[i + 1], C2[j]]); i += 1
            else:
                tris.append([C1[i], C2[j + 1], C2[j]]); j += 1
        return tris
    tris = zipc(A, ta, rows[0], tsr)
    for r in range(R - 1): tris += zipc(rows[r], tsr, rows[r + 1], tsr)
    tris += zipc(rows[-1], tsr, B, tb)
    return np.array(pts).reshape(-1, 3), [t for t in tris if len(set(t)) == 3]


def _ear_clip(Q):
    """평면 다각형(점 차례대로) → 삼각형 번호 목록 (귀 자르기)."""
    idx = list(range(len(Q)))
    area = sum(Q[idx[j - 1], 0] * Q[idx[j], 1] - Q[idx[j], 0] * Q[idx[j - 1], 1] for j in range(len(idx)))
    sgn = 1 if area > 0 else -1
    def cross(o, a, b): return (Q[a, 0] - Q[o, 0]) * (Q[b, 1] - Q[o, 1]) - (Q[a, 1] - Q[o, 1]) * (Q[b, 0] - Q[o, 0])
    def inside(p, a, b, c):
        d1, d2, d3 = cross(a, b, p) * sgn, cross(b, c, p) * sgn, cross(c, a, p) * sgn
        return d1 > 0 and d2 > 0 and d3 > 0
    tris = []; guard = 0
    while len(idx) > 3 and guard < 20000:
        guard += 1; done = False
        for j in range(len(idx)):
            a, b, c = idx[j - 1], idx[j], idx[(j + 1) % len(idx)]
            if cross(a, b, c) * sgn <= 1e-12: continue
            if any(inside(p, a, b, c) for p in idx if p not in (a, b, c)): continue
            tris.append([a, b, c]); idx.pop(j); done = True; break
        if not done:  # 꼬인 곳: 가장 볼록한 곳을 억지로 자른다
            a, b, c = idx[-1], idx[0], idx[1]; tris.append([a, b, c]); idx.pop(0)
    if len(idx) == 3: tris.append(idx[:])
    return tris


def _trim_groin_rim(parts, land, rings=1, report=print):
    """사타구니 구멍 가장자리는 안쪽으로 말려 들어간 입술 모양이라, 그대로 메우면 접혀 톱니 줄이 보인다.
    가장자리에서 rings+1 줄의 면을 걷어내 구멍을 펼친 겉면까지 넓힌다."""
    c = land["crotch"]
    body = [i for i, p in enumerate(parts) if p[0].endswith("_SKIN") and "Body" in p[0]]
    allv = np.concatenate([parts[i][3] for i in body])
    gid = np.unique(np.round(allv / 2e-4).astype(np.int64), axis=0, return_inverse=True)[1].reshape(-1)
    n = gid.max() + 1; pos = np.zeros((n, 3)); off = 0; GF = []
    for i in body:
        g = gid[off:off + len(parts[i][3])]; off += len(parts[i][3]); pos[g] = parts[i][3]; GF.append(g[parts[i][6]])
    E = np.concatenate([np.concatenate([f[:, [0, 1]], f[:, [1, 2]], f[:, [2, 0]]]) for f in GF])
    key = np.sort(E, 1); u, cnt = np.unique(key, axis=0, return_counts=True)
    ob = u[cnt == 1].ravel()
    near = (np.abs(pos[:, 0]) < 0.08) & (np.abs(pos[:, 1] - c) < 0.2)
    m = np.zeros(n, bool); m[ob] = True; m &= near
    for _ in range(rings):
        m2 = m.copy(); m2[E[:, 1][m[E[:, 0]]]] = True; m2[E[:, 0][m[E[:, 1]]]] = True; m = m2 & near
    out = list(parts); cut = 0
    for i, f in zip(body, GF):
        kill = m[f].any(1); cut += int(kill.sum())
        p = parts[i]; out[i] = (p[0], p[1], p[2], p[3], p[4], p[5], p[6][~kill])
    report("사타구니 가장자리 걷기: 면 %d" % cut)
    return out


def fill_groin_holes(parts, land, report=print):
    """사타구니 구멍 메우기: 원래 몸은 속옷 아래(사타구니 접힘)에 구멍이 있어, 앞에서 보면 다리 안쪽 면이 비쳐 보인다.
    부분들을 위치로 묶어 열린 모서리 고리를 찾고, 사타구니 근처 고리를 가운데 점에서 부채꼴로 메운다."""
    parts = _trim_groin_rim(parts, land, report=report)
    c = land["crotch"]
    body = [i for i, p in enumerate(parts) if p[0].endswith("_SKIN") and "Body" in p[0]]
    allv = np.concatenate([parts[i][3] for i in body])
    gid = np.unique(np.round(allv / 2e-4).astype(np.int64), axis=0, return_inverse=True)[1].reshape(-1)
    n = gid.max() + 1; pos = np.zeros((n, 3)); nrm = np.zeros((n, 3)); uv = np.zeros((n, 2)); owner = np.zeros(n, int)
    off = 0; E = []
    for i in body:
        V, N, UV, F = parts[i][3], parts[i][4], parts[i][5], parts[i][6]
        g = gid[off:off + len(V)]; off += len(V)
        pos[g] = V; nrm[g] = N; uv[g] = UV; owner[g] = i
        E.append(g[np.concatenate([F[:, [0, 1]], F[:, [1, 2]], F[:, [2, 0]]])])
    E = np.concatenate(E)
    key = np.sort(E, 1); u, inv, cnt = np.unique(key, axis=0, return_inverse=True, return_counts=True)
    open_e = E[cnt[inv.reshape(-1)] == 1]          # 방향 있는 열린 모서리 (면을 감는 방향 그대로)
    nxt = {}
    for a, b in open_e: nxt.setdefault(b, []).append(a)  # 메울 면은 반대 방향으로 감는다
    seen = set(); loops = []
    for a, b in open_e:
        if (a, b) in seen: continue
        loop = [b]; cur = b; ok = False
        for _ in range(400):
            cand = nxt.get(cur, [])
            if not cand: break
            nx_ = cand[0]
            seen.add((nx_, cur))
            if nx_ == loop[0]: ok = True; break
            loop.append(nx_); cur = nx_
        if ok and len(loop) >= 3: loops.append(loop)
    out = [list(p) for p in parts]; filled = 0; ring_keys = set()
    for loop in loops:
        P = pos[loop]; ctr = P.mean(0)
        if os.environ.get("HOLE_DEBUG"): report("  고리 %d점 가운데 (%.3f, %.3f, %.3f) y범위 %.3f~%.3f" % (len(loop), *ctr, P[:, 1].min(), P[:, 1].max()))
        if not (abs(ctr[1] - c) < 0.2 and abs(ctr[0]) < 0.05 and len(loop) <= 200): continue
        # 사타구니를 앞→아래→뒤로 감는 띠: 가랑이 축(좌우 방향) 둘레 각으로 펴서 평면 다각형으로 만든 뒤 귀 자르기로 메운다
        yc, zc = P[:, 1].min() + 0.06, P[:, 2].mean()
        th = np.unwrap(np.arctan2(P[:, 2] - zc, -(P[:, 1] - yc)))
        inner, tris = _fill_slit(P, th)
        if not tris: continue
        i = np.bincount(owner[loop]).argmax()
        V, N, UV, F = out[i][3], out[i][4], out[i][5], out[i][6]
        base = len(V); k = len(loop) + len(inner)
        PP = np.vstack([P, inner])
        nf = np.array(tris) + base
        nn = np.vstack([nrm[loop], np.zeros((len(inner), 3))])
        fn = np.cross(PP[nf[:, 1] - base] - PP[nf[:, 0] - base], PP[nf[:, 2] - base] - PP[nf[:, 0] - base])
        # 면 방향: 조각 전체를 한 번에, 고리 점 법선과 견줘서 (면마다 따로 뒤집으면 이웃끼리 감김이 어긋나 접힌다)
        rim = (nf - base < len(loop)).all(1) | True
        if ((fn * nn[nf - base].sum(1)).sum(1) < 0).sum() * 2 > len(nf): nf = nf[:, [0, 2, 1]]
        ring_keys.update(map(tuple, np.round(P / 2e-4).astype(np.int64)))
        uvi = np.repeat(uv[loop].mean(0)[None], len(inner), 0)
        out[i][3] = np.vstack([V, PP]); out[i][4] = np.vstack([N, nn]); out[i][5] = np.vstack([UV, uv[loop], uvi]); out[i][6] = np.vstack([F, nf])
        GROUPS[i] = np.concatenate([GROUPS[i], np.array(["patch"] * k)])
        TORSO_MASKS[i] = np.concatenate([TORSO_MASKS[i], np.zeros(k, bool)])
        report("  사타구니 막: 안쪽 점 %d, 삼각형 %d" % (len(inner), len(nf)))
        filled += 1
    # 메운 조각을 잘게 나누고(두 번) 사타구니 둘레와 함께 고르게 편다
    import torso_ref
    meshes = [[out[i][3], out[i][4], out[i][5], out[i][6], GROUPS[i]] for i in body]
    # (격자로 메워 이미 촘촘해 더 나누지 않는다)
    for i, (V, N, UV, F, G) in zip(body, meshes):
        F = np.asarray(F, dtype=np.int64).reshape(-1, 3)
        free = (G == "patch") & ~np.array([tuple(k) in ring_keys for k in np.round(V / 2e-4).astype(np.int64)], bool)
        if free.any():  # 메운 막 안쪽 점을 가장자리 고정으로 오래 고르게 (얇은 막처럼 팽팽하게 → 접힘 없음)
            V = V.copy()
            e = np.concatenate([F[:, [0, 1]], F[:, [1, 2]], F[:, [2, 0]]]); e = np.concatenate([e, e[:, ::-1]])
            deg = np.maximum(np.bincount(e[:, 0], minlength=len(V)), 1)[:, None]
            for _ in range(150):
                avg = np.stack([np.bincount(e[:, 0], weights=V[e[:, 1], k], minlength=len(V)) for k in range(3)], 1) / deg
                V[free] = V[free] * 0.3 + avg[free] * 0.7
        if (G == "patch").any():  # 메운 곳 법선은 면에서 새로 (가장자리 옆벽 법선을 물려받으면 뒤 단계가 옆으로 밀어 날개처럼 접힌다)
            fn = np.cross(V[F[:, 1]] - V[F[:, 0]], V[F[:, 2]] - V[F[:, 0]]); acc = np.zeros_like(V)
            for k in range(3): np.add.at(acc, F[:, k], fn)
            acc /= np.linalg.norm(acc, axis=1, keepdims=True) + 1e-12
            N = N.copy(); pm = G == "patch"; N[pm] = acc[pm]
        out[i][3], out[i][4], out[i][5], out[i][6] = V, N, UV, F
        if os.environ.get("GROIN_DUMP") and free.any():
            import pickle; pickle.dump((V, F, G, free, land), open(os.environ["GROIN_DUMP"], "wb"))
        GROUPS[i] = np.where(G == "patch", "trunk", G); TORSO_MASKS[i] = GROUPS[i] == "trunk"
    out = smooth_region([tuple(p) for p in out], lambda V: _groin(V, land), iters=45)
    out = [list(p) for p in out]
    report("사타구니 구멍 메우기: 고리 %d개 (열린 고리 전체 %d)" % (filled, len(loops)))
    return [tuple(p) for p in out]


def tuck_groin(parts, land, report=print):
    """사타구니 접힘: 허벅지 윗면 중 위를 향한 조각(앞에서 보면 렌즈 모양으로 드러나는 곳)을 몸통 접힘선까지 내려 접어 넣는다."""
    c = land["crotch"]
    body = [i for i, p in enumerate(parts) if p[0].endswith("_SKIN") and "Body" in p[0]]
    out = [list(p) for p in parts]
    n, ids, e = weld([out[i] for i in body])
    pos = np.zeros((n, 3)); nrm = np.zeros((n, 3)); leg = np.zeros(n, bool); trunk = np.zeros(n, bool)
    for si, i in enumerate(body):
        pos[ids[si]] = out[i][3]; nrm[ids[si]] = out[i][4]
        g = GROUPS[i].astype(str); leg[ids[si]] |= np.char.startswith(g, "leg"); trunk[ids[si]] |= g == "trunk"
    # 다시 계산한 법선 (위를 향하는지 보려고)
    acc = np.zeros((n, 3))
    for si, i in enumerate(body):
        V, F = out[i][3], out[i][6]; fn = np.cross(V[F[:, 1]] - V[F[:, 0]], V[F[:, 2]] - V[F[:, 0]])
        for k in range(3): np.add.at(acc, ids[si][F[:, k]], fn)
    acc /= np.linalg.norm(acc, axis=1, keepdims=True) + 1e-12
    box = leg & (np.abs(pos[:, 0]) > 0.012) & (np.abs(pos[:, 0]) < 0.13) & (pos[:, 1] > c - 0.01) & (pos[:, 1] < c + 0.07) & (pos[:, 2] > -0.02)
    up = box & (acc[:, 1] > 0.3)
    # 몸통 접힘선 높이: x 마다 몸통 앞쪽 정점의 가장 낮은 y
    tx = pos[trunk & (pos[:, 2] > -0.02) & (pos[:, 1] < c + 0.1)]
    xs = np.linspace(-0.14, 0.14, 57); line = np.full(len(xs), np.nan)
    for k, x in enumerate(xs):
        m = np.abs(tx[:, 0] - x) < 0.006
        if m.any(): line[k] = tx[m, 1].min()
    ok = ~np.isnan(line); line = np.interp(xs, xs[ok], line[ok])
    target = np.interp(pos[:, 0], xs, line) - 0.002
    moved = up & (pos[:, 1] > target)
    pos[moved, 1] = target[moved]
    deg = np.bincount(e[:, 0], minlength=n).astype(float)
    near = box.copy()
    for _ in range(6):
        avg = np.stack([np.bincount(e[:, 0], weights=pos[e[:, 1], k], minlength=n) for k in range(3)], 1) / np.maximum(deg, 1)[:, None]
        pos[near & ~moved] = pos[near & ~moved] * 0.6 + avg[near & ~moved] * 0.4
    for si, i in enumerate(body): out[i][3] = pos[ids[si]]
    report("사타구니 접어 넣기: 허벅지 윗면 정점 %d" % int(moved.sum()))
    return [tuple(p) for p in out]


def smooth_region(parts, weight_fn, iters=10, taubin=False, lam=0.5, mu=-0.53):
    """몸 피부 중 weight_fn(정점) 이 큰 곳만 고르게 (부분을 묶은 그물에서)."""
    out = [[n, i, b, V.copy(), N, uv, F] for n, i, b, V, N, uv, F in parts]
    idx = [i for i, p in enumerate(out) if p[0].endswith("_SKIN") and "Body" in p[0]]
    n, ids, e = weld([out[i] for i in idx])
    pos = np.zeros((n, 3)); wt = np.zeros(n)
    for si, pi in enumerate(idx): pos[ids[si]] = out[pi][3]
    wt = np.clip(weight_fn(pos), 0, 1) * (1.0 if taubin else 0.8)
    deg = np.bincount(e[:, 0], minlength=n).astype(np.float64)
    for _ in range(iters):
        for f in ((lam, mu) if taubin else (1.0,)):
            avg = np.stack([np.bincount(e[:, 0], weights=pos[e[:, 1], k], minlength=n) for k in range(3)], 1) / np.maximum(deg, 1)[:, None]
            pos += (avg - pos) * (wt * f)[:, None]
    for si, pi in enumerate(idx): out[pi][3] = pos[ids[si]]
    return [tuple(p) for p in out]


def smooth_skin(parts, iters=10, lam=0.5, mu=-0.53, force_body=False):
    """몸 피부를 고르게 다듬는다 (토빈 다듬기: 부피를 거의 유지하며 주름·골·모서리를 편다). 머리·얼굴은 그대로."""
    out = [[n, i, b, V.copy(), N, uv, F] for n, i, b, V, N, uv, F in parts]
    skin_idx = [i for i, p in enumerate(out) if p[0].endswith("_SKIN") or "_EYE" in p[0] or "Face" in p[0]]
    n, ids, e = weld([out[i] for i in skin_idx])
    pos = np.zeros((n, 3)); free = np.zeros(n, bool)
    for si, pi in enumerate(skin_idx):
        pos[ids[si]] = out[pi][3]
        if out[pi][0].endswith("_SKIN"): free[ids[si]] |= GROUPS[pi] != "head"
    for si, pi in enumerate(skin_idx):  # 머리 쪽 정점은 붙잡아 둔다
        if not out[pi][0].endswith("_SKIN"): free[ids[si]] = False
    for si, pi in enumerate(skin_idx):
        free[ids[si][GROUPS[pi] == "head"]] = False
    deg = np.bincount(e[:, 0], minlength=n).astype(np.float64)
    for _ in range(iters):
        for f in (lam, mu):
            avg = np.stack([np.bincount(e[:, 0], weights=pos[e[:, 1], k], minlength=n) for k in range(3)], 1) / np.maximum(deg, 1)[:, None]
            pos[free] += f * (avg[free] - pos[free])
    for si, pi in enumerate(skin_idx):
        out[pi][3] = pos[ids[si]]
    recompute_normals(out, skin_idx, ids, n, force_body)
    return [tuple(p) for p in out]


# ── 쓰기 ────────────────────────────────────────────────────────────────────

def png_bytes(vrm, img, size):
    """그림을 줄여 PNG 바이트로 (자료 파일 안에 넣는다: 저장소의 큰 파일 저장소를 쓰지 않으려고)."""
    from PIL import Image
    im = Image.open(io.BytesIO(vrm.image(img)))
    im.load()
    if vrm.j["images"][img]["name"].endswith("Body_00"):  # 몸 그림의 속옷·양말을 지운다 (인형처럼 매끈하게)
        from skin_paint import strip
        im, _ = strip(im)
    if max(im.size) > size:
        im = im.resize((size, size * im.size[1] // im.size[0]), Image.LANCZOS)
    buf = io.BytesIO()
    im.save(buf, "PNG", optimize=True)
    return buf.getvalue()


def _stage_dump(parts, tag):
    d = os.environ.get("STAGE_DUMP")
    if d:
        import pickle; pickle.dump(parts, open(os.path.join(d, tag + ".pkl"), "wb"))


def main():
    if len(sys.argv) < 7:
        print(__doc__); return 1
    part_dir, part_elem, isa_dir, isa_elem, skel_path, vrm_path = sys.argv[1:7]
    skel = json.load(open(skel_path, encoding="utf-8"))
    raw = load_bones(part_dir, load_elem(part_elem), skel["bones"])
    origin, s = frame(raw)
    # 뼈에 쓴 것과 같은 애니메이션 비율 변형 (변형 전 뼈 위치로 만든다)
    from proportion import Warp
    warp = Warp({k: (v - origin) * s for k, (v, f) in raw.items()})
    del raw
    B, J = read_pose()
    bone_meshes = read_bone_meshes()

    muscles = load_muscles(isa_dir, isa_elem, origin, s)
    muscles = {k: (warp(v), f) for k, (v, f) in muscles.items()}
    print("근육 %d개 (조각 합침), 삼각형 %d개" % (len(muscles), sum(len(f) for _, f in muscles.values())))

    vrm = VRM(vrm_path)
    radial = json.loads(os.environ.get("BODY_RADIAL", "{}")) or RADIAL
    fit = SkinFit(vrm, B, J, radial, landmarks(vrm, bone_meshes))
    parts = load_skin(vrm, fit)

    # 미소녀 허리: 몸통 피부를 허리 높이에서 더 조인다 (뼈·근육은 proportion.py 의 허리 배율)
    from proportion import WAIST_Y, WAIST_H, _bump
    def waist_width():
        xs = np.concatenate([p[3][(GROUPS[i] == "trunk") & (np.abs(p[3][:, 1] - WAIST_Y) < 0.012), 0]
                             for i, p in enumerate(parts) if p[0].endswith("_SKIN")])
        return xs.max() - xs.min()
    w0 = waist_width()
    for i, p in enumerate(parts):
        V = p[3]; t = (GROUPS[i] == "trunk")
        k = _bump(V[:, 1], WAIST_Y, WAIST_H * 1.25) * t
        V[:, 0] *= 1 + (SKIN_WAIST[0] - 1) * k
        V[:, 2] = 0.0 + (V[:, 2] - 0.0) * (1 + (SKIN_WAIST[1] - 1) * k)
        # 골반 너비: 마디 굵기 대신 높이에 따라 부드럽게 부풀린다 (몸통·허벅지 윗부분 함께, 팔·머리 제외)
        body_g = np.isin(GROUPS[i], ["trunk", "leg_l", "leg_r"])
        kh = _bump(V[:, 1], SKIN_HIP_Y, SKIN_HIP_H) * body_g
        V[:, 0] *= 1 + (SKIN_HIP - 1) * kh
        # 뱃살: 배 앞쪽만 몸 가운데(앞뒤) 쪽으로 BELLY 배 (옆모습에서 배가 나와 보이지 않게)
        kb = _bump(V[:, 1], 0.97, 0.14) * t * (V[:, 2] > BELLY_ZC)
        V[:, 2] = np.where(kb > 0, BELLY_ZC + (V[:, 2] - BELLY_ZC) * (1 + (BELLY - 1) * kb), V[:, 2])

    # 뼈가 튀어나온 곳은 피부를 부풀림 (머리뼈·무릎·팔꿈치 등)
    bone_pts = np.concatenate([v for k, (v, f) in bone_meshes.items()])
    _stage_dump(parts, "0_fit")
    parts, moved = inflate_over_bones(parts, bone_meshes)
    _stage_dump(parts, "1_infl")
    parts = smooth_skin(parts)

    # 몸 전체를 더 잘게: 큰 면(가장 긴 모서리가 REFINE_EDGE 보다 긴 것)을 넷으로 나누고(이웃 면도 맞춰 나눠 틈 없이),
    # 고르게 다듬어 각진 면을 둥글린다. 머리·얼굴은 그대로 (얼굴 그림 부분과 정점이 맞물려 있으므로).
    import torso_ref
    body = [i for i, p in enumerate(parts) if p[0].endswith("_SKIN") and "Body" in p[0]]
    meshes = [[parts[i][3], parts[i][4], parts[i][5], parts[i][6], GROUPS[i]] for i in body]
    # 얼굴 부분과 맞닿은 정점(목 위 이음)은 건드리지 않는다: 그 모서리를 나누면 얼굴 쪽과 틈이 생긴다
    face_keys = set(map(tuple, np.round(np.concatenate([p[3] for p in parts if "Face" in p[0] or "_EYE" in p[0]]) / 2e-4).astype(np.int64)))
    def big(V, G, F):
        e = np.stack([np.linalg.norm(V[F[:, a]] - V[F[:, b]], axis=1) for a, b in ((0, 1), (1, 2), (2, 0))], 1).max(1)
        seam = np.array([tuple(k) in face_keys for k in np.round(V / 2e-4).astype(np.int64)])
        return (e > REFINE_EDGE) & (G[F] != "head").all(1) & ~seam[F].any(1)
    before = sum(len(m[3]) for m in meshes)
    for _ in range(REFINE_PASSES): meshes = torso_ref.subdivide_all(meshes, big)
    for i, (V, N, UV, F, G) in zip(body, meshes):
        p = parts[i]; parts[i] = (p[0], p[1], p[2], V, N, UV, F); GROUPS[i] = G
        TORSO_MASKS[i] = np.isin(np.arange(len(V)), []) if False else (G == "trunk")
    ref_n = {i: parts[i][4].copy() for i in body}
    parts = smooth_skin(parts, iters=REFINE_SMOOTH)
    parts = untangle(parts, ref_n)
    _stage_dump(parts, "2_refine")
    print("몸 잘게 나누기: 몸 피부 삼각형 %d → %d" % (before, sum(len(m[3]) for m in meshes)))

    # 몸통 다듬기: 메이크휴먼 여성 몸(CC0)의 가슴·배꼽·윗몸 모양을 참고 (자료가 있을 때만)
    mh_data = os.environ.get("MH_DATA") or (sys.argv[7] if len(sys.argv) > 7 else None)
    if mh_data and os.path.isdir(mh_data):
        import torso_ref
        body = [(i, p) for i, p in enumerate(parts) if p[0].endswith("_SKIN") and "Body" in p[0]]
        trunk = np.concatenate([p[3][GROUPS[i] == "trunk"] for i, p in body])
        mid = trunk[np.abs(trunk[:, 0]) < 0.012]
        nav = None
        for i, p in body:
            d = np.linalg.norm(p[5] - np.array(NAVEL_UV), axis=1)
            if d.min() < 0.02 and (nav is None or d.min() < nav[0]): nav = (d.min(), p[3][d.argmin()])
        land = {"crotch": mid[:, 1].min(), "navel": nav[1][1] if nav else 0.98,
                "bust": trunk[np.argmax(trunk[:, 2]), 1],
                "shoulder": (J["scapula_l>humerus_l"][1] + J["scapula_r>humerus_r"][1]) / 2, "neck": J["t1>c7"][1]}
        sx = (abs(J["scapula_l>humerus_l"][0]) + abs(J["scapula_r>humerus_r"][0])) / 2
        parts, newg = torso_ref.transfer(parts, GROUPS, mh_data, land, sx, levels=0)
        GROUPS[:] = newg
        _stage_dump(parts, "3_mh")
        for i, p in enumerate(parts):  # 잘게 나눈 부분은 몸통 표시도 새로
            if len(TORSO_MASKS[i]) != len(p[3]): TORSO_MASKS[i] = (GROUPS[i] == "trunk") & (p[3][:, 1] < land["shoulder"])
        navel = np.array([0.0, land["navel"], 0.0])
        parts = carve_navel(parts, land["navel"])
        parts = untangle(parts, {i: parts[i][4] for i, _ in body},
                         keep=lambda V: (np.abs(V[:, 1] - navel[1]) < 0.03) & (np.abs(V[:, 0]) < 0.03) & (V[:, 2] > 0))
        parts = fill_groin_holes(parts, land)
        _stage_dump(parts, "a_fill")
        # 발: 메이크휴먼 발 모양으로 (양말 모양 덩어리 대신)
        ankle = (J["tibia_l>talus_l"][1] + J["tibia_r>talus_r"][1]) / 2
        parts = torso_ref.transfer_feet(parts, GROUPS, mh_data, ankle)
        _stage_dump(parts, "b_feet")
        # 표시된 곳(가슴 아래, 허리~골반 옆선, 사타구니, 무릎·정강이·발목)을 고르게: 부피를 지키는 토빈 다듬기를 곳마다 세기 다르게
        parts = smooth_region(parts, lambda V: _design_regions(V, land, ankle), iters=30, taubin=True)
        _stage_dump(parts, "c_des")
        parts = smooth_region(parts, lambda V: _design_regions(V, land, ankle, extra=True), iters=50, taubin=True)
        _stage_dump(parts, "d_des2")
        parts = fair_legs(parts, land["crotch"] - 0.05, ankle - 0.025)
        _stage_dump(parts, "e_fair")
        parts = smooth_region(parts, lambda V: _underbust(V, land), iters=25)
        parts = smooth_region(parts, lambda V: _cleavage(V, land), iters=40)
        parts = round_cleavage(parts, land)
        parts = symmetrize_region(parts, lambda V: np.clip(_groin(V, land) * 1.5, 0, 1))
        parts = smooth_region(parts, lambda V: _groin(V, land), iters=25)
        parts = smooth_region(parts, lambda V: _groin(V, land), iters=25, taubin=True)
        parts = smooth_region(parts, lambda V: _hip_points(V, land), iters=30)
        parts = smooth_region(parts, lambda V: _hip_points(V, land), iters=20, taubin=True)
        parts = smooth_region(parts, lambda V: _ring_bands(V, land), iters=12)
        parts = smooth_region(parts, lambda V: _ring_bands(V, land), iters=30, taubin=True)
        parts = smooth_region(parts, lambda V: _design_regions(V, land, ankle, extra=True), iters=15, taubin=True)
        _stage_dump(parts, "f_ub")
        parts = untangle(parts, {i: parts[i][4] for i, _ in body},
                         keep=lambda V: (np.abs(V[:, 1] - navel[1]) < 0.03) & (np.abs(V[:, 0]) < 0.03) & (V[:, 2] > 0))
        _stage_dump(parts, "g_unt")
        # 발: 발가락이 있는 메이크휴먼 발로 바꿔 붙인다
        parts, GROUPS[:] = torso_ref.replace_feet(parts, list(GROUPS), mh_data, ankle)
        for i, p in enumerate(parts):
            if len(TORSO_MASKS[i]) != len(p[3]): TORSO_MASKS[i] = GROUPS[i] == "trunk"
        cut_y = ankle + 0.03  # 이음매 띠를 고르게 (발목 위아래)
        seam = lambda V: np.clip(1 - np.abs(V[:, 1] - cut_y) / 0.035, 0, 1) * (V[:, 1] < cut_y + 0.05)
        parts = smooth_region(parts, seam, 25, taubin=True)
        seam2 = lambda V: np.clip(1 - np.abs(V[:, 1] - cut_y) / 0.05, 0, 1) * (V[:, 1] < cut_y + 0.06)
        parts = smooth_region(parts, seam2, 8)  # 이음매 주름 펴기
        parts = refine_feet(parts, cut_y)
        foot = lambda V: np.clip((cut_y - 0.01 - V[:, 1]) / 0.02, 0, 1) * 0.5  # 발 자체 각진 면 다듬기
        parts = smooth_region(parts, foot, 10, taubin=True)
        parts = round_heels(parts, cut_y)
        tip = lambda V: np.clip(1 - np.linalg.norm((V - [0, land["crotch"] + 0.01, 0.0]) / [0.03, 0.03, 0.06], axis=1), 0, 1)
        parts = smooth_region(parts, tip, iters=20)  # 가랑이 맨 아래 끝의 작은 꼬집힘
        parts = smooth_neck(parts, land)
        parts = keep_neck_round(parts, land)
        knee = lambda V: np.clip(1 - np.abs(V[:, 1] - (land["crotch"] - 0.357)) / 0.07, 0, 1) * (np.abs(V[:, 0]) > 0.01)
        parts = smooth_region(parts, knee, iters=30)  # 무릎 뒤 꺾임(뒤쪽 윤곽이 한 높이에서 꺾이는 곳)을 넓게 편다
        parts = smooth_region(parts, knee, iters=20, taubin=True)
        # 무릎 뒤 오금에 남는 약한 고리(면 크기가 고르지 않은 띠): 뒤쪽 좁은 띠만 한 번 더
        pit = lambda V: (np.clip(1 - np.abs(V[:, 1] - (land["crotch"] - 0.352)) / 0.03, 0, 1) * (np.abs(V[:, 0]) > 0.01)
                         * np.clip(-(V[:, 2] - 0.0) / 0.02, 0, 1))
        parts = smooth_region(parts, pit, iters=20)
        parts = smooth_region(parts, pit, iters=40, taubin=True)
        # 엉덩이 골 아래 끝과 가랑이 아래(회음)가 만나는 곳의 꼬집힘: 넓게 고르게 편다
        peri = lambda V: np.clip(1 - np.linalg.norm((V - [0, land["crotch"] + 0.03, -0.05]) / [0.03, 0.035, 0.04], axis=1), 0, 1)
        parts = smooth_region(parts, peri, iters=40)
        parts = smooth_region(parts, peri, iters=20, taubin=True)
        parts = smooth_region(parts, tip, iters=20)
        parts = clean_faces(parts)
        parts = fix_folds(parts, rounds=200, rings=3, keep=lambda V: (np.abs(V[:, 1] - navel[1]) < 0.03) & (np.abs(V[:, 0]) < 0.03) & (V[:, 2] > 0))
        parts = smooth_skin(parts, iters=0, force_body=True)
        if os.environ.get("BODY_DUMP"):
            import pickle; pickle.dump((parts, GROUPS, land), open(os.environ["BODY_DUMP"], "wb"))
        parts = smooth_skin(parts, iters=0, force_body=True)  # 법선만 다시
    print("허리 폭 %.1fcm → %.1fcm" % (w0 * 100, waist_width() * 100))
    surf = Surface(parts)
    dep, _, _ = surf.depth(bone_pts)
    print("피부 부풀림 정점 %d, 아직 밖에 있는 뼈 정점 %d / %d" % (moved, int((dep < 0).sum()), len(bone_pts)))

    # 자료에 없는 근육 (넓은등근·배곧은근·관자근·깨물근)
    extra = missing_muscles(parts, bone_meshes)
    for k, (v, f) in extra.items():
        muscles[k] = decimate(v, f, 900)
    print("채운 근육:", ", ".join(sorted(extra)))

    # 근육은 피부 안으로
    pushed = 0
    for k, (v, f) in list(muscles.items()):
        v2, n = smooth_push(v, f, surf, SKIN_MARGIN)
        muscles[k] = (v2, f); pushed += n
    print("피부 안으로 민 근육 정점 %d" % pushed)

    os.makedirs(OUT_DIR, exist_ok=True)
    images, pngs = {}, {}
    for name, img, blend, V, N, uv, F in parts:
        if img < 0 or img in images: continue
        base = vrm.j["images"][img]["name"].replace("F00_000_00_", "").replace("F00_001_01_", "")
        fn = "BodySkin_" + re.sub(r"[^A-Za-z0-9_]", "", base)
        size = 1024 if "Body" in base or base.startswith("Face_00") else 512
        images[img] = fn
        pngs[fn] = png_bytes(vrm, img, size)

    tri_m = tri_s = 0
    with open(OUT_BYTES, "wb") as out:
        out.write(b"DCBD")
        out.write(struct.pack("<i", len(muscles)))
        for name, (v, f) in muscles.items():
            nb = name.encode(); out.write(struct.pack("<i", len(nb))); out.write(nb)
            out.write(struct.pack("<ii", len(v), f.size))
            out.write(v.astype("<f4").tobytes())
            out.write(f.astype("<u2").reshape(-1).tobytes())
            tri_m += len(f)
        out.write(struct.pack("<i", len(parts)))
        for name, img, blend, V, N, uv, F in parts:
            for t in (name, images.get(img, "")):
                tb = t.encode(); out.write(struct.pack("<i", len(tb))); out.write(tb)
            out.write(struct.pack("<iii", 1 if blend else 0, len(V), F.size))
            out.write(V.astype("<f4").tobytes()); out.write(N.astype("<f4").tobytes())
            uv2 = uv.copy(); uv2[:, 1] = 1 - uv2[:, 1]
            out.write(uv2.astype("<f4").tobytes())
            out.write(F.astype("<u2").reshape(-1).tobytes())
            tri_s += len(F)
        out.write(struct.pack("<i", len(pngs)))
        for fn, data in pngs.items():
            tb = fn.encode(); out.write(struct.pack("<i", len(tb))); out.write(tb)
            out.write(struct.pack("<i", len(data))); out.write(data)

    lines = ["// 자동 생성 파일 (ETC/Tools/body_import.py). 직접 고치지 마세요.",
             "namespace Dollcov.Core.Anatomy", "{",
             "    /// <summary>해부 모형(근육·피부) 자료 요약.</summary>",
             "    public static class HumanBodyInfo", "    {",
             "        public const int MuscleCount = %d;" % len(muscles),
             "        public const int MuscleTriangles = %d;" % tri_m,
             "        public const int SkinTriangles = %d;" % tri_s,
             "    }", "}", ""]
    open(OUT_CS, "w", encoding="utf-8").write("\n".join(lines))
    print("근육 %d개 · 삼각형 %d, 피부 부분 %d개 · 삼각형 %d, 파일 %.1fMB" %
          (len(muscles), tri_m, len(parts), tri_s, os.path.getsize(OUT_BYTES) / 1e6))
    return 0


# 마디별 굵기 배율 (뼈 방향과 직각인 두 방향). 실제 뼈대가 기본 몸보다 어깨·골반이 커서 피부를 조금 넓힌다.
RADIAL = {"Hips": [1.24, 1.0], "Spine": [1.2, 0.95], "Chest": [1.152, 0.936], "UpperChest": [1.179, 0.945], "Neck": [1.03, 1.03],
          "Shoulder": [0.936, 0.936], "UpperArm": [0.882, 0.882], "LowerArm": [0.846, 0.846], "Hand": [0.9, 0.9], "Finger": [0.9, 0.9],
          "UpperLeg": [0.94, 0.94], "LowerLeg": [0.88, 0.86], "Foot": [1.0, 1.0], "Head": [1.12, 1.2], "Bust": 1.89}
# 상체(가슴·어깨·팔·손) 굵기는 proportion.UPPER_S(0.9) 를 곱한 값이다.
BELLY, BELLY_ZC = 0.9, -0.02
NAVEL_UV = (0.4995, 0.408)
REFINE_EDGE, REFINE_SMOOTH, REFINE_PASSES = 0.0105, 8, 2  # 몸 잘게 나누기: 이보다 긴 모서리가 있는 면을 나눔, 다듬기 횟수  # 몸 그림의 배꼽 자리 (그림 좌표)  # 뱃살 배율, 기준 깊이
SKIN_WAIST = (1.26, 1.0)
SKIN_HIP, SKIN_HIP_Y, SKIN_HIP_H = 1.16, 0.84, 0.17  # 골반 너비 배율과 가운데 높이·반폭  # 허리 높이 몸통 피부 추가 배율 (가로, 앞뒤)

if __name__ == "__main__":
    sys.exit(main())
