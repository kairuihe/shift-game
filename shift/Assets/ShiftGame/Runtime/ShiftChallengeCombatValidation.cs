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

namespace ShiftGame
{
    // This is a bounded combat feasibility test, not a replacement for human
    // playtesting. It never edits health or directly invokes a damage routine.
    public sealed class ShiftChallengeCombatValidation : MonoBehaviour
    {
        const string Pending="SHIFT.ChallengeCombatValidation.Pending";
        public static bool Running { get; private set; }
        public bool StopPlayModeWhenFinished=true;
        ShiftGameController game;
        ShiftPlayer player;
        ShiftCircuitSeal seal;
        Keyboard keyboard;
        Mouse mouse;
        Report report;
        float started,combatDeadline;
        int initialDeaths;
        bool installed,oldRunInBackground;
        InputSettings.BackgroundBehavior oldBackground;
        InputSettings.EditorInputBehaviorInPlayMode oldEditor;
        float[] previousHealth,minimumHealth;
        bool healthIncreased;
        readonly HashSet<int> usedHeroes=new HashSet<int>();
        static string ReportPath=>Path.GetFullPath("Temp/shift-challenge-combat-validation.json");

        [Serializable] public sealed class CheckResult { public string name,details; public bool passed; }
        [Serializable] public sealed class FightResult
        {
            public string room;
            public int originalGuardians,survivors,chargedReleases,heroSwitches,navigationRecoveries;
            public float durationSeconds;
            public string endingPosition,remainingTargetVisibility;
            public float[] healthBefore,healthAfter;
        }
        [Serializable] public sealed class Report
        {
            public string status="running",startedUtc,finishedUtc,scope,assistance;
            public int passed,failed,deaths,guardiansDefeated;
            public float durationSeconds;
            public string[] heroesUsed;
            public float[] startingHeroHealth,remainingHeroHealth,minimumHeroHealth;
            public List<CheckResult> checks=new List<CheckResult>();
            public List<FightResult> fights=new List<FightResult>();
        }
        sealed class Room
        {
            public string Name;
            public ShiftEnemy[] Enemies;
            public Vector3 Start;
            public Vector3[] Route;
            public Rect Bounds;
            public int Hero,SecondHero,SwapAfterShots;
            public float Seconds;
        }
        [InitializeOnLoadMethod] static void Hook()
        {EditorApplication.playModeStateChanged-=State;EditorApplication.playModeStateChanged+=State;}
        static void State(PlayModeStateChange state)
        {
            if(state==PlayModeStateChange.EnteredPlayMode&&SessionState.GetBool(Pending,false))
            {SessionState.SetBool(Pending,false);EditorApplication.delayCall+=Begin;}
        }
        [MenuItem("SHIFT/Run Challenge Combat Validation")]
        public static void RunFromEditor()
        {
            if(Running)return;
            if(EditorApplication.isPlaying)Begin();
            else {SessionState.SetBool(Pending,true);EditorApplication.isPlaying=true;}
        }
        static void Begin()
        {
            if(!EditorApplication.isPlaying||Running)return;
            var runner=new GameObject("Editor challenge combat validation").AddComponent<ShiftChallengeCombatValidation>();
            runner.StartCoroutine(runner.Run());
        }
        IEnumerator Run()
        {
            Running=true;started=Time.realtimeSinceStartup;
            report=new Report
            {
                startedUtc=DateTime.UtcNow.ToString("O"),
                scope="Three isolated fights using the six original formal-level guardians: two in the shadow courtyard, one on the upper terrace, three in the main court. Real virtual Mouse/Keyboard events drive aim, charge, attack release and movement. Normal hero-switch API changes only the active hero. This demonstrates a bounded expert-input strategy, not a full level or novice difficulty test.",
                assistance="Teleports only to each room's starting point. Other rooms' enemy GameObjects are temporarily disabled. No HP edits, no healing, no upgrades, no direct damage or forced kills, no invulnerability grants, no cooldown edits, and no enemy-stat edits. Native short damage immunity remains unchanged. All five hero health pools carry forward between rooms. Original hazards remain active; Iris may freeze them through normal E input."
            };
            Save();
            float deadline=Time.realtimeSinceStartup+15;
            while(Time.realtimeSinceStartup<deadline)
            {game=ShiftGameController.Instance;if(game&&game.Player&&game.CheckpointCount>0)break;yield return null;}
            bool ready=game&&game.Player&&game.IsChallenge;
            Check("fresh formal level bootstrap",ready,"Requires the formal scene and its normal initial player.");
            if(ready)
            {
                player=game.Player;game.CloseMenus();seal=FindFirstObjectByType<ShiftCircuitSeal>();
                Check("six original healthy challenge guardians",seal&&seal.Guardians.Count==6&&seal.Guardians.All(x=>x.IsAlive&&x.IsChallengeEnemy&&Mathf.Approximately(x.Health,x.MaxHealth)),
                    seal?string.Join(", ",seal.Guardians.Select(x=>x.Kind+" "+x.Health+"/"+x.MaxHealth)):"Circuit seal missing");
                Check("normal unmodified player state",!player.IsInvulnerable&&game.Progress.All(x=>x.SpeedLevel==0&&x.HealthLevel==0&&x.WeaponLevel==0),
                    "Initial immunity="+player.IsInvulnerable+"; upgrades must all be zero.");
                if(seal&&seal.Guardians.Count==6&&!player.IsInvulnerable)
                {
                    previousHealth=Health();minimumHealth=Health();report.startingHeroHealth=Health();initialDeaths=game.Deaths;
                    Install();
                    foreach(var e in FindObjectsByType<ShiftEnemy>(FindObjectsInactive.Include,FindObjectsSortMode.None))e.gameObject.SetActive(false);
                    Room[] rooms=MakeRooms();combatDeadline=Time.realtimeSinceStartup+89;
                    foreach(var room in rooms)
                    {
                        yield return Execute(Fight(room));
                        if(game.Deaths>initialDeaths||Time.realtimeSinceStartup>=combatDeadline)break;
                    }
                    Keys();MouseAt(player.transform.position+Vector3.forward,false,false);
                    yield return null;
                    report.deaths=game.Deaths-initialDeaths;
                    report.guardiansDefeated=seal.Guardians.Count(x=>x.Health<=0);
                    report.heroesUsed=usedHeroes.OrderBy(x=>x).Select(x=>ShiftGameController.Heroes[x].Name).ToArray();
                    report.remainingHeroHealth=Health();report.minimumHeroHealth=minimumHealth;
                    Check("all six guardians defeated through ordinary attacks",report.guardiansDefeated==6,
                        "Defeated="+report.guardiansDefeated+"; survivors: "+string.Join(", ",seal.Guardians.Where(x=>x.Health>0).Select(x=>x.Kind+" HP="+x.Health+" at "+x.transform.position)));
                    Check("five heroes used with no death or health restoration",usedHeroes.Count==5&&report.deaths==0&&!healthIncreased,
                        "Heroes="+string.Join(", ",report.heroesUsed)+"; deaths="+report.deaths+"; any HP increase="+healthIncreased);
                }
            }
            Release();report.status=report.failed==0?"passed":"failed";report.finishedUtc=DateTime.UtcNow.ToString("O");report.durationSeconds=Time.realtimeSinceStartup-started;Save();
            Debug.Log("[SHIFT CHALLENGE COMBAT] "+report.status.ToUpperInvariant()+" | "+report.passed+" passed, "+report.failed+" failed | "+ReportPath);
            Running=false;
            if(StopPlayModeWhenFinished){yield return new WaitForSecondsRealtime(.15f);EditorApplication.isPlaying=false;}
        }
        Room[] MakeRooms()
        {
            return new[]
            {
                new Room{Name="Shadow courtyard",Enemies=seal.Guardians.Where(x=>x.transform.position.x< -6).ToArray(),Start=new Vector3(-8.2f,9.18f,115),Hero=3,SecondHero=4,SwapAfterShots=4,Seconds=29,
                    Bounds=new Rect(-13.35f,114.4f,6.2f,11.2f),Route=new[]{new Vector3(-8,9,115),new Vector3(-8,9,125),new Vector3(-13,9,125),new Vector3(-13,9,115)}},
                new Room{Name="Sky sigil terrace",Enemies=seal.Guardians.Where(x=>x.transform.position.y>12).ToArray(),Start=new Vector3(7,13.68f,128),Hero=1,SecondHero=0,SwapAfterShots=2,Seconds=18,
                    Bounds=new Rect(6,127,6,6),Route=new[]{new Vector3(7,13.5f,128),new Vector3(11,13.5f,128),new Vector3(11,13.5f,132),new Vector3(7,13.5f,132)}},
                new Room{Name="Main convergence court",Enemies=seal.Guardians.Where(x=>x.transform.position.x>= -6&&x.transform.position.y<12).ToArray(),Start=new Vector3(1,9.18f,111),Hero=2,SecondHero=4,SwapAfterShots=4,Seconds=40,
                    Bounds=new Rect(-4.7f,109.5f,19.1f,25.2f),Route=new[]{new Vector3(1,9,111),new Vector3(13.8f,9,112),new Vector3(13.8f,9,134.5f),new Vector3(-3.7f,9,134.5f),new Vector3(-4.7f,9,120),new Vector3(-4.7f,9,110)}}
            };
        }
        IEnumerator Fight(Room room)
        {
            var result=new FightResult{room=room.Name,originalGuardians=room.Enemies.Length,healthBefore=Health()};report.fights.Add(result);
            Check(room.Name+" begins at original HP",room.Enemies.All(x=>Mathf.Approximately(x.Health,x.MaxHealth)),string.Join(", ",room.Enemies.Select(x=>x.Kind+"="+x.Health)));
            Keys();game.CloseMenus();Switch(room.Hero,result);player.Teleport(room.Start);Physics.SyncTransforms();
            MouseAt(room.Start+Vector3.forward,false,false);
            for(int frame=0;frame<8;frame++)yield return null;
            foreach(var e in room.Enemies)e.gameObject.SetActive(true);
            float fightStarted=Time.realtimeSinceStartup,end=Mathf.Min(combatDeadline,fightStarted+room.Seconds);
            var previous=room.Enemies.ToDictionary(x=>x,x=>x.transform.position);
            var velocity=room.Enemies.ToDictionary(x=>x,x=>Vector3.zero);
            int waypoint=1;bool held=false,scheduledSwap=false;float pressedAt=0,releasedAt=Time.time,nextAbility=Time.time+1,nextHop=0;
            Vector3 motionSample=player.transform.position;float nextMotionCheck=Time.time+1.2f,recoverUntil=0;
            while(Time.realtimeSinceStartup<end&&room.Enemies.Any(x=>x.IsAlive)&&game.Deaths==initialDeaths)
            {
                ObserveHealth();
                foreach(var e in room.Enemies)
                {Vector3 v=(e.transform.position-previous[e])/Mathf.Max(Time.deltaTime,.001f);v.y=0;velocity[e]=Vector3.ClampMagnitude(v,11);previous[e]=e.transform.position;}
                if((!scheduledSwap&&result.chargedReleases>=room.SwapAfterShots)||player.Health<34)
                {
                    int next=!scheduledSwap&&room.SecondHero>=0?room.SecondHero:HealthiestHero(player.CurrentIndex);
                    if(next!=player.CurrentIndex&&game.Progress[next].Health>player.Health+5||(!scheduledSwap&&room.SecondHero>=0))
                    {
                        held=false;MouseAt(player.transform.position+Vector3.forward,false,true);Switch(next,result);releasedAt=Time.time;
                    }
                    scheduledSwap=true;
                }
                ShiftEnemy target=Target(room.Enemies);
                bool ranged=player.CurrentIndex>=3;
                Vector3 destination=room.Route[waypoint];Vector3 delta=destination-player.transform.position;delta.y=0;
                if(delta.magnitude<.8f){waypoint=(waypoint+1)%room.Route.Length;destination=room.Route[waypoint];delta=destination-player.transform.position;delta.y=0;}
                Vector3 direction=delta.normalized;
                if(!ranged&&target&&Time.time>=recoverUntil)
                {
                    Vector3 toward=target.transform.position-player.transform.position;toward.y=0;float distance=toward.magnitude;
                    float reach=player.Definition.Range+.65f;
                    if(target.IsTelegraphing&&distance<3.2f)direction=(-toward.normalized+Vector3.Cross(Vector3.up,toward.normalized)*.45f).normalized;
                    else if(distance>reach*.78f)direction=toward.normalized;
                    else direction=Vector3.Cross(Vector3.up,toward.normalized);
                }
                direction=Constrain(direction,room.Bounds);
                var keys=MoveKeys(direction);
                if(Time.time>=nextMotionCheck)
                {
                    Vector3 travelled=player.transform.position-motionSample;travelled.y=0;
                    if(keys.Count>0&&travelled.magnitude<.35f)
                    {
                        // Advance the authored safe patrol route rather than
                        // oscillating at a cover/line-of-sight boundary.
                        waypoint=(waypoint+1)%room.Route.Length;
                        recoverUntil=Time.time+1.3f;result.navigationRecoveries++;
                        if(player.IsGrounded)keys.Add(Key.Space);
                    }
                    motionSample=player.transform.position;nextMotionCheck=Time.time+1.2f;
                }
                if(player.CurrentIndex==2&&Time.time>=nextAbility)
                {
                    var near=FindObjectsByType<ShiftFrostMechanism>(FindObjectsSortMode.None).Where(x=>x.ContinuousRotation&&Vector3.Distance(x.transform.position,player.transform.position)<4.6f).OrderBy(x=>Vector3.Distance(x.transform.position,player.transform.position)).FirstOrDefault();
                    if(near&&player.Cooldowns[2]<=0){keys.Add(Key.E);nextAbility=Time.time+8.2f;}
                }
                // A normal jump helps evade a telegraphed rush or a sweeping arm.
                if(Time.time>nextHop&&player.IsGrounded&&target&&target.IsTelegraphing&&Vector3.Distance(target.transform.position,player.transform.position)<4.5f)
                {keys.Add(Key.Space);nextHop=Time.time+1.4f;}
                Keys(keys.ToArray());
                if(target)
                {
                    float speed=player.CurrentIndex==3?24:16;
                    float travel=ranged?Vector3.Distance(player.transform.position,target.transform.position)/speed:0;
                    Vector3 aim=target.transform.position+velocity[target]*travel;
                    if(!held&&Time.time-releasedAt>.16f){held=true;pressedAt=Time.time;}
                    bool canReach=ranged||Vector3.Distance(new Vector2(player.transform.position.x,player.transform.position.z),new Vector2(target.transform.position.x,target.transform.position.z))<player.Definition.Range+1f;
                    if(held&&Time.time-pressedAt>=1.18f&&canReach)
                    {held=false;releasedAt=Time.time;result.chargedReleases++;}
                    MouseAt(aim,held,true);
                }
                else MouseAt(player.transform.position+Vector3.forward,held,true);
                yield return null;
            }
            Keys();MouseAt(player.transform.position+Vector3.forward,false,false);yield return null;
            ObserveHealth();result.durationSeconds=Time.realtimeSinceStartup-fightStarted;result.healthAfter=Health();result.survivors=room.Enemies.Count(x=>x.Health>0);result.endingPosition=player.transform.position.ToString();
            result.remainingTargetVisibility=string.Join(" | ",room.Enemies.Where(x=>x.Health>0).Select(DescribeVisibility));
            Check(room.Name+" cleared without death",result.survivors==0&&game.Deaths==initialDeaths,
                "Survivors="+result.survivors+", charged releases="+result.chargedReleases+", duration="+result.durationSeconds.ToString("0.0")+"s; HP="+string.Join(",",result.healthAfter.Select(x=>x.ToString("0.0")))+"; route recoveries="+result.navigationRecoveries+"; "+result.remainingTargetVisibility);
            foreach(var e in room.Enemies)e.gameObject.SetActive(false);
            Save();
        }
        int HealthiestHero(int current)
        {
            // Preserve ranged options for the larger court, then use polearm reach.
            int[] preference={3,4,2,0,1};int best=current;float score=-1;
            foreach(int hero in preference)
            {float hp=game.Progress[hero].Health;float value=hp+(hero>=3?18:0);if(hp>=34&&value>score){score=value;best=hero;}}
            return best;
        }
        Vector3 Constrain(Vector3 direction,Rect bounds)
        {
            Vector3 p=player.transform.position;
            if(p.x<bounds.xMin+.2f&&direction.x<0)direction.x=0;
            if(p.x>bounds.xMax-.2f&&direction.x>0)direction.x=0;
            if(p.z<bounds.yMin+.2f&&direction.z<0)direction.z=0;
            if(p.z>bounds.yMax-.2f&&direction.z>0)direction.z=0;
            return direction.sqrMagnitude>.001f?direction.normalized:Vector3.zero;
        }
        List<Key> MoveKeys(Vector3 d)
        {var input=ShiftCamera.MovementInput(d);var keys=new List<Key>();if(input.x>.2f)keys.Add(Key.D);else if(input.x<-.2f)keys.Add(Key.A);if(input.y>.2f)keys.Add(Key.W);else if(input.y<-.2f)keys.Add(Key.S);return keys;}
        ShiftEnemy Target(ShiftEnemy[] enemies)
        {
            ShiftEnemy result=null;float best=float.MaxValue;
            foreach(var e in enemies)
            {
                if(!e.IsAlive)continue;float distance=Vector3.Distance(player.transform.position,e.transform.position);
                if(player.CurrentIndex>=3&&distance>player.Definition.Range-.4f)continue;
                Vector3 origin=player.transform.position+Vector3.up*1.05f,dest=e.transform.position;
                // Actual arrows/catalyst shots fly horizontally at muzzle
                // height. A sloping sight ray can incorrectly see under cover.
                dest.y=origin.y;
                if(Physics.Linecast(origin,dest,out var hit,~0,QueryTriggerInteraction.Ignore)&&hit.collider.GetComponentInParent<ShiftEnemy>()!=e)continue;
                if(distance<best){best=distance;result=e;}
            }
            return result;
        }
        string DescribeVisibility(ShiftEnemy enemy)
        {
            Vector3 origin=player.transform.position+Vector3.up*1.05f,dest=enemy.transform.position;dest.y=origin.y;
            string obstruction=Physics.Linecast(origin,dest,out var hit,~0,QueryTriggerInteraction.Ignore)?hit.collider.name+" @ "+hit.point:"clear";
            return enemy.Kind+" HP="+enemy.Health+" position="+enemy.transform.position+" horizontal LOS="+obstruction;
        }
        void Switch(int hero,FightResult result)
        {if(hero<0||hero>4)return;player.SwitchHero(hero);usedHeroes.Add(hero);result.heroSwitches++;}
        float[] Health()=>game.Progress.Select(x=>x.Health).ToArray();
        void ObserveHealth()
        {
            var hp=Health();for(int i=0;i<5;i++){if(hp[i]>previousHealth[i]+.01f)healthIncreased=true;minimumHealth[i]=Mathf.Min(minimumHealth[i],hp[i]);}previousHealth=hp;
        }
        void Install()
        {
            oldBackground=InputSystem.settings.backgroundBehavior;oldEditor=InputSystem.settings.editorInputBehaviorInPlayMode;oldRunInBackground=Application.runInBackground;installed=true;
            InputSystem.settings.backgroundBehavior=InputSettings.BackgroundBehavior.IgnoreFocus;
            InputSystem.settings.editorInputBehaviorInPlayMode=InputSettings.EditorInputBehaviorInPlayMode.AllDeviceInputAlwaysGoesToGameView;Application.runInBackground=true;
            keyboard=InputSystem.AddDevice<Keyboard>("SHIFT Challenge Combat Keyboard");mouse=InputSystem.AddDevice<Mouse>("SHIFT Challenge Combat Mouse");
        }
        void Release()
        {
            if(keyboard!=null&&keyboard.added)InputSystem.RemoveDevice(keyboard);keyboard=null;
            if(mouse!=null&&mouse.added)InputSystem.RemoveDevice(mouse);mouse=null;
            if(installed){InputSystem.settings.backgroundBehavior=oldBackground;InputSystem.settings.editorInputBehaviorInPlayMode=oldEditor;Application.runInBackground=oldRunInBackground;installed=false;}
        }
        void OnDestroy(){Release();Running=false;}
        void Keys(params Key[] keys){if(keyboard!=null)InputSystem.QueueStateEvent(keyboard,new KeyboardState(keys));}
        void MouseAt(Vector3 target,bool left,bool right)
        {
            if(mouse==null||!Camera.main||!player)return;target.y=player.transform.position.y+.9f;
            Vector3 p=Camera.main.WorldToScreenPoint(target);
            InputSystem.QueueStateEvent(mouse,new MouseState{position=new Vector2(p.x,p.y)}.WithButton(MouseButton.Left,left).WithButton(MouseButton.Right,right));
        }
        IEnumerator Execute(IEnumerator action)
        {
            var stack=new Stack<IEnumerator>();stack.Push(action);
            while(stack.Count>0)
            {
                bool more=false;object item=null;Exception error=null;
                try{more=stack.Peek().MoveNext();if(more)item=stack.Peek().Current;}catch(Exception e){error=e;}
                if(error!=null){Check("combat test exception",false,error.ToString());Keys();break;}
                if(!more){stack.Pop();continue;}if(item is IEnumerator nested)stack.Push(nested);else yield return item;
            }
        }
        void Check(string name,bool passed,string details)
        {report.checks.Add(new CheckResult{name=name,passed=passed,details=details});if(passed)report.passed++;else report.failed++;Debug.Log("[SHIFT CHALLENGE COMBAT] "+(passed?"PASS ":"FAIL ")+name+" | "+details);Save();}
        void Save(){Directory.CreateDirectory(Path.GetDirectoryName(ReportPath));File.WriteAllText(ReportPath,JsonUtility.ToJson(report,true));}
    }
}
#endif
