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
    public sealed class ShiftChargeValidation : MonoBehaviour
    {
        public bool StopPlayModeWhenFinished=true;
        public static bool Running {get;private set;}
        const string Pending="SHIFT.ChargeValidation.Pending";
        ShiftGameController game;ShiftPlayer player;Keyboard keyboard;Mouse mouse;
        Report report;float started;
        bool settingsSaved,oldBackgroundRun;
        InputSettings.BackgroundBehavior oldBackground;
        InputSettings.EditorInputBehaviorInPlayMode oldEditor;
        static string ReportPath=>Path.GetFullPath(Path.Combine(Application.dataPath,"../Temp/shift-charge-validation.json"));
        [Serializable] public sealed class Result{public string name,details;public bool passed;public float elapsedSeconds;}
        [Serializable] public sealed class Report
        {
            public string status="running",startedUtc,finishedUtc,scope,preview;
            public int passed,failed;public float durationSeconds;
            public List<Result> checks=new List<Result>();
        }
        [InitializeOnLoadMethod] static void Hook(){EditorApplication.playModeStateChanged-=PlayState;EditorApplication.playModeStateChanged+=PlayState;}
        static void PlayState(PlayModeStateChange state)
        {
            if(state==PlayModeStateChange.EnteredPlayMode&&SessionState.GetBool(Pending,false))
            {SessionState.SetBool(Pending,false);EditorApplication.delayCall+=StartInPlayMode;}
        }
        [MenuItem("SHIFT/Run Charge Validation")]
        public static void RunFromEditor()
        {
            if(Running)return;
            if(EditorApplication.isPlaying)StartInPlayMode();
            else{SessionState.SetBool(Pending,true);EditorApplication.isPlaying=true;}
        }
        public static void StartInPlayMode()
        {
            if(!EditorApplication.isPlaying||Running)return;
            var runner=new GameObject("Editor charge validation — temporary").AddComponent<ShiftChargeValidation>();runner.StartCoroutine(runner.Run());
        }
        public IEnumerator Run()
        {
            if(Running)yield break;
            Running=true;started=Time.realtimeSinceStartup;
            report=new Report{startedUtc=DateTime.UtcNow.ToString("O"),scope="Five weapons tested through actual virtual Mouse input against stationary enemies with their normal challenge HP. Checks physical arm poses, live charge effects, full-charge state, actual damage and animation duration, cancellation, and live challenge AI attacks. Teleports position controlled tests. No direct Attack or enemy-damage calls and no HP edits."};Save();
            float end=Time.realtimeSinceStartup+15;
            while(Time.realtimeSinceStartup<end){game=ShiftGameController.Instance;if(game&&game.Player&&game.CheckpointCount>0)break;yield return null;}
            Check("charge validation bootstrap",game&&game.Player&&game.CheckpointCount>0,"Player and initial checkpoint are ready.");
            if(game&&game.Player)
            {
                player=game.Player;game.CloseMenus();
                foreach(var enemy in FindObjectsByType<ShiftEnemy>(FindObjectsInactive.Include,FindObjectsSortMode.None))enemy.enabled=false;
                InstallDevices();
                var floor=GameObject.CreatePrimitive(PrimitiveType.Cube);floor.name="Charge validation floor";floor.transform.position=new Vector3(45,-.5f,0);floor.transform.localScale=new Vector3(24,1,32);
                yield return Execute("five weapon charge flows",WeaponFlows());
                yield return Execute("charge cancellation",Cancellation());
                yield return Execute("challenge AI",ChallengeAI());
            }
            ReleaseDevices();report.status=report.failed==0?"passed":"failed";report.finishedUtc=DateTime.UtcNow.ToString("O");report.durationSeconds=Time.realtimeSinceStartup-started;Save();Running=false;
            Debug.Log("[SHIFT CHARGE] "+report.status.ToUpperInvariant()+" | "+report.passed+" passed, "+report.failed+" failed | "+ReportPath);
            if(StopPlayModeWhenFinished){yield return new WaitForSecondsRealtime(.15f);EditorApplication.isPlaying=false;}
        }
        IEnumerator Execute(string name,IEnumerator routine)
        {
            var stack=new Stack<IEnumerator>();stack.Push(routine);
            while(stack.Count>0)
            {
                bool more=false;object next=null;Exception error=null;
                try{more=stack.Peek().MoveNext();if(more)next=stack.Peek().Current;}catch(Exception e){error=e;}
                if(error!=null){Check(name+" exception",false,error.ToString());game.CloseMenus();player.CancelCharge();break;}
                if(!more){stack.Pop();continue;}if(next is IEnumerator nested)stack.Push(nested);else yield return next;
            }
        }
        void Check(string name,bool passed,string details)
        {
            report.checks.Add(new Result{name=name,passed=passed,details=details,elapsedSeconds=Time.realtimeSinceStartup-started});
            if(passed)report.passed++;else report.failed++;Debug.Log("[SHIFT CHARGE] "+(passed?"PASS":"FAIL")+" | "+name+" | "+details);Save();
        }
        void Save(){Directory.CreateDirectory(Path.GetDirectoryName(ReportPath));File.WriteAllText(ReportPath,JsonUtility.ToJson(report,true));}
        void InstallDevices()
        {
            oldBackground=InputSystem.settings.backgroundBehavior;oldEditor=InputSystem.settings.editorInputBehaviorInPlayMode;oldBackgroundRun=Application.runInBackground;settingsSaved=true;
            InputSystem.settings.backgroundBehavior=InputSettings.BackgroundBehavior.IgnoreFocus;InputSystem.settings.editorInputBehaviorInPlayMode=InputSettings.EditorInputBehaviorInPlayMode.AllDeviceInputAlwaysGoesToGameView;Application.runInBackground=true;
            keyboard=InputSystem.AddDevice<Keyboard>("SHIFT Charge Keyboard");mouse=InputSystem.AddDevice<Mouse>("SHIFT Charge Mouse");
        }
        void ReleaseDevices()
        {
            if(keyboard!=null&&keyboard.added)InputSystem.RemoveDevice(keyboard);keyboard=null;
            if(mouse!=null&&mouse.added)InputSystem.RemoveDevice(mouse);mouse=null;
            if(settingsSaved){InputSystem.settings.backgroundBehavior=oldBackground;InputSystem.settings.editorInputBehaviorInPlayMode=oldEditor;Application.runInBackground=oldBackgroundRun;settingsSaved=false;}
        }
        void OnDestroy(){ReleaseDevices();Running=false;}
        void MouseAt(Vector3 target,bool left,bool right=true)
        {
            if(mouse==null||!Camera.main)return;target.y=player.transform.position.y+.9f;
            Vector3 screen=Camera.main.WorldToScreenPoint(target);
            InputSystem.QueueStateEvent(mouse,new MouseState{position=new Vector2(screen.x,screen.y)}.WithButton(MouseButton.Left,left).WithButton(MouseButton.Right,right));
        }
        IEnumerator Hold(Transform target,float seconds,bool left,bool right=true)
        {float end=Time.realtimeSinceStartup+seconds;while(Time.realtimeSinceStartup<end){MouseAt(target.position,left,right);yield return null;}}
        IEnumerator Frames(int n){for(int i=0;i<n;i++)yield return null;}
        void Place(int hero,float z)
        {InputSystem.QueueStateEvent(keyboard,new KeyboardState());game.CloseMenus();player.SwitchHero(hero);player.Teleport(new Vector3(45,.18f,z));Physics.SyncTransforms();MouseAt(new Vector3(45,0,3),false,false);}
        ShiftEnemy SpawnProfile(EnemyKind kind,Vector3 position,bool challenge)
        {
            int level=game.LevelIndex;game.LevelIndex=challenge?1:0;
            var enemy=ShiftEnemy.Create(position,kind);enemy.enabled=false;game.LevelIndex=level;return enemy;
        }
        static Transform Part(Transform root,string name)
        {return root.GetComponentsInChildren<Transform>(true).First(x=>x.name==name||x.name.StartsWith(name+"."));}

        IEnumerator WeaponFlows()
        {
            var poses=new List<Vector3>();
            for(int i=0;i<5;i++)
            {
                var target=SpawnProfile(EnemyKind.Guard,new Vector3(45,0,3),true);
                Place(i,i<3?.7f:-5f);yield return new WaitForSeconds(.35f);
                var model=player.transform.GetComponentsInChildren<Transform>(true).First(t=>t.name==ShiftGameController.Heroes[i].Name);
                var right=Part(model,"ArmR");var left=Part(model,"ArmL");
                float hp=target.Health;
                yield return Hold(target.transform,.075f,true);
                MouseAt(target.transform.position,false);yield return null;
                float normalDuration=player.AttackAnimationRemaining;
                bool normalFlag=!player.LastAttackWasHeavy;
                yield return Hold(target.transform,.7f,false);
                float normalDamage=hp-target.Health;
                Quaternion idleRight=right.localRotation,idleLeft=left.localRotation;
                hp=target.Health;
                yield return Hold(target.transform,.45f,true);
                float angle=Mathf.Max(Quaternion.Angle(idleRight,right.localRotation),Quaternion.Angle(idleLeft,left.localRotation));
                bool midway=player.Charge01>.25f&&player.Charge01<.65f;
                Check(ShiftGameController.Heroes[i].Name+" uses a progressive charging pose",angle>18&&midway&&player.ChargeEffectsVisible,
                    "Arm angle from idle="+angle+", charge="+player.Charge01+", effects="+player.ChargeEffectsVisible);
                yield return Hold(target.transform,.8f,true);
                poses.Add(right.localEulerAngles);
                bool full=player.ChargeReady&&player.Charge01>=.999f&&player.ChargeEffectsVisible;
                Check(ShiftGameController.Heroes[i].Name+" reaches visible full charge",full,
                    "ChargeReady="+player.ChargeReady+", energy effects="+player.ChargeEffectsVisible);
                if(i==3)
                {
                    string preview=Path.GetFullPath(Path.Combine(Application.dataPath,"../Temp/shift-charge-preview.png"));
                    ScreenCapture.CaptureScreenshot(preview);report.preview=preview;
                }
                MouseAt(target.transform.position,false);yield return null;
                float heavyDuration=player.AttackAnimationRemaining;
                bool heavyFlag=player.LastAttackWasHeavy;
                bool hidden=!player.IsCharging&&!player.ChargeEffectsVisible;
                yield return Hold(target.transform,.8f,false);
                float heavyDamage=hp-target.Health;
                Check(ShiftGameController.Heroes[i].Name+" release is visibly heavier and deals 2.3x damage",
                    normalFlag&&heavyFlag&&hidden&&normalDamage>0&&heavyDuration>normalDuration+.18f&&Mathf.Abs(heavyDamage-normalDamage*2.3f)<.2f,
                    "Damage "+normalDamage+" / "+heavyDamage+"; remaining animation "+normalDuration+" / "+heavyDuration+"; charge effects hidden="+hidden);
                target.gameObject.SetActive(false);
            }
            bool distinct=true;
            for(int i=0;i<poses.Count;i++)for(int j=i+1;j<poses.Count;j++)
                if(Quaternion.Angle(Quaternion.Euler(poses[i]),Quaternion.Euler(poses[j]))<8)distinct=false;
            Check("all five weapon charging poses are distinct",distinct,"Full-charge right-arm rotations differ for Shade, Halo, Iris, Flora and Tempo.");
        }
        IEnumerator Cancellation()
        {
            var target=SpawnProfile(EnemyKind.Guard,new Vector3(45,0,3),true);Place(0,.7f);yield return new WaitForSeconds(.3f);
            yield return Hold(target.transform,1.2f,true);float hp=target.Health;
            game.SetPaused(true);
            Check("pausing immediately cancels charge and energy",!player.IsCharging&&!player.ChargeReady&&!player.ChargeEffectsVisible,
                "Charging="+player.IsCharging+", effects="+player.ChargeEffectsVisible);
            yield return new WaitForSecondsRealtime(.15f);game.CloseMenus();MouseAt(target.transform.position,false);yield return Frames(3);
            Check("unpausing then releasing does not discharge a hidden attack",Mathf.Approximately(hp,target.Health)&&player.AttackAnimationRemaining<=0,
                "Enemy HP unchanged="+target.Health+", attack animation="+player.AttackAnimationRemaining);
            yield return Hold(target.transform,.65f,true);hp=target.Health;
            Vector3 position=player.transform.position,velocity=player.Velocity;player.SwitchHero(2);
            Check("switching cancels charge without changing motion",!player.IsCharging&&!player.ChargeEffectsVisible&&position==player.transform.position&&velocity==player.Velocity,
                "Charge canceled; position and velocity unchanged.");
            MouseAt(target.transform.position,false);yield return Frames(3);
            Check("releasing after a switch cannot steal the stored charge",Mathf.Approximately(hp,target.Health)&&player.AttackAnimationRemaining<=0,"Target HP="+target.Health);
            target.gameObject.SetActive(false);
        }
        IEnumerator ChallengeAI()
        {
            foreach(EnemyKind kind in Enum.GetValues(typeof(EnemyKind)))
            {
                var tutorial=SpawnProfile(kind,new Vector3(55,0,-10),false);var challenge=SpawnProfile(kind,new Vector3(58,0,-10),true);
                Check(kind+" has a stronger challenge profile",!tutorial.IsChallengeEnemy&&challenge.IsChallengeEnemy&&challenge.MaxHealth>tutorial.MaxHealth&&challenge.Damage>tutorial.Damage&&(kind==EnemyKind.Plant||challenge.MoveSpeed>tutorial.MoveSpeed),
                    "HP "+tutorial.MaxHealth+"→"+challenge.MaxHealth+", damage "+tutorial.Damage+"→"+challenge.Damage+", speed "+tutorial.MoveSpeed+"→"+challenge.MoveSpeed);
                tutorial.gameObject.SetActive(false);challenge.gameObject.SetActive(false);
            }
            Place(0,-2);yield return new WaitForSeconds(.2f);
            var spitter=SpawnProfile(EnemyKind.Spitter,new Vector3(45,0,7),true);spitter.enabled=true;
            var seen=new HashSet<int>();var directions=new List<Vector3>();bool sawWindup=false,sawBurst=false;
            float end=Time.realtimeSinceStartup+4.5f;
            while(Time.realtimeSinceStartup<end&&seen.Count<4)
            {
                sawWindup|=spitter.IsTelegraphing;sawBurst|=spitter.BurstShotsRemaining>0;
                foreach(var bolt in FindObjectsByType<ShiftProjectile>(FindObjectsSortMode.None))
                    if(bolt.IsHostile&&seen.Add(bolt.GetInstanceID()))directions.Add(bolt.transform.forward);
                yield return null;
            }
            float spread=0;foreach(var a in directions)foreach(var b in directions)spread=Mathf.Max(spread,Vector3.Angle(a,b));
            Check("challenge Spitter warns, then fires a second fan volley",sawWindup&&sawBurst&&seen.Count>=4&&spread>20,
                "Warning="+sawWindup+", queued burst="+sawBurst+", observed bolts="+seen.Count+", spread degrees="+spread);
            spitter.gameObject.SetActive(false);
            foreach(var bolt in FindObjectsByType<ShiftProjectile>(FindObjectsSortMode.None)){bolt.gameObject.SetActive(false);Destroy(bolt.gameObject);}
            Place(0,0);yield return new WaitForSeconds(.2f);
            var turtle=SpawnProfile(EnemyKind.Turtle,new Vector3(45,0,6),true);turtle.enabled=true;
            Vector3 start=turtle.transform.position;float hp=player.Health,warningAt=-1,rushAt=-1;bool rushing=false;
            end=Time.realtimeSinceStartup+5;
            while(Time.realtimeSinceStartup<end)
            {
                if(turtle.IsTelegraphing&&warningAt<0)warningAt=Time.time;
                if(turtle.IsRushing){rushing=true;if(rushAt<0)rushAt=Time.time;}
                if(rushing&&!turtle.IsRushing)break;
                yield return null;
            }
            Vector3 travel=turtle.transform.position-start;travel.y=0;
            Check("challenge Turtle telegraphs then physically rushes",rushing&&rushAt-warningAt>=.85f&&travel.magnitude>3,
                "Warning seconds="+(rushAt-warningAt)+", rush distance="+travel.magnitude+", locked direction="+turtle.LockedAttackDirection);
            Check("Turtle rush deals its stronger contact damage",player.Health<hp&&hp-player.Health>=turtle.Damage-.1f,
                "Player HP "+hp+"→"+player.Health+", rush damage="+turtle.Damage);
            turtle.gameObject.SetActive(false);
        }
    }
}
#endif
