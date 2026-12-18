from pathlib import Path
import sys,struct,gzip,uuid,json,hashlib,math,subprocess
from PIL import Image
A=Path(__file__).resolve().parent;R=A.parent;W=R.parents[1];S=R/'overlay/Assets';O=R/'proof';D=S/'Resources/CarPark18'
def meta(f,kind):
 guid=uuid.uuid5(uuid.NAMESPACE_URL,'urn:original:tw18:parkir-v1:'+f.name).hex
 if kind=='folder':s='folderAsset: yes\nDefaultImporter:\n  externalObjects: {}\n  userData: \n  assetBundleName: \n  assetBundleVariant: \n'
 elif kind=='code':s='MonoImporter:\n  externalObjects: {}\n  serializedVersion: 2\n  defaultReferences: []\n  executionOrder: 0\n  icon: {instanceID: 0}\n  userData: \n  assetBundleName: \n  assetBundleVariant: \n'
 else:s='TextScriptImporter:\n  externalObjects: {}\n  userData: \n  assetBundleName: \n  assetBundleVariant: \n'
 Path(str(f)+'.meta').write_text('fileFormatVersion: 2\nguid: '+guid+'\n'+s)
meta(D,'folder')
for f in sorted(D.glob('*.bytes')):meta(f,'asset')
for f in (S/'Scripts').glob('*.cs'):meta(f,'code')
exp={'Floor','Structure','Services','DeskAndSigns','GateHousing','FixtureHousing','Hatch','MPV','Sedan',*['Glow'+str(i) for i in range(4)],*['Boom'+str(i) for i in range(3)]}
res={}
for quality in ['High','Low']:
 name=D/(quality+'.bytes');b=gzip.open(name,'rb');assert b.read(4)==b'B218';count,=struct.unpack('<i',b.read(4));assert count==16;groups=set();total=0;bounds={}
 for i in range(count):
  n=b.read(b.read(1)[0]).decode();groups.add(n);x,y,z,c,lc=struct.unpack('<3f2i',b.read(20));v=list(struct.iter_unpack('<6h2H',b.read(16*c)));ix=list(struct.unpack('<'+'H'*lc,b.read(lc*2)));assert lc%3==0 and max(ix)<c;assert all(.975<sum((a/32767)**2 for a in p[3:6])<1.022 for p in v);total+=lc//3
  mn=[min(p[k]/2000 for p in v)+[x,y,z][k] for k in range(3)];mx=[max(p[k]/2000 for p in v)+[x,y,z][k] for k in range(3)];bounds[n]=[mn,mx]
  assert min(mn[0],mn[2])>=-12.7 and max(mx[0],mx[2])<12.7
  if n.startswith('Glow'):
   idx=int(n[-1]);gx,gy,gz=[(4,3.05,-8.5),(0,3.05,-4.5),(-2,3.05,-.5),(-1,3.05,4.5)][idx];assert mn[0]<gx<mx[0] and mn[2]<gz<mx[2]
  if n.startswith('Boom'):assert abs(x-(-4.1+int(n[-1])*6.2/3))<.002 and abs(y-.8)<.001
 assert b.read(1)==b'' and groups==exp and total<65000
 res[quality]={'triangles':total,'groups':count,'bytes':name.stat().st_size,'bounds':bounds}
assert res['Low']['triangles']<res['High']['triangles']*.5
for i in range(1001):
 a=math.radians(86.*i/1000);x,h=-26.1,.8;heights=[h];xs=[x]
 for ang in [a,-a,a]:
  x+=6.2/3*math.cos(ang);h+=6.2/3*math.sin(ang);heights.append(h);xs.append(x)
 assert min(heights)>.70 and max(heights)<3.11
 if i==1000:assert max(xs)<-25.64
assert len(gzip.decompress((D/'AmbientCube.bytes').read_bytes()))==131064
assert sum(f.stat().st_size for f in D.glob('*.bytes'))<3*1024*1024
sdk=W/'last-shutter-expansion/quest/preflight';dot=sdk/'runtime/dotnet';csc=sdk/'tasks/netcore/bincore/csc.dll'
for mode in ['web','web-qa']:
 rsp=R/'proof'/(mode+'.rsp');lines=(W/'tw17/integration/proof'/(mode+'.rsp')).read_text().splitlines();lines=[i for i in lines if i.startswith('/') and not i.endswith('.cs') and not i.startswith('/out:')]+[str(f) for f in sorted((W/'tw17/integration/candidate/Assets/Scripts').glob('*.cs'))]+[str(S/'Scripts/CarParkB2Art.cs'),'/out:'+str(R/'proof'/(mode+'.dll'))]
 rsp.write_text('\n'.join(lines)+'\n');q=subprocess.run([str(dot),str(csc),'@'+str(rsp)],stdout=subprocess.PIPE,stderr=subprocess.STDOUT);(O/(mode+'.log')).write_bytes(q.stdout);print(q.stdout.decode());q.check_returncode()
for f in sorted(D.glob('*.bytes')):
 if f.stem not in ('High','Low','AmbientCube'):im=Image.open(f);im.verify()
res['gateSweepSamples']=1001;res['byteTotal']=sum(f.stat().st_size for f in D.glob('*.bytes'));res['sourceSHA256']=hashlib.sha256((S/'Scripts/CarParkB2Art.cs').read_bytes()).hexdigest()
(O/'audit.json').write_text(json.dumps(res,indent=2));print('B2_ART_PASS',res['High']['triangles'],res['Low']['triangles'],res['byteTotal'],res['sourceSHA256'])

