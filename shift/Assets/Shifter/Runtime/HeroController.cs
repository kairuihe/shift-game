using System;
using System.Collections;
using UnityEngine;
using UnityEngine.InputSystem;

namespace LostKingdom
{
    [Serializable] public sealed class HeroTuning
    {
        public string Name;public float Health,Speed,Damage,Range,ChargeTime,Cooldown,Windup,Recovery;
        public float ChargeMinDamage=30,ChargeMaxDamage=45,ChargeMinRadius=1,ChargeMaxRadius=2,ChargeRecovery=.5f;
        public HeroTuning(string n,float hp,float speed,float damage,float range,float charge,float cd,float windup,float recovery)
        {Name=n;Health=hp;Speed=speed;Damage=damage;Range=range;ChargeTime=charge;Cooldown=cd;Windup=windup;Recovery=recovery;}
        public static HeroTuning[] Defaults()=>new[]{new HeroTuning("Stone",200,.75f,55,3,1.8f,4,.4f,.5f){ChargeMinDamage=60,ChargeMaxDamage=100,ChargeMinRadius=3,ChargeMaxRadius=5,ChargeRecovery=.7f},new HeroTuning("Halo",100,1,20,7,1.5f,14,.12f,.23f){ChargeMinDamage=35,ChargeMaxDamage=65},new HeroTuning("Iris",120,1.1f,24,2,1.2f,8,.12f,.28f){ChargeMinDamage=30,ChargeMaxDamage=45,ChargeMinRadius=3,ChargeMaxRadius=3,ChargeRecovery=.45f},new HeroTuning("Flora",85,.95f,20,7,1.5f,6,.18f,.72f){ChargeMinDamage=25,ChargeMaxDamage=35,ChargeMinRadius=1.5f,ChargeMaxRadius=2.5f},new HeroTuning("Trace",80,1.25f,18,6,1.2f,10,.12f,.15f){ChargeMinDamage=20,ChargeMaxDamage=25,ChargeRecovery=.4f}};
    }
    [Serializable] public sealed class HeroState
    {
        public float Health,MaxHealth,Cooldown,AttackRecovery;public int SpeedLevel,HealthLevel,WeaponLevel;
    }
    [RequireComponent(typeof(CharacterController))]
    public sealed class HeroController:MonoBehaviour
    {
        public HeroTuning[] Tuning=HeroTuning.Defaults();
        public HeroState[] States=new HeroState[5];
        public int CurrentIndex{get;private set;}
        public float Health=>States[CurrentIndex].Health;public float MaxHealth=>States[CurrentIndex].MaxHealth;
        public float CurrentAttackRecovery=>Mathf.Max(globalRecovery,States[CurrentIndex].AttackRecovery);
        public float LightRemaining{get;private set;}public float PhaseRemaining{get;private set;}
        public bool IsPhasing=>PhaseRemaining>0;public bool IsCharging=>charging;public bool IsGrounded=>Controller&&Controller.isGrounded;
        public bool IsAiming{get;private set;}public bool IsClimbing=>climbing;
        public float Charge01=>charging?Mathf.Clamp01((Time.time-chargeStart)/chargeDuration):0;
        public Vector3 Velocity{get;private set;}public Vector3 AimDirection{get;set;}=Vector3.forward;
        public Vector3 AimPoint{get;private set;}
        public CharacterController Controller{get;private set;}
        public float MoveSpeed=>KingdomBalance.Active.BaseSpeed*Tuning[CurrentIndex].Speed*(1+.05f*States[CurrentIndex].SpeedLevel);
        public float WeaponMultiplier(int hero)=>1+.12f*States[hero].WeaponLevel;
        public bool TraceWeaponAway{get;set;}
        GameRoot game;Transform visual;GameObject[] models=new GameObject[5];
        Transform[] armsR=new Transform[5],armsL=new Transform[5],legsR=new Transform[5],legsL=new Transform[5],spines=new Transform[5],weapons=new Transform[5];
        Quaternion[] arBase=new Quaternion[5],alBase=new Quaternion[5],lrBase=new Quaternion[5],llBase=new Quaternion[5],spBase=new Quaternion[5];
        LineRenderer aimLine,chargeRing,playerRing;GameObject orb;Light orbLight;
        AudioSource chargeLoop,lightLoop,phaseLoop;
        KingdomAttackVfx chargeVfx;uint chargeLease;
        public bool ChargeVfxVisible=>chargeVfx&&chargeVfx.Active&&chargeVfx.Lease==chargeLease;
        readonly System.Collections.Generic.Dictionary<Renderer,Material[]> originalMaterials=new System.Collections.Generic.Dictionary<Renderer,Material[]>();
        readonly System.Collections.Generic.Dictionary<Material,Material> phaseMaterials=new System.Collections.Generic.Dictionary<Material,Material>();
        float vertical,globalRecovery,chargeStart,chargeDuration,shiftStart,groundGrace,attackStart,attackDuration,skillAnim,hitAnim,fullSound;
        float frozenUntil,stunUntil,rootUntil,slowUntil,slowAmount,freezeImmuneUntil,stunImmuneUntil,haloBoostUntil,lastHaloAttack;
        int haloCombo,attackHero;bool charging,shiftHeld,shiftOpened,heavyAnim,climbing,phaseWarning;
        Vector3 facing=Vector3.forward,lastSafePhase,climbBottom,climbTop,knockback;float climbT;
        Transform platform;Vector3 platformLocal,platformWorld;
        public void Initialize(GameRoot root)
        {
            game=root;var tuning=KingdomBalance.Active.Heroes;if(tuning!=null&&tuning.Length==5)Tuning=tuning;Controller=GetComponent<CharacterController>();Controller.height=1.8f;Controller.radius=.33f;Controller.center=Vector3.up*.9f;Controller.stepOffset=.32f;Controller.skinWidth=.035f;Controller.slopeLimit=52;
            for(int i=0;i<5;i++)if(States[i]==null)States[i]=new HeroState{Health=Tuning[i].Health,MaxHealth=Tuning[i].Health};
            visual=new GameObject("Five builder forms").transform;visual.SetParent(transform,false);
            for(int i=0;i<5;i++)
            {
                models[i]=KingdomEffects.Model(Tuning[i].Name,visual);models[i].transform.SetParent(visual,false);
                foreach(var c in models[i].GetComponentsInChildren<Collider>())Destroy(c);
                foreach(var a in models[i].GetComponentsInChildren<Animator>())a.enabled=false;
                armsR[i]=KingdomEffects.Find(models[i].transform,"ArmR");armsL[i]=KingdomEffects.Find(models[i].transform,"ArmL");legsR[i]=KingdomEffects.Find(models[i].transform,"LegR");legsL[i]=KingdomEffects.Find(models[i].transform,"LegL");spines[i]=KingdomEffects.Find(models[i].transform,"Spine");weapons[i]=KingdomEffects.Find(models[i].transform,"Weapon");
                arBase[i]=armsR[i]?armsR[i].localRotation:Quaternion.identity;alBase[i]=armsL[i]?armsL[i].localRotation:Quaternion.identity;lrBase[i]=legsR[i]?legsR[i].localRotation:Quaternion.identity;llBase[i]=legsL[i]?legsL[i].localRotation:Quaternion.identity;spBase[i]=spines[i]?spines[i].localRotation:Quaternion.identity;
                models[i].SetActive(i==0);
            }
            aimLine=KingdomEffects.Line("Exact attack preview",KingdomEffects.Colors[0]);aimLine.transform.SetParent(transform);aimLine.enabled=false;
            chargeRing=KingdomEffects.Line("Charge energy",KingdomEffects.Colors[0],.06f);chargeRing.transform.SetParent(transform);chargeRing.enabled=false;
            playerRing=KingdomEffects.Line("Player silhouette marker",KingdomEffects.Colors[0],.05f);playerRing.transform.SetParent(transform);
            KingdomAttackVfx.Warmup();lastSafePhase=transform.position;AimPoint=transform.position+Vector3.forward*6;
        }
        void Update()
        {
            if(!game)return;
            HandleShift();
            if(game.Paused||game.Dead||game.Completed){CancelCharge();aimLine.enabled=false;if(game.Dead)Animate();return;}
            float dt=Time.deltaTime;globalRecovery=Mathf.Max(0,globalRecovery-dt);
            foreach(var s in States){s.Cooldown=Mathf.Max(0,s.Cooldown-dt);s.AttackRecovery=Mathf.Max(0,s.AttackRecovery-dt);}
            UpdateDurations(dt);UpdateAim();Move();
            var kb=Keyboard.current;var mouse=Mouse.current;
            bool controlled=Time.time<frozenUntil||Time.time<stunUntil;
            if(!controlled)
            {
                if(kb!=null&&kb.eKey.wasPressedThisFrame)UseAbility();
                if(kb!=null&&kb.fKey.wasPressedThisFrame&&!IsPhasing)
                {
                    if(KingdomWorld.TryGetClimb(transform.position,out var bottom,out var top))BeginClimb(bottom,top);
                    else game.Interact();
                }
                IsAiming=mouse!=null&&mouse.rightButton.isPressed;
                if(mouse!=null&&mouse.leftButton.wasPressedThisFrame&&!IsPhasing&&CurrentAttackRecovery<=0&&!(CurrentIndex==4&&TraceWeaponAway))
                {charging=true;chargeStart=Time.time;chargeDuration=Tuning[CurrentIndex].ChargeTime;fullSound=0;if(CurrentIndex==1&&haloBoostUntil>Time.time){chargeDuration-=.3f;haloBoostUntil=0;}KingdomAudio.Play("charge_start",transform.position,CurrentIndex);}
                if(charging&&Time.time-chargeStart>=KingdomBalance.Active.ChargeThreshold&&!chargeLoop)chargeLoop=KingdomAudio.StartLoop("charge",transform.position,CurrentIndex);
                if(chargeLoop){chargeLoop.transform.position=transform.position;chargeLoop.pitch=Mathf.Lerp(.8f,1.2f,Charge01);}
                if(charging&&Time.time-chargeStart>=KingdomBalance.Active.ChargeThreshold)
                {if(!ChargeVfxVisible){chargeVfx=KingdomAttackVfx.Play(CurrentIndex,AttackVfxKind.Charge,transform.position,AimDirection,1,true,-1,transform);if(chargeVfx)chargeLease=chargeVfx.Lease;}if(ChargeVfxVisible)chargeVfx.SetCharge(Charge01,AimDirection);}
                if(charging&&Charge01>=1&&fullSound==0){fullSound=1;KingdomAudio.Play("charge_full",transform.position,CurrentIndex);KingdomAttackVfx.Play(CurrentIndex,AttackVfxKind.Impact,transform.position+Vector3.up*1.5f,AimDirection,.55f,true,.18f);}
                if(charging&&mouse!=null&&mouse.leftButton.wasReleasedThisFrame){bool heavy=Time.time-chargeStart>=KingdomBalance.Active.ChargeThreshold;float q=Charge01;CancelCharge();Attack(heavy,q);}
            }
            else CancelCharge();
            Animate();DrawPreview();
            if(transform.position.y< -9)game.PlayerDied();
        }
        void HandleShift()
        {
            var k=Keyboard.current;if(k==null)return;
            if(k.leftShiftKey.wasPressedThisFrame||k.rightShiftKey.wasPressedThisFrame){shiftHeld=true;shiftOpened=false;shiftStart=Time.unscaledTime;}
            if(shiftHeld&&!shiftOpened&&Time.unscaledTime-shiftStart>=KingdomBalance.Active.ShiftThreshold&&!game.Dead){shiftOpened=true;CancelCharge();game.OpenRoster();}
            if(shiftHeld&&!(k.leftShiftKey.isPressed||k.rightShiftKey.isPressed)){if(!shiftOpened&&!game.Paused&&!game.Dead)SwitchHero((CurrentIndex+1)%5);shiftHeld=false;}
        }
        void UpdateDurations(float dt)
        {
            float previousLight=LightRemaining;LightRemaining=Mathf.Max(0,LightRemaining-dt);
            if(lightLoop)lightLoop.transform.position=transform.position;
            if(previousLight>0&&LightRemaining<=0){KingdomAudio.StopLoop(lightLoop);lightLoop=null;KingdomAudio.Play("skill_end",transform.position,1);}
            if(phaseLoop)phaseLoop.transform.position=transform.position;
            if(orb){orb.SetActive(LightRemaining>0);orb.transform.position=transform.position+new Vector3(.5f,2.3f,.1f);}
            if(IsPhasing)
            {
                PhaseRemaining=Mathf.Max(0,PhaseRemaining-dt);
                if(!InsidePhaseBarrier())lastSafePhase=transform.position;
                if(PhaseRemaining<.6f&&!phaseWarning){phaseWarning=true;KingdomAudio.Play("phase_warning",transform.position,4);}
                if(PhaseRemaining<=0)
                {if(InsidePhaseBarrier()){Vector3 v=Velocity;float vy=vertical;Teleport(lastSafePhase);Velocity=v;vertical=vy;}KingdomWorld.SetPhasing(Controller,false);SetPhaseVisual(false);KingdomAudio.StopLoop(phaseLoop);phaseLoop=null;KingdomAudio.Play("skill_end",transform.position,4);}
            }
        }
        bool InsidePhaseBarrier()
        {foreach(var c in Physics.OverlapCapsule(transform.position+Vector3.up*.4f,transform.position+Vector3.up*1.4f,.34f,~0,QueryTriggerInteraction.Ignore))if(c.GetComponentInParent<PhaseBarrier>())return true;return false;}
        void UpdateAim()
        {
            var mouse=Mouse.current;var cam=Camera.main;if(mouse==null||!cam)return;
            var ray=cam.ScreenPointToRay(mouse.position.ReadValue());var ground=new Plane(Vector3.up,transform.position);
            if(ground.Raycast(ray,out float d))
            {Vector3 point=ray.GetPoint(d);float nearest=float.MaxValue;
                foreach(var hit in Physics.RaycastAll(ray,150,~0,QueryTriggerInteraction.Ignore))if(hit.normal.y>.5f&&!hit.collider.GetComponentInParent<HeroController>()&&!hit.collider.GetComponentInParent<KingdomEnemy>()&&hit.distance<nearest){nearest=hit.distance;point=hit.point;}
                Vector3 delta=point-transform.position;delta.y=0;if(delta.sqrMagnitude>.08f){AimDirection=delta.normalized;AimPoint=transform.position+Vector3.ClampMagnitude(delta,7);if(delta.magnitude<=7)AimPoint=new Vector3(AimPoint.x,point.y,AimPoint.z);}}
        }
        void Move()
        {
            var k=Keyboard.current;Vector2 axes=Vector2.zero;
            if(k!=null){axes.x=(k.dKey.isPressed?1:0)-(k.aKey.isPressed?1:0);axes.y=(k.wKey.isPressed?1:0)-(k.sKey.isPressed?1:0);}axes=Vector2.ClampMagnitude(axes,1);
            bool immobile=Time.time<frozenUntil||Time.time<stunUntil||Time.time<rootUntil;
            if(climbing)
            {
                if(k!=null&&k.spaceKey.wasPressedThisFrame){climbing=false;vertical=7;return;}
                if(!immobile)climbT=Mathf.Clamp01(climbT+axes.y*Time.deltaTime*2.8f/Mathf.Max(1,Vector3.Distance(climbBottom,climbTop)));
                Vector3 destination=Vector3.Lerp(climbBottom,climbTop,climbT);Controller.Move(destination-transform.position);Velocity=Vector3.up*axes.y*2.8f;
                if(climbT>=.995f){climbing=false;Controller.Move(Vector3.forward*.6f);vertical=-1;}else if(climbT<=0&&axes.y<0)climbing=false;return;
            }
            float speed=MoveSpeed*(IsPhasing?KingdomBalance.Active.TracePhaseSpeed:1)*(charging&&CurrentIndex==0?.5f:1)*(Time.time<slowUntil?1-slowAmount:1);
            Vector3 move=new Vector3(axes.x,0,axes.y)*speed;if(immobile)move=Vector3.zero;
            if(Controller.isGrounded){groundGrace=Time.time+.1f;if(vertical<0)vertical=-2;if(platform){Vector3 now=platform.TransformPoint(platformLocal);if((now-platformWorld).magnitude<2)Controller.Move(now-platformWorld);}}
            if(k!=null&&k.spaceKey.wasPressedThisFrame&&Time.time<groundGrace&&!immobile){vertical=KingdomBalance.Active.JumpSpeed;groundGrace=0;platform=null;KingdomAudio.Play("jump",transform.position,CurrentIndex);}
            vertical-=KingdomBalance.Active.Gravity*Time.deltaTime;Velocity=move+Vector3.up*vertical+knockback;knockback=Vector3.MoveTowards(knockback,Vector3.zero,Time.deltaTime*16);
            var flags=Controller.Move(Velocity*Time.deltaTime);if((flags&CollisionFlags.Above)!=0&&vertical>0)vertical=0;
            platform=null;if(Controller.isGrounded&&Physics.Raycast(transform.position+Vector3.up*.2f,Vector3.down,out var hit,.55f,~0,QueryTriggerInteraction.Ignore)){platform=hit.transform;platformLocal=platform.InverseTransformPoint(transform.position);platformWorld=transform.position;}
            if(move.sqrMagnitude>.1f&&!IsAiming&&!charging)facing=move.normalized;if(IsAiming||charging)facing=AimDirection;
            if(visual)visual.rotation=Quaternion.Slerp(visual.rotation,Quaternion.LookRotation(facing),Time.deltaTime*16);
        }
        public bool SwitchHero(int index)
        {
            if(index<0||index>=5||States[index].Health<=0||game.Dead)return false;
            CancelCharge();models[CurrentIndex].SetActive(false);CurrentIndex=index;models[index].SetActive(true);KingdomAudio.Play("switch",transform.position,index);return true;
        }
        public void CancelCharge(){if(chargeVfx){chargeVfx.Stop(chargeLease);chargeVfx=null;}charging=false;fullSound=0;if(chargeLoop){KingdomAudio.StopLoop(chargeLoop,.08f);chargeLoop=null;}if(chargeRing)chargeRing.enabled=false;}
        public bool Attack(bool heavy=false,float charge=1)
        {
            if(!game||game.Paused||game.Dead||IsPhasing||CurrentAttackRecovery>0||Time.time<frozenUntil||Time.time<stunUntil||(CurrentIndex==4&&TraceWeaponAway))return false;
            CancelCharge();int hero=CurrentIndex;float q=Mathf.Clamp01(charge),windup=heavy?.22f:Tuning[hero].Windup;
            float recovery=heavy?Tuning[hero].ChargeRecovery:Tuning[hero].Recovery;
            if(hero==1&&!heavy){if(Time.time-lastHaloAttack>1)haloCombo=0;lastHaloAttack=Time.time;recovery=haloCombo==2?.43f:.23f;}
            globalRecovery=windup+recovery;States[hero].AttackRecovery=globalRecovery;attackStart=Time.time;attackDuration=globalRecovery;attackHero=hero;heavyAnim=heavy;
            Vector3 direction=AimDirection;facing=direction;Vector3 target=AimPoint;int combo=haloCombo;
            if(hero==1&&!heavy)haloCombo=(haloCombo+1)%3;
            StartCoroutine(ReleaseAttack(hero,heavy,q,direction,target,windup,combo));return true;
        }
        IEnumerator ReleaseAttack(int hero,bool heavy,float q,Vector3 direction,Vector3 target,float windup,int combo)
        {
            yield return new WaitForSeconds(windup);if(game.Dead)yield break;
            Vector3 origin=transform.position;float mult=WeaponMultiplier(hero);Color color=KingdomEffects.Colors[hero];
            KingdomAudio.Play(heavy?"charge_release":"attack",origin,hero,q);
            float graphicSize=hero==0?(heavy?Mathf.Lerp(Tuning[0].ChargeMinRadius,Tuning[0].ChargeMaxRadius,q):Tuning[0].Range):hero==2?(heavy?Tuning[2].ChargeMaxRadius:Tuning[2].Range):hero==1?(heavy?.85f:.42f):hero==3?(heavy?.9f:.55f):.55f;
            KingdomAttackVfx.Play(hero,AttackVfxKind.Release,origin+(hero==3?Vector3.up*1.25f:Vector3.zero),direction,graphicSize,heavy,hero==0&&heavy?.55f:heavy?.42f:.27f);
            if(hero==0)
            {
                if(heavy){StartCoroutine(Shockwave(origin,Mathf.Lerp(Tuning[0].ChargeMinRadius,Tuning[0].ChargeMaxRadius,q),Mathf.Lerp(Tuning[0].ChargeMinDamage,Tuning[0].ChargeMaxDamage,q)*mult,q>=.999f));var cam=Camera.main?Camera.main.GetComponent<KingdomCamera>():null;if(cam)cam.Shake(.18f*q);}
                else Melee(origin,direction,Tuning[0].Range,100,Tuning[0].Damage*mult,hero,ControlKind.None,0,1.4f);
            }
            else if(hero==1)
            {
                if(heavy)KingdomProjectile.Launch(this,origin+Vector3.up*1.1f,direction,Tuning[1].Range,Mathf.Lerp(Tuning[1].ChargeMinDamage,Tuning[1].ChargeMaxDamage,q)*mult,hero,Mathf.Lerp(Tuning[1].ChargeMinRadius,Tuning[1].ChargeMaxRadius,q),q>=.999f);
                else if(combo==1){KingdomProjectile.Launch(this,origin+Vector3.up*1.1f+Vector3.Cross(Vector3.up,direction)*.18f,direction,Tuning[1].Range,Tuning[1].Damage*.6f*mult,hero);KingdomProjectile.Launch(this,origin+Vector3.up*1.1f-Vector3.Cross(Vector3.up,direction)*.18f,direction,Tuning[1].Range,Tuning[1].Damage*.6f*mult,hero);}
                else KingdomProjectile.Launch(this,origin+Vector3.up*1.1f,direction,Tuning[1].Range,Tuning[1].Damage*(combo==2?1.6f:1)*mult,hero,0,false,combo==2);
            }
            else if(hero==2)Melee(origin,direction,heavy?Tuning[2].ChargeMaxRadius:Tuning[2].Range,heavy?100:80,(heavy?Mathf.Lerp(Tuning[2].ChargeMinDamage,Tuning[2].ChargeMaxDamage,q):Tuning[2].Damage)*mult,hero,heavy?(q>=.999f?ControlKind.Freeze:ControlKind.Slow):ControlKind.None,heavy?(q>=.999f?.5f:1.5f):0,0);
            else if(hero==3)KingdomSeed.Launch(this,origin+Vector3.up*1.5f,target,heavy,q,mult);
            else {TraceWeaponAway=true;KingdomGlaive.Launch(this,origin+Vector3.up,direction,heavy,q,mult);}
        }
        public void EmpowerHalo(){haloBoostUntil=Time.time+3;}
        IEnumerator Shockwave(Vector3 origin,float radius,float damage,bool full)
        {
            var hit=new System.Collections.Generic.HashSet<KingdomEnemy>();float elapsed=0;
            while(elapsed<.45f){elapsed+=Time.deltaTime;float wave=radius*Mathf.Clamp01(elapsed/.45f);
                foreach(var e in KingdomEnemy.All)if(e&&e.IsAlive&&!hit.Contains(e)&&HorizontalDistance(e.transform.position,origin)<=wave&&Mathf.Abs(e.transform.position.y-origin.y)<2&&KingdomCombat.Clear(origin+Vector3.up,e.transform.position+Vector3.up,transform,e.transform)){hit.Add(e);e.Hit(new DamageInfo(damage,origin,0,full?ControlKind.Stun:ControlKind.None,full?.8f:0,2));}yield return null;}
        }
        public void Melee(Vector3 origin,Vector3 direction,float radius,float angle,float damage,int hero,ControlKind control,float duration,float push)
        {
            foreach(var e in KingdomEnemy.All)
            {if(!e||!e.IsAlive)continue;Vector3 d=e.transform.position-origin;d.y=0;if(d.magnitude>radius+.35f||Mathf.Abs(e.transform.position.y-origin.y)>2||Vector3.Angle(direction,d)>angle*.5f)continue;if(!KingdomCombat.Clear(origin+Vector3.up,e.transform.position+Vector3.up,transform,e.transform))continue;e.Hit(new DamageInfo(damage,origin,hero,control,duration,push));}
        }
        public bool UseAbility()
        {
            if(game.Paused||game.Dead||CurrentAttackRecovery>0||States[CurrentIndex].Cooldown>0||Time.time<frozenUntil||Time.time<stunUntil||IsPhasing)return false;
            int hero=CurrentIndex;bool success=false;
            if(hero==1)
            {
                LightRemaining=KingdomBalance.Active.HaloLightDuration;success=true;if(lightLoop)KingdomAudio.StopLoop(lightLoop);lightLoop=KingdomAudio.StartLoop("guiding_light",transform.position,1);
                if(!orb){orb=GameObject.CreatePrimitive(PrimitiveType.Sphere);orb.name="Guiding light";Destroy(orb.GetComponent<Collider>());orb.transform.localScale=Vector3.one*.28f;orb.GetComponent<Renderer>().sharedMaterial=KingdomEffects.Material(KingdomEffects.Colors[1]);orbLight=orb.AddComponent<Light>();orbLight.type=LightType.Point;orbLight.range=KingdomBalance.Active.HaloLightRadius;orbLight.intensity=2.4f;orbLight.color=KingdomEffects.Colors[1];}
                KingdomEffects.Burst(transform.position+Vector3.up,KingdomEffects.Colors[1],2,.25f);
            }
            else if(hero==4){PhaseRemaining=KingdomBalance.Active.TracePhaseDuration;phaseWarning=false;lastSafePhase=transform.position;KingdomWorld.SetPhasing(Controller,true);SetPhaseVisual(true);phaseLoop=KingdomAudio.StartLoop("shadow",transform.position,4);success=true;CancelCharge();}
            else
            {
                success=KingdomWorld.TryAbility(hero,transform.position,AimDirection);
                if(hero==2)
                {
                    float beamLength=KingdomBalance.Active.IrisBeamLength;Vector3 origin=transform.position+Vector3.up;Vector3 end=origin+AimDirection*beamLength;
                    foreach(var hit in Physics.RaycastAll(origin,AimDirection,beamLength,~0,QueryTriggerInteraction.Ignore))if(!hit.collider.GetComponentInParent<HeroController>()&&!hit.collider.GetComponentInParent<KingdomEnemy>()&&Vector3.Distance(origin,hit.point)<Vector3.Distance(origin,end))end=hit.point;
                    KingdomEffects.Beam(origin,end,KingdomEffects.Colors[2],.4f,.24f);
                    foreach(var e in KingdomEnemy.All){if(!e||!e.IsAlive)continue;Vector3 d=e.transform.position+Vector3.up-origin;float along=Vector3.Dot(d,AimDirection);float side=(d-AimDirection*along).magnitude;if(along>=0&&along<=beamLength&&side<=Mathf.Lerp(.3f,1,along/beamLength)&&KingdomCombat.Clear(origin,e.transform.position+Vector3.up,transform,e.transform)){e.Hit(new DamageInfo(KingdomBalance.Active.IrisBeamDamage*WeaponMultiplier(2),transform.position,2,ControlKind.Freeze,KingdomBalance.Active.IrisEnemyFreeze));success=true;}}
                    success=true; // The beam is a combat ability even without an environment target.
                }
            }
            if(success){States[hero].Cooldown=Tuning[hero].Cooldown;skillAnim=.4f;KingdomAudio.Play("skill_start",transform.position,hero);}else game.Notify("No valid device in reach. Observe its markings.","范围内没有有效机关，请观察结构标记。");
            return success;
        }
        public void TakeDamage(float damage){TakeDamage(damage,Vector3.zero);}
        public void TakeDamage(float damage,Vector3 force)
        {if(game.Dead||game.Completed||damage<=0)return;States[CurrentIndex].Health=Mathf.Max(0,Health-damage);knockback+=force;hitAnim=.22f;KingdomAudio.Play("hurt",transform.position,CurrentIndex);KingdomEffects.Burst(transform.position+Vector3.up,new Color(.65f,.06f,.08f),.45f,.16f);if(Health<=0){CancelCharge();KingdomAudio.Play("death",transform.position,CurrentIndex);game.PlayerDied();}}
        public void ApplyControl(ControlKind type,float duration,float strength=.3f)
        {
            if(type==ControlKind.Freeze&&Time.time>=freezeImmuneUntil){frozenUntil=Time.time+duration;freezeImmuneUntil=frozenUntil+KingdomBalance.Active.ControlImmunity;CancelCharge();}
            if(type==ControlKind.Stun&&Time.time>=stunImmuneUntil){stunUntil=Time.time+duration;stunImmuneUntil=stunUntil+KingdomBalance.Active.ControlImmunity;CancelCharge();}
            if(type==ControlKind.Root)rootUntil=Mathf.Max(rootUntil,Time.time+duration);
            if(type==ControlKind.Slow){slowAmount=Time.time<slowUntil?Mathf.Max(slowAmount,strength):strength;slowUntil=Mathf.Max(slowUntil,Time.time+duration);}
        }
        public void Teleport(Vector3 position){Controller.enabled=false;transform.position=position;Controller.enabled=true;platform=null;vertical=0;Velocity=Vector3.zero;lastSafePhase=position;}
        public void BeginClimb(Vector3 bottom,Vector3 top){if(IsPhasing)return;climbBottom=bottom;climbTop=top;climbT=Mathf.Clamp01(Vector3.Dot(transform.position-bottom,top-bottom)/(top-bottom).sqrMagnitude);climbing=true;CancelCharge();}
        public void Upgrade(int hero,int stat)
        {var s=States[hero];if(stat==0)s.SpeedLevel=Mathf.Min(3,s.SpeedLevel+1);if(stat==1){s.HealthLevel=Mathf.Min(3,s.HealthLevel+1);s.MaxHealth=Tuning[hero].Health+s.HealthLevel*20;}if(stat==2)s.WeaponLevel=Mathf.Min(3,s.WeaponLevel+1);}
        [Serializable] sealed class SavedHeroData { public HeroState[] states; public int selected; }
        public string CaptureState()=>JsonUtility.ToJson(new SavedHeroData{states=States,selected=CurrentIndex});
        public void RestoreState(string json,bool refill=false)
        {
            if(!string.IsNullOrEmpty(json)){var data=JsonUtility.FromJson<SavedHeroData>(json);if(data!=null&&data.states!=null&&data.states.Length==5){States=data.states;CurrentIndex=Mathf.Clamp(data.selected,0,4);}}
            for(int i=0;i<5;i++){if(States[i]==null)States[i]=new HeroState{Health=Tuning[i].Health,MaxHealth=Tuning[i].Health};if(models[i])models[i].SetActive(i==CurrentIndex);}
            if(refill)ResetForRetry();
        }
        public void ResetForRetry()
        {StopAllCoroutines();CancelCharge();foreach(var s in States){s.Health=s.MaxHealth;s.Cooldown=0;s.AttackRecovery=0;}globalRecovery=0;LightRemaining=PhaseRemaining=0;KingdomWorld.SetPhasing(Controller,false);SetPhaseVisual(false);KingdomAudio.StopLoop(lightLoop);KingdomAudio.StopLoop(phaseLoop);lightLoop=phaseLoop=null;TraceWeaponAway=false;frozenUntil=stunUntil=rootUntil=slowUntil=0;knockback=Vector3.zero;climbing=false;}
        public static float HorizontalDistance(Vector3 a,Vector3 b){a.y=0;b.y=0;return Vector3.Distance(a,b);}
        void DrawPreview()
        {
            Color color=KingdomEffects.Colors[CurrentIndex];playerRing.sharedMaterial=KingdomEffects.Material(color);KingdomEffects.Circle(playerRing,transform.position+Vector3.up*.055f,.5f);
            bool show=(IsAiming||charging)&&!IsPhasing;aimLine.enabled=show;chargeRing.enabled=false;
            if(chargeRing.enabled){chargeRing.sharedMaterial=KingdomEffects.Material(color);KingdomEffects.Circle(chargeRing,transform.position+Vector3.up*(1.1f+.2f*Mathf.Sin(Time.time*3)),.35f+.5f*Charge01);}
            if(!show)return;aimLine.sharedMaterial=KingdomEffects.Material(color);Vector3 start=transform.position+Vector3.up*.08f;bool heavy=charging&&Time.time-chargeStart>=KingdomBalance.Active.ChargeThreshold;float q=Charge01;
            if(CurrentIndex==0&&heavy)KingdomEffects.Circle(aimLine,start,Mathf.Lerp(Tuning[0].ChargeMinRadius,Tuning[0].ChargeMaxRadius,q));
            else if(CurrentIndex==0||CurrentIndex==2)KingdomEffects.Arc(aimLine,start,AimDirection,CurrentIndex==0?Tuning[0].Range:heavy?Tuning[2].ChargeMaxRadius:Tuning[2].Range,CurrentIndex==0||heavy?100:80);
            else if(CurrentIndex==3)
            {aimLine.loop=false;aimLine.positionCount=25;for(int i=0;i<25;i++){float t=i/24f;aimLine.SetPosition(i,Vector3.Lerp(transform.position+Vector3.up*1.5f,AimPoint,t)+Vector3.up*(4*t*(1-t)*2));}}
            else {aimLine.loop=false;aimLine.positionCount=2;Vector3 end=start+AimDirection*(Tuning[CurrentIndex].Range);foreach(var h in Physics.RaycastAll(start+Vector3.up*.9f,AimDirection,Tuning[CurrentIndex].Range,~0,QueryTriggerInteraction.Ignore))if(!h.collider.GetComponentInParent<HeroController>()&&Vector3.Distance(start,h.point)<Vector3.Distance(start,end))end=h.point-Vector3.up*.9f;aimLine.SetPosition(0,start);aimLine.SetPosition(1,end);}
            if(weapons[4])weapons[4].gameObject.SetActive(!TraceWeaponAway);
        }
        void Animate()
        {
            int i=CurrentIndex;float stride=Mathf.Sin(Time.time*11)*Mathf.Clamp01(new Vector2(Velocity.x,Velocity.z).magnitude/MoveSpeed)*30;
            Vector3 ar=new Vector3(-stride,0,0),al=new Vector3(stride,0,0),sp=Vector3.zero;float body=0;
            if(!IsGrounded&&!climbing){ar=new Vector3(-30,0,25);al=new Vector3(-30,0,-25);stride=vertical>0?22:-12;}
            if(climbing){ar.x=-145+stride;al.x=-145-stride;}
            if(charging&&Time.time-chargeStart>=KingdomBalance.Active.ChargeThreshold)
            {
                float q=Charge01;
                if(i==0){ar=new Vector3(-150*q,0,-15);al=new Vector3(-145*q,0,15);sp.x=-12;body=-.13f*q;}
                if(i==1){ar=new Vector3(-65,25,10);al=new Vector3(-80,-35,-15);sp.y=-18;}
                if(i==2){ar=new Vector3(-25,-65,-30);al=new Vector3(-35,30,0);sp.y=-35;body=-.08f;}
                if(i==3){ar=new Vector3(-140,0,35);al=new Vector3(-140,0,-35);sp.x=15;}
                if(i==4){ar=new Vector3(-30,-60,-35);al=new Vector3(-30,0,30);sp.y=-40;body=-.15f;}
            }
            float t=attackDuration>0?(Time.time-attackStart)/attackDuration:2;
            if(t>=0&&t<1&&i==attackHero)
            {
                float impact=Mathf.Clamp((heavyAnim?.22f:Tuning[i].Windup)/attackDuration,.1f,.8f);float strike=Mathf.SmoothStep(0,1,Mathf.Clamp01(t/impact));float settle=1-Mathf.SmoothStep(0,1,Mathf.InverseLerp(impact,1,t));float swing=Mathf.Sin(Mathf.Pow(t,.7f)*Mathf.PI);if(heavyAnim)
                {if(i==0){ar.x=al.x=Mathf.Lerp(-155,65,strike)*settle;sp.x=38*swing;body=-.25f*swing;}else if(i==1){ar.x=-90*swing;al.x=-80*swing;sp.x=15*swing;}else if(i==2){ar=new Vector3(-50,Mathf.Lerp(-95,100,t),-20);sp.y=70*swing;}else if(i==3){ar.x=al.x=Mathf.Lerp(-160,25,t);sp.x=-18*swing;}else{ar=new Vector3(-85*swing,120*swing,0);sp.y=50*swing;}}
                else
                {
                    if(i==0){ar=new Vector3(-55,Mathf.Lerp(-75,85,strike),-18)*settle;al=new Vector3(-50,Mathf.Lerp(-60,70,strike),18)*settle;sp.y=35*swing;body=-.06f*swing;}
                    else if(i==1){ar=new Vector3(-85*strike,25*(1-strike),-10)*settle;al=new Vector3(-45*swing,-20,0);sp.x=12*swing;}
                    else if(i==2){ar=new Vector3(-40,Mathf.Lerp(-80,95,strike),-30)*settle;al=new Vector3(-20,0,25)*swing;sp.y=40*swing;}
                    else if(i==3){ar=new Vector3(Mathf.Lerp(-145,25,strike),0,25)*settle;al=new Vector3(Mathf.Lerp(-135,15,strike),0,-25)*settle;sp.x=-15*swing;}
                    else {ar=new Vector3(-70*swing,Mathf.Lerp(-90,90,strike),-15)*settle;al=new Vector3(-25,0,35)*swing;sp.y=42*swing;body=-.08f*swing;}
                }
            }
            if(skillAnim>0){skillAnim-=Time.deltaTime;ar.x=-70;al.x=i==0?-70:-35;sp.x=i==0?22:8;}
            if(hitAnim>0){hitAnim-=Time.deltaTime;sp.x=-20;}
            if(game.Dead){sp.z=80;ar=al=Vector3.zero;}
            if(armsR[i])armsR[i].localRotation=arBase[i]*Quaternion.Euler(ar);if(armsL[i])armsL[i].localRotation=alBase[i]*Quaternion.Euler(al);
            if(legsR[i])legsR[i].localRotation=lrBase[i]*Quaternion.Euler(stride,0,0);if(legsL[i])legsL[i].localRotation=llBase[i]*Quaternion.Euler(-stride,0,0);
            if(spines[i])spines[i].localRotation=spBase[i]*Quaternion.Euler(sp);models[i].transform.localPosition=Vector3.up*body;
            if(weapons[4])weapons[4].gameObject.SetActive(!TraceWeaponAway);
        }
        void SetPhaseVisual(bool active)
        {
            if(active)
            {
                foreach(var model in models)foreach(var r in model.GetComponentsInChildren<Renderer>(true))
                {
                    if(originalMaterials.ContainsKey(r))continue;originalMaterials[r]=r.sharedMaterials;var mats=r.sharedMaterials;
                    for(int i=0;i<mats.Length;i++)
                    {
                        var original=mats[i];if(!phaseMaterials.TryGetValue(original,out var m))
                        {
                            m=new Material(Shader.Find("Universal Render Pipeline/Unlit"));Color source=original.HasProperty("_BaseColor")?original.GetColor("_BaseColor"):original.color;Color c=Color.Lerp(source,KingdomEffects.Colors[4],.4f);c.a=.42f;m.color=c;m.SetColor("_BaseColor",c);
                            m.SetFloat("_Surface",1);m.SetFloat("_SrcBlend",(float)UnityEngine.Rendering.BlendMode.SrcAlpha);m.SetFloat("_DstBlend",(float)UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha);m.SetFloat("_ZWrite",0);m.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");m.renderQueue=3000;phaseMaterials[original]=m;
                        }mats[i]=m;
                    }r.sharedMaterials=mats;
                }
            }
            else
            {
                foreach(var kv in originalMaterials)if(kv.Key)kv.Key.sharedMaterials=kv.Value;
                originalMaterials.Clear();foreach(var m in phaseMaterials.Values)Destroy(m);phaseMaterials.Clear();
            }
        }
        void OnDestroy(){if(chargeVfx)chargeVfx.Stop(chargeLease);SetPhaseVisual(false);KingdomAudio.StopLoop(chargeLoop);KingdomAudio.StopLoop(lightLoop);KingdomAudio.StopLoop(phaseLoop);if(orb)Destroy(orb);}
    }
}
