from pathlib import Path as P
from PIL import Image as I,ImageDraw as D,ImageFont as F,ImageOps as O,ImageFilter as B
import numpy as np,wave,hashlib,re
d=P(__file__).resolve().parent;base=d.parents[2];res=base/'Assets/Resources/Screening17';rng=np.random.default_rng(170916)
W,H=640,400
def font(n,b=False):return F.truetype('/usr/share/fonts/truetype/dejavu/DejaVuSansMono'+('-Bold' if b else '')+'.ttf',n)
def card():
 im=I.new('RGB',(W,H),(45,44,42));return im,D.Draw(im)
def cap(draw,p,s,size=14,col=(207,196,170),bold=False):draw.text(p,s,font=font(size,bold),fill=col)
blank,bb=card()
a=np.asarray(blank).astype(float);a+=np.sin(np.arange(H)[:,None,None]*3.13)*1.3+rng.normal(0,1.8,(H,W,1));blank=I.fromarray(np.uint8(np.clip(a,0,255)))
c,draw=card()
draw.rectangle((23,21,616,374),outline=(181,173,154),width=2)
cap(draw,(44,38),'CSG   /   UNIT TAYANGAN',21,bold=True);cap(draw,(44,84),'35 MM    /    REEL 06',16)
cap(draw,(42,130),'LAST SCREENING',52,(224,216,192),True)
cap(draw,(46,210),'TAYANGAN TERAKHIR',28);draw.line((45,267,591,267),fill=(161,151,129))
cap(draw,(46,284),'BOOTH 02     •     OPTICAL PRINT',18)
cap(draw,(46,325),'GALERI SERI            ARCHIVE  /  17',15)
def photo(name,close):
 im=I.open(d/(name+'.png')).convert('RGB').resize((W,H),I.Resampling.LANCZOS)
 grey=O.grayscale(im);im=O.colorize(grey,(16,17,16),(232,218,183))
 a=np.asarray(im).astype(float);yy,xx=np.mgrid[0:H,0:W];vg=1-.21*((xx-W*.48)/(W*.63))**2-.125*((yy-H*.48)/(H*.6))**2
 a=a*np.clip(vg,.66,1)[:,:,None]+rng.normal(0,3,(H,W,1))
 im=I.fromarray(np.uint8(np.clip(a,0,255)));draw=D.Draw(im)
 draw.rectangle((0,0,W,38),fill=(26,26,24));draw.rectangle((0,H-47,W,H),fill=(26,26,24))
 cap(draw,(16,8),'CSG   /   '+('BINGKAI 017    FINAL FRAME' if close else 'AUDITORIUM F    ARKIB'),17)
 cap(draw,(17,359),'F  /  17      SEAT DOWN  ·  KERUSI TERBUKA' if close else 'AUDITORIUM EMPTY    /    DEWAN KOSONG',18,col=(229,216,185),bold=True)
 return im
cards=[blank,c,photo('wide',False),photo('still',True)]
atlas=I.new('RGB',(W*2,H*2))
for i,im in enumerate(cards):atlas.paste(im,((i%2)*W,(i//2)*H))
atlas.save(res/'FilmFrames.png',optimize=True);atlas.thumbnail((800,500));atlas.save(d/'screen-sheet.png')
# Loopable 24 fps intermittent pull-down, bearing hum and a quiet resonant chassis.
rate=24000;seconds=4;tt=np.arange(rate*seconds)/rate
spin=24*(tt+.00094*np.sin(2*np.pi*1.5*tt));phase=spin%1
m=np.zeros_like(tt)
for n,amp in [(48,.068),(72,.040),(96,.031),(144,.019),(240,.022),(432,.009)]:
 m+=amp*np.sin(2*np.pi*n*tt+.07*np.sin(2*np.pi*1.5*tt))*(.9+.1*np.sin(2*np.pi*6*tt))
for offset,amp,baseHz,fall in [(0,.18,1150,350),(.315,.11,1840,560),(.77,.065,720,430)]:
 age=((phase-offset)%1)/24.;m+=amp*np.exp(-age*fall)*np.sin(2*np.pi*baseHz*age)
n=rng.normal(0,.012,len(tt));sm=sum(np.roll(n,k) for k in range(3))/3.;m+=sm*(.35+.65*np.exp(-phase*5))
with wave.open(str(res/'FilmMotor.wav'),'wb') as out:
 out.setparams((1,2,rate,len(tt),'NONE','not compressed'));out.writeframes((m*32767).round().astype('<i2').tobytes())
# Imported Unity metadata stays with the checked-in files.
