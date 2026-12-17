"""Deterministic original surface swatches for the Galeri Seri wash station.

Albedo in sRGB, normal in positive-Y tangent space, finish linear R/alpha
metalness/smoothness. All wrap-safe. Distances are measured in metres at the
use sites; these maps express finish, not bowl silhouette or baked shadow.
Reproduce: python finish_maps.py path/to/Assets/Resources/WashFinishes
Requires numpy, scipy and Pillow. No source photography or 3rd-party assets.
"""
from pathlib import Path
import argparse
import hashlib
import numpy as np
from PIL import Image
from scipy.ndimage import gaussian_filter

OUT_PLACEHOLDER = "Assets/Resources/WashFinishes"
PALETTES = {
    "Quartz":   (256, 0.00, 0.52),
    "Glaze":    (128, 0.00, 0.75),
    "Steel":    (128, 0.94, 0.66),
    "Laminate": (128, 0.00, 0.50),
    "Tile":     (128, 0.00, 0.66),
    "Mirror":   (128, 0.72, 0.79),
}

def whiten(im):
    return np.clip(np.rint(im * 255.0), 0, 255).astype(np.uint8)

def fields(n, seed):
    rng = np.random.default_rng(seed)
    def band(sx, sy=None):
        pic = gaussian_filter(rng.standard_normal((n,n)), (sy or sx,sx), mode='wrap')
        return np.clip((pic-pic.mean()) / max(pic.std(), 1e-6), -3, 3)
    u,v = np.meshgrid((np.arange(n)+0.5)/n, (np.arange(n)+0.5)/n)
    return rng, band, u, v

def swatch(family, ordinal, n, metal, smooth):
    rng, band, u, v = fields(n, 14041438 + 1003*ordinal)
    a = np.ones((n,n), dtype='float64')
    grain = band(.7)
    broad = band(n/8)
    fine = band(2.6)
    b = np.empty((n,n))
    m = a * metal
    tint = (1.0, 1.0, 1.0)

    if family=="Quartz":
        # Honed charcoal synthetic stone: dispersed angular filler, not marble
        # poster paint. Longer broad regions read as composite substrate.
        q = np.abs(band(1.6))
        pale = np.maximum(q-1.45,0)
        dense = np.maximum(band(.80)-1.66,0)
        a = .918 + .017*broad + .014*fine + .009*grain + .083*pale - .060*dense
        b = .044*fine + .029*pale - .026*dense
        s = smooth + .021*fine + .013*grain + .031*pale
        tint = (1, .986, .970)
    elif family=="Glaze":
        # Tiny low-key potassium-rich glaze puckers and dried mineral wisps.
        # Never paint dark gradients across the bowl to fake its shape.
        p = np.maximum(fine - 1,0)
        micro = band(1.1)
        wisp = .50+.50*np.sin(np.pi*2*(u*3+v*4)+.40*broad)
        # 271,152 cosine-weighted hemisphere rays from the exact
        # exported bowl and counter in bake_glaze.py, not a painted gradient.
        # Mild reconstruction filter removes individual triangle/ray steps.
        occ = np.asarray(Image.open(Path(__file__).with_name("GlazeCavity.pgm")),dtype='float64')/255.
        assert occ.shape == (n,n)
        # Blur the front/back axis across wall seams. The few near-vertical
        # Low triangles map V to height, and the matched phase falls within
        # .032 UV of true depth. This keeps seams even under oblique torch.
        occ = gaussian_filter(occ,(4.9,1.44),mode='wrap')
        a = (.985 - .019*(wisp**3)*(p*.7+.3) + .002*micro)*occ
        s_after_cavity = -.036*(1-occ)
        b = .013*fine + .012*micro
        s = smooth + .013*broad + .01*micro - .025*(wisp**3)*p + s_after_cavity
        tint = (1, .996, .983)
    elif family=="Steel":
        # Drawing marks follow the length of the brushed stock (V direction).
        # No pure-white scratches or gloss 1, so no one-pixel beam sparks.
        brushed = band(.65, 10.0)
        scratch = np.maximum(brushed-2,0)*.54
        a = .979 + .013*brushed + .008*broad - .020*scratch
        b = .011*brushed + .005*band(1.3)
        s = smooth + .007*broad + .022*brushed - .028*scratch
    elif family=="Laminate":
        # Wipe-clean phenolic laminate with low-amplitude stipple.
        pitted = np.maximum(grain-.80,0)
        a = .948 + .014*broad + .013*grain - .021*pitted
        b = .031*fine + .029*grain - .015*pitted
        s = smooth + .013*fine - .021*pitted
        tint = (1, .994, .982)
    elif family=="Tile":
        # Hand-like slight mottling; the tile geometry owns joints and bevels.
        # Complement subtle matte grout rather than baking another seam.
        a = .968 + .025*broad + .037*fine + .009*grain
        b = .038*fine + .032*broad + .008*grain
        s = smooth + .034*fine + .013*broad
        tint = (1, .993, .985)
    elif family=="Mirror":
        # Small angular unevenness on a clean but aging silvered safety mirror,
        # without the impossible viewpoint of a static pasted reflection.
        drip = band(1.25, 12.5)
        haze = np.maximum(drip-1.18,0)
        a = .985 -.017*haze + .008*broad
        b = .043*band(11.5) + .014*drip
        s = smooth - .019*haze + .009*broad
        tint = (.992, 1, 1)
    else:
        raise ValueError(family)

    q = np.zeros((n,n,4), dtype='float64')
    q[:,:,0]=m
    q[:,:,3]=np.clip(s,.30,.83)
    albedo = whiten(a[:,:,None]*np.array(tint))
    dx = (np.roll(b,-1,axis=1) - np.roll(b,1,axis=1))*.5
    dy = (np.roll(b,-1,axis=0) - np.roll(b,1,axis=0))*.5
    normal = np.stack((-dx,dy,np.ones_like(dx)),axis=-1)
    normal /= np.linalg.norm(normal,axis=2,keepdims=True)
    return {"Base": albedo, "Normal": whiten(.5+.5*normal), "Finish": whiten(q)}

def importer(component, n, name):
    guid = hashlib.sha256(('galeri-seri/twin-wings/WS/20261216/'+name).encode()).hexdigest()[:32]
    return f"""fileFormatVersion: 2
guid: {guid}
TextureImporter:
  internalIDToNameTable: []
  externalObjects: {{}}
  serializedVersion: 12
  mipmaps:
    mipMapMode: 0
    enableMipMap: 1
    sRGBTexture: {int(component=='Base')}
    linearTexture: 0
    fadeOut: 0
    borderMipMap: 0
    mipMapsPreserveCoverage: 0
    alphaTestReferenceValue: 0.5
    mipMapFadeDistanceStart: 1
    mipMapFadeDistanceEnd: 3
  bumpmap:
    convertToNormalMap: 0
    externalNormalMap: {int(component=='Normal')}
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
  textureType: {int(component=='Normal')}
  textureShape: 1
  platformSettings: []
  spriteSheet:
    serializedVersion: 2
    sprites: []
  userData:
  assetBundleName:
  assetBundleVariant:
"""

def generate(output):
    output.mkdir(parents=True, exist_ok=True)
    for ordinal,(family,(n,metal,smooth)) in enumerate(PALETTES.items()):
        for suffix, pixels in swatch(family,ordinal,n,metal,smooth).items():
            filename=family+suffix+".png"
            file=output/filename
            Image.fromarray(pixels).save(file,compress_level=9)
            file.with_name(filename+".meta").write_text(importer(suffix,n,filename))

if __name__=="__main__":
    ap=argparse.ArgumentParser()
    ap.add_argument('out',nargs='?',type=Path,default=Path(OUT_PLACEHOLDER))
    generate(ap.parse_args().out)
