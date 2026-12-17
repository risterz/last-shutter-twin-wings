#!/usr/bin/env python3
"""Read the shipped payload independently; check every surface mip, room and floor.

python ArtSources/ClosingTime/check.py [optional manifest.json]
"""
from pathlib import Path
from PIL import Image
import numpy as np
import struct,gzip,hashlib,json,io,sys
assets=Path(__file__).resolve().parents[2]/'Assets'
packet=assets/'StreamingAssets'/'RealMallSurfaces.bytes'
air=assets/'Resources'/'ClosingTimeClouds.bytes'
sha=lambda path:hashlib.sha256(path.read_bytes()).hexdigest()
def check():
    b=io.BytesIO(gzip.decompress(packet.read_bytes()))
    def read(form):
        return struct.unpack('<'+form,b.read(struct.calcsize('<'+form)))
    assert read('4sB')==(b'RMS2',9)
    total,levels=0,0
    results=[]
    for k in range(9):
        i,n=read('BH')
        assert i==k and n==(1024 if not k else 512)
        item={'index':i,'size':n}
        for j in range(3):
            size=read('I')[0]
            total+=size
            raw=b.read(size)
            assert len(raw)==size
            cursor,dim=0,n
            while dim:
                stride=max(1,dim//4)**2*(8 if not j else 16)
                field=raw[cursor:cursor+stride]
                assert len(field)==stride
                im=Image.frombytes('RGBA',(max(4,dim),)*2,field,'bcn',(3 if j else 1,'DXT5' if j else 'DXT1'))
                pixels=np.asarray(im)[:dim,:dim]
                if j==0:
                    assert pixels[...,3].min()==255
                    if dim==n:
                        assert pixels[...,:3].std()>5
                        item['albedo']=np.round(pixels[...,:3].mean(axis=(0,1)),1).tolist()
                elif j==1:
                    assert pixels[...,0].min()==255
                    norm=pixels[...,[3,1]].astype(np.float32)/127.5-1
                    assert np.square(norm).sum(axis=-1).max()<1.0
                    if dim==n:
                        assert abs(norm.mean())<.021
                        item['normal_range']=np.round(np.linalg.norm(norm,axis=-1).max().item(),4)
                else:
                    assert pixels[...,1:3].max()==0
                    if dim==n:
                        assert pixels[...,3].std()>5
                        item['finish']=np.round(pixels[...,[0,3]].mean(axis=(0,1)),1).tolist()
                cursor+=stride
                dim//=2
                levels+=1
            assert cursor==size
        results.append(item)
    assert total==10486360
    decks=[]
    for k in range(2):
        w,h,x0,z0,x1,z1=read('HH4f')
        assert (w,h)==[(1024,768),(512,448)][k]
        field=np.frombuffer(b.read(w*h*4),dtype=np.uint8).reshape(h,w,4)
        def ao(x,z):
            return int(field[int(h*(z-z0)/(z1-z0)),int(w*(x-x0)/(x1-x0)),3])
        if k==0:
            assert ao(0,-7)>240 and ao(0,0)>240 and ao(0,23)<100
            assert all(ao(x,z)<100 for x,z in [(5,-3.5),(-27,25),(27,25)])
            assert ao(14.5,12.4)>215 and ao(30,12.4)>215
        else:
            assert ao(-4,45)<100 and ao(11.5,49)>215
            assert ao(-5,29.5)>215 and ao(5,29.5)>215
        decks.append({'dimensions':[w,h],'bytes':int(field.nbytes),'peak_rgb':int(field[...,:3].max())})
    assert read('B')==(10,)
    probes=[]
    for k in range(10):
        idx,n,*coords=read('BH9f')
        p,lo,hi=np.array(coords).reshape(3,3)
        assert idx==k and n==(128 if k<7 else 64) and np.all((p>lo)&(p<hi))
        base=n;mem=0;peak=0;rows=0
        while n:
            blob=b.read(n*n*6*8)
            mem+=len(blob)
            values=np.frombuffer(blob,dtype='<f2').reshape(6,n,n,4)
            assert np.isfinite(values).all() and np.min(values)>=0 and np.all(values[...,3]==1.)
            peak=max(peak,float(values[...,:3].max()))
            n//=2;rows+=6
        assert peak>.38
        probes.append({'index':k,'size':base,'face_mips':rows,'bytes':mem,'max':round(peak,4)})
    assert not b.read(1)
    with Image.open(air) as sky:
        assert sky.size==(1536,640) and sky.mode=='RGB'
        pix=np.asarray(sky,dtype=np.int16)
        assert np.abs(pix[:,0]-pix[:,-1]).mean()<3 and pix[:320].std()>15
    return {'packetBytes':packet.stat().st_size,'packetSHA256':sha(packet),
            'skyBytes':air.stat().st_size,'skySHA256':sha(air),'bcBytes':total,
            'surfaceMipLevels':levels,'families':results,'decks':decks,'probes':probes,
            'lightingBytesRGBAHalf':sum(t['bytes'] for t in probes),
            'probeMipFaces':sum(t['face_mips'] for t in probes),
            'deckBytes':sum(t['bytes'] for t in decks)}
if __name__=='__main__':
    result=check()
    if len(sys.argv)>1: Path(sys.argv[1]).write_text(json.dumps(result,indent=2)+'\n')
    print({k:v for k,v in result.items() if type(v)!=list})

