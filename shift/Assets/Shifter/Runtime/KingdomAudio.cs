using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
namespace LostKingdom
{
 public enum KingdomMusicState { Exploration,Combat,Tension,Story,Boss }
 [Serializable] public sealed class KingdomAudioMap
 {
  public string[] musicPaths={"KingdomAudio/Music_Exploration","KingdomAudio/Music_Combat","KingdomAudio/Music_Tension","KingdomAudio/Music_Story","KingdomAudio/Music_Boss"};
  public string[] ambiencePaths={"KingdomAudio/Ambience_Workshop","KingdomAudio/Ambience_Waterway","KingdomAudio/Ambience_Archive","KingdomAudio/Ambience_Garden","KingdomAudio/Ambience_Palace","KingdomAudio/Ambience_Core"};
  public float musicGain=.6f,ambienceGain=.13f,effectsGain=.8f,loopGain=.16f,crossfadeSeconds=2.4f,combatExitDelay=6,minimumMusicStateSeconds=2.5f;
  public int maxVoices=28,maxLoops=8;
 }
 public sealed class KingdomAudio:MonoBehaviour
 {
  sealed class Voice {public AudioSource Source;public float Until;public int Priority;}
  sealed class LoopVoice {public AudioSource Source;public string Id;public int Hero,Generation;public bool Stopping;public float Fade=0;}
  static KingdomAudio instance;
  readonly List<Voice> pool=new List<Voice>();readonly List<LoopVoice> loops=new List<LoopVoice>();
  readonly Dictionary<string,AudioClip> clips=new Dictionary<string,AudioClip>();readonly Dictionary<string,float> last=new Dictionary<string,float>();
  readonly AudioSource[] music=new AudioSource[2],ambience=new AudioSource[2];
  AudioClip[] musicClips,ambienceClips;KingdomAudioMap map;
  int musicSlot,ambienceSlot,chapter=-1;float musicBlend=1,ambienceBlend=1,lastCombat=-100,lastStateChange=-100;
  bool musicPaused;public KingdomMusicState MusicState{get;private set;}=KingdomMusicState.Exploration;
  public int ActiveLoopCount=>loops.Count;public int VoiceLimit=>pool.Count;
  void Awake()
  {
   instance=this;map=new KingdomAudioMap();var json=Resources.Load<TextAsset>("KingdomAudio/audio-map");if(json)JsonUtility.FromJsonOverwrite(json.text,map);
   map.maxVoices=Mathf.Clamp(map.maxVoices,8,48);map.maxLoops=Mathf.Clamp(map.maxLoops,2,16);
   musicClips=new AudioClip[5];ambienceClips=new AudioClip[6];
   for(int i=0;i<5;i++)musicClips[i]=i<map.musicPaths.Length?Resources.Load<AudioClip>(map.musicPaths[i]):null;
   for(int i=0;i<6;i++)ambienceClips[i]=i<map.ambiencePaths.Length?Resources.Load<AudioClip>(map.ambiencePaths[i]):null;
   for(int i=0;i<map.maxVoices;i++)pool.Add(new Voice{Source=Source("Sound voice "+i,.65f,false),Until=-1});
   for(int i=0;i<2;i++){music[i]=Source("Music crossfade "+i,0,true);ambience[i]=Source("Chapter ambience "+i,0,true);music[i].ignoreListenerPause=true;music[i].priority=140;ambience[i].priority=200;}
   music[0].clip=musicClips[0]?musicClips[0]:Tone("score",0,8);music[0].Play();
  }
  AudioSource Source(string name,float spatial,bool loop)
  {
   var a=new GameObject(name).AddComponent<AudioSource>();a.transform.SetParent(transform,false);a.playOnAwake=false;a.loop=loop;a.spatialBlend=spatial;a.minDistance=3;a.maxDistance=24;a.rolloffMode=AudioRolloffMode.Linear;a.volume=0;return a;
  }
  void Update()
  {
   var g=GameRoot.Instance;if(!g)return;AudioListener.volume=g.MasterVolume;AudioListener.pause=g.Paused;
   // Story/title music can accompany intentionally paused panels. The explicit pause,
   // roster, journal and settings screens pause the score along with world audio.
   bool shouldPause=g.Paused&&g.Menu!="dialogue"&&g.Menu!="title"&&g.Menu!="language"&&g.Menu!="ending";
   if(shouldPause!=musicPaused){musicPaused=shouldPause;foreach(var a in music){if(musicPaused)a.Pause();else a.UnPause();}}
   KingdomMusicState desired=ChooseState(g);
   if(desired!=MusicState&&(Time.unscaledTime-lastStateChange>=map.minimumMusicStateSeconds||desired==KingdomMusicState.Story||desired==KingdomMusicState.Boss))ChangeMusic(desired);
   int nextChapter=Mathf.Clamp(g.Chapter,0,5);if(chapter!=nextChapter)ChangeAmbience(nextChapter);
   float dt=Time.unscaledDeltaTime;musicBlend=Mathf.Min(1,musicBlend+dt/Mathf.Max(.1f,map.crossfadeSeconds));ambienceBlend=Mathf.Min(1,ambienceBlend+dt/Mathf.Max(.1f,map.crossfadeSeconds));
   float mg=g.MusicVolume*map.musicGain,ag=g.EffectsVolume*map.ambienceGain;
   music[musicSlot].volume=mg*Mathf.Sin(musicBlend*Mathf.PI*.5f);music[1-musicSlot].volume=mg*Mathf.Cos(musicBlend*Mathf.PI*.5f);
   ambience[ambienceSlot].volume=ag*Mathf.Sin(ambienceBlend*Mathf.PI*.5f);ambience[1-ambienceSlot].volume=ag*Mathf.Cos(ambienceBlend*Mathf.PI*.5f);
   if(musicBlend>=1&&music[1-musicSlot].isPlaying)music[1-musicSlot].Stop();if(ambienceBlend>=1&&ambience[1-ambienceSlot].isPlaying)ambience[1-ambienceSlot].Stop();
   for(int i=loops.Count-1;i>=0;i--){var v=loops[i];if(!v.Source){loops.RemoveAt(i);continue;}v.Source.volume=g.EffectsVolume*map.loopGain*v.Fade;}
  }
  KingdomMusicState ChooseState(GameRoot g)
  {
   if(g.Menu=="dialogue"||g.Menu=="ending")return KingdomMusicState.Story;
   if(g.Menu=="title"||g.Menu=="language")return KingdomMusicState.Exploration;
   if(g.Paused)return MusicState;
   bool combat=false,boss=false,tension=false;
   if(g.Player)
   {
    foreach(var e in KingdomEnemy.All)
    {
     if(!e||!e.IsAlive||!e.enabled||(!string.IsNullOrEmpty(e.PowerFlag)&&g.HasFlag(e.PowerFlag)))continue;
     float d=Vector3.Distance(e.transform.position,g.Player.transform.position);if(d>e.DetectionRange)continue;
     if(e.Kind==EnemyKind.Veylan){boss=true;tension=e.Shielded;}
     if(e.IsTelegraphing||KingdomCombat.Clear(g.Player.transform.position+Vector3.up,e.transform.position+Vector3.up,g.Player.transform,e.transform))combat=true;
    }
    if(combat)lastCombat=Time.unscaledTime;
    if(g.Player.Health/g.Player.MaxHealth<.25f||g.Player.PhaseRemaining>0)tension=true;
   }
   if(boss)return tension?KingdomMusicState.Tension:KingdomMusicState.Boss;
   if(combat||Time.unscaledTime-lastCombat<map.combatExitDelay)return KingdomMusicState.Combat;
   if(tension||g.Chapter==2)return KingdomMusicState.Tension;
   return KingdomMusicState.Exploration;
  }
  void ChangeMusic(KingdomMusicState state)
  {
   MusicState=state;lastStateChange=Time.unscaledTime;musicSlot=1-musicSlot;var next=music[musicSlot];next.Stop();next.clip=musicClips[(int)state]?musicClips[(int)state]:Tone("score"+state,(int)state%5,8);next.volume=0;next.Play();if(musicPaused)next.Pause();musicBlend=0;
  }
  void ChangeAmbience(int next)
  {
   chapter=next;ambienceSlot=1-ambienceSlot;var a=ambience[ambienceSlot];a.Stop();a.clip=ambienceClips[next];a.volume=0;if(a.clip)a.Play();ambienceBlend=0;
  }
  static int Priority(string id)
  {if(id.Contains("warning")||id.Contains("phase")||id.Contains("full")||id.Contains("death"))return 3;if(id.Contains("release")||id.Contains("skill")||id.Contains("catch"))return 2;if(id.Contains("hit")||id.Contains("attack"))return 1;return 0;}
  public static void Play(string eventId,Vector3 position,int hero=0,float strength=1)
  {
   if(!instance)return;int priority=Priority(eventId);string key=eventId+hero;
   if(instance.last.TryGetValue(key,out float when)&&Time.unscaledTime-when<(priority>=2?.035f:.06f))return;instance.last[key]=Time.unscaledTime;
   Voice chosen=null;foreach(var v in instance.pool)if(Time.time>=v.Until){chosen=v;break;}
   if(chosen==null){foreach(var v in instance.pool)if(v.Priority<priority&&(chosen==null||v.Priority<chosen.Priority||v.Priority==chosen.Priority&&v.Until<chosen.Until))chosen=v;}
   if(chosen==null)return;
   var a=chosen.Source;a.Stop();a.transform.position=position;a.loop=false;a.pitch=UnityEngine.Random.Range(.96f,1.04f);a.priority=priority>=3?20:priority==2?50:100;
   a.volume=(GameRoot.Instance?GameRoot.Instance.EffectsVolume:.8f)*instance.map.effectsGain*Mathf.Clamp(strength,.15f,1);a.clip=instance.Tone(eventId,Mathf.Clamp(hero,0,4),eventId.Contains("death")?.6f:eventId.Contains("release")?.4f:.28f);chosen.Priority=priority;chosen.Until=Time.time+a.clip.length/a.pitch;a.Play();
  }
  public static AudioSource StartLoop(string id,Vector3 pos,int hero=0)
  {
   if(!instance)return null;instance.loops.RemoveAll(v=>!v.Source);
   // Reuse a running instance, but a canceled/fading instance is never resurrected.
   foreach(var v in instance.loops)if(!v.Stopping&&v.Id==id&&v.Hero==hero){v.Source.transform.position=pos;return v.Source;}
   if(instance.loops.Count>=instance.map.maxLoops)
   {
    var oldest=instance.loops.Find(v=>v.Stopping);if(oldest==null)return null;Destroy(oldest.Source.gameObject);instance.loops.Remove(oldest);
   }
   var a=instance.Source("Ability loop "+id,.6f,true);a.transform.position=pos;a.maxDistance=18;a.priority=180;a.clip=instance.Tone(id+"loop",Mathf.Clamp(hero,0,4),1);a.Play();
   var voice=new LoopVoice{Source=a,Id=id,Hero=hero};instance.loops.Add(voice);instance.StartCoroutine(instance.Fade(voice,1,.08f,false));return a;
  }
  public static void StopLoop(AudioSource source,float duration=.08f)
  {
   if(!instance||!source)return;var v=instance.loops.Find(x=>x.Source==source);if(v==null){Destroy(source.gameObject);return;}if(v.Stopping)return;v.Stopping=true;instance.StartCoroutine(instance.Fade(v,0,Mathf.Clamp(duration,.05f,.1f),true));
  }
  IEnumerator Fade(LoopVoice voice,float target,float duration,bool destroy)
  {
   int generation=++voice.Generation;float start=voice.Fade,t=0;
   while(t<duration&&voice.Source&&generation==voice.Generation){t+=Time.unscaledDeltaTime;voice.Fade=Mathf.Lerp(start,target,Mathf.Clamp01(t/duration));yield return null;}
   if(generation!=voice.Generation)yield break;
   if(voice.Source&&destroy){Destroy(voice.Source.gameObject);loops.Remove(voice);}
  }
  public static void StopAllLoops()
  {if(!instance)return;foreach(var v in instance.loops){v.Generation++;if(v.Source)Destroy(v.Source.gameObject);}instance.loops.Clear();foreach(var v in instance.pool){v.Source.Stop();v.Until=-1;}instance.lastCombat=-100;}
  AudioClip Tone(string id,int hero,float duration)
  {
   string key=id+hero+duration;if(clips.TryGetValue(key,out var clip))return clip;
   int rate=22050,n=Mathf.CeilToInt(duration*rate);float[] data=new float[n];int hash=17;foreach(char c in id)hash=(hash*31+c)&0x7fffffff;var random=new System.Random(hash+hero*331);
   bool hit=id.Contains("hit")||id.Contains("hurt")||id.Contains("death")||id.Contains("collision"),loop=id.Contains("loop"),warning=id.Contains("warning"),full=id.Contains("full"),release=id.Contains("release"),score=id.StartsWith("score");float low=0;
   float fundamental=new[]{72,510,720,210,340}[hero];
   for(int i=0;i<n;i++)
   {
    float t=i/(float)rate,u=i/(float)n,noise=(float)(random.NextDouble()*2-1);low=low*.94f+noise*.06f;
    float env=score?.3f:loop?Mathf.Min(1,t*25)*Mathf.Min(1,(duration-t)*25):Mathf.Min(1,t*120)*Mathf.Pow(1-u,hit?3.5f:1.8f);
    float f=fundamental*(full?1.5f:1)*(release?.8f:1)*(hit?1-u*.6f:1+u*.08f);float s=Mathf.Sin(t*2*Mathf.PI*f),wave;
    if(hero==0)wave=.6f*s+.7f*low+(hit?.25f*noise:.18f*Mathf.Sin(t*2*Mathf.PI*180)*(1+Mathf.Sin(t*2*Mathf.PI*22)));
    else if(hero==1)wave=.55f*s+.25f*Mathf.Sin(t*2*Mathf.PI*f*2.01f)*Mathf.Exp(-t*5)+.14f*Mathf.Sin(t*2*Mathf.PI*f*3.97f);
    else if(hero==2)wave=.25f*s+.28f*Mathf.Sin(t*2*Mathf.PI*f*2.7f)*Mathf.Exp(-t*9)+noise*(hit?.45f:.18f)*(1-u);
    else if(hero==3)wave=.32f*s*Mathf.Exp(-t*6)+.75f*low+.22f*noise*Mathf.Pow(Mathf.Abs(Mathf.Sin(t*2*Mathf.PI*13)),4);
    else wave=.35f*s+.2f*Mathf.Sin(t*2*Mathf.PI*f*1.41f)+.18f*noise*(.5f+.5f*Mathf.Sin(t*2*Mathf.PI*34));
    if(warning)wave*=.55f+.45f*Mathf.Sin(t*2*Mathf.PI*9);if(full)wave+=.18f*Mathf.Sin(t*2*Mathf.PI*1320)*Mathf.Exp(-t*14);
    data[i]=Mathf.Clamp(wave*env*.36f,-.9f,.9f);
   }
   clip=AudioClip.Create("Original Kingdom synthesis "+key,n,1,rate,false);clip.SetData(data,0);clips[key]=clip;return clip;
  }
  void OnDestroy(){if(instance==this){instance=null;AudioListener.pause=false;}foreach(var c in clips.Values)if(c)Destroy(c);}
 }
}
