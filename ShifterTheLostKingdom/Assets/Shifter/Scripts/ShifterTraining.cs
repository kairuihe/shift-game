using UnityEngine;

namespace ShifterGame
{
    public sealed partial class ShifterLevel
    {
        const int TrainingOpen = 1 << 6, FirstLesson = 1 << 7, FinalClear = 1 << 12;
        static readonly float[] Threshold = {20.6f,34f,47.5f,61f,76f,90f};
        static readonly string[] Halls = {"Hammer Chamber","Lampkeeper's Walk","Frostwheel Pump Room","Rootspan Canal","Shadowgate Post","Furnace Court"};
        static readonly string[] SkillTask = {"Push the counterweight along the brass rail","Light the gold inscription with an orb","Freeze the spinning wheel or the guard","Grow a vine bridge across the gap","Shadowstep through the teal grate"};
        static readonly string[] WeaponTask = {"Hit the guard with the stone hammer","Hit the archer with a light bolt","Strike the guard with the ice blade","Hit the archer with a seed net","Hit the archer with the boomerang"};
        static readonly Vector3 WeightStart = new Vector3(-3.3f,0,25.6f), WeightEnd = new Vector3(-3.3f,0,28.1f);
        static readonly Vector3 LampMark = new Vector3(2.7f,1.15f,40.3f), Brake = new Vector3(3.25f,1.25f,54.6f);
        static readonly Vector3 GardenRoot = new Vector3(0,0,68.3f), GardenFarRoot = new Vector3(0,0,72.54f);
        static readonly Vector3 VineOrigin = new Vector3(0,0,68.96f), FinalExit = new Vector3(0,0,106.4f);
        static readonly Vector3[] SparringSpawns =
        {
            new Vector3(.8f,.08f,30),new Vector3(-1.4f,.08f,43.5f),new Vector3(-.9f,.08f,56.8f),
            new Vector3(.8f,.08f,73.2f),new Vector3(1.0f,.08f,86.1f)
        };
        readonly GameObject[] locks = new GameObject[6];
        ShifterEnemy trainee, finalGuard, finalArcher;
        Collider phaseFence, tendrilSurface;
        Transform weight, engraving, brakeWheel, tendrils, beaconFlame;
        float weightMotion=-1, vineMotion=-1, brakeFrozen, brakeAngle, shadowFromZ;
        bool skillSeen, weaponSeen, finalStarted, phaseEntry, vineFromFarBank;
        int spawnedLesson=-1;
        public int CompletedLessons
        {
            get
            {
                int i=0;
                while(i<5 && Set(FirstLesson << i)) i++;
                return i;
            }
        }
        public int ActiveLesson => !IsLegacy && !IsSequel && !Crown && Set(TrainingOpen) ? CompletedLessons : -1;
        public bool LessonSkillDone => skillSeen;
        public bool LessonHitDone => weaponSeen;
        public string LessonName => ActiveLesson<0 ? "Canal Workshop" : Halls[ActiveLesson];
        Vector3 TrainingSpawn => new Vector3(0,.1f,Set(FinalClear)?103.4f:Threshold[CompletedLessons]+1.45f);

        string TrainingObjective
        {
            get
            {
                int i=CompletedLessons;
                if(i==5) return Set(FinalClear)?"Pass the furnace arch and press F to finish training":"Defeat the guards and archers in the furnace court";
                if(!skillSeen)return ShifterPlayer.Names[i]+" · "+SkillTask[i];
                if(!weaponSeen)return WeaponTask[i];
                return "Defeat the guards in "+Halls[i];
            }
        }

        string TrainingPrompt(ShifterPlayer p)
        {
            int i=CompletedLessons;
            if(i==5)
                return Set(FinalClear)?(Flat(p.transform.position,FinalExit)<2.6f?"F  Finish training":"Follow the gold line to the furnace arch"):
                    (p.transform.position.z<91?"Pass the last gate into the furnace court":"Switch forms freely. Dodge the warning marks, then strike.");
            if(p.transform.position.z < Threshold[i]-.15f) return "Go through the brass arch into "+Halls[i];
            if(p.Form!=i) return "Hold Shift and choose "+ShifterPlayer.Names[i]+"  ·  "+Halls[i];
            if(!skillSeen)
            {
                switch(i)
                {
                    case 0:return "Press E by the left counterweight. Swing your hammer to hit nearby enemies.";
                    case 1:return "Press E by the right tablet to light it. Aim at the archer and left-click.";
                    case 2:return "Aim at the guard or the right wheel with RMB. Press E to freeze, then strike.";
                    case 3:return p.transform.position.z>=71.9f
                        ? "North bank: stand in the ring between the green shoots and press E."
                        : "South bank: stand in the ring between the green shoots and press E.";
                    default:return "Press E at the teal grate and step through. Throw when Shadowstep ends.";
                }
            }
            return !weaponSeen?WeaponTask[i]+"  ·  Tap LMB or hold and release to charge":"Defeat the guards to save your progress and open the next gate";
        }

        public void RecordWeaponHit(int attackingForm, ShifterEnemy target)
        {
            if (IsLegacy || IsSequel || Crown || weaponSeen || !target || target!=trainee || ActiveLesson!=attackingForm) return;
            weaponSeen=true;
            Session.Notice(ShifterPlayer.Names[attackingForm]+" · Weapon hit confirmed");
        }
        void SkillMastered()
        {
            if (skillSeen) return;
            skillSeen=true;
            Session.Cue("sigil",Session.Player.transform.position);
            Session.Notice(ShifterPlayer.Names[ActiveLesson]+" · Skill trial complete");
        }
        GameObject Grate(string name,Vector3 center,float width,bool shadow)
        {
            var root=Node(name,actions);
            root.localPosition=center;
            var mesh=new ShifterMasonry();
            int n=Mathf.RoundToInt(width/.54f);
            for(int i=0;i<=n;i++)
            {
                float x=(i/(float)n-.5f)*width;
                mesh.Box(shadow?oxide:ink,x,1.43f,0,.105f,2.86f,.13f);
                mesh.Column(shadow?foam:brass,new Vector3(x,2.80f,0),.105f,.018f,.26f,4);
                if(i%2==0)mesh.Box(shadow?foam:gold,x,1.28f,-.089f,.12f,.15f,.036f);
            }
            mesh.Box(shadow?oxide:copper,0,.43f,0,width,.11f,.17f);
            mesh.Box(shadow?oxide:copper,0,2.47f,0,width,.11f,.17f);
            mesh.Bake(root,owned);
            AddCollider(root,"Gate collision",new Vector3(0,1.5f,0),new Vector3(width,3f,.22f));
            return root.gameObject;
        }
        void BuildTrainingMechanisms()
        {
            for (int i=0;i<locks.Length;i++)
                locks[i]=Grate(i==0?"Workshop pressure gate":"Challenge latch "+i,
                    new Vector3(0,0,i==0?20.42f:Threshold[i]-.10f),i==0?16.6f:12.7f,false);
            weight=Model("Keystone",actions,WeightStart,Vector3.zero,.84f).transform;
            AddCollider(weight,"Pressure weight",new Vector3(0,.5f,0),new Vector3(2f,1f,2f));
            engraving=Model("Relief",actions,LampMark,new Vector3(0,180,0),.70f).transform;
            brakeWheel=Model("CanalWheel",actions,Brake,new Vector3(0,180,0),.95f).transform;
            phaseFence=Grate("Shadow practice grille",new Vector3(0,0,82.7f),12.7f,true).GetComponentInChildren<Collider>();
            tendrils=Node("Grafted bridge",actions);
            tendrils.localPosition=VineOrigin;
            var grow=new ShifterMasonry();
            for(int i=0;i<12;i++)
            {
                float z=i*.292f;float t=i/11f;
                grow.Box(i%3==1?leafLight:copper,new Vector3(0,-.12f,z),new Vector3(2.52f,.22f,.26f),Quaternion.Euler(0,Mathf.Sin(i*5)*2,0));
                for(int s=-1;s<=1;s+=2)
                {
                    Vector3 a=new Vector3(s*(1.13f+.055f*Mathf.Sin(t*12)),-.06f,z);
                    Vector3 b=new Vector3(s*(1.13f+.055f*Mathf.Sin((t+.09f)*12)),-.06f,z+.30f);
                    grow.Beam(leaf,a,b,.18f,.19f);
                    if(i%3==0)grow.Column(leafLight,a,.14f,.012f,.32f,5);
                }
            }
            grow.Bake(tendrils,owned);
            tendrilSurface=AddCollider(tendrils,"Vine decking",new Vector3(0,-.115f,1.58f),new Vector3(2.57f,.23f,3.57f));
            var flame=Node("Lantern lettering",actions);
            flame.localPosition=LampMark+Vector3.up*.09f+Vector3.back*.12f;
            var sun=new ShifterMasonry();
            sun.Column(ember,Vector3.up*.66f,.18f,.015f,.36f,7);
            sun.Bake(flame,owned);beaconFlame=flame;
        }
        static void RemoveEnemy(ref ShifterEnemy enemy)
        {
            if(!enemy)return;
            enemy.gameObject.SetActive(false);Destroy(enemy.gameObject);enemy=null;
        }
        void ResetTraining()
        {
            RemoveEnemy(ref trainee);RemoveEnemy(ref finalGuard);RemoveEnemy(ref finalArcher);
            spawnedLesson=-1;skillSeen=false;weaponSeen=false;finalStarted=false;phaseEntry=false;
            weightMotion=vineMotion=-1;brakeAngle=0;brakeFrozen=0;
            int done=CompletedLessons;
            weight.localPosition=done>=1?WeightEnd:WeightStart;
            engraving.gameObject.SetActive(done>=2);beaconFlame.gameObject.SetActive(done>=2);
            tendrils.localPosition=VineOrigin;tendrils.localScale=Vector3.one;tendrils.gameObject.SetActive(done>=4);tendrilSurface.enabled=done>=4;
            RefreshTrainingGates();
        }
        void RefreshTrainingGates()
        {
            locks[0].SetActive(!Set(TrainingOpen));
            for(int i=1;i<locks.Length;i++) locks[i].SetActive(!Set(FirstLesson<<(i-1)));
        }
        bool TrainingSkill(int form,Vector3 feet,Vector3 aim)
        {
            int lesson=ActiveLesson;
            if(form==0)
            {
                if(lesson!=0 || skillSeen || weightMotion>=0 || Flat(feet,WeightStart)>2.9f)
                {Session.Notice(lesson==0?"Approach the counterweight on the left rail":"No counterweight within reach");return false;}
                weightMotion=0;Session.Cue("push",weight.position);return true;
            }
            if(form==3)
            {
                bool nearSouth=Flat(feet,GardenRoot)<=3.15f && feet.z<69.2f;
                bool nearNorth=Flat(feet,GardenFarRoot)<=3.15f && feet.z>71.9f;
                if(lesson!=3 || skillSeen || vineMotion>=0 || (!nearSouth && !nearNorth))
                {Session.Notice(lesson==3?"Stand in the ring between the two shoots on this bank":"No growing point within reach");return false;}
                vineFromFarBank=nearNorth;
                vineMotion=0;GrowSpan(.015f);tendrils.gameObject.SetActive(true);
                tendrilSurface.enabled=false;Session.Cue("grow",tendrils.position);return true;
            }
            if(form==2 && lesson==2)
            {
                Vector3 start=feet+Vector3.up*1.04f, ray=Brake-start;
                if(ray.magnitude<5.85f && Vector3.Dot(aim,ray.normalized)>.79f &&
                   ShifterCombat.StaticReach(start,ray.normalized,ray.magnitude)>=ray.magnitude-.1f)
                {brakeFrozen=4;SkillMastered();}
            }
            return true;
        }
        void UpdateTraining(ShifterPlayer p)
        {
            if(!Set(TrainingOpen))return;
            int i=CompletedLessons;
            var pos=p.transform.position;
            if(i==5)
            {
                if(!Set(FinalClear) && pos.z>90.4f && !finalStarted)
                {
                    finalStarted=true;
                    finalGuard=ShifterEnemy.Spawn(new Vector3(-1.7f,.08f,96.4f),false,actions);
                    finalArcher=ShifterEnemy.Spawn(new Vector3(2.75f,.08f,101f),true,actions);
                    Session.Notice("Furnace Court · Defeat the guards and archers");
                }
                if(finalStarted && !Set(FinalClear) && !finalGuard.Alive && !finalArcher.Alive)
                {Remember(FinalClear);Session.Cue("lock",FinalExit);Session.Notice("The furnace gate is lit. Leave through the north arch.");}
                return;
            }
            if(!trainee && pos.z>Threshold[i]-.15f && pos.z<Threshold[i+1]+1f)
            {
                trainee=ShifterEnemy.Spawn(SparringSpawns[i],i==1||i==3||i==4,actions);
                spawnedLesson=i;
                Session.Notice(Halls[i]+" · "+ShifterPlayer.Names[i]);
            }
            UpdateLessonMechanisms(i,p);
            if (spawnedLesson!=i || !trainee || trainee.Alive)return;
            if(weaponSeen && skillSeen)
            {
                RemoveEnemy(ref trainee); spawnedLesson=-1;
                // Clear the transient state before saving; reload begins at the next safe gate.
                weaponSeen=skillSeen=false;phaseEntry=false;
                Remember(FirstLesson<<i);RefreshTrainingGates();
                Session.Cue("lock",new Vector3(0,0,Threshold[i+1]));
                Session.Notice(Halls[i]+" clear · "+(i==4?"Enter the Furnace Court":Halls[i+1]+" unlocked"));
            }
            else if(!weaponSeen)
            {
                RemoveEnemy(ref trainee);
                Session.Notice("Use "+ShifterPlayer.Names[i]+"'s basic attack to hit the new training guard");
            }
        }
        void GrowSpan(float fraction)
        {
            // The far lip stays fixed when the seed is cast from the northern root.
            tendrils.localPosition=VineOrigin+(vineFromFarBank ? Vector3.forward*(3.32f*(1-fraction)) : Vector3.zero);
            tendrils.localScale=new Vector3(1,1,fraction);
        }
        void UpdateLessonMechanisms(int i,ShifterPlayer p)
        {
            var pos=p.transform.position;
            if(weightMotion>=0)
            {
                weightMotion=Mathf.Min(1,weightMotion+Time.deltaTime*.95f);
                weight.position=Vector3.Lerp(WeightStart,WeightEnd,Mathf.SmoothStep(0,1,weightMotion));
                if(weightMotion>=1){weightMotion=-1;SkillMastered();Session.Cue("lock",WeightEnd);}
            }
            if(i==1 && !skillSeen && p.LightLeft>0 && Flat(pos,LampMark)<4.2f)
            {
                Vector3 from=pos+Vector3.up*1.25f,ray=LampMark-from;
                if(ShifterCombat.StaticReach(from,ray.normalized,ray.magnitude)>=ray.magnitude-.15f)
                {engraving.gameObject.SetActive(true);beaconFlame.gameObject.SetActive(true);SkillMastered();}
            }
            if(i==2)
            {
                if(trainee && trainee.Frozen && p.Form==2 && Time.time-p.ReadyAt[2]+8<.30f)SkillMastered();
                if(brakeFrozen>0)brakeFrozen-=Time.deltaTime;
                else{brakeAngle=(brakeAngle+90*Time.deltaTime)%360;brakeWheel.rotation=Quaternion.Euler(0,180,0)*Quaternion.AngleAxis(brakeAngle,Vector3.forward);}
            }
            if(vineMotion>=0)
            {
                vineMotion=Mathf.Min(1,vineMotion+Time.deltaTime);
                GrowSpan(Mathf.Max(.015f,Mathf.SmoothStep(0,1,vineMotion)));
                if(vineMotion>=1){vineMotion=-1;tendrilSurface.enabled=true;SkillMastered();Session.Cue("lock",tendrils.position);}
            }
            if(i==4 && !skillSeen && p.ShadowLeft>0)
            {
                if(pos.z<82.63f) {phaseEntry=true;shadowFromZ=pos.z;}
                if(phaseEntry && shadowFromZ<82.63f && pos.z>83.20f)SkillMastered();
            }
            else if(i==4 && p.ShadowLeft<=0)phaseEntry=false;
        }
    }
}
