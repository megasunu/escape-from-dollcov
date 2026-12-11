#!/usr/bin/env python3
"""피부 그림 손질: 기본 몸 그림에 그려진 옷(흰 속옷, 검은 양말)과 그려 넣은 음영을 지우고 고른 살색으로 채운다.
의상은 따로 입히고, 몸은 인형(마네킹)처럼 매끈하게 둔다 (음영은 셰이더가 준다). opencv-python-headless 가 필요하다.

예전에는 옷 자리만 둘레 색으로 메웠는데, 메운 자리와 그려진 음영(가슴 아래·사타구니 선, 쇄골)의 색이 달라
게임에서 얼룩으로 보였고, 그림 섬 바깥의 어두운 바탕색이 이음매에서 번져 검은 줄이 생겼다.
그래서 손가락·손톱 그림(그림 아래쪽 가운데)만 남기고 그림 전체를 거의 한 가지 살색(가운데값에 넓게 흐린 것을 조금 섞음)으로 바꾼다."""
import numpy as np, cv2
from PIL import Image


def strip(img):
    """옷·음영을 지운 고른 살색 그림과 옷이 차지하던 비율을 돌려준다."""
    I = np.array(img.convert('RGBA')).astype(np.float32) / 255
    rgb = I[..., :3]; a = I[..., 3]
    H, W = a.shape
    r, g, b = rgb[..., 0], rgb[..., 1], rgb[..., 2]
    cloth = (((b - r) > -0.035) | (rgb.max(-1) < 0.42)) & (a > 0.01)
    cloth = cv2.morphologyEx(cloth.astype(np.uint8), cv2.MORPH_OPEN, np.ones((3, 3), np.uint8))
    m = cv2.dilate(cloth * 255, np.ones((25, 25), np.uint8))
    # 살색 표본: 옷에서 떨어진 밝은 살 (그림 섬 바깥의 어두운 바탕색은 빠진다)
    sk = (m == 0) & (a > 0.5) & (rgb.max(-1) > 0.85) & (g > 0.78)
    s = 0.03 * W
    w = cv2.GaussianBlur(sk.astype(np.float32), (0, 0), s)
    c = cv2.GaussianBlur(rgb * sk[..., None], (0, 0), s)
    med = np.median(rgb[sk], 0)
    fill = np.where(w[..., None] > 0.02, c / np.maximum(w[..., None], 1e-4), med)
    # 넓게 흐려도 그려진 밝은 곳이 큰 얼룩으로 남아, 가운데 살색에 아주 조금만 섞는다
    fill = med * 0.85 + cv2.GaussianBlur(fill, (0, 0), s) * 0.15
    # 손가락·손톱 그림은 그대로 둔다 (아래쪽 가운데 띠, 양말 자리는 뺀다)
    yy, xx = np.mgrid[0:H, 0:W]
    keep = ((yy > 0.785 * H) & (xx > 0.24 * W) & (xx < 0.76 * W) & (m == 0)).astype(np.float32)
    keep = cv2.GaussianBlur(keep, (0, 0), 4)[..., None]
    res = rgb * keep + fill * (1 - keep)
    o = np.dstack([res, a[..., None]])
    return Image.fromarray((o * 255).clip(0, 255).astype(np.uint8), 'RGBA'), cloth.mean()
