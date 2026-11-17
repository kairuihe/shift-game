using UnityEngine;

namespace ShiftGame
{
    // The formal level couples abilities on shared machinery and lets the final
    // encounter be solved in either direction; checkpoints precede whole rooms.
    public static class ShiftChallengeWorld
    {
        static Transform root;
        static ShiftCircuitSeal finalSeal;
        static Material jade,teal,stone,path,dark,gold,violet,cyan,green,amber,white;
        public static void Build(ShiftGameController game)
        {
            ShiftWorld.BeginWorld("SHIFT · Convergence — Formal Level"); root=ShiftWorld.Root;
            jade=Mat("Storm jade",new Color(.19f,.47f,.44f)); teal=Mat("Storm blue",new Color(.20f,.38f,.50f));
            stone=Mat("Warm masonry",new Color(.63f,.65f,.58f)); path=Mat("Convergence ivory",new Color(.81f,.84f,.71f));
            dark=Mat("Obsidian",new Color(.12f,.16f,.23f)); gold=Mat("Convergence brass",ShiftWorld.Light,.2f);
            violet=Mat("Veil light",ShiftWorld.Shadow,.45f); cyan=ShiftWorld.IceMaterial;
            green=Mat("Living jade",ShiftWorld.Life,.15f); amber=Mat("Storm amber",ShiftWorld.TimeColor,.55f);
            white=Mat("Soft white",new Color(.92f,.96f,.93f));
            ShiftWorld.Island("Convergence landing",new Vector3(0,0,4),22,20,jade); // -6..14
            ShiftWorld.Island("Veiled bridgehead",new Vector3(0,0,35),20,10,teal); // 30..40
            ShiftWorld.Island("First high refuge",new Vector3(0,4.5f,51),22,10,jade); // 46..56
            ShiftWorld.Island("Split seedlock",new Vector3(0,4.5f,70),22,10,teal); // 65..75
            ShiftWorld.Island("Storm gallery",new Vector3(0,9,85),22,10,jade); // 80..90
            ShiftWorld.Island("Convergence court",new Vector3(0,9,122),31,32,teal); // 106..138
            ShiftWorld.Island("Sky sigil terrace",new Vector3(9,13.5f,130),8,8,jade); // 126..134
            ShiftWorld.Island("The reconciled heart",new Vector3(0,9,147),20,12,jade); // 141..153
            ShiftWorld.Bridge("Summit approach causeway",new Vector3(0,9.04f,139.5f),5,5,path,true);
            RefractedCrossing(); RootboundBastion(); ConvergenceCourt(); Finish(); Surroundings();
            game.Stage=0;
            game.Objective="交织裂谷：光与冰共同控制旋桥。过桥后用暗影和生命抵达高台。 / Reveal + freeze the same bridge.";
        }

        static void RefractedCrossing()
        {
            ShiftWorld.Path(0,-2,11,0);
            ShiftWorld.Checkpoint("combat-0",new Vector3(0,.18f,7),5,0,
                "交织裂谷：先显形旋桥，再在对齐时冻结。过桥后用暗影与植物继续。 / Reveal, align and freeze.");
            Text("CONVERGENCE",new Vector3(0,2.6f,-3.3f),.65f,ShiftWorld.Light);
            Text("I  /  REFRACTED CROSSING",new Vector3(0,.25f,5),.32f,Color.white);
            Text("LIGHT REVEALS · ICE HOLDS",new Vector3(0,2.2f,12),.23f,ShiftWorld.Ice);
            ShiftWorld.Shrine(new Vector3(-6,0,1));
            ShiftWorld.Tree(new Vector3(-8,0,7),1.1f,ShiftWorld.Shadow);
            ShiftWorld.Tree(new Vector3(8,0,2),1.1f,ShiftWorld.Life);
            ShiftWorld.Coins(new Vector3(2,.7f,1),new Vector3(2,.7f,8),5);
            // Consume the stage combat checkpoint on permanent ground before
            // any enemy can first engage the player over the timed span.
            Enemy(new Vector3(5,0,7),EnemyKind.Guard,6);
            // Two different heroes operate the very same bridge. Neither action
            // alone guarantees a crossing, and the far shore is always safe.
            var bridge=RotorBridge("Refracted span",new Vector3(0,.04f,22),18,3.8f);
            var light=LightDevice("Refracted light engine",new Vector3(-1.7f,0,10.5f),bridge,28);
            var frost=FrostDevice("Refracted stasis engine",new Vector3(1.7f,0,11),bridge.transform,12,.29f,58);
            frost.IceRenderers=bridge.GetComponentsInChildren<Renderer>();
            Relay(light,new Vector3(-2,0,31.8f),ShiftWorld.Light,"Refracted far light");
            Relay(frost,new Vector3(2,0,31.8f),ShiftWorld.Ice,"Refracted far stasis");
            // A guarded wall breaks sight lines and forces a mid-encounter swap.
            Gate("Bridgehead shadow wall",new Vector3(0,0,35),0,26);
            Enemy(new Vector3(5,0,32.2f),EnemyKind.Spitter,9);
            Enemy(new Vector3(-4,0,37.4f),EnemyKind.Guard,8);
            var plant=Plant("Bridgehead living stair",new Vector3(-2,0,37.5f),
                new Vector3(0,.04f,43),4,8,new Vector3(0,2.23f,42.2f),true);
            Relay(plant,new Vector3(-2,4.5f,47),ShiftWorld.Life,"Bridgehead upper bud");
            Text("SHADE THROUGH · FLORA UP",new Vector3(0,2.2f,37),.21f,ShiftWorld.Life);
        }

        static void RootboundBastion()
        {
            ShiftWorld.Checkpoint("convergence-roots",new Vector3(0,4.68f,48),46.5f,1,
                "风暴花园：先借植物到左岸，穿过侧墙，再从右侧操控光桥与藤梯。 / Cross left; unlock the right-hand route.");
            Text("II  /  ROOTBOUND BASTION",new Vector3(0,4.75f,50),.32f,ShiftWorld.Life);
            ShiftWorld.Path(-5,49,54,4.5f);
            Enemy(new Vector3(4,4.5f,50),EnemyKind.Guard,8);
            ShiftWorld.Tree(new Vector3(8,4.5f,52),1.1f,ShiftWorld.Life);
            // The bridge lands left of a longitudinal shadow partition; the
            // ladder starts on its right. The same plant must change twice.
            var plant=Plant("Seedlock bifurcating vine",new Vector3(-6.5f,4.5f,53),
                new Vector3(-5,4.54f,62),4.2f,13,new Vector3(5,6.73f,76.2f),false);
            Relay(plant,new Vector3(6.7f,4.5f,72),ShiftWorld.Life,"Seedlock far bud");
            Relay(plant,new Vector3(6.7f,9,81),ShiftWorld.Life,"Seedlock upper bud");
            Gate("Seedlock lateral shadow wall",new Vector3(0,4.5f,70),90,17);
            Enemy(new Vector3(-6,4.5f,69),EnemyKind.Turtle,7);
            Enemy(new Vector3(7,4.5f,68),EnemyKind.Spitter,8);
            ShiftWorld.Coins(new Vector3(-5,5.2f,66),new Vector3(-5,5.2f,72),4);
            Text("LEFT BANK  →  SHADE  →  RIGHT BANK",new Vector3(0,7.7f,70),.22f,ShiftWorld.Shadow);
            // Halo may prepare the next span from the lower chamber before
            // Flora raises the ladder, or activate its upper relay afterwards.
            var span=RotorBridge("Storm gallery light span",new Vector3(0,9.04f,98),18,3.8f);
            var light=LightDevice("Seedlock remote light well",new Vector3(5,4.5f,69),span,0);
            Relay(light,new Vector3(2,9,87),ShiftWorld.Light,"Gallery light relay");
            var frost=FrostDevice("Storm gallery stasis",new Vector3(-2,9,87),span.transform,12,.33f,64);
            frost.IceRenderers=span.GetComponentsInChildren<Renderer>();
            Relay(frost,new Vector3(-2,9,107.7f),ShiftWorld.Ice,"Court stasis return");
            Relay(light,new Vector3(2,9,107.7f),ShiftWorld.Light,"Court light return");
            Enemy(new Vector3(-6,9,84),EnemyKind.Spitter,9);
            ShiftWorld.Path(5,81,85,9);
            ShiftWorld.Crystal(new Vector3(-8,9,86),1.6f);
            Text("THE SAME SPAN NEEDS LIGHT + ICE",new Vector3(0,11.3f,89),.22f,ShiftWorld.Ice);
        }

        static void ConvergenceCourt()
        {
            ShiftWorld.Checkpoint("convergence-court",new Vector3(0,9.18f,109),106.3f,2,
                "回环堡垒：显露双符文，自选左右路线取回，并击败守卫。冻结转轮能创造安全战斗窗口。 / Two sigils + guardians.");
            Text("III  /  THE CONVERGENCE COURT",new Vector3(0,9.25f,110),.31f,ShiftWorld.TimeColor);
            ShiftWorld.GroundRing(new Vector3(0,9.18f,121),6.5f,gold);
            ShiftWorld.Shrine(new Vector3(-9,9,109));
            var symbolRoot=new GameObject("Hidden convergence sigils"); symbolRoot.transform.SetParent(root,false);
            // The left objective is inside a closed courtyard. Long wall ends
            // and a solid roofline prevent bypassing the designated shadow door.
            Gate("Courtyard shadow entrance",new Vector3(-6,9,120),90,14);
            Box("Courtyard north wall",new Vector3(-10.25f,11.1f,127),new Vector3(9.5f,4.2f,.8f),dark,true);
            Box("Courtyard south wall",new Vector3(-10.25f,11.1f,113),new Vector3(9.5f,4.2f,.8f),dark,true);
            Box("Courtyard west wall",new Vector3(-14.5f,11.1f,120),new Vector3(.8f,4.2f,14.8f),dark,true);
            var shadowSigil=Sigil("暮影符文 / Veil sigil",new Vector3(-11,9,120),symbolRoot.transform,ShiftWorld.Shadow);
            // The right objective is on a separate 4.5 m high terrace. Players
            // can take this route first and attack the court from high ground.
            var plant=Plant("Court ascent vine",new Vector3(9,9,117),
                new Vector3(9,9.04f,122),4,10,new Vector3(9,11.73f,122.2f),true);
            Relay(plant,new Vector3(11,13.5f,127.3f),ShiftWorld.Life,"Court upper bud");
            var skySigil=Sigil("繁枝符文 / Sky sigil",new Vector3(9,13.5f,130),symbolRoot.transform,ShiftWorld.Life);
            // This specified light device reveals both symbols, so Halo remains
            // useful during combat rather than having a separate corridor test.
            var light=LightDevice("Court revelation well",new Vector3(1.5f,9,112),null,0);
            light.Symbols=symbolRoot; light.SetRevealed(false);
            Text("HALO REVEALS THE TWO SEALS",new Vector3(1.5f,11.8f,112),.21f,ShiftWorld.Light);
            var rotorA=HazardRotor(new Vector3(0,9,121),"Court northern sweep",.7f);
            var rotorB=HazardRotor(new Vector3(5,9,133),"Court southern sweep",-.6f);
            var sealRoot=new GameObject("Convergence circuit seal");sealRoot.transform.SetParent(root,false);
            var seal=sealRoot.AddComponent<ShiftCircuitSeal>(); finalSeal=seal;
            seal.Relays.Add(shadowSigil); seal.Relays.Add(skySigil);
            seal.Barrier=Box("Final convergence barrier",new Vector3(0,13,136),new Vector3(35,8,.6f),amber,true);
            seal.Guardians.Add(Enemy(new Vector3(-10,9,117),EnemyKind.Guard,12));
            seal.Guardians.Add(Enemy(new Vector3(-11,9,123),EnemyKind.Spitter,12));
            seal.Guardians.Add(Enemy(new Vector3(5,9,116),EnemyKind.Guard,14));
            seal.Guardians.Add(Enemy(new Vector3(-1,9,129),EnemyKind.Turtle,14));
            var courtSpitter=Enemy(new Vector3(0,9,132),EnemyKind.Spitter,14);
            courtSpitter.LeashRadius=4.5f;
            seal.Guardians.Add(courtSpitter);
            seal.Guardians.Add(Enemy(new Vector3(9,13.5f,132),EnemyKind.Guard,10));
            foreach(var enemy in seal.Guardians) enemy.Mandatory=true;
            // Permanent low cover does not intersect any walkable top surface.
            Box("Court cover west",new Vector3(-2.8f,9.65f,115),new Vector3(2.6f,1.3f,1.3f),stone,true);
            Box("Court cover east",new Vector3(5,9.65f,125),new Vector3(2.1f,1.3f,1.4f),stone,true);
            ShiftWorld.Coins(new Vector3(2,9.7f,113),new Vector3(2,9.7f,117),4);
            ShiftWorld.Coins(new Vector3(9,14.2f,128),new Vector3(9,14.2f,132),3);
            Text("IRIS: ONE ROTOR AT A TIME",new Vector3(-.5f,11.8f,125),.20f,ShiftWorld.Ice);
            Text("TWO SIGILS  +  ALL GUARDIANS",new Vector3(0,12.5f,136),.24f,ShiftWorld.Light);
        }

        static void Finish()
        {
            ShiftWorld.Path(0,142,147,9);
            var finish=new GameObject("Convergence heart · finish");finish.transform.SetParent(root,false);finish.transform.position=new Vector3(0,9,147);
            var art=Resources.Load<GameObject>("ShiftArt/ConvergenceCore");
            Transform halo;
            if(art)
            {
                var model=Object.Instantiate(art,finish.transform);ShiftVisual.FixMaterials(model);
                halo=new GameObject("Convergence orbit").transform;halo.SetParent(finish.transform,false);
            }
            else halo=ShiftWorld.Ring("Fivefold orbit",finish.transform,new Vector3(0,2.8f,0),2,.12f,gold).transform;
            var beacon=finish.AddComponent<ShiftFinishBeacon>();beacon.Halo=halo;beacon.RequiredCircuit=finalSeal;
            ShiftWorld.GroundRing(new Vector3(0,9.2f,147),3,gold);
            Text("THE FIVE BECOME ONE",new Vector3(0,9.3f,143),.32f,ShiftWorld.Light);
            ShiftWorld.Tree(new Vector3(-7,9,148),1.2f,ShiftWorld.Life);
            ShiftWorld.Tree(new Vector3(7,9,149),1.15f,ShiftWorld.Light);
        }

        static GameObject RotorBridge(string name,Vector3 position,float length,float width)
        {
            var pivot=new GameObject(name);pivot.transform.SetParent(root,false);pivot.transform.position=position;
            ShiftWorld.Box(name+" deck",pivot.transform,Vector3.zero,new Vector3(width,.28f,length),cyan,true);
            ShiftWorld.Box(name+" centerline",pivot.transform,new Vector3(0,.19f,0),new Vector3(.16f,.06f,length-.3f),gold,false);
            for(int i=0;i<8;i++) ShiftWorld.Box("Span brace",pivot.transform,new Vector3(0,-.3f,-length*.43f+i*length*.123f),new Vector3(width+.35f,.26f,.35f),dark,false);
            return pivot;
        }
        static ShiftLightBridge LightDevice(string name,Vector3 position,GameObject bridge,float duration)
        {
            var obj=new GameObject(name);obj.transform.SetParent(root,false);obj.transform.position=position;
            ShiftWorld.Cylinder("Light pedestal",obj.transform,new Vector3(0,.3f,0),new Vector3(.8f,.3f,.8f),dark,true);
            ShiftWorld.Sphere("Light focus",obj.transform,new Vector3(0,1.4f,0),Vector3.one*.65f,gold,false).AddComponent<ShiftFloatDecoration>();
            ShiftWorld.Ring("Light focus ring",obj.transform,new Vector3(0,1.3f,0),.7f,.06f,gold).transform.localRotation=Quaternion.Euler(65,0,0);
            var light=obj.AddComponent<ShiftLightBridge>();light.Bridge=bridge;light.RevealDuration=duration;light.SetRevealed(false);
            return light;
        }
        static ShiftFrostMechanism FrostDevice(string name,Vector3 position,Transform target,float duration,float speed,float angle)
        {
            var obj=new GameObject(name);obj.transform.SetParent(root,false);obj.transform.position=position;
            ShiftWorld.Cylinder("Stasis plinth",obj.transform,new Vector3(0,.15f,0),new Vector3(.8f,.15f,.8f),dark,true);
            ShiftWorld.Sphere("Stasis crystal",obj.transform,new Vector3(0,1.3f,0),new Vector3(.5f,.8f,.5f),ShiftWorld.IceBrightMaterial,false).AddComponent<ShiftFloatDecoration>();
            var mechanism=obj.AddComponent<ShiftFrostMechanism>();mechanism.MovingBridge=target;mechanism.FreezeDuration=duration;
            mechanism.AngularSpeed=speed;mechanism.MaxAngle=angle;
            if(angle>0) mechanism.StatusLabel=ShiftWorld.WorldText("WAIT FOR ALIGNMENT",position+new Vector3(0,2.6f,0),.25f,ShiftWorld.Ice).GetComponent<TextMesh>();
            return mechanism;
        }
        static ShiftPlantMechanism Plant(string name,Vector3 bud,Vector3 bridgeCenter,float width,float length,Vector3 ladderCenter,bool bridgeInitially)
        {
            var obj=new GameObject(name);obj.transform.SetParent(root,false);obj.transform.position=bud;ShiftWorld.Bud(obj.transform,Vector3.zero);
            var plant=obj.AddComponent<ShiftPlantMechanism>();
            plant.Bridge=ShiftWorld.Bridge(name+" · bridge",bridgeCenter,width,length,green,true);
            var ladder=new GameObject(name+" · ladder");ladder.transform.SetParent(root,false);ladder.transform.position=ladderCenter;ladder.transform.rotation=Quaternion.Euler(-32,0,0);
            ShiftWorld.Box("Vine climb surface",ladder.transform,Vector3.zero,new Vector3(3.5f,.25f,8.6f),green,true);
            for(int i=0;i<13;i++) ShiftWorld.Box("Vine rung",ladder.transform,new Vector3(0,.18f,-4.2f+i*.7f),new Vector3(3.8f,.22f,.22f),gold,false);
            for(int side=-1;side<=1;side+=2) ShiftWorld.Box("Vine rail",ladder.transform,new Vector3(side*1.7f,.23f,0),new Vector3(.24f,.3f,9),green,false);
            plant.Ladder=ladder;plant.SetForm(bridgeInitially);return plant;
        }
        static ShiftShadowGate Gate(string name,Vector3 position,float yaw,float wallWidth)
        {
            var obj=new GameObject(name);obj.transform.SetParent(root,false);obj.transform.position=position;obj.transform.rotation=Quaternion.Euler(0,yaw,0);
            var membrane=ShiftWorld.Box("Designated shadow veil",obj.transform,new Vector3(0,2.1f,0),new Vector3(4,4.2f,.55f),violet,true);
            ShiftWorld.Box("Shadow lintel",obj.transform,new Vector3(0,4.3f,0),new Vector3(5.6f,.5f,1),dark,true);
            float sideWidth=(wallWidth-4)*.5f;
            for(int side=-1;side<=1;side+=2)
            {
                ShiftWorld.Box("Obsidian wall",obj.transform,new Vector3(side*(2+sideWidth*.5f),2.1f,0),new Vector3(sideWidth,4.2f,1),dark,true);
                ShiftWorld.Box("Veil pillar inlay",obj.transform,new Vector3(side*2.15f,2.1f,-.55f),new Vector3(.13f,3.5f,.06f),gold,false);
            }
            var gate=obj.AddComponent<ShiftShadowGate>();gate.Membrane=membrane.transform;return gate;
        }
        static void Relay(ShiftMechanism target,Vector3 position,Color color,string name)
        {
            var obj=new GameObject(name);obj.transform.SetParent(root,false);obj.transform.position=position;
            if(target is ShiftPlantMechanism) ShiftWorld.Bud(obj.transform,Vector3.zero);
            else
            {
                var m=Mat(name,color,.5f);ShiftWorld.Cylinder("Relay socket",obj.transform,new Vector3(0,.15f,0),new Vector3(.6f,.15f,.6f),dark,false);
                ShiftWorld.Sphere("Relay gem",obj.transform,new Vector3(0,.9f,0),Vector3.one*.5f,m,false).AddComponent<ShiftFloatDecoration>();
            }
            obj.AddComponent<ShiftAbilityRelay>().Target=target;
        }
        static ShiftCircuitRelay Sigil(string name,Vector3 position,Transform parent,Color color)
        {
            var obj=new GameObject(name);obj.transform.SetParent(parent,false);obj.transform.position=position;
            var relay=obj.AddComponent<ShiftCircuitRelay>();relay.Label=name;
            var material=Mat(name,color,.7f);
            relay.Glow=ShiftWorld.Sphere("Sealed prism",obj.transform,new Vector3(0,1.25f,0),new Vector3(.7f,1.1f,.7f),material,false);
            relay.Glow.AddComponent<ShiftFloatDecoration>();
            ShiftWorld.Ring("Sigil seal",obj.transform,new Vector3(0,.16f,0),1,.06f,material);
            return relay;
        }
        static ShiftFrostMechanism HazardRotor(Vector3 position,string name,float speed)
        {
            var rotor=new GameObject(name+" rotating arms");rotor.transform.SetParent(root,false);rotor.transform.position=position;
            var bar=ShiftWorld.Box("Sweeping storm arm",rotor.transform,new Vector3(0,.55f,0),new Vector3(.55f,.28f,8.2f),amber,false);
            ShiftWorld.Box("Arm core",rotor.transform,new Vector3(0,.55f,0),new Vector3(1.2f,.8f,1.2f),dark,false);
            var frost=FrostDevice(name,position,rotor.transform,12,speed,0);frost.ContinuousRotation=true;frost.Phase=.4f;frost.IceRenderers=new[]{bar.GetComponent<Renderer>()};
            var hazard=rotor.AddComponent<ShiftRotorHazard>();hazard.Mechanism=frost;
            var art=Resources.Load<GameObject>("ShiftArt/StormPylon");
            if(art){var pylon=Object.Instantiate(art,root);pylon.transform.position=position;ShiftVisual.FixMaterials(pylon);}
            return frost;
        }
        static ShiftEnemy Enemy(Vector3 p,EnemyKind kind,float range)
        {var enemy=ShiftEnemy.Create(p+Vector3.up*.12f,kind);enemy.DetectionRange=range;enemy.LeashRadius=8;return enemy;}
        static void Surroundings()
        {
            for(int i=0;i<6;i++)
            {
                Vector3 p=new Vector3((i%2==0?-1:1)*(27+i%3*3),-5+i%3,10+i*25);
                ShiftWorld.Island("Storm satellite",p,8,10,teal);ShiftWorld.Tree(p+Vector3.forward,.9f,ShiftWorld.Shadow);
                ShiftWorld.Crystal(p+new Vector3(2,0,-2),1.2f);
            }
        }
        static Material Mat(string name,Color color,float emission=0)=>ShiftWorld.MakeMaterial(name,color,emission);
        static GameObject Box(string name,Vector3 p,Vector3 size,Material material,bool solid)=>ShiftWorld.Box(name,root,p,size,material,solid);
        static void Text(string text,Vector3 p,float size,Color color)=>ShiftWorld.WorldText(text,p,size,color);
    }
}
