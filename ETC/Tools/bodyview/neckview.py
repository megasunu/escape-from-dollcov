import sys,pickle,numpy as np
sys.path.insert(0,'.')
from zr import zrender
from PIL import Image
parts,G,land=pickle.load(open("dump.pkl","rb"))
L=[(p[3],p[6],(1,.85,.79) if "Body" in p[0] else (.8,.9,1)) for p in parts if p[0].endswith("SKIN") and len(p[6])]
ims=[]
for v,b in [('front',(-0.12,0.12,1.25,1.5)),('side',(-0.12,0.12,1.25,1.5)),('back',(-0.12,0.12,1.25,1.5))]:
    fn='nv_%d.png'%len(ims); zrender(L,fn,v,box=b,px=400); ims.append(Image.open(fn).copy())
W=Image.new('RGB',(1200,ims[0].height)); x=0
for im in ims: W.paste(im,(x,0)); x+=400
W.save(sys.argv[1])
print([p[0] for p in parts if p[0].endswith("SKIN")])
