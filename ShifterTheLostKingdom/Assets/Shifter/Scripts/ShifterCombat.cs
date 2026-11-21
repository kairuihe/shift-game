using System;
using System.Collections.Generic;
using UnityEngine;

namespace ShifterGame
{
    internal enum ShifterShot { Bolt, Nova, Seed, Blade, Arrow, Wave, Cage, Ring }

    // Effects belong to the current repairworks instance so checkpoint reloads clean them up together.
    public sealed class ShifterCombat : MonoBehaviour
    {
        internal const float BoltRange=7f, SeedRange=7f, BladeRange=6f, BladeRadius=.65f, TwinOffset=.16f;
        internal static float BoltRadius(bool nova) => nova ? .38f : .30f;
        internal static float NovaRadius(float power) => Mathf.Lerp(1,2,power);
        internal static float SeedRadius(float power) => power<0 ? 1.5f : Mathf.Lerp(1.5f,2.5f,power);
        internal static float WaveRadius(float power) => Mathf.Lerp(3,5,power);
        internal static float MeleeRange(int form,bool charged) => form==0 || charged ? 3f : 2f;
        internal static float MeleeAngle(int form,bool charged) => form==0 || charged ? 100f : 80f;
        static readonly RaycastHit[] queryHits = new RaycastHit[32];
        static Material fxMaterial;
        static MaterialPropertyBlock tintBlock;
        readonly HashSet<ShifterEnemy> touched = new HashSet<ShifterEnemy>();
        ShifterShot kind;
        ShifterPlayer player;
        ShifterEnemy shooter;
        Vector3 start, end, heading;
        float range, travelled, speed, damage, power, age, lifetime, size;
        bool returning;
        LineRenderer line;
        float nextInk;
        Transform stage;

        static Material FxMaterial
        {
            get
            {
                if (fxMaterial == null)
                {
                    fxMaterial = Resources.Load<Material>("Shifter/CombatInk");
                }
                return fxMaterial;
            }
        }

        internal static void Tint(Renderer renderer, Color color)
        {
            if (tintBlock == null) tintBlock = new MaterialPropertyBlock();
            tintBlock.Clear();
            tintBlock.SetColor("_BaseColor",color); tintBlock.SetColor("_Color",color);
            renderer.SetPropertyBlock(tintBlock);
        }

        internal static LineRenderer NewLine(string title,Transform parent,float width,Color color)
        {
            var go = new GameObject(title);go.transform.SetParent(parent,false);
            var l = go.AddComponent<LineRenderer>();
            l.useWorldSpace=true;l.widthMultiplier=width;l.numCapVertices=3;l.numCornerVertices=2;
            l.positionCount=0;l.sharedMaterial=FxMaterial;
            l.shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;l.receiveShadows=false;
            Tint(l,color);return l;
        }

        static ShifterCombat Effect(Transform parent, ShifterShot kind, Vector3 point)
        {
            var go=new GameObject(kind.ToString());
            go.transform.SetParent(parent,true);go.transform.position=point;
            var fx=go.AddComponent<ShifterCombat>();
            fx.kind=kind;fx.start=point;fx.stage=parent;
            return fx;
        }

        public static bool FirstHit(Vector3 origin,Vector3 direction,float distance,Transform ignored,out RaycastHit hit)
            => FirstHit(origin,direction,distance,ignored,0,out hit);

        internal static bool FirstHit(Vector3 origin,Vector3 direction,float distance,Transform ignored,float radius,out RaycastHit hit)
        {
            hit=default;
            if (distance<=0 || direction.sqrMagnitude<.0001f) return false;
            float best=float.PositiveInfinity;
            var hits=Query(origin,direction,distance,radius,out int count);
            for(int i=0;i<count;i++)
            {
                var candidate=hits[i];
                if (ignored != null && candidate.collider.transform.IsChildOf(ignored)) continue;
                if (candidate.distance<best) { best=candidate.distance;hit=candidate; }
            }
            return !float.IsPositiveInfinity(best);
        }

        // Normal queries never allocate. A dense set of colliders still gets an exhaustive search.
        static RaycastHit[] Query(Vector3 origin,Vector3 direction,float distance,float radius,out int count)
        {
            count=radius>0 ? Physics.SphereCastNonAlloc(origin,radius,direction,queryHits,distance,~0,QueryTriggerInteraction.Ignore)
                : Physics.RaycastNonAlloc(origin,direction,queryHits,distance,~0,QueryTriggerInteraction.Ignore);
            if(count<queryHits.Length) return queryHits;
            var all=radius>0 ? Physics.SphereCastAll(origin,radius,direction,distance,~0,QueryTriggerInteraction.Ignore)
                : Physics.RaycastAll(origin,direction,distance,~0,QueryTriggerInteraction.Ignore);
            count=all.Length; return all;
        }

        internal static float StaticReach(Vector3 origin,Vector3 direction,float maximum)
        {
            float length=maximum;
            var hits=Query(origin,direction,maximum,0,out int count);
            for(int i=0;i<count;i++)
            {
                var hit=hits[i];
                if (hit.collider.GetComponentInParent<ShifterEnemy>()!=null || hit.collider.GetComponentInParent<ShifterPlayer>()!=null) continue;
                length=Mathf.Min(length,hit.distance);
            }
            return length;
        }

        internal static bool Ground(Vector3 from,float distance,out Vector3 ground)
        {
            ground=from;float best=float.PositiveInfinity;
            var hits=Query(from,Vector3.down,distance,0,out int count);
            for(int i=0;i<count;i++)
            {
                var hit=hits[i];
                if (hit.normal.y<.52f || hit.distance>=best || hit.collider.GetComponentInParent<ShifterPlayer>()!=null || hit.collider.GetComponentInParent<ShifterEnemy>()!=null) continue;
                best=hit.distance;ground=hit.point;
            }
            return !float.IsPositiveInfinity(best);
        }

        internal static bool InCone(Vector3 feet,Vector3 dir,ShifterEnemy target,float range,float angle)
        {
            if (!target.Alive || Mathf.Abs(target.transform.position.y-feet.y)>1.65f) return false;
            Vector3 delta=Vector3.ProjectOnPlane(target.transform.position-feet,Vector3.up);
            return delta.magnitude<=range+.28f && (delta.sqrMagnitude<.25f || Vector3.Angle(dir,delta)<=angle*.5f+3f)
                && Clear(feet+Vector3.up*.87f,target.Chest);
        }
        static bool Clear(Vector3 from,Vector3 to)
        {
            Vector3 d=to-from;
            return d.magnitude<.01f || StaticReach(from,d.normalized,d.magnitude)>=d.magnitude-.08f;
        }
        internal static void Circle(LineRenderer l,Vector3 center,float radius)
        {
            const int n=42;
            l.positionCount=n+1;
            for (int i=0;i<=n;i++) { float a=2*Mathf.PI*i/n;l.SetPosition(i,center+new Vector3(Mathf.Sin(a),0,Mathf.Cos(a))*radius); }
        }

        internal static void Fan(LineRenderer l,Vector3 center,Vector3 dir,float range,float angle)
        {
            const int n=19;
            l.positionCount=n+3;l.SetPosition(0,center);
            for (int i=0;i<=n;i++)
                l.SetPosition(i+1,center+Quaternion.AngleAxis(-angle*.5f+angle*i/n,Vector3.up)*dir*range);
            l.SetPosition(n+2,center);
        }

        internal static Vector3 ArcPoint(Vector3 from,Vector3 to,float t)
        {
            float peak=Mathf.Clamp(Vector3.Distance(from,to)*.29f,1,2.3f);
            return Vector3.Lerp(from,to,t)+Vector3.up*(4*t*(1-t)*peak);
        }

        internal static void Flash(Transform parent,Vector3 point,float radius,Color color,float seconds)
        {
            var fx=Effect(parent,ShifterShot.Ring,point);
            fx.size=radius;fx.lifetime=seconds;
            fx.line=NewLine("Ripple",fx.transform,.075f,color);
            Circle(fx.line,point,.12f);
        }
        internal static void Projectile(Transform parent,ShifterPlayer player,ShifterShot kind,Vector3 origin,Vector3 heading,
            float range,float speed,float damage,float power)
        {
            var fx=Effect(parent,kind,origin);
            fx.player=player;fx.heading=heading.normalized;fx.range=range;fx.speed=speed;fx.damage=damage;fx.power=power;
            ShifterInk.InScene()?.Missile(kind,fx.transform,fx.heading,power);
        }

        internal static void Seed(Transform parent,ShifterPlayer player,Vector3 origin,Vector3 end,float damage,float power)
        {
            var fx=Effect(parent,ShifterShot.Seed,origin);
            fx.player=player;fx.end=end;fx.damage=damage;fx.power=power;
            fx.lifetime=Mathf.Lerp(.35f,.80f,Mathf.Clamp01(Vector3.Distance(origin,end)/7));
            ShifterInk.InScene()?.Missile(ShifterShot.Seed,fx.transform,Vector3.zero,power);
        }
        internal static void Arrow(Transform parent,ShifterEnemy shooter,ShifterPlayer player,Vector3 origin,Vector3 heading)
        {
            var fx=Effect(parent,ShifterShot.Arrow,origin);
            fx.shooter=shooter;fx.player=player;fx.heading=heading.normalized;
            fx.speed=7.2f;fx.range=16;fx.damage=12;
            ShifterInk.InScene()?.Missile(ShifterShot.Arrow,fx.transform,fx.heading,0);
        }

        internal static void Wave(Transform parent,ShifterPlayer player,Vector3 origin,float range,float damage,bool stun)
        {
            var fx=Effect(parent,ShifterShot.Wave,origin+Vector3.up*.13f);
            fx.player=player;fx.size=range;fx.damage=damage;fx.power=stun?1:0;fx.lifetime=.45f;
            ShifterInk.InScene()?.Shock(origin,.35f,0);
        }

        void Update()
        {
            if (ShifterSession.I == null || !ShifterSession.I.Playing) return;
            age += Time.deltaTime;
            switch(kind)
            {
                case ShifterShot.Ring:
                    Circle(line,start,Mathf.Lerp(.06f,size,age/lifetime));line.widthMultiplier=.075f*(1-Mathf.Clamp01(age/lifetime));
                    if (age>=lifetime) Destroy(gameObject); break;
                case ShifterShot.Wave: UpdateWave(); break;
                case ShifterShot.Seed: UpdateSeed(); break;
                case ShifterShot.Cage: UpdateCage();break;
                case ShifterShot.Blade: UpdateBlade();break;
                default: UpdateShot();break;
            }
        }

        void UpdateWave()
        {
            float r=Mathf.Lerp(.28f,size,age/lifetime);
            if(age>=nextInk)
            {
                ShifterInk.InScene()?.Shock(start,r,Mathf.Clamp01(age/lifetime));
                nextInk=age+.085f;
            }
            foreach (var e in ShifterEnemy.Active)
            {
                Vector3 d=e.transform.position-start;
                if (!e.Alive || Mathf.Abs(d.y)>1.4f || Vector3.ProjectOnPlane(d,Vector3.up).magnitude>r+.15f ||
                    touched.Contains(e) || !Clear(start+Vector3.up*.7f,e.Chest)) continue;
                touched.Add(e);e.Hit(damage,d.normalized*3,stun:power>0?.8f:0,attackingForm:0,incoming:d,heavy:true);
            }
            if (age>=lifetime) Destroy(gameObject);
        }

        void UpdateShot()
        {
            float distance=Mathf.Min(speed*Time.deltaTime,range-travelled);
            Transform owner=kind==ShifterShot.Arrow?(shooter==null?null:shooter.transform):(player==null?null:player.transform);
            Vector3 prev=transform.position;
            float radius=kind==ShifterShot.Arrow ? 0 : BoltRadius(kind==ShifterShot.Nova);
            bool collision=FirstHit(prev,heading,distance,owner,radius,out var hit);
            if (collision)
            {
                transform.position=prev+heading*hit.distance;
                var foe=hit.collider.GetComponentInParent<ShifterEnemy>();
                var victim=hit.collider.GetComponentInParent<ShifterPlayer>();
                if (kind==ShifterShot.Bolt && foe!=null && foe.Alive)
                { bool hitFoe=foe.Hit(damage,Vector3.zero,attackingForm:1,incoming:heading,contact:hit.point); if (hitFoe && power>0 && player!=null) player.NovaBonus(); }
                if (kind==ShifterShot.Arrow && victim!=null) victim.TakeDamage(damage,heading,hit.point);
                if(foe==null && victim==null) ShifterInk.InScene()?.Deflect(hit.point,hit.normal,1);
            }
            else transform.position+=heading*distance;
            travelled+=distance;
            Tail(prev,transform.position);
            if (!collision && travelled<range-.001f) return;
            if (kind==ShifterShot.Nova) 
            {
                Vector3 center=transform.position-heading*.06f;
                float blastRadius=NovaRadius(power);
                Blast(center,blastRadius,damage, power>=1 ? 1.5f:0, 0);
                ShifterInk.InScene()?.Bloom(center,blastRadius,false,.35f);
            }
            Destroy(gameObject);
        }
        void Tail(Vector3 from, Vector3 to)
        {
            if(age<nextInk || (to-from).sqrMagnitude<.00001f) return;
            ShifterInk.InScene()?.Wake(kind,to,(to-from).normalized);
            nextInk=age+.068f;
        }
        void Blast(Vector3 center,float radius,float hit,float push,float slow)
        {
            foreach (var e in ShifterEnemy.Active)
            {
                if (!e.Alive) continue;
                Vector3 nearest=e.Body.bounds.ClosestPoint(center);
                if ((nearest-center).magnitude>radius || !Clear(center+Vector3.up*.11f,e.Chest)) continue;
                Vector3 delta=(e.Chest-center).normalized;
                e.Hit(hit,Vector3.ProjectOnPlane(delta,Vector3.up)*push,slow:slow,attackingForm:kind==ShifterShot.Seed?3:1,incoming:delta,heavy:power>=.95f);
            }
        }
        void UpdateSeed()
        {
            float t=Mathf.Clamp01(age/lifetime);
            Vector3 prev=transform.position;
            Vector3 next=ArcPoint(start,end,t),d=next-prev;
            // A lob passes over actors but hits solid architecture along the actual arc.
            float len=StaticReach(prev,d.normalized,d.magnitude);
            bool blocked=len<d.magnitude-.015f;
            transform.position=blocked ? prev+d.normalized*len : next;
            Tail(prev,transform.position);
            if (!blocked && t<1) return;
            Vector3 center=transform.position;
            if (blocked && Ground(center+Vector3.up*.1f,5,out var floor)) center=floor+Vector3.up*.07f;
            float r=SeedRadius(power);
            Blast(center,r,damage,0,power<0?1:0);
            ShifterInk.InScene()?.Bloom(center,r,true,power<0?.45f:Mathf.Lerp(1.5f,3f,power));
            if (power>=0)
            {
                var zone=Effect(stage,ShifterShot.Cage,center);
                zone.size=r;zone.power=power;zone.lifetime=Mathf.Lerp(1.5f,3f,power);
                zone.UpdateCage();
            }
            Destroy(gameObject);
        }
        void UpdateCage()
        {
            foreach(var e in ShifterEnemy.Active)
            {
                if(!e.Alive || Mathf.Abs(e.transform.position.y-start.y)>1.1f ||
                    Vector3.ProjectOnPlane(e.transform.position-start,Vector3.up).magnitude>size || !Clear(start+Vector3.up*.24f,e.Chest)) continue;
                bool first=touched.Add(e);e.Control(0,.25f,first && power>=1?.8f:0);
            }
            if(age>=lifetime) Destroy(gameObject);
        }
        void UpdateBlade()
        {
            if (player==null) { Destroy(gameObject); return; }
            Vector3 prev=transform.position;
            Vector3 home=player.transform.position+Vector3.up*1.04f;
            if (returning)
            {
                if (age>3.4f || (home-prev).sqrMagnitude<.32f) { FinishBlade();return; }
                heading=(home-prev).normalized;
            }
            float distance=Mathf.Min((returning?13.5f:speed)*Time.deltaTime, returning?(home-prev).magnitude:range-travelled);
            float allowed=StaticReach(prev,heading,distance);
            Vector3 next=prev+heading*allowed;
            foreach(var e in ShifterEnemy.Active)
            {
                if(!e.Alive || touched.Contains(e)) continue;
                Vector3 closest=prev+heading*Mathf.Clamp(Vector3.Dot(e.Chest-prev,heading),0,allowed);
                if ((e.Chest-closest).sqrMagnitude>BladeRadius*BladeRadius) continue;
                touched.Add(e);e.Hit(damage,Vector3.zero,attackingForm:4,incoming:heading,heavy:power>=.95f);
            }
            transform.position=next;Tail(prev,next);
            bool wall=allowed<distance-.002f;
            if(wall) ShifterInk.InScene()?.Deflect(next,-heading,4);
            if(returning)
            {
                if(wall || (home-next).sqrMagnitude<.16f) FinishBlade();
            }
            else
            {
                travelled+=allowed;
                if(!wall && travelled<range-.005f) return;
                if(power>=1)
                {
                    if(player.Form==4) player.ChaseBlade(next);
                    FinishBlade();return;
                }
                returning=true;touched.Clear();
            }
        }
        void FinishBlade() { player.CaughtBlade();Destroy(gameObject); }
    }

    internal sealed class ShifterPose
    {
        readonly Animation animation;
        readonly Dictionary<string,string> clips=new Dictionary<string,string>(StringComparer.OrdinalIgnoreCase);
        string last;
        const string Gait = "@ground";
        static readonly string[] Steps = { "Walk", "Run", "Backstep", "SideL", "SideR" };
        // Distance between successive contacts of the same foot, measured in rig leg lengths.
        static readonly float[] Strides = { 1.58f, 3.08f, 2.62f, 1.55f, 1.55f };
        static readonly float[] Contacts = { .60f, .32f, .36f, .42f, .42f };
        readonly float[] stepRates = new float[5];
        Transform spine;
        ShifterFootPlant leftFoot, rightFoot;
        float legLength, phase, cadence, contact, gaitBlend, lastStepTime;
        int stepFrame = -1;
        string upper;
        internal ShifterPose(GameObject model,bool playerControlled=false)
        {
            animation=model.GetComponentInChildren<Animation>(true);
            if(animation==null) return;
            if(playerControlled)
            {
                // Weapon sockets and contact poses must update even at the edge of a camera view.
                animation.cullingType=AnimationCullingType.AlwaysAnimate;
                animation.playAutomatically=false;
                animation.Stop();
            }
            foreach(AnimationState state in animation)
            {
                string name=state.name;int split=Mathf.Max(name.LastIndexOf('|'),name.LastIndexOf('@'));
                string key=split<0?name:name.Substring(split+1);
                clips[key]=name;
            }
        }
        internal void Play(string action,bool restart=false)
        {
            if(animation==null || !clips.TryGetValue(action,out string clip)) return;
            FadeUpper();
            if(!restart && last==clip && animation.IsPlaying(clip)) return;
            bool leavingGait = last == Gait;
            if (leavingGait) { leftFoot.Release(); rightFoot.Release(); }
            last=clip;
            if(restart) animation[clip].normalizedTime=0;
            animation.CrossFade(clip,leavingGait && action=="Idle" ? .17f : .07f);
        }
        void PrepareSteps()
        {
            if (legLength > 0) return;
            var bones=animation.GetComponentsInChildren<Transform>(true);
            spine=Array.Find(bones,b=>b.name=="Spine");
            leftFoot=new ShifterFootPlant(bones,"L");
            rightFoot=new ShifterFootPlant(bones,"R");
            legLength=leftFoot.Length>0 ? leftFoot.Length : .78f;
        }
        void FadeUpper()
        {
            if (upper==null) return;
            animation.Blend(upper,0,.09f);
            upper=null;
        }
        internal void Travel(Vector2 velocity, float screenSpeed=-1)
        {
            if (animation==null) return;
            FadeUpper();
            Step(velocity,screenSpeed);
        }

        // Split each half cycle into stance and flight. Shortening stance at high ground
        // speeds keeps the authored support foot travelling at the actual ground speed
        // even when the number of footfalls is limited. Both feet retain the same phase.
        static float SamplePhase(float phase, float authoredContact, float ratio)
        {
            if (ratio>=.999f || authoredContact>=.5f) return phase;
            float half=phase<.5f ? 0 : .5f;
            float elapsed=phase-half;
            float stance=authoredContact*ratio;
            return half+(elapsed<stance ? elapsed/ratio :
                authoredContact+(elapsed-stance)*(.5f-authoredContact)/(.5f-stance));
        }

        void Step(Vector2 v, float screenSpeed)
        {
            PrepareSteps();
            float speed=v.magnitude;
            if (screenSpeed<0) screenSpeed=speed;
            float run=Mathf.SmoothStep(0,1,Mathf.InverseLerp(1.7f,3.8f,speed));
            float forward=Mathf.Max(v.y,0);
            stepRates[0]=forward*(1-run);
            stepRates[1]=forward*run;
            stepRates[2]=Mathf.Max(-v.y,0);
            stepRates[3]=Mathf.Max(-v.x,0);
            stepRates[4]=Mathf.Max(v.x,0);
            float nativeRate=0;
            int largest=0;
            for (int i=0; i<Steps.Length; ++i)
            {
                stepRates[i]/=Strides[i]*legLength;
                nativeRate+=stepRates[i];
                if (stepRates[i]>stepRates[largest]) largest=i;
            }
            if (nativeRate<.001f || !clips.TryGetValue(Steps[largest],out var dominant)) return;
            if (last!=Gait)
            {
                animation.CrossFade(dominant,.12f);
                if (stepFrame<0) phase=.09f;
                else if (Time.time-lastStepTime>.18f)
                    phase=Mathf.Repeat(Mathf.Round((phase-.09f)*2f)*.5f+.09f,1);
                gaitBlend=0;
                leftFoot.Release(); rightFoot.Release();
            }
            last=Gait;
            stepFrame=Time.frameCount;
            lastStepTime=Time.time;
            // A diagonal changes the proportions of the forward and sidestep poses.
            // Use resultant speed for the beat; use component rates only to fit the
            // feet to the ground and not to add extra footfalls on diagonals.
            float stride=0;
            for (int i=0;i<Steps.Length;i++) stride+=stepRates[i]/nativeRate*Strides[i]*legLength;
            float peak=Mathf.Lerp(1.54f,2.18f,Mathf.InverseLerp(1.4f,7.0f,screenSpeed));
            cadence=Mathf.Min(speed/stride,peak);
            float ratio=Mathf.Clamp(cadence/nativeRate,.18f,1f);
            phase=Mathf.Repeat(phase+cadence*Time.deltaTime,1f);
            gaitBlend=Mathf.MoveTowards(gaitBlend,1,Time.deltaTime/.12f);
            contact=0;
            for (int i=0;i<Steps.Length;i++)
            {
                float weight=stepRates[i]/nativeRate;
                string name=clips[Steps[i]];
                if (weight<.001f && !animation.IsPlaying(name)) continue;
                // Smooth the direction change without restarting an unfinished stride.
                var state=animation[name];
                float next=Mathf.Lerp(state.enabled?state.weight:0,weight*gaitBlend,
                    1-Mathf.Exp(-32f*Time.deltaTime));
                animation.Blend(name,next<.0002f?0:next,0);
                state.speed=0;
                state.normalizedTime=SamplePhase(phase,Contacts[i],ratio);
                contact+=weight*Contacts[i]*(Contacts[i]<.5f?ratio:1);
            }
        }

        internal void PlantFeet()
        {
            if (last!=Gait || stepFrame!=Time.frameCount) return;
            leftFoot.Apply(phase,contact,gaitBlend);
            rightFoot.Apply(Mathf.Repeat(phase+.5f,1),contact,gaitBlend);
        }

        internal void WeaponPose(string action,float position,Vector2 velocity,bool stepping,float screenSpeed=-1)
        {
            if(animation==null || !clips.TryGetValue(action,out var name)) return;
            if(stepping)
            {
                Step(velocity,screenSpeed);
                var alias = name+" · upper";
                if(animation[alias]==null && spine)
                {
                    animation.AddClip(animation.GetClip(name),alias);
                    animation[alias].layer=1;
                    animation[alias].AddMixingTransform(spine,true);
                }
                if(animation[alias]!=null)
                {
                    if(upper!=alias)
                    {
                        FadeUpper();
                        animation.CrossFade(alias,.09f);
                        upper=alias;
                    }
                    animation[alias].speed=0;
                    animation[alias].normalizedTime=Mathf.Clamp01(position);
                    return;
                }
            }
            Play(action);
            animation[name].speed=0;
            animation[name].normalizedTime=Mathf.Clamp01(position);
        }
    }
}
