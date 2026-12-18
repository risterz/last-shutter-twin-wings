from pathlib import Path
import hashlib, random, re
from PIL import Image, ImageOps,ImageDraw,ImageFilter
root=Path(__file__).resolve().parent; source=root
out=root.parents[2]/'Assets/Resources/GuardArchive17'
for label,shop in [('Plot','Popular'),('Clinic','Watsons')]:
 plate=Image.open(source/f'shop-cw-{shop}-shelf-en.jpg').convert('RGB')
 # Exclude the original HUD completely. Remove the tiny reticle in the middle of the picture before framing the plate.
 plate.paste(plate.crop((501,283,512,295)),(511,283))
 plate=plate.crop((71,102,904,510)).resize((400,198),Image.Resampling.LANCZOS)
 frames=[]
 for n in range(5):
  fr=plate.copy().convert('RGBA')
  actor=Image.open(root/f'operative-{n}.png').convert('RGBA')
  actor=actor.crop(actor.getchannel('A').getbbox())
  tall=137-2*n if label=='Plot' else 128+n
  actor=actor.resize((round(actor.width*tall/actor.height),tall),Image.Resampling.LANCZOS)
  if label=='Clinic':actor=ImageOps.mirror(actor)
  left=(270-42*n) if label=='Plot' else (36+46*n)
  top=184-tall if label=='Plot' else 180-tall
  shadow=Image.new('RGBA',fr.size)
  draw=ImageDraw.Draw(shadow);draw.ellipse((left-5,top+tall-5,left+actor.width+17,top+tall+3),fill=(0,0,0,128))
  fr=Image.alpha_composite(fr,shadow.filter(ImageFilter.GaussianBlur(2)));fr.alpha_composite(actor,(left,top))
  gray=ImageOps.autocontrast(ImageOps.grayscale(fr),cutoff=(.2,.3))
  # Phosphor decay and low-light noise stay fixed, no flash frames.
  import numpy as np
  pix=np.asarray(gray,dtype=np.float32);yy,xx=np.indices(pix.shape)
  lum=np.clip(pix*.77+10+np.random.default_rng(190+n).normal(0,2.3,pix.shape)-((yy%3)==1)*4-(((xx-205)/223)**2+((yy-95)/139)**2)*6,0,255)
  graded=np.stack([lum*.89,lum*.99,lum*.94],axis=-1)
  frames.append(Image.fromarray(np.uint8(graded),'RGB'))
 strip=Image.new('RGB',(2000,198))
 for i,f in enumerate(frames):strip.paste(f,(i*400,0))
 strip.save(out/(label+'.png'),optimize=True)
# Existing checked-in Unity .meta files are intentionally left alone.
