"""Offline Service Lift 04 packing, original calibrated PBR atlas."""
from pathlib import Path
import argparse,gzip,io,json,hashlib,struct,os
import numpy as np
from PIL import Image,ImageDraw,ImageFont
from scipy.ndimage import gaussian_filter
from model import FINISHES,model,audit
SIZE=1024
TILE=256
GUTTER=18
FONTDIR=Path(os.getenv('GS_FONT_DIR','/usr/share/fonts/truetype/dejavu'))

def fonts(which,n):
 return ImageFont.truetype(str(FONTDIR/('DejaVuSansMono-Bold.ttf' if which=='mono' else 'DejaVuSans-Bold.ttf')),n)
def words(pixels,slot):
 im=Image.fromarray(np.uint8(np.clip(pixels,0,255)))
 d=ImageDraw.Draw(im)
 def label(st,p,n,c='#e1d3af',f='mono'):
  d.text(p,st,anchor='mm',font=fonts(f,n),fill=c)
 if slot==12:
  d.rounded_rectangle((28,32,227,223),radius=15,outline='#78847d',width=3)
  d.line((49,76,208,76),fill='#80897b',width=2)
  label('LIF SERVIS',(128,56),25)
  label('B1',(128,124),68)
  label('AKSES STAF',(128,184),23,'#d9a565')
 if slot==13:
  d.rounded_rectangle((27,35,228,223),radius=13,outline='#929187',width=3)
  d.line((47,72,209,72),fill='#998a65',width=2)
  label('GALERI SERI',(128,56),24)
  label('04',(128,125),77,'#ddd2b4')
  label('LIF SERVIS',(128,181),24)
 return np.asarray(im).astype(float)

def png(a):
 f=io.BytesIO();Image.fromarray(a).save(f,format='PNG',compress_level=8,optimize=True)
 return f.getvalue()

def maps():
 X,Y=np.meshgrid(np.linspace(-1,1,TILE),np.linspace(-1,1,TILE))
 border=np.maximum(np.abs(X),np.abs(Y))
 A=np.zeros((SIZE,SIZE,3),np.uint8);F=np.zeros((SIZE,SIZE,4),np.uint8);N=np.zeros_like(A)
 for slot,(_,c,metal,gloss) in enumerate(FINISHES):
  rng=np.random.default_rng(8618+slot*233)
  r=rng.normal(0,1,(TILE,TILE))
  bru=gaussian_filter(r,(10 if slot>3 else 19,.34),mode='mirror')
  bru=bru/max(.01,bru.std())
  large=gaussian_filter(r,(14,12),mode='mirror');large/=max(.01,large.std())
  soft=gaussian_filter(r,(3.5,2.0),mode='mirror');soft/=max(.01,soft.std())
  if slot<4:
   # Varied impact bands near caster/hands, with non-repeating fitted jambs.
   val=bru*2.05+large*1.35+soft*.77+r*.5
   wear=np.zeros((TILE,TILE))
   level=Y-.53
   for k in range(12):
    ux,uy=rng.uniform(-.85,.84),rng.uniform(.039,.84)
    lean=rng.uniform(-.095,.086);spread=rng.uniform(.003,.015)
    depth=np.exp(-((Y-uy-(X-ux)*lean)/spread)**2)*np.exp(-((X-ux)/rng.uniform(.035,.17))**2)
    wear+=rng.uniform(.30,1.4)*depth
   dark=3.6*np.exp(-((1-border)/.12)**2)+1.8*np.maximum(0,level)
   colour=val-dark+wear*11.
   h=bru*.24+soft*.36+wear*1.20
   gleam=np.clip(gloss+bru*.035-soft*.021+wear*.06-.09*np.exp(-((Y-.72)/.2)**2),.2,.73)
  elif slot==8:
   # Matte black smoke glass, with subtle indoor dust only. The diode
   # sockets are near-black, not emissive circles posing as active LEDs.
   colour=soft*.52+r*.16
   h=soft*.018;gleam=np.clip(gloss+large*.025,.52,.71)
  elif slot in (5,6,9,14):
   # Dark gunmetal returns and pressed grip with restrained granular relief.
   colour=bru*.40+soft*.70+r*.24
   h=soft*.39+r*.15;gleam=np.clip(gloss+soft*.024,.2,.63)
   if slot==14:
    ribs=np.cos(X*49)*np.cos(Y*5)
    h+=ribs*.227;colour+=ribs*.51
  else:
   colour=bru*.92+soft*.78+r*.30
   h=bru*.28+soft*.24;gleam=np.clip(gloss+soft*.048,.25,.76)
  c=np.array(c,dtype=float)
  image=np.clip(c+colour[:,:,None],0,255)
  if slot in (12,13):image=words(image,slot)
  deriv_y,deriv_x=np.gradient(h)
  vectors=np.stack((-deriv_x*.073,deriv_y*.073,np.ones_like(h)),axis=2)
  vectors/=np.linalg.norm(vectors,axis=2,keepdims=True)
  normal=(vectors*.5+.5)*255 # Blender and packed Unity XY decode.
  mat=np.zeros((TILE,TILE,4),np.uint8);mat[:,:,0]=round(metal*255)
  mat[:,:,1]=232;mat[:,:,2]=231;mat[:,:,3]=np.uint8(np.clip(gleam,0,1)*255)
  dy=(3-slot//4)*TILE;dx=(slot%4)*TILE
  for src,dst in ((image,A),(mat,F),(normal,N)):
   # Pad the actual texture edge rather than let centred atlas UVs gather
   # neighbouring brass or black paint in ordinary mip levels.
   clean=np.asarray(src,dtype=np.uint8)
   dest=np.empty_like(clean)
   core=clean[GUTTER:TILE-GUTTER,GUTTER:TILE-GUTTER]
   dest=np.pad(core,((GUTTER,GUTTER),(GUTTER,GUTTER),(0,0)),mode='edge')
   dst[dy:dy+TILE,dx:dx+TILE]=dest
 return png(A),png(F),png(N)

def packed_uv(slot,u):
 # use the central rasterized swatch (decal or continuous plate grain)
 v=np.array(u,dtype=np.float32)
 v *= (TILE-2*GUTTER-2)/SIZE
 v += np.array([slot%4*TILE+GUTTER+1,slot//4*TILE+GUTTER+1])/SIZE
 return v

def output(root,proof):
 root.mkdir(parents=True,exist_ok=True)
 raw=io.BytesIO()
 raw.write(b'SL41')
 images=maps()
 out={}
 for name,a in zip(('LiftBase','LiftFinish','LiftNormal'),images):
  raw.write(struct.pack('<I',len(a)))
  raw.write(a)
  if proof:(proof/(name+'.png')).write_bytes(a)
 for high in (False,True):
  parts=model(high)
  result=audit(parts)
  out['high' if high else 'low']=result
  raw.write(struct.pack('<B',len(parts)))
  for name,g in parts.items():
   n=name.encode('ascii');triangles=list(g.tri())
   raw.write(struct.pack('<B',len(n)));raw.write(n)
   raw.write(struct.pack('<I',3*len(triangles)))
   vert=[]
   for slot,points,uv in triangles:
    for xyz,uv0 in zip(points,packed_uv(slot,uv)):vert.append((*xyz,*uv0))
   raw.write(np.array(vert,dtype='<f4').tobytes())
 b=gzip.compress(raw.getvalue(),compresslevel=8,mtime=0)
 assert len(b)<2_650_000 and raw.tell()<4_100_000
 file=root/'ServiceLift04.bytes'
 file.write_bytes(b)
 rec={'sha256':hashlib.sha256(b).hexdigest(),'bytes':len(b),'expanded':raw.tell(),'imageBytes':list(map(len,images)),'tiers':out}
 if proof:(proof/'stats.json').write_text(json.dumps(rec,indent=2))
 print(rec['sha256'],rec['bytes'],'bytes')
 for k,c in out.items():print(k,sum(q['tris']for q in c.values()),{n:q['tris']for n,q in c.items()})

if __name__=='__main__':
 ap=argparse.ArgumentParser()
 ap.add_argument('--out',type=Path,default=Path(__file__).resolve().parents[2]/'Assets/Resources/ServiceLift04')
 ap.add_argument('--proof',type=Path)
 a=ap.parse_args()
 if a.proof:a.proof.mkdir(parents=True,exist_ok=True)
 output(a.out,a.proof)

