#!/usr/bin/env python3
"""실제 사람 뼈 모형(BodyParts3D)을 게임 뼈대로 가져오는 도구.

자료: BodyParts3D, (c) The Database Center for Life Science, CC Attribution 4.0 International
      https://dbarchive.biosciencedbc.jp/en/bodyparts3d/
      (partof_BP3D_4.0_obj_99.zip, partof_element_parts.txt)

하는 일
  1. 게임 뼈 206개를 BodyParts3D 부위 이름과 짝짓는다 (없는 것: 귓속뼈 6, 꼬리뼈 1 → 게임 쪽 코드 모양을 쓴다).
  2. 부위를 이루는 OBJ 조각을 합치고, 좌표를 게임 기준으로 바꾼다
     (밀리미터 → 미터, 위 = y, 앞 = z, 몸 오른쪽 = x, 발바닥 = 0, 키는 게임 기준 키에 맞춤).
  3. 뼈마다 삼각형 수 예산에 맞게 정점 묶기(복셀 군집)로 줄인다.
  4. 관절 위치를 실제로 맞닿는 자리에서 계산한다 (부모 뼈와 가장 가까운 면의 가운데).
  5. 결과를 씀:
       GAME/Assets/Art/Bones/Resources/HumanBones.bytes     (뼈 곡면 전체, 이진)
       GAME/Assets/Systems/Rules/Anatomy/HumanSkeletonPose.cs (뼈 시작·끝점, 굵기, 관절 위치)

사용법
  python3 ETC/Tools/bone_import.py <OBJ 폴더> <partof_element_parts.txt> <skeleton.json>
  skeleton.json 은 게임 뼈·관절 목록 (Dollcov.Core 의 HumanSkeleton 을 JSON 으로 쓴 것).
"""
import json, os, struct, sys
import numpy as np

ROOT = os.path.join(os.path.dirname(os.path.abspath(__file__)), "..", "..")
OUT_BYTES = os.path.join(ROOT, "GAME", "Assets", "Art", "Bones", "Resources", "HumanBones.bytes")
OUT_CS = os.path.join(ROOT, "GAME", "Assets", "Systems", "Rules", "Anatomy", "HumanSkeletonPose.cs")
GAME_HEIGHT = 1.62  # 정수리 높이 (미터)

ORD = ["first", "second", "third", "fourth", "fifth", "sixth", "seventh", "eighth", "ninth", "tenth", "eleventh", "twelfth"]
FINGER = {1: "thumb", 2: "index finger", 3: "middle finger", 4: "ring finger", 5: "little finger"}
TOE = {1: "big toe", 2: "second toe", 3: "third toe", 4: "fourth toe", 5: "little toe"}
CARPAL = {"scaphoid": "scaphoid", "lunate": "lunate", "triquetrum": "triquetral", "pisiform": "pisiform",
          "trapezium": "trapezium", "trapezoid": "trapezoid", "capitate": "capitate", "hamate": "hamate"}


def bp_name(bid):
    """게임 뼈 이름표 → BodyParts3D 부위 이름 (없으면 None)."""
    side = None
    base = bid
    if bid.endswith("_l"): side, base = "left", bid[:-2]
    elif bid.endswith("_r"): side, base = "right", bid[:-2]
    fixed = {"sacrum": "sacrum", "occipital": "occipital bone", "frontal": "frontal bone", "sphenoid": "sphenoid bone",
             "ethmoid": "ethmoid", "vomer": "vomer", "mandible": "mandible", "hyoid": "hyoid bone", "sternum": "sternum",
             "c1": "atlas", "c2": "axis"}
    if base in fixed: return fixed[base]
    if base in ("coccyx", "malleus", "incus", "stapes"): return None
    if base[0] in "ltc" and base[1:].isdigit():
        n = int(base[1:])
        kind = {"l": "lumbar", "t": "thoracic", "c": "cervical"}[base[0]]
        return f"{ORD[n - 1]} {kind} vertebra"
    if base.startswith("rib"): return f"{side} {ORD[int(base[3:]) - 1]} rib"
    simple = {"parietal": "parietal bone", "temporal": "temporal bone", "maxilla": "maxilla", "nasal": "nasal bone",
              "lacrimal": "lacrimal bone", "zygomatic": "zygomatic bone", "palatine": "palatine bone", "concha": "inferior nasal concha",
              "clavicle": "clavicle", "scapula": "scapula", "humerus": "humerus", "ulna": "ulna", "radius": "radius",
              "hipbone": "hip bone", "femur": "femur", "patella": "patella", "tibia": "tibia", "fibula": "fibula",
              "talus": "talus", "calcaneus": "calcaneus", "cuboid": "cuboid bone", "cuneiform1": "medial cuneiform bone",
              "cuneiform2": "intermediate cuneiform bone", "cuneiform3": "lateral cuneiform bone"}
    if base in simple: return f"{side} {simple[base]}"
    if base in CARPAL: return f"{side} {CARPAL[base]}"
    if base == "navicular": return f"navicular bone of {side} foot"
    if base.startswith("metacarpal"): return f"{side} {ORD[int(base[10:]) - 1]} metacarpal bone"
    if base.startswith("metatarsal"): return f"{side} {ORD[int(base[10:]) - 1]} metatarsal bone"
    if base.startswith("phalanx") or base.startswith("toe"):
        digit, seg = base.replace("phalanx", "").replace("toe", "").split("_")
        digit, seg = int(digit), int(seg)
        segs = ["proximal", "distal"] if digit == 1 else ["proximal", "middle", "distal"]
        where = FINGER[digit] if base.startswith("phalanx") else TOE[digit]
        return f"{segs[seg - 1]} phalanx of {side} {where}"
    return None


def load_obj(path):
    vs, fs = [], []
    with open(path) as f:
        for line in f:
            if line.startswith("v "):
                vs.append([float(x) for x in line.split()[1:4]])
            elif line.startswith("f "):
                idx = [int(p.split("/")[0]) - 1 for p in line.split()[1:]]
                for k in range(1, len(idx) - 1):
                    fs.append([idx[0], idx[k], idx[k + 1]])
    return np.array(vs, dtype=np.float64), np.array(fs, dtype=np.int64)


def to_game(v):
    """BodyParts3D (mm, z 위, -y 앞, -x 몸 오른쪽) → 게임 (m, y 위, z 앞, x 몸 오른쪽). 거울 변환이라 면 방향도 뒤집는다."""
    return np.stack([-v[:, 0], v[:, 2], -v[:, 1]], axis=1) * 0.001


def decimate(v, f, budget):
    """정점 묶기: 격자 칸마다 정점을 하나로 합친다. 삼각형이 예산 이하가 될 때까지 칸을 키운다."""
    if len(f) <= budget: return v, f
    diag = np.linalg.norm(v.max(0) - v.min(0))
    cell = diag / 120.0
    for _ in range(40):
        key = np.floor((v - v.min(0)) / cell).astype(np.int64)
        uniq, inv = np.unique(key, axis=0, return_inverse=True)
        inv = inv.reshape(-1)
        nv = np.zeros((len(uniq), 3))
        np.add.at(nv, inv, v)
        cnt = np.bincount(inv, minlength=len(uniq))[:, None]
        nv /= cnt
        nf = inv[f]
        ok = (nf[:, 0] != nf[:, 1]) & (nf[:, 1] != nf[:, 2]) & (nf[:, 0] != nf[:, 2])
        nf = nf[ok]
        _, first = np.unique(np.sort(nf, axis=1), axis=0, return_index=True)
        nf = nf[np.sort(first)]  # 겹친 삼각형 제거 (감는 방향은 유지)
        if len(nf) <= budget:
            used = np.unique(nf)
            remap = -np.ones(len(nv), dtype=np.int64)
            remap[used] = np.arange(len(used))
            return nv[used], remap[nf]
        cell *= 1.18
    return v, f


def closest(a, b):
    """두 점 묶음 사이 가장 가까운 거리와 a 쪽 접촉 영역 가운데, b 쪽 가장 가까운 점."""
    best = (1e9, None, None)
    da_all = np.full(len(a), 1e9)
    for i in range(0, len(a), 512):
        chunk = a[i:i + 512]
        d = np.linalg.norm(chunk[:, None, :] - b[None, :, :], axis=2)
        da_all[i:i + 512] = d.min(1)
        j = np.argmin(d)
        r, c = divmod(j, d.shape[1])
        if d[r, c] < best[0]: best = (d[r, c], chunk[r], b[c])
    near = a[da_all <= best[0] + 0.004]
    return best[0], near.mean(0), best[2]


def load_elem(elem_path):
    """부위 이름 → OBJ 조각 이름 목록."""
    elem = {}
    for line in open(elem_path, encoding="utf-8").read().splitlines()[1:]:
        _, n, fj = line.split("\t")
        elem.setdefault(n, []).append(fj)
    return elem


def load_part(obj_dir, files):
    """OBJ 조각들을 합쳐 게임 축(아직 원래 크기)으로 바꾼다."""
    vs, fs, off = [], [], 0
    for fj in files:
        v, f = load_obj(os.path.join(obj_dir, fj + ".obj"))
        vs.append(v); fs.append(f + off); off += len(v)
    return to_game(np.concatenate(vs)), np.concatenate(fs)[:, [0, 2, 1]]


def load_bones(obj_dir, elem, bones):
    raw = {}
    for b in bones:
        name = bp_name(b["id"])
        if name is None or name not in elem: continue
        raw[b["id"]] = load_part(obj_dir, elem[name])
    return raw


def frame(raw):
    """키 맞추기: 발바닥 = 0, 정수리 = GAME_HEIGHT. (원점, 배율)을 돌려준다. 근육·피부도 같은 값을 쓴다."""
    allv = np.concatenate([v for v, _ in raw.values()])
    lo, hi = allv[:, 1].min(), allv[:, 1].max()
    s = GAME_HEIGHT / (hi - lo)
    cx = (allv[:, 0].max() + allv[:, 0].min()) * 0.5
    spine = np.concatenate([raw[k][0] for k in raw if k[0] in "tl" and k[1:].isdigit()])
    cz = spine[:, 2].mean() + 0.03 / s
    return np.array([cx, lo, cz]), s


def main():
    if len(sys.argv) < 4:
        print(__doc__); return 1
    obj_dir, elem_path, skel_path = sys.argv[1:4]
    elem = load_elem(elem_path)
    skel = json.load(open(skel_path, encoding="utf-8"))
    bones = skel["bones"]

    raw = load_bones(obj_dir, elem, bones)
    origin, s = frame(raw)
    meshes = {}
    for k, (v, f) in raw.items():
        v = (v - origin) * s
        diag = np.linalg.norm(v.max(0) - v.min(0))
        budget = int(np.clip(diag * 10000, 300, 3500))
        meshes[k] = decimate(v, f, budget)

    # 애니메이션 비율: 어깨·가슴통을 좁힌다 (ETC/Tools/proportion.py, 근육·피부도 같은 변형)
    from proportion import Warp, arm_side
    warp = Warp({k: v for k, (v, f) in meshes.items()})
    meshes = {k: (warp(v, arm_side(k) or "trunk"), f) for k, (v, f) in meshes.items()}

    # 관절 위치와 뼈 시작·끝점
    joints = {}
    for j in skel["joints"]:
        p, c = j["parent"], j["child"]
        if p in meshes and c in meshes:
            d, near_c, near_p = closest(meshes[c][0], meshes[p][0])
            joints[p + ">" + c] = (near_c + near_p) * 0.5 if d < 0.01 else near_c
    pose = {}
    for b in bones:
        bid = b["id"]
        if bid not in meshes: continue
        v = meshes[bid][0]
        key = (b["parent"] or "") + ">" + bid
        if key in joints: head = joints[key]
        else:  # 뿌리(엉치뼈): 위쪽 끝의 가운데
            top = v[v[:, 1] >= np.percentile(v[:, 1], 92)]
            head = top.mean(0)
        far = v[np.argmax(np.linalg.norm(v - head, axis=1))]
        axis = far - head
        L = np.linalg.norm(axis)
        if L > 1e-6:
            t = ((v - head) @ axis) / (L * L)
            radial = np.linalg.norm(v - head - np.outer(t, axis), axis=1)
            width = float(max(0.0015, np.median(radial) * 0.8))
        else:
            width = 0.003
        pose[bid] = (head, far, width)
    # 자료에 없는 뼈: 꼬리뼈는 엉치뼈 아래 끝, 귓속뼈는 관자뼈 속
    if "sacrum" in meshes:
        sv = meshes["sacrum"][0]
        tip = sv[np.argmin(sv[:, 1])]
        pose["coccyx"] = (tip, tip + np.array([0, -0.028, 0.012]), 0.007)
        joints["sacrum>coccyx"] = tip
    for side, sx in (("_l", -1), ("_r", 1)):
        tv = meshes.get("temporal" + side, (None,))[0]
        if tv is None: continue
        c = tv.mean(0) + np.array([-sx * 0.012, -0.004, 0.0])
        for n, (bid, dx) in enumerate((("malleus", 0.0), ("incus", -0.003), ("stapes", -0.006))):
            h = c + np.array([sx * dx, 0, 0])
            pose[bid + side] = (h, h + np.array([0, -0.004, 0.001]), 0.0012)
        joints["temporal" + side + ">malleus" + side] = pose["malleus" + side][0]
        joints["malleus" + side + ">incus" + side] = pose["incus" + side][0]
        joints["incus" + side + ">stapes" + side] = pose["stapes" + side][0]

    # 이진 파일
    os.makedirs(os.path.dirname(OUT_BYTES), exist_ok=True)
    tri_total = 0
    with open(OUT_BYTES, "wb") as out:
        out.write(b"DCBN")
        out.write(struct.pack("<i", len(meshes)))
        for bid, (v, f) in meshes.items():
            idb = bid.encode("utf-8")
            out.write(struct.pack("<i", len(idb))); out.write(idb)
            out.write(struct.pack("<ii", len(v), f.size))
            out.write(v.astype("<f4").tobytes())
            out.write(f.astype("<u2" if len(v) < 65536 else "<u4").reshape(-1).tobytes())
            tri_total += len(f)

    def V(p): return "new V3(%.5ff, %.5ff, %.5ff)" % (p[0], p[1], p[2])
    lines = ["// 자동 생성 파일 (ETC/Tools/bone_import.py). 직접 고치지 마세요.",
             "// 자료: BodyParts3D, (c) The Database Center for Life Science, CC Attribution 4.0 International",
             "using System.Collections.Generic;", "", "namespace Dollcov.Core.Anatomy", "{",
             "    /// <summary>실제 뼈 모형에서 계산한 뼈 시작·끝점, 굵기, 관절 위치 (게임 기준 좌표, 미터).</summary>",
             "    public static class HumanSkeletonPose", "    {",
             "        public static readonly Dictionary<string, (V3 head, V3 tail, float width)> Bones = new Dictionary<string, (V3, V3, float)>",
             "        {"]
    for bid, (h, t, w) in pose.items():
        lines.append('            ["%s"] = (%s, %s, %.5ff),' % (bid, V(h), V(t), w))
    lines += ["        };", "",
              "        /// <summary>\"부모>자식\" → 관절 위치.</summary>",
              "        public static readonly Dictionary<string, V3> Joints = new Dictionary<string, V3>", "        {"]
    for k, p in joints.items():
        lines.append('            ["%s"] = %s,' % (k, V(p)))
    lines += ["        };", "",
              "        /// <summary>실제 모형으로 만든 뼈 수 / 전체 삼각형 수.</summary>",
              "        public const int RealBoneCount = %d;" % len(meshes),
              "        public const int Triangles = %d;" % tri_total,
              "    }", "}", ""]
    open(OUT_CS, "w", encoding="utf-8").write("\n".join(lines))
    print("실제 모형 뼈 %d개, 삼각형 %d개, 파일 %.1fMB" % (len(meshes), tri_total, os.path.getsize(OUT_BYTES) / 1e6))
    missing = [b["id"] for b in bones if b["id"] not in meshes]
    print("자료에 없는 뼈 (코드 모양 사용):", ", ".join(missing))
    return 0


if __name__ == "__main__":
    sys.exit(main())
