using UnityEngine;
using static RealmOfInk.Combat.Studio;

namespace RealmOfInk.Combat.Integration
{
    sealed class StormView
    {
        readonly Transform root, effects;
        Transform hall;
        Vector3 lastBoss;
        readonly Transform warning,guard;
        public readonly ShanhaiModels Models;
        readonly FaultTower[] towers=new FaultTower[2];
        readonly StormArc[] arcs=new StormArc[5];
        readonly StarShower shower;
        readonly SkyAttack attack;
        readonly GuardianBurst burst;
        int lastHit;
        public float Recoil=>burst.Recoil;
        readonly Echoes sound;
        readonly InkRelief[] waves=new InkRelief[8];
        readonly Material waveMaterial=new Material(Resources.Load<Shader>("InkWave"));
        readonly Vector3[] last=new Vector3[StormPack.Count];
        StormPack tracked;
        int cursor;
        const int Tower=12, School=28;
        readonly System.Collections.Generic.List<Facade> buildings=new();
        public void Register(Transform model)=>buildings.Add(new Facade(model,root));
        public float LastDiameter { get; private set; }
        public bool Intact=>towers[0].Intact && towers[1].Intact && buildings.Count>=4 && buildings.TrueForAll(b=>b.Intact);
        public int Impacts { get; private set; }

        public int LastTarget { get; private set; }=-1;
        readonly Material fire=new Material(Resources.Load<Shader>("Cinder"));
        float flash;
        Vector3 blast;
        Color flare;
        int hits;

        public int Triangles { get; private set; }

        public StormView(Studio art,Transform parent,Transform night,StarShower debris,Echoes audio)
        {
            root=parent;shower=debris;sound=audio;
            attack=new SkyAttack(art,root);
            burst=new GuardianBurst(art,root);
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
        }

        public void Draw(SigilReader reader,Camera view,Vector3? target=null)
        {
            for(int i=0;i<waves.Length && waves[cursor].Active;i++) cursor=(cursor+1)%waves.Length;
            var wave=waves[cursor];
            cursor=(cursor+1)%waves.Length;
            var eye=effects.InverseTransformPoint(view.transform.position);
            var aim=target.HasValue?Quaternion.LookRotation(target.Value-view.transform.position):view.transform.rotation;
            var facing=Quaternion.Inverse(effects.rotation)*aim;
            wave.Launch(reader,eye,facing);
            if(Application.isEditor || Debug.isDebugBuild) Debug.Log($"Ink eye={eye} dir={wave.Direction}");
            Triangles=wave.Triangles;
            sound.Play("Ink",.4f);
        }

        public void ResetWaves()
        {
            foreach(var wave in waves) wave.Stop();
            tracked=null;
        }

        public InkRelief Travel(float dt,StormPack pack,bool practice=false)
        {
            attack.Advance(pack!=null && !pack.Cleared && !pack.Failed && pack.Warning[pack.Focus]>0?pack.Attack:null,root);
            if(pack!=tracked)
            {
                tracked=pack;
                if(pack!=null) pack.Position.CopyTo(last,0);
            }
            foreach(var wave in waves)
            {
                if(!wave.Active) continue;
                wave.BeginStep(dt);
                if(pack!=null && !pack.Failed)
                {
                    if(pack.Attack.Serial>0 && !pack.Cleared && (pack.Warning[pack.Focus]==0 || pack.Attack.Broken) &&
                       wave.Threatens(pack.Position[pack.Focus]) && pack.Charge.Evade(wave.Direction,-pack.Position[pack.Focus]))
                        Debug.Log("Evade "+pack.Site);
                    for(int i=0;i<StormPack.Count;i++)
                        if(pack.Health[i]>0)
                            wave.Check(i,new Bounds(last[i],pack.North?new Vector3(2.46f,2.75f,2.3f):new Vector3(4.1f,2.64f,2.84f)),
                                       pack.Position[i]-last[i]);
                }
                if(pack!=null && pack.North && !pack.Cleared)
                    for(int side=-1;side<=1;side+=2)
                        wave.Check(pack.Focus,new Bounds(last[pack.Focus]+new Vector3(-.57f,.61f,side*2.7f),
                            new Vector3(2.1f,2.15f,3.42f)),pack.Position[pack.Focus]-last[pack.Focus]);
                if(pack==null || (!pack.North && !pack.Cleared))
                    for(int i=0;i<towers.Length;i++) towers[i].Check(wave,Tower+8*i);
                CheckCampus(wave);
                wave.Intercept(attack,this);
                wave.FinishStep();
                if(wave.Target>=100) continue;
                int hit=wave.Target;
                if(hit<0) continue;

                if(practice)
                {
                    // Use the real sweep and burst, keeping combat health and statistics untouched.
                    Detonate(wave.Contact,wave.Charge>=.42f,wave.Charge,wave.Direction);
                    return wave;
                }
                if(hit<StormPack.Count)
                {
                    float previous=pack.Parry;
                    pack.Cast(hit,false,false,wave.Lines,wave.Closed && !pack.North,wave.Charge);
                    if(pack.Parry>previous) sound.Play("Veil",.19f);
                }
                Impact(wave);
            }
            if(pack!=null) pack.Position.CopyTo(last,0);
            return null;
        }

        // The campus geometry stays in the same coordinate frame through the final encounter.
        void CheckCampus(InkRelief wave)
        {
            for(int i=0;i<buildings.Count;i++) buildings[i].Check(wave,School+i);
        }

        void Impact(InkRelief wave)
        {
            LastTarget=wave.Target;
            Impacts++;
            LastDiameter=BrushCurve.Diameter(wave.Charge);

            Detonate(wave.Contact-wave.Direction*(LastTarget>=School?.21f:.04f),wave.Charge>=.42f,wave.Charge,wave.Direction);
        }

        public string Feedback { get; private set; }
        public float ClashTime { get; private set; }
        public void ClashAt(InkRelief wave,Clash result,Pattern shape)
        {
            Feedback=result==Clash.InkBreaks?"笔势已散":result==Clash.EnemyBreaks?"破招    穿透":"双招相消";
            ClashTime=.72f;
            Detonate(wave.Contact,false,.16f+.4f*wave.Charge,wave.Direction);
            Debug.Log($"Clash {shape} {result}");
        }

        public void JoinHall(Transform stage,Vector3 boss,bool retry)
        {
            if(retry) ResetWaves();
            hall=stage;lastHit=0;
            lastBoss=root.InverseTransformPoint(stage.TransformPoint(boss));
        }

        public void Land(Volley v,bool dragon,bool hurt)
        {
            if(v.Broken) return;
            Vector3 at=v.At(0,1);
            if(dragon) at=root.InverseTransformPoint(hall.TransformPoint(at));
            burst.Hit(at,v,hurt);
            blast=at;flare=burst.Tone;
            flash=hurt?.41f:.32f;
            shower.Emit(hits++%6,at,1);
            sound.Boom(0,true,hurt?1.19f:.82f);
        }

        public void DragonLanding(Encounter fight)
        {
            if(lastHit==fight.Landed) return;
            lastHit=fight.Landed;
            Land(fight.Attack,true,fight.DirectHit);
        }

        public void HallStep(Encounter fight,float dt)
        {
            attack.Advance(!fight.Finished && fight.State==Beast.Warn?fight.Attack:null,hall);
            var boss=root.InverseTransformPoint(hall.TransformPoint(fight.DragonHead));
            foreach(var wave in waves)
            {
                if(!wave.Active) continue;
                wave.BeginStep(dt);
                if(fight.Attack.Serial>0 && fight.State==Beast.Recover && wave.Threatens(boss) &&
                   fight.ChargeAttack.Evade(hall.InverseTransformDirection(root.TransformDirection(wave.Direction)),-fight.Boss))
                    Debug.Log("Evade Dragon");
                if(!fight.Finished) wave.Check(0,new Bounds(lastBoss,new Vector3(4.52f,4.32f,4.52f)),boss-lastBoss);
                CheckCampus(wave);
                wave.Intercept(attack,this);
                wave.FinishStep();
                if(wave.Target>=100) continue;
                if(wave.Target<0) continue;
                if(wave.Target==0) fight.InkImpact(false,wave.Charge);
                Impact(wave);
            }
            lastBoss=boss;

        }

        public void Detonate(Vector3 point,bool heavy,float power=-1,Vector3 approach=default)
        {
            blast=point;flare=new Color(1,.46f,.12f);
            float charge=power<0?(heavy?.51f:.15f):power;
            flash=.13f+.34f*charge;
            arcs[hits%5].Fire(point,charge,approach);
            shower.Emit(hits++%6,point,charge);
            sound.Boom((point.x<-12?point.z:point.x)*.11f,heavy,.54f+.65f*charge);
        }

        public void Tick(StormPack pack,Vector3 travel,float transit,float dt,Camera camera)
        {

            ClashTime=Mathf.Max(0,ClashTime-dt);
            foreach(var arc in arcs) arc.Tick(dt);
            burst.Tick(dt);
            if(Recoil>0)
            {
                float kick=Mathf.Sin((1-Recoil)*Mathf.PI)*Recoil;
                camera.transform.rotation*=Quaternion.Euler(kick*19,0,kick*8);
            }
            flash=Mathf.Max(0,flash-dt);
            Vector3 world=root.TransformPoint(blast);
            Shader.SetGlobalColor("_ElementFlare",flare);
            Shader.SetGlobalVector("_StormFlash",new Vector4(world.x,world.y,world.z,flash*flash*21));
            if(flash>0)
                camera.transform.position+=camera.transform.right*(.072f*flash*Mathf.Sin(95*flash))+Vector3.up*(.09f*flash*Mathf.Sin(153*flash));
            if(pack==null) return;
            Models.Patrol(pack,travel);

            guard.gameObject.SetActive(!pack.Cleared && pack.Guard>0);
            guard.localPosition=travel+Vector3.up*.35f;
            int i=pack.Focus;
            warning.gameObject.SetActive(!pack.Cleared && pack.Warning[i]>0 && !pack.Attack.Broken);
            warning.localPosition=pack.Target[i]+Vector3.up*.06f;
            warning.localScale=Vector3.one*pack.Radius(i)*(.93f+.07f*Mathf.Cos(36*pack.Warning[i]));
        }
        public void Dispose()
        {
            Shader.SetGlobalFloat("_CampusDay",0);
            Models.Dispose();
            burst.Dispose();

            foreach(var wave in waves) wave.Dispose();
            if(effects) Object.Destroy(effects.gameObject);
            Object.Destroy(waveMaterial);
            Object.Destroy(fire);
            Shader.SetGlobalVector("_StormFlash",Vector4.zero);
            Shader.SetGlobalVector("_CampusBase",Vector4.zero);
        }
    }
}
