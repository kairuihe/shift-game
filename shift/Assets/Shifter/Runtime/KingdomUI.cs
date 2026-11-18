using System;
using System.IO;
using UnityEngine;
namespace LostKingdom {
public class KingdomUI:MonoBehaviour {
 GameRoot g; Font font; GUIStyle title,heading,text,small,button; Texture2D pixel; Vector2 scroll; int selected; bool ready;
 static string[] names={"Stone","Halo","Iris","Flora","Trace"};
 static Color[] colors={new Color(.94f,.47f,.18f),new Color(1,.86f,.48f),new Color(.42f,.82f,1),new Color(.48f,.83f,.39f),new Color(.74f,.52f,.94f)};
 static string[] roleEn={"STONE / EARTHBOUND VANGUARD","HALO / LIGHTKEEPER","IRIS / FROST DUELIST","FLORA / ROOTWEAVER","TRACE / SHADOW RUNNER"};
 static string[] roleZh={"Stone / 磐岩先锋","Halo / 引光法师","Iris / 霜刃剑士","Flora / 繁枝织路者","Trace / 影行忍者"};
 static string[] descEn={"STONE HAMMER\nSweep: 55 damage, 3m / 100°.\nHold: overhead slam, 60–100 damage; expanding 3–5m shockwave. Full charge stuns.\nE: push marked weights along their track. Watch the lock and load markings.","LIGHT STAFF\nThree-step light combo: 20 / 12+12 / 32.\nHold: explosive light sphere, 35–65 damage.\nE: a light orb reveals nearby hidden inscriptions for 10 seconds, even after switching. Walls block revelations.","FROST SWORD\nSlash: 24 damage, 2m / 80°.\nHold: broad frost slash, 30–45 damage; full charge briefly freezes.\nE: 5m frost burst. Freeze enemies and ONE moving mechanism for 4 seconds. Align first, freeze second.","VINE LAUNCHER\nLob seed nets from the bamboo basket: 20 damage and slow.\nHold: a larger trap, 25–35 damage; full charge roots each enemy once.\nE: grow lasting bridges and ladders at prepared anchors. F enters a ladder, W/S climbs, SPACE leaves.","RETURNING GLAIVE\nThrow: 18 damage once outbound and once returning. Move to steer the return.\nHold: stronger throw; full charge dashes to a safe catch point. Switching cancels the dash.\nE: shadow-walk for 3 seconds through marked thin barriers only. No attacks or interaction; no invulnerability."};
 static string[] descZh={"双手石锤\n普攻：3米100°横扫，55伤害。\n蓄力：举锤重砸，60–100伤害，3–5米扩散震波，满蓄眩晕。\nE：沿轨道推动标记重物，观察配重与锁扣关系。","光法杖\n普攻三连段：20 / 12+12 / 32伤害。\n蓄力：爆炸光球，35–65伤害。\nE：持续10秒的引路光球照明并显露附近线索，切换后仍存在，不能透墙揭示。","冰霜单手剑\n普攻：2米80°斩击，24伤害。\n蓄力：宽幅霜斩，30–45伤害，满蓄短暂冻结。\nE：5米霜束，冻结敌人及一个运动机关4秒。先观察对齐，再冻结。","背部藤蔓投射器\n普攻：从竹筐抛出捕网，20伤害并减速。\n蓄力：大型捕网，25–35伤害，满蓄对每个敌人首次接触定身。\nE：在锚点生成持久桥梁和梯子。F进入攀爬，W/S上下，空格跳离。","回旋飞镖\n普攻：去程与回程各造成一次18伤害，移动可改变回程路线。\n蓄力：强化投掷，满蓄冲刺安全接镖；切换取消追镖。\nE：影行3秒，只穿标记薄屏障，不能攻击和交互，不无敌。"};
 void Init(){g=GameRoot.Instance;font=Resources.Load<Font>("Fonts/NotoSansSC");if(!font)font=Font.CreateDynamicFontFromOSFont("Arial",20);pixel=Texture2D.whiteTexture;
 title=new GUIStyle{font=font,fontSize=48,fontStyle=FontStyle.Bold,normal={textColor=Color.white},wordWrap=true};heading=new GUIStyle(title){fontSize=26};text=new GUIStyle(title){fontSize=20,fontStyle=FontStyle.Normal};small=new GUIStyle(text){fontSize=16};button=new GUIStyle(text){alignment=TextAnchor.MiddleCenter,padding=new RectOffset(10,10,8,8)};ready=true;}
 void Box(Rect r,Color color){
 GUI.color=new Color(.005f,.008f,.018f);GUI.DrawTexture(new Rect(r.x+5,r.y+6,r.width,r.height),pixel);
 GUI.color=new Color(.015f,.022f,.035f);GUI.DrawTexture(new Rect(r.x-2,r.y-2,r.width+4,r.height+4),pixel);
 GUI.color=color.linear;GUI.DrawTexture(r,pixel);
 GUI.color=new Color(.38f,.43f,.53f,.22f);GUI.DrawTexture(new Rect(r.x+1,r.y+1,r.width-2,1),pixel);GUI.color=Color.white;
 }
 void Accent(Rect r,Color c){GUI.color=c;GUI.DrawTexture(r,pixel);GUI.color=Color.white;}
 void Label(Rect r,string s,GUIStyle style=null)=>GUI.Label(r,s,style??text);
 bool Button(Rect r,string s,Color? c=null){Box(r,c??new Color(.16f,.21f,.28f));return GUI.Button(r,s,button);}
 void Bar(Rect r,float ratio,Color c){Box(r,new Color(.07f,.08f,.12f));GUI.color=c;GUI.DrawTexture(new Rect(r.x,r.y,r.width*Mathf.Clamp01(ratio),r.height),pixel);GUI.color=Color.white;}
 void OnGUI(){if(!ready)Init();if(g==null||g.Player==null)return;if(g.Menu!=""){GUI.color=new Color(.025f,.032f,.05f).linear;GUI.DrawTexture(new Rect(0,0,Screen.width,Screen.height),pixel);GUI.color=Color.white;}float scale=Mathf.Min(Screen.width/1600f,Screen.height/900f);var old=GUI.matrix;GUI.matrix=Matrix4x4.TRS(new Vector3((Screen.width-1600*scale)/2,(Screen.height-900*scale)/2),Quaternion.identity,Vector3.one*scale);HUD();if(g.Menu!="")Menu();GUI.matrix=old;}
 void HUD(){var p=g.Player;int hero=p.CurrentIndex;Color ink=new Color(.045f,.065f,.1f,.97f);
 Box(new Rect(24,20,352,66),ink);Accent(new Rect(24,20,5,66),colors[hero]);
 Label(new Rect(41,25,320,29),g.T("SHIFTER","移形者：失落王国"),heading);Label(new Rect(41,57,320,23),g.T("CH. 0"+(g.Chapter+1)+" / "+KingdomWorld.ChapterTitlesEn[g.Chapter],"第"+(g.Chapter+1)+"章 / "+KingdomWorld.ChapterTitlesZh[g.Chapter]),small);
 Box(new Rect(397,20,792,66),ink);Label(new Rect(415,31,756,49),g.T(KingdomWorld.ObjectiveEn,KingdomWorld.ObjectiveZh));
 Box(new Rect(1210,20,366,66),ink);Label(new Rect(1226,26,335,28),g.Coins+g.T(" CROWNS"," 金币"),heading);Label(new Rect(1226,57,335,23),g.T("J Journal   H Hint   ESC Pause","J 日志   H 提示   ESC 暂停"),small);
 Box(new Rect(24,758,330,118),ink);Accent(new Rect(24,758,330,4),colors[hero]);
 var portrait=Resources.Load<Texture2D>("KingdomArt/Portraits/"+names[hero]);if(portrait)GUI.DrawTexture(new Rect(31,767,80,101),portrait,ScaleMode.ScaleToFit);
 GUI.color=colors[hero];Label(new Rect(117,768,224,34),names[hero],heading);GUI.color=Color.white;
 Label(new Rect(117,805,222,25),Mathf.CeilToInt(p.Health)+" / "+Mathf.CeilToInt(p.MaxHealth)+" HP",small);Bar(new Rect(117,838,222,11),p.Health/p.MaxHealth,colors[hero]);
 Label(new Rect(117,856,224,20),g.T("NO PASSIVE HEALING","无自动回血"),new GUIStyle(small){fontSize=12});
 for(int i=0;i<5;i++){Rect r=new Rect(385+i*159,796,146,80);Box(r,i==hero?new Color(.15f,.18f,.24f):ink);Accent(new Rect(r.x,r.y,146,i==hero?4:2),colors[i]);
 GUI.color=colors[i];Label(new Rect(r.x+11,r.y+8,126,28),names[i],heading);GUI.color=Color.white;Bar(new Rect(r.x+11,r.y+42,124,7),p.States[i].Health/p.States[i].MaxHealth,colors[i]);Label(new Rect(r.x+11,r.y+55,126,23),p.States[i].Cooldown>0?"E · "+p.States[i].Cooldown.ToString("0.0")+"s":g.T("E READY","E 就绪"),small);}
 Label(new Rect(385,763,790,27),g.T("SHIFT tap / hold to choose     WASD move · SPACE jump","SHIFT 短按切换 / 长按选择     WASD移动 · 空格跳跃"),small);
 Box(new Rect(1207,758,369,118),ink);Accent(new Rect(1207,758,369,4),colors[hero]);
 Label(new Rect(1225,770,333,36),g.T("E / "+new[]{"MOVE WEIGHT","GUIDING LIGHT","FROST BURST","GROW PATH","SHADOW WALK"}[hero],"E / "+new[]{"磐石推进","引路之光","霜束","繁枝筑路","影行"}[hero]),heading);
 Label(new Rect(1225,818,333,48),g.T("LMB attack / hold to charge\nRMB aim · F interact","左键攻击 / 长按蓄力\n右键瞄准 · F交互"),small);
 if(p.Charge01>0){bool full=p.Charge01>=.999f;Box(new Rect(598,644,404,49),ink);Bar(new Rect(610,678,380,7),p.Charge01,full?Color.white:colors[hero]);GUI.color=full?Color.white:colors[hero];Label(new Rect(611,650,380,26),full?g.T("FULL POWER / RELEASE!","蓄力完成 / 释放！"):g.T("BUILDING POWER  ","力量积聚  ")+Mathf.RoundToInt(p.Charge01*100)+"%",small);GUI.color=Color.white;}
 if(p.LightRemaining>0||p.PhaseRemaining>0)Label(new Rect(24,103,350,35),p.PhaseRemaining>0?g.T("SHADOW ","影行 ")+p.PhaseRemaining.ToString("0.0")+"s":g.T("LIGHT ","照明 ")+p.LightRemaining.ToString("0.0")+"s",small);
 if(!g.Paused){string prompt=KingdomWorld.PromptAt(p.transform.position);if(!string.IsNullOrEmpty(prompt)){Box(new Rect(430,709,740,35),ink);Accent(new Rect(430,709,4,35),colors[hero]);Label(new Rect(444,711,714,30),prompt,small);}}
 if(Time.unscaledTime<g.NoticeUntil){Box(new Rect(360,104,880,60),new Color(.17f,.135f,.095f,.97f));Accent(new Rect(360,104,4,60),new Color(1,.77f,.38f));Label(new Rect(382,113,838,45),g.Notice);}
 }
 void Menu(){Box(new Rect(0,0,1600,900),new Color(.025f,.032f,.05f,.95f));string m=g.Menu;
 if(m=="language"||m=="title"){Cover();return;}
 if(m=="roster"){Roster();return;}if(m=="journal"){Journal();return;}if(m=="shop"){Shop();return;}if(m=="settings"){Settings();return;}
 if(m=="dialogue"){Dialogue();return;}if(m=="ending"){Ending();return;}
 Label(new Rect(350,170,900,100),m=="death"?g.T("THE MARK FALLS SILENT","移形印记沉寂"):g.T("A MOMENT BETWEEN FORMS","形态之间的片刻"),title);
 Label(new Rect(350,290,900,80),m=="death"?g.T("Retry restores all five lives. Upgrades, unique rewards and solved mechanisms are retained.","重试会重置五角色生命，保留升级、唯一奖励和已解机关。"):g.T("Your journey is paused. All world timers are frozen.","旅程已暂停，世界中的计时同步停止。"));
 if(Button(new Rect(550,410,500,55),m=="death"?g.T("RETRY CHECKPOINT","从检查点重试"):g.T("CONTINUE","继续"))){if(m=="death")g.Retry();else g.CloseMenus();}
 if(Button(new Rect(550,485,500,55),g.T("JOURNAL & HINTS","日志与提示")))g.OpenMenu("journal");
 if(Button(new Rect(550,560,500,55),g.T("UPGRADES","升级")))g.OpenShop();
 if(Button(new Rect(550,635,500,55),g.T("SETTINGS","设置")))g.OpenMenu("settings");
 if(Button(new Rect(550,710,500,55),g.T("SAVE & TITLE","保存并返回标题"))){g.Save();g.OpenMenu("title");}
 }
 void Cover(){
 Box(new Rect(66,65,1468,770),new Color(.10f,.12f,.18f));Box(new Rect(86,85,900,730),new Color(.16f,.18f,.23f));
 for(int i=0;i<5;i++){GUI.color=colors[i];GUI.DrawTexture(new Rect(105+i*172,110,14,620),pixel);GUI.color=Color.white;var portrait=Resources.Load<Texture2D>("KingdomArt/Portraits/"+names[i]);if(portrait)GUI.DrawTexture(new Rect(122+i*172,300,160,260),portrait,ScaleMode.ScaleToFit);Label(new Rect(124+i*172,600,160,40),names[i],heading);}
 Label(new Rect(130,128,810,100),"SHIFTER",new GUIStyle(title){fontSize=86});Label(new Rect(134,235,810,60),g.T("THE LOST KINGDOM","移形者：失落王国"),title);
 Label(new Rect(132,695,810,80),g.T("Five ways to change a world.\nOne kingdom that must learn the truth.","五种改变世界的方式。\n一个必须直面真相的王国。"));
 Label(new Rect(1030,160,450,100),g.Menu=="language"?"CHOOSE LANGUAGE\n选择语言":g.T("BEGIN YOUR JOURNEY","启程"),heading);
 if(g.Menu=="language"){if(Button(new Rect(1040,330,410,65),"1 / ENGLISH  ·  DEFAULT"))g.ChooseLanguage(false);if(Button(new Rect(1040,420,410,65),"2 / 简体中文"))g.ChooseLanguage(true);}
 else {if(Button(new Rect(1040,300,410,60),g.T("N / NEW GAME","N / 新游戏")))g.NewGame();GUI.enabled=File.Exists(g.SavePath);if(Button(new Rect(1040,385,410,60),g.T("C / CONTINUE JOURNEY","C / 继续旅程")))g.ContinueGame();GUI.enabled=true;if(Button(new Rect(1040,470,410,60),g.T("LANGUAGE / 语言","语言 / LANGUAGE")))g.OpenMenu("language");if(Button(new Rect(1040,555,410,60),g.T("SETTINGS","设置")))g.OpenMenu("settings");if(Button(new Rect(1040,640,410,60),g.T("QUIT","退出")))Application.Quit();}
 }
 void Roster(){Label(new Rect(75,45,1450,65),g.T("THE FIVE BUILDERS","五位建造者"),title);for(int i=0;i<5;i++){if(Button(new Rect(75+i*292,140,270,65),names[i],colors[i]*.55f))selected=i;}
 Box(new Rect(75,240,420,550),new Color(.14f,.15f,.2f));var portrait=Resources.Load<Texture2D>("KingdomArt/Portraits/"+names[selected]);if(portrait)GUI.DrawTexture(new Rect(95,260,380,410),portrait,ScaleMode.ScaleToFit);Label(new Rect(100,690,370,70),g.Player.States[selected].Health.ToString("0")+" / "+g.Player.States[selected].MaxHealth+" HP\nE · "+g.Player.States[selected].Cooldown.ToString("0.0")+"s");
 Label(new Rect(540,250,970,60),g.T(roleEn[selected],roleZh[selected]),heading);Label(new Rect(540,325,950,310),g.T(descEn[selected],descZh[selected]));Label(new Rect(540,635,950,70),g.T("Health, cooldowns and recovery are independent. Switching in the air preserves momentum. Switching cancels unreleased charge.","生命、冷却与收招独立保存。空中切换保留运动，切换取消尚未释放的蓄力。"));
 if(Button(new Rect(540,735,470,60),g.T("TAKE THIS FORM","切换并继续"))){g.Player.SwitchHero(selected);g.CloseMenus();}if(Button(new Rect(1040,735,450,60),g.T("BACK","返回")))g.CloseMenus();}
 void Journal(){Label(new Rect(85,40,1400,70),g.T("RECORDS OF A BROKEN KINGDOM","破碎王国纪事"),title);Label(new Rect(85,125,1400,55),g.T(KingdomWorld.ObjectiveEn,KingdomWorld.ObjectiveZh),heading);
 scroll=GUI.BeginScrollView(new Rect(85,210,1430,480),scroll,new Rect(0,0,1380,Mathf.Max(480,g.save.journal.Count*160)));for(int i=0;i<g.save.journal.Count;i++){var e=g.save.journal[i];Box(new Rect(5,i*160+5,1360,145),new Color(.13f,.15f,.2f));Label(new Rect(25,i*160+18,1320,124),g.T(e.en,e.zh));}GUI.EndScrollView();
 if(Button(new Rect(85,730,430,60),g.T("HINT · NEXT LEVEL","提示 · 下一层"))){g.RequestHint();}Label(new Rect(550,717,950,115),g.HintTier>0?KingdomWorld.GetHint(g.HintTier):g.T("Hints are optional: observation → relationship → next action.","提示按需提供：观察位置 → 机关关系 → 具体下一步。"));if(Button(new Rect(85,815,430,50),g.T("RETURN","返回")))g.CloseMenus();}
 void Shop(){Label(new Rect(85,50,1400,80),g.T("REPAIR & REFORGE","修复与重铸"),title);Label(new Rect(85,145,1400,50),g.Coins+g.T(" CROWNS · each upgrade caps at level 3. Health upgrades do not heal."," 金币 · 每项最多3级，提升生命上限不回血。"));for(int i=0;i<5;i++){if(Button(new Rect(85+i*290,225,270,60),names[i],colors[i]*.55f))selected=i;}
 string[] en={"RUN SPEED +5%","MAX HEALTH +20","WEAPON DAMAGE +12%"},zh={"奔跑速度 +5%","生命上限 +20","武器伤害 +12%"};for(int stat=0;stat<3;stat++){int lv=(int)g.GetNumber("upgrade."+selected+"."+stat);Label(new Rect(220,360+stat*110,620,65),names[selected]+" · "+g.T(en[stat],zh[stat])+"\n"+lv+" / 3");if(Button(new Rect(900,360+stat*110,430,65),lv>=3?g.T("MAX","已满级"):(30+25*lv)+g.T(" CROWNS / PURCHASE"," 金币 / 购买")))g.Upgrade(selected,stat);}if(Button(new Rect(550,750,500,60),g.T("RETURN","返回")))g.CloseMenus();}
 void Settings(){Label(new Rect(210,100,1200,80),g.T("SETTINGS","设置"),title);string[] en={"MASTER VOLUME","MUSIC","SOUND EFFECTS","CAMERA SHAKE"},zh={"主音量","音乐","音效","镜头震动"};float[] v={g.MasterVolume,g.MusicVolume,g.EffectsVolume,g.Shake};for(int i=0;i<4;i++){Label(new Rect(250,250+i*95,500,40),g.T(en[i],zh[i]));v[i]=GUI.HorizontalSlider(new Rect(750,265+i*95,550,30),v[i],0,1);}g.MasterVolume=v[0];g.MusicVolume=v[1];g.EffectsVolume=v[2];g.Shake=v[3];if(Button(new Rect(550,710,500,60),g.T("RETURN","返回")))g.OpenMenu(g.SettingsReturn);}
 void Dialogue(){Box(new Rect(85,70,1430,760),new Color(.16f,.18f,.23f));Label(new Rect(130,105,1340,90),g.T(g.SceneEn,g.SceneZh),title);Box(new Rect(130,230,560,430),new Color(.1f,.12f,.17f));var art=Resources.Load<Texture2D>("KingdomArt/Story/Chapter"+g.Chapter);if(art)GUI.DrawTexture(new Rect(135,235,550,420),art,ScaleMode.ScaleToFit);Label(new Rect(730,235,700,60),g.T(g.SpeakerEn,g.SpeakerZh),heading);int index=Mathf.Clamp((int)g.GetNumber("dialogue.index"),0,g.save.journal.Count-1);if(index>=0&&g.save.journal.Count>0)Label(new Rect(730,315,700,350),g.T(g.save.journal[index].en,g.save.journal[index].zh));if(Button(new Rect(940,725,500,60),g.T("CONTINUE / SKIP · saved in journal","继续 / 跳过 · 内容已存入日志")))g.CloseMenus();}
 void Ending(){Label(new Rect(150,75,1300,110),g.T("DAWN WITHOUT A THRONE OF SHADOW","不再以暗影统治的黎明"),title);Label(new Rect(150,225,1300,340),g.T("Veylan is dead. His control over the kingdom has ended. The dawn core is disconnected from the ancient life beneath Aetheran.\n\nThe rescued king must face the records he ordered erased. The archive is opened to the people. Your mentor's complicity is recorded alongside his help in ending the extraction.\n\nThe kingdom will rebuild its roads and lights without sacrificing the roots below. The mark remains with its repairer.","维兰已经死亡，他对王国的控制随之终结。晨曦核心与艾瑟兰地底的古老生命彻底断开。\n\n获救的国王必须面对自己下令删去的记录。档案向居民公开。导师曾经的隐瞒，以及他帮助终止抽取的行动，都成为公开历史的一部分。\n\n王国将重建道路与照明，不再牺牲地底根系。移形印记仍留在修复者手中。"));int rescues=g.save.flags.FindAll(x=>x.Contains("rescue")||x.Contains("rescued")).Count;Label(new Rect(150,590,1300,70),g.T("RESCUE RECORDS: ","救援记录：")+rescues+g.T("   ·   ARCHIVE ENTRIES: ","   ·   档案条目：")+g.save.journal.Count+"\n"+g.T(rescues>0?"Survivors return to rebuild the waterways and gardens.":"Unreached homes remain silent; rebuilding will be slower.",rescues>0?"获救居民回到水道与庭院，参与重建。":"未获救的家园沉寂，重建将更艰难。"));if(Button(new Rect(150,730,600,65),g.T("REVIEW JOURNAL","回看日志")))g.OpenMenu("journal");if(Button(new Rect(850,730,600,65),g.T("RETURN TO TITLE","返回标题")))g.OpenMenu("title");}
}
}
