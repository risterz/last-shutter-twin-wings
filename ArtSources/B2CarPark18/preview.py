from pathlib import Path
import bpy,sys
from mathutils import Vector
P=Path(__file__).resolve().parent
S=bpy.context.scene;cam=S.camera;S.cycles.samples=58;S.cycles.adaptive_threshold=.13;S.cycles.use_adaptive_sampling=True
S.cycles.use_denoising=False;S.render.threads=3;S.render.resolution_x=1000;S.render.resolution_y=580;S.render.image_settings.file_format='PNG';S.render.image_settings.color_mode='RGB'
def pos(p):return Vector((p[0]+22,p[1]-25.5,p[2]))
for n,p,t,l in [('final-entrance',(-17.4,15.17,1.56),(-23.1,26.2,1.30),22),('final-gate',(-27.80,29.18,1.48),(-25.38,32.97,1.14),26)]:
 cam.location=pos(p);cam.rotation_euler=(pos(t)-cam.location).to_track_quat('-Z','Y').to_euler();cam.data.lens=l
 S.render.filepath=str(P.parent/'proof'/(n+'.png'));bpy.ops.render.render(write_still=True)

