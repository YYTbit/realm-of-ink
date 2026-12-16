using UnityEngine;
using static RealmOfInk.Combat.Studio;

namespace RealmOfInk.Combat.Integration
{
    // Resolve the first storey crossed by the stroke.
    sealed class FaultTower
    {
        readonly Transform[] cells=new Transform[48];
        readonly Vector3[] basePoint=new Vector3[48];
        public FaultTower(Studio art,Transform root,int side)
        {

            for(int i=0;i<cells.Length;i++)
            {
                int row=i/6,col=i%3;
                float x=side*6.86f+(col-1)*.54f;
                float z=10.95f+(i/3%2)*.76f;
                basePoint[i]=new Vector3(x,.37f+row*.74f,z);
                var group=cells[i]=Joint(root,"Data block");
                group.localPosition=basePoint[i];
                art.Set.Place(group,"Cell");

            }
        }

        public void Check(InkRelief wave,int firstId)
        {
            for(int i=0;i<8;i++) wave.Check(firstId+i,new Bounds(
                basePoint[i*6+1]+Vector3.forward*.38f,new Vector3(1.61f,.73f,1.5f)));
        }

        public bool Intact
        {
            get
            {
                for(int i=0;i<cells.Length;i++)
                    if(!cells[i] || cells[i].localPosition!=basePoint[i] || !cells[i].gameObject.activeSelf) return false;
                return true;
            }
        }
    }

    sealed class StormArc
    {
        readonly Transform root;
        readonly LineRenderer[] trails=new LineRenderer[9];
        readonly Transform wave;
        float life,size,duration;
        readonly Transform smoke,splash;
        readonly MeshRenderer plume;
        readonly MaterialPropertyBlock settings=new();
        public StormArc(Studio art,Transform parent,Material fire)
        {
            root=Joint(parent,"Fork lightning");
            splash=art.Set.Place(root,"InkSplash");
            var sphere=GameObject.CreatePrimitive(PrimitiveType.Sphere);
            Object.Destroy(sphere.GetComponent<Collider>());
            smoke=sphere.transform;
            smoke.SetParent(root,false);
            plume=sphere.GetComponent<MeshRenderer>();
            plume.sharedMaterial=fire;
            for(int i=0;i<trails.Length;i++)
            {
                var line=trails[i]=art.Circle(root,i==0?"E7FCFF":"61CEFF",1,.04f,23);
                line.loop=false;
                var block=new MaterialPropertyBlock();
                block.SetFloat("_Flare",4);
                line.SetPropertyBlock(block);
            }
            wave=art.Circle(root,"FFC56B",1,.05f).transform;
            root.gameObject.SetActive(false);
        }
        public void Fire(Vector3 point,float charge,Vector3 approach)
        {
            root.localPosition=point;
            root.gameObject.SetActive(true);
            duration=life=.54f+charge*1.16f;
            size=BrushCurve.Diameter(charge);
            splash.localRotation=smoke.localRotation=Quaternion.FromToRotation(Vector3.forward,approach);
            wave.localRotation=approach.sqrMagnitude>.01f?Quaternion.FromToRotation(Vector3.up,approach):Quaternion.identity;
            for(int i=0;i<trails.Length;i++)
            {
                var beam=trails[i];
                beam.enabled=i<2+7*charge;
                var origin=i==0?Vector3.zero:trails[0].GetPosition(1+i);
                float a=i*2.4f+point.x;
                var end=i==0?new Vector3(-1.6f,4+17*charge,0):origin+new Vector3(Mathf.Cos(a)*3,Mathf.Sin(a)*2.8f,Mathf.Sin(a)*1.6f)*(.38f+charge);
                for(int j=0;j<beam.positionCount;j++)
                {
                    float u=j/22f,seed=37*i+j*19+point.y*66;
                    var jitter=new Vector3(Mathf.Sin(seed*8),Mathf.Cos(seed*3),Mathf.Sin(seed*5));
                    beam.SetPosition(j,Vector3.Lerp(origin,end,u)+jitter*(i==0?.49f:.19f)*Mathf.Sin(u*Mathf.PI));
                }
            }
        }
        public void Tick(float dt)
        {
            if(life<=0) return;
            life=Mathf.Max(0,life-dt);
            float age=1-life/duration;
            float t=Mathf.Min(1,age*1.97f);
            float spread=size*(.09f+.51f*(1-Mathf.Exp(-age*13)));
            splash.localScale=new Vector3(spread,spread,spread)*Mathf.Clamp01((1-age)*4);
            smoke.localPosition=Vector3.up*(age*age*1.62f);
            smoke.localScale=new Vector3(1.1f,1.1f,.43f)*size*(.23f+.67f*(1-Mathf.Exp(-age*14))+.21f*age);
            settings.SetFloat("_Age",age);
            plume.SetPropertyBlock(settings);
            foreach(var trail in trails)
                trail.widthMultiplier=(trail==trails[0]?.105f:.036f)*Mathf.Max(0,1-t*1.85f)*(.82f+.18f*Mathf.Cos(t*63))*size*.21f;
            wave.localScale=Vector3.one*(.1f+t*size*.85f);
            wave.GetComponent<LineRenderer>().widthMultiplier=.08f*(1-t);
            if(life<=0) root.gameObject.SetActive(false);
        }
    }
}
