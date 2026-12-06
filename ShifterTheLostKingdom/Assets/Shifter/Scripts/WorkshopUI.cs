using UnityEngine;

namespace ShifterGame
{
    public sealed class WorkshopUI : MonoBehaviour
    {
        readonly Color ink = new Color(.035f,.067f,.075f,.94f);
        readonly Color washed = new Color(.10f,.16f,.17f,.96f);
        readonly Color paper = new Color(.98f,.94f,.83f);
        readonly Color muted = new Color(.77f,.81f,.76f);
        readonly Color brass = new Color(.94f,.70f,.39f);
        readonly string[] roles = {"Stone Vanguard","Light Mage","Frost Duelist","Vine Slinger","Shadow Striker"};
        readonly string[] skills = {"Stone Push","Guiding Light","Frost Jet","Vineweave","Shadowstep"};
        readonly string[] actions = {"Sweep with the hammer. Charge to shake the ground.","Fire a light bolt. Charge to cast a light orb.","Slash with the sword. Charge to unleash a frost blade.","Throw a vine net. Charge to widen its reach.","Hit on the throw and return. Fully charge for a follow-up."};
        readonly string[] details = {"Push a stone along the gold rails to make a crossing.","Summon an orb to reveal inscriptions. It stays with you when you shift.","Fire a jet of frost to freeze enemies or sluice wheels.","Grow a vine ladder at a maintenance anchor. Press F to climb.","Turn to shadow to move faster and slip through maintenance grates."};
        Texture2D cover, titleShade, chapterArt;
        readonly Texture2D[] portraits = new Texture2D[5];
        Font font, serif;
        GUIStyle label;
        bool recoveringChapter;
        readonly GUIContent textContent = new GUIContent();
        float w,h;
        ShifterSession S => ShifterSession.I;
        void Awake()
        {
            cover = Resources.Load<Texture2D>("Shifter/WorkshopTitle");
            if(S && S.IsCampaign) chapterArt=Resources.Load<Texture2D>("Shifter/Chronicle/"+ShifterSession.ChapterScenes[S.Chapter]);
            for (int i=0;i<5;i++) portraits[i]=Resources.Load<Texture2D>("Shifter/Portraits/"+ShifterPlayer.Names[i]);
            font = Resources.Load<Font>("Shifter/WorkshopSans");
            titleShade = new Texture2D(128,1,TextureFormat.RGBA32,false);
            titleShade.wrapMode=TextureWrapMode.Clamp;
            for (int i=0;i<128;i++) titleShade.SetPixel(i,0,new Color(.015f,.034f,.040f,.70f*(1-Mathf.SmoothStep(0,1,i/127f))));
            titleShade.Apply();
#if !UNITY_WEBGL || UNITY_EDITOR
            serif = Font.CreateDynamicFontFromOSFont(new[] {"Georgia","Baskerville","Times New Roman","Liberation Serif"}, 54);
#endif
        }

        void OnDestroy() { if(titleShade) Destroy(titleShade); if(serif) Destroy(serif); }

        void OnGUI()
        {
            if (!S) return;
            if (label==null) label = new GUIStyle(GUI.skin.label) {padding=new RectOffset(),margin=new RectOffset(),wordWrap=true};
            var matrix=GUI.matrix;
            float k = Mathf.Max(.25f, Mathf.Min(Screen.width/1080f,Screen.height/620f));
            w=Screen.width/k; h=Screen.height/k;
            GUI.matrix=Matrix4x4.Scale(new Vector3(k,k,1));
            switch(S.ScreenMode)
            {
                case ScreenState.Title: Title(); break;
                case ScreenState.Chapters: ChapterMenu(); break;
                case ScreenState.Prologue: Prologue(); break;
                case ScreenState.Playing: Hud(); break;
                case ScreenState.Wheel: Wheel(); break;
                case ScreenState.Pause: Dialog("Paused",ShifterSession.ChapterNames[S.Chapter],false); break;
                case ScreenState.Defeat: Dialog("Sigil Extinguished","Retry from your last checkpoint with all five forms at full health.",false); break;
                case ScreenState.Complete:
                    if(S.IsCampaign)
                    {
                        var end=ShifterChronicle.Chapters[S.Chapter];
                        Dialog(end.EndTitle,end.EndText,true);
                    }
                    else Dialog("Fivefold Trials Complete","Your training is complete. The royal aqueduct awaits.",true);
                    break;
                case ScreenState.Settings: SettingsPanel(); break;
            }
            GUI.matrix=matrix; GUI.color=Color.white;
        }
        void Fill(Rect r,Color c)
        {
            GUI.color=c; GUI.DrawTexture(r,Texture2D.whiteTexture); GUI.color=Color.white;
        }
        void Text(Rect r,string s,int size,Color color,TextAnchor align=TextAnchor.MiddleLeft,bool title=false)
        {
            label.font=title && serif ? serif : font;
            label.fontSize=size; label.alignment=align; label.fontStyle=FontStyle.Normal;
            label.normal.textColor=color;
            textContent.text=s;
            while (label.fontSize>12 && label.CalcHeight(textContent,r.width)>r.height)
                label.fontSize--;
            GUI.Label(r,textContent,label);
        }
        bool Button(Rect r,string s,bool hot=false,bool enabled=true)
        {
            bool hover=r.Contains(Event.current.mousePosition) && enabled;
            Fill(r,enabled ? (hot||hover ? brass : washed) : new Color(.12f,.16f,.16f,.88f));
            Fill(new Rect(r.x,r.y,r.width,1),enabled?brass:washed);
            Text(new Rect(r.x+16,r.y,r.width-32,r.height),s,17,enabled?(hot||hover?ink:paper):new Color(.54f,.59f,.56f));
            return enabled && GUI.Button(r,GUIContent.none,GUIStyle.none);
        }
        void Title()
        {
            if (cover) GUI.DrawTexture(new Rect(0,0,w,h),cover,ScaleMode.ScaleAndCrop);
            GUI.DrawTexture(new Rect(0,0,w*.66f,h),titleShade);
            float x=w*.072f, y=h*.13f;
            Fill(new Rect(x,y,54,3),brass);
            Text(new Rect(x,y+14,480,26),"THE SEVEN-CHAPTER CAMPAIGN",17,brass);
            Text(new Rect(x-3,y+44,510,84),"Shifter:",73,paper,TextAnchor.MiddleLeft,true);
            Text(new Rect(x,y+119,510,48),"The Lost Kingdom",39,paper,TextAnchor.MiddleLeft,true);
            float by=y+190;
            if(Button(new Rect(x,by,270,44),(S.CanContinueCampaign?"Continue · ":"Enter · ")+ShifterSession.ChapterNames[S.ContinueChapter],true)) S.StartChapter(S.ContinueChapter,S.CanContinueCampaign);
            if(Button(new Rect(x,by+52,270,38),"Tutorial · Ember Workshop")) S.StartTutorial(false);
            if(S.CanContinue && Button(new Rect(x,by+97,270,36),"Resume Tutorial")) S.StartTutorial(true);
            float chapterY = by+(S.CanContinue?141:97);
            if(Button(new Rect(x,chapterY,270,36),"Chapter Select")) { recoveringChapter = false; S.ShowChapters(); }
            float settingsY = chapterY+43;
#if UNITY_WEBGL && !UNITY_EDITOR
            if(Button(new Rect(x,settingsY,270,36),"Settings")) S.Settings();
#else
            if(Button(new Rect(x,settingsY,131,36),"Settings")) S.Settings();
            if(Button(new Rect(x+139,settingsY,131,36),"Quit")) Quit();
#endif
        }
        void ChapterMenu()
        {
            Fill(new Rect(0,0,w,h),ink);
            const float width=780;
            float x=(w-width)*.5f,y=(h-400)*.5f;
            Text(new Rect(x,y,width,49),"Chapter Select",34,paper);
            if (recoveringChapter)
                Text(new Rect(x,y+47,width,27),"Choose the last chapter you reached to reopen it from the beginning.",17,brass);
            for(int i=1;i<=ShifterSession.LastChapter;i++)
            {
                int column=(i-1)%2,row=(i-1)/2;
                string name="Chapter "+i+"    ·    "+ShifterSession.ChapterNames[i];
                bool locked = i > S.UnlockedChapter;
                if (locked && !recoveringChapter) name += "    ·    Locked";
                bool enabled = recoveringChapter ? locked : !locked;
                if(Button(new Rect(x+column*395,y+82+row*58,381,48),name,i==S.ContinueChapter,enabled))
                {
                    if (recoveringChapter) S.RecoverChapter(i);
                    else S.StartChapter(i,true);
                }
            }
            if(Button(new Rect(x,y+319,230,44),"Title Screen"))S.CloseChapters();
            if (S.UnlockedChapter < ShifterSession.LastChapter && Button(new Rect(x+250,y+319,305,44),recoveringChapter ? "Cancel recovery" : "Recover lost progress"))
                recoveringChapter = !recoveringChapter;
        }
        void Prologue()
        {
            var entry=ShifterChronicle.Chapters[S.Chapter];
            Color ivory=new Color(.96f,.91f,.80f), carbon=new Color(.08f,.14f,.15f), umber=new Color(.49f,.27f,.12f);
            Fill(new Rect(0,0,w,h),carbon);
            float width=Mathf.Min(w-72,1180),height=Mathf.Min(h-74,620);
            float x=(w-width)*.5f,y=(h-height)*.5f;
            float picture=width*.51f;
            Fill(new Rect(x,y,width,height),ivory);
            if(chapterArt)GUI.DrawTexture(new Rect(x,y,picture,height),chapterArt,ScaleMode.ScaleAndCrop);
            Fill(new Rect(x+picture-3,y,6,height),carbon);
            float left=x+picture+32, body=width-picture-64;
            Text(new Rect(left,y+24,body,26),"Chapter "+S.Chapter+"     /     "+ShifterSession.ChapterNames[S.Chapter],17,umber);
            Text(new Rect(left,y+65,body,61),entry.Heading,38,carbon);
            Text(new Rect(left,y+133,body,29),entry.Place,16,umber);
            Fill(new Rect(left,y+174,body,2),carbon);
            Text(new Rect(left,y+186,body,133),entry.Scene,19,carbon,TextAnchor.UpperLeft);
            Text(new Rect(left,y+326,body,25),entry.Speaker,15,umber);
            Text(new Rect(left,y+357,body,78),entry.Testimony,18,carbon,TextAnchor.UpperLeft);
            if(Button(new Rect(left,y+height-72,body,46),"Continue    /    Enter",true)) S.LeavePrologue();
        }
        void Portrait(Rect r,int i)
        {
            Fill(r,washed);
            if (portraits[i])
            {
                float visibleHeight = Mathf.Min(1, r.height/r.width);
                GUI.DrawTextureWithTexCoords(r,portraits[i],new Rect(0,1-visibleHeight,1,visibleHeight));
            }
            else Text(r,ShifterPlayer.Names[i].Substring(0,1),Mathf.RoundToInt(r.height*.60f),ShifterPlayer.Colors[i],TextAnchor.MiddleCenter,true);
        }
        void Hud()
        {
            var p=S.Player;if(!p)return;
            int f=p.Form; var c=ShifterPlayer.Colors[f];
            Fill(new Rect(18,15,223,59),ink);
            Portrait(new Rect(21,18,52,52),f);
            Text(new Rect(82,17,82,26),ShifterPlayer.Names[f],21,paper,TextAnchor.MiddleLeft,true);
            Text(new Rect(150,21,82,18),Mathf.CeilToInt(p.Health[f])+" / "+ShifterPlayer.MaxHealth[f],13,paper,TextAnchor.MiddleRight);
            Fill(new Rect(82,48,149,8),washed);Fill(new Rect(82,48,149*Mathf.Clamp01(p.Health[f]/ShifterPlayer.MaxHealth[f]),8),c);
            if(S.HasSigil)
            {
                int n=0;
                for(int i=0;i<5;i++) if(i!=f)
                {
                    float x=18+n++*39;
                    Portrait(new Rect(x,81,35,34),i);
                    Fill(new Rect(x,113,35,3),washed);
                    Fill(new Rect(x,113,35*Mathf.Clamp01(p.Health[i]/ShifterPlayer.MaxHealth[i]),3),ShifterPlayer.Colors[i]);
                }
            }
            ObjectivePanel();
            string prompt=S.Level.Prompt;
            if (!string.IsNullOrEmpty(prompt))
            {
                Fill(new Rect(w*.5f-270,h-83,540,37),ink);
                Text(new Rect(w*.5f-258,h-81,516,33),prompt,15,paper,TextAnchor.MiddleCenter);
            }
            if (!string.IsNullOrEmpty(S.Message) && Time.unscaledTime<S.MessageUntil)
            {
                float bottom = string.IsNullOrEmpty(prompt) ? h-46 : h-89;
                Rect notice = new Rect((w-620)*.5f, bottom-62, 620, 62);
                Fill(notice, ink);
                Text(new Rect(notice.x+14, notice.y+3, notice.width-28, notice.height-6),
                    S.Message, 18, paper, TextAnchor.MiddleCenter);
            }
            if(S.HasSigil)
            {
                float sec=Mathf.Max(0,p.ReadyAt[f]-Time.time);
                Fill(new Rect(18,h-104,156,49),ink);
                Text(new Rect(29,h-102,135,25),"E  ·  "+skills[f],16,c);
                string state=sec<=0?"Ready":sec.ToString("0.0")+"s";
                if(p.ShadowLeft>0) state+="  /  Shadow "+p.ShadowLeft.ToString("0");
                else if(p.LightLeft>0) state+="  /  Light "+p.LightLeft.ToString("0");
                Text(new Rect(29,h-79,141,19),state,12,muted);
                if(p.Charging)
                {
                    var point=S.View.WorldToScreenPoint(p.transform.position+Vector3.up*2.7f);
                    float gx=point.x*w/Screen.width,gy=h-point.y*h/Screen.height;
                    Fill(new Rect(gx-37,gy,74,7),ink);Fill(new Rect(gx-35,gy+2,70*p.Charge01,3),brass);
                }
            }
            if(S.IsCampaign) return;
            Fill(new Rect(0,h-36,w,36),new Color(.025f,.05f,.058f,.93f));
            string controls=S.HasSigil?"WASD Move    Space Jump    LMB Attack / Charge    RMB Aim    Shift Tap / Hold to Choose    E Ability    F Interact    Esc Pause"
                :"WASD  Move      Space  Jump      F  Interact      Esc  Pause";
            Text(new Rect(12,h-35,w-24,32),controls,14,muted,TextAnchor.MiddleCenter);
        }
        void ObjectivePanel()
        {
            var level=S.Level;
            if(S.IsCampaign)
            {
                float left=w-365;
                Fill(new Rect(left,15,347,93),ink);
                Fill(new Rect(left,15,4,93),brass);
                Text(new Rect(left+15,20,318,24),ShifterSession.ChapterNames[S.Chapter]+"   /   "+(level.AnnexActive?level.AnnexArea:level.StoryArea),15,brass);
                Text(new Rect(left+15,45,318,55),level.Objective,16,paper);
                var boss=level.StoryBoss;
                if(boss && boss.Alive)
                {
                    float hp=Mathf.Clamp01(boss.Health/boss.Maximum);
                    Fill(new Rect(left,113,347,51),ink);
                    Text(new Rect(left+15,115,183,25),level.StoryBossName,16,paper);
                    Text(new Rect(left+196,115,135,25),Mathf.CeilToInt(boss.Health)+" / "+Mathf.CeilToInt(boss.Maximum),14,muted,TextAnchor.MiddleRight);
                    Fill(new Rect(left+15,144,317,8),washed);
                    Fill(new Rect(left+15,144,317*hp,8),new Color(.89f,.38f,.21f));
                }
                return;
            }
            int lesson=level.ActiveLesson;
            const float width=330;
            float x=w-width-18;
            bool training=lesson>=0 && lesson<5;
            float height=training?133:77;
            Fill(new Rect(x,15,width,height),ink);
            Color accent=training?ShifterPlayer.Colors[lesson]:brass;
            Fill(new Rect(x,15,4,height),accent);
            string head=training ? (lesson+1)+" / 5    "+ShifterPlayer.Names[lesson]+"   ·   "+level.LessonName :
                lesson==5 ? "Ember Workshop   /   Final Trial" : "EMBER WORKSHOP";
            Text(new Rect(x+15,20,width-27,24),head,14,accent);
            Text(new Rect(x+15,44,width-28,43),level.Objective,15,paper);
            if(!training)return;
            Text(new Rect(x+16,91,140,18),level.LessonSkillDone?"Ability · Complete":"Ability · In progress",12,level.LessonSkillDone?accent:muted);
            Text(new Rect(x+155,91,163,18),level.LessonHitDone?"Weapon hit · Complete":"Weapon hit · In progress",12,level.LessonHitDone?accent:muted);
            for(int i=0;i<5;i++)
            {
                float segment=(width-44)/5;
                Fill(new Rect(x+15+i*(segment+3),121,segment,3),i<=lesson?ShifterPlayer.Colors[i]:washed);
            }
        }
        void Wheel()
        {
            Fill(new Rect(0,0,w,h),new Color(.025f,.047f,.052f,.90f));
            float top=h*.5f-185, left=w*.5f-490;
            Text(new Rect(left,top-58,700,47),"Choose Your Form",32,paper);
            Text(new Rect(left,top-12,960,30),"Use the mouse or arrow keys to select a hero. Release Shift to confirm, or press 1–5 to choose directly.",15,muted);
            for(int i=0;i<5;i++)
            {
                Rect r=new Rect(left+i*198,top+45,184,245);
                var mouse = UnityEngine.InputSystem.Mouse.current;
                if(mouse!=null && mouse.delta.ReadValue().sqrMagnitude>.04f && r.Contains(Event.current.mousePosition)) S.WheelChoice=i;
                bool selected=S.WheelChoice==i;var c=ShifterPlayer.Colors[i];
                Fill(r,selected?brass:washed);
                var inner=new Rect(r.x+2,r.y+2,r.width-4,r.height-4);Fill(inner,ink);
                Portrait(new Rect(r.x+3,r.y+3,r.width-6,146),i);
                Fill(new Rect(r.x+3,r.y+149,r.width-6,3),c);
                Text(new Rect(r.x+12,r.y+154,r.width-24,34),ShifterPlayer.Names[i],25,paper,TextAnchor.MiddleLeft,true);
                Text(new Rect(r.x+12,r.y+189,r.width-24,23),roles[i]+"  ·  "+Mathf.CeilToInt(S.Player.Health[i])+" HP",14,muted);
                float sec=Mathf.Max(0,S.Player.ReadyAt[i]-Time.time);
                Text(new Rect(r.x+12,r.y+214,r.width-24,24),sec<=0?"E  Ready":"E  "+sec.ToString("0.0")+"s",13,c);
                if(GUI.Button(r,GUIContent.none,GUIStyle.none)){S.Choose(i);return;}
            }
            int f=S.WheelChoice;
            Text(new Rect(left,top+313,980,28),actions[f]+"    ·    E "+skills[f],18,brass);
            Text(new Rect(left,top+348,980,45),details[f],17,paper);
        }
        void Dialog(string heading,string description,bool complete)
        {
            Fill(new Rect(0,0,w,h),new Color(.02f,.04f,.05f,.75f));
            float dialogHeight=complete?380:325;
            float x=(w-465)/2,y=(h-dialogHeight)/2;
            Fill(new Rect(x,y,465,dialogHeight),ink); Fill(new Rect(x,y,465,3),brass);
            Text(new Rect(x+30,y+19,408,35),S.IsCampaign?"SHIFTER  /  CHAPTER "+S.Chapter:"EMBER WORKSHOP",18,brass,TextAnchor.MiddleLeft,true);
            Text(new Rect(x+30,y+64,410,55),heading,33,paper);
            Text(new Rect(x+30,y+122,410,complete?96:41),description,16,muted,TextAnchor.UpperLeft);
            if (S.ScreenMode==ScreenState.Pause)
            {
                if(Button(new Rect(x+30,y+180,190,43),"Resume",true)) S.Resume();
                if(Button(new Rect(x+237,y+180,190,43),"Settings")) S.Settings();
                Text(new Rect(x+30,y+283,407,33),"WASD Move   Shift Change form   LMB Attack   E Ability   F Interact",13,muted);
                if(S.IsCampaign)
                {
                    if(Button(new Rect(x+30,y+236,190,43),"Revisit Prologue"))S.ReadPrologueAgain();
                    if(Button(new Rect(x+237,y+236,190,43),"Title Screen"))S.ToTitle();
                }
                else if(Button(new Rect(x+30,y+236,397,43),"Title Screen")) S.ToTitle();
            }
            else if(complete)
            {
                if(Button(new Rect(x+30,y+233,397,43),S.Chapter==ShifterSession.LastChapter?"Title Screen":"Next · "+ShifterSession.ChapterNames[Mathf.Min(ShifterSession.LastChapter,S.Chapter+1)],true))
                { S.AdvanceChapter(); }
                if(Button(new Rect(x+30,y+290,397,43),S.IsCampaign?"Replay Chapter":"Title Screen"))
                { if(S.IsCampaign) S.StartChapter(S.Chapter,false); else S.ToTitle(); }
            }
            else
            {
                if(Button(new Rect(x+30,y+180,397,43),"Retry from Checkpoint",true)) S.Retry();
                if(Button(new Rect(x+30,y+236,397,43),"Title Screen")) S.ToTitle();
            }
        }
        void SettingsPanel()
        {
            Fill(new Rect(0,0,w,h),ink);
            float x=(w-436)*.5f,y=(h-335)*.5f;
            Text(new Rect(x,y,436,50),"Audio Settings",34,paper);
            ShifterSession.Master=Slider("Master",ShifterSession.Master,x,y+72);
            ShifterSession.Music=Slider("Music",ShifterSession.Music,x,y+124);
            ShifterSession.Effects=Slider("Effects",ShifterSession.Effects,x,y+176);
            if(Button(new Rect(x,y+254,436,43),"Save and Return",true)) S.CloseSettings();
        }
        float Slider(string s,float v,float x,float y)
        {
            Text(new Rect(x,y,90,30),s,16,paper);
            Text(new Rect(x+370,y,66,30),Mathf.RoundToInt(v*100)+"%",15,brass,TextAnchor.MiddleRight);
            return GUI.HorizontalSlider(new Rect(x+99,y+9,260,25),v,0,1);
        }
        static void Quit()
        {
#if UNITY_EDITOR
            UnityEditor.EditorApplication.isPlaying=false;
#else
            Application.Quit();
#endif
        }
    }
}
