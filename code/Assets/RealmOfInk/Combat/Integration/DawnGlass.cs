using UnityEngine;
using UnityEngine.Rendering;

namespace RealmOfInk.Combat.Integration
{
    // One snapshot per transition. Each facet shares its centre and angular velocity.
    sealed class DawnGlass
    {
        RenderTexture plate;
        Mesh mesh;
        Material surface;
        GameObject panel;
        bool dawn,scroll;

        public void Show(Camera view,float time,bool ending=false)
        {
            if(SystemInfo.graphicsDeviceType==GraphicsDeviceType.Null) return;
            if(!dawn || ending && !scroll)
            {
                Dispose();
                dawn=true;
                scroll=ending;
                var previous=view.targetTexture;
                var active=RenderTexture.active;
                plate=new RenderTexture(1600,Mathf.Clamp(Mathf.RoundToInt(1600/view.aspect),600,1920),24);
                try
                {
                    view.targetTexture=plate;
                    view.Render();
                }
                finally { view.targetTexture=previous; RenderTexture.active=active; }
                surface=new Material(Resources.Load<Shader>("Splinter"));
                surface.SetTexture("_Plate",plate);
                surface.SetFloat("_Scroll",ending?1:0);
                panel=new GameObject("Shanhe",typeof(MeshFilter),typeof(MeshRenderer));
                panel.transform.SetParent(view.transform,false);
                panel.transform.localPosition=Vector3.forward;
                var renderer=panel.GetComponent<MeshRenderer>();
                renderer.shadowCastingMode=ShadowCastingMode.Off;
                renderer.receiveShadows=false;
                renderer.sharedMaterial=surface;
                mesh=Cut(ending?1:19,ending?1:12);
                panel.GetComponent<MeshFilter>().sharedMesh=mesh;
            }
            if(!ending && time>=1.36f)
            {
                if(panel) Dispose();
                return;
            }
            surface.SetFloat("_Age",time);
        }

        static Mesh Cut(int w,int h)
        {
            int count=w*h*6, k=0;
            var points=new Vector3[count];
            var facets=new Vector2[count];
            var colors=new Color[count];
            var indices=new int[count];
            var random=new System.Random(2124);
            float Jitter()=>.72f*((float)random.NextDouble()-.5f);
            var grid=new Vector3[w+1,h+1];
            for(int y=0;y<=h;y++) for(int x=0;x<=w;x++)
                grid[x,y]=new Vector3((x+(x==0||x==w?0:Jitter()))/w,(y+(y==0||y==h?0:Jitter()))/h,0);

            void Face(Vector3 a,Vector3 b,Vector3 c)
            {
                Vector2 centre=(a+b+c)/3;
                float seed=(float)random.NextDouble();
                for(int i=0;i<3;i++,k++)
                {
                    indices[k]=k;
                    points[k]=i==0?a:i==1?b:c;
                    colors[k]=new Color(i==0?1:0,i==1?1:0,i==2?1:0,seed);
                    facets[k]=centre;
                }
            }
            for(int y=0;y<h;y++) for(int x=0;x<w;x++)
            {
                var a=grid[x,y];var b=grid[x+1,y];var c=grid[x,y+1];var d=grid[x+1,y+1];
                if(random.Next(2)==0) { Face(a,b,c); Face(b,c,d); }
                else { Face(a,d,c); Face(a,b,d); }
            }
            return new Mesh { vertices=points, uv=facets, colors=colors, triangles=indices, bounds=new Bounds(Vector3.zero,Vector3.one*10) };
        }

        public void Dispose()
        {
            if(panel) { panel.SetActive(false); Object.Destroy(panel); panel=null; }
            if(plate) { plate.Release(); Object.Destroy(plate); plate=null; }
            if(surface) Object.Destroy(surface);
            if(mesh) Object.Destroy(mesh);
        }
    }
}
