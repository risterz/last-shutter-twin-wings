"""Offline authoring of laminated finishes, stone and grime with room-space AO.
No imported pictures or external data, all coordinates measured in Unity metres.
From the Unity project root run python ArtSources/Wings/flats.py ; needs numpy, scipy and Pillow."""
from pathlib import Path
from hashlib import md5
import numpy as np, re
from scipy.ndimage import gaussian_filter
from PIL import Image
R = Path(__file__).resolve().parents[2]
dest=R/'Assets/Resources'
ref=dest/'Corridor'
rng=np.random.default_rng(3016663)
def emit(name,pix,meta='Stone',repeat=False):
    im=Image.fromarray(np.uint8(np.clip(pix,0,255)))
    im.save(dest/(name+'.png'),optimize=True)
    spec=(ref/(meta+'.png.meta')).read_text()
    spec=re.sub(r'guid: \w+','guid: '+md5(('Shutter/GS/B1+FC/v10/'+name).encode()).hexdigest(),spec)
    if not repeat:
        spec=spec.replace('wrapU: 0','wrapU: 1').replace('wrapV: 0','wrapV: 1')
    (dest/(name+'.png.meta')).write_text(spec)
    print(name,im.size,(dest/(name+'.png')).stat().st_size, flush=True)
def rnd(): return rng.normal(size=(N,N)).astype('f')
def field(s):
    a=gaussian_filter(rnd(),s,mode='wrap');return a/(a.std()+1e-8)
def sdist(x,z,w,d,fillet=.01):
    dx=np.abs(X-x)-w*.5+fillet; dz=np.abs(Z-z)-d*.5+fillet
    return np.maximum(0,np.hypot(np.maximum(dx,0),np.maximum(dz,0))-fillet)
def embed(x,z,w,d,r,a=.56,fillet=.05):
    # broad contact plus narrow occlusion, constant at the silhouette
    ss=sdist(x,z,w,d,fillet)
    np.minimum(ao,1.-a*(.49*np.exp(-ss/(r*.14))+.51*np.exp(-ss/r)),out=ao)
def channels(albedo,bump,gloss,m,tag):
    # Base colour is represented in sRGB, finish and tangent normals are linear.
    albedo=albedo*ao[:,:,None]
    emit(tag,albedo)
    gy,gx=np.gradient(gaussian_filter(bump,.58))
    vec=np.stack((-gx,gy,np.ones_like(gx)),axis=-1);vec/=np.linalg.norm(vec,axis=2)[:,:,None]
    nmap=np.round(vec*47)*2.7+127.5
    pck=np.zeros((N,N,4),'f')
    pck[:,:,0]=m
    pck[:,:,3]=np.round(np.clip(gloss,0,1)*48)*5.31
    def shrink(pm): return pm.reshape(N//2,2,N//2,2,-1).mean((1,3))
    emit(tag+'Relief',shrink(nmap),'StoneRelief')
    emit(tag+'Finish',shrink(pck),'StoneFinish')
def coords(x1,x2,z1,z2):
    global X,Z,ao
    X,Z=np.meshgrid(x1+(np.arange(N,dtype='f')+.5)*(x2-x1)/N,z2-(np.arange(N,dtype='f')+.5)*(z2-z1)/N)
    ao=np.ones((N,N),'f')
def tint(base,c):
    return np.stack([base*k for k in c],axis=2)
def wash(a,b,t):
    return a*(1-t[:,:,None])+b*t[:,:,None]
def qc(stain):
    return np.clip(stain,0,1)
def food():
    coords(12,36,-11.7,12.3)
    for t in [(12.16,.3,.05,24,.3),(35.84,.3,.05,24,.3),(24,-11.54,24,.05,.3),(22.25,12.14,12.9,.03,.28),(12.6,12.14,1.2,.03,.28),(33.65,12.14,4.7,.03,.28),(13.31,.55,2.28,14.34,.64),(34.69,.55,2.28,14.34,.64),(20.65,-10.405,5.75,2.26,.69),(20.5,11.74,2.79,.79,.48),(28.6,-11.14,2.79,.79,.48),(14.54,-11,2.38,1,.55),(33.12,-11,1.99,1,.46)]:
        embed(*t)
    for z in [4.45,-3.85]:
        embed(24,z,1.21,3.15,.48,.73,.10)
        for x in (19.5,28.5):
            embed(x,z,2.79,1.36,.58,.33,.18)
            for s in (-1,1):
                embed(x,z+1.299*s,2.99,.56,.36,.46,.13)
                for m in (-1,1):
                    embed(x+1.17*m,z+1.299*s,.19,.47,.26,.84,.05)
                    embed(x+1.17*m,z+.45*s,.15,.15,.26,.81,.04)
    # Colour-matched terrazzo with stone fragments and a pair of thin
    # chamfers bracketing the grout, not free-floating opaque lines.
    u=(X-24)/.75; v=(Z-.3)/.75; i=np.floor(u); j=np.floor(v)
    d=np.minimum(np.abs(u-np.round(u)),np.abs(v-np.round(v)))*.75
    scatter=np.sin(i*291+j*307)*.022+np.cos(i*122.7-j*308.7)*.016
    small=field(.5)
    dust=field(2.5); swirl=field(22)
    aggregate=qc((np.abs(small)-1.42)*1.6)
    freckles=aggregate*np.sign(small)
    stone=1+scatter+swirl*.023+.026*dust+field(7)*.019+rnd()*.013+freckles*.25
    stone=stone*(1.-.33*np.exp(-(d/.008)**2)+.044*np.exp(-((d-.018)/.011)**2))
    base=tint(stone,(193,175,147))
    # Broad aisle for service carts, a restrained kopi-brown and celadon
    # double soldier-course border with inlaid brass squares at crossings.
    x=np.abs(X-24); z=np.abs(Z-.3)
    for a,b in [(x,z),(z,x)]:
        line=np.minimum(np.abs(a-7.5),np.abs(a-1.5))
        keep=b<7.5
        if a is z: keep=(b<7.5)&(a>4)
        sel=(line<.089)&keep
        base[sel]=tint(stone,(94,112,96))[sel]
        edges=((line>.112)&(line<.146))&keep
        base[edges]=tint(stone,(128,90,53))[edges]
        q=((b+.75)%1.5)-.75
        glyph=(line+abs(q)<.071)&keep
        base[glyph]=tint(stone,(206,172,101))[glyph]
    for x,z in ((19.5,4.45),(28.5,4.45),(19.5,-3.85),(28.5,-3.85)):
        dst=sdist(x,z,2.91,3.05,.14)
        inset=(dst>.23)&(dst<.3)
        base[inset]=tint(stone,(127,100,73))[inset]
    # Lacquer wear near the busiest stations; damp patch by hand sinks.
    wet=np.zeros((N,N),'f')
    for x,z in ((14.78,.6),(33.27,.38),(16.2,.21),(29.8,-10.8)):
        dist=np.hypot(X-x,(Z-z)*.64)
        wet+=qc((.58-dist+swirl*.22+dust*.04)*8)*.6
    base*=1.-wet[:,:,None]*.125
    rough=.73+.032*swirl+.045*dust+.05*freckles-.22*np.exp(-d/.012)+.23*wet
    bump=.17*freckles+.055*dust-.51*np.exp(-(d/.013)**2)
    channels(base,bump,rough,9,'WingTerrazzo')
def basement(plant):
    if plant:
        coords(9.2,34,12,31.5)
        for t in [(9.35,13.975,.07,3.95,.35),(9.35,19.25,.07,1.4,.35),(9.35,27.025,.07,8.95,.35),(34,21.75,.06,19.5,.35),(21.6,12,24.8,.05,.39),(21.6,31.5,24.8,.05,.39),(20.5,18,5,3.4,.86),(20.5,25.5,5,3.4,.86),(27.7,21.75,3.4,4.7,.93),(9.54,19.25,.355,.98,.32),(33.55,21.75,.76,1.69,.48)]:
            embed(*t)
        for x in (15,27.25):
            for z in (12.42,31.08):embed(x,z,1.55,.86,.53,.68)
        for x in (12,21.2,30.4):
            for z in (13.77,29.73): embed(x,z,2.0,.3,.24,.41)
    else:
        coords(-9,9,12,37)
        for t in [(-9,24.5,.06,25,.46),(0,12,18,.06,.46),(0,37,18,.06,.46),(0,12.1,3.35,.18,.44),(-5.835,12.94,3.7,1.91,.75),(-7.32,18.41,1.41,4.61,.82),(-7.32,24.46,1.41,4.61,.82),(7.32,27.82,1.41,4.61,.82),(-6.89,28.698,1.33,1.15,.62),(5.72,24.818,1.33,1.15,.62),(9,13.975,.06,3.95,.41),(9,19.25,.06,1.4,.41),(9,29.77,.06,14.44,.41)]:embed(*t)
        for j in range(3):embed(3.95+1.66*j,14.47,1.33,1.15,.58)
        embed(5.72,21.25,1.83,2.89,.49,.74,.27)
        for s in (-1,1):
            embed(2.39*s,34.48,.28,5.04,.38)
            embed(5.625*s,31.84,6.75,.29,.62)
            embed(5.72+s*.37,23.38,.145,1.39,.145,.66)
            for w in (-1,1):embed(5.72+s*.753,21.25+w*.969,.414,.25,.18,.92)
            for j in range(5): embed(8.75*s,15.25+j*4,.5,.54,.26,.73)
    coarse=field(32); medium=field(9);spot=field(1.35); pores=field(.6); r=rnd()
    scuff=qc((field(2.4)+medium*.65+coarse*.62-1.19)*2)
    dust=1+coarse*.065+medium*.047+spot*.023+pores*.019+r*.014+scuff*.052
    stain=np.zeros_like(X)
    # Sweep tracks, pooled moisture and soft parallel loading-bay tyre marks.
    for xx,zz,rr in ([(15.75,15.77,.84),(25.54,24.45,.88),(25.1,14.09,.54),(21.5,29.2,1.17),(13.1,19.74,.78),(29.5,19.21,.51)] if plant else [(2.55,31.2,.93),(5.05,23.37,1.45),(-3.11,27.99,.65),(-5.33,19.27,1.24),(5.89,21.62,1.55),(-.9,25.61,.96),(3.9,14.19,.93)]):
        stain+=qc((rr-np.hypot(X-xx,(Z-zz)*1.56)+coarse*.25+medium*.108+spot*.028)*7)
    stain=qc(stain)
    if not plant:
        d=np.abs(X+np.sin((Z-22)*.51)*.11)
        straight=(np.exp(-((d-.78)/.12)**2)+np.exp(-((d-.92)/.047)**2)*.61)*qc((Z-15)*.55)
        arc=qc((21.25-Z)*.89)*qc(X*.57)*np.exp(-((np.abs(np.hypot(X-.57,Z-21.25)-5.14)-.73)/.19)**2)
        tracks=(straight+arc)*qc(.66+.15*medium+.19*spot+pores*.18)
        dust-=tracks*.245
    else:
        d=np.abs(np.hypot(X-25.5,Z-19.24)-2.81)
        tracks=np.exp(-((d-.21)/.1)**2)*qc(.48+.24*medium+.24*spot)
        dust-=tracks*.085
    grit=qc((np.abs(pores)-1.81)*2.4)*np.sign(pores)
    dust+=grit*.088-.18*stain-.058*qc((medium+coarse-1.8)*3)
    albedo=tint(dust, (153,153,143) if plant else (133,134,131))
    albedo*=1-(1-ao[:,:,None])*np.array([.01,.067,.14])
    bump=.068*spot+.17*grit-.025*scuff
    gloss=.51+.034*medium+.042*spot+.059*coarse-.1*scuff+.32*stain+tracks*.09
    channels(albedo,bump,gloss,11,'WingPlant' if plant else 'WingDock')
def panels():
    global N
    N=512
    # Seamless brushed steel with nicks, local smudges and long brush marks.
    x=rng.normal(size=(N,N)).astype('f')
    streak=gaussian_filter(x,(.39,9.3),mode='wrap');streak/=streak.std()
    grain=.05*streak+.021*field(3.1)+.026*field(13)+.016*rnd()
    nick=qc((field(.6)+field(2)*.55-2.19)*1.11)
    p=tint(.929+grain-nick*.26,(255,253,244))
    emit('WingBrush',p,'Stone',True)
    stain=field(17)*.048+field(4)*.023+field(.55)*.018
    flecks=qc((field(1)+field(5)*.68+field(26)*.44-2.16)*1.52)
    emit('WingEnamel',tint(.935+stain-flecks*.197,(255,251,243)),'Stone',True)
    flake=field(.54)*.02+field(6)*.025+field(21)*.028
    lines=np.cos(np.arange(N,dtype='f')[None,:]*np.pi/2)*.037
    emit('WingPly',tint(.92+flake+lines,(255,251,244)),'Stone',True)
N=1024
food();basement(True);basement(False);panels()
