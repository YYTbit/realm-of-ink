using UnityEngine;

namespace RealmOfInk.Shared
{
    public struct LaunchArc
    {
        Vector3 delta;
        float apex,duration,time;
        public float Height=>4*apex*time*(1-time);
        public void Begin(Vector3 direction,float distance,float height)
        {
            delta=Vector3.ProjectOnPlane(direction,Vector3.up).normalized*distance;
            apex=height;
            duration=Mathf.Sqrt(8*height/56f);
            time=0;
        }
        public Vector3 Step(float dt)
        {
            if(duration<=0 || time>=1) return Vector3.zero;
            float prior=time;
            time=Mathf.Clamp01(time+dt/duration);
            return delta*((time-prior)*(2-prior-time));
        }
    }
}
