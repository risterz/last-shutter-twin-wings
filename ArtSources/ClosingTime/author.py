#!/usr/bin/env python3
"""Galeri Seri / Closing Time • original procedural surface paintings.

Run from any path: python ArtSources/ClosingTime/author.py
Requires Python 3.12, NumPy, SciPy and Pillow >= 12 (BCn encoder).
All colour is authored in display space; all normals, masks and illumination
are linear. Dimensions and origins in metres, height fields in texels.
The generated RMS2 is a runtime packet, not an image to import via Unity.
"""
from __future__ import annotations
from pathlib import Path
import gzip, io, struct, sys, hashlib, argparse
import numpy as np
from scipy import ndimage as nd
from PIL import Image, ImageDraw
from probes import radiance, floor_light
ASSETS = Path(__file__).resolve().parents[2] / "Assets"
F=np.float32
U=np.uint8
TAU=np.pi*2
def smooth(lo,hi,q):
    h=np.clip((q-lo)/(hi-lo),0,1)
    return h*h*(3-2*h)
def saturate(a): return np.clip(np.rint(a),0,255).astype(U)
def blurred(a,sigma): return nd.gaussian_filter(a,sigma,mode='wrap')
def rgb(c,offset=0): return np.array(c,dtype=F)+np.asarray(offset)[...,None]
def mix(a,b,t): return a+(b-a)*np.asarray(t)[...,None]

class Material:
    def __init__(self,index,n):
        self.index=index
        self.n=n
        self.rng=np.random.default_rng(19891207+index*2593)
        t=(np.arange(n,dtype=F)+.5)/n
        self.x,self.y=np.meshgrid(t,t)
    def noise(self,nx,ny=None):
        """Smooth periodic random field, independent frequency on each axis."""
        ny=nx if ny is None else ny
        v=self.rng.standard_normal((ny,nx),dtype=F)
        if nx==ny==self.n: return v
        q=nd.map_coordinates(v, (self.y*ny,self.x*nx), order=3,mode='grid-wrap')
        return (q-q.mean())/max(.001,q.std())
    def fbm(self,x=3,y=None,depth=6,decay=.57):
        y=x if y is None else y
        a=self.noise(x,y)
        for i in range(1,depth):
            a+=decay**i*self.noise(min(x<<i,self.n),min(y<<i,self.n))
        return a
    def surface(self,albedo,height,metal,polish):
        # Centred differences cross tile boundaries; DXT5nm stores A/G.
        u=(np.roll(height,1,axis=1)-np.roll(height,-1,axis=1))*.5
        v=(np.roll(height,1,axis=0)-np.roll(height,-1,axis=0))*.5
        rec=127.5/np.sqrt(1+u*u+v*v)
        normal=np.empty((*self.x.shape,4),U)
        normal[...,0]=normal[...,2]=255
        normal[...,1]=saturate(127.5+v*rec)
        normal[...,3]=saturate(127.5+u*rec)
        coat=np.zeros_like(normal)
        coat[...,0]=saturate(metal)
        coat[...,3]=saturate(polish)
        return saturate(albedo),normal,coat
    def chips(self,nchips,width,spread,aspect=.66):
        # Irregular crushed-stone inclusions clipped onto opposite tile edges.
        n=self.n
        ids=Image.new('L',(n,n))
        canvas=ImageDraw.Draw(ids)
        for _ in range(nchips):
            a,b=self.rng.uniform(0,n,2)
            t=self.rng.random()*TAU
            dx=np.cos(t); dy=np.sin(t)
            number=self.rng.integers(4,9)
            radii=self.rng.uniform(.55,1.14,number)*min(width*2.6,self.rng.lognormal(np.log(width),spread))
            angles=(np.arange(number)+self.rng.uniform(-.23,.23,number))*TAU/number
            xs=np.cos(angles)*radii
            ys=np.sin(angles)*radii*self.rng.uniform(.30,1)*aspect
            px=a+xs*dx+ys*dy; py=b+ys*dx-xs*dy
            mark=int(self.rng.integers(1,255))
            for i in ([0,n] if px.min()<0 else [0,-n] if px.max()>n else [0]):
                for j in ([0,n] if py.min()<0 else [0,-n] if py.max()>n else [0]):
                    canvas.polygon(list(zip(px+i,py+j)),fill=mark)
        return np.asarray(ids)
    def module(self,m,offset=0):
        u=((self.x*m+offset)%1)
        v=(self.y*m)%1
        distance=np.minimum(np.minimum(u,1-u),np.minimum(v,1-v))*self.n/m
        cell=self.rng.uniform(-1,1,(m,m)).astype(F)[(self.y*m).astype(int),((self.x*m+offset)%m).astype(int)]
        return distance,cell
    def wipe(self,count=9):
        # Faint circular burnishing in the clear coat, never painted black.
        out=np.zeros_like(self.x)
        for _ in range(count):
            ax,ay=self.rng.random(2); r=self.rng.uniform(.026,.19)
            x=(self.x-ax+.5)%1-.5; y=(self.y-ay+.5)%1-.5
            d=np.sqrt(x*x+y*y)
            o=abs(d-r)
            a=self.rng.random()*TAU
            arc=smooth(.27,.96,(x*np.cos(a)+y*np.sin(a))/np.maximum(d,.001))
            out+=np.exp(-o*170)*arc*(.5+.5*np.sin(d*841))
        return out
    def pavement(self,public):
        # 800-mm large polished champagne terrazzo or 600-mm honed slate.
        n=self.n
        distance,cell=self.module(4 if public else 3)
        fine=self.noise(n)
        flaw=self.fbm(5,8,6,.73)
        drift=self.fbm(5,4,7,.60)
        sand=self.noise(n//3)
        fleck=self.noise(n//2)
        vein=np.exp(-abs(flaw+.5*drift)*7.5)
        dirt=smooth(.85,2.9,self.noise(12,14)+self.noise(44,39)*.52)
        base=(187,177,158) if public else (135,132,126)
        c=rgb(base,cell*6+5.9*drift+3*fine+1.4*sand+4.5*fleck-3*dirt)
        c+=rgb((1.9,1,-2))*flaw[...,None]
        c+=rgb((11,13,15))*(vein*(1.4 if public else 2))[...,None]
        chips=self.chips(9320 if public else 1700,2.35,.61)
        # Limestone flecks, ochre calcite, smoky quartz, and scattered pyrite.
        palette=self.rng.choice(6,256,p=[.32,.19,.19,.14,.12,.04])
        colors=np.array([(224,217,196),(170,153,126),(239,232,220),(124,122,113),
                         (158,139,114),(86,83,79)],F)[palette]
        if not public: colors=colors*.74+np.array((-4,1,7),F)
        inclusions=(chips!=0).astype(F)
        c=mix(c,colors[chips]+rgb((0,0,0),fine*3+drift*3),inclusions*.86)
        pores=smooth(1.68,2.64,fine+fleck*.44)
        c-=rgb((1,1,.88))*(pores*28)[...,None]
        edge=np.maximum(0,distance+.22*fleck-.11*sand)
        joint=1-smooth(.42,1.36,edge)
        bevel=1-smooth(.77,2.08,edge)
        lip=np.exp(-((edge-1.94)/.73)**2)
        stain=1-smooth(1.12,4.54,edge)
        c+=rgb((0,0,0),lip*5.6-stain*14)
        c=mix(c,rgb((77,72,65) if public else (57,57,56),fine*9+sand*12),joint)
        h=.027*sand+.012*fine-.13*pores-.53*bevel-.15*joint-.032*inclusions+.025*drift
        gloss=(191 if public else 134)+11*cell+8*drift+6*sand-33*dirt+13*inclusions-63*pores
        gloss-=98*joint+29*bevel+46*self.wipe(9)
        return self.surface(c,h,0,np.clip(gloss,25,218))
    def limestone(self,travertine=False):
        # Warm bookmatched vein-cut stone cladding with filled pores.
        n=self.n; x=self.x; y=self.y
        drift=self.fbm(4,3,6,.59)
        soft=self.fbm(3,21,5,.77)
        grit=self.noise(n)
        fine=self.noise(93,217)
        axis=TAU*(y+drift*.013)
        band=.35*np.cos(axis*5)+.44*np.sin(axis*12)+.18*np.cos(axis*31-.52*soft)
        b1=self.fbm(4,24,4,.76)
        honey=smooth(.36,1.9,b1+band)
        seam=np.exp(-abs(1.8*band+.47*soft+1.6*drift)*5.5)
        void=smooth(2.20,3.25,.53*fine+.52*grit+.93*self.noise(77,165)+.56*band)
        t=1 if travertine else .6
        c=rgb((201,185,154) if travertine else (190,186,173),
              drift*5.4+grit*2.75+(6.4*band+5.1*soft-43*void+12*seam)*t)
        c-=rgb((10,14,22))*(honey*t)[...,None]
        hg=.026*grit+.024*fine-.275*void*t+.032*b1
        gloss=(143 if travertine else 96)+7.2*soft+5*grit-41*void+12*seam
        dist,cell=self.module(2 if not travertine else 1)
        line=1-smooth(.28,1.26,dist+.047*fine)
        narrow=1-smooth(.74,3.37,dist)
        c+=rgb((0,0,0),cell*4.4-line*78-narrow*6)
        hg-=.32*line+.14*narrow
        return self.surface(c,hg,0,gloss-43*line)
    def brushed(self):
        fine=self.noise(self.n)
        pit=self.noise(190,367)
        broad=self.fbm(5,13,5)
        line=self.noise(7,512)
        skim=self.noise(4,188)
        pooled=smooth(.7,2.5,broad+skim*.28)
        scratches=smooth(1.3,2.4,line-.6*skim)*smooth(.2,1.8,self.noise(8,23))
        c=rgb((176,178,176),line*4.5+skim*2.5+fine*2.2+3.6*broad-pooled*12+scratches*14)
        return self.surface(c,.058*line+.023*skim+.015*pit-.079*scratches,
                            210+9*line-42*pooled,176+10*skim+10*line+6*pit-51*pooled-33*scratches)
    def shutter(self):
        # 100-mm interlocking links, rolled lips, worn galvanised high spots.
        y=self.y
        r=y*16%1
        slat=self.rng.uniform(-1,1,16)[(y*16).astype(int)].astype(F)
        f=self.noise(self.n)
        streak=self.fbm(52,3,4,.64)
        wear=self.fbm(6,27,5,.61)
        d=np.minimum(r,1-r)
        seam=1-smooth(.013,.057,d)
        trough=1-smooth(.036,.173,d)
        lip=np.exp(-((r-.099)/.044)**2)
        ridge=np.exp(-((r-.842)/.038)**2)
        brushed=self.noise(5,303)
        stain=smooth(.98,2.60,streak+.47*wear+f*.14)
        freckles=smooth(1.96,2.88,wear*.65+f*.77)
        c=rgb((133,139,138),streak*3.1+wear*3+slat*7.8+f*3.5+brushed*2.2+lip*13+ridge*8-
              19*trough-54*seam-11*stain)
        c=mix(c,rgb((118,80,49)),freckles*.58)
        h=-1.44*trough-.58*seam+.385*lip+.301*ridge+.485*np.cos(TAU*(r-.51))+.019*f+.016*brushed
        metal=131+47*lip+58*ridge-39*stain+27*brushed
        polish=159+12*wear+8*slat+6*f-51*seam+34*lip-41*stain
        return self.surface(c,h,metal,polish)
    def plaster(self,powder=False):
        coarse=self.fbm(7,10,6,.69)
        fine=self.noise(self.n)
        dots=self.noise(218,230)
        pin=smooth(1.74,2.7,fine*.72+dots*.88)
        trowel=self.fbm(21,6,4,.65)
        c=rgb((85,89,90) if powder else (151,157,148),coarse*3.6+fine*2.7+dots*2.5+3*trowel-pin*18)
        height=.032*fine+.036*dots-.099*pin+.040*trowel
        return self.surface(c,height,43 if powder else 0,(143 if powder else 75)+9*dots+6*coarse-24*pin)
    def meranti(self):
        # Lengthwise tear and interlocked grain. Periodic distortion across joins.
        x=self.x;y=self.y
        bow=self.fbm(4,4,5,.43)
        knotX=(x-.36+.5)%1-.5; knotY=(y-.44+.5)%1-.5
        ellipse=np.sqrt((knotX*.52)**2+knotY*knotY)
        knot=np.exp(-(ellipse/.055)**2)
        rings=np.sin(TAU*ellipse*82+bow*.75)*knot
        plane=TAU*(y+.012*bow+.034*knot)
        waves=np.sin(plane*13+.27*np.sin(plane*17))+.46*np.cos(plane*31)
        narrow=np.exp(-((np.sin(plane*45+.34*np.sin(plane*19))-.94)/.25)**2)
        torn=self.fbm(6,70,3,.72)
        lines=self.noise(18,267)
        streak=self.noise(5,482)
        dust=self.noise(512)
        brown=smooth(.4,1.84,torn-.32*waves)
        pores=smooth(1.10,2.05,lines+.42*dust)
        c=rgb((159,100,64),waves*7.2-10*narrow+torn*8+streak*4.5+dust*2.3+5*bow+12*rings-knot*27-13*pores)
        c-=rgb((8,10,5))*brown[...,None]
        h=.072*lines-.058*narrow-.165*pores+.019*streak
        return self.surface(c,h,0,126+7*waves-9*brown+4*streak-37*pores)
    def generate(self):
        return [lambda:self.pavement(True),self.limestone,self.brushed,self.shutter,
                lambda:self.pavement(False),self.plaster,self.meranti,lambda:self.limestone(True),
                lambda:self.plaster(True)][self.index]()

def down(a,kind):
    n=a.shape[0]//2
    if kind==0:
        # Albedo is stored in sRGB. Gamma-aware averaging keeps distant grout stable.
        b=(a.astype(F)/255)**2.2
        small=b.reshape(n,2,n,2,-1).mean(axis=(1,3))
        return saturate(small**(1/2.2)*255)
    if kind==1:
        x,y=a[...,3].astype(F)/127.5-1,a[...,1].astype(F)/127.5-1
        v=np.stack([x,y,np.sqrt(np.maximum(0,1-x*x-y*y))],axis=-1)
        v=v.reshape(n,2,n,2,3).mean(axis=(1,3))
        v/=np.maximum(.001,np.linalg.norm(v,axis=-1,keepdims=True))
        k=np.full((n,n,4),255,U)
        k[...,3]=saturate(127.5+127.5*v[...,0])
        k[...,1]=saturate(127.5+127.5*v[...,1])
        return k
    return saturate(a.reshape(n,2,n,2,4).mean(axis=(1,3)))

def chain(field,kind):
    out=bytearray()
    while True:
        n=len(field)
        a=np.tile(field,(4//n,4//n,1)) if n<4 else field
        buf=io.BytesIO()
        Image.fromarray(a).save(buf,'DDS',pixel_format='DXT1' if kind==0 else 'DXT5')
        block=buf.getvalue()[128:]
        assert len(block)==max(1,n//4)**2*(8 if kind==0 else 16)
        out.extend(block)
        if n<=1: break
        field=down(field,kind)
    return out

def painted(dest,proof):
    packed=0
    dest.write(struct.pack('<4sB',b'RMS2',9))
    for idx in range(9):
        n=1024 if idx==0 else 512
        maps=Material(idx,n).generate()
        dest.write(struct.pack('<BH',idx,n))
        for k,a in enumerate(maps):
            block=chain(a,k)
            dest.write(struct.pack('<I',len(block)))
            dest.write(block)
            packed+=len(block)
            if proof is not None:
                dec=Image.frombytes('RGBA',(n,n),bytes(block),'bcn',(3 if k else 1,'DXT5' if k else 'DXT1'))
                p=np.asarray(dec)
                print(idx,k, np.round(p.mean(axis=(0,1)),1),np.round(p.std(axis=(0,1)),1))
                if k==0: dec.convert('RGB').save(proof/f'finish-{idx}.png')
    print("Surface VRAM (BCn):",packed)
def main():
    parser=argparse.ArgumentParser()
    parser.add_argument('--proof',type=Path)
    parser.add_argument('--surface-cache',type=Path,help='Optional re-use of the pre-encoded surface records')
    parser.add_argument('--output',type=Path,default=ASSETS/'StreamingAssets'/'RealMallSurfaces.bytes')
    args=parser.parse_args()
    path=args.output
    if args.proof: args.proof.mkdir(exist_ok=True,parents=True)
    data=io.BytesIO()
    if args.surface_cache and args.surface_cache.is_file():
        data.write(args.surface_cache.read_bytes())
    else:
        painted(data,args.proof)
        if args.surface_cache: args.surface_cache.write_bytes(data.getvalue())
    floor_light(data,args.proof)
    radiance(data,args.proof)
    with path.open('wb') as dest, gzip.GzipFile(filename='',mode='wb',fileobj=dest,compresslevel=6,mtime=0) as f:
        f.write(data.getbuffer())
    print(path,len(data.getbuffer()),path.stat().st_size,hashlib.sha256(path.read_bytes()).hexdigest())

if __name__=='__main__': main()

