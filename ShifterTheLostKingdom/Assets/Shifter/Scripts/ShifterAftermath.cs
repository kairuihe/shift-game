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
        public string AnnexArea => annexChapter==1?"Apothecary Lane":annexChapter==2?"Castaway Harbor":"The Darkroom";
        public string AnnexObjective
        {
            get
            {
                if(annexStage==1)return annexChapter==1?"Meet the apothecary's apprentice by the water cart":annexChapter==2?"Hear the harbor pilot out at the storm shelter":"Find the mapmaker outside the darkroom";
                if(annexChapter==1)return annexStage==2?"Escort the water cart to the corner and clear the wreckage":annexStage==3?"Get the cart past the levy patrol and to the apothecary":"Deliver the first bucket of water to Atin";
                if(annexChapter==2)return annexStage==2?"Answer the lifeboat's signal with the two harbor lights":annexStage==3?"Hold the landing and bring the missing sailor ashore":"Escort the sailor to the chart table and unfold her star chart";
                return annexStage==2?"Expose both blackened glass plates":annexStage==3?"Set the two printing dials to match the buried pipes":"Give the recovered maintenance plan to Venn";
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
            if(annexStage==1 && client)Prompt="F   Talk";
            else if(annexStage==2 && annexChapter==1 && gate)Prompt="Wrecked cart frame  ·  Stone can lever it free";
            else if(annexChapter==2 && annexStage==2 && (left||right))Prompt="F   Pull the signal lever";
            else if(annexChapter==3 && annexStage==2 && (left||right))Prompt="Blackened glass  ·  Light reveals the image";
            else if(annexChapter==3 && annexStage==3 && (left||right))Prompt="F   Turn the printing dial";
            else if(annexChapter==2 && annexStage==3 && NearAnnex(feet,5.35f,34,3))Prompt="F   Help the sailor ashore";
            else if(annexChapter==1 && annexStage==3 && exit)Prompt="F   Connect the apothecary's water pipe";
            else if(annexStage==4 && exit)Prompt=annexChapter==1?"F   Fill the jug":annexChapter==2?"F   Unfold the sailor's star chart":"F   Hand over the maintenance plan";
            var keys=Keyboard.current;
            if(keys!=null && keys.fKey.wasPressedThisFrame)InteractAnnex(p);
        }
        bool AnnexSkill(int form,Vector3 feet)
        {
            if(annexStage!=2)return false;
            if(annexChapter==1 && form==0 && NearAnnex(feet,0,24,4f))
            {
                if(convoyZ<22){Session.Notice("The cart is behind you. Walk alongside the driver.");return false;}
                if(!annexWaveWon){Session.Notice("Clear a path for the driver first.");return false;}
                NextAnnex(3,"Driver: Hear those copper pots? The apothecary is just past this street.");return true;
            }
            if(annexChapter==3 && form==1)
            {
                int bit=NearAnnex(feet,-3.4f,18,3.8f)?1:NearAnnex(feet,3.4f,18,3.8f)?2:0;
                if(bit==0 || (annexCode&bit)!=0)return false;
                annexCode|=bit;RefreshAnnex();Session.Checkpoint();
                Session.Narrate(bit==1?"A groove points west on the left plate. Someone etched 'return flow' into the edge.":"A groove points east on the right plate. A miner left a thumbprint in the ink.");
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
                NextAnnex(2,annexChapter==1?"Atin: Stay with the cart. The driver won't pass the levy post alone.":
                    annexChapter==2?"Mara: Watch the buoys. One flash to port, two to starboard. Send it back so my crew knows it's safe.":
                    "Venn: In daylight both plates look black. Try Halo's light. Remember which way the grooves run.");return;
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
                    if(annexWaveWon)NextAnnex(3,"A long whistle carries through the fog. Mara casts off the line to make room for the lifeboat.");
                    else {annexCode=2;Session.Notice("They saw the signal. They're waiting for the guards to leave.");Session.Checkpoint();}
                }
                return;
            }
            if(annexChapter==2 && annexStage==3 && NearAnnex(feet,5.35f,34,3))
            {
                if(cutterApproach<.98f || !annexWaveWon){Session.Notice("Wait for the boat to dock, then clear the landing.");return;}
                convoyZ=34;convoyMark=6;
                NextAnnex(4,"Sailor: My hands are soaked. Help me to the chart table. I'll show you what I wrote that night.");return;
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
                if(convoyZ<47||!annexWaveWon){Session.Notice("Bring both the cart and its driver safely to the apothecary.");return;}
                NextAnnex(4,"Air hisses out of the pipes. The apprentice puts an empty jug in your hands.");return;
            }
            if(annexStage==4)
            {
                if(annexChapter==2 && convoyZ<46){Session.Notice("The sailor is still behind you. Wait for her to unfold the chart.");return;}
                Session.Finish();
            }
        }
        void ResolveAnnexPlates()
        {
            if(annexChapter!=3 || !annexWaveWon)return;
            if(annexStage==2 && annexCode==3)
                NextAnnex(3,"The two plates show mirror images of the pipes. Line up the dials with the grooves.");
            else if(annexStage==3 && (annexCode&3)==1 && ((annexCode>>2)&3)==3)
                NextAnnex(4,"The lines meet on the copper plate. A mine railway erased from the royal plans appears on the north wall.");
        }
    }
}
