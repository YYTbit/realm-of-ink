using System.Collections.Generic;
using UnityEngine;

namespace RealmOfInk.Combat
{
    public static class BrushCurve
    {
        public static float Length(IReadOnlyList<Vector2> p)
        {
            float total=0;
            for(int i=1;i<p.Count;i++) total+=Vector2.Distance(p[i-1],p[i]);
            return total;
        }

        // Arc length is measured before fitting the stroke to the flight volume.
        public static float Charge(float length,float screenHeight)
        {
            float ink=length/Mathf.Max(1,screenHeight);
            return 1-Mathf.Exp(-1.55f*ink);
        }

        public const int MaxDrops=6, DamagePerDrop=2;
        public static int Damage(int hits)=>Mathf.Clamp(hits,0,MaxDrops)*DamagePerDrop;

        public static int DropCount(float length,float height,float readiness)
        {
            if(length<17 || height<=0) return 0;
            float count=Mathf.Min(MaxDrops,10*length/height);
            float fill=Mathf.Clamp01(readiness);
            return Mathf.Clamp(Mathf.FloorToInt(count*fill*fill+.0001f),1,MaxDrops);
        }

        public static float Diameter(float charge)=>1.4f+7.6f*Mathf.Clamp01(charge);
        public static float Pressure(float u,bool loop)
        {
            float sweep=.86f+.14f*Mathf.Cos(2*Mathf.PI*(u-.32f));
            if(loop) return sweep;
            return sweep*(.12f+.88f*Mathf.Pow(Mathf.Max(0,Mathf.Sin(u*Mathf.PI)),.52f));
        }

        // Fit intentional lines and ellipses. For other shapes interpolate through
        // the surviving control points, with independent tangents at sharp corners.
        public static void Fit(List<Vector2> raw,float height,List<Vector2> knots,List<Vector2> result)
        {
            knots.Clear();
            result.Clear();
            if(raw.Count<2) return;
            Vector2 lo=raw[0],hi=lo;
            foreach(var p in raw)
            {
                if(!float.IsFinite(p.x)||!float.IsFinite(p.y)) return;
                lo=Vector2.Min(lo,p);hi=Vector2.Max(hi,p);
            }
            Vector2 span=hi-lo,center=(lo+hi)*.5f;
            float extent=Mathf.Max(span.x,span.y);
            if(extent<1) return;
            float px=Mathf.Max(.5f,height/900);
            float gap=Vector2.Distance(raw[0],raw[^1]);
            bool loop=extent>17*px && gap<extent*.18f;
            if(loop && raw.Count>=9 && Mathf.Min(span.x,span.y)>.24f*extent)
            {
                float error=0,turn=0;
                Vector2 Unit(Vector2 p)=>new(2*(p.x-center.x)/span.x,2*(p.y-center.y)/span.y);
                var start=Unit(raw[0]);
                var last=start;
                for(int j=1;j<raw.Count;j++)
                {
                    var v=Unit(raw[j]);
                    turn+=Vector2.SignedAngle(last,v);
                    error=Mathf.Max(error,Mathf.Abs(v.magnitude-1));
                    last=v;
                }
                if(error<.16f && Mathf.Abs(Mathf.Abs(turn)-360)<28)
                {
                    float phase=Mathf.Atan2(start.y,start.x);
                    for(int j=0;j<64;j++)
                    {
                        float angle=phase+Mathf.Sign(turn)*j*Mathf.PI/32;
                        result.Add(center+.5f*Vector2.Scale(span,new Vector2(Mathf.Cos(angle),Mathf.Sin(angle))));
                    }
                    result.Add(result[0]);
                    return;
                }
            }
            float tolerance=Mathf.Clamp(.024f*extent,2.8f*px,8*px);
            LineUtility.Simplify(raw,tolerance,knots);
            int n=knots.Count;
            if(n<2) return;
            loop=loop && n>=4;
            if(loop) knots[n-1]=knots[0];
            Vector2 Tangent(Vector2 a,Vector2 b)
            {
                var u=a.normalized;var v=b.normalized;
                if(Vector2.Dot(u,v)<.5f) return Vector2.zero;
                return (u+v).normalized*Mathf.Min(a.magnitude,b.magnitude);
            }
            result.Add(knots[0]);
            for(int i=1;i<n;i++)
            {
                var a=knots[i-1];var b=knots[i];var d=b-a;
                if(d.sqrMagnitude<.01f) continue;
                var enter=i>1?a-knots[i-2]:loop?a-knots[n-2]:d;
                var exit=i+1<n?knots[i+1]-b:loop?knots[1]-b:d;
                var m=Tangent(enter,d);var q=Tangent(d,exit);
                int samples=Mathf.Clamp(Mathf.CeilToInt(d.magnitude/(7*px)),n==2?12:3,48);
                for(int j=1;j<=samples;j++)
                {
                    float u=(float)j/samples;
                    result.Add(a+d*(u*u*(3-2*u))+u*(1-u)*((1-u)*m-u*q));
                }
            }
        }
    }
}
