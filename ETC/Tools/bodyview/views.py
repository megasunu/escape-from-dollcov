import sys,numpy as np
sys.path.insert(0,'.'); sys.path.insert(0,'/home/user/escape-from-dollcov/ETC/Tools')
from zr import zrender
from PIL import Image, ImageDraw, ImageFont
import hair_gen as hg
parts=hg.read_skin(hg.BODY)
S=[(V,F,(1,.85,.79)) for n,V,F in parts if n.endswith('SKIN')]
box=(-0.42,0.42,-0.03,1.68); px=560
ims=[]
for vw in ('front','side','back'):
    zrender(S,f'v3_{vw}.png',vw,box=box,px=px); ims.append(Image.open(f'v3_{vw}.png'))
zrender(S,'foot_f.png','front',box=(-0.18,0.18,-0.01,0.2),px=400); zrender(S,'foot_s.png','side',box=(-0.15,0.2,-0.01,0.2),px=400)
H=ims[0].height
W=Image.new('RGB',(px*3+400,H),(40,36,44))
for i,im in enumerate(ims): W.paste(im,(px*i,0))
W.paste(Image.open('foot_f.png'),(px*3,0)); W.paste(Image.open('foot_s.png'),(px*3,260))
W.save(sys.argv[1])
