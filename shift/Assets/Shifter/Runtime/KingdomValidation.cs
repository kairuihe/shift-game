#if UNITY_EDITOR
using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
namespace LostKingdom.Editor
{
 public sealed class KingdomValidation:MonoBehaviour
 {
  [Serializable] public class CheckResult{public string name,details;public bool passed;}
  [Serializable] public class Report{public string status="running",startedUtc,finishedUtc;public int passed,failed;public List<CheckResult> checks=new List<CheckResult>();}
  Report report;GameRoot g;HeroController p;Keyboard kb;GameObject floor;bool oldRun;InputSettings.BackgroundBehavior background;InputSettings.EditorInputBehaviorInPlayMode editorInput;
  const string Pending="Kingdom.Validation";
  [InitializeOnLoadMethod] static void Install(){EditorApplication.playModeStateChanged-=Changed;EditorApplication.playModeStateChanged+=Changed;}
  static void Changed(PlayModeStateChange s){if(s==PlayModeStateChange.EnteredPlayMode&&SessionState.GetBool(Pending,false)){SessionState.SetBool(Pending,false);EditorApplication.delayCall+=StartTests;}}
  [MenuItem("SHIFTER/Validate Player and Combat")]
  public static void Run(){if(EditorApplication.isPlaying)StartTests();else{SessionState.SetBool(Pending,true);EditorApplication.isPlaying=true;}}
  static void StartTests(){var o=new GameObject("Temporary validation harness");o.AddComponent<KingdomValidation>().StartCoroutine(o.GetComponent<KingdomValidation>().Execute());}
  void Check(string name,bool ok,string details=""){report.checks.Add(new CheckResult{name=name,passed=ok,details=details});if(ok)report.passed++;else report.failed++;Write();Debug.Log("KINGDOM CHECK "+name+" "+ok+" "+details);}
  void Write(){File.WriteAllText("Temp/kingdom-validation.json",JsonUtility.ToJson(report,true));}
  void Keys(params Key[] keys){InputSystem.QueueStateEvent(kb,new KeyboardState(keys));}
  IEnumerator Frames(int n=3){for(int i=0;i<n;i++)yield return null;}
  IEnumerator Execute()
  {
   report=new Report{startedUtc=DateTime.UtcNow.ToString("O")};Write();yield return Frames(4);g=GameRoot.Instance;p=g?g.Player:null;
   Check("Game bootstraps",g&&p);if(!g||!p)yield break;g.CloseMenus();
   foreach(var e in KingdomEnemy.All)if(e)e.enabled=false;
   floor=GameObject.CreatePrimitive(PrimitiveType.Cube);floor.name="Temporary test floor";floor.transform.position=new Vector3(50,-.5f,0);floor.transform.localScale=new Vector3(35,1,35);
   p.Teleport(new Vector3(50,.12f,0));p.ResetForRetry();
   background=InputSystem.settings.backgroundBehavior;editorInput=InputSystem.settings.editorInputBehaviorInPlayMode;oldRun=Application.runInBackground;
   InputSystem.settings.backgroundBehavior=InputSettings.BackgroundBehavior.IgnoreFocus;InputSystem.settings.editorInputBehaviorInPlayMode=InputSettings.EditorInputBehaviorInPlayMode.AllDeviceInputAlwaysGoesToGameView;Application.runInBackground=true;
   kb=InputSystem.AddDevice<Keyboard>("Kingdom Validation Keyboard");yield return Frames(6);
   Check("SHIFT names",string.Join(",",Array.ConvertAll(p.Tuning,x=>x.Name))=="Stone,Halo,Iris,Flora,Trace");
   float[] hp={200,100,120,85,80};bool values=true;for(int i=0;i<5;i++)values&=Mathf.Approximately(p.States[i].MaxHealth,hp[i]);Check("Independent initial vitality",values);
   Check("35 degree orthographic view",Camera.main&&Camera.main.orthographic&&Mathf.Abs(Mathf.DeltaAngle(Camera.main.transform.eulerAngles.x,35))<.1f&&Mathf.Abs(Mathf.DeltaAngle(Camera.main.transform.eulerAngles.y,0))<.1f);
   Vector3 start=p.transform.position;Keys(Key.W);yield return new WaitForSeconds(.25f);Vector3 movingVelocity=p.Velocity;bool wasCharging=p.IsCharging;bool keyHeld=kb.wKey.isPressed;string activeKeyboard=Keyboard.current!=null?Keyboard.current.name:"none";Keys();yield return Frames();Check("W moves north without lateral drift",p.transform.position.z>start.z+.5f&&Mathf.Abs(p.transform.position.x-start.x)<.05f,"start="+start+", end="+p.transform.position+", velocity="+movingVelocity+", W="+keyHeld+", keyboard="+activeKeyboard+", speed="+p.MoveSpeed+", charging="+wasCharging+", scale="+Time.timeScale);
   Keys(Key.Space,Key.W);yield return Frames(2);Keys(Key.W);Vector3 velocity=p.Velocity,position=p.transform.position;p.SwitchHero(4);Check("Air switch preserves velocity and position",velocity.y>0&&Vector3.Distance(velocity,p.Velocity)<.001f&&Vector3.Distance(position,p.transform.position)<.001f);
   Keys();yield return new WaitForSeconds(.9f);p.Teleport(new Vector3(50,.12f,0));p.SwitchHero(0);
   Keys(Key.LeftShift);yield return new WaitForSecondsRealtime(.1f);Keys();yield return Frames();Check("Tap Shift selects next form",p.CurrentIndex==1);
   Keys(Key.LeftShift);yield return new WaitForSecondsRealtime(.38f);Check("Hold Shift pauses roster",g.Paused&&Time.timeScale==0);Keys();yield return Frames();g.CloseMenus();
   p.TakeDamage(12);float injured=p.Health;p.States[1].Cooldown=5;p.SwitchHero(2);yield return new WaitForSeconds(.2f);p.SwitchHero(1);Check("Switch preserves health and cooldown",p.Health==injured&&p.States[1].Cooldown<5&&p.States[1].Cooldown>4);
   p.Upgrade(1,1);Check("Health upgrade does not heal",p.Health==injured&&p.MaxHealth==120);
   string saved=p.CaptureState();p.States[1].Health=1;p.RestoreState(saved,false);Check("Hero state serialization restores independent health",p.States[1].Health==injured);
   yield return new WaitForSeconds(2);Check("No passive regeneration",p.States[1].Health==injured);
   p.ResetForRetry();p.SwitchHero(1);p.UseAbility();float light=p.LightRemaining;p.SwitchHero(0);yield return new WaitForSeconds(.15f);Check("Halo light persists across switch",p.LightRemaining>9&&p.LightRemaining<light);
   p.ResetForRetry();p.SwitchHero(4);p.UseAbility();float phase=p.PhaseRemaining;p.SwitchHero(0);yield return new WaitForSeconds(.15f);Check("Trace phase persists and blocks attacks",p.PhaseRemaining>2.5f&&p.PhaseRemaining<phase&&!p.Attack());
   p.ResetForRetry();p.Teleport(new Vector3(50,.12f,0));p.SwitchHero(0);p.AimDirection=Vector3.forward;
   var enemy=KingdomEnemy.Create("test.damage",new Vector3(50,0,2),EnemyKind.Chaser);enemy.enabled=false;enemy.Health=enemy.MaxHealth=1000;float before=enemy.Health;
   bool committed=p.Attack(false);p.SwitchHero(2);bool extra=p.Attack(false);yield return new WaitForSeconds(.46f);Check("Committed Stone hit survives switch; recovery blocks exploit",committed&&!extra&&Mathf.Abs(before-enemy.Health-55)<.01f,"damage="+(before-enemy.Health));
   yield return new WaitForSeconds(.5f);p.SwitchHero(0);before=enemy.Health;p.AimDirection=Vector3.forward;p.Attack(true,1);yield return new WaitForSeconds(.8f);Check("Stone full shockwave hits once for 100",Mathf.Abs(before-enemy.Health-100)<.01f,"damage="+(before-enemy.Health));
   yield return new WaitForSeconds(.2f);p.SwitchHero(2);before=enemy.Health;p.AimDirection=Vector3.forward;p.Attack(true,1);yield return new WaitForSeconds(.3f);Check("Iris charged strike does 45 and freezes",Mathf.Abs(before-enemy.Health-45)<.01f&&enemy.IsFrozen);
   yield return new WaitForSeconds(.7f);p.ResetForRetry();p.SwitchHero(2);p.AimDirection=Vector3.forward;before=enemy.Health;p.UseAbility();Check("Iris E deals 25 without refreshing immunity",Mathf.Abs(before-enemy.Health-25)<.01f&&p.States[2].Cooldown>7);
   yield return new WaitForSeconds(1.8f);p.ResetForRetry();p.SwitchHero(1);p.AimDirection=Vector3.forward;before=enemy.Health;p.Attack(true,1);yield return new WaitForSeconds(.7f);Check("Halo nova deals 65 once",Mathf.Abs(before-enemy.Health-65)<.01f,"damage="+(before-enemy.Health));
   yield return new WaitForSeconds(.4f);p.ResetForRetry();p.SwitchHero(4);p.AimDirection=Vector3.forward;before=enemy.Health;p.Attack(false);yield return new WaitForSeconds(1.5f);Check("Trace outbound and return each hit once",Mathf.Abs(before-enemy.Health-36)<.01f&&!p.TraceWeaponAway,"damage="+(before-enemy.Health));
   var boss=KingdomEnemy.Create("test.boss",new Vector3(57,0,2),EnemyKind.Veylan);boss.enabled=false;boss.ApplyControl(ControlKind.Freeze,10);Check("Boss cannot be frozen",!boss.IsFrozen);
   enemy.ApplyControl(ControlKind.Freeze,.1f);yield return new WaitForSeconds(.2f);bool ended=!enemy.IsFrozen;enemy.ApplyControl(ControlKind.Freeze,2);Check("Freeze ends and same-control immunity applies",ended&&!enemy.IsFrozen);
   Destroy(enemy.gameObject);Destroy(boss.gameObject);yield return Frames();p.ResetForRetry();p.SwitchHero(0);p.Teleport(new Vector3(50,.12f,0));
   var attacker=KingdomEnemy.Create("test.telegraph",new Vector3(50,0,1.8f),EnemyKind.Chaser);float deadline=Time.time+4;
   while(!attacker.IsTelegraphing&&Time.time<deadline)yield return null;
   Check("Enemy warns before melee",attacker.IsTelegraphing);float safeHealth=p.Health;p.Teleport(new Vector3(54,.12f,0));yield return new WaitForSeconds(.8f);
   Check("Committed melee can be dodged",p.Health==safeHealth);
   attacker.Hit(new DamageInfo(10000,p.transform.position,0));Check("Dead enemy disables damage collider",!attacker.IsAlive&&!attacker.GetComponent<Collider>().enabled);Destroy(attacker.gameObject);
   p.ResetForRetry();p.Teleport(KingdomWorld.SpawnPoint);Keys();Cleanup();
   report.status=report.failed==0?"passed":"failed";report.finishedUtc=DateTime.UtcNow.ToString("O");Write();Debug.Log("KINGDOM_VALIDATION_DONE "+report.passed+" passed "+report.failed+" failed");g.OpenMenu("title");
  }
  void Cleanup(){if(kb!=null&&kb.added)InputSystem.RemoveDevice(kb);kb=null;InputSystem.settings.backgroundBehavior=background;InputSystem.settings.editorInputBehaviorInPlayMode=editorInput;Application.runInBackground=oldRun;if(floor)Destroy(floor);}
  void OnDestroy(){if(kb!=null)Cleanup();}
 }
}
#endif
