"""Optional Blender 4.x companion to the Unity runtime WashStationFinish.
Run this file via blender -b <scene.blend> --python blender_nodes.py -- \
  <WashStationFinish.cs> <Assets/Resources/WashFinishes> <new-preview.blend>

Only lower-case canonical wash material names or WS_ prefixed material names
are matched. Relative resource paths are accepted. Each texture is packed
into the output so the result remains editable without its Unity folder.
This does not touch topology, transforms, cameras, lights, or originals.
"""
from pathlib import Path
import re
import sys
import bpy

ROW=re.compile(r'case "(?P<role>[a-z]+)":\s*return Surface\(slot,0x(?P<rgb>[a-f\d]+),'
    r'(?P<metal>[\d.]+)f,(?P<smooth>[\d.]+)f(?:,'
    r'(?:"(?P<map>[A-Za-z]+)"|null),(?P<bump>[\d.]+)f,(?P<scale>[\d.]+)f(?P<opal>,true)?)?\);')

def srgb(c):
    return c / 12.92 if c <= .04045 else ((c+.055)/1.055)**2.4

def configure(material, row, resources):
    color = tuple(srgb(int(row['rgb'][i:i+2],16)/255) for i in (0,2,4))+(1.,)
    smooth = float(row["smooth"])
    material.diffuse_color=color
    material.use_nodes=True
    tree=material.node_tree
    tree.nodes.clear()
    new,link=tree.nodes.new,tree.links.new
    output=new("ShaderNodeOutputMaterial"); output.location=(650,275)
    p=new("ShaderNodeBsdfPrincipled"); p.location=(290,270)
    tree.nodes.active=p
    p.inputs["Base Color"].default_value=color
    p.inputs["Metallic"].default_value=float(row["metal"])
    p.inputs["Roughness"].default_value=1-smooth
    link(p.outputs["BSDF"],output.inputs["Surface"])
    if row["opal"]:
        p.inputs["Emission Color"].default_value=(.24,.219,.183,1)
        p.inputs["Emission Strength"].default_value=1.
    if not row["map"]:
        return
    texcoord=new("ShaderNodeTexCoord"); texcoord.location=(-940,260)
    trans=new("ShaderNodeVectorMath"); trans.operation="SCALE"; trans.location=(-710,260)
    trans.inputs[3].default_value=float(row["scale"])
    link(texcoord.outputs["UV"],trans.inputs[0])
    coordinates=trans.outputs[0]
    if row["role"]=="glaze":
        # Same metric transform as Unity WashStationFinish.cs. The disjoint
        # bowls share one periodic contact map and use unchanged UV0.
        trans.operation="MULTIPLY"
        trans.inputs[1].default_value=(1/1.384,1/1.452,1)
        add=new("ShaderNodeVectorMath"); add.operation='ADD'; add.location=(-700,52)
        add.inputs[1].default_value=(0,.5+.382/1.452,0)
        link(coordinates,add.inputs[0]); coordinates=add.outputs[0]
    def tex(part,h):
        texture=new("ShaderNodeTexImage")
        texture.label=row["map"]+" / "+part
        texture.location=(-485,h)
        filename=str((resources/(row["map"]+part+".png")).resolve(strict=True))
        im=bpy.data.images.load(filename,check_existing=True)
        im.colorspace_settings.name='sRGB' if part=="Base" else 'Non-Color'
        if part=="Finish": im.alpha_mode='CHANNEL_PACKED'
        if not im.packed_file: im.pack()
        texture.image=im
        link(coordinates,texture.inputs["Vector"])
        return texture
    base,normal,finish=tex("Base",520),tex("Normal",195),tex("Finish",-135)
    blend=new("ShaderNodeMixRGB"); blend.blend_type='MULTIPLY'; blend.location=(-140,500)
    blend.inputs[0].default_value=1.
    blend.inputs[2].default_value=color
    link(base.outputs["Color"],blend.inputs[1])
    link(blend.outputs[0],p.inputs["Base Color"])
    bump=new("ShaderNodeNormalMap"); bump.location=(-132,212)
    bump.inputs["Strength"].default_value=float(row["bump"])
    link(normal.outputs["Color"],bump.inputs["Color"])
    link(bump.outputs["Normal"],p.inputs["Normal"])
    sep=new("ShaderNodeSeparateColor"); sep.location=(-150,-135)
    link(finish.outputs["Color"],sep.inputs[0])
    link(sep.outputs[0],p.inputs["Metallic"])
    rough=new("ShaderNodeMath"); rough.operation='MULTIPLY_ADD'; rough.location=(37,-245)
    rough.inputs[1].default_value=-smooth
    rough.inputs[2].default_value=1.
    link(finish.outputs['Alpha'],rough.inputs[0])
    link(rough.outputs[0],p.inputs["Roughness"])

def apply(recipes, resources, items=None):
    recipes,resources=Path(recipes),Path(resources)
    roles={r["role"]:r for r in ROW.finditer(recipes.read_text())}
    if len(roles)!=17:
        raise ValueError("Incomplete wash station material source")
    changed=[]
    for material in (bpy.data.materials if items is None else items):
        role=material.name.lower().removeprefix("ws_").split(".",1)[0]
        if role not in roles: continue
        configure(material,roles[role],resources)
        changed.append(material.name)
    return changed

def main():
    recipes,resources,output=sys.argv[sys.argv.index("--")+1:]
    out=Path(output).resolve()
    if out.exists() or out==Path(bpy.data.filepath).resolve():
        raise ValueError("Choose a new preview .blend output")
    changed=apply(recipes,resources)
    if not changed: raise ValueError("No original wash materials matched")
    print("Matched wash finishes:",", ".join(changed))
    bpy.ops.wm.save_as_mainfile(filepath=str(out))

if __name__=="__main__":
    main()
