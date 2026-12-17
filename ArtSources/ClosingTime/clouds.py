#!/usr/bin/env python3
"""Late monsoon air over Galeri Seri. Original periodic sky radiance lookup.

No tower, window, skyline, star sprite or painted silhouette. This is only
the humid air behind physical district meshes. Regenerate with:
    python ArtSources/ClosingTime/clouds.py
"""
from pathlib import Path
from io import BytesIO
import numpy as np
from scipy import ndimage as nd
from PIL import Image
import hashlib
def paint():
    w,h=1536,640
    rng=np.random.default_rng(2171989)
    lon=2*np.pi*(np.arange(w,dtype=np.float32)+.5)[None,:]/w
    pitch=np.pi*((np.arange(h,dtype=np.float32)+.5)[:,None]/h-.5)
    x=np.cos(pitch)*np.sin(lon)
    y=np.sin(pitch)
    z=np.cos(pitch)*np.cos(lon)
    seed=rng.standard_normal((512,512),dtype=np.float32)
    basis=nd.spline_filter(seed,mode='grid-wrap',output=np.float32)
    def noise(u,v):
        return nd.map_coordinates(basis,(v,u),order=3,mode='grid-wrap',prefilter=False)
    def air(u,v,octaves):
        p=0.
        for octave in range(octaves):
            p+=noise(u,v)*(.56**octave)
            u,v=1.72*u+1.04*v+11.97,1.72*v-1.04*u-7.92
        return p
    altitude=np.abs(y)
    uv=2.4/(altitude+.18)
    u=x*uv+31.72
    v=z*uv+79.62
    first=air(u*.7,v*.97,5)
    cells=air(u+.24*first,v-.22*first,7)
    cloud=np.clip(.52+.223*cells+.105*first,0,1)
    mist=np.exp(-5.8*altitude)
    lowair=np.exp(-2.30*altitude)
    dayglow=np.exp(-9.4*altitude)*np.clip((.55+.45*z-.23*x),0,1)
    penumbra=np.exp(-((altitude-.242)/.236)**2)
    city=np.exp(-1.41*((x+.26)**2+(z-.97)**2))
    scatter=np.exp(-2.54*((x-.56)**2+(z-.82)**2))
    far=np.exp(-3.13*((x+.90)**2+(z-.17)**2))
    # Broad lights behind the finance district diffuse through moving air.
    amber=(.41*city+.86*scatter+.79*far+.16*dayglow)*lowair
    out=np.zeros((h,w,3),dtype=np.float32)
    def blend(field,tint):
        out[:]+=np.asarray(field)[...,None]*np.array(tint,dtype=np.float32)
    blend(1,(.004,.010,.021))
    blend(lowair,(.011,.031,.052))
    blend(mist,(.034,.034,.029))
    blend(cloud*cloud*penumbra,(.041,.049,.063))
    blend(amber*(.42+.61*cloud),(.114,.053,.017))
    blend(city*mist,(.012,.034,.049))
    blend(-np.clip(cells*-1.3,0,1)*penumbra,(.007,.010,.012))
    # Below the skyline, a receding shadowed haze instead of a mirror image
    # of the cloud deck. The mesh buildings still provide every silhouette.
    under=np.clip(-y*7,0,1)
    under=under*under*(3-2*under)
    undercolour=np.array((.0035,.007,.012),dtype=np.float32)
    out[:]=out*(1-under[...,None])+under[...,None]*undercolour
    # Reduce banding without animating noise or upsampling in WebGL.
    display=np.clip(np.where(out<=.0031308,out*12.92,1.055*np.maximum(out,0)**(1/2.4)-.055),0,1)
    grain=rng.uniform(-.56,.56,(h,w))[...,None]
    # Top of the PNG is the zenith. Unity's texture origin is bottom left.
    return Image.fromarray(np.uint8(np.rint(display*255+grain))[::-1])
def main():
    image=paint()
    sink=BytesIO()
    image.save(sink,'PNG',compress_level=7)
    raw=sink.getvalue()
    dst=Path(__file__).resolve().parents[2]/'Assets'/'Resources'/'ClosingTimeClouds.bytes'
    dst.write_bytes(raw)
    print(dst,len(raw),hashlib.sha256(raw).hexdigest())
if __name__=='__main__': main()

