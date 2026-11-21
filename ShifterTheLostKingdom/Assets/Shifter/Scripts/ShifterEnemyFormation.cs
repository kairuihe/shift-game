using UnityEngine;

namespace ShifterGame
{
    public sealed partial class ShifterEnemy
    {
        void CallSquad()
        {
            foreach(var ally in active)
            {
                if(ally==this || !ally.Alive || ally.transform.parent!=transform.parent)continue;
                if((ally.home-home).sqrMagnitude>77f || !LineOfSight(ally.Chest))continue;
                ally.rememberUntil=Mathf.Max(ally.rememberUntil,Time.time+2.6f);
            }
        }

        bool AllyInLane(Vector3 facing,float distance)
        {
            foreach(var ally in active)
            {
                if(ally==this || !ally.Alive || ally.transform.parent!=transform.parent)continue;
                var offset=Vector3.ProjectOnPlane(ally.Chest-Chest,Vector3.up);
                float ahead=Vector3.Dot(offset,facing);
                if(ahead<.4f || ahead>distance-.38f)continue;
                if((offset-facing*ahead).sqrMagnitude<.68f*.68f)return true;
            }
            return false;
        }

        bool CanStep(Vector3 dir)
        {
            return SafeFloor(dir) && ShifterCombat.StaticReach(Chest,dir,.85f)>.70f;
        }

        Vector3 ApproachLane(Vector3 facing,float distance)
        {
            if(Role==EnemyRole.Bulwark && distance>2.8f)
            {
                foreach(var ally in active)
                {
                    if(!ally.Alive || !ally.IsRanged || !ally.Winding || ally.transform.parent!=transform.parent)continue;
                    if((ally.Chest-Chest).sqrMagnitude>20f)continue;
                    var lane=Vector3.ProjectOnPlane(player.transform.position-ally.transform.position,Vector3.up).normalized;
                    var post=ally.transform.position+lane*1.65f+Vector3.Cross(Vector3.up,lane)*(home.x<0?-.83f:.83f);
                    var correction=Vector3.ProjectOnPlane(post-transform.position,Vector3.up);
                    if(correction.sqrMagnitude<.20f)return Vector3.zero;
                    if(CanStep(correction.normalized))return correction.normalized;
                }
            }
            if(distance<2.4f || distance>8 || (Role!=EnemyRole.Guard && Role!=EnemyRole.Lancer))return facing;
            if(!AllyInLane(facing,distance))return facing;
            var side=Vector3.Cross(Vector3.up,facing)*(home.x<0?-1:1);
            var flank=(facing*.58f+side).normalized;
            if(CanStep(flank))return flank;
            flank=(facing*.58f-side).normalized;
            return CanStep(flank)?flank:facing;
        }

        Vector3 RangedFootwork(Vector3 facing,float distance,bool screened)
        {
            float inner=Role==EnemyRole.Sapper?4.2f:3.4f;
            float outer=Role==EnemyRole.Sapper?7.7f:8.6f;
            Vector3 side=Vector3.Cross(Vector3.up,facing)*(home.x<0?-1:1);
            Vector3 step;
            if(screened)step=side;
            else if(distance<inner)step=(-facing+side*.27f).normalized;
            else if(distance>outer)step=facing;
            else return Vector3.zero;
            Vector3 fromPost=Vector3.ProjectOnPlane(transform.position-home,Vector3.up);
            if(fromPost.sqrMagnitude>11f && Vector3.Dot(step,fromPost)>0)
                step=screened?-side:(home-transform.position).normalized;
            if(!CanStep(step))step=-side;
            return CanStep(step)?step*(screened?1.77f:1.38f):Vector3.zero;
        }
    }
}
