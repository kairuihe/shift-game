using System.Collections.Generic;
using UnityEngine;
namespace LostKingdom
{
 public enum AttackVfxKind { Charge,Release,Impact,Flight,Afterimage,Area }
 // Visual-only pool. No colliders, damage, status application or gameplay clocks.
 public sealed class KingdomAttackVfx:MonoBehaviour
 {
  public const int Capacity=40;
  static readonly List<KingdomAttackVfx> pool=new List<KingdomAttackVfx>();
  static readonly int[] coverage=new int[5];
  static Material[] bodyMats,accentMats;static Material white,ink;static Mesh shardMesh,leafMesh;
  readonly LineRenderer[] strokes=new LineRenderer[5];readonly Transform[] shards=new Transform[10];
  readonly Vector3[] history=new Vector3[12];readonly Vector3[] positions=new Vector3[48];
  Transform follow;Vector3 origin,direction;float size,life,age,progress,phase;int hero;bool heavy,live;AttackVfxKind kind;
  public static int ActiveCount{get{int n=0;foreach(var v in pool)if(v&&v.live)n++;return n;}}
  public static int AllocatedCount{get{int n=0;foreach(var v in pool)if(v)n++;return n;}}
  public static int PeakActive{get;private set;}
  public static int HeroCoverage(int index)=>index>=0&&index<5?coverage[index]:0;
  public uint Lease{get;private set;}
  public float Age=>age;public bool Active=>live;public AttackVfxKind Kind=>kind;
  public static void Warmup(){EnsureAssets();for(int i=AllocatedCount;i<8;i++)Create();}
  static void EnsureAssets()
  {
   if(bodyMats!=null&&white)return;bodyMats=new Material[5];accentMats=new Material[5];
   Color[] accents={new Color(.43f,.18f,.06f),new Color(1,.98f,.78f),new Color(.12f,.4f,.85f),new Color(.87f,1,.3f),new Color(.2f,1,.89f)};
   for(int i=0;i<5;i++){bodyMats[i]=KingdomEffects.Material(KingdomEffects.Colors[i]);accentMats[i]=KingdomEffects.Material(accents[i]);}
   white=KingdomEffects.Material(new Color(1,.99f,.93f));ink=KingdomEffects.Material(new Color(.045f,.035f,.085f));
   shardMesh=new Mesh{name="Comic element shard shared"};shardMesh.vertices=new[]{new Vector3(0,1,0),new Vector3(-.45f,0,0),new Vector3(0,0,.32f),new Vector3(.45f,0,0),new Vector3(0,0,-.32f),new Vector3(0,-.25f,0)};shardMesh.triangles=new[]{0,1,2,0,2,3,0,3,4,0,4,1,5,2,1,5,3,2,5,4,3,5,1,4};shardMesh.RecalculateNormals();
   leafMesh=new Mesh{name="Comic vine leaf shared"};leafMesh.vertices=new[]{new Vector3(0,0,-.8f),new Vector3(-.4f,.12f,0),new Vector3(0,.2f,.7f),new Vector3(.4f,.12f,0),new Vector3(0,.3f,0)};leafMesh.triangles=new[]{0,1,4,1,2,4,2,3,4,3,0,4,4,1,0,4,2,1,4,3,2,4,0,3};leafMesh.RecalculateNormals();
  }
  static KingdomAttackVfx Create()
  {
   EnsureAssets();var go=new GameObject("Pooled comic attack VFX");if(GameRoot.Instance)go.transform.SetParent(GameRoot.Instance.transform,false);var v=go.AddComponent<KingdomAttackVfx>();
   for(int i=0;i<v.strokes.Length;i++)
   {
    var lr=KingdomEffects.Line("Ink motion stroke "+i,Color.white,.1f);lr.transform.SetParent(go.transform,false);lr.numCapVertices=2;lr.numCornerVertices=2;lr.shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;lr.receiveShadows=false;
    lr.widthCurve=new AnimationCurve(new Keyframe(0,.02f),new Keyframe(.18f,.55f),new Keyframe(.55f,1),new Keyframe(.85f,.45f),new Keyframe(1,.015f));v.strokes[i]=lr;
   }
   for(int i=0;i<v.shards.Length;i++)
   {var child=new GameObject("Reusable element fragment "+i);child.transform.SetParent(go.transform,false);child.AddComponent<MeshFilter>().sharedMesh=shardMesh;var r=child.AddComponent<MeshRenderer>();r.sharedMaterial=white;r.shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;r.receiveShadows=false;v.shards[i]=child.transform;}
   pool.Add(v);go.SetActive(false);return v;
  }
  public static KingdomAttackVfx Play(int hero,AttackVfxKind kind,Vector3 position,Vector3 direction,float size=1,bool heavy=false,float life=.4f,Transform follow=null)
  {
   EnsureAssets();KingdomAttackVfx v=null;for(int i=pool.Count-1;i>=0;i--){if(!pool[i]){pool.RemoveAt(i);continue;}if(!pool[i].live)v=pool[i];}
   if(!v&&pool.Count<Capacity)v=Create();if(!v)return null;
   v.Lease++;v.hero=Mathf.Clamp(hero,0,4);v.kind=kind;v.origin=position;v.direction=direction.sqrMagnitude>.001f?direction.normalized:Vector3.forward;v.size=size;v.heavy=heavy;v.life=life;v.follow=follow;v.age=0;v.phase=0;v.progress=0;v.live=true;
   for(int i=0;i<v.history.Length;i++)v.history[i]=position;
   foreach(var lr in v.strokes){lr.enabled=false;lr.loop=false;lr.sharedMaterial=bodyMats[v.hero];}
   for(int i=0;i<v.shards.Length;i++){v.shards[i].gameObject.SetActive(false);v.shards[i].GetComponent<MeshFilter>().sharedMesh=v.hero==3?leafMesh:shardMesh;v.shards[i].GetComponent<Renderer>().sharedMaterial=i%3==0?accentMats[v.hero]:bodyMats[v.hero];}
   v.gameObject.SetActive(true);coverage[v.hero]++;PeakActive=Mathf.Max(PeakActive,ActiveCount);v.Draw();return v;
  }
  public void SetCharge(float amount,Vector3 aim){progress=Mathf.Clamp01(amount);direction=aim.sqrMagnitude>.001f?aim.normalized:direction;}
  public void Stop(uint lease){if(Lease==lease)Stop();}
  public void Stop(){if(!live)return;live=false;follow=null;gameObject.SetActive(false);}
  public static void ClearAll(){foreach(var v in pool)if(v)v.Stop();}
  void Update()
  {
   var game=GameRoot.Instance;if(game&&(game.Dead||game.Completed)){Stop();return;}if(game&&game.Paused)return;
   if((kind==AttackVfxKind.Flight||kind==AttackVfxKind.Charge||kind==AttackVfxKind.Area)&&!follow){Stop();return;}
   age+=Time.deltaTime;phase+=Time.deltaTime;
   if(life>0&&age>=life){Stop();return;}
   if(kind==AttackVfxKind.Flight){for(int i=history.Length-1;i>0;i--)history[i]=history[i-1];history[0]=follow.position;}
   Draw();
  }
  void Curve(int index,int count,float width,Material mat)
  {var lr=strokes[index];lr.enabled=true;lr.loop=false;lr.sharedMaterial=mat;lr.widthMultiplier=width;lr.positionCount=count;for(int i=0;i<count;i++)lr.SetPosition(i,positions[i]);}
  void Ring(int index,Vector3 center,float radius,float width,Material mat,Vector3 normal,float start=0,float sweep=360)
  {
   Vector3 right=Vector3.Cross(normal,Mathf.Abs(normal.y)>.9f?Vector3.forward:Vector3.up).normalized;Vector3 up=Vector3.Cross(normal,right).normalized;
   const int n=40;for(int i=0;i<n;i++){float a=(start+sweep*i/(n-1))*Mathf.Deg2Rad;positions[i]=center+(right*Mathf.Cos(a)+up*Mathf.Sin(a))*radius;}Curve(index,n,width,mat);
  }
  void Fragment(int i,Vector3 p,Vector3 scale,float angle=0)
  {var t=shards[i];t.gameObject.SetActive(true);t.position=p;t.localScale=scale;t.rotation=Quaternion.Euler(hero==3?20:25,angle,hero==0?45:0);}
  void Draw()
  {
   foreach(var lr in strokes)lr.enabled=false;foreach(var fragment in shards)fragment.gameObject.SetActive(false);
   Vector3 p=follow?follow.position:origin;float t=life>0?Mathf.Clamp01(age/life):0,fade=1-t;Vector3 side=Vector3.Cross(Vector3.up,direction).normalized;
   if(kind==AttackVfxKind.Charge)
   {
    float q=progress;p+=Vector3.up*(hero==0?1.65f:hero==3?1.4f:1.2f)+direction*(hero==3?-.3f:.35f);float r=.22f+q*.32f;
    Vector3 axis=hero==0||hero==3?Vector3.up:direction;
    Ring(0,p,r,.045f+q*.055f,bodyMats[hero],axis,phase*160,285);
    Ring(1,p,r*.72f,.025f+q*.035f,accentMats[hero],axis,-phase*230,240);
    if(q>.96f)Ring(2,p,r*1.18f,.025f,white,axis,phase*75,340);
    for(int i=0;i<6;i++)
    {float a=phase*(hero==4?5:2)+i*Mathf.PI/3;Vector3 orbit=side*Mathf.Cos(a)+Vector3.up*Mathf.Sin(a);if(hero==0||hero==3)orbit=new Vector3(Mathf.Cos(a),.2f*Mathf.Sin(a*2),Mathf.Sin(a));Fragment(i,p+orbit*(r+.14f),Vector3.one*(.07f+q*.12f)*(hero==2?1.3f:1),a*Mathf.Rad2Deg);}
    return;
   }
   if(kind==AttackVfxKind.Flight)
   {
    p=follow.position;for(int i=0;i<history.Length;i++)positions[i]=history[i];Curve(0,history.Length,heavy?.2f:.09f,bodyMats[hero]);
    for(int i=0;i<history.Length;i++)positions[i]=history[i]+side*.045f;Curve(1,history.Length,heavy?.065f:.025f,white);
    if(hero==1){Ring(2,p,heavy?.3f:.12f,.045f,accentMats[hero],direction,phase*240,330);if(heavy)Ring(3,p,.38f,.025f,bodyMats[hero],Vector3.up,-phase*160,300);}
    if(hero==3)for(int i=0;i<4;i++){float a=phase*6+i*1.57f;Fragment(i,p+new Vector3(Mathf.Cos(a),Mathf.Sin(a),0)*.18f,new Vector3(.12f,.12f,.22f),a*Mathf.Rad2Deg);}
    if(hero==4){Ring(2,p,.3f,.04f,accentMats[hero],Vector3.up,phase*600,240);for(int i=0;i<history.Length;i++)positions[i]=history[i]-side*.1f;Curve(3,history.Length,.035f,accentMats[hero]);}
    return;
   }
   if(kind==AttackVfxKind.Afterimage)
   {
    // Three ink silhouettes, sampled at the real dash path; visual only.
    for(int i=0;i<3;i++){Vector3 c=p-direction*i*.35f;positions[0]=c+Vector3.up*.2f-side*.16f;positions[1]=c+Vector3.up*.9f-side*.28f;positions[2]=c+Vector3.up*1.65f;positions[3]=c+Vector3.up*1.1f+side*.25f;positions[4]=c+Vector3.up*.2f+side*.16f;Curve(i,5,(.09f-i*.02f)*fade,i==0?accentMats[4]:bodyMats[4]);}return;
   }
   if(kind==AttackVfxKind.Impact)
   {
    // A small white contact star and asymmetrical element marks keep hit feedback local.
    Vector3 right=Camera.main?Camera.main.transform.right:Vector3.right,up=Camera.main?Camera.main.transform.up:Vector3.up;
    for(int i=0;i<3;i++){float a=(i*58+12)*Mathf.Deg2Rad;Vector3 d=right*Mathf.Cos(a)+up*Mathf.Sin(a);positions[0]=p-d*size*(.38f+t*.1f);positions[1]=p;positions[2]=p+d*size*(.6f+t*.15f);Curve(i,3,(i==0?.16f:.075f)*fade,i==0?white:bodyMats[hero]);}
    for(int i=0;i<6;i++){float a=i*2.4f;Vector3 velocity=new Vector3(Mathf.Sin(a),.6f+Mathf.Abs(Mathf.Cos(a)),Mathf.Cos(a));Fragment(i,p+velocity*age*3,Vector3.one*.12f*fade*(hero==0?1.5f:1),a*40);}
    return;
   }
   if(kind==AttackVfxKind.Area)
   {
    Ring(0,p+Vector3.up*.08f,size,.07f*fade,bodyMats[hero],Vector3.up,phase*25,355);
    Ring(1,p+Vector3.up*.12f,size*.9f,.035f*fade,accentMats[hero],Vector3.up,-phase*40,300);
    for(int i=0;i<8;i++){float a=i*Mathf.PI/4;Fragment(i,p+new Vector3(Mathf.Cos(a),.15f,Mathf.Sin(a))*size,new Vector3(.13f,.3f,.22f)*fade,a*Mathf.Rad2Deg);}return;
   }
   // RELEASE: each hero has its own graphic language and heavy-attack silhouette.
   if(hero==0&&heavy)
   {
    float radius=size*Mathf.Clamp01(age/.45f);Ring(0,p+Vector3.up*.09f,radius,.15f*fade,bodyMats[0],Vector3.up);Ring(1,p+Vector3.up*.11f,Mathf.Max(0,radius-.15f),.045f*fade,white,Vector3.up);
    for(int i=0;i<8;i++){float a=i*Mathf.PI/4+.2f;Vector3 dir=new Vector3(Mathf.Cos(a),0,Mathf.Sin(a));Fragment(i,p+dir*Mathf.Min(size*.6f,age*4)+Vector3.up*(.15f+Mathf.Sin(t*Mathf.PI)*.9f),new Vector3(.18f,.22f,.18f)*fade,a*60);}
    for(int i=2;i<5;i++){Vector3 dir=Quaternion.AngleAxis(i*105,Vector3.up)*direction;positions[0]=p+Vector3.up*.035f;positions[1]=p+dir*size*.28f+Vector3.up*.035f;positions[2]=p+dir*size*.5f+Vector3.Cross(dir,Vector3.up)*.15f+Vector3.up*.035f;Curve(i,3,.07f*fade,ink);}return;
   }
   if(hero==0||hero==2)
   {
    p+=Vector3.up*(hero==0?.75f:1.05f);float sweep=heavy?120:95;float yaw=Mathf.Atan2(direction.x,direction.z)*Mathf.Rad2Deg;
    for(int k=0;k<3;k++){for(int i=0;i<32;i++){float a=(yaw-sweep*.5f+sweep*i/31f+(t-.5f)*35)*Mathf.Deg2Rad;positions[i]=p+new Vector3(Mathf.Sin(a),Mathf.Sin(i/31f*Mathf.PI)*.12f,Mathf.Cos(a))*(size-k*.08f);}Curve(k,32,(k==0?(heavy?.28f:.17f):k==1?.055f:.035f)*fade,k==1?white:k==2?accentMats[hero]:bodyMats[hero]);}
    if(hero==2)for(int i=0;i<(heavy?8:4);i++){float a=(yaw-45+i*90f/(heavy?7:3))*Mathf.Deg2Rad;Fragment(i,p+new Vector3(Mathf.Sin(a),0,Mathf.Cos(a))*(size*.85f+age),new Vector3(.09f,heavy?.45f:.2f,.09f)*fade,a*Mathf.Rad2Deg);}return;
   }
   if(hero==1)
   {
    p+=Vector3.up*1.15f;Ring(0,p+direction*(.3f+age*2),size*(.4f+t*.6f),.13f*fade,bodyMats[1],direction,phase*80,355);Ring(1,p+direction*(.32f+age*2),size*(.28f+t*.4f),.045f*fade,white,direction,0,350);
    if(heavy){Ring(2,p+direction*.1f,size*.65f,.055f*fade,accentMats[1],direction,45,320);for(int i=0;i<6;i++){float a=i*Mathf.PI/3;Fragment(i,p+(side*Mathf.Cos(a)+Vector3.up*Mathf.Sin(a))*size*(.3f+t*.6f),Vector3.one*.18f*fade,a*Mathf.Rad2Deg);}}return;
   }
   if(hero==3)
   {
    p+=Vector3.up*.15f;Ring(0,p,size*(.25f+.75f*t),.085f*fade,bodyMats[3],Vector3.up,phase*120,300);
    for(int i=0;i<10;i++){float a=i*2.399f;Fragment(i,p+new Vector3(Mathf.Cos(a),Mathf.Sin(t*Mathf.PI)*.3f,Mathf.Sin(a))*size*(.2f+t*.7f),new Vector3(.2f,.16f,.36f)*fade,a*Mathf.Rad2Deg);}
    for(int k=1;k<4;k++){for(int i=0;i<24;i++){float u=i/23f,a=k*2.1f+u*2.6f;positions[i]=p+new Vector3(Mathf.Cos(a),u*.25f,Mathf.Sin(a))*size*u*(.4f+t*.6f);}Curve(k,24,.055f*fade,k==1?accentMats[3]:bodyMats[3]);}return;
   }
   p+=Vector3.up*.9f;Ring(0,p,size,.14f*fade,bodyMats[4],direction,phase*280,250);Ring(1,p+side*.12f,size*.85f,.045f*fade,accentMats[4],direction,-phase*250,250);positions[0]=p-direction*.35f;positions[1]=p+direction*(.6f+t*1.3f);Curve(2,2,.09f*fade,white);
  }
 }
}
