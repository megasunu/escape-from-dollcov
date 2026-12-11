#!/usr/bin/env python3
"""피부 그림 손질: 기본 몸 그림에 그려진 옷(흰 속옷, 검은 양말)을 지우고 둘레 살색으로 채운다.
의상은 따로 입히고, 몸은 인형(마네킹)처럼 매끈하게 둔다. opencv-python-headless 가 필요하다."""
import numpy as np, cv2
from PIL import Image
def strip(img):
    """옷(흰 속옷·검은 양말) 그림을 지우고 둘레 살색으로 채운다."""
    I=np.array(img.convert('RGBA')).astype(np.float32)/255
    rgb=I[...,:3]; a=I[...,3]
    r,g,b=rgb[...,0],rgb[...,1],rgb[...,2]
    cloth=(((b-r)>-0.035)|(rgb.max(-1)<0.42))&(a>0.01)
    cloth=cv2.morphologyEx(cloth.astype(np.uint8),cv2.MORPH_OPEN,np.ones((3,3),np.uint8))
    m=cv2.dilate(cloth*255, np.ones((25,25),np.uint8))
    keep=(m==0)&(a>0.5)
    # 채울 색: 둘레 살색을 넓게 번지게 한 것 (정규화 흐림), 너무 어두운 바탕색은 피한다
    sk=keep&(rgb.max(-1)>0.85)&(g>0.78)
    w=cv2.GaussianBlur(sk.astype(np.float32),(0,0),40)
    c=cv2.GaussianBlur(rgb*sk[...,None],(0,0),40)
    fill=c/np.maximum(w[...,None],1e-4)
    med=np.median(rgb[sk],0)
    fill=np.where(w[...,None]>0.02, fill, med)
    mm=cv2.GaussianBlur(m.astype(np.float32)/255,(0,0),5)[...,None]
    res=rgb*(1-mm)+fill*mm
    o=np.dstack([res, a[...,None]])
    return Image.fromarray((o*255).clip(0,255).astype(np.uint8),'RGBA'), cloth.mean()
