using System.Collections.Generic;
using System.IO;
using UnityEngine;
using static RealmOfInk.Combat.Studio;

namespace RealmOfInk.Combat.Integration
{
    // The mesh stream is baked by tools/art/shanhai.py. Joint origins are in model space.
    sealed class ShanhaiModels
    {
        public readonly Transform Kun,Peng,Qilin,Pangu;
        readonly List<Mesh> meshes=new();
        readonly Material enamel=new(Resources.Load<Shader>("Enamel"));
        readonly Transform[] fins=new Transform[2], wings=new Transform[2], limbs=new Transform[4], arms=new Transform[2];
        readonly Transform flukes,antlers,halo;
        public ShanhaiModels(Transform root)
        {
            using var reader=new BinaryReader(new MemoryStream(Resources.Load<TextAsset>("Shanhai").bytes));
            if(reader.ReadUInt32()!=0x32304853) throw new InvalidDataException("Missing Shanhai mesh header");
            Vector3 Point()=>new(reader.ReadSingle(),reader.ReadSingle(),reader.ReadSingle());
            Transform Model(string name)
            {
                var model=Joint(root,name);
                int parts=reader.ReadByte();
                for(int i=0;i<parts;i++)
                {
                    string bone=new(reader.ReadChars(reader.ReadByte()));
                    var joint=Joint(model,bone);
                    joint.localPosition=Point();
                    int n=reader.ReadInt32(), count=reader.ReadInt32();
                    if(n<1 || n>65535 || count<3 || count>600000 || count%3!=0) throw new InvalidDataException(bone);
                    var xyz=new Vector3[n];
                    var normal=new Vector3[n];
                    var color=new Color32[n];
                    for(int j=0;j<n;j++)
                    {
                        xyz[j]=Point();
                        normal[j]=Point();
                        color[j]=new Color32(reader.ReadByte(),reader.ReadByte(),reader.ReadByte(),reader.ReadByte());
                    }
                    var faces=new int[count];
                    for(int j=0;j<count;j++) faces[j]=reader.ReadUInt16();
                    var mesh=new Mesh{name=name+" "+bone,vertices=xyz,normals=normal,colors32=color,triangles=faces};
                    meshes.Add(mesh);
                    joint.gameObject.AddComponent<MeshFilter>().sharedMesh=mesh;
                    joint.gameObject.AddComponent<MeshRenderer>().sharedMaterial=enamel;
                }
                model.gameObject.SetActive(false);
                return model;
            }
            Kun=Model("Kun");
            Peng=Model("Peng");
            Qilin=Model("Qilin");
            Pangu=Model("Pangu");
            if(reader.BaseStream.Position!=reader.BaseStream.Length) throw new InvalidDataException("Trailing rig data");
            for(int i=0;i<2;i++)
            {
                int side=i*2-1;
                fins[i]=Kun.Find("Fin"+side);
                wings[i]=Peng.Find("Wing"+side);
                limbs[i]=Qilin.Find("Arm"+side);
                limbs[i+2]=Qilin.Find("Hip"+side);
                arms[i]=Pangu.Find("Arm"+side);
            }
            halo=Pangu.Find("Halo");
            antlers=Qilin.Find("Head");
            flukes=Kun.Find("Tail");
        }

        public void Swim(float time,float rise)
        {
            Kun.localRotation=Quaternion.Euler(8+4*Mathf.Sin(time*2)+rise*6,37+12*Mathf.Sin(time*1.24f),5*Mathf.Sin(time*2));
            Kun.localScale=Vector3.one*(1.16f-.16f*rise);
            flukes.localRotation=Quaternion.Euler(24*Mathf.Sin(time*3),0,0);
            for(int i=0;i<2;i++)
                fins[i].localRotation=Quaternion.Euler(0,0,(2*i-1)*(13+19*Mathf.Sin(time*2.4f)));
        }

        public void Patrol(StormPack pack,Vector3 travel)
        {
            bool visible=pack!=null && !pack.Cleared;
            Peng.gameObject.SetActive(visible && !pack.North);
            Qilin.gameObject.SetActive(visible && pack.North);
            if(!visible) return;
            float t=pack.Age;
            int k=pack.Focus;
            float tilt=pack.Warning[k];
            var body=pack.North?Qilin:Peng;
            body.localPosition=pack.Position[k];
            if(pack.North)
            {
                var away=Vector3.ProjectOnPlane(body.localPosition-travel,Vector3.up);
                if(away.sqrMagnitude>.001f)
                    body.localRotation=Quaternion.LookRotation(away)*Quaternion.Euler(0,23*Mathf.Cos(1.2f*t),0);
                body.localScale=Vector3.one*1.86f;
                antlers.localRotation=Quaternion.Euler(3*Mathf.Sin(t*3)+tilt*23,0,0);
                for(int i=0;i<4;i++) limbs[i].localRotation=Quaternion.Euler((i==0||i==3?1:-1)*Mathf.Sin(t*8)*22,0,0);
            }
            else
            {
                float flap=Mathf.Sin(t*4.5f);
                body.localRotation=Quaternion.Euler(5+tilt*23,-14*Mathf.Sin(t*1.4f),8*Mathf.Cos(t*1.4f));
                body.localScale=Vector3.one*Mathf.Lerp(.24f,1.18f,Mathf.SmoothStep(0,1,t*1.6f));
                for(int i=0;i<2;i++) wings[i].localRotation=Quaternion.Euler(0,0,(i*2-1)*(flap*19+tilt*23));
            }
        }

        public void Titan(Transform actor,Encounter fight)
        {
            if(Pangu.parent!=actor) Pangu.SetParent(actor,false);
            Pangu.gameObject.SetActive(fight.State!=Beast.Dead);
            Pangu.localRotation=Quaternion.LookRotation(fight.Boss-fight.Player);
            Pangu.localScale=Vector3.one*1.52f;
            Pangu.localPosition=fight.Boss+Vector3.up*(.04f+.045f*Mathf.Sin(Time.time*4));
            float wind=fight.State==Beast.Warn?Mathf.Clamp01(fight.Clock/fight.Warning):0;
            for(int i=0;i<2;i++)
                arms[i].localRotation=Quaternion.Euler(129*wind+5*Mathf.Sin(Time.time*3+i),0,(i*2-1)*(8+32*wind));
            halo.localRotation=Quaternion.Euler(0,0,Time.time*(fight.Second?52:16));
        }
        public void Dispose()
        {
            if(Pangu) Object.Destroy(Pangu.gameObject);
            foreach(var mesh in meshes) Object.Destroy(mesh);
            Object.Destroy(enamel);
        }
    }
}
