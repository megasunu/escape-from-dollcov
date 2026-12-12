import sys,pickle,numpy as np
sys.path.insert(0,'.')
from zr import zrender
from PIL import Image
parts=pickle.load(open("../stages/%s.pkl"%sys.argv[2],"rb"))
L=[]
for p in parts:
    if not p[0].endswith("SKIN") or len(p[6])==0: continue
    V,N,F=p[3],p[4],p[6]
    fn=np.cross(V[F[:,1]]-V[F[:,0]],V[F[:,2]]-V[F[:,0]]); bad=(fn*N[F].mean(1)).sum(1)<0
    L.append((V,F[~bad],(1,.85,.79))); L.append((V,F[bad],(1,0.1,0.1)))
ims=[]
for v,b in [('front',(-0.07,0.07,0.74,0.84)),('side',(-0.1,0.1,0.70,0.86))]:
    fn='gz_'+v+'.png'; zrender(L,fn,v,box=b,px=500); ims.append(Image.open(fn).copy())
W=Image.new('RGB',(1000,max(i.height for i in ims)))
W.paste(ims[0],(0,0)); W.paste(ims[1],(500,0)); W.save(sys.argv[1])
