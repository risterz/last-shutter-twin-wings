"""Original offline light bake for the authored architecture, measured in metres.

The static floor pass stores room-local occlusion in A and secondary irradiance
in linear RGB. It does not contain any cast shadows from characters, moving
shutters, interaction objects or dynamic visibility state. Each specular probe
is a local ray/room proxy with a downsampled, angularly filtered HDR pyramid.
No screen capture, external HDRI, scene camera or runtime convolution is used.
"""
import numpy as np
from scipy import ndimage as nd
from PIL import Image
import struct
F=np.float32
warm=(1,.762,.50)
cold=(.70,.86,1)
opal=(1,.94,.805)
def floor_light(dest, proof):
    for level,(w,h,x0,z0,x1,z1) in enumerate([(1024,768,-34,-13,34,39),(512,448,-17,28,17,58)]):
        x=np.linspace(x0,x1,w,endpoint=False,dtype=F)+(x1-x0)/w*.5
        z=np.linspace(z0,z1,h,endpoint=False,dtype=F)+(z1-z0)/h*.5
        rgb=np.zeros((h,w,3),F)
        ao=np.ones((h,w),F)
        def sample(cx,cz,sx,sz,extra):
            i=np.searchsorted(x,[cx-sx*.5-extra,cx+sx*.5+extra])
            j=np.searchsorted(z,[cz-sz*.5-extra,cz+sz*.5+extra])
            s=(slice(*j),slice(*i))
            return s,x[None,s[1]]-cx,z[s[0],None]-cz
        def block(cx,cz,sx,sz,strength=.68,spread=.36):
            s,dx,dz=sample(cx,cz,sx,sz,spread*4)
            d=np.hypot(np.maximum(abs(dx)-sx*.5,0),np.maximum(abs(dz)-sz*.5,0))
            # Short contact occlusion plus a broader penumbra from overhead panels.
            shade=.64*np.exp(-d/.112)+.36*np.exp(-d/spread)
            ao[s]*=1-shade*strength
        def wash(cx,cz,sx,sz,color,energy):
            s,dx,dz=sample(cx,cz,0,0,max(sx,sz)*3.5)
            g=np.exp(-.5*((dx/sx)**2+(dz/sz)**2))
            rgb[s]+=g[...,None]*np.array(color,F)*energy
        if level==0:
            block(0,-12.55,12,.21)
            block(0,38.12,66,.25)
            block(5,-3.5,.86,2.12,.86,.42)             # dispensary bank
            for side in [-1,1]:
                block(side*27,25,.86,2.12,.82,.40)
            block(0,23,4,4,.90,.58)                       # stone pool
            block(0,30.25,14.,2.5,.82,.55)
            wash(0,22.9,3.0,3.5,(.51,.75,1),.049)        # atrium skylight
            wash(0,27.5,1.9,1.8,warm,.016)
            wash(-4.48,-11.73,1.65,1.2,(1,.37,.10),.081)
            wash(0,-12.4,1.25,.84,(.22,1,.64),.03)
            # Reflected light from the individual shop fascias, not neon.
            fronts=[[(.85,.56,.34),(.22,.69,.66),(1,.82,.76),(.93,.70,.39)],
                    [(.54,.80,.83),(.68,.65,.51),(.96,.67,.22),(.51,.73,.95)]]
            for j,side in enumerate([-1,1]):
                block(6.04*side,0,.15,25,.57)
                for k in range(4):
                    zf=6.25*(k-1.5)
                    wash(5.70*side,zf,1.26,1.96,fronts[j][k],.097)
                    wash(5.90*side,zf,.62,2.13,opal,.023)
                for k in range(5):
                    block(5.98*side,6.25*(k-2),.26,.35)
                block(19.5*side,12.41,27,.22,.59)
                block(33.12*side,25.25,.28,25.5)
                block(18*side,14,3.5,.76,.79,.39)
                block(8*side,13.5,.86,.86)
                for cx,sx in [(8,2),(20,10),(31.5,3)]:
                    block(side*cx,20,sx,.48,.78,.55)
                block(7*side,25.75,.26,11.5)
                block(5*side,24.75,2.28,8.4,.79,.46)
                wash(5*side,20.4,.94,1.8,(.43,.81,.74) if side<0 else (1,.70,.46),.026)
                for cx,cz,sx,sz in [(16.6,25.5,3.5,.75),(16.6,31,3.5,.75),(28,31,3,.75),
                                  (9,27,1.05,1.05),(21.50,35.80,1.05,1.05),(18.80,27.70,1.14,1.55)]:
                    block(side*cx,cz,sx,sz,.76)
                for k in range(5):
                    wash((10+5*k)*side,37.88,1.80,1.46,warm if side<0 else cold,.068)
                for k in range(3):
                    wash(32.90*side,21.53+k*5.72,1.41,2,warm if side<0 else cold,.061)
                for k in range(4):
                    wash(side*(5.5+7.5*k),16,3,2.23,warm if side<0 else opal,.034)
                for k in range(3):
                    for cz in [23.308,32.688]:
                        wash(side*(11.85+k*8.2),cz,2.65,2.73,warm if side<0 else cold,.033)
                wash(22*side,29.2,2.24,1.88,warm if side<0 else opal,.051)
            for cx,cz in [(-2.65,0),(2.65,4.8),(2.65,-4.8),(-2.65,9.6)]:
                wash(cx,cz,2.53,2.83,opal if cx>0 else warm,.038)
            # No AO from the removed spawn desk. The new exits remain walkable.
            for cx in [14.5,30]:
                s,dx,dz=sample(cx,12.41,2.55,.47,.23)
                ao[s]=np.maximum(ao[s],.95-np.maximum(abs(dx)-1.03,0)*1.12)
            vacant=(z[:,None]<12.29)&(abs(x[None,:])>6.25)
            rgb[vacant]=0; ao[vacant]=1
        else:
            block(0,29.064,7.28,.15,.54)
            block(-4.15,36.53,4.9,.26,.82)
            block(-3.08,35.89,1.25,.62,.61)
            for side in [-1,1]:
                block(side*6.8,33.71,.166,9.39,.57)
                block(side*11.425,38.22,9.15,.25)
                block(side*16.04,47.65,.34,18.72)
            block(0,57.11,32,.27)
            block(-4,45,3.70,3.70,.78,.59)
            for cx,cz in [(-10.6,42.734),(-10.6,50.136),(1.52,53.155)]:
                block(cx,cz,3.30,.795,.76,.48)
            for cx in [8.5,14.5]: block(cx,49,3,.29,.75)
            for cx in [7.705,15.295]: block(cx,53.33,1.057,5.921,.84)
            block(7,53,.21,8)
            wash(-4,35.5,1.8,1.5,warm,.079)
            wash(4,31.6,2,1.8,opal,.037)
            wash(-4,45,2.9,2.9,(1,.58,.26),.093)
            wash(4.13,41.49,3,2.5,opal,.037)
            wash(-10.8,49.9,2.6,2.6,cold,.039)
            wash(1.48,53.74,2.6,2.7,cold,.042)
            wash(11.39,46.65,2.8,2.9,opal,.044)
            wash(11.5,54.13,2.1,2.1,opal,.043)
            wash(-15.7,47.62,2.43,10,(.43,.68,.97),.074)
            wash(-4.47,56.83,9.33,2.11,(.58,.80,.99),.053)
        # Secondary energy attenuates near contacts. No direct pools are baked.
        field=np.concatenate((rgb*ao[...,None]*5,np.maximum(.16,ao)[...,None]),axis=2)
        pixels=np.clip(np.rint(field*255),0,255).astype(np.uint8)
        if proof:
            Image.fromarray(pixels).save(proof/f'deck-{level}.png')
        dest.write(struct.pack('<HH4f',w,h,x0,z0,x1,z1))
        dest.write(pixels.tobytes())

# name, probe origin (xyz), bounds, ceiling emitter coordinates (xz).
# The per-room origin also fixes parallax on the custom box-projected probe.
rooms=[
('Arcade',(0,1.94,0),(-6.1,-.06,-12.6,6.1,4.42,12.6),
 [(-2.65,0),(2.65,4.8),(2.65,-4.8),(-2.65,9.6)]),
('Concourse',(0,1.91,16),(-33.1,-.04,12.5,33.1,5.82,20),
 [(s*(5.5+7.5*i),16) for s in [-1,1] for i in range(4)]),
('Cinema',(-20,1.85,28.62),(-33.1,-.05,20,-7,4.86,38.15),
 [(-(11.85+8.2*i),z) for i in range(3) for z in [23.308,32.688]]),
('Style',(20,1.85,28.62),(7,-.05,20,33.1,4.86,38.15),
 [(11.85+8.2*i,z) for i in range(3) for z in [23.308,32.688]]),
('Fountain',(0,2.01,24.62),(-7,-.04,20,7,6.46,29),
 []),
('Balcony',(0,5.43,33.57),(-6.9,3.96,29,6.9,6.47,38.36),
 [(-4,34.88),(4,31.56)]),
('Gallery',(-1,5.75,46.53),(-16.05,3.98,38.3,16.1,8.91,57.18),
 [(-4,44.82),(4.13,41.49),(-10.83,49.95),(1.48,53.74),(11.39,46.65),(11.5,54.13)]),
('Selera',(24,1.82,.3),(12,-.04,-11.7,36,4.07,12.31),
 [(x,z) for x in [18,30] for z in [-5.7,6.3]]),
('Dock',(0,-4.24,22.33),(-9.1,-6.06,11.94,9.1,-2.39,34.55),
 [(0,14.78),(-1.6,18.95),(1.6,23.12),(0,27.29)]),
('Plant',(21.6,-4.26,21.75),(9.2,-6.07,12,34.07,-2.53,31.5),
 [(12.28,19.25),(28.89,15.33),(28.89,28.17)])]
def scene(name,eye,bounds,lamps):
    # Latitude-longitude working grid prevents filtering discontinuities
    # across cube faces. A wide panel gets greater energy than an LED.
    h,w=512,1024
    lon=(np.arange(w,dtype=F)[None,:]+.5)*2*np.pi/w-np.pi
    lat=(np.arange(h,dtype=F)[:,None]+.5)*np.pi/h-np.pi*.5
    dx=np.cos(lat)*np.sin(lon)
    dy=np.sin(lat)
    dz=np.cos(lat)*np.cos(lon)
    ox,oy,oz=eye
    x0,y0,z0,x1,y1,z1=bounds
    tx=np.where(dx>0,x1-ox,x0-ox)/dx
    ty=np.where(dy>0,y1-oy,y0-oy)/dy
    tz=np.where(dz>0,z1-oz,z0-oz)/dz
    t=np.minimum(np.minimum(tx,ty),tz)
    x=ox+dx*t
    y=oy+dy*t-y0
    z=oz+dz*t
    top=(t==ty)&(dy>0)
    floor=(t==ty)&(dy<0)
    eastwest=t==tx
    walls=~(top|floor)
    a=np.where(eastwest,z,x)
    u=np.mod(a,6.25)-3.125 if name=='Arcade' else np.mod(a+2.40,4.80)-2.40
    out=np.zeros((h,w,3),F)
    def glow(mask,col,e):
        out[:]+=np.asarray(mask,F)[...,None]*np.asarray(col,F)*e
    glow(floor, (.88,.82,.71),.118)
    glow(top,(.85,.85,.81),.033)
    glow(walls,(.72,.70,.65),.036)
    glow(top&((x%.63<.021)|(z%.63<.021)),(1,1,1),-.021)
    for k,(lx,lz) in enumerate(lamps):
        tint=(warm if name in ('Cinema','Selera','Balcony') or (name in ('Dock','Plant') and k%2==1)
              else cold if name in ('Style','Dock','Plant') else opal)
        rx=x-lx; rz=z-lz
        width=1.38 if name in ('Dock','Balcony') else .926
        inside=(abs(rx)<width)&(abs(rz)<.214)&top
        glow(inside,tint,1.17)
        glow(inside&(abs(abs(rz)-.102)<.052)&(np.mod(rx,.22)>.016),tint,4.72)
        glow(top*np.exp(-2.8*(rx*rx*.35+rz*rz)),tint,.43)
        glow(floor*np.exp(-.122*(rx*rx+rz*rz)),tint,.225)
    if name in ('Arcade','Cinema','Style','Selera'):
        store=walls & (eastwest if name=='Arcade' else ((dz>.05)|(abs(dx)>.22)))
        fascia=store&(y>2.56)&(y<3.36)&(abs(u)<1.99)
        colors=[(.25,.68,.61),(1,.58,.34),(.53,.75,1),(1,.82,.55)]
        tag=np.floor(a/(6.25 if name=='Arcade' else 4.8)).astype(int)%4
        glow(fascia,np.asarray(colors,F)[tag],.53)
        glow(fascia&(abs(u)<1.28)&(y>2.77)&(y<3.20)&(a%.18>.04),opal,.56)
        glow(store&(abs(u)<2.19)&(y<2.13)&(y>.25),(.86,.88,.87),.052)
        glow(store&(abs(u)<2.19)&(abs(y-1.92)<.031),opal,.52)
        glow(store&(abs(u)>2.30)&(y<3.59),warm,.129)
        if name=='Arcade':
            glow(walls&(dz>.51)&(abs(x)<2.16)&(y>2.59)&(y<3.42),(.18,.69,.48),.57)
        if name=='Cinema':
            r=np.hypot(x+20,z-28.64)
            glow(top&((abs(r-2.10)<.09)|(abs(r-3.39)<.09)),warm,1.75)
    elif name=='Fountain':
        roof=top&(abs(x)<4.68)&(abs(z-24.35)<4.50)
        glow(roof&((x+.05)%.904>.095)&((z-24.29)%1.49>.104),(.48,.73,1),.54)
        glow(walls&(dz>0)&(np.hypot(x,y-4.22)<1.12),warm,.92)
        glow(walls&(abs(u)<1.44)&(y>2.51)&(y<2.74),opal,.75)
    elif name=='Gallery':
        window=walls&((x<-15.9)|(z>57))&(y>.65)&(y<4.42)
        glow(window&(a%2.44>.11),(.43,.61,.96),.122)
        glow(window&(a%5.1<1.12)&(y%.93<.21),warm,.144)
        glow(top&(abs(z-47.27)<.07),opal,.75)
        glow(top&(np.hypot(x+4,z-45)<1.34),warm,1.51)
    else:
        glow(walls&(abs(y-2.25)<.085)&(abs(u)<1.06),(.29,.74,.54),.32)
        glow(walls&(abs(y-.79)<.125),warm,.094)
    return np.clip(out,0,6.8)

def cube_faces(n):
    q=(np.arange(n,dtype=F)+.5)*(2/n)-1
    s,t=np.meshgrid(q,q)
    one=np.ones_like(s)
    for x,y,z in [(one,-t,-s),(-one,-t,s),(s,one,t),(s,-one,-t),(s,-t,one),(-s,-t,-one)]:
        a=np.arctan2(x,z)/(2*np.pi)+.5
        b=np.arctan2(y,np.sqrt(x*x+z*z))/np.pi+.5
        yield b,a

def radiance(dest,proof):
    # Quantized half-float storage preserves highlights above 1 on devices
    # with linear RGBAHalf filtering and keeps Web transfer cost modest.
    dest.write(struct.pack('<B',len(rooms)))
    for idx,room in enumerate(rooms):
        name,origin,bounds,_=room
        sky=scene(*room)
        if proof: Image.fromarray(np.uint8(255*np.clip(sky[::-1],0,1)**.45455)).save(proof/f'{name}.png')
        size=128 if idx<7 else 64
        dest.write(struct.pack('<BH9f',idx,size,*origin,*bounds))
        level=0
        working=sky
        while size>0:
            sigma=(.0045,.012,.028,.061,.138,.295,.59,1.14)[level+(1 if idx>=7 else 0)]
            if level>0 or (level==0 and idx>=7):
                h,w=working.shape[:2]
                working=working.reshape(h//2,2,w//2,2,3).mean(axis=(1,3))
            h,w=working.shape[:2]
            spread=sigma*h/np.pi
            image=nd.gaussian_filter(working,(spread,spread*1.13,0),mode=('reflect','wrap','nearest'))
            for v,u in cube_faces(size):
                data=np.ones((size,size,4),F)
                for k in range(3):
                    data[...,k]=nd.map_coordinates(image[...,k],(np.clip(v*h-.5,0,h-1),u*w-.5),order=1,mode='grid-wrap')
                # Keep five mantissa bits per channel, below most probe gradients.
                vals=data.astype('<f2').view('<u2')
                vals=(vals+16)&0xffe0
                dest.write(vals.tobytes())
            size//=2
            level+=1

