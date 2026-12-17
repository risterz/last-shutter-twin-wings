"""Fit inherited TWG2 free-hand meshes around the B1 spinner. No full rebuild."""
import struct,hashlib
import numpy as np
from hand_ex import BASE,shake

def sat(x):
    return np.minimum(1,np.maximum(0,x))
def smooth(x):
    q=sat(x);return q*q*(3-2*q)
def calibrate(k,q,hi):
    s=1 if k=='male' else 0
    # Wrist to longest knuckles and original fan of the four free fingers.
    # +C toward thumb, +W on the palmar side, +D along forearm toward fingers.
    knuckle=.099 if s else .072
    centerW=.0443 if s else .0455
    centerC=.0022 if s else -.0018
    grip=np.array((knuckle,centerC,centerW))
    # Guide lines at the MCP and distal pads, measured on the stock skin.
    fromc=np.array([-.039,-.020,.007,.032] if s else [-.038,-.022,-.002,.024])
    toc=np.array([-.057,-.034,.003,.045] if s else [-.057,-.039,-.009,.027])
    newc=np.array([-.030,-.011,.009,.031] if s else [-.025,-.009,.008,.026])
    front=np.array([.152,.187,.201,.185] if s else [.108,.135,.145,.136])
    fit_lo=.087 if s else .070
    fit_hi=.208 if s else .147
    h=q[hi]
    def stretched(a):
        return sat((a[:,0,None]-knuckle)/(front-knuckle))
    def lanes(a):
        t=stretched(a)
        center=fromc+t*(toc-fromc)
        d=np.abs(a[:,1,None]-center)
        return t,center,np.argmin(d,axis=1)
    # Depth tracks exclude the exceptionally outstretched thumb. Fit each
    # digit centre from the stock control cage where its opposing two surfaces
    # are present, then continue the nearest tangent back across the knuckles.
    steps=np.linspace(fit_lo,fit_hi,20)
    depths=[]
    _,centers0,chosen=lanes(h)
    for j in range(4):
        finite=(chosen==j)&(h[:,1]<(.057 if s else .048))
        finite&=(h[:,0]>(.111 if s else .085)) & (h[:,2] < (.039 if s else .068))
        layer=h[finite]
        assert len(layer)>18
        track=[]
        for x in steps:
            nearest=layer[np.argsort(abs(layer[:,0]-x))[:22],2]
            estimate=(np.quantile(nearest,.22)+np.quantile(nearest,.78))*.5
            track.append(estimate)
        q=np.array(track)
        if s:q=np.clip(q,-.010,.013)
        else:q=np.clip(q,.003,.055)
        depths.append(q)
    depths=np.array(depths)
    # Nearest each lane gives the original individual taper; at the warm web
    # keep the mapper nearly identity, so the welded palm cannot split.
    def morph(x):
        d,c,w=x.T
        t,lane,which=lanes(x)
        idx=np.arange(len(x))
        dist=(d-knuckle)
        bend=smooth((dist+.013)/.029)
        tw=smooth((c-(.040 if s else .026))/(.034 if s else .023))*smooth((w-(.019 if s else .014))/(.033 if s else .030))
        tw*=1.-smooth((d-(.116 if s else .087))/(.020 if s else .020))
        fanTarget=(c-(lane[idx,which]-newc[which])*bend*(1-tw))
        w0=np.zeros(len(x))
        for j in range(4):
            m=which==j
            w0[m]=np.interp(d[m],steps,depths[j])
        # Thumb and pads rotate as flesh around the cylindrical form, not a
        # wrist rotation. Mid/pinky have a softer wrap than index.
        normalized=np.clip(w-w0*(.88 if s else .96),-.025,.022)
        radius=.03125+.0026*np.logaddexp(0.,(centerW-normalized-.03125)/.0026)
        arc=np.maximum(0.,dist)/(.0437 if s else .0428)
        arc+=.077*np.sin(np.pi*np.minimum(1,arc/2.5))*(1.-tw)
        spun=np.column_stack((knuckle+np.sin(arc)*radius,fanTarget,centerW-np.cos(arc)*radius))
        faded=smooth(dist/.013)
        joined=x+(spun-x)*faded[:,None]*(1.-tw[:,None])
        # Translate, roll and adduct the free opposed thumb as a separate
        # softly weighted region. Thumb skin/UV and old male thumbnail persist.
        move=np.array([-.043,-.042,-.018] if s else [-.021,-.024,-.003])
        joined+=tw[:,None]*move
        # The padded hand cannot bore through the spinning sleeve. Apply the
        # smallest radial correction to original skin points in its 124mm span.
        toward=(joined-grip)[:,[0,2]]
        r=np.linalg.norm(toward,axis=1)
        near=(r<.03123)&(np.abs(joined[:,1]-centerC)<.0615)&(d>.040)
        if near.any():
            toward=toward[near]*(.03123/np.maximum(.0005,r[near]))[:,None]
            joined[near,0]=grip[0]+toward[:,0]
            joined[near,2]=grip[2]+toward[:,1]
        joined[d<.035]=x[d<.035]
        return joined
    return grip,morph

def unit(x):return x/np.maximum(1.e-9,np.linalg.norm(x,axis=1)[:,None])
def produce(k):
    count,binds,v,q,M,hi,faces=shake(k)
    g,func=calibrate(k,q,hi)
    p=q[hi];dst=func(p);dv=(dst-p)@M.T
    # Carry the baked corner normals through the differential of the artistic
    # deformation. Low Jacobian vertices at pressed skin pads use local face normals.
    eps=.00016
    j=np.stack([(func(p+eps*D)-func(p-eps*D))/(2*eps) for D in np.eye(3)],axis=2)
    oldNorm=np.array(v['f1'][hi],dtype=float);oldNorm=unit(oldNorm)
    co=oldNorm@M
    dn=(unit((np.transpose(np.linalg.pinv(j),axes=(0,2,1))@co[:,:,None])[:,:,0])@M.T)
    coords=q.copy();coords[hi]=dst
    norm=v['f1'].astype(np.float64)/32767
    def area_n(x):
        a=x[faces]
        return np.cross(a[:,1]-a[:,0],a[:,2]-a[:,0])
    xyz=coords@M.T
    areas=area_n(xyz)
    ar=np.linalg.norm(areas,axis=1)
    unweighted=np.zeros_like(norm)
    for i in range(3):np.add.at(unweighted,faces[:,i],unit(areas)*np.sqrt(ar)[:,None])
    rough=unit(unweighted[hi])
    dn=unit(np.where((np.sum(rough*dn,axis=1)<.62)[:,None],rough,dn*.61+rough*.39))
    dn[np.linalg.norm(dv,axis=1)<.00003]=oldNorm[np.linalg.norm(dv,axis=1)<.00003]
    norm[hi]=dn
    same=np.sum(unit(areas)*norm[faces].mean(1),axis=1)
    minr=np.linalg.norm((dst-g)[:,[0,2]],axis=1)
    inside=(abs(dst[:,1]-g[1])<.0615)&(minr<.0311)
    im=xyz[faces]
    print(k,'N',len(hi),'axis',g.round(4),'min triangle',round(float(np.min(ar*.5)),10),
          'forward',int(sum(same>0)),len(same),'min radial',minr.min(),'inside',sum(inside))
    print(' min positive areas', np.quantile(ar,[0,.005,.01,.04,.10]))
    key='WinchGrip'+k.capitalize()
    flag=np.linalg.norm(dv,axis=1)>.000027
    assert sum(flag)>400
    # Signed normal delta +/-2; sub-mm landmark precision. Coordinate and
    # original body records remain intact, including v8 right-hand torch.
    qp=np.round(dv[flag]*10000).astype(np.int32)
    qn=np.round((dn-oldNorm)[flag]*16000).astype(np.int32)
    assert np.max(np.abs(np.vstack((qp,qn))))<32767
    store=bytearray(struct.pack('<4sII3f',b'CRG2',count,int(sum(flag)),*(g@M.T)))
    store+=hashlib.sha256((BASE/'Assets/Resources'/('TwinGuard'+k.capitalize()+'.bytes')).read_bytes()).digest()
    for i,p,n in zip(hi[flag],qp,qn):store+=struct.pack('<I6h',int(i),*p.tolist(),*n.tolist())
    (BASE/'Assets/Resources'/(key+'.bytes')).write_bytes(store)
    print(len(store),hashlib.sha256(store).hexdigest(), 'nonzero',sum(flag))

if __name__=='__main__':
 for k in ('male','female'):produce(k)

