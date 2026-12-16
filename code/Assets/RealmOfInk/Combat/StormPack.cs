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
        public float Age, Guard, Parry, Pulse, Strike, Impact, Burst;
        public Vector3 Origin { get; private set; }
        public bool Blocked { get; private set; }
        public readonly Volley Attack=new();
        public readonly Rush Charge;
        public bool InPattern(Vector3 p)=>Attack.Close?Charge.Touch(Attack.Shape,p):Attack.Hits(p);
        public int Life=100, Focus=2;
        public CampusSite Site { get; }
        public bool North=>Site==CampusSite.Gate;
        public int MaxHealth=>60;
        public int Damage=>North?26:20;
        public float Knockback=>North?7.2f:4.8f;
        public float Height=>North?4.4f:3.2f;
        public float FlightTime=>Site==CampusSite.Mixed?1:Attack.Close?(North?.62f:.76f):North?.74f:.88f;

        public StormPack(CampusSite site=CampusSite.Mixed)
        {
            Site=site;
            Charge=new Rush(North?3.6f:5.2f);
            if(site==CampusSite.Mixed) return;
            for(int i=0;i<Count;i++) Health[i]=i==Focus?MaxHealth:0;
            Position[Focus]=Station(Focus,Vector3.zero);
            delay[Focus]=North?.43f:.66f;
        }

        Vector3 Station(int i,Vector3 player)
        {
            float p=Age*1.48f+i*1.23f;
            float side=(i-2)*2.22f+.74f*Mathf.Sin(p);
            float height=(i==2?3.65f:1.78f+.46f*Mathf.Cos(p))+player.y*(i==2?.92f:.69f);
            if(North)
                return new Vector3(-36.4f+1.45f*Mathf.Cos(p),3.65f+.48f*Mathf.Sin(p)+Mathf.Max(0,Mathf.Sin((Age-.8f)*1.84f))*3.44f,4.75f*Mathf.Sin(Age*1.2f));
            if(Site==CampusSite.School)
                return new Vector3(1.55f*Mathf.Sin(Age*1.4f)+player.x*.22f,1.98f+.11f*Mathf.Abs(Mathf.Sin(Age*8)),9.36f+player.z*.26f+.38f*Mathf.Cos(p));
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
            Charge.Tick(dt);
            Burst=Mathf.Max(0,Burst-dt);
            Parry=Mathf.Max(0,Parry-dt);
            Guard=Mathf.Max(0,Guard-dt);
            Pulse=Mathf.Max(0,Pulse-dt);
            Strike=Mathf.Max(0,Strike-dt);
            Impact=Mathf.Max(0,Impact-dt);
            for(int i=0;i<Count;i++)
            {
                Hit[i]=Mathf.Max(0,Hit[i]-dt);
                if(Health[i]<=0) continue;
                var site=Station(i,player)+Charge.Evasion;
                if(Warning[i]>0)
                {
                    Warning[i]=Mathf.Max(0,Warning[i]-dt/FlightTime);
                    if(Site!=CampusSite.Mixed)
                    {
                        Attack.Progress=1-Warning[i];
                        if(Attack.Close) site=Charge.Windup(Attack.Shape,Attack.Progress);
                    }
                    float dive=Mathf.Pow(1-Warning[i],3);
                    if(Site==CampusSite.Mixed) site=Vector3.Lerp(site,Target[i]+(North?new Vector3(-1.4f,1.15f,0):new Vector3(0,1.15f,1.4f)),dive*.78f);
                    if(Warning[i]==0)
                    {
                        Lost++;
                        // School volleys take 53 simulation ticks. Limit recovery to the other 47.
                        delay[i]=Site==CampusSite.Mixed?(i==2?3.1f:4.7f):
                            North?Attack.Delay+.025f:Mathf.Min(Attack.Delay+.19f,.78f);
                        Burst=.47f;
                        bool hit=Site==CampusSite.Mixed?Vector3.Distance(player,Target[i])<Radius(i):InPattern(player);
                        Blocked=hit && Guard>0;
                        if(Guard<=0 && hit)
                        {
                            Life=Mathf.Max(0,Life-(Site==CampusSite.Mixed?(i==2?30:13):Damage));
                            Impact=.47f;
                        }
                    }
                }
                else if((delay[i]-=dt)<=0)
                {
                    Burst=0;
                    Origin=Position[i];
                    Target[i]=player;
                    if(Site!=CampusSite.Mixed)
                    {
                        bool close=Attack.Serial%3!=0 && Vector3.Distance(Origin,player)<(North?23:13);
                        Attack.Launch(North?Pattern.Quill:Pattern.Crest,Origin,player,close);
                        Charge.Begin(Attack,Origin,player,North?Vector3.right:Vector3.back);
                    }
                    Warning[i]=1;
                }
                if(Charge.Flying) Position[i]=Warning[i]>0?site:Charge.Exit(Attack.Shape);
                else Position[i]=Vector3.Lerp(Position[i],site,1-Mathf.Exp(-(Charge.Evasion.sqrMagnitude>0?25:10)*dt));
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

        public bool RaiseGuard()
        {
            if(Failed || Cleared || Parry>0) return false;
            Guard=Encounter.GuardDuration;
            Parry=Encounter.GuardCooldown;
            return true;
        }

        public bool Cast(int index,bool pulse,bool shield,int lines=0,bool closed=false,int drops=BrushCurve.MaxDrops)
        {
            if(Failed || index<0 || index>=Count || Health[index]<=0) return false;
            if(closed) return RaiseGuard();
            if(shield && Parry<=0) { Guard=1.25f; Parry=3; }
            bool storm=pulse && Pulse<=0;
            if(!storm && lines==0 && Strike>0) return false;
            if(storm) Pulse=3.2f;
            Strike=.24f;
            Focus=index;
            int brush=Site==CampusSite.Mixed?6:BrushCurve.Damage(drops);
            for(int i=0;i<Count;i++)
            {
                if(Health[i]<=0) continue;
                int damage=storm?4:lines>0?i==index?brush:lines>1?Mathf.Min(lines,3):0:i==index?2:0;
                if(damage==0) continue;
                Health[i]=Mathf.Max(0,Health[i]-damage);
                Hit[i]=.26f;
                if(Health[i]==0) Warning[i]=0;
            }
            return true;
        }
    }
}
