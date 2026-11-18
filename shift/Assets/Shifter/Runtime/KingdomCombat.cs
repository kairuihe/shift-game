using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace LostKingdom
{
    public enum EnemyKind{Chaser,Ranger,Armored,Charger,Patrol,Thorn,Turret,Veylan}
    public enum ControlKind{None,Freeze,Stun,Root,Slow}
    public struct DamageInfo
    {
        public float Amount,Duration,Push;public Vector3 Origin;public int Hero;public ControlKind Control;
        public DamageInfo(float amount,Vector3 origin,int hero,ControlKind control=ControlKind.None,float duration=0,float push=0)
        {Amount=amount;Origin=origin;Hero=hero;Control=control;Duration=duration;Push=push;}
    }
    public static class KingdomCombat
    {
        public static void ClearTransient()
        {
            KingdomAttackVfx.ClearAll();
            KingdomProjectile.ClearAll();
            foreach(var o in UnityEngine.Object.FindObjectsByType<KingdomSeed>(FindObjectsInactive.Include,FindObjectsSortMode.None))UnityEngine.Object.DestroyImmediate(o.gameObject);
            foreach(var o in UnityEngine.Object.FindObjectsByType<KingdomGlaive>(FindObjectsInactive.Include,FindObjectsSortMode.None))UnityEngine.Object.DestroyImmediate(o.gameObject);
            foreach(var o in UnityEngine.Object.FindObjectsByType<KingdomVineZone>(FindObjectsInactive.Include,FindObjectsSortMode.None))UnityEngine.Object.DestroyImmediate(o.gameObject);
            foreach(var o in UnityEngine.Object.FindObjectsByType<KingdomPulse>(FindObjectsInactive.Include,FindObjectsSortMode.None))UnityEngine.Object.DestroyImmediate(o.gameObject);
        }
        public static bool Clear(Vector3 a,Vector3 b,Transform source=null,Transform destination=null)
        {
            foreach(var h in Physics.RaycastAll(a,(b-a).normalized,Vector3.Distance(a,b),~0,QueryTriggerInteraction.Ignore))
            {
                if(!h.collider)continue;Transform t=h.collider.transform;
                if(source&&(t==source||t.IsChildOf(source)))continue;
                if(destination&&(t==destination||t.IsChildOf(destination)))continue;
                if(h.collider.GetComponentInParent<KingdomEnemy>()||h.collider.GetComponentInParent<HeroController>())continue;
                return false;
            }return true;
        }
        public static bool Wall(Vector3 start,Vector3 end,Transform owner,out RaycastHit nearest,float radius=.08f)
        {
            nearest=default;bool found=false;float d=float.MaxValue;
            foreach(var h in Physics.SphereCastAll(start,radius,(end-start).normalized,Vector3.Distance(start,end),~0,QueryTriggerInteraction.Ignore))
            {
                if(!h.collider||h.collider.GetComponentInParent<KingdomEnemy>()||h.collider.GetComponentInParent<HeroController>())continue;
                if(owner&&(h.transform==owner||h.transform.IsChildOf(owner)))continue;
                if(h.distance<d){d=h.distance;nearest=h;found=true;}
            }return found;
        }
        public static void Area(Vector3 point,float radius,DamageInfo damage,bool sight=true)
        {foreach(var e in KingdomEnemy.All)if(e&&e.IsAlive&&HeroController.HorizontalDistance(e.transform.position,point)<=radius+.3f&&Mathf.Abs(e.transform.position.y-point.y)<2.5f&&(!sight||Clear(point+Vector3.up,e.transform.position+Vector3.up,null,e.transform)))e.Hit(damage);}
    }
    public sealed class KingdomEnemy:MonoBehaviour
    {
        public static readonly List<KingdomEnemy> All=new List<KingdomEnemy>();
        public string StableId,PowerFlag;public EnemyKind Kind;public float Health,MaxHealth,Damage=15,Speed=2.2f,DetectionRange=10,Leash=13;
        public bool IsAlive=>Health>0&&gameObject.activeInHierarchy;
        public bool IsTelegraphing=>windup>0;public bool IsFrozen=>Time.time<frozenUntil;
        public bool Shielded=>Kind==EnemyKind.Veylan&&phase>=1&&!GameRoot.Instance.HasFlag("boss.power_cut");
        public int BossPhase=>phase;
        public Vector3 LockedDirection=>lockedDirection;
        Transform model;LineRenderer warning,bar;Vector3 home,lockedDirection,lockedTarget,push;CapsuleCollider body;
        float nextAttack,windup,recovery,rushLeft,frozenUntil,freezeImmuneUntil,stunUntil,stunImmuneUntil,rootUntil,slowUntil,slowAmount,seed;
        float flashTime,phaseSafeUntil;int attackIndex,phase;bool rushHit,initialized;Renderer[] renderers;Color[] colors;
        static float nextGroupAttack;
        public static KingdomEnemy Create(string id,Vector3 position,EnemyKind kind)
        {
            var go=new GameObject(id+" • "+kind);go.transform.position=position;var e=go.AddComponent<KingdomEnemy>();e.StableId=id;e.Kind=kind;e.Initialize();return e;
        }
        public void Initialize()
        {
            if(initialized)return;initialized=true;All.Add(this);home=transform.position;seed=UnityEngine.Random.value*10;
            var tuning=KingdomBalance.Active.Enemy(Kind);MaxHealth=tuning.Health;Health=MaxHealth;Damage=tuning.Damage;Speed=tuning.Speed;DetectionRange=tuning.DetectionRange;Leash=tuning.Leash;
            body=gameObject.AddComponent<CapsuleCollider>();body.center=Vector3.up*.85f;body.height=1.7f;body.radius=Kind==EnemyKind.Veylan?.65f:.45f;
            model=new GameObject("Enemy visual yaw").transform;model.SetParent(transform,false);KingdomEffects.Model(Kind.ToString(),model);
            foreach(var c in model.GetComponentsInChildren<Collider>())Destroy(c);
            foreach(var a in model.GetComponentsInChildren<Animator>())a.enabled=false;
            renderers=model.GetComponentsInChildren<Renderer>();colors=new Color[renderers.Length];for(int i=0;i<renderers.Length;i++)colors[i]=renderers[i].sharedMaterial.color;
            warning=KingdomEffects.Line("Enemy commitment warning",new Color(1,.22f,.15f),.09f);warning.transform.SetParent(transform);warning.enabled=false;
            bar=KingdomEffects.Line("Enemy vitality",new Color(.95f,.22f,.2f),.075f);bar.transform.SetParent(transform);bar.positionCount=2;
            nextAttack=Time.time+1.5f;
            if(GameRoot.Instance&&GameRoot.Instance.HasFlag("enemy."+StableId)){Health=0;gameObject.SetActive(false);}
        }
        void Update()
        {
            var game=GameRoot.Instance;if(!initialized||!game||!game.Player||game.Paused||game.Dead||game.Completed||!IsAlive)return;
            var p=game.Player;
            bool powered=string.IsNullOrEmpty(PowerFlag)||!game.HasFlag(PowerFlag);
            bar.SetPosition(0,transform.position+new Vector3(-.65f,Kind==EnemyKind.Veylan?3.4f:2.4f,0));bar.SetPosition(1,transform.position+new Vector3(-.65f+1.3f*Health/MaxHealth,Kind==EnemyKind.Veylan?3.4f:2.4f,0));
            if(!powered){warning.enabled=false;return;}
            float dt=Time.deltaTime;
            if(Kind==EnemyKind.Veylan)UpdateBoss(game);
            if(Time.time<phaseSafeUntil){warning.enabled=false;return;}
            if(Time.time<frozenUntil||Time.time<stunUntil){warning.enabled=false;windup=0;rushLeft=0;nextAttack=Mathf.Max(nextAttack,Time.time+.5f);return;}
            if(push.sqrMagnitude>.01f){Move(push.normalized,push.magnitude*dt);push=Vector3.MoveTowards(push,Vector3.zero,dt*12);}
            Vector3 delta=p.transform.position-transform.position;float dy=delta.y;delta.y=0;float distance=delta.magnitude;
            if(rushLeft>0)
            {
                rushLeft-=dt;
                if(!Move(lockedDirection,dt*10)){rushLeft=0;KingdomEffects.Burst(transform.position,Color.gray,1);KingdomAudio.Play("charge_collision",transform.position);}
                if(!rushHit&&distance<1.25f&&Mathf.Abs(dy)<1.7f&&KingdomCombat.Clear(transform.position+Vector3.up,p.transform.position+Vector3.up,transform,p.transform)){p.TakeDamage(Damage,lockedDirection*3);rushHit=true;}
                if(rushLeft<=0){recovery=1.4f;warning.enabled=false;nextAttack=Time.time+1.4f;}return;
            }
            if(windup>0)
            {
                windup-=dt;DrawWarning();Animate(true);
                if(windup<=0){warning.enabled=false;ResolveAttack(p);recovery=KingdomBalance.Active.Enemy(Kind).Recovery;nextAttack=Time.time+recovery+.6f;}
                return;
            }
            if(recovery>0){recovery-=dt;Animate(false);return;}
            bool sight=KingdomCombat.Clear(transform.position+Vector3.up,p.transform.position+Vector3.up,transform,p.transform);
            bool inLeash=Vector3.Distance(p.transform.position,home)<Leash&&Vector3.Distance(transform.position,home)<Leash+2;
            if(!inLeash){Pursue((home-transform.position).normalized,dt*Speed);return;}
            if(distance<DetectionRange&&Mathf.Abs(dy)<3.5f)
            {
                if(delta.sqrMagnitude>.01f)model.rotation=Quaternion.Slerp(model.rotation,Quaternion.LookRotation(delta),dt*8);
                float range=Kind==EnemyKind.Ranger||Kind==EnemyKind.Turret?8:Kind==EnemyKind.Charger?7:Kind==EnemyKind.Thorn?2.8f:Kind==EnemyKind.Veylan?12:2.1f;
                if(sight&&distance<range&&Time.time>nextAttack&&Time.time>nextGroupAttack&&Mathf.Abs(dy)<2)
                {BeginAttack(p);nextGroupAttack=Time.time+.3f;}
                else if(Kind!=EnemyKind.Thorn&&Kind!=EnemyKind.Turret&&Time.time>=rootUntil)
                {
                    Vector3 direction=delta.normalized;
                    if(Kind==EnemyKind.Ranger&&distance<4)direction=-direction;
                    else if(Kind==EnemyKind.Ranger&&distance<6.8f)direction=Vector3.Cross(Vector3.up,direction)*(seed<5?1:-1);
                    if(distance>range*.7f||Kind==EnemyKind.Ranger||!sight)Pursue(direction,Speed*dt*(Time.time<slowUntil?1-slowAmount:1));
                }
            }
            else if(Kind==EnemyKind.Patrol){Vector3 goal=home+new Vector3(Mathf.Sin(Time.time*.4f+seed)*2,0,0);Pursue((goal-transform.position).normalized,dt*1.3f);}
            Animate(false);
            if(flashTime>0){flashTime-=dt;for(int i=0;i<renderers.Length;i++)if(renderers[i]){var block=new MaterialPropertyBlock();block.SetColor("_BaseColor",Color.Lerp(colors[i],Color.white,flashTime/.12f));renderers[i].SetPropertyBlock(block);}}
        }
        void UpdateBoss(GameRoot game)
        {
            if(phase==0&&Health<=MaxHealth*.68f){phase=1;phaseSafeUntil=Time.time+5;windup=0;rushLeft=0;game.SetFlag("boss.shield");game.SetFlag("boss.shield_phase");game.Notify("The core feeds his armor. Follow the conduits during this lull.","核心正在给护甲供能。趁间歇观察线路。",5);KingdomAudio.Play("boss_phase",transform.position);}
            if(phase==1&&game.HasFlag("boss.power_cut")){phase=2;phaseSafeUntil=Time.time+3;game.Notify("Supply severed. Veylan's armor is exposed.","供能已切断，维兰的护甲暴露。",4);KingdomEffects.Burst(transform.position,KingdomEffects.Colors[4],4,.5f);}
            if(phase==2&&Health<MaxHealth*.28f){phase=3;game.SetFlag("boss.last_stand");KingdomAudio.Play("boss_phase",transform.position);}
        }
        void BeginAttack(HeroController p)
        {
            attackIndex++;lockedTarget=p.transform.position;lockedDirection=lockedTarget-transform.position;lockedDirection.y=0;lockedDirection.Normalize();
            windup=KingdomBalance.Active.Enemy(Kind).Windup;
            if(Shielded)windup=1.6f;
            warning.enabled=true;KingdomAudio.Play("enemy_warning",transform.position,(int)Kind%5);DrawWarning();
        }
        bool IsRangedAttack=>Kind==EnemyKind.Ranger||Kind==EnemyKind.Turret||(Kind==EnemyKind.Veylan&&attackIndex%3==0);
        bool IsRushAttack=>Kind==EnemyKind.Charger||(Kind==EnemyKind.Veylan&&attackIndex%3==1&&!Shielded);
        bool IsAreaAttack=>Kind==EnemyKind.Veylan&&phase>=2&&attackIndex%4==0;
        void DrawWarning()
        {
            Vector3 origin=transform.position+Vector3.up*.09f;
            if(IsAreaAttack){KingdomEffects.Circle(warning,lockedTarget+Vector3.up*.09f,2.8f);}
            else if(IsRushAttack){warning.loop=true;warning.positionCount=4;Vector3 s=Vector3.Cross(Vector3.up,lockedDirection)*.65f;warning.SetPosition(0,origin-s);warning.SetPosition(1,origin+s);warning.SetPosition(2,origin+s+lockedDirection*7);warning.SetPosition(3,origin-s+lockedDirection*7);}
            else if(IsRangedAttack){warning.loop=false;warning.positionCount=2;warning.SetPosition(0,origin);warning.SetPosition(1,origin+lockedDirection*8);}
            else KingdomEffects.Arc(warning,origin,lockedDirection,Kind==EnemyKind.Thorn?2.8f:Kind==EnemyKind.Veylan?3:2.1f,110);
        }
        void ResolveAttack(HeroController p)
        {
            if(!IsAlive)return;KingdomAudio.Play("enemy_attack",transform.position,(int)Kind%5);
            if(IsAreaAttack){KingdomEffects.Burst(lockedTarget,new Color(.7f,.2f,.8f),2.8f,.4f);if(HeroController.HorizontalDistance(p.transform.position,lockedTarget)<2.8f&&Mathf.Abs(p.transform.position.y-lockedTarget.y)<1.7f)p.TakeDamage(Damage);}
            else if(IsRushAttack){rushLeft=.7f;rushHit=false;}
            else if(IsRangedAttack){KingdomProjectile.LaunchEnemy(transform.position+Vector3.up*1.15f,lockedDirection,12,Damage,transform);}
            else
            {
                Vector3 d=p.transform.position-transform.position;float dy=d.y;d.y=0;float range=Kind==EnemyKind.Thorn?2.8f:Kind==EnemyKind.Veylan?3:2.1f;
                KingdomEffects.Burst(transform.position+lockedDirection,Color.red,range*.5f,.2f);
                if(d.magnitude<range&&Mathf.Abs(dy)<1.7f&&Vector3.Angle(lockedDirection,d)<55&&KingdomCombat.Clear(transform.position+Vector3.up,p.transform.position+Vector3.up,transform,p.transform))p.TakeDamage(Damage,lockedDirection*1.2f);
            }
            if(Kind==EnemyKind.Veylan&&phase>=2&&attackIndex%6==0)
            {int n=0;foreach(var e in All)if(e&&e.IsAlive&&e!=this&&HeroController.HorizontalDistance(e.transform.position,home)<15)n++;if(n<2){var minion=Create(StableId+".summon."+attackIndex,home+Vector3.right*5,EnemyKind.Chaser);minion.transform.SetParent(transform.parent);}}
        }
        public void Hit(DamageInfo hit)
        {
            if(!IsAlive)return;
            if(Shielded){KingdomEffects.Burst(transform.position+Vector3.up,new Color(.65f,.25f,1),1.3f,.2f);return;}
            float damage=hit.Amount;
            if(Kind==EnemyKind.Armored&&recovery<=0&&Vector3.Dot((hit.Origin-transform.position).normalized,model.forward)>.3f&&!(hit.Hero==0&&hit.Amount>=60))damage*=.35f;
            Health=Mathf.Max(0,Health-damage);flashTime=.12f;KingdomAudio.Play("hit",transform.position,hit.Hero,Mathf.Clamp01(damage/100));
            KingdomAttackVfx.Play(hit.Hero,AttackVfxKind.Impact,transform.position+Vector3.up,(transform.position-hit.Origin).normalized,Mathf.Clamp(hit.Amount/70,.45f,.95f),hit.Amount>40,.22f);
            ApplyControl(hit.Control,hit.Duration,.3f);
            if(hit.Push>0&&Kind!=EnemyKind.Veylan)push+=(transform.position-hit.Origin).normalized*hit.Push;
            if(Health<=0)Die();
        }
        public void ApplyControl(ControlKind kind,float duration,float strength=.3f)
        {
            if(kind==ControlKind.None||duration<=0)return;
            if(Kind==EnemyKind.Veylan){if(kind==ControlKind.Freeze||kind==ControlKind.Stun){slowUntil=Time.time+.7f;slowAmount=.3f;}return;}
            if(Kind==EnemyKind.Armored)duration*=.5f;
            if(kind==ControlKind.Freeze&&Time.time>=freezeImmuneUntil){frozenUntil=Time.time+duration;freezeImmuneUntil=frozenUntil+KingdomBalance.Active.ControlImmunity;KingdomAudio.Play("freeze",transform.position,2);}
            if(kind==ControlKind.Stun&&Time.time>=stunImmuneUntil){stunUntil=Time.time+duration;stunImmuneUntil=stunUntil+KingdomBalance.Active.ControlImmunity;}
            if(kind==ControlKind.Root)rootUntil=Mathf.Max(rootUntil,Time.time+duration);
            if(kind==ControlKind.Slow){slowAmount=Time.time<slowUntil?Mathf.Max(slowAmount,strength):strength;slowUntil=Mathf.Max(slowUntil,Time.time+duration);}
        }
        void Die()
        {
            windup=rushLeft=0;warning.enabled=false;bar.enabled=false;body.enabled=false;
            var g=GameRoot.Instance;g.SetFlag("enemy."+StableId);g.AddCoins(Kind==EnemyKind.Veylan?80:Kind==EnemyKind.Armored?18:10,"kill."+StableId);g.OnEnemyKilled(StableId);
            if(Kind==EnemyKind.Veylan){g.SetFlag("boss.dead");g.Notify("Veylan is dead. Shut down the extraction core and free the king.","维兰已死。关闭抽取核心，解救国王。",6);}
            model.localRotation=Quaternion.Euler(0,0,82);model.localPosition=Vector3.up*.2f;KingdomAudio.Play("enemy_death",transform.position,(int)Kind%5);
        }
        bool Move(Vector3 direction,float distance)
        {
            direction.y=0;if(direction.sqrMagnitude<.001f)return false;direction.Normalize();Vector3 next=transform.position+direction*distance;
            foreach(var h in Physics.SphereCastAll(transform.position+Vector3.up*.75f,.4f,direction,distance+.07f,~0,QueryTriggerInteraction.Ignore))if(h.collider&&h.transform!=transform&&!h.transform.IsChildOf(transform)&&!h.collider.GetComponentInParent<HeroController>())return false;
            if(!Ground(next,out var ground)||!Ground(next+direction*.35f,out _))return false;
            transform.position=new Vector3(next.x,ground.y,next.z);return true;
        }
        bool Ground(Vector3 p,out Vector3 ground)
        {
            ground=p;float nearest=float.MaxValue;bool found=false;
            foreach(var h in Physics.RaycastAll(p+Vector3.up*1.2f,Vector3.down,2.2f,~0,QueryTriggerInteraction.Ignore))
            {if(h.collider.GetComponentInParent<KingdomEnemy>()||h.collider.GetComponentInParent<HeroController>()||h.normal.y<.65f)continue;if(Mathf.Abs(h.point.y-transform.position.y)>.5f)continue;if(h.distance<nearest){nearest=h.distance;ground=h.point;found=true;}}
            return found;
        }
        void Pursue(Vector3 direction,float distance)
        {if(Move(direction,distance))return;float side=seed<5?1:-1;if(Move(Quaternion.AngleAxis(55*side,Vector3.up)*direction,distance))return;Move(Quaternion.AngleAxis(-75*side,Vector3.up)*direction,distance);}
        void Animate(bool attacking)
        {
            float walk=Mathf.Sin(Time.time*7+seed)*14;var arm=KingdomEffects.Find(model,"ArmR");var legR=KingdomEffects.Find(model,"LegR");var legL=KingdomEffects.Find(model,"LegL");
            if(arm)arm.localRotation=Quaternion.Euler(attacking?-110:walk,0,0);if(legR)legR.localRotation=Quaternion.Euler(walk,0,0);if(legL)legL.localRotation=Quaternion.Euler(-walk,0,0);
        }
        void OnDestroy(){All.Remove(this);}
    }
    public sealed class KingdomProjectile:MonoBehaviour
    {
        static readonly Queue<KingdomProjectile> pool=new Queue<KingdomProjectile>();
        HeroController owner;Transform enemyOwner;Vector3 direction;float range,damage,travel,explosion;int hero;bool enemy,full,haloBoost;float speed;LineRenderer streak;KingdomAttackVfx flightVfx;uint flightLease;
        static KingdomProjectile Get(Vector3 origin)
        {
            KingdomProjectile p=null;while(pool.Count>0&&!p)p=pool.Dequeue();
            if(!p){var go=new GameObject("Pooled energy projectile");p=go.AddComponent<KingdomProjectile>();p.streak=KingdomEffects.Line("Projectile trail",Color.white,.12f);p.streak.transform.SetParent(go.transform);p.streak.positionCount=2;}
            p.transform.position=origin;p.gameObject.SetActive(true);p.travel=0;return p;
        }
        public static void Launch(HeroController owner,Vector3 origin,Vector3 direction,float range,float damage,int hero,float explosion=0,bool full=false,bool boost=false)
        {
            var p=Get(origin);p.owner=owner;p.enemyOwner=null;p.direction=direction.normalized;p.range=range;p.damage=damage;p.hero=hero;p.explosion=explosion;p.full=full;p.haloBoost=boost;p.enemy=false;p.speed=12;
            p.streak.sharedMaterial=KingdomEffects.Material(KingdomEffects.Colors[hero]);p.streak.startWidth=p.streak.endWidth=explosion>0?.19f:.055f;p.flightVfx=KingdomAttackVfx.Play(hero,AttackVfxKind.Flight,origin,direction,1,explosion>0,-1,p.transform);if(p.flightVfx)p.flightLease=p.flightVfx.Lease;
        }
        public static void LaunchEnemy(Vector3 origin,Vector3 direction,float range,float damage,Transform owner)
        {var p=Get(origin);p.owner=null;p.enemyOwner=owner;p.direction=direction.normalized;p.range=range;p.damage=damage;p.hero=0;p.explosion=0;p.full=false;p.haloBoost=false;p.enemy=true;p.speed=7;p.streak.sharedMaterial=KingdomEffects.Material(new Color(1,.24f,.16f));p.streak.startWidth=p.streak.endWidth=.16f;}
        void Update()
        {
            var g=GameRoot.Instance;if(!g||g.Paused)return;if(g.Dead||g.Completed){Release();return;}
            float step=Mathf.Min(speed*Time.deltaTime,range-travel);Vector3 old=transform.position,next=old+direction*step;
            bool wall=KingdomCombat.Wall(old,next,enemy?enemyOwner:owner?owner.transform:null,out var hit,.1f);if(wall)next=hit.point;
            if(enemy)
            {
                var p=g.Player;if(p&&DistanceSegment(p.transform.position+Vector3.up,old,next)<.45f){p.TakeDamage(damage);KingdomEffects.Burst(next,Color.red,.4f);Release();return;}
            }
            else
            {
                KingdomEnemy target=null;float nearest=float.MaxValue;
                foreach(var e in KingdomEnemy.All)if(e&&e.IsAlive&&DistanceSegment(e.transform.position+Vector3.up,old,next)<.6f){float d=Vector3.Distance(old,e.transform.position+Vector3.up);if(d<nearest){nearest=d;target=e;}}
                if(target){if(explosion>0)Explode(next);else{target.Hit(new DamageInfo(damage,old,hero));if(haloBoost&&owner)owner.EmpowerHalo();}Release();return;}
            }
            travel+=step;transform.position=next;streak.SetPosition(0,next);streak.SetPosition(1,next-direction*.55f);
            if(wall||travel>=range){if(explosion>0)Explode(next);Release();}
        }
        void Explode(Vector3 point){KingdomAttackVfx.Play(hero,AttackVfxKind.Release,point-Vector3.up*1.15f,direction,explosion,true,.4f);KingdomCombat.Area(point-Vector3.up,explosion,new DamageInfo(damage,point,hero,ControlKind.None,0,full?1.2f:0));KingdomAudio.Play("charge_hit",point,hero);}
        void Release(){if(flightVfx){flightVfx.Stop(flightLease);flightVfx=null;}gameObject.SetActive(false);owner=null;enemyOwner=null;if(pool.Count<32)pool.Enqueue(this);else Destroy(gameObject);}
        public static float DistanceSegment(Vector3 p,Vector3 a,Vector3 b){Vector3 d=b-a;return Vector3.Distance(p,a+d*Mathf.Clamp01(Vector3.Dot(p-a,d)/Mathf.Max(.0001f,d.sqrMagnitude)));}
        void OnDestroy(){if(flightVfx)flightVfx.Stop(flightLease);}
        public static void ClearAll(){foreach(var p in FindObjectsByType<KingdomProjectile>(FindObjectsInactive.Include,FindObjectsSortMode.None))Destroy(p.gameObject);pool.Clear();}
    }
    public sealed class KingdomSeed:MonoBehaviour
    {
        HeroController owner;Vector3 origin,target;float age,duration,q,mult;bool heavy;LineRenderer trail;KingdomAttackVfx flightVfx;uint flightLease;
        public static void Launch(HeroController owner,Vector3 origin,Vector3 target,bool heavy,float q,float mult)
        {
            var go=new GameObject("Basket seed projectile");var s=go.AddComponent<KingdomSeed>();s.owner=owner;s.origin=origin;Vector3 flat=target-owner.transform.position;flat.y=0;s.target=owner.transform.position+Vector3.ClampMagnitude(flat,7);s.target.y=target.y;s.heavy=heavy;s.q=q;s.mult=mult;s.duration=Mathf.Lerp(.35f,.8f,flat.magnitude/7);s.trail=KingdomEffects.Line("Thrown vine",KingdomEffects.Colors[3],.16f);s.trail.transform.SetParent(go.transform);s.trail.positionCount=2;go.transform.position=origin;s.flightVfx=KingdomAttackVfx.Play(3,AttackVfxKind.Flight,origin,(target-origin).normalized,1,heavy,-1,go.transform);if(s.flightVfx)s.flightLease=s.flightVfx.Lease;
        }
        void Update()
        {
            var g=GameRoot.Instance;if(!g||g.Paused)return;if(g.Dead||g.Completed){Destroy(gameObject);return;}age+=Time.deltaTime;float t=Mathf.Clamp01(age/duration);Vector3 pos=Vector3.Lerp(origin,target,t)+Vector3.up*(4*t*(1-t)*2);
            Vector3 old=transform.position;bool wall=KingdomCombat.Wall(old,pos,owner?owner.transform:null,out var h,.08f);if(wall){target=h.point;target.y=owner?owner.transform.position.y:target.y;t=1;}
            transform.position=pos;trail.SetPosition(0,old);trail.SetPosition(1,pos);
            if(t>=1){var tuning=owner.Tuning[3];float radius=heavy?Mathf.Lerp(tuning.ChargeMinRadius,tuning.ChargeMaxRadius,q):1.5f;KingdomCombat.Area(target,radius,new DamageInfo((heavy?Mathf.Lerp(tuning.ChargeMinDamage,tuning.ChargeMaxDamage,q):tuning.Damage)*mult,target,3,ControlKind.Slow,1));KingdomAttackVfx.Play(3,AttackVfxKind.Release,target,Vector3.forward,radius,heavy,.45f);KingdomAudio.Play(heavy?"charge_hit":"hit",target,3);if(heavy)KingdomVineZone.Create(target,radius,Mathf.Lerp(1.5f,3,q),q>=.999f);Destroy(gameObject);}
        }
        void OnDestroy(){if(flightVfx)flightVfx.Stop(flightLease);}
    }
    public sealed class KingdomVineZone:MonoBehaviour
    {
        float radius,left;bool full;LineRenderer ring;KingdomAttackVfx areaVfx;uint areaLease;readonly HashSet<KingdomEnemy> touched=new HashSet<KingdomEnemy>();
        public static void Create(Vector3 pos,float radius,float duration,bool full){var go=new GameObject("Living vine cage");go.transform.position=pos;var z=go.AddComponent<KingdomVineZone>();z.radius=radius;z.left=duration;z.full=full;z.ring=KingdomEffects.Line("Vine cage edge",KingdomEffects.Colors[3],.1f);z.ring.transform.SetParent(go.transform);KingdomEffects.Circle(z.ring,pos+Vector3.up*.12f,radius);z.areaVfx=KingdomAttackVfx.Play(3,AttackVfxKind.Area,pos,Vector3.forward,radius,full,-1,go.transform);if(z.areaVfx)z.areaLease=z.areaVfx.Lease;}
        void Update(){if(!GameRoot.Instance||GameRoot.Instance.Paused)return;left-=Time.deltaTime;if(left<=0||GameRoot.Instance.Dead){Destroy(gameObject);return;}foreach(var e in KingdomEnemy.All)if(e&&e.IsAlive&&HeroController.HorizontalDistance(e.transform.position,transform.position)<radius&&Mathf.Abs(e.transform.position.y-transform.position.y)<2){e.ApplyControl(ControlKind.Slow,.15f,.3f);if(touched.Add(e)&&full)e.ApplyControl(ControlKind.Root,.8f);}}
        void OnDestroy(){if(areaVfx)areaVfx.Stop(areaLease);}
    }
    public sealed class KingdomGlaive:MonoBehaviour
    {
        HeroController owner;Vector3 direction,start;float traveled,age,damage;bool returning,full,heavy;GameObject model;KingdomAttackVfx flightVfx;uint flightLease;readonly HashSet<KingdomEnemy> outbound=new HashSet<KingdomEnemy>(),inbound=new HashSet<KingdomEnemy>();
        public static void Launch(HeroController owner,Vector3 origin,Vector3 direction,bool heavy,float q,float mult)
        {
            var go=new GameObject("Trace's unique glaive");go.transform.position=origin;var p=go.AddComponent<KingdomGlaive>();p.owner=owner;p.start=origin;p.direction=direction;p.heavy=heavy;p.full=heavy&&q>=.999f;p.damage=(heavy?(p.full?30:Mathf.Lerp(owner.Tuning[4].ChargeMinDamage,owner.Tuning[4].ChargeMaxDamage,q)):owner.Tuning[4].Damage)*mult;p.model=KingdomEffects.Model("TraceGlaive",go.transform);p.model.transform.SetParent(go.transform,false);p.flightVfx=KingdomAttackVfx.Play(4,AttackVfxKind.Flight,origin,direction,1,heavy,-1,go.transform);if(p.flightVfx)p.flightLease=p.flightVfx.Lease;
        }
        void Update()
        {
            var game=GameRoot.Instance;if(!game||game.Paused)return;if(!owner||game.Dead||game.Completed){Recover();return;}
            age+=Time.deltaTime;if(age>5){Recover();return;}
            Vector3 old=transform.position;float speed=heavy?15:11;Vector3 next;
            if(returning){Vector3 target=owner.transform.position+Vector3.up;if(Vector3.Distance(old,target)<.45f){Recover();return;}next=Vector3.MoveTowards(old,target,speed*Time.deltaTime);}
            else next=old+direction*Mathf.Min(speed*Time.deltaTime,6-traveled);
            bool wall=KingdomCombat.Wall(old,next,owner.transform,out var hit,.12f);if(wall)next=hit.point-direction*.12f;
            var set=returning?inbound:outbound;
            foreach(var e in KingdomEnemy.All)if(e&&e.IsAlive&&!set.Contains(e)&&KingdomProjectile.DistanceSegment(e.transform.position+Vector3.up,old,next)<.65f){set.Add(e);e.Hit(new DamageInfo(damage,old,4));}
            traveled+=Vector3.Distance(old,next);transform.position=next;model.transform.Rotate(0,Time.deltaTime*900,0);
            if(!returning&&(traveled>=5.99f||wall))
            {
                if(full){if(owner.CurrentIndex==4&&!owner.IsPhasing)StartCoroutine(Dash());else Recover();enabled=false;}
                else returning=true;
            }
            else if(returning&&wall)Recover(); // Safe non-damaging recovery rather than tunneling through the wall.
        }
        IEnumerator Dash()
        {
            var hits=new HashSet<KingdomEnemy>();float until=Time.time+.45f;Vector3 goal=transform.position-Vector3.up;float nextAfterimage=0;
            while(owner&&Time.time<until&&!GameRoot.Instance.Dead&&owner.CurrentIndex==4)
            {
                Vector3 delta=goal-owner.transform.position;delta.y=0;if(delta.magnitude<.3f)break;Vector3 direction=delta.normalized;
                float step=Mathf.Min(delta.magnitude,18*Time.deltaTime);
                if(KingdomCombat.Wall(owner.transform.position+Vector3.up*.8f,owner.transform.position+Vector3.up*.8f+direction*(step+.35f),owner.transform,out _,.3f))break;
                if(!Physics.Raycast(owner.transform.position+direction*step+Vector3.up*.4f,Vector3.down,1.5f,~0,QueryTriggerInteraction.Ignore))break;
                owner.Controller.Move(direction*step);if(Time.time>=nextAfterimage){nextAfterimage=Time.time+.08f;KingdomAttackVfx.Play(4,AttackVfxKind.Afterimage,owner.transform.position,direction,1,true,.22f);}
                foreach(var e in KingdomEnemy.All)if(e&&e.IsAlive&&!hits.Contains(e)&&HeroController.HorizontalDistance(e.transform.position,owner.transform.position)<1&&Mathf.Abs(e.transform.position.y-owner.transform.position.y)<2){hits.Add(e);e.Hit(new DamageInfo(25*owner.WeaponMultiplier(4),owner.transform.position,4));}
                yield return null;
            }Recover();
        }
        void Recover(){if(owner){owner.TraceWeaponAway=false;owner.States[4].AttackRecovery=Mathf.Max(owner.States[4].AttackRecovery,full?.4f:.15f);KingdomAudio.Play("catch",owner.transform.position,4);}Destroy(gameObject);}
        void OnDestroy(){if(flightVfx)flightVfx.Stop(flightLease);if(owner)owner.TraceWeaponAway=false;}
    }
}
