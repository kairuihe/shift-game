using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using UnityEngine;
using UnityEngine.InputSystem;
namespace LostKingdom {
[Serializable] public class JournalEntry { public string id,en,zh; }
[Serializable] public class NumberEntry { public string id; public float value; }
[Serializable] public class KingdomSave {
 public int chapter,coins; public bool completed,hasCheckpoint; public Vector3 checkpoint;
 public string heroes; public List<string> flags=new List<string>(); public List<NumberEntry> numbers=new List<NumberEntry>(); public List<JournalEntry> journal=new List<JournalEntry>();
}
public class GameRoot:MonoBehaviour {
 public static GameRoot Instance {get;private set;} public static GameRoot I=>Instance;
 public HeroController Player {get;private set;} public int Chapter=>save.chapter; public int Coins=>save.coins;
 public bool Chinese; public bool Dead {get;private set;} public bool Completed=>save.completed;
 public bool Paused=>Menu!=""; public string Menu="language"; public string SettingsReturn="title"; public float Shake=0.5f,MasterVolume=.7f,MusicVolume=.35f,EffectsVolume=.8f;
 public KingdomSave save=new KingdomSave(); public string Notice=""; public float NoticeUntil;
 public string SceneEn="",SceneZh="",SpeakerEn="",SpeakerZh=""; public int HintTier;
 Transform world; bool loading; string returnMenu="pause";
 public string SavePath=>Path.Combine(Application.persistentDataPath,"shifter_lost_kingdom_v1.json");
 public string T(string en,string zh)=>Chinese?zh:en;
 void Awake(){Instance=this;Application.runInBackground=true;QualitySettings.vSyncCount=1;Application.targetFrameRate=60;Chinese=PlayerPrefs.GetInt("Kingdom.Language",0)==1;gameObject.AddComponent<KingdomUI>();gameObject.AddComponent<KingdomAudio>();}
 void Start(){LoadChapter(0,false);Menu="language";SetPause();}
 void Update(){
  if(Keyboard.current==null)return;
  var keyboard=Keyboard.current;
  if(Menu=="language"){if(keyboard.digit1Key.wasPressedThisFrame||keyboard.enterKey.wasPressedThisFrame)ChooseLanguage(false);if(keyboard.digit2Key.wasPressedThisFrame)ChooseLanguage(true);return;}
  if(Menu=="title"){if(keyboard.nKey.wasPressedThisFrame)NewGame();else if(keyboard.cKey.wasPressedThisFrame&&File.Exists(SavePath))ContinueGame();else if(keyboard.lKey.wasPressedThisFrame)OpenMenu("language");return;}
  if(Menu=="dialogue"&&(keyboard.enterKey.wasPressedThisFrame||keyboard.spaceKey.wasPressedThisFrame)){CloseMenus();return;}
  if(Keyboard.current.escapeKey.wasPressedThisFrame){if(Menu=="dialogue"){CloseMenus();}else if(Menu==""||Menu=="pause"){if(Menu=="")OpenMenu("pause");else CloseMenus();}else if(Menu!="language"&&Menu!="title"&&Menu!="death"&&Menu!="ending")OpenMenu("pause");}
  if(Keyboard.current.jKey.wasPressedThisFrame && !Dead){if(Menu=="journal")CloseMenus();else if(Menu=="")OpenMenu("journal");}
  if(Keyboard.current.hKey.wasPressedThisFrame&&Menu=="")RequestHint();
 }
 public void ChooseLanguage(bool chinese){Chinese=chinese;PlayerPrefs.SetInt("Kingdom.Language",chinese?1:0);OpenMenu("title");}
 public void NewGame(){save=new KingdomSave();Dead=false;HintTier=0;LoadChapter(0,true);ShowScene("A mark among the ashes","余烬中的印记","Repairer's apprentice","修复师学徒","The royal workshop is silent. Your mentor is gone. A mark burns on your palm: five builders, one unfinished kingdom. Follow the maintenance records to restore the exit.\n\nMove with WASD; jump with SPACE. F reads records and operates devices. Tap SHIFT to change form; hold it to study the five builders.","王室修复所一片死寂，导师已经失踪。掌心灼热的印记连接着五位建造者，以及一个尚未修复的王国。沿维修记录恢复出口。\n\nWASD移动，空格跳跃，F读取记录和操作机关。短按Shift切换形态，长按查看五位建造者。", "prologue");Save();}
 public void ContinueGame(){try {save=JsonUtility.FromJson<KingdomSave>(File.ReadAllText(SavePath));Dead=false;LoadChapter(save.chapter,false);if(save.completed)OpenMenu("ending");else CloseMenus();}catch(Exception e){Notify("Save could not be read: "+e.Message,"存档读取失败："+e.Message);}}
 public void LoadChapter(int chapter,bool fresh){
  if(loading)return;loading=true;Time.timeScale=1;
  KingdomCombat.ClearTransient();KingdomAudio.StopAllLoops();if(Player)DestroyImmediate(Player.gameObject);if(world)DestroyImmediate(world.gameObject);
  save.chapter=Mathf.Clamp(chapter,0,5);world=new GameObject("Kingdom chapter "+save.chapter).transform;
  KingdomWorld.Build(save.chapter,world);
  var go=new GameObject("Shifter");Player=go.AddComponent<HeroController>();Player.Initialize(this);
  var cam=Camera.main;if(!cam){var cg=new GameObject("Kingdom Camera");cg.tag="MainCamera";cam=cg.AddComponent<Camera>();cg.AddComponent<AudioListener>();}var follow=cam.GetComponent<KingdomCamera>();if(!follow)follow=cam.gameObject.AddComponent<KingdomCamera>();follow.Target=Player.transform;
  if(!string.IsNullOrEmpty(save.heroes))Player.RestoreState(save.heroes,false);
  Player.Teleport(!fresh&&save.hasCheckpoint?save.checkpoint:KingdomWorld.SpawnPoint);
  if(fresh){save.checkpoint=KingdomWorld.SpawnPoint;save.hasCheckpoint=true;}
  loading=false;HintTier=0;CloseMenus();
 }
 public bool HasFlag(string id)=>save.flags.Contains(id);
 public void SetFlag(string id,bool value=true){if(value){if(!save.flags.Contains(id))save.flags.Add(id);}else save.flags.Remove(id);}
 public float GetNumber(string id,float defaultValue=0){var n=save.numbers.Find(x=>x.id==id);return n==null?defaultValue:n.value;}
 public void SetNumber(string id,float value){var n=save.numbers.Find(x=>x.id==id);if(n==null)save.numbers.Add(new NumberEntry{id=id,value=value});else n.value=value;}
 public void AddJournal(string id,string en,string zh){if(save.journal.Exists(x=>x.id==id))return;save.journal.Add(new JournalEntry{id=id,en=en,zh=zh});Notify("Journal updated · J","日志已更新 · J");KingdomAudio.Play("clue",Player?Player.transform.position:Vector3.zero);}
 public void Journal(string id,string en,string zh)=>AddJournal(id,en,zh);
 public void AddCoins(int amount,string uniqueId=null){if(uniqueId!=null&&HasFlag("reward."+uniqueId))return;if(uniqueId!=null)SetFlag("reward."+uniqueId);save.coins+=amount;Notify("+"+amount+" crowns","获得 "+amount+" 金币");}
 public void Checkpoint(Vector3 point){save.checkpoint=point;save.hasCheckpoint=true;Save();Notify("CHECKPOINT · progress saved; health unchanged","检查点 · 进度已保存，生命值不变",4);}
 public void Save(){if(Player)save.heroes=Player.CaptureState();try{Directory.CreateDirectory(Path.GetDirectoryName(SavePath));string temp=SavePath+".tmp";File.WriteAllText(temp,JsonUtility.ToJson(save,true));File.Copy(temp,SavePath,true);File.Delete(temp);}catch(Exception e){Debug.LogError("Kingdom save: "+e.Message);}}
 public void Retry(){Dead=false;if(Player){Player.ResetForRetry();save.heroes=Player.CaptureState();}LoadChapter(save.chapter,false);CloseMenus();Save();}
 public void PlayerDied(){if(Dead)return;Dead=true;OpenMenu("death");}
 public void OnEnemyKilled(string id){SetFlag("killed."+id);}
 public void AdvanceChapter(){if(loading)return;Save();save.hasCheckpoint=false;int next=Chapter+1;if(next>5){CompleteGame();return;}LoadChapter(next,true);ChapterIntroduction(next);Save();}
 public void ChapterIntroduction(int index){
  string[] en={"", "The pumps are silent, but the palace still shines. A resident points to the flood marks: the river was diverted, not exhausted. Restore drainage before admitting more water. The service room offers another route.", "The archive has no lamps. Under fresh paint, the builders left another history. One record names the source; another identifies who concealed its cost. Read both before arranging the historical record.", "Ancient roots hold the gardens together. Some carry life upward; others drain it into the core. Connecting every branch would spread contamination. Restore a living route and isolate the poisoned spiral. Families are still stranded above.", "Your mentor Sen has reached the palace line. The defenses share a source, but their conduits serve different purposes. A false crown leads to an alarm; the hollow ring leads to ground. Repairing the kingdom requires more than rescuing its ruler.", "Veylan waits beside the dawn core. He exposed the royal lie, then made its victims obey him. The emergency supply follows the workshop latch you restored. Observe it before entering the arena. Break the shield, end his rule, and stop extraction itself."};
  string[] zh={"", "水泵已经停转，宫殿却依然明亮。居民指着水位痕迹：河水被改道了，而非自然枯竭。打开进水前必须先恢复排流。旧维修室还保留着另一条控制路径。", "档案馆没有灯火。新涂层下，建造者留下了另一段历史。一处记录能量的来源，另一处记录谁掩盖了代价。排列历史记录前，先阅读两处线索。", "古根撑住了破碎庭院。有的向上输送生命，有的却把它抽入核心。连接所有枝路只会传播污染。修复活着的通路，隔离受污染的螺旋。高处还有受困居民。", "森导师已抵达宫殿防线。防御共用一个源头，但不同线路各有用途。假王冠通向警报，空心环通往接地。修复王国，需要做的不只是营救一位统治者。", "维兰守在晨曦核心旁。他揭开王室的谎言，却又强迫受害者服从。紧急供能沿用修复所的锁扣原理。进入战场前先观察线路。击破护盾，终结他的统治，再关闭抽取系统。"};
  if(index>0&&index<6)ShowScene(KingdomWorld.ChapterTitlesEn[index],KingdomWorld.ChapterTitlesZh[index],"The repairer's journal","修复者日志",en[index],zh[index],"chapter.intro."+index);
 }
 public void NextChapter()=>AdvanceChapter();
 public void CompleteGame(){save.completed=true;SetFlag("ending.core_stopped");Save();OpenMenu("ending");}
 public void Notify(string en,string zh,float seconds=3){Notice=T(en,zh);NoticeUntil=Time.unscaledTime+seconds;}
 public void OpenMenu(string menu){if(menu=="settings")SettingsReturn=Menu;if(Player)Player.CancelCharge();Menu=menu;SetPause();}
 public void OpenRoster(){if(!Dead)OpenMenu("roster");}
 public void CloseMenus(){Menu=Dead?"death":save.completed?"ending":"";SetPause();}
 void SetPause(){Time.timeScale=Paused?0:1;}
 public void Interact(){if(Dead||Paused)return;if(!KingdomWorld.TryInteract(Player.transform.position))Notify("No usable object nearby","附近没有可交互物体");}
 public void RequestHint(){HintTier=Mathf.Min(3,HintTier+1);Notify(KingdomWorld.GetHint(HintTier),KingdomWorld.GetHint(HintTier),12);}
 public void ShowScene(string titleEn,string titleZh,string speakerEn,string speakerZh,string en,string zh,string id){SceneEn=titleEn;SceneZh=titleZh;SpeakerEn=speakerEn;SpeakerZh=speakerZh;AddJournal(id,en,zh);SetNumber("dialogue.index",save.journal.Count-1);OpenMenu("dialogue");}
 public void Upgrade(int hero,int stat){int level=(int)GetNumber("upgrade."+hero+"."+stat);int price=30+25*level;if(level>=3){Notify("Upgrade limit reached","升级已达上限");return;}if(Coins<price){Notify("Not enough crowns","金币不足");return;}Player.Upgrade(hero,stat);save.coins-=price;SetNumber("upgrade."+hero+"."+stat,level+1);Save();Notify("Upgrade purchased · current health unchanged","升级成功 · 当前生命值不变");}
 public void OpenShop(){returnMenu=Menu;OpenMenu("shop");}
 void OnApplicationQuit(){Time.timeScale=1;}
}
}
