import bpy,bmesh,os,json
from mathutils import Vector
BASE=os.path.abspath('work/Shifter');ART=BASE+'/Art';OUT=BASE+'/Resources/KingdomArt'
bpy.ops.wm.open_mainfile(filepath=ART+'/Shifter_Kingdom_Master.blend')
m=bpy.data.materials.new('Ink_Outline');m.diffuse_color=(.008,.012,.021,1);m.use_nodes=True;m.use_backface_culling=True
nt=m.node_tree;nt.nodes.clear();out=nt.nodes.new('ShaderNodeOutputMaterial');mix=nt.nodes.new('ShaderNodeMixShader');geo=nt.nodes.new('ShaderNodeNewGeometry');ink=nt.nodes.new('ShaderNodeEmission');ink.inputs[0].default_value=(.008,.012,.021,1);trans=nt.nodes.new('ShaderNodeBsdfTransparent');nt.links.new(geo.outputs['Backfacing'],mix.inputs[0]);nt.links.new(ink.outputs[0],mix.inputs[1]);nt.links.new(trans.outputs[0],mix.inputs[2]);nt.links.new(mix.outputs[0],out.inputs[0])
manifest=json.load(open(ART+'/asset_manifest.json'))
for n in manifest['assets']:
 col=bpy.data.collections[n];obs=list(col.objects);root=next(o for o in obs if o.parent is None)
 if root.type!='ARMATURE':continue
 body=next(o for o in obs if o.type=='MESH' and o.name.startswith('Body'))
 outline=body.copy();outline.data=body.data.copy();outline.name=n+'_InkOutline';col.objects.link(outline)
 outline.data.materials.clear();outline.data.materials.append(m)
 for v in outline.data.vertices:v.co+=v.normal*.015
 bm=bmesh.new();bm.from_mesh(outline.data);bmesh.ops.reverse_faces(bm,faces=bm.faces[:]);bm.to_mesh(outline.data);bm.free()
 for p in outline.data.polygons:p.material_index=0
 loc=root.location.copy();root.location=(0,0,0)
 for t in root.animation_data.nla_tracks:t.mute=False
 bpy.ops.object.select_all(action='DESELECT')
 for o in col.objects:o.select_set(True)
 bpy.context.view_layer.objects.active=root
 bpy.ops.export_scene.fbx(filepath=OUT+'/'+n+'.fbx',use_selection=True,object_types={'MESH','ARMATURE','EMPTY'},axis_forward='-Z',axis_up='Y',global_scale=1,apply_unit_scale=True,apply_scale_options='FBX_SCALE_ALL',use_mesh_modifiers=True,mesh_smooth_type='FACE',add_leaf_bones=False,bake_anim=True,bake_anim_use_all_actions=False,bake_anim_use_nla_strips=True,bake_anim_simplify_factor=0)
 for t in root.animation_data.nla_tracks:t.mute=True
 root.location=loc
 for pb in root.pose.bones:pb.rotation_euler=(0,0,0);pb.location=(0,0,0)
for n in manifest['assets']:
 for o in bpy.data.collections[n].objects:o.hide_render=True
scene=bpy.context.scene;scene.render.film_transparent=True;scene.render.resolution_x=480;scene.render.resolution_y=600;scene.cycles.samples=40
cam=scene.camera
for n in ['Stone','Halo','Iris','Flora','Trace']:
 obs=list(bpy.data.collections[n].objects);r=next(o for o in obs if o.parent is None)
 for o in obs:o.hide_render=False
 target=r.location+Vector((0,0,1.16));cam.location=target+Vector((3,-7,2.4));cam.rotation_euler=(target-cam.location).to_track_quat('-Z','Y').to_euler();cam.data.ortho_scale=3.15 if n=='Stone' else 2.8
 for i,o in enumerate([o for o in scene.objects if o.type=='LIGHT']):o.location=target+Vector(((-3 if i==0 else 3),-4 if i==0 else 2,6));o.rotation_euler=(target-o.location).to_track_quat('-Z','Y').to_euler();o.data.energy=950 if i==0 else 700
 scene.render.filepath=OUT+'/Portraits/'+n+'.png';bpy.ops.render.render(write_still=True)
 for o in obs:o.hide_render=True
for n in manifest['assets']:
 for o in bpy.data.collections[n].objects:o.hide_render=False
bpy.ops.wm.save_as_mainfile(filepath=ART+'/Shifter_Kingdom_Master.blend')
print('INK_COMPLETE')
