using UnityEngine;
using static RealmOfInk.Combat.Studio;

namespace RealmOfInk.Combat.Integration
{
    sealed class StormView
    {
        readonly Transform root, effects;
        Transform hall;
        public bool GateOpen { get; set; }
        Vector3 lastBoss;
        readonly Transform warning,guard;
        public readonly ShanhaiModels Models;
        readonly FaultTower[] towers=new FaultTower[2];
        readonly StormArc[] arcs=new StormArc[5];
        readonly StarShower shower;
        readonly Echoes sound;
        readonly InkRelief[] waves=new InkRelief[8];
        readonly Material waveMaterial=new Material(Resources.Load<Shader>("InkWave"));
        readonly Vector3[] last=new Vector3[StormPack.Count];
        StormPack tracked;
        int cursor;
        const int Kun=5, Meteor=6, Tower=12, School=28;
        public int Impacts { get; private set; }
        public bool DrawnHit { get; set; }
        public int LastTarget { get; private set; }=-1;
        readonly Material fire=new Material(Resources.Load<Shader>("Cinder"));
        float flash;
        Vector3 blast;
        int hits;
        public int Damage=>towers[0].Broken+towers[1].Broken;
        public int Triangles { get; private set; }

        public StormView(Studio art,Transform parent,Transform night,StarShower debris,Echoes audio)
        {
            root=parent;shower=debris;sound=audio;
            effects=Joint(root,"Wave effects");
            for(int i=0;i<waves.Length;i++) waves[i]=new InkRelief(waveMaterial,effects);
            for(int i=0;i<2;i++) towers[i]=new FaultTower(art,night,2*i-1);
            for(int i=0;i<5;i++)
            {
                arcs[i]=new StormArc(art,effects,fire);
            }
            Models=new ShanhaiModels(parent);
            warning=art.Circle(root,"FF2156",1,.07f).transform;
            warning.gameObject.SetActive(false);
            guard=art.Circle(root,Teal,1.36f,.08f).transform;
            guard.gameObject.SetActive(false);
            for(int i=2;i<16;i++)
            {
                float z=3.25f*i;
                for(int side=-1;side<=1;side+=2)
                {
                    float lane=side*(i<7?3.08f:4.65f);
                    var post=Joint(night,"Signal beacon",-z,0,lane);
                    art.Part(post,Ink,0,.52f,0,.21f,1.04f,.21f,6);
                    art.Part(post,side<0?Teal:"FF347E",0,.74f,0,.23f,.46f,.23f,6);
                    art.Part(post,Gold,0,1.03f,0,.26f,.045f,.26f,6);
                    if(i==6 || i==8 || i==15)
                    {
                        var arch=art.Circle(post,side<0?Teal:Gold,.49f,.021f);
                        arch.transform.localPosition=Vector3.up*1.83f;
                        arch.transform.localRotation=Quaternion.Euler(0,0,90);
                        art.Part(post,Teal,0,1.83f,0,.18f,.42f,.18f,6,.09f);
                    }
                    if(i<7) art.Part(post,side<0?Teal:"FF347E",-1.62f,.019f,0,3.15f,.02f,.026f);
                }
            }
        }

        public void Draw(SigilReader reader,Camera view)
        {
            for(int i=0;i<waves.Length && waves[cursor].Active;i++) cursor=(cursor+1)%waves.Length;
            var wave=waves[cursor];
            cursor=(cursor+1)%waves.Length;
            var eye=effects.InverseTransformPoint(view.transform.position);
            var facing=Quaternion.Inverse(effects.rotation)*view.transform.rotation;
            wave.Launch(reader,eye,facing);
            Triangles=wave.Triangles;
            sound.Play("Ink",.4f);
        }

        public void ResetWaves()
        {
            foreach(var wave in waves) wave.Stop();
            tracked=null;
        }

        public void Travel(float dt,SkyRift rift,StormPack pack,Transform kun,Transform[] stars)
        {
            if(pack!=tracked)
            {
                tracked=pack;
                if(pack!=null) pack.Position.CopyTo(last,0);
            }
            foreach(var wave in waves)
            {
                if(!wave.Active) continue;
                wave.BeginStep(dt);
                if(pack==null && !rift.Clear)
                {
                    wave.Check(Kun,new Bounds(kun.localPosition,new Vector3(2.76f,2.48f,1.1f)));
                    for(int k=rift.Broken;k<stars.Length;k++)
                        wave.Check(Meteor+k,new Bounds(stars[k].localPosition,Vector3.one*.73f));
                }
                if(pack!=null && !pack.Failed)
                    for(int i=0;i<StormPack.Count;i++)
                        if(pack.Health[i]>0)
                            wave.Check(i,new Bounds(last[i],pack.North?new Vector3(4.86f,5.5f,3.68f):new Vector3(3.3f,3.2f,2.4f)),
                                       pack.Position[i]-last[i]);
                if(pack!=null && !pack.North && !pack.Cleared)
                    for(int side=-1;side<=1;side+=2)
                        wave.Check(pack.Focus,new Bounds(last[pack.Focus]+new Vector3(side*2.8f,.72f,.5f),
                            new Vector3(3.4f,2.13f,1.8f)),pack.Position[pack.Focus]-last[pack.Focus]);
                if(pack==null || (!pack.North && !pack.Cleared))
                    for(int i=0;i<towers.Length;i++) towers[i].Check(wave,Tower+8*i);
                wave.Check(School,new Bounds(new Vector3(0,5.31f,21.16f),new Vector3(23.6f,10.62f,6.97f)));
                for(int side=-1;side<=1;side+=2)
                    wave.Check(School,new Bounds(new Vector3(side*9.38f,5.9f,17.92f),new Vector3(3.9f,11.8f,2.55f)));
                CheckCampus(wave);
                wave.FinishStep();
                int hit=wave.Target;
                if(hit<0) continue;
                LastTarget=hit;
                Impacts++;
                if(hit>=Tower && hit<School) towers[(hit-Tower)/8].BreakFloor((hit-Tower)%8);
                if(hit<Kun)
                {
                    pack.Cast(hit,false,false,wave.Lines,wave.Closed);
                    if(wave.Closed) sound.Play("Veil",.19f);
                }
                if(!rift.Clear && hit<School)
                {
                    DrawnHit=true;
                    rift.ClearDrawnWave();
                    if(rift.Clear) Debug.Log("Journey awakening complete");
                }
                Detonate(wave.Contact,true);
            }
            if(pack!=null) pack.Position.CopyTo(last,0);
        }

        // The campus geometry stays in the same coordinate frame through the final encounter.
        void CheckCampus(InkRelief wave)
        {
            void Wall(Vector3 center,Vector3 size)
            {
                wave.Check(School+1,new Bounds(root.InverseTransformPoint(center),new Vector3(size.z,size.y,size.x)));
            }
            Wall(new Vector3(0,5,22.5f),new Vector3(20,10,5));
            if(!GateOpen) Wall(new Vector3(0,2.82f,7),new Vector3(7.15f,5.65f,.85f));
            Wall(new Vector3(0,5.98f,7),new Vector3(8.63f,.7f,1.8f));
            for(int side=-1;side<=1;side+=2)
            {
                Wall(new Vector3(7.35f*side,2.3f,7),new Vector3(7.55f,4.6f,1.12f));
                Wall(new Vector3(11.26f*side,2.3f,0),new Vector3(.45f,4.6f,44));
            }
        }

        public void JoinHall(Transform stage,Vector3 boss,bool retry)
        {
            if(retry) ResetWaves();
            hall=stage;
            lastBoss=root.InverseTransformPoint(stage.TransformPoint(boss));
        }

        public void HallStep(Encounter fight,float dt)
        {
            var boss=root.InverseTransformPoint(hall.TransformPoint(fight.Boss));
            foreach(var wave in waves)
            {
                if(!wave.Active) continue;
                wave.BeginStep(dt);
                if(!fight.Finished) wave.Check(0,new Bounds(lastBoss+Vector3.up*2.36f,new Vector3(3.05f,4.72f,2.75f)),boss-lastBoss);
                CheckCampus(wave);
                wave.FinishStep();
                if(wave.Target<0) continue;
                if(wave.Target==0) fight.InkImpact(wave.Closed);
                Detonate(wave.Contact,true);
            }
            lastBoss=boss;
        }

        public void BreakTower(int index,bool heavy)
        {
            int side=index<3?0:1;
            Vector3 point=towers[side].Break();
            Detonate(point,heavy);
        }

        public void Detonate(Vector3 point,bool heavy)
        {
            blast=point;
            flash=heavy?.34f:.16f;
            arcs[hits%5].Fire(point,heavy);
            shower.Emit(hits++%6,point);
            sound.Boom((point.x<-12?point.z:point.x)*.11f,heavy);
        }

        public void Tick(StormPack pack,Vector3 travel,float transit,float dt,Camera camera)
        {
            foreach(var tower in towers) tower.Tick(dt);
            foreach(var arc in arcs) arc.Tick(dt);
            flash=Mathf.Max(0,flash-dt);
            Vector3 world=root.TransformPoint(blast);
            Shader.SetGlobalVector("_StormFlash",new Vector4(world.x,world.y,world.z,flash*flash*21));
            if(flash>0)
                camera.transform.position+=camera.transform.right*(.072f*flash*Mathf.Sin(95*flash))+Vector3.up*(.09f*flash*Mathf.Sin(153*flash));
            if(pack==null) return;
            Models.Patrol(pack,travel);
            guard.gameObject.SetActive(!pack.Cleared && pack.Guard>0);
            guard.localPosition=travel+Vector3.up*.35f;
            int i=pack.Focus;
            warning.gameObject.SetActive(!pack.Cleared && pack.Warning[i]>0);
            warning.localPosition=pack.Target[i]+Vector3.up*.06f;
            warning.localScale=Vector3.one*pack.Radius(i)*(.93f+.07f*Mathf.Cos(36*pack.Warning[i]));
        }
        public void Dispose()
        {
            Shader.SetGlobalFloat("_CampusDay",0);
            Models.Dispose();
            foreach(var wave in waves) wave.Dispose();
            if(effects) Object.Destroy(effects.gameObject);
            Object.Destroy(waveMaterial);
            Object.Destroy(fire);
            Shader.SetGlobalVector("_StormFlash",Vector4.zero);
            Shader.SetGlobalVector("_CampusBase",Vector4.zero);
        }
    }
}
