"""Read generated assets back and project a QA sheet (orthographic, +Z).
Windows: convert Palette.png to an RGB BMP at QA.bmp using System.Drawing;
this diagnostic renders the actual binary payload, not a game screenshot."""
import struct,math,zlib
from pathlib import Path
here=Path(__file__).resolve().parent
root=here.parents[2]/'Assets/Resources/ShopStock/EastNorth'
pic=(here/'QA.bmp').read_bytes()
off=struct.unpack_from('<I',pic,10)[0]
b=struct.unpack_from('<H',pic,28)[0]//8
assert b in (3,4) and struct.unpack_from('<ii',pic,18)==(1024,1024)
def tex(u,v):
    i=off+b*(int(1024*u)+1024*int(1024*v))
    return pic[i+2],pic[i+1],pic[i]
W,H=990,526
w=3*W;h=5*H
dest=bytearray([34,35,39]*(W*h))
look=.175
def shot(name,k):
    buf=(root/(name+'.bytes')).open('rb')
    def read(s):return struct.unpack('<'+s,buf.read(struct.calcsize('<'+s)))
    sig,n=read('4sH')
    assert sig==b'EN15'
    depth=[-100.]*(W*H)
    prod=0;total=0;low=[100]*3;high=[-100]*3
    for _ in range(n):
        label=buf.read(read('B')[0]).decode('ascii')
        if label.startswith('Product - '): prod+=1
        mat,nv,ni=read('BHI')
        pts=[]
        for _ in range(nv):
            x,y,z,a,b,c,u,v=read('8f')
            for j,q in enumerate([x,y,z]):low[j]=min(low[j],q);high[j]=max(high[j],q)
            assert -.4<=z<=.4 and abs(x)<=1.60 and .07<=y<=1.68
            assert abs(a*a+b*b+c*c-1)<.0001 and 0<=u<=1 and 0<=v<=1
            l=.66+.38*max(0,.36*a+.71*b+.578*c)
            pts.append((W*.5-x*300,H-6-(y-z*look)*300,z+y*look,l,u,v,a,b,c))
        total+=ni//3
        for _ in range(ni//3):
            ia,ib,ic=read('3H')
            A,B,C=pts[ia],pts[ib],pts[ic]
            xa,ya,za,la,ua,va,*_=A;xb,yb,zb,lb,ub,vb,*_=B;xc,yc,zc,lc,uc,vc,*_=C
            den=(xb-xa)*(yc-ya)-(xc-xa)*(yb-ya)
            if den<=1.e-6:continue
            flat=tex(ua,va) if ua==ub==uc and va==vb==vc else None
            for y in range(max(0,math.floor(min(ya,yb,yc))),min(H,math.ceil(max(ya,yb,yc)))):
                oy=y+.5-ya
                for x in range(max(0,math.floor(min(xa,xb,xc))),min(W,math.ceil(max(xa,xb,xc)))):
                    ox=x+.5-xa
                    f=(ox*(yc-ya)-oy*(xc-xa))/den
                    g=((xb-xa)*oy-(yb-ya)*ox)/den
                    if f<0 or g<0 or f+g>1:continue
                    d=1-f-g
                    z=za*d+zb*f+zc*g;i=x+y*W
                    if depth[i]>=z:continue
                    depth[i]=z
                    l=la*d+lb*f+lc*g
                    rgb=flat or tex(ua*d+ub*f+uc*g,va*d+vb*f+vc*g)
                    j=3*i+k*H*w
                    dest[j:j+3]=bytes(min(255,int(c*l)) for c in rgb)
    assert not buf.read(1) and prod>=4
    buf.close()
    print(name,prod, 'groups', total,'triangles', 'bounds', [round(q,3) for q in low+high])
for k,name in enumerate(['Daiso','HarveyNorman','Sephora','AlIkhsan','SportsDirect']):shot(name,k)
def section(t,data):
    return struct.pack('>I',len(data))+t+data+struct.pack('>I',zlib.crc32(t+data))
pixels=b''.join(b'\0'+dest[i:i+w] for i in range(0,len(dest),w))
png=b'\x89PNG\r\n\x1a\n'+section(b'IHDR',struct.pack('>IIBBBBB',W,h,8,2,0,0,0))+section(b'IDAT',zlib.compress(pixels))+section(b'IEND',b'')
(here/'QA.png').write_bytes(png)
