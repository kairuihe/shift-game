using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;

namespace ShiftGame
{
    public enum HeroId { Shade, Halo, Iris, Flora, Tempo }

    public interface IAbilityTarget
    {
        HeroId RequiredHero { get; }
        string Hint { get; }
        bool TryActivate(ShiftPlayer player);
    }
    public interface IShiftInteractable { string Hint { get; } void Interact(ShiftPlayer player); }
    public interface IShiftRewindable { object CaptureState(); void RestoreState(object state); }
    public interface IShiftDamageable { bool IsAlive { get; } void ReceiveDamage(float amount, Vector3 source, bool heavy); }

    [Serializable]
    public sealed class HeroDefinition
    {
        public string Name, ChineseName, Element, Weapon, Description;
        public Color Color;
        public float Cooldown, Damage, AttackInterval, Range, BaseSpeed, BaseHealth;
        public HeroDefinition(string name, string chinese, string element, string weapon, string description, Color color,
            float cooldown, float damage, float interval, float range, float speed, float health)
        { Name=name; ChineseName=chinese; Element=element; Weapon=weapon; Description=description; Color=color;
          Cooldown=cooldown; Damage=damage; AttackInterval=interval; Range=range; BaseSpeed=speed; BaseHealth=health; }
    }
    [Serializable]
    public sealed class HeroProgress
    {
        public float Health;
        public int SpeedLevel, HealthLevel, WeaponLevel;
        public HeroProgress Copy() { return new HeroProgress { Health=Health,SpeedLevel=SpeedLevel,HealthLevel=HealthLevel,WeaponLevel=WeaponLevel }; }
    }

    public sealed class ShiftGameController : MonoBehaviour
    {
        public static ShiftGameController Instance { get; private set; }
        public static readonly HeroDefinition[] Heroes = {
            new HeroDefinition("Shade", "暮影", "SHADOW / 暗影", "CLAYMORE / 双手剑", "化作影子，穿越指定影门。\nBecome a shadow and pass through shadow gates.",new Color(.62f,.36f,1f),3.5f,34f,.8f,3.2f,6.1f,125f),
            new HeroDefinition("Halo", "光环", "LIGHT / 光", "SWORD / 单手剑", "激活光之装置，显露隐藏光桥。\nReveal hidden bridges and symbols at light devices.",new Color(1f,.79f,.26f),5f,20f,.38f,2.6f,6.5f,105f),
            new HeroDefinition("Iris", "霜瞳", "FROST / 冰", "POLEARM / 长柄武器", "暂时冻结移动平台或旋转机关。\nFreeze one moving mechanism at a time.",new Color(.27f,.83f,1f),8f,24f,.54f,4f,6.3f,110f),
            new HeroDefinition("Flora", "繁枝", "LIFE / 生命", "BOW / 弓", "让特殊植物切换为桥或梯子。\nTransform special vines into a bridge or ladder.",new Color(.36f,.95f,.48f),7f,22f,.55f,16f,6.7f,95f),
            new HeroDefinition("Tempo", "时拍", "TIME / 时间", "CATALYST / 法器", "回到上一个存档点之前，恢复当时状态。\nRewind to the checkpoint before the latest one.",new Color(1f,.44f,.42f),20f,25f,.66f,13f,6.3f,100f)
        };

        public ShiftPlayer Player;
        [Range(0,1)] public int LevelIndex;
        public bool IsChallenge => LevelIndex == 1;
        public bool LevelMenuOpen { get; private set; }
        public string LevelTitle => IsChallenge ? "正式关 · 时序裂隙" : "教学关 · 五相浮岛";
        public int StageCount => IsChallenge ? 4 : 7;
        static bool enterSelectedLevel;
        public HeroProgress[] Progress = new HeroProgress[5];
        public Vector3 SpawnPoint;
        public int Coins, Stage, Deaths;
        public bool Paused { get; private set; }
        public bool RosterOpen { get; private set; }
        public bool ShopOpen { get; private set; }
        public bool Won { get; private set; }
        public string Objective = "穿越五座浮岛，抵达时序之门 / Reach the final gate";
        public string ToastText = "";
        public float ToastUntil;
        public float Elapsed { get; private set; }
        public string CheckpointName { get; private set; } = "起点 / Arrival";
        public int CheckpointCount { get { return snapshots.Count; } }
        public bool CanRewind { get { return snapshots.Count > 1; } }
        public float ShiftHoldProgress { get { return shiftHeld ? Mathf.Clamp01((Time.unscaledTime-shiftDown)/.28f) : 0; } }
        readonly List<RunSnapshot> snapshots = new List<RunSnapshot>();
        HashSet<string> reachedCheckpoints = new HashSet<string>();
        bool shiftHeld, longShift;
        float shiftDown;
        bool started;

        sealed class RunSnapshot
        {
            public string Id, Objective;
            public int Coins, Stage;
            public Vector3 Position;
            public HeroProgress[] Heroes;
            public HashSet<string> Reached;
            public Dictionary<MonoBehaviour,object> World = new Dictionary<MonoBehaviour,object>();
        }

        void Awake()
        {
            Instance=this;
            LevelMenuOpen=!enterSelectedLevel;
            enterSelectedLevel=false;
            SetPaused(LevelMenuOpen);
            Application.targetFrameRate=60;
            for(int i=0;i<5;i++) Progress[i]=new HeroProgress {Health=Heroes[i].BaseHealth};
        }
        IEnumerator Start()
        {
            ShiftWorld.Build(this);
            SpawnPoint=ShiftWorld.SpawnPoint;
            var go=new GameObject("SHIFT • Player");
            go.transform.position=SpawnPoint;
            Player=go.AddComponent<ShiftPlayer>();
            Player.Initialize(this);
            var cam=Camera.main;
            if(!cam) { var c=new GameObject("SHIFT • Camera"); cam=c.AddComponent<Camera>(); c.tag="MainCamera"; }
            if(!cam.GetComponent<AudioListener>()) cam.gameObject.AddComponent<AudioListener>();
            var follow=cam.GetComponent<ShiftCamera>();
            if(!follow) follow=cam.gameObject.AddComponent<ShiftCamera>();
            follow.Target=Player.transform;
            if(!GetComponent<ShiftAudio>()) gameObject.AddComponent<ShiftAudio>();
            yield return null;
            SetCheckpoint("arrival",SpawnPoint,IsChallenge ? "观察裂隙中的机关组合，找到通往核心的路线。" : "沿石板路径前进，抵达影门 / Follow the stone path to the shadow gate",0);
            Toast(IsChallenge ? "正式关 · 无自动回血。结合技能、掩体与蓄力攻击前进。" : "教学关 · 短按 SHIFT 切换，长按查看角色；无自动回血。",5f);
            started=true;
        }
        void Update()
        {
            if(!started) return;
            if(!Paused && !Won) Elapsed+=Time.deltaTime;
            var kb=Keyboard.current;
            if(kb==null) return;
            if(LevelMenuOpen)
            {
                if(kb.digit1Key.wasPressedThisFrame)LoadLevel(0);
                else if(kb.digit2Key.wasPressedThisFrame)LoadLevel(1);
                else if(kb.escapeKey.wasPressedThisFrame)CloseMenus();
                return;
            }
            bool pressed=kb.leftShiftKey.wasPressedThisFrame || kb.rightShiftKey.wasPressedThisFrame;
            bool down=kb.leftShiftKey.isPressed || kb.rightShiftKey.isPressed;
            if(pressed && !Won && !ShopOpen)
            { shiftHeld=true; longShift=false; shiftDown=Time.unscaledTime; }
            if(shiftHeld && down && !longShift && Time.unscaledTime-shiftDown >= .28f)
            { longShift=true; RosterOpen=true; ShopOpen=false; SetPaused(true); ShiftAudio.Play(ShiftSound.Menu); }
            if(shiftHeld && !down)
            {
                if(!longShift && !RosterOpen && !ShopOpen && !Won) SelectHero((Player.CurrentIndex+1)%5);
                shiftHeld=false;
            }
            if(kb.escapeKey.wasPressedThisFrame && !Won)
            {
                if(RosterOpen || ShopOpen || Paused) CloseMenus();
                else { RosterOpen=true; SetPaused(true); }
            }
            if(RosterOpen)
            {
                if(kb.digit1Key.wasPressedThisFrame) SelectHero(0);
                if(kb.digit2Key.wasPressedThisFrame) SelectHero(1);
                if(kb.digit3Key.wasPressedThisFrame) SelectHero(2);
                if(kb.digit4Key.wasPressedThisFrame) SelectHero(3);
                if(kb.digit5Key.wasPressedThisFrame) SelectHero(4);
            }
        }
        public void Toast(string message, float seconds=3.5f) { ToastText=message; ToastUntil=Time.unscaledTime+seconds; }
        public void SetPaused(bool value) { Paused=value; if(value && Player)Player.CancelCharge(); Time.timeScale=value?0:1; }
        public void CloseMenus() { RosterOpen=false; ShopOpen=false; LevelMenuOpen=false; if(!Won) SetPaused(false); }
        public void OpenLevelMenu() { RosterOpen=false; ShopOpen=false; LevelMenuOpen=true; SetPaused(true); }
        public void OpenRoster() { LevelMenuOpen=false; ShopOpen=false; RosterOpen=true; SetPaused(true); }
        public void LoadLevel(int index)
        {
            enterSelectedLevel=true;
            Time.timeScale=1;
            SceneManager.LoadScene(index==1?"SHIFT_Convergence":"SHIFT_Fivefold");
        }
        public void SelectHero(int index)
        {
            if(Player) Player.SwitchHero(Mathf.Clamp(index,0,4));
            CloseMenus();
        }
        public void OpenShop()
        { if(Won)return; ShopOpen=true; RosterOpen=false; SetPaused(true); ShiftAudio.Play(ShiftSound.Menu); }
        public int UpgradeCost(int stat)
        {
            int level=UpgradeLevel(stat);
            return 8+level*7;
        }
        public int UpgradeLevel(int stat)
        {
            if(!Player) return 0;
            var p=Progress[Player.CurrentIndex];
            return stat==0?p.SpeedLevel:stat==1?p.HealthLevel:p.WeaponLevel;
        }
        public bool TryUpgrade(int stat)
        {
            if(!ShopOpen || !Player || stat<0 || stat>2) return false;
            if(UpgradeLevel(stat)>=5) { Toast("此项已满级 / Maximum level"); return false; }
            int cost=UpgradeCost(stat);
            if(Coins<cost) { Toast("金币不足 / Not enough coins"); ShiftAudio.Play(ShiftSound.Deny); return false; }
            Coins-=cost;
            var p=Progress[Player.CurrentIndex];
            if(stat==0)p.SpeedLevel++;
            else if(stat==1) { p.HealthLevel++; p.Health+=20; }
            else p.WeaponLevel++;
            Toast("升级成功 / Upgrade complete");
            ShiftAudio.Play(ShiftSound.Upgrade);
            return true;
        }
        public void SetCheckpoint(string id, Vector3 position, string objective, int stage)
        {
            if(Won || reachedCheckpoints.Contains(id) || !Player) return;
            reachedCheckpoints.Add(id);
            Objective=objective; Stage=stage; CheckpointName=id;
            var snap=new RunSnapshot {Id=id,Position=position,Coins=Coins,Stage=stage,Objective=objective,
                Reached=new HashSet<string>(reachedCheckpoints), Heroes=new HeroProgress[5]};
            for(int i=0;i<5;i++) snap.Heroes[i]=Progress[i].Copy();
            foreach(var component in FindObjectsByType<MonoBehaviour>(FindObjectsInactive.Include,FindObjectsSortMode.None))
                if(component is IShiftRewindable target) snap.World[component]=target.CaptureState();
            snapshots.Add(snap);
            Toast("自动存档  ✓  " + objective,4f);
            ShiftAudio.Play(ShiftSound.Checkpoint);
        }
        public void EnterCombat()
        {
            string id="combat-"+Stage;
            if(reachedCheckpoints.Contains(id)||!Player)return;
            SetCheckpoint(id,Player.LastGroundPosition+Vector3.up*.12f,Objective,Stage);
            Toast("进入战斗 · 已自动存档 / Combat checkpoint saved",3.5f);
        }
        public bool RewindPrevious()
        {
            if(snapshots.Count<2) { Toast("还没有更早的存档 / No earlier checkpoint yet");return false; }
            snapshots.RemoveAt(snapshots.Count-1);
            Restore(snapshots[snapshots.Count-1]);
            Toast("时间回溯  ↶  已返回上一个存档点之前",4f);
            ShiftAudio.Play(ShiftSound.Rewind);
            return true;
        }
        public void Respawn()
        {
            Deaths++;
            if(snapshots.Count>0) Restore(snapshots[snapshots.Count-1]);
            else Player.Teleport(SpawnPoint);
            Toast("重新集结  ·  返回最近存档 / Restored latest checkpoint",4f);
            ShiftAudio.Play(ShiftSound.Rewind);
        }
        void Restore(RunSnapshot snap)
        {
            foreach(var projectile in FindObjectsByType<ShiftProjectile>(FindObjectsSortMode.None)) { projectile.gameObject.SetActive(false); Destroy(projectile.gameObject); }
            foreach(var coin in FindObjectsByType<ShiftCoin>(FindObjectsInactive.Include,FindObjectsSortMode.None))
                if(!snap.World.ContainsKey(coin) && coin.DynamicDrop) { coin.gameObject.SetActive(false); Destroy(coin.gameObject); }
            foreach(var pair in snap.World)
                if(pair.Key && pair.Key is IShiftRewindable target) target.RestoreState(pair.Value);
            Coins=snap.Coins; Stage=snap.Stage; Objective=snap.Objective; CheckpointName=snap.Id;
            reachedCheckpoints=new HashSet<string>(snap.Reached);
            for(int i=0;i<5;i++) Progress[i]=snap.Heroes[i].Copy();
            Player.Teleport(snap.Position);
            Player.GiveInvulnerability(2f);
            Player.FrozenTarget=null;
        }
        public void Win()
        {
            if(Won)return;
            Won=true; RosterOpen=false; ShopOpen=false; SetPaused(true);
            Toast(IsChallenge ? "裂隙已平息 / CONVERGENCE COMPLETE" : "教学完成 · 准备挑战时序裂隙",4);
            ShiftAudio.Play(ShiftSound.Victory);
        }
        public void RestartRun()
        { LoadLevel(LevelIndex); }
        void OnDestroy() { if(Instance==this) { Instance=null; Time.timeScale=1; } }
    }
}
