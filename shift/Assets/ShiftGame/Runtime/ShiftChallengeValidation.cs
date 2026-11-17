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
    public sealed class ShiftChallengeValidation : MonoBehaviour
    {
        const string Pending="SHIFT.ChallengeValidation.Pending";
        ShiftGameController g; ShiftPlayer p; Keyboard keyboard;
        ShiftValidation.Report report; float started;
        InputSettings.BackgroundBehavior oldBackground;
        InputSettings.EditorInputBehaviorInPlayMode oldEditor;
        bool inputInstalled;
        string ReportPath=>Path.GetFullPath("Temp/shift-challenge-validation.json");
        [InitializeOnLoadMethod] static void Hook(){EditorApplication.playModeStateChanged-=State;EditorApplication.playModeStateChanged+=State;}
        static void State(PlayModeStateChange s){if(s==PlayModeStateChange.EnteredPlayMode&&SessionState.GetBool(Pending,false)){SessionState.SetBool(Pending,false);EditorApplication.delayCall+=Begin;}}
        [MenuItem("SHIFT/Run Challenge Validation")] public static void RunFromEditor(){if(EditorApplication.isPlaying)Begin();else{SessionState.SetBool(Pending,true);EditorApplication.isPlaying=true;}}
        static void Begin(){new GameObject("Editor challenge validation").AddComponent<ShiftChallengeValidation>().StartCoroutineRunner();}
        void StartCoroutineRunner(){StartCoroutine(Run());}
        IEnumerator Run()
        {
            started=Time.realtimeSinceStartup;report=new ShiftValidation.Report{startedUtc=DateTime.UtcNow.ToString("O"),unityVersion=Application.unityVersion,scope="Formal level integration: real CharacterController walks shared light/stasis bridges, passes shadow walls, climbs plant ramps and attunes both sigils. Ability APIs and virtual keyboard used. Enemies are disabled and invulnerability enabled to isolate geometry. Final enemy removal tests seal gating only, not combat balance. Each encounter starts at its entrance if an earlier route fails."};Save();
            for(int i=0;i<300;i++){g=ShiftGameController.Instance;if(g&&g.Player&&g.CheckpointCount>0)break;yield return null;}
            Check("formal scene bootstraps",g&&g.Player&&g.IsChallenge,"Requires LevelIndex 1 and playable controller.");
            if(g&&g.Player&&g.IsChallenge)
            {
                p=g.Player;g.CloseMenus();
                foreach(var e in FindObjectsByType<ShiftEnemy>(FindObjectsInactive.Include,FindObjectsSortMode.None))e.enabled=false;
                oldBackground=InputSystem.settings.backgroundBehavior;oldEditor=InputSystem.settings.editorInputBehaviorInPlayMode;inputInstalled=true;
                InputSystem.settings.backgroundBehavior=InputSettings.BackgroundBehavior.IgnoreFocus;
                InputSystem.settings.editorInputBehaviorInPlayMode=InputSettings.EditorInputBehaviorInPlayMode.AllDeviceInputAlwaysGoesToGameView;
                keyboard=InputSystem.AddDevice<Keyboard>("SHIFT formal route keyboard");
                yield return Safe("refracted crossing",Crossing());
                yield return Safe("rootbound bastion",Bastion());
                yield return Safe("convergence court",Court());
            }
            Cleanup();report.status=report.failed==0?"passed":"failed";report.finishedUtc=DateTime.UtcNow.ToString("O");report.durationSeconds=Time.realtimeSinceStartup-started;Save();
            Debug.Log("[SHIFT CHALLENGE] "+report.status+" "+report.passed+" passed, "+report.failed+" failed");
            yield return new WaitForSecondsRealtime(.2f);EditorApplication.isPlaying=false;
        }
        IEnumerator Safe(string name,IEnumerator routine)
        {
            var stack=new Stack<IEnumerator>();stack.Push(routine);
            while(stack.Count>0){bool more=false;object item=null;Exception error=null;try{more=stack.Peek().MoveNext();if(more)item=stack.Peek().Current;}catch(Exception e){error=e;}
                if(error!=null){Check(name+" exception",false,error.ToString());Keys();break;}if(!more){stack.Pop();continue;}if(item is IEnumerator nested)stack.Push(nested);else yield return item;}
        }
        void Check(string name,bool passed,string details){report.checks.Add(new ShiftValidation.Result{name=name,passed=passed,details=details,elapsedSeconds=Time.realtimeSinceStartup-started});if(passed)report.passed++;else report.failed++;Debug.Log("[SHIFT CHALLENGE] "+(passed?"PASS ":"FAIL ")+name+" "+details);Save();}
        void Save(){File.WriteAllText(ReportPath,JsonUtility.ToJson(report,true));}
        void Keys(params Key[] keys){if(keyboard!=null)InputSystem.QueueStateEvent(keyboard,new KeyboardState(keys));}
        void Place(Vector3 position,int hero){Keys();g.CloseMenus();p.SwitchHero(hero);p.Teleport(position);p.GiveInvulnerability(240);Physics.SyncTransforms();}
        void Hero(int hero){p.SwitchHero(hero);}
        T Named<T>(string name) where T:Component{return FindObjectsByType<T>(FindObjectsInactive.Include,FindObjectsSortMode.None).First(x=>x.name==name);}
        IEnumerator Walk(Vector3 target,float timeout=6)
        {
            float end=Time.realtimeSinceStartup+timeout;
            while(Time.realtimeSinceStartup<end){Vector3 d=target-p.transform.position;d.y=0;if(d.magnitude<.28f)break;
                Vector2 input=ShiftCamera.MovementInput(d);
                var keys=new List<Key>();if(input.x>.18f)keys.Add(Key.D);else if(input.x<-.18f)keys.Add(Key.A);if(input.y>.18f)keys.Add(Key.W);else if(input.y<-.18f)keys.Add(Key.S);Keys(keys.ToArray());yield return null;}
            Keys();yield return null;
        }
        IEnumerator Align(ShiftFrostMechanism frost)
        {float end=Time.realtimeSinceStartup+13;while(Mathf.Abs(Mathf.DeltaAngle(0,frost.MovingBridge.localEulerAngles.y))>3&&Time.realtimeSinceStartup<end)yield return null;}
        IEnumerator AbilityWhenReady(int hero)
        {Hero(hero);if(p.Cooldowns[hero]>0)yield return new WaitForSeconds(p.Cooldowns[hero]+.04f);bool ok=p.UseAbility();Check("ability "+p.Definition.Name+" at "+p.transform.position,ok,"Cooldown now "+p.Cooldowns[hero]);yield return null;}
        IEnumerator Crossing()
        {
            Place(new Vector3(0,.18f,8),1);yield return Walk(new Vector3(0,0,11));
            var light=Named<ShiftLightBridge>("Refracted light engine");var frost=Named<ShiftFrostMechanism>("Refracted stasis engine");
            Check("same first bridge requires both elements",light.Bridge.transform==frost.MovingBridge&&!light.Revealed,"Halo visibility and Iris rotation share one span.");
            yield return AbilityWhenReady(1);yield return Align(frost);yield return AbilityWhenReady(2);
            Quaternion angle=frost.MovingBridge.rotation;yield return new WaitForSeconds(.2f);
            Check("first revealed bridge holds its frozen orientation",light.Revealed&&frost.IsFrozen&&Quaternion.Angle(angle,frost.MovingBridge.rotation)<.01f,"Angle="+frost.MovingBridge.eulerAngles+", remaining="+frost.FrozenRemaining);
            int deaths=g.Deaths;yield return Walk(new Vector3(0,0,32.2f),7);
            Check("walk across combined light and ice span",p.transform.position.z>31.8f&&p.transform.position.y>-.3f&&g.Deaths==deaths,"Position="+p.transform.position);
            yield return AbilityWhenReady(0);
            Check("switch to Shade crosses guarded bridgehead",p.transform.position.z>37,"Position="+p.transform.position);
            yield return AbilityWhenReady(3);yield return Walk(new Vector3(0,4.5f,48),6);
            Check("switch to Flora climbs to first high refuge",p.transform.position.y>4.2f&&p.transform.position.z>47.5f&&g.Deaths==deaths,"Position="+p.transform.position);
            Check("one checkpoint covers the composite encounter",g.Stage==1&&g.CheckpointName=="convergence-roots","Stage="+g.Stage+", checkpoint="+g.CheckpointName);
        }
        IEnumerator Bastion()
        {
            if(p.transform.position.z<46||p.transform.position.y<4)Place(new Vector3(0,4.68f,48),3);
            yield return Walk(new Vector3(-5,4.5f,53),4);yield return AbilityWhenReady(3);
            var plant=Named<ShiftPlantMechanism>("Seedlock bifurcating vine");Check("second vine grows bridge from near bud",plant.BridgeForm,"Plant bridge active="+plant.Bridge.activeSelf);
            int deaths=g.Deaths;yield return Walk(new Vector3(-5,4.5f,70),6);yield return Walk(new Vector3(-2.7f,4.5f,70),2);
            Check("plant bridge reaches left half of split chamber",p.transform.position.z>69.5f&&p.transform.position.y>4.2f,"Position="+p.transform.position);
            yield return AbilityWhenReady(0);Check("sideways shadow gate transfers to right half",p.transform.position.x>2.3f,"Position="+p.transform.position);
            yield return Walk(new Vector3(4.3f,4.5f,70),2);yield return AbilityWhenReady(1);
            var light=Named<ShiftLightBridge>("Seedlock remote light well");Check("lower Halo control reveals upper bridge",light.Revealed,"Bridge altitude="+light.Bridge.transform.position.y);
            yield return Walk(new Vector3(5,4.5f,72),2);yield return AbilityWhenReady(3);
            Check("far bud changes same vine into a ladder",!plant.BridgeForm&&!plant.Bridge.activeSelf&&plant.Ladder.activeSelf,"Shared plant state changed twice.");
            yield return Walk(new Vector3(5,9,83),5);Check("vine climbs second height tier",p.transform.position.y>8.7f&&p.transform.position.z>82.5f&&g.Deaths==deaths,"Position="+p.transform.position);
            yield return Walk(new Vector3(0,9,87),4);var frost=Named<ShiftFrostMechanism>("Storm gallery stasis");yield return Align(frost);yield return AbilityWhenReady(2);
            yield return Walk(new Vector3(0,9,109),7);Check("second light and ice combination reaches court",p.transform.position.y>8.7f&&p.transform.position.z>108.5f&&g.Deaths==deaths,"Position="+p.transform.position);
            Check("court checkpoint precedes final multi-solution room",g.Stage==2&&g.CheckpointName=="convergence-court","Stage="+g.Stage+", checkpoint="+g.CheckpointName);
        }
        IEnumerator Court()
        {
            if(p.transform.position.z<106||p.transform.position.y<8)Place(new Vector3(0,9.18f,109),1);
            var seal=FindFirstObjectByType<ShiftCircuitSeal>();var beacon=FindFirstObjectByType<ShiftFinishBeacon>();
            Check("final seal requires two sigils and six live guardians",seal.Relays.Count==2&&seal.GuardiansRemaining==6&&seal.Barrier.activeSelf&&beacon.RequiredCircuit==seal,"Sigils="+seal.Relays.Count+", guardians="+seal.GuardiansRemaining);
            yield return Walk(new Vector3(0,9,112),3);yield return AbilityWhenReady(1);
            Check("Halo reveals both final objectives",seal.Relays.All(x=>x.gameObject.activeInHierarchy),"Both sigils visible.");
            yield return Walk(new Vector3(2,9,118),3);yield return Walk(new Vector3(-3.4f,9,120),4);yield return AbilityWhenReady(0);yield return Walk(new Vector3(-10.4f,9,120),3);
            Keys(Key.F);yield return null;Keys();yield return new WaitForSeconds(.1f);
            Check("Shade route physically reaches and interacts with left sigil",seal.AttunedCount==1&&p.transform.position.x< -9,"Position="+p.transform.position+", sigils="+seal.AttunedCount);
            yield return Walk(new Vector3(-8.6f,9,120),2);yield return AbilityWhenReady(0);yield return Walk(new Vector3(2,9,118),4);yield return Walk(new Vector3(9,9,118),4);yield return AbilityWhenReady(3);
            yield return Walk(new Vector3(9,13.5f,130),5);Keys(Key.F);yield return null;Keys();yield return new WaitForSeconds(.1f);
            Check("Flora route climbs terrace and interacts with right sigil",seal.AttunedCount==2&&p.transform.position.y>13.2f,"Position="+p.transform.position+", sigils="+seal.AttunedCount);
            Check("collecting sigils alone does not bypass combat",!seal.Cleared&&seal.Barrier.activeSelf,"Six guardians still gate the exit.");
            var rotors=FindObjectsByType<ShiftRotorHazard>(FindObjectsSortMode.None);Hero(2);rotors[0].Mechanism.TryActivate(p);rotors[1].Mechanism.TryActivate(p);
            Check("Iris freezes only one hazard or bridge at a time",rotors.Length==2&&FindObjectsByType<ShiftFrostMechanism>(FindObjectsInactive.Include,FindObjectsSortMode.None).Count(x=>x.IsFrozen)==1,"Frozen machinery count must be one across all categories.");
            object earlier=seal.Relays[0].CaptureState();seal.Relays[0].RestoreState(false);seal.Relays[0].RestoreState(earlier);
            Check("sigil state participates in checkpoint rewind",seal.Relays[0].Activated,"Restored attuned state.");
            // Isolated seal integration: combat AI is exercised by the separate charge/AI suite.
            foreach(var guardian in seal.Guardians)guardian.ReceiveDamage(100000,p.transform.position,true);
            yield return new WaitForSeconds(.3f);Check("both sigils and guardians unlock the actual exit",seal.Cleared&&!seal.Barrier.activeSelf&&g.Stage==3,"Cleared="+seal.Cleared+", stage="+g.Stage);
            yield return Walk(new Vector3(9,9,135),4);yield return Walk(new Vector3(0,9,135),4);yield return Walk(new Vector3(0,9,147),5);
            Check("walk through unlocked exit wins formal level",g.Won&&g.Paused,"Position="+p.transform.position+", won="+g.Won);
        }
        void Cleanup(){Keys();if(keyboard!=null&&keyboard.added)InputSystem.RemoveDevice(keyboard);keyboard=null;if(inputInstalled){InputSystem.settings.backgroundBehavior=oldBackground;InputSystem.settings.editorInputBehaviorInPlayMode=oldEditor;inputInstalled=false;}}
        void OnDestroy(){Cleanup();}
    }
}
#endif
