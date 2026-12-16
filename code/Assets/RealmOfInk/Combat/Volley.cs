using UnityEngine;

namespace RealmOfInk.Combat
{
    public enum Pattern { Crest,Quill,Breath,Thunder }
    public enum Clash { InkBreaks,BothBreak,EnemyBreaks }
    public sealed class Volley
    {
        readonly System.Random rng;
        Vector3 source,aim,side;
        float curl;
        public int Serial { get; private set; }
        public Pattern Shape { get; private set; }
        public float Power { get; private set; }
        public float Width { get; private set; }
        public float Delay { get; private set; }
        public bool Close { get; private set; }
        public bool Broken { get; private set; }
        public float Progress { get; set; }
        public Volley(int? seed=null) { rng=seed.HasValue?new System.Random(seed.Value):new System.Random(); }
        float Next(float lo,float hi)=>Mathf.Lerp(lo,hi,(float)rng.NextDouble());

        public void Launch(Pattern shape,Vector3 from,Vector3 mark,bool close=false)
        {
            Serial++;
            Shape=shape;
            Close=close;
            Progress=0;
            Broken=false;
            Power=Next(.29f,.56f);
            Delay=close?Next(.34f,.45f):Next(.16f,.37f);
            // A short pause after each burst leaves room for a deliberate return stroke.
            if(Serial%4==0) Delay+=.24f;
            Width=Next(.88f,1.32f)*(shape==Pattern.Quill?1.7f:shape==Pattern.Thunder?.64f:1.18f);
            curl=Next(-2.2f,2.2f);
            aim=mark+Vector3.up*1.23f;
            var ray=Vector3.ProjectOnPlane(aim-from,Vector3.up);
            side=ray.sqrMagnitude<.01f?Vector3.right:Vector3.Cross(Vector3.up,ray.normalized);
            source=!Close && shape==Pattern.Thunder?aim+Vector3.up*24+side*curl:from;
        }

        // The renderer, swept collision and player hit all use this same trajectory.
        public Vector3 At(int lane,float u)
        {
            float arch=Mathf.Sin(Mathf.PI*u);
            var p=Vector3.LerpUnclamped(source,aim,u)+side*(lane*Width*u);
            if(Shape==Pattern.Thunder) return p+side*(arch*.45f*Mathf.Sin(21*u+lane));
            if(Shape==Pattern.Quill) return p+Vector3.up*(arch*(1.7f+lane*.68f))+side*(arch*curl);
            if(Shape==Pattern.Breath) return p+side*(arch*curl)+Vector3.up*(arch*Mathf.Sin(8*u+lane)*.78f);
            return p+side*(arch*curl)+Vector3.up*(arch*.43f*Mathf.Cos(5*u+lane));
        }

        public bool Hits(Vector3 feet)
        {
            if(Broken) return false;
            for(int k=-2;k<=2;k++)
            {
                var d=feet+Vector3.up*1.23f-At(k,1);
                float r=Shape==Pattern.Quill?1.07f:1.61f;
                if(Mathf.Abs(d.y)<(Shape==Pattern.Thunder?2.75f:1.55f) && d.x*d.x+d.z*d.z<r*r) return true;
            }
            return false;
        }

        public Clash Resolve(float ink)
        {
            if(ink<Power-.085f) return Clash.InkBreaks;
            Broken=true;
            return ink>Power+.085f?Clash.EnemyBreaks:Clash.BothBreak;
        }
    }
}
