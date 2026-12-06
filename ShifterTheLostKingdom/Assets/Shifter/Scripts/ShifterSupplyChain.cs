using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;

namespace ShifterGame
{
    public sealed partial class ShifterLevel
    {
        int legacyChapter=-1;
        public int LegacyChapter
        {
            get
            {
                if(legacyChapter>=0)return legacyChapter;
                switch(gameObject.scene.name)
                {
                    case "EmberfallMine":return legacyChapter=4;
                    case "ThornGlasshouse":return legacyChapter=5;
                    case "DrownedArchive":return legacyChapter=6;
                    case "DawnThrone":return legacyChapter=7;
                    default:return legacyChapter=0;
                }
            }
        }
        bool IsLegacy => LegacyChapter!=0;
        int District => LegacyChapter-4;
        partial void BuildLaterArchitecture();
        static readonly string[,] DistrictPlaces={
            {"Ashrail Yard","Condenser House","Furnace Lift","Furnace Square"},
            {"Pollination House","Three-Bed Rain Gallery","Seedling Walk","Amber Court"},
            {"Water Office","Sealed Vault","Witness Library","Deep Tide Court"},
            {"Three-City Junction","Lantern Way","Council Seats","The Empty Court"}};
        static readonly string[,] DistrictTasks={
            {"Divert the coal cart onto the miners' branch line","Send cold water through the pressure pipes","Lock the furnace lift level with the landing","Stop the overseer's heat siphon","Return the furnace heat to the neighborhood"},
            {"Cross-pollinate the two parent plants","Water the sunlit beds on both sides","Carry the seedling past both lamps to the sheltered bed","Drive back the Amber Host","Release the first batch of community seeds"},
            {"Measure four units of ballast in the five-unit tank","Recover the wax seal behind the flooded grate","Bind the witness records in date order","Defeat the Deep Tide Keeper","Unseal the residents' water records"},
            {"Divert the three royal lines to the districts","Escort the lantern skiff along the royal way","Use the shadow and sun seals to repeal the monopoly","Overturn the throne's final order","Turn the command engine over to the district council"}};
        static readonly string[,] StoryNotes={
            {"Shift log: The village furnace has been cold for three days. The royal one never stopped. The double fork marks the miners' return track.","Duty log: To cool the furnace, release the west steam valve, then frost the east condenser gear.","The old winchman cut two white lines. When the needle passes between them, the cage is level with the landing."},
            {"One swarm used to serve both plants. Open the honey bloom, carry its pollen to the other plant, then warm the seed case.","The end beds bear suns, the middle one a moon. Each rain valve also shifts the neighboring bed.","The seed crate shows the route: amber lamp, then jade lamp, then damp soil."},
            {"The tanks hold three and five units. The transfer valve runs until one is full or the other empty. The north gate is marked four.","Only the clerk's shadow could pass the grate. The compartment behind it kept the wax seal dry.","One family registered in the drought before the royal ban arrived. The war leaflet came from a different city."},
            {"The bypasses still bear the miners' hammer, the gardeners' leaf and the waterkeepers' ice. Someone erased all three from the royal ledger.","The dawn skiff follows its escort's shadow. Its four lamps once stood in four different neighborhoods.","The west seat holds a shadow seal. The east reflects dawn. Both need witnesses before the council can publish a decree."}};
        static readonly string[,] DistrictEvents={
            {"The first coal cart rolls toward the workers' sheds. Beneath the red paint you can still make out a district name.","Clean water runs through the furnace pipes. The ledger's entry for ore counted the body heat of every worker.","The lift stops at the furnace. The overseer lifts his iron mask. Inside it is a single order to draw heat.","Residents light their own stoves. Spare heat in the flue runs toward Thorn Glasshouse."},
            {"Both parent plants set seed again. The wax on the calyx bears the teeth of the Black Crown.","Water reaches both vegetable beds for the first time. The ledger records it as a royal loss.","The seedling opens in damp earth. Beneath the soil lies a sodden list of families whose seeds were taken.","Wind carries the community seeds over the glass roof. The old stamp on the seed tickets belongs to the Drowned Archive."},
            {"Four units of ballast lift the cabinet to the sill. Scraped-off addresses line its base.","The Black Crown bows before the wax seal. It has counted the residents' signatures as consent to give up their water.","The years on the two pages match. The rebound ledger makes it plain: the four districts never surrendered their water rights.","Residents find their names. The four districts take the originals up the royal way together."},
            {"The districts' wheels disengage from the royal shaft. For the first time the throne loses the echo that kept it moving.","The lantern skiff docks. Miners, gardeners and archivists light the lamps before their council seats.","Both seals on the monopoly lapse. The throne's machinery still has one last order to defend itself.","The crown becomes four water keys, held in public trust. At dawn each district decides when to open its first gate."}};
        static readonly string[] FinalFoes={"Redmarrow, Furnace Overseer","Amber Host","Deep Tide Keeper","Faceless Regent"};
        static readonly string[] ReturnActs={"F  Return the furnace valve handle","F  Open the community seedpod","F  Unseal the residents' ledger","F  Break the seal and return the water keys"};
        const int CrownOut=64, CivicChoice=128;
        readonly int[] localRule=new int[3];
        readonly GameObject[] supplyGates=new GameObject[3];
        readonly List<ShifterEnemy> districtFoes=new List<ShifterEnemy>();
        ShifterEnemy legacyBoss;
        Collider archiveLatch;
        GameObject archiveGate;
        Transform railCar, lanternBarge, furnaceNeedle, delivery;
        readonly Transform[] ruleMarkers=new Transform[3];
        readonly Transform[] cisternSurface=new Transform[2];
        Vector3 LegacySpawn=>P(0,.12f,-10);
        static int Mechanism(int stage)=>1<<(stage*2);
        static int Siege(int stage)=>2<<(stage*2);
        bool DistrictOpen(int stage)=>Set(Mechanism(stage)) && Set(Siege(stage));
        int StreetStage=>!DistrictOpen(0)?0:!DistrictOpen(1)?1:!DistrictOpen(2)?2:3;
        string LegacyArea=>DistrictPlaces[District,StreetStage];
        string LegacyBossName=>FinalFoes[District];
        string LegacyObjective=>Set(CrownOut)?DistrictTasks[District,4]:
            StreetStage<3 && Set(Mechanism(StreetStage))?"Break the siege at "+DistrictPlaces[District,StreetStage]:DistrictTasks[District,StreetStage];
        Vector3 LegacyCheckpoint=>P(0,.13f,Set(CrownOut)?69:StreetStage==3?52.2f:StreetStage==2?35.2f:StreetStage==1?14.4f:-10);
        int LegacyMechanismSave=>(1<<27)|localRule[0]|(localRule[1]<<8)|(localRule[2]<<16);
        int fightingStreet=-1,bossPhase,groundPattern;
        float journeyEnd,cartTime=-1,needleAngle,boilerBurnAt,nextDecree,announceUntil,spentAt;
        static readonly Vector3 ReturnAltar=P(0,0,73);
        static readonly float[] Crossing={12.5f,34f,51f};
        static readonly float[] DistrictBooks={-6.7f,16.3f,37.2f};
        static Vector3 BookAt(int i)=>P(-6.5f,0,DistrictBooks[i]);

        void BuildLegacy()
        {
            CoastalPalette();BuildLaterArchitecture();
            actions=Node("Public works · controls and witnesses",transform);
            for(int i=0;i<3;i++)supplyGates[i]=Grate("District gate "+(i+1),P(0,0,Crossing[i]),21,false);
            AddCollider(actions,"Western map limit",P(-10.16f,2,31),P(.5f,5,94));
            AddCollider(actions,"Eastern map limit",P(10.16f,2,31),P(.5f,5,94));
            AddCollider(actions,"South map limit",P(0,2,-13.5f),P(20.4f,5,.35f));
            AddCollider(actions,"North map limit",P(0,2,76),P(20.4f,5,.35f));
            SetDistrictStations();
            MakeDistrictProps();
            MakeDistrictWarnings();
        }
        void RestoreLegacy(int saved)
        {
            flags=saved&255;System.Array.Clear(localRule,0,localRule.Length);
            foreach(var enemy in districtFoes)if(enemy){enemy.gameObject.SetActive(false);Destroy(enemy.gameObject);}
            districtFoes.Clear();legacyBoss=null;fightingStreet=-1;bossPhase=0;groundPattern=0;
            journeyEnd=Set(CivicChoice)?Time.time+1.4f:float.PositiveInfinity;
            ResetDistrictActors();RefreshDistrict();
        }
        void RestoreLegacyMechanisms(int bits)
        {
            if((bits&(1<<27))!=0)
                for(int i=0;i<3;i++)localRule[i]=(bits>>(8*i))&255;
            ResetDistrictActors();RefreshDistrict();
        }
        void ResetDistrictActors()
        {
            cartTime=-1;needleAngle=0;boilerBurnAt=0;nextDecree=Time.time+3;announceUntil=spentAt=-1;
            if(railCar)railCar.localPosition=Set(1)?RailPoint(3,true):RailPoint(0,true);
            if(lanternBarge)lanternBarge.localPosition=BargePoint(Set(4)?3:Mathf.Clamp(localRule[1]-1,0,3));
            foreach(var line in civilWarnings)if(line)line.enabled=false;
        }
        void RememberRule(int stage,int value)
        {
            localRule[stage]=value;RefreshDistrict();Session.Checkpoint();
        }
        void CompleteRule(int stage)
        {
            if(Set(Mechanism(stage)))return;
            flags|=Mechanism(stage);RefreshDistrict();Session.Cue("lock",Session.Player.transform.position);
            Session.Narrate(DistrictEvents[District,stage]);Session.Checkpoint();
        }
        void RefreshDistrict()
        {
            for(int i=0;i<3;i++)supplyGates[i].SetActive(!DistrictOpen(i));
            if(archiveGate)archiveGate.SetActive(!Set(Mechanism(1)) && localRule[1]==0);
            ShowDistrictControls();
        }
        void UpdateLegacy(ShifterPlayer player)
        {
            var feet=player.transform.position;
            if(feet.y< -1.6f || Mathf.Abs(feet.x)>11 || feet.z< -15.2f || feet.z>78)
            {player.Warp(LegacyCheckpoint);return;}
            int stage=StreetStage;
            if(fightingStreet<0 && !Set(CrownOut) && (stage==0?feet.z> -8.3f:feet.z>Crossing[stage-1]+.36f) && (stage==3 || !Set(Siege(stage))))
                DeployDistrict(stage);
            TickDistrictCombat(player);
            TickDistrictMachines(player);
            Prompt=DistrictPrompt(feet,player.Form);
            if(Keyboard.current!=null && Keyboard.current.fKey.wasPressedThisFrame)InteractLegacy(player);
            if(Set(CivicChoice) && Time.time>=journeyEnd)Session.Finish();
        }
        string DistrictPrompt(Vector3 p,int form)
        {
            if(Set(CrownOut) && Beside(p,ReturnAltar,2.6f))return ReturnActs[District];
            int s=StreetStage;
            if(s==3)return "";
            if(Beside(p,BookAt(s)))return "F  Read the residents' notes";
            int at=FindStation(s,p,2.12f);
            if(at<0 || Set(Mechanism(s)))return "";
            string action = stations[s,at].label;
            if(District==1 && s==0)
                return PollinationPrompt(at, localRule[s], form, action);
            return action;
        }
        static string PollinationPrompt(int plant, int progress, int form, string action)
        {
            bool opened = (progress & 1) != 0;
            bool gathered = (progress & 2) != 0;
            bool pollinated = (progress & 4) != 0;
            if (plant == 0)
            {
                if (!opened)
                    return form == 3 ? "E  Open the honey bloom with Vineweave" : "The closed petals bear Flora's vine crest.";
                if (!gathered) return action;
                return pollinated ? "The honey bloom has given its pollen." : "Pollen clings to you. The shaded plant is waiting.";
            }
            if (!gathered) return "The shaded plant is waiting for pollen.";
            if (!pollinated) return action;
            return form == 1 ? "E  Warm the seed case with Guiding Light" : "The seed case is cold. Halo's sun crest marks its shell.";
        }
        void InteractLegacy(ShifterPlayer player)
        {
            var feet=player.transform.position;int s=StreetStage;
            if(Set(CrownOut) && !Set(CivicChoice) && Beside(feet,ReturnAltar,2.65f))
            {
                flags|=CivicChoice;journeyEnd=Time.time+2.7f;
                Session.Cue("sigil",ReturnAltar);Session.Narrate(DistrictEvents[District,3]);Session.Checkpoint();return;
            }
            if(s==3)return;
            if(Beside(feet,BookAt(s))){Session.Narrate(StoryNotes[District,s]);return;}
            if(Set(Mechanism(s)))return;
            int at=FindStation(s,feet,2.12f);
            if(at>=0)UseCivicControl(s,at,player);
        }
    }
}
