using UnityEngine;

namespace ShifterGame
{
    public sealed partial class ShifterInk
    {
        static readonly Art[] weapons={Art.HammerBreak,Art.SunLance,Art.FrostBlade,Art.BriarHook,Art.ShadeRibbon};
        static Art Crest(EnemyWard ward) => ward==EnemyWard.Ember?Art.EmberSeal:ward==EnemyWard.Ore?Art.OreSeal:Art.UmbralSeal;
        internal static Color WardColor(EnemyWard ward) => ward==EnemyWard.Ember?new Color(1,.51f,.25f):
            ward==EnemyWard.Ore?new Color(.48f,1,.83f):new Color(.85f,.62f,1);

        void PrintWeaponContact(int form,Vector3 at,Vector3 direction,bool heavy)
        {
            var across=Vector3.Cross(Vector3.up,direction);
            if(across.sqrMagnitude<.01f)across=view.transform.right;
            float k=heavy?1.4f:1;
            Print(weapons[form],at+across*.16f,.46f,.99f*k,.22f,across,motion:across*.85f+Vector3.up*.2f,roll:17,delay:.045f);
            if(heavy)Print(weapons[form],at-across*.27f,.36f,.78f,.26f,-across,motion:-across*.93f,roll:27,delay:.075f);
        }

        void DrawLiveWards(float now)
        {
            foreach(var e in ShifterEnemy.Active)
            {
                if(!e || !e.Alive || e.WardLeft<=0 || (view.transform.position-e.Chest).sqrMagnitude>1500f)continue;
                float fraction=e.WardLeft/e.WardMaximum;
                float pulse=.97f+.03f*Mathf.Sin(now*4f+e.transform.position.z);
                var eye=-view.transform.forward;
                var tint=WardColor(e.Ward);
                tint.a=.44f+.26f*fraction;
                float size=(e.Role==EnemyRole.Warden?1.95f:1.65f)*pulse;
                Draw(new Mark { art=Art.WardMantle,point=e.Chest+eye*.46f,start=size,end=size,aspect=.96f,tint=tint,life=1 },0);
                float badge=.75f+.1f*fraction;
                Draw(new Mark { art=Crest(e.Ward),point=e.transform.position+Vector3.up*(e.Role==EnemyRole.Warden?2.72f:2.35f)+eye*.14f,
                    start=badge,end=badge,aspect=1,tint=Color.white,life=1 },0);
            }
        }

        internal void WardContact(EnemyWard ward,Vector3 point,Vector3 incoming,bool matched,bool broken)
        {
            Vector3 towardEye=view?-view.transform.forward:Vector3.back;
            Vector3 at=point+towardEye*.38f;
            var tint=WardColor(ward);
            Art counter=ward==EnemyWard.Ember?Art.FrostBlade:ward==EnemyWard.Ore?Art.HammerBreak:Art.SunLance;
            if(!matched)
            {
                Print(Art.WardMantle,at,.64f,1.50f,.25f,incoming,roll:12,spin:22,tint:tint);
                Print(Crest(ward),at+Vector3.up*.12f,.43f,.73f,.26f);
                Deflect(point,-incoming,ward==EnemyWard.Ember?2:1);
                return;
            }
            Print(counter,at,.62f,broken?2.12f:1.22f,broken?.36f:.28f,incoming,roll:-16,impactPlate:ward==EnemyWard.Ember?3:ward==EnemyWard.Ore?1:2);
            var side=view?view.transform.right:Vector3.right;
            for(int i=0;i<(broken?8:3);i++)
            {
                float angle=(i+.25f)*2.39996f;
                Vector3 v=(side*Mathf.Cos(angle)+Vector3.up*(.45f+Mathf.Sin(angle)))*((broken?3.9f:2f)+.16f*i);
                Print(ward==EnemyWard.Ember?Art.IceChip:ward==EnemyWard.Ore?Art.Flint:Art.ShadeRibbon,
                    at,.22f+(i%3)*.085f,.07f,.42f,v,v,spin:i%2==0?170:-210,gravity:6,tint:tint);
            }
            if(broken)Print(Art.WardMantle,at,1.2f,2.8f,.29f,roll:-24,spin:56,tint:tint);
        }

        internal void EnemyTell(EnemyRole role,Vector3 hand,Vector3 direction,bool release)
        {
            Art art=role==EnemyRole.Archer?Art.WarArrow:role==EnemyRole.Sapper?Art.ClayBreak:
                role==EnemyRole.Lancer?Art.SpearRush:role==EnemyRole.Warden?Art.HammerBreak:Art.SteelSweep;
            if(release)
                Print(art,hand+direction*.22f,.63f,role==EnemyRole.Warden?1.78f:1.20f,.21f,direction,motion:direction*1.25f,aspect:.83f);
            else
            {
                Print(art,hand,.65f,.34f,.38f,direction,roll:-9,tint:new Color(1,.82f,.72f,.85f));
                if(role==EnemyRole.Lancer || role==EnemyRole.Sapper)
                    Print(Art.Comet,hand+Vector3.up*.32f,.45f,.09f,.26f,Vector3.down,motion:Vector3.down*.7f,aspect:.44f);
            }
        }

        internal void FlaskBurst(Vector3 point)
        {
            Print(Art.ClayBreak,point+Vector3.up*.40f,1.05f,2.35f,.35f,impactPlate:6);
            Print(Art.Dust,point+Vector3.up*.14f,.85f,2.7f,.56f,motion:Vector3.up*.60f,tint:dust);
            for(int i=0;i<7;i++)
            {
                var v=Quaternion.Euler(0,i*51.4f,0)*Vector3.forward*(1.6f+i*.19f)+Vector3.up*(1.5f+i%3);
                Print(Art.ClayBreak,point,.37f,.13f,.56f,v,v,spin:i%2==0?140:-120,gravity:8);
            }
        }
    }
}
