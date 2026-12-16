using UnityEngine;

namespace RealmOfInk.Combat.Integration
{
    public sealed partial class CombatJourney
    {
        public bool Paused { get; private set; }
        public int Objective => State==Phase.Cleared?5:State==Phase.Battle || opened?4:
            pack==null || !pack.North && !pack.Cleared?1:crossing && crossing.Built?3:2;
        float savedSpeed;
        bool savedAudio,confirmRestart,savedVisible;
        CursorLockMode savedLock;
        int resumeFrame=-1;

        public int Briefing { get; private set; }
        int lastBriefing;
        bool readingControls,briefingAudit;
        static readonly Rect pauseButton=new(1056,650,199,46);

        // The IMGUI overlay is letterboxed. Input.mousePosition starts at the lower left.
        public static bool OverPause(Vector2 pointer,int width,int height)=>OverButton(pauseButton,pointer,width,height);

        static bool OverButton(Rect button,Vector2 pointer,int width,int height)
        {
            float scale=Mathf.Min(width/1280f,height/720f);
            if(scale<=0) return false;
            var point=new Vector2(pointer.x-width*.5f,height*.5f-pointer.y)/scale+new Vector2(640,360);
            return button.Contains(point);
        }

        bool PointerOnPause=>Cursor.lockState!=CursorLockMode.Locked &&
            OverPause(Input.mousePosition,Screen.width,Screen.height);

        bool MenuInput()
        {
            if(State==Phase.Loading || smoke) return false;
            bool esc=Input.GetKeyDown(KeyCode.Escape);
            if(Briefing!=0)
            {
                if(esc) { readingControls=!readingControls; confirmRestart=false; }
                if(!readingControls && State==Phase.Courtyard && Input.GetKeyDown(KeyCode.F8)) StartDemo();
                return true;
            }
            bool wheel=Input.GetMouseButtonDown(2);
            bool click=!Practicing && !Paused && PointerOnPause && Input.GetMouseButtonDown(0);
            if(esc || wheel || click) SetPaused(!Paused);
            return Paused || resumeFrame==Time.frameCount;
        }

        bool NeedBriefing(int chapter)=>lastBriefing<chapter && !inspect && !smoke &&
            (!Automatic || briefingAudit) && !recording;

        void Introduce(int chapter)
        {
            if(!NeedBriefing(chapter)) return;
            lastBriefing=Briefing=chapter;
            if(chapter==1 || chapter==4)
                trial.View.transform.rotation*=Quaternion.Euler(chapter==1?10:5,0,0);
            SetPaused(true);
        }

        public void ContinueBriefing()
        {
            if(Briefing==0) return;
            SetPaused(false);
        }

        static readonly string[] places={"计算机学院  ·  神笔初醒","康乐园河岸","南校园北门","怀士堂"};
        static readonly string[] story={
            "2124 年，中山大学建校二百周年。你用神笔在「山河」中画出万物。\n午夜一到，AI 就会用它生成的完美世界覆盖所有原始档案。",
            "霓虹碎了，康乐园的晨光落回水面。你还记得脚下这座桥，\n可在「山河」重建的校园里，它只剩下两岸的落脚处。",
            "最后一笔落下，桥身浮出水面。北门上空传来一声长鸣，\n大鹏收起双翼，正沿着你刚画出的桥俯冲而来。",
            "怀士堂前，砖瓦与草木正洇成一卷彩墨。苍龙护住了长卷的末端，\n那里还留着无数人亲手写下的名字。赶在午夜前，保住这一卷真迹。"
        };
        static readonly string[] cues={
            "按住左键画出长笔，松手击破花潮。\n红棉兽压低前爪时，向侧面跑开。",
            "右键展开画卷，从一枚金环起笔。\n按住左键连到另一枚金环，松手成桥。",
            "用浓墨迎击羽刃。大鹏贴地扫翼时，\n向前冲或后撤。取胜后直穿北门。",
            "横移避开俯冲，趁苍龙收势击中龙首。\n第二阶段留意落雷与连续冲撞。"
        };

        int lastStep;
        void EndRun()
        {
            lastStep=battle.Steps;
            Change(Phase.Defeat);
            SetPaused(true);
        }

        public void SetPaused(bool value)
        {
            if(value==Paused || value && (State==Phase.Loading || smoke && State!=Phase.Defeat)) return;
            Paused=value;
            Debug.Log($"Journey pause={value} phase={State} practice={Practice} briefing={Briefing} firstPerson={FirstPerson}");
            confirmRestart=false;
            if(value)
            {
                savedSpeed=Time.timeScale;
                savedAudio=AudioListener.pause;
                savedLock=Cursor.lockState;
                savedVisible=Cursor.visible;
                eyes.Release();
                Cursor.lockState=CursorLockMode.None;
                Cursor.visible=true;
                Time.timeScale=0;
                AudioListener.pause=true;
                reader.Suspend();
                if(!Automatic) crossing.InterruptStroke();
            }
            else
            {
                Briefing=0;
                readingControls=false;
                Time.timeScale=savedSpeed;
                AudioListener.pause=savedAudio;
                Cursor.lockState=savedLock;
                Cursor.visible=savedVisible;
                resumeFrame=Time.frameCount;
            }
        }

        static readonly string[] numbers={"壹","贰","叁","肆"};
        static readonly string[] names={"打破赛博封锁","挥墨架桥","击退大鹏","水墨之战"};
        static readonly string[] tasks={
            "击败学院前的红棉镇灵兽，让夜幕碎开。",
            "走到河岸，连起两岸金环，画出一座桥。",
            "躲开扫翼，击退大鹏，沿桥穿过北门。",
            "穿过北门，在怀士堂前击败苍龙，复原康乐园。"
        };

        void PausePanel()
        {
            var previousMatrix=GUI.matrix;
            int previousDepth=GUI.depth;
            GUI.depth=-100;
            float scale=Mathf.Min(Screen.width/1280f,Screen.height/720f);
            var origin=new Vector3((Screen.width-1280*scale)/2,(Screen.height-720*scale)/2,0);
            GUI.matrix=Matrix4x4.TRS(origin,Quaternion.identity,Vector3.one*scale);
            Color gold=new(1,.78f,.47f), paper=new(.97f,.95f,.87f), jade=new(.39f,.91f,.8f),
                  quiet=new(.68f,.76f,.79f), line=new(.32f,.46f,.49f,.46f);
            void Fill(float x,float y,float w,float h,Color color)
            {
                GUI.color=color;
                GUI.DrawTexture(new Rect(x,y,w,h),Texture2D.whiteTexture);
                GUI.color=Color.white;
            }
            void Write(float x,float y,string text,int size,Color color,float width=590,float height=0)
            {
                style.fontSize=size;
                style.normal.textColor=color;
                GUI.Label(new Rect(x,y,width,height>0?height:size+12),text,style);
            }
            bool Button(float x,float w,string label,Color fill,Color text,float y=586)
            {
                var rect=new Rect(x,y,w,52);
                bool hot=rect.Contains(Event.current.mousePosition);
                bool chosen=GUI.Button(rect,GUIContent.none,GUIStyle.none);
                Fill(x,y,w,52,hot?Color.Lerp(fill,Color.white,.2f):fill);
                style.alignment=TextAnchor.MiddleCenter;
                style.fontSize=19;
                style.normal.textColor=text;
                GUI.Label(rect,label,style);
                return chosen;
            }
            if(State==Phase.Defeat)
            {
                int n=Objective-1;
                Fill(-origin.x/scale,-origin.y/scale,Screen.width/scale,Screen.height/scale,new Color(.013f,.023f,.038f,.68f));
                Fill(328,194,624,332,new Color(.023f,.058f,.081f,.96f));
                Fill(328,194,624,2,new Color(.83f,.33f,.21f));
                style.alignment=TextAnchor.MiddleCenter;
                Text(224,places[n]+"    /    "+names[n],18,gold);
                Text(267,"试炼未竟",42,paper);
                Text(343,n==0?"看准红棉兽压肩的瞬间，横移躲开猛扑。":
                     n==2?"大鹏低空扫翼时，沿桥向前冲或后撤。":"苍龙俯冲时，横移避开龙首，趁收势反击。",20,paper);
                Text(381,"满血返回计算机学院，重新开始三场战斗。",17,quiet);
                bool again=Button(520,240,"从头重来",gold,new Color(.05f,.08f,.1f),434);
                GUI.matrix=previousMatrix;
                GUI.depth=previousDepth;
                if(again) RestartJourney();
                return;
            }
            if(Briefing!=0 && !readingControls)
            {
                int n=Briefing-1;
                Color accent=n==0?jade:n==3?new Color(1,.59f,.39f):gold;
                Fill(-origin.x/scale,-origin.y/scale,Screen.width/scale,Screen.height/scale,new Color(.012f,.024f,.049f,.18f));
                GUI.matrix*=Matrix4x4.Translate(Vector3.up*24);
                Fill(63,418,1154,252,new Color(.025f,.062f,.092f,.964f));
                Fill(63,418,1154,2,new Color(.48f,.53f,.52f,.64f));
                Fill(63,418,125,3,accent);
                Fill(772,452,1,180,line);
                style.alignment=TextAnchor.MiddleLeft;
                Write(103,442,places[n],20,accent);
                Write(103,483,names[n],36,paper);
                Write(103,551,story[n],19,paper,655,85);
                Write(811,444,n==1?"落笔":"应战",18,accent);
                Write(811,484,cues[n],18,paper,376,72);
                for(int j=0;j<4;j++) Fill(621+j*28,458,21,4,j<=n?accent:line);
                bool controls=Button(811,152,"查看操作",new Color(.115f,.2f,.24f),paper);
                bool proceed=Button(981,194,"继续",accent,new Color(.06f,.092f,.123f));
                style.alignment=TextAnchor.MiddleCenter;
                GUI.matrix=previousMatrix;
                GUI.depth=previousDepth;
                if(controls) readingControls=true;
                if(proceed) ContinueBriefing();
                return;
            }
            Fill(-origin.x/scale,-origin.y/scale,Screen.width/scale,Screen.height/scale,new Color(.01f,.022f,.044f,.66f));
            Fill(94,53,1092,614,new Color(.028f,.071f,.106f,.965f));
            Fill(94,53,1092,3,gold);
            style.alignment=TextAnchor.MiddleLeft;
            Write(139,78,"山河入墨",34,paper);
            Write(317,89,"已暂停",19,gold);
            Write(992,91,Briefing!=0?"ESC    返回介绍":"ESC    返回游戏",16,quiet);
            Fill(142,143,996,1,line);
            Fill(637,173,1,365,line);
            Write(144,159,"任务进度",22,gold);
            Write(678,159,"操作",22,gold);
            for(int i=0;i<4;i++)
            {
                int y=211+i*83;
                bool done=Objective>i+1, active=Objective==i+1;
                if(active)
                {
                    Fill(142,y,466,74,new Color(.08f,.2f,.245f));
                    Fill(142,y,3,74,gold);
                }
                Write(160,y+5,numbers[i],19,active?gold:quiet);
                Write(204,y+4,names[i],20,active?paper:quiet);
                Write(527,y+6,done?"已完成":active?"进行中":"",16,done?jade:gold);
                Write(204,y+36,tasks[i],16,active?paper:quiet);
            }
            void Row(int i,string key,string text)
            {
                Write(680,207+i*37,key,17,jade);
                Write(836,207+i*37,text,17,paper);
            }
            Row(0,"W A S D  /  Shift","移动  /  学院和河岸加速");
            Row(1,"鼠标","移动转头，按住左键时固定朝向");
            Row(2,"左键","按住画，松开发射。长笔威力更大");
            Row(3,"右键","在河岸展开或收起架桥画卷");
            Row(4,"Tab  /  退格","多笔绘制  /  撤销一笔，右键施放");
            Row(5,"Alt  /  中键  /  N","释放光标  /  第一人称暂停  /  起伏");
            Row(6,"R  /  F6","怀士堂切换彩墨  /  留影");
            Row(7,"G  /  H  /  F2","图形参数  /  彩铅  /  学院平面反射");
            Row(8,"M  /  F8","静音  /  学院或河岸自动演示");
            Fill(142,561,996,1,line);
            Write(143,579,confirmRestart?"将从计算机学院重新开始，当前进度会清空。":
                State==Phase.Cleared?"康乐园已复原。移动鼠标环视，右键重新游历。":
                "回墨约半秒。等墨条蓄满，再挥出长笔。",18,gold);
            Write(143,611,confirmRestart?"选择右侧按钮可保留当前进度。":
                "长笔攻击，画圈只生成墨盾。护体 1.25 秒，冷却 2.5 秒。",16,quiet);
            bool restart=Button(742,180,confirmRestart?"确认重来":"从头开始",new Color(.115f,.2f,.24f),paper);
            bool resume=Button(936,202,Briefing!=0?"返回介绍":"继续游历",gold,new Color(.06f,.092f,.123f));
            style.alignment=TextAnchor.MiddleCenter;
            GUI.matrix=previousMatrix;
            GUI.depth=previousDepth;
            if(resume)
            {
                if(Briefing!=0) { readingControls=false; confirmRestart=false; }
                else SetPaused(false);
            }
            if(restart)
            {
                if(confirmRestart) { SetPaused(false); RestartJourney(); }
                else confirmRestart=true;
            }
        }

        void JourneyStrip(Color gold,Color paper)
        {
            if(State==Phase.Loading) return;
            if(!smoke && !recording)
            {
                var r=pauseButton;
                bool hot=PointerOnPause;
                GUI.color=hot?gold:new Color(.025f,.067f,.1f,.94f);
                GUI.DrawTexture(r,Texture2D.whiteTexture);
                GUI.color=hot?new Color(.05f,.105f,.14f):gold;
                GUI.DrawTexture(new Rect(r.x+18,r.y+14,4,18),Texture2D.whiteTexture);
                GUI.DrawTexture(new Rect(r.x+27,r.y+14,4,18),Texture2D.whiteTexture);
                style.normal.textColor=hot?GUI.color:paper;
                GUI.color=Color.white;
                style.fontSize=16;
                GUI.Label(new Rect(r.x+36,r.y,r.width-38,r.height),"暂停    中键 / Esc",style);
            }
            if(Practicing) return;
            if(State==Phase.Courtyard && !pack.Failed && !pack.Cleared || State==Phase.Battle)
            {
                float delay=State==Phase.Battle?battle.Fight.GuardRecovery:pack.Parry;
                float charge=reader.Readiness;
                Band(36,116,266,35);
                style.fontSize=15;
                style.normal.textColor=paper;
                GUI.Label(new Rect(45,116,47,35),"墨",style);
                GUI.color=new Color(.18f,.3f,.34f);
                GUI.DrawTexture(new Rect(88,130,105,6),Texture2D.whiteTexture);
                GUI.color=charge<1?gold:new Color(.4f,.94f,.84f);
                GUI.DrawTexture(new Rect(88,130,105*charge,6),Texture2D.whiteTexture);
                GUI.color=Color.white;
                GUI.Label(new Rect(199,116,97,35),delay>0?$"冷却 {delay:F1}s":"闭环就绪",style);
            }
            if(reader.Multi && (State==Phase.Courtyard || State==Phase.Battle))
            {
                Band(366,655,548,40);
                Text(659,reader.Feedback,16,paper);
            }
        }
    }
}
