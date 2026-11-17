#if UNITY_EDITOR
using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using UnityEditor;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;

namespace ShiftGame
{
    /// <summary>Editor-only integration checks. No startup hook or game-facing test controls.</summary>
    public sealed class ShiftValidation : MonoBehaviour
    {
        public bool StopPlayModeWhenFinished = true;
        public static bool Running { get; private set; }
        const string PendingKey="SHIFT.Validation.Pending";
        Keyboard testKeyboard;
        ShiftGameController game;
        ShiftPlayer player;
        Report report;
        float startedAt;
        bool inputSettingsSaved,previousRunInBackground;
        InputSettings.BackgroundBehavior previousBackgroundBehavior;
        InputSettings.EditorInputBehaviorInPlayMode previousEditorInputBehavior;
        static string ReportPath => Path.GetFullPath(Path.Combine(Application.dataPath,"../Temp/shift-validation.json"));

        [Serializable] public sealed class Result { public string name; public bool passed; public string details; public float elapsedSeconds; }
        [Serializable] public sealed class Report
        {
            public string status="running", startedUtc, finishedUtc, unityVersion, scope;
            public int passed,failed;
            public float durationSeconds;
            public List<Result> checks=new List<Result>();
        }

        [InitializeOnLoadMethod]
        static void InstallEditorHook()
        { EditorApplication.playModeStateChanged-=OnPlayState;EditorApplication.playModeStateChanged+=OnPlayState; }
        static void OnPlayState(PlayModeStateChange state)
        {
            if(state==PlayModeStateChange.EnteredPlayMode && SessionState.GetBool(PendingKey,false))
            {SessionState.SetBool(PendingKey,false);EditorApplication.delayCall+=StartInPlayMode;}
        }
        [MenuItem("SHIFT/Run Gameplay Validation")]
        public static void RunFromEditor()
        {
            if(Running){Debug.LogWarning("SHIFT validation is already running.");return;}
            if(EditorApplication.isPlaying)StartInPlayMode();
            else {SessionState.SetBool(PendingKey,true);EditorApplication.isPlaying=true;}
        }
        public static void StartInPlayMode()
        {
            if(!EditorApplication.isPlaying||Running)return;
            var harness=new GameObject("Editor validation — temporary").AddComponent<ShiftValidation>();
            harness.StartCoroutine(harness.Run());
        }

        public IEnumerator Run()
        {
            if(Running)yield break;
            Running=true;startedAt=Time.realtimeSinceStartup;
            report=new Report {startedUtc=DateTime.UtcNow.ToString("O"),unityVersion=Application.unityVersion,
                scope="Editor integration checks of actual gameplay APIs, virtual InputSystem keyboard, real CharacterController collisions, projectiles and snapshots. Includes scripted obstacle traversal; not a complete manual playthrough."};
            WriteReport();
            float deadline=Time.realtimeSinceStartup+20;
            while(Time.realtimeSinceStartup<deadline)
            {
                game=ShiftGameController.Instance;
                if(game&&game.Player&&game.CheckpointCount>0)break;
                yield return null;
            }
            Check("bootstrap",game&&game.Player&&game.CheckpointCount>0,"Controller, player and initial checkpoint must exist.");
            if(game&&game.Player)
            {
                player=game.Player;
                game.CloseMenus();
                foreach(var enemy in FindObjectsByType<ShiftEnemy>(FindObjectsInactive.Include,FindObjectsSortMode.None))enemy.enabled=false;
                foreach(var cp in FindObjectsByType<ShiftCheckpointZone>(FindObjectsSortMode.None))cp.enabled=false;
                foreach(var seal in FindObjectsByType<ShiftArenaSeal>(FindObjectsSortMode.None))seal.enabled=false;
                foreach(var beacon in FindObjectsByType<ShiftFinishBeacon>(FindObjectsSortMode.None))beacon.enabled=false;
                previousBackgroundBehavior=InputSystem.settings.backgroundBehavior;
                previousEditorInputBehavior=InputSystem.settings.editorInputBehaviorInPlayMode;
                previousRunInBackground=Application.runInBackground;inputSettingsSaved=true;
                InputSystem.settings.backgroundBehavior=InputSettings.BackgroundBehavior.IgnoreFocus;
                InputSystem.settings.editorInputBehaviorInPlayMode=InputSettings.EditorInputBehaviorInPlayMode.AllDeviceInputAlwaysGoesToGameView;
                Application.runInBackground=true;
                testKeyboard=InputSystem.AddDevice<Keyboard>("SHIFT Validation Keyboard");
                yield return Execute("input and character switching",InputAndSwitch());
                yield return Execute("shadow gate",ShadowGate());
                yield return Execute("light bridge",LightBridge());
                yield return Execute("frost mechanisms",Frost());
                yield return Execute("living bridge and ladder",Plants());
                yield return Execute("checkpoint rewind",Rewind());
                yield return Execute("weapons and upgrades",CombatAndUpgrades());
                yield return Execute("no passive regeneration",NoRegeneration());
                yield return Execute("finish beacon",Finish());
            }
            ReleaseTestKeyboard();
            report.status=report.failed==0?"passed":"failed";
            report.finishedUtc=DateTime.UtcNow.ToString("O");report.durationSeconds=Time.realtimeSinceStartup-startedAt;
            WriteReport();
            Debug.Log("[SHIFT VALIDATION] "+report.status.ToUpperInvariant()+" | "+report.passed+" passed, "+report.failed+" failed | "+ReportPath);
            Running=false;
            if(StopPlayModeWhenFinished)
            {yield return new WaitForSecondsRealtime(.15f);EditorApplication.isPlaying=false;}
        }

        IEnumerator Execute(string name,IEnumerator routine)
        {
            var stack=new Stack<IEnumerator>();stack.Push(routine);
            while(stack.Count>0)
            {
                bool moved=false;object next=null;Exception error=null;
                try { moved=stack.Peek().MoveNext();if(moved)next=stack.Peek().Current; }
                catch(Exception e){error=e;}
                if(error!=null){Check(name+" exception",false,error.ToString());Keys();game.CloseMenus();break;}
                if(!moved){stack.Pop();continue;}
                if(next is IEnumerator nested)stack.Push(nested);
                else yield return next;
            }
        }
        void Check(string name,bool passed,string details)
        {
            report.checks.Add(new Result{name=name,passed=passed,details=details,elapsedSeconds=Time.realtimeSinceStartup-startedAt});
            if(passed)report.passed++;else report.failed++;
            Debug.Log("[SHIFT VALIDATION] "+(passed?"PASS":"FAIL")+" | "+name+" | "+details);WriteReport();
        }
        void WriteReport()
        {Directory.CreateDirectory(Path.GetDirectoryName(ReportPath));File.WriteAllText(ReportPath,JsonUtility.ToJson(report,true));}
        void Keys(params Key[] keys){if(testKeyboard!=null)InputSystem.QueueStateEvent(testKeyboard,new KeyboardState(keys));}
        void ReadyAt(Vector3 position,int hero)
        {Keys();game.CloseMenus();player.enabled=true;player.SwitchHero(hero);player.Teleport(position);player.GiveInvulnerability(60);for(int i=0;i<5;i++)player.Cooldowns[i]=0;Physics.SyncTransforms();}
        void SetAim(Vector3 direction)
        {typeof(ShiftPlayer).GetProperty("AimDirection",BindingFlags.Public|BindingFlags.Instance).SetValue(player,direction.normalized);}
        IEnumerator WaitFrames(int count){for(int i=0;i<count;i++)yield return null;}
        IEnumerator WalkForwardTo(float z,float timeout)
        {
            Keys(Key.W);float end=Time.realtimeSinceStartup+timeout;
            while(player.transform.position.z<z && Time.realtimeSinceStartup<end && !game.Won)yield return null;
            Keys();yield return null;
        }
        void ReleaseTestKeyboard()
        {
            if(testKeyboard!=null&&testKeyboard.added)InputSystem.RemoveDevice(testKeyboard);testKeyboard=null;
            if(inputSettingsSaved)
            {
                InputSystem.settings.backgroundBehavior=previousBackgroundBehavior;
                InputSystem.settings.editorInputBehaviorInPlayMode=previousEditorInputBehavior;
                Application.runInBackground=previousRunInBackground;inputSettingsSaved=false;
            }
        }
        void OnDestroy(){ReleaseTestKeyboard();Running=false;}

        IEnumerator InputAndSwitch()
        {
            ReadyAt(new Vector3(0,.18f,0),0);yield return WaitFrames(4);
            var camera=Camera.main;
            Check("fixed 35-degree orthographic camera without horizontal rotation",camera.orthographic&&Mathf.Abs(Mathf.DeltaAngle(camera.transform.eulerAngles.x,35))<.01f&&Mathf.Abs(Mathf.DeltaAngle(camera.transform.eulerAngles.y,0))<.01f&&Mathf.Abs(Mathf.DeltaAngle(camera.transform.eulerAngles.z,0))<.01f,
                "Orthographic="+camera.orthographic+", rotation="+camera.transform.eulerAngles);
            Vector3 center=player.transform.position+Vector3.up*.8f;
            Vector3 far=center+camera.transform.forward*12;
            float nearWidth=Vector2.Distance(camera.WorldToScreenPoint(center),camera.WorldToScreenPoint(center+camera.transform.right));
            float farWidth=Vector2.Distance(camera.WorldToScreenPoint(far),camera.WorldToScreenPoint(far+camera.transform.right));
            float xSize=Vector2.Distance(camera.WorldToScreenPoint(center),camera.WorldToScreenPoint(center+Vector3.right));
            float zSize=Vector2.Distance(camera.WorldToScreenPoint(center),camera.WorldToScreenPoint(center+Vector3.forward));
            Check("projection preserves scale across depth with 35-degree ground foreshortening",Mathf.Abs(nearWidth-farWidth)<.01f&&Mathf.Abs(zSize-xSize*Mathf.Sin(35*Mathf.Deg2Rad))<.01f,
                "Pixels per unit: near="+nearWidth+", far="+farWidth+", X="+xSize+", Z="+zSize);
            foreach(Key key in new[]{Key.W,Key.A,Key.S,Key.D})
            {
                Keys(key);yield return WaitFrames(4);
                Vector3 motion=new Vector3(player.Velocity.x,0,player.Velocity.z);
                Vector2 screen=(Vector2)camera.WorldToScreenPoint(center+motion)-(Vector2)camera.WorldToScreenPoint(center);
                bool correct=key==Key.W?screen.y>0&&Mathf.Abs(screen.x)<.1f:key==Key.S?screen.y<0&&Mathf.Abs(screen.x)<.1f:key==Key.A?screen.x<0&&Mathf.Abs(screen.y)<.1f:screen.x>0&&Mathf.Abs(screen.y)<.1f;
                Check(key+" follows its screen direction",correct,"Projected movement="+screen+", world velocity="+motion);
            }
            Keys();yield return WaitFrames(2);
            Keys(Key.LeftShift);yield return new WaitForSecondsRealtime(.075f);Keys();yield return WaitFrames(3);
            Check("tap SHIFT advances one hero",player.CurrentIndex==1,"Expected Halo, actual index "+player.CurrentIndex);
            Keys(Key.LeftShift);yield return new WaitForSecondsRealtime(.4f);
            Check("hold SHIFT opens paused roster",game.RosterOpen&&game.Paused&&Time.timeScale==0,"Roster="+game.RosterOpen+", paused="+game.Paused+", scale="+Time.timeScale);
            Vector3 pausedPosition=player.transform.position;float pausedCooldown=player.Cooldowns[0];
            yield return new WaitForSecondsRealtime(.15f);
            Check("pause stops movement and cooldown time",Vector3.Distance(pausedPosition,player.transform.position)<.001f&&Mathf.Approximately(pausedCooldown,player.Cooldowns[0]),"Player and skill clocks remain unchanged while paused.");
            Keys();yield return WaitFrames(2);game.SelectHero(2);
            Check("roster selection resumes",player.CurrentIndex==2&&!game.Paused&&!game.RosterOpen&&Time.timeScale==1,"Iris selected and time scale restored.");
            ReadyAt(new Vector3(0,.18f,0),0);yield return WaitFrames(5);
            Keys(Key.W,Key.Space);yield return null;
            float jumpDeadline=Time.realtimeSinceStartup+.3f;
            while(player.Velocity.y<=0&&Time.realtimeSinceStartup<jumpDeadline)yield return null;
            Keys(Key.W);
            Vector3 position=player.transform.position,velocity=player.Velocity;
            player.SwitchHero(4);
            Check("air switch preserves position and velocity",velocity.y>0&&Vector3.Distance(position,player.transform.position)<.0001f&&Vector3.Distance(velocity,player.Velocity)<.0001f,
                "Before velocity="+velocity+", after="+player.Velocity+", height="+position.y);
            yield return null;Keys();
            Check("jump continues after switching",player.transform.position.y>position.y&&player.transform.position.z>position.z,"Jumping and forward motion continue on Tempo.");
            player.Cooldowns[0]=3;player.Cooldowns[1]=5;player.SwitchHero(1);float shade=player.Cooldowns[0],halo=player.Cooldowns[1];
            yield return new WaitForSeconds(.25f);
            float shadeSpent=shade-player.Cooldowns[0],haloSpent=halo-player.Cooldowns[1];
            Check("cooldowns remain independent across switching",shadeSpent>.15f&&haloSpent>.15f&&Mathf.Abs(shadeSpent-haloSpent)<.03f&&Mathf.Abs(player.Cooldowns[1]-player.Cooldowns[0]-2)<.03f,
                "Shade="+player.Cooldowns[0]+", Halo="+player.Cooldowns[1]);
        }

        IEnumerator ShadowGate()
        {
            var gate=FindObjectsByType<ShiftShadowGate>(FindObjectsSortMode.None).OrderBy(x=>x.transform.position.z).First();
            ReadyAt(new Vector3(0,.18f,10.3f),1);yield return WaitFrames(2);
            Vector3 before=player.transform.position;bool wrong=gate.TryActivate(player);
            Check("shadow gate rejects wrong hero",!wrong&&Vector3.Distance(before,player.transform.position)<.001f,"Halo cannot cross the shadow membrane.");
            player.SwitchHero(0);bool used=player.UseAbility();
            Check("Shade phases through designated gate",used&&player.transform.position.z>gate.transform.position.z&&gate.HasBeenCrossed&&player.Cooldowns[0]>3,
                "Gate z="+gate.transform.position.z+", player="+player.transform.position);
            ReadyAt(new Vector3(0,.18f,-2),0);before=player.transform.position;
            Check("Shade cannot phase without a shadow gate",!player.UseAbility()&&Vector3.Distance(before,player.transform.position)<.001f,"E with no nearby designated device must fail.");
            yield return null;
        }

        IEnumerator LightBridge()
        {
            var light=FindObjectsByType<ShiftLightBridge>(FindObjectsSortMode.None).OrderBy(x=>x.transform.position.z).First();
            light.SetRevealed(false);ReadyAt(new Vector3(0,.18f,32.8f),0);
            Check("light device rejects wrong hero",!light.TryActivate(player)&&!light.Revealed,"Shade cannot reveal Halo's bridge.");
            player.SwitchHero(1);bool used=player.UseAbility();Physics.SyncTransforms();
            bool collider=light.Bridge.GetComponentsInChildren<Collider>().Any(c=>c.enabled&&c.gameObject.activeInHierarchy);
            bool floor=Physics.Raycast(new Vector3(0,3,45.5f),Vector3.down,out var hit,5,~0,QueryTriggerInteraction.Ignore);
            Check("Halo reveals a physical bridge",used&&light.Revealed&&light.Bridge.activeSelf&&collider&&floor,"Collider="+collider+", floor="+(floor?hit.point.ToString():"none"));
            ReadyAt(new Vector3(0,.18f,38),1);int deaths=game.Deaths;
            yield return WalkForwardTo(53.5f,5f);
            Check("light bridge supports traversal",player.transform.position.z>=53.5f&&player.transform.position.y>-.3f&&game.Deaths==deaths,"End position="+player.transform.position);
        }

        IEnumerator Frost()
        {
            var frost=FindFirstObjectByType<ShiftFrostMechanism>();frost.Phase=0;frost.Unfreeze();
            ReadyAt(new Vector3(0,.18f,69),2);yield return null;
            bool used=player.UseAbility();Quaternion rotation=frost.MovingBridge.rotation;
            yield return new WaitForSeconds(.3f);
            Check("Iris freezes a moving mechanism",used&&frost.IsFrozen&&Quaternion.Angle(rotation,frost.MovingBridge.rotation)<.01f,"Frozen seconds="+frost.FrozenRemaining);
            var otherObject=new GameObject("Validation second stasis anchor");otherObject.transform.position=new Vector3(40,0,70);
            var other=otherObject.AddComponent<ShiftFrostMechanism>();other.MovingBridge=new GameObject("Validation second span").transform;other.MovingBridge.SetParent(other.transform,false);
            player.FrozenTarget=null;bool second=other.TryActivate(player);
            Check("Iris can freeze only one target after rewind",second&&other.IsFrozen&&!frost.IsFrozen,"First frozen="+frost.IsFrozen+", second frozen="+other.IsFrozen+"; cached target cleared first.");
            other.Unfreeze();Destroy(otherObject);
            frost.Phase=0;frost.TryActivate(player);frost.MovingBridge.rotation=Quaternion.identity;
            ReadyAt(new Vector3(0,.25f,72.8f),2);int deaths=game.Deaths;
            yield return WalkForwardTo(90.5f,5f);
            Check("frozen bridge supports traversal",player.transform.position.z>=90.5f&&player.transform.position.y>-.3f&&game.Deaths==deaths,"End position="+player.transform.position);
        }

        IEnumerator Plants()
        {
            var plant=FindFirstObjectByType<ShiftPlantMechanism>();plant.SetForm(false);
            ReadyAt(new Vector3(0,.18f,102),3);bool bridge=player.UseAbility();Physics.SyncTransforms();
            Check("Flora grows bridge form",bridge&&plant.BridgeForm&&plant.Bridge.activeSelf&&!plant.Ladder.activeSelf,"Living bridge active; ladder inactive.");
            int deaths=game.Deaths;yield return WalkForwardTo(115.6f,5f);
            Check("living bridge supports traversal",player.transform.position.z>=115.6f&&player.transform.position.y>-.3f&&game.Deaths==deaths,"End position="+player.transform.position);
            if(player.Cooldowns[3]>0)yield return new WaitForSeconds(player.Cooldowns[3]+.1f);
            bool ladder=player.UseAbility();Physics.SyncTransforms();
            Check("far bud changes bridge to ladder",ladder&&!plant.BridgeForm&&!plant.Bridge.activeSelf&&plant.Ladder.activeSelf,"Relay uses the same plant state, not a second independent mechanism.");
            yield return WalkForwardTo(126,6f);
            Check("vine ladder is physically climbable",player.transform.position.z>=125.7f&&player.transform.position.y>4.2f&&game.Deaths==deaths,"Actual CharacterController end position="+player.transform.position);
        }

        IEnumerator Rewind()
        {
            var gate=FindObjectsByType<ShiftShadowGate>(FindObjectsSortMode.None).OrderBy(x=>x.transform.position.z).First();
            var light=FindObjectsByType<ShiftLightBridge>(FindObjectsSortMode.None).OrderBy(x=>x.transform.position.z).First();
            var enemy=FindObjectsByType<ShiftEnemy>(FindObjectsInactive.Include,FindObjectsSortMode.None).First();
            ReadyAt(new Vector3(0,.18f,0),4);enemy.gameObject.SetActive(true);enemy.Health=enemy.MaxHealth;gate.HasBeenCrossed=false;light.SetRevealed(false);game.Coins=41;
            game.SetCheckpoint("validation-earlier",player.transform.position,"Validation earlier checkpoint",0);
            var coinsBefore=new HashSet<int>(FindObjectsByType<ShiftCoin>(FindObjectsInactive.Include,FindObjectsSortMode.None).Select(x=>x.GetInstanceID()));
            game.Coins=73;enemy.ReceiveDamage(10000,player.transform.position,true);gate.HasBeenCrossed=true;light.SetRevealed(true);
            game.SetCheckpoint("validation-latest",new Vector3(0,.18f,8),"Validation latest checkpoint",1);
            game.Coins=99;player.Cooldowns[0]=2.7f;player.Cooldowns[4]=0;
            bool used=player.UseAbility();
            Check("Tempo rewinds to the checkpoint before latest",used&&game.CheckpointName=="validation-earlier"&&Vector3.Distance(player.transform.position,new Vector3(0,.18f,0))<.05f,
                "Checkpoint="+game.CheckpointName+", position="+player.transform.position);
            Check("rewind restores coins, enemy and gate states",game.Coins==41&&enemy.IsAlive&&Mathf.Approximately(enemy.Health,enemy.MaxHealth)&&!gate.HasBeenCrossed&&!light.Revealed,
                "Coins="+game.Coins+", enemy HP="+enemy.Health+", gate="+gate.HasBeenCrossed+", bridge="+light.Revealed);
            Check("rewind preserves other cooldowns and charges Tempo",Mathf.Abs(player.Cooldowns[0]-2.7f)<.02f&&player.Cooldowns[4]>19.9f,
                "Shade CD="+player.Cooldowns[0]+", Tempo CD="+player.Cooldowns[4]);
            bool extraDrop=FindObjectsByType<ShiftCoin>(FindObjectsSortMode.None).Any(c=>!coinsBefore.Contains(c.GetInstanceID())&&c.DynamicDrop);
            Check("rewind removes later enemy drops",!extraDrop,"Newly spawned coins must not survive a rewind to before the kill.");
            yield return null;
        }

        IEnumerator CombatAndUpgrades()
        {
            var floor=GameObject.CreatePrimitive(PrimitiveType.Cube);floor.name="Validation combat floor";floor.transform.position=new Vector3(30,-.5f,0);floor.transform.localScale=new Vector3(20,1,30);
            var target=ShiftEnemy.Create(new Vector3(30,0,4),EnemyKind.Guard);target.name="Validation training guard";target.enabled=false;target.Health=target.MaxHealth=1000;
            yield return WaitFrames(3);
            float[] dealt=new float[5];
            for(int i=0;i<5;i++)
            {
                ReadyAt(new Vector3(30,.18f,i==2?.5f:i<3?1.7f:-5),i);yield return WaitFrames(2);SetAim(Vector3.forward);
                float before=target.Health;bool fired=player.Attack(false,0);
                yield return new WaitForSeconds(i<3?.08f:.85f);
                dealt[i]=before-target.Health;
                Check(ShiftGameController.Heroes[i].Name+" weapon deals damage",fired&&dealt[i]>0,"Damage="+dealt[i]+", weapon="+ShiftGameController.Heroes[i].Weapon);
            }
            ReadyAt(new Vector3(30,.18f,1.7f),1);SetAim(Vector3.forward);float hp=target.Health;bool heavy=player.Attack(true,1);yield return null;
            float chargedDamage=hp-target.Health;
            Check("charged attack increases damage",heavy&&chargedDamage>dealt[1]*1.5f,"Normal="+dealt[1]+", charged="+chargedDamage);
            game.Coins=100;float speed=player.MoveSpeed,maxHp=player.MaxHealth,damage=player.WeaponDamage;game.OpenShop();
            bool speedBuy=game.TryUpgrade(0),healthBuy=game.TryUpgrade(1),weaponBuy=game.TryUpgrade(2);
            Check("coins upgrade speed, health and weapon",speedBuy&&healthBuy&&weaponBuy&&player.MoveSpeed>speed&&player.MaxHealth>maxHp&&player.WeaponDamage>damage&&game.Coins==76,
                "Coins="+game.Coins+", speed="+player.MoveSpeed+", HP="+player.MaxHealth+", damage="+player.WeaponDamage);
            game.CloseMenus();target.gameObject.SetActive(false);
        }

        IEnumerator NoRegeneration()
        {
            ReadyAt(new Vector3(30,.18f,-7),1);player.GiveInvulnerability(0);game.Progress[1].Health=player.MaxHealth-30;player.TakeDamage(5);
            game.Progress[0].Health=60;
            float damaged=player.Health;yield return new WaitForSeconds(.8f);
            Check("health stays damaged immediately after combat",Mathf.Abs(player.Health-damaged)<.01f,"Health immediately after combat="+damaged+", after .8s="+player.Health);
            yield return new WaitForSeconds(7f);
            Check("active and reserve heroes do not regenerate",Mathf.Abs(player.Health-damaged)<.01f&&Mathf.Abs(game.Progress[0].Health-60)<.01f,"Active health before="+damaged+", after="+player.Health+"; inactive Shade="+game.Progress[0].Health);
            game.SetCheckpoint("validation-damaged",player.transform.position,"Damaged checkpoint",0);
            game.Progress[1].Health=1;game.Respawn();
            Check("respawn restores saved health without a free refill",Mathf.Abs(player.Health-damaged)<.01f,"Saved="+damaged+", respawn="+player.Health+", max="+player.MaxHealth);
        }

        IEnumerator Finish()
        {
            var beacon=FindFirstObjectByType<ShiftFinishBeacon>();ReadyAt(new Vector3(0,4.68f,188.7f),1);beacon.enabled=true;
            yield return WalkForwardTo(191,3f);
            Check("reaching the final beacon wins",game.Won&&game.Paused&&Time.timeScale==0,"Won="+game.Won+", player="+player.transform.position);
            Keys();
        }
    }
}
#endif
