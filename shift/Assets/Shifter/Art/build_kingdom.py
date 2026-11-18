import bpy, math, os, json, random
from mathutils import Vector, Matrix
random.seed(74)
BASE=os.path.abspath('work/Shifter');OUT=BASE+'/Resources/KingdomArt';ART=BASE+'/Art'
os.makedirs(OUT,exist_ok=True);os.makedirs(ART,exist_ok=True)
bpy.ops.object.select_all(action='SELECT');bpy.ops.object.delete(use_global=False)
for x in list(bpy.data.actions):bpy.data.actions.remove(x)
def mat(n,c,metal=0,emit=0):
 m=bpy.data.materials.new(n);m.diffuse_color=(*c,1);m.use_nodes=True;p=m.node_tree.nodes.get('Principled BSDF');p.inputs['Base Color'].default_value=(*c,1);p.inputs['Roughness'].default_value=.72;p.inputs['Metallic'].default_value=metal
 if emit:p.inputs['Emission Color'].default_value=(*c,1);p.inputs['Emission Strength'].default_value=emit
 return m
INK=mat('Ink_Obsidian',(.018,.023,.041));STEEL=mat('Steel_Shadow',(.10,.14,.19),.5);IRON=mat('Iron_Edge',(.30,.37,.40),.5);ROCK=mat('Rock_Cut',(.36,.34,.29));ROCKLIGHT=mat('Rock_Light',(.52,.49,.38));GOLD=mat('Antique_Gold',(.65,.38,.10),.55);LIGHT=mat('Light_Ivory',(.95,.85,.57),.2);WHITE=mat('Ivory_Cloth',(.80,.82,.77));SKIN=mat('Skin_Warm',(.57,.33,.21));RED=mat('Crimson_Cloth',(.33,.025,.045));EMBER=mat('Ember_Rune',(1,.29,.025),.2,.5);ICE=mat('Glacier_Blue',(.10,.48,.66),.2);ICELIGHT=mat('Frost_Edge',(.53,.86,.95),.25,.12);GREEN=mat('Moss_Green',(.13,.29,.12));LEAF=mat('Leaf_Light',(.35,.50,.14));WOOD=mat('Dark_Wood',(.20,.105,.045));BAMBOO=mat('Woven_Bamboo',(.56,.39,.16));PURPLE=mat('Shadow_Purple',(.20,.08,.31));VIOLET=mat('Shadow_Edge',(.51,.27,.70),.2,.12);PAPER=mat('Old_Paper',(.69,.61,.42));BLACKRED=mat('Core_Corruption',(.48,.025,.13),.2,.3)
assets={}; current=[]; weights={}; active_name=''; rig=None

def finish(o,n,m,b=None):
 o.name=n;o.data.materials.append(m);current.append(o)
 if b:weights[o.name]=b
 return o

def box(n,p,s,m,b=None,bevel=.025):
 bpy.ops.mesh.primitive_cube_add(size=1,location=p);o=bpy.context.object;o.scale=s;bpy.ops.object.transform_apply(location=False,rotation=False,scale=True)
 if bevel:
  mod=o.modifiers.new('Chiseled edge','BEVEL');mod.width=bevel;mod.segments=1;bpy.context.view_layer.objects.active=o;bpy.ops.object.modifier_apply(modifier=mod.name)
 return finish(o,n,m,b)
def ico(n,p,s,m,b=None):
 bpy.ops.mesh.primitive_ico_sphere_add(subdivisions=1,radius=1,location=p);o=bpy.context.object;o.scale=s;bpy.ops.object.transform_apply(location=False,rotation=False,scale=True);return finish(o,n,m,b)
def cyl(n,p,r,h,m,b=None,nv=8,r2=None):
 bpy.ops.mesh.primitive_cone_add(vertices=nv,radius1=r,radius2=r if r2 is None else r2,depth=h,location=p);return finish(bpy.context.object,n,m,b)
def rod(n,a,z,r,m,b=None,r2=None):
 d=Vector(z)-Vector(a);o=cyl(n,(Vector(a)+Vector(z))*.5,r,d.length,m,b,r2=r2);o.rotation_mode='QUATERNION';o.rotation_quaternion=Vector((0,0,1)).rotation_difference(d);return o
def ring(n,p,r,t,m,b=None,rot=(math.pi/2,0,0)):
 bpy.ops.mesh.primitive_torus_add(major_segments=20,minor_segments=4,major_radius=r,minor_radius=t,location=p,rotation=rot);return finish(bpy.context.object,n,m,b)
def mesh(n,v,f,m,b=None):
 me=bpy.data.meshes.new(n);me.from_pydata(v,[],f);me.update();o=bpy.data.objects.new(n,me);bpy.context.collection.objects.link(o);return finish(o,n,m,b)
def loft(n,rings,m,b=None):
 # Rings z, half-width, half-depth, forward offset: angular octagonal tailored volumes.
 v=[]
 for z,w,d,y in rings:
  for x0,y0 in [(-.65,-1),(.65,-1),(1,-.5),(1,.5),(.65,1),(-.65,1),(-1,.5),(-1,-.5)]:v.append((x0*w,y+y0*d,z))
 f=[tuple(range(7,-1,-1))]
 for i in range(len(rings)-1):
  for j in range(8):f.append((i*8+j,i*8+(j+1)%8,(i+1)*8+(j+1)%8,(i+1)*8+j))
 f.append(tuple(range((len(rings)-1)*8,len(rings)*8)));return mesh(n,v,f,m,b)
def wedge(n,p,s,m,b=None):
 x,y,z=p;a,d,h=s
 return mesh(n,[(x-a,y,z),(x+a,y,z),(x+a*.7,y+d,z+h*.4),(x,y,z+h),(x-a*.7,y+d,z+h*.4)],[(0,1,3),(1,2,3),(2,4,3),(4,0,3),(0,4,2,1)],m,b)
def start(n):
 global current,weights,active_name,rig
 current=[];weights={};active_name=n;rig=None

def skeleton(h,w):
 global rig
 a=bpy.data.armatures.new(active_name+'_Rig');rig=bpy.data.objects.new(active_name,a);bpy.context.collection.objects.link(rig);bpy.context.view_layer.objects.active=rig;rig.select_set(True);bpy.ops.object.mode_set(mode='EDIT')
 def bone(n,hd,tl,parent=None):
  b=a.edit_bones.new(n);b.head=hd;b.tail=tl
  if parent:b.parent=a.edit_bones[parent]
 bone('Root',(0,0,0),(0,0,h*.12));bone('Spine',(0,0,h*.48),(0,0,h*.78),'Root');bone('Head',(0,0,h*.78),(0,0,h*.99),'Spine')
 for k,s in [('R',1),('L',-1)]:
  bone('Arm'+k,(s*w,.0,h*.76),(s*w*1.12,-.01,h*.56),'Spine');bone('Forearm'+k,(s*w*1.12,-.01,h*.56),(s*w*1.15,-.07,h*.37),'Arm'+k)
  bone('Leg'+k,(s*w*.45,0,h*.47),(s*w*.48,-.025,h*.25),'Root');bone('Shin'+k,(s*w*.48,-.025,h*.25),(s*w*.52,-.04,h*.06),'Leg'+k)
 bone('WeaponSocket',(w*1.15,-.07,h*.37),(w*1.15,-.07,h*.45),'ForearmR');bone('BackSocket',(0,.20,h*.65),(0,.20,h*.75),'Spine');bone('FXSocket',(0,-.23,h*.69),(0,-.23,h*.76),'Spine')
 bpy.ops.object.mode_set(mode='OBJECT');rig.select_set(False)
 return rig

def weapon(kind,pos=(0,0,0),b=None):
 x,y,z=pos;old=len(current)
 if kind=='StoneHammer':
  rod('HammerGrip',(x,y,z-.38),(x,y,z+1.12),.066,WOOD,b)
  for t in [.0,.14,.28,.42,.56]:ring('GripBinding',(x,y,z-.25+t),.069,.012,IRON,b,(0,0,0))
  box('RockHammerHead',(x,y,z+.93),(1.05,.48,.48),ROCK,b,.10)
  for s in [-1,1]:box('HammerMetalBand',(x+s*.30,y,z+.93),(.11,.53,.52),STEEL,b,.025)
  rod('HammerCrack',(x-.48,y-.251,z+.94),(x+.40,y-.251,z+.91),.018,EMBER,b)
  box('HammerFace',(x-.55,y,z+.93),(.07,.39,.39),IRON,b,.02)
 elif kind=='HaloStaff':
  rod('StaffShaft',(x,y,z-.60),(x,y,z+1.08),.037,STEEL,b);rod('StaffGoldSpine',(x,y-.03,z-.45),(x,y-.03,z+1.0),.013,GOLD,b)
  ring('StaffOrbit',(x,y,z+1.19),.27,.035,GOLD,b);wedge('StaffCrystal',(x,y,z+1.01),(.12,.12,.42),LIGHT,b)
  for s in [-1,1]:rod('StaffProng',(x,y,z+.89),(x+s*.28,y,z+1.20),.025,GOLD,b)
 elif kind=='IrisSword':
  rod('SwordGrip',(x,y,z-.18),(x,y,z+.13),.04,STEEL,b)
  box('SwordGuard',(x,y,z+.17),(.42,.09,.06),ICELIGHT,b)
  mesh('GlacialBlade',[(x-.10,y,z+.20),(x+.10,y,z+.20),(x+.075,y,z+.90),(x,y,z+1.14),(x-.075,y,z+.90),(x,y-.045,z+.55),(x,y+.045,z+.55)],[(0,1,5),(1,2,5),(2,3,5),(3,4,5),(4,0,5),(1,0,6),(2,1,6),(3,2,6),(4,3,6),(0,4,6)],ICELIGHT,b)
  wedge('FrostGuard',(x,y-.035,z+.15),(.12,.04,.16),ICE,b)
 elif kind=='FloraLauncher':
  cyl('WovenBasket',(x,y,z+.15),.30,.68,WOOD,b,nv=10,r2=.37)
  for a in range(12):
   t=a*math.tau/12;rod('BambooStave',(x+math.cos(t)*.31,y+math.sin(t)*.31,z-.15),(x+math.cos(t)*.38,y+math.sin(t)*.38,z+.48),.025,BAMBOO,b)
  for zz in [-.13,.0,.13,.26,.42]:ring('BasketWeave',(x,y,z+zz),.32+(zz+.13)*.1,.016,BAMBOO,b,(0,0,0))
  for s in [-1,1]:
   rod('VineThrowArm',(x+s*.25,y,z+.38),(x+s*.36,y-.15,z+.85),.045,GREEN,b);rod('VineThrowTip',(x+s*.36,y-.15,z+.85),(x+s*.20,y-.43,z+.94),.034,LEAF,b)
  ico('SeedPayload',(x,y-.05,z+.58),(.15,.13,.14),BAMBOO,b)
 elif kind=='TraceGlaive':
  ring('GlaiveGrip',(x,y,z),.17,.034,IRON,b)
  for i in range(3):
   a=i*math.tau/3;u=Vector((math.cos(a),0,math.sin(a)));v=Vector((-math.sin(a),0,math.cos(a)));p=Vector((x,y,z))
   verts=[p+u*.13,p+u*.59+v*.12,p+u*.34+v*.30,p+u*.16+v*.15]
   mesh('GlaiveBlade',[tuple(q) for q in verts],[(0,1,2,3)],IRON,b)
   rod('GlaiveEdge',verts[1],verts[2],.013,VIOLET,b)
 for o in current[old:]:o['weapon_part']=True


def hero(n,h,w,primary,trim):
 start(n);skeleton(h,w)
 # Graphic anatomy: broad chest taper, angular pelvis, layered joints and long shins.
 loft('Torso',[(h*.48,w*.65,.17,0),(h*.62,w*.90,.22,0),(h*.77,w,.19,0)],primary,'Spine')
 loft('ChestPlate',[(h*.58,w*.69,.055,-.23),(h*.72,w*.96,.065,-.22),(h*.78,w*.68,.04,-.18)],trim,'Spine')
 box('Belt',(0,0,h*.49),(w*1.45,.39,.11),INK,'Root');box('Buckle',(0,-.215,h*.49),(.14,.035,.10),trim,'Root')
 for k,s in [('R',1),('L',-1)]:
  rod('UpperArm'+k,(s*w,0,h*.74),(s*w*1.12,-.01,h*.56),w*.24,primary,'Arm'+k,r2=w*.19)
  ico('Elbow'+k,(s*w*1.12,0,h*.56),(w*.20,.13,.12),INK,'Forearm'+k)
  rod('Gauntlet'+k,(s*w*1.12,0,h*.55),(s*w*1.15,-.07,h*.39),w*.25,trim,'Forearm'+k,r2=w*.18)
  box('Fist'+k,(s*w*1.15,-.07,h*.37),(w*.30,.17,.18),STEEL if n=='Stone' else SKIN,'Forearm'+k,.025)
  rod('Thigh'+k,(s*w*.45,0,h*.47),(s*w*.48,-.025,h*.25),w*.28,primary,'Leg'+k,r2=w*.23)
  ico('Knee'+k,(s*w*.48,-.08,h*.25),(w*.25,.12,.14),trim,'Shin'+k)
  rod('ShinArmor'+k,(s*w*.48,0,h*.23),(s*w*.52,-.04,h*.07),w*.22,primary,'Shin'+k,r2=w*.18)
  box('Boot'+k,(s*w*.52,-.10,.09),(.22 if n!='Stone' else .36,.38,.18),INK,'Shin'+k,.03)
  # Ink seams on hard plates.
  rod('ArmorInk'+k,(s*w*.93,-.21,h*.68),(s*w*.63,-.23,h*.58),.016,INK,'Spine')
 loft('HeadShape',[(h*.80,w*.30,.14,0),(h*.88,w*.39,.17,-.015),(h*.98,w*.27,.14,0)],primary if n in ['Stone','Trace'] else SKIN,'Head')
 box('Brow',(0,-.17,h*.90),(w*.68,.065,.07),INK,'Head',.005)
 for s in [-1,1]:box('Eye',(s*w*.15,-.208,h*.90),(.075,.018,.025),EMBER if n=='Stone' else trim,'Head',.002)
 if n=='Stone':
  for s in [-1,1]:
   ico('BoulderPauldron',(s*w*.97,0,h*.77),(.43,.35,.33),ROCK,'Arm'+('R' if s==1 else 'L'))
   box('ShoulderBand',(s*w*1.11,-.02,h*.79),(.13,.59,.38),STEEL,'Arm'+('R' if s==1 else 'L'),.025)
   rod('Piston',(s*w*.90,.16,h*.74),(s*w*1.23,.11,h*.43),.05,IRON,'Arm'+('R' if s==1 else 'L'))
   rod('PistonGlow',(s*w*.90,.17,h*.68),(s*w*1.19,.12,h*.45),.025,EMBER,'Forearm'+('R' if s==1 else 'L'))
  for a in [-.17,0,.17]:box('ChestVent',(a,-.30,h*.67),(.065,.02,.19),EMBER,'Spine',.008)
  weapon('StoneHammer',(w*1.15,-.09,h*.37),'WeaponSocket')
 elif n=='Halo':
  loft('SplitTabard',[(h*.19,w*.70,.19,.03),(h*.47,w*.53,.18,.02)],WHITE,'Root')
  for s in [-1,1]:rod('TabardGoldSeam',(s*w*.62,-.18,h*.20),(s*w*.46,-.18,h*.47),.025,GOLD,'Root')
  ring('HaloCrown',(0,0,h*1.04),w*.55,.035,GOLD,'Head',(0,0,0))
  wedge('ForeheadCrystal',(0,-.20,h*.93),(.06,.04,.14),LIGHT,'Head')
  for s in [-1,1]:wedge('ShoulderWing',(s*w*.88,-.04,h*.76),(.19,.20,.30),WHITE,'Arm'+('R' if s==1 else 'L'))
  weapon('HaloStaff',(w*1.15,-.09,h*.37),'WeaponSocket')
 elif n=='Iris':
  for s in [-1,1]:
   wedge('IcePauldron',(s*w*.95,0,h*.74),(.22,.16,.28),ICELIGHT,'Arm'+('R' if s==1 else 'L'))
   wedge('IceCrown',(s*.12,0,h*.93),(.09,.12,.28),ICELIGHT,'Head')
  mesh('SplitCape',[(-w*.72,.19,h*.76),(w*.72,.19,h*.76),(w*.9,.32,h*.31),(0,.39,h*.39),(-w*.8,.35,h*.28)],[(0,1,3),(1,2,3),(0,3,4)],ICE,'Spine')
  weapon('IrisSword',(w*1.15,-.09,h*.37),'WeaponSocket')
 elif n=='Flora':
  for s in [-1,1]:
   rod('Harness',(s*.20,-.22,h*.74),(s*.17,-.23,h*.48),.037,WOOD,'Spine')
   wedge('LeafShoulder',(s*w*.9,0,h*.76),(.21,.20,.20),LEAF,'Arm'+('R' if s==1 else 'L'))
  loft('RangerHood',[(h*.88,w*.45,.20,.04),(h*1.01,w*.28,.15,.04)],GREEN,'Head')
  weapon('FloraLauncher',(0,.40,h*.59),'BackSocket')
 elif n=='Trace':
  box('FaceMask',(0,-.185,h*.85),(w*.60,.10,.12),INK,'Head',.018)
  for s in [-1,1]:rod('ChestCross',(s*w*.72,-.235,h*.75),(-s*w*.53,-.23,h*.51),.031,STEEL,'Spine')
  mesh('LongScarf',[(0,.13,h*.83),(.14,.18,h*.82),(.54,.40,h*.58),(.82,.46,h*.57),(.61,.41,h*.48),(.30,.31,h*.64)],[(0,1,2),(0,2,5),(5,2,4),(2,3,4)],PURPLE,'Spine')
  weapon('TraceGlaive',(w*1.15,-.09,h*.37),'WeaponSocket')
 finish_rig(n)

CLIPS=['idle','run','jump','fall','land','attack','charge_start','charge_loop','charge_release','recover','skill','hit','control','death','climb']
def animate(n):
 # Actions authored on edit-friendly skeleton, separate NLA tracks become FBX takes.
 for index,name in enumerate(CLIPS):
  act=bpy.data.actions.new(n+'_'+name);rig.animation_data_create();rig.animation_data.action=act
  frames=[1,9,17,25]
  for f in frames:
   t=(f-1)/24
   for pb in rig.pose.bones:pb.rotation_mode='XYZ';pb.rotation_euler=(0,0,0);pb.location=(0,0,0)
   def rot(b,x=0,y=0,z=0):rig.pose.bones[b].rotation_euler=tuple(math.radians(a) for a in (x,y,z))
   if name=='idle':rot('Spine',math.sin(t*math.tau)*2);rot('Head',0,0,math.sin(t*math.tau)*3)
   if name in ['run','climb']:
    a=math.sin(t*math.tau)*35;rot('LegR',a);rot('LegL',-a);rot('ArmR',-a if name=='run' else -80-a);rot('ArmL',a if name=='run' else -80+a);rot('ShinR',max(0,-a));rot('ShinL',max(0,a));rot('Spine',12 if name=='run' else -5)
   if name in ['jump','fall','land']:
    bend={'jump':35,'fall':15,'land':50}[name]*(math.sin(t*math.pi) if name=='land' else 1);rot('LegR',-bend);rot('LegL',-bend*.6);rot('ShinR',bend*1.7);rot('ShinL',bend);rot('ArmR',-30,0,15);rot('ArmL',-30,0,-15)
   if name=='attack':
    a=math.sin(t*math.pi);rot('Spine',5,0,-40+80*t);rot('ArmR',-45-65*a,0,-60+130*t);rot('ForearmR',-25);rot('ArmL',-45 if n=='Stone' else -10,0,-20)
   if name.startswith('charge') or name=='recover':
    strength=t if name=='charge_start' else (1 if name=='charge_loop' else 1-t)
    if n=='Stone':rot('ArmR',-155*strength,0,15);rot('ArmL',-145*strength,0,-10);rot('ForearmR',-30*strength);rot('Spine',-12*strength if name!='charge_release' else 40*math.sin(t*math.pi));rot('LegR',-20*strength);rot('ShinR',30*strength)
    elif n=='Halo':rot('ArmR',-70*strength,0,30);rot('ArmL',-65*strength,0,-45);rot('ForearmR',-40*strength);rot('Spine',-8*strength)
    elif n=='Iris':rot('ArmR',-35*strength,0,-80*strength);rot('ForearmR',-80*strength);rot('Spine',0,0,-40*strength)
    elif n=='Flora':rot('ArmR',-120*strength,0,20);rot('ArmL',-120*strength,0,-20);rot('Spine',20*strength);rot('BackSocket',-20*strength)
    else:rot('ArmR',-55*strength,0,-100*strength);rot('Spine',15*strength,0,-35*strength);rot('LegR',-30*strength)
   if name=='skill':
    a=math.sin(t*math.pi);rot('ArmR',-100*a);rot('ArmL',-90*a if n=='Stone' else -30*a);rot('Spine',30*a if n=='Stone' else -10*a)
   if name in ['hit','control']:rot('Spine',-18*math.sin(t*math.pi));rot('Head',-12);rot('ArmR',0,0,20);rot('ArmL',0,0,-20)
   if name=='death':rot('Root',min(90,t*110));rot('ArmR',-30);rot('ArmL',20);rot('LegR',-15)
   for pb in rig.pose.bones:pb.keyframe_insert(data_path='rotation_euler',frame=f);pb.keyframe_insert(data_path='location',frame=f)
  rig.animation_data.action=None;track=rig.animation_data.nla_tracks.new();track.name=name;strip=track.strips.new(name,1,act);track.mute=True
 for p in rig.pose.bones:p.rotation_euler=(0,0,0);p.location=(0,0,0)
 bpy.context.scene.frame_set(1)

def finish_rig(n):
 # Join rigidly weighted armor pieces to body and weapon meshes, retain material panels.
 body=[];wp=[]
 for o in current:
  bone=weights.get(o.name,'Spine');vg=o.vertex_groups.new(name=bone);vg.add(list(range(len(o.data.vertices))),1,'REPLACE')
  if o.get('weapon_part'):wp.append(o)
  else:body.append(o)
 joined=[]
 for seq,name in [(body,'Body'),(wp,'Weapon')]:
  if not seq:continue
  bpy.ops.object.select_all(action='DESELECT')
  for o in seq:o.select_set(True)
  bpy.context.view_layer.objects.active=seq[0];bpy.ops.object.join();o=bpy.context.object;o.name=name;o.parent=rig
  mod=o.modifiers.new('KingdomSkin','ARMATURE');mod.object=rig;joined.append(o)
 animate(n)
 assets[n]=[rig]+joined
 export(n,assets[n],True)

def export(n,obs,anim=False):
 bpy.ops.object.select_all(action='DESELECT')
 for o in obs:o.select_set(True)
 bpy.context.view_layer.objects.active=obs[0]
 bpy.ops.export_scene.fbx(filepath=OUT+'/'+n+'.fbx',use_selection=True,object_types={'MESH','ARMATURE','EMPTY'},axis_forward='-Z',axis_up='Y',global_scale=1,apply_unit_scale=True,apply_scale_options='FBX_SCALE_ALL',use_mesh_modifiers=True,mesh_smooth_type='FACE',add_leaf_bones=False,bake_anim=anim,bake_anim_use_all_actions=False,bake_anim_use_nla_strips=anim,bake_anim_simplify_factor=0,path_mode='AUTO')
 print('EXPORTED',n,flush=True)

def static(n):
 global current
 root=bpy.data.objects.new(n,None);bpy.context.collection.objects.link(root)
 for o in current:o.parent=root
 assets[n]=[root]+current[:];export(n,assets[n]);return root

for args in [('Stone',2.30,.66,ROCK,IRON),('Halo',1.96,.37,WHITE,GOLD),('Iris',1.90,.40,STEEL,ICE),('Flora',1.74,.38,GREEN,BAMBOO),('Trace',1.70,.31,INK,PURPLE)]:hero(*args)
for n in ['StoneHammer','HaloStaff','IrisSword','FloraLauncher','TraceGlaive']:
 start(n);weapon(n);static(n)

# Royal militia: distinct silhouette and equipment, same reusable animation rig.
for n,h,w in [('Chaser',1.85,.40),('Ranger',1.80,.34),('Armored',2.20,.62),('Charger',1.95,.49),('Veylan',2.60,.62),('Resident',1.70,.30),('Mentor',1.85,.32),('King',1.90,.37)]:
 start(n);skeleton(h,w);civil=n in ['Resident','Mentor','King'];primary=WOOD if n=='Resident' else WHITE if n=='Mentor' else RED if n=='King' else STEEL
 loft('Cuirass',[(h*.45,w*.62,.17,0),(h*.64,w*.88,.24,0),(h*.78,w,.19,0)],primary,'Spine')
 for k,s in [('R',1),('L',-1)]:
  rod('Arm',(s*w,0,h*.74),(s*w*1.2,0,h*.52),w*.22,primary,'Arm'+k)
  rod('Forearm',(s*w*1.2,0,h*.52),(s*w*1.15,-.08,h*.36),w*.22,IRON if not civil else SKIN,'Forearm'+k)
  rod('Leg',(s*w*.43,0,h*.46),(s*w*.48,0,h*.25),w*.25,primary,'Leg'+k)
  rod('Boot',(s*w*.48,0,h*.25),(s*w*.50,-.06,h*.06),w*.23,INK,'Shin'+k)
  box('Foot',(s*w*.5,-.10,.08),(.23,.34,.16),INK,'Shin'+k)
  if not civil:ico('Shoulder',(s*w,0,h*.77),(w*.40,.23,.20),IRON,'Arm'+k)
 loft('Helmet',[(h*.79,w*.34,.15,0),(h*.91,w*.40,.19,-.015),(h*1.0,w*.22,.15,0)],SKIN if civil else IRON,'Head')
 box('EyeVisor',(0,-.20,h*.89),(w*.55,.035,.04),BLACKRED if not civil else INK,'Head',0)
 if n in ['Chaser','Armored','Charger','Veylan']:
  weapon('IrisSword',(w*1.15,-.08,h*.36),'WeaponSocket')
  box('ChestSigil',(0,-.255,h*.68),(.19,.04,.23),RED,'Spine',.01)
 if n=='Ranger':
  box('CrossbowStock',(w*1.1,-.27,h*.45),(.12,.64,.13),WOOD,'WeaponSocket');rod('CrossbowLimb',(w*1.1-.35,-.48,h*.45),(w*1.1+.35,-.48,h*.45),.035,IRON,'WeaponSocket')
 if n=='Armored':
  box('TowerShield',(-w*1.2,-.20,h*.45),(.67,.15,1.20),IRON,'ForearmL',.06);box('ShieldCross',(-w*1.2,-.285,h*.46),(.13,.03,1.0),GOLD,'ForearmL',.01)
 if n=='Charger':
  for s in [-1,1]:wedge('ChargeHorn',(s*.24,-.05,h*.94),(.13,-.30,.40),IRON,'Head')
 if n in ['Veylan','King']:
  ring('CrownBand',(0,0,h*.98),w*.32,.035,GOLD,'Head',(0,0,0))
  for i in range(5):a=i*math.tau/5;wedge('CrownPoint',(math.cos(a)*w*.31,math.sin(a)*w*.31,h*.98),(.06,.05,.18),GOLD,'Head')
  mesh('WarCape',[(-w,.16,h*.78),(w,.16,h*.78),(w*1.05,.45,.14),(.16,.52,.30),(-.15,.49,.10),(-w*1.1,.45,.25)],[(0,1,3),(1,2,3),(0,3,4),(0,4,5)],RED,'Spine')
 if n=='Veylan':
  ring('DarkCoreCage',(0,-.28,h*.66),.22,.05,GOLD,'Spine');ico('DarkCore',(0,-.31,h*.66),(.16,.13,.18),BLACKRED,'Spine')
  for s in [-1,1]:wedge('CommanderPauldron',(s*w*.95,0,h*.77),(.37,.26,.43),GOLD,'Arm'+('R' if s==1 else 'L'))
 if n=='Mentor':
  loft('LongCoat',[(.23,.40,.21,.02),(.90,.25,.16,0)],WHITE,'Root');weapon('HaloStaff',(-w*1.15,-.08,h*.36),'ForearmL')
 finish_rig(n)

# Biological hazards and defense machines.
start('Patrol')
ico('BeetleShell',(0,0,.55),(.75,.9,.48),ROCK);ico('BeetleHead',(0,-.79,.38),(.37,.3,.28),STEEL)
for s in [-1,1]:
 for i in range(3):rod('Leg',(s*.45,(i-1)*.48,.50),(s*.93,(i-1)*.55,.12),.08,INK)
 wedge('Mandible',(s*.25,-.99,.30),(.12,-.23,.10),IRON)
for z in [-.4,0,.4]:rod('ShellSeam',(-.58,z,.7),(.58,z,.7),.025,INK)
static('Patrol')
start('Thorn')
for i in range(5):
 a=i*math.tau/5;rod('Root',(0,0,.2),(math.cos(a)*.9,math.sin(a)*.9,.03),.13,WOOD,r2=.03)
rod('Stem',(0,0,.1),(.06,0,1.15),.16,GREEN);ico('Jaw',(0,-.1,1.28),(.56,.52,.40),RED)
box('Mouth',(0,-.55,1.29),(.65,.06,.18),INK)
for s in [-1,1]:
 for i in [-1,0,1]:wedge('Tooth',(i*.18,-.60,1.18 if s==1 else 1.42),(.07,.04,.12*s),LIGHT)
for s in [-1,1]:wedge('Leaf',(s*.16,0,.45),(.54,.26,.30),GREEN)
static('Thorn')
start('Turret');cyl('Base',(0,0,.13),.55,.26,STEEL);cyl('Pivot',(0,0,.48),.30,.58,IRON);box('GunHousing',(0,0,.89),(.66,.70,.45),STEEL);rod('Barrel',(0,-.2,.9),(0,-.95,.9),.12,IRON);ring('Muzzle',(0,-.96,.9),.13,.03,BLACKRED);static('Turret')

# Stone and optical machine modules.
start('PushBoulder');ico('CutBoulder',(0,0,.70),(.85,.74,.72),ROCK)
for s in [-1,1]:box('PushGrip',(s*.61,-.12,.68),(.13,.85,.90),STEEL)
for i in range(3):box('PushGroove',((i-1)*.18,-.70,.69),(.07,.035,.27),GOLD)
static('PushBoulder')
start('Counterweight');box('Foot',(0,0,.12),(1.5,1.5,.24),IRON);box('Weight',(0,0,.62),(1.24,1.24,.88),ROCK);ring('LiftingRing',(0,0,1.30),.20,.06,IRON);box('FrontInset',(0,-.64,.64),(.54,.04,.40),GOLD);static('Counterweight')
for n,broken in [('StoneColumn',False),('BrokenColumn',True)]:
 start(n);box('Plinth',(0,0,.12),(.96,.96,.24),ROCK);cyl('Shaft',(0,0,1.0 if broken else 1.55),.33,1.65 if broken else 2.80,ROCKLIGHT,nv=8)
 for i in range(8):a=i*math.tau/8;rod('Flute',(math.cos(a)*.335,math.sin(a)*.335,.3),(math.cos(a)*.335,math.sin(a)*.335,1.50 if broken else 2.8),.014,INK)
 if not broken:box('Capital',(0,0,3.02),(1.04,1.04,.26),ROCK)
 else:wedge('BrokenSpire',(.12,0,1.67),(.20,.12,.39),ROCKLIGHT)
 static(n)
for n in ['OpticalDevice','Mirror']:
 start(n);cyl('Base',(0,0,.10),.60,.20,STEEL);rod('Stem',(0,0,.1),(0,0,1.35),.095,GOLD)
 ring('Frame',(0,0,1.45),.55,.055,GOLD)
 if n=='Mirror':box('MirrorGlass',(0,0,1.45),(.82,.055,.82),ICELIGHT,bevel=.10)
 else:
  for i in range(6):a=i*math.tau/6;rod('LensSpoke',(0,0,1.45),(math.cos(a)*.52,0,1.45+math.sin(a)*.52),.027,GOLD)
  ico('Lens',(0,-.02,1.45),(.24,.10,.24),LIGHT)
 static(n)
start('SymbolTablet');box('Tablet',(0,0,.68),(1.22,.24,1.36),ROCK,bevel=.08)
for i in range(3):
 z=.35+i*.32;ring('InscribedCircle',(-.34,-.13,z),.095,.012,GOLD)
 for j in range(3):box('Inscription',(.02+j*.16,-.135,z),(.11,.02,.027),PAPER,bevel=0)
static('SymbolTablet')
for n in ['FreezeWheel','SluiceWheel']:
 start(n);cyl('Pedestal',(0,0,.18),.44,.36,ROCK);rod('Axle',(0,.15,.2),(0,.15,1.20),.10,IRON);ring('Wheel',(0,0,1.14),.64,.065,IRON)
 for i in range(8):
  a=i*math.tau/8;rod('Spoke',(0,0,1.14),(math.cos(a)*.63,0,1.14+math.sin(a)*.63),.027,IRON)
  box('FreezeMark',(math.cos(a)*.50,-.07,1.14+math.sin(a)*.50),(.065,.025,.08),ICELIGHT)
 ico('Hub',(0,-.04,1.14),(.17,.08,.17),GOLD);static(n)
start('MovingPlatform');box('Platform',(0,0,-.13),(3,2.5,.26),STEEL)
for s in [-1,1]:box('Edge',(s*1.4,0,.03),(.12,2.5,.09),GOLD)
for z in [-.7,0,.7]:box('CrossStrip',(0,z,.012),(2.8,.035,.03),IRON)
static('MovingPlatform')
start('GrowthAnchor');cyl('Anchor',(0,0,.13),.60,.26,WOOD)
for i in range(6):a=i*math.tau/6;rod('RootBranch',(0,0,.18),(math.cos(a)*.7,math.sin(a)*.7,.02),.075,GREEN,r2=.03)
ico('Bud',(0,0,.42),(.26,.25,.4),LEAF);static('GrowthAnchor')
start('VineBridge')
for i in range(15):
 y=-3+(i+.5)*.4;box('RootSlat',(0,y,-.08),(1.95,.35,.16),WOOD,bevel=.045)
for s in [-1,1]:
 rod('LoadBearingVine',(s*.9,-3,-.13),(s*.9,3,-.13),.13,GREEN)
 for y in [-3,-1.5,0,1.5,3]:rod('RailPost',(s*.97,y,0),(s*.97,y,.60),.055,WOOD)
 rod('VineRail',(s*.97,-3,.60),(s*.97,3,.60),.065,GREEN)
static('VineBridge')
start('VineLadder')
for s in [-1,1]:rod('VineRail',(s*.52,0,0),(s*.52,0,4),.08,GREEN)
for i in range(12):rod('ClimbRung',(-.53,-.015,.17+i*.32),(.53,-.015,.17+i*.32),.062,WOOD)
static('VineLadder')
start('ShadowBarrier')
for s in [-1,1]:box('BoundaryPost',(s*1.40,0,1.4),(.25,.4,2.8),INK);wedge('PostCrown',(s*1.40,0,2.80),(.23,.2,.28),PURPLE)
for i in range(9):rod('ShadowFilament',(-1.28+i*.32,0,.1),(-1.28+i*.32,0,2.7),.025,VIOLET)
box('Lintel',(0,0,2.7),(2.9,.4,.18),PURPLE);static('ShadowBarrier')

# Architecture: real designed modules with inset panels and restrained print-like grooves.
start('FloorTile');box('StoneSlab',(0,0,-.16),(3.98,3.98,.30),ROCK,bevel=.05)
for i in [-1,0,1]:box('Mortar',(i,-.0,-.005),(.022,3.9,.013),INK,bevel=0)
for j in [-1,0,1]:box('Mortar',(0,j,-.003),(3.9,.022,.013),INK,bevel=0)
static('FloorTile')
start('WallModule');box('Wall',(0,0,1.5),(4,.5,3),ROCK,bevel=.03)
for z in [.15,.75,1.35,1.95,2.55]:
 box('MasonryLine',(0,-.256,z),(3.9,.012,.018),INK,bevel=0)
 for x in [-1.5,-.5,.5,1.5]:box('VerticalMortar',(x+(0.3 if int(z*10)%2 else 0),-.257,z+.25),(.015,.012,.45),INK,bevel=0)
box('Coping',(0,0,3.07),(4.1,.62,.16),ROCKLIGHT);static('WallModule')
start('Archway')
for s in [-1,1]:box('Pier',(s*1.65,0,1.35),(.62,.80,2.7),ROCK);box('Foot',(s*1.65,0,.14),(.85,1,.28),ROCKLIGHT)
for i in range(9):
 a=i*math.pi/8;p=(math.cos(a)*1.65,0,2.64+math.sin(a)*1.50);o=box('ArchVoussoir',p,(.63,.80,.58),ROCKLIGHT);o.rotation_euler[1]=math.pi/2-a
static('Archway')
start('Rubble')
for i in range(10):ico('RubbleBlock',(random.uniform(-1,1),random.uniform(-.7,.7),random.uniform(.08,.25)),(random.uniform(.12,.4),random.uniform(.12,.35),random.uniform(.1,.3)),ROCK if i%2 else ROCKLIGHT)
static('Rubble')
start('Bookshelf');box('Back',(0,.15,1.3),(2.4,.18,2.6),WOOD)
for x in [-1.16,1.16]:box('Upright',(x,-.1,1.3),(.12,.65,2.6),WOOD)
for z in [.1,.75,1.4,2.05,2.58]:box('Shelf',(0,-.12,z),(2.4,.7,.10),BAMBOO)
for layer in range(4):
 for i in range(10):
  h=random.uniform(.30,.46);box('Book',(-1.02+i*.21,-.12,.17+layer*.63+h/2),(.15,.42,h),[RED,PAPER,INK,GREEN][(i+layer)%4],bevel=.008)
static('Bookshelf')
start('Aqueduct');box('ChannelBase',(0,0,-.18),(3,4,.36),ROCK)
for s in [-1,1]:box('CanalRim',(s*1.35,0,.24),(.30,4,.48),ROCKLIGHT)
static('Aqueduct')
start('RootNode')
for i in range(7):
 a=i*math.tau/7;rod('Root',(0,0,.24),(math.cos(a)*1.1,math.sin(a)*1.1,.03),.14,WOOD,r2=.03)
ico('Heart',(0,0,.64),(.40,.37,.62),GREEN);ring('RootSeal',(0,-.38,.65),.24,.035,BAMBOO);static('RootNode')
start('PowerPylon');box('Base',(0,0,.12),(1.15,1.15,.24),STEEL);cyl('PowerStem',(0,0,1.1),.28,1.85,IRON)
for s in [-1,1]:rod('Prong',(s*.3,0,1.35),(s*.5,0,2.30),.095,GOLD)
ico('ConduitCrystal',(0,0,2.05),(.25,.22,.52),BLACKRED);ring('PowerRing',(0,0,2.05),.51,.045,GOLD);static('PowerPylon')
start('Core');cyl('Dais',(0,0,.15),1.5,.30,STEEL,nv=12);cyl('Pedestal',(0,0,.60),.6,.75,ROCK,nv=8)
for i in range(3):a=i*math.tau/3;rod('CoreSupport',(math.cos(a)*.8,math.sin(a)*.8,.25),(math.cos(a)*1.1,math.sin(a)*1.1,2.7),.12,GOLD)
ico('DawnCore',(0,0,2.05),(.70,.65,.80),BLACKRED)
for a in [0,math.pi/3,-math.pi/3]:ring('CoreGyroscope',(0,0,2.05),1.02,.07,IRON,rot=(math.pi/2,a,0))
static('Core')
start('Throne');box('Step',(0,0,.15),(2.4,2,.30),ROCK);box('Seat',(0,0,.7),(1.4,1.3,1.1),STEEL);box('Back',(0,.55,1.8),(1.6,.3,2.0),GOLD)
for s in [-1,1]:box('Armrest',(s*.84,0,1.15),(.25,1.3,.25),GOLD);wedge('ThroneFinial',(s*.75,.55,2.8),(.2,.2,.40),GOLD)
box('Cushion',(0,-.08,1.28),(1.2,1,.14),RED);static('Throne')
start('Banner');rod('Pole',(0,0,0),(0,0,3),.045,IRON);rod('Crossbar',(-.75,0,2.7),(.75,0,2.7),.04,GOLD)
mesh('TornFlag',[(-.65,.02,2.68),(.65,.02,2.68),(.65,.08,1.1),(.25,.12,1.27),(0,.09,.93),(-.25,.1,1.3),(-.65,.08,1.1)],[(0,1,3),(1,2,3),(0,3,4),(0,4,5),(0,5,6)],RED)
box('HeraldicStripe',(0,-.002,1.96),(.10,.02,.65),GOLD);static('Banner')
start('Crate');box('WoodCrate',(0,0,.45),(.9,.9,.9),WOOD)
for s in [-1,1]:box('CrateBand',(s*.31,0,.45),(.08,.94,.94),IRON)
static('Crate')
start('Lantern');box('Base',(0,0,.08),(.38,.38,.16),IRON);ico('Flame',(0,0,.42),(.13,.13,.25),EMBER)
for x in [-.16,.16]:
 for y in [-.16,.16]:rod('Cage',(x,y,.1),(x,y,.74),.025,IRON)
cyl('Roof',(0,0,.76),.28,.14,IRON,nv=4,r2=.0);static('Lantern')

# Keep all editable assets organised in collections, spaced for inspection in source.
for idx,(name,obs) in enumerate(assets.items()):
 collection=bpy.data.collections.new(name);bpy.context.scene.collection.children.link(collection)
 for o in obs:
  for c in list(o.users_collection):c.objects.unlink(o)
  collection.objects.link(o)
 root=obs[0];root.location.x+=(idx%8)*5;root.location.y+=(idx//8)*5
# Presentation lights and camera for source and rendered roster.
bpy.ops.object.camera_add(location=(9,-15,10));cam=bpy.context.object;cam.name='AssetReviewCamera';cam.rotation_euler=(Vector((9,0,1))-cam.location).to_track_quat('-Z','Y').to_euler();cam.data.type='ORTHO';cam.data.ortho_scale=25;bpy.context.scene.camera=cam
for pos,power,size in [((5,-8,12),1800,10),((15,5,8),1200,8)]:
 bpy.ops.object.light_add(type='AREA',location=pos);l=bpy.context.object;l.data.energy=power;l.data.shape='DISK';l.data.size=size;l.rotation_euler=(Vector((9,0,1))-l.location).to_track_quat('-Z','Y').to_euler()
scene=bpy.context.scene;scene.render.engine='CYCLES';scene.cycles.samples=24;scene.render.resolution_x=1800;scene.render.resolution_y=700;scene.render.resolution_percentage=100
scene.world.color=(.12,.12,.12);scene.view_settings.view_transform='Standard'
# Preview only first five heroes.
for n,obs in assets.items():
 if n not in ['Stone','Halo','Iris','Flora','Trace']:
  for o in obs:o.hide_render=True
scene.render.filepath=ART+'/Shifter_Character_Lineup.png'
bpy.ops.wm.save_as_mainfile(filepath=ART+'/Shifter_Kingdom_Master.blend')
bpy.ops.render.render(write_still=True)
manifest={'source':'Shifter_Kingdom_Master.blend','units':'metres','runtime_forward':'+Z','runtime_up':'+Y','assets':list(assets),'clips':CLIPS,'bones':['Root','Spine','Head','ArmR','ArmL','ForearmR','ForearmL','LegR','LegL','ShinR','ShinL','WeaponSocket','BackSocket','FXSocket'],'style':'original angular comic fantasy; all meshes built and rigged in Blender','materials':[m.name for m in bpy.data.materials]}
with open(ART+'/asset_manifest.json','w') as f:json.dump(manifest,f,indent=2)
print('KINGDOM_ART_COMPLETE',len(assets),flush=True)
