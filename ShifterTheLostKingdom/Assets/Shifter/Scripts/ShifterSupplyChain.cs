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
            {"灰轨车场","冷凝泵房","升炉绞盘","炉心广场"},
            {"授粉暖房","三畦雨廊","迁苗长廊","琥珀花庭"},
            {"量水公所","封卷水牢","证词书库","深潮审判厅"},
            {"三城配流台","曙灯御道","废令议席","无王之庭"}};
        static readonly string[,] DistrictTasks={
            {"让矿车把煤送到矿工的支线","让冷水穿过泄压炉管","把炉心升降机锁在接驳高度","截断督炉官的抽热脉冲","把炉火交还街坊"},
            {"让隔开的两株母本结出新种","为两侧向阳畦供水","把幼苗沿两座暖灯送至避风土床","击退护园的琥珀宿主","释放第一批公种"},
            {"从五斗水柜量出四斗压舱水","取出水牢后的封存蜡印","按年代在证词台合卷","击败深潮典守","解封居民用水记录"},
            {"把三条王室支线分给各区","护送曙灯舟通过御道","让影印与日印共同废除独占令","推翻王座的最后命令","把命令机交给四区议席"}};
        static readonly string[,] StoryNotes={
            {"记工册：村炉停了三天，王炉却从没停。双岔标记是矿工用的回车线。","值班记录：要给炉膛送冷水，先松西边的蒸汽闸，再让东边的冷凝齿结霜。","老绞手刻下两道白纹。表针穿过白纹中间时，车厢就与矿台齐平。"},
            {"园艺师的两株母本原本共用一群蜂。先让蜜母开花，把花粉送给另一株，再温醒种壳。","两端床石刻着太阳，中间是月亮。每只雨阀会连带相邻花床。","苗匣上刻着搬运路线：先琥珀灯，再翡翠灯，最后才是湿土。"},
            {"两只柜分别容三斗、五斗。转接阀会一直送水，直到一端满或另一端空。北闸铭牌刻着四斗。","押卷人只有影子能过栅。栅背密封，不会浸坏蜡印。","同一户人家先在旱年登过水册，后来才收到王室禁令。开战的传单来自另一座城。"},
            {"三座旁路还刻着居民的徽章：矿锤、叶脉与潮冰。有人把这些徽章从王室账本上擦掉了。","曙灯舟只认护送人的影子。船中四盏灯曾分别点在不同的街坊。","西席留着无主的影印，东席映着晨光。两边都有见证人，议席才许公开法令。"}};
        static readonly string[,] DistrictEvents={
            {"第一列煤车驶向工棚。车箱侧面还有被红漆盖过的街区名称。","炉管里流出清水。账上的“矿石”原来包括工棚里每个人的体温。","升降机停在炉心层。督炉官摘下遮面铁罩，里面只有一道取热命令。","居民点着自己的灶火，烟道的余热指向荆棘温室。"},
            {"花房的两株母本重新结籽。花萼上的封蜡和黑冠的齿痕一样。","灌溉槽第一次流向两侧菜畦。账本却把这笔用水登记成王室损耗。","新苗在湿土里展开。土层下面藏着一册被水打湿的取种名单。","风把公种送过温室的玻璃顶。种票上的旧印章来自潮下档案馆。"},
            {"四斗水使浮柜升到门槛，柜底露出一排被刮掉的住址。","黑冠在蜡印面前低了下去。它一直把居民的签名当成自愿供水。","两页证词对上年份。重新装订的账册写明：四区从未把水权送给王座。","居民找到各自的名字。四区带着原件，一起走上通往王座的御道。"},
            {"各区的水轮同时脱开王轴。王座第一次失去它赖以运转的回声。","曙灯舟靠岸，矿工、花匠、档案员各自点起议席前的灯。","独占令的两枚印记同时失效。王座机械仍要执行最后一道守卫命令。","王冠被拆成四枚公开的水钥。清晨，各区自己决定第一道闸何时开启。"}};
        static readonly string[] FinalFoes={"督炉官·赤髓","琥珀宿主","深潮典守","无面摄政机"};
        static readonly string[] ReturnActs={"F  交还炉心阀柄","F  打开公种荚","F  解封城民账册","F  废印并交还水钥"};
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
            StreetStage<3 && Set(Mechanism(StreetStage))?"解围 · "+DistrictPlaces[District,StreetStage]:DistrictTasks[District,StreetStage];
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
            Prompt=DistrictPrompt(feet);
            if(Keyboard.current!=null && Keyboard.current.fKey.wasPressedThisFrame)InteractLegacy(player);
            if(Set(CivicChoice) && Time.time>=journeyEnd)Session.Finish();
        }
        string DistrictPrompt(Vector3 p)
        {
            if(Set(CrownOut) && Beside(p,ReturnAltar,2.6f))return ReturnActs[District];
            int s=StreetStage;
            if(s==3)return "";
            if(Beside(p,BookAt(s)))return "F  阅读街坊留下的记录";
            int at=FindStation(s,p,2.12f);
            return at>=0 && !Set(Mechanism(s))?stations[s,at].label:"";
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
