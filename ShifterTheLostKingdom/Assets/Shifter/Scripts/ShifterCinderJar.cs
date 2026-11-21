using System.Collections.Generic;
using UnityEngine;

namespace ShifterGame
{
    internal sealed class ShifterCinderJar : MonoBehaviour
    {
        readonly List<Object> assets=new List<Object>();
        ShifterEnemy thrower;
        Transform vessel;
        LineRenderer footprint;
        Vector3 from, landing;
        float radius,damage,age,flight,fuse;
        bool landed;

        internal static void Launch(ShifterEnemy owner,Vector3 from,Vector3 into,float radius,float damage,Material clay,Material band)
        {
            var origin=new GameObject("Cinder flask and fuse").transform;
            origin.SetParent(owner.transform.parent,false);
            var jar=origin.gameObject.AddComponent<ShifterCinderJar>();
            jar.thrower=owner;jar.from=from;jar.landing=into+Vector3.up*.06f;jar.radius=radius;jar.damage=damage;
            jar.vessel=new GameObject("Spinning jar").transform;
            jar.vessel.SetParent(origin,false);jar.vessel.position=from;
            var shape=new ShifterMasonry();
            Jar(shape,Vector3.down*.14f,clay,band,.14f);
            shape.Bake(jar.vessel,jar.assets);
            jar.footprint=ShifterCombat.NewLine("Jar impact ring",origin,.09f,new Color(1,.43f,.16f));
            ShifterCombat.Circle(jar.footprint,jar.landing,jar.radius);
            jar.flight=Mathf.Clamp(Vector3.Distance(from,into)/10,.55f,1.1f);
        }

        internal static void Jar(ShifterMasonry m,Vector3 bottom,Material clay,Material band,float width)
        {
            m.Column(clay,bottom,width*.60f,width,width*.65f,9);
            m.Column(clay,bottom+Vector3.up*width*.65f,width,width*.92f,width*.92f,9);
            m.Column(band,bottom+Vector3.up*width*.93f,width*1.01f,width*.99f,width*.22f,9);
            m.Column(clay,bottom+Vector3.up*width*1.57f,width*.92f,width*.41f,width*.55f,9);
            m.Column(band,bottom+Vector3.up*width*2.10f,width*.42f,width*.44f,width*.32f,9);
            var rim=bottom+Vector3.up*width*2.4f;
            m.Beam(band,rim,rim+new Vector3(.46f,.56f,0)*width,width*.15f,width*.15f);
        }

        void Update()
        {
            if(!thrower || !thrower.isActiveAndEnabled){ Destroy(gameObject);return; }
            var game=ShifterSession.I;
            if(!game || !game.Playing) return;
            if(!landed)
            {
                age+=Time.deltaTime;
                float t=Mathf.Clamp01(age/flight);
                Vector3 next=Vector3.Lerp(from,landing,t)+Vector3.up*(2.7f*4*t*(1-t));
                Vector3 step=next-vessel.position;
                float distance=step.magnitude;
                float available=ShifterCombat.StaticReach(vessel.position,step.normalized,distance);
                bool hitStone=available<distance-.025f;
                vessel.position=hitStone?vessel.position+step.normalized*available:next;
                vessel.Rotate(0,0,240*Time.deltaTime,Space.Self);
                if(t<1 && !hitStone) return;
                landing=vessel.position;
                if(ShifterCombat.Ground(landing+Vector3.up*.2f,7,out Vector3 floor)) landing=floor+Vector3.up*.055f;
                vessel.position=landing+Vector3.up*.13f;
                ShifterCombat.Circle(footprint,landing,radius);
                landed=true;
            }
            fuse+=Time.deltaTime;
            footprint.widthMultiplier=.07f+.10f*Mathf.Abs(Mathf.Sin(fuse*23));
            if(fuse<.36f)return;
            var p=game.Player;
            if(p)
            {
                var delta=p.transform.position-landing;
                var radial=Vector3.ProjectOnPlane(delta,Vector3.up);
                var ray=p.transform.position+Vector3.up*.75f-(landing+Vector3.up*.45f);
                if(radial.sqrMagnitude<radius*radius && Mathf.Abs(delta.y)<1.15f &&
                   ShifterCombat.StaticReach(landing+Vector3.up*.45f,ray.normalized,ray.magnitude)>=ray.magnitude-.1f)
                    p.TakeDamage(damage,radial.normalized);
            }
            ShifterCombat.Flash(transform.parent,landing,radius,new Color(1,.42f,.12f),.31f);
            ShifterInk.InScene()?.Contact(0,landing+Vector3.up*.22f,Vector3.up,true);
            game.Cue("impact-rock",landing);
            Destroy(gameObject);
        }
        void OnDestroy(){foreach(var mesh in assets) if(mesh) Destroy(mesh);}
    }
}
