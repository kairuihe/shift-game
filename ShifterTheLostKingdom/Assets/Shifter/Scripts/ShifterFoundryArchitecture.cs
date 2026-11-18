using UnityEngine;

namespace ShifterGame
{
    public sealed partial class ShifterLevel
    {
        void BuildTrainingArchitecture()
        {
            // The original loading gate feeds a covered five-bay ironworks.
            Platform("Hammer press floor",-6.45f,6.45f,20.60f,34f,0);
            Platform("Illuminators gallery",-6.45f,6.45f,34f,47.50f,0);
            Platform("Frozen regulator pump room",-6.45f,6.45f,47.50f,61f,0);
            Platform("Seed loom approach",-6.45f,6.45f,61f,69f,0);
            Platform("Gardener's far landing",-6.45f,6.45f,72.18f,76f,0);
            Platform("Veiled watchhouse",-6.45f,6.45f,76f,90f,0);
            Platform("Furnace court",-8f,8f,90f,109f,0);
            foreach(float z in new[]{21.55f,34.9f,48.35f,61.9f,76.9f,90.9f})
            {
                Chevron(0,.021f,z,.88f,gold);
                Chevron(0,.022f,z+.39f,.65f,brass);
            }
            for(int i=0;i<5;i++) BuildBaySides(i,Threshold[i],Threshold[i+1]);
            PressDecor(); LanternDecor(); PumpDecor(); GraftingDecor(); WatchHouseDecor(); FurnaceCourt();
            // The eastern foundry feeds the canal through massive cast-iron pressure mains.
            for(int i=0;i<11;i++)
            {
                float z=20f+i*7.1f;
                masonry.Column(quay,new Vector3(9.6f,-2.1f,z),1.1f,.83f,1.8f,8);
                masonry.Box(ink,9.6f,-.10f,z,1.57f,.35f,.88f);
                for(int j=0;j<2;j++)
                {
                    float x=9.37f+j*.50f;
                    Pipe(x,.42f,z,x,.42f,z+7.1f,.21f,copper);
                    Pipe(x,.42f,z+.32f,x,.42f,z+.48f,.28f,brass);
                }
            }
        }
        void BuildBaySides(int i,float start,float end)
        {
            float mid=(start+end)*.5f;
            float len=end-start;
            // Solid sides guide the player; full walls are placed beyond the floor to preserve sightlines.
            foreach(int side in new[]{-1,1})
            {
                float x=side*6.46f;
                AddCollider(collision,"Foundry retaining wall",new Vector3(x,1.44f,mid),new Vector3(.43f,2.88f,len-.04f));
                masonry.Box(foundation,x,.36f,mid,.44f,.72f,len-.06f);
                masonry.Box(edge,x,.69f,mid,.52f,.13f,len-.10f);
                for(int bay=0;bay<3;bay++)
                {
                    float z=Mathf.Lerp(start+.35f,end-.35f,bay*.5f);
                    Pilaster(x,z,2.60f+(bay==1?.72f:0));
                    if(bay<2)
                    {
                        float reach=(len-.70f)*.5f;
                        FaceArcade(x+.23f*side,z+.14f,reach-.27f,side,i);
                        float ceiling=2.64f+(i%2)*.24f;
                        masonry.Beam(ink,new Vector3(x,ceiling,z+.27f),new Vector3(x,ceiling,z+reach-.20f),.22f,.27f);
                    }
                }
                // The lantern light lies on the inner face of each buttress.
                Beacon(x-side*.57f,start+1.52f,.66f);
                float drainage=side*5.57f;
                masonry.Box(ink,drainage,.007f,mid,.18f,.011f,len-1.05f);
                for(int j=1;j<len-1;j++) masonry.Box(brass,drainage,.021f,start+.60f+j,.20f,.018f,.043f);
            }
            var plate=new Vector3(-4.61f,.028f,start+.99f);
            masonry.Ring(brass,plate,.59f,.045f,20);
            Insignia(i,plate);
            if(i==1||i==4)
            {
                var rack=ModelIfPresent("PipeRack",new Vector3(5.88f,0,mid),new Vector3(0,-90,0),.88f);
                if(rack) AddCollider(collision,"Pipe cage",new Vector3(5.98f,.85f,mid),new Vector3(.85f,1.7f,2.94f));
            }
            ModelIfPresent("FoundryBanner",new Vector3(-6.12f,.75f,start+3.27f),new Vector3(0,90,0),.85f);
        }
        GameObject ModelIfPresent(string asset,Vector3 at,Vector3 angles,float scale)
        {
            return Resources.Load<GameObject>("Shifter/Models/"+asset) ? Model(asset,shell,at,angles,scale) : null;
        }
        void Pilaster(float x,float z,float h)
        {
            masonry.Box(foundation,x,.29f,z,.88f,.58f,.96f);
            masonry.Box(cut,x,.62f,z,.76f,.16f,.84f);
            masonry.Box(stoneC,x,h*.55f,z,.63f,h-.53f,.66f);
            masonry.Box(edge,x,h-.08f,z,.84f,.25f,.89f);
            foreach(float dy in new[]{.83f,h-.40f})
                masonry.Box(brass,x,dy,z,.70f,.083f,.75f);
            masonry.Box(ink,x,h+.12f,z,.97f,.16f,.99f);
        }
        void FaceArcade(float x,float z,float width,int side,int room)
        {
            const float baseHeight=1.15f;
            float radius=width*.48f;
            const int count=11;
            for(int j=0;j<count;j++)
            {
                float a=j*Mathf.PI/count,b=(j+1)*Mathf.PI/count;
                float cz=z+width*.5f;
                var p=new Vector3(x,baseHeight+Mathf.Sin(a)*1.52f,cz+Mathf.Cos(a)*radius);
                var q=new Vector3(x,baseHeight+Mathf.Sin(b)*1.52f,cz+Mathf.Cos(b)*radius);
                masonry.Beam(j==count/2?brass:j%2==0?edge:cut,p,q,.41f,.30f);
                if(j%2==0)
                {
                    var r=(p+q)*.5f+new Vector3(.16f*side,.55f,0);
                    masonry.Beam(ink,(p+q)*.5f,r,.075f,.075f);
                }
            }
            if(room==1||room==4)
            {
                for(int j=0;j<5;j++)
                    masonry.Box(oxide,x+.12f*side,1.55f,z+.6f+j*(width-1.2f)*.25f,.075f,1.68f,.065f);
            }
        }
        void Pipe(float x,float y,float z,float xx,float yy,float zz,float radius,Material shellMat)
        {
            Vector3 a=new Vector3(x,y,z), b=new Vector3(xx,yy,zz);
            var axis=(b-a).normalized;
            var side=Vector3.Cross(axis,Mathf.Abs(Vector3.Dot(axis,Vector3.up))>.97f?Vector3.forward:Vector3.up).normalized;
            var up=Vector3.Cross(axis,side).normalized;
            const int count=10;
            for(int j=0;j<count;j++)
            {
                float t0=2*Mathf.PI*j/count,t1=2*Mathf.PI*(j+1)/count;
                Vector3 r=(side*Mathf.Cos(t0)+up*Mathf.Sin(t0))*radius;
                Vector3 s=(side*Mathf.Cos(t1)+up*Mathf.Sin(t1))*radius;
                masonry.Quad(shellMat,a+r,a+s,b+s,b+r);
            }
        }
        void Insignia(int i,Vector3 centre)
        {
            int points=3+i;
            Vector3[] ring=new Vector3[points];
            for(int j=0;j<points;j++)
            {
                float a=(j*2f/points+.5f)*Mathf.PI;
                ring[j]=centre+new Vector3(Mathf.Cos(a),0,Mathf.Sin(a))*.41f;
            }
            for(int j=0;j<points;j++)masonry.Beam(ivory,ring[j],ring[(j+1)%points],.054f,.018f);
        }
        void PressDecor()
        {
            foreach(float dx in new[]{-1.03f,1.03f})
            {
                float x=WeightStart.x+dx;
                masonry.Box(ink,x,.014f,26.75f,.25f,.026f,5.20f);
                masonry.Box(brass,x,.045f,26.75f,.098f,.055f,5.20f);
                for(int i=0;i<7;i++)
                    masonry.Box(oxide,x,.040f,24.4f+i*.74f,.40f,.024f,.075f);
            }
            masonry.Box(copper,WeightEnd.x,.028f,WeightEnd.z,1.86f,.051f,1.78f);
            masonry.Ring(gold,WeightEnd+Vector3.up*.066f,.74f,.07f,20);
            ModelIfPresent("PumpStation",new Vector3(-5.52f,0,29.42f),new Vector3(0,90,0),.90f);
            Pilaster(5.60f,28.6f,3.25f);
            for(int j=0;j<3;j++)
            {
                float z=24.15f+j*2.71f;
                masonry.Beam(copper,new Vector3(6.24f,2.83f,z),new Vector3(4.93f,2.34f,z),.22f,.17f);
            }
        }
        void LanternDecor()
        {
            var plinth=new Vector3(2.7f,0,40.38f);
            masonry.Column(foundation,plinth,.88f,.79f,.24f,10);
            masonry.Column(cut,plinth+Vector3.up*.24f,.7f,.50f,.66f,10);
            masonry.Column(brass,plinth+Vector3.up*.90f,.59f,.59f,.09f,10);
            AddCollider(collision,"Illuminator pedestal",plinth+Vector3.up*.46f,new Vector3(1.13f,.92f,1.05f));
            masonry.Ring(gold,plinth+Vector3.up*.018f,1.48f,.04f,28);
            for(int j=0;j<4;j++)
            {
                float z=36.0f+j*2.78f;
                masonry.Column(copper,new Vector3(-6.03f,.68f,z),.18f,.12f,1.56f,7);
                masonry.Column(ember,new Vector3(-6.03f,2.25f,z),.17f,.12f,.40f,6);
            }
        }
        void PumpDecor()
        {
            var stand=new Vector3(3.25f,0,55.18f);
            masonry.Box(foundation,stand+Vector3.up*.77f,new Vector3(2.46f,1.54f,.63f),Quaternion.identity);
            masonry.Box(brass,stand+Vector3.up*1.54f,new Vector3(2.56f,.13f,.68f),Quaternion.identity);
            AddCollider(collision,"Regulator plinth",stand+Vector3.up*.77f,new Vector3(2.46f,1.54f,.63f));
            for(int i=0;i<3;i++)
            {
                float z=52.3f+i*.47f;
                Pipe(3.1f,.20f,z,6.25f,.20f,z,.10f,oxide);
                Pipe(4.7f,.20f,z,4.85f,.20f,z,.145f,brass);
            }
            ModelIfPresent("PumpStation",new Vector3(-5.83f,0,55.02f),new Vector3(0,90,0),1);
        }
        void GraftingDecor()
        {
            foreach(float x in new[]{-4.4f,4.4f})
            foreach(float z in new[]{67.1f,73.6f})
            {
                var root=new Vector3(x,0,z);
                masonry.Column(copper,root,.77f,.80f,.34f,8);
                masonry.Column(leaf,root+Vector3.up*.32f,.69f,.48f,.25f,8);
                for(int j=0;j<9;j++)
                {
                    float a=j*2.4f;
                    var shoot=root+new Vector3(Mathf.Sin(a)*.42f,.48f,Mathf.Cos(a)*.42f);
                    var tip=shoot+new Vector3(Mathf.Sin(a)*.26f,.48f+j%3*.12f,Mathf.Cos(a)*.26f);
                    masonry.Beam(leaf,shoot,tip,.07f,.07f);
                    masonry.Column(leafLight,tip-Vector3.up*.13f,.135f,.005f,.24f,4);
                }
            }
            foreach(float z in new[]{68.55f,72.54f})
            {
                masonry.Ring(leafLight,new Vector3(0,.024f,z),.71f,.067f,18);
                foreach(float x in new[]{-1.40f,1.40f})
                {
                    masonry.Column(copper,new Vector3(x,0,z),.22f,.17f,.52f,9);
                    masonry.Column(leafLight,new Vector3(x,.52f,z),.19f,.05f,.31f,6);
                }
            }
        }
        void WatchHouseDecor()
        {
            foreach(float x in new[]{-6.06f,6.06f})
            {
                Pilaster(x,82.7f,3.35f);
                masonry.Box(oxide,x,2.35f,82.56f,.72f,.64f,.45f);
                masonry.Box(foam,x,2.39f,82.27f,.23f,.26f,.13f);
            }
            for(int i=0;i<8;i++)
            {
                float x=-5.33f+i*1.5f;
                masonry.Box(oxide,x,.025f,81.93f,.81f,.036f,.095f);
                masonry.Box(foam,x,.032f,83.45f,.41f,.037f,.10f);
            }
        }
        void FurnaceCourt()
        {
            foreach(float s in new[]{-1f,1f})
            {
                for(int j=0;j<4;j++)
                {
                    float z=92.2f+j*4.3f;
                    Pilaster(s*7.56f,z,4.1f);
                    Parapet(s*7.7f,z+1.78f,.46f,3.32f,1.10f);
                    if(j%2==0)Beacon(s*6.95f,z+.27f,.95f);
                }
                Parapet(s*4.61f,98.17f,1.82f,.67f,.88f);
                ModelIfPresent("FoundryBanner",new Vector3(s*6.94f,1.05f,103.45f),new Vector3(0,s<0?90:-90,0),1.3f);
            }
            masonry.Ring(copper,new Vector3(0,.023f,97.9f),4.21f,.105f,48);
            masonry.Ring(brass,new Vector3(0,.031f,97.9f),3.88f,.042f,40);
            masonry.Ring(oxide,new Vector3(0,.022f,97.9f),1.67f,.075f,24);
            for(int i=0;i<5;i++)
            {
                float a=i*Mathf.PI*2/5;
                var d=new Vector3(Mathf.Sin(a),0,Mathf.Cos(a));
                var p=new Vector3(0,.038f,97.9f)+d*3.72f;
                masonry.Beam(gold,p,p+d*.65f,.14f,.03f);
            }
            Model("ForgeArch",shell,FinalExit+Vector3.forward*.35f,new Vector3(0,180,0),1.31f);
            foreach(float s in new[]{-1f,1f})
            {
                Beacon(s*3.30f,105.77f,1.24f);
                AddCollider(collision,"Furnace gate column",FinalExit+new Vector3(s*2.61f,2.05f,.35f),new Vector3(.78f,4.1f,1.12f));
            }
            for(int j=0;j<4;j++) Chevron(0,.032f,103.96f+j*.55f,.88f,gold);
        }
    }
}
