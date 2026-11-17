using UnityEngine;

namespace ShiftGame
{
    /// <summary>Visible charge energy attached to the currently held weapon, with no gameplay state.</summary>
    public sealed class ShiftChargeEffects : MonoBehaviour
    {
        public bool Visible {get{return gameObject.activeSelf;}}
        Transform core;
        readonly Transform[] motes=new Transform[8];
        LineRenderer orbit,secondOrbit,bowstring;
        Material energy;
        Light glow;
        public void Initialize()
        {
            energy=ShiftVisual.Material(Color.white,true);
            core=ShiftVisual.Part("Concentrated energy",PrimitiveType.Sphere,transform,Vector3.zero,Vector3.one*.05f,Color.white,true).transform;
            core.GetComponent<Renderer>().sharedMaterial=energy;
            for(int i=0;i<motes.Length;i++)
            {
                motes[i]=ShiftVisual.Part("Charge mote",PrimitiveType.Sphere,transform,Vector3.zero,Vector3.one*.05f,Color.white,true).transform;
                motes[i].GetComponent<Renderer>().sharedMaterial=energy;
            }
            orbit=NewOrbit("Weapon energy ring");secondOrbit=NewOrbit("Crossing energy ring");
            bowstring=ShiftVisual.Line("Flora drawn bowstring",transform,Color.white,.028f);bowstring.positionCount=3;
            glow=gameObject.AddComponent<Light>();glow.type=LightType.Point;glow.range=2.2f;glow.shadows=LightShadows.None;
            Hide();
        }
        LineRenderer NewOrbit(string name)
        {
            var line=ShiftVisual.Line(name,transform,Color.white,.035f);line.useWorldSpace=false;line.loop=true;line.positionCount=40;
            for(int i=0;i<40;i++){float a=i/40f*Mathf.PI*2;line.SetPosition(i,new Vector3(Mathf.Cos(a),Mathf.Sin(a),0));}
            return line;
        }
        public void Show(float charge,Color color,HeroId hero,Transform weapon,Transform rightHand,Transform leftHand,Vector3 forward)
        {
            if(!weapon)return;
            if(!gameObject.activeSelf)gameObject.SetActive(true);
            float readyPulse=charge>=.999f?1+Mathf.Sin(Time.time*18)*.1f:1;
            transform.position=weapon.position+forward*.16f+Vector3.up*.12f;
            if(hero==HeroId.Tempo)transform.position+=forward*.2f+Vector3.up*.12f;
            transform.rotation=Quaternion.LookRotation(forward);
            Color bright=Color.Lerp(color,Color.white,charge>=.999f?.72f:.15f+charge*.28f);
            energy.color=bright;if(energy.HasProperty("_BaseColor"))energy.SetColor("_BaseColor",bright);
            float radius=Mathf.Lerp(.14f,.5f,charge)*readyPulse;
            orbit.transform.localScale=Vector3.one*radius;orbit.transform.localRotation=Quaternion.Euler(0,Time.time*80,Time.time*110);
            secondOrbit.transform.localScale=Vector3.one*radius*.85f;secondOrbit.transform.localRotation=Quaternion.Euler(80,Time.time*-120,0);
            orbit.startColor=orbit.endColor=secondOrbit.startColor=secondOrbit.endColor=bright;
            orbit.startWidth=orbit.endWidth=secondOrbit.startWidth=secondOrbit.endWidth=.025f+.045f*charge;
            core.localScale=Vector3.one*(.045f+charge*.16f)*readyPulse;
            for(int i=0;i<motes.Length;i++)
            {
                float a=Time.time*(3+charge*5)+i*Mathf.PI*2/motes.Length;
                float r=Mathf.Lerp(.65f,.3f,charge);
                motes[i].localPosition=new Vector3(Mathf.Cos(a)*r,Mathf.Sin(a*1.7f+i)*r*.65f,Mathf.Sin(a)*r);
                motes[i].localScale=Vector3.one*(.035f+.055f*charge)*readyPulse;
            }
            glow.color=color;glow.intensity=(.25f+charge*1.8f)*readyPulse;
            bowstring.enabled=hero==HeroId.Flora&&rightHand&&leftHand;
            if(bowstring.enabled)
            {
                Vector3 hand=rightHand.TransformPoint(new Vector3(0,-.42f,0));
                bowstring.SetPosition(0,hand+Vector3.up*.42f);
                bowstring.SetPosition(1,leftHand.TransformPoint(new Vector3(0,-.4f,0)));
                bowstring.SetPosition(2,hand-Vector3.up*.42f);
                bowstring.startColor=bowstring.endColor=bright;
            }
        }
        public void Hide(){if(gameObject.activeSelf)gameObject.SetActive(false);}
        void OnDestroy(){if(energy)Destroy(energy);}
    }
}
