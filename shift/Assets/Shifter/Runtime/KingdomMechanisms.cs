using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace LostKingdom
{
    // Authored mechanisms share stable save identifiers; transient motion never enters a save.
    public abstract class KingdomDevice : MonoBehaviour
    {
        public string Id, LabelEn, LabelZh;
        public float Range=2.5f;
        public bool Available=true;
        protected GameRoot Game=>GameRoot.Instance;
        public virtual bool Activate(int hero,Vector3 position,Vector3 aim){return false;}
        public virtual bool Interact(){return false;}
        public virtual string Prompt=>Game.T(LabelEn,LabelZh);
        public virtual float Distance(Vector3 p)=>Vector3.Distance(p,transform.position);
        protected void Tell(string en,string zh){Game.Notify(en,zh);}
    }

    public sealed class KingdomNote : KingdomDevice
    {
        public string TextEn,TextZh;
        public bool Hidden, Rescue;
        public Action OnRead;
        public override string Prompt=>Hidden&&Game.Player.LightRemaining<=0?Game.T("F · Faded inscription — needs light","F · 褪色刻文——需要照明"):base.Prompt;
        public override bool Interact()
        {
            if(Hidden&&Game.Player.LightRemaining<=0){Tell("The erased ink is invisible. Bring Halo's guiding light.","被擦去的墨迹无法辨认。用 Halo 的引路之光照明。");return true;}
            if(Hidden&&!KingdomWorld.ClearSight(Game.Player.transform.position+Vector3.up,transform.position+Vector3.up)){Tell("A wall blocks the light.","墙壁阻挡了光线。");return true;}
            Game.AddJournal(Id,TextEn,TextZh);Game.Notify(TextEn,TextZh,9);
            if(!Game.HasFlag(Id)){Game.SetFlag(Id);if(Rescue){Game.AddCoins(45,Id+".reward");Game.SetFlag("rescue."+Id);}}
            OnRead?.Invoke();return true;
        }
    }
    public sealed class KingdomSwitch : KingdomDevice
    {
        public Action Action;
        public Func<bool> Enabled;
        public override bool Interact()
        {
            if(Enabled!=null&&!Enabled()){Tell("The line has no power yet. Follow its source.","线路尚未供能。沿线路寻找源头。");return true;}
            Action?.Invoke();return true;
        }
    }
    public sealed class KingdomExit : KingdomDevice
    {
        public Func<bool> Unlocked;
        public override bool Interact()
        {
            if(Unlocked!=null&&!Unlocked()){Tell("The route is still sealed. Check the current objective or journal hints.","路线仍封闭。查看当前目标或日志中的提示。");return true;}
            Game.AdvanceChapter();return true;
        }
    }
    public sealed class KingdomCoin : KingdomDevice
    {
        public int Amount=10;
        public override bool Interact(){Game.AddCoins(Amount,Id);gameObject.SetActive(false);return true;}
        void Update(){transform.Rotate(0,70*Time.deltaTime,0);}
    }
    public sealed class PhaseBarrier : MonoBehaviour { }

    public sealed class KingdomGate : MonoBehaviour
    {
        public string Flag;
        public Func<bool> Condition;
        Vector3 home;
        bool open;
        void Start(){if(!open)home=transform.position;}
        void Update()
        {
            bool ready=GameRoot.Instance.HasFlag(Flag)||(Condition!=null&&Condition());
            if(ready&&!open){open=true;GameRoot.Instance.SetFlag(Flag);foreach(var c in GetComponentsInChildren<Collider>())c.enabled=false;}
            if(open)transform.position=Vector3.MoveTowards(transform.position,home-Vector3.up*4,Time.deltaTime*4);
        }
        public void RestoreOpen(){open=true;home=transform.position;transform.position-=Vector3.up*4;foreach(var c in GetComponentsInChildren<Collider>())c.enabled=false;}
    }
    public sealed class KingdomRotor : KingdomDevice
    {
        public float Angle,Speed=34,TargetAngle=0,Window=28,FreezeRemaining;
        public Transform Wheel,Pointer;
        public bool Frozen=>FreezeRemaining>0;
        public bool Aligned=>Mathf.Abs(Mathf.DeltaAngle(Angle,TargetAngle))<Window;
        public static KingdomRotor FrozenTarget;
        public override string Prompt=>Game.T("E Iris · Stabilize dial  /  F · Quarter turn  [", "E Iris · 固定转盘 / F · 旋转四分之一圈 [")+(Aligned?Game.T("ALIGNED","已对准"):Game.T("turning","转动中"))+"]";
        void Update()
        {
            if(Time.timeScale==0)return;
            if(FreezeRemaining>0)FreezeRemaining=Mathf.Max(0,FreezeRemaining-Time.deltaTime);
            else Angle=Mathf.Repeat(Angle+Speed*Time.deltaTime,360);
            if(Wheel)Wheel.localRotation=Quaternion.Euler(0,0,Angle);
            if(Pointer)Pointer.localRotation=Quaternion.Euler(0,Angle,0);
        }
        public override bool Activate(int hero,Vector3 position,Vector3 aim)
        {
            if(hero!=2)return false;
            if(FrozenTarget&&FrozenTarget!=this)FrozenTarget.FreezeRemaining=0;
            FreezeRemaining=4;FrozenTarget=this;KingdomAudio.Play("mechanism_freeze",transform.position,2);
            Tell(Aligned?"Dial aligned and frozen. The latch can now hold it.":"Dial frozen off the mark. Release or turn it to the engraved notch.",Aligned?"转盘已对准并冻结，锁扣现在可保持位置。":"转盘冻结在标记外。解冻或转向刻出的凹口。");return true;
        }
        public override bool Interact(){Angle=Mathf.Repeat(Angle+90,360);Tell("Dial advanced a quarter turn. Match the split line to its fixed notch.","转盘前进四分之一圈。让断开的线与固定凹口对齐。");return true;}
        void OnDestroy(){if(FrozenTarget==this)FrozenTarget=null;}
    }
    public sealed class KingdomWeight : KingdomDevice
    {
        public Vector3 StartPoint,EndPoint;
        public bool Moving;
        public bool AtEnd=>Vector3.Distance(transform.position,EndPoint)<.12f;
        public override string Prompt=>Game.T("E Stone · Push on the rail  /  F · Reset winch","E Stone · 沿轨道推动 / F · 绞盘复位");
        public override bool Activate(int hero,Vector3 position,Vector3 aim)
        {
            if(hero!=0||Moving)return false;
            if(AtEnd){Tell("The weight is against its stop. F resets the winch.","配重已到限位。F 可用绞盘复位。");return false;}
            Vector3 delta=EndPoint-transform.position;
            var box=GetComponent<BoxCollider>();Vector3 ext=box?Vector3.Scale(box.size,transform.lossyScale)*.45f:new Vector3(.8f,.8f,.8f);
            foreach(var hit in Physics.BoxCastAll(box?transform.TransformPoint(box.center):transform.position+Vector3.up*.85f,ext,delta.normalized,Quaternion.identity,delta.magnitude,~0,QueryTriggerInteraction.Ignore))
            {
                if(hit.collider.transform.IsChildOf(transform)||hit.collider.GetComponentInParent<CharacterController>()||hit.collider.name.Contains("Floor")||hit.collider.name.Contains("Rail"))continue;
                if(hit.distance<delta.magnitude-.15f){Tell("The rail is obstructed. Move away or clear the route.","轨道被阻挡。离开轨道或清除障碍。");return false;}
            }
            StartCoroutine(Push());return true;
        }
        IEnumerator Push()
        {
            Moving=true;KingdomAudio.Play("stone_push_start",transform.position,0);
            while(Vector3.Distance(transform.position,EndPoint)>.01f)
            {
                Vector3 next=Vector3.MoveTowards(transform.position,EndPoint,2.7f*Time.deltaTime),step=next-transform.position;
                bool blocked=false;var box=GetComponent<BoxCollider>();Vector3 center=transform.TransformPoint(box.center),ext=Vector3.Scale(box.size,transform.lossyScale)*.45f;
                if(step.sqrMagnitude>.000001f)foreach(var hit in Physics.BoxCastAll(center,ext,step.normalized,Quaternion.identity,step.magnitude+.015f,~0,QueryTriggerInteraction.Ignore))
                {
                    if(hit.collider.transform.IsChildOf(transform)||hit.collider.GetComponentInParent<CharacterController>()||hit.collider.name.Contains("Floor")||hit.collider.name.Contains("Rail"))continue;
                    blocked=true;break;
                }
                if(blocked){Moving=false;Tell("The weight stopped at an obstruction. F can reset the rail.","配重遇到障碍已停止。F 可复位轨道。");yield break;}
                transform.position=next;yield return null;
            }
            transform.position=EndPoint;Moving=false;Game.SetFlag(Id+".placed");KingdomAudio.Play("stone_push_lock",transform.position,0);
        }
        public override bool Interact(){if(Moving)return true;transform.position=StartPoint;Game.SetFlag(Id+".placed",false);Tell("Counterweight reset. Nothing else was erased.","配重已复位，其他机关状态保留。");return true;}
    }
    public sealed class KingdomGrowth : KingdomDevice
    {
        public GameObject Structure;
        public Vector3 Bottom,Top;
        public bool Ladder, Growing, Built;
        public Func<bool> Requirement;
        public string RequirementEn="Clear pressure from the roots first.",RequirementZh="先解除根系受到的压力。";
        public override string Prompt=>Game.T(Built?(Ladder?"F · Climb vine ladder":"Living bridge — stable"):(Ladder?"E Flora · Grow a ladder":"E Flora · Grow a bridge"),Built?(Ladder?"F · 攀爬藤梯":"藤桥已稳固"):(Ladder?"E Flora · 生长藤梯":"E Flora · 生长藤桥"));
        public void Restore(){Built=Game.HasFlag(Id);Structure.SetActive(Built);}
        public override bool Activate(int hero,Vector3 position,Vector3 aim)
        {
            if(hero!=3)return false;
            if(Built||Growing){Tell("This growth anchor is already occupied.","这个生长点已有结构。");return false;}
            if(Requirement!=null&&!Requirement()){Tell(RequirementEn,RequirementZh);return false;}
            StartCoroutine(Grow());return true;
        }
        IEnumerator Grow()
        {
            Growing=true;KingdomAudio.Play("plant_grow",transform.position,3);Structure.SetActive(true);var colliders=Structure.GetComponentsInChildren<Collider>();foreach(var c in colliders)c.enabled=false;
            Vector3 size=Structure.transform.localScale;float t=0;
            while(t<1){t+=Time.deltaTime;Structure.transform.localScale=Ladder?new Vector3(size.x,size.y*Mathf.Clamp01(t),size.z):new Vector3(size.x,size.y,size.z*Mathf.Clamp01(t));yield return null;}
            Structure.transform.localScale=size;foreach(var c in colliders)c.enabled=true;Built=true;Growing=false;Game.SetFlag(Id);KingdomAudio.Play("plant_complete",transform.position,3);
            Tell(Ladder?"The ladder is ready. F to climb; W/S move; Space lets go.":"The bridge is rooted. It remains after switching forms.",Ladder?"藤梯已成形。F 攀爬，W/S 上下，空格离开。":"藤桥已扎根，切换形态后仍会保留。");
        }
        public override bool Interact(){if(!Built||!Ladder)return false;Game.Player.BeginClimb(Bottom,Top);return true;}
        public override float Distance(Vector3 p)=>Ladder?Mathf.Min(Vector3.Distance(p,Bottom),Vector3.Distance(p,Top)):base.Distance(p);
    }

    public sealed class KingdomSequence : KingdomDevice
    {
        public string[] TokensEn,TokensZh;
        public int[] Answer;
        public List<int> Entered=new List<int>();
        public Func<bool> Requirement;
        public Action Solved;
        public string SolvedFlag;
        public bool Complete=>Game.HasFlag(SolvedFlag);
        public void Choose(int index)
        {
            if(Complete){Tell("The record is restored.","记录已经复原。");return;}
            if(Requirement!=null&&!Requirement()){Tell("The mechanism cannot hold its state yet. Stabilize its supply first.","机关还不能保持状态，请先稳定供能。");return;}
            Entered.Add(index);
            if(Entered[Entered.Count-1]!=Answer[Entered.Count-1]){Entered.Clear();Tell("The line returns to idle. No progress is lost; review the two records.","线路回到初始位置。不会丢失已完成内容，请对照两处记录。");return;}
            if(Entered.Count==Answer.Length){KingdomAudio.Play("mechanism_solved",transform.position,1);Game.SetFlag(SolvedFlag);Solved?.Invoke();Tell("The sequence holds. The route has changed.","顺序正确，线路锁定，道路发生了变化。");}
            else Tell("Accepted: "+TokensEn[index]+". Continue the sequence.","已接受："+TokensZh[index]+"。继续操作。");
        }
    }

    public sealed class KingdomCheckpoint : MonoBehaviour
    {
        public string Id;
        public Vector3 SafePosition;
        public float Radius=3;
        void Update()
        {
            var g=GameRoot.Instance;if(!g||!g.Player||g.Paused||g.HasFlag(Id))return;
            if(Vector3.Distance(g.Player.transform.position,transform.position)<Radius){g.SetFlag(Id);g.Checkpoint(SafePosition);}
        }
    }
}
