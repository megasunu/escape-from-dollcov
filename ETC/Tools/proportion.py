#!/usr/bin/env python3
"""애니메이션 비율 맞추기: 실제 사람 뼈대의 어깨·가슴통을 좁힌다 (뼈·근육·피부가 같은 변형을 쓴다).

  몸통(갈비·복장·빗장·어깨뼈·척추 가슴 부분)은 높이에 따라 가로·앞뒤를 줄이고,
  팔(위팔뼈부터 손끝까지)은 모양을 그대로 둔 채 어깨관절이 옮겨 간 만큼 통째로 옮긴다.
  골반 아래와 머리는 그대로다. 몸통과 팔 사이(겨드랑이·어깨세모근)는 가까운 뼈 비율로 섞는다.
"""
import re
import numpy as np

SX = 0.8    # 가슴 높이 가로 배율
SZ = 0.92   # 가슴 높이 앞뒤 배율
ZC = 0.02   # 앞뒤로 줄일 때 기준 (가슴우리 가운데 깊이)
Y0, Y1 = 0.97, 1.08   # 이 높이부터 줄이기 시작해서 Y1 에서 다 줄인다 (허리 → 가슴)
Y2, Y3 = 1.37, 1.45   # 목에서 다시 원래대로

# 미소녀 체형: 잘록한 허리, 넓은 골반, 조금 큰 머리 (가슴은 피부 쪽에서 키운다: body_import.py)
WAIST_Y, WAIST_H = 1.02, 0.11        # 허리 가운데 높이와 반폭
WAIST_SX, WAIST_SZ = 0.95, 0.95
HIP_Y, HIP_H = 0.85, 0.13             # 골반 가운데 높이와 반폭
HIP_SX, HIP_SZ, HIP_ZC = 1.18, 1.1, -0.01
THIGH_S = 0.94                       # 허벅지 위쪽 굵기 (골반에 이어지게)
RIB_S = 0.9                           # 흉곽(갈비 높이) 가로·앞뒤 배율, 어깨관절 가까이에서는 원래대로
HEAD_S = 1.15                         # 머리 크기
HEAD_PIVOT = np.array([0.0, 1.46, 0.0])
HEAD_Y0, HEAD_Y1 = 1.40, 1.47         # 목에서 머리로 넘어가는 높이

ARM = ("humerus", "radius", "ulna", "scaphoid", "lunate", "triquetrum", "pisiform", "trapezium", "trapezoid",
       "capitate", "hamate", "metacarpal", "phalanx")
LEG = ("femur", "patella", "tibia", "fibula", "talus", "calcaneus", "navicular", "cuboid", "cuneiform", "metatarsal", "toe")


def _ramp(y, a, b):
    t = np.clip((y - a) / (b - a), 0, 1)
    return t * t * (3 - 2 * t)


def _bump(y, c, h):
    """c 에서 1, c±h 에서 0 으로 부드럽게."""
    t = np.clip(1 - np.abs(y - c) / h, 0, 1)
    return t * t * (3 - 2 * t)


def amount(y):
    """높이별 가슴 줄이는 정도 (0 = 그대로, 1 = 다 줄임)."""
    return _ramp(y, Y0, Y1) * (1 - _ramp(y, Y2, Y3))


def trunk(p):
    """몸통·머리 변형."""
    y = p[:, 1]
    a = amount(y); w = _bump(y, WAIST_Y, WAIST_H); h = _bump(y, HIP_Y, HIP_H)
    sx = (1 + (SX - 1) * a) * (1 + (WAIST_SX - 1) * w) * (1 + (HIP_SX - 1) * h)
    sz = (1 + (SZ - 1) * a) * (1 + (WAIST_SZ - 1) * w)
    rb = _ramp(y, 0.98, 1.08) * (1 - _ramp(y, 1.24, 1.33))
    sx = sx * (1 + (RIB_S - 1) * rb)
    sz = sz * (1 + (RIB_S - 1) * rb)
    szh = 1 + (HIP_SZ - 1) * h
    q = p.copy()
    q[:, 0] = p[:, 0] * sx
    q[:, 2] = ZC + (p[:, 2] - ZC) * sz
    q[:, 2] = HIP_ZC + (q[:, 2] - HIP_ZC) * szh
    f = 1 + (HEAD_S - 1) * _ramp(y, HEAD_Y0, HEAD_Y1)
    return HEAD_PIVOT + (q - HEAD_PIVOT) * f[:, None]


def side_of(bid):
    """('arm'|'leg', 'l'|'r') 또는 None."""
    base = re.sub(r"_[lr]$", "", bid)
    if base.startswith(ARM): return ("arm", bid[-1])
    if base.startswith(LEG): return ("leg", bid[-1])
    return None


def arm_side(bid):
    """뼈 변형 이름표: 'arm_l' 처럼 팔다리는 통째 이동, 나머지는 'trunk'."""
    s = side_of(bid)
    return s[0] + "_" + s[1] if s else None


# 상체 크기: 허리 위 몸통과 팔을 줄인다 (머리 크기는 그대로, 줄어든 몸통만큼 내려온다)
UPPER_S = 0.9
UY0, UY1 = 0.95, 1.05     # 허리에서 줄이기 시작
NY0, NY1 = 1.40, 1.47     # 목에서 다시 원래 크기 (머리)
_YS = np.linspace(-0.2, 2.2, 4801)


def upper_g(y):
    return 1 + (UPPER_S - 1) * _ramp(y, UY0, UY1) * (1 - _ramp(y, NY0, NY1))


_YM = np.concatenate([[0], np.cumsum((upper_g(_YS[1:]) + upper_g(_YS[:-1])) * 0.5 * np.diff(_YS))])
_YM += _YS[0] - np.interp(UY0, _YS, _YS[0] + _YM) + UY0 - _YS[0]  # 허리 아래는 그대로


def upper_trunk(p):
    y = p[:, 1]; g = upper_g(y)
    q = p.copy()
    q[:, 1] = np.where(y <= UY0, y, np.interp(y, _YS, _YS[0] + _YM))
    q[:, 0] = p[:, 0] * g
    q[:, 2] = ZC + (p[:, 2] - ZC) * g
    return q


class Warp:
    """bones: 뼈 이름 → 정점 (변형 전, 게임 좌표)."""

    CODES = {"arm_l": 1, "arm_r": 2, "leg_l": 3, "leg_r": 4}

    def __init__(self, bones):
        from scipy.spatial import cKDTree
        pts, lab = [], []
        for k, v in bones.items():
            v = v[:: max(1, len(v) // 400)]
            pts.append(v); lab.append(np.full(len(v), self.CODES.get(arm_side(k), 0)))
        self.pts = np.concatenate(pts); self.lab = np.concatenate(lab)
        self.tree = cKDTree(self.pts)
        # 팔: 어깨관절(위팔뼈 머리), 다리: 엉덩관절(넙다리뼈 머리)이 몸통 변형으로 옮겨 간 만큼 통째로 옮긴다
        self.delta, self.anchor = {}, {}
        for name, code in self.CODES.items():
            kind, side = name.split("_")
            h = bones.get(("humerus_" if kind == "arm" else "femur_") + side)
            if h is None: self.delta[code] = np.zeros(3); self.anchor[code] = np.zeros(3); continue
            top = h[h[:, 1] >= np.percentile(h[:, 1], 95)].mean(0)
            self.anchor[code] = top
            self.delta[code] = trunk(top[None])[0] - top

    def upper_limb(self, q, code):
        """상체 줄이기: 팔은 어깨관절을 가운데로 UPPER_S 배, 어깨관절은 몸통을 따라 옮긴다. 다리는 그대로."""
        if code >= 3: return q
        s = self.anchor[code] + self.delta[code]
        return upper_trunk(s[None])[0] + (q - s) * UPPER_S

    def limb(self, p, code, soft):
        q = p + self.delta[code]
        if soft and code >= 3:  # 허벅지 위쪽 살은 골반에 이어지게 굵게 (뼈는 그대로)
            c = self.anchor[code]
            f = 1 + (THIGH_S - 1) * _bump(p[:, 1], 0.8, 0.2)
            q[:, 0] = c[0] + self.delta[code][0] + (p[:, 0] - c[0]) * f
            q[:, 2] = c[2] + self.delta[code][2] + (p[:, 2] - c[2]) * f
        return q

    def __call__(self, p, label=None):
        """label: 'arm_l' 등 = 그 팔다리 뼈로 통째 이동, 'trunk' = 몸통 변형만, None = 가까운 뼈로 판단해 섞는다 (근육·피부)."""
        p = np.asarray(p, dtype=np.float64)
        if label in self.CODES:
            c = self.CODES[label]
            return self.upper_limb(self.limb(p, c, False), c)
        q = upper_trunk(trunk(p))
        if label == "trunk": return q
        d, i = self.tree.query(p, k=24)
        lab = self.lab[i]
        for code in (1, 2, 3, 4):
            w = (lab == code).mean(1)[:, None]
            if not w.any(): continue
            w = w * w * (3 - 2 * w)
            q = q * (1 - w) + self.upper_limb(self.limb(p, code, True), code) * w
        return q
