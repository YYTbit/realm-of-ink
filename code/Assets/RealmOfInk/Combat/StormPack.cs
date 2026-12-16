using UnityEngine;

namespace RealmOfInk.Combat
{
    public enum CampusSite { Mixed, School, Gate }

    public sealed class StormPack
    {
        public const int Count=5;
        public readonly int[] Health={6,8,24,8,6};
        public readonly Vector3[] Position=new Vector3[Count], Target=new Vector3[Count];
        public readonly float[] Warning=new float[Count], Hit=new float[Count];
        readonly float[] delay={1.45f,2.4f,3.5f,4.2f,2.95f};
        public float Age, Guard, Parry, Pulse, Strike, Impact;
        public int Life=100, Focus=2;
        public CampusSite Site { get; }
        public bool North=>Site==CampusSite.Gate;
        public int MaxHealth=>North?54:42;

        public StormPack(CampusSite site=CampusSite.Mixed)
        {
            Site=site;
            if(site==CampusSite.Mixed) return;
            for(int i=0;i<Count;i++) Health[i]=i==Focus?MaxHealth:0;
            Position[Focus]=Station(Focus,Vector3.zero);
            delay[Focus]=2.1f;
        }

        Vector3 Station(int i,Vector3 player)
        {
            float p=Age*1.48f+i*1.23f;
            float side=(i-2)*2.22f+.74f*Mathf.Sin(p);
            float height=(i==2?3.65f:1.78f+.46f*Mathf.Cos(p))+player.y*(i==2?.92f:.69f);
            if(North)
                return new Vector3(-36.4f+1.45f*Mathf.Cos(p),3.65f+.48f*Mathf.Sin(p),1.95f*Mathf.Sin(Age*1.2f));
            if(Site==CampusSite.School)
                return new Vector3(2.25f*Mathf.Sin(Age*1.4f)+player.x*.22f,3.4f+player.y*.67f+.56f*Mathf.Sin(p),8.4f+player.z*.36f+.6f*Mathf.Cos(p));
            return new Vector3(side+player.x*.32f,height,(i==2?7.6f:5.7f+.98f*Mathf.Cos(p))+player.z*.41f);
        }

        public int Alive
        {
            get { int n=0; foreach(int hp in Health) if(hp>0) ++n; return n; }
        }
        public int Lost { get; private set; }
        public bool Cleared=>Alive==0;
        public bool Failed=>Life<=0;
        public float Radius(int i)=>i==2?2.25f:1.35f;

        public void Step(float dt,Vector3 player)
        {
            if(Failed || dt<=0) return;
            Age+=dt;
            Parry=Mathf.Max(0,Parry-dt);
            Guard=Mathf.Max(0,Guard-dt);
            Pulse=Mathf.Max(0,Pulse-dt);
            Strike=Mathf.Max(0,Strike-dt);
            Impact=Mathf.Max(0,Impact-dt);
            for(int i=0;i<Count;i++)
            {
                Hit[i]=Mathf.Max(0,Hit[i]-dt);
                if(Health[i]<=0) continue;
                var site=Station(i,player);
                if(Warning[i]>0)
                {
                    Warning[i]=Mathf.Max(0,Warning[i]-dt);
                    float dive=Mathf.Pow(1-Warning[i],3);
                    site=Vector3.Lerp(site,Target[i]+(North?new Vector3(-1.4f,1.15f,0):new Vector3(0,1.15f,1.4f)),dive*.78f);
                    if(Warning[i]==0)
                    {
                        Lost++;
                        delay[i]=i==2?3.1f:4.7f;
                        if(Guard<=0 && Vector3.Distance(player,Target[i])<Radius(i))
                        {
                            Life=Mathf.Max(0,Life-(i==2?30:13));
                            Impact=.28f;
                        }
                    }
                }
                else if((delay[i]-=dt)<=0)
                {
                    Target[i]=player;
                    Warning[i]=1;
                }
                Position[i]=Vector3.Lerp(Position[i],site,1-Mathf.Exp(-10*dt));
            }
        }

        public int Aim(Vector3 from,Vector3 direction)
        {
            float score=float.NegativeInfinity;
            int index=-1;
            for(int i=0;i<Count;i++)
            {
                if(Health[i]<=0) continue;
                float dot=Vector3.Dot(direction,(Position[i]-from).normalized);
                if(dot>score){score=dot;index=i;}
            }
            return index;
        }

        public bool Cast(int index,bool pulse,bool shield,int lines=0,bool closed=false)
        {
            if(Failed || index<0 || index>=Count || Health[index]<=0) return false;
            if(shield && Parry<=0) { Guard=1.25f; Parry=3; }
            bool storm=pulse && Pulse<=0;
            if(!storm && lines==0 && Strike>0) return false;
            if(storm) Pulse=3.2f;
            Strike=.24f;
            Focus=index;
            if(closed) Guard=1.25f;
            for(int i=0;i<Count;i++)
            {
                if(Health[i]<=0) continue;
                int damage=storm?4:lines>0?i==index?6:lines>1?Mathf.Min(lines,3):0:i==index?2:0;
                if(damage==0) continue;
                Health[i]=Mathf.Max(0,Health[i]-damage);
                Hit[i]=.26f;
                if(Health[i]==0) Warning[i]=0;
            }
            return true;
        }
    }
}
