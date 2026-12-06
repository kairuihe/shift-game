using System.Collections.Generic;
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
        const int NorthBankSecure=512;
        readonly List<ShifterEnemy> southPatrol=new List<ShifterEnemy>();
        readonly List<ShifterEnemy> northPatrol=new List<ShifterEnemy>();
        readonly List<ShifterEnemy> royalEscort=new List<ShifterEnemy>();
        ShifterEnemy warden;
        bool southRelief, northDeployed, pressureEcho;
        LineRenderer floodLimit, floodClock;
        Vector3 strikeAt;
        float bridgeLength, weightTravel, wheelDegrees, tideTimer, strikeStart = -1, strikeRadius, nextStrike;
        bool startedCrown, chasingShadow, beyondGrille, arenaStarted, reinforcements;

        bool Crown => gameObject.scene.name == ShifterSession.CampaignScene;
        bool SouthOpen => (flags & (WeightSet | ChartLit | CourtSecured)) == (WeightSet | ChartLit | CourtSecured) && Set(DistributorAligned);
        public ShifterEnemy CrownWarden => warden;
        Vector3 CrownCheckpoint => Set(WardenDown) ? new Vector3(0,.1f,55) :
            Set(WindlassOpen) ? new Vector3(0,.1f,40) :
            SouthOpen ? new Vector3(-.8f,.1f,14.2f) : CrownArrival;

        public string CampaignArea => !SouthOpen ? "South Ward · Waterkeepers' Square" : !Set(RootsWoven) ? "Midtown · Dry Canal" :
            !Set(WindlassOpen) ? "North Bank · Chain Post" : "Royal Court · Triple Sluice";

        string CrownObjective
        {
            get
            {
                if (!Set(CourtSecured)) return "Defeat the square guards. Aim and left-click to attack.";
                if (!Set(WeightSet)) return "Use Stone (E) beside the west counterweight";
                if (!Set(ChartLit)) return "Use Halo (E) beside the chart on the east side";
                if (!Set(DistributorAligned)) return "Align the three brass gate dials northwest of the east chart (F)";
                if (!Set(WindlassOpen))
                {
                    if (!Set(WheelBraked)) return "Aim Iris at the east canal wheel and press E to freeze it";
                    if (!Set(RootsWoven)) return "Use Flora (E) at the roots on the west side of the canal";
                    if (!Set(NorthBankSecure)) return "Cross the root bridge and clear the north bank";
                    return "Use Trace (E) to pass the north grille, then work the winch (F)";
                }
                if (!Set(WardenDown)) return "Retake the main sluice";
                return Set(RiverFlowing) ? "Return the river to the capital" : "Restore pressure in the main canal";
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
            PrepareCrownDetail(shell);
            royalArt = GetComponentInChildren<RoyalWaterworksArt>(true);
            if (!royalArt) royalArt = RoyalWaterworksArt.Create(transform,10.5f,-15f,62f,8f);
        }

        void BuildCrown()
        {
            PrepareCrownArchitecture();
            actions = Node("Cistern mechanisms",transform);
            BuildCrownInstruments();
            BuildCrownRegulators();
            Color warningColor = new Color(.96f,.27f,.10f);
            floodLimit = ShifterCombat.NewLine("Pressure burst perimeter",actions,.12f,warningColor);
            floodClock = ShifterCombat.NewLine("Pressure buildup",actions,.075f,new Color(1f,.72f,.28f));
            ShowWarning(false);
        }

        void RestoreCrown(int saved)
        {
            flags = saved & 1023;
            RecallSquad(southPatrol); RecallSquad(northPatrol); RecallSquad(royalEscort);
            RemoveEnemy(ref warden);
            southRelief=northDeployed=pressureEcho=false;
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
                Deploy(southPatrol,EnemyRole.Guard,.8f,1.7f);
                Deploy(southPatrol,EnemyRole.Archer,1.5f,8.4f);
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
                        MarkCrown(WeightSet,"The counterweight pins the old gate chain.");
                        return true;
                    }
                    return false;
                case 1:
                    if (!Set(ChartLit) && CrownNear(feet,CrownChart,3.25f))
                    {
                        sunLines.gameObject.SetActive(true);
                        MarkCrown(ChartLit,"The dull glaze shines again.");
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
                        MarkCrown(WheelBraked,"The sluice wheel freezes. The old bridge piles stop shaking.");
                    }
                    return true;
                case 3:
                    if (Set(WheelBraked) && !Set(RootsWoven) && CrownNear(feet,CrownRoot,3.2f))
                    {
                        Session.Cue("grow",CrownRoot);
                        MarkCrown(RootsWoven,"The roots take hold on the far bank.");
                        return true;
                    }
                    if (CrownNear(feet,CrownRoot,3.2f)) Session.Notice("The bridge piles shake with each turn of the sluice wheel.");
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
                Session.Notice(SouthOpen && feet.y < -1.85f && feet.z >= 18 && feet.z <= 25.5f
                    ? "The canal bed is too deep. Cross on the root bridge."
                    : "The waterkeepers' lifeline pulls you back to shore.");
                return;
            }
            if (!startedCrown)
            {
                startedCrown=true;
                if (flags==0) Session.Notice("On the third dry day, white stone showed at the bottom of the southern wells.");
            }
            UpdateWaterPatrols(feet);

            if (chasingShadow && p.ShadowLeft>0 && feet.z>34.35f && p.Form==4)
            {
                chasingShadow=false; beyondGrille=true;
                Session.Cue("step",feet);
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
            if(CrownNear(feet,CrownLetter,2.0f)) return "F  Read the waterkeeper's letter";
            string device=RegulatorPrompt(feet);
            if(device!=null) return device;
            if(!Set(WindlassOpen) && CrownNear(feet,CrownLever,2.35f)) return "F  Work the winch";
            if(Set(WardenDown) && CrownNear(feet,CrownOutlet,2.3f)) return "F  Open the main sluice";
            return "";
        }

        void InteractCrown(ShifterPlayer p)
        {
            if(p.ShadowLeft>0) return;
            Vector3 feet=p.transform.position;
            if(OperateRegulator(feet)) return;
            if(CrownNear(feet,CrownLetter,2.0f))
            {
                Session.Notice("“The tiles remember where the water came from. Each turn of an old brass shaft moves its eastern neighbor one tooth.”  — Lia");
                return;
            }
            if(!Set(WindlassOpen) && Set(RootsWoven) && beyondGrille && CrownNear(feet,CrownLever,2.75f))
            {
                if(!Set(NorthBankSecure))
                {
                    Session.Notice("The patrol still holds the winch.");return;
                }
                crownGrille.transform.parent.gameObject.SetActive(false);
                chainHandle.localRotation=Quaternion.Euler(55,0,0);
                Session.Cue("lock",CrownLever);
                MarkCrown(WindlassOpen,"The shadow gate sinks. In the royal court the Sluice Warden hears its chains.");
            }
            if(Set(WardenDown) && !Set(RiverFlowing) && CrownNear(feet,CrownOutlet,3))
            {
                if (mainVolume!=4) { Session.Notice("The handwheel sticks. The brass float hasn't reached the fourth mark."); return; }
                outletHandle.localRotation=Quaternion.Euler(72,0,0);
                royalArt.SetFlow(true); Session.Cue("lock",CrownOutlet);
                tideTimer=0;
                MarkCrown(RiverFlowing,"The three gates open in turn. The south ward fills its first bucket.");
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

        void Deploy(List<ShifterEnemy> squad,EnemyRole role,float x,float z)
        {
            squad.Add(ShifterEnemy.Spawn(new Vector3(x,.08f,z),role,actions));
        }
        static bool SquadClear(List<ShifterEnemy> squad)
        {
            foreach(var enemy in squad) if(enemy && enemy.Alive) return false;
            return true;
        }
        static void RecallSquad(List<ShifterEnemy> squad)
        {
            foreach(var member in squad)
            {
                var enemy=member;RemoveEnemy(ref enemy);
            }
            squad.Clear();
        }
        void UpdateWaterPatrols(Vector3 feet)
        {
            if(!Set(CourtSecured) && SquadClear(southPatrol))
            {
                if(!southRelief)
                {
                    southRelief=true;
                    Deploy(southPatrol,EnemyRole.Bulwark,2.65f,6.65f);
                    Deploy(southPatrol,EnemyRole.Lancer,-3.8f,7.65f);
                    Deploy(southPatrol,EnemyRole.Sapper,3.8f,10.5f);
                    Session.Cue("warn",new Vector3(0,0,9));
                    Session.Notice("The south gate guards have heard the bell.");
                }
                else MarkCrown(CourtSecured,"The south gate guards lower their last banner.");
            }
            if(!Set(RootsWoven) || Set(WindlassOpen) || Set(NorthBankSecure)) return;
            if(!northDeployed && feet.z>=25.2f)
            {
                northDeployed=true;
                Deploy(northPatrol,EnemyRole.Lancer,3.95f,28.8f);
                Deploy(northPatrol,EnemyRole.Bulwark,-3.4f,30.5f);
                Deploy(northPatrol,EnemyRole.Archer,3.3f,32.1f);
            }
            if(northDeployed && SquadClear(northPatrol))
                MarkCrown(NorthBankSecure,"The Chain Post garrison has withdrawn.");
        }

        void UpdateRoyalDuel(ShifterPlayer player)
        {
            Vector3 feet=player.transform.position;
            if (!arenaStarted)
            {
                if (feet.z<41) return;
                arenaStarted=true;
                warden=ShifterEnemy.SpawnWarden(new Vector3(0,.08f,50.5f),actions);
                Deploy(royalEscort,EnemyRole.Lancer,-3.7f,48.6f);
                nextStrike=Time.time+4.2f;
                Session.Notice("The Sluice Warden pulled the pressure pin. Watch the red circles before you strike.");
            }
            if (!reinforcements && warden.Health<=warden.Maximum*.55f)
            {
                reinforcements=true;
                Deploy(royalEscort,EnemyRole.Archer,4.25f,53.2f);
                Deploy(royalEscort,EnemyRole.Sapper,-4.6f,55.4f);
                Session.Notice("A horn sounds from the archers' gallery. The relief valves pulse in quick succession.");
            }
            if (!warden.Alive)
            {
                strikeStart=-1; ShowWarning(false);
                if (SquadClear(royalEscort))
                    MarkCrown(WardenDown,"The clash of weapons dies away in the royal court.");
                return;
            }
            if (warden.Frozen || feet.z<39f)
            {
                if (strikeStart>=0) { strikeStart=-1; ShowWarning(false); nextStrike=Time.time+2; }
                return;
            }
            if (strikeStart<0)
            {
                if(Time.time<nextStrike || Flat(feet,warden.transform.position)>13.5f) return;
                strikeAt=!pressureEcho && Flat(feet,warden.transform.position)<3.5f ? warden.transform.position : feet;
                strikeAt.y=.09f; strikeRadius=reinforcements?2.75f:2.45f;
                strikeStart=Time.time; ShowWarning(true);
                ShifterCombat.Circle(floodLimit,strikeAt,strikeRadius);
                Session.Cue("warn",strikeAt);
            }
            float fraction=Mathf.Clamp01((Time.time-strikeStart)/(reinforcements?1.15f:1.45f));
            ShifterCombat.Circle(floodClock,strikeAt,Mathf.Lerp(.12f,strikeRadius,fraction));
            if(fraction<1) return;
            ShowWarning(false); strikeStart=-1;
            pressureEcho=reinforcements && !pressureEcho;
            nextStrike=Time.time+(pressureEcho?.55f:reinforcements?3.4f:4.1f);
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
