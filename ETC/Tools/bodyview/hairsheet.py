import sys,struct,numpy as np
sys.path.insert(0,'.'); sys.path.insert(0,'/home/user/escape-from-dollcov/ETC/Tools')
from zr import zrender
from PIL import Image, ImageDraw, ImageFont
import hair_gen as hg
parts=hg.read_skin(hg.BODY)
S=[(V,F,(1,.84,.78)) for n,V,F in parts if n.endswith('SKIN')]
b=open(hg.OUT,'rb').read(); o=4; n=struct.unpack_from('<i',b,o)[0]; o+=4; H={}
for _ in range(n):
    ln=struct.unpack_from('<i',b,o)[0]; o+=4; nm=b[o:o+ln].decode(); o+=ln
    k,vc,ic=struct.unpack_from('<iii',b,o); o+=12
    V=np.frombuffer(b,'<f4',vc*3,o).reshape(-1,3); o+=vc*12; o+=vc*4
    F=np.frombuffer(b,'<u4',ic,o).reshape(-1,3).astype(int); o+=ic*4; H[nm]=(k,V,F)
styles=[('long_straight','롱헤어 스트레이트'),('long_wave','롱헤어 웨이브'),('hime','히메컷'),('bob','단발'),
        ('short','숏컷'),('pony','포니테일'),('side_pony','사이드 포니테일'),('twin','트윈테일'),('pigtails','양갈래머리'),
        ('braid','땋은머리'),('side_braid','옆으로 땋은머리'),('buns','똥머리'),('odango','양쪽 똥머리'),('half_up','하프업'),('short_twin','짧은 트윈테일'),('shag','층진 단발'),('wolf','울프컷'),('long','롱헤어 (견본)')]
fronts={'short':'front_messy','short_twin':'front_soft','bob':'front_swept','odango':'front_straight','shag':'front_parted','side_pony':'front_straight','wolf':'front_spiky','long':'front_straight','hime':'front_straight','long_straight':'front_straight','long_wave':'front_parted','half_up':'front_parted'}
box=(-0.3,0.3,0.85,1.75); cw=220; ch=330
font=ImageFont.truetype('/home/user/escape-from-dollcov/GAME/Assets/Art/Fonts/Resources/NanumGothic.ttf',20)
W=Image.new('RGB',(cw*2*5, (ch+30)*4),(40,36,44)); d=ImageDraw.Draw(W)
for i,(st,label) in enumerate(styles):
    L=list(S); col=(0.93,0.62,0.74)
    side={'hime':'side_none','short':'side_messy','short_twin':'side_frame','bob':'side_short','odango':'side_ear','long':'side_long','wolf':'side_messy','shag':'side_messy'}.get(st,'side_none')
    for nm in ['cap',fronts.get(st,'front_straight'),side,st,st+'__tie']:
        if nm in H: L.append((H[nm][1],H[nm][2],(0.55,0.15,0.25) if H[nm][0] else col))
    x0=(i%5)*cw*2; y0=(i//5)*(ch+30)
    for j,vw in enumerate(('front','back')):
        zrender(L,'tmp.png',vw,box=box,px=cw); W.paste(Image.open('tmp.png').resize((cw,ch)),(x0+j*cw,y0+30))
    d.text((x0+10,y0+4),label,font=font,fill=(255,230,240))
W.save('hair_sheet.png')
