# 사용: sheet.py 결과.jpg 열수 사진…  사진 여러 장을 한 장으로 모은다
import sys
from PIL import Image
o,c=sys.argv[1],int(sys.argv[2]); n=sys.argv[3:]
im=[Image.open(x).convert('RGB') for x in n]; w=1920//c; h=int(w*im[0].size[1]/im[0].size[0])
s=Image.new('RGB',(w*c,h*((len(n)+c-1)//c)))
for i,t in enumerate(im): s.paste(t.resize((w,h)),((i%c)*w,(i//c)*h))
s.save(o)
