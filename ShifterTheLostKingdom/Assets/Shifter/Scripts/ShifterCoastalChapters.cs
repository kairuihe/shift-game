using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;

namespace ShifterGame
{
    public sealed partial class ShifterLevel
    {
        const int OuterSecure=1, FirstSeal=2, SpanDown=4, InnerSecure=8, SecondSeal=16, DuelWon=32, ExitTaken=64;
        const string GangwayObjective = "Use Stone's E at the west crane on the south quay, or cross to the far pier with Trace";
        const string TidePointerObjective = "Face the east dial with Iris. Press E as the needle reaches the blue mark at the top";
        const float DialInspectRange = 2.45f;
        bool Port => gameObject.scene.name=="MistHarbor";
        public bool IsSequel => Port || gameObject.scene.name=="BlackCrownObservatory";
        public float LandmarkFraming(float playerZ) => IsLegacy ? (Set(64)?Mathf.SmoothStep(0,1,Mathf.InverseLerp(64,72,playerZ)):0) : IsSequel && Set(DuelWon)
            ? Mathf.SmoothStep(0f,1f,Mathf.InverseLerp(48f,55.5f,playerZ)) : 0f;
        public string StoryArea => IsLegacy ? LegacyArea : !IsSequel ? CampaignArea : Port
            ? (Set(SecondSeal) ? "Harbor Bell Court" : Set(SpanDown) ? "Pendulum Works" : "Pilot's Quay")
            : (Set(SecondSeal) ? "Crown Dome" : Set(SpanDown) ? "Eclipse Gallery" : "Refraction Terrace");
        public ShifterEnemy StoryBoss => IsLegacy ? legacyBoss : IsSequel ? coastBoss : CrownWarden;
        public string StoryBossName => IsLegacy ? LegacyBossName : !IsSequel ? "Sluice Warden" : Port ? "Bellwarden" : "Black Crown Regent";
        Vector3 SequelArrival => new Vector3(0,.1f,-10);
        Vector3 SequelCheckpoint => Set(DuelWon) ? new Vector3(0,.1f,55) :
            Set(SecondSeal) && Set(InnerSecure) ? new Vector3(0,.1f,41) :
            Set(SpanDown) ? new Vector3(SpanX,.1f,25.2f) :
            Set(FirstSeal) && Set(OuterSecure) ? new Vector3(0,.1f,13) : SequelArrival;
        string SequelObjective => !Set(FirstSeal) ? (Port?"Restore the missing harmony of the pilot bell":"Guide the starlight to the northern moon bowl") :
            !Set(OuterSecure) ? "Retake the outer court" : !Set(SpanDown) ? (Port?GangwayObjective:"Cross the broken star bridge") :
            !Set(SecondSeal) ? (Port?TidePointerObjective:"Recreate the eclipse in the gallery") :
            !Set(InnerSecure) ? "Clear the inner gallery" : !Set(DuelWon) ? "Break through the guards at "+StoryArea :
            Port ? "Ring the homecoming bell" : "Take the Black Crown from the celestial globe";
        readonly List<ShifterEnemy> coastEnemies=new List<ShifterEnemy>();
        ShifterEnemy coastBoss;
        GameObject outsideGate, sanctumGate;
        Transform crossing, escapement, prismBeamEnd, finalRelic;
        BoxCollider crossingFloor;
        readonly Transform[] instruments=new Transform[3], eclipseHands=new Transform[2];
        readonly Transform[] litKeys=new Transform[3];
        readonly bool[] turned=new bool[3];
        readonly int[] dial=new int[2];
        readonly int[] tollOrder={2,0,1};
        readonly Vector3[] mirrors={new Vector3(-5,0,0),new Vector3(3,0,0),new Vector3(3,0,7)};
        readonly Vector3[] bells={new Vector3(-4.6f,0,2.1f),new Vector3(0,0,5.1f),new Vector3(4.6f,0,2.1f)};
        readonly Vector3 starLamp=new Vector3(-5,0,-6), starBowl=new Vector3(-3,0,7);
        readonly Vector3 clockAt=new Vector3(4.7f,0,36);
        readonly AudioClip[] pitches=new AudioClip[3];
        AudioSource bellSound;
        LineRenderer reflected;
        readonly LineRenderer[] duelWarnings=new LineRenderer[3];
        readonly Vector3[] warningsFrom=new Vector3[3],warningsTo=new Vector3[3];
        int coastWave=-1, melody, swingBell=-1;
        bool hasLight, reinforcementsSent, alternatingLane;
        float swing, coastDegrees, spanPhase, nextVolley, fireAt, shownUntil, leaveAt;
        float SpanX => Port ? -3.9f : 4.2f;
        Vector3 BridgeControl => new Vector3(SpanX,0,15.4f);
        static readonly Vector3 ChapterExit=new Vector3(0,0,57);
        static readonly Vector3 Inscription=new Vector3(0,0,-4.5f);
        static readonly Vector3 EclipseChart=new Vector3(0,0,30);
        static Vector3 DialAt(int i) => new Vector3(i==0?-4.5f:4.5f,0,35.2f);
        static bool Beside(Vector3 from,Vector3 to,float radius=2.15f)
            => Mathf.Abs(from.y-to.y)<2f && Flat(from,to)<radius;
        bool GateOne => Set(OuterSecure)&&Set(FirstSeal);
        bool GateTwo => Set(InnerSecure)&&Set(SecondSeal);

        void BuildSequel()
        {
            PrepareSequelArchitecture();
            actions=Node(Port?"Harbor bells and lockwork":"Observatory optical bench",transform);
            outsideGate=Grate(Port?"Dock watch chain":"Bronze iris",new Vector3(0,0,11),20.5f,false);
            sanctumGate=Grate(Port?"Clock house grille":"Eclipse gate",new Vector3(0,0,40),20.5f,false);
            MakeSequelInstruments();
            for(int i=0;i<duelWarnings.Length;i++)
            {
                duelWarnings[i]=ShifterCombat.NewLine("Strike declaration "+i,actions,.16f,Port?new Color(.99f,.43f,.14f):new Color(1,.40f,.69f));
                duelWarnings[i].positionCount=2;duelWarnings[i].enabled=false;
            }
            if(Port)
            {
                bellSound=actions.gameObject.AddComponent<AudioSource>();bellSound.playOnAwake=false;
                for(int i=0;i<3;i++)pitches[i]=Resources.Load<AudioClip>("Shifter/Sound/harbor-bell-"+i);
            }
        }

        void RestoreSequel(int saved)
        {
            flags=saved&127;
            foreach(var e in coastEnemies) if(e){e.gameObject.SetActive(false);Destroy(e.gameObject);}
            coastEnemies.Clear();coastBoss=null;coastWave=-1;reinforcementsSent=false;
            melody=0;swing=0;swingBell=-1;hasLight=Set(FirstSeal);
            turned[0]=Set(FirstSeal);turned[1]=true;turned[2]=!Set(FirstSeal);
            dial[0]=Set(SecondSeal)?1:3;dial[1]=Set(SecondSeal)?3:1;
            spanPhase=Set(SpanDown)?1:0;coastDegrees=Set(SecondSeal)?0:70;
            leaveAt=Set(ExitTaken)?Time.time+.9f:float.PositiveInfinity;
            fireAt=shownUntil=-1;nextVolley=Time.time+4;
            RefreshSequel();
            if(!Set(OuterSecure)) CoastEncounter(0);
        }

        public int SequelMechanismSave => IsLegacy ? LegacyMechanismSave : 1024 | (hasLight?1:0) | (turned[0]?2:0) | (turned[1]?4:0) |
            (turned[2]?8:0) | (dial[0]<<4) | (dial[1]<<6) | (melody<<8);

        public void RestoreSequelMechanisms(int bits)
        {
            if(IsLegacy){RestoreLegacyMechanisms(bits);return;}
            if(!IsSequel || (bits & 1024)==0)return;
            if(!Set(FirstSeal))
            {
                hasLight=(bits&1)!=0;
                for(int i=0;i<3;i++)turned[i]=(bits&(2<<i))!=0;
                melody=Mathf.Min(2,(bits>>8)&3);
            }
            if(!Set(SecondSeal)){dial[0]=(bits>>4)&3;dial[1]=(bits>>6)&3;}
            RefreshSequel();
        }

        void StageDone(int flag)
        {
            if(Set(flag))return;
            flags|=flag;
            RefreshSequel();
            Session.Cue("lock",Session.Player.transform.position);
            Session.Checkpoint();
        }

        void RefreshSequel()
        {
            outsideGate.SetActive(!GateOne);sanctumGate.SetActive(!GateTwo);
            if(Port)
            {
                for(int i=0;i<3;i++) litKeys[i].gameObject.SetActive(Set(FirstSeal)||i<melody);
                escapement.localRotation=Quaternion.Euler(0,0,-coastDegrees);
            }
            else
            {
                DrawOptics(false);
                for(int i=0;i<2;i++)eclipseHands[i].localRotation=Quaternion.Euler(0,90*dial[i],0);
            }
            ApplySequelSpan();
            foreach(var warning in duelWarnings) if(warning && !Set(SecondSeal))warning.enabled=false;
        }

        void CoastEncounter(int index)
        {
            coastWave=index;coastEnemies.Clear();
            void Add(EnemyRole role,float x,float z)
            {
                var unit=ShifterEnemy.Spawn(new Vector3(x,.08f,z),role,actions);
                coastEnemies.Add(unit);
                if(role==EnemyRole.Warden){coastBoss=unit;unit.name=StoryBossName;}
            }
            if(index==0)
            {
                Add(Port?EnemyRole.Lancer:EnemyRole.Bulwark,-1.8f,1.5f);
                Add(Port?EnemyRole.Guard:EnemyRole.Sapper,2.4f,4.6f);
                Add(EnemyRole.Archer,-2.7f,8.2f);
                if(!Port)Add(EnemyRole.Lancer,4.3f,8.5f);
            }
            else if(index==1)
            {
                Add(EnemyRole.Bulwark,0,29);Add(Port?EnemyRole.Sapper:EnemyRole.Lancer,-3.2f,34);
                Add(EnemyRole.Archer,3,37.2f);
                if(!Port)Add(EnemyRole.Sapper,-5.3f,37.1f);
            }
            else
            {
                Add(EnemyRole.Warden,0,50.2f);
                Add(Port?EnemyRole.Archer:EnemyRole.Bulwark,4.9f,53.8f);
                nextVolley=Time.time+3.6f;
            }
        }

        void UpdateSequel(ShifterPlayer p)
        {
            var feet=p.transform.position;
            if(feet.y < -1.25f || Mathf.Abs(feet.x)>11.5f || feet.z< -15.8f || feet.z>61)
            { p.Warp(SequelCheckpoint);return; }
            if(coastWave>=0)
            {
                if(coastWave==2 && coastBoss && coastBoss.Alive && !reinforcementsSent && coastBoss.Health<coastBoss.Maximum*.55f)
                {
                    reinforcementsSent=true;
                    coastEnemies.Add(ShifterEnemy.Spawn(new Vector3(-4,.08f,52),Port?EnemyRole.Lancer:EnemyRole.Sapper,actions));
                    if(!Port)coastEnemies.Add(ShifterEnemy.Spawn(new Vector3(4,.08f,55),EnemyRole.Archer,actions));
                }
                if(!coastEnemies.Exists(e=>e&&e.Alive))
                {
                    int bit=coastWave==0?OuterSecure:coastWave==1?InnerSecure:DuelWon;
                    coastWave=-1;StageDone(bit);
                }
            }
            if (Port && GateOne && !Set(SpanDown) && p.Body.isGrounded && SailmakersPier.Contains(new Vector2(feet.x, feet.z)))
            {
                StageDone(SpanDown);
                Session.Notice("Far pier reached. The gangway lowers behind you.");
            }
            if(coastWave<0 && Set(SpanDown) && !Set(InnerSecure) && feet.z>=24)CoastEncounter(1);
            if(coastWave<0 && GateTwo && !Set(DuelWon) && feet.z>=41.8f)CoastEncounter(2);
            if(coastWave==2 && coastBoss && coastBoss.Alive) UpdateSequelVolley(p);
            else if(fireAt>0 || shownUntil>0) ClearVolley();
            if(Set(SpanDown) && spanPhase<1)
            {spanPhase=Mathf.MoveTowards(spanPhase,1,Time.deltaTime*.95f);ApplySequelSpan();}
            if(Port)
            {
                if(!Set(SecondSeal))
                {coastDegrees=Mathf.Sin(Time.time*1.15f)*71;escapement.localRotation=Quaternion.Euler(0,0,-coastDegrees);}
                if(swingBell>=0)
                {
                    swing+=Time.deltaTime;
                    instruments[swingBell].localRotation=Quaternion.Euler(0,0,Mathf.Sin(swing*14)*24*Mathf.Exp(-3.5f*swing));
                    if(swing>=1.8f){instruments[swingBell].localRotation=Quaternion.identity;swingBell=-1;}
                }
            }
            if(Set(DuelWon))finalRelic.Rotate(Vector3.up,25*Time.deltaTime,Space.Self);
            Prompt=SequelPrompt(feet);
            if(Keyboard.current!=null && Keyboard.current.fKey.wasPressedThisFrame) InteractSequel(p);
            if(Set(ExitTaken) && Time.time>=leaveAt)Session.Finish();
        }

        void ApplySequelSpan()
        {
            float eased=Mathf.SmoothStep(0,1,spanPhase);
            if(Port)crossing.localRotation=Quaternion.Euler(-78*(1-eased),0,0);
            else crossing.localScale=new Vector3(1,1,Mathf.Max(.01f,eased));
            crossingFloor.enabled=spanPhase>=.99f;
        }

        bool UseSequelSkill(int form,Vector3 feet,Vector3 aim)
        {
            if(!Port && form==1 && Beside(feet,starLamp,3.5f) && !Set(FirstSeal))
            {hasLight=true;DrawOptics(true);if(!Set(FirstSeal))Session.Checkpoint();}
            if(GateOne && !Set(SpanDown) && form==(Port?0:3) && Beside(feet,BridgeControl,3.3f))
            {StageDone(SpanDown);return true;}
            if(Port && !Set(SecondSeal) && form==2 && Beside(feet,clockAt,4.2f))
            {
                if(!Set(SpanDown)) { Session.Notice(SequelObjective); return false; }
                Vector3 d=clockAt-feet;d.y=0;
                if(d.sqrMagnitude>.12f && Vector3.Dot(d.normalized,aim.normalized)<.55f)
                { Session.Notice("Aim at the dial's base, then cast Frost Jet with E."); return false; }
                if(Mathf.Abs(coastDegrees)>22)
                { Session.Cue("step",clockAt); Session.Notice("The needle was outside the blue mark. Cast again as it passes the top."); return false; }
                coastDegrees=0;StageDone(SecondSeal);Session.Notice("The tide pointer is locked in place.");return true;
            }
            return form!=0 && form!=3;
        }

        string SequelPrompt(Vector3 feet)
        {
            if(Beside(feet,Inscription))return Port?"F  Read the captain's tablet":"F  Read the inscription";
            if(!Set(FirstSeal))
                for(int i=0;i<3;i++)if(Beside(feet,Port?bells[i]:mirrors[i])) return Port?"F  Ring the bell":"F  Turn the mirror";
            if(!Port && Set(SpanDown) && !Set(SecondSeal))
            {
                if(Beside(feet,EclipseChart))return "F  Examine the eclipse relief";
                for(int i=0;i<2;i++) if(Beside(feet,DialAt(i))) return "F  Turn the star dial";
            }
            if(Set(DuelWon) && Beside(feet,ChapterExit))return Port?"F  Ring the homecoming bell":"F  Take the Black Crown";
            if(Port && !Set(SecondSeal) && Beside(feet,clockAt,DialInspectRange))
                return Set(SpanDown) ? "Iris · E  Freeze the needle at the blue mark" : "F  Inspect the locked dial";
            if(GateOne && !Set(SpanDown) && Beside(feet,BridgeControl,2.35f))return Port?"Stone · E  Push the crane counterweight":"F  Inspect the bridge roots";
            return "";
        }

        void InteractSequel(ShifterPlayer p)
        {
            var feet=p.transform.position;
            if(p.ShadowLeft>0)return;
            if(Beside(feet,Inscription))
            {
                Session.Notice(Port?"The captain carved three marks, then one, then two, from left to right.":"The inscription reads: Kindle the dawn. Let three mirrors carry it to the moon bowl.");return;
            }
            if(!Set(FirstSeal))for(int i=0;i<3;i++)
            {
                if(!Beside(feet,Port?bells[i]:mirrors[i]))continue;
                if(Port)
                {
                    if(swingBell>=0)instruments[swingBell].localRotation=Quaternion.identity;
                    swingBell=i;swing=0;
                    if(pitches[i]){bellSound.volume=ShifterSession.Effects;bellSound.PlayOneShot(pitches[i]);}
                    melody=i==tollOrder[melody]?melody+1:(i==tollOrder[0]?1:0);
                    if(melody==3)StageDone(FirstSeal);else {RefreshSequel();Session.Checkpoint();}
                }
                else {turned[i]=!turned[i];Session.Cue("push",mirrors[i]);DrawOptics(true);if(!Set(FirstSeal))Session.Checkpoint();}
                return;
            }
            if(GateOne && !Set(SpanDown) && Beside(feet,BridgeControl,2.35f))
            {Session.Notice(Port?GangwayObjective:"A bundle of green roots lies inside the cracked bridge footing.");return;}
            if(Port && !Set(SecondSeal) && Beside(feet,clockAt,DialInspectRange))
            {Session.Notice(SequelObjective);return;}
            if(!Port && !Set(SecondSeal) && Set(SpanDown))
            {
                if(Beside(feet,EclipseChart)) {Session.Notice("The carved wings face away from each other. The west dial faces sunrise, the east dial sunset.");return;}
                for(int i=0;i<2;i++)if(Beside(feet,DialAt(i)))
                {
                    dial[i]=(dial[i]+1)%4;eclipseHands[i].localRotation=Quaternion.Euler(0,dial[i]*90,0);
                    Session.Cue("push",DialAt(i));
                    if(dial[0]==1 && dial[1]==3)StageDone(SecondSeal);else Session.Checkpoint();
                    return;
                }
            }
            if(Set(DuelWon)&&!Set(ExitTaken)&&Beside(feet,ChapterExit,2.65f))
            {
                StageDone(ExitTaken);leaveAt=Time.time+1.2f;
                if(Port && pitches[0])bellSound.PlayOneShot(pitches[0]);
                Session.Notice(Port?"Lights flare across the fog. On the hill the Black Crown answers the homecoming bell.":"The celestial globe falls still. For the first time, dawn reaches the full length of the capital's canal.");
            }
        }

        void DrawOptics(bool allowSolve)
        {
            for(int i=0;i<3;i++)instruments[i].localRotation=Quaternion.Euler(0,turned[i]?45:-45,0);
            reflected.enabled=hasLight;prismBeamEnd.gameObject.SetActive(Set(FirstSeal));
            if(!hasLight)return;
            var points=new List<Vector3>{starLamp+Vector3.up*.95f};
            Vector3 pos=starLamp,dir=Vector3.forward;
            bool solved=false;
            for(int bounce=0;bounce<4;bounce++)
            {
                float nearest=30;int choice=-1;
                for(int i=0;i<4;i++)
                {
                    Vector3 location=i==3?starBowl:mirrors[i];
                    var v=location-pos;float distance=Vector3.Dot(v,dir);
                    if(distance>.1f && distance<nearest && (v-distance*dir).sqrMagnitude<.01f){nearest=distance;choice=i;}
                }
                if(choice<0)
                {
                    float max=dir.x>0?9-pos.x:dir.x<0?9+pos.x:dir.z>0?11-pos.z:pos.z+10;
                    points.Add(pos+dir*Mathf.Max(.4f,max)+Vector3.up*.95f);break;
                }
                pos=choice==3?starBowl:mirrors[choice];points.Add(pos+Vector3.up*.95f);
                if(choice==3){solved=true;break;}
                dir=turned[choice]?new Vector3(dir.z,0,dir.x):new Vector3(-dir.z,0,-dir.x);
            }
            reflected.positionCount=points.Count;reflected.SetPositions(points.ToArray());
            if(allowSolve && solved && !Set(FirstSeal))StageDone(FirstSeal);
        }

        void UpdateSequelVolley(ShifterPlayer player)
        {
            float now=Time.time;
            if(shownUntil>0 && now>shownUntil){ClearVolley();return;}
            if(fireAt>0 && now>=fireAt)
            {
                var feet=player.transform.position;
                bool hit=false;
                for(int i=0;i<3;i++)
                {
                    Vector3 a=warningsFrom[i],b=warningsTo[i],seg=b-a;
                    float t=Mathf.Clamp01(Vector3.Dot(feet-a,seg)/seg.sqrMagnitude);
                    if(Flat(feet,a+seg*t)<(Port?.92f:.76f) && feet.y<1.12f)hit=true;
                    duelWarnings[i].widthMultiplier=Port?.98f:.70f;
                    ShifterCombat.Tint(duelWarnings[i],Port?new Color(.6f,.93f,.97f):new Color(1,.78f,.84f));
                }
                if(hit)player.TakeDamage(Port?17:22);
                fireAt=-1;shownUntil=now+.32f;return;
            }
            if(shownUntil>0 || fireAt>0 || now<nextVolley || player.transform.position.z<42 || coastBoss.Frozen)return;
            alternatingLane=!alternatingLane;
            var center=new Vector3(0,.12f,50);
            for(int i=0;i<3;i++)
            {
                if(Port)
                {
                    float x=(i-1)*5.3f+(alternatingLane?.9f:-.9f);
                    warningsFrom[i]=new Vector3(x,.1f,42);warningsTo[i]=new Vector3(x,.1f,58.8f);
                }
                else
                {
                    Vector3 dir=Quaternion.Euler(0,60*i+(alternatingLane?15:45),0)*Vector3.forward;
                    warningsFrom[i]=center-dir*8;warningsTo[i]=center+dir*8;
                }
                duelWarnings[i].widthMultiplier=.13f;
                ShifterCombat.Tint(duelWarnings[i],Port?new Color(1,.49f,.15f):new Color(1,.35f,.60f));
                duelWarnings[i].SetPosition(0,warningsFrom[i]);duelWarnings[i].SetPosition(1,warningsTo[i]);duelWarnings[i].enabled=true;
            }
            fireAt=now+(reinforcementsSent?1.15f:1.55f);nextVolley=now+(reinforcementsSent?4.2f:5.1f);
            Session.Cue("warn",player.transform.position);
        }

        void ClearVolley()
        {
            fireAt=shownUntil=-1;
            foreach(var warning in duelWarnings)warning.enabled=false;
        }
    }
}
