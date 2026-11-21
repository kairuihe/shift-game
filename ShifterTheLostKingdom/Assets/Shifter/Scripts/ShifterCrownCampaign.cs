using UnityEngine;
using UnityEngine.InputSystem;

namespace ShifterGame
{
    public sealed partial class ShifterLevel
    {
        const int WeightSet = 1, ChartLit = 2, CourtSecured = 4, WheelBraked = 8;
        const int RootsWoven = 16, WindlassOpen = 32, WardenDown = 64, RiverFlowing = 128;
        static readonly Vector3 CrownArrival = new Vector3(0,.1f,-12);
        static readonly Vector3 CrownWeight = new Vector3(-4,0,2);
        static readonly Vector3 CrownChart = new Vector3(4,.96f,7);
        static readonly Vector3 CrownWheel = new Vector3(3.6f,1.18f,17);
        static readonly Vector3 CrownRoot = new Vector3(-2.5f,0,17.1f);
        static readonly Vector3 CrownLever = new Vector3(-2.4f,0,37.7f);
        static readonly Vector3 CrownOutlet = new Vector3(0,0,59);
        static readonly Vector3 CrownLetter = new Vector3(-2.8f,0,-8.5f);

        Transform plateWeight, tideWheel, rootSpan, sunLines, frozenRim, chainHandle, outletHandle;
        GameObject courtDoor;
        BoxCollider crownGrille, rootDeck;
        RoyalWaterworksArt royalArt;
        ShifterEnemy courtPike, courtBow, warden, royalBow;
        LineRenderer floodLimit, floodClock;
        Vector3 strikeAt;
        float bridgeLength, weightTravel, wheelDegrees, tideTimer, strikeStart = -1, strikeRadius, nextStrike;
        bool startedCrown, chasingShadow, beyondGrille, arenaStarted, reinforcements;

        bool Crown => Session && Session.IsCampaign;
        bool SouthOpen => (flags & (WeightSet | ChartLit | CourtSecured)) == (WeightSet | ChartLit | CourtSecured);
        public ShifterEnemy CrownWarden => warden;
        Vector3 CrownCheckpoint => Set(WardenDown) ? new Vector3(0,.1f,55) :
            Set(WindlassOpen) ? new Vector3(0,.1f,40) :
            SouthOpen ? new Vector3(-.8f,.1f,14.2f) : CrownArrival;

        public string CampaignArea => !SouthOpen ? "南城 · 守水人广场" : !Set(RootsWoven) ? "中城 · 旱渠" :
            !Set(WindlassOpen) ? "北岸 · 铰链岗" : "王庭 · 三孔总闸";

        string CrownObjective
        {
            get
            {
                if (!SouthOpen)
                {
                    if (!Set(WeightSet) && !Set(ChartLit)) return "夺回南门：压下西侧配重，点亮东侧日晷";
                    if (!Set(WeightSet)) return "让 Stone 将西侧配重推上石轨";
                    if (!Set(ChartLit)) return "让 Halo 照亮东侧的日晷水图";
                    return "清除南门广场上的两名哨兵";
                }
                if (!Set(WheelBraked)) return "让 Iris 冻住渠南东侧失控的水轮";
                if (!Set(RootsWoven)) return "在渠南西侧唤醒根桩，架桥渡过旱渠";
                if (!Set(WindlassOpen)) return "让 Trace 穿过影栅，到栅后扳动绞盘";
                if (!Set(WardenDown)) return warden && !warden.Alive ? "清除守闸人的援军" : "前往北方王庭，击败守闸人";
                return Set(RiverFlowing) ? "城中重新响起水声" : "在三孔总闸前扳动应急手轮";
            }
        }

        public void PrepareCrownArchitecture()
        {
            Palette();
            shell = transform.Find("Royal water district");
            if (!shell)
            {
                shell = Node("Royal water district",transform);
                collision = Node("Royal promenade footing", shell);
                BuildCrownStonework();
            }
            royalArt = GetComponentInChildren<RoyalWaterworksArt>(true);
            if (!royalArt) royalArt = RoyalWaterworksArt.Create(transform,10.5f,-15f,62f,8f);
        }

        void BuildCrown()
        {
            PrepareCrownArchitecture();
            actions = Node("Cistern mechanisms",transform);
            BuildCrownInstruments();
            Color warningColor = new Color(.96f,.27f,.10f);
            floodLimit = ShifterCombat.NewLine("Pressure burst perimeter",actions,.12f,warningColor);
            floodClock = ShifterCombat.NewLine("Pressure buildup",actions,.075f,new Color(1f,.72f,.28f));
            ShowWarning(false);
        }

        void RestoreCrown(int saved)
        {
            flags = saved & 255;
            RemoveEnemy(ref courtPike); RemoveEnemy(ref courtBow);
            RemoveEnemy(ref warden); RemoveEnemy(ref royalBow);
            chasingShadow = beyondGrille = arenaStarted = reinforcements = startedCrown = false;
            tideTimer = wheelDegrees = 0; strikeStart = -1;
            weightTravel = Set(WeightSet) ? 1 : 0;
            bridgeLength = Set(RootsWoven) ? 1 : 0;
            courtDoor.SetActive(!SouthOpen);
            crownGrille.transform.parent.gameObject.SetActive(!Set(WindlassOpen));
            frozenRim.gameObject.SetActive(Set(WheelBraked));
            sunLines.gameObject.SetActive(Set(ChartLit));
            ApplyWeightAndBridge();
            chainHandle.localRotation = Quaternion.Euler(Set(WindlassOpen) ? 55 : -25,0,0);
            outletHandle.localRotation = Quaternion.Euler(Set(RiverFlowing) ? 72 : 0,0,0);
            royalArt.SetFlow(Set(RiverFlowing));
            ShowWarning(false);
            if (!Set(CourtSecured))
            {
                courtPike = ShifterEnemy.Spawn(new Vector3(.8f,.08f,1.7f),false,actions);
                courtBow = ShifterEnemy.Spawn(new Vector3(1.5f,.08f,8.4f),true,actions);
            }
        }

        bool CrownNear(Vector3 player, Vector3 objectPosition,float radius)
            => Mathf.Abs(player.y)<2f && Flat(player,objectPosition)<radius;

        void MarkCrown(int bit,string message)
        {
            if (Set(bit)) return;
            flags |= bit;
            courtDoor.SetActive(!SouthOpen);
            Session.Checkpoint();
            Session.Notice(message);
        }

        bool UseCrownSkill(int form,Vector3 feet,Vector3 aim)
        {
            switch (form)
            {
                case 0:
                    if (!Set(WeightSet) && CrownNear(feet,CrownWeight,3.05f))
                    {
                        Session.Cue("push",CrownWeight);
                        MarkCrown(WeightSet,"配重压住了旧城门的链条。");
                        return true;
                    }
                    Session.Notice("配重石位于南门广场西侧的铜轨上"); return false;
                case 1:
                    if (!Set(ChartLit) && CrownNear(feet,CrownChart,3.25f))
                    {
                        sunLines.gameObject.SetActive(true);
                        MarkCrown(ChartLit,"水图显出一行字：沿枯渠向北，重开三孔总闸。");
                    }
                    return true;
                case 2:
                    Vector3 source = feet + Vector3.up * 1.04f;
                    Vector3 ray = CrownWheel - source;
                    if (SouthOpen && !Set(WheelBraked) && ray.magnitude < 5.2f &&
                        Vector3.Dot(aim.normalized,ray.normalized)>.72f &&
                        ShifterCombat.StaticReach(source,ray.normalized,ray.magnitude)>=ray.magnitude-.12f)
                    {
                        frozenRim.gameObject.SetActive(true);
                        MarkCrown(WheelBraked,"闸轮冻结了。旧桥的根桩终于停止震动。");
                    }
                    return true;
                case 3:
                    if (Set(WheelBraked) && !Set(RootsWoven) && CrownNear(feet,CrownRoot,3.2f))
                    {
                        Session.Cue("grow",CrownRoot);
                        MarkCrown(RootsWoven,"藤根已经抓住对岸。穿过新桥，前往北岸铰链岗。");
                        return true;
                    }
                    Session.Notice(Set(WheelBraked) ? "根桩在断渠南岸西侧" : "桥桩仍在震动，先冻住东侧水轮");
                    return false;
                case 4:
                    chasingShadow=Set(RootsWoven) && feet.z>25 && feet.z<33.8f && Mathf.Abs(feet.x)<8;
                    return true;
            }
            return false;
        }

        void UpdateCrown(ShifterPlayer p)
        {
            Vector3 feet = p.transform.position;
            if (feet.y < -1.85f || Mathf.Abs(feet.x)>8.65f || feet.z < -16.9f || feet.z>62.8f)
            {
                chasingShadow=false; beyondGrille=false;
                p.Warp(CrownCheckpoint);
                Session.Notice("守水人的引绳将你拉回安全的河岸。");
                return;
            }
            if (!startedCrown)
            {
                startedCrown=true;
                if (flags==0) Session.Notice("王城已经断水三天。守水人的最后一封信落在南桥边。");
            }
            if (!Set(CourtSecured) && courtPike && courtBow && !courtPike.Alive && !courtBow.Alive)
                MarkCrown(CourtSecured,Set(WeightSet) && Set(ChartLit) ? "南门链锁松开，前往干涸的渡槽。" : "哨兵已退，广场上的机关可以安全操作了。");

            if (chasingShadow && p.ShadowLeft>0 && feet.z>34.35f && p.Form==4)
            {
                chasingShadow=false; beyondGrille=true;
                Session.Notice("已穿过影栅。扳动左侧绞盘，让所有人通过。");
            }
            if (chasingShadow && p.ShadowLeft<=0) chasingShadow=false;
            AnimateCrown();
            if (Set(WindlassOpen) && !Set(WardenDown))
                UpdateRoyalDuel(p);

            if (Set(RiverFlowing))
            {
                tideTimer+=Time.deltaTime;
                if (tideTimer>=3.2f) Session.Finish();
            }
            Prompt=CrownContext(p);
            if (Keyboard.current!=null && Keyboard.current.fKey.wasPressedThisFrame) InteractCrown(p);
        }

        string CrownContext(ShifterPlayer p)
        {
            var feet=p.transform.position;
            if(Set(RiverFlowing)) return "";
            if(CrownNear(feet,CrownLetter,2.65f)) return "F  拾起守水人的信";
            if(!Set(WeightSet) && CrownNear(feet,CrownWeight,3.05f)) return "Stone  ·  E 将配重推上石轨";
            if(!Set(ChartLit) && CrownNear(feet,CrownChart,3.25f)) return "Halo  ·  E 照亮日晷上的河道图";
            if(!SouthOpen) return feet.z>9 ? "门链连接着西侧石轨和东侧日晷" : "";
            if(!Set(WheelBraked) && CrownNear(feet,CrownWheel,5.2f)) return "Iris  ·  朝东侧闸轮瞄准，按 E 冻结";
            if(!Set(RootsWoven) && CrownNear(feet,CrownRoot,3.4f)) return Set(WheelBraked) ? "Flora  ·  E 让藤蔓越过旱渠" : "根桩在震动，先冻结右侧闸轮";
            if(!Set(WindlassOpen) && feet.z>29 && feet.z<34.3f) return "Trace  ·  在栅栏前按 E，向北穿过";
            if(!Set(WindlassOpen) && CrownNear(feet,CrownLever,2.75f))
                return p.ShadowLeft>0 ? "等影行结束，扳动绞盘" : "F  放下影栅";
            if(Set(WardenDown) && CrownNear(feet,CrownOutlet,3)) return "F  扳动总闸，让河水回城";
            if(strikeStart>=0) return "泄压口即将喷发，离开红圈！";
            return "";
        }

        void InteractCrown(ShifterPlayer p)
        {
            if(p.ShadowLeft>0) return;
            Vector3 feet=p.transform.position;
            if(CrownNear(feet,CrownLetter,2.65f))
            {
                Session.Notice("「孩子们在空井边排队。请把河水带回来。」——守水人 莉娅");
                return;
            }
            if(!Set(WindlassOpen) && Set(RootsWoven) && beyondGrille && CrownNear(feet,CrownLever,2.75f))
            {
                crownGrille.transform.parent.gameObject.SetActive(false);
                chainHandle.localRotation=Quaternion.Euler(55,0,0);
                Session.Cue("lock",CrownLever);
                MarkCrown(WindlassOpen,"影栅沉入地面。王庭里的守闸人听见了链响。");
            }
            if(Set(WardenDown) && !Set(RiverFlowing) && CrownNear(feet,CrownOutlet,3))
            {
                outletHandle.localRotation=Quaternion.Euler(72,0,0);
                royalArt.SetFlow(true); Session.Cue("lock",CrownOutlet);
                tideTimer=0;
                MarkCrown(RiverFlowing,"三道闸门依次开启。南城的第一桶水终于打满了。");
            }
        }

        void AnimateCrown()
        {
            float step=Time.deltaTime;
            if ((Set(WeightSet) && weightTravel<1) || (Set(RootsWoven) && bridgeLength<1))
            {
                if(Set(WeightSet)) weightTravel=Mathf.MoveTowards(weightTravel,1,step);
                if(Set(RootsWoven)) bridgeLength=Mathf.MoveTowards(bridgeLength,1,step*.84f);
                ApplyWeightAndBridge();
            }
            if (!Set(WheelBraked))
            {
                wheelDegrees=(wheelDegrees+step*74)%360;
                tideWheel.localRotation=Quaternion.Euler(0,180,0)*Quaternion.AngleAxis(wheelDegrees,Vector3.forward);
            }
        }
        void ApplyWeightAndBridge()
        {
            plateWeight.localPosition=CrownWeight + Vector3.forward * (1.65f*Mathf.SmoothStep(0,1,weightTravel));
            rootSpan.gameObject.SetActive(bridgeLength>0);
            rootSpan.localScale=new Vector3(1,1,Mathf.Max(.01f,Mathf.SmoothStep(0,1,bridgeLength)));
            rootDeck.enabled=bridgeLength>=1;
        }

        void ShowWarning(bool show)
        {
            floodLimit.enabled=show; floodClock.enabled=show;
        }

        void UpdateRoyalDuel(ShifterPlayer player)
        {
            Vector3 feet=player.transform.position;
            if (!arenaStarted)
            {
                if (feet.z<41) return;
                arenaStarted=true;
                warden=ShifterEnemy.SpawnWarden(new Vector3(0,.08f,50.5f),actions);
                nextStrike=Time.time+4.2f;
                Session.Notice("守闸人拔下了泄压栓。看准地上的红圈再出手。");
            }
            if (!warden.Alive)
            {
                strikeStart=-1; ShowWarning(false);
                if (!royalBow || !royalBow.Alive)
                    MarkCrown(WardenDown,"守闸人倒下了。最后的手轮就在王庭北端。");
                return;
            }
            if (!reinforcements && warden.Health<=warden.Maximum*.55f)
            {
                reinforcements=true;
                royalBow=ShifterEnemy.Spawn(new Vector3(4.25f,.08f,53.2f),true,actions);
                Session.Notice("东侧箭廊的援军出现了，泄压速度正在加快。");
            }
            if (warden.Frozen || feet.z<39f)
            {
                if (strikeStart>=0) { strikeStart=-1; ShowWarning(false); nextStrike=Time.time+2; }
                return;
            }
            if (strikeStart<0)
            {
                if(Time.time<nextStrike || Flat(feet,warden.transform.position)>13.5f) return;
                strikeAt=Flat(feet,warden.transform.position)<3.5f ? warden.transform.position : feet;
                strikeAt.y=.09f; strikeRadius=reinforcements?2.75f:2.45f;
                strikeStart=Time.time; ShowWarning(true);
                ShifterCombat.Circle(floodLimit,strikeAt,strikeRadius);
                Session.Cue("warn",strikeAt);
            }
            float fraction=Mathf.Clamp01((Time.time-strikeStart)/(reinforcements?1.15f:1.45f));
            ShifterCombat.Circle(floodClock,strikeAt,Mathf.Lerp(.12f,strikeRadius,fraction));
            if(fraction<1) return;
            ShowWarning(false); strikeStart=-1;
            nextStrike=Time.time+(reinforcements?3.1f:4.2f);
            ShifterCombat.Flash(actions,strikeAt,strikeRadius,new Color(.22f,.85f,.9f),.38f);
            var inkEffects=ShifterInk.InScene();
            if(inkEffects)
            {
                for(int i=0;i<5;i++)
                {
                    Vector3 fan=Quaternion.AngleAxis(i*72f,Vector3.up)*Vector3.forward;
                    inkEffects.FrostJet(strikeAt+fan*.19f,strikeAt+fan*1.22f+Vector3.up*(i%2==0?1.45f:1.9f));
                }
            }
            Session.Cue("impact-rock",strikeAt);
            if(Flat(feet,strikeAt)<strikeRadius && feet.y<.9f)
                player.TakeDamage(reinforcements?23:18,(feet-strikeAt).normalized);
        }
    }
}
