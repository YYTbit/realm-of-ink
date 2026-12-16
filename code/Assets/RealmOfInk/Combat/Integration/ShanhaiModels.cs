using System.Collections.Generic;
using System.IO;
using UnityEngine;
using static RealmOfInk.Combat.Studio;

namespace RealmOfInk.Combat.Integration
{
    // The mesh stream is baked by tools/art/shanhai.py. Joint origins are in model space.
    sealed class ShanhaiModels
    {
        public readonly Transform Kapok,Peng,Dragon;
        readonly List<Mesh> meshes=new();
        readonly Material enamel=new(Resources.Load<Shader>("Enamel"));
        readonly Transform[] paws=new Transform[2],hind=new Transform[2],wings=new Transform[2],spine=new Transform[22],whiskers=new Transform[2];
        readonly Transform[] pinions=new Transform[2];
        readonly Transform tail,jaw,head;
        readonly Dictionary<Transform,List<(Transform part,Quaternion[] keys)>> actions=new();
        void Animate(Transform model,float t)
        {
            foreach(var (part,keys) in actions[model])
            {
                float k=Mathf.Clamp01(t)*(keys.Length-1);
                int f=Mathf.Min((int)k,keys.Length-2);
                part.localRotation=Quaternion.Slerp(keys[f],keys[f+1],k-f);
            }
        }
        public ShanhaiModels(Transform root)
        {
            using var reader=new BinaryReader(new MemoryStream(Resources.Load<TextAsset>("Shanhai").bytes));
            if(reader.ReadUInt32()!=0x33304853) throw new InvalidDataException("Missing Shanhai mesh header");
            Vector3 Point()=>new(reader.ReadSingle(),reader.ReadSingle(),reader.ReadSingle());
            Transform Model(string name)
            {
                var model=Joint(root,name);
                actions[model]=new();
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
                    int frames=reader.ReadByte();
                    if(frames>1)
                    {
                        var keys=new Quaternion[frames];
                        for(int f=0;f<frames;f++) keys[f]=new Quaternion(reader.ReadSingle(),reader.ReadSingle(),reader.ReadSingle(),reader.ReadSingle());
                        actions[model].Add((joint,keys));
                    }
                    var mesh=new Mesh{name=name+" "+bone,vertices=xyz,normals=normal,colors32=color,triangles=faces};
                    meshes.Add(mesh);
                    joint.gameObject.AddComponent<MeshFilter>().sharedMesh=mesh;
                    joint.gameObject.AddComponent<MeshRenderer>().sharedMaterial=enamel;
                }
                model.gameObject.SetActive(false);
                return model;
            }
            Kapok=Model("Kapok");
            Peng=Model("Peng");
            Dragon=Model("Dragon");
            if(reader.BaseStream.Position!=reader.BaseStream.Length) throw new InvalidDataException("Trailing rig data");
            for(int i=0;i<2;i++)
            {
                int side=i*2-1;
                paws[i]=Kapok.Find("Paw"+side);
                hind[i]=Kapok.Find("Hind"+side);
                wings[i]=Peng.Find("Wing"+side);
                whiskers[i]=Dragon.Find("Whisker"+side);
            }
            for(int i=0;i<2;i++)
                pinions[i]=Peng.Find("Pinion"+(i*2-1));
            tail=Kapok.Find("Tail");
            head=Kapok.Find("Head");
            jaw=Kapok.Find("Jaw");
            for(int i=0;i<spine.Length;i++) spine[i]=Dragon.Find("Scale"+i);
        }

        public void Patrol(StormPack pack,Vector3 travel)
        {
            float now=Time.time;
            float blend=1-Mathf.Exp(-Time.deltaTime*2.8f);
            if(!Kapok.gameObject.activeSelf)
            {
                Kapok.gameObject.SetActive(true);
                Peng.gameObject.SetActive(true);
                Dragon.gameObject.SetActive(true);
                Peng.localPosition=new Vector3(-36,5,0);
                Dragon.localPosition=new Vector3(-65,9,0);
            }
            Animate(Kapok,1);
            Animate(Peng,1);
            if(!pack.North || pack.Cleared)
            {
                var nest=pack.North?new Vector3(-44,11,12):new Vector3(-35+2*Mathf.Sin(now),5.5f+1.2f*Mathf.Sin(now*1.7f),3*Mathf.Sin(now));
                Peng.localPosition=Vector3.Lerp(Peng.localPosition,nest,blend);
                Peng.localRotation=Quaternion.Euler(0,-90+23*Mathf.Sin(.7f*now),5*Mathf.Sin(now));
                Peng.localScale=Vector3.one*1.34f;
                for(int j=0;j<2;j++) wings[j].localRotation=Quaternion.Euler(0,0,(2*j-1)*17*Mathf.Sin(now*3));
            }
            if(pack.North || pack.Cleared)
            {
                Kapok.localPosition=Vector3.Lerp(Kapok.localPosition,new Vector3(7.8f,2.34f+.074f*Mathf.Sin(now*3),11),blend);
                Kapok.localRotation=Quaternion.Slerp(Kapok.localRotation,Quaternion.Euler(0,44,0),blend);
                tail.localRotation=Quaternion.Euler(0,13*Mathf.Sin(now*2),0);
                jaw.localRotation=Quaternion.identity;
            }
            if(Dragon.parent==Kapok.parent)
            {
                var resting=new Vector3(-61.675f,5.49f,0);
                float approach=Mathf.SmoothStep(0,1,Mathf.InverseLerp(-38,-46,travel.x));
                var orbit=new Vector3(-69+4*Mathf.Sin(now*.51f),11+2*Mathf.Sin(now),8*Mathf.Cos(now*.51f));
                Dragon.localPosition=Vector3.Lerp(orbit,resting,approach);
                Dragon.localScale=Vector3.one*1.84f;
                Dragon.localRotation=Quaternion.Euler(0,-90+32*(1-approach)*Mathf.Sin(.87f*now),0);
                Undulate(now);
            }
            for(int j=0;j<2;j++) pinions[j].localRotation=wings[j].localRotation;
            if(pack.Cleared) return;
            int k=pack.Focus;
            float t=Time.time,tilt=pack.Warning[k];
            var body=pack.North?Peng:Kapok;
            if(pack.North && pack.Age<.75f)
                pack.Position[k]=Vector3.Lerp(body.localPosition,pack.Position[k],Mathf.Clamp01(pack.Age*2));
            body.localPosition=pack.Position[k];
            if(pack.Charge.Flying)
            {
                float u=pack.Charge.Pose;
                body.localRotation=Quaternion.LookRotation(-pack.Charge.Heading)*Quaternion.Euler(
                    pack.North?18*Mathf.Sin(6.28f*u):16*Mathf.Sin(9.42f*u),0,pack.North?23*Mathf.Sin(6.28f*u):0);
                Animate(body,u);
                if(!pack.North && u<.34f)
                {
                    for(int j=0;j<2;j++)
                    {
                        float stride=32*Mathf.Sin(12*Mathf.PI*u+j*Mathf.PI);
                        paws[j].localRotation=Quaternion.Euler(stride,0,0);
                        hind[j].localRotation=Quaternion.Euler(-stride,0,0);
                    }
                }
                return;
            }
            if(pack.North)
            {
                var away=Vector3.ProjectOnPlane(body.localPosition-travel,Vector3.up);
                if(away.sqrMagnitude>.001f)
                    body.localRotation=Quaternion.LookRotation(away)*Quaternion.Euler(6+18*tilt,12*Mathf.Sin(1.2f*t),6*Mathf.Sin(t));
                body.localScale=Vector3.one*1.34f;
                for(int i=0;i<2;i++) wings[i].localRotation=Quaternion.Euler(0,(i*2-1)*Mathf.Sin(tilt*Mathf.PI)*52,(i*2-1)*(Mathf.Sin(t*4.6f)*23+tilt*29-pack.Burst*58));
            }
            else
            {
                Vector3 away=body.localPosition-travel-Vector3.up*1.55f;
                if(away.sqrMagnitude>.001f)
                    body.localRotation=Quaternion.LookRotation(away)*Quaternion.Euler(-5,9*Mathf.Sin(t*1.24f),4*Mathf.Sin(t*2));
                body.localScale=Vector3.one*1.19f;
                float roar=Mathf.Sin(Mathf.PI*tilt);
                head.localRotation=Quaternion.Euler(7*roar,0,4*Mathf.Sin(1.7f*t));
                jaw.localRotation=Quaternion.Euler(-9-22*roar,0,0);
                tail.localRotation=Quaternion.Euler(9*Mathf.Sin(4*t),36*Mathf.Sin(t*3)+32*roar,0);
                for(int j=0;j<2;j++)
                {
                    float stride=14*Mathf.Sin(8*t+j*Mathf.PI)+26*Mathf.Sin(tilt*Mathf.PI*2+j*.84f)*roar;
                    paws[j].localRotation=Quaternion.Euler(17+stride+38*roar,0,5*(2*j-1));
                    hind[j].localRotation=Quaternion.Euler(-31-stride,0,0);
                }
            }
        }

        public void Titan(Transform actor,Encounter fight)
        {
            if(Dragon.parent!=actor) Dragon.SetParent(actor,false);
            Dragon.gameObject.SetActive(true);
            float t=Time.time;
            var v=fight.ChargeAttack.Flying?-fight.ChargeAttack.Heading:fight.Boss-fight.Player;
            if(v.sqrMagnitude>.0001f) Dragon.localRotation=Quaternion.LookRotation(v);
            float cast=fight.State==Beast.Warn?Mathf.Sin(Mathf.PI*fight.Attack.Progress):0;
            float lunge=cast*(fight.Second?-1.05f:.72f);
            Dragon.localRotation*=Quaternion.Euler(cast*(fight.Second?-21:12),0,cast*Mathf.Sin(t*4)*11);
            Dragon.localScale=Vector3.one*1.84f;
            Dragon.localPosition=fight.DragonHead-Vector3.up*lunge;
            if(fight.State==Beast.Dead)
            {
                departure+=Time.deltaTime;
                Dragon.localPosition=Vector3.Lerp(Dragon.localPosition,new Vector3(10+5*Mathf.Sin(t*.51f),15+2*Mathf.Sin(t),25+4*Mathf.Cos(t*.51f)),Mathf.SmoothStep(0,1,departure*.52f));
            }
            else departure=0;
            float pose=fight.ChargeAttack.Pose;
            Animate(Dragon,pose);
            Undulate(t,Mathf.Sin(pose*Mathf.PI));
            if(fight.ChargeAttack.Flying) Animate(Dragon,pose);
        }

        float departure;
        void Undulate(float t,float stretch=0)
        {
            for(int i=0;i<2;i++) whiskers[i].localRotation=Quaternion.Euler(8*Mathf.Sin(t*4),0,(2*i-1)*13*Mathf.Sin(t*3));
            Vector3 last=Vector3.zero;
            for(int i=0;i<spine.Length;i++)
            {
                float a=i*.224f+.24f*Mathf.Sin(t*2-i*.35f);
                var dir=new Vector3(Mathf.Sin(a)*Mathf.Cos(t*.82f-i*.09f),.18f+Mathf.Sin(a*.68f),Mathf.Cos(a));
                if(i>5) dir.x+=.82f*Mathf.Sin(.42f*i-t*2);
                dir=Vector3.Lerp(dir,Vector3.forward+Vector3.up*.26f,stretch*.92f);
                spine[i].localPosition=last+=dir.normalized*.51f;
                spine[i].localRotation=Quaternion.LookRotation(dir);
            }
        }

        public void Dispose()
        {
            if(Dragon) Object.Destroy(Dragon.gameObject);
            foreach(var mesh in meshes) Object.Destroy(mesh);
            Object.Destroy(enamel);
        }
    }
}
