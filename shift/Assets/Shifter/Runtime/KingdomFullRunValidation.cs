#if UNITY_EDITOR
using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
namespace LostKingdom.Editor
{
 public sealed class KingdomFullRunValidation:MonoBehaviour
 {
  [Serializable] public class Step {public string name,detail;public float seconds;public int chapter;public Vector3 position;}
  [Serializable] public class Report {public string status="running",startedUtc,finishedUtc,scope="Continuous automated production-input playthrough. No teleports, no direct scene/chapter loads, no damage/health/cooldown/flag injection. All enemies remain active. Keyboard movement, mouse attack input, production ability/switch/interact, real exits and real checkpoint retry only. Not a human playthrough.";public int retries,kills;public float elapsed;public List<Step> steps=new List<Step>();}
  const string Pending="Kingdom.FullRun";
  Report report;GameRoot g;HeroController P=>g.Player;Keyboard kb;Mouse mouse;bool mouseHeld;float clock,nextWrite;Vector3 aimTarget;string oldSave;bool hadSave;
  InputSettings.BackgroundBehavior oldBackground;InputSettings.EditorInputBehaviorInPlayMode oldEditorInput;
  const float Cell=.75f;readonly Dictionary<Vector2Int,bool> cells=new Dictionary<Vector2Int,bool>();
  static string PathReport=>"Temp/kingdom-fullrun-validation.json";
  [InitializeOnLoadMethod] static void Install(){EditorApplication.playModeStateChanged-=Changed;EditorApplication.playModeStateChanged+=Changed;}
  static void Changed(PlayModeStateChange s){if(s==PlayModeStateChange.EnteredPlayMode&&SessionState.GetBool(Pending,false)){SessionState.SetBool(Pending,false);EditorApplication.delayCall+=StartRun;}}
  [MenuItem("SHIFTER/Run Continuous Campaign")]
  public static void Run(){if(EditorApplication.isPlaying)StartRun();else{SessionState.SetBool(Pending,true);EditorApplication.isPlaying=true;}}
  static void StartRun(){if(FindFirstObjectByType<KingdomFullRunValidation>())return;var o=new GameObject("Continuous playthrough driver");var h=o.AddComponent<KingdomFullRunValidation>();h.StartCoroutine(h.Execute());}
  void Log(string name,string detail=""){report.steps.Add(new Step{name=name,detail=detail,seconds=Time.realtimeSinceStartup-clock,chapter=g?g.Chapter:-1,position=g&&P?P.transform.position:Vector3.zero});Write();Debug.Log("KINGDOM FULLRUN "+name+" "+detail);}
  void Write(){report.elapsed=Time.realtimeSinceStartup-clock;File.WriteAllText(PathReport,JsonUtility.ToJson(report,true));}
  void Update(){if(report!=null&&report.status=="running"&&Time.realtimeSinceStartup>nextWrite){nextWrite=Time.realtimeSinceStartup+10;Write();}}
  void Keys(Vector3 move,bool jump=false)
  {
   if(kb==null)return;var keys=new List<Key>();if(move.x>.25f)keys.Add(Key.D);if(move.x<-.25f)keys.Add(Key.A);if(move.z>.25f)keys.Add(Key.W);if(move.z<-.25f)keys.Add(Key.S);if(jump)keys.Add(Key.Space);InputSystem.QueueStateEvent(kb,new KeyboardState(keys.ToArray()));
  }
  void MouseAt(Vector3 target,bool left=false,bool right=false)
  {
   if(mouse==null||!Camera.main)return;Vector3 pixel=Camera.main.WorldToScreenPoint(new Vector3(target.x,P.transform.position.y,target.z));var state=new MouseState{position=new Vector2(pixel.x,pixel.y)}.WithButton(MouseButton.Left,left).WithButton(MouseButton.Right,right);InputSystem.QueueStateEvent(mouse,state);mouseHeld=left;aimTarget=target;
  }
  void Stop(){Keys(Vector3.zero);if(g&&P)MouseAt(aimTarget,false,false);}
  IEnumerator Frames(int n=2){for(int i=0;i<n;i++)yield return null;}
  void Alive(){if(g.Dead)throw new InvalidOperationException("PLAYER_DIED");if(Time.realtimeSinceStartup-clock>1600)throw new InvalidOperationException("Full campaign exceeded 26 minute limit");}
  KingdomDevice Device(string id)=>KingdomWorld.Current.Devices.FirstOrDefault(x=>x&&x.Id==id);
  KingdomEnemy Nearest(float range,bool includeShield=false)
  {
   return KingdomEnemy.All.Where(e=>e&&e.IsAlive&&e.enabled&&(string.IsNullOrEmpty(e.PowerFlag)||!g.HasFlag(e.PowerFlag))&&(includeShield||!e.Shielded)&&Mathf.Abs(e.transform.position.y-P.transform.position.y)<2&&Vector3.Distance(e.transform.position,P.transform.position)<range).OrderBy(e=>Vector3.Distance(e.transform.position,P.transform.position)).FirstOrDefault();
  }
  bool Free(Vector3 pos,float level,bool phase=false)
  {
   bool floor=false;
   foreach(var hit in Physics.RaycastAll(new Vector3(pos.x,level+1,pos.z),Vector3.down,1.6f,~0,QueryTriggerInteraction.Ignore))if(!hit.collider.GetComponentInParent<HeroController>()&&!hit.collider.GetComponentInParent<KingdomEnemy>()&&hit.normal.y>.7f&&Mathf.Abs(hit.point.y-level)<.5f){floor=true;break;}
   if(!floor)return false;
   foreach(var c in Physics.OverlapCapsule(new Vector3(pos.x,level+.42f,pos.z),new Vector3(pos.x,level+1.45f,pos.z),.35f,~0,QueryTriggerInteraction.Ignore))
   {if(c.GetComponentInParent<HeroController>()||c.GetComponentInParent<KingdomEnemy>())continue;if(phase&&c.GetComponentInParent<PhaseBarrier>())continue;return false;}return true;
  }
  List<Vector3> Plan(Vector3 goal)
  {
   float level=Mathf.Round(P.transform.position.y);cells.Clear();Vector2Int start=new Vector2Int(Mathf.RoundToInt(P.transform.position.x/Cell),Mathf.RoundToInt(P.transform.position.z/Cell)),end=new Vector2Int(Mathf.RoundToInt(goal.x/Cell),Mathf.RoundToInt(goal.z/Cell));
   Func<Vector2Int,bool> free=n=>{if(Mathf.Abs(n.x)>16||n.y< -8||n.y>77)return false;if(cells.TryGetValue(n,out bool ok))return ok;ok=Free(new Vector3(n.x*Cell,level,n.y*Cell),level,P.IsPhasing);cells[n]=ok;return ok;};
   if(!free(end)){var candidates=new List<Vector2Int>();for(int x=-2;x<=2;x++)for(int y=-2;y<=2;y++)candidates.Add(end+new Vector2Int(x,y));end=candidates.Where(free).OrderBy(n=>Vector3.Distance(new Vector3(n.x*Cell,level,n.y*Cell),goal)).FirstOrDefault();}
   var open=new List<Vector2Int>{start};var cost=new Dictionary<Vector2Int,float>{{start,0}};var from=new Dictionary<Vector2Int,Vector2Int>();var closed=new HashSet<Vector2Int>();Vector2Int found=start;bool success=false;
   while(open.Count>0&&closed.Count<3000)
   {
    var node=open.OrderBy(n=>cost[n]+Vector2Int.Distance(n,end)).First();open.Remove(node);if(node==end){found=node;success=true;break;}closed.Add(node);
    for(int dx=-1;dx<=1;dx++)for(int dz=-1;dz<=1;dz++)
    {if(dx==0&&dz==0)continue;var next=node+new Vector2Int(dx,dz);if(closed.Contains(next)||!free(next))continue;if(dx!=0&&dz!=0&&(!free(node+new Vector2Int(dx,0))||!free(node+new Vector2Int(0,dz))))continue;float score=cost[node]+(dx==0||dz==0?1:1.4142f);if(!cost.TryGetValue(next,out float previous)||score<previous){cost[next]=score;from[next]=node;if(!open.Contains(next))open.Add(next);}}
   }
   if(!success)throw new InvalidOperationException("No walkable route from "+P.transform.position+" to "+goal);
   var result=new List<Vector3>{new Vector3(found.x*Cell,level,found.y*Cell)};while(found!=start){found=from[found];result.Add(new Vector3(found.x*Cell,level,found.y*Cell));}result.Reverse();result.Add(goal);return result;
  }
  IEnumerator Go(Vector3 goal,bool fight=true,float tolerance=.48f)
  {
   Alive();if(fight&&Nearest(7.5f))yield return Fight();
   var route=Plan(goal);int index=0;float stuckAt=Time.time;Vector3 last=P.transform.position;float deadline=Time.time+50;
   while(index<route.Count)
   {
    Alive();if(Time.time>deadline)throw new InvalidOperationException("Route timed out to "+goal+" at "+P.transform.position);
    if(fight&&Nearest(7.5f)){Stop();yield return Fight();route=Plan(goal);index=0;stuckAt=Time.time;last=P.transform.position;deadline=Time.time+50;}
    var d=route[index]-P.transform.position;d.y=0;if(d.magnitude<(index==route.Count-1?tolerance:.30f)){index++;continue;}
    Keys(d.normalized);MouseAt(aimTarget,false,false);
    if(Vector3.Distance(last,P.transform.position)>.3f){last=P.transform.position;stuckAt=Time.time;}
    if(Time.time-stuckAt>1.5f){route=Plan(goal);index=0;stuckAt=Time.time;}
    yield return null;
   }
   Stop();yield return Frames();
  }
  IEnumerator WaitReady(int hero)
  {
   if(P.CurrentIndex!=hero){Stop();P.SwitchHero(hero);yield return Frames();}
   while(P.States[hero].Cooldown>0||P.CurrentAttackRecovery>0||P.PhaseRemaining>0){Alive();Stop();yield return null;}
  }
  IEnumerator Interact(string id)
  {
   var d=Device(id);if(!d)throw new InvalidOperationException("Missing device "+id);
   // Target selection is positional in production: approach from a side where F really selects this device.
   var candidates=new List<Vector3>();float level=Mathf.Round(d.transform.position.y);
   foreach(float radius in new[]{.9f,1.25f,1.65f})for(int i=0;i<16;i++)
   {
    float angle=i*Mathf.PI*2/16;Vector3 point=d.transform.position+new Vector3(Mathf.Cos(angle)*radius,0,Mathf.Sin(angle)*radius);point.y=level;
    if(!Free(point,level))continue;
    var nearest=KingdomWorld.Current.Devices.Where(x=>x&&x.Available&&x.Distance(point)<=x.Range&&KingdomWorld.ClearSight(point+Vector3.up,x.transform.position+Vector3.up)).OrderBy(x=>x.Distance(point)).FirstOrDefault();
    if(nearest==d)candidates.Add(point);
   }
   if(candidates.Count==0)throw new InvalidOperationException("No unambiguous interaction approach for "+id);
   Vector3 approach=candidates.OrderBy(x=>Vector3.Distance(x,P.transform.position)).First();yield return Go(approach,true,.20f);Stop();yield return Frames();
   var selected=KingdomWorld.Current.Devices.Where(x=>x&&x.Available&&x.Distance(P.transform.position)<=x.Range&&KingdomWorld.ClearSight(P.transform.position+Vector3.up,x.transform.position+Vector3.up)).OrderBy(x=>x.Distance(P.transform.position)).FirstOrDefault();
   if(selected!=d)throw new InvalidOperationException("F would select "+(selected?selected.Id:"nothing")+" instead of "+id);
   string prompt=KingdomWorld.PromptAt(P.transform.position);bool used=KingdomWorld.TryInteract(P.transform.position);if(!used)throw new InvalidOperationException("F found no interaction at "+id+" prompt "+prompt);Log("F · "+id,prompt);yield return Frames();
  }
  IEnumerator Push(string id)
  {
   var d=Device(id) as KingdomWeight;if(d.AtEnd)yield break;
   yield return Go(d.StartPoint-Vector3.forward*1.9f);yield return WaitReady(0);MouseAt(d.transform.position);yield return Frames();P.AimDirection=Vector3.forward;
   if(!P.UseAbility())throw new InvalidOperationException("Stone push refused "+id);while(d.Moving){Alive();yield return null;}if(!d.AtEnd)throw new InvalidOperationException("Stone stopped short "+id);Log("Pushed "+id);
  }
  IEnumerator Freeze(string id)
  {
   var d=Device(id) as KingdomRotor;yield return Go(d.transform.position-Vector3.forward*1.7f);yield return WaitReady(2);
   // Quarter-turn inputs are the same F action a player has; no dial angle mutation.
   for(int i=0;i<4&&!d.Aligned;i++){KingdomWorld.TryInteract(P.transform.position);yield return Frames(2);}
   while(!d.Aligned){Alive();yield return null;}MouseAt(d.transform.position);yield return Frames();P.AimDirection=(d.transform.position-P.transform.position).normalized;
   if(!P.UseAbility())throw new InvalidOperationException("Iris freeze refused "+id);if(!d.Frozen||!d.Aligned)throw new InvalidOperationException("Dial missed its notch "+id);Log("Frozen aligned dial "+id);yield return Frames();
  }
  IEnumerator Grow(string id)
  {
   var d=Device(id) as KingdomGrowth;if(d.Built)yield break;yield return Go(d.transform.position-Vector3.forward*1.1f);yield return WaitReady(3);MouseAt(d.transform.position);yield return Frames();P.AimDirection=Vector3.forward;
   if(!P.UseAbility())throw new InvalidOperationException("Flora growth refused "+id);while(d.Growing){Alive();yield return null;}if(!d.Built)throw new InvalidOperationException("Growth missing "+id);Log("Grew "+id);
  }
  IEnumerator ReadLit(string id)
  {
   var d=Device(id);yield return Go(d.transform.position-Vector3.forward*1.2f);yield return WaitReady(1);P.UseAbility();yield return Frames();KingdomWorld.TryInteract(P.transform.position);Log("Read illuminated clue "+id);
  }
  int ChooseFighter()
  {
   int[] order={1,0,2,3,4};foreach(int i in order)if(P.States[i].Health>Mathf.Max(32,P.States[i].MaxHealth*.28f))return i;return order.OrderByDescending(i=>P.States[i].Health).First();
  }
  Vector3 SafeMove(Vector3 wish)
  {
   float level=Mathf.Round(P.transform.position.y);foreach(float a in new[]{0f,35,-35,70,-70,110,-110,180}){var d=Quaternion.Euler(0,a,0)*wish;var to=P.transform.position+d.normalized*.7f;if(Free(to,level))return d.normalized;}return Vector3.zero;
  }
  IEnumerator Fight(bool bossToShield=false)
  {
   float deadline=Time.time+160;float pressAt=-1,releaseAt=0;bool heavy=false;var killed=new HashSet<string>();Log("Combat began");
   while(true)
   {
    Alive();var e=Nearest(18);if(!e)break;if(bossToShield&&g.HasFlag("boss.shield_phase"))break;
    if(Time.time>deadline)throw new InvalidOperationException("Combat timed out at "+P.transform.position+" target "+e.StableId+" hp "+e.Health);
    int chosen=ChooseFighter();if(P.CurrentIndex!=chosen){MouseAt(e.transform.position,false,true);P.SwitchHero(chosen);pressAt=-1;yield return Frames();}
    Vector3 delta=e.transform.position-P.transform.position;delta.y=0;float distance=delta.magnitude;float desired=chosen==0?2.2f:chosen==2?1.65f:5.7f;
    Vector3 tangent=Vector3.Cross(Vector3.up,delta.normalized)*(Mathf.Sin(Time.time*.45f)>0?1:-1);Vector3 move;
    if(distance>desired+.6f)move=delta.normalized+tangent*.28f;else if(distance<desired-.8f)move=-delta.normalized+tangent*.5f;else move=tangent;
    if(e.IsTelegraphing)move=tangent*(chosen==0?1:1.7f)+(distance<2?-delta.normalized:Vector3.zero);
    Keys(SafeMove(move));
    bool canShoot=distance<(chosen==0?3.5f:chosen==2?2.5f:7.1f)&&KingdomCombat.Clear(P.transform.position+Vector3.up,e.transform.position+Vector3.up,P.transform,e.transform);
    if(pressAt<0&&canShoot&&Time.time>=releaseAt&&P.CurrentAttackRecovery<=0){pressAt=Time.time;heavy=chosen==0;}
    bool held=pressAt>=0;
    if(held&&Time.time-pressAt>(heavy?P.Tuning[chosen].ChargeTime+.05f:.09f)){held=false;pressAt=-1;releaseAt=Time.time+.08f;}
    MouseAt(e.transform.position,held,true);
    if(!e.IsAlive&&killed.Add(e.StableId))report.kills++;
    yield return null;
   }
   Stop();yield return Frames();Log("Combat cleared or shield reached",string.Join(",",P.States.Select(x=>x.Health.ToString("0"))));
  }
  IEnumerator Exit()
  {
   yield return Go(new Vector3(0,0,52));int before=g.Chapter;if(!KingdomWorld.TryInteract(P.transform.position))throw new InvalidOperationException("Exit F failed");yield return Frames(4);if(g.Chapter!=before+1)throw new InvalidOperationException("Exit did not advance chapter "+before);g.CloseMenus();Log("Entered chapter "+g.Chapter,"Skipped chapter introduction; complete text remains in journal");cells.Clear();
  }
  IEnumerator LadderRescue(string ladderId,string noteId)
  {
   if(g.HasFlag(noteId))yield break;yield return Grow(ladderId);var ladder=Device(ladderId) as KingdomGrowth;yield return Go(ladder.Bottom);
   if(!KingdomWorld.TryInteract(P.transform.position)||!P.IsClimbing)throw new InvalidOperationException("Ladder F failed "+ladderId);
   Keys(Vector3.forward);float end=Time.time+6;while(P.IsClimbing&&Time.time<end){Alive();yield return null;}Stop();if(P.transform.position.y<3.6f)throw new InvalidOperationException("Ladder did not reach platform "+ladderId);Log("Climbed "+ladderId);
   yield return Interact(noteId);yield return Go(ladder.Top+Vector3.forward*.8f,false);
   if(!KingdomWorld.TryInteract(P.transform.position)||!P.IsClimbing)throw new InvalidOperationException("Ladder descent F failed "+ladderId);
   Keys(Vector3.back);end=Time.time+6;while(P.IsClimbing&&Time.time<end){Alive();yield return null;}Stop();yield return Frames();Log("Descended "+ladderId);
  }
  IEnumerator Route()
  {
   switch(g.Chapter)
   {
    case 0:
     if(!g.HasFlag("tutorial.drive")){yield return Interact("tutorial.mentor");yield return ReadLit("tutorial.plan");yield return Push("tutorial.weight");yield return Freeze("tutorial.rotor");yield return Frames(4);if(!g.HasFlag("tutorial.drive"))throw new InvalidOperationException("Tutorial drive did not latch");}
     yield return Grow("tutorial.bridge");yield return Go(new Vector3(0,0,20));yield return Interact("tutorial.combat");yield return Go(new Vector3(0,0,38));yield return Interact("tutorial.trail");yield return Exit();break;
    case 1:
     if(!g.HasFlag("water.flow")){yield return Interact("water.witness");yield return ReadLit("water.audit");yield return Push("water.obstruction");yield return Freeze("water.regulator");yield return Interact("water.drain");yield return Interact("water.intake");if(!g.HasFlag("water.flow"))throw new InvalidOperationException("Canal flow not restored");}
     yield return Go(new Vector3(0,0,21));yield return LadderRescue("water.rescue.ladder","water.resident");yield return Go(new Vector3(0,0,45));yield return Exit();break;
    case 2:
     if(!g.HasFlag("archive.truth")){yield return Interact("archive.recordA");yield return ReadLit("archive.recordB");yield return Push("archive.column");yield return Freeze("archive.mirror");yield return Interact("archive.token0");yield return Interact("archive.token1");yield return Interact("archive.token2");if(!g.HasFlag("archive.truth"))throw new InvalidOperationException("Archive chronology did not open");}
     yield return Go(new Vector3(0,0,21));yield return Go(new Vector3(0,0,40));yield return Exit();break;
    case 3:
     if(!g.HasFlag("roots.bridge1")){yield return ReadLit("roots.veins");yield return Push("roots.pressure");if(g.GetNumber("roots.route",0)!=1)yield return Interact("roots.router");if(!g.HasFlag("roots.isolated"))yield return Interact("roots.isolate");yield return Grow("roots.bridge1");}
     yield return Go(new Vector3(0,0,21));yield return LadderRescue("roots.rescue.ladder","roots.residents");yield return Go(new Vector3(0,0,29));
     if(!g.HasFlag("roots.catch")){yield return Freeze("roots.safetywheel");yield return Interact("roots.catch");if(!g.HasFlag("roots.catch"))throw new InvalidOperationException("Arbor safety catch missed freeze window");}
     yield return Grow("roots.bridge2");yield return Go(new Vector3(0,0,42));yield return Exit();break;
    case 4:
     if(!g.HasFlag("palace.power_cut")){yield return ReadLit("palace.grid");yield return Push("palace.cover");if(g.GetNumber("palace.channel",0)!=1)yield return Interact("palace.channel");yield return Freeze("palace.relay");yield return Interact("palace.divert");if(!g.HasFlag("palace.power_cut"))throw new InvalidOperationException("Palace diversion missed alignment window");}
     yield return Go(new Vector3(0,0,44));yield return Interact("palace.mentor");yield return Exit();break;
    case 5:
     if(!g.HasFlag("boss.dead"))
     {
      yield return Interact("boss.diagram");yield return Interact("boss.veylan.words");
      if(!g.HasFlag("boss.power_cut"))
      {
       yield return Push("boss.weight");yield return Go(new Vector3(0,0,20),false);yield return Fight(true);
       if(!g.HasFlag("boss.shield_phase"))throw new InvalidOperationException("Normal combat did not reach boss shield");
       yield return Freeze("boss.rotor");yield return Interact("boss.cut");if(!g.HasFlag("boss.power_cut"))throw new InvalidOperationException("Boss circuit missed alignment window");
      }
      yield return Go(new Vector3(0,0,25),false);yield return Fight();if(!g.HasFlag("boss.dead"))throw new InvalidOperationException("Boss survived normal combat");
     }
     yield return Interact("boss.shutdown");yield return Interact("ending.king");if(!g.Completed)throw new InvalidOperationException("Final king interaction did not complete game");Log("VICTORY · continuous campaign complete");break;
   }
  }
  IEnumerator Execute()
  {
   clock=Time.realtimeSinceStartup;report=new Report{startedUtc=DateTime.UtcNow.ToString("O")};Write();yield return Frames(4);g=GameRoot.Instance;
   if(!g){report.status="failed";Log("No GameRoot");yield break;}
   hadSave=File.Exists(g.SavePath);if(hadSave)oldSave=File.ReadAllText(g.SavePath);
   oldBackground=InputSystem.settings.backgroundBehavior;oldEditorInput=InputSystem.settings.editorInputBehaviorInPlayMode;InputSystem.settings.backgroundBehavior=InputSettings.BackgroundBehavior.IgnoreFocus;InputSystem.settings.editorInputBehaviorInPlayMode=InputSettings.EditorInputBehaviorInPlayMode.AllDeviceInputAlwaysGoesToGameView;
   kb=InputSystem.AddDevice<Keyboard>("Continuous campaign keyboard");mouse=InputSystem.AddDevice<Mouse>("Continuous campaign mouse");
   g.NewGame();g.CloseMenus();yield return Frames(4);Log("New game started with normal attributes",string.Join(",",P.States.Select(x=>x.Health)));
   while(!P.IsGrounded)yield return null;yield return Frames(2);float jumpBase=P.transform.position.y,jumpPeak=jumpBase;Keys(Vector3.forward,true);yield return Frames(3);Keys(Vector3.forward);float jumpEnd=Time.time+.5f;while(Time.time<jumpEnd){jumpPeak=Mathf.Max(jumpPeak,P.transform.position.y);yield return null;}Stop();Log("Opening corridor jump","actual rise="+(jumpPeak-jumpBase).ToString("0.00")+" m");yield return new WaitForSeconds(.4f);
   int[] retries=new int[6];string failure=null;
   while(!g.Completed)
   {
    var stack=new Stack<IEnumerator>();stack.Push(Route());Exception error=null;
    while(stack.Count>0)
    {
     bool more=false;object next=null;try{more=stack.Peek().MoveNext();if(more)next=stack.Peek().Current;}catch(Exception e){error=e;}
     if(error!=null)break;if(!more){stack.Pop();continue;}if(next is IEnumerator inner)stack.Push(inner);else yield return next;
    }
    if(error==null)continue;
    Stop();Log("Attempt interrupted",error.Message);
    if(g.Dead&&retries[g.Chapter]<3){retries[g.Chapter]++;report.retries++;g.Retry();yield return Frames(4);Log("Retried through checkpoint menu","attempt "+retries[g.Chapter]);continue;}
    failure=error.ToString();break;
   }
   report.kills=g.save.flags.Count(x=>x.StartsWith("killed."));report.status=failure==null&&g.Completed?"passed":"failed";report.finishedUtc=DateTime.UtcNow.ToString("O");if(failure!=null)Log("Failure",failure);else Log("Final result","normal kills="+report.kills+", retries="+report.retries);Cleanup();Write();
   if(hadSave)File.WriteAllText(g.SavePath,oldSave);else if(File.Exists(g.SavePath))File.Delete(g.SavePath);
   if(!g.Completed)g.OpenMenu("pause");Debug.Log("KINGDOM_FULLRUN_DONE "+report.status+" "+report.elapsed+" seconds");Destroy(gameObject);
  }
  void Cleanup(){Stop();if(kb!=null&&kb.added)InputSystem.RemoveDevice(kb);if(mouse!=null&&mouse.added)InputSystem.RemoveDevice(mouse);kb=null;mouse=null;InputSystem.settings.backgroundBehavior=oldBackground;InputSystem.settings.editorInputBehaviorInPlayMode=oldEditorInput;}
  void OnDestroy(){if(kb!=null||mouse!=null)Cleanup();}
 }
}
#endif
