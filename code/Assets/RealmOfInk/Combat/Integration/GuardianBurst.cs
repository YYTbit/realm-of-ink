using UnityEngine;

namespace RealmOfInk.Combat.Integration
{
    sealed class GuardianBurst
    {
        readonly Transform root;
        readonly Transform[] rims=new Transform[3];
        readonly Transform[] plumes=new Transform[12];
        readonly Material rim=new(Resources.Load<Shader>("Pressure"));
        readonly BlenderSet set;
        static readonly Color[] tones={new(2.4f,.22f,.025f),new(.025f,1.25f,1.8f),new(2,.61f,.08f),new(.59f,.3f,2.4f)};
        readonly Transform[] dust=new Transform[12];
        readonly Material soil=new(Resources.Load<Shader>("Cinder"));
        bool pounce;
        public Color Tone=>tones[(int)shape];
        Pattern shape;
        float age=2,radius;
        public float Recoil { get; private set; }
        public GuardianBurst(Studio art,Transform parent)
        {
            set=art.Set;
            root=Studio.Joint(parent,"Guardian impact");
            for(int i=0;i<rims.Length;i++)
            {
                rims[i]=set.Place(root,"ShockFront");
                var r=rims[i].GetComponent<MeshRenderer>();
                r.sharedMaterial=rim;
                r.shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;
            }
            for(int i=0;i<plumes.Length;i++) plumes[i]=set.Place(root,"Crest");
            for(int k=0;k<dust.Length;k++)
            {
                var puff=GameObject.CreatePrimitive(PrimitiveType.Sphere);
                Object.Destroy(puff.GetComponent<Collider>());
                dust[k]=puff.transform;
                puff.transform.SetParent(root,false);
                var surface=puff.GetComponent<MeshRenderer>();
                surface.shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;
                surface.sharedMaterial=soil;
            }
            soil.SetFloat("_Dust",1);
            root.gameObject.SetActive(false);
        }
        public void Hit(Vector3 at,Volley shot,bool hurt)
        {
            age=0;
            pounce=shot.Close;
            soil.SetColor("_Earth",Color.Lerp(new Color(.78f,.53f,.29f),tones[(int)shot.Shape],.26f));
            foreach(var puff in dust) puff.gameObject.SetActive(pounce);
            radius=(shot.Shape==Pattern.Crest?6.4f:shot.Shape==Pattern.Quill?8.2f:10.3f)+shot.Power*3;
            Recoil=hurt?1:0;
            if(shape!=shot.Shape)
            {
                shape=shot.Shape;
                foreach(var plume in plumes)
                    plume.GetComponent<MeshFilter>().sharedMesh=set.MeshFor(shape.ToString());
            }
            root.localPosition=at;
            root.gameObject.SetActive(true);
            Debug.Log($"Burst {shape} radius={radius:F1} hurt={hurt}");
        }
        public void Tick(float dt)
        {
            if(age>=1) return;
            age=Mathf.Min(1,age+dt);
            Recoil=Mathf.Max(0,Recoil-dt*1.32f);
            var tint=tones[(int)shape];
            tint.a=1.45f*(1-age)*(1-age);
            rim.SetColor("_Tint",tint);
            for(int k=0;k<rims.Length;k++)
            {
                float t=Mathf.Clamp01((age-k*.065f)*1.48f);
                float s=radius*(1-(1-t)*(1-t))*(1-.11f*k);
                rims[k].localScale=new Vector3(s,s*(.37f+.24f*k),s);
                rims[k].localRotation=Quaternion.Euler(k==0?0:16,age*129+120*k,k==2?-31:0);
            }
            if(pounce)
            {
                soil.SetFloat("_Age",age);
                for(int k=0;k<dust.Length;k++)
                {
                    float a=k*Mathf.PI/6;
                    var dir=new Vector3(Mathf.Cos(a),0,Mathf.Sin(a));
                    dust[k].localPosition=dir*(1.1f+age*(5+.6f*(k%4)))+Vector3.up*(age*1.8f-1.15f);
                    dust[k].localScale=new Vector3(1,.51f+.12f*(k%4),1)*(2.55f+age*4.9f);
                }
            }
            for(int k=0;k<plumes.Length;k++)
            {
                float t=Mathf.Clamp01(age*(1.09f+.11f*(k%3)));
                float a=k*Mathf.PI/6+t*(shape==Pattern.Quill?1.4f:.38f);
                float d=radius*(1-(1-t)*(1-t))*(.38f+.028f*(k%7));
                float h=shape==Pattern.Thunder?6:shape==Pattern.Breath?4:shape==Pattern.Quill?2.4f:2.8f;
                var dir=new Vector3(Mathf.Cos(a),0,Mathf.Sin(a));
                var part=plumes[k];
                part.localPosition=d*dir+Vector3.up*(h*(.58f+.19f*(k%4))*4*t*(1-t));
                part.localRotation=Quaternion.LookRotation(dir+Vector3.up*(1-2*t)*1.6f)*Quaternion.Euler(0,0,k*73+220*t);
                part.localScale=Vector3.one*(.18f+.62f*Mathf.Sin(t*Mathf.PI))*Mathf.Clamp01(4-4*t);
            }
            if(age>=1) root.gameObject.SetActive(false);
        }
        public void Dispose()
        {
            Object.Destroy(soil);
            Object.Destroy(rim);
            if(root) Object.Destroy(root.gameObject);
        }
    }
}
