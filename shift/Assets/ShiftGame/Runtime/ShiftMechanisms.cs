using System;
using System.Collections.Generic;
using UnityEngine;

namespace ShiftGame
{
    // Mechanisms keep their own state so Tempo can restore the whole encounter.
    public abstract class ShiftMechanism : MonoBehaviour, IAbilityTarget, IShiftRewindable
    {
        public abstract HeroId RequiredHero { get; }
        public abstract string Hint { get; }
        public abstract bool TryActivate(ShiftPlayer player);
        public abstract object CaptureState();
        public abstract void RestoreState(object state);
        protected void Tell(string text) { if (ShiftGameController.Instance) ShiftGameController.Instance.Toast(text); }
        protected static void Pulse(Vector3 point, Color color)
        {
            var fx = new GameObject("Element pulse").AddComponent<ShiftWorldPulse>();
            fx.Initialize(point, color);
        }
    }

    public sealed class ShiftShadowGate : ShiftMechanism
    {
        public Transform Membrane;
        public bool HasBeenCrossed;
        public float PassageDistance = 5.2f;
        public override HeroId RequiredHero => HeroId.Shade;
        public override string Hint => "Shade · E · Phase through the shadow gate";
        public override bool TryActivate(ShiftPlayer player)
        {
            if (player.CurrentHero != RequiredHero) return false;
            Vector3 local = transform.InverseTransformPoint(player.transform.position);
            if (Mathf.Abs(local.x) > 3.0f) { Tell("Stand in front of the violet shadow gate."); return false; }
            float side = local.z <= 0 ? 1 : -1;
            Vector3 destination = transform.TransformPoint(new Vector3(Mathf.Clamp(local.x,-1.2f,1.2f), .18f, side * PassageDistance * .5f));
            Pulse(player.transform.position + Vector3.up, ShiftWorld.Shadow);
            player.Teleport(destination);
            Pulse(destination + Vector3.up, ShiftWorld.Shadow);
            HasBeenCrossed = true;
            Tell("SHADOW STEP  ·  Only Shade can cross this veil.");
            return true;
        }
        public override object CaptureState() => HasBeenCrossed;
        public override void RestoreState(object state) { HasBeenCrossed = (bool)state; }
    }

    public sealed class ShiftLightBridge : ShiftMechanism
    {
        public GameObject Bridge;
        public GameObject Symbols;
        public bool Revealed;
        public override HeroId RequiredHero => HeroId.Halo;
        public override string Hint => "Halo · E · Reveal the hidden light bridge";
        public override bool TryActivate(ShiftPlayer player)
        {
            if (player.CurrentHero != RequiredHero) return false;
            if (Revealed) { Tell("This light bridge is already revealed."); return false; }
            SetRevealed(true);
            Pulse(transform.position + Vector3.up, ShiftWorld.Light);
            Tell("REVELATION  ·  A hidden path takes shape.");
            return true;
        }
        public void SetRevealed(bool value)
        {
            Revealed = value;
            if (Bridge) Bridge.SetActive(value);
            if (Symbols) Symbols.SetActive(value);
        }
        public override object CaptureState() => Revealed;
        public override void RestoreState(object state) { SetRevealed((bool)state); }
    }

    public sealed class ShiftFrostMechanism : ShiftMechanism
    {
        public Transform MovingBridge;
        public Renderer[] IceRenderers;
        public float FreezeDuration = 9f;
        public float Phase;
        public float FrozenRemaining;
        public float MaxAngle = 64;
        public bool IsFrozen => FrozenRemaining > 0;
        public override HeroId RequiredHero => HeroId.Iris;
        public override string Hint => "Iris · E · Freeze the bridge when it lines up";
        void Update()
        {
            if (Time.timeScale == 0) return;
            if (FrozenRemaining > 0)
            {
                FrozenRemaining = Mathf.Max(0,FrozenRemaining-Time.deltaTime);
                if (FrozenRemaining == 0) SetIce(false);
            }
            else Phase += Time.deltaTime * .35f;
            ApplyRotation();
        }
        void ApplyRotation() { if (MovingBridge) MovingBridge.localRotation = Quaternion.Euler(0,Mathf.Sin(Phase)*MaxAngle,0); }
        void SetIce(bool frozen)
        {
            if (IceRenderers == null) return;
            foreach (Renderer r in IceRenderers) if (r) r.sharedMaterial = frozen ? ShiftWorld.IceBrightMaterial : ShiftWorld.IceMaterial;
        }
        public void Unfreeze() { FrozenRemaining = 0; SetIce(false); }
        public override bool TryActivate(ShiftPlayer player)
        {
            if (player.CurrentHero != RequiredHero) return false;
            // Restoring a checkpoint can recreate a frozen state after the player
            // clears its cached target. Enforce exclusivity against world state.
            foreach (var other in FindObjectsByType<ShiftFrostMechanism>(FindObjectsInactive.Include,FindObjectsSortMode.None))
                if (other != this) other.Unfreeze();
            player.FrozenTarget = this;
            FrozenRemaining = FreezeDuration;
            SetIce(true);
            Pulse(MovingBridge.position + Vector3.up, ShiftWorld.Ice);
            Tell("STASIS  ·  One mechanism frozen for 9 seconds.");
            return true;
        }
        [Serializable] struct State { public float phase, remaining; }
        public override object CaptureState() => new State { phase=Phase,remaining=FrozenRemaining };
        public override void RestoreState(object state)
        {
            var s=(State)state; Phase=s.phase; FrozenRemaining=s.remaining; SetIce(IsFrozen); ApplyRotation();
        }
    }

    public sealed class ShiftPlantMechanism : ShiftMechanism
    {
        public GameObject Bridge;
        public GameObject Ladder;
        public bool BridgeForm;
        public override HeroId RequiredHero => HeroId.Flora;
        public override string Hint => BridgeForm ? "Flora · E · Grow the vine ladder" : "Flora · E · Unfurl the living bridge";
        public override bool TryActivate(ShiftPlayer player)
        {
            if (player.CurrentHero != RequiredHero) return false;
            SetForm(!BridgeForm);
            Pulse(transform.position+Vector3.up,ShiftWorld.Life);
            if (Ladder) Pulse(Ladder.transform.position+Vector3.up,ShiftWorld.Life);
            Tell(BridgeForm ? "BLOOM  ·  Cross the living bridge, then change it from the far bud." : "BLOOM  ·  Climb the vine ladder to the high garden.");
            return true;
        }
        public void SetForm(bool bridge) { BridgeForm=bridge; if (Bridge) Bridge.SetActive(bridge); if (Ladder) Ladder.SetActive(!bridge); }
        public override object CaptureState() => BridgeForm;
        public override void RestoreState(object state) { SetForm((bool)state); }
    }

    public sealed class ShiftAbilityRelay : MonoBehaviour, IAbilityTarget
    {
        public ShiftMechanism Target;
        public HeroId RequiredHero => Target.RequiredHero;
        public string Hint => Target.Hint;
        public bool TryActivate(ShiftPlayer player) => Target.TryActivate(player);
    }

    public sealed class ShiftCheckpointZone : MonoBehaviour, IShiftRewindable
    {
        public string Id;
        public string Objective;
        public int Stage;
        public Vector3 SafePosition;
        public float TriggerZ;
        public float HalfWidth=11;
        public bool Visited;
        void Update()
        {
            var game = ShiftGameController.Instance;
            if (!game || !game.Player || game.Paused || Visited || game.Won) return;
            Vector3 p=game.Player.transform.position;
            if (p.z >= TriggerZ && p.z < TriggerZ+5 && Mathf.Abs(p.x-transform.position.x)<HalfWidth && Mathf.Abs(p.y-SafePosition.y)<4)
            {
                // The visited flag must be part of the new checkpoint snapshot.
                Visited=true;
                game.SetCheckpoint(Id,SafePosition,Objective,Stage);
                PulseMarker();
            }
        }
        void PulseMarker() { var fx=new GameObject("Checkpoint ripple").AddComponent<ShiftWorldPulse>(); fx.Initialize(SafePosition,ShiftWorld.Light); }
        public object CaptureState() => Visited;
        public void RestoreState(object state) { Visited=(bool)state; }
    }

    public sealed class ShiftUpgradeShrine : MonoBehaviour, IShiftInteractable
    {
        public string Hint => "F · Spend coins to upgrade your current hero";
        public void Interact(ShiftPlayer player) { ShiftGameController.Instance.OpenShop(); }
    }

    public sealed class ShiftArenaSeal : MonoBehaviour, IShiftRewindable
    {
        public List<ShiftEnemy> Guardians=new List<ShiftEnemy>();
        public GameObject Barrier;
        public GameObject LockedSymbol;
        public bool Cleared;
        void Update()
        {
            if (Cleared || Guardians.Count==0) return;
            var game=ShiftGameController.Instance;
            if (!game || !game.Player || game.Player.transform.position.z<139) return;
            foreach(var enemy in Guardians) if(enemy && enemy.IsAlive) return;
            SetClear(true);
            game.Toast("ARENA CLEARED  ·  The summit seal is open.");
            game.Objective="Reach the summit: phase through the last veil, then reveal the final bridge.";
        }
        void SetClear(bool clear) { Cleared=clear; if(Barrier) Barrier.SetActive(!clear); if(LockedSymbol) LockedSymbol.SetActive(!clear); }
        public object CaptureState() => Cleared;
        public void RestoreState(object state) { SetClear((bool)state); }
    }

    public sealed class ShiftFinishBeacon : MonoBehaviour
    {
        public Transform Halo;
        void Update()
        {
            if(Halo) Halo.Rotate(Vector3.up,Time.deltaTime*20,Space.World);
            var game=ShiftGameController.Instance;
            if(!game || !game.Player || game.Won) return;
            Vector3 d=game.Player.transform.position-transform.position;
            if(new Vector2(d.x,d.z).magnitude<2.5f && Mathf.Abs(d.y)<3) game.Win();
        }
    }

    public sealed class ShiftWorldPulse : MonoBehaviour
    {
        float life;
        Transform ring;
        Material material;
        public void Initialize(Vector3 position,Color color)
        {
            transform.position=position+Vector3.up*.08f;
            material=ShiftWorld.MakeMaterial("Pulse",color,1);
            ring=ShiftWorld.Ring("Element wave",transform,Vector3.zero,.5f,.06f,material).transform;
        }
        void Update()
        {
            life+=Time.deltaTime;
            if(ring) ring.localScale=Vector3.one*(1+life*6);
            if(life>.55f) { if(material) Destroy(material); Destroy(gameObject); }
        }
    }

    public sealed class ShiftFloatDecoration : MonoBehaviour
    {
        public float Bob=.1f;
        public float Spin=15;
        Vector3 origin;
        float phase;
        void Start() { origin=transform.localPosition; phase=transform.position.x*1.73f+transform.position.z; }
        void Update() { transform.localPosition=origin+Vector3.up*Mathf.Sin(Time.time*1.4f+phase)*Bob; transform.Rotate(Vector3.up,Time.deltaTime*Spin,Space.World); }
    }
}
