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
 public sealed class KingdomSaveValidation:MonoBehaviour
 {
  [Serializable] public class Result{public string name,details;public bool passed;}
  [Serializable] public class Report{public string status="running",startedUtc,finishedUtc;public int passed,failed;public List<Result> checks=new List<Result>();}
  Report report;GameRoot game;string originalSave,originalHeroes,path;byte[] diskBackup;bool diskExisted,backedUp,restored;Mouse mouse;
  InputSettings.BackgroundBehavior background;InputSettings.EditorInputBehaviorInPlayMode editorInput;bool oldRun;
  public static void Run(){if(!Application.isPlaying||!GameRoot.Instance){Debug.LogError("Save validation requires the campaign in Play mode.");return;}new GameObject("Temporary save validation").AddComponent<KingdomSaveValidation>().StartCoroutineRunner();}
  void StartCoroutineRunner(){StartCoroutine(RunSafe());}
  void Write(){File.WriteAllText("Temp/kingdom-save-validation.json",JsonUtility.ToJson(report,true));}
  void Check(string name,bool passed,string details=""){report.checks.Add(new Result{name=name,passed=passed,details=details});if(passed)report.passed++;else report.failed++;Write();Debug.Log("KINGDOM SAVE CHECK "+name+" "+passed+" "+details);}
  IEnumerator Frames(int n=3){for(int i=0;i<n;i++)yield return null;}
  void DisableEnemies(){foreach(var e in KingdomEnemy.All)if(e)e.enabled=false;}
  IEnumerator RunSafe()
  {
   report=new Report{startedUtc=DateTime.UtcNow.ToString("O")};Write();
   var stack=new Stack<IEnumerator>();stack.Push(Body());
   while(stack.Count>0)
   {
    bool moved=false;object next=null;Exception error=null;
    try{moved=stack.Peek().MoveNext();if(moved)next=stack.Peek().Current;}catch(Exception e){error=e;}
    if(error!=null){Check("Unhandled validation exception",false,error.ToString());break;}
    if(!moved){stack.Pop();continue;}if(next is IEnumerator nested)stack.Push(nested);else yield return next;
   }
   try{Restore();Check("Original disk save restored byte for byte",diskExisted?File.Exists(path)&&File.ReadAllBytes(path).SequenceEqual(diskBackup):!File.Exists(path));}catch(Exception e){Check("Save restoration",false,e.ToString());}
   report.status=report.failed==0?"passed":"failed";report.finishedUtc=DateTime.UtcNow.ToString("O");Write();Debug.Log("KINGDOM_SAVE_VALIDATION_DONE "+report.passed+" passed "+report.failed+" failed");Destroy(gameObject);
  }
  IEnumerator Body()
  {
   game=GameRoot.Instance;path=game.SavePath;originalSave=JsonUtility.ToJson(game.save);originalHeroes=game.Player.CaptureState();diskExisted=File.Exists(path);if(diskExisted)diskBackup=File.ReadAllBytes(path);
   background=InputSystem.settings.backgroundBehavior;editorInput=InputSystem.settings.editorInputBehaviorInPlayMode;oldRun=Application.runInBackground;backedUp=true;
   InputSystem.settings.backgroundBehavior=InputSettings.BackgroundBehavior.IgnoreFocus;InputSystem.settings.editorInputBehaviorInPlayMode=InputSettings.EditorInputBehaviorInPlayMode.AllDeviceInputAlwaysGoesToGameView;Application.runInBackground=true;
   mouse=InputSystem.AddDevice<Mouse>("Kingdom Save Validation Mouse");InputSystem.QueueStateEvent(mouse,new MouseState());
   game.NewGame();game.CloseMenus();DisableEnemies();game.save.coins=1000;yield return Frames(6);var p=game.Player;p.ResetForRetry();p.SwitchHero(0);p.TakeDamage(17);
   float injured=p.Health;Vector3 cp=new Vector3(0,.12f,1.2f);game.Checkpoint(cp);
   Check("Checkpoint saves without healing",Mathf.Approximately(p.Health,injured)&&game.save.hasCheckpoint&&Vector3.Distance(game.save.checkpoint,cp)<.001f);
   int startCoins=game.Coins;for(int i=0;i<4;i++)game.Upgrade(0,1);
   Check("Health purchases preserve current health and cap at three",p.Health==injured&&p.States[0].HealthLevel==3&&p.MaxHealth==260,"health="+p.Health+", max="+p.MaxHealth);
   Check("Only successful purchases deduct crowns",game.Coins==startCoins-30-55-80,"remaining="+game.Coins);
   for(int i=0;i<4;i++){game.Upgrade(1,0);game.Upgrade(2,2);}
   Check("Movement and weapon upgrades are capped",p.States[1].SpeedLevel==3&&p.States[2].WeaponLevel==3);
   int beforeReward=game.Coins;game.AddCoins(35,"validation.unique");game.AddCoins(35,"validation.unique");
   Check("Unique reward is granted once",game.Coins==beforeReward+35);
   game.AddJournal("validation.record","A saved observation.","一条已保存的观察。");game.AddJournal("validation.record","Duplicate","重复");Check("Journal records deduplicate",game.save.journal.Count(j=>j.id=="validation.record")==1);
   var growth=UnityEngine.Object.FindObjectsByType<KingdomGrowth>(FindObjectsSortMode.None).FirstOrDefault(x=>!x.Ladder);Check("Workshop has a persistable bridge",growth!=null);string bridgeId=growth?growth.Id:"validation.bridge";game.SetFlag(bridgeId);
   p.States[1].Cooldown=6;p.Teleport(cp);game.Checkpoint(cp);int savedCoins=game.Coins;string savedHeroes=p.CaptureState();
   game.SetFlag(bridgeId,false);game.save.coins=1;p.States[0].Health=1;p.Teleport(new Vector3(5,.12f,3));
   game.ContinueGame();DisableEnemies();p=game.Player;yield return Frames(3);
   Check("Continue restores health and purchases",Mathf.Abs(p.States[0].Health-injured)<.001f&&p.States[0].HealthLevel==3&&p.States[1].SpeedLevel==3&&p.States[2].WeaponLevel==3);
   Check("Continue restores cooldown rather than resetting",p.States[1].Cooldown>5&&p.States[1].Cooldown<=6,"remaining="+p.States[1].Cooldown);
   Check("Continue restores checkpoint position",HeroController.HorizontalDistance(p.transform.position,cp)<.05f&&Mathf.Abs(p.transform.position.y-cp.y)<.3f,"position="+p.transform.position);
   growth=UnityEngine.Object.FindObjectsByType<KingdomGrowth>(FindObjectsSortMode.None).FirstOrDefault(x=>x.Id==bridgeId);
   Check("Continue reconstructs the solved bridge and collision",game.HasFlag(bridgeId)&&growth&&growth.Built&&growth.Structure.activeInHierarchy&&growth.Structure.GetComponentsInChildren<Collider>().Any(c=>c.enabled));
   Check("Continue restores coins and journal",game.Coins==savedCoins&&game.save.journal.Any(j=>j.id=="validation.record"));
   p.TakeDamage(9999);Check("Fatal damage opens paused death menu",game.Dead&&game.Menu=="death"&&Time.timeScale==0);
   game.OpenMenu("journal");game.CloseMenus();Check("Leaving journal cannot revive a dead player",game.Dead&&game.Menu=="death"&&Time.timeScale==0);
   game.OpenMenu("pause");game.CloseMenus();Check("Closing pause cannot bypass death",game.Dead&&game.Menu=="death"&&Time.timeScale==0);
   game.Retry();DisableEnemies();p=game.Player;yield return Frames(3);
   Check("Retry explicitly refills all forms",!game.Dead&&p.States.All(s=>Mathf.Approximately(s.Health,s.MaxHealth)));
   Check("Retry preserves purchases and unique rewards",p.States[0].HealthLevel==3&&p.States[1].SpeedLevel==3&&p.States[2].WeaponLevel==3&&game.Coins==savedCoins&&game.HasFlag("reward.validation.unique"));
   game.AddCoins(35,"validation.unique");Check("Retry cannot duplicate unique reward",game.Coins==savedCoins);
   Check("Retry preserves bridge route and journal",game.HasFlag(bridgeId)&&game.save.journal.Any(j=>j.id=="validation.record"));
   p.SwitchHero(1);p.UseAbility();p.SwitchHero(4);p.UseAbility();yield return Frames(2);
   float light=p.LightRemaining,phase=p.PhaseRemaining,cd=p.States[1].Cooldown,worldTime=Time.time;Vector3 position=p.transform.position;game.OpenRoster();yield return new WaitForSecondsRealtime(.35f);
   Check("Pause freezes world time and player motion",Time.time==worldTime&&Vector3.Distance(position,p.transform.position)<.001f);
   Check("Pause freezes cooldown and persistent abilities",p.States[1].Cooldown==cd&&p.LightRemaining==light&&p.PhaseRemaining==phase);
   game.CloseMenus();yield return new WaitForSeconds(.2f);Check("Closing menu resumes durations without refreshing",p.LightRemaining<light&&p.LightRemaining>light-.5f&&p.PhaseRemaining<phase&&p.PhaseRemaining>phase-.5f);
   p.ResetForRetry();p.SwitchHero(0);yield return new WaitForSecondsRealtime(.15f);
   for(int i=0;i<3;i++)
   {
    Vector2 aim=Camera.main.WorldToScreenPoint(p.transform.position+Vector3.forward*4);InputSystem.QueueStateEvent(mouse,new MouseState{position=aim}.WithButton(MouseButton.Left));
    yield return new WaitForSeconds(.32f);Check("Charge loop starts "+i,p.IsCharging&&UnityEngine.Object.FindObjectsByType<AudioSource>(FindObjectsSortMode.None).Any(a=>a.name=="Ability loop charge"));
    game.OpenRoster();InputSystem.QueueStateEvent(mouse,new MouseState{position=aim});yield return new WaitForSecondsRealtime(.16f);
    Check("Menu cancels charge without orphan audio "+i,!p.IsCharging&&!UnityEngine.Object.FindObjectsByType<AudioSource>(FindObjectsSortMode.None).Any(a=>a.name=="Ability loop charge"));game.CloseMenus();yield return Frames(2);
   }
   Check("Canceled charges produce no projectiles",!UnityEngine.Object.FindObjectsByType<KingdomProjectile>(FindObjectsSortMode.None).Any());
  }
  void Restore()
  {
   if(!backedUp||restored)return;restored=true;
   if(mouse!=null&&mouse.added)InputSystem.RemoveDevice(mouse);mouse=null;
   InputSystem.settings.backgroundBehavior=background;InputSystem.settings.editorInputBehaviorInPlayMode=editorInput;Application.runInBackground=oldRun;
   if(game)
   {
    if(game.Dead)game.Retry();game.save=JsonUtility.FromJson<KingdomSave>(originalSave);game.LoadChapter(game.save.chapter,false);game.Player.RestoreState(originalHeroes,false);game.OpenMenu("title");
   }
   if(diskExisted){Directory.CreateDirectory(Path.GetDirectoryName(path));File.WriteAllBytes(path,diskBackup);}else if(File.Exists(path))File.Delete(path);
   if(File.Exists(path+".tmp"))File.Delete(path+".tmp");
  }
  void OnDestroy(){if(backedUp&&!restored)Restore();}
 }
}
#endif
