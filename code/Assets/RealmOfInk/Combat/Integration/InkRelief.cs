using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace RealmOfInk.Combat.Integration
{
    sealed class InkRelief
    {
        readonly Transform root;
        readonly Mesh mesh;
        readonly MeshRenderer front;
        readonly List<(Vector3 a,Vector3 b)> edges=new();
        readonly List<Vector3> vertices=new();
        readonly List<Vector2> uv=new();
        readonly List<int> triangles=new();
        readonly Vector3[] drops=new Vector3[BrushCurve.MaxDrops];
        readonly int[] contactMask=new int[StormPack.Count];
        int dropCount,spent,touched=-1;
        float dissipateAt;
        public bool FollowThrough { get; private set; }
        public int Hits
        {
            get
            {
                if(Target<0 || Target>=contactMask.Length) return 0;
                int count=0;
                for(int mask=contactMask[Target];mask!=0;mask&=mask-1) ++count;
                return count;
            }
        }
        Vector3 step,forward;
        Bounds swept;
        float travelled,earliest,span,radius;
        public float Charge { get; private set; }
        public Vector3 Direction=>forward;
        public int Target { get; private set; }
        public int Lines { get; private set; }
        public bool Closed { get; private set; }
        public int Triangles=>triangles.Count/3;
        public Vector3 Contact { get; private set; }
        public bool Active=>root.gameObject.activeSelf;

        public InkRelief(Material material,Transform parent)
        {
            root=Studio.Joint(parent,"Ink wave");
            mesh=new Mesh {name="Handwritten wave"};
            mesh.MarkDynamic();
            root.gameObject.AddComponent<MeshFilter>().sharedMesh=mesh;
            front=root.gameObject.AddComponent<MeshRenderer>();
            front.sharedMaterial=material;
            Stop();
        }

        public void Launch(SigilReader reader,Vector3 eye,Quaternion facing)
        {
            var paths=reader.Paths;
            Lines=paths.Count;
            Closed=reader.Closed;
            Vector2 lo=paths[0][0],hi=lo;
            foreach(var path in paths) foreach(var p in path){lo=Vector2.Min(lo,p);hi=Vector2.Max(hi,p);}
            var center=(lo+hi)*.5f;
            Charge=reader.Charge;
            span=1.56f+3.12f*Charge;
            radius=.139f+.29f*Charge;
            float scale=span/Mathf.Max(1,hi.x-lo.x,hi.y-lo.y);
            edges.Clear();vertices.Clear();uv.Clear();triangles.Clear();
            foreach(var path in paths) Trace(path,center,scale,facing);
            spent=0;
            touched=-1;
            FollowThrough=false;
            PlaceDrops(reader.Drops);
            mesh.Clear();
            mesh.indexFormat=vertices.Count>65535?IndexFormat.UInt32:IndexFormat.UInt16;
            mesh.SetVertices(vertices);
            mesh.SetUVs(0,uv);
            mesh.SetTriangles(triangles,0);
            forward=facing*Vector3.forward;
            travelled=0;
            front.enabled=false;
            root.SetLocalPositionAndRotation(eye+forward*.32f,facing);
            root.gameObject.SetActive(true);
        }

        void Trace(Vector2[] path,Vector2 center,float scale,Quaternion facing)
        {
            const int stride=4;
            Vector3 previous=default;
            float total=BrushCurve.Length(path),length=0;
            bool loop=path[0]==path[^1] && path.Length>3;
            for(int i=0;i<path.Length;i++)
            {
                if(i>0) length+=Vector2.Distance(path[i-1],path[i]);
                Vector2 p=(path[i]-center)*scale;
                var at=new Vector3(p.x,-p.y,0);
                var a=path[i>0?i-1:loop?path.Length-2:0];
                var b=path[i+1<path.Length?i+1:loop?1:i];
                Vector2 t=(path[i]-a).normalized+(b-path[i]).normalized;
                if(t.sqrMagnitude<.001f) t=b-path[i];
                var normal=new Vector3(t.y,t.x,0).normalized;
                float w=radius*BrushCurve.Pressure(length/Mathf.Max(total,.01f),loop);
                int first=vertices.Count;
                if(i>0)
                {
                    edges.Add((facing*previous,facing*at));
                    Quad(first,first+1,stride);
                    Quad(first+2,first+3,stride);
                }
                float s=length*scale;
                vertices.Add(at);
                vertices.Add(at*(1.09f+.034f*Mathf.Sin(3*s))-Vector3.forward*(.92f+2.16f*Charge));
                uv.Add(new Vector2(s,0));
                uv.Add(new Vector2(s,1));
                vertices.Add(at-normal*w);
                vertices.Add(at+normal*w);
                uv.Add(new Vector2(s,2));
                uv.Add(new Vector2(s,4));
                previous=at;
            }
        }

        // Sample the arc, never the mouse event count. Disconnected strokes share one budget.
        void PlaceDrops(int count)
        {
            dropCount=0;
            float length=0;
            foreach(var edge in edges) length+=Vector3.Distance(edge.a,edge.b);
            if(count==0 || length<=0) return;
            float start=0;
            foreach(var edge in edges)
            {
                float segment=Vector3.Distance(edge.a,edge.b);
                if(segment<=0) continue;
                while(dropCount<count)
                {
                    float distance=(dropCount+.5f)*length/count-start;
                    if(distance>segment) break;
                    var p=Vector3.Lerp(edge.a,edge.b,distance/segment);
                    drops[dropCount++]=p;
                }
                start+=segment;
            }
        }

        void Quad(int x,int y,int stride)
        {
            triangles.Add(x-stride);triangles.Add(y-stride);triangles.Add(x);
            triangles.Add(y-stride);triangles.Add(y);triangles.Add(x);
        }

        public void BeginStep(float dt)
        {
            FollowThrough=touched>=0;
            earliest=2;
            System.Array.Clear(contactMask,0,contactMask.Length);
            Target=-1;
            // Let the complete outline appear in front of the brush before cruising.
            float distance=Mathf.Min(92-travelled,dt*(travelled<3.2f?14:travelled<10?19:42));
            step=forward*distance;
            travelled+=distance;
            swept=new Bounds(root.localPosition+step*.5f,
                new Vector3(Mathf.Abs(step.x),Mathf.Abs(step.y),Mathf.Abs(step.z))+Vector3.one*(1.42f*span+.3f));
        }

        public bool Threatens(Vector3 center)
        {
            if(FollowThrough) return false;
            var ahead=Vector3.Dot(center-root.localPosition,forward);
            if(ahead<3.6f || ahead>10.5f) return false;
            var box=new Bounds(center,Vector3.one*(2.6f+2*radius));
            foreach(var edge in edges)
                if(StrokeSweep.Contact(root.localPosition+edge.a,root.localPosition+edge.b,forward*11,box,Vector3.zero,out _,out _)) return true;
            return false;
        }

        public void Check(int id,Bounds box,Vector3 drift=default)
        {
            box.Expand(2*radius);
            var broad=box;
            broad.Encapsulate(new Bounds(box.center+drift,box.size));
            if(!swept.Intersects(broad)) return;
            Vector3 pos=root.localPosition;
            if(id>=0 && id<contactMask.Length)
            {
                // Body and wings can overlap. Count each droplet once per beast.
                if(touched>=0 && touched!=id) return;
                var mask=StrokeSweep.DropMask(drops,dropCount,pos,step,box,drift)&~spent;
                contactMask[id]|=mask;
                for(int i=0;i<dropCount;i++)
                {
                    if((mask&(1<<i))==0) continue;
                    Vector3 at=pos+drops[i];
                    if(!StrokeSweep.Contact(at,at,step,box,drift,out float time,out var point) || time>=earliest) continue;
                    earliest=time;
                    Target=id;
                    Contact=point;
                }
                return;
            }
            foreach(var edge in edges)
            {
                if(!StrokeSweep.Contact(pos+edge.a,pos+edge.b,step,box,drift,out float t,out var point)
                   || t>=earliest) continue;
                earliest=t;
                Target=id;
                Contact=point;
            }
        }

        public bool Overlaps(Bounds bounds)=>swept.Intersects(bounds);

        public void CheckFace(int id,Vector3 a,Vector3 b,Vector3 c)
        {
            Vector3 pos=root.localPosition;
            foreach(var edge in edges)
            {
                if(!StrokeSweep.Triangle(pos+edge.a,pos+edge.b,step,a,b,c,out float t,out var p) || t>=earliest) continue;
                earliest=t;
                Target=id;
                Contact=p;
            }
        }

        public void Intercept(SkyAttack attack,StormView stage)
        {
            if(FollowThrough) return;
            int oldTarget=Target;
            float oldTime=earliest;
            var oldPoint=Contact;
            attack.Intercept(this,stage);
            if(Target>=100 && attack.Pierced)
            {
                Target=oldTarget;
                earliest=oldTime;
                Contact=oldPoint;
            }
        }

        public void FinishStep()
        {
            front.enabled=travelled>1.6f && !FollowThrough;
            if(Target>=0 && Target<contactMask.Length)
            {
                // The first contact breaks the ribbon. Unspent beads keep moving through
                // the depth of the same beast and cannot hit the same body twice.
                if(touched<0) dissipateAt=travelled+6;
                touched=Target;
                spent|=contactMask[Target];
                front.enabled=false;
                if(spent==(1<<dropCount)-1) { Stop(); return; }
            }
            else if(Target>=0) { Stop(); return; }
            root.localPosition+=step;
            if(travelled>=92 || touched>=0 && travelled>=dissipateAt) Stop();
        }

        public void Stop()=>root.gameObject.SetActive(false);
        public void Dispose()=>Object.Destroy(mesh);
    }
}
