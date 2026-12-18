from pathlib import Path
from PIL import Image,ImageDraw,ImageFont,ImageFilter
import numpy as np, random, math
P=Path(__file__).resolve().parent;D=P.parent/'overlay/Assets/Resources/CarPark18'
rng=np.random.default_rng(42);random.seed(42)
def noise(n,sz,h=None):
 h=h or n
 small=rng.integers(0,255,(sz,sz),dtype=np.uint8)
 return np.asarray(Image.fromarray(small).resize((n,h),Image.Resampling.BICUBIC)).astype(float)/255-.5
def font(size,b=True):return ImageFont.truetype('/usr/share/fonts/truetype/dejavu/DejaVuSans'+('-Bold' if b else '')+'.ttf',size)
def label(draw,s,center,area,fill,size=70):
 f=font(size)
 while draw.textbbox((0,0),s,font=f)[2]>area and size>5:size-=1;f=font(size)
 draw.text(center,s,fill=fill,font=f,anchor='mm')
def save(a,n,mode='RGB',jpg=False):
 im=Image.fromarray(np.asarray(np.clip(a,0,255),dtype='uint8'),mode);im.save(P/(n+('.jpg' if jpg else '.png')),quality=89,optimize=True)
 im.save(D/(n+'.bytes'),format='JPEG' if jpg else 'PNG',quality=89,optimize=True)
N=1536
z,x=np.mgrid[0:N,0:N]; X=-34+24*x/N;Z=38-25*z/N
n=noise(N,95)*8+noise(N,23)*11+noise(N,400)*6+rng.normal(0,2.5,(N,N))
wet=(noise(N,7)*.9+noise(N,18)*.47+noise(N,70)*.11+((abs(X+22)/12)**2)*.16)
wat=np.clip((wet-.06)*8.7,0,1);water=wat**.82
# dipped floor, fine aggregate, contact shadows and sealant at scored slab junctions
base=102+n - water*29
for xx in np.arange(-34,-9.9,4):
 d=abs(X-xx);base-=np.exp(-d**2/.02**2)*17
for zz in np.arange(13,38.1,5):
 d=abs(Z-zz);base-=np.exp(-d**2/.022**2)*20
for xx,zz,sx,sz,p in [(-30,23,.73,.82,25),(-16,23,.78,.85,24),(-31.5,25.8,2.22,.94,48),(-12.65,20.55,2.38,1.06,50),(-31.34,30.165,2.35,1.05,48),(-28,17.5,1.15,.62,21),(-26.1,33,.46,.42,32)]:
 base-=np.exp(-(((X-xx)/sx)**4+((Z-zz)/sz)**4)*.78)*p
base-=12*np.exp(-np.minimum.reduce([X+34,-10-X,Z-13,38-Z])/.4)
arr=np.dstack([base*.96,base*1.015,base*1.027]);mask=Image.new('L',(N,N));dr=ImageDraw.Draw(mask)
def xy(a,b):return (int((a+34)*N/24),int((38-b)*N/25))
def line(ax,az,bx,bz,width=6):dr.line([xy(ax,az),xy(bx,bz)],fill=255,width=width)
def patch(rgb,w):
 global arr
 a=np.asarray(w).astype(float)/255; grip=np.clip(.88+noise(N,200)*.25-rng.random((N,N))*.15,0,1);a*=grip*np.clip(.94-water*.22,0,1)
 arr=arr*(1-a[:,:,None])+np.asarray(rgb)[None,None,:]*a[:,:,None]+n[:,:,None]*a[:,:,None]*.37
for side in [-1,1]:
 xmin,xmax=(-33.86,-28.95) if side==-1 else (-15.08,-10.14)
 for zz in [19.13,22.18,25.23,28.28,31.33]:line(xmin,zz,xmax,zz,6)
 for zz in [19.13,22.18,25.23,28.28]:
  k=0 if side==-1 else 1;q=xmax if side==-1 else xmin
  line(q,zz,q,zz+.22);line(q,zz+2.83,q,zz+3.05)
 for i,zz in enumerate([20.65,23.70,26.75,29.8]): 
  rr=Image.new('L',(105,61));d=ImageDraw.Draw(rr);d.text((52,30),('A' if side==-1 else 'B')+'0'+str(4-i),font=font(38),fill=196,anchor='mm')
  rr=rr.rotate(90 if side==-1 else -90,expand=True);pt=xy(xmax-.55 if side==-1 else xmin+.58,zz);mask.paste(rr,(pt[0]-rr.width//2,pt[1]-rr.height//2))
patch((211,216,202),mask)
mask=Image.new('L',(N,N));dr=ImageDraw.Draw(mask)
for zz in [18.5,25.4,31]:
 cx=-22.9;dr.polygon([xy(cx-.15,zz-.66),xy(cx+.15,zz-.66),xy(cx+.15,zz+.09),xy(cx+.42,zz+.09),xy(cx,zz+.7),xy(cx-.42,zz+.09),xy(cx-.15,zz+.09)],fill=250)
for z0 in np.arange(14.2,36,.9):
 line(-16.2,z0,-15.7,z0+.48,5)
for a,b in [(-34,-26),(-20,-10)]:
 line(a,32.68,b,32.68,8);line(a,32.95,b,32.95,5)
patch((218,168,62),mask)
# coarse tyre deposits: turning-track scuffs, drips, subtle LED streaks by mineral puddles
for a,b in [(-.95,8),(.93,6)]:
 d=np.abs(X-(-22.2+a+1.48*np.sin((Z-17)*.17)));
 arr-= (np.exp(-(d/.09)**2)*b*(.7+.4*np.sin(Z*5))*(.7+np.maximum(0,noise(N,80))))[:,:,None]
# soft variation from dim safety/bounce (does not switch the sensor lighting on)
for xx,zz in [(-20,15),(-13,26),(-30.4,34.4)]:
 light=np.exp(-(((X-xx)/.40)**2+((Z-zz)/1.4)**2))*water*10;arr+=light[:,:,None]*[.65,.95,1]
save(arr,'Slab',jpg=True)
# XY normals from layered fine concrete and shallow concentric drip ripples, roughness glints
rip=np.zeros_like(X)
for i in range(63):
 cx=rng.uniform(-34,-10);cz=rng.uniform(13,38);r=np.sqrt((X-cx)**2+(Z-cz)**2);rip+=np.sin(r*219)*np.exp(-r*11)*water
h=(noise(N,380)*2+noise(N,180)*1.3)*(1-water*.85)+rip*5
gy,gx=np.gradient(h);norm=np.dstack([128-gx*6,128-gy*6,255-np.minimum(20,(gx*gx+gy*gy))]);s=Image.fromarray(np.uint8(np.clip(norm,0,255))).resize((768,768),Image.Resampling.BOX);s.save(P/'SlabN.png');s.save(D/'SlabN.bytes',format='PNG',optimize=True)
sm=np.uint8(np.clip(65+water*176+noise(N,160)*8,0,255));gl=np.dstack([np.zeros_like(sm)+5,np.zeros_like(sm),np.zeros_like(sm),sm]);s=Image.fromarray(gl,'RGBA').resize((768,768),Image.Resampling.BOX);s.save(P/'SlabS.png');s.save(D/'SlabS.bytes',format='PNG',optimize=True)
T=256; W=T*8;H=T*6;atlas=Image.new('RGB',(W,H));gl=Image.new('RGBA',(W,H));normal=Image.new('RGB',(W,H))
swatches=[
 ('concrete',(130,136,132),.02,.30),('ceiling',(96,102,102),.02,.25),('column',(151,152,139),.02,.26),('teal',(32,94,94),.06,.44),('yellow',(198,156,57),.06,.4),('stripe',(217,167,55),.04,.42),('rubber',(33,37,38),.01,.22),('steel',(121,132,128),.81,.61),
 ('asphalt',(69,75,74),.05,.38),('black',(49,58,59),.31,.46),('redpipe',(148,57,39),.45,.52),('brass',(152,115,67),.69,.67),('white',(194,198,181),.08,.46),('oxblood',(107,41,37),.56,.71),('wind',(45,65,68),.48,.78),('tyre',(35,36,35),.02,.24),
 ('alloy',(143,151,149),.84,.68),('redlens',(161,48,37),.08,.7),('opal',(190,205,182),.05,.63),('tealcar',(48,86,92),.55,.70),('silvercar',(122,130,133),.62,.68),('bluecloth',(52,70,77),.02,.34),('graphite',(73,81,80),.38,.56),('galv',(120,133,130),.65,.41),
 ('zone',(23,63,62),.04,.48),('exit',(24,70,59),.04,.56),('info',(32,46,46),.04,.5),('warning',(174,125,42),.03,.41),('gate',(179,179,161),.1,.44),('noentry',(125,52,44),.04,.41),('permit',(43,76,73),.08,.46),('ticket',(177,168,132),.01,.23),
 ('bayA',(29,89,85),.05,.4),('bayB',(29,89,85),.05,.4),('wall',(155,153,134),.02,.28),('fan',(68,77,76),.56,.46),('gatebeam',(198,201,185),.15,.58),('label',(189,192,178),.03,.4),('amber',(203,127,35),.05,.69),('puddle',(46,65,68),.02,.88),
 ('wallt',(67,107,101),.03,.32),('plate1',(29,31,30),.07,.58),('plate2',(29,31,30),.07,.58),('plate3',(29,31,30),.07,.58),('lamp',(194,208,196),.25,.61),('door',(100,112,108),.40,.49),('post',(147,101,50),.27,.45),('darkglass',(32,47,47),.42,.84)]
for i,(key,b,met,smooth) in enumerate(swatches):
 yy,xx=np.mgrid[0:T,0:T];n=noise(T,38)*7+noise(T,5)*10+rng.normal(0,2,(T,T));conc=i in [0,1,2,8,34,40]
 if conc:n+=noise(T,18)*10+np.maximum(0,noise(T,36))*(-14)
 else:n*=.57
 cols=np.array(b)[None,None,:]+n[:,:,None]
 if i==5:cols[((xx+yy)//48)%2==0]=np.array([42,49,46])+n[((xx+yy)//48)%2==0,None]
 if i==36:cols[((xx+yy//2)//40)%3==0]=np.array([155,49,38])+n[((xx+yy//2)//40)%3==0,None]
 if i==14 or i==47:cols+=((T-yy)/T*16+np.exp(-((xx-yy*.7-65)/7)**2)*5)[:,:,None]
 im=Image.fromarray(np.uint8(np.clip(cols,0,255)));d=ImageDraw.Draw(im)
 if i in [24,25,26,27,28,29,30,31,32,33,37,41,42,43]:
  ink=(225,224,199) if i not in [27,28,31,37] else (38,57,56)
  if i in [41,42,43]:
   label(d,['VFK 2371','WTP 6819','BKU 5104'][i-41],(128,128),234,ink,54)
  else:
   d.rectangle([7,7,248,248],outline=ink,width=2);d.line([(20,58),(236,58)],fill=ink,width=2)
   a,b,c,e={24:('GALERI SERI','B2','PARKIR','ARAS BASEMEN'),25:('GALERI SERI','KELUAR','EXIT  /  GATE 02','LOOP B'),26:('OPERASI','CCTV','BILIK KAWALAN','KAMERA  02'),27:('PERHATIAN','2.1 m','HAD KETINGGIAN','HEIGHT LIMIT'),28:('SEKTOR 02','AUTO','PINTU KELUAR','GEAR MOTOR'),29:('KESELAMATAN','BERHENTI','STOP AT BARRIER','PRIVATE CAR PARK'),30:('GALERI SERI','P17','AKSES PEKERJA','JAGAAN MALAM'),31:('PARKIR B2','01942','MASUK  20:18','GALERI SERI'),32:('PARKIR','B2','SEKTOR A','A 01  -  A 04'),33:('PARKIR','B2','SEKTOR B','B 01  -  B 04'),37:('AIR HUJAN','RWP','KE SUMP 02','NO.  B2/04')}[i]
   label(d,a,(128,34),214,ink,26);label(d,b,(128,118),228,ink,88);label(d,c,(128,184),222,ink,31);label(d,e,(128,224),202,ink,19)
 if i in [25,27]:
  ww,hh=(820,154) if i==25 else (520,226)
  wide=Image.new('RGB',(ww,hh),tuple(bv for bv in [(27,83,67),(183,145,61)][i==27]));wd=ImageDraw.Draw(wide);ink=(228,232,214) if i==25 else (44,54,53)
  wd.rectangle((5,5,ww-6,hh-6),outline=ink,width=3)
  if i==25:
   wd.polygon([(33,77),(78,29),(123,77),(98,77),(98,120),(57,120),(57,77)],fill=ink)
   wd.text((147,68),'KELUAR',font=font(84),fill=ink,anchor='lm')
   wd.line((530,22,530,132),fill=ink,width=3);wd.text((552,58),'EXIT RAMP',font=font(38),fill=ink,anchor='lm');wd.text((552,104),'B2  /  02',font=font(33),fill=ink,anchor='lm')
  else:
   wd.text((ww/2,51),'HAD KETINGGIAN',font=font(35),fill=ink,anchor='mm');wd.text((ww/2,135),'2.1 m',font=font(96),fill=ink,anchor='mm');wd.text((ww/2,203),'MAX. CLEARANCE',font=font(20),fill=ink,anchor='mm')
  im=wide.resize((T,T),Image.Resampling.LANCZOS)
 atlas.paste(im,((i%8)*T,(i//8)*T))
 mm=np.uint8(np.clip(smooth*255+n*1.9,0,255));pp=np.zeros((T,T,4),np.uint8);pp[:,:,0]=round(met*255);pp[:,:,3]=mm
 gl.paste(Image.fromarray(pp),((i%8)*T,(i//8)*T))
 gy,gx=np.gradient(n);nn=np.dstack([128+gx*(.65 if conc else .18),128+gy*(.65 if conc else .18),np.zeros_like(gx)+254]);normal.paste(Image.fromarray(np.uint8(np.clip(nn,0,255))),((i%8)*T,(i//8)*T))
for im,key,fmt,suf in [(atlas,'Finishes','JPEG','.jpg'),(gl.resize((768,576),Image.Resampling.BOX),'FinishS','PNG','.png'),(normal.resize((768,576),Image.Resampling.BOX),'FinishN','PNG','.png')]:
 im.save(P/(key+suf),quality=89,optimize=True);im.save(D/(key+'.bytes'),format=fmt,quality=89,optimize=True)
print('AUTHORED 6 maps, 48 atlas swatches')

