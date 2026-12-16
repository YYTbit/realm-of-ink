using UnityEngine;

namespace RealmOfInk.Combat
{
    // Sweep an entire line segment against a translating box over one frame.
    // Each separating axis restricts the same interval of possible contact times.
    public static class StrokeSweep
    {
        public static int DropMask(Vector3[] drops,int count,Vector3 position,Vector3 step,Bounds box,Vector3 drift)
        {
            int mask=0;
            for(int i=0;i<count;i++)
            {
                Vector3 p=position+drops[i];
                if(Contact(p,p,step,box,drift,out _,out _)) mask|=1<<i;
            }
            return mask;
        }

        public static bool Contact(Vector3 a,Vector3 b,Vector3 step,Bounds box,Vector3 drift,
                                   out float time,out Vector3 point)
        {
            point=default;
            time=0;
            Vector3 d=b-a, v=step-drift, e=box.extents;
            Vector3 mid=(a+b)*.5f-box.center;
            float exit=1;
            for(int i=0;i<6;i++)
            {
                Vector3 basis=i%3==0?Vector3.right:i%3==1?Vector3.up:Vector3.forward;
                Vector3 axis=i<3?basis:Vector3.Cross(d,basis);
                float extent=Mathf.Abs(axis.x)*e.x+Mathf.Abs(axis.y)*e.y+Mathf.Abs(axis.z)*e.z+
                             .5f*Mathf.Abs(Vector3.Dot(axis,d));
                if(!Clip(Vector3.Dot(mid,axis),Vector3.Dot(v,axis),extent,ref time,ref exit)) return false;
            }
            Vector3 offset=a+time*v-box.center;
            float from=0,to=1;
            for(int i=0;i<3;i++)
                if(!Clip(offset[i],d[i],e[i]+.0001f,ref from,ref to)) return false;
            point=a+d*((from+to)*.5f)+step*time;
            return true;
        }

        // The moving edge spans a parallelogram a + s*d + t*step. Its
        // intersection with the triangle plane is a line. Clip that line to
        // both shapes, then choose the endpoint with the smaller flight time.
        public static bool Triangle(Vector3 a,Vector3 b,Vector3 step,Vector3 p,Vector3 q,Vector3 r,
                                    out float time,out Vector3 point)
        {
            time=0; point=default;
            Vector3 n=Vector3.Cross(q-p,r-p),d=b-a;
            float dn=Vector3.Dot(d,n),vn=Vector3.Dot(step,n);
            bool solveTime=Mathf.Abs(vn)>Mathf.Abs(dn);
            float divisor=solveTime?vn:dn;
            if(Mathf.Abs(divisor)<1e-10f) return false;
            float start=Vector3.Dot(p-a,n)/divisor;
            float slope=-(solveTime?dn:vn)/divisor;
            float lo=0,hi=1;
            if(!Clip(start-.5f,slope,.500001f,ref lo,ref hi)) return false;
            Vector3 fixedAxis=solveTime?step:d;
            Vector3 origin=a+fixedAxis*start;
            Vector3 delta=(solveTime?d:step)+fixedAxis*slope;
            for(int k=0;k<3;k++)
            {
                Vector3 inward=Vector3.Cross(n,q-p);
                float offset=Vector3.Dot(inward,origin-p);
                float velocity=Vector3.Dot(inward,delta);
                if(velocity>0) lo=Mathf.Max(lo,-offset/velocity);
                else if(velocity<0) hi=Mathf.Min(hi,-offset/velocity);
                else if(offset<0) return false;
                if(lo>hi) return false;
                (p,q,r)=(q,r,p);
            }
            float u=solveTime && slope<0?hi:lo;
            time=Mathf.Clamp01(solveTime?start+slope*u:u);
            point=origin+delta*u;
            return true;
        }

        static bool Clip(float x,float velocity,float radius,ref float from,ref float to)
        {
            if(Mathf.Abs(velocity)<1e-7f) return Mathf.Abs(x)<=radius;
            float a=(-radius-x)/velocity,b=(radius-x)/velocity;
            from=Mathf.Max(from,Mathf.Min(a,b));
            to=Mathf.Min(to,Mathf.Max(a,b));
            return from<=to;
        }
    }
}
