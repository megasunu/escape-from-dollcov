import sys,pickle,numpy as np
sys.path.insert(0,'.')
from zr import zrender
from PIL import Image
parts,G,land=pickle.load(open("dump.pkl","rb"))
L=[(p[3],p[6],(1,.85,.79)) for p in parts if p[0].endswith("SKIN") and len(p[6])]
ims=[]
for v,b in [('back',(-0.22,0.22,0.7,1.05)),('back',(-0.22,0.22,0.3,0.6)),('side',(-0.2,0.2,0.7,1.05))]:
    fn='bv_%d.png'%len(ims); zrender(L,fn,v,box=b,px=400); ims.append(Image.open(fn).copy())
W=Image.new('RGB',(1200,max(i.height for i in ims))); x=0
for im in ims: W.paste(im,(x,0)); x+=400
W.save(sys.argv[1])
