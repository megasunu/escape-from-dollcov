import sys,numpy as np
sys.path.insert(0,'.'); sys.path.insert(0,'/home/user/escape-from-dollcov/ETC/Tools')
from zr import zrender
from PIL import Image
import hair_gen as hg
parts=hg.read_skin(hg.BODY)
S=[(V,F,(1,.84,.78)) for n,V,F in parts if n.endswith('SKIN')]
imgs=[]
for vw in ('front','side'):
    zrender(S,f't_{vw}.png',vw,box=(-0.25,0.25,0.55,1.45),px=500); imgs.append(f't_{vw}.png')
W=Image.new('RGB',(1000,700)); [W.paste(Image.open(p),(500*i,0)) for i,p in enumerate(imgs)]; W.save(sys.argv[1])
