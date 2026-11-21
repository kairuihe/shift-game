using System.Collections.Generic;
using UnityEngine;

namespace ShifterGame
{
    [RequireComponent(typeof(CharacterController))]
    public sealed partial class ShifterEnemy : MonoBehaviour
    {
        static readonly List<ShifterEnemy> active = new List<ShifterEnemy>();
        public static IReadOnlyList<ShifterEnemy> Active => active;
        public bool Alive { get; private set; } = true;
        public bool Alerted { get; private set; }
        public bool Archer { get; private set; }
        public EnemyRole Role { get; private set; }
        public float Health { get; private set; }
        public float Maximum { get; private set; }
        public CharacterController Body { get; private set; }
        public Vector3 Chest => transform.position+Vector3.up*.94f;
        public bool Winding => windup>0;
        public bool Frozen => frozenUntil>Time.time;
        [SerializeField] float guardHealth=87, archerHealth=56, guardSpeed=2.05f;
        [SerializeField] float guardDamage=15, guardReach=2.05f, attackWindup=.78f, bowWindup=1f;
        ShifterPlayer player;
        ShifterPose pose;
        LineRenderer warning, healthBack, healthFront, statusRing;
        Vector3 attackDir, knockback, home;
        float windup, recoverUntil, frozenUntil, stunUntil, freezeResist, stunResist, rootUntil, slowUntil;
        float vertical, damageFeedback, rememberUntil;
        Color intentColor = new Color(1f,.31f,.18f);
        bool initialized;
        ShifterSession Session => ShifterSession.I;

        public static ShifterEnemy Spawn(Vector3 feet,bool archer,Transform parent)
            => Spawn(feet,archer ? EnemyRole.Archer : EnemyRole.Guard,parent);

        public static ShifterEnemy Spawn(Vector3 feet,EnemyRole role,Transform parent)
            => Spawn(feet,role,parent,EncounterWard(parent?parent.gameObject.scene.name:"",role,feet));
        public static ShifterEnemy SpawnWarden(Vector3 feet, Transform parent)
            => Spawn(feet,EnemyRole.Warden,parent);

        void Awake()
        {
            Body=GetComponent<CharacterController>();
            Body.center=Vector3.up*.82f;Body.radius=.36f;Body.height=1.64f;
            Body.stepOffset=.28f;Body.slopeLimit=50;Body.skinWidth=.03f;Body.minMoveDistance=0;
        }
        void OnEnable() { if (!active.Contains(this)) active.Add(this); }
        void OnDisable() { active.Remove(this); }
        void Start() { if (!initialized) Setup(EnemyRole.Guard); }
        void Setup(EnemyRole role)
        {
            initialized=true;Role=role;Archer=role==EnemyRole.Archer;home=transform.position;
            Maximum=Archer?archerHealth:guardHealth;
            var model=ShifterAssets.Model(Archer || role==EnemyRole.Sapper ? "Archer":"Guard",transform);
            if (model!=null) pose=new ShifterPose(model);
            ConfigureTactics(model);
            Health=Maximum;
            transform.rotation=Quaternion.Euler(0,180,0);
            warning=ShifterCombat.NewLine("Attack intent",transform,.075f,intentColor);warning.enabled=false;
            healthBack=ShifterCombat.NewLine("Vitality bed",transform,.092f,new Color(.10f,.11f,.13f));
            healthFront=ShifterCombat.NewLine("Vitality",transform,.058f,new Color(1f,.67f,.3f));
            statusRing=ShifterCombat.NewLine("Restraint",transform,.085f,ShifterPlayer.Colors[2]);
            statusRing.enabled=false;healthBack.enabled=false;healthFront.enabled=false;
            recoverUntil=Time.time+1;
            pose?.Play("Idle",true);
        }

        void Update()
        {
            if(!Alive || Session==null || !Session.Playing || !Session.HasSigil) return;
            if(player==null) player=Object.FindFirstObjectByType<ShifterPlayer>();
            if(player==null) return;
            float dt=Time.deltaTime;
            Vector3 toward=player.transform.position-transform.position;
            Vector3 flat=Vector3.ProjectOnPlane(toward,Vector3.up);
            float distance=flat.magnitude;
            bool sees=distance <= (IsRanged?11.5f:8.5f) && Mathf.Abs(toward.y)<5 && LineOfSight(player.transform.position+Vector3.up*.94f);
            if(sees)
            {
                if(!Alerted && Session.IsCampaign) CallSquad();
                rememberUntil=Time.time+2;
            }
            Alerted=sees || (Time.time<rememberUntil && distance<13);
            bool immobilized=Time.time<frozenUntil || Time.time<stunUntil;
            float moveScale=Time.time<slowUntil?.70f:1f;
            Vector3 motion=Vector3.zero;
            if(immobilized)
            {
                CancelWindup();
                lungeRemaining=0;
                pose?.Play("Hurt");
            }
            else if(lungeRemaining>0)
            {
                motion=Lunge(dt);
            }
            else if(windup>0)
            {
                windup=Mathf.Max(0,windup-dt);
                DrawIntent();
                if(windup<=0) ResolveAttack();
            }
            else if(Alerted)
            {
                Vector3 facing=flat.sqrMagnitude<.005f?transform.forward:flat.normalized;
                transform.rotation=Quaternion.RotateTowards(transform.rotation,Quaternion.LookRotation(facing),300*dt);
                bool screened=Session.IsCampaign && Archer && AllyInLane(facing,distance);
                if(!screened && Time.time>=recoverUntil && sees && (IsRanged || (distance<=guardReach && Mathf.Abs(toward.y)<1.5f)) && CanCoordinateAttack())
                    BeginAttack(facing);
                else if(!IsRanged && distance>1.45f && Time.time>recoverUntil-.4f && Time.time>=rootUntil)
                {
                    Vector3 approach=Session.IsCampaign?ApproachLane(facing,distance):facing;
                    if(SafeFloor(approach))motion=approach*guardSpeed*moveScale;
                }
                else if(Session.IsCampaign && IsRanged && Time.time>=rootUntil)
                    motion=RangedFootwork(facing,distance,screened)*moveScale;
                else if(IsRanged && distance<(Role==EnemyRole.Sapper?4.5f:2.8f) && Time.time>=rootUntil)
                {
                    Vector3 step=-facing;
                    if((transform.position+step*.7f-home).sqrMagnitude<2.5f && SafeFloor(step)) motion=step*.95f*moveScale;
                }
            }
            if(!immobilized && windup<=0 && Time.time>=damageFeedback)
                pose?.Play(motion.sqrMagnitude>.02f?"Run":"Idle");
            if(Body.isGrounded && vertical<0) vertical=-2;
            vertical=Mathf.Max(-24,vertical-22*dt);
            Vector3 impulse=Vector3.zero;
            if(knockback.sqrMagnitude>.01f && SafeFloor(knockback.normalized)) impulse=knockback;
            knockback=Vector3.MoveTowards(knockback,Vector3.zero,8*dt);
            Body.Move((motion+impulse+Vector3.up*vertical)*dt);
            if(transform.position.y<home.y-6)
            {
                Body.enabled=false;transform.position=home;Body.enabled=true;vertical=-1;
            }
            UpdateStatus(immobilized);
        }

        bool SafeFloor(Vector3 direction)
        {
            return ShifterCombat.Ground(transform.position+Vector3.up*.58f+direction*.62f,1.16f,out _);
        }
        bool LineOfSight(Vector3 target)
        {
            Vector3 dir=target-Chest;float d=dir.magnitude;
            return d<.05f || ShifterCombat.StaticReach(Chest,dir.normalized,d)>=d-.12f;
        }
        void BeginAttack(Vector3 facing)
        {
            attackDir=Archer?(player.transform.position+Vector3.up*.9f-Chest).normalized:facing;
            windup=Archer?bowWindup:attackWindup;
            beganWindup=Time.time;
            if(Role==EnemyRole.Sapper)
            {
                mortarTarget=player.transform.position+Vector3.ClampMagnitude(Vector3.ProjectOnPlane(player.Velocity,Vector3.up)*.24f,.9f);
                if(ShifterCombat.Ground(mortarTarget+Vector3.up*1.8f,4f,out Vector3 floor)) mortarTarget=floor;
            }
            warning.enabled=true;
            pose?.Play("Charge",true);
            Session.Cue("warn",transform.position);DrawIntent();
            if(Session.IsCampaign)ShifterInk.InScene()?.EnemyTell(Role,Chest+Vector3.up*.16f,attackDir,false);
        }
        void DrawIntent()
        {
            if(Role==EnemyRole.Sapper)
                ShifterCombat.Circle(warning,mortarTarget+Vector3.up*.07f,JarRadius);
            else if(Role==EnemyRole.Lancer)
                DrawLanceLane();
            else if(Archer)
            {
                float distance=ShifterCombat.StaticReach(Chest,attackDir,Mathf.Min(11.8f,Vector3.Distance(Chest,player.transform.position+Vector3.up*.9f)+1));
                warning.positionCount=2;warning.SetPosition(0,Chest);warning.SetPosition(1,Chest+attackDir*distance);
            }
            else ShifterCombat.Fan(warning,transform.position+Vector3.up*.085f,attackDir,guardReach,SwingAngle);
            warning.widthMultiplier=.045f+.055f*Mathf.Abs(Mathf.Sin(windup*10));
        }
        void ResolveAttack()
        {
            warning.enabled=false;
            pose?.Play("Attack",true);damageFeedback=Time.time+.4f;
            recoverUntil=Time.time+(Archer?2.5f:1.25f);
            if(Session.IsCampaign)
            {
                ShifterInk.InScene()?.EnemyTell(Role,Chest,attackDir,true);
                if(Archer)recoverUntil=Time.time+2.12f;
                else if(Role==EnemyRole.Warden && Health<Maximum*.55f)recoverUntil=Time.time+.93f;
            }
            if(ReleaseTacticalAttack()) return;
            if(Archer)
            {
                ShifterCombat.Arrow(transform.parent,this,player,Chest+attackDir*.42f,attackDir);
                Session.Cue("shot",Chest);
            }
            else
            {
                Vector3 toward=player.transform.position-transform.position;
                var flat=Vector3.ProjectOnPlane(toward,Vector3.up);
                ShifterInk.InScene()?.Slash(false,transform.position,attackDir,guardReach,false,true);
                Session.Cue("swing",Chest);
                if(flat.magnitude<=guardReach+.22f && Mathf.Abs(toward.y)<1.45f &&
                    (flat.sqrMagnitude<.2f || Vector3.Angle(attackDir,flat)<SwingAngle*.5f+5f) && LineOfSight(player.transform.position+Vector3.up*.88f))
                    player.TakeDamage(guardDamage,attackDir);
            }
        }
        void CancelWindup() { windup=0;if(warning!=null) warning.enabled=false; }
        public bool Hit(float damage,Vector3 push,float freeze=0,float slow=0,float root=0,float stun=0,
            int attackingForm=-1,Vector3 incoming=default,Vector3? contact=null,bool skill=false,bool heavy=false)
        {
            if(!Alive || damage<=0) return false;
            Vector3 impactDir=incoming.sqrMagnitude>.0001f?incoming.normalized:transform.forward;
            if(WardLeft>0) return StrikeWard(damage,attackingForm,impactDir,contact??(Chest-impactDir*.35f),heavy,skill);
            if(Time.time<wardOpenedUntil)damage*=1.2f;
            damage=GuardDamage(damage,attackingForm,incoming,heavy,skill);
            Health=Mathf.Max(0,Health-damage);
            if(attackingForm>=0)
            {
                Vector3 dir=incoming.sqrMagnitude>.001f?incoming.normalized:transform.forward;
                ShifterInk.InScene()?.Contact(attackingForm,contact ?? (Chest-dir*.31f),dir,heavy);
                if(!skill) Session?.Level?.RecordWeaponHit(attackingForm,this);
            }
            else Session?.Cue("hit",Chest);
            if(Health<=0)
            {
                Alive=false;Alerted=false;CancelWindup();Body.enabled=false;
                statusRing.enabled=false;healthFront.enabled=false;healthBack.enabled=false;
                pose?.Play("Down",true);Session?.Cue("down",Chest);
                StartCoroutine(FadeOut());
                return true;
            }
            rememberUntil=Time.time+3;knockback=push;
            Control(freeze,slow,root,stun);
            if(windup<=0) { pose?.Play("Hurt",true);damageFeedback=Time.time+.14f; }
            return true;
        }
        System.Collections.IEnumerator FadeOut()
        {
            yield return new WaitForSeconds(1.05f);
            foreach(var r in GetComponentsInChildren<Renderer>(true)) r.enabled=false;
        }
        public void Control(float freeze,float slow,float root,float stun=0)
        {
            if(!Alive || WardLeft>0) return;
            if(freeze>0 && Time.time>=freezeResist)
            {
                frozenUntil=Time.time+freeze;freezeResist=frozenUntil+1;
                CancelWindup();recoverUntil=frozenUntil+.22f;
            }
            if(stun>0 && Time.time>=stunResist)
            {
                stunUntil=Time.time+stun;stunResist=stunUntil+1;
                CancelWindup();recoverUntil=Mathf.Max(recoverUntil,stunUntil+.22f);
            }
            if(root>0) rootUntil=Mathf.Max(rootUntil,Time.time+root);
            if(slow>0) slowUntil=Mathf.Max(slowUntil,Time.time+slow);
        }
        void UpdateStatus(bool locked)
        {
            statusRing.enabled=locked || Time.time<rootUntil;
            if(statusRing.enabled)
            {
                ShifterCombat.Tint(statusRing,Frozen?ShifterPlayer.Colors[2]:Time.time<rootUntil?ShifterPlayer.Colors[3]:ShifterPlayer.Colors[0]);
                ShifterCombat.Circle(statusRing,transform.position+Vector3.up*.14f,.53f);
            }
            bool show=Health<Maximum || Winding || (WardLeft>0 && WardLeft<WardMaximum);
            healthBack.enabled=show;healthFront.enabled=show;
            var cam=Camera.main;if(!show || cam==null) return;
            Vector3 center=transform.position+Vector3.up*(WardLeft>0?(Role==EnemyRole.Warden?2.25f:1.95f):2.22f);
            Vector3 start=center-cam.transform.right*.42f,end=center+cam.transform.right*.42f;
            healthBack.positionCount=healthFront.positionCount=2;
            healthBack.SetPosition(0,start);healthBack.SetPosition(1,end);
            Vector3 bias=-cam.transform.forward*.035f;
            healthFront.SetPosition(0,start+bias);healthFront.SetPosition(1,Vector3.Lerp(start,end,WardLeft>0?WardLeft/WardMaximum:Health/Maximum)+bias);
        }
    }
}
