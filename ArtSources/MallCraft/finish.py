"""1989 Galeri Seri conservation finishes; generated from scratch, no external maps.
Reference toolchain Python 3.12, numpy 2, scipy 1, Pillow 13, DejaVu fonts.
Coordinates in PBR strips have an eight-texel edge bleed guard.
"""
import math, io, os
from pathlib import Path
import numpy as np
from scipy.ndimage import gaussian_filter
from PIL import Image, ImageFont, ImageDraw
S=128; W=S*8
finishes=[
 # Key, sRGB, metallic, gloss, pattern
 ('bronze','b78b55',.74,.55,'brushed'),('steel','a3a8a3',.75,.58,'brushed'),
 ('nickel','61686b',.67,.39,'brushed'),('edge','d7ba84',.81,.66,'brushed'),
 ('black','24272a',.34,.36,'coating'),('gum','222124',.04,.31,'peel'),
 ('oak','976342',.04,.43,'walnut'),('teak','653b2a',.03,.48,'walnut'),
 ('limestone','cfbea0',.035,.45,'stone'),('quartz','e0d5bd',.05,.58,'stone'),
 ('jade','214840',.075,.54,'stone'),('basalt','3a3833',.09,.52,'stone'),
 ('crackle','d5ccc0',.03,.24,'peel'),('screen','45453e',.58,.27,'perforated'),
 ('anodized','82705c',.67,.38,'brushed'),('leaf','537435',0,.34,'leaf'),
 ('green','285335',0,.28,'leaf'),('paper','d5cbb4',0,.18,'linen'),
 ('kraft','ae8257',0,.25,'linen'),('canvas','b6c6bb',0,.21,'linen'),
 ('hessian','a48368',0,.24,'linen'),('tape','bf9257',.02,.68,'brushed'),
 ('cream','e1dfd1',.12,.5,'coating'),('maroon','652620',.14,.52,'coating'),
 ('petrol','23605a',.1,.51,'coating'),('blue','1f344d',.08,.55,'coating'),
 ('latte','9d634e',.07,.42,'coating'),('plum','583048',.19,.53,'coating'),
 ('gold','e3a02c',.065,.46,'coating'),('red','b3281f',.1,.42,'coating'),
 ('fret','916f46',.63,.43,'fret'),('cane','aaa17b',.02,.31,'cane'),
]
names=[v[0] for v in finishes]+['monogram','wave','shipping','hold','alert','tasting','nocart','vent',
 'l1','l2','l3','l4','mark','art','cosmetics','forms',
 'batch','sealed','asset','woodstrip','archive','load','receipt','grate',
 'ceramic','blossom','honey','fold','bamboo','fan','adorn','stripes']
assert len(names)==64
def rgb(s): return tuple(bytes.fromhex(s))
def slot(name):
 i=names.index(name)
 return (i%8,i//8)
def uv(name,a,b):
 i,j=slot(name)
 return round(((i*S+9+(S-18)*a)/W)*65535),round((1-((j*S+9+(S-18)*(1-b))/W))*65535)
def text(d,x,y,w,h,s,col,bold=True,serif=False):
 base=str(Path(os.environ.get('GS_FONT_DIR','/usr/share/fonts/truetype/dejavu'))/'DejaVu')
 path=base+('Serif' if serif else 'Sans')+('-Bold' if bold else '')+'.ttf'
 f=ImageFont.truetype(path,80); bx=f.getbbox(s)
 pic=Image.new('L',(bx[2]-bx[0]+2,bx[3]-bx[1]+2),0)
 ImageDraw.Draw(pic).text((1-bx[0],1-bx[1]),s,font=f,fill=255)
 p=pic.resize((w,h),Image.Resampling.LANCZOS)
 d.bitmap((x,y),p,fill=rgb(col))
def ticket(name,bitmap,rng):
 # Authored ornamental and maintenance plates; colours are non-emissive.
 gold='dcbb7f'; p='e1d9c0'; b='1e2625'; g='21463f'; r='9a2e20'
 def bg(h): d.rectangle((0,0,127,127),rgb(h))
 def border(q,h,w=2): d.rectangle((q,q,127-q,127-q),outline=rgb(h),width=w)
 def small(x,y,w,h,s,c,**kw): text(d,x,y,w,h,s,c,**kw)
 def rose(x,y,rad,pts,c,th=1,phase=0):
  poly=[(x+math.cos(i*math.pi/pts+phase)*rad*(1 if i%2==0 else .512),
         y+math.sin(i*math.pi/pts+phase)*rad*(1 if i%2==0 else .512)) for i in range(2*pts)]
  d.line(poly+poly[:1],fill=rgb(c),width=th,joint='curve')
 d=ImageDraw.Draw(bitmap)
 if name=='stripes':
  # Ordinal 63 is kept for old meshes: Bedak Berani's finish is now a powder-compact
  # inlay set into an aubergine surround, with low-contrast fan chasing.
  bg('3d384e')
  d.polygon([(9,11),(118,11),(111,64),(64,112),(17,64)],fill=rgb('413b53'))
  d.polygon([(64,16),(114,27),(101,84),(64,105),(27,84),(14,27)],fill=rgb('473d55'))
  d.line([(12,29),(12,12),(28,12)],fill=rgb('9b777f'),width=2)
  d.line([(100,12),(116,12),(116,29)],fill=rgb('9b777f'),width=2)
  d.line([(12,100),(12,116),(28,116)],fill=rgb('9b777f'),width=2)
  d.line([(100,116),(116,116),(116,100)],fill=rgb('9b777f'),width=2)
  for i in range(7):
   q=(i-3)*.257
   a=(round(64+math.sin(q)*10),round(107-math.cos(q)*11))
   z=(round(64+math.sin(q)*48),round(106-math.cos(q)*42))
   d.line((a,z),fill=rgb('5b485c'),width=2)
  d.line([(38,59),(44,41),(61,31),(79,31),(89,46),(95,64),(38,64),(38,59)],
         fill=rgb('d6a09e'),width=4,joint='curve')
  d.polygon([(48,56),(54,45),(66,39),(75,39),(80,44),(73,56)],fill=rgb('eed3b1'))
  d.line([(35,65),(37,73),(47,81),(82,86),(93,79),(97,68),(35,65)],fill=rgb('d6a09e'),width=4,joint='curve')
  d.line([(43,73),(57,74),(75,76),(87,79)],fill=rgb('ad757a'),width=2)
  for a,b in [(27,44),(102,43),(85,94),(43,97)]:
   d.polygon([(a,b-4),(a+2,b),(a,b+4),(a-2,b)],fill=rgb('d6a09e'))
 elif name=='cosmetics':
  bg('f2e8d8');border(12,'917652')
  small(23,21,82,14,'S É R U M',b,serif=True)
  rose(64,59,17,8,'967b55',2)
  small(25,82,78,9,'BOTANICAL',b)
  small(35,97,58,8,'100 ml',b,bold=False)
 elif name=='receipt':
  bg('ede4cb');border(11,b)
  small(20,19,86,19,'GALERI  SERI',b)
  small(21,53,86,13,'DISPLAY',b,bold=False)
  d.line((17,76,112,76),fill=rgb(b),width=2)
  small(21,87,86,19,'PAMERAN',b)
 elif name=='tasting':
  bg('ede4ca');border(11,'674631')
  rose(64,44,23,6,'8d4a2e',2);rose(64,44,16,6,'6d732b',1,math.pi/6)
  small(21,73,86,13,'HANDCRAFT',b)
  small(31,93,66,9,'K U A L A    L U M P U R',b,bold=False)
 elif name=='forms':
  bg('e2daca');border(11,b,1)
  small(15,17,98,13,'GALERI  SERI    /   L2',b)
  for k in range(4):
   t=37+18*k
   d.line((16,t,111,t),fill=rgb(b),width=1)
   d.line((16,t+4,51,t+4),fill=rgb(b),width=2)
   d.line((16,t+8,34,t+8),fill=rgb(b),width=1)
  d.line((79,37,79,109),fill=rgb(b),width=1)
  d.ellipse((83,60,108,88),outline=rgb(r),width=2)
  small(87,67,16,12,'GS',r)
 elif name in ['monogram','art','mark']:
  bg(g if name!='art' else b); border(12,gold);border(16,gold,1)
  if name=='monogram':
   small(30,28,68,53,'GS',gold,serif=True);small(31,90,66,10,'G A L E R I   S E R I',p)
  if name=='art':
   rose(64,52,32,8,gold,2);rose(64,52,26,8,p,2,math.pi/8)
   small(26,89,76,11,'BUNGA   1989',gold)
  if name=='mark':
   rose(64,64,44,8,gold,2);rose(64,64,38,8,gold,2,math.pi/8)
   rose(64,64,22,4,p,3,.785);rose(64,64,18,4,p,2)
 elif name in ('shipping','batch','sealed','asset','archive','load'):
  bg(p);border(11,b)
  for i in range(15,113,2):
   if rng.random()<.64:d.line((i,85,i,110),fill=rgb(b),width=int(rng.integers(1,3)))
  small(16,17,95,10,'GALERI SERI   •   KL',b)
  sn={'shipping':'STOR L2','batch':'B / 01','sealed':'STOK','asset':'M / 04','archive':'ARKIB','load':'18 KG'}[name]
  small(17,35,93,24,sn,b);small(18,66,89,11,'INVENTORI  0718',b)
 elif name in ['hold','alert','nocart']:
  bg('e0bb59'); border(12,b)
  c=b
  if name=='hold':
   d.ellipse((48,18,67,37),fill=rgb(c))
   d.line([(60,41),(53,69),(51,84)],fill=rgb(c),width=8)
   d.line([(60,42),(77,61),(89,48)],fill=rgb(c),width=6)
   d.line([(75,36),(95,76)],fill=rgb(c),width=6)
   small(20,90,88,10,'PEGANG SUSUR',b)
  elif name=='nocart':
   d.line([(32,35),(43,35),(50,66),(85,66),(93,45),(48,45)],fill=rgb(b),width=4)
   for x in [51,82]:d.ellipse((x-5,69,x+5,79),fill=rgb(b))
   d.ellipse((26,17,102,89),outline=rgb(r),width=5);d.line((37,24,90,76),fill=rgb(r),width=7)
   small(21,96,86,8,'DILARANG TROLI',b)
  else:
   if name=='alert':
    d.line([(64,20),(26,81),(102,81),(64,20)],fill=rgb(c),width=5)
    small(60,43,8,30,'!',c)
   small(19,89,90,11,'AWAS',c)
 elif name in ['l1','l2','l3','l4']:
  bg('262825');border(12,gold)
  first='LIF'
  second='0'+name[-1]
  small(36,22,56,14,first,gold);small(29,44,70,50,second,p,bold=False)
 elif name in ['vent','grate']:
  bg('3e4242');border(9,'8f9693')
  for j in range(14,116,8 if name=='vent' else 5):
   d.line((12,j,115,j),fill=rgb('878c8b'),width=2)
   d.line((12,j+2,115,j+2),fill=rgb('181d1c'),width=3)
  for x in [16,109]:d.line((x,10,x,117),fill=rgb('9ea391'),width=2)
 elif name in ['woodstrip','bamboo']:
  bg('644731')
  for k in range(0,128,11):
   d.rectangle((k,0,k+7,128),fill=rgb('a8825f' if name=='woodstrip' else 'b49663'))
   d.line((k,0,k,128),fill=rgb('ded0a5'))
   d.line((k+7,0,k+7,128),fill=rgb('503328'))
   if name=='bamboo':d.line((k,26+k%43,k+7,26+k%43),fill=rgb('76502f'),width=2)
 else:
  bg({'blossom':r,'honey':'84552f','ceramic':'365657','wave':'29423d',
      'fold':'704123','fan':'433024','adorn':'282622'}[name])
  if name in ['wave','fan']:
   for i in range(-28,170,23):
    for j in range(-24,170,12):
     q=(j//12%2)*11
     d.arc((i+q-10,j-10,i+q+10,j+10),180,360,fill=rgb(gold),width=1)
  elif name=='adorn':
   for i in range(0,129,18):
    d.line([(i,14),(i-9,64),(i,115),(i+9,64),(i,14)],fill=rgb(gold),width=2)
  else:
   for i in range(9,121,27):
    for j in range(9,121,27):
     rose(i+13.5,j+13.5,13,4 if name=='ceramic' else 6,gold,1)
     if name!='honey':rose(i+13.5,j+13.5,7,4,p,1,.785)
 return np.asarray(bitmap,dtype=float).copy()
def make(out=None):
 rng=np.random.default_rng(1989)
 y,x=np.mgrid[:S,:S]
 base=np.zeros((W,W,3),np.uint8); mg=np.zeros((W,W,4),np.uint8)
 norm=np.zeros((W,W,3),np.uint8)
 def field(a,b=None):
  f=gaussian_filter(rng.standard_normal((S,S)),(a,b if b is not None else a),mode='wrap')
  return f/f.std()
 for i,key in enumerate(names):
  noise=field(.28); baseH=field(5)
  if i<len(finishes):
   name,colour,metal,gloss,pattern=finishes[i]
   c=np.asarray(rgb(colour),dtype=float)[None,None,:]; surf=noise+baseH*.8
   micro=noise*.05
   if pattern=='brushed':
    lines=field(.19,10); topo=field(4,16)
    surf=lines*5+topo*3+noise*1.8; micro=.025*lines+.012*noise
    for k in range(7):
     a,b=rng.integers(8,100,size=2)
     surf[a,a//2:b+20]+=rng.uniform(4,19)
   elif pattern=='stone':
    tone=field(14)+field(4)*.3+field(1)*.075
    vein=(np.maximum(0,1-np.abs(tone+1.26)*5))**1.65
    surf=field(4)*4.9+tone*6+noise*3.8-vein*25
    micro=.028*noise-.04*vein
   elif pattern=='walnut':
    lean=field(12)*.6+2*np.sin(x*.017)+y
    band=np.sin(lean*.69+field(3,18)*.85)
    surf=field(.58,15)*8+field(1.8,11)*4+band*5+noise*1.5
    micro=surf*.005
   elif pattern=='perforated':
    ds=((x+(y//6%2)*3)%6-2.5)**2+(y%6-2.5)**2
    surf=surf*3-40*(ds<4)+21*((ds>=4)&(ds<7));micro=surf*.014
   elif pattern in ('linen','cane'):
    s=2 if pattern=='linen' else 4
    weave=(np.sin(x*math.pi/s)+np.sin(y*math.pi/s)*np.sign(np.cos(x*math.pi/s)))*(.7 if s==2 else 1.6)
    surf=surf*3+weave*7;micro=weave*.11
   elif pattern=='fret':
    tile=np.sin(x*.65+y*.15)*np.cos(y*.63-x*.15)
    surf=surf*2+np.where(np.abs(tile)<.4,-63,27);micro=.005*surf
   elif pattern=='leaf':
    surf=5*field(5)+field(.4,15)*4+6*np.sin(.64*x-np.abs(y-64)*.91)+19*np.exp(-np.abs(y-64)/1.7)
    micro=.004*surf
   else:
    surf=surf*3+.8*field(1);micro=surf*(.019 if pattern=='peel' else .008)
   col=c+surf[:,:,None]
  else:
   col=ticket(key,Image.new('RGB',(S,S)),rng)
   metal,gloss=(.43,.51) if key in ('monogram','mark','art','l1','l2','l3','l4','vent','grate','adorn') else (.045,.33)
   micro=col[:,:,0]*.001
   if key in ('grate','vent','woodstrip','bamboo','adorn'):micro*=4
  dh,dw=np.gradient(micro)
  n=np.dstack([-dw,dh,np.ones_like(dw)]);n/=np.linalg.norm(n,axis=-1,keepdims=True)
  # Keep the normal map valid on WebGL with either XYZ or RG-packed decoding.
  normal=np.clip(128+127*n,0,255).astype('uint8')
  mask=np.zeros((S,S,4),np.uint8);mask[:,:,0]=round(metal*255)
  mask[:,:,3]=np.clip(np.round((gloss*255+baseH*(7 if i<32 else 0))/4)*4,0,255)
  row=i//8*S;column=i%8*S
  for src,dst in [(col,base),(mask,mg),(normal,norm)]:
   src=np.clip(src,0,255).astype('uint8')
   if i<32:src=np.clip(np.round(src/3.)*3,0,255).astype('uint8') if dst is base else src
   if dst is norm:
    src=(np.clip(np.round((src.astype(float)-128)/4.)*4+128,0,255)).astype('uint8')
   dst[row:row+S,column:column+S]=np.pad(src[7:-7,7:-7],((7,7),(7,7),(0,0)),mode='edge')
 data=[]
 for name,ar in [('paint',base),('finish',mg),('relief',norm)]:
  stream=io.BytesIO()
  Image.fromarray(ar).save(stream,'PNG',optimize=True)
  data.append(stream.getvalue())
  if out:(Path(out)/(name+'.png')).write_bytes(data[-1])
 return data
if __name__=='__main__':
 print([len(s) for s in make('.')])
