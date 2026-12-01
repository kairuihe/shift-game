using UnityEngine;

namespace ShifterGame
{
    public sealed partial class ShifterLevel
    {
        enum CivicProp { Lever, Cart, Valve, Dial, Weight, Blossom, Seed, Lamp, Pipe, Tap, Wax, Book, Desk, Socket, Barge }
        struct CivicStation
        {
            public CivicProp kind;
            public Vector3 p;
            public string label;
            public Transform pivot,light;
        }
        readonly CivicStation[,] stations=new CivicStation[3,6];
        readonly int[] stationCount=new int[3];
        void Station(int s,float x,float z,CivicProp kind,string label)
        {stations[s,stationCount[s]++]=new CivicStation{p=P(x,0,z),kind=kind,label=label};}
        void SetDistrictStations()
        {
            switch(District)
            {
                case 0:
                    Station(0,-4.7f,1,CivicProp.Lever,"F  Throw the west switch");Station(0,4.3f,5.5f,CivicProp.Lever,"F  Throw the east switch");
                    Station(0,0,-3,CivicProp.Cart,"Rail brake wedge · Hammer crest");
                    Station(1,-4.9f,20.5f,CivicProp.Valve,"F  Open the steam vent");Station(1,4.7f,26.7f,CivicProp.Pipe,"Condenser gear · Frost crest");
                    Station(1,0,31,CivicProp.Lever,"F  Let cold water into the furnace");
                    Station(2,-4.8f,41,CivicProp.Weight,"Lift counterweight · Hammer crest");Station(2,4.6f,47,CivicProp.Dial,"F  Lock the lift in place");
                    break;
                case 1:
                    Station(0,-4.4f,0,CivicProp.Blossom,"F  Gather honey bloom pollen");Station(0,4.8f,7,CivicProp.Blossom,"F  Pollinate the shaded parent plant");
                    Station(1,-4.7f,21,CivicProp.Valve,"F  Divert the west rain channel");Station(1,0,26,CivicProp.Valve,"F  Divert the central rain channel");
                    Station(1,4.7f,21,CivicProp.Valve,"F  Divert the east rain channel");
                    Station(2,-4.8f,39.5f,CivicProp.Seed,"F  Pick up the seedling");Station(2,-1,43,CivicProp.Lamp,"Amber nursery lamp");
                    Station(2,4.6f,45.8f,CivicProp.Lamp,"Jade nursery lamp");Station(2,-3.2f,48.9f,CivicProp.Blossom,"F  Plant in the sheltered bed");
                    break;
                case 2:
                    Station(0,-4.7f,0,CivicProp.Tap,"F  Fill the three-unit tank");Station(0,4.7f,0,CivicProp.Tap,"F  Fill the five-unit tank");
                    Station(0,-4.7f,6.1f,CivicProp.Valve,"F  Drain the three-unit tank");Station(0,4.7f,6.1f,CivicProp.Valve,"F  Drain the five-unit tank");
                    Station(0,-1.85f,3.1f,CivicProp.Lever,"F  Pour from the small tank into the large tank");Station(0,1.85f,3.1f,CivicProp.Lever,"F  Pour from the large tank into the small tank");
                    Station(1,0,24,CivicProp.Socket,"Sealed vault grate · Shadow crest");Station(1,4.6f,29.1f,CivicProp.Wax,"F  Take an impression of the wax seal");
                    Station(2,-4.9f,40.5f,CivicProp.Book,"F  Take the drought register");Station(2,0,44,CivicProp.Book,"F  Take the war leaflet");
                    Station(2,4.9f,40.5f,CivicProp.Book,"F  Take the royal ban");Station(2,0,48.5f,CivicProp.Desk,"F  Bind the page into the witness record");
                    break;
                default:
                    Station(0,-5.1f,1,CivicProp.Weight,"Miners' seat · Hammer crest");Station(0,0,6.5f,CivicProp.Blossom,"Gardeners' seat · Leaf crest");
                    Station(0,5.1f,1,CivicProp.Pipe,"Waterkeepers' seat · Ice crest");
                    Station(1,0,17.5f,CivicProp.Barge,"F  Untie the lantern skiff");
                    Station(2,-5.1f,41.4f,CivicProp.Socket,"West council seat · Shadow seal");Station(2,5.1f,44,CivicProp.Lamp,"East council seat · Sun seal");
                    Station(2,0,48.5f,CivicProp.Desk,"F  Announce the repeal signed by both seats");
                    break;
            }
        }
        int FindStation(int stage,Vector3 feet,float range)
        {
            float closest=range;int selected=-1;
            for(int i=0;i<stationCount[stage];i++)
            {
                float d=Flat(feet,stations[stage,i].p);
                if(d<closest && Mathf.Abs(feet.y)<2){closest=d;selected=i;}
            }
            return selected;
        }
        bool LegacySkill(int form,Vector3 feet,Vector3 aim)
        {
            int s=StreetStage;
            if(s>=3 || Set(Mechanism(s)))return form!=0 && form!=3;
            int i=FindStation(s,feet,3.5f),v=localRule[s];
            if(i<0)return form!=0 && form!=3;
            bool ice=form==2;
            if(ice)
            {
                Vector3 delta=stations[s,i].p-feet;delta.y=0;
                if(delta.sqrMagnitude>.50f && Vector3.Dot(delta.normalized,aim.normalized)<.45f)return false;
            }
            if(District==0)
            {
                if(s==0 && i==2 && form==0)
                {
                    if(cartTime<0){cartTime=0;Session.Cue("push",feet);}
                    return true;
                }
                if(s==1 && i==1 && ice && (v&1)!=0){RememberRule(s,v|2);return true;}
                if(s==2 && i==0 && form==0){RememberRule(s,1);Session.Cue("push",feet);return true;}
            }
            else if(District==1 && s==0)
            {
                if(i==0 && form==3){RememberRule(s,v|1);Session.Cue("grow",feet);return true;}
                if(i==1 && form==1 && (v&4)!=0){CompleteRule(s);return true;}
            }
            else if(District==3)
            {
                if(s==0 && (i==0&&form==0 || i==1&&form==3 || i==2&&ice))
                {v|=1<<i;RememberRule(s,v);if(v==7)CompleteRule(s);return true;}
                if(s==2 && i==0 && form==4){RememberRule(s,v|1);return true;}
                if(s==2 && i==1 && form==1 && (v&1)!=0){RememberRule(s,v|2);return true;}
            }
            return form!=0 && form!=3;
        }
        void UseCivicControl(int s,int i,ShifterPlayer player)
        {
            int v=localRule[s];var at=stations[s,i].p;
            Session.Cue("step",at);
            switch(District)
            {
                case 0:
                    if(s==0 && i<2 && cartTime<0){RememberRule(s,v^(1<<i));Session.Cue("push",at);}
                    if(s==1 && i==0)RememberRule(s,v|1);
                    if(s==1 && i==2 && v==3)CompleteRule(s);
                    if(s==2 && i==1 && v==1)
                    {
                        if(Mathf.Abs(needleAngle)<20)CompleteRule(s);
                        else { Session.Cue("warn",at);Session.Notice("The teeth graze the lift cage. The white landing mark is still moving."); }
                    }
                    break;
                case 1:
                    if(s==0 && i==0 && (v&1)!=0)RememberRule(s,v|2);
                    if(s==0 && i==1 && (v&2)!=0)RememberRule(s,v|4);
                    if(s==1)
                    {v^=i==0?3:i==1?7:6;RememberRule(s,v);if(v==5)CompleteRule(s);}
                    if(s==2 && i==0 && v==0)RememberRule(s,1);
                    if(s==2 && i==3 && v==3){CompleteRule(s);Session.Cue("grow",at);}
                    break;
                case 2:
                    if(s==0)
                    {
                        int a=v&3,b=(v>>2)&7,n;
                        switch(i){case 0:a=3;break;case 1:b=5;break;case 2:a=0;break;case 3:b=0;break;
                            case 4:n=Mathf.Min(a,5-b);b+=n;a-=n;break;default:n=Mathf.Min(b,3-a);a+=n;b-=n;break;}
                        RememberRule(s,a|(b<<2));Session.Notice("Water gauge   West "+a+" / 3     East "+b+" / 5");
                        if(b==4)CompleteRule(s);
                    }
                    if(s==1 && i==1 && v!=0)CompleteRule(s);
                    if(s==2)
                    {
                        if(i<3){RememberRule(s,(v&1)|((i+1)<<1));break;}
                        int leaf=(v>>1)&3,accepted=v&1;
                        if(leaf==0)break;
                        if((accepted==0 && leaf==1)||(accepted==1 && leaf==3))
                        {if(accepted==1)CompleteRule(s);else {RememberRule(s,1);Session.Notice("The torn edges match. The next page bears a royal wax seal.");}}
                        else {RememberRule(s,accepted);Session.Notice("Neither the edges nor the date match. The page goes back on the shelf.");}
                    }
                    break;
                default:
                    if(s==1 && i==0 && v==0){RememberRule(s,1);Session.Cue("lock",at);}
                    if(s==2 && i==2 && v==3)CompleteRule(s);
                    break;
            }
        }
        Vector3 RailPoint(int i,bool destination)
        {
            if(i==0)return P(0,.06f,-3);
            if(i==1)return P((localRule[0]&1)!=0?-3.8f:3.8f,.06f,1.7f);
            if(i==2)return P((localRule[0]&2)!=0?-1.3f:3.8f,.06f,5.2f);
            return destination?P(-5.1f,.06f,9.7f):P(5.1f,.06f,9.7f);
        }
        static Vector3 BargePoint(int i)=>i==0?P(0,.12f,17.5f):i==1?P(-3.5f,.12f,22.1f):i==2?P(3.2f,.12f,26.7f):P(0,.12f,31.7f);
        void TickDistrictMachines(ShifterPlayer player)
        {
            int s=StreetStage;
            if(s>=3 || Set(Mechanism(s)))return;
            var p=player.transform.position;
            if(District==0)
            {
                if(s==0&&cartTime>=0)
                {
                    cartTime+=Time.deltaTime*.96f;
                    bool right=localRule[0]==3;
                    int step=Mathf.Min(2,(int)cartTime);
                    railCar.localPosition=Vector3.Lerp(RailPoint(step,right),RailPoint(step+1,right),cartTime-step);
                    if(cartTime>=3){cartTime=-1;if(right)CompleteRule(0);else {railCar.localPosition=RailPoint(0,false);Session.Notice("The coal cart went back to the royal furnace. It missed the district line.");}}
                }
                if(s==1)TickSteam(player);
                if(s==2 && localRule[2]!=0)
                {needleAngle=72*Mathf.Sin(Time.time*1.20f);furnaceNeedle.localRotation=Quaternion.Euler(0,0,-needleAngle);}
            }
            else if(District==1 && s==2 && localRule[2]>=1 && localRule[2]<=2)
            {
                int next=localRule[2];
                if(Beside(p,stations[2,next].p,1.7f)){RememberRule(2,next+1);Session.Cue("grow",p);}
            }
            else if(District==2 && s==1 && localRule[1]==0 && player.ShadowLeft>0 && p.z>24.55f)
            {RememberRule(1,1);Session.Cue("lock",p);}
            else if(District==3 && s==1 && localRule[1]>=1)
            {
                int next=Mathf.Clamp(localRule[1],1,3);
                var target=BargePoint(next);
                if(Flat(lanternBarge.localPosition,p)<4.15f)
                    lanternBarge.localPosition=Vector3.MoveTowards(lanternBarge.localPosition,target,Time.deltaTime*2.65f);
                if((target-lanternBarge.localPosition).sqrMagnitude<.02f)
                {if(next==3)CompleteRule(1);else {RememberRule(1,next+1);Session.Cue("sigil",target);}}
            }
            if(delivery)
            {
                bool carrying=District==1 && (s==0&&(localRule[0]&2)!=0&&(localRule[0]&4)==0 || s==2&&localRule[2]>0) ||
                    District==2 && s==2 && (localRule[2]>>1)!=0;
                delivery.gameObject.SetActive(carrying);
                if(carrying)delivery.position=p+P(.43f,1.02f,.08f);
            }
        }
    }
}
