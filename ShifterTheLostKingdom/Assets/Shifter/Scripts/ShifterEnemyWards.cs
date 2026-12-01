using UnityEngine;

namespace ShifterGame
{
    public enum EnemyWard { None, Ember, Ore, Umbral }

    public sealed partial class ShifterEnemy
    {
        public EnemyWard Ward { get; private set; }
        public float WardLeft { get; private set; }
        public float WardMaximum { get; private set; }
        public int WardCounterForm => Ward==EnemyWard.Ember?2:Ward==EnemyWard.Ore?0:Ward==EnemyWard.Umbral?1:-1;
        public string WardName => Ward==EnemyWard.Ember?"Fire Ward":Ward==EnemyWard.Ore?"Ore Ward":Ward==EnemyWard.Umbral?"Shadow Ward":"";
        float wardOpenedUntil, nextWardPing;
        static ShifterSession hintSession;
        static int shownHints;

        // Explicit encounter configurations override the fixed assignments in the first three chapters.
        public static ShifterEnemy Spawn(Vector3 feet,EnemyRole role,Transform parent,EnemyWard ward)
        {
            var go=new GameObject(RoleName(role));
            go.transform.SetParent(parent,true);go.transform.position=feet;
            var enemy=go.AddComponent<ShifterEnemy>();
            enemy.Setup(role);enemy.SetWard(ward);
            return enemy;
        }

        static EnemyWard EncounterWard(string scene,EnemyRole role,Vector3 p)
        {
            if(scene==ShifterSession.CampaignScene)
            {
                if(role==EnemyRole.Sapper)return EnemyWard.Ember;
                if(role==EnemyRole.Bulwark && p.z>25)return EnemyWard.Ore;
                if(role==EnemyRole.Archer && p.z>45)return EnemyWard.Umbral;
            }
            else if(scene=="MistHarbor")
            {
                if(role==EnemyRole.Guard||role==EnemyRole.Sapper)return EnemyWard.Ember;
                if(role==EnemyRole.Warden)return EnemyWard.Ore;
                if(role==EnemyRole.Archer && p.z>45)return EnemyWard.Umbral;
            }
            else if(scene=="BlackCrownObservatory")
            {
                if(role==EnemyRole.Sapper)return EnemyWard.Ember;
                if(role==EnemyRole.Bulwark)return EnemyWard.Ore;
                if(role==EnemyRole.Warden)return EnemyWard.Umbral;
            }
            return EnemyWard.None;
        }

        public void SetWard(EnemyWard ward)
        {
            Ward=ward;
            WardMaximum=ward==EnemyWard.Ember?42f:ward==EnemyWard.Ore?82f:ward==EnemyWard.Umbral?36f:0f;
            WardLeft=WardMaximum;wardOpenedUntil=nextWardPing=0;
            if(healthFront)ShifterCombat.Tint(healthFront,WardLeft>0?ShifterInk.WardColor(ward):new Color(1f,.67f,.3f));
            if(WardLeft>0)ShifterInk.InScene();
        }

        bool StrikeWard(float damage,int form,Vector3 incoming,Vector3 contact,bool heavy,bool skill)
        {
            bool matched=form==WardCounterForm;
            if(matched)
                WardLeft=Mathf.Max(0,WardLeft-damage*(skill?2.1f:heavy?1.7f:1f));
            bool broken=WardLeft<=0;
            rememberUntil=Time.time+3;
            if(matched || Time.time>=nextWardPing)
            {
                ShifterInk.InScene()?.WardContact(Ward,contact,incoming,matched,broken);
                Session?.Cue(broken?"ward-break":matched?"ward-crack":"ward-glance",contact);
                nextWardPing=Time.time+.22f;
            }
            if(hintSession!=Session){hintSession=Session;shownHints=0;}
            int flag=1<<(int)Ward;
            if(!matched && (shownHints&flag)==0 && form>=0)
            {
                shownHints|=flag;
                Session?.Notice(Ward==EnemyWard.Ember?"Fire Ward · Iris can crack it with her ice blade or Frost Jet.":
                    Ward==EnemyWard.Ore?"Ore Ward · Stone's hammer shatters the mineral veins.":"Shadow Ward · Halo's light bolts and Guiding Light dispel the shadow.");
            }
            if(broken)
            {
                if(healthFront)ShifterCombat.Tint(healthFront,new Color(1f,.67f,.3f));
                wardOpenedUntil=Time.time+1.42f;
                Control(0,0,0,.63f);CancelWindup();lungeRemaining=0;
                knockback=Vector3.ProjectOnPlane(incoming,Vector3.up).normalized*2.5f;
                pose?.Play("Hurt",true);damageFeedback=Time.time+.32f;
            }
            if(matched && !skill)Session?.Level?.RecordWeaponHit(form,this);
            return matched;
        }
    }
}
