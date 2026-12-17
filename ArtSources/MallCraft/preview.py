"""Blender 4.3.2: CPU turntable proof of new kit meshes from the *packed* asset.
Only new geometry and a plain studio ground in these views. Not game captures.
Run after build.py --proof proof, then:
blender -b -t 1 -P preview.py -- /path/to/proof
"""
import bpy,sys,io,gzip,struct,math
from pathlib import Path
from mathutils import Vector
args=sys.argv[sys.argv.index('--')+1:]
dest=Path(args[0]).resolve()
path=Path(__file__).resolve().parents[2]/'Assets'/'Resources'/'MallCraft.bytes'
raw=io.BytesIO(gzip.decompress(path.read_bytes()))
assert raw.read(4)==b'GSM1'
def unpack(s):return struct.unpack(s,raw.read(struct.calcsize(s)))
for f in ('paint','finish','relief'):
 n,=unpack('<i')
 assert raw.read(n)==(dest/(f+'.png')).read_bytes()
areas={}
for i in range(unpack('<B')[0]):
 name=raw.read(unpack('<B')[0]).decode('ascii')
 a,b,c,p,q=unpack('<3bHH')
 faces=[]
 for j in range(p+q):
  code,=unpack('<B');n=3 if code&64 else 4
  verts=[];uv=[]
  for k in range(n):
   x,y,z=unpack('<3h')
   verts.append((x*.0005+a,y*.0005+b,z*.0005+c))
   uv.append((((code&7)*128+(119 if k>=2 else 9))/1024,1-(((code>>3)&7)*128+(9 if k in (1,2) else 119))/1024))
  faces.append((verts,uv))
 areas[name]=faces
assert not raw.read(1)
bpy.ops.wm.read_factory_settings(use_empty=True)
s=bpy.context.scene
s.render.engine='CYCLES';s.cycles.samples=10;s.cycles.use_denoising=False;s.cycles.max_bounces=3
s.cycles.device='CPU'
s.render.threads_mode='FIXED';s.render.threads=1
s.render.resolution_x=800;s.render.resolution_y=640;s.render.resolution_percentage=100
s.render.image_settings.file_format='PNG'
s.view_settings.view_transform='AgX';s.view_settings.exposure=.10
s.world=bpy.data.worlds.new('Cloud neutral studio')
s.world.use_nodes=True
s.world.node_tree.nodes.get('Background').inputs[0].default_value=(.34,.37,.39,1)
s.world.node_tree.nodes.get('Background').inputs[1].default_value=.68
mat=bpy.data.materials.new('GS_Craft');mat.use_nodes=True
tree=mat.node_tree
principled=tree.nodes.get('Principled BSDF')
def texture(name,data=False):
 node=tree.nodes.new('ShaderNodeTexImage')
 node.image=bpy.data.images.load(str(dest/(name+'.png')))
 if data:node.image.colorspace_settings.name='Non-Color';node.image.alpha_mode='CHANNEL_PACKED'
 return node
albedo=texture('paint');relief=texture('relief',True);mask=texture('finish',True)
tree.links.new(albedo.outputs[0],principled.inputs['Base Color'])
n=tree.nodes.new('ShaderNodeNormalMap');n.inputs['Strength'].default_value=.82
tree.links.new(relief.outputs[0],n.inputs['Color']);tree.links.new(n.outputs[0],principled.inputs['Normal'])
separate=tree.nodes.new('ShaderNodeSeparateColor')
tree.links.new(mask.outputs[0],separate.inputs['Color']);tree.links.new(separate.outputs[0],principled.inputs['Metallic'])
rough=tree.nodes.new('ShaderNodeMath');rough.operation='SUBTRACT';rough.inputs[0].default_value=1
tree.links.new(mask.outputs[1],rough.inputs[1]);tree.links.new(rough.outputs[0],principled.inputs['Roughness'])
def coord(xyz):return Vector((xyz[0],xyz[2],xyz[1]))
def proof(name,group,box,offset,target,floor=True):
 if len(args)>1 and name not in args[1:]:return
 for o in list(s.objects):bpy.data.objects.remove(o,do_unlink=True)
 a,b=box;vertices=[];UV=[];indices=[]
 for v,u in areas[group]:
  center=tuple(sum(q[k] for q in v)/len(v) for k in range(3))
  if not all(a[k]<center[k]<b[k] for k in range(3)):continue
  idx=len(vertices);vertices.extend(coord(pt) for pt in v);UV.extend(u);indices.append(tuple(range(idx,idx+len(v)))[::-1])
 print('Kit model',name,len(indices),'faces')
 mesh=bpy.data.meshes.new(name)
 mesh.from_pydata(vertices,[],indices);mesh.update()
 layer=mesh.uv_layers.new()
 for loop in mesh.loops:layer.data[loop.index].uv=UV[loop.vertex_index]
 kit=bpy.data.objects.new(name,mesh);s.collection.objects.link(kit);kit.data.materials.append(mat)
 pt=coord(target);delta=coord(offset);size=delta.length
 if floor:
  bpy.ops.mesh.primitive_plane_add(size=size*100,location=(pt.x,pt.y,a[1]+.001))
  ground=bpy.data.materials.new('Proof floor');ground.diffuse_color=(.159,.165,.161,1)
  bpy.context.active_object.data.materials.append(ground)
 for idx,(dir,tint,power,span) in enumerate([((.44,-.57,.85),(1,.88,.75),13,.83),((-.73,-.34,.44),(.85,.9,1),7,.59),((.24,.52,.51),(1,.77,.54),12,.57)]):
  shape=bpy.data.lights.new('Panel','AREA');shape.size=size*span;shape.energy=power*size*size;shape.color=tint
  o=bpy.data.objects.new('Panel',shape);s.collection.objects.link(o)
  o.location=pt+Vector(dir)*size
  o.rotation_euler=(pt-o.location).to_track_quat('-Z','Y').to_euler()
 camera=bpy.data.cameras.new('Detail');camera.lens=49
 eye=bpy.data.objects.new('Study',camera);s.collection.objects.link(eye);s.camera=eye
 eye.location=pt+delta;eye.rotation_euler=(-delta).to_track_quat('-Z','Y').to_euler()
 s.render.filepath=str(dest/(name+'.png'))
 bpy.ops.render.render(write_still=True)
proof('planter','G Cinema lobby',((-8.9,-.001,12.9),(-7.12,2.65,14.35)),(-1.25,.67,3.77),(-8,1.018,13.5))
proof('lift','G Cinema lobby',((-12.81,-.001,12.19),(-9.16,4.25,13.6)),(-2.66,.92,7.22),(-11,2.083,12.79))
proof('panel','G Entrance',((3.425,-.001,12.1),(5.635,2.905,12.501)),(1.98,.454,-4.886),(4.535,1.37,12.328))
proof('bunga','L2 Bunga',((-6.13,4.00,42.84),(-1.87,9.5,47.16)),(-2.764,.13,-8.466),(-4,6.72,45))
proof('tea','G Cinema north',((-12.421,-.001,38.621),(-11.581,1.599,39.651)),(.657,.433,-2.745),(-11.972,.7,39.194))
proof('lotion','G Style north',((17.52,-.001,38.621),(18.44,1.599,39.651)),(.659,.521,-2.716),(18.032,.721,39.194))
proof('lift-trim','G Escalator',((-4.1,-.001,20.299),(-3.36,1.205,20.799)),(.471,.484,-2.2),(-3.75,.523,20.5))
proof('cake','G Arcade West',((-7.65,-.001,6.384),(-6.676,1.626,7.231)),(2.686,.59,.69),(-7.194,.705,6.803))
proof('sushi','G Cinema return',((-34.65,-.001,20.617),(-33.666,1.649,21.461)),(2.42,1.04,-.587),(-34.194,.66,21.028))
proof('books','G Arcade West',((-8.75,.88,-6.61),(-7.1,2.051,-6.29)),(.43,.201,-2.432),(-7.923,1.45,-6.439),False)
