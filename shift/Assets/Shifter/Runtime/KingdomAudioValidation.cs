#if UNITY_EDITOR
using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
namespace LostKingdom.Editor
{
 public sealed class KingdomAudioValidation:MonoBehaviour
 {
  [Serializable] public class Result{public string name,details;public bool passed;}
  [Serializable] public class Report{public string status="running",startedUtc,finishedUtc;public int passed,failed;public List<Result> checks=new List<Result>();}
  Report report;GameRoot g;KingdomAudio audio;KingdomAudioMap map;string originalState,originalHeroes,path;byte[] disk;bool existed,backedUp,restored;float master,musicVolume,effectsVolume;Mouse mouse;
  InputSettings.BackgroundBehavior background;InputSettings.EditorInputBehaviorInPlayMode editorInput;
  T Read<T>(string name)=>(T)typeof(KingdomAudio).GetField(name,BindingFlags.Instance|BindingFlags.NonPublic).GetValue(audio);
  public static void Run(){if(!Application.isPlaying||!GameRoot.Instance){Debug.LogError("Audio validation requires campaign Play mode.");return;}var h=new GameObject("Temporary audio validation").AddComponent<KingdomAudioValidation>();h.StartCoroutine(h.Execute());}
  void Check(string name,bool ok,string details=""){report.checks.Add(new Result{name=name,passed=ok,details=details});if(ok)report.passed++;else report.failed++;Write();Debug.Log("KINGDOM AUDIO CHECK "+name+" "+ok+" "+details);}
  void Write(){File.WriteAllText("Temp/kingdom-audio-validation.json",JsonUtility.ToJson(report,true));}
  IEnumerator Frames(int n=3){for(int i=0;i<n;i++)yield return null;}
  void DisableEnemies(){foreach(var e in KingdomEnemy.All)if(e)e.enabled=false;}
  IEnumerator State(KingdomMusicState expected,float timeout=4)
  {float end=Time.realtimeSinceStartup+timeout;while(audio.MusicState!=expected&&Time.realtimeSinceStartup<end)yield return null;Check("Actual music state: "+expected,audio.MusicState==expected,"actual="+audio.MusicState);}
  IEnumerator Execute()
  {
   report=new Report{startedUtc=DateTime.UtcNow.ToString("O")};Write();var stack=new Stack<IEnumerator>();stack.Push(Body());
   while(stack.Count>0){bool more=false;object next=null;Exception error=null;try{more=stack.Peek().MoveNext();if(more)next=stack.Peek().Current;}catch(Exception e){error=e;}if(error!=null){Check("Audio validation exception",false,error.ToString());break;}if(!more){stack.Pop();continue;}if(next is IEnumerator routine)stack.Push(routine);else yield return next;}
   try{Restore();Check("Original disk save restored",existed?File.Exists(path)&&File.ReadAllBytes(path).SequenceEqual(disk):!File.Exists(path));}catch(Exception e){Check("Restore original state",false,e.ToString());}
   report.status=report.failed==0?"passed":"failed";report.finishedUtc=DateTime.UtcNow.ToString("O");Write();Debug.Log("KINGDOM_AUDIO_VALIDATION_DONE "+report.passed+" passed "+report.failed+" failed");Destroy(gameObject);
  }
  IEnumerator Body()
  {
   g=GameRoot.Instance;audio=g.GetComponent<KingdomAudio>();originalState=JsonUtility.ToJson(g.save);originalHeroes=g.Player.CaptureState();path=g.SavePath;existed=File.Exists(path);if(existed)disk=File.ReadAllBytes(path);
   master=g.MasterVolume;musicVolume=g.MusicVolume;effectsVolume=g.EffectsVolume;background=InputSystem.settings.backgroundBehavior;editorInput=InputSystem.settings.editorInputBehaviorInPlayMode;backedUp=true;
   InputSystem.settings.backgroundBehavior=InputSettings.BackgroundBehavior.IgnoreFocus;InputSystem.settings.editorInputBehaviorInPlayMode=InputSettings.EditorInputBehaviorInPlayMode.AllDeviceInputAlwaysGoesToGameView;
   mouse=InputSystem.AddDevice<Mouse>("Kingdom Audio Validation Mouse");InputSystem.QueueStateEvent(mouse,new MouseState());
   g.NewGame();g.CloseMenus();DisableEnemies();map=Read<KingdomAudioMap>("map");yield return State(KingdomMusicState.Exploration);yield return new WaitForSecondsRealtime(map.crossfadeSeconds+.1f);
   var tracks=Read<AudioClip[]>("musicClips");var env=Read<AudioClip[]>("ambienceClips");Check("Five different music resources loaded",tracks.Length==5&&tracks.All(c=>c&&c.samples>10000)&&tracks.Distinct().Count()==5,string.Join(",",tracks.Select(c=>c?c.name:"MISSING")));
   Check("Six chapter environment resources loaded",env.Length==6&&env.All(c=>c&&c.samples>10000)&&env.Distinct().Count()==6,string.Join(",",env.Select(c=>c?c.name:"MISSING")));
   g.MasterVolume=.43f;g.MusicVolume=.27f;g.EffectsVolume=.37f;yield return Frames();var mus=Read<AudioSource[]>("music");var amb=Read<AudioSource[]>("ambience");
   Check("Master volume follows settings",Mathf.Abs(AudioListener.volume-.43f)<.001f);
   Check("Music volume follows its independent mixer",Mathf.Abs(mus[Read<int>("musicSlot")].volume-.27f*map.musicGain)<.005f);
   Check("Ambience follows effects volume",Mathf.Abs(amb[Read<int>("ambienceSlot")].volume-.37f*map.ambienceGain)<.005f);
   KingdomAudio.Play("validation_mix_hit",g.Player.transform.position,1);yield return Frames(1);var voice=audio.GetComponentsInChildren<AudioSource>().FirstOrDefault(a=>a.clip&&a.clip.name.Contains("validation_mix_hit"));Check("Event volume follows effects mixer",voice&&Mathf.Abs(voice.volume-.37f*map.effectsGain)<.005f);
   var sustain=KingdomAudio.StartLoop("validation_sustain",g.Player.transform.position,3);yield return new WaitForSecondsRealtime(.13f);Check("Loop volume follows effects mixer",sustain&&Mathf.Abs(sustain.volume-.37f*map.loopGain)<.005f);KingdomAudio.StopLoop(sustain);yield return new WaitForSecondsRealtime(.13f);
   var samples=new List<float[]>();for(int i=0;i<5;i++){KingdomAudio.Play("validation_element",g.Player.transform.position,i);var source=audio.GetComponentsInChildren<AudioSource>().FirstOrDefault(a=>a.clip&&a.clip.name.StartsWith("Original Kingdom synthesis validation_element"+i));float[] values=new float[512];if(source)source.clip.GetData(values,0);samples.Add(values);}
   bool distinct=true;for(int i=1;i<5;i++)distinct&=!samples[0].SequenceEqual(samples[i]);Check("Five elemental events have distinct waveforms",distinct);
   g.OpenMenu("dialogue");yield return State(KingdomMusicState.Story);yield return new WaitForSecondsRealtime(.3f);Check("Music crossfade has two nonzero channels",mus.All(a=>a.volume>0)&&Read<float>("musicBlend")>0&&Read<float>("musicBlend")<1);
   Check("Story score can play over paused dialogue",AudioListener.pause&&mus[Read<int>("musicSlot")].ignoreListenerPause&&!Read<bool>("musicPaused"));
   g.OpenMenu("pause");yield return Frames();float pauseTime=mus[Read<int>("musicSlot")].time;yield return new WaitForSecondsRealtime(.2f);Check("Explicit pause freezes score and world audio",AudioListener.pause&&Read<bool>("musicPaused")&&Mathf.Abs(mus[Read<int>("musicSlot")].time-pauseTime)<.03f);
   g.CloseMenus();yield return State(KingdomMusicState.Exploration);yield return Frames();Check("Resume releases world audio pause",!AudioListener.pause&&!Read<bool>("musicPaused"));
   Vector3 origin=g.Player.transform.position;Vector3 enemyPos=origin+Vector3.right*5.5f;foreach(var direction in new[]{Vector3.right,Vector3.left,Vector3.forward,Vector3.back})if(KingdomCombat.Clear(origin+Vector3.up,origin+direction*5.5f+Vector3.up,g.Player.transform,null)){enemyPos=origin+direction*5.5f;break;}
   var threat=KingdomEnemy.Create("audio.validation.threat",enemyPos,EnemyKind.Thorn);yield return State(KingdomMusicState.Combat);threat.enabled=false;float combatEnded=Time.unscaledTime;yield return new WaitForSecondsRealtime(1);Check("Short threat loss retains combat music",audio.MusicState==KingdomMusicState.Combat);yield return new WaitForSecondsRealtime(map.combatExitDelay+.2f);yield return State(KingdomMusicState.Exploration,1);Check("Combat exit respects configured hysteresis",Time.unscaledTime-combatEnded>=map.combatExitDelay);Destroy(threat.gameObject);
   g.Player.TakeDamage(g.Player.Health-g.Player.MaxHealth*.2f);yield return State(KingdomMusicState.Tension);g.Player.ResetForRetry();yield return State(KingdomMusicState.Exploration);
   var boss=KingdomEnemy.Create("audio.validation.boss",g.Player.transform.position+Vector3.forward*9,EnemyKind.Veylan);yield return State(KingdomMusicState.Boss,1);boss.enabled=false;Destroy(boss.gameObject);KingdomAudio.StopAllLoops();
   for(int chapter=0;chapter<6;chapter++)
   {
    g.save.hasCheckpoint=false;g.LoadChapter(chapter,true);DisableEnemies();yield return Frames(3);int slot=Read<int>("ambienceSlot");Check("Chapter "+chapter+" selects its own environment",Read<int>("chapter")==chapter&&amb[slot].clip==env[chapter]);
   }
   g.save.hasCheckpoint=false;g.LoadChapter(0,true);DisableEnemies();g.Player.ResetForRetry();KingdomAudio.StopAllLoops();yield return new WaitForSecondsRealtime(.15f);
   for(int i=0;i<map.maxVoices+12;i++)KingdomAudio.Play("validation_pool_hit_"+i,g.Player.transform.position,i%5);yield return Frames(1);
   var voices=audio.GetComponentsInChildren<AudioSource>().Where(a=>a.name.StartsWith("Sound voice ")).ToArray();Check("Burst of events cannot grow the voice pool",voices.Length==audio.VoiceLimit&&voices.Length==map.maxVoices);
   KingdomAudio.Play("validation_priority_warning",g.Player.transform.position);yield return Frames(1);Check("Warning survives saturated lower priority voices",voices.Any(a=>a.clip&&a.clip.name.Contains("validation_priority_warning")));
   var sources=new List<AudioSource>();for(int i=0;i<map.maxLoops+5;i++){var loop=KingdomAudio.StartLoop("validation_bound_"+i,g.Player.transform.position,i%5);if(loop)sources.Add(loop);}Check("Sustained sources respect concurrency cap",audio.ActiveLoopCount==map.maxLoops&&sources.Count==map.maxLoops);foreach(var loop in sources)KingdomAudio.StopLoop(loop);yield return new WaitForSecondsRealtime(.15f);Check("Canceled sustained sources are removed",audio.ActiveLoopCount==0);
   Vector2 aim=Camera.main.WorldToScreenPoint(g.Player.transform.position+Vector3.forward*4);InputSystem.QueueStateEvent(mouse,new MouseState{position=aim}.WithButton(MouseButton.Left));yield return new WaitForSeconds(.33f);Check("Production charge creates exactly one loop",g.Player.IsCharging&&audio.ActiveLoopCount==1);
   g.OpenRoster();InputSystem.QueueStateEvent(mouse,new MouseState{position=aim});yield return new WaitForSecondsRealtime(.16f);Check("Charge cancellation cleans audio while paused",!g.Player.IsCharging&&audio.ActiveLoopCount==0);g.CloseMenus();
  }
  void Restore()
  {
   if(!backedUp||restored)return;restored=true;if(mouse!=null&&mouse.added)InputSystem.RemoveDevice(mouse);mouse=null;InputSystem.settings.backgroundBehavior=background;InputSystem.settings.editorInputBehaviorInPlayMode=editorInput;
   if(g){if(g.Dead)g.Retry();KingdomAudio.StopAllLoops();g.save=JsonUtility.FromJson<KingdomSave>(originalState);g.LoadChapter(g.save.chapter,false);g.Player.RestoreState(originalHeroes,false);g.MasterVolume=master;g.MusicVolume=musicVolume;g.EffectsVolume=effectsVolume;g.OpenMenu("title");}
   if(existed)File.WriteAllBytes(path,disk);else if(File.Exists(path))File.Delete(path);if(File.Exists(path+".tmp"))File.Delete(path+".tmp");
  }
  void OnDestroy(){if(backedUp&&!restored)Restore();}
 }
}
#endif
