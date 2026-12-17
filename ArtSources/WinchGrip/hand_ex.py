import numpy as np,struct,json,pathlib
BASE=pathlib.Path(__file__).resolve().parents[2]
def shake(k):
 root=BASE/'Assets/Resources'
 by=(root/('TwinGuard'+k.capitalize()+'.bytes')).read_bytes()
 count,tri,atlas=struct.unpack_from('<3I',by,4)
 binds=np.frombuffer(by[16:448],'<f4').reshape(-1,2,3)
 v=np.frombuffer(by[448:448+40*count],dtype='3f4,3i2,2f4,4u1,2u1,4u1,4u1')
 faces=np.frombuffer(by[448+40*count:-atlas],'<i4').reshape(-1,3)
 d=(binds[7,0]-binds[6,0]);d/=np.linalg.norm(d);c=np.array([0.,0.,1.])
 w=np.cross(c,d);w/=np.linalg.norm(w)
 M=np.stack((d,c,w),axis=1)
 m=json.loads((BASE/'ArtSources/Security'/(k+'-mesh.json')).read_text())['objects'];i=0
 hand=np.zeros(count,bool)
 for name,n in m.items():
    if 'relaxed utility hand L' in name or 'articulated natural hand L' in name or 'Left thumbnail' in name:hand[i:i+n]=True
    i+=n
 hi=np.where(hand)[0]
 assert 900<len(hi)<1600
 assert np.count_nonzero(hand[faces])==3*np.count_nonzero(hand[faces].all(axis=1))
 t=faces[hand[faces].all(axis=1)]
 x=(v['f0']-binds[7,0])@M
 return count,binds,v,x,M,hi,t
