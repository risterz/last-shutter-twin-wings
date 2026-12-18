from pathlib import Path
from PIL import Image,ImageFilter
import gzip
P=Path(__file__).resolve().parent;R=P.parent
data=bytearray()
for i in range(6):
 im=Image.open(R/'proof'/('probe-%d.png'%i)).convert('RGBA').transpose(Image.Transpose.FLIP_TOP_BOTTOM)
 for level in range(7):
  k=64>>level
  p=im if level==0 else im.filter(ImageFilter.GaussianBlur(.6*2**level)).resize((k,k),Image.Resampling.LANCZOS)
  data+=p.tobytes()
assert len(data)==131064
(R/'overlay/Assets/Resources/CarPark18/AmbientCube.bytes').write_bytes(gzip.compress(data,9,mtime=0))

