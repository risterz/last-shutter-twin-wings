from PIL import Image
from pathlib import Path
import numpy as np,io
root=Path(__file__).resolve().parents[1]/'overlay/Assets/Resources/Bag18'
s=160;r=np.random.default_rng(180);yy,xx=np.mgrid[:s,:s]
colors=[(45,79,69),(102,63,39),(188,149,83),(28,33,34),(158,160,149),(226,218,187),(56,91,78),(131,62,43),(47,52,50),(176,106,59),(123,136,141),(220,185,126)]
met=[0,0,223,7,219,0,78,5,0,4,206,0];gl=[57,95,150,92,148,57,131,88,90,85,150,40]
a=np.zeros((s*3,s*4,3),dtype=np.uint8);b=np.zeros((s*3,s*4,4),dtype=np.uint8)
for i,rgb in enumerate(colors):
    tiny=r.normal(0,1.7,(s,s));leather=np.sin(xx*.32+np.sin(.24*yy)*1.5)*np.sin(yy*.49+np.cos(xx*.26))*2.3
    weave=2.8*np.sin(xx*1.6)*np.sin(yy*1.38)+np.where((xx%21<2)|(yy%19<2),-4.8,0)
    noise=tiny+(weave if i==0 else leather if i in [1,9] else 1.8*np.sin(yy*2.2)+.75*np.cos(xx*.18) if met[i]>100 else 0)
    c=np.uint8(np.clip(np.array(rgb)+noise[:,:,None],0,255));p=(i%4)*s;q=(i//4)*s
    a[q:q+s,p:p+s]=c;ch=b[q:q+s,p:p+s];ch[:,:,0]=met[i];ch[:,:,3]=np.uint8(np.clip(gl[i]+2*noise,0,255))
for name,img in [('Fabric',a),('Finish',b)]:
    buf=io.BytesIO();Image.fromarray(img).save(buf,format='PNG',optimize=True);(root/(name+'.bytes')).write_bytes(buf.getvalue())
