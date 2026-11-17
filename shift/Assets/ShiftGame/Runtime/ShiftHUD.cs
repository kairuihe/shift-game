using UnityEngine;

namespace ShiftGame
{
    // Resolution-independent immediate HUD: no external packages or scene wiring.
    public sealed class ShiftHUD : MonoBehaviour
    {
        readonly Color ink = new Color(.035f,.055f,.105f,.94f);
        readonly Color muted = new Color(.66f,.73f,.83f);
        readonly Color gold = new Color(1f,.81f,.38f);
        Font font;
        Texture2D white;
        Texture2D[] portraits = new Texture2D[5];
        GUIStyle label, button;
        bool ready;
        string[] chapters={"TWILIGHT / 暮影之门","SUNWELL / 光之庭院","STILLWATER / 霜冻回廊","VERDANT / 繁枝之途","ECHO GARDEN / 回声花园","THE SUNDIAL / 时序之战","FIVEFOLD / 五相归一"};
        string[] challengeChapters={"01 / 交织裂谷","02 / 风暴花园","03 / 回环堡垒","04 / 汇流之心"};
        string[] skillNames={"影行 / PHASE","显路 / REVEAL","凝霜 / STASIS","生长 / BLOOM","回溯 / REWIND"};
        void Setup()
        {
            font=Resources.Load<Font>("Fonts/NotoSansSC");
            if(!font)font=Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            white=Texture2D.whiteTexture;
            label=new GUIStyle(GUI.skin.label){font=font,richText=false,wordWrap=true};
            button=new GUIStyle(GUI.skin.button){font=font,fontSize=20,alignment=TextAnchor.MiddleCenter};
            button.normal.background=white;button.hover.background=white;button.active.background=white;
            button.normal.textColor=Color.white;button.hover.textColor=Color.white;button.active.textColor=Color.white;
            for(int i=0;i<5;i++)portraits[i]=Resources.Load<Texture2D>("ShiftArt/Portraits/"+ShiftGameController.Heroes[i].Name);
            ready=true;
        }
        void OnGUI()
        {
            var g=ShiftGameController.Instance;if(!g||!g.Player)return;
            if(!ready)Setup();
            float scale=Mathf.Min(Screen.width/1600f,Screen.height/900f);
            Vector3 origin=new Vector3((Screen.width-1600f*scale)*.5f,(Screen.height-900f*scale)*.5f,0);
            Matrix4x4 original=GUI.matrix;GUI.matrix=Matrix4x4.TRS(origin,Quaternion.identity,new Vector3(scale,scale,1));
            var p=g.Player;var h=p.Definition;
            Panel(new Rect(24,24,218,82));
            Text(new Rect(44,25,180,48),"S H I F T",33,Color.white,true);
            Text(new Rect(45,70,182,22),g.LevelTitle,12,gold,true);
            Panel(new Rect(264,24,1010,82));
            Box(new Rect(264,24,5,82),h.Color);
            string[] headings=g.IsChallenge?challengeChapters:chapters;
            Text(new Rect(287,31,963,24),headings[Mathf.Clamp(g.Stage,0,headings.Length-1)],16,h.Color,true);
            Text(new Rect(287,58,963,42),g.Objective,17,Color.white);
            Panel(new Rect(1294,24,282,82));
            Text(new Rect(1314,31,240,30),"●  "+g.Coins+"    金币 / COINS",22,gold,true);
            Text(new Rect(1314,70,240,24),FormatTime(g.Elapsed)+"   ·   ESC 暂停",14,muted);
            // Thin route progress provides orientation without rotating the view.
            float chapterWidth=959f/g.StageCount;
            for(int i=0;i<g.StageCount;i++)Box(new Rect(287+i*chapterWidth,100,chapterWidth-8,3),i<=g.Stage?h.Color:new Color(.2f,.25f,.33f));
            Panel(new Rect(24,126,218,143));
            Text(new Rect(40,135,190,22),"旅者操作 / CONTROLS",14,gold,true);
            Text(new Rect(40,165,190,94),"WASD  移动    SPACE  跳跃\nE  元素技能     F  交互\n左键  攻击 / 按住蓄力\n右键按住  瞄准与轨迹",14,Color.white);
            if(!string.IsNullOrEmpty(p.InteractionHint)&&!g.Paused)
            {
                Panel(new Rect(400,647,800,43));
                Text(new Rect(416,655,768,28),p.InteractionHint,18,h.Color,true,TextAnchor.MiddleCenter);
            }
            // Active hero and health.
            Panel(new Rect(24,703,330,173));
            Box(new Rect(24,703,5,173),h.Color);
            Text(new Rect(43,717,286,34),h.Name+"  "+h.ChineseName,27,h.Color,true);
            Text(new Rect(43,755,286,25),h.Weapon,15,muted);
            Box(new Rect(44,796,285,10),new Color(.18f,.22f,.29f));
            Box(new Rect(44,796,285*Mathf.Clamp01(p.Health/p.MaxHealth),10),h.Color);
            Text(new Rect(44,813,285,28),Mathf.CeilToInt(p.Health)+" / "+p.MaxHealth+"  HP",17,Color.white,true);
            Text(new Rect(44,844,285,20),"无自动回血 · 留意五名旅者的生命",12,muted);
            for(int i=0;i<5;i++)HeroCard(g,i,new Rect(374+i*164,727,152,149),false);
            Text(new Rect(379,700,808,24),"SHIFT  短按依次切换     ·     长按查看旅者并暂停",15,Color.white,true);
            Panel(new Rect(1214,703,362,173));
            Text(new Rect(1235,717,318,30),"E   "+skillNames[p.CurrentIndex],21,h.Color,true);
            float cd=p.Cooldowns[p.CurrentIndex];
            Text(new Rect(1236,756,314,38),cd>.01f?cd.ToString("0.0")+" 秒 / 冷却中":"技能就绪 / READY",26,Color.white,true);
            Box(new Rect(1236,804,314,5),new Color(.18f,.22f,.29f));
            Box(new Rect(1236,804,314*(1-Mathf.Clamp01(cd/h.Cooldown)),5),h.Color);
            Text(new Rect(1236,828,314,31),p.IsCharging?"蓄力  "+Mathf.RoundToInt(p.Charge01*100)+"%":p.IsAiming?"瞄准中 / AIMING":"随时切换 · 冷却独立",17,muted);
            if(p.IsCharging && !g.Paused)
            {
                Panel(new Rect(600,582,400,58));
                Text(new Rect(614,589,372,28),p.ChargeReady?"满蓄力 · 松开左键释放 2.3× 伤害":"按住左键蓄力  "+Mathf.RoundToInt(p.Charge01*100)+"%",18,p.ChargeReady?gold:h.Color,true,TextAnchor.MiddleCenter);
                Box(new Rect(616,625,368,5),new Color(.15f,.2f,.27f));
                Box(new Rect(616,625,368*p.Charge01,5),p.ChargeReady?gold:h.Color);
            }
            else if(p.LastAttackWasHeavy && p.AttackAnimationRemaining>0 && !g.Paused)
                Text(new Rect(600,601,400,32),"强化释放 / CHARGED STRIKE",19,gold,true,TextAnchor.MiddleCenter);
            if(g.ShiftHoldProgress>0 && !g.RosterOpen)Box(new Rect(374,721,808*g.ShiftHoldProgress,3),gold);
            if(g.RosterOpen)Roster(g);
            if(g.ShopOpen)Shop(g);
            if(g.Won&&!g.LevelMenuOpen)Victory(g);
            if(g.LevelMenuOpen)LevelMenu(g);
            if(Time.unscaledTime<g.ToastUntil && !string.IsNullOrEmpty(g.ToastText) && !g.LevelMenuOpen)
            {
                Panel(new Rect(360,122,880,66),new Color(.04f,.07f,.13f,.97f));
                Box(new Rect(360,122,4,66),gold);
                Text(new Rect(380,130,840,51),g.ToastText,18,Color.white,true,TextAnchor.MiddleCenter);
            }
            GUI.matrix=original;GUI.color=Color.white;GUI.backgroundColor=Color.white;
        }
        void HeroCard(ShiftGameController g,int i,Rect r,bool large)
        {
            var h=ShiftGameController.Heroes[i];bool active=g.Player.CurrentIndex==i;
            Panel(r,active?new Color(.13f,.17f,.25f,.97f):ink);
            Box(new Rect(r.x,r.y,r.width,active?5:2),h.Color);
            if(portraits[i])GUI.DrawTexture(new Rect(r.x+10,r.y+7,r.width-20,large?160:80),portraits[i],ScaleMode.ScaleToFit,true);
            else Text(new Rect(r.x+10,r.y+8,r.width-20,large?140:76),h.Name.Substring(0,1),large?90:60,h.Color,true,TextAnchor.MiddleCenter);
            float baseY=r.y+(large?169:84);
            Text(new Rect(r.x+10,baseY,r.width-20,28),h.Name,large?25:19,h.Color,true,TextAnchor.MiddleCenter);
            Text(new Rect(r.x+10,baseY+29,r.width-20,24),large?h.ChineseName:(g.Player.Cooldowns[i]>.01f?"E  "+g.Player.Cooldowns[i].ToString("0.0")+"s":"E  READY"),large?20:13,muted,false,TextAnchor.MiddleCenter);
            if(large)
            {
                Text(new Rect(r.x+16,baseY+66,r.width-32,28),h.Element,16,h.Color,true,TextAnchor.MiddleCenter);
                Text(new Rect(r.x+16,baseY+103,r.width-32,112),h.Description,17,Color.white,false,TextAnchor.UpperCenter);
                Text(new Rect(r.x+16,baseY+222,r.width-32,25),h.Weapon,14,muted,false,TextAnchor.MiddleCenter);
                Text(new Rect(r.x+16,baseY+255,r.width-32,24),"技能冷却 "+h.Cooldown+" 秒",15,muted,false,TextAnchor.MiddleCenter);
                if(Button(new Rect(r.x+16,r.y+r.height-58,r.width-32,42),"["+(i+1)+"]  "+(active?"继续冒险":"切换旅者"),h.Color*.65f))g.SelectHero(i);
            }
        }
        void Roster(ShiftGameController g)
        {
            Box(new Rect(0,0,1600,900),new Color(.02f,.035f,.07f,.94f));
            Text(new Rect(70,50,1120,60),"FIVE POWERS. ONE PATH.",40,Color.white,true);
            if(Button(new Rect(1260,60,270,45),"关卡选择 / LEVELS",new Color(.19f,.25f,.35f)))g.OpenLevelMenu();
            Text(new Rect(74,114,1360,35),"选择旅者 / CHOOSE YOUR TRAVELER     ·     游戏已暂停     ·     ESC 返回",20,muted);
            for(int i=0;i<5;i++)HeroCard(g,i,new Rect(70+i*294,181,278,610),true);
            Text(new Rect(72,817,1440,30),"切换保留运动与独立冷却。没有自动回血，受伤后可换人应战或用 Tempo 回溯。",19,gold,false,TextAnchor.MiddleCenter);
        }
        void Shop(ShiftGameController g)
        {
            Box(new Rect(0,0,1600,900),new Color(.02f,.035f,.07f,.94f));
            var h=g.Player.Definition;
            Text(new Rect(150,126,1300,65),"GROW YOUR POWER / 旅者成长",38,Color.white,true,TextAnchor.MiddleCenter);
            Text(new Rect(150,207,1300,40),h.Name+"  "+h.ChineseName+"     ·     "+g.Coins+" 金币",28,h.Color,true,TextAnchor.MiddleCenter);
            string[] names={"疾行 / SPEED","生命 / VITALITY","武器 / WEAPON"};
            string[] desc={"每级提高基础速度 8%","生命成长：上限与生命 +20","每级提高基础伤害 22%"};
            for(int i=0;i<3;i++)
            {
                Rect r=new Rect(170+i*430,310,400,300);Panel(r);
                Text(new Rect(r.x+25,r.y+35,350,43),names[i],28,h.Color,true,TextAnchor.MiddleCenter);
                Text(new Rect(r.x+25,r.y+100,350,32),"LEVEL "+g.UpgradeLevel(i)+" / 5",23,Color.white,true,TextAnchor.MiddleCenter);
                Text(new Rect(r.x+25,r.y+157,350,33),desc[i],19,muted,false,TextAnchor.MiddleCenter);
                if(Button(new Rect(r.x+40,r.y+228,320,48),g.UpgradeLevel(i)>=5?"已满级":"升级  ·  "+g.UpgradeCost(i)+" 金币",h.Color*.6f))g.TryUpgrade(i);
            }
            if(Button(new Rect(550,688,500,54),"继续冒险 / CONTINUE",new Color(.17f,.23f,.33f)))g.CloseMenus();
            Text(new Rect(150,779,1300,35),"升级仅作用于当前旅者。切换角色后，可再次与神龛交互。",18,muted,false,TextAnchor.MiddleCenter);
        }
        void Victory(ShiftGameController g)
        {
            Box(new Rect(0,0,1600,900),new Color(.025f,.045f,.09f,.94f));
            Text(new Rect(160,218,1280,45),g.LevelTitle,25,gold,true,TextAnchor.MiddleCenter);
            Text(new Rect(160,285,1280,110),g.IsChallenge?"RIFT STABILIZED":"TUTORIAL COMPLETE",66,Color.white,true,TextAnchor.MiddleCenter);
            Text(new Rect(160,409,1280,54),g.IsChallenge?"五相汇流 · 时序裂隙已平息":"教学完成 · 准备好迎接复合挑战了吗？",32,gold,true,TextAnchor.MiddleCenter);
            Text(new Rect(160,512,1280,45),"用时 "+FormatTime(g.Elapsed)+"      金币 "+g.Coins+"      重聚 "+g.Deaths+" 次",25,muted,false,TextAnchor.MiddleCenter);
            if(Button(new Rect(550,620,500,62),g.IsChallenge?"再次挑战 / PLAY AGAIN":"进入正式关 · 时序裂隙",new Color(.27f,.25f,.46f)))
            {if(g.IsChallenge)g.RestartRun();else g.LoadLevel(1);}
            if(Button(new Rect(550,707,500,50),"关卡选择 / LEVELS",new Color(.16f,.22f,.31f)))g.OpenLevelMenu();
        }
        void LevelMenu(ShiftGameController g)
        {
            Box(new Rect(0,0,1600,900),new Color(.025f,.04f,.085f,.98f));
            Text(new Rect(100,64,1400,78),"S H I F T",56,Color.white,true);
            Text(new Rect(104,153,1350,38),"五名旅者，一段由你决定的接力。 / CHOOSE YOUR JOURNEY",23,muted);
            Panel(new Rect(100,243,650,440));Panel(new Rect(790,243,710,440));
            Box(new Rect(100,243,650,5),new Color(.48f,.87f,.78f));
            Box(new Rect(790,243,710,5),new Color(1,.58f,.30f));
            Text(new Rect(135,278,580,28),"01   /   LEARN",17,new Color(.48f,.87f,.78f),true);
            Text(new Rect(135,326,580,52),"教学关 · 五相浮岛",34,Color.white,true);
            Text(new Rect(135,406,580,125),"熟悉五种元素技能、武器与角色切换。\n跨越影门、光桥与植物梯，掌握回溯。\n保留原关卡路线，检查点较密集。",21,muted);
            if(Button(new Rect(135,583,580,60),"[1]  开始教学",new Color(.16f,.43f,.39f)))g.LoadLevel(0);
            Text(new Rect(825,278,640,28),"02   /   CHALLENGE",17,new Color(1,.58f,.30f),true);
            Text(new Rect(825,326,640,52),"正式关 · 时序裂隙",34,Color.white,true);
            Text(new Rect(825,406,640,140),"在复合机关中反复切换角色，寻找可行路线。\n更强的追击、冲撞与远程火力。\n利用空中切换、蓄力和回溯穿越裂隙。",21,muted);
            if(Button(new Rect(825,583,640,60),"[2]  挑战时序裂隙",new Color(.65f,.30f,.15f)))g.LoadLevel(1);
            Text(new Rect(100,718,1400,35),"两关均无自动回血 · 每次开始关卡重置本局进度",19,gold,false,TextAnchor.MiddleCenter);
            if(!g.Won&&Button(new Rect(580,790,440,48),"ESC  返回当前关卡",new Color(.15f,.20f,.30f)))g.CloseMenus();
        }
        bool Button(Rect r,string text,Color color){GUI.backgroundColor=color;bool clicked=GUI.Button(r,text,button);GUI.backgroundColor=Color.white;return clicked;}
        void Panel(Rect r,Color? color=null){Box(r,new Color(0,0,0,.22f));Box(new Rect(r.x,r.y,r.width,r.height-2),color??ink);}
        void Box(Rect r,Color c){GUI.color=c;GUI.DrawTexture(r,white);GUI.color=Color.white;}
        void Text(Rect r,string text,int size,Color color,bool bold=false,TextAnchor alignment=TextAnchor.UpperLeft){label.fontSize=size;label.fontStyle=bold?FontStyle.Bold:FontStyle.Normal;label.normal.textColor=color;label.alignment=alignment;GUI.Label(r,text,label);}
        static string FormatTime(float seconds){int n=Mathf.FloorToInt(seconds);return (n/60).ToString("00")+":"+(n%60).ToString("00");}
    }
}
