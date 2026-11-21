using UnityEngine;

namespace ShifterGame
{
    public sealed partial class ShifterLevel
    {
        readonly LineRenderer[] civilWarnings=new LineRenderer[3];
        readonly Vector3[] dangerA=new Vector3[3], dangerB=new Vector3[3];
        readonly float[] dangerRadius=new float[3];
        int liveMarks;
        static readonly EnemyRole[,] Vanguard={
            {EnemyRole.Bulwark,EnemyRole.Sapper,EnemyRole.Lancer,EnemyRole.Archer},
            {EnemyRole.Lancer,EnemyRole.Archer,EnemyRole.Guard,EnemyRole.Sapper},
            {EnemyRole.Archer,EnemyRole.Bulwark,EnemyRole.Sapper,EnemyRole.Guard},
            {EnemyRole.Bulwark,EnemyRole.Lancer,EnemyRole.Sapper,EnemyRole.Archer}};
        static readonly EnemyWard[] CivicWards={EnemyWard.Ember,EnemyWard.Ore,EnemyWard.Umbral};
        void DeployDistrict(int sector)
        {
            float z=sector==0?2:sector==1?22:sector==2?42:62;
            fightingStreet=sector;districtFoes.Clear();
            void Add(EnemyRole role,float x,float dz,EnemyWard ward=EnemyWard.None)
            {
                var enemy=ShifterEnemy.Spawn(P(x,.10f,z+dz),role,actions,ward);
                districtFoes.Add(enemy);
                if(role==EnemyRole.Warden){legacyBoss=enemy;enemy.name=LegacyBossName;EquipDistrictRegalia(enemy);}
            }
            if(sector==3)
            {
                Add(EnemyRole.Warden,0,0,CivicWards[District%3]);
                Add(District==2?EnemyRole.Lancer:EnemyRole.Bulwark,-5,3);
                Add(District==1?EnemyRole.Sapper:EnemyRole.Archer,4.7f,3.3f);
                nextDecree=Time.time+4.6f;bossPhase=0;groundPattern=0;
                return;
            }
            int offset=(sector+District)%4;
            Add(Vanguard[District,offset],-3.4f,0,CivicWards[(sector+District)%3]);
            Add(Vanguard[District,(offset+1)%4],3.7f,.9f);
            Add(Vanguard[District,(offset+2)%4],-4.9f,5.8f);
            Add(Vanguard[District,(offset+3)%4],3.5f,6.6f,
                sector==2||District==3?CivicWards[(sector+District+1)%3]:EnemyWard.None);
        }
        void TickDistrictCombat(ShifterPlayer player)
        {
            if(fightingStreet<0)return;
            if(fightingStreet==3 && legacyBoss && legacyBoss.Alive)
            {
                float fraction=legacyBoss.Health/legacyBoss.Maximum;
                if(bossPhase==0 && fraction<.67f || bossPhase==1 && fraction<.32f)
                {
                    bossPhase++;
                    legacyBoss.SetWard(CivicWards[(District+bossPhase)%3]);
                    var role=Vanguard[District,(bossPhase+1)%4];
                    var ward=bossPhase==2?CivicWards[(District+1)%3]:EnemyWard.None;
                    districtFoes.Add(ShifterEnemy.Spawn(P(bossPhase==1?-5:5,.10f,66),role,actions,ward));
                    Session.Cue("warn",legacyBoss.transform.position);
                }
                DecreeAttack(player);
            }
            else ClearCivilWarning();
            if(districtFoes.Exists(e=>e && e.Alive))return;
            int won=fightingStreet;fightingStreet=-1;
            flags|=won==3?CrownOut:Siege(won);RefreshDistrict();Session.Checkpoint();
            if(won==3)Session.Cue("lock",player.transform.position);
        }
        void MakeDistrictWarnings()
        {
            for(int i=0;i<civilWarnings.Length;i++)
            {
                civilWarnings[i]=ShifterCombat.NewLine("Civic hazard warning "+i,actions,.18f,Color.white);
                civilWarnings[i].enabled=false;
            }
        }
        void TickSteam(ShifterPlayer player)
        {
            var p=player.transform.position;
            for(int i=0;i<3;i++)
            {
                var line=steamRails[i];float phase=Mathf.Repeat(Time.time+i*1.22f,4.2f);
                bool frozen=i==2&&(localRule[1]&2)!=0;
                bool open=!frozen && phase>2.79f && phase<3.63f;
                line.widthMultiplier=open?.92f:.14f;
                ShifterCombat.Tint(line,frozen?new Color(.45f,.9f,1):open?new Color(1,.52f,.21f):phase>1.8f?new Color(.96f,.74f,.25f):new Color(.38f,.48f,.46f));
                if(open && Time.time>=boilerBurnAt && p.y<.86f && Mathf.Abs(p.x)<7.15f && Mathf.Abs(p.z-(21.8f+i*3.5f))<.70f)
                {player.TakeDamage(9);boilerBurnAt=Time.time+1.2f;}
            }
        }
        void ClearCivilWarning()
        {
            if(announceUntil<0 && spentAt<0)return;
            foreach(var line in civilWarnings)line.enabled=false;
            announceUntil=spentAt=-1;
        }
        void RingWarning(int index,Vector3 p,float r)
        {
            dangerA[index]=p;dangerRadius[index]=r;
            var line=civilWarnings[index];line.loop=true;line.positionCount=36;
            for(int j=0;j<36;j++)
            {
                float a=j*Mathf.PI*2/36;
                line.SetPosition(j,p+P(r*Mathf.Sin(a),0,r*Mathf.Cos(a)));
            }
        }
        void LineWarning(int i,Vector3 a,Vector3 b)
        {
            dangerA[i]=a;dangerB[i]=b;dangerRadius[i]=0;
            var line=civilWarnings[i];line.loop=false;line.positionCount=2;line.SetPosition(0,a);line.SetPosition(1,b);
        }
        int decreeType;
        void EquipDistrictRegalia(ShifterEnemy enemy)
        {
            Transform crown=null;
            foreach(var joint in enemy.GetComponentsInChildren<Transform>(true))
                if(joint.name=="Cistern crown"){crown=joint;break;}
            if(!crown)return;
            // Keep the animated head attachment; replace the floodgate keeper's crown with this district's regalia.
            foreach(var old in crown.GetComponentsInChildren<MeshRenderer>())old.enabled=false;
            var m=new ShifterMasonry();
            Color heraldry=District==0?new Color(.65f,.24f,.13f):District==1?new Color(.23f,.44f,.30f):
                District==2?new Color(.13f,.36f,.45f):new Color(.41f,.20f,.43f);
            var dye=new MaterialPropertyBlock();dye.SetColor("_BaseColor",heraldry);dye.SetColor("_Color",heraldry);
            foreach(var skin in enemy.GetComponentsInChildren<SkinnedMeshRenderer>(true))
            {
                var layers=skin.sharedMaterials;
                for(int i=0;i<layers.Length;i++)
                    if(layers[i] && (layers[i].name=="SLK_Crimson"||layers[i].name=="SLK_DeepRed"))skin.SetPropertyBlock(dye,i);
            }
            m.Column(District==2?jade:brass,Vector3.zero,.30f,.29f,.10f,10);
            switch(District)
            {
                case 0:
                    m.Box(timber,0,.04f,.20f,.58f,.23f,.24f);
                    for(int i=-1;i<=1;i++)m.Box(ember,i*.14f,.04f,.33f,.066f,.14f,.05f);
                    for(int k=-1;k<=1;k+=2)m.Column(copper,P(k*.28f,.05f,-.06f),.11f,.082f,.34f,8);
                    break;
                case 1:
                    for(int i=0;i<7;i++)
                    {
                        var q=Quaternion.Euler(0,i*360f/7,0);
                        var tip=q*P(0,.47f+(i%2)*.12f,.52f);
                        m.Beam(leaf,q*P(0,.06f,.20f),tip,.14f,.07f);
                        m.Column(leafLight,tip,.105f,0,.15f,5);
                    }
                    break;
                case 2:
                    OrbitalHoop(m,brass,P(0,.16f,-.04f),UprightWheel,.37f,.063f,18);
                    for(int k=-1;k<=1;k+=2)m.Beam(ivoryMetal,P(k*.27f,.07f,0),P(k*.47f,.44f,-.25f),.095f,.075f);
                    m.Box(jade,0,-.04f,.23f,.31f,.41f,.10f);break;
                default:
                    for(int i=0;i<6;i++)
                    {
                        var q=Quaternion.Euler(0,i*60,0);
                        m.Beam(gold,q*P(0,.07f,.25f),q*P(0,.65f-i%2*.23f,.36f),.11f,.11f);
                    }
                    m.Box(ivoryMetal,0,-.08f,.23f,.30f,.50f,.095f);
                    m.Box(navy,0,.01f,.29f,.22f,.055f,.04f);break;
            }
            m.Bake(Node(LegacyBossName,crown),owned);
        }
        void DecreeAttack(ShifterPlayer player)
        {
            float now=Time.time;
            if(spentAt>0){if(now>=spentAt)ClearCivilWarning();return;}
            if(announceUntil>0)
            {
                if(now<announceUntil)return;
                var p=player.transform.position;bool contact=false;
                for(int i=0;i<liveMarks;i++)
                {
                    float d=Flat(p,dangerA[i]);
                    if(decreeType==0)contact|=Mathf.Abs(d-dangerRadius[i])<.88f;
                    else if(decreeType==1)contact|=d<dangerRadius[i]+.10f;
                    else
                    {
                        var seg=dangerB[i]-dangerA[i];var t=Mathf.Clamp01(Vector3.Dot(p-dangerA[i],seg)/seg.sqrMagnitude);
                        contact|=Flat(p,dangerA[i]+seg*t)<.85f;
                    }
                    civilWarnings[i].widthMultiplier=decreeType==0?1.25f:.62f;
                    ShifterCombat.Tint(civilWarnings[i],decreeType==2?new Color(.63f,.96f,1):new Color(1,.82f,.51f));
                }
                if(contact && p.y<1.06f && p.z>51)player.TakeDamage(16+2*District);
                announceUntil=-1;spentAt=now+.31f;return;
            }
            if(now<nextDecree || legacyBoss.Frozen || player.transform.position.z<51.4f)return;
            decreeType=District==3?groundPattern%3:District;liveMarks=3;
            var center=P(0,.12f,62);
            if(decreeType==0)
            {
                liveMarks=2;RingWarning(0,center,groundPattern%2==0?3.4f:2.6f);RingWarning(1,center,groundPattern%2==0?6.8f:5.6f);
            }
            else if(decreeType==1)
            {
                var target=player.transform.position;target.y=.12f;
                RingWarning(0,target,2.12f);RingWarning(1,P(-4,.12f,58+groundPattern%3*2),2.3f);RingWarning(2,P(4,.12f,66-groundPattern%3*2),2.3f);
            }
            else
            {
                float gap=(groundPattern%2==0?-3:3);
                for(int i=0;i<3;i++)
                {
                    float z=57+i*4.3f;
                    if(i%2==0)LineWarning(i,P(gap+1.45f,.12f,z),P(8.5f,.12f,z+2));
                    else LineWarning(i,P(-8.5f,.12f,z+2),P(gap-1.45f,.12f,z));
                }
            }
            for(int i=0;i<3;i++)
            {
                var line=civilWarnings[i];line.enabled=i<liveMarks;
                line.widthMultiplier=.15f;ShifterCombat.Tint(line,decreeType==0?new Color(1,.42f,.12f):decreeType==1?new Color(.84f,.75f,.25f):new Color(.34f,.87f,1));
            }
            groundPattern++;announceUntil=now+1.50f-.12f*bossPhase;nextDecree=now+5.4f-.65f*bossPhase;
            Session.Cue("warn",player.transform.position);
        }
    }
}
