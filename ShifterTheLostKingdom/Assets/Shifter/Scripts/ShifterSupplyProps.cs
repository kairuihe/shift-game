using UnityEngine;

namespace ShifterGame
{
    public sealed partial class ShifterLevel
    {
        readonly LineRenderer[] steamRails=new LineRenderer[3];
        static readonly Quaternion UprightWheel=Quaternion.Euler(90,0,0);
        Transform SupplyNode(string label,Vector3 place,ShifterMasonry mesh,Transform parent=null)
        {
            var node=Node(label,parent?parent:actions);node.localPosition=place;mesh.Bake(node,owned);return node;
        }
        void MakeDistrictProps()
        {
            var m=new ShifterMasonry();
            for(int s=0;s<3;s++)
            {
                var p=BookAt(s);var q=Quaternion.Euler(-10,0,0);
                m.Column(timber,P(0,0,0),.62f,.49f,.75f,6);
                m.Box(brass,P(0,.79f,0),P(1.48f,.12f,.86f),q);
                m.Box(cream,P(0,.87f,0),P(1.31f,.04f,.72f),q);
                for(int i=0;i<=s;i++)m.Box(copper,P(-.4f+i*.31f,.90f,-.09f),P(.12f,.039f,.41f),q);
                SupplyNode("Witness inscription · "+DistrictPlaces[District,s],p,m);
                for(int i=0;i<stationCount[s];i++)MakeCivicStation(s,i,m);
            }
            if(District==0)
            {
                for(int option=0;option<4;option++)
                {
                    int old=localRule[0];localRule[0]=option;
                    for(int j=0;j<3;j++)for(int side=-1;side<=1;side+=2)
                    {
                        var a=RailPoint(j,option==3)+P(.44f*side,.014f,0);
                        var b=RailPoint(j+1,option==3)+P(.44f*side,.014f,0);
                        if(option>0 && j==0 && (option&1)==0)continue;
                        m.Beam(oxide,a,b,.059f,.055f);
                    }
                    localRule[0]=old;
                }
                m.Bake(Node("Colliery sidings",actions),owned);
                var wagon=stations[0,2].pivot;railCar=wagon.parent;
                for(int i=0;i<3;i++)
                {
                    float z=21.8f+i*3.5f;
                    for(int side=-1;side<=1;side+=2)m.Column(copper,P(side*6.8f,0,z),.32f,.23f,.61f,8);
                    steamRails[i]=ShifterCombat.NewLine("Vapour grate "+i,actions,.16f,Color.gray);
                    steamRails[i].positionCount=2;steamRails[i].SetPosition(0,P(-7,.10f,z));steamRails[i].SetPosition(1,P(7,.10f,z));
                }
                m.Bake(Node("Vent manifolds",actions),owned);
            }
            else if(District==1)
            {
                for(int i=0;i<3;i++)
                {
                    m.Column(timber,Vector3.zero,.77f,.72f,.32f,8);
                    for(int j=0;j<4;j++)m.Column(leaf,P(-.35f+j*.22f,.31f,0),.19f,.025f,.29f+j%2*.15f,5);
                    var root=SupplyNode("Planted rain bed "+i,P(-4.7f+i*4.7f,0,28.9f),m);
                    m.Column(foam,Vector3.zero,.55f,.55f,.095f,10);
                    ruleMarkers[i]=SupplyNode("Irrigated soil",P(0,.37f,0),m,root);
                    if(i!=1)OrbitalHoop(m,gold,P(0,.38f,0),Quaternion.identity,.69f,.07f,14);
                    else m.Beam(ivoryMetal,P(-.45f,.38f,0),P(.45f,.38f,0),.08f,.06f);
                    m.Bake(root,owned);
                }
            }
            else if(District==2)
            {
                for(int i=0;i<2;i++)
                {
                    int cap=i==0?3:5;
                    var root=Node("Calibrated basin "+i,actions);root.localPosition=P(i==0?-4.7f:4.7f,0,3.1f);
                    m.Column(copper,Vector3.zero,1.25f,1.21f,.22f,12);
                    for(int j=0;j<=cap;j++)
                    {
                        m.Box(ivory,1.13f,.22f+.24f*j,0,.30f,.045f,.13f);
                        if(j==0||j==cap)OrbitalHoop(m,brass,P(0,.24f+.24f*j,0),Quaternion.identity,1.17f,.09f,16);
                    }
                    for(int side=-1;side<=1;side+=2)m.Box(oxide,side*1.13f,.45f+cap*.08f,0,.095f,.5f+.22f*cap,.17f);
                    m.Bake(root,owned);
                    m.Column(water,Vector3.zero,1.06f,1.06f,1,12);
                    cisternSurface[i]=SupplyNode("Water column",P(0,.23f,0),m,root);
                }
                archiveGate=Grate("Wax-sealed phase grille",P(0,0,24),20.9f,true);
                archiveLatch=archiveGate.GetComponentInChildren<Collider>();
            }
            else
            {
                lanternBarge=stations[1,0].pivot.parent;
                for(int j=0;j<3;j++)
                {
                    var a=BargePoint(j);var b=BargePoint(j+1);
                    for(int i=0;i<=5;i++)
                    {
                        var spot=Vector3.Lerp(a,b,i/5f);
                        m.Column(oxide,P(spot.x,.04f,spot.z),.15f,.12f,.055f,6);
                    }
                }
                m.Bake(Node("Brass studs along the lantern route",actions),owned);
            }
            if(District==1 || District==2)
            {
                m.Column(District==1?leafLight:cream,Vector3.zero,.18f,.13f,.36f,6);
                m.Column(gold,P(0,.35f,0),.14f,.035f,.16f,6);
                delivery=SupplyNode("Item being carried",Vector3.zero,m);delivery.gameObject.SetActive(false);
            }
            m.Column(navy,Vector3.zero,1.04f,.91f,.41f,8);m.Column(brass,P(0,.39f,0),.88f,.79f,.12f,8);
            m.Column(cream,P(0,.50f,0),.56f,.46f,.57f,8);
            OrbitalHoop(m,gold,P(0,1.42f,0),UprightWheel,.43f,.09f,24);
            m.Beam(oxide,P(-.30f,1.18f,0),P(.31f,1.69f,0),.11f,.12f);
            SupplyNode("Civic seal · "+ReturnActs[District],ReturnAltar,m);
        }
        void MakeCivicStation(int s,int i,ShifterMasonry m)
        {
            var station=stations[s,i];
            var root=Node(station.label,actions);root.localPosition=station.p;
            var color=District==0?copper:District==1?leaf:District==2?oxide:brass;
            m.Ring(color,Vector3.up*.052f,.99f,.071f,24);
            m.Column(District==1?timber:navy,Vector3.zero,.58f,.50f,.24f,8);
            m.Bake(root,owned);
            var head=Node(station.kind.ToString(),root);
            switch(station.kind)
            {
                case CivicProp.Lever:
                    m.Box(copper,0,.41f,0,.48f,.51f,.43f);m.Beam(brass,P(0,.49f,0),P(.37f,1.18f,.05f),.13f,.15f);
                    m.Box(cream,.37f,1.19f,.05f,.41f,.135f,.18f);break;
                case CivicProp.Cart:
                case CivicProp.Barge:
                    bool barge=station.kind==CivicProp.Barge;
                    m.Box(barge?navy:plank,0,.55f,0,1.02f,.59f,1.65f);
                    for(int side=-1;side<=1;side+=2)
                    {
                        m.Box(brass,side*.53f,.84f,0,.08f,.13f,1.76f);
                        for(int e=-1;e<=1;e+=2)
                        {
                            var p=P(side*.50f,.29f,e*.59f);
                            OrbitalHoop(m,ink,p,Quaternion.Euler(0,0,90),.22f,.10f,10);
                            if(barge){m.Column(cream,p+Vector3.up*.59f,.18f,.13f,.37f,6);m.Column(gold,p+Vector3.up*.95f,.16f,0,.27f,6);}
                            else m.Column(ink,P(side*.24f,.82f,e*.39f),.32f,.12f,.45f,5);
                        }
                    }break;
                case CivicProp.Valve:case CivicProp.Tap:
                    m.Column(copper,P(0,.20f,0),.28f,.26f,.61f,8);
                    OrbitalHoop(m,station.kind==CivicProp.Tap?sky:brass,P(0,.86f,0),Quaternion.Euler(24,0,0),.49f,.095f,16);
                    m.Beam(cream,P(-.42f,.89f,.07f),P(.42f,.89f,-.07f),.075f,.065f);break;
                case CivicProp.Dial:
                    m.Box(copper,0,.99f,0,1.47f,1.51f,.40f);OrbitalHoop(m,brass,P(0,1.12f,-.24f),UprightWheel,.62f,.09f,24);
                    m.Box(foam,0,1.76f,-.27f,.23f,.18f,.08f);m.Bake(head,owned);
                    furnaceNeedle=Node("Lift alignment pointer",head);furnaceNeedle.localPosition=P(0,1.12f,-.31f);
                    m.Beam(ivory,Vector3.zero,P(0,.52f,0),.095f,.07f);m.Bake(furnaceNeedle,owned);break;
                case CivicProp.Weight:
                    m.Box(foundation,0,.66f,0,1.05f,.84f,.9f);m.Box(brass,0,.90f,0,1.10f,.12f,.94f);
                    OrbitalHoop(m,ink,P(0,1.19f,0),UprightWheel,.27f,.08f,14);break;
                case CivicProp.Blossom:case CivicProp.Seed:
                    m.Column(copper,P(0,.18f,0),.39f,.51f,.45f,8);m.Beam(leaf,P(0,.58f,0),P(0,1.23f,0),.12f,.13f);
                    for(int k=0;k<5;k++)
                    {
                        var q=Quaternion.Euler(0,72*k,0);
                        m.Box(s==2?leafLight:i==0?cream:rust,P(0,1.16f,0)+q*P(0,.02f,.22f),P(.25f,.13f,.50f),q*Quaternion.Euler(-24,0,0));
                    }
                    m.Column(gold,P(0,1.15f,0),.18f,.08f,.21f,7);break;
                case CivicProp.Lamp:case CivicProp.Socket:
                    m.Column(oxide,P(0,.19f,0),.37f,.17f,.76f);
                    OrbitalHoop(m,brass,P(0,1.22f,0),UprightWheel,.39f,.08f,16);
                    m.Column(station.kind==CivicProp.Socket?navy:i==1?gold:leafLight,P(0,.94f,0),.21f,.12f,.50f,6);break;
                case CivicProp.Pipe:
                    m.Column(oxide,P(0,.2f,0),.37f,.35f,.85f,8);m.Column(ivoryMetal,P(0,.93f,0),.45f,.43f,.12f,8);
                    for(int k=-1;k<=1;k++)m.Box(sky,k*.24f,1.17f,0,.105f,.37f,.26f);break;
                case CivicProp.Book:case CivicProp.Desk:case CivicProp.Wax:
                    m.Box(plank,0,.57f,0,1.09f,.69f,.63f);m.Box(brass,0,.94f,0,1.37f,.105f,.84f);
                    m.Box(station.kind==CivicProp.Wax?rust:cream,P(0,1.045f,0),P(.88f,.09f,.56f),Quaternion.Euler(8,-8,0));
                    for(int k=0;k<=i%3;k++)m.Box(copper,(k-1)*.19f,1.11f,0,.071f,.055f,.34f);break;
            }
            m.Bake(head,owned);station.pivot=head;
            m.Column(District==0?sky:leafLight,Vector3.zero,.145f,.045f,.27f,6);
            station.light=SupplyNode("Witness light",P(.54f,.34f,-.45f),m,root);
            stations[s,i]=station;
        }
        void ShowDistrictControls()
        {
            if(delivery)delivery.gameObject.SetActive(false);
            for(int s=0;s<3;s++)for(int i=0;i<stationCount[s];i++)
            {
                var item=stations[s,i];bool live=(localRule[s]&(1<<i))!=0;
                if(Set(Mechanism(s)))live=true;
                item.light.gameObject.SetActive(live);
                if(item.kind==CivicProp.Lever)item.pivot.localRotation=Quaternion.Euler(0,live?140:0,0);
            }
            if(District==1)for(int i=0;i<3;i++)ruleMarkers[i].gameObject.SetActive(((Set(4)?5:localRule[1])&(1<<i))!=0);
            if(District==2)
            {
                int litres=localRule[0];
                cisternSurface[0].localScale=P(1,.03f+(litres&3)*.24f,1);
                cisternSurface[1].localScale=P(1,.03f+((litres>>2)&7)*.24f,1);
            }
            if(District==0 && Set(4))foreach(var line in steamRails)line.enabled=false;
        }
    }
}
