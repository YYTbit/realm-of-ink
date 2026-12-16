using UnityEngine;
using static RealmOfInk.Combat.Studio;

namespace RealmOfInk.Combat.Integration
{
    sealed class SkyRiftView
    {
        readonly Transform root,night,environment,door;
        public readonly DawnGlass Glass=new();
        public readonly StormView Storm;
        public Vector3 World(Vector3 p)=>root.TransformPoint(p);
        public Vector3 LocalDirection(Camera camera)=>root.InverseTransformDirection(camera.transform.forward);
        public Vector3 Eye(Camera camera)=>root.InverseTransformPoint(camera.transform.position);
        readonly StarShower shower;
        public readonly RainMirror Mirror;
        readonly Material weather;
        bool initialized;

        public SkyRiftView(Studio studio,Transform player,Echoes audio,RealmOfInk.NPR.InkWorldVisual ink)
        {
            root=Joint(player,"Falling stars");
            night=Joint(root,"City projections");
            var set=studio.Set;
            environment=Joint(root,"Lingnan");
            var lights=Joint(night,"Pearl River");
            foreach(var anchor in new[]{environment,lights})
            {
                anchor.localRotation=Quaternion.Euler(0,-90,0);
                anchor.localPosition=Vector3.left*37.375f;
            }
            set.Place(lights,"City");
            set.Place(lights,"Neon");
            foreach(var id in new[]{"College","Mark","Hall","Gate","Garden","Meadow","Canopy","Reeds","Water","Seal"})
                set.Place(environment,id);
            foreach(string name in new[]{"Hall","Gate","Canopy","Garden","Meadow"})
            {
                var target=environment.Find(name).gameObject;
                target.layer=LayerMask.NameToLayer("InkWorld");
                if(ink) ink.ApplyProfile(target,name=="Hall" || name=="Gate"?"IP_Architecture":"IP_Nature");
            }
            door=set.Place(environment,"Door");
            weather=new Material(studio.Pigment);
            void Surface(Transform part,int kind)
            {
                var renderer=part.GetComponent<MeshRenderer>();
                renderer.sharedMaterial=weather;
                var props=new MaterialPropertyBlock();
                props.SetFloat("_NightSurface",kind);
                if(kind==3)
                {
                    const string path="Monsoon/stone_tiles_03";
                    props.SetTexture("_Albedo",Resources.Load<Texture2D>(path+"_Diffuse"));
                    props.SetTexture("_Relief",Resources.Load<Texture2D>(path+"_nor_gl"));
                    props.SetTexture("_Occlusion",Resources.Load<Texture2D>(path+"_arm"));
                }
                renderer.SetPropertyBlock(props);
            }
            var floor=set.Place(environment,"Paving","Rain tiles");
            Surface(floor,3);
            Mirror=new RainMirror(floor);
            Surface(set.Place(environment,"Sky"),4);
            shower=new StarShower(studio,root);
            Storm=new StormView(studio,root,night,shower,audio);
        }

        public void Travel(float dt,StormPack pack)=>Storm.Travel(dt,pack);
        public void Render(Vector3 travel,Camera camera,StormPack pack,float transit,Vector3 plaza)
        {
            root.SetPositionAndRotation(plaza,Quaternion.Euler(0,90,0));
            if(!initialized)
            {
                initialized=true;
                foreach(var id in new[]{"College","Hall","Gate","Door"}) Storm.Register(environment.Find(id));
                Storm.Register(night.Find("Pearl River/City"));
            }
            Shader.SetGlobalVector("_CampusBase",new Vector4(plaza.x,plaza.y,plaza.z,1));
            door.gameObject.SetActive(!Storm.GateOpen);
            if(transit>0)
            {
                if(transit<2) Glass.Show(camera,transit);
                night.gameObject.SetActive(false);
                Shader.SetGlobalFloat("_CampusDay",1);
            }
            Storm.Tick(pack,travel,transit,Time.deltaTime,camera);
            Shader.SetGlobalVector("_KangyuanSolarOrigin",Storm.Models.Kapok.position);
            var ripple=shower.Step(Time.deltaTime);
            if(transit==0) Mirror.Draw(camera,ripple);
            else Mirror.Dispose();
        }

        public void Dispose()
        {
            Glass.Dispose(); Mirror.Dispose(); Storm.Dispose();
            if(weather) Object.Destroy(weather);
        }
    }
}
