"""Deterministic seamless low-iron pane data, 1.74 m square. Re-run from this folder.
Python 3 + NumPy, SciPy, Pillow. RGB is linear: surface slope U,V and cleaning residue."""
from pathlib import Path
import numpy as np
from scipy.ndimage import gaussian_filter
from PIL import Image

def tile():
    rng=np.random.default_rng(65539)
    n=256
    v,u=np.mgrid[0:n,0:n]/n
    def noise(band):
        unit=gaussian_filter(rng.standard_normal((n,n)),band,mode='wrap')
        return (unit-unit.mean())/max(unit.std(),1e-8)
    # Low-amplitude streaks left by a chamois, broad panel bow, lint from a
    # cleaning cloth. Wrap each displacement so the plate remains tileable.
    sx=noise((28,35))*.28 + noise((21,3))*.125 + noise((9,1))*.055
    sy=noise((21,29))*.23 + noise((2.5,17))*.09 + noise((1,7))*.06
    coat=.17 + noise((2,16))*.025 + noise((7,.68))*.028 + noise(23)*.033
    for i in range(13):
        x=(u-rng.random()+.5)%1-.5
        y=(v-rng.random()+.5)%1-.5
        radius=np.hypot(x,y)
        axis=rng.uniform(-np.pi,np.pi)
        r=rng.uniform(.083,.37)
        a=np.clip((np.cos(np.arctan2(y,x)-axis)-.44)*2.2,0,1)
        stripe=np.exp(-np.square((radius-r)/rng.uniform(.011,.042)))
        residue=.075+.042*np.cos(radius*455)+.026*np.sin(radius*611)
        coat+=a*stripe*residue
    coat+=np.maximum(0,noise(.38)-1.15)*.060
    return np.uint8(np.clip(np.rint(np.stack([sx*.5+.5,sy*.5+.5,coat],axis=-1)*255),0,255))

if __name__=='__main__':
    image=tile()
    path=Path(__file__).resolve().parents[2]/'Assets/Resources/ArcadeWipe.png'
    Image.fromarray(image).save(path,compress_level=9)
    print(path.name,path.stat().st_size,image.mean(axis=(0,1)))

