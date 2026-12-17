"""TWG2, Last Shutter: Twin Wings. Run from Blender 4.3+ in Object mode.

export('female', '/path/to/project', bpy.data.objects['Rig'], [...], '/path/atlas.png')
Armature heads in METRES in bind pose, Blender X right, -Y forward, Z up.
Mark skin/reflective tape/team panel/torch glass via material name prefixes
SKIN, TRIM, ROLE, LENS. Optional NUM1/NUM2 overlays select by role.
Default base colors are linear; direct image-Base Color uses the atlas, as
does mat['guard_uv']=True. A point or corner color attribute multiplies albedo
unless mat['guard_vcol']=False. One atlas for all UV-mapped surfaces.
Use object or material custom property guard_uv_u_center on lettering, in
texture units. A front-facing camera sees the labels from the opposite axis.
The armature is restored without saving, the mesh list acts as an allowlist.
"""
import bpy, math, struct, pathlib, hashlib, json
from collections import Counter

BONES=['hips','spine','chest','neck','head']
BONES += [a+'.'+s for s in ('L','R') for a in ('upperarm','forearm','hand','thigh','shin','foot')]
TAGS=['DEFAULT','ROLE','TRIM','LENS','SKIN','NUM1','NUM2']
fmt=struct.Struct('<3f3h2f4B2B4B4B')
assert fmt.size==40

def unit(x):
    if not math.isfinite(x): raise ValueError('Non-finite property')
    return min(1,max(0,x))

def srgb(x):
    x=unit(x)
    return round(255*(12.92*x if x<=0.0031308 else 1.055*pow(x,1/2.4)-0.055))

def swap(v):
    return (v.x,v.z,-v.y)

def p(v):
    if not all(math.isfinite(x) for x in v):raise ValueError('Invalid position')
    return struct.pack('<3f',*swap(v))

def props(mat):
    if not mat: raise ValueError("Mesh with no material != patrol uniform.")
    typ=next((j for j,s in enumerate(TAGS[1:],1) if mat.name.upper().startswith(s)),0)
    standard=next((n for n in mat.node_tree.nodes if n.type=='BSDF_PRINCIPLED'),None) if mat.use_nodes else None
    image=False
    base=mat.diffuse_color[:3]
    rough,metal=mat.roughness, mat.metallic
    if standard:
        slot=standard.inputs['Base Color']
        image=any(link.from_node.type=='TEX_IMAGE' for link in slot.links)
        base=slot.default_value[:3]
        rough=standard.inputs['Roughness'].default_value
        metal=standard.inputs['Metallic'].default_value
    image=bool(mat.get('guard_uv',image))
    if image or typ==1: base=(1.,1.,1.)
    vcol=bool(mat.get('guard_vcol',True))
    return (typ | (128 if image else 0),base,round(unit(rough)*255),round(unit(metal)*255),vcol)

def weights(vertex,mapping,rigid,obj):
    parts=[]
    for g in vertex.groups:
        if g.group in mapping and g.weight>1.e-6:
            parts.append((g.weight,mapping[g.group]))
    parts=sorted(parts,reverse=True)[:4]
    if not parts:
        if rigid not in BONES:
            raise ValueError(f'Unweighted: {obj.name} vertex {vertex.index}; use obj["guard_bone"] for rigid parts.')
        parts=[(1.,BONES.index(rigid))]
    slots=[0]*4; ws=[0]*4
    total=sum(v for v,_ in parts)
    for j,(v,index) in enumerate(parts):
        slots[j]=index
        ws[j]=round(255*v/total)
    ws[0]+=255-sum(ws)
    return (*slots,*ws)

def export(character,out,armature,meshes,atlas=None):
    if character not in ('male','female'): raise ValueError(character)
    if armature.type!='ARMATURE': raise ValueError('Expected armature object')
    meshes=list(meshes)
    if not meshes or len(meshes)!=len(set(meshes)): raise ValueError("Missing or duplicate mesh")
    atlas=pathlib.Path(atlas).read_bytes() if atlas else b''
    if atlas:
        if not atlas.startswith(b'\x89PNG\r\n\x1a\n'): raise ValueError('Expected a PNG')
        w,h=struct.unpack_from('>II',atlas,16)
        if min(w,h)<64 or max(w,h)>2048: raise ValueError('Atlas dimensions')
    old=armature.data.pose_position
    armature.data.pose_position='REST'
    try:
        bpy.context.view_layer.update()
        deps=bpy.context.evaluated_depsgraph_get()
        skeleton=bytearray()
        for name in BONES:
            bone=armature.data.bones[name]
            skeleton+=p(armature.matrix_world@bone.head_local)
            skeleton+=p(armature.matrix_world@bone.tail_local)
        anchors=[]
        for key in ('TorchLens','TorchAim'):
            mark=bpy.data.objects[key].evaluated_get(deps)
            loc=mark.matrix_world.translation
            anchors.append(loc.copy())
            skeleton+=p(loc)
        if (anchors[1]-anchors[0]).length < .005: raise ValueError('TorchAim must be in front of TorchLens')
        tags=Counter(); joints=Counter(); objects={}; vert=bytearray(); face=bytearray()
        minimum=[float('inf')]*3;maximum=[-float('inf')]*3
        bad=0
        for raw in meshes:
            if raw.type!='MESH': raise ValueError(f'Non-mesh {raw.name}')
            obj=raw.evaluated_get(deps)
            m=obj.to_mesh(preserve_all_data_layers=True,depsgraph=deps)
            try:
                mat=obj.matrix_world.copy()
                inverse=mat.to_3x3().inverted().transposed()
                negative=mat.to_3x3().determinant()<0
                rigid=raw.get('guard_bone',raw.parent_bone if raw.parent_type=='BONE' else '')
                mapping={g.index:BONES.index(g.name) for g in obj.vertex_groups if g.name in BONES}
                shading={}; colors=m.color_attributes.active_color
                if colors and colors.domain not in ('POINT','CORNER'): colors=None
                uv=m.uv_layers.active
                m.calc_loop_triangles()
                position=[swap(mat@v.co) for v in m.vertices]
                skin={}; baked={}; oldn=len(vert)//fmt.size
                corner=m.corner_normals
                for tri in m.loop_triangles:
                    prop=tri.material_index
                    if prop not in shading:
                        if prop>=len(m.materials): raise ValueError('Missing material for '+obj.name)
                        shading[prop]=props(m.materials[prop])
                    tag,base,r,metal,vcol=shading[prop]
                    if tag>=128 and (not uv or not atlas): raise ValueError(f"UV or Atlas missing: {obj.name}")
                    center=m.materials[prop].get('guard_uv_u_center',raw.get('guard_uv_u_center'))
                    indices=[]
                    if tri.area<1.e-14: bad+=1;continue
                    for loop in tri.loops:
                        index=m.loops[loop].vertex_index
                        co=position[index]
                        if not all(math.isfinite(v) for v in co):raise ValueError('Invalid vertex')
                        if index not in skin:
                            skin[index]=weights(m.vertices[index],mapping,rigid,obj)
                            for b,q in zip(skin[index][:4],skin[index][4:]):
                                if q:joints[BONES[b]]+=1
                        normal=inverse@corner[loop].vector
                        if normal.length_squared<1.e-12: normal=inverse@tri.normal
                        normal.normalize()
                        normal=[round(c*32767) for c in swap(normal)]
                        tx=uv.data[loop].uv[:] if tag>=128 else (0.,0.)
                        if tag>=128 and center is not None:tx=(2*float(center)-tx[0],tx[1])
                        if not all(math.isfinite(x) for x in tx): raise ValueError('Invalid UV')
                        diff=base
                        if colors and vcol:
                            color=colors.data[loop if colors.domain=='CORNER' else index].color
                            diff=[c*color[j] for j,c in enumerate(base)]
                        key=fmt.pack(*co,*normal,*tx,*map(srgb,diff),tag,r,metal,*skin[index])
                        if key not in baked:
                            baked[key]=len(vert)//fmt.size
                            vert+=key
                            for j,v in enumerate(co):
                                minimum[j]=min(minimum[j],v)
                                maximum[j]=max(maximum[j],v)
                        indices.append(baked[key])
                    if negative:indices.reverse()
                    face+=struct.pack('<III',*indices)
                    tags[TAGS[tag & 127]]+=1
                    if tag>=128: tags['ATLAS']+=1
                objects[raw.name]=len(vert)//fmt.size-oldn
            finally:
                obj.to_mesh_clear()
        nv,nt=len(vert)//fmt.size,len(face)//12
        if not (0<nv<=500000 and 0<nt<=300000):raise ValueError(f'Geometry budget {nv}/{nt}')
        if len(atlas)>16*1024*1024:raise ValueError('Atlas must fit in 16 MiB')
        data=struct.pack('<4sIII',b'TWG2',nv,nt,len(atlas))+skeleton+vert+face+atlas
        project=pathlib.Path(out)
        folder=project/'Assets/Resources'
        folder.mkdir(parents=True,exist_ok=True)
        filename='TwinGuard'+character.capitalize()+'.bytes'
        meta={'character':character,'vertices':nv,'triangles':nt,'atlasBytes':len(atlas),'min':minimum,'max':maximum,
             'tags':dict(tags),'joints':dict(joints),'droppedDegenerates':bad,'torch':[swap(a) for a in anchors],
             'file':filename,'bytes':len(data),'sha256':hashlib.sha256(data).hexdigest()}
        (folder/filename).write_bytes(data)
        print('TWG_EXPORT',json.dumps(meta),flush=True)
        details=project/'ArtSources/Security'
        details.mkdir(parents=True,exist_ok=True)
        meta['objects']=objects
        (details/(character+'-mesh.json')).write_text(json.dumps(meta,indent=2)+'\n')
        return meta
    finally:
        armature.data.pose_position=old
        bpy.context.view_layer.update()
