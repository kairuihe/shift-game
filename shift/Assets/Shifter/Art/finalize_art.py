import bpy,os,json,math
from mathutils import Vector
BASE=os.path.abspath('work/Shifter');ART=BASE+'/Art';OUT=BASE+'/Resources/KingdomArt'
bpy.ops.wm.open_mainfile(filepath=ART+'/Shifter_Kingdom_Master.blend')
manifest=json.load(open(ART+'/asset_manifest.json'))
for n in manifest['assets']:
 obs=list(bpy.data.collections[n].objects);root=next(o for o in obs if o.parent is None);loc=root.location.copy();root.location=(0,0,0)
 bpy.ops.object.select_all(action='DESELECT')
 for o in obs:o.select_set(True)
 bpy.context.view_layer.objects.active=root
 if root.type=='ARMATURE':
  for t in root.animation_data.nla_tracks:t.mute=False
  bpy.ops.export_scene.fbx(filepath=OUT+'/'+n+'.fbx',use_selection=True,object_types={'MESH','ARMATURE','EMPTY'},axis_forward='-Z',axis_up='Y',global_scale=1,apply_unit_scale=True,apply_scale_options='FBX_SCALE_ALL',use_mesh_modifiers=True,mesh_smooth_type='FACE',add_leaf_bones=False,bake_anim=True,bake_anim_use_all_actions=False,bake_anim_use_nla_strips=True,bake_anim_simplify_factor=0,path_mode='AUTO')
  for t in root.animation_data.nla_tracks:t.mute=True
 root.location=loc
for n in manifest['assets']:
 for o in bpy.data.collections[n].objects:o.hide_render=True
os.makedirs(OUT+'/Portraits',exist_ok=True)
scene=bpy.context.scene;scene.render.film_transparent=True;scene.render.resolution_x=480;scene.render.resolution_y=600;scene.cycles.samples=32
cam=scene.camera
for n in ['Stone','Halo','Iris','Flora','Trace']:
 obs=list(bpy.data.collections[n].objects);r=next(o for o in obs if o.parent is None)
 for o in obs:o.hide_render=False
 target=r.location+Vector((0,0,1.16));cam.location=target+Vector((3,-7,2.4));cam.rotation_euler=(target-cam.location).to_track_quat('-Z','Y').to_euler();cam.data.ortho_scale=3.15 if n=='Stone' else 2.8
 for i,o in enumerate([o for o in scene.objects if o.type=='LIGHT']):o.location=target+Vector(((-3 if i==0 else 3),-4 if i==0 else 2,6));o.rotation_euler=(target-o.location).to_track_quat('-Z','Y').to_euler()
 scene.render.filepath=OUT+'/Portraits/'+n+'.png';bpy.ops.render.render(write_still=True)
 for o in obs:o.hide_render=True
# Source opens with all assets visible (no destructive deletion or baked-only source).
for n in manifest['assets']:
 for o in bpy.data.collections[n].objects:o.hide_render=False
bpy.ops.wm.save_as_mainfile(filepath=ART+'/Shifter_Kingdom_Master.blend')
print('FINALIZED')
