using System;
using UnityEngine;

namespace ShiftGame
{
    public enum EnemyKind { Turtle, Plant, Guard, Spitter }

    public sealed class ShiftEnemy : MonoBehaviour, IShiftDamageable, IShiftRewindable
    {
        public EnemyKind Kind;
        public float Health=65,MaxHealth=65,DetectionRange=11,LeashRadius=12;
        public bool Mandatory;
        public bool IsAlive { get { return Health>0 && gameObject.activeSelf; } }
        public static int AliveCount { get { int count=0;foreach(var e in FindObjectsByType<ShiftEnemy>(FindObjectsSortMode.None))if(e.IsAlive)count++;return count; } }
        public bool IsTelegraphing { get { return windup>0; } }
        Transform visual, healthFill, telegraph;
        Vector3 home,attackTarget;
        float nextAttack,windup,hitFlash,phase;
        bool initialized;
        Renderer[] renderers;
        Color[] baseColors;
        struct State {public Vector3 Position;public float Health,NextAttack,Windup;public bool Active;}

        public static ShiftEnemy Create(Vector3 position,EnemyKind kind)
        {
            var go=new GameObject("Enemy • "+kind);go.transform.position=position;
            var enemy=go.AddComponent<ShiftEnemy>();enemy.Kind=kind;enemy.Initialize();return enemy;
        }
        void Start(){if(!initialized)Initialize();}
        void Initialize()
        {
            if(initialized)return;initialized=true;home=transform.position;phase=UnityEngine.Random.Range(0,6.28f);
            MaxHealth=Kind==EnemyKind.Turtle?80:Kind==EnemyKind.Plant?65:Kind==EnemyKind.Guard?100:70;Health=MaxHealth;
            nextAttack=Time.time+1f;
            var collider=gameObject.AddComponent<CapsuleCollider>();collider.center=Vector3.up*.7f;collider.height=1.4f;collider.radius=.56f;
            visual=new GameObject("Cartoon enemy").transform;visual.SetParent(transform,false);
            BuildVisual();
            var back=ShiftVisual.Part("Health back",PrimitiveType.Cube,transform,new Vector3(0,2.1f,0),new Vector3(1.25f,.10f,.08f),new Color(.09f,.11f,.18f));
            healthFill=ShiftVisual.Part("Health",PrimitiveType.Cube,back.transform,Vector3.zero,new Vector3(.95f,.72f,1.1f),new Color(1,.31f,.28f)).transform;
            var ring=new GameObject("Attack warning");telegraph=ring.transform;telegraph.SetParent(transform,false);
            var line=ring.AddComponent<LineRenderer>();line.useWorldSpace=false;line.loop=true;line.positionCount=40;
            line.startWidth=line.endWidth=.085f;line.sharedMaterial=ShiftVisual.Material(new Color(1,.26f,.18f),true);
            for(int i=0;i<40;i++){float a=i/40f*Mathf.PI*2;line.SetPosition(i,new Vector3(Mathf.Cos(a)*1.8f,.08f,Mathf.Sin(a)*1.8f));}
            ring.SetActive(false);
            renderers=visual.GetComponentsInChildren<Renderer>();baseColors=new Color[renderers.Length];
            for(int i=0;i<renderers.Length;i++)baseColors[i]=renderers[i].material.color;
        }
        void Update()
        {
            var game=ShiftGameController.Instance;
            if(!game||!game.Player||game.Paused||game.Won||!IsAlive)return;
            var player=game.Player;
            Vector3 delta=player.transform.position-transform.position;delta.y=0;
            float distance=delta.magnitude;
            if(windup>0)
            {
                windup-=Time.deltaTime;
                telegraph.gameObject.SetActive(true);
                float pulse=1+Mathf.Sin(Time.time*25)*.035f;telegraph.localScale=Vector3.one*pulse;
                if(windup<=0){ResolveAttack(player);telegraph.gameObject.SetActive(false);nextAttack=Time.time+(Kind==EnemyKind.Turtle?2.1f:Kind==EnemyKind.Spitter?2.3f:1.6f);}
            }
            else if(distance<DetectionRange && Mathf.Abs(player.transform.position.y-transform.position.y)<4f)
            {
                bool clear=HasSight(player);
                if(clear)game.EnterCombat();
                if(delta.sqrMagnitude>.05f)visual.rotation=Quaternion.Slerp(visual.rotation,Quaternion.LookRotation(delta),Time.deltaTime*8);
                float attackRange=Kind==EnemyKind.Spitter?10f:Kind==EnemyKind.Plant?2.7f:2f;
                if(distance<attackRange && clear && Time.time>nextAttack)
                {windup=Kind==EnemyKind.Turtle?.85f:.6f;attackTarget=player.transform.position;ShiftAudio.Play(ShiftSound.Warning);}
                else if(Kind!=EnemyKind.Plant && distance>attackRange*.7f)
                {
                    Vector3 direction=delta.normalized;
                    if(Vector3.Distance(transform.position,home)>LeashRadius)direction=(home-transform.position).normalized;
                    Move(direction,(Kind==EnemyKind.Turtle?2f:Kind==EnemyKind.Guard?3.1f:1.8f)*Time.deltaTime);
                }
            }
            else if(Kind==EnemyKind.Turtle)
            {
                Vector3 goal=home+new Vector3(Mathf.Sin(Time.time*.5f+phase)*2.4f,0,Mathf.Cos(Time.time*.5f+phase)*1.4f);
                Vector3 dir=goal-transform.position;dir.y=0;if(dir.sqrMagnitude>.05f){Move(dir.normalized,Time.deltaTime*1.3f);visual.rotation=Quaternion.Slerp(visual.rotation,Quaternion.LookRotation(dir),Time.deltaTime*5);}
            }
            visual.localPosition=Vector3.up*(Mathf.Sin(Time.time*5+phase)*.035f);
            visual.localScale=Vector3.one*(windup>0?1+Mathf.Sin(Time.time*20)*.04f:1);
            if(hitFlash>0)
            {
                hitFlash-=Time.deltaTime;
                for(int i=0;i<renderers.Length;i++)if(renderers[i])renderers[i].material.color=Color.Lerp(baseColors[i],Color.white,Mathf.Clamp01(hitFlash/.13f));
            }
        }
        bool HasSight(ShiftPlayer player)
        {
            if(Physics.Linecast(transform.position+Vector3.up,player.transform.position+Vector3.up,out var hit,~0,QueryTriggerInteraction.Ignore))
                return hit.transform==player.transform||hit.transform.IsChildOf(player.transform);
            return true;
        }
        void Move(Vector3 direction,float distance)
        {
            direction.y=0;
            if(direction.sqrMagnitude<.0001f||distance<=0)return;
            direction.Normalize();
            Vector3 next=transform.position+direction*distance;
            // A cast may return our own capsule before a wall, so inspect every hit.
            // Other actors still obstruct horizontal movement; only this enemy is ignored.
            var obstructions=Physics.SphereCastAll(transform.position+Vector3.up*.7f,.45f,direction,distance+.12f,~0,QueryTriggerInteraction.Ignore);
            foreach(var obstruction in obstructions)
            {
                if(!obstruction.collider||obstruction.transform==transform||obstruction.transform.IsChildOf(transform))continue;
                return;
            }
            // A downward ray starts above the enemy's head. Its first hit is commonly
            // our own capsule, not terrain. Filter all actors before selecting ground.
            // Also require support under the leading edge so pursuit cannot cross a void.
            if(!TryGround(next,out var ground)||!TryGround(next+direction*.35f,out _))return;
            transform.position=new Vector3(next.x,ground.point.y,next.z);
        }
        bool TryGround(Vector3 point,out RaycastHit ground)
        {
            var hits=Physics.RaycastAll(point+Vector3.up*2f,Vector3.down,4f,~0,QueryTriggerInteraction.Ignore);
            Array.Sort(hits,(a,b)=>a.distance.CompareTo(b.distance));
            foreach(var hit in hits)
            {
                if(!hit.collider||hit.collider.GetComponentInParent<ShiftEnemy>()||hit.collider.GetComponentInParent<ShiftPlayer>())continue;
                if(hit.normal.y<=.65f||Mathf.Abs(hit.point.y-transform.position.y)>=.8f)continue;
                ground=hit;return true;
            }
            ground=default;return false;
        }
        void ResolveAttack(ShiftPlayer player)
        {
            if(Kind==EnemyKind.Spitter)
            {
                Vector3 origin=transform.position+Vector3.up;
                Vector3 direction=(player.transform.position+Vector3.up*.8f-origin).normalized;
                ShiftProjectile.Fire(origin+direction*.65f,direction,16,15,8.5f,new Color(1,.35f,.23f),true,false);
                return;
            }
            float range=Kind==EnemyKind.Plant?2.9f:2.25f;
            if(Vector3.Distance(player.transform.position+Vector3.up*.7f,transform.position+Vector3.up*.7f)<range && HasSight(player))
                player.TakeDamage(Kind==EnemyKind.Guard?20:Kind==EnemyKind.Turtle?18:16);
            ShiftVisual.Slash(transform.position+Vector3.up*.6f,visual.forward,new Color(1,.27f,.2f),range,false);
        }
        public void ReceiveDamage(float amount,Vector3 source,bool heavy)
        {
            if(!IsAlive)return;
            Health=Mathf.Max(0,Health-amount);hitFlash=.14f;
            if(healthFill)healthFill.localScale=new Vector3(.95f*Health/MaxHealth,.72f,1.1f);
            ShiftVisual.FloatingText(transform.position+Vector3.up*1.8f,Mathf.RoundToInt(amount).ToString(),heavy?new Color(1,.81f,.3f):Color.white);
            ShiftVisual.Burst(transform.position+Vector3.up*.7f,new Color(1,.7f,.25f),heavy?10:5);
            if(heavy && Kind!=EnemyKind.Plant)
            {Vector3 dir=transform.position-source;dir.y=0;Move(dir.normalized,.35f);windup=0;telegraph.gameObject.SetActive(false);}
            if(Health<=0)
            {
                int count=Kind==EnemyKind.Guard?4:3;
                for(int i=0;i<count;i++)
                {
                    float a=i/(float)count*Mathf.PI*2;
                    var coin=ShiftCoin.Create(transform.position+new Vector3(Mathf.Cos(a)*.65f,.65f,Mathf.Sin(a)*.65f),2);coin.DynamicDrop=true;
                }
                ShiftAudio.Play(ShiftSound.Defeat);gameObject.SetActive(false);
            }
        }
        public object CaptureState(){return new State{Position=transform.position,Health=Health,Active=gameObject.activeSelf,NextAttack=Mathf.Max(0,nextAttack-Time.time),Windup=windup};}
        public void RestoreState(object state)
        {
            if(!(state is State s))return;
            transform.position=s.Position;Health=s.Health;gameObject.SetActive(s.Active);nextAttack=Time.time+s.NextAttack;windup=0;hitFlash=.01f;
            if(telegraph)telegraph.gameObject.SetActive(false);if(healthFill)healthFill.localScale=new Vector3(.95f*Health/MaxHealth,.72f,1.1f);
        }
        void BuildVisual()
        {
            Color dark=new Color(.15f,.19f,.29f),red=new Color(.88f,.3f,.35f);
            if(Kind==EnemyKind.Turtle)
            {
                ShiftVisual.Part("Shell",PrimitiveType.Sphere,visual,new Vector3(0,.65f,0),new Vector3(1.5f,1f,1.6f),new Color(.18f,.5f,.44f));
                ShiftVisual.Part("Shell plate",PrimitiveType.Cylinder,visual,new Vector3(0,1.1f,0),new Vector3(.62f,.12f,.62f),new Color(.49f,.76f,.45f));
                ShiftVisual.Part("Head",PrimitiveType.Sphere,visual,new Vector3(0,.57f,.78f),new Vector3(.65f,.55f,.6f),new Color(.75f,.78f,.44f));
                for(int i=0;i<4;i++)ShiftVisual.Part("Foot",PrimitiveType.Sphere,visual,new Vector3(i%2==0?-.58f:.58f,.24f,i<2?-.47f:.47f),new Vector3(.45f,.35f,.45f),new Color(.75f,.78f,.44f));
            }
            else if(Kind==EnemyKind.Plant)
            {
                ShiftVisual.Part("Stem",PrimitiveType.Cylinder,visual,new Vector3(0,.45f,0),new Vector3(.25f,.45f,.25f),new Color(.2f,.57f,.31f));
                ShiftVisual.Part("Maw",PrimitiveType.Sphere,visual,new Vector3(0,1.1f,0),new Vector3(1.2f,.95f,1.05f),new Color(.83f,.25f,.45f));
                ShiftVisual.Part("Mouth",PrimitiveType.Cube,visual,new Vector3(0,1.1f,.49f),new Vector3(.75f,.24f,.08f),dark);
                for(int i=0;i<5;i++)ShiftVisual.Part("Tooth",PrimitiveType.Cube,visual,new Vector3((i-2)*.14f,1.2f,.55f),new Vector3(.07f,.16f,.08f),new Color(1,.95f,.75f));
                for(int i=0;i<4;i++){float a=i*Mathf.PI*.5f;var leaf=ShiftVisual.Part("Leaf",PrimitiveType.Sphere,visual,new Vector3(Mathf.Cos(a)*.5f,.3f,Mathf.Sin(a)*.5f),new Vector3(.8f,.15f,.4f),new Color(.22f,.67f,.38f));leaf.transform.localRotation=Quaternion.Euler(0,-i*90,15);}
            }
            else
            {
                ShiftVisual.Part("Body",PrimitiveType.Capsule,visual,new Vector3(0,.75f,0),new Vector3(.8f,.62f,.7f),Kind==EnemyKind.Guard?red:new Color(.57f,.33f,.7f));
                ShiftVisual.Part("Helmet",PrimitiveType.Cube,visual,new Vector3(0,1.45f,0),new Vector3(.86f,.7f,.7f),dark);
                ShiftVisual.Part("Visor",PrimitiveType.Cube,visual,new Vector3(0,1.45f,.37f),new Vector3(.65f,.16f,.06f),new Color(1,.56f,.22f));
                for(int s=-1;s<=1;s+=2){ShiftVisual.Part("Boot",PrimitiveType.Capsule,visual,new Vector3(s*.23f,.25f,0),new Vector3(.32f,.3f,.36f),dark);ShiftVisual.Part("Arm",PrimitiveType.Capsule,visual,new Vector3(s*.57f,.87f,.1f),new Vector3(.25f,.35f,.25f),red);}
                if(Kind==EnemyKind.Guard)ShiftVisual.Part("Club",PrimitiveType.Cube,visual,new Vector3(.62f,1.05f,.48f),new Vector3(.24f,1.1f,.24f),new Color(.68f,.7f,.78f));
                else ShiftVisual.Part("Blaster",PrimitiveType.Sphere,visual,new Vector3(0,.92f,.64f),new Vector3(.7f,.45f,.7f),new Color(1,.52f,.25f));
            }
            if(Kind==EnemyKind.Turtle)for(int s=-1;s<=1;s+=2)ShiftVisual.Part("Eye",PrimitiveType.Sphere,visual,new Vector3(s*.17f,.7f,1.03f),new Vector3(.12f,.16f,.06f),dark);
        }
    }

    public sealed class ShiftCoin : MonoBehaviour,IShiftRewindable,IShiftInteractable
    {
        public int Value=1;
        public bool DynamicDrop;
        public string Hint {get{return "拾取金币 / Collect coins";}}
        Vector3 origin;
        float phase;
        bool collected;
        public static ShiftCoin Create(Vector3 position,int value=1)
        {
            var go=new GameObject("Coin +"+value);go.transform.position=position;
            var coin=go.AddComponent<ShiftCoin>();coin.Value=value;coin.origin=position;coin.phase=UnityEngine.Random.value*6.28f;
            var mesh=ShiftVisual.Part("Gold",PrimitiveType.Cylinder,go.transform,Vector3.zero,new Vector3(.38f,.055f,.38f),new Color(1,.72f,.13f));mesh.transform.localRotation=Quaternion.Euler(90,0,0);
            ShiftVisual.Part("Mint",PrimitiveType.Cube,go.transform,new Vector3(0,0,-.065f),new Vector3(.07f,.23f,.02f),new Color(1,.93f,.51f));
            return coin;
        }
        void Update()
        {
            var game=ShiftGameController.Instance;if(!game||!game.Player||game.Paused||collected)return;
            transform.position=origin+Vector3.up*Mathf.Sin(Time.time*3+phase)*.12f;transform.Rotate(Vector3.up,Time.deltaTime*85,Space.World);
            if(Vector3.Distance(transform.position,game.Player.transform.position+Vector3.up*.55f)<1.05f)Collect(game.Player);
        }
        void Collect(ShiftPlayer player){if(collected)return;collected=true;player.AddCoins(Value);ShiftVisual.Burst(transform.position,new Color(1,.8f,.2f),4);gameObject.SetActive(false);}
        public void Interact(ShiftPlayer player){Collect(player);}
        public object CaptureState(){return !collected && gameObject.activeSelf;}
        public void RestoreState(object state){bool active=state is bool b&&b;collected=!active;gameObject.SetActive(active);}
    }

    public sealed class ShiftProjectile : MonoBehaviour
    {
        Vector3 direction;
        float damage,range,speed,travelled;
        bool hostile,heavy;
        Color color;
        public static void Fire(Vector3 origin,Vector3 direction,float damage,float range,float speed,Color color,bool hostile,bool heavy)
        {
            var go=new GameObject(hostile?"Enemy bolt":"Hero shot");go.transform.position=origin;
            var p=go.AddComponent<ShiftProjectile>();p.direction=direction.normalized;p.damage=damage;p.range=range;p.speed=speed;p.color=color;p.hostile=hostile;p.heavy=heavy;
            ShiftVisual.Part("Bolt",PrimitiveType.Sphere,go.transform,Vector3.zero,Vector3.one*(heavy?.28f:.18f),color,true);
            var trail=go.AddComponent<TrailRenderer>();trail.time=.13f;trail.startWidth=heavy?.18f:.11f;trail.endWidth=.01f;trail.material=ShiftVisual.Material(color,true);trail.startColor=color;trail.endColor=new Color(color.r,color.g,color.b,0);
        }
        void Update()
        {
            var game=ShiftGameController.Instance;if(!game||game.Paused)return;
            float step=speed*Time.deltaTime;
            var hits=Physics.SphereCastAll(transform.position,heavy?.2f:.1f,direction,step,~0,QueryTriggerInteraction.Ignore);
            Array.Sort(hits,(a,b)=>a.distance.CompareTo(b.distance));
            foreach(var hit in hits)
            {
                var player=hit.collider.GetComponentInParent<ShiftPlayer>();
                var enemy=hit.collider.GetComponentInParent<ShiftEnemy>();
                if((!hostile&&player)||(hostile&&enemy))continue;
                if(hostile&&player)player.TakeDamage(damage);
                else if(!hostile)
                {
                    IShiftDamageable target=null;
                    foreach(var c in hit.collider.GetComponentsInParent<MonoBehaviour>())if(c is IShiftDamageable t){target=t;break;}
                    if(target!=null)target.ReceiveDamage(damage,transform.position-direction,heavy);
                }
                ShiftVisual.Burst(hit.point,color,5);Destroy(gameObject);return;
            }
            transform.position+=direction*step;travelled+=step;
            if(travelled>range)Destroy(gameObject);
        }
    }

    public sealed class ShiftBreakable : MonoBehaviour,IShiftDamageable,IShiftRewindable
    {
        public float Health=40;
        public bool IsAlive {get{return Health>0&&gameObject.activeSelf;}}
        public static ShiftBreakable Create(Vector3 position)
        {
            var go=ShiftVisual.Part("Breakable crate",PrimitiveType.Cube,null,position+Vector3.up*.55f,new Vector3(1.05f,1.1f,1.05f),new Color(.62f,.36f,.2f));
            go.AddComponent<BoxCollider>();var b=go.AddComponent<ShiftBreakable>();
            for(int i=-1;i<=1;i+=2)ShiftVisual.Part("Band",PrimitiveType.Cube,go.transform,new Vector3(i*.32f,0,0),new Vector3(.1f,1.02f,1.02f),new Color(.88f,.65f,.33f));return b;
        }
        public void ReceiveDamage(float amount,Vector3 source,bool heavy)
        {Health-=amount;ShiftVisual.Burst(transform.position,new Color(.75f,.48f,.24f),6);if(Health<=0){var c=ShiftCoin.Create(transform.position+Vector3.up*.2f,3);c.DynamicDrop=true;gameObject.SetActive(false);}}
        public object CaptureState(){return new Vector2(Health,gameObject.activeSelf?1:0);}
        public void RestoreState(object state){if(state is Vector2 s){Health=s.x;gameObject.SetActive(s.y>0);}}
    }
}
