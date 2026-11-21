using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;

namespace ShifterGame
{
    public sealed partial class ShifterLevel
    {
        static readonly Vector3 AnnexOrigin=new Vector3(0,0,156);
        int annexStage, annexCode, convoyMark, annexChapter;
        bool annexWaveWon, annexWaveSpawned;
        float convoyZ, cutterApproach;
        Transform annex, convoy, cutter, roadblock, witness, lensA, lensB, archiveRay, wellStream;
        readonly List<ShifterEnemy> annexSoldiers=new List<ShifterEnemy>();
        public bool AnnexActive => annexStage>0;
        public int AnnexSave => annexStage | (annexCode<<3) | (convoyMark<<8) | (annexWaveWon?1<<12:0);
        public string AnnexArea => annexChapter==1?"下城药巷":annexChapter==2?"遇难者外港":"底片工坊";
        public string AnnexObjective
        {
            get
            {
                if(annexStage==1)return annexChapter==1?"到水车旁找药房学徒":annexChapter==2?"在避风棚听领港员说话":"在暗房门前寻找制图师";
                if(annexChapter==1)return annexStage==2?"护送水车到街口，移开塌架":annexStage==3?"护送水车穿过征收队，到达药房":"将第一桶渠水交给阿汀";
                if(annexChapter==2)return annexStage==2?"在两盏港灯间应答救生艇的呼号":annexStage==3?"守住登船口，接回失踪的船工":"护送船工，把星图放回海图桌";
                return annexStage==2?"让两块熏黑的底片显影":annexStage==3?"在两座印台复原地下管线的方向":"把揭下的维修图交给维恩";
            }
        }
        static Vector3 AtAnnex(float x,float z) => AnnexOrigin+new Vector3(x,.12f,z);
        bool NearAnnex(Vector3 feet,float x,float z,float radius=2.45f) => Flat(feet,AtAnnex(x,z))<=radius;
        public void RestoreAnnex(int bits)
        {
            annexChapter=Session.Chapter;
            annexStage=Mathf.Clamp(bits&7,1,4);annexCode=(bits>>3)&31;convoyMark=Mathf.Clamp((bits>>8)&15,0,9);
            annexWaveWon=(bits&(1<<12))!=0;annexWaveSpawned=false;
            if(!annex)BuildAnnexStreet();
            convoyZ=annexChapter==1?Mathf.Max(2f,convoyMark*5f):Mathf.Max(32f,convoyMark*5f);
            cutterApproach=annexStage>=4?1f:0f;
            foreach(var enemy in annexSoldiers)if(enemy)Destroy(enemy.gameObject);
            annexSoldiers.Clear();
            float z=annexStage==1?-3:annexStage==2?(annexChapter==1?convoyZ:8):annexStage==3?(annexChapter==1?Mathf.Max(24,convoyZ):27):annexChapter==2?convoyZ:48;
            Session.Player.Warp(AtAnnex(0,z));
            RefreshAnnex();
            Prompt="";
        }
        void NextAnnex(int stage,string testimony)
        {
            annexStage=stage;annexCode=0;annexWaveWon=false;annexWaveSpawned=false;
            annexSoldiers.Clear();RefreshAnnex();Session.Checkpoint();
            Session.Cue("lock",Session.Player.transform.position);Session.Narrate(testimony);
        }
        void RefreshAnnex()
        {
            if(roadblock)roadblock.gameObject.SetActive(annexChapter==1 && annexStage<3);
            if(convoy)convoy.localPosition=new Vector3(0,0,convoyZ);
            if(cutter)cutter.localPosition=Vector3.Lerp(new Vector3(10,-.75f,45),new Vector3(5.9f,-.35f,34),cutterApproach);
            if(witness && annexChapter==2)witness.localPosition=new Vector3(annexStage>=4?.7f:5.35f,0,annexStage>=4?convoyZ:34);
            if(lensA && lensB)
            {
                if(annexChapter==3 && annexStage>=3)
                {
                    inkNeedleA.localRotation=Quaternion.Euler(0,-90*(annexCode&3),0);
                    inkNeedleB.localRotation=Quaternion.Euler(0,-90*((annexCode>>2)&3),0);
                }
                var litA=lensA.Find("Exposed");var litB=lensB.Find("Exposed");
                if(litA)litA.gameObject.SetActive(annexStage>=3 || (annexCode&1)!=0);
                if(litB)litB.gameObject.SetActive(annexStage>=3 || (annexCode&2)!=0);
            }
            if(archiveRay)archiveRay.gameObject.SetActive(annexStage>=4);
            if(wellStream)wellStream.gameObject.SetActive(annexStage>=4);
        }
        void StreetAmbush(int zone)
        {
            if(annexWaveSpawned || annexWaveWon)return;
            annexWaveSpawned=true;
            float z=zone==2?20:37;
            void Guard(EnemyRole role,float x,float dz,EnemyWard ward)
            {
                annexSoldiers.Add(ShifterEnemy.Spawn(AtAnnex(x,z+dz),role,annex,ward));
            }
            Guard(zone==2?EnemyRole.Guard:EnemyRole.Lancer,-3,2,EnemyWard.None);
            Guard(zone==2?EnemyRole.Archer:EnemyRole.Sapper,3,5,zone==2?EnemyWard.None:annexChapter==2?EnemyWard.Ember:EnemyWard.Umbral);
            if(zone==3)Guard(EnemyRole.Bulwark,0,4,annexChapter==3?EnemyWard.Ore:EnemyWard.None);
        }
        void UpdateAnnex(ShifterPlayer p)
        {
            var feet=p.transform.position;var here=feet-AnnexOrigin;
            if(here.y< -1.6f || Mathf.Abs(here.x)>13 || here.z< -9 || here.z>61)
            {
                p.Warp(AtAnnex(0,annexStage<3?2:annexStage==3?28:48));return;
            }
            if((annexStage==2 && here.z>10)||(annexStage==3 && here.z>27))StreetAmbush(annexStage);
            if(annexWaveSpawned && !annexWaveWon && !annexSoldiers.Exists(e=>e && e.Alive))
            {annexWaveWon=true;Session.Checkpoint();}
            if(annexChapter==1 && (annexStage==2||annexStage==3) || annexChapter==2 && annexStage==4)
            {
                float limit=annexStage==2?24f:48f;
                float distance=Flat(feet,AtAnnex(0,convoyZ));
                if(distance<6.9f && (annexChapter==1 || here.z>convoyZ-1.5f))
                    convoyZ=Mathf.MoveTowards(convoyZ,limit,Time.deltaTime*(annexChapter==1?2.45f:3.15f));
                int mark=Mathf.FloorToInt(convoyZ/5f);
                if(mark!=convoyMark){convoyMark=mark;Session.Checkpoint();}
            }
            if(annexChapter==2 && annexStage==3 && here.z>26)
                cutterApproach=Mathf.MoveTowards(cutterApproach,1,Time.deltaTime*.105f);
            ResolveAnnexPlates();
            RefreshAnnex();
            if(annexChapter==2 && annexStage==2)
            {
                float pulse=Mathf.Repeat(Time.time,4.3f);
                var l=lensA.Find("Exposed");var r=lensB.Find("Exposed");
                l.gameObject.SetActive(pulse<.46f);
                r.gameObject.SetActive((pulse>1f && pulse<1.45f)||(pulse>2 && pulse<2.45f));
            }
            bool client=NearAnnex(feet,-2,2),gate=NearAnnex(feet,0,24,3.0f),exit=NearAnnex(feet,1.7f,51);
            bool left=NearAnnex(feet,-3.4f,annexStage==3?34:18),right=NearAnnex(feet,3.4f,annexStage==3?34:18);
            Prompt="";
            if(annexStage==1 && client)Prompt="F   交谈";
            else if(annexStage==2 && annexChapter==1 && gate)Prompt="塌落的车架   ·   岩石重装可以撬动它";
            else if(annexChapter==2 && annexStage==2 && (left||right))Prompt="F   拉动灯闸";
            else if(annexChapter==3 && annexStage==2 && (left||right))Prompt="熏黑的玻璃   ·   遇光显影";
            else if(annexChapter==3 && annexStage==3 && (left||right))Prompt="F   转动印台";
            else if(annexChapter==2 && annexStage==3 && NearAnnex(feet,5.35f,34,3))Prompt="F   接船工上岸";
            else if(annexChapter==1 && annexStage==3 && exit)Prompt="F   接上药房水管";
            else if(annexStage==4 && exit)Prompt=annexChapter==1?"F   盛起清水":annexChapter==2?"F   展开船工的星图":"F   交出维修图";
            var keys=Keyboard.current;
            if(keys!=null && keys.fKey.wasPressedThisFrame)InteractAnnex(p);
        }
        bool AnnexSkill(int form,Vector3 feet)
        {
            if(annexStage!=2)return false;
            if(annexChapter==1 && form==0 && NearAnnex(feet,0,24,4f))
            {
                if(convoyZ<22){Session.Notice("车还在后面。靠近车夫一起走。");return false;}
                if(!annexWaveWon){Session.Notice("先清出让车夫落脚的地方。");return false;}
                NextAnnex(3,"车夫　「听见铜锅碰响了吗？过了这条街就是药房。」");return true;
            }
            if(annexChapter==3 && form==1)
            {
                int bit=NearAnnex(feet,-3.4f,18,3.8f)?1:NearAnnex(feet,3.4f,18,3.8f)?2:0;
                if(bit==0 || (annexCode&bit)!=0)return false;
                annexCode|=bit;RefreshAnnex();Session.Checkpoint();
                Session.Narrate(bit==1?"左片显出西向的刻痕，边缘写着「回流」。":"右片显出东向的刻痕，墨迹里藏着矿工的指印。");
                return true;
            }
            return false;
        }
        void InteractAnnex(ShifterPlayer p)
        {
            var feet=p.transform.position;
            if(annexStage==1 && NearAnnex(feet,-2,2))
            {
                if(annexChapter==2)convoyZ=32;
                NextAnnex(2,annexChapter==1?"阿汀　「请守在车边。车夫不敢独自穿过征收队的岗亭。」":
                    annexChapter==2?"玛拉　「看浮标。左舷一闪，右舷两闪。把同样的灯号打回去，我的船工才敢靠岸。」":
                    "维恩　「这两块底片在日光下全黑。试试引路人的灯，记牢显出来的方向。」");return;
            }
            if(annexChapter==2 && annexStage==2)
            {
                int side=NearAnnex(feet,-3.4f,18)?0:NearAnnex(feet,3.4f,18)?1:-1;
                if(side<0)return;
                int need=annexCode==0?0:1;
                annexCode=side==need?annexCode+1:side==0?1:0;
                Session.Cue("harbor-bell-"+side,feet);Session.Checkpoint();
                if(annexCode==3)
                {
                    if(annexWaveWon)NextAnnex(3,"雾中传来一声长笛。玛拉松开缆绳，把外港的泊位让给了救生艇。");
                    else {annexCode=2;Session.Notice("对方收到信号，仍在等守军撤离。");Session.Checkpoint();}
                }
                return;
            }
            if(annexChapter==2 && annexStage==3 && NearAnnex(feet,5.35f,34,3))
            {
                if(cutterApproach<.98f || !annexWaveWon){Session.Notice("待船靠稳，清理登船口。");return;}
                convoyZ=34;convoyMark=6;
                NextAnnex(4,"船工　「我的手湿透了。扶我到海图桌，我给你们看那一夜的记录。」");return;
            }
            if(annexChapter==3 && annexStage==3)
            {
                bool left=NearAnnex(feet,-3.4f,34),right=NearAnnex(feet,3.4f,34);
                if(!left&&!right)return;
                if(left)annexCode=(annexCode&12)|((annexCode+1)&3);
                else annexCode=(annexCode&3)|((((annexCode>>2)+1)&3)<<2);
                RefreshAnnex();Session.Checkpoint();Session.Cue("lock",feet);return;
            }
            if(!NearAnnex(feet,1.7f,51))return;
            if(annexChapter==1 && annexStage==3)
            {
                if(convoyZ<47||!annexWaveWon){Session.Notice("水车和车夫都要平安抵达。");return;}
                NextAnnex(4,"管道里的空气嘶了一声。药房的学徒把一只空壶递到你手中。");return;
            }
            if(annexStage==4)
            {
                if(annexChapter==2 && convoyZ<46){Session.Notice("船工还在后面。等她一起把星图展开。");return;}
                Session.Finish();
            }
        }
        void ResolveAnnexPlates()
        {
            if(annexChapter!=3 || !annexWaveWon)return;
            if(annexStage==2 && annexCode==3)
                NextAnnex(3,"两块底片显出了互为镜像的管线。印台上的指针应当沿着底片的划痕。");
            else if(annexStage==3 && (annexCode&3)==1 && ((annexCode>>2)&3)==3)
                NextAnnex(4,"两条线在铜板上重合，一条被王室删去的矿轨映上了北墙。");
        }
    }
}
