using UnityEngine;

namespace RealmOfInk.Combat
{
    // One lock per charge. The wind-up and follow-through do not chase the player.
    public sealed class Rush
    {
        Vector3 start,contact,side,dodge;
        float remaining,cooldown;
        public bool Active { get; private set; }
        public bool Flying=>Active && Pose<1;
        public float Pose { get; private set; }=1;
        public Vector3 Heading { get; private set; }
        public float Cooldown { get; }
        public Rush(float cooldownSeconds=3.8f) { Cooldown=cooldownSeconds; }
        public int Dodges { get; private set; }
        public Vector3 Evasion=>dodge*Mathf.Sin(Mathf.PI*Mathf.Clamp01(remaining/.53f));
        public void Tick(float dt)
        {
            cooldown-=dt;
            remaining=Mathf.Max(0,remaining-dt);
            if(Pose>=2f/3) Pose=Mathf.Min(1,Pose+dt*.94f);
        }
        public bool Evade(Vector3 incoming,Vector3 openSide)
        {
            if(cooldown>0 || Flying) return false;
            var flank=Vector3.Cross(incoming,Vector3.up).normalized;
            if(flank.sqrMagnitude<.1f) flank=Vector3.right;
            float sign=Vector3.Dot(flank,openSide);
            dodge=flank*((sign<0 || (sign==0 && Dodges%2==1))?-4.35f:4.35f)+Vector3.up*1.1f;
            remaining=.53f;
            cooldown=Cooldown;
            Dodges++;
            return true;
        }
        public void Begin(Volley attack,Vector3 from,Vector3 mark,Vector3 fallback)
        {
            start=from;
            Pose=attack.Close?0:1;
            Active=attack.Close;
            Heading=Vector3.ProjectOnPlane(mark-from,Vector3.up).normalized;
            if(Heading.sqrMagnitude<.1f) Heading=fallback;
            side=Vector3.Cross(Vector3.up,Heading)*(attack.Serial%2==0?1:-1);
            contact=mark+Vector3.up*(attack.Shape==Pattern.Crest?1.96f:1.61f);
            if(attack.Shape==Pattern.Quill) contact+=side*2.55f;
            if(attack.Shape==Pattern.Crest) contact-=Heading*1.65f;
            remaining=0;
        }
        public Vector3 Windup(Pattern shape,float t)
        {
            Pose=Mathf.Clamp01(t)*2/3;
            float fold=Mathf.Sin(Mathf.PI*Mathf.Clamp01(t*3.5f));
            float prep=shape==Pattern.Crest?.08f:shape==Pattern.Quill?.23f:.47f;
            float go=Mathf.Clamp01((t-prep)/(1-prep));
            float arc=4*go*(1-go);
            var p=Vector3.Lerp(start,contact,go*go*(1.65f-.65f*go));
            if(shape==Pattern.Crest)
            {
                p=Vector3.Lerp(start,contact,go);
                float leap=Mathf.Max(0,(go-.48f)/.52f);
                p.y+=.13f*Mathf.Abs(Mathf.Sin(go*Mathf.PI*4))+9.6f*leap*(1-leap);
                return p;
            }
            if(shape==Pattern.Quill) return p+side*arc*1.3f+Vector3.up*(arc*1.95f+fold*1.21f);
            return p-Heading*fold*1.3f+Vector3.up*(arc*.92f+fold*1.6f);
        }
        public Vector3 Exit(Pattern shape)
        {
            float t=Mathf.Clamp01(3*Pose-2);
            float run=shape==Pattern.Crest?.62f:shape==Pattern.Quill?6:9;
            return contact+Heading*(run*t)+Vector3.up*(shape==Pattern.Crest?-.28f*Mathf.Sin(Mathf.PI*t):t*t*5);
        }
        public bool Touch(Pattern shape,Vector3 feet)
        {
            var d=feet+Vector3.up*1.3f-contact;
            if(Mathf.Abs(d.y)>2.35f) return false;
            float forward=Vector3.Dot(d,Heading), across=Vector3.Dot(d,side);
            if(shape==Pattern.Quill) return Mathf.Abs(forward)<1.95f && Mathf.Abs(across)<5.85f;
            if(shape==Pattern.Crest) return Mathf.Pow(forward-1.65f,2)+across*across<8.41f;
            return Mathf.Abs(forward)<3.1f && Mathf.Abs(across)<2.13f;
        }
    }
}
