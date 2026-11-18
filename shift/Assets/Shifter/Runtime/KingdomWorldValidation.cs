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
 public sealed class KingdomWorldValidation:MonoBehaviour
 {
  [Serializable] public class Result{public string name,details;public bool passed;}
  [Serializable] public class Report{public string status="running",startedUtc,finishedUtc,scope="Scripted Unity integration traversal. Teleports between puzzle stations and sets skill cooldowns to zero to isolate mechanics; crosses actual bridges and climbs actual ladders through virtual input. Does not establish a full manual playthrough or pacing ratio.";public int passed,failed;public List<Result> checks=new List<Result>();}
  Report report;GameRoot g;HeroController p;Keyboard keyboard;InputSettings.BackgroundBehavior background;InputSettings.EditorInputBehaviorInPlayMode editorInput;string originalSave;bool hadSave;KingdomSave originalState;
  const string Pending="Kingdom.WorldValidation";
  [InitializeOnLoadMethod] static void Install(){EditorApplication.playModeStateChanged-=Changed;EditorApplication.playModeStateChanged+=Changed;}
  static void Changed(PlayModeStateChange s){if(s==PlayModeStateChange.EnteredPlayMode&&SessionState.GetBool(Pending,false)){SessionState.SetBool(Pending,false);EditorApplication.delayCall+=StartTests;}}
  [MenuItem("SHIFTER/Validate Campaign and Mechanisms")]
  public static void Run(){if(EditorApplication.isPlaying)StartTests();else{SessionState.SetBool(Pending,true);EditorApplication.isPlaying=true;}}
  static void StartTests(){var o=new GameObject("Temporary campaign validation");var h=o.AddComponent<KingdomWorldValidation>();h.StartCoroutine(h.SafeRun());}
  void Check(string name,bool ok,string detail=""){report.checks.Add(new Result{name=name,passed=ok,details=detail});if(ok)report.passed++;else report.failed++;Write();Debug.Log("KINGDOM WORLD "+name+" "+ok+" "+detail);}
  void Write(){File.WriteAllText("Temp/kingdom-world-validation.json",JsonUtility.ToJson(report,true));}
  IEnumerator Frames(int n=3){for(int i=0;i<n;i++)yield return null;}
  void Keys(params Key[] keys){if(keyboard!=null)InputSystem.QueueStateEvent(keyboard,new KeyboardState(keys));}
  T Device<T>(string id) where T:KingdomDevice=>KingdomWorld.Current.Devices.OfType<T>().First(x=>x.Id==id);
  void At(Vector3 pos,int hero){Keys();p=g.Player;g.CloseMenus();p.Teleport(pos);p.SwitchHero(hero);p.States[hero].Cooldown=0;p.AimDirection=Vector3.forward;}
  void Tap(string id){var d=Device<KingdomDevice>(id);Check(id+" interaction",d.Interact());}
  IEnumerator Push(string id)
  {
   var w=Device<KingdomWeight>(id);At(w.StartPoint-Vector3.forward*1.9f+Vector3.up*.1f,0);yield return Frames();p.AimDirection=Vector3.forward;
   bool used=p.UseAbility();Vector3 start=w.transform.position;yield return Frames(2);Check(id+" moves continuously",used&&w.Moving&&Vector3.Distance(start,w.transform.position)<1);
   yield return new WaitForSeconds(1.3f);Check(id+" reaches rail stop",w.AtEnd,"position="+w.transform.position);
  }
  IEnumerator Freeze(string id)
  {
   var r=Device<KingdomRotor>(id);At(r.transform.position-Vector3.forward*1.8f+Vector3.up*.1f,2);yield return Frames();
   for(int i=0;i<4&&!r.Aligned;i++)r.Interact();
   float end=Time.time+15;while(!r.Aligned&&Time.time<end)yield return null;
   p.AimDirection=(r.transform.position-p.transform.position).normalized;bool used=p.UseAbility();yield return Frames();Check(id+" freezes at engraved notch",used&&r.Frozen&&r.Aligned,"angle="+r.Angle);
  }
  IEnumerator Grow(string id)
  {
   var d=Device<KingdomGrowth>(id);At(d.transform.position-Vector3.forward*.8f+Vector3.up*.1f,3);yield return Frames();p.AimDirection=Vector3.forward;bool used=p.UseAbility();yield return new WaitForSeconds(1.1f);Check(id+" grows with stable collision",used&&d.Built&&d.Structure.activeSelf);
  }
  IEnumerator Walk(float z,float seconds=6)
  {
   float until=Time.time+seconds;Keys(Key.W);while(p.transform.position.z<z&&Time.time<until&&!g.Dead)yield return null;Keys();yield return Frames();
   Check("Walk across actual route to "+z,p.transform.position.z>=z-.2f&&p.transform.position.y>-.5f&&!g.Dead,"position="+p.transform.position);
  }
  IEnumerator Climb(string id)
  {
   var d=Device<KingdomGrowth>(id);yield return Grow(id);At(d.Bottom+Vector3.up*.1f,0);yield return Frames();bool found=KingdomWorld.TryGetClimb(p.transform.position,out var bottom,out var top);if(found)p.BeginClimb(bottom,top);
   Keys(Key.W);float end=Time.time+4;while(p.IsClimbing&&Time.time<end)yield return null;Keys();yield return new WaitForSeconds(.2f);Check(id+" climbs onto upper floor",found&&p.transform.position.y>top.y-.4f&&!p.IsClimbing,"position="+p.transform.position);
  }
  void EnemiesOff(){foreach(var e in KingdomEnemy.All)if(e)e.enabled=false;}
  IEnumerator Chapter(int index){g.LoadChapter(index,true);p=g.Player;g.CloseMenus();EnemiesOff();yield return Frames();Check("Chapter "+index+" has imported environment",KingdomWorld.Current.GetComponentsInChildren<MeshRenderer>().Length>20);}
  IEnumerator SafeRun()
  {
   report=new Report{startedUtc=DateTime.UtcNow.ToString("O")};Write();yield return Frames(5);g=GameRoot.Instance;
   if(!g){Check("GameRoot exists",false);yield break;}
   hadSave=File.Exists(g.SavePath);if(hadSave)originalSave=File.ReadAllText(g.SavePath);originalState=JsonUtility.FromJson<KingdomSave>(JsonUtility.ToJson(g.save));
   background=InputSystem.settings.backgroundBehavior;editorInput=InputSystem.settings.editorInputBehaviorInPlayMode;InputSystem.settings.backgroundBehavior=InputSettings.BackgroundBehavior.IgnoreFocus;InputSystem.settings.editorInputBehaviorInPlayMode=InputSettings.EditorInputBehaviorInPlayMode.AllDeviceInputAlwaysGoesToGameView;
   keyboard=InputSystem.AddDevice<Keyboard>("Campaign test keyboard");g.save=new KingdomSave();
   var stack=new Stack<IEnumerator>();stack.Push(Campaign());
   while(stack.Count>0)
   {
    bool more=false;object next=null;Exception error=null;try{more=stack.Peek().MoveNext();if(more)next=stack.Peek().Current;}catch(Exception e){error=e;}
    if(error!=null){Check("Campaign exception",false,error.ToString());break;}
    if(!more){stack.Pop();continue;}if(next is IEnumerator nested)stack.Push(nested);else yield return next;
   }
   Cleanup();report.status=report.failed==0?"passed":"failed";report.finishedUtc=DateTime.UtcNow.ToString("O");Write();Debug.Log("KINGDOM_WORLD_VALIDATION_DONE "+report.passed+" passed "+report.failed+" failed");
   g.save=originalState;g.LoadChapter(originalState.chapter,false);g.OpenMenu("title");if(hadSave)File.WriteAllText(g.SavePath,originalSave);else if(File.Exists(g.SavePath))File.Delete(g.SavePath);
  }
  IEnumerator Campaign()
  {
   yield return Chapter(0);
   At(new Vector3(-8,.1f,4),0);var note=Device<KingdomNote>("tutorial.plan");note.Interact();Check("Erased clue requires light",!g.HasFlag("tutorial.plan"));p.SwitchHero(1);p.UseAbility();note.Interact();Check("Halo reveals replayable maintenance clue",g.HasFlag("tutorial.plan")&&g.save.journal.Exists(x=>x.id=="tutorial.plan"));p.SwitchHero(0);Check("Light persists during puzzle switch",p.LightRemaining>0);
   yield return Push("tutorial.weight");yield return Freeze("tutorial.rotor");yield return Frames(4);Check("Combined weight and frozen dial latch workshop",g.HasFlag("tutorial.drive"));
   yield return Grow("tutorial.bridge");At(new Vector3(0,.1f,11),0);yield return Walk(20);Check("Bridge remains after switch",Device<KingdomGrowth>("tutorial.bridge").Built);
   g.Checkpoint(new Vector3(0,.1f,20));string state=JsonUtility.ToJson(g.save);g.save=JsonUtility.FromJson<KingdomSave>(state);g.LoadChapter(0,false);p=g.Player;EnemiesOff();yield return Frames();Check("Checkpoint rebuild retains bridge and solved drive",Device<KingdomGrowth>("tutorial.bridge").Built&&g.HasFlag("tutorial.drive")&&p.transform.position.z>19);
   At(new Vector3(0,.1f,52),0);Check("Tutorial exit advances normally",KingdomWorld.TryInteract(p.transform.position));yield return Frames();Check("Campaign enters waterway",g.Chapter==1);EnemiesOff();p=g.Player;
   Device<KingdomSwitch>("water.intake").Interact();Check("Unstabilized valve cannot solve flow",!g.HasFlag("water.flow"));
   yield return Push("water.obstruction");yield return Freeze("water.regulator");yield return Frames();
   Device<KingdomSwitch>("water.intake").Interact();Check("Wrong hydraulic order remains recoverable",!g.HasFlag("water.flow"));Tap("water.drain");Tap("water.intake");Check("Water order restores flow",g.HasFlag("water.flow"));
   At(new Vector3(0,.1f,12),0);yield return Walk(21);yield return Climb("water.rescue.ladder");Tap("water.resident");Check("Rescue branch recorded",g.HasFlag("rescue.water.resident"));
   yield return Chapter(2);yield return Push("archive.column");yield return Freeze("archive.mirror");yield return Frames();
   Tap("archive.token1");Check("False chronology resets without opening archive",!g.HasFlag("archive.truth"));Tap("archive.token0");Tap("archive.token1");Tap("archive.token2");Check("Chronology combines living source and royal decree",g.HasFlag("archive.truth")&&g.save.journal.Exists(x=>x.id=="archive.public_truth"));
   At(new Vector3(0,.1f,13),0);yield return Walk(19);yield return Climb("archive.ladder");Tap("archive.highcopy");Check("Flora alternate evidence route works",g.HasFlag("archive.original"));
   yield return Chapter(3);yield return Push("roots.pressure");var rootBridge=Device<KingdomGrowth>("roots.bridge1");At(new Vector3(0,.1f,12),3);Check("Wrong root network rejects growth without consuming bridge",!rootBridge.Activate(3,p.transform.position,Vector3.forward)&&!rootBridge.Built);
   Tap("roots.router");Tap("roots.isolate");yield return Grow("roots.bridge1");At(new Vector3(0,.1f,12),0);yield return Walk(20);yield return Climb("roots.rescue.ladder");Tap("roots.residents");yield return Freeze("roots.safetywheel");Tap("roots.catch");yield return Grow("roots.bridge2");At(new Vector3(0,.1f,31.8f),0);yield return Walk(40);Check("Root network creates permanent route",g.HasFlag("roots.restored")&&g.HasFlag("roots.bridge2"));
   yield return Chapter(4);yield return Push("palace.cover");yield return Freeze("palace.relay");Tap("palace.divert");Check("Decoy cannon line cannot cut power",!g.HasFlag("palace.power_cut"));Tap("palace.channel");Tap("palace.divert");Check("Power diversion disables defense",g.HasFlag("palace.power_cut"));yield return Climb("palace.ladder");At(new Vector3(0,.1f,38),0);yield return Walk(44);Tap("palace.mentor");Check("Mentor confession recorded",g.HasFlag("mentor.found"));
   yield return Chapter(5);var boss=KingdomEnemy.All.First(e=>e&&e.Kind==EnemyKind.Veylan);At(new Vector3(0,.1f,7),0);boss.Hit(new DamageInfo(330,p.transform.position,0));boss.enabled=true;yield return Frames(3);boss.enabled=false;Check("Boss damage triggers shield phase",g.HasFlag("boss.shield_phase")&&boss.Shielded);
   yield return Push("boss.weight");yield return Freeze("boss.rotor");Tap("boss.cut");Check("Learned mechanism cuts live boss supply",g.HasFlag("boss.power_cut"));boss.enabled=true;yield return Frames(2);boss.enabled=false;boss.Hit(new DamageInfo(2000,p.transform.position,0));yield return Frames();Check("Boss can die only after shield supply solved",g.HasFlag("boss.dead"));Tap("boss.shutdown");Check("Core extraction stopped after combat",g.HasFlag("core.stopped"));Tap("ending.king");Check("Final rescue records complete game",g.Completed&&g.HasFlag("king.freed"));
   // Fresh scenarios test the alternative service routes without marking a solved puzzle directly.
   g.save=new KingdomSave();yield return Chapter(0);yield return ShadowRoom("tutorial.service",new Vector3(8,.1f,3.8f),8,8);Tap("tutorial.service");Check("Venting alone does not bypass workshop",!g.HasFlag("tutorial.drive"));Tap("tutorial.service");Check("Trace two-step alternative unlocks workshop",g.HasFlag("tutorial.drive"));
   g.save=new KingdomSave();yield return Chapter(1);yield return ShadowRoom("water.bypass",new Vector3(8,.1f,3.8f),8,8);Tap("water.bypass");Tap("water.drain");Tap("water.intake");Check("Trace bypass alternative restores canal",g.HasFlag("water.flow"));
   g.save=new KingdomSave();yield return Chapter(3);yield return ShadowRoom("roots.relief",new Vector3(8,.1f,3.8f),8,8);Tap("roots.relief");Tap("roots.router");Tap("roots.isolate");yield return Grow("roots.bridge1");Check("Trace plus Flora alternative restores roots",g.HasFlag("roots.bridge1"));
   g.save=new KingdomSave();yield return Chapter(4);yield return ShadowRoom("palace.internal",new Vector3(8,.1f,8.8f),8,13);Tap("palace.internal");Check("Isolation alone does not ground palace",!g.HasFlag("palace.power_cut"));Tap("palace.internal");Check("Trace alternative disables cannon grid",g.HasFlag("palace.power_cut"));
   // Safety checks operate production movement and collision queries.
   g.save=new KingdomSave();yield return Chapter(0);
   var weight=Device<KingdomWeight>("tutorial.weight");var obstruction=GameObject.CreatePrimitive(PrimitiveType.Cube);obstruction.name="Temporary rail obstruction";obstruction.transform.position=new Vector3(-4,.9f,9);obstruction.transform.localScale=new Vector3(2,1.8f,.65f);Physics.SyncTransforms();
   At(new Vector3(-4,.1f,5.1f),0);yield return Frames();p.AimDirection=Vector3.forward;float cd=p.States[0].Cooldown;Vector3 wp=weight.transform.position;bool pushed=p.UseAbility();yield return Frames();Check("Blocked Stone rail neither moves nor consumes cooldown",!pushed&&p.States[0].Cooldown==cd&&Vector3.Distance(wp,weight.transform.position)<.01f);DestroyImmediate(obstruction);Physics.SyncTransforms();
   At(new Vector3(11,.1f,0),4);yield return Frames();p.UseAbility();Keys(Key.D);yield return new WaitForSeconds(.8f);Keys();yield return Frames();Check("Trace phase keeps map boundary solid",p.PhaseRemaining>0&&p.transform.position.x<11.9f&&p.transform.position.x>11.2f,"position="+p.transform.position);p.ResetForRetry();
   At(new Vector3(8,.1f,4.3f),4);yield return Frames();p.UseAbility();Keys(Key.W);float insideDeadline=Time.time+1;while(p.transform.position.z<5.45f&&Time.time<insideDeadline)yield return null;Keys();yield return Frames();
   bool inside=Physics.OverlapCapsule(p.transform.position+Vector3.up*.4f,p.transform.position+Vector3.up*1.4f,.34f,~0,QueryTriggerInteraction.Ignore).Any(c=>c.GetComponentInParent<PhaseBarrier>());Vector3 expiryStart=p.transform.position;
   yield return new WaitForSeconds(3.2f);bool clear=!Physics.OverlapCapsule(p.transform.position+Vector3.up*.4f,p.transform.position+Vector3.up*1.4f,.34f,~0,QueryTriggerInteraction.Ignore).Any(c=>c.GetComponentInParent<PhaseBarrier>());
   Check("Phase expiry inside wall returns to last reached legal side",inside&&clear&&p.PhaseRemaining==0&&p.transform.position.z<5.15f&&p.transform.position.z>4&&Mathf.Abs(p.transform.position.x-8)<.1f,"inside="+expiryStart+", recovered="+p.transform.position);

  }
  IEnumerator ShadowRoom(string id,Vector3 entry,float x,float targetZ)
  {
   At(entry,4);yield return Frames();p.UseAbility();Keys(Key.W);float end=Time.time+2;while(p.transform.position.z<targetZ&&Time.time<end)yield return null;Keys();yield return new WaitForSeconds(3.1f);Check(id+" crosses only tagged barrier",p.transform.position.z>targetZ-1&&Mathf.Abs(p.transform.position.x-x)<.2f&&p.PhaseRemaining==0,"position="+p.transform.position);
  }
  void Cleanup(){Keys();if(keyboard!=null&&keyboard.added)InputSystem.RemoveDevice(keyboard);keyboard=null;InputSystem.settings.backgroundBehavior=background;InputSystem.settings.editorInputBehaviorInPlayMode=editorInput;}
  void OnDestroy(){if(keyboard!=null)Cleanup();}
 }
}
#endif
