import sys,numpy as np
sys.path.insert(0,'.'); sys.path.insert(0,'/home/user/escape-from-dollcov/ETC/Tools')
from zr import zrender
from PIL import Image
import hair_gen as hg
parts=hg.read_skin(hg.BODY)
S=[(V,F,(1,.85,.79)) for n,V,F in parts if n.endswith('SKIN')]
zrender(S,'hip_f.png','front',box=(-0.2,0.2,0.6,1.05),px=500)
zrender(S,'hip_s.png','side',box=(-0.2,0.2,0.6,1.05),px=500)
a,b=Image.open('hip_f.png'),Image.open('hip_s.png'); W=Image.new('RGB',(1000,a.height)); W.paste(a,(0,0)); W.paste(b,(500,0)); W.save(sys.argv[1])
