using UnityEngine;

namespace RealmOfInk.Combat.Integration
{
    public sealed partial class CombatJourney
    {
        Texture2D cover;
        public bool AtTitle { get; private set; }
        static readonly string[] options={"开 始 游 戏","自 动 演 示","退 出 游 戏"};
        int choice;

        public void StartFromTitle(bool demo)
        {
            if(!AtTitle) return;
            Automatic=demo;
            AtTitle=false;
            Debug.Log("Journey title entered demo="+demo);
        }

        void Choose(int index)
        {
            if(index==2)
            {
                if(Application.isEditor) return;
                Application.Quit();
            }
            else StartFromTitle(index==1);
        }

        void TitleInput()
        {
            int count=Application.isEditor?2:3;
            if(Input.GetKeyDown(KeyCode.UpArrow)) choice=(choice+count-1)%count;
            if(Input.GetKeyDown(KeyCode.DownArrow)) choice=(choice+1)%count;
            if(Input.GetKeyDown(KeyCode.Return) || Input.GetKeyDown(KeyCode.KeypadEnter)) Choose(choice);
            else if(Input.GetKeyDown(KeyCode.F8)) StartFromTitle(true);
        }

        void TitlePanel()
        {
            var saved=GUI.matrix;
            var tint=GUI.color;
            int depth=GUI.depth;
            GUI.depth=-200;
            var dark=new Color(.012f,.039f,.05f);
            var gold=new Color(1,.837f,.52f);
            var paper=new Color(.93f,.936f,.88f);
            void Fill(float x,float y,float w,float h,Color color)
            {
                GUI.color=color;
                GUI.DrawTexture(new Rect(x,y,w,h),Texture2D.whiteTexture);
                GUI.color=Color.white;
            }
            float scale=Mathf.Min(Screen.width/1600f,Screen.height/900f);
            Fill(0,0,Screen.width,Screen.height,dark);
            var offset=new Vector3((Screen.width-1600*scale)/2,(Screen.height-900*scale)/2,0);
            GUI.matrix=Matrix4x4.TRS(offset,Quaternion.identity,Vector3.one*scale);
            GUI.DrawTexture(new Rect(0,0,1600,900),cover,ScaleMode.ScaleToFit);
            float t=Time.unscaledTime;
            void Diamond(float x,float y,float size,Color color)
            {
                var matrix=GUI.matrix;
                GUI.matrix=matrix*Matrix4x4.TRS(new Vector3(x,y,0),Quaternion.Euler(0,0,45),Vector3.one);
                Fill(-size*.5f,-size*.5f,size,size,color);
                GUI.matrix=matrix;
            }
            // Ember paths are independent of the simulation and its random state.
            for(int k=0;k<65;k++)
            {
                float p=Mathf.Repeat(k*.3217f+t*(.025f+.006f*(k%7)),1);
                float x=320+Mathf.Repeat(187.3f*k,1280)+35*Mathf.Sin(k+6*p);
                float y=900-p*(450+270*Mathf.Sin(k*17));
                float a=Mathf.Sin(p*Mathf.PI);
                float r=1.6f+k%4*.7f;
                Diamond(x,y,r*2.5f,new Color(1,.45f,.07f,.12f*a));
                Diamond(x,y,r,new Color(1,.81f,.38f,.88f*a));
            }
            // Feather the menu backdrop before the illuminated school sign.
            for(int i=0;i<20;i++)
            {
                float pad=i*4;
                var shade=new Color(.005f,.03f,.052f,.061f);
                Fill(0,348-pad,296+pad,286+2*pad,shade);
                Fill(0,763-pad,348+pad,76+pad*1.75f,shade);
            }
            void Label(Rect area,string text,Color foreground)
            {
                style.normal.textColor=new Color(.006f,.022f,.036f,.95f);
                GUI.Label(new Rect(area.x+1,area.y+2,area.width,area.height),text,style);
                style.normal.textColor=foreground;
                GUI.Label(area,text,style);
            }
            int selected=-1;
            for(int k=0;k<(Application.isEditor?2:3);k++)
            {
                float y=406+k*83;
                var area=new Rect(62,y-35,273,70);
                if(area.Contains(Event.current.mousePosition) &&
                   (Event.current.type==EventType.MouseMove || Event.current.type==EventType.MouseDown)) choice=k;
                if(GUI.Button(area,GUIContent.none,GUIStyle.none)) selected=k;
                bool active=choice==k;
                var color=active?gold:paper;
                if(active)
                {
                    for(int j=0;j<28;j++)
                        Fill(65+j*10,y-33,10,66,new Color(.96f,.61f,.16f,.135f*(1-j/28f)));
                    Fill(65,y-33,205,1,new Color(1,.8f,.39f,.55f));
                    Fill(65,y+33,205,1,new Color(1,.8f,.39f,.55f));
                    Diamond(95,y,16+Mathf.Sin(3*t),gold);
                    Diamond(95,y,12,dark);
                }
                Diamond(95,y,active?7:5,active?gold:new Color(.63f,.57f,.45f));
                style.fontSize=active?32:29;
                Label(new Rect(114,y-33,175,66),options[k],color);
            }
            Fill(73,800,38,1,gold);
            Diamond(113,800,5,gold);
            style.fontSize=18;
            Label(new Rect(116,781,284,38),"中山大学计算机学院   ·   2124",gold);
            GUI.matrix=saved;
            GUI.color=tint;
            GUI.depth=depth;
            if(selected>=0) Choose(selected);
        }
    }
}
