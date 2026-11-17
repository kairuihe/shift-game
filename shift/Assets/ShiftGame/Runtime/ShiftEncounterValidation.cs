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
    /// <summary>Supplemental editor-only checks for real mouse input, enemy AI and the arena seal.</summary>
    public sealed class ShiftEncounterValidation : MonoBehaviour
    {
        public bool StopPlayModeWhenFinished=true;
        public static bool Running {get;private set;}
        const string Pending="SHIFT.EncounterValidation.Pending";
        ShiftGameController game;
        ShiftPlayer player;
        Keyboard keyboard;
        Mouse mouse;
        Report report;
        float started;
        bool savedInputSettings,oldRunInBackground;
        InputSettings.BackgroundBehavior oldBackground;
        InputSettings.EditorInputBehaviorInPlayMode oldEditorInput;
        static string ReportPath=>Path.GetFullPath(Path.Combine(Application.dataPath,"../Temp/shift-route-validation.json"));

        [Serializable] public sealed class Result {public string name,details;public bool passed;public float elapsedSeconds;}
        [Serializable] public sealed class Report
        {
            public string status="running",startedUtc,finishedUtc,scope,assistance;
            public int passed,failed,arenaShots,arenaDeaths,arenaSurvivors;
            public float durationSeconds,arenaMinimumHealth,arenaInitialHealth;
            public List<Result> checks=new List<Result>();
        }
        [InitializeOnLoadMethod] static void Hook()
        {EditorApplication.playModeStateChanged-=PlayState;EditorApplication.playModeStateChanged+=PlayState;}
        static void PlayState(PlayModeStateChange state)
        {
            if(state==PlayModeStateChange.EnteredPlayMode&&SessionState.GetBool(Pending,false))
            {SessionState.SetBool(Pending,false);EditorApplication.delayCall+=StartInPlayMode;}
        }
        [MenuItem("SHIFT/Run Encounter Validation")]
        public static void RunFromEditor()
        {
            if(Running)return;
            if(EditorApplication.isPlaying)StartInPlayMode();
            else{SessionState.SetBool(Pending,true);EditorApplication.isPlaying=true;}
        }
        public static void RunFullRouteFromEditor(){RunFromEditor();}
        public static void StartInPlayMode()
        {
            if(!EditorApplication.isPlaying||Running)return;
            var runner=new GameObject("Editor encounter validation — temporary").AddComponent<ShiftEncounterValidation>();
            runner.StartCoroutine(runner.Run());
        }
        public IEnumerator Run()
        {
            if(Running)yield break;
            Running=true;started=Time.realtimeSinceStartup;
            report=new Report{startedUtc=DateTime.UtcNow.ToString("O"),
                scope="Supplemental encounter and input validation, not a complete walking playthrough. Teleports only position the player at a controlled AI test area and just before the real arena. Covers actual Mouse/Keyboard InputSystem events, enemy attacks, automatic combat saves, the original five arena guardians and their seal.",
                assistance="No invulnerability, healing, HP edits, enemy HP edits, upgrades, direct enemy damage calls or forced kills. Unrelated overworld enemies are disabled. The arena uses the original enemies with normal health and AI; movement, aim, charging and firing use virtual input devices."};
            Save();float deadline=Time.realtimeSinceStartup+15;
            while(Time.realtimeSinceStartup<deadline)
            {game=ShiftGameController.Instance;if(game&&game.Player&&game.CheckpointCount>0)break;yield return null;}
            Check("encounter bootstrap",game&&game.Player&&game.CheckpointCount>0,"Requires a fresh playable scene.");
            if(game&&game.Player)
            {
                player=game.Player;game.CloseMenus();
                foreach(var enemy in FindObjectsByType<ShiftEnemy>(FindObjectsInactive.Include,FindObjectsSortMode.None))enemy.enabled=false;
                InstallDevices();
                yield return Execute("mouse input and enemy AI",InputAndAI());
                yield return Execute("arena encounter",Arena());
            }
            ReleaseDevices();
            report.status=report.failed==0?"passed":"failed";report.finishedUtc=DateTime.UtcNow.ToString("O");report.durationSeconds=Time.realtimeSinceStartup-started;Save();
            Debug.Log("[SHIFT ENCOUNTER] "+report.status.ToUpperInvariant()+" | "+report.passed+" passed, "+report.failed+" failed | "+ReportPath);
            Running=false;
            if(StopPlayModeWhenFinished){yield return new WaitForSecondsRealtime(.15f);EditorApplication.isPlaying=false;}
        }
        IEnumerator Execute(string name,IEnumerator routine)
        {
            var stack=new Stack<IEnumerator>();stack.Push(routine);
            while(stack.Count>0)
            {
                bool more=false;object value=null;Exception error=null;
                try{more=stack.Peek().MoveNext();if(more)value=stack.Peek().Current;}catch(Exception e){error=e;}
                if(error!=null){Check(name+" exception",false,error.ToString());Keys();MouseAt(player.transform.position+Vector3.forward,false,false);game.CloseMenus();break;}
                if(!more){stack.Pop();continue;}if(value is IEnumerator nested)stack.Push(nested);else yield return value;
            }
        }
        void Check(string name,bool success,string details)
        {
            report.checks.Add(new Result{name=name,passed=success,details=details,elapsedSeconds=Time.realtimeSinceStartup-started});
            if(success)report.passed++;else report.failed++;
            Debug.Log("[SHIFT ENCOUNTER] "+(success?"PASS":"FAIL")+" | "+name+" | "+details);Save();
        }
        void Save(){Directory.CreateDirectory(Path.GetDirectoryName(ReportPath));File.WriteAllText(ReportPath,JsonUtility.ToJson(report,true));}
        void InstallDevices()
        {
            oldBackground=InputSystem.settings.backgroundBehavior;oldEditorInput=InputSystem.settings.editorInputBehaviorInPlayMode;oldRunInBackground=Application.runInBackground;savedInputSettings=true;
            InputSystem.settings.backgroundBehavior=InputSettings.BackgroundBehavior.IgnoreFocus;
            InputSystem.settings.editorInputBehaviorInPlayMode=InputSettings.EditorInputBehaviorInPlayMode.AllDeviceInputAlwaysGoesToGameView;
            Application.runInBackground=true;
            keyboard=InputSystem.AddDevice<Keyboard>("SHIFT Encounter Keyboard");mouse=InputSystem.AddDevice<Mouse>("SHIFT Encounter Mouse");
        }
        void ReleaseDevices()
        {
            if(keyboard!=null&&keyboard.added)InputSystem.RemoveDevice(keyboard);keyboard=null;
            if(mouse!=null&&mouse.added)InputSystem.RemoveDevice(mouse);mouse=null;
            if(savedInputSettings)
            {InputSystem.settings.backgroundBehavior=oldBackground;InputSystem.settings.editorInputBehaviorInPlayMode=oldEditorInput;Application.runInBackground=oldRunInBackground;savedInputSettings=false;}
        }
        void OnDestroy(){ReleaseDevices();Running=false;}
        void Keys(params Key[] keys){if(keyboard!=null)InputSystem.QueueStateEvent(keyboard,new KeyboardState(keys));}
        void MouseAt(Vector3 target,bool left,bool right)
        {
            if(mouse==null||!Camera.main)return;
            // HandleCombat intersects its mouse ray with this exact horizontal aiming plane.
            target.y=player.transform.position.y+.9f;
            Vector3 screen=Camera.main.WorldToScreenPoint(target);
            var state=new MouseState{position=new Vector2(screen.x,screen.y)}.WithButton(MouseButton.Left,left).WithButton(MouseButton.Right,right);
            InputSystem.QueueStateEvent(mouse,state);
        }
        IEnumerator AimFor(Transform target,float duration,bool left,bool right)
        {
            float end=Time.realtimeSinceStartup+duration;
            while(Time.realtimeSinceStartup<end){MouseAt(target.position,left,right);yield return null;}
        }
        IEnumerator Frames(int n){for(int i=0;i<n;i++)yield return null;}
        void Place(Vector3 position,int hero)
        {Keys();game.CloseMenus();player.SwitchHero(hero);player.Teleport(position);Physics.SyncTransforms();MouseAt(position+Vector3.forward,false,false);}

        IEnumerator InputAndAI()
        {
            var floor=GameObject.CreatePrimitive(PrimitiveType.Cube);floor.name="Validation AI floor";floor.transform.position=new Vector3(30,-.5f,0);floor.transform.localScale=new Vector3(20,1,30);
            var guard=ShiftEnemy.Create(new Vector3(30,0,3),EnemyKind.Guard);guard.name="Validation AI guard";guard.enabled=false;
            Place(new Vector3(30,.18f,.7f),1);yield return new WaitForSeconds(.4f);
            yield return AimFor(guard.transform,.12f,false,true);
            bool line=player.GetComponentsInChildren<LineRenderer>().Any(x=>x.enabled&&x.gameObject.name.StartsWith("Aim"));
            Check("right mouse hold enables aim trajectory",player.IsAiming&&line,"IsAiming="+player.IsAiming+", visible aim LineRenderer="+line);
            float hp=guard.Health;
            yield return AimFor(guard.transform,.08f,true,true);
            yield return AimFor(guard.transform,.13f,false,true);
            float normalDamage=hp-guard.Health;
            Check("short left click performs normal attack",normalDamage>0&&!player.IsCharging,"Damage="+normalDamage+"; routed through HandleCombat mouse events.");
            yield return AimFor(guard.transform,.3f,false,true);
            hp=guard.Health;yield return AimFor(guard.transform,1.2f,true,true);float charge=player.Charge01;
            yield return AimFor(guard.transform,.14f,false,true);float heavyDamage=hp-guard.Health;
            Check("long left click charges and releases attack",charge>.95f&&heavyDamage>normalDamage*1.5f&&!player.IsCharging,
                "Charge="+charge+", normal="+normalDamage+", charged="+heavyDamage);
            yield return AimFor(guard.transform,.1f,false,false);
            line=player.GetComponentsInChildren<LineRenderer>().Any(x=>x.enabled&&x.gameObject.name.StartsWith("Aim"));
            Check("right mouse release hides trajectory",!player.IsAiming&&!line,"IsAiming="+player.IsAiming+", visible aim="+line);

            int checkpoints=game.CheckpointCount;float before=player.Health;Vector3 guardStart=guard.transform.position;guard.enabled=true;
            float end=Time.realtimeSinceStartup+4;
            while(player.Health>=before&&Time.realtimeSinceStartup<end)yield return null;
            Vector3 pursued=guard.transform.position-guardStart;pursued.y=0;
            Check("live guard pursues the player across ground",pursued.magnitude>.1f,"Horizontal pursuit="+pursued.magnitude+" m; "+guardStart+" → "+guard.transform.position);
            Check("live guard AI deals melee damage",player.Health<before,"Player HP "+before+" → "+player.Health+"; guard HP remained "+guard.Health+" after input tests.");
            Check("entering a live fight creates an automatic save",game.CheckpointCount>checkpoints&&game.CheckpointName.StartsWith("combat-"),
                "Checkpoints "+checkpoints+" → "+game.CheckpointCount+", latest="+game.CheckpointName);
            guard.gameObject.SetActive(false);

            Place(new Vector3(30,.18f,-2),1);
            var spitter=ShiftEnemy.Create(new Vector3(30,0,6),EnemyKind.Spitter);spitter.name="Validation AI spitter";
            before=player.Health;bool sawBolt=false;end=Time.realtimeSinceStartup+4;
            while(player.Health>=before&&Time.realtimeSinceStartup<end)
            {
                sawBolt|=FindObjectsByType<ShiftProjectile>(FindObjectsSortMode.None).Any(x=>x.gameObject.name=="Enemy bolt");
                yield return null;
            }
            Check("live ranged AI launches a projectile that hits",sawBolt&&player.Health<before,"Saw hostile projectile="+sawBolt+", player HP "+before+" → "+player.Health);
            spitter.gameObject.SetActive(false);Keys();
        }

        IEnumerator Arena()
        {
            var seal=FindFirstObjectByType<ShiftArenaSeal>();
            Check("arena starts with its five original living guardians",seal&&seal.Guardians.Count==5&&seal.Guardians.All(x=>x.IsAlive)&&seal.Barrier.activeSelf,
                seal?"Guardians="+seal.Guardians.Count+", barrier active="+seal.Barrier.activeSelf:"Arena seal missing");
            if(!seal)yield break;
            Place(new Vector3(0,4.68f,136),3);yield return new WaitForSeconds(.4f);
            int checkpointsBefore=game.CheckpointCount,deathsBefore=game.Deaths;
            report.arenaInitialHealth=player.Health;report.arenaMinimumHealth=player.Health;
            foreach(var enemy in seal.Guardians)enemy.enabled=true;

            // These points stay inside the real arena, outside its cover and pillar collisions.
            Vector3[] route={new Vector3(8,0,141.5f),new Vector3(8.8f,0,149),new Vector3(8.2f,0,158.8f),
                new Vector3(-8.2f,0,158.8f),new Vector3(-8.8f,0,149),new Vector3(-8,0,141.5f),new Vector3(0,0,141.5f)};
            int waypoint=0;float end=Time.realtimeSinceStartup+42;
            var previous=new Dictionary<ShiftEnemy,Vector3>();var velocities=new Dictionary<ShiftEnemy,Vector3>();
            foreach(var enemy in seal.Guardians){previous[enemy]=enemy.transform.position;velocities[enemy]=Vector3.zero;}
            bool held=false;float pressedAt=0,releasedAt=0;
            while(Time.realtimeSinceStartup<end&&seal.Guardians.Any(x=>x.IsAlive)&&game.Deaths==deathsBefore)
            {
                report.arenaMinimumHealth=Mathf.Min(report.arenaMinimumHealth,player.Health);
                foreach(var enemy in seal.Guardians)
                {
                    Vector3 velocity=(enemy.transform.position-previous[enemy])/Mathf.Max(Time.deltaTime,.001f);velocity.y=0;
                    velocities[enemy]=Vector3.ClampMagnitude(velocity,4);previous[enemy]=enemy.transform.position;
                }
                Vector3 destination=route[waypoint];Vector3 delta=destination-player.transform.position;delta.y=0;
                if(delta.magnitude<1.1f){waypoint=(waypoint+1)%route.Length;destination=route[waypoint];delta=destination-player.transform.position;delta.y=0;}
                Vector2 input=ShiftCamera.MovementInput(delta);
                var keys=new List<Key>();if(input.x>.5f)keys.Add(Key.D);else if(input.x<-.5f)keys.Add(Key.A);
                if(input.y>.5f)keys.Add(Key.W);else if(input.y<-.5f)keys.Add(Key.S);Keys(keys.ToArray());

                ShiftEnemy target=ChooseTarget(seal.Guardians);
                if(target)
                {
                    float travel=Vector3.Distance(player.transform.position,target.transform.position)/24f;
                    Vector3 aim=target.transform.position+velocities[target]*travel;
                    if(!held&&Time.time-releasedAt>.12f){held=true;pressedAt=Time.time;}
                    if(held&&Time.time-pressedAt>=1.2f){held=false;releasedAt=Time.time;report.arenaShots++;}
                    MouseAt(aim,held,true);
                }
                else
                {
                    // Releasing a held shot is still an ordinary mouse release, never a forced hit.
                    MouseAt(player.transform.position+Vector3.forward,held,true);
                }
                yield return null;
            }
            Keys();MouseAt(player.transform.position+Vector3.forward,false,false);yield return Frames(3);
            report.arenaDeaths=game.Deaths-deathsBefore;report.arenaSurvivors=seal.Guardians.Count(x=>x.IsAlive);
            Check("arena crossing triggers obstacle and combat saves",game.Stage==5&&game.CheckpointCount>=checkpointsBefore+2,
                "Stage="+game.Stage+", checkpoints "+checkpointsBefore+" → "+game.CheckpointCount+", latest="+game.CheckpointName);
            Check("real mouse attacks defeat all arena guardians",report.arenaSurvivors==0&&report.arenaDeaths==0,
                "Survivors="+report.arenaSurvivors+", deaths="+report.arenaDeaths+", released charged shots="+report.arenaShots+", initial HP="+report.arenaInitialHealth+", minimum HP="+report.arenaMinimumHealth);
            Check("defeating guardians opens the actual arena seal",seal.Cleared&&!seal.Barrier.activeSelf,
                "Cleared="+seal.Cleared+", barrier active="+seal.Barrier.activeSelf+", player="+player.transform.position);
            Save();
        }
        ShiftEnemy ChooseTarget(List<ShiftEnemy> guardians)
        {
            ShiftEnemy best=null;float closest=16;
            foreach(var enemy in guardians)
            {
                if(!enemy.IsAlive)continue;float distance=Vector3.Distance(player.transform.position,enemy.transform.position);
                if(distance>closest)continue;
                Vector3 origin=player.transform.position+Vector3.up*1.05f,destination=enemy.transform.position+Vector3.up*.9f;
                if(Physics.Linecast(origin,destination,out var hit,~0,QueryTriggerInteraction.Ignore)&&hit.collider.GetComponentInParent<ShiftEnemy>()!=enemy)continue;
                closest=distance;best=enemy;
            }
            return best;
        }
    }
}
#endif
