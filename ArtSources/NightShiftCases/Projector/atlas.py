"""Original CSG exhibition equipment coatings and lettering; no supplied images or third-party logos."""
from PIL import Image, ImageDraw, ImageFont, ImageFilter
import numpy as np, math, os, pathlib
from scipy.ndimage import gaussian_filter
P=pathlib.Path(__file__).resolve().parent
S=320; G=5; rng=np.random.default_rng(17117)
# row zero occupies top pixels. Albedo sRGB, metal and smoothness linear (R,A).
surfaces=[('enamel',(54,81,76),.45,.38),('graphite',(42,46,47),.63,.43),('alloy',(148,153,148),.91,.64),('chrome',(183,187,178),.97,.82),('bronze',(150,114,66),.79,.53),
('rubber',(35,35,33),.04,.27),('steel',(97,103,102),.86,.55),('film',(73,56,44),.05,.78),('optic',(39,86,91),.55,.88),('ivory',(192,183,153),.05,.34),
('csg',(43,66,64),.40,.36),('panel',(67,70,63),.67,.45),('serial',(167,157,130),.74,.48),('lid',(73,76,72),.80,.48),('canlabel',(202,185,135),.03,.29),
('id',(205,193,155),.07,.51),('envelope',(155,122,80),.02,.23),('evlabel',(212,197,161),.01,.27),('cctv',(190,180,147),.04,.34),('red',(126,47,38),.29,.44),
('tile',(94,103,106),.35,.42),('blackprint',(33,39,38),.05,.44),('cable',(28,31,29),.04,.34),('tape',(95,105,87),.04,.39),('plate',(185,181,157),.65,.46)]
tex=Image.new('RGB',(S*G,S*G)); mas=Image.new('RGBA',tex.size); norm=Image.new('RGB',tex.size); words={}
fonts='/usr/share/fonts/truetype/dejavu/'
def sf(n,size): return ImageFont.truetype(fonts+'DejaVuSans'+n+'.ttf',size)
def label(i,img):
 d=ImageDraw.Draw(img)
 ivory=(217,211,181); dk=(49,53,43); black=(30,34,32); red=(130,53,39)
 def T(x,y,st,sz=19,c=ivory,f='-Bold',an='la'):d.text((x,y),st,font=sf(f,sz),fill=c,anchor=an,stroke_width=0)
 def line(y,c=ivory,w=1):d.line((14,y,306,y),fill=c,width=w)
 if i==10:
  d.rounded_rectangle((12,12,308,307),16,outline=(150,156,134),width=3)
  T(160,47,'CSG',87,ivory,'-Bold','ma');T(160,151,'CINEMA SUKA GELAP',22,ivory,'-Bold','ma');line(202)
  T(160,217,'MESIN TAYANG',21,ivory,'','ma');T(160,254,'MODEL K-35   /   SERIES II',15,ivory,'','ma')
 if i==11:
  T(16,12,'CONTROL  /  KAWALAN',20);line(48)
  for y,st in [(69,'LAMPU   /   LAMP'),(147,'GELUNG   /   LOOP'),(224,'MOTOR   /   DRIVE')]:
   T(18,y,st,17);d.line((16,y+30,187,y+30),fill=(120,127,115))
  T(17,291,'PROJECTION DEPARTMENT',13)
 if i==12:
  d.rectangle((6,6,313,313),outline=dk,width=3);T(19,18,'CSG   |   SERVICE',23,dk);line(63,dk,2)
  for j,(a,b) in enumerate([('TYPE','K-35 / II'),('VOLT','240 V'),('FREQ','50 Hz'),('UNIT','GALERI SERI'),('NO.','0268-B')]):
   T(16,79+40*j,a,17,dk);T(106,77+40*j,b,20,dk,'Mono');line(113+40*j,dk)
 if i==14:
  d.rounded_rectangle((11,12,309,308),15,outline=red,width=4);T(160,28,'CSG',55,red,'-Bold','ma');T(160,99,'ARKIB FILEM',27,dk,'-Bold','ma');line(145,red,2)
  T(160,166,'SALINAN  03',25,dk,'Mono','ma');T(160,220,'35 mm   •   24 fps',19,dk,'','ma');T(160,273,'GALERI SERI',15,dk,'','ma')
 if i==15:
  d.rectangle((0,0,319,68),fill=(54,75,68));T(12,8,'GALERI SERI',32);T(16,74,'UNIT KESELAMATAN',24,dk)
  d.rectangle((13,127,95,244),fill=(153,162,145));d.ellipse((36,141,71,181),fill=(76,87,75));d.ellipse((25,184,83,254),fill=(76,87,75));d.rectangle((13,234,96,256),fill=(153,162,145))
  T(108,141,'SYIF MALAM',25,dk);T(108,188,'SECURITY',21,dk);T(108,222,'ID  •  04',21,dk,'Mono');line(265,dk)
  for x in range(16,300,4):
   if (x*43)%17<11:d.rectangle((x,274,x+1+(x%3),302),fill=dk)
 if i==17:
  d.rectangle((5,5,314,314),outline=red,width=3);T(15,16,'GALERI SERI',30,dk);T(15,63,'INTAKE  /  TERIMA',22,red);line(110,dk);T(16,126,'ITEM / BARANG',16,dk);T(17,155,'01       SEALED',22,dk,'Mono');line(206,dk);T(16,222,'SECURITY OFFICE',18,dk);T(16,269,'RECORD • 024',15,dk,'Mono')
 if i==18:
  d.rectangle((7,7,312,312),outline=dk,width=4);T(19,20,'GALERI SERI',27,dk);line(70,dk,2);T(22,92,'CCTV',59,dk);T(23,183,'ARKIB / ARCHIVE',22,dk);line(234,dk);T(22,258,'SHIFT ARCHIVE',22,red,'Mono')
 if i==20:
  # Sepia frame from a fictional night-mall print, drawn at miniature scale.
  d.rectangle((0,0,320,320),fill=(55,40,32));d.rectangle((15,17,276,298),fill=(107,83,58))
  for j in range(9):
   t=j/9;d.polygon([(16+j*5,270-j*7),(68+j*3,108+j),(82+j*4,124+j),(43+j*6,278-j*8)],fill=(71+j*2,58+j*2,43+j))
   d.polygon([(129+j*13,258-j*3),(144+j*12,140+j*2),(156+j*12,123+j*3),(169+j*11,261-j*4)],fill=(68+j*3,57+j*2,45+j))
  d.polygon([(14,298),(144,184),(175,177),(272,298)],fill=(130,102,73))
  for j in range(5):d.line([(29+j*51,288),(145+j*4,180)],fill=(81,66,50),width=2)
  d.rectangle((288,0,303,320),fill=(143,113,77))
  for yy in range(0,320,3):d.line([(289,yy),(294+int(4*math.sin(yy*.37)+3*math.cos(yy*.22)),yy)],fill=(53,42,32),width=2)
 if i==24:
  T(16,26,'ALIRAN FILEM',25,dk);line(76,dk,2)
  for k,(x,y) in enumerate([(63,112),(208,140),(98,236)]):
   d.ellipse((x-13,y-13,x+13,y+13),outline=dk,width=3);T(x+22,y-9,str(k+1),14,dk,'Mono')
  d.line([(63,97),(124,106),(205,124),(213,157),(184,185),(111,225)],fill=dk,width=3);T(22,278,'35 mm  /  THREADING',15,dk)
for i,(key,col,metal,smooth) in enumerate(surfaces):
 y,x=np.mgrid[:S,:S];n=rng.normal(size=(S,S));noise=(gaussian_filter(n,8)*20+gaussian_filter(n,2)*4+n*.34)
 if i in (2,3,4,6,12,13,24):noise+=gaussian_filter(rng.normal(size=(S,1)),(1.4,.1))*2.7
 a=np.array(col)[None,None,:]+noise[:,:,None];im=Image.fromarray(np.uint8(np.clip(a,0,255)));label(i,im)
 d=ImageDraw.Draw(im,'RGBA')
 if i in (0,1,2,3,4,5,6,10,11,12,13,19,23):
  for ix in range(80 if i in (0,1,6,13) else 33):
   xx,yy=rng.integers(18,S-18,size=2); l=rng.uniform(1,19);ang=rng.uniform(0,3.14); c=(198,197,178,int(rng.uniform(12,61)))
   d.line((xx,yy,xx+l*math.cos(ang),yy+l*math.sin(ang)),fill=c,width=1)
 if i in (9,14,15,16,17,18):
  # faint handling grime and paper fibres, not homogeneous procedural white
  for _ in range(320):
   xx,yy=rng.integers(0,S,size=2);d.line((xx,yy,xx+rng.uniform(0,4),yy+rng.uniform(-1,2)),fill=(67,43,26,17),width=1)
 loc=(i%G*S,i//G*S);tex.paste(im,loc)
 mb=np.zeros((S,S,4),np.uint8);mb[:,:,0]=int(255*metal);mb[:,:,1:3]=mb[:,:,0,None]
 mb[:,:,3]=np.uint8(np.clip(255*smooth+noise*2,0,255));mas.paste(Image.fromarray(mb),loc)
 gx,gy=np.gradient(gaussian_filter(n,1)+gaussian_filter(n,4)*3); normal=np.stack([128+gy*9,128-gx*9,np.full_like(n,254)],axis=-1);norm.paste(Image.fromarray(np.uint8(np.clip(normal,0,255))),loc)
tex.save(P/'coatings.jpg',quality=91,subsampling=0);mas.save(P/'metal_smooth.png',optimize=True);norm.save(P/'grain.png',optimize=True)
print('atlas',tex.size)
