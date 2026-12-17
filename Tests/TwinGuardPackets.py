"""Read-only validation: python Tests/TwinGuardPackets.py. No Blender/Python packages required."""
from pathlib import Path
from hashlib import sha256
from struct import Struct,unpack_from,iter_unpack
from math import dist,isfinite
import json

def validate(root,kind):
    data=(root/'Assets/Resources'/('TwinGuard'+kind.capitalize()+'.bytes')).read_bytes()
    payload=root/'ArtSources/Security'/(kind+'-mesh.json')
    if payload.exists():
        meta=json.loads(payload.read_text(encoding='utf8'))
        assert meta['sha256']==sha256(data).hexdigest()
    version,count,faces,atlas=unpack_from('<4sIII',data)
    assert version==b'TWG2' and len(data)==448+count*40+faces*12+atlas
    assert count>10000 and 15000<faces<150000 and atlas>65000
    rig=[unpack_from('<6f',data,16+j*24) for j in range(18)]
    head=[p[:3] for p in rig]
    assert head[11][0]>0 and head[5][0]<0 and head[14][0]>0 and head[8][0]<0
    assert all(.025<dist(p[:3],p[3:])<.80 for p in rig)
    assert abs(dist(rig[17][:3],rig[17][3:])-.10)<.005
    assert rig[17][1]-rig[17][4]>.09
    assert 1.2<head[4][1]<1.9
    assert len(data[-atlas:])==atlas and data[-atlas:-atlas+8]==b'\x89PNG\r\n\x1a\n'
    assert unpack_from('>II',data,len(data)-atlas+16)==(1024,1024)
    vertex=Struct('<3f3h2f4B2B4B4B')
    positions=[];normals=[];tags=set();jointset=set()
    multiple=0;texels=0
    for row in vertex.iter_unpack(data[448:448+count*40]):
        p,n,uv,tag,idx,weights=row[:3],row[3:6],row[6:8],row[11],row[14:18],row[18:22]
        assert all(isfinite(value) for value in p+uv)
        assert max(idx)<17 and sum(weights)==255 and weights[0]>0
        assert abs(sum(t*t for t in n)/(32767**2)-1)<.003
        assert all(-.01<=c<=1.01 for c in uv), uv
        jointset.update(i for i,w in zip(idx,weights) if w)
        if weights[1]: multiple+=1
        if tag>=128: texels+=1
        positions.append(p);normals.append(n);tags.add(tag&127)
    assert jointset==set(range(17)) and multiple>125
    assert {1,2,3,4}.issubset(tags) and tags.issubset(set(range(7))) and texels>2000
    lowest=min(p[1] for p in positions);highest=max(p[1] for p in positions)
    assert -.02<=lowest<=.035 and 1.48<highest<2.01
    valid=positive=0
    for a,b,c in iter_unpack('<III',data[448+count*40:len(data)-atlas]):
        assert min(a,b,c)>=0 and max(a,b,c)<count and len({a,b,c})==3
        x,y,z=positions[a];u,v,w=positions[b];r,s,t=positions[c]
        u-=x;v-=y;w-=z;r-=x;s-=y;t-=z
        f=(v*t-w*s,w*r-u*t,u*s-v*r)
        if any(f):valid+=1
        if sum(f[i]*(normals[a][i]+normals[b][i]+normals[c][i]) for i in range(3))>0:positive+=1
    assert valid==faces and positive>faces*.995,(valid,positive,faces)
    print('PASS',kind,count,'vertices,',faces,'triangles,',multiple,'blended vertices,',len(jointset),'joints,',round(highest,3),'m',sha256(data).hexdigest())

if __name__=='__main__':
    root=Path(__file__).resolve().parents[1]
    for guard in ['male','female']:validate(root,guard)
