using System;
using UnityEngine;

namespace ShifterGame
{
    // A small horizontal two-bone correction during stance. Retain the authored heel roll,
    // toe-off and swing height. The gameplay controller remains the sole source of movement.
    internal sealed class ShifterFootPlant
    {
        readonly Transform thigh, shin, foot;
        readonly float upper, lower;
        Vector3 anchor;
        bool planted;
        float lastPhase;
        internal float Length => upper+lower;

        internal ShifterFootPlant(Transform[] bones,string side)
        {
            thigh=Array.Find(bones,b=>b.name=="Thigh"+side);
            shin=Array.Find(bones,b=>b.name=="Shin"+side);
            foot=Array.Find(bones,b=>b.name=="Foot"+side);
            if (!thigh || !shin || !foot) return;
            upper=Vector3.Distance(thigh.position,shin.position);
            lower=Vector3.Distance(shin.position,foot.position);
        }
        internal void Release() => planted=false;
        internal void Apply(float phase,float contact,float gain)
        {
            if (Length<.001f) return;
            if (phase>=contact) { planted=false; return; }
            Vector3 ankle=foot.position;
            if (!planted || phase<lastPhase) { anchor=ankle; planted=true; }
            lastPhase=phase;
            Vector3 correction=Vector3.ProjectOnPlane(anchor-ankle,Vector3.up);
            if (correction.sqrMagnitude<.0000001f) return;
            float part=phase/contact;
            float blend=Mathf.SmoothStep(0,1,Mathf.Min(part/.16f,(1-part)/.18f))*gain;
            Vector3 goal=ankle+Vector3.ClampMagnitude(correction,Length*.23f)*blend;
            Vector3 origin=thigh.position;
            Vector3 axis=(goal-origin).normalized;
            Vector3 bend=Vector3.ProjectOnPlane(shin.position-origin,axis);
            if (bend.sqrMagnitude<.000001f) return;
            float reach=Mathf.Clamp((goal-origin).magnitude,Mathf.Abs(upper-lower)+.001f,Length-.001f);
            float along=(upper*upper+reach*reach-lower*lower)/(2*reach);
            Vector3 knee=origin+axis*along+bend.normalized*Mathf.Sqrt(Mathf.Max(0,upper*upper-along*along));
            Quaternion roll=foot.rotation;
            thigh.rotation=Quaternion.FromToRotation(shin.position-origin,knee-origin)*thigh.rotation;
            shin.rotation=Quaternion.FromToRotation(foot.position-shin.position,origin+axis*reach-shin.position)*shin.rotation;
            foot.rotation=roll;
        }
    }
}
