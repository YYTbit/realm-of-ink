using UnityEngine;

namespace RealmOfInk.Combat.Integration
{
    public sealed partial class CombatJourney
    {
        public bool Paused { get; private set; }
        public int Objective => State==Phase.Cleared?5:State==Phase.Battle || State==Phase.Defeat || opened?4:
            pack==null || !pack.North && !pack.Cleared?1:crossing && crossing.Built?3:2;
        float savedSpeed;
        bool savedAudio,confirmRestart,savedVisible;
        CursorLockMode savedLock;
        int resumeFrame=-1;

        public void SetPaused(bool value)
        {
            if(value==Paused || value && (State==Phase.Loading || smoke)) return;
            Paused=value;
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
                crossing.InterruptStroke();
            }
            else
            {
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
            void Write(float x,float y,string text,int size,Color color)
            {
                style.fontSize=size;
                style.normal.textColor=color;
                GUI.Label(new Rect(x,y,590,size+12),text,style);
            }
            bool Button(float x,float w,string label,Color fill,Color text)
            {
                var rect=new Rect(x,586,w,52);
                bool hot=rect.Contains(Event.current.mousePosition);
                bool chosen=GUI.Button(rect,GUIContent.none,GUIStyle.none);
                Fill(x,586,w,52,hot?Color.Lerp(fill,Color.white,.2f):fill);
                style.alignment=TextAnchor.MiddleCenter;
                style.fontSize=19;
                style.normal.textColor=text;
                GUI.Label(rect,label,style);
                return chosen;
            }
            Fill(-origin.x/scale,-origin.y/scale,Screen.width/scale,Screen.height/scale,new Color(.01f,.022f,.044f,.66f));
            Fill(94,53,1092,614,new Color(.028f,.071f,.106f,.965f));
            Fill(94,53,1092,3,gold);
            style.alignment=TextAnchor.MiddleLeft;
            Write(139,78,"山河入墨",34,paper);
            Write(317,89,"已暂停",19,gold);
            Write(992,91,"ESC    返回游戏",16,quiet);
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
            Row(1,"鼠标  /  I","转头  /  切换视角，第三人称中键转向");
            Row(2,"左键","按住画，松开发射。长笔威力更大");
            Row(3,"右键","在河岸展开或收起架桥画卷");
            Row(4,"Tab  /  退格","多笔绘制  /  撤销一笔，右键施放");
            Row(5,"Alt  /  N","释放光标  /  切换走路起伏");
            Row(6,"R  /  F6","怀士堂切换彩墨  /  留影");
            Row(7,"G  /  H  /  F2","图形参数  /  彩铅  /  学院平面反射");
            Row(8,"M  /  F8","静音  /  学院或河岸自动演示");
            Fill(142,561,996,1,line);
            Write(143,579,confirmRestart?"将从计算机学院重新开始，当前进度会清空。":
                State==Phase.Cleared?"康乐园已复原。左键拖动环视，右键重新游历。":
                "回墨约半秒。等墨条蓄满，再挥出长笔。",18,gold);
            Write(143,611,confirmRestart?"选择继续游历可保留当前进度。":
                "闭环命中可护体，冷却 2.5 秒。苍龙收势时伤害提升一半。",16,quiet);
            bool restart=Button(742,180,confirmRestart?"确认重来":"从头开始",new Color(.115f,.2f,.24f),paper);
            bool resume=Button(936,202,"继续游历",gold,new Color(.06f,.092f,.123f));
            style.alignment=TextAnchor.MiddleCenter;
            GUI.matrix=previousMatrix;
            GUI.depth=previousDepth;
            if(resume) SetPaused(false);
            if(restart)
            {
                if(confirmRestart) { SetPaused(false); RestartJourney(); }
                else confirmRestart=true;
            }
        }

        void JourneyStrip(Color gold,Color paper)
        {
            if(State==Phase.Loading) return;
            if(!Automatic)
            {
                Band(1106,655,150,39);
                style.fontSize=16;
                style.normal.textColor=paper;
                GUI.Label(new Rect(1106,655,150,39),"Esc   暂停与操作",style);
            }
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
                GUI.Label(new Rect(199,116,97,35),delay>0?$"护体 {delay:F1}s":"闭环就绪",style);
            }
            if(reader.Multi && (State==Phase.Courtyard || State==Phase.Battle))
            {
                Band(366,655,548,40);
                Text(659,reader.Feedback,16,paper);
            }
        }
    }
}
