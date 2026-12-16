using UnityEngine;

namespace RealmOfInk.Combat.Integration
{
    public sealed partial class CombatJourney
    {
        public enum Lesson { None, Stroke, Loop, Complete }
        public Lesson Practice { get; private set; }
        bool Practicing=>Practice!=Lesson.None;
        bool practiceSeen,inFlight;
        bool CanPractice=>!inFlight && Practice!=Lesson.Complete && reader.Readiness>=1;
        float launched,finishAt;
        string correction;
        static readonly Rect skip=new(36,650,164,46);

        void BeginPractice()
        {
            Practice=Lesson.Stroke;
            trial.HoldForPractice=true;
            Cursor.lockState=CursorLockMode.None;
            Cursor.visible=true;
        }

        public void SkipPractice()
        {
            if(!Practicing || Paused) return;
            practiceSeen=true;
            Practice=Lesson.None;
            trial.HoldForPractice=false;
            sky.Storm.ResetWaves();
            reader.Reset();
            reader.Suspend();
            pack.Guard=0;
            Debug.Log("Journey practice ended");
        }

        void LaunchPractice()
        {
            correction=null;
            if(reader.Closed || Practice==Lesson.Loop)
            {
                if(Practice==Lesson.Stroke) correction="画一条线，起笔和收笔要分开";
                else if(!reader.Closed) correction="再画大一点，绕一圈回到起笔处再松手";
                else
                {
                    Practice=Lesson.Complete;
                    finishAt=Time.time+Encounter.GuardDuration;
                    pack.Guard=Encounter.GuardDuration;
                    sound.Play("Veil",.19f);
                    Debug.Log("Journey practice shield raised");
                }
                reader.Suspend();
                return;
            }
            launched=Time.time;
            inFlight=true;
            sky.Storm.Draw(reader,trial.View,sky.World(pack.Position[pack.Focus]));
        }

        void PracticeInput()
        {
            if(Input.GetKeyDown(KeyCode.F8)) { StartDemo(); return; }
            if(Practice==Lesson.Complete)
            {
                if(Time.time>=finishAt) SkipPractice();
                return;
            }
            if(inFlight)
            {
                var hit=sky.Storm.Travel(Mathf.Min(.1f,Time.deltaTime),pack,true);
                if(hit==null && Time.time-launched<1.8f) return;
                inFlight=false;
                sky.Storm.ResetWaves();
                if(hit==null || hit.Target!=pack.Focus) correction="再试一次，把笔迹画得紧凑些";
                else if(Practice==Lesson.Stroke)
                {
                    Practice=Lesson.Loop;
                    Debug.Log("Journey practice stroke hit");
                }
                reader.Suspend();
                return;
            }
        }

        // Free-cursor practice uses the event coordinates, preserving intermediate drag samples.
        void PracticePointer(Event e)
        {
            if(e.button!=0 || resumeFrame==Time.frameCount) return;
            bool down=e.type==EventType.MouseDown, up=e.type==EventType.MouseUp;
            if(!down && e.type!=EventType.MouseDrag && !up) return;
            if(down)
            {
                var pointer=new Vector2(e.mousePosition.x,Screen.height-e.mousePosition.y);
                if(OverButton(skip,pointer,Screen.width,Screen.height)) { SkipPractice(); e.Use(); return; }
            }
            if(!CanPractice || !down && !reader.Drawing) return;
            if(down)
            {
                correction=null;
                sound.Play("Brush",.38f);
            }
            reader.ReadPointer(1,e.mousePosition,down,!up,up);
            if(reader.Cast) LaunchPractice();
            else if(up) correction="按住左键拖出一段距离，再松手";
            e.Use();
        }

        void PracticePanel(Color gold,Color paper)
        {
            Color jade=new(.39f,.94f,.84f);
            bool first=Practice==Lesson.Stroke, done=Practice==Lesson.Complete;
            Band(375,32,530,104);
            Text(42,done?"护体生效":first?"试笔    1 / 2     挥墨":"试笔    2 / 2     回环",24,gold);
            string hint=done?"画圈只防御，长笔攻击。墨盾冷却 2.5 秒":inFlight?"墨浪已出手":!CanPractice?"命中！等墨条回满，再画下一笔":
                correction??(first?"按住鼠标左键，沿光点拖动，松手发射":"按住左键画个大圈，回到起点再松手");
            Text(84,hint,19,paper);
            GUI.color=new Color(.21f,.33f,.38f);
            GUI.DrawTexture(new Rect(435,122,410,4),Texture2D.whiteTexture);
            GUI.color=jade;
            GUI.DrawTexture(new Rect(435,122,410*reader.Readiness,4),Texture2D.whiteTexture);
            GUI.color=Color.white;
            if(CanPractice)
            {
                Vector2 Point(float t)
                {
                    float a=t*Mathf.PI*2;
                    return first?new Vector2(434+412*t,417-111*t+30*Mathf.Sin(a)):
                        new Vector2(640+112*Mathf.Sin(a),362-112*Mathf.Cos(a));
                }
                void Dot(Vector2 p,float radius,Color color)
                {
                    var rect=new Rect(p.x-radius,p.y-radius,2*radius,2*radius);
                    GUI.DrawTexture(rect,Texture2D.whiteTexture,ScaleMode.StretchToFill,true,0,color,0,radius);
                }
                int count=first?27:44;
                for(int n=0;n<count;n++)
                {
                    var point=Point((float)n/count);
                    Dot(point,4,new Color(.03f,.08f,.11f,.75f));
                    Dot(point,2.6f,paper);
                }
                Dot(Point(0),11,gold);
                Dot(Point(0),6,new Color(.04f,.09f,.13f));
                if(!reader.Drawing)
                {
                    var tip=Point(Mathf.Clamp01(Mathf.Repeat(Time.time*.48f,1)*1.32f));
                    Dot(tip,16,new Color(.29f,1,.88f,.32f));
                    Dot(tip,8,jade);
                }
            }
            Band(388,614,504,49);
            Text(622,first?"练习时自动瞄准。实战中先转头对准目标，再落笔。":
                "笔画越长，墨浪越强。等墨条回满再出手。",17,paper);
            Band(skip.x,skip.y,skip.width,skip.height);
            style.fontSize=17;
            style.normal.textColor=OverButton(skip,Input.mousePosition,Screen.width,Screen.height)?jade:paper;
            GUI.Label(skip,done?"查看任务":"跳过练习",style);
        }
    }
}
