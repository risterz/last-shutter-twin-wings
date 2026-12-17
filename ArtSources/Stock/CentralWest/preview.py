# Validate and proof geometry with a neutral over-the-counter orthographic view.
# Reads packed Unity data rather than authoring variables. Does not launch the game.
import struct,zlib,math,os,pathlib,hashlib
src=pathlib.Path(__file__).resolve().parent
out=src.parents[2]/'Assets'/'Resources'/'ShopStock'/'CentralWest'
atlas=(out/'Prints.png').read_bytes()
def unpack(s,b):return struct.unpack(s,b)
def pngchunk(name,data):
    block = name+data
    return struct.pack('>I',len(data))+block+struct.pack('>I',zlib.crc32(block))
def pngread(data):
    pos=8;comp=[]
    while pos<len(data):
        size,kind=struct.unpack('>I4s',data[pos:pos+8]);payload=data[pos+8:pos+8+size];pos+=12+size
        if kind==b'IHDR':
            w,h,bits,t,_,_,interlaced=unpack('>IIBBBBB',payload)
            assert (w,h,bits,t,interlaced)==(2048,2048,8,2,0)
        if kind==b'IDAT':comp.append(payload)
    raw=zlib.decompress(b''.join(comp));rows=[];span=w*3;last=bytearray(span);idx=0
    for j in range(h):
        mode=raw[idx];idx+=1
        row=bytearray(raw[idx:idx+span]);idx+=span
        if mode==1:
            for i in range(3,span):row[i]=(row[i]+row[i-3])&255
        elif mode==2:
            for i in range(span):row[i]=(row[i]+last[i])&255
        elif mode==3:
            for i in range(span):row[i]=(row[i]+((row[i-3] if i>=3 else 0)+last[i])//2)&255
        elif mode==4:
            for i in range(span):
                a,b,c=(row[i-3] if i>=3 else 0),last[i],(last[i-3] if i>=3 else 0)
                pa,pb,pc=abs(b-c),abs(a-c),abs(a+b-2*c)
                row[i]=(row[i]+(a if pa<=pb and pa<=pc else b if pb<=pc else c))&255
        else:assert mode==0
        rows.append(row);last=row
    return rows
tex=pngread(atlas);W,H=1728,920
frame=bytearray((30,35,41))*W*H
depth=[-999]*W*H
angle=.13;tilt=.34;A,B=math.cos(angle),math.sin(angle);C,D=math.cos(tilt),math.sin(tilt)
for I,name in enumerate(('Watsons','ZusCoffee','Popular','SecretRecipe')):
    data=(out/(name+'.bytes')).read_bytes();assert data[:4]==b'CW28';pos=4
    def read(s):
        global pos
        r=struct.unpack_from(s,data,pos);pos+=struct.calcsize(s)
        return r
    n=read('<I')[0];counts=0;bad=0
    for i in range(n):
        length=data[pos];pos+=1;title=data[pos:pos+length].decode();pos+=length
        g,m,nv,nt=read('<ffII');counts+=nt
        points=[];vs=[]
        for j in range(nv):
            x,y,z,nx,ny,nz,tx,ty=read('<hhhhhhHH')
            assert abs(x)<=16000 and 700<=y<=16800 and abs(z)<=4000
            assert .998 < (nx*nx+ny*ny+nz*nz)/32767**2 < 1.002
            vs.append((x,y,z,nx,ny,nz))
            px,py,pz=-x*.0001,y*.0001,z*.0001
            u=px*A-pz*B;v=px*B+pz*A
            X=432+864*(I%2)+u*255;Y=393+460*(I//2)-(py*C-v*D)*255
            Z=py*D+v*C
            L=.47+.58*max(0,(nx*.29 + ny*.61+nz*.71)/32767)
            points.append((X,Y,Z,tx/65535*2047,2047-ty/65535*2047,L))
        for j in range(nt):
            i1,i2,i3=read('<HHH')
            v1,v2,v3=vs[i1],vs[i2],vs[i3]
            r=[v2[k]-v1[k] for k in range(3)];s=[v3[k]-v1[k] for k in range(3)]
            N=(r[1]*s[2]-r[2]*s[1],r[2]*s[0]-r[0]*s[2],r[0]*s[1]-r[1]*s[0])
            if sum(N[k]*v1[k+3] for k in range(3))<0:bad+=1
            a,b,c=points[i1],points[i2],points[i3]
            dx=b[0]-a[0];dy=b[1]-a[1];ex=c[0]-a[0];ey=c[1]-a[1]
            det=dx*ey-dy*ex
            if det<=1e-6:continue
            x0,x1=int(min(a[0],b[0],c[0])),int(max(a[0],b[0],c[0]))
            y0,y1=int(min(a[1],b[1],c[1])),int(max(a[1],b[1],c[1]))
            for Y in range(max(0,y0),min(y1+1,H)):
                tmp=Y+.5-a[1]
                for X in range(max(0,x0),min(x1+1,W)):
                    t=X+.5-a[0]
                    u=(t*ey-tmp*ex)/det;v=(dx*tmp-dy*t)/det
                    w=1.-u-v
                    if min(u,v,w)<0:continue
                    d=w*a[2]+u*b[2]+v*c[2];index=Y*W+X
                    if d<=depth[index]:continue
                    depth[index]=d;fx=round(w*a[3]+u*b[3]+v*c[3]);fy=round(w*a[4]+u*b[4]+v*c[4])
                    lit=w*a[5]+u*b[5]+v*c[5]
                    for k in range(3):frame[index*3+k]=min(255,int(tex[fy][fx*3+k]*lit))
    assert pos==len(data)
    print(name,counts,'triangles',n-1,'product groups','winding mismatches',bad)
    assert bad==0
raw=b''.join(b'\0'+frame[i*W*3:(i+1)*W*3] for i in range(H))
png=b'\x89PNG\r\n\x1a\n'+pngchunk(b'IHDR',struct.pack('>IIBBBBB',W,H,8,2,0,0,0))+pngchunk(b'IDAT',zlib.compress(raw))+pngchunk(b'IEND',b'')
(src/'ModelProof.png').write_bytes(png)
