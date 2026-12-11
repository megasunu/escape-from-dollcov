import sys,struct,numpy as np
sys.path.insert(0,'.'); sys.path.insert(0,'/home/user/escape-from-dollcov/ETC/Tools')
from zr import zrender
from PIL import Image
import hair_gen as hg
parts=hg.read_skin(hg.BODY)
S=[(V,F,(1,.83,.77)) for n,V,F in parts if n.endswith('SKIN')]
b=open(hg.OUT,'rb').read(); o=4; n=struct.unpack_from('<i',b,o)[0]; o+=4; H={}
for _ in range(n):
    ln=struct.unpack_from('<i',b,o)[0]; o+=4; nm=b[o:o+ln].decode(); o+=ln
    k,vc,ic=struct.unpack_from('<iii',b,o); o+=12
    V=np.frombuffer(b,'<f4',vc*3,o).reshape(-1,3); o+=vc*12; o+=vc*4
    F=np.frombuffer(b,'<u4',ic,o).reshape(-1,3).astype(int); o+=ic*4; H[nm]=(k,V,F)
styles=sys.argv[1].split(',')
front=sys.argv[2] if len(sys.argv)>2 else 'front_straight'; side=sys.argv[3] if len(sys.argv)>3 else 'side_short'
box=(-0.3,0.3,0.85,1.75)
imgs=[]
for st in styles:
    L=list(S); col=(0.35,0.3,0.55)
    for nm in ['cap',front,side,st,st+'__tie']:
        if nm in H: L.append((H[nm][1],H[nm][2],(0.8,0.25,0.25) if H[nm][0] else col))
    row=[]
    for vw in ('front','side','back'):
        f=f'h_{st}_{vw}.png'; zrender(L,f,vw,box=box,px=260); row.append(f)
    imgs.append(row)
W=Image.new('RGB',(260*3*min(2,len(imgs)), 390*((len(imgs)+1)//2)))
for i,row in enumerate(imgs):
    for j,f in enumerate(row): W.paste(Image.open(f),((i%2)*780+j*260,(i//2)*390))
W.save('hair_'+sys.argv[4] if len(sys.argv)>4 else 'hair.png')
