using System.Collections.Generic;
using System.IO;
using System.IO.Compression;
using UnityEngine;
using UnityEngine.Rendering;

namespace RealmOfInk.Combat
{
    public sealed class BlenderSet
    {
        readonly Dictionary<string,Mesh> parts=new();
        readonly Material finish=new(Resources.Load<Shader>("LingnanSurface"));
        static readonly string[] actor={"Spine","Head","Hip-1","Hip1","Shoulder-1","Shoulder1","Wrist","Silk","Halo","Cloud wing-1","Cloud wing1","Left","Right","Sigil"};
        public static string Actor(int index)=>actor[index>=31?index-20:index];
        public BlenderSet()
        {
            using var stream=new MemoryStream(Resources.Load<TextAsset>("Lingnan").bytes);
            using var gzip=new GZipStream(stream,CompressionMode.Decompress);
            using var data=new MemoryStream();
            gzip.CopyTo(data);
            data.Position=0;
            using var reader=new BinaryReader(data);
            if(reader.ReadUInt32()!=0x3330594c) throw new InvalidDataException("Lingnan format");
            while(data.Position<data.Length)
            {
                string id=new(reader.ReadChars(reader.ReadByte()));
                int n=reader.ReadInt32(), count=reader.ReadInt32();
                if(n<3 || n>500000 || count<3 || count>3000000 || count%3!=0) throw new InvalidDataException(id);
                var p=new Vector3[n];var normals=new Vector3[n];var pigment=new Color32[n];
                for(int i=0;i<n;i++)
                {
                    p[i]=new Vector3(reader.ReadSingle(),reader.ReadSingle(),reader.ReadSingle());
                    normals[i]=new Vector3(reader.ReadSByte(),reader.ReadSByte(),reader.ReadSByte()).normalized;
                    pigment[i]=new Color32(reader.ReadByte(),reader.ReadByte(),reader.ReadByte(),reader.ReadByte());
                }
                var indices=new int[count];
                for(int i=0;i<count;i++) indices[i]=reader.ReadInt32();
                parts.Add(id,new Mesh{name=id,indexFormat=n>65535?IndexFormat.UInt32:IndexFormat.UInt16,
                    vertices=p,normals=normals,colors32=pigment,triangles=indices});
            }
            finish.SetTexture("_Brick",Resources.Load<Texture2D>("Monsoon/brick_wall_001_Diffuse"));
            finish.SetTexture("_Rock",Resources.Load<Texture2D>("Monsoon/stone_tiles_03_Diffuse"));
            finish.SetTexture("_Bark",Resources.Load<Texture2D>("Monsoon/bark_brown_02_Diffuse"));
            finish.SetTexture("_Mark",Resources.Load<Texture2D>("SchoolMark"));
            finish.SetTexture("_SysuEmblem",Resources.Load<Texture2D>("SysuEmblem"));
        }

        public Mesh MeshFor(string id)=>parts[id];
        public Transform Place(Transform parent,string id,string label=null)
        {
            var t=Studio.Joint(parent,label??id);
            t.gameObject.AddComponent<MeshFilter>().sharedMesh=parts[id];
            var surface=t.gameObject.AddComponent<MeshRenderer>();
            surface.sharedMaterial=finish;
            if(id=="Sky" || id=="Left" || id=="Right" || id=="Sigil")
                surface.shadowCastingMode=ShadowCastingMode.Off;
            var block=new MaterialPropertyBlock();
            block.SetFloat("_Mode",id=="Mark"?2:id=="Cell"?3:System.Array.IndexOf(actor,id)>=0?1:0);
            surface.SetPropertyBlock(block);
            return t;
        }
        public void Dispose()
        {
            foreach(var m in parts.Values) Object.Destroy(m);
            Object.Destroy(finish);
        }
    }
}
