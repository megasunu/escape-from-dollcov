import sys,pickle,numpy as np
sys.path.insert(0,'.')
from zr import zrender
from PIL import Image
d=pickle.load(open(sys.argv[2],"rb")); parts=d[0] if isinstance(d,tuple) else d
L=[]
for p in parts:
    if not p[0].endswith("SKIN") or len(p[6])==0: continue
    V,N,F=p[3],p[4],p[6]
    fn=np.cross(V[F[:,1]]-V[F[:,0]],V[F[:,2]]-V[F[:,0]]); bad=(fn*N[F].mean(1)).sum(1)<0
    L.append((V,F[~bad],(1,.85,.79))); L.append((V,F[bad],(1,0.1,0.1)))
ims=[]
for v,b in [('front',(-0.25,0.25,1.0,1.45)),('side',(-0.2,0.25,1.0,1.45)),('back',(-0.25,0.25,1.0,1.45))]:
    fn='cd_'+v+'.png'; zrender(L,fn,v,box=b,px=400); ims.append(Image.open(fn).copy())
W=Image.new('RGB',(sum(i.width for i in ims),max(i.height for i in ims))); x=0
for im in ims: W.paste(im,(x,0)); x+=im.width
W.save(sys.argv[1])
