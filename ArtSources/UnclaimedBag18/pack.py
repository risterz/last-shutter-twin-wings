from pathlib import Path as P
import hashlib,zipfile,json
d=P(__file__).resolve().parents[1];files={}
for folder in ['overlay','tests','author']:
 for p in (d/folder).rglob('*'):
  if p.is_file() and not p.is_symlink() and p.suffix not in ['.pyc','.blend1']:files[str(p.relative_to(d))]=p
for fn in ['README.md','proof/Unclaimed-Bag-Art-Preview.jpg','proof/final-test.log','proof/state.txt','proof/blender-low.log','proof/blender.log']:files[fn]=d/fn
manifest={k:hashlib.sha256(p.read_bytes()).hexdigest() for k,p in sorted(files.items())}
z=d/'Twin-Wings-v18-Unclaimed-Bag-source.zip'
with zipfile.ZipFile(z,'w',zipfile.ZIP_DEFLATED,compresslevel=7) as f:
 for key in sorted(files):f.write(files[key],key)
 f.writestr('manifest.json',json.dumps(manifest,indent=1))
with zipfile.ZipFile(z)as f:assert f.testzip() is None and all(hashlib.sha256(f.read(k)).hexdigest()==v for k,v in manifest.items())
print('BAG_PACKAGE_OK',z.stat().st_size,hashlib.sha256(z.read_bytes()).hexdigest(),len(manifest),'entries')
