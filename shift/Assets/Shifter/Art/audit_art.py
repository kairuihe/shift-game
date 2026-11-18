import bpy,os,json
from mathutils import Vector
from io_scene_fbx import parse_fbx
OUT=os.path.abspath('work/Shifter/Resources/KingdomArt');report={}
for n in ['Stone','Halo','Iris','Flora','Trace','Veylan','FloorTile','VineBridge','VineLadder']:
 bpy.ops.object.select_all(action='SELECT');bpy.ops.object.delete(use_global=False)
 bpy.ops.import_scene.fbx(filepath=OUT+'/'+n+'.fbx')
 bpy.context.scene.frame_set(0)
 pts=[o.matrix_world@Vector(v) for o in bpy.context.scene.objects if o.type=='MESH' for v in o.bound_box]
 lo=[min(v[i] for v in pts) for i in range(3)];hi=[max(v[i] for v in pts) for i in range(3)]
 rigs=[o for o in bpy.context.scene.objects if o.type=='ARMATURE'];acts=[a.name for a in bpy.data.actions]
 tree,version=parse_fbx.parse(OUT+'/'+n+'.fbx');models=[];takes=[]
 for e in tree.elems:
  if e.id==b'Objects':
   for t in e.elems:
    if t.id==b'AnimationStack':takes.append(t.props[1].decode())
    if t.id==b'Model':
     props={}
     for ps in t.elems:
      if ps.id==b'Properties70':
       for pr in ps.elems:
        if pr.props[0] in [b'Lcl Rotation',b'Lcl Scaling',b'PreRotation']:props[pr.props[0].decode()]=list(pr.props[4:])
     if t.props[1].startswith((n+'\0').encode()):models.append(props)
 report[n]={'blender_import_bounds_min':lo,'blender_import_bounds_max':hi,'fbx_takes':takes,'root_properties':models,'bones':[b.name for b in rigs[0].data.bones] if rigs else [],'mesh_count':sum(o.type=='MESH' for o in bpy.context.scene.objects)}
 for a in list(bpy.data.actions):bpy.data.actions.remove(a)
with open('work/Shifter/Art/fbx_import_audit.json','w') as f:json.dump(report,f,indent=2)
print(json.dumps(report,indent=2))
