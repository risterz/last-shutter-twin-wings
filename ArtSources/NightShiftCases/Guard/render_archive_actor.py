from pathlib import Path
import bpy, math, json
from mathutils import Vector, Quaternion, Matrix
s=bpy.context.scene
root=Path.cwd()/'tw17/guard/proof'
for ob in s.objects:
 if ob.type=='MESH' and ob.parent is None and ob.name in bpy.data.collections['Lighting and studio | not exported'].objects: ob.hide_render=True
rig=next(o for o in s.objects if o.type=='ARMATURE')
rig.animation_data_clear() # Named Walk test is a single pose, not a motion clip.
rig.data.pose_position='POSE'
c=s.camera;c.location=(3.4,-1.8,1.90);c.rotation_euler=(Vector((0,0,.89))-c.location).to_track_quat('-Z','Y').to_euler();c.data.type='ORTHO';c.data.ortho_scale=1.99
s.render.engine='CYCLES';s.cycles.device='CPU';s.cycles.samples=16;s.cycles.use_denoising=False
s.render.film_transparent=True;s.render.resolution_percentage=100;s.render.resolution_x=256;s.render.resolution_y=359
s.render.image_settings.file_format='PNG';s.render.image_settings.color_mode='RGBA'
axis=Vector((1,0,0))
records=[]
def place(bone, point, orientation):
 rig.pose.bones[bone].matrix=Matrix.Translation(point) @ orientation.to_matrix().to_4x4()
def aim(bone,point,endpoint):
 r=rig.data.bones[bone]
 a=(r.tail_local-r.head_local).normalized();b=(endpoint-point).normalized()
 place(bone,point,a.rotation_difference(b) @ r.matrix_local.to_quaternion())
 bpy.context.view_layer.update()
def offset(bone,angle,axis):
 p=rig.pose.bones[bone]; axis=p.bone.matrix_local.to_quaternion().inverted() @ Vector(axis)
 p.rotation_mode='QUATERNION';p.rotation_quaternion=Quaternion(axis,math.radians(angle))
def leg(side,phase):
 th,sh,ft=('thigh.'+side,'shin.'+side,'foot.'+side)
 phase%=1
 if phase<.61:
  u=phase/.61
  sweep=-.31+.62*u
  up=0
  pitch=math.radians(15*(1-u)**5-23*u**5)
 else:
  u=(phase-.61)/.39
  smooth=u*u*(3-2*u)
  sweep=.31-.62*smooth
  up=.16*math.sin(math.pi*u)**1.2
  pitch=math.radians(-23*(1-u)+15*u)
 hip=rig.pose.bones[th].head.copy()
 ankle=rig.data.bones[ft].head_local+Vector((0,sweep,up+.05*abs(math.sin(pitch))+.008))
 L=rig.data.bones[th].length;M=rig.data.bones[sh].length
 d=ankle-hip; end=min(d.length,L+M-.005)
 assert d.length <= L+M+.013,(side, phase, d.length,L+M,tuple(hip),tuple(ankle))
 v=d.normalized();ankle=hip+v*end
 pole=Vector((0,-1,0));pole=(pole-v*v.dot(pole)).normalized()
 along=(L*L+end*end-M*M)/(2*end)
 knee=hip+v*along+pole*math.sqrt(max(0,L*L-along*along))
 aim(th,hip,knee);aim(sh,knee,ankle)
 place(ft,ankle,Quaternion(axis,pitch)@rig.data.bones[ft].matrix_local.to_quaternion())
 bpy.context.view_layer.update()

for i,ph in enumerate([.02,.205,.422,.607,.815]):
 s.frame_set(1)
 for p in rig.pose.bones:p.matrix_basis=Matrix.Identity(4)
 oscillation=math.sin(ph*2*math.pi)
 roll=math.cos(ph*2*math.pi)
 hips=rig.data.bones['hips']
 h=rig.pose.bones['hips'];h.rotation_mode='QUATERNION'
 q=Quaternion((0,0,1),math.radians(4.5*roll)) @ Quaternion((0,1,0),math.radians(1.4*oscillation))
 bas=hips.matrix_local.to_quaternion();h.rotation_quaternion=bas.inverted() @ q @ bas
 h.location=bas.inverted() @ Vector((.014*oscillation,0,-.084+.014*abs(oscillation)))
 bpy.context.view_layer.update()
 for side,idx in [('L',-1),('R',1)]:
  arm=math.cos(ph*2*math.pi)*idx
  offset('upperarm.'+side,5+19*arm,(1,0,0))
  offset('forearm.'+side,(-10 if side=='L' else -20)-9*arm,(1,0,0))
 offset('spine',-2.3*roll,(0,0,1))
 offset('head',3-3.5*roll,(0,0,1))
 bpy.context.view_layer.update()
 leg('L',ph);leg('R',ph+.5)
 b={v:[round(x,5) for x in rig.pose.bones[v].head] for v in ['thigh.L','shin.L','foot.L','thigh.R','shin.R','foot.R','hand.L','hand.R']}
 records.append({'frame':i,'phase':ph,'joints_m':b})
 s.render.filepath=str(root/f'operative-{i}.png')
 bpy.ops.render.render(write_still=True)
(root/'pose-evidence.json').write_text(json.dumps(records,indent=2)+'\n')
