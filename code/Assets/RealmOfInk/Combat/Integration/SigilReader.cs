using System;
using System.Collections.Generic;
using UnityEngine;

namespace RealmOfInk.Combat.Integration
{
    public sealed class SigilReader
    {
        [Serializable] sealed class Network
        {
            public float[] w=null, b=null, v=null, c=null;
        }

        readonly Network net=JsonUtility.FromJson<Network>(Resources.Load<TextAsset>("KangyuanSigil").text);
        readonly List<Vector2> stroke=new(),knots=new(),preview=new();
        public int Drops { get; private set; }
        public float Charge { get; private set; }
        float storedInk;
        bool waitForRelease;
        public const float Recovery=.52f;
        public float Readiness=>Mathf.Clamp01((Time.time-released)/Recovery);
        public static float Strength(float charge,float elapsed)
        {
            float ratio=Mathf.Clamp01(elapsed/Recovery);
            return Mathf.Clamp01(charge)*ratio*ratio;
        }
        public void Suspend()
        {
            stroke.Clear();
            preview.Clear();
            Cast=false;
            waitForRelease=true;
        }
        public float Confidence { get; private set; }
        public int Wave { get; private set; }
        public string Feedback { get; private set; }="对准红棉兽或光塔，按住左键画出冲击波";
        public bool Multi { get; private set; }
        public bool Drawing=>stroke.Count>0;
        public Vector2 Nib=>Drawing?new Vector2(stroke[^1].x/Screen.width,1-stroke[^1].y/Screen.height):Vector2.one*.5f;
        public Vector2 Tangent=>preview.Count>1?(preview[^1]-preview[^2]).normalized:Vector2.up;
        float released=-1;
        public float Throw=>Mathf.Clamp01(1-(Time.time-released)/.34f);
        public bool Cast { get; private set; }
        public bool Closed { get; private set; }
        public int Lines=>Paths.Count;
        public readonly List<Vector2[]> Paths=new();
        readonly List<Vector2[]> draft=new();

        public void Reset()
        {
            draft.Clear();stroke.Clear();preview.Clear();storedInk=0;Multi=false;Cast=false;Wave=0;
        }

        public void ReadInput(int current)
        {
            Cast=false;
            if(waitForRelease)
            {
                waitForRelease=Input.GetMouseButton(0) || Input.GetMouseButton(1);
                if(waitForRelease || Input.GetMouseButtonUp(0)) return;
            }
            if(current!=Wave) Wave=0;
            if(Input.GetKeyDown(KeyCode.Tab))
            {
                Multi=!Multi;
                draft.Clear();stroke.Clear();preview.Clear();storedInk=0;
                Feedback=Multi?"左键画多笔    退格撤销    右键施放    Tab 退出":"自由单笔    /    松开左键施放";
            }
            if(Multi && Input.GetKeyDown(KeyCode.Backspace) && draft.Count>0)
            {
                storedInk-=BrushCurve.Length(draft[^1]);
                draft.RemoveAt(draft.Count-1);
            }
            Vector2 pixel=Input.mousePosition;
            pixel.y=Screen.height-pixel.y;
            bool down=Input.GetMouseButtonDown(0);
            if(!down && Cursor.lockState==CursorLockMode.Locked && stroke.Count>0)
                pixel=stroke[^1]+10*new Vector2(Input.GetAxisRaw("Mouse X"),-Input.GetAxisRaw("Mouse Y"));
            ReadPointer(current,pixel,down,Input.GetMouseButton(0),Input.GetMouseButtonUp(0));
            if(Multi && Input.GetMouseButtonDown(1)) Release(current);
        }

        internal void ReadPointer(int current,Vector2 pixel,bool down,bool held,bool up)
        {
            Cast=false;
            if(down) { stroke.Clear(); preview.Clear(); }
            if((held || up) && stroke.Count<2048 &&
               (stroke.Count==0 || (pixel-stroke[^1]).sqrMagnitude>3))
            {
                pixel.x=Mathf.Clamp(pixel.x,0,Screen.width);
                pixel.y=Mathf.Clamp(pixel.y,0,Screen.height);
                Sample(pixel);
            }
            if(up)
            {
                if(stroke.Count>=2 && draft.Count<12)
                {
                    if(preview.Count>=2)
                    {
                        draft.Add(preview.ToArray());
                        storedInk+=BrushCurve.Length(preview);
                    }
                }
                stroke.Clear();preview.Clear();
                if(Multi) Feedback=$"已画 {draft.Count}/12 笔    退格撤销    右键施放    Tab 退出";
                else Release(current);
            }
        }

        internal void Sample(Vector2 pixel)
        {
            stroke.Add(pixel);
            BrushCurve.Fit(stroke,Screen.height,knots,preview);
        }

        public bool Submit(int current,params Vector2[][] paths)
        {
            draft.Clear();
            foreach(var path in paths)
            {
                if(path==null || path.Length<2 || draft.Count>=12) continue;
                BrushCurve.Fit(new List<Vector2>(path),Screen.height,knots,preview);
                if(preview.Count>=2) draft.Add(preview.ToArray());
            }
            preview.Clear();
            return Release(current);
        }

        bool Release(int current)
        {
            Cast=Closed=false; storedInk=0;
            float length=0;
            foreach(var path in draft)
            {
                float arc=0;
                for(int i=1;i<path.Length;++i) arc+=Vector2.Distance(path[i-1],path[i]);
                length+=arc;
                if(arc>55 && Vector2.Distance(path[0],path[^1])<.13f*arc) Closed=true;
            }
            if(length<17 || !float.IsFinite(length))
            {
                draft.Clear();Feedback="笔迹太短，请再画长一些";return false;
            }
            if(Time.time-released<.20f)
            {
                draft.Clear();
                Feedback="回墨中";
                return false;
            }
            int decision=draft.Count==1?Classify(draft[0]):0;
            Paths.Clear();Paths.AddRange(draft);draft.Clear();
            Charge=Strength(BrushCurve.Charge(length,Screen.height),Time.time-released);
            Drops=Closed?0:BrushCurve.DropCount(length,Screen.height,Readiness);
            released=Time.time;
            Cast=true;
            Wave=current;
            Feedback=Closed?"回环墨盾":decision>0?$"AI 识印    {new[]{"","引雷","展翼","补日"}[decision]}    {Confidence:P0}":
                $"自由造物    {Lines} 笔    轮廓冲击";
            if(Multi) Feedback+="    右键施放    Tab 退出";
            return true;
        }

        public void Paint()
        {
            var matrix=GUI.matrix;
            var color=GUI.color;
            float charge=BrushCurve.Charge(storedInk+BrushCurve.Length(preview),Screen.height);
            float width=(12+charge*21)*Mathf.Clamp(Screen.height/900f,.65f,2.2f);
            void Trace(IReadOnlyList<Vector2> path,int layer)
            {
                if(path.Count<2) return;
                bool ring=path[0]==path[^1];
                float total=BrushCurve.Length(path),length=0;
                for(int i=1;i<path.Count;i++)
                {
                    var d=path[i]-path[i-1];
                    float len=d.magnitude;
                    float w=width*BrushCurve.Pressure((length+len*.5f)/Mathf.Max(total,1),ring);
                    length+=len;
                    GUI.matrix=matrix;
                    GUIUtility.RotateAroundPivot(Mathf.Atan2(d.y,d.x)*Mathf.Rad2Deg,path[i-1]);
                    void Band(float size,float offset,Color tint)
                    {
                        var area=new Rect(path[i-1].x-size*.5f,path[i-1].y+offset-size*.5f,len+size,size);
                        GUI.DrawTexture(area,Texture2D.whiteTexture,ScaleMode.StretchToFill,true,0,tint,0,size*.5f);
                    }
                    if(layer==0) Band(w+3,0,new Color(.94f,.77f,.44f,.86f));
                    if(layer==1) Band(w,0,new Color(.009f,.011f,.016f,.98f));
                    if(layer==2) Band(w*.048f,-w*.32f,new Color(.96f,.85f,.59f,.6f));
                }
            }
            GUI.color=Color.white;
            for(int layer=0;layer<3;layer++)
            {
                foreach(var path in draft) Trace(path,layer);
                Trace(preview,layer);
            }
            GUI.matrix=matrix;
            if(preview.Count>0 || draft.Count>0)
            {
                var bar=new Rect(Screen.width*.42f,Screen.height*.82f,Screen.width*.16f,5);
                GUI.color=new Color(.02f,.06f,.1f,.8f);
                GUI.DrawTexture(bar,Texture2D.whiteTexture);
                bar.width*=charge;
                GUI.color=Color.Lerp(new Color(.13f,.96f,.97f),new Color(1,.64f,.08f),charge);
                GUI.DrawTexture(bar,Texture2D.whiteTexture);
            }
            GUI.color=color;
            GUI.matrix=matrix;
        }

        public int Classify(IReadOnlyList<Vector2> points)
        {
            Confidence=0;
            if(points.Count<3) return 0;
            Vector2 lo=points[0],hi=points[0];
            var lengths=new float[points.Count];
            for(int i=1;i<points.Count;i++)
            {
                lo=Vector2.Min(lo,points[i]);hi=Vector2.Max(hi,points[i]);
                lengths[i]=lengths[i-1]+Vector2.Distance(points[i],points[i-1]);
            }
            Vector2 span=hi-lo;
            float large=Mathf.Max(span.x,span.y),length=lengths[^1];
            if(Mathf.Min(span.x,span.y)<Mathf.Max(18,.21f*large)||length>6*large||!float.IsFinite(length))return 0;
            var x=new float[32];
            for(int i=0,k=1;i<16;i++)
            {
                float d=length*i/15;
                while(k<points.Count-1 && lengths[k]<d) k++;
                var t=(d-lengths[k-1])/Mathf.Max(.00001f,lengths[k]-lengths[k-1]);
                var p=Vector2.Lerp(points[k-1],points[k],t)-lo;
                x[i*2]=2*p.x/span.x-1;
                x[i*2+1]=2*p.y/span.y-1;
            }
            var h=Layer(x,net.w,net.b);
            for(int i=0;i<h.Length;i++) h[i]=(float)Math.Tanh(h[i]);
            var y=Layer(h,net.v,net.c);
            int best=0;
            for(int i=1;i<y.Length;i++) if(y[i]>y[best])best=i;
            float sum=0;
            foreach(float logit in y)sum+=Mathf.Exp(logit-y[best]);
            Confidence=1/sum;
            return best<3 && Confidence>=.75f?best+1:0;
        }

        static float[] Layer(float[] x,float[] weight,float[] bias)
        {
            var output=(float[])bias.Clone();
            for(int i=0;i<output.Length;i++)
                for(int j=0;j<x.Length;j++)
                    output[i]+=x[j]*weight[i*x.Length+j];
            return output;
        }
    }
}
