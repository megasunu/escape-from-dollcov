import pickle,sys,numpy as np
from PIL import Image, ImageDraw
im=Image.new('RGB',(400*(len(sys.argv)-2),400),(40,40,40)); d=ImageDraw.Draw(im)
for k,t in enumerate(sys.argv[2:]):
    dd=pickle.load(open("../stages/%s.pkl"%t,"rb")); parts=dd[0] if isinstance(dd,tuple) else dd
    for p in parts:
        if not(p[0].endswith("_SKIN") and "Body" in p[0]) or len(p[6])==0: continue
        V,F=p[3],p[6]; y=1.20
        T=V[F]; s=T[:,:,1]-y; m=(s.min(1)<0)&(s.max(1)>0)
        for tt,ss in zip(T[m],s[m]):
            pts=[]
            for a,b in ((0,1),(1,2),(2,0)):
                if (ss[a]<0)!=(ss[b]<0):
                    u=ss[a]/(ss[a]-ss[b]); pts.append(tt[a]+(tt[b]-tt[a])*u)
            if len(pts)==2 and abs(pts[0][0])<0.08 and pts[0][2]>0.03:
                X=lambda x:400*k+200+x*2400; Z=lambda z:390-(z-0.03)*3500
                d.line([X(pts[0][0]),Z(pts[0][2]),X(pts[1][0]),Z(pts[1][2])],fill=(255,200,180))
    d.text((400*k+10,10),t,fill=(255,255,255))
im.save(sys.argv[1])
