"""Bake room-specific 6x64 cubemap offline. Does not create a Unity camera or require GPU."""
import bpy, math,struct,zlib
from pathlib import Path
from mathutils import Vector
P=Path(__file__).resolve().parent;R=P.parent;S=bpy.context.scene;cam=S.camera;S.render.engine='CYCLES';S.cycles.samples=8;S.cycles.use_denoising=False;S.render.resolution_x=S.render.resolution_y=64;S.render.resolution_percentage=100;cam.data.sensor_fit='HORIZONTAL';cam.data.angle=math.pi/2;cam.location=(0,0,1.48);S.render.image_settings.file_format='PNG';S.render.image_settings.color_mode='RGB';S.render.threads=2
# Emergency-light only capture. Dynamic sensor lamps do not leave a permanent glow afterwards.
for ob in S.objects:
 if ob.type=='LIGHT' and ob.name.startswith('IP65 practical'):ob.hide_render=True
for i in range(4):bpy.data.collections['Glow'+str(i)].hide_render=True
for i,(d,up) in enumerate([((1,0,0),(0,0,1)),((-1,0,0),(0,0,1)),((0,0,1),(0,-1,0)),((0,0,-1),(0,1,0)),((0,1,0),(0,0,1)),((0,-1,0),(0,0,1))]):
 from mathutils import Matrix
 fw=Vector(d);u=Vector(up);rt=fw.cross(u);cam.rotation_euler=Matrix([rt,u,-fw]).transposed().to_euler();S.render.filepath=str(R/'proof'/('probe-%d.png'%i));bpy.ops.render.render(write_still=True)

