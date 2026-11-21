using System.Collections.Generic;
using UnityEngine;

namespace ShifterGame
{
    public enum EnemyRole { Guard, Archer, Bulwark, Lancer, Sapper, Warden }

    public sealed partial class ShifterEnemy
    {
        const float JarRadius = 1.85f;
        readonly List<Object> equipmentAssets = new List<Object>();
        float guardOpenUntil, beganWindup, lungeRemaining;
        Vector3 mortarTarget;
        Material jarClay, jarBand;
        bool IsRanged => Archer || Role==EnemyRole.Sapper;
        float SwingAngle => Role==EnemyRole.Warden ? 124f : Role==EnemyRole.Bulwark ? 100f : 88f;

        static string RoleName(EnemyRole role)
        {
            switch (role)
            {
                case EnemyRole.Archer: return "Watchtower archer";
                case EnemyRole.Bulwark: return "Royal pavise bearer";
                case EnemyRole.Lancer: return "Chainwatch lancer";
                case EnemyRole.Sapper: return "Cistern bombardier";
                case EnemyRole.Warden: return "Keeper of the Floodgate";
                default: return "Repairworks guard";
            }
        }

        void ConfigureTactics(GameObject model)
        {
            switch (Role)
            {
                case EnemyRole.Bulwark:
                    Maximum=142; guardDamage=19; guardSpeed=1.8f; guardReach=2.05f; attackWindup=.9f;
                    intentColor=new Color(1f,.68f,.18f);
                    break;
                case EnemyRole.Lancer:
                    Maximum=98; guardDamage=20; guardSpeed=2.65f; guardReach=4.65f; attackWindup=.94f;
                    intentColor=new Color(.96f,.28f,.48f);
                    break;
                case EnemyRole.Sapper:
                    Maximum=76; guardDamage=22; attackWindup=.92f;
                    intentColor=new Color(1f,.42f,.12f);
                    break;
                case EnemyRole.Warden:
                    Maximum=365; guardDamage=22; guardSpeed=2.48f; guardReach=2.55f; attackWindup=.76f;
                    if(model) model.transform.localScale*=1.23f;
                    Body.height=1.95f;Body.center=Vector3.up*.975f;Body.radius=.44f;
                    break;
                default: return;
            }
            if(model) Equip(model);
        }

        bool CanCoordinateAttack()
        {
            if(!Session.IsCampaign) return true;
            int winding=0;
            foreach(var ally in active)
            {
                if(ally==this || !ally.Alive || ally.transform.parent!=transform.parent ||
                    !ally.Winding || (ally.transform.position-transform.position).sqrMagnitude>81) continue;
                if(Time.time-ally.beganWindup<.26f) return false;
                if(++winding>=2) return false;
            }
            return true;
        }

        float GuardDamage(float amount,int form,Vector3 incoming,bool heavy,bool skill)
        {
            if(Role!=EnemyRole.Bulwark || form<0 || Frozen || Time.time<stunUntil || Time.time<guardOpenUntil)
                return amount;
            Vector3 approach=Vector3.ProjectOnPlane(-incoming,Vector3.up);
            if(approach.sqrMagnitude<.0001f || Vector3.Dot(transform.forward,approach.normalized)<.44f) return amount;
            if(heavy)
            {
                guardOpenUntil=Time.time+2.1f;
                Control(0,0,0,.45f);
                Session?.Cue("lock",Chest);
                return amount;
            }
            if(skill) return amount;
            ShifterInk.InScene()?.Deflect(Chest+approach.normalized*.4f,approach.normalized,0);
            return amount*.42f;
        }

        void DrawLanceLane()
        {
            Vector3 a=transform.position+Vector3.up*.08f;
            float len=ShifterCombat.StaticReach(Chest,attackDir,guardReach+.25f);
            Vector3 b=a+attackDir*len;
            Vector3 edge=Vector3.Cross(Vector3.up,attackDir)*.53f;
            warning.positionCount=5; warning.SetPosition(0,a-edge); warning.SetPosition(1,b-edge);
            warning.SetPosition(2,b+edge); warning.SetPosition(3,a+edge); warning.SetPosition(4,a-edge);
        }

        bool ReleaseTacticalAttack()
        {
            if(Role==EnemyRole.Lancer)
            {
                recoverUntil=Time.time+1.65f;
                if(Time.time>=rootUntil) lungeRemaining=ShifterCombat.StaticReach(Chest,attackDir,guardReach+.2f);
                Session.Cue("swing",Chest); return true;
            }
            if(Role!=EnemyRole.Sapper) return false;
            recoverUntil=Time.time+3.15f;
            ShifterCinderJar.Launch(this,Chest+Vector3.up*.45f,mortarTarget,JarRadius,guardDamage,jarClay,jarBand);
            Session.Cue("shot",Chest);return true;
        }

        Vector3 Lunge(float dt)
        {
            float step=Mathf.Min(lungeRemaining,dt*8.2f);
            if(step<=0 || Time.time<rootUntil || !SafeFloor(attackDir) || ShifterCombat.StaticReach(Chest,attackDir,step+.25f)<step+.20f)
            { lungeRemaining=0;return Vector3.zero; }
            lungeRemaining-=step;
            Vector3 offset=player.transform.position-transform.position;
            Vector3 flat=Vector3.ProjectOnPlane(offset,Vector3.up);
            float projected=Vector3.Dot(flat,attackDir);
            if(Mathf.Abs(offset.y)<1.25f && projected>=-.12f && projected<step+1.02f &&
                (flat-attackDir*projected).sqrMagnitude<.57f*.57f && LineOfSight(player.transform.position+Vector3.up*.8f))
            {
                player.TakeDamage(guardDamage,attackDir);lungeRemaining=0;
            }
            return attackDir*(step/dt);
        }

        // The FBX rigs use Blender bone axes. Author the gear upright in actor space
        // then reparent preserving the rest transform so it follows the animated hand.
        Transform Mount(GameObject model,string socket,string label,Vector3 offset)
        {
            Transform joint=model.transform;
            foreach(var t in model.GetComponentsInChildren<Transform>(true))
                if(t.name==socket) {joint=t;break;}
            var mount=new GameObject(label).transform;
            mount.position=joint.position+transform.TransformVector(offset);
            mount.rotation=transform.rotation;
            mount.SetParent(joint,true);
            return mount;
        }

        Material Tone(string name,Color color)
        {
            var shader=Shader.Find("Shifter/Etched Surface") ?? Shader.Find("Universal Render Pipeline/Lit");
            var material=new Material(shader){name=name};
            material.SetColor("_BaseColor",color);
            equipmentAssets.Add(material);
            return material;
        }

        void Equip(GameObject model)
        {
            Color livery=Role==EnemyRole.Bulwark ? new Color(.11f,.36f,.46f) :
                Role==EnemyRole.Lancer ? new Color(.49f,.18f,.33f) :
                Role==EnemyRole.Sapper ? new Color(.76f,.40f,.13f) : new Color(.44f,.13f,.12f);
            var dye=new MaterialPropertyBlock();
            dye.SetColor("_BaseColor",livery);dye.SetColor("_Color",livery);
            foreach(var skin in model.GetComponentsInChildren<SkinnedMeshRenderer>(true))
            {
                var materials=skin.sharedMaterials;
                for(int i=0;i<materials.Length;i++)
                {
                    var mat=materials[i];
                    if(mat && (mat.name=="SLK_Crimson" || mat.name=="SLK_DeepRed" || mat.name=="SLK_Umber"))
                        skin.SetPropertyBlock(dye,i);
                }
            }
            var iron=Tone("Blue gunmetal",new Color(.16f,.25f,.32f));
            var gold=Tone("Weathered brass",new Color(.91f,.63f,.23f));
            var red=Tone("Signal vermilion",new Color(.74f,.19f,.11f));
            var m=new ShifterMasonry();
            if(Role==EnemyRole.Bulwark)
            {
                var mount=Mount(model,"HandL","Riveted kite pavise",new Vector3(0,.12f,.26f));
                // A ridged, tapering kite with an elevated spine and a chevron.
                var top=new Vector3(0,.79f,.08f); var bottom=new Vector3(0,-.65f,.06f);
                var ridge=new Vector3(0,.07f,.23f);
                foreach(int side in new[]{-1,1})
                {
                    var shoulder=new Vector3(side*.44f,.63f,0);var heel=new Vector3(side*.36f,-.27f,0);
                    m.Quad(iron,top,shoulder,heel,ridge);m.Triangle(iron,ridge,heel,bottom);
                    m.Quad(iron,top,ridge,heel,shoulder);m.Triangle(iron,ridge,bottom,heel);
                    m.Beam(gold,top,shoulder,.055f,.055f);m.Beam(gold,shoulder,heel,.055f,.055f);
                    m.Beam(gold,heel,bottom,.055f,.055f);
                    m.Beam(gold,ridge+Vector3.up*.21f,new Vector3(side*.34f,.05f,.083f),.07f,.07f);
                }
                m.Beam(gold,top,bottom,.065f,.085f);m.Bake(mount,equipmentAssets);
            }
            else if(Role==EnemyRole.Lancer)
            {
                HideWeapon(model);
                var mount=Mount(model,"HandR","Chainwatch pennoned lance",Vector3.zero);
                mount.Rotate(34,0,-16,Space.Self);
                m.Column(iron,Vector3.down*.78f,.047f,.036f,2.12f,8);
                m.Column(gold,Vector3.up*1.32f,.13f,.012f,.40f,5);
                m.Beam(gold,Vector3.up*1.28f+Vector3.left*.15f,Vector3.up*1.28f+Vector3.right*.15f,.07f,.07f);
                var a=new Vector3(0,1.20f,0); var b=new Vector3(.38f,.96f,0);var c=new Vector3(.30f,.70f,0);var d=new Vector3(0,.90f,0);
                m.Quad(red,a,b,c,d);m.Quad(red,d,c,b,a);m.Bake(mount,equipmentAssets);
            }
            else if(Role==EnemyRole.Sapper)
            {
                HideWeapon(model);
                jarClay=red;jarBand=gold;
                var pack=Mount(model,"Spine","Paired pyre flasks",new Vector3(0,-.14f,-.30f));
                foreach(int side in new[]{-1,1})
                    ShifterCinderJar.Jar(m,new Vector3(side*.20f,0,0),red,gold,.23f);
                m.Beam(iron,new Vector3(-.32f,.12f,.08f),new Vector3(.32f,.12f,.08f),.09f,.09f);
                m.Bake(pack,equipmentAssets);
                var hand=Mount(model,"HandR","Hand mortar",Vector3.zero);
                ShifterCinderJar.Jar(m,Vector3.down*.15f,red,gold,.19f);m.Bake(hand,equipmentAssets);
            }
            else
            {
                var cap=Mount(model,"Head","Cistern crown",Vector3.up*.35f);
                m.Column(gold,Vector3.zero,.29f,.30f,.12f,8);
                for(int i=0;i<5;i++)
                {
                    var rim=Quaternion.Euler(0,72*i,0)*Vector3.forward*.245f;
                    m.Column(gold,rim+Vector3.up*.1f,.085f,.02f,i==0?.33f:.22f,4);
                }
                m.Bake(cap,equipmentAssets);
            }
        }

        static void HideWeapon(GameObject model)
        {
            foreach(var r in model.GetComponentsInChildren<SkinnedMeshRenderer>(true))
                if(r.name=="WeaponMesh") r.enabled=false;
        }

        void OnDestroy()
        {
            foreach(var item in equipmentAssets) if(item) Destroy(item);
        }
    }
}
