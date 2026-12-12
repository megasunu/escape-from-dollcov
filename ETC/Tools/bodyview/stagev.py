import sys,pickle,numpy as np
sys.path.insert(0,'.')
from zr import zrender
from PIL import Image
ims=[]
for t in sys.argv[2:]:
    parts=pickle.load(open("../stages/%s.pkl"%t,"rb"))
    L=[(p[3],p[6],(1,.85,.79)) for p in parts if p[0].endswith("SKIN") and len(p[6])]
    fn='st_%s.png'%t; zrender(L,fn,'front',box=(-0.12,0.12,0.69,0.89),px=300); ims.append(Image.open(fn).copy())
W=Image.new('RGB',(300*len(ims),ims[0].height))
for k,im in enumerate(ims): W.paste(im,(300*k,0))
W.save(sys.argv[1])
