#if UNITY_EDITOR
using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
namespace LostKingdom.Editor
{
 public sealed class KingdomVfxValidation:MonoBehaviour
 {
  [Serializable] public class Result{public string name,details;public bool passed;}
  [Serializable] public class Report{public string status="running",startedUtc,finishedUtc,screenshotDirectory;public int passed,failed;public List<Result> checks=new List<Result>();}
  Report report;GameRoot game;HeroController p;Mouse mouse;string savedRoot,savedHeroes,path;byte[] disk;bool existed,backedUp,restored;
  InputSettings.BackgroundBehavior background;InputSettings.EditorInputBehaviorInPlayMode editorInput;
  const string ShotDirectory="Temp/kingdom-vfx-shots";
  public static void Run(){if(!Application.isPlaying||!GameRoot.Instance)return;var h=new GameObject("Temporary visual lifecycle validation").AddComponent<KingdomVfxValidation>();h.StartCoroutine(h.Execute());}
  void Check(string name,bool passed,string details=""){report.checks.Add(new Result{name=name,passed=passed,details=details});if(passed)report.passed++;else report.failed++;Write();}
  void Write(){File.WriteAllText("Temp/kingdom-vfx-validation.json",JsonUtility.ToJson(report,true));}
  IEnumerator Frames(int n=3){for(int i=0;i<n;i++)yield return null;}
  void MouseAim(bool held){var target=p.transform.position+new Vector3(3,0,1);Vector2 pixel=Camera.main.WorldToScreenPoint(target);InputSystem.QueueStateEvent(mouse,new MouseState{position=pixel}.WithButton(MouseButton.Left,held).WithButton(MouseButton.Right));}
  IEnumerator Shot(string name)
  {
   // Freeze only the simulation clock for a stable actual-render capture; no overlays.
   float previous=Time.timeScale;Time.timeScale=0;yield return new WaitForEndOfFrame();ScreenCapture.CaptureScreenshot(Path.GetFullPath(ShotDirectory+"/"+name+".png"));yield return new WaitForSecondsRealtime(.08f);Time.timeScale=previous;
  }
  IEnumerator Execute()
  {
   report=new Report{startedUtc=DateTime.UtcNow.ToString("O"),screenshotDirectory=Path.GetFullPath(ShotDirectory)};Directory.CreateDirectory(ShotDirectory);Write();var stack=new Stack<IEnumerator>();stack.Push(Body());
   while(stack.Count>0){bool more=false;object next=null;Exception error=null;try{more=stack.Peek().MoveNext();if(more)next=stack.Peek().Current;}catch(Exception e){error=e;}if(error!=null){Check("Validation exception",false,error.ToString());break;}if(!more){stack.Pop();continue;}if(next is IEnumerator routine)stack.Push(routine);else yield return next;}
   try{Restore();}catch(Exception e){Check("State restore",false,e.ToString());}
   report.status=report.failed==0?"passed":"failed";report.finishedUtc=DateTime.UtcNow.ToString("O");Write();Debug.Log("KINGDOM_VFX_VALIDATION_DONE "+report.passed+" passed "+report.failed+" failed");Destroy(gameObject);
  }
  IEnumerator Body()
  {
   game=GameRoot.Instance;savedRoot=JsonUtility.ToJson(game.save);savedHeroes=game.Player.CaptureState();path=game.SavePath;existed=File.Exists(path);if(existed)disk=File.ReadAllBytes(path);background=InputSystem.settings.backgroundBehavior;editorInput=InputSystem.settings.editorInputBehaviorInPlayMode;backedUp=true;
   InputSystem.settings.backgroundBehavior=InputSettings.BackgroundBehavior.IgnoreFocus;InputSystem.settings.editorInputBehaviorInPlayMode=InputSettings.EditorInputBehaviorInPlayMode.AllDeviceInputAlwaysGoesToGameView;mouse=InputSystem.AddDevice<Mouse>("Comic VFX validation mouse");InputSystem.QueueStateEvent(mouse,new MouseState());game.NewGame();game.CloseMenus();p=game.Player;
   foreach(var e in KingdomEnemy.All)if(e)e.enabled=false;
   yield return Frames(8);
   for(int hero=0;hero<5;hero++)
   {
    KingdomCombat.ClearTransient();p.ResetForRetry();p.Teleport(KingdomWorld.SpawnPoint);p.SwitchHero(hero);MouseAim(false);yield return Frames(3);string name=p.Tuning[hero].Name;int before=KingdomAttackVfx.HeroCoverage(hero);
    MouseAim(true);yield return new WaitForSeconds(.08f);MouseAim(false);yield return new WaitForSeconds(p.Tuning[hero].Windup+.06f);
    Check(name+" normal attack creates element effect",KingdomAttackVfx.HeroCoverage(hero)>before&&KingdomAttackVfx.ActiveCount>0);yield return Shot(name+"-01-normal");
    yield return new WaitForSeconds(1.7f);KingdomCombat.ClearTransient();p.ResetForRetry();MouseAim(false);yield return Frames(2);MouseAim(true);yield return new WaitForSeconds(p.Tuning[hero].ChargeTime*.7f);
    Check(name+" charge accumulation is visible",p.IsCharging&&p.ChargeVfxVisible);yield return Shot(name+"-02-charge");yield return new WaitForSeconds(p.Tuning[hero].ChargeTime*.32f);
    Check(name+" full charge is stable",p.Charge01>=.999f&&p.ChargeVfxVisible);yield return Shot(name+"-03-full");MouseAim(false);yield return new WaitForSeconds(hero==0?.44f:.29f);Check(name+" charged release has active effects",!p.ChargeVfxVisible&&KingdomAttackVfx.ActiveCount>0);yield return Shot(name+"-04-release");yield return new WaitForSeconds(1.7f);
   }
   KingdomCombat.ClearTransient();p.ResetForRetry();MouseAim(false);yield return Frames(2);p.SwitchHero(0);MouseAim(true);yield return new WaitForSeconds(.35f);Check("Charge VFX begins once",p.ChargeVfxVisible);int allocated=KingdomAttackVfx.AllocatedCount,materialCount=KingdomEffects.MaterialCount;yield return new WaitForSeconds(.3f);Check("Sustained charge does not allocate per frame",KingdomAttackVfx.AllocatedCount==allocated&&KingdomEffects.MaterialCount==materialCount,"pool="+allocated+", effect materials="+materialCount);
   p.SwitchHero(2);MouseAim(false);yield return Frames();Check("Switch cancels held charge VFX",!p.IsCharging&&!p.ChargeVfxVisible&&!FindObjectsByType<KingdomAttackVfx>(FindObjectsSortMode.None).Any(v=>v.Kind==AttackVfxKind.Charge));
   KingdomCombat.ClearTransient();var paused=KingdomAttackVfx.Play(2,AttackVfxKind.Release,p.transform.position,Vector3.forward,2,true,1);yield return Frames(2);game.OpenMenu("pause");float age=paused.Age;yield return new WaitForSecondsRealtime(.2f);Check("Pause freezes world effects",paused.Active&&paused.Age==age);game.CloseMenus();yield return new WaitForSeconds(.1f);Check("Effects resume after pause",paused.Age>age);
   KingdomCombat.ClearTransient();for(int i=0;i<100;i++)KingdomAttackVfx.Play(i%5,AttackVfxKind.Impact,p.transform.position+Vector3.up,Vector3.forward,.5f,false,.08f);Check("Impact storm respects hard pool cap",KingdomAttackVfx.ActiveCount<=KingdomAttackVfx.Capacity&&KingdomAttackVfx.AllocatedCount<=KingdomAttackVfx.Capacity);yield return new WaitForSeconds(.2f);Check("Expired effects return to pool",KingdomAttackVfx.ActiveCount==0);
   allocated=KingdomAttackVfx.AllocatedCount;for(int i=0;i<60;i++)KingdomAttackVfx.Play(i%5,AttackVfxKind.Release,p.transform.position,Vector3.forward,.8f,false,.08f);yield return new WaitForSeconds(.2f);Check("Repeated bursts reuse existing slots",KingdomAttackVfx.AllocatedCount==allocated);
   var oldLeaseEffect=KingdomAttackVfx.Play(0,AttackVfxKind.Impact,p.transform.position,Vector3.forward,.5f,false,1);uint oldLease=oldLeaseEffect.Lease;oldLeaseEffect.Stop(oldLease);var newLeaseEffect=KingdomAttackVfx.Play(1,AttackVfxKind.Impact,p.transform.position,Vector3.forward,.5f,false,1);oldLeaseEffect.Stop(oldLease);Check("Stale owners cannot cancel a recycled slot",newLeaseEffect.Active);newLeaseEffect.Stop();
   KingdomAttackVfx.Play(4,AttackVfxKind.Afterimage,p.transform.position,Vector3.forward,1,true,2);game.PlayerDied();yield return Frames();Check("Death clears remaining world VFX",KingdomAttackVfx.ActiveCount==0);
   game.Retry();p=game.Player;foreach(var e in KingdomEnemy.All)if(e)e.enabled=false;KingdomAttackVfx.Play(1,AttackVfxKind.Release,p.transform.position,Vector3.forward,2,true,2);KingdomCombat.ClearTransient();Check("Chapter cleanup releases all pooled effects",KingdomAttackVfx.ActiveCount==0);
   Check("All five elements covered",Enumerable.Range(0,5).All(i=>KingdomAttackVfx.HeroCoverage(i)>0));
  }
  void Restore()
  {
   if(!backedUp||restored)return;restored=true;if(mouse!=null&&mouse.added)InputSystem.RemoveDevice(mouse);mouse=null;InputSystem.settings.backgroundBehavior=background;InputSystem.settings.editorInputBehaviorInPlayMode=editorInput;Time.timeScale=1;
   if(game){if(game.Dead)game.Retry();KingdomCombat.ClearTransient();game.save=JsonUtility.FromJson<KingdomSave>(savedRoot);game.LoadChapter(game.save.chapter,false);game.Player.RestoreState(savedHeroes,false);game.OpenMenu("title");}
   if(existed)File.WriteAllBytes(path,disk);else if(File.Exists(path))File.Delete(path);if(File.Exists(path+".tmp"))File.Delete(path+".tmp");
  }
  void OnDestroy(){if(backedUp&&!restored)Restore();}
 }
}
#endif
