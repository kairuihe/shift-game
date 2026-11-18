using System;
using UnityEngine;
namespace LostKingdom
{
    [Serializable] public sealed class EnemyTuning
    {
        public EnemyKind Kind;
        public float Health=85,Damage=14,Speed=2.2f,DetectionRange=10,Leash=13;
        public float Windup=.65f,Recovery=.7f;
        public EnemyTuning(EnemyKind kind,float health,float damage,float speed,float windup=.65f)
        {Kind=kind;Health=health;Damage=damage;Speed=speed;Windup=windup;Recovery=kind==EnemyKind.Armored?1.1f:.7f;if(kind==EnemyKind.Veylan){DetectionRange=18;Leash=20;}}
    }
    [CreateAssetMenu(menuName="Shifter/Kingdom Balance",fileName="KingdomBalance")]
    public sealed class KingdomBalance:ScriptableObject
    {
        [Header("Heroes — Stone, Halo, Iris, Flora, Trace")]
        public HeroTuning[] Heroes=HeroTuning.Defaults();
        [Header("Camera")]
        [Range(20,60)] public float CameraPitch=35;
        public float OrthographicSize=9.5f,CameraDistance=24,CameraFollowSpeed=10;
        [Range(0,1)] public float DefaultShake=.5f;
        [Header("Common movement and controls")]
        public float BaseSpeed=5.7f,JumpSpeed=8.4f,Gravity=23,ClimbSpeed=2.8f;
        public float ChargeThreshold=.25f,ShiftThreshold=.3f,ControlImmunity=1;
        [Header("Persistent abilities")]
        public float HaloLightDuration=10,HaloLightRadius=7,TracePhaseDuration=3,TracePhaseSpeed=1.5f;
        public float IrisBeamDamage=25,IrisBeamLength=5,IrisEnemyFreeze=1.5f;
        [Header("Enemies — all values are initial tuning")]
        public EnemyTuning[] Enemies={new EnemyTuning(EnemyKind.Chaser,85,14,2.8f),new EnemyTuning(EnemyKind.Ranger,75,14,2),new EnemyTuning(EnemyKind.Armored,170,22,1.7f,.85f),new EnemyTuning(EnemyKind.Charger,110,20,2.6f,1),new EnemyTuning(EnemyKind.Patrol,85,14,2),new EnemyTuning(EnemyKind.Thorn,65,14,0,.7f),new EnemyTuning(EnemyKind.Turret,100,14,0),new EnemyTuning(EnemyKind.Veylan,950,23,2.4f,1.1f)};
        static KingdomBalance cached;
        public static KingdomBalance Active
        {
            get {if(!cached){cached=Resources.Load<KingdomBalance>("KingdomBalance");if(!cached){cached=CreateInstance<KingdomBalance>();cached.hideFlags=HideFlags.DontSave;}}return cached;}
        }
        public EnemyTuning Enemy(EnemyKind kind){foreach(var e in Enemies)if(e!=null&&e.Kind==kind)return e;return new EnemyTuning(kind,85,14,2.2f);}
    }
}
