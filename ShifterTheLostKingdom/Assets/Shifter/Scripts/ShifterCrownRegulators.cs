using UnityEngine;

namespace ShifterGame
{
    public sealed partial class ShifterLevel
    {
        const int DistributorAligned=256;
        readonly int[] dialMarks={1,0,1};
        readonly Transform[] dialDiscs=new Transform[3];
        readonly Transform[] waterGauges=new Transform[2];
        int mainVolume, sideVolume;
        static Vector3 DialSite(int i) => new Vector3((i-1)*2.6f,0,9.55f);
        static Vector3 Station(int i) => new Vector3((i-1)*3.45f,0,54.9f);
        public int CrownDialSave => 1+dialMarks[0]+3*dialMarks[1]+9*dialMarks[2]+27*(mainVolume+6*sideVolume);

        public void RestoreCrownDials(int saved)
        {
            int data=saved-1;
            if(data>=0 && data<648)
            {
                dialMarks[0]=data%3; dialMarks[1]=(data/3)%3; dialMarks[2]=(data/9)%3;
                mainVolume=data/27%6; sideVolume=data/162;
            }
            else { dialMarks[0]=1;dialMarks[1]=0;dialMarks[2]=1;mainVolume=0;sideVolume=0; }
            if(Set(DistributorAligned)) { dialMarks[0]=0;dialMarks[1]=1;dialMarks[2]=2; }
            RefreshRegulators();
        }

        void BuildCrownRegulators()
        {
            var fixedParts=new ShifterMasonry();
            for(int i=0;i<3;i++)
            {
                Vector3 site=DialSite(i);
                fixedParts.Column(ink,site,.87f,.78f,.34f,16);
                fixedParts.Ring(gold,site+Vector3.up*.345f,.75f,.055f,24);
                fixedParts.Triangle(ivory,site+new Vector3(-.19f,.04f,-1.10f),site+new Vector3(0,.04f,-.79f),site+new Vector3(.19f,.04f,-1.10f));
                if(i<2)fixedParts.Beam(copper,site+new Vector3(.75f,.19f,0),DialSite(i+1)+new Vector3(-.75f,.19f,0),.14f,.14f);
                var rotor=Node("Revolving ceramic register",actions);rotor.localPosition=site+Vector3.up*.35f;dialDiscs[i]=rotor;
                var m=new ShifterMasonry();
                m.Column(oxide,Vector3.zero,.70f,.71f,.13f,18); m.Column(brass,Vector3.up*.13f,.13f,.09f,.12f,10);
                for(int j=0;j<3;j++)
                {
                    Vector3 mark=Quaternion.Euler(0,j*120,0)*(Vector3.back*.45f)+Vector3.up*.155f;
                    if(j==0) { m.Beam(ivory,mark+Vector3.left*.19f,mark+Vector3.forward*.19f,.075f,.06f);m.Beam(ivory,mark+Vector3.forward*.19f,mark+Vector3.right*.19f,.075f,.06f); }
                    if(j==1) {m.Ring(gold,mark,.17f,.052f,12);m.Beam(gold,mark+Vector3.left*.15f,mark+Vector3.right*.15f,.052f,.055f);m.Beam(gold,mark+Vector3.back*.15f,mark+Vector3.forward*.15f,.052f,.055f);}
                    if(j==2) {m.Beam(leafLight,mark+new Vector3(-.19f,0,.13f),mark,.08f,.07f);m.Beam(leafLight,mark,mark+new Vector3(.22f,0,.12f),.08f,.07f);m.Beam(gold,mark,mark+new Vector3(.10f,0,-.14f),.065f,.055f);}
                }
                m.Bake(rotor,owned);
            }
            for(int i=0;i<3;i++)
            {
                Vector3 site=Station(i);fixedParts.Column(foundation,site,.80f,.71f,.25f,12);
                if(i==1)
                {
                    fixedParts.Column(copper,site+Vector3.up*.25f,.22f,.20f,.68f,8);
                    fixedParts.Ring(gold,site+Vector3.up*.95f,.49f,.085f,18);continue;
                }
                int cap=i==0?5:3;
                fixedParts.Column(ink,site+Vector3.up*.25f,.63f,.59f,.16f,12);
                var gauge=Node("Calibrated cistern float",actions);
                waterGauges[i/2]=gauge; gauge.localPosition=site+Vector3.up*.39f;
                var fill=new ShifterMasonry();fill.Column(water,Vector3.zero,.46f,.47f,1,16);fill.Bake(gauge,owned);
                for(int k=0;k<4;k++){
                    float a=k*Mathf.PI/2+.785f;
                    fixedParts.Column(brass,site+new Vector3(Mathf.Sin(a)*.58f,.32f,Mathf.Cos(a)*.58f),.065f,.065f,cap*.25f+.10f,6);
                }
                for(int k=1;k<=cap;k++)fixedParts.Ring(i==0 && k==4?ember:brass,site+Vector3.up*(.40f+k*.25f),.57f,.044f,16);
            }
            fixedParts.Beam(copper,Station(0)+Vector3.up*.26f,Station(2)+Vector3.up*.26f,.13f,.13f);
            fixedParts.Bake(Node("Countershafts and communicating vessels",actions),owned);RefreshRegulators();
        }
        void RefreshRegulators()
        {
            for(int i=0;i<3;i++) if(dialDiscs[i]) dialDiscs[i].localRotation=Quaternion.Euler(0,-120*dialMarks[i],0);
            for(int i=0;i<2;i++) if(waterGauges[i])waterGauges[i].localScale=new Vector3(1,.024f+.25f*(i==0?mainVolume:sideVolume),1);
        }
        string RegulatorPrompt(Vector3 feet)
        {
            if(!Set(DistributorAligned))
                for(int i=0;i<3;i++) if(CrownNear(feet,DialSite(i),1.28f))
                {
                    if(!Set(WeightSet)) return "F  Inspect the jammed dial";
                    if(!Set(ChartLit)) return "F  Inspect the unlit dial";
                    return "F  Turn the brass dial";
                }
            if(Set(WardenDown) && !Set(RiverFlowing))
                for(int i=0;i<3;i++) if(CrownNear(feet,Station(i),1.65f))
                    return (i==0?"F  Open the intake":i==1?"F  Open the transfer valve":"F  Drain the side tank")+"     Main "+mainVolume+" / 5     Side "+sideVolume+" / 3";
            return null;
        }
        bool OperateRegulator(Vector3 feet)
        {
            if(!Set(DistributorAligned)) for(int i=0;i<3;i++) if(CrownNear(feet,DialSite(i),1.28f))
            {
                if(!Set(WeightSet) || !Set(ChartLit))
                {
                    Session.Notice(!Set(WeightSet)
                        ? "The shaft is jammed. Use Stone's Push (E) beside the counterweight."
                        : "The crests are dark. Use Halo's Guiding Light (E) beside the chart to the east.");
                    return true;
                }
                dialMarks[i]=(dialMarks[i]+1)%3;
                if(i<2)dialMarks[i+1]=(dialMarks[i+1]+1)%3;
                RefreshRegulators();Session.Cue("lock",feet);
                if(dialMarks[0]==0 && dialMarks[1]==1 && dialMarks[2]==2)MarkCrown(DistributorAligned,"All three brass pins drop into their notches.");
                else Session.Checkpoint();
                return true;
            }
            if(Set(WardenDown) && !Set(RiverFlowing))for(int i=0;i<3;i++)if(CrownNear(feet,Station(i),1.65f))
            {
                if(i==0)mainVolume=5;
                else if(i==2)sideVolume=0;
                else {int poured=Mathf.Min(mainVolume,3-sideVolume);mainVolume-=poured;sideVolume+=poured;}
                RefreshRegulators();Session.Cue("lock",feet);Session.Checkpoint();return true;
            }
            return false;
        }
    }
}
