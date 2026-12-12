import sys,numpy as np
sys.path.insert(0,'.'); sys.path.insert(0,'/home/user/escape-from-dollcov/ETC/Tools')
from zr import zrender
from PIL import Image
import hair_gen as hg
parts=hg.read_skin(hg.BODY)
S=[(V,F,(1,.85,.79)) for n,V,F in parts if n.endswith('SKIN')]
zrender(S,'f1.png','front',box=(-0.16,0.16,-0.01,0.15),px=500)
zrender(S,'f2.png','side',box=(-0.12,0.2,-0.01,0.15),px=500)
a,b=Image.open('f1.png'),Image.open('f2.png'); W=Image.new('RGB',(1000,max(a.height,b.height))); W.paste(a,(0,0)); W.paste(b,(500,0)); W.save(sys.argv[1])
