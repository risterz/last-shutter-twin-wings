# Original archive footage for CSG: a practical miniature rendered with a single seat left open.
import bpy, math, sys
from mathutils import Vector
from pathlib import Path
D=Path(__file__).resolve().parent
bpy.ops.wm.read_factory_settings(use_empty=True)
sc=bpy.context.scene;sc.render.engine='CYCLES';sc.cycles.samples=16;sc.cycles.use_denoising=False
sc.cycles.device='CPU';sc.cycles.max_bounces=4;sc.render.resolution_percentage=100
sc.render.resolution_x=704;sc.render.resolution_y=440
def mat(name,col,metal,rough,velvet=False):
 m=bpy.data.materials.new(name);m.use_nodes=True;nt=m.node_tree;b=nt.nodes.get('Principled BSDF')
 b.inputs['Base Color'].default_value=(*col,1);b.inputs['Metallic'].default_value=metal;b.inputs['Roughness'].default_value=rough
 if velvet:
  b.inputs['Sheen Weight'].default_value=.45
  n=nt.nodes.new('ShaderNodeTexNoise');n.inputs['Scale'].default_value=185;n.inputs['Detail'].default_value=2
  a=nt.nodes.new('ShaderNodeBump');a.inputs['Strength'].default_value=.17;a.inputs['Distance'].default_value=.009
  nt.links.new(n.outputs['Fac'],a.inputs['Height']);nt.links.new(a.outputs['Normal'],b.inputs['Normal'])
 return m
fabric=mat('claret moquette',(.25,.037,.042),0,.85,True);side=mat('seat piping',(.43,.102,.07),0,.7);arms=mat('black bakelite',(.052,.048,.042),.02,.3);steel=mat('hardware',(.133,.141,.149),.73,.35);carpet=mat('mottled carpet',(.068,.049,.042),0,.92,True)
def cub(name,dim,m,bevel):
 bpy.ops.mesh.primitive_cube_add();ob=bpy.context.object;ob.name=name;ob.dimensions=dim;bpy.ops.object.transform_apply(location=False,rotation=False,scale=True);ob.data.materials.append(m)
 mod=ob.modifiers.new('worn edges','BEVEL');mod.width=bevel;mod.segments=4;bpy.ops.object.modifier_apply(modifier=mod.name)
 for p in ob.data.polygons:p.use_smooth=True
 mod=ob.modifiers.new('flat padded faces','WEIGHTED_NORMAL');bpy.ops.object.modifier_apply(modifier=mod.name)
 return ob
protos={}
def obj(name,dim,m,b,point,rx=0):
 key=(name,dim)
 if key not in protos: protos[key]=cub(name,dim,m,b)
 else:
  orig=protos[key];ob=orig.copy();ob.data=orig.data;sc.collection.objects.link(ob);ob.location=point;ob.rotation_euler[0]=rx;return ob
 ob=protos[key];ob.location=point;ob.rotation_euler[0]=rx;return ob
for row in range(6):
 y=row*1.15;z=row*.25;xoff=0 if row%2==0 else .10
 obj('raked floor',(8.8,1.16,.20),carpet,.014,(0,y,z-.11))
 for col in range(9):
  x=(col-4)*.82+xoff
  obj('cast foot',(.50,.51,.044),steel,.012,(x,y+.03,z+.018))
  obj('pedestal',(.12,.13,.49),steel,.025,(x,y+.08,z+.25))
  obj('back shell',(.69,.11,.86),arms,.051,(x,y+.18,z+.76),-.105)
  obj('upholstered back',(.645,.13,.78),fabric,.06,(x,y+.097,z+.79),-.105)
  obj('head roll',(.60,.15,.134),fabric,.052,(x,y+.133,z+1.12),-.16)
  for s in [-1,1]:
   obj('arm support',(.046,.13,.32),steel,.017,(x+.365*s,y-.044,z+.55))
   obj('arm pad',(.088,.48,.096),arms,.041,(x+.365*s,y-.024,z+.727))
   obj('piped edge',(.012,.042,.656),side,.006,(x+s*.308,y+.016,z+.778),-.105)
  unfolded=(row==2 and col==4)
  obj('seat pan',(.61,.49,.102),fabric,.048,(x,y-(.174 if unfolded else .045),z+(.475 if unfolded else .68)),0 if unfolded else -1.23)
  if unfolded:
   obj('ticket stub',(.11,.068,.002),mat('paper ticket',(.71,.57,.34),0,.76),.0008,(x+.09,y-.224,z+.528),0)
def area(loc,pow,size,col,target):
 data=bpy.data.lights.new('auditorium practical','AREA');data.energy=pow;data.shape='DISK';data.size=size;data.color=col
 ob=bpy.data.objects.new('spill',data);sc.collection.objects.link(ob);ob.location=loc;ob.rotation_euler=(Vector(target)-ob.location).to_track_quat('-Z','Y').to_euler()
area((-4,-1.9,5.3),640,3.1,(1,.84,.65),(0,2,.6));area((4,5,3.8),380,2,(.43,.6,.89),(0,2,.7));area((.4,.8,4.2),230,1.5,(1,.85,.75),(.1,2.4,.95))
sc.world=bpy.data.worlds.new('auditorium');sc.world.use_nodes=True;sc.world.node_tree.nodes.get('Background').inputs[0].default_value=(.11,.12,.13,1);sc.world.node_tree.nodes.get('Background').inputs[1].default_value=.18
cam=bpy.data.cameras.new('evidence camera');camob=bpy.data.objects.new('booth',cam);sc.collection.objects.link(camob);sc.camera=camob
for name,pos,aim,lens in [('wide',(-3.7,-4.1,4.35),(.0,2.68,1.12),40),('still',(-1.25,-.12,2.46),(.02,2.23,1.05),46)]:
 camob.location=pos;camob.rotation_euler=(Vector(aim)-camob.location).to_track_quat('-Z','Y').to_euler();cam.lens=lens;sc.render.filepath=str(D/(name+'.png'));bpy.ops.render.render(write_still=True)
