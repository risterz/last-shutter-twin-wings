"""Assemble the exact packet geometry in Blender 4.3+; CPU Cycles studies.
An approximate studio return/threshold contextualizes the authored hero
parts. It is intentionally not a render of the full Unity mall or actors.
Usage: blender -b -t 1 -P blender_preview.py -- --proof /tmp/lift-check [--no-render]
"""
import argparse,gzip,io,math,struct,sys
from pathlib import Path
import bpy
from mathutils import Vector
SOURCE=Path(__file__).resolve().parent
sys.dont_write_bytecode=True
sys.path.insert(0,str(SOURCE))
from model import model,NAMES

p=argparse.ArgumentParser()
p.add_argument('--proof',type=Path,required=True)
p.add_argument('--asset',type=Path,default=SOURCE.parents[1]/'Assets/Resources/ServiceLift04/ServiceLift04.bytes')
p.add_argument('--no-render',action='store_true')
p.add_argument('--only',choices=['closed','counting','call','open'])
p.add_argument('--samples',type=int,default=40)
p.add_argument('--threads',type=int,default=1)
a=p.parse_args(sys.argv[sys.argv.index('--')+1:] if '--' in sys.argv else [])
a.proof.mkdir(parents=True,exist_ok=True)
bpy.ops.wm.read_factory_settings(use_empty=True)
bpy.context.preferences.filepaths.save_version=0
scene=bpy.context.scene
scene.name='Galeri Seri • Service Lift 04'
scene.unit_settings.system='METRIC';scene.unit_settings.scale_length=1.

def framing(q):
 # Unity looks across a left-handed front; use Blender's actual eye-right.
 return Vector((11.-q[0],12.65-q[2],q[1]))
f=gzip.GzipFile(fileobj=io.BytesIO(a.asset.read_bytes()))
assert f.read(4)==b'SL41'
maps=[]
for filename in ('LiftBase.png','LiftFinish.png','LiftNormal.png'):
 raw=f.read(struct.unpack('<I',f.read(4))[0])
 path=(a.proof/filename).resolve()
 path.write_bytes(raw)
 i=bpy.data.images.load(str(path))
 if filename!='LiftBase.png':i.colorspace_settings.name='Non-Color'
 i.pack()
 i.filepath='//'+filename
 maps.append(i)

def basic(name,colour,rough=.48,metal=.0,glow=None):
 m=bpy.data.materials.new(name);m.use_nodes=True;b=m.node_tree.nodes.get('Principled BSDF')
 b.inputs['Base Color'].default_value=(*colour,1.)
 b.inputs['Metallic'].default_value=metal
 b.inputs['Roughness'].default_value=rough
 m.diffuse_color=(*colour,1.)
 if glow:
  b.inputs['Emission Color'].default_value=(*glow,1.)
  b.inputs['Emission Strength'].default_value=1.
 return m
metal=basic('L04 • cut and anodized surfaces',(.22,.24,.22),.48,.8)
nodes=metal.node_tree.nodes;wire=metal.node_tree.links.new
main=nodes.get('Principled BSDF')
for no,img in enumerate(maps):
 t=nodes.new('ShaderNodeTexImage');t.image=img;t.label=img.name;t.extension='EXTEND';t.location=(-540,-320*no)
 if no==0:wire(t.outputs['Color'],main.inputs['Base Color'])
 if no==1:
  split=nodes.new('ShaderNodeSeparateColor')
  wire(t.outputs['Color'],split.inputs['Color'])
  wire(split.outputs['Red'],main.inputs['Metallic'])
  inverse=nodes.new('ShaderNodeMath');inverse.operation='SUBTRACT';inverse.inputs[0].default_value=1.
  wire(t.outputs['Alpha'],inverse.inputs[1]);wire(inverse.outputs[0],main.inputs['Roughness'])
 if no==2:
  nm=nodes.new('ShaderNodeNormalMap');nm.inputs['Strength'].default_value=.72
  wire(t.outputs['Color'],nm.inputs['Color']);wire(nm.outputs[0],main.inputs['Normal'])
led=basic('L04 • red dot matrix and call ring',(.37,.020,.010),.32,0.,(1.11,.099,.037))

def coll(name):
 c=bpy.data.collections.new(name);scene.collection.children.link(c)
 return c

def layout(kit,high):
 out=coll('01 – all nine Unity batches / High' if high else '02 – all nine Unity batches / Low')
 pub={}
 for name,g in model(high).items():
  geo=[];index=[];uv=[]
  for slot,P,U in g.tri():
   i=len(geo);geo.extend(framing(v)for v in P[::-1]);index.append((i,i+1,i+2))
   for x,y in U[::-1]:
    uv.extend(((slot%4*256+19+218*x)/1024,(slot//4*256+19+218*y)/1024))
  m=bpy.data.meshes.new(name)
  m.from_pydata(geo,[],index);m.update()
  m.uv_layers.new(name='Shared finish atlas').data.foreach_set('uv',uv)
  m.materials.append(led if name.startswith('Digit') or name=='Halo' else metal)
  o=bpy.data.objects.new(name,m);out.objects.link(o);pub[name]=o
  o['Selection']='High' if high else 'Low'
  o['Uses original animation']='Lead/return travel matches Unity metres'
 if not high:
  out.hide_viewport=True;out.hide_render=True
 return pub

H=layout(model,True);L=layout(model,False)
stage=coll('03 – contextual greybox / not shipped runtime mesh')
stone=basic('Limestone return',(.185,.214,.202),.77)
black=basic('Undercut steel',(.026,.033,.033),.56,.35)
zinc=basic('Inside freight skin',(.091,.124,.126),.46,.72)
gold=basic('Aged brass edge',(.235,.143,.075),.44,.73)
floor=basic('Honed floor',(.159,.168,.151),.61)
phosphor=basic('Soffit practical',(.47,.57,.57),.42,0.,(.27,.66,.66))
def box(name,at,size,m):
 bpy.ops.mesh.primitive_cube_add(size=1,location=framing(at))
 o=bpy.context.object;o.name=name
 o.dimensions=(size[0],size[2],size[1]);bpy.ops.object.transform_apply(location=False,rotation=False,scale=True)
 o.data.materials.append(m)
 for c in list(o.users_collection):c.objects.unlink(o)
 stage.objects.link(o)
 return o
for side in (-1,1):
 x=11.+1.563*side
 box('Existing return / proxy',(x,1.56,12.761),(.77,3.11,.09),black)
 box('Dark bent fascia / proxy',(x,1.312,12.812),(.61,2.52,.032),zinc)
 box('Brass fold / proxy',(11.+1.22*side,1.251,12.846),(.034,2.50,.021),gold)
 box('Stone wall / proxy',(11.+2.57*side,1.64,12.711),(1.41,3.28,.49),stone)
 for r in range(8):
  box('Jamb louver / proxy',(x,0.43+.251*r,12.837),(.292,.038,.037),black)
box('Old overhead / proxy',(11.,2.788,12.79),(3.16,.539,.140),zinc)
box('Soffit follow-through / proxy',(11.,2.457,12.784),(2.39,.031,.195),black)
box('Sill warm tube / proxy',(11.,2.438,12.844),(1.91,.010,.07),phosphor)
box('Floor under authoring asset',(11.,-.12,13.25),(7.1,.24,7.80),floor)
box('Car back / proxy',(11.,1.22,10.18),(2.80,2.44,.09),zinc)
for k in range(5):
 x=11.+(k-2)*.54
 box('Back wall crease / proxy',(x,1.30,10.25),(.015,2.07,.034),black)
 box('Lower car kick / proxy',(x,.396,10.28),(.465,.53,.032),black)
for s in (-1,1):
 box('Car return / proxy',(11.+1.373*s,1.22,11.38),(.06,2.44,2.4),black)
 box('Car batten / proxy',(11.+.71*s,2.43,11.28),(.145,.031,1.80),phosphor)

def light(name,at,target,power,colour,size):
 l=bpy.data.lights.new(name,'AREA')
 l.energy=power;l.color=colour;l.shape='DISK';l.size=size
 x=bpy.data.objects.new(name,l);stage.objects.link(x)
 x.location=framing(at);x.rotation_euler=(framing(target)-x.location).to_track_quat('-Z','Y').to_euler()
light('Dim corridor ceiling',(10.20,3.52,14.65),(11.,1.40,12.65),95,(1.,.89,.73),1.45)
light('Old cool traverse',(12.95,2.79,14.04),(11.,1.52,12.65),39,(.68,.86,1.),1.10)
light('Soffit loose bounce',(11.,2.33,12.78),(11.,1.38,11.61),23,(.68,.88,1.),.75)
light('Dull floor bounce',(11.28,.215,14.02),(11.,1.15,12.69),18,(1.,.85,.68),.61)

def cam(name,position,target,vertical):
 c=bpy.data.cameras.new(name);o=bpy.data.objects.new(name,c);stage.objects.link(o)
 c.sensor_fit='VERTICAL';c.sensor_height=24.;c.lens=12/math.tan(math.radians(vertical/2))
 o.location=framing(position)
 o.rotation_euler=(framing(target)-o.location).to_track_quat('-Z','Y').to_euler()
 return o
cams={
 'closed':cam('Gameplay height – closed',(11.24,1.644,16.10),(11.,1.55,12.73),54),
 'counting':cam('Reveal – reads 1 before opening',(11.255,1.36,16.936),(11.,1.376,12.94),43.7),
 'call':cam('Close shot – swipes, pushbutton and folded seam',(11.41,1.59,13.81),(11.,1.332,12.71),40.),
 'open':cam('Threshold – original 4-leaf displacement',(11.2,1.47,16.62),(11.,1.409,11.82),40.),
}
def pose(t):
 smooth=lambda x:x*x*(3-2*x)
 u=max(0.,min(1.,(t-.42)/1.18));p=smooth(u)
 for key,x in [('WestLead',-1.04),('WestReturn',-.52),('EastLead',1.34),('EastReturn',.67),('Halo',1.34)]:
  H[key].location.x=-x*p
 state='2' if 0.0001<t<.142 else '1' if .142<=t<.284 else 'G'
 for s in ('G','2','1'):
  o=H['Digit'+s];o.hide_render=o.hide_viewport=s!=state
 H['Halo'].hide_render=H['Halo'].hide_viewport=state=='G'

scene.render.engine='CYCLES'
scene.cycles.device='CPU'
scene.cycles.samples=max(12,min(256,a.samples));scene.cycles.use_denoising=False
scene.render.threads_mode='FIXED';scene.render.threads=max(1,min(4,a.threads))
scene.render.resolution_x=960;scene.render.resolution_y=636;scene.render.resolution_percentage=100
scene.render.image_settings.file_format='PNG'
scene.world=bpy.data.worlds.new('Dim rail hall')
scene.world.use_nodes=True
scene.world.node_tree.nodes.get('Background').inputs['Color'].default_value=(.138,.160,.157,1)
scene.world.node_tree.nodes.get('Background').inputs['Strength'].default_value=.34
scene.view_settings.view_transform='AgX'
scene.camera=cams['closed'];pose(0.)
scene.render.filepath='//lift-preview.png'
for screen in bpy.data.screens:
 for area in screen.areas:
  for s in area.spaces:
   if s.type=='VIEW_3D':
    s.region_3d.view_location=(0,-1.,1.41)
    s.region_3d.view_rotation=Vector((.21,-1,-.14)).to_track_quat('-Z','Y')
    s.region_3d.view_distance=5.2
   elif s.type=='FILE_BROWSER' and s.params:s.params.directory=b'//'
bpy.ops.wm.save_as_mainfile(filepath=str(SOURCE/'ServiceLift04.blend'),compress=True,relative_remap=False)
if not a.no_render:
 for k,t in (('closed',0.),('counting',.198),('call',.11),('open',1.62)):
  if a.only and a.only!=k:continue
  scene.camera=cams[k];pose(t)
  scene.render.filepath=str((a.proof/(k+'.png')).resolve())
  bpy.ops.render.render(write_still=True)

