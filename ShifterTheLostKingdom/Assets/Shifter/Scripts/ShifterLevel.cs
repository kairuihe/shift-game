using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;

namespace ShifterGame
{
    public sealed partial class ShifterLevel : MonoBehaviour
    {
        const int Sigil = 1, GuardDown = 2, Bridge = 4, Ladder = 8, FarBank = 16, ArcherDown = 32;
        static readonly Vector3 SealAt = new Vector3(0,0,-6.45f);
        static readonly Vector3 StoneAt = new Vector3(-1.65f,0,2.7f);
        static readonly Vector3 Slot = new Vector3(-1.65f,-1f,6);
        static readonly Vector3 RootAt = new Vector3(5.65f,0,3.04f);
        static readonly Vector3 ExitAt = new Vector3(0,0,18.15f);
        static readonly Vector3 WheelAt = new Vector3(-5.65f,1.48f,1.99f);
        const float Deck = 2.65f;

        public Vector3 Spawn => IsLegacy ? LegacySpawn : IsSequel ? SequelArrival : Crown ? CrownArrival : new Vector3(0,.10f,-12.5f);
        public Vector3 CheckpointSpawn => IsLegacy ? LegacyCheckpoint : IsSequel ? SequelCheckpoint : Crown ? CrownCheckpoint : Set(TrainingOpen) ? TrainingSpawn : Set(FarBank) ? new Vector3(-1.5f,.10f,10.1f) :
            Set(GuardDown) ? new Vector3(.1f,.10f,-.5f) :
            Set(Sigil) ? new Vector3(0,.10f,-6.35f) : Spawn;
        public int SaveFlags => flags;
        public string Objective => AnnexActive ? AnnexObjective : IsLegacy ? LegacyObjective : IsSequel ? SequelObjective : Crown ? CrownObjective : Set(TrainingOpen) ? TrainingObjective : !Set(Sigil) ? "Jump the gap and press F at the Fivefold Sigil" :
            !Set(GuardDown) ? "Defeat the rogue guard" :
            !Set(Bridge) && !Set(Ladder) ? "Push the stone with Stone or grow a ladder with Flora" :
            !Set(FarBank) ? "Cross the canal and climb to the lookout" :
            !Set(ArcherDown) ? "Defeat the archer on the platform" : "Press F at the north arch to enter the Fivefold Trials";
        public string Prompt { get; private set; } = "";
        int flags;
        readonly List<Object> owned = new List<Object>();
        GameObject seal, stone, vines, glyphs, wheel, signal;
        Collider barrier;
        ShifterEnemy guard, archer;
        Transform actions;
        float push = -1, growth = -1, freeze, wheelAngle, ladderY;
        bool climbing, restoring, enteredYard, built;
        bool Set(int flag) => (flags & flag) != 0;
        ShifterSession Session => ShifterSession.I;

        public void Build()
        {
            if (built) return;
            built = true;
            if (IsLegacy) { BuildLegacy(); return; }
            if (IsSequel) { BuildSequel(); return; }
            if (Crown) { BuildCrown(); return; }
            Palette();
            BuildArchitecture();
            actions = Node("Workshop Mechanisms", transform);
            seal = Model("Relief", actions, SealAt + Vector3.up * 1.10f, new Vector3(0,180,0), .83f);
            stone = Node("Sliding keystone",actions).gameObject;
            stone.transform.position=StoneAt;
            Model("Keystone",stone.transform,Vector3.zero,Vector3.zero,1,new Vector3(1.4f,1,2.04f));
            AddCollider(stone.transform,"Walkable cap",new Vector3(0,.5f,0),new Vector3(2.8f,1,4.1f));
            wheel=Model("CanalWheel",actions,WheelAt,new Vector3(0,180,0),1);
            BuildLadder(); BuildBarrier(); BuildGlyphs();
            signal=Node("Restored gate signal",actions).gameObject;
            var lightMesh=new ShifterMasonry();
            lightMesh.Column(ember,Vector3.up*.22f,.12f,.04f,.42f,6);
            lightMesh.Column(gold,Vector3.zero,.18f,.14f,.23f,6);
            lightMesh.Bake(signal.transform,owned);
            signal.transform.position = ExitAt + new Vector3(0,3.63f,.2f);
            signal.SetActive(false);
            BuildTrainingMechanisms();
        }

        public void RestoreCheckpoint(int restored)
        {
            if (!built) Build();
            if (IsLegacy) { RestoreLegacy(restored); return; }
            if (IsSequel) { RestoreSequel(restored); return; }
            if (Crown) { RestoreCrown(restored); return; }
            restoring=true;
            flags=restored;
            climbing=false;
            if (Session && Session.Player) Session.Player.OnLadder=false;
            push=growth=-1; freeze=0;
            seal.SetActive(!Set(Sigil));
            stone.transform.position = Set(Bridge)? Slot : StoneAt;
            vines.SetActive(Set(Ladder)); vines.transform.localScale=Vector3.one;
            glyphs.SetActive(false); signal.SetActive(Set(ArcherDown));
            if (guard) { guard.gameObject.SetActive(false); Destroy(guard.gameObject); }
            if (archer) { archer.gameObject.SetActive(false); Destroy(archer.gameObject); }
            guard=archer=null;
            ResetTraining();
            Populate();
            restoring=false;
        }
        void Populate()
        {
            if (Set(Sigil) && !Set(GuardDown) && !guard)
                guard=ShifterEnemy.Spawn(new Vector3(-1.15f,.08f,-1.23f),false,actions);
            if (Set(GuardDown) && !Set(ArcherDown) && !archer)
                archer=ShifterEnemy.Spawn(new Vector3(5.75f,Deck+.06f,10.4f),true,actions);
        }
        void Remember(int bit)
        {
            flags |= bit;
            if (!restoring) Session.Checkpoint();
        }
        void Update()
        {
            var game=Session;
            if (!built || !game || !game.Playing || !game.Player) return;
            var p=game.Player; var pos=p.transform.position;
            if(AnnexActive){UpdateAnnex(p);return;}
            if (IsLegacy) { UpdateLegacy(p); return; }
            if (IsSequel) { UpdateSequel(p); return; }
            if (Crown) { UpdateCrown(p); return; }
            if(pos.y < -1.55f || Mathf.Abs(pos.x)>12 || pos.z>110.8f || pos.z < -18.7f)
            {
                climbing=false; p.OnLadder=false; p.Warp(CheckpointSpawn);
                game.Notice("Back on safe ground"); return;
            }
            if (!enteredYard && pos.z >= -9f) { enteredYard=true; game.Cue("step",pos); }
            if (seal.activeSelf)
            {
                seal.transform.rotation=sealBaseRotation*Quaternion.Euler(0,Mathf.Sin(Time.time*.95f)*19,0);
                seal.transform.position=SealAt+Vector3.up*(1.16f+Mathf.Sin(Time.time*2.4f)*.085f);
            }
            UpdateMechanisms(p);
            if (Set(Sigil) && !Set(GuardDown) && guard && !guard.Alive)
            {
                Remember(GuardDown); Populate();
                game.Notice("Guard down. The stone rail and the roots both lead across the canal.");
            }
            if (Set(GuardDown) && !Set(ArcherDown) && archer && !archer.Alive)
            {
                Remember(ArcherDown); signal.SetActive(true);
                game.Cue("lock",ExitAt); game.Notice("North gate unlocked · Press F beneath the arch to enter the Fivefold Trials");
            }
            if (!Set(FarBank) && Set(GuardDown) && pos.z>8.25f && pos.y>-.18f)
                Remember(FarBank);
            UpdateTraining(p);
            Prompt=Context(p);
            if (Keyboard.current!=null && Keyboard.current.fKey.wasPressedThisFrame)
                Interact(p);
            if (climbing) Climb(p);
        }
        readonly Quaternion sealBaseRotation=Quaternion.Euler(0,180,0);
        static float Flat(Vector3 a,Vector3 b) => Vector2.Distance(new Vector2(a.x,a.z),new Vector2(b.x,b.z));
        string Context(ShifterPlayer p)
        {
            var pos=p.transform.position;
            if (Set(TrainingOpen) && pos.z>17.2f) return TrainingPrompt(p);
            if (climbing) return "W / S  Climb     Space  Jump off";
            if (!Set(Sigil)) return Flat(pos,SealAt)<2.15f ? "F  Pick up the Fivefold Sigil" :
                pos.z < -8.95f ? "WASD  Move     Space  Jump the gap" : "Approach the glowing sigil in the center";
            if (!Set(GuardDown)) return "Release LMB to attack. Hold and release to charge. Shift to change form.";
            if (Flat(pos,ExitAt)<2.45f) return Set(ArcherDown) ? "F  Enter the Fivefold Trials" : "Defeat the lookout archer first";
            if (Set(Ladder) && NearLadder(pos)) return "F  Climb the vine ladder";
            if (Flat(pos,RootAt)<3.35f && pos.y<1.1f && !Set(Ladder))
                return p.Form==3 ? "E  Grow a ladder from the roots" : "Switch to Flora and press E to grow a ladder";
            if (Flat(pos,StoneAt)<4.45f && pos.y<1.75f && !Set(Bridge))
                return p.Form==0 ? "Stand by the stone and press E to push it onto the rail" : "Switch to Stone and press E to push the block onto the rail";
            if (pos.x < -3.6f && pos.x > -7.55f && pos.z> -2.7f && pos.z<2.9f)
                return p.Form==1 ? "Halo · Press E to reveal the maintenance seal" : p.Form==2 ? "Iris · Aim at the sluice wheel and press E to freeze it" : "Trace · Press E to slip through the teal grate";
            if (!Set(FarBank) && Set(Bridge)) return "Cross the stone and take the steps on the right to the archer";
            if (!Set(FarBank) && Set(Ladder)) return "Press F at the foot of the ladder, then hold W to climb";
            return "";
        }
        bool NearLadder(Vector3 p) => Mathf.Abs(p.x-RootAt.x)<1.25f &&
            (p.y<1.25f ? Mathf.Abs(p.z-RootAt.z)<1.25f : Mathf.Abs(p.z-(RootAt.z+.6f))<1.30f) && p.y<Deck+.7f;
        public void Interact(ShifterPlayer p)
        {
            if(AnnexActive){InteractAnnex(p);return;}
            if (IsLegacy) { InteractLegacy(p); return; }
            if (IsSequel) { InteractSequel(p); return; }
            if (Crown) { InteractCrown(p); return; }
            var pos=p.transform.position;
            if (p.ShadowLeft>0 || climbing) return;
            if (!Set(Sigil) && Flat(pos,SealAt)<2.15f && pos.y<1.35f)
            {
                flags |= Sigil; seal.SetActive(false); Session.GainSigil();
                Populate(); Session.Checkpoint(); Session.Notice("The sigil awakens. A slow-moving guard approaches."); return;
            }
            if (Set(Ladder) && NearLadder(pos))
            {
                climbing=true; p.OnLadder=true; ladderY=pos.y>Deck*.60f?Deck-.08f:.04f;
                p.Warp(new Vector3(RootAt.x,ladderY,RootAt.z)); return;
            }
            if (Set(TrainingOpen) && Flat(pos,FinalExit)<2.6f && Mathf.Abs(pos.y)<1.1f)
            {
                if (Set(FinalClear)) Session.Finish(); else Session.Notice(TrainingObjective);
                return;
            }
            if (!Set(TrainingOpen) && Set(Sigil) && Flat(pos,ExitAt)<2.45f && Mathf.Abs(pos.y)<1.1f)
            {
                if (Set(ArcherDown) && Set(GuardDown))
                {
                    Remember(TrainingOpen); RefreshTrainingGates();
                    Session.Notice("Fivefold Trials open · Follow the brass rails to the hammer room");
                }
                else Session.Notice("The archer still guards the way out");
            }
        }
        void Climb(ShifterPlayer p)
        {
            var kb=Keyboard.current;
            if (kb==null) return;
            if (kb.spaceKey.wasPressedThisFrame)
            {
                climbing=false; p.OnLadder=false;
                p.Warp(new Vector3(RootAt.x,ladderY+.18f,RootAt.z-.75f)); return;
            }
            float dir=(kb.wKey.isPressed?1:0)-(kb.sKey.isPressed?1:0);
            if(dir==0) return;
            ladderY+=dir*3.6f*Time.deltaTime;
            if(ladderY>=Deck)
            {
                climbing=false;p.OnLadder=false;
                p.Warp(new Vector3(RootAt.x,Deck+.07f,4.4f)); return;
            }
            if(ladderY<=0)
            {
                climbing=false;p.OnLadder=false;
                p.Warp(new Vector3(RootAt.x,.07f,RootAt.z-.65f));return;
            }
            p.Warp(new Vector3(RootAt.x,ladderY,RootAt.z));
        }

        public bool UseSkill(int form,Vector3 feet,Vector3 aim)
        {
            if(AnnexActive)return AnnexSkill(form,feet);
            if (IsLegacy) return LegacySkill(form,feet,aim);
            if (IsSequel) return UseSequelSkill(form,feet,aim);
            if (Crown) return UseCrownSkill(form,feet,aim);
            if (!Set(Sigil)) return false;
            if (Set(TrainingOpen) && feet.z>20.35f) return TrainingSkill(form,feet,aim);
            if (form==0)
            {
                if(Set(Bridge) || push>=0 || Mathf.Abs(feet.x-StoneAt.x)>2.1f ||
                   feet.z<StoneAt.z-4.05f || feet.z>StoneAt.z+1.12f || feet.y>1.6f)
                { Session.Notice(Set(Bridge)?"The stone is locked in place":"Stand south of the stone by the canal or approach it from the side"); return false; }
                push=0; Session.Cue("push",StoneAt); return true;
            }
            if(form==3)
            {
                if(Set(Ladder)||growth>=0||Flat(feet,RootAt)>3.6f||feet.y>1.45f)
                { Session.Notice(Set(Ladder)?"The vine ladder is anchored":"Approach the green shoot on the right side of the canal");return false; }
                growth=0; vines.SetActive(true); vines.transform.localScale=new Vector3(1,.01f,1);
                Session.Cue("grow",RootAt);return true;
            }
            if(form==2)
            {
                var delta=WheelAt-feet;delta.y=0;
                var ray=WheelAt-(feet+Vector3.up*1.04f);
                if(delta.magnitude<5f && Vector3.Dot(delta.normalized,aim.normalized)>.75f &&
                    ShifterCombat.StaticReach(feet+Vector3.up*1.04f,ray.normalized,ray.magnitude)>=ray.magnitude-.10f)
                { freeze=4;Session.Notice("Sluice wheel frozen for 4 seconds"); }
            }
            return true;
        }
        public void SetShadowPass(bool active,Collider body)
        {
            if (IsLegacy) { if(archiveLatch && body)Physics.IgnoreCollision(archiveLatch,body,active); return; }
            if (IsSequel) return;
            if (Crown) { if (crownGrille && body) Physics.IgnoreCollision(crownGrille,body,active); return; }
            if(barrier && body) Physics.IgnoreCollision(barrier,body,active);
            if(phaseFence && body) Physics.IgnoreCollision(phaseFence,body,active);
        }
        public bool InShadowBarrier(Vector3 feet)
        {
            if (IsLegacy) return InsideGrille(archiveLatch,feet);
            if (IsSequel) return false;
            if (Crown) return InsideGrille(crownGrille,feet);
            return InsideGrille(barrier,feet) || InsideGrille(phaseFence,feet);
        }
        static bool InsideGrille(Collider grille, Vector3 feet)
        {
            if (!grille || !grille.enabled) return false;
            var b=grille.bounds;
            return Mathf.Abs(feet.x-b.center.x)<b.extents.x+.37f &&
                   Mathf.Abs(feet.z-b.center.z)<b.extents.z+.37f &&
                   feet.y < b.max.y && feet.y+1.7f>b.min.y;
        }
        void UpdateMechanisms(ShifterPlayer p)
        {
            if(push>=0)
            {
                push=Mathf.Min(1,push+Time.deltaTime*1.02f);
                var place=Vector3.Lerp(StoneAt,Slot,Mathf.SmoothStep(0,1,push));
                place.y=Mathf.Lerp(0,-1,Mathf.SmoothStep(0,1,Mathf.InverseLerp(.42f,.98f,push)));
                stone.transform.position=place;
                if(push>=1) { push=-1;Remember(Bridge);Session.Cue("lock",Slot);Session.Notice("Stone in place · Follow the gold rail across the canal"); }
            }
            if(growth>=0)
            {
                growth=Mathf.Min(1,growth+Time.deltaTime);
                vines.transform.localScale=new Vector3(1,Mathf.Max(.015f,Mathf.SmoothStep(0,1,growth)),1);
                if(growth>=1) { growth=-1;Remember(Ladder);Session.Cue("lock",RootAt);Session.Notice("Ladder secure · Press F to grab on, then hold W to climb"); }
            }
            if(freeze>0)freeze-=Time.deltaTime;else wheelAngle=(wheelAngle+42*Time.deltaTime)%360;
            if(wheel)wheel.transform.rotation=Quaternion.Euler(0,180,0)*Quaternion.AngleAxis(wheelAngle,Vector3.forward);
            var v=p.transform.position;
            bool reveal=p.LightLeft>0 && Flat(v,WheelAt)<6.5f && v.x>-7.3f && v.x < -4.15f && v.z<2.65f;
            if(reveal)
            {
                Vector3 target=new Vector3(-5.65f,.16f,.72f), ray=target-(v+Vector3.up*1.2f);
                if(Physics.Raycast(v+Vector3.up*1.2f,ray.normalized,out var hit,ray.magnitude-.09f,~0,QueryTriggerInteraction.Ignore))
                    reveal=hit.collider==p.Body;
            }
            if(glyphs.activeSelf!=reveal) glyphs.SetActive(reveal);
        }
        void OnDestroy()
        {
            foreach(var o in owned)
            {
                if(!o)continue;
#if UNITY_EDITOR
                if(UnityEditor.EditorUtility.IsPersistent(o))continue;
#endif
                if(Application.isPlaying)Destroy(o);else DestroyImmediate(o);
            }
        }
    }
}
