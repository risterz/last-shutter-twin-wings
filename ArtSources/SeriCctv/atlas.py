"""Original, photo-independent molded/printed CCTV materials. 1024x1024.
Uses Python 3.10+, numpy, scipy and Pillow; no external artwork.
"""
from pathlib import Path
import sys,argparse,json,re,hashlib
from PIL import Image,ImageDraw,ImageFont
import numpy as np
from scipy.ndimage import gaussian_filter
p=Path(__file__).resolve().parent
ap=argparse.ArgumentParser()
ap.add_argument('--out',type=Path,default=p.parents[1]/'Assets/Resources')
ap.add_argument('--meta',type=Path,required=True,help='existing project Assets/Resources/Corridor folder')
a=ap.parse_args()
d=a.out.resolve();d.mkdir(parents=True,exist_ok=True)
N=256
rng=np.random.default_rng(761391)
font='/usr/share/fonts/truetype/dejavu/DejaVuSans.ttf'
bold='/usr/share/fonts/truetype/dejavu/DejaVuSans-Bold.ttf'
mono='/usr/share/fonts/truetype/dejavu/DejaVuSansMono.ttf'
def label(image,txt,xy,size,shade,kind=font,anchor='mm'):
    f=ImageFont.truetype(kind,size)
    ImageDraw.Draw(image).text(xy,txt,font=f,fill=shade,anchor=anchor)
def out(name,map,typ,clamp=True,mip=True):
    Image.fromarray(map).save(d/(name+'.png'),optimize=True)
    meta=(a.meta/(typ+'.png.meta')).read_text()
    meta=re.sub(r'guid: [0-9a-f]+','guid: '+hashlib.md5(('Seri Cctv 12|'+name).encode()).hexdigest(),meta)
    if clamp:
        meta=meta.replace('wrapU: 0','wrapU: 1').replace('wrapV: 0','wrapV: 1')
        meta=meta.replace('aniso: 8','aniso: 2').replace('mipBias: -0.25','mipBias: 0')
    if not mip:meta=meta.replace('enableMipMap: 1','enableMipMap: 0').replace('filterMode: 2','filterMode: 1')
    (d/(name+'.png.meta')).write_text(meta)
    print(name,map.shape,(d/(name+'.png')).stat().st_size)
keys=['case','face','dark','key','ochre','rubber','metal','glass','folder','paper','sticker','joystick','caps','captions','foam','cable']
swatches=[('313936',0,.38,.056),('414944',0,.45,.047),('151c18',0,.33,.053),('b9b6a3',0,.43,.046),
    ('af7836',0,.39,.056),('292e2b',0,.30,.062),('a3a49a',181,.58,.088),('25423d',21,.63,.028),
    ('65583c',0,.26,.072),('c8b792',0,.24,.054),('414944',0,.42,.042),('414944',0,.38,.042),
    ('535750',0,.44,.034),('393f3b',0,.39,.040),('151a16',0,.23,.071),('2b2b26',0,.28,.06)]
S=N*4
al=np.zeros((S,S,3),np.uint8)
mp=np.zeros((S,S,4),np.uint8)
bn=np.zeros((S,S,3),np.uint8)
em=np.zeros_like(al)
boxes={}
def box(i,x,y,w,h):
    return (i%4*N+x,i//4*N+y,w,h)
def record(name,i,x,y,w,h):
    boxes[name]=list(box(i,x,y,w,h))
def local(i,img):
    x,y,*_=box(i,0,0,0,0);al[y:y+N,x:x+N]=np.array(img)
ux,uy=np.meshgrid(np.arange(N),np.arange(N))
for i,k in enumerate(keys):
    v,met,gloss,bump=swatches[i]
    f=np.array(tuple(bytes.fromhex(v)),dtype='f')
    grain=rng.normal(size=(N,N)).astype('f')
    specks=gaussian_filter(grain,.84);specks/=specks.std()
    clouds=gaussian_filter(grain,4.2);clouds/=clouds.std()
    smears=gaussian_filter(grain,25);smears/=smears.std()
    brush=gaussian_filter(grain,(.39,4.7));brush/=brush.std()
    glare=np.clip((ux-128)**2+(uy-94)**2,0,22000)/22000
    n=.032*clouds+.027*smears+.016*grain
    if k=='metal':n+=.036*brush
    if k in ('paper','folder','rubber','foam'):n+=.032*specks
    if k in ('case','face','key','ochre'):n+=.031*(glare-.5)+.021*specks
    wet=np.maximum(0,smears-.70)*.034
    pnt=f[None,None,:]*(.985+n[:,:,None])
    x,y,*_=box(i,0,0,0,0)
    al[y:y+N,x:x+N]=np.uint8(np.clip(pnt,0,255))
    r=np.clip(gloss+.018*clouds+.028*brush+wet,0,1)
    mp[y:y+N,x:x+N,0]=met;mp[y:y+N,x:x+N,3]=np.uint8(255*r)
    rel=gaussian_filter(.17*clouds+.085*grain+.08*specks,.78)
    if k=='metal':rel+=.17*brush
    gy,gx=np.gradient(rel*bump*18)
    vec=np.stack((-gx,gy,np.ones_like(gx)),axis=-1);vec/=np.linalg.norm(vec,axis=2)[:,:,None]
    bn[y:y+N,x:x+N]=np.uint8(np.clip(127.5*(1+vec),0,255))
    record(k,i,12,12,232,232)
def img(i):
    x,y,*_=box(i,0,0,0,0)
    return Image.fromarray(al[y:y+N,x:x+N].copy())
# Bound shift log with locally authored headings, plain non-quest notes.
j=9;im=img(j);pen=ImageDraw.Draw(im)
pen.rounded_rectangle((19,17,238,237),radius=9,fill='#c5b895',outline='#ada178',width=2)
pen.rectangle((19,17,238,50),fill='#3c4b3f')
label(im,'GALERI SERI',(128,36),21,'#eee4c1',bold)
label(im,'BUKU CATATAN SYIF',(128,67),16,'#363a30',bold)
label(im,'MASA     CATATAN',(129,89),14,'#615940',mono)
for i in range(5):
    yy=106+i*23
    pen.line((33,yy,223,yy),fill='#938867',width=1)
for i,(t,jj) in enumerate((('Ronda selesai',0),('Laporkan pintu',2))):
    label(im,t,(91,117+jj*23),13,'#4b584e',font,'lm')
pen.line((79,97,79,219),fill='#9a8965',width=2)
pen.arc((34,109,66,133),8,309,fill='#605f4e',width=2)
local(9,im)
record('log',9,18,17,221,221)
# Badge printed onto black laminated housing (original title / icon).
im=img(10);p2=ImageDraw.Draw(im)
p2.rounded_rectangle((11,13,245,78),radius=8,fill='#263931',outline='#92947d',width=2)
p2.rectangle((20,24,42,66),fill='#b7824a')
p2.line((25,54,36,35),fill='#ede5c9',width=3)
label(im,'GALERI  SERI',(147,34),20,'#e2d6b3',bold)
label(im,'KAWALAN  /  GS-03',(146,59),14,'#c1b791',mono)
p2.rounded_rectangle((11,100,245,167),radius=8,fill='#292f2b',outline='#697a6c',width=2)
label(im,'PANTAU  /  RELAY',(128,122),19,'#dbd3b9',bold)
label(im,'MEDAN SELERA',(126,146),15,'#a6aa8e',mono)
p2.rounded_rectangle((11,184,245,246),radius=8,fill='#303734',outline='#878778',width=2)
label(im,'MIK   /   AUDIO',(128,216),23,'#d8ccad',mono)
local(10,im)
record('badge03',10,11,13,234,65)
record('badgeFood',10,11,100,234,67)
record('mic',10,11,184,234,62)
# Rotor scale, caution arc, and small physical directional arrows.
im=img(11);pp=ImageDraw.Draw(im)
pp.ellipse((18,18,238,238),outline='#899786',width=3);pp.ellipse((34,34,222,222),outline='#727d69',width=2)
for k in range(32):
    h=k*np.pi/16
    r0=101 if k%8==0 else 104
    pp.line((128+r0*np.cos(h),128+r0*np.sin(h),128+110*np.cos(h),128+110*np.sin(h)),fill='#d2ceaf',width=2)
label(im,'PAN / TILT',(128,203),17,'#d6ccad',mono)
local(11,im);record('pan',11,9,9,238,238)
# Separate installed channel key legends; worn through to molded polymer.
im=img(12);caps=['01','02','03','04','05','06','A','B','C']
pp=ImageDraw.Draw(im)
for j,key in enumerate(caps):
    xx=8+(j%3)*82;yy=8+(j//3)*82
    mx,my=xx+38,yy+38
    bc=['#43524a','#45534c','#495951','#465650','#454e47','#49584a','#5b674a','#65594a','#5b6453'][j]
    pp.rounded_rectangle((xx,yy,xx+76,yy+76),radius=13,fill=bc)
    pp.rounded_rectangle((xx+3,yy+3,xx+73,yy+73),radius=11,outline='#62736a',width=1)
    label(im,key,(mx,my+1),33,'#e6d8b4',bold)
    pp.line((mx-16,my+24,mx+16,my+24),fill='#a6a189',width=2)
    record('cap'+key,12,xx+1,yy+1,74,74)
local(12,im)
# One texture page of original, compact physical operation legends.
im=img(13);pp=ImageDraw.Draw(im)
ss=[('< PREV     Q / NEXT >',19),('E / VIEW    R / RADIO',22),('PEGANG E  /  HOLD E',20),('PORT   /   01 - 06',21),('FEED   /   LIVE',21),('CAMERA   /   CONTROL',18)]
for j,(txt,size) in enumerate(ss):
    yy=8+j*40
    pp.rounded_rectangle((8,yy,247,yy+35),radius=6,fill='#282f2a',outline='#768074',width=1)
    label(im,txt,(126,yy+18),size,'#ded2b0',mono)
    record('legend'+str(j),13,8,yy,239,35)
local(13,im)
# Wear applied only after composing typography; never enough to lose a digit.
n=np.array(al,dtype='f')
r=rng.normal(size=(S,S)).astype('f')
am=gaussian_filter(r,(.65,2.15));am/=am.std()
n=n*(.998+r[:,:,None]*.017)
for j in (0,1,4,5,6,11,12,13):
    x,y,*_=box(j,0,0,0,0)
    cut=np.clip((am[y:y+N,x:x+N]-2.43)*.38,0,.4)
    tip=np.array([92.,98.,90.])
    n[y:y+N,x:x+N]=n[y:y+N,x:x+N]*(1-cut[:,:,None])+cut[:,:,None]*tip
for k in ['log','badge03','badgeFood','mic','pan']+['cap'+s for s in caps]+['legend'+str(j) for j in range(6)]:
    x,y,w,h=boxes[k]
    z=n[y:y+h,x:x+w]
    e=np.clip((z.min(axis=-1)-85)*.34,0,67)
    em[y:y+h,x:x+w]=np.stack([e,e*.91,e*.74],axis=-1)
out('SeriCctvBody',np.uint8(np.clip(n,0,255)),'Stone')
def trim(v):
    # Non-typographic scalar and normal maps need only half the resolution.
    return np.asarray(Image.fromarray(v).resize((512,512),Image.Resampling.BOX))
out('SeriCctvNormal',trim(bn),'StoneRelief')
out('SeriCctvFinish',trim(mp),'StoneFinish')
out('SeriCctvInk',trim(em),'Stone')
# Runtime micro LCD strip: each row padded to prevent adjacent channel bleed.
states=['SIAP / READY','CAM 01','CAM 02','CAM 03','CAM 04','CAM 05','CAM 06','CAM A','CAM B','CAM C','TIADA ISYARAT']
W,H=256,512;pitch=40
im=Image.new('RGB',(W,H),'#122822');pen=ImageDraw.Draw(im)
for j,s in enumerate(states):
    yy=j*pitch+1
    pen.rounded_rectangle((3,yy+2,252,yy+35),radius=7,fill='#152c25',outline='#3f6653',width=1)
    pen.ellipse((14,yy+12,25,yy+23),fill='#9aaf74' if j not in (0,10) else '#d29f66')
    label(im,s,(37,yy+20),22 if j in (0,10) else 25,'#b9d29d',mono,'lm')
    for k in range(3):
        pen.line((219,yy+11+6*k,238,yy+11+6*k),fill='#649978',width=1)
out('SeriCctvDigits',np.array(im),'Stone',mip=False)
(p/'atlas.json').write_text(json.dumps(dict(size=[S,S],uv=boxes),indent=2))
