"""Original weathered metal/polymer finish generators (Python + NumPy/SciPy/Pillow).
Base map sRGB, normal map tangent +Y, finish linear metal R and smoothness A.
Each motif is physically local to the asset's UV, not a photo pasted over shape.
"""
from pathlib import Path
import hashlib,sys
import numpy as np
from scipy.ndimage import gaussian_filter
from PIL import Image

DEST=Path(__file__).resolve().parents[2]/'Assets/Resources/B1Mechanism'
NAMES=["Powder","Galva","Polymer","Yellow","Dark"]
RECIPES=[(.18,.45,128),(.74,.49,256),(.02,.32,128),(.03,.36,256),(.35,.40,128)]

def sRGB(x):return np.clip(np.rint(x*255),0,255).astype(np.uint8)
def gen(name,n,metal,gloss,idx):
    g=np.random.default_rng(19890217+idx*529)
    def n2(sx,sy):
        a=gaussian_filter(g.normal(size=(n,n)),(sy,sx),mode='wrap')
        return np.clip((a-a.mean())/max(5e-4,a.std()),-3,3)
    u,v=np.meshgrid((np.arange(n)+.5)/n,(np.arange(n)+.5)/n)
    dust=n2(.65,.69);surface=n2(1.65,1.85);large=n2(17.,19.5)
    smudge=n2(3.,8.3)
    if name=='Galva':
        # Drawn/satin zinc, all colour below the bleaching point of portable
        # spotlights. A few longitudinal scratches are buffed narrow lines.
        along=n2(6.2,.66);spangle=np.maximum(n2(1.8,1.34)-.63,0.)
        scratches=np.maximum(n2(24,.38)-1.92,0)
        reflect=.933+.018*along+.016*large+.017*spangle+.028*scratches
        colour=reflect[:,:,None]*np.array([.987,.995,1.])
        bump=.014*along+.017*surface+.013*spangle+.020*scratches
        rough=gloss+.018*along+.011*surface-.022*spangle
        metallic=metal+0*smudge
    elif name=='Powder':
        # Gritty cast wheel and thick paint; small chips reveal zinc below.
        chips=np.maximum(n2(2.20,.81)-1.59,0)*np.clip((smudge+.78),0,1)
        reflect=.912+.018*smudge+.013*large+.033*dust+.075*chips
        colour=reflect[:,:,None]*np.array([1.,.995,.977])
        bump=.041*dust+.035*surface-.030*chips
        rough=gloss+.018*surface-.024*chips
        metallic=metal+.12*np.clip(chips,0,1)
    elif name=='Polymer':
        # Moulded polyamide and the flattened EPDM seal: both are nonmetal.
        reflect=.965+.012*large-.020*smudge+.029*surface
        colour=reflect[:,:,None]*np.array([.986,1.,1.])
        bump=.050*surface+.023*dust
        rough=gloss-.016*dust+.018*smudge
        metallic=metal+0*smudge
    elif name=='Yellow':
        # Original diagonal adhesive hazard paint worn around leading edge.
        # Fifteen rows dephase the width, not copied facility decals.
        x=12*u+v
        a=(x%1.)
        stripe=(np.clip((a-.12)*45,0,1)*np.clip((.62-a)*45,0,1))
        abrasion=np.clip(.81+.1*n2(5.1,1.0)-.07*smudge-.034*dust,.52,.95)
        worn=np.maximum(n2(2.7,.5)-.95,0.)
        colour=(.30+.68*stripe)[:,:,None]*abrasion[:,:,None]*np.array([1.,.989,.963])
        colour*=1-.055*worn[:,:,None]
        bump=.026*surface+.037*worn
        rough=gloss+.013*large-.04*worn
        metallic=metal+0*smudge
    else:
        reflect=.926+.014*large+.018*surface-.026*np.maximum(dust-.6,0)
        colour=reflect[:,:,None]*np.array([.985,1.,.974])
        bump=.026*surface+.030*dust
        rough=gloss+.023*smudge
        metallic=metal+0*smudge
    dh=lambda a:(np.roll(bump,-1,axis=a)-np.roll(bump,1,axis=a))*.5
    nrm=np.stack((-dh(1),dh(0),np.ones_like(bump)),axis=-1)
    nrm/=np.linalg.norm(nrm,axis=2,keepdims=True)
    finish=np.zeros((n,n,4))
    finish[:,:,0]=np.clip(metallic,0,1)
    finish[:,:,3]=np.clip(rough,.22,.55)
    return {"Base":sRGB(colour),"Normal":sRGB(.5+.5*nrm),"Finish":sRGB(finish)}

def meta(name,kind,n):
 guid=hashlib.sha256(("galeri-seri/b1/authored/v12/"+name).encode()).hexdigest()[:32]
 return f"""fileFormatVersion: 2
guid: {guid}
TextureImporter:
  internalIDToNameTable: []
  externalObjects: {{}}
  serializedVersion: 12
  mipmaps:
    mipMapMode: 0
    enableMipMap: 1
    sRGBTexture: {int(kind=='Base')}
    linearTexture: 0
    fadeOut: 0
    borderMipMap: 0
    mipMapsPreserveCoverage: 0
    alphaTestReferenceValue: 0.5
    mipMapFadeDistanceStart: 1
    mipMapFadeDistanceEnd: 3
  bumpmap:
    convertToNormalMap: 0
    externalNormalMap: {int(kind=='Normal')}
    heightScale: 0.25
    normalMapFilter: 0
    flipGreenChannel: 0
  isReadable: 0
  streamingMipmaps: 0
  grayScaleToAlpha: 0
  maxTextureSize: {n}
  textureSettings:
    serializedVersion: 2
    filterMode: 2
    aniso: 1
    mipBias: 0
    wrapU: 0
    wrapV: 0
    wrapW: 0
  nPOTScale: 0
  lightmap: 0
  compressionQuality: 85
  spriteMode: 0
  alphaUsage: 1
  alphaIsTransparency: 0
  textureType: {int(kind=='Normal')}
  textureShape: 1
  platformSettings: []
  spriteSheet:
    serializedVersion: 2
    sprites: []
  userData:
  assetBundleName:
  assetBundleVariant:
"""

def write(dest):
 dest.mkdir(parents=True,exist_ok=True)
 for k,(name,(metal,gloss,n)) in enumerate(zip(NAMES,RECIPES)):
    for kind,img in gen(name,n,metal,gloss,k).items():
        f=dest/(name+kind+'.png')
        Image.fromarray(img).save(f,compress_level=9)
        f.with_suffix('.png.meta').write_text(meta(f.name,kind,n))
 for tier in ('High','Low'):
    name='B1Mechanism'+tier+'.bytes'
    guid=hashlib.sha256(("galeri-seri/b1/authored/v12/"+name).encode()).hexdigest()[:32]
    (dest/(name+'.meta')).write_text(f'fileFormatVersion: 2\nguid: {guid}\nTextScriptImporter:\n  externalObjects: {{}}\n  userData:\n  assetBundleName:\n  assetBundleVariant:\n')

if __name__=='__main__':write(Path(sys.argv[1]) if len(sys.argv)>1 else DEST)
