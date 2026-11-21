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
                    Station(0,-4.7f,1,CivicProp.Lever,"F  扳西岔");Station(0,4.3f,5.5f,CivicProp.Lever,"F  扳东岔");
                    Station(0,0,-3,CivicProp.Cart,"矿车制动楔 · 矿锤刻纹");
                    Station(1,-4.9f,20.5f,CivicProp.Valve,"F  松开排汽阀");Station(1,4.7f,26.7f,CivicProp.Pipe,"冷凝齿 · 霜纹");
                    Station(1,0,31,CivicProp.Lever,"F  引冷水进炉");
                    Station(2,-4.8f,41,CivicProp.Weight,"升炉配重 · 矿锤刻纹");Station(2,4.6f,47,CivicProp.Dial,"F  锁定升炉高度");
                    break;
                case 1:
                    Station(0,-4.4f,0,CivicProp.Blossom,"F  取蜜母花粉");Station(0,4.8f,7,CivicProp.Blossom,"F  为逆光母本授粉");
                    Station(1,-4.7f,21,CivicProp.Valve,"F  改引西侧雨槽");Station(1,0,26,CivicProp.Valve,"F  改引中央雨槽");
                    Station(1,4.7f,21,CivicProp.Valve,"F  改引东侧雨槽");
                    Station(2,-4.8f,39.5f,CivicProp.Seed,"F  抱起幼苗");Station(2,-1,43,CivicProp.Lamp,"琥珀育苗灯");
                    Station(2,4.6f,45.8f,CivicProp.Lamp,"翡翠育苗灯");Station(2,-3.2f,48.9f,CivicProp.Blossom,"F  移栽到避风土床");
                    break;
                case 2:
                    Station(0,-4.7f,0,CivicProp.Tap,"F  注满三斗柜");Station(0,4.7f,0,CivicProp.Tap,"F  注满五斗柜");
                    Station(0,-4.7f,6.1f,CivicProp.Valve,"F  排空三斗柜");Station(0,4.7f,6.1f,CivicProp.Valve,"F  排空五斗柜");
                    Station(0,-1.85f,3.1f,CivicProp.Lever,"F  三斗柜送往五斗柜");Station(0,1.85f,3.1f,CivicProp.Lever,"F  五斗柜送往三斗柜");
                    Station(1,0,24,CivicProp.Socket,"封卷水栅 · 影纹");Station(1,4.6f,29.1f,CivicProp.Wax,"F  拓下押卷蜡印");
                    Station(2,-4.9f,40.5f,CivicProp.Book,"F  取旱年水册");Station(2,0,44,CivicProp.Book,"F  取开战传单");
                    Station(2,4.9f,40.5f,CivicProp.Book,"F  取王室禁令");Station(2,0,48.5f,CivicProp.Desk,"F  将所持的一页合入证词");
                    break;
                default:
                    Station(0,-5.1f,1,CivicProp.Weight,"矿工席 · 矿锤纹");Station(0,0,6.5f,CivicProp.Blossom,"花匠席 · 叶脉纹");
                    Station(0,5.1f,1,CivicProp.Pipe,"守水席 · 潮冰纹");
                    Station(1,0,17.5f,CivicProp.Barge,"F  解开曙灯舟的缆绳");
                    Station(2,-5.1f,41.4f,CivicProp.Socket,"西议席 · 影印");Station(2,5.1f,44,CivicProp.Lamp,"东议席 · 日印");
                    Station(2,0,48.5f,CivicProp.Desk,"F  公布两席签署的废令");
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
                        else { Session.Cue("warn",at);Session.Notice("卡齿擦过了轿厢，白色接驳标仍在摆动。"); }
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
                        RememberRule(s,a|(b<<2));Session.Notice("水尺　西 "+a+" / 3　　东 "+b+" / 5");
                        if(b==4)CompleteRule(s);
                    }
                    if(s==1 && i==1 && v!=0)CompleteRule(s);
                    if(s==2)
                    {
                        if(i<3){RememberRule(s,(v&1)|((i+1)<<1));break;}
                        int leaf=(v>>1)&3,accepted=v&1;
                        if(leaf==0)break;
                        if((accepted==0 && leaf==1)||(accepted==1 && leaf==3))
                        {if(accepted==1)CompleteRule(s);else {RememberRule(s,1);Session.Notice("水册上的破边吻合了。下一页留着王室蜡封。");}}
                        else {RememberRule(s,accepted);Session.Notice("纸边和年款都对不上，这页被退回书架。");}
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
                    if(cartTime>=3){cartTime=-1;if(right)CompleteRule(0);else {railCar.localPosition=RailPoint(0,false);Session.Notice("煤车被送回王炉，没有驶入街区支线。");}}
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
