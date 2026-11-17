using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace ShiftGame
{
    public static class ShiftWorld
    {
        public static readonly Color Shadow=new Color(.49f,.30f,.91f);
        public static readonly Color Light=new Color(1f,.79f,.28f);
        public static readonly Color Ice=new Color(.32f,.86f,1f);
        public static readonly Color Life=new Color(.39f,.91f,.51f);
        public static readonly Color TimeColor=new Color(1f,.53f,.24f);
        public static Vector3 SpawnPoint => new Vector3(0,.18f,0);
        public static Material IceMaterial,IceBrightMaterial;
        static Material grass,stone,rock,path,gold,dark,white,wood,leaf,shadowMat,lightMat,lifeMat,timeMat;
        static Transform root;
        static readonly Vector2[] octagon={new Vector2(-.78f,-1),new Vector2(.78f,-1),new Vector2(1,-.78f),new Vector2(1,.78f),new Vector2(.78f,1),new Vector2(-.78f,1),new Vector2(-1,.78f),new Vector2(-1,-.78f)};

        public static Transform Root => root;
        public static void BeginWorld(string name)
        {
            root=new GameObject(name).transform;
            SetupMaterials(); SetupLight();
        }
        public static void Build(ShiftGameController game)
        {
            if(game.IsChallenge) { ShiftChallengeWorld.Build(game); return; }
            BeginWorld("SHIFT · The Fivefold Isles — Training");
            // Every island is real geometry; the blue space between them is a fall hazard.
            Island("Arrival meadow",new Vector3(0,0,5),22,24,grass);
            Island("Sunwell sanctuary",new Vector3(0,0,30),22,18,grass);
            Island("Frozen observatory",new Vector3(0,0,63),22,22,MakeMaterial("Frost turf",new Color(.34f,.65f,.72f)));
            Island("Verdant landing",new Vector3(0,0,97),22,16,grass);
            Island("Seed stepping isle",new Vector3(0,0,117),10,8,grass);
            Island("Garden of echoes",new Vector3(0,4.5f,131),22,14,grass);
            Island("The Sundial arena",new Vector3(0,4.5f,151),26,26,MakeMaterial("Arena teal",new Color(.20f,.47f,.48f)));
            Island("Summit approach",new Vector3(0,4.5f,170),17,12,grass);
            Island("Fivefold summit",new Vector3(0,4.5f,191),21,18,grass);
            Bridge("Stone causeway",new Vector3(0,.04f,19),4.2f,6,path,true);
            Bridge("Garden causeway",new Vector3(0,4.54f,139),5.4f,5,path,true);
            Bridge("Arena causeway",new Vector3(0,4.54f,164),5.2f,5,path,true);
            Arrival(); Sunwell(); Observatory(); Garden(); Arena(); Summit();
            AmbientIslands();
            game.Objective="Find the violet gate. Tap SHIFT to choose Shade, then press E.";
            game.Stage=0;
        }
        static void SetupMaterials()
        {
            grass=MakeMaterial("Meadow jade",new Color(.24f,.67f,.53f));
            stone=MakeMaterial("Warm limestone",new Color(.62f,.68f,.62f));
            rock=MakeMaterial("Deep floating rock",new Color(.15f,.27f,.32f));
            path=MakeMaterial("Ivory path",new Color(.84f,.85f,.70f));
            gold=MakeMaterial("Brushed gold",Light,.12f);
            dark=MakeMaterial("Midnight indigo",new Color(.13f,.18f,.28f));
            white=MakeMaterial("Cloud cream",new Color(.94f,.96f,.91f));
            wood=MakeMaterial("Cedar",new Color(.34f,.24f,.20f));
            leaf=MakeMaterial("Deep leaves",new Color(.11f,.43f,.37f));
            shadowMat=MakeMaterial("Shadow glass",Shadow,.5f);
            lightMat=MakeMaterial("Light path",Light,.6f);
            lifeMat=MakeMaterial("Bloom vines",Life,.15f);
            timeMat=MakeMaterial("Amber aether",TimeColor,.4f);
            IceMaterial=MakeMaterial("Unfrozen ice",new Color(.18f,.51f,.63f),.15f);
            IceBrightMaterial=MakeMaterial("Frozen crystal",Ice,.8f);
        }
        static void SetupLight()
        {
            foreach(var light in Object.FindObjectsByType<Light>(FindObjectsSortMode.None)) Object.Destroy(light.gameObject);
            var sun=new GameObject("Golden hour sun").AddComponent<Light>();
            sun.type=LightType.Directional; sun.color=new Color(1,.91f,.76f); sun.intensity=2.1f;
            sun.shadows=LightShadows.Soft; sun.shadowStrength=.65f;
            sun.transform.rotation=Quaternion.Euler(48,-35,0);
            RenderSettings.ambientMode=AmbientMode.Trilight;
            RenderSettings.ambientSkyColor=new Color(.45f,.66f,.76f);
            RenderSettings.ambientEquatorColor=new Color(.35f,.49f,.59f);
            RenderSettings.ambientGroundColor=new Color(.21f,.29f,.39f);
            RenderSettings.fog=true; RenderSettings.fogMode=FogMode.Exponential;
            RenderSettings.fogColor=new Color(.18f,.36f,.43f); RenderSettings.fogDensity=.006f;
            RenderSettings.skybox=null;
            QualitySettings.shadowDistance=55;
        }
        static void Arrival()
        {
            Path(0,-3,10,0);
            GroundRing(new Vector3(0,.03f,0),2.3f,gold);
            WorldText("S H I F T",new Vector3(0,2.3f,-4),1.1f,white.color);
            WorldText("THE FIVEFOLD ISLES",new Vector3(0,1.1f,-3.9f),.24f,Light);
            WorldText("01  /  TWILIGHT PASS",new Vector3(0,.14f,7),.32f,white.color);
            Tree(new Vector3(-7,0,1),1.2f,Life); Tree(new Vector3(7.8f,0,6),1.3f,Life);
            Tree(new Vector3(-8.3f,0,10),.8f,Shadow);
            Gate(new Vector3(0,0,13),false);
            Checkpoint("twilight",new Vector3(0,.18f,8),6,0,"SHADE  ·  E crosses the violet shadow gate.");
            Shrine(new Vector3(-5,0,-.5f));
            Coins(new Vector3(2.5f,.7f,1),new Vector3(2.5f,.7f,5),5);
            Coins(new Vector3(0,.7f,15.5f),new Vector3(0,.7f,24),5);
            Flowers(new Vector3(-4,0,5),Shadow); Flowers(new Vector3(4.8f,0,10),Light);
            var turtle=ShiftEnemy.Create(new Vector3(-5,.15f,4),EnemyKind.Turtle); turtle.DetectionRange=5; turtle.LeashRadius=5;
            WorldText("WASD  MOVE    SPACE  JUMP",new Vector3(0,.08f,3.5f),.18f,new Color(.83f,.96f,.90f));
        }
        static void Sunwell()
        {
            Path(0,24,35,0);
            WorldText("02  /  SUNWELL",new Vector3(0,.14f,28),.34f,Light);
            Checkpoint("sunwell",new Vector3(0,.18f,25),23,1,"HALO  ·  Reveal the lost bridge at the golden light well.");
            Tree(new Vector3(-7,0,28),1.3f,Light); Tree(new Vector3(8,0,33),1.1f,Life);
            var light=LightWell(new Vector3(0,0,35.3f),new Vector3(0,.04f,45.5f),14,4.2f);
            GhostPath(39.3f,51.7f,0);
            ShiftEnemy.Create(new Vector3(6,.15f,29),EnemyKind.Plant).DetectionRange=6;
            ShiftEnemy.Create(new Vector3(-5,.15f,34),EnemyKind.Guard).DetectionRange=5;
            Coins(new Vector3(-3,.7f,26),new Vector3(-3,.7f,34),5);
            ShiftBreakable.Create(new Vector3(0,0,30.5f));
            ShiftBreakable.Create(new Vector3(2.1f,0,31));
            Pillar(new Vector3(-3,0,38),2.3f,gold); Pillar(new Vector3(3,0,38),2.3f,gold);
            Flowers(new Vector3(-5,0,36),Light); Flowers(new Vector3(5,0,25),Light);
        }
        static void Observatory()
        {
            Path(0,54,68,0);
            WorldText("03  /  STILLWATER",new Vector3(0,.14f,61),.34f,Ice);
            Checkpoint("stillwater",new Vector3(0,.18f,57),54,2,"IRIS  ·  Freeze the rotating bridge as it aligns with the path.");
            Crystal(new Vector3(-7,0,59),2.0f); Crystal(new Vector3(7,0,66),1.8f);
            Crystal(new Vector3(-8,0,69),1.2f);
            var anchor=new GameObject("Iris · Stasis anchor"); anchor.transform.SetParent(root); anchor.transform.position=new Vector3(0,0,71);
            Cylinder("Stasis dais",anchor.transform,new Vector3(0,.16f,0),new Vector3(1.6f,.16f,1.6f),IceMaterial,true);
            var crystal=Sphere("Stasis focus",anchor.transform,new Vector3(0,1.5f,0),Vector3.one*.66f,IceBrightMaterial,false);
            crystal.transform.rotation=Quaternion.Euler(0,0,45); crystal.AddComponent<ShiftFloatDecoration>();
            Ring("Stasis orbit",anchor.transform,new Vector3(0,1.35f,0),.8f,.06f,white).transform.rotation=Quaternion.Euler(70,0,0);
            var pivot=new GameObject("Rotating span"); pivot.transform.SetParent(root); pivot.transform.position=new Vector3(0,0,81.5f);
            var bridge=BridgeLocal("Rotating ice span",pivot.transform,Vector3.zero,3.6f,16,IceMaterial,true);
            Box("Span center stripe",pivot.transform,new Vector3(0,.02f,0),new Vector3(.18f,.04f,15.6f),white,false);
            for(int i=-6;i<=6;i+=3) { Box("Frozen rib",pivot.transform,new Vector3(0,-.35f,i),new Vector3(4.2f,.35f,.5f),dark,false); }
            var frost=anchor.AddComponent<ShiftFrostMechanism>(); frost.MovingBridge=pivot.transform; frost.IceRenderers=new[]{bridge.GetComponent<Renderer>()};
            WorldText("E  FREEZE ON ALIGNMENT",new Vector3(0,2.45f,71),.22f,Ice);
            GroundRing(new Vector3(0,-.8f,81.5f),7.6f,IceMaterial);
            ShiftEnemy.Create(new Vector3(5,.15f,59),EnemyKind.Spitter).DetectionRange=6;
            Coins(new Vector3(-3,.7f,58),new Vector3(-3,.7f,67),5);
        }
        static void Garden()
        {
            Path(0,90,104,0);
            WorldText("04  /  LIVING GARDEN",new Vector3(0,.14f,96),.33f,Life);
            Checkpoint("living-garden",new Vector3(0,.18f,93),90,3,"FLORA  ·  Grow a bridge, cross it, then use the far bud to grow a ladder.");
            Tree(new Vector3(-7,0,95),1.3f,Life); Tree(new Vector3(7.5f,0,100),1.5f,Life);
            Flowers(new Vector3(-5,0,102),TimeColor); Flowers(new Vector3(5,0,93),Light);
            var plant=new GameObject("Flora · Living mechanism"); plant.transform.SetParent(root); plant.transform.position=new Vector3(-1.8f,0,104.2f);
            Bud(plant.transform,Vector3.zero);
            var mechanism=plant.AddComponent<ShiftPlantMechanism>();
            var bridge=new GameObject("Plant · Bridge form"); bridge.transform.SetParent(root); bridge.transform.position=new Vector3(0,.04f,109.5f);
            BridgeLocal("Living leaf bridge",bridge.transform,Vector3.zero,4.5f,10,lifeMat,true);
            for(int i=0;i<7;i++)
            {
                float z=-3.9f+i*1.3f;
                var l=Sphere("Bridge leaf",bridge.transform,new Vector3(i%2==0?-.8f:.8f,.08f,z),new Vector3(2.9f,.3f,1.5f),i%2==0?lifeMat:leaf,false);
                l.transform.localRotation=Quaternion.Euler(0,i%2==0?-24:24,0);
            }
            var ladder=new GameObject("Plant · Ladder form"); ladder.transform.SetParent(root); ladder.transform.position=new Vector3(0,2.23f,120.2f);
            ladder.transform.rotation=Quaternion.Euler(-32,0,0);
            // A slim slope collider under the rungs makes the living ladder climbable with WASD.
            var ramp=Box("Climb surface",ladder.transform,Vector3.zero,new Vector3(3.5f,.25f,8.6f),leaf,true);
            for(int i=0;i<13;i++) Box("Ladder rung",ladder.transform,new Vector3(0,.19f,-4.2f+i*.7f),new Vector3(3.8f,.24f,.22f),lifeMat,false);
            Box("Left living rail",ladder.transform,new Vector3(-1.7f,.22f,0),new Vector3(.27f,.32f,9),lifeMat,false);
            Box("Right living rail",ladder.transform,new Vector3(1.7f,.22f,0),new Vector3(.27f,.32f,9),lifeMat,false);
            mechanism.Bridge=bridge; mechanism.Ladder=ladder; mechanism.SetForm(false);
            var farBud=new GameObject("Flora · Far bud"); farBud.transform.SetParent(root); farBud.transform.position=new Vector3(-2,0,116.8f);
            Bud(farBud.transform,Vector3.zero); farBud.AddComponent<ShiftAbilityRelay>().Target=mechanism;
            WorldText("E  BRIDGE / LADDER",new Vector3(-1.8f,2.4f,104.2f),.21f,Life);
            WorldText("E  GROW A LADDER",new Vector3(0,1.8f,116),.2f,Life);
            ShiftEnemy.Create(new Vector3(5,.15f,98),EnemyKind.Plant).DetectionRange=5;
            Coins(new Vector3(0,.7f,108),new Vector3(0,.7f,114),4);
            Path(0,125,136,4.5f);
            Tree(new Vector3(-7,4.5f,129),1.1f,TimeColor); Tree(new Vector3(7,4.5f,133),1.3f,Life);
            WorldText("05  /  ECHO GARDEN",new Vector3(0,4.64f,129),.32f,TimeColor);
            Checkpoint("echo-garden",new Vector3(0,4.68f,126),124,4,"TEMPO  ·  E rewinds to the checkpoint before the latest save. Coins and enemies rewind too.");
            Shrine(new Vector3(-4,4.5f,132));
            var clock=new GameObject("Echo sundial"); clock.transform.SetParent(root); clock.transform.position=new Vector3(5,4.5f,126);
            Cylinder("Sundial base",clock.transform,new Vector3(0,.3f,0),new Vector3(1.2f,.3f,1.2f),stone,true);
            var ring=Ring("Time orbit",clock.transform,new Vector3(0,1.9f,0),1.1f,.12f,timeMat); ring.transform.localRotation=Quaternion.Euler(70,0,0);
            ring.AddComponent<ShiftFloatDecoration>().Spin=20;
            WorldText("TIME REMEMBERS",new Vector3(5,7.6f,126),.2f,TimeColor);
            Coins(new Vector3(3,5.2f,128),new Vector3(3,5.2f,135),5);
        }
        static void Arena()
        {
            WorldText("06  /  THE SUNDIAL",new Vector3(0,4.65f,143),.36f,TimeColor);
            Checkpoint("sundial-battle",new Vector3(0,4.68f,140),138,5,"Defeat the sundial guardians. Hold left click to charge; hold right click to aim.");
            GroundRing(new Vector3(0,4.54f,151),8,timeMat);
            GroundRing(new Vector3(0,4.55f,151),7.5f,gold);
            for(int i=0;i<12;i++)
            {
                float a=i*Mathf.PI/6;
                var tick=Box("Sundial hour",root,new Vector3(Mathf.Sin(a)*7,4.58f,151+Mathf.Cos(a)*7),new Vector3(.15f,.08f,.65f),gold,false);
                tick.transform.rotation=Quaternion.Euler(0,i*30,0);
            }
            var sealObj=new GameObject("Arena victory seal"); sealObj.transform.SetParent(root); sealObj.transform.position=new Vector3(0,4.5f,162);
            var seal=sealObj.AddComponent<ShiftArenaSeal>();
            seal.Barrier=Box("Guardian energy barrier",sealObj.transform,new Vector3(0,2.2f,0),new Vector3(29,4.4f,.5f),timeMat,true);
            seal.LockedSymbol=WorldText("DEFEAT ALL GUARDIANS",new Vector3(0,7.4f,162),.24f,Light);
            AddGuardian(seal,new Vector3(-4,4.65f,148),EnemyKind.Guard);
            AddGuardian(seal,new Vector3(4,4.65f,151),EnemyKind.Guard);
            AddGuardian(seal,new Vector3(-6,4.65f,155),EnemyKind.Spitter);
            AddGuardian(seal,new Vector3(6,4.65f,156),EnemyKind.Spitter);
            AddGuardian(seal,new Vector3(0,4.65f,154),EnemyKind.Turtle);
            Pillar(new Vector3(-10,4.5f,143),3,timeMat); Pillar(new Vector3(10,4.5f,143),3,timeMat);
            Pillar(new Vector3(-10,4.5f,159),3,timeMat); Pillar(new Vector3(10,4.5f,159),3,timeMat);
            // Low cover offers a reason to use both ranged and melee weapons.
            Box("Arena cover",root,new Vector3(-6,5.15f,147),new Vector3(2.3f,1.3f,1.5f),stone,true);
            Box("Arena cover",root,new Vector3(6,5.15f,153),new Vector3(2.3f,1.3f,1.5f),stone,true);
        }
        static void AddGuardian(ShiftArenaSeal seal,Vector3 p,EnemyKind kind)
        {
            var enemy=ShiftEnemy.Create(p,kind); enemy.Mandatory=true; enemy.DetectionRange=13; enemy.LeashRadius=10;
            seal.Guardians.Add(enemy);
        }
        static void Summit()
        {
            Gate(new Vector3(0,4.5f,167),true);
            LightWell(new Vector3(0,4.5f,172),new Vector3(0,4.54f,178.5f),8,4.2f);
            GhostPath(175,182.5f,4.5f);
            Checkpoint("summit",new Vector3(0,4.68f,170),169.5f,6,"HALO  ·  Reveal the last bridge and reach the Fivefold beacon.");
            Path(0,183,191,4.5f);
            Tree(new Vector3(-7,4.5f,187),1.25f,Shadow); Tree(new Vector3(7,4.5f,194),1.15f,Light);
            var beacon=new GameObject("The Fivefold beacon"); beacon.transform.SetParent(root); beacon.transform.position=new Vector3(0,4.5f,192);
            Cylinder("Finish dais",beacon.transform,new Vector3(0,.1f,0),new Vector3(3.2f,.1f,3.2f),path,true);
            Ring("Finish ring",beacon.transform,new Vector3(0,.25f,0),2.9f,.12f,gold);
            var halo=new GameObject("Five element halo"); halo.transform.SetParent(beacon.transform,false);
            var colors=new[]{Shadow,Light,Ice,Life,TimeColor};
            for(int i=0;i<5;i++)
            {
                float a=i*Mathf.PI*2/5;
                var material=MakeMaterial("Beacon element "+i,colors[i],1);
                var gem=Sphere("Element crystal",halo.transform,new Vector3(Mathf.Sin(a)*2.1f,3+Mathf.Cos(a)*.4f,Mathf.Cos(a)*2.1f),new Vector3(.55f,1,.55f),material,false);
                gem.transform.localRotation=Quaternion.Euler(0,0,30);
            }
            Ring("Beacon crown",beacon.transform,new Vector3(0,3,0),2.5f,.08f,gold);
            beacon.AddComponent<ShiftFinishBeacon>().Halo=halo.transform;
            WorldText("FIVE POWERS. ONE PATH.",new Vector3(0,5.1f,188),.32f,Light);
            Coins(new Vector3(0,5.2f,184),new Vector3(0,5.2f,188),4);
        }
        static ShiftShadowGate Gate(Vector3 position,bool compact)
        {
            var gate=new GameObject(compact?"Shade · Summit veil":"Shade · Twilight veil"); gate.transform.SetParent(root); gate.transform.position=position;
            var membrane=Box("Shadow membrane",gate.transform,new Vector3(0,2.05f,0),new Vector3(4.1f,4.1f,.55f),shadowMat,true);
            Box("Shadow lintel",gate.transform,new Vector3(0,4.3f,0),new Vector3(6,.65f,1.2f),dark,true);
            for(int side=-1;side<=1;side+=2)
            {
                Box("Gate pillar",gate.transform,new Vector3(side*2.65f,2,0),new Vector3(1.1f,4,1.2f),dark,true);
                Box("Gate gold seam",gate.transform,new Vector3(side*2.65f,2,-.65f),new Vector3(.13f,3.5f,.08f),gold,false);
                Box("Unpassable cliff wall",gate.transform,new Vector3(side*8.7f,2,0),new Vector3(11,4,1.2f),dark,true);
                Sphere("Gate cap",gate.transform,new Vector3(side*2.65f,4.8f,0),Vector3.one*.7f,shadowMat,false).AddComponent<ShiftFloatDecoration>();
            }
            WorldText("S",position+new Vector3(0,2.4f,-.34f),.8f,white.color);
            var mechanism=gate.AddComponent<ShiftShadowGate>(); mechanism.Membrane=membrane.transform;
            return mechanism;
        }
        static ShiftLightBridge LightWell(Vector3 position,Vector3 bridgeCenter,float length,float width)
        {
            var well=new GameObject("Halo · Light well"); well.transform.SetParent(root); well.transform.position=position;
            Cylinder("Light well base",well.transform,new Vector3(0,.15f,0),new Vector3(1.15f,.15f,1.15f),dark,true);
            Cylinder("Light well core",well.transform,new Vector3(0,.65f,0),new Vector3(.35f,.5f,.35f),gold,false);
            var crystal=Sphere("Halo focus",well.transform,new Vector3(0,1.55f,0),Vector3.one*.65f,lightMat,false); crystal.AddComponent<ShiftFloatDecoration>();
            Ring("Halo sigil",well.transform,new Vector3(0,1.45f,0),.8f,.07f,gold).transform.localRotation=Quaternion.Euler(68,0,0);
            var bridge=Bridge("Revealed light bridge",bridgeCenter,width,length,lightMat,true);
            var symbols=new GameObject("Revealed sun symbols"); symbols.transform.SetParent(root);
            for(int i=0;i<5;i++) Ring("Light rune",symbols.transform,new Vector3(0,bridgeCenter.y+.18f,bridgeCenter.z-length*.42f+i*length*.21f),.35f,.04f,white);
            var mechanism=well.AddComponent<ShiftLightBridge>(); mechanism.Bridge=bridge; mechanism.Symbols=symbols; mechanism.SetRevealed(false);
            WorldText("H  ·  E  REVEAL",position+new Vector3(0,2.65f,0),.23f,Light);
            return mechanism;
        }
        public static void Checkpoint(string id,Vector3 position,float triggerZ,int stage,string objective)
        {
            var marker=new GameObject("Checkpoint · "+id); marker.transform.SetParent(root); marker.transform.position=position;
            var zone=marker.AddComponent<ShiftCheckpointZone>(); zone.Id=id; zone.SafePosition=position; zone.TriggerZ=triggerZ; zone.Stage=stage; zone.Objective=objective;
            GroundRing(new Vector3(position.x,position.y-.11f,position.z),1.3f,gold);
            for(int i=-1;i<=1;i+=2) Sphere("Checkpoint firefly",marker.transform,new Vector3(i*1.8f,.6f,0),Vector3.one*.15f,lightMat,false).AddComponent<ShiftFloatDecoration>();
        }
        public static void Shrine(Vector3 position)
        {
            var shrine=new GameObject("Upgrade shrine"); shrine.transform.SetParent(root); shrine.transform.position=position;
            Cylinder("Shrine pedestal",shrine.transform,new Vector3(0,.4f,0),new Vector3(.85f,.4f,.85f),dark,true);
            var orb=Sphere("Upgrade star",shrine.transform,new Vector3(0,1.6f,0),Vector3.one*.7f,gold,false); orb.AddComponent<ShiftFloatDecoration>();
            Ring("Upgrade halo",shrine.transform,new Vector3(0,1.3f,0),.8f,.06f,gold);
            shrine.AddComponent<ShiftUpgradeShrine>();
            WorldText("F  UPGRADE",position+new Vector3(0,2.6f,0),.23f,Light);
        }
        public static void Bud(Transform parent,Vector3 local)
        {
            Cylinder("Bud stalk",parent,local+Vector3.up*.4f,new Vector3(.2f,.4f,.2f),leaf,false);
            Sphere("Living bud",parent,local+Vector3.up*1.1f,new Vector3(.8f,1,.8f),lifeMat,false).AddComponent<ShiftFloatDecoration>().Spin=5;
            for(int i=0;i<4;i++)
            {
                float a=i*Mathf.PI*.5f;
                var petal=Sphere("Bud petal",parent,local+new Vector3(Mathf.Sin(a)*.45f,.7f,Mathf.Cos(a)*.45f),new Vector3(.6f,.22f,.9f),leaf,false);
                petal.transform.localRotation=Quaternion.Euler(0,i*90,20);
            }
        }
        public static void Path(float x,float start,float end,float y)
        {
            for(float z=start;z<=end;z+=1.8f)
            {
                var tile=Box("Waystone",root,new Vector3(x+Mathf.Sin(z*3)*.12f,y+.05f,z),new Vector3(2.7f,.12f,1.45f),path,true);
                tile.transform.rotation=Quaternion.Euler(0,Mathf.Sin(z)*3,0);
            }
        }
        public static void Coins(Vector3 from,Vector3 to,int count) { for(int i=0;i<count;i++) ShiftCoin.Create(Vector3.Lerp(from,to,i/(float)Mathf.Max(1,count-1)),2); }
        public static void GhostPath(float start,float end,float y)
        {
            for(float z=start;z<=end;z+=1.5f) for(int side=-1;side<=1;side+=2)
                Sphere("Hidden path spark",root,new Vector3(side*2.1f,y+.3f,z),Vector3.one*.1f,gold,false).AddComponent<ShiftFloatDecoration>().Spin=0;
        }
        public static Material MakeMaterial(string name,Color color,float emission=0)
        {
            Shader shader=Shader.Find("Universal Render Pipeline/Lit"); if(!shader) shader=Shader.Find("Standard");
            var m=new Material(shader){name=name,color=color};
            m.SetFloat("_Smoothness",.32f); m.SetFloat("_Metallic",0);
            if(emission>0) { m.EnableKeyword("_EMISSION"); m.SetColor("_EmissionColor",color*emission); }
            return m;
        }
        public static GameObject Box(string name,Transform parent,Vector3 position,Vector3 scale,Material material,bool solid=true) => Primitive(name,PrimitiveType.Cube,parent,position,scale,material,solid);
        public static GameObject Sphere(string name,Transform parent,Vector3 position,Vector3 scale,Material material,bool solid=false) => Primitive(name,PrimitiveType.Sphere,parent,position,scale,material,solid);
        public static GameObject Cylinder(string name,Transform parent,Vector3 position,Vector3 scale,Material material,bool solid=false) => Primitive(name,PrimitiveType.Cylinder,parent,position,scale,material,solid);
        static GameObject Primitive(string name,PrimitiveType type,Transform parent,Vector3 position,Vector3 scale,Material material,bool solid)
        {
            var obj=GameObject.CreatePrimitive(type); obj.name=name; obj.transform.SetParent(parent,false); obj.transform.localPosition=position; obj.transform.localScale=scale;
            obj.GetComponent<Renderer>().sharedMaterial=material;
            if(!solid) { var c=obj.GetComponent<Collider>(); if(Application.isPlaying) Object.Destroy(c); else Object.DestroyImmediate(c); }
            return obj;
        }
        public static GameObject Bridge(string name,Vector3 position,float width,float length,Material material,bool solid) => BridgeLocal(name,root,position,width,length,material,solid);
        public static GameObject BridgeLocal(string name,Transform parent,Vector3 position,float width,float length,Material material,bool solid)
        {
            return Box(name,parent,position,new Vector3(width,.28f,length),material,solid);
        }
        public static void Island(string name,Vector3 p,float width,float length,Material turf)
        {
            var o=new GameObject(name); o.transform.SetParent(root); o.transform.position=p;
            var vertices=new List<Vector3>(); var top=new List<int>(); var sides=new List<int>();
            for(int i=0;i<8;i++)
            {
                Vector3 a=new Vector3(octagon[i].x*width*.5f,0,octagon[i].y*length*.5f);
                Vector3 b=new Vector3(octagon[(i+1)%8].x*width*.5f,0,octagon[(i+1)%8].y*length*.5f);
                AddTriangle(vertices,top,Vector3.zero,b,a);
                Vector3 c=new Vector3(a.x*.91f,-1.1f,a.z*.92f),d=new Vector3(b.x*.91f,-1.1f,b.z*.92f);
                AddTriangle(vertices,sides,a,b,c); AddTriangle(vertices,sides,b,d,c);
                Vector3 bottom=new Vector3(Mathf.Sin(i*2)*.6f,-4.1f,Mathf.Cos(i)*.6f);
                AddTriangle(vertices,sides,c,d,bottom);
            }
            var mesh=new Mesh{name=name+" faceted mesh"}; mesh.SetVertices(vertices); mesh.subMeshCount=2; mesh.SetTriangles(top,0); mesh.SetTriangles(sides,1); mesh.RecalculateNormals(); mesh.RecalculateBounds();
            o.AddComponent<MeshFilter>().sharedMesh=mesh; o.AddComponent<MeshRenderer>().sharedMaterials=new[]{turf,rock}; o.AddComponent<MeshCollider>().sharedMesh=mesh;
            // Suspended gold bands tie the individual islands into one visual language.
            for(int side=-1;side<=1;side+=2) Box("Island gold inlay",o.transform,new Vector3(side*width*.45f,-.65f,0),new Vector3(.12f,.12f,length*.65f),gold,false);
        }
        static void AddTriangle(List<Vector3> verts,List<int> triangles,Vector3 a,Vector3 b,Vector3 c) { int n=verts.Count; verts.Add(a);verts.Add(b);verts.Add(c);triangles.Add(n);triangles.Add(n+1);triangles.Add(n+2); }
        public static GameObject Ring(string name,Transform parent,Vector3 position,float radius,float thickness,Material material)
        {
            var obj=new GameObject(name); obj.transform.SetParent(parent,false); obj.transform.localPosition=position;
            const int around=40,cross=6; var v=new Vector3[around*cross]; var t=new int[around*cross*6];
            for(int i=0;i<around;i++) for(int j=0;j<cross;j++)
            {
                float a=i*2*Mathf.PI/around,b=j*2*Mathf.PI/cross;
                v[i*cross+j]=new Vector3(Mathf.Cos(a)*(radius+Mathf.Cos(b)*thickness),Mathf.Sin(b)*thickness,Mathf.Sin(a)*(radius+Mathf.Cos(b)*thickness));
                int k=(i*cross+j)*6, i0=i*cross+j,i1=((i+1)%around)*cross+j,i2=((i+1)%around)*cross+(j+1)%cross,i3=i*cross+(j+1)%cross;
                t[k]=i0;t[k+1]=i2;t[k+2]=i1;t[k+3]=i0;t[k+4]=i3;t[k+5]=i2;
            }
            var mesh=new Mesh{name=name+" mesh",vertices=v,triangles=t};mesh.RecalculateNormals();
            obj.AddComponent<MeshFilter>().sharedMesh=mesh;obj.AddComponent<MeshRenderer>().sharedMaterial=material; return obj;
        }
        public static void GroundRing(Vector3 position,float radius,Material material) { Ring("Ground sigil",root,position,radius,.055f,material); }
        public static GameObject WorldText(string text,Vector3 position,float size,Color color)
        {
            var obj=new GameObject(text); obj.transform.SetParent(root); obj.transform.position=position; obj.transform.rotation=ShiftCamera.ViewRotation;
            var tm=obj.AddComponent<TextMesh>();tm.text=text;tm.fontSize=52;tm.characterSize=size*.27f;tm.anchor=TextAnchor.MiddleCenter;tm.alignment=TextAlignment.Center;tm.color=color;
            var font=Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf"); tm.font=font;
            var renderer=obj.GetComponent<MeshRenderer>(); renderer.sharedMaterial=font.material; renderer.shadowCastingMode=ShadowCastingMode.Off; renderer.receiveShadows=false;
            return obj;
        }
        public static void Tree(Vector3 position,float scale,Color color)
        {
            var tree=new GameObject("Cloudleaf tree");tree.transform.SetParent(root);tree.transform.position=position;tree.transform.localScale=Vector3.one*scale;
            var prefab=Resources.Load<GameObject>("ShiftArt/ShiftTree");
            if(prefab) { var model=Object.Instantiate(prefab,tree.transform); ShiftVisual.FixMaterials(model); return; }
            Cylinder("Tree trunk",tree.transform,new Vector3(0,1,0),new Vector3(.32f,1,.32f),wood,true);
            var foliage=MakeMaterial("Tree canopy",color*.78f);
            Sphere("Cloud crown",tree.transform,new Vector3(0,2.6f,0),new Vector3(2.7f,2.1f,2.5f),foliage,false);
            Sphere("Cloud crown",tree.transform,new Vector3(-.8f,2.1f,.2f),new Vector3(1.9f,1.7f,1.8f),leaf,false);
            Sphere("Cloud crown",tree.transform,new Vector3(.7f,2.2f,-.25f),new Vector3(1.8f,1.6f,1.9f),foliage,false);
            Sphere("Canopy highlight",tree.transform,new Vector3(.3f,3.2f,0),new Vector3(1.8f,1.1f,1.6f),MakeMaterial("Young leaf",Color.Lerp(color,white.color,.2f)),false);
        }
        public static void Flowers(Vector3 position,Color color)
        {
            var mat=MakeMaterial("Flower petals",color);
            for(int n=0;n<6;n++)
            {
                Vector3 p=position+new Vector3(Mathf.Sin(n*2.1f)*1.2f,0,Mathf.Cos(n*3.2f)*.9f);
                Cylinder("Flower stem",root,p+Vector3.up*.22f,new Vector3(.035f,.22f,.035f),leaf,false);
                Sphere("Flower bloom",root,p+Vector3.up*.45f,new Vector3(.33f,.15f,.33f),mat,false);
                Sphere("Flower heart",root,p+Vector3.up*.53f,Vector3.one*.11f,gold,false);
            }
        }
        public static void Crystal(Vector3 position,float scale)
        {
            var cluster=new GameObject("Glacier crystals");cluster.transform.SetParent(root);cluster.transform.position=position;
            var prefab=Resources.Load<GameObject>("ShiftArt/ShiftCrystal");
            if(prefab) { var model=Object.Instantiate(prefab,cluster.transform); model.transform.localScale=Vector3.one*scale; ShiftVisual.FixMaterials(model); return; }
            for(int i=0;i<3;i++)
            {
                var gem=Box("Ice prism",cluster.transform,new Vector3((i-1)*.5f,.7f+(i==1?.5f:0),0),new Vector3(.55f,i==1?2.1f:1.3f,.55f)*scale,IceMaterial,false);
                gem.transform.localRotation=Quaternion.Euler(5,i*35,(i-1)*-15);
            }
        }
        public static void Pillar(Vector3 position,float height,Material accent)
        {
            Cylinder("Sanctuary column",root,position+Vector3.up*height*.5f,new Vector3(.55f,height*.5f,.55f),stone,true);
            Cylinder("Column foot",root,position+Vector3.up*.2f,new Vector3(.8f,.2f,.8f),dark,false);
            Sphere("Column lantern",root,position+Vector3.up*(height+.35f),Vector3.one*.6f,accent,false).AddComponent<ShiftFloatDecoration>();
        }
        static void AmbientIslands()
        {
            for(int i=0;i<8;i++)
            {
                int side=i%2==0?-1:1;
                Vector3 p=new Vector3(side*(26+(i%3)*4),-8-(i%3)*3,8+i*25);
                Island("Distant floating garden",p,8+i%3,10,grass);
                Tree(p+new Vector3(0,0,1),.9f,Life);
                Sphere("Cloud bank",root,p+new Vector3(0,-4,2),new Vector3(12,1.4f,6),MakeMaterial("Mist "+i,new Color(.40f,.59f,.62f)),false);
            }
        }
    }
}
