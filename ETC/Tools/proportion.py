#!/usr/bin/env python3
"""애니메이션 비율 맞추기: 실제 사람 뼈대의 어깨·가슴통을 좁힌다 (뼈·근육·피부가 같은 변형을 쓴다).

  몸통(갈비·복장·빗장·어깨뼈·척추 가슴 부분)은 높이에 따라 가로·앞뒤를 줄이고,
  팔(위팔뼈부터 손끝까지)은 모양을 그대로 둔 채 어깨관절이 옮겨 간 만큼 통째로 옮긴다.
  골반 아래와 머리는 그대로다. 몸통과 팔 사이(겨드랑이·어깨세모근)는 가까운 뼈 비율로 섞는다.
"""
import re
import numpy as np

SX = 0.84   # 가슴 높이 가로 배율
SZ = 0.92   # 가슴 높이 앞뒤 배율
ZC = 0.02   # 앞뒤로 줄일 때 기준 (가슴우리 가운데 깊이)
Y0, Y1 = 0.97, 1.08   # 이 높이부터 줄이기 시작해서 Y1 에서 다 줄인다 (허리 → 가슴)
Y2, Y3 = 1.37, 1.45   # 목에서 다시 원래대로

ARM = ("humerus", "radius", "ulna", "scaphoid", "lunate", "triquetrum", "pisiform", "trapezium", "trapezoid",
       "capitate", "hamate", "metacarpal", "phalanx")


def _ramp(y, a, b):
    t = np.clip((y - a) / (b - a), 0, 1)
    return t * t * (3 - 2 * t)


def amount(y):
    """높이별 줄이는 정도 (0 = 그대로, 1 = 다 줄임)."""
    return _ramp(y, Y0, Y1) * (1 - _ramp(y, Y2, Y3))


def trunk(p):
    a = amount(p[:, 1])[:, None]
    sx = 1 + (SX - 1) * a
    sz = 1 + (SZ - 1) * a
    q = p.copy()
    q[:, 0:1] = p[:, 0:1] * sx
    q[:, 2:3] = ZC + (p[:, 2:3] - ZC) * sz
    return q


def arm_side(bid):
    base = re.sub(r"_[lr]$", "", bid)
    if base.startswith(ARM): return bid[-1]
    return None


class Warp:
    """bones: 뼈 이름 → 정점 (변형 전, 게임 좌표)."""

    def __init__(self, bones):
        from scipy.spatial import cKDTree
        pts, lab = [], []
        for k, v in bones.items():
            v = v[:: max(1, len(v) // 400)]
            s = arm_side(k)
            pts.append(v); lab.append(np.full(len(v), {"l": 1, "r": 2}.get(s, 0)))
        self.pts = np.concatenate(pts); self.lab = np.concatenate(lab)
        self.tree = cKDTree(self.pts)
        # 어깨관절: 위팔뼈 머리 (위쪽 끝 무리의 가운데)
        self.delta = {}
        for side, code in (("l", 1), ("r", 2)):
            h = bones.get("humerus_" + side)
            if h is None: self.delta[code] = np.zeros(3); continue
            top = h[h[:, 1] >= np.percentile(h[:, 1], 95)].mean(0)
            self.delta[code] = trunk(top[None])[0] - top

    def __call__(self, p, label=None):
        """label: 'l'/'r' = 그 쪽 팔 뼈로 통째 이동, 'trunk' = 몸통 변형만, None = 가까운 뼈로 판단해 섞는다 (근육)."""
        p = np.asarray(p, dtype=np.float64)
        q = trunk(p)
        if label == "trunk": return q
        if label in ("l", "r"):
            return p + self.delta[1 if label == "l" else 2]
        d, i = self.tree.query(p, k=24)
        lab = self.lab[i]
        for code in (1, 2):
            w = (lab == code).mean(1)[:, None]
            w = w * w * (3 - 2 * w)
            q = q * (1 - w) + (p + self.delta[code]) * w
        return q
