"""Rebuild the static kit and verify the exact decoding performed by MallCraft.cs."""
from craft import *
from arcade import *
from gallery import *
from retail import *
from lobby import *
import argparse, hashlib

def assemble():
 areas.clear()
 retail();arcade();podium();flight();lobby()
 landing();lantern();windows();stores()
def scan_joins(output=None):
 # Parallel rectangles at identical depth on the same side: the classic
 # cause of moving-camera white shimmer. Shared edges are permitted.
 axes=defaultdict(list)
 for a,fs in areas.items():
  for index,(name,t,f,pts) in enumerate(fs):
   if len(pts)!=4: continue
   for ax in range(3):
    if len(set(q[ax] for q in pts))!=1:continue
    b=(ax+1)%3;c=(ax+2)%3
    n=1 if cross(d(pts[1],pts[0]),d(pts[2],pts[0]))[ax]>0 else -1
    u=sorted(set(q[b] for q in pts));v=sorted(set(q[c] for q in pts))
    if len(u)==2 and len(v)==2:axes[ax,n,pts[0][ax]].append((u[0],u[1],v[0],v[1],name,t,a,index))
 issues=[]
 for (axis,sign,plane),segment in axes.items():
  segment.sort()
  for idx,one in enumerate(segment):
   for k in range(idx+1,len(segment)):
    two=segment[k]
    if two[0]>=one[1]:break
    dw=min(one[1],two[1])-max(one[0],two[0])
    dh=min(one[3],two[3])-max(one[2],two[2])
    if dw>0 and dh>0:
     issues.append([axis,sign,plane*.0005,dw*dh*.25,one,two])
 if issues:
  for issue in sorted(issues,key=lambda a:a[3],reverse=True)[:5]:print('Overlap',issue)
  print(Counter((v[4][4],v[4][5],v[5][5]) for v in issues))
 if output:(output/'surface_scan.json').write_text(json.dumps(issues,indent=2))
 return len(issues)
def verify(path,stats):
 raw=io.BytesIO(gzip.decompress(path.read_bytes()))
 assert raw.read(4)==b'GSM1'
 def unpack(s):return struct.unpack(s,raw.read(struct.calcsize(s)))
 for i in range(3):
  n,=unpack('<i')
  assert 32<=n<=1400000
  m=raw.read(n)
  assert m[:4]==bytes([137,80,78,71]) and struct.unpack('>II',m[16:24])==(1024,1024)
 count,=unpack('<B')
 assert count==len(areas) and count<=16
 total=low=0;uv=set()
 for area,entries in areas.items():
  ln,=unpack('<B');assert raw.read(ln).decode('ascii')==area
  a,b,c,n1,n2=unpack('<3bHH')
  assert n1+n2==len(entries) and (n1+n2)*4<65000
  for i,(_,t,f,points) in enumerate(sorted(entries,key=lambda r:r[2])):
   code,=unpack('<B'); size=3 if code&64 else 4
   assert size==len(points) and (i>=n1)==f==bool(code&128)
   assert finish.names[code&63]==t
   total+=size-2;low+=0 if f else size-2;uv.add(t)
   for original in points:
    p=unpack('<3h')
    assert tuple(k+j*2000 for k,j in zip(p,(a,b,c)))==original
 assert raw.read(1)==b'' and total==stats['highTriangles'] and low==stats['lowTriangles']
 assert total<130000 and low<71000 and path.stat().st_size<=1572864
 print('Verified',count,'batches;',len(uv),'finish slots used. SHA256',hashlib.sha256(path.read_bytes()).hexdigest())
 print('Unused',sorted(set(finish.names)-uv))
if __name__=='__main__':
 p=argparse.ArgumentParser()
 p.add_argument('--proof',type=Path,default=None)
 p.add_argument('--out',type=Path,default=Path(__file__).resolve().parents[2]/'Assets'/'Resources')
 p.add_argument('--audit-only',action='store_true')
 args=p.parse_args()
 if args.proof:args.proof.mkdir(exist_ok=True,parents=True)
 assemble()
 problems=scan_joins(args.proof)
 assert problems==0, ('Coincident construction faces',problems)
 if not args.audit_only:
  stats=package(args.out,args.proof)
  verify(args.out/'MallCraft.bytes',stats)
