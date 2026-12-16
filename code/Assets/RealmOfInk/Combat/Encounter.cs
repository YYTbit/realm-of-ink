using System;
using RealmOfInk.Shared;
using UnityEngine;

namespace RealmOfInk.Combat
{
    public enum Move { Idle, Run, Light, Charge, Heavy, Dodge, Hurt, Dead }
    public enum Beast { Pursue, Warn, Strike, Recover, Stagger, Transform, Dead }
    public enum Element { Metal, Wood, Water, Fire, Earth }

    public struct Command
    {
        public Vector3 Direction;
        public bool Light, Charge, Dodge, Sword, Shield, Surge, Dragon;
    }

    // Ground-plane simulation. Both the lab and the tests advance the same fixed step.
    public sealed class Encounter : ICombatEvents
    {
        public const float Step = 1f / 60, PlayerRadius = .45f, BossRadius = 1.72f, Arena = 11;
        public const float MaxBoss = 360, SwordRadius = .19f;
        public event Action<string> BossDefeated;
        public event Action<bool, float, Element> Damaged;
        public readonly string Id;
        public Vector3 Player { get; private set; }
        public Vector3 Boss { get; private set; }
        public Vector3 Facing { get; private set; } = Vector3.forward;
        public Vector3 Target { get; private set; }
        public Vector3 Sword { get; private set; }
        public Vector3 SwordHeading => velocity.normalized;
        public Element Affinity = Element.Wood;
        public Element SwordElement { get; private set; }
        public Move Action { get; private set; }
        public Beast State { get; private set; }
        public float HP { get; private set; } = 100;
        public float Energy { get; private set; } = 100;
        public float Ink { get; private set; } = 100;
        public float Health { get; private set; } = MaxBoss;
        public float Motion { get; private set; }
        public float Clock { get; private set; }
        public float Ward { get; private set; }
        public float Flight { get; private set; }
        public float Exposed { get; private set; }
        public float Rooted { get; private set; }
        public bool Second { get; private set; }
        public const float GuardDuration=1.25f, GuardCooldown=2.5f;
        public float MaxHealth => OnCampus ? 60 : MaxBoss;
        public int CampusDamage => Second ? 37 : 34;
        public bool Finished => Health <= 0 || HP <= 0;
        public float Warning => OnCampus ? (Attack.Close?(Second?.47f:.54f):Second?.54f:.61f) : Second ? .82f : 1.08f;
        public float Radius => Second ? 1.92f : 3.48f;
        public bool Heavy => Action == Move.Heavy;
        public bool Swing => Heavy || Action == Move.Light;
        public float Reach => Heavy ? 1.56f : 1.06f;
        public Vector3 StrikePoint => Player + Facing * (Heavy ? 1.55f : 1.25f);
        public float Duration => Heavy ? .86f : .48f;
        public bool Active => Swing && Motion >= (Heavy ? .31f : .13f) && Motion < (Heavy ? .5f : .26f);
        public float Spirit { get; private set; } = 50;
        public float SurgeCooldown { get; private set; }
        public float Ascent { get; private set; }
        public float Descent { get; private set; }
        public int Combo { get; private set; }
        public int BestCombo { get; private set; }
        public bool Invincible => Ascent > 0 || Descent > 0 || (Action == Move.Dodge && Motion < .31f);
        float chainTime;
        public bool Locked = true;
        Vector3 dash, velocity, recoil;
        bool connected, struck;
        float slow, charge, poise, wardPower;
        Element attackElement;

        public Encounter(string id, Vector3 player, Vector3 boss)
        {
            Id = id;
            Player = player;
            Boss = boss;
        }

        public static bool Touch(Vector3 a, float r, Vector3 b, float s)
        {
            // Within the 11 m arena, allow 1 μm for rounding a translated tangent point.
            float limit=r+s+1e-6f;
            return (a-b).sqrMagnitude<=limit*limit;
        }

        public static bool Sweep(Vector3 a, Vector3 b, float r, Vector3 center, float s)
        {
            Vector3 ab = b - a;
            float t = Mathf.Clamp01(Vector3.Dot(center - a, ab) / Mathf.Max(1e-8f, ab.sqrMagnitude));
            return Touch(a + ab * t, r, center, s);
        }

        bool campus;
        public bool OnCampus
        {
            get=>campus;
            set
            {
                if(campus==value) return;
                float fraction=Health/MaxHealth;
                campus=value;
                Health=MaxHealth*fraction;
            }
        }
        Vector3 Constrain(Vector3 point,float radius)
        {
            if(!OnCampus) return Vector3.ClampMagnitude(point,Arena-radius);
            return CampusLimit(point,radius);
        }
        public static Vector3 CampusLimit(Vector3 point,float radius)
        {
            return new Vector3(Mathf.Clamp(point.x,-33+radius,33-radius),0,
                               Mathf.Clamp(point.z,-4.7f+radius,34.7f-radius));
        }

        void Pose(Move next)
        {
            if (Action == next) return;
            Action = next;
            Motion = 0;
            connected = false;
            attackElement = Affinity;
        }

        void Enter(Beast next)
        {
            State = next;
            Clock = 0;
            struck = false;
        }

        public bool Cast(DrawKind kind)
        {
            if (Finished || Action == Move.Hurt || Action == Move.Dodge) return false;
            if (kind == DrawKind.Sword && Flight <= 0 && Ink >= 22)
            {
                Ink -= 22;
                Flight = 1.4f;
                Sword = Player;
                SwordElement = Affinity;
                velocity = (Locked ? (Boss - Player).normalized : Facing) * 18;
                return true;
            }
            if (kind == DrawKind.Shield && Ward <= 0 && Ink >= 30)
            {
                Ink -= 30;
                wardPower = Affinity == Element.Earth ? 2 : 1;
                Ward = 3;
                return true;
            }
            return false;
        }

        public void Tick(Command input)
        {
            if (Finished) return;
            Motion += Step;
            Clock += Step;
            Exposed = Mathf.Max(0, Exposed - Step);
            Rooted = Mathf.Max(0, Rooted - Step);
            slow = Mathf.Max(0, slow - Step);
            Ward = Mathf.Max(0, Ward - Step);
            GuardRecovery=Mathf.Max(0,GuardRecovery-Step);
            Ink = Mathf.Min(100, Ink + Step * 6);
            if (Action != Move.Dodge && !Heavy && Action != Move.Charge)
                Energy = Mathf.Min(100, Energy + Step * 19);
            SurgeCooldown = Mathf.Max(0, SurgeCooldown - Step);
            Ascent = Mathf.Max(0, Ascent - Step);
            Descent = Mathf.Max(0, Descent - Step);
            chainTime = Mathf.Max(0, chainTime - Step);
            if (chainTime <= 0) Combo = 0;
            if (State != Beast.Transform && Action != Move.Hurt && Descent <= 0)
            {
                if (input.Dragon && Spirit >= 100)
                {
                    Spirit = 0;
                    Descent = 1.15f;
                    Rooted = 0;
                    Pose(Move.Idle);
                    Hit(68, Second ? Element.Fire : Element.Metal, 5);
                }
                else if (input.Surge && SurgeCooldown <= 0)
                {
                    bool counter = State == Beast.Warn && Warning - Clock <= .34f;
                    SurgeCooldown = counter ? .65f : 2.6f;
                    Ascent = .46f;
                    Rooted = 0;
                    Facing = (Boss - Player).normalized;
                    Player = Constrain(Boss - Facing * 2.35f,PlayerRadius);
                    Pose(Move.Idle);
                    Hit(counter ? 44 : 24, Element.Wood, counter ? 5 : 2);
                    if (counter) Spirit = 100;
                }
            }
            if (Finished) return;
            Act(input);
            if (Altitude<2.4f && Active && !connected && Touch(StrikePoint, Reach, Boss, BossRadius))
            {
                connected = true;
                Hit(Heavy ? 38 + charge * 28 : 17, attackElement, Heavy ? 2 : 1);
            }
            if (Flight > 0 && !Finished)
            {
                Vector3 last = Sword;
                Sword += velocity * Step;
                Flight = Mathf.Max(0, Flight - Step);
                if (Sweep(last, Sword, SwordRadius, Boss, BossRadius))
                {
                    Flight = 0;
                    Hit(31, SwordElement, 1);
                }
            }
            if (Finished) return;
            if(OnCampus) Soar();
            Think();
            // Resolve the two discs, including the case of a dash against the arena rim.
            if(OnCampus) Player+=launch.Step(Step);
            Vector3 axis = Player - Boss;
            if (axis.sqrMagnitude < 1e-8f) axis = -Facing;
            if (!ChargeAttack.Flying && (!OnCampus || Mathf.Abs(DragonHead.y-Body.y-1)<2.8f) && Touch(Player, PlayerRadius, Boss, BossRadius))
                Player = Boss + axis.normalized * (PlayerRadius + BossRadius);
            Player = Constrain(Player,PlayerRadius);
            if (!ChargeAttack.Flying && (!OnCampus || Mathf.Abs(DragonHead.y-Body.y-1)<2.8f) && Touch(Player, PlayerRadius, Boss, BossRadius))
                Boss = Player - (Player - Boss).normalized * (PlayerRadius + BossRadius);
            if(OnCampus) Boss=Constrain(Boss,BossRadius);
        }

        void Act(Command input)
        {
            if ((Swing && Motion >= Duration) || (Action == Move.Dodge && Motion >= .4f) ||
                (Action == Move.Hurt && Motion >= .38f)) Pose(Move.Idle);
            Vector3 dir = Vector3.ClampMagnitude(Vector3.ProjectOnPlane(input.Direction, Vector3.up), 1);
            if (Action == Move.Hurt)
            {
                Player += recoil * Step;
                recoil *= .89f;
                return;
            }
            if (Action == Move.Dodge)
            {
                Player += dash * (Step * 10 * (1 - Motion));
                return;
            }
            if (Swing) return;
            if (Locked) Facing = (Boss - Player).normalized;
            else if (dir.sqrMagnitude > .01f) Facing = dir.normalized;
            if (input.Dodge && Energy >= 24)
            {
                Energy -= 24;
                dash = dir.sqrMagnitude > .01f ? dir.normalized : -Facing;
                Rooted = 0;
                Pose(Move.Dodge);
                return;
            }
            if (input.Sword) Cast(DrawKind.Sword);
            if (input.Shield) Cast(DrawKind.Shield);
            if (Action == Move.Charge)
            {
                if (!input.Charge || Motion >= 1.2f)
                {
                    charge = Mathf.Clamp01(Motion / 1.2f);
                    Energy -= 30;
                    Pose(Move.Heavy);
                }
                return;
            }
            if (input.Charge && Energy >= 30) Pose(Move.Charge);
            else if (input.Light) Pose(Move.Light);
            else
            {
                if (Rooted > 0) dir = Vector3.zero;
                Pose(dir.sqrMagnitude > .01f ? Move.Run : Move.Idle);
                Player = Constrain(Player+dir*((OnCampus?(Altitude>.5f?14:8):5)*Step),PlayerRadius);
            }
        }

        public float Altitude { get; private set; }
        RealmOfInk.Shared.LaunchArc launch;
        float airTime,dragonY=5.35f;
        public Vector3 DragonHead=>Boss+Vector3.up*dragonY;
        public float MarkHeight { get; private set; }
        public Vector3 Mark=>Target+Vector3.up*MarkHeight;
        public readonly Volley Attack=new();
        public readonly Rush ChargeAttack=new(1.85f);
        public float GuardRecovery { get; private set; }
        int phaseAttacks;
        bool Contact()=>Attack.Close?ChargeAttack.Touch(Attack.Shape,Body):Attack.Hits(Body);
        void FlyTo(Vector3 point)
        {
            Boss=Vector3.ProjectOnPlane(point,Vector3.up);
            dragonY=point.y;
        }
        public bool Blocked { get; private set; }
        public int Landed { get; private set; }
        public bool DirectHit { get; private set; }
        void Soar()
        {
            airTime+=Step;
            ChargeAttack.Tick(Step);
            if(ChargeAttack.Flying && (State==Beast.Warn || State==Beast.Strike || State==Beast.Recover))
            {
                FlyTo(State==Beast.Warn?ChargeAttack.Windup(Attack.Shape,Clock/Warning):ChargeAttack.Exit(Attack.Shape));
                return;
            }
            float lift=Second?9:5.4f;
            float wave=1.4f*Mathf.Sin(airTime*1.13f);
            dragonY=Mathf.MoveTowards(dragonY,Mathf.Clamp(Altitude+lift+wave,4,34),Step*8);
            if(ChargeAttack.Evasion.sqrMagnitude>.01f)
            {
                Boss+=Vector3.ProjectOnPlane(ChargeAttack.Evasion,Vector3.up)*Step*3.1f;
                return;
            }
            if(State==Beast.Warn || State==Beast.Strike || State==Beast.Stagger) return;
            var offset=new Vector3(Mathf.Sin(airTime*.69f)*16,0,15+Mathf.Cos(airTime*.63f)*7);
            var goal=Constrain(Player*.58f+offset,BossRadius);
            float speed=airTime<1.4f?1.3f:Second?10.8f:7.7f;
            Boss=Vector3.MoveTowards(Boss,goal,Step*speed);
        }
        public Vector3 Body=>Player+Vector3.up*(Altitude+launch.Height);
        public void Lift(float meters)
        {
            if(!Finished) Altitude=Mathf.Clamp(Altitude+meters,0,OnCampus?32:7.5f);
        }

        public bool RaiseGuard()
        {
            if(Finished || GuardRecovery>0) return false;
            Ward=Mathf.Max(Ward,GuardDuration);
            wardPower=Mathf.Max(1,wardPower);
            if(OnCampus) GuardRecovery=GuardCooldown;
            return true;
        }

        public void InkImpact(bool loop,int drops=BrushCurve.MaxDrops)
        {
            if(Finished || State==Beast.Transform) return;
            if(loop) { RaiseGuard(); return; }
            if(!OnCampus) { Hit(36,Second?Element.Fire:Element.Wood,2); return; }
            if(drops>0) Hit(BrushCurve.Damage(drops),Element.Wood,2);
        }

        void Hit(float amount, Element element, int force)
        {
            if (State == Beast.Transform || Finished) return;
            if (element == Element.Wood) Exposed = 4;
            if (element == Element.Water) slow = 3;
            if (!Second && Exposed <= 0 && element != Element.Metal) amount *= .55f;
            if (Second && element == Element.Fire) amount *= 1.65f;
            float prior = Health;
            Health = Mathf.Max(Second || OnCampus ? 0 : MaxHealth / 2, Health - amount);
            Combo++;
            BestCombo = Math.Max(BestCombo, Combo);
            chainTime = 2.5f;
            Spirit = Mathf.Min(100, Spirit + (force >= 5 ? 0 : 10 + force * 5));
            Damaged?.Invoke(true, prior - Health, element);
            if (Health <= 0)
            {
                Enter(Beast.Dead);
                Pose(Move.Idle);
                Ward = Flight = 0;
                BossDefeated?.Invoke(Id);
            }
            else if (!Second && Health <= MaxHealth / 2)
            {
                Second = true;
                phaseAttacks=0;
                poise = 0;
                Enter(Beast.Transform);
            }
            else if (!OnCampus && (poise += force) >= 5 && State != Beast.Strike)
            {
                poise = 0;
                Enter(Beast.Stagger);
            }
        }

        void Think()
        {
            switch (State)
            {
                case Beast.Pursue:
                    if(OnCampus)
                    {
                        if(Clock<(Attack.Serial==0 && !Second?.74f:.04f)) break;
                        Target=Player;
                        MarkHeight=Altitude;
                        Blocked=false;
                        bool close=phaseAttacks++%(Second?4:3)!=0 && Vector3.Distance(DragonHead,Mark)<(Second?38:31);
                        Attack.Launch(Second?Pattern.Thunder:Pattern.Breath,DragonHead,Mark,close);
                        ChargeAttack.Begin(Attack,DragonHead,Mark,Vector3.back);
                        Enter(Beast.Warn);
                    }
                    else if (Vector3.Distance(Player, Boss) <= (Second ? 8 : 3.1f))
                    {
                        Target = Second ? Player : Boss;
                        Enter(Beast.Warn);
                    }
                    else
                    {
                        float speed = slow > 0 ? 1.4f : 2.9f;
                        Boss = Constrain(Vector3.MoveTowards(Boss,Player,speed*Step),BossRadius);
                    }
                    break;
                case Beast.Warn:
                    if(OnCampus) Attack.Progress=Mathf.Clamp01(Clock/Warning);
                    if (Clock >= Warning) Enter(Beast.Strike);
                    break;
                case Beast.Strike:
                    if(OnCampus && Landed!=Attack.Serial)
                    {
                        Landed=Attack.Serial;
                        DirectHit=Contact() && !Invincible && Ward<=0;
                    }
                    if (!struck && (OnCampus?Clock<=Step && Contact():(Second || Altitude<1.2f) && Touch(Player, PlayerRadius, Target, Radius)))
                    {
                        struck = true;
                        if (!Invincible && Ward > 0)
                        {
                            Blocked=true;
                            if (--wardPower <= 0) Ward = 0;
                        }
                        else if (!Invincible)
                        {
                            float damage = Mathf.Min(HP, OnCampus?CampusDamage:Second ? 19 : 24);
                            HP -= damage;
                            Combo = 0;
                            if(HP<=0) Ward = Flight = 0;
                            if (Second && !OnCampus) Rooted = 1.1f;
                            recoil = (Player - Boss).normalized * (Second?2:8);
                            if(OnCampus)
                            {
                                var away=Attack.Close?ChargeAttack.Heading:Vector3.ProjectOnPlane(Player-Boss,Vector3.up).normalized;
                                // Deflect along the wall when the entry gate is behind the player.
                                if((Constrain(Player+away*6,PlayerRadius)-Player).magnitude<3)
                                    away=Vector3.Lerp(away,Player.x>0?Vector3.left:Vector3.right,.8f).normalized;
                                recoil=Vector3.zero;
                                launch.Begin(away,9.6f,5.6f);
                            }
                            Pose(HP <= 0 ? Move.Dead : Move.Hurt);
                            Damaged?.Invoke(false, damage, Second ? Element.Wood : Element.Earth);
                        }
                    }
                    if (Clock >= (OnCampus?.08f:.18f)) Enter(Beast.Recover);
                    break;
                case Beast.Transform:
                    if (Clock >= 1.35f) Enter(Beast.Pursue);
                    break;
                case Beast.Recover:
                case Beast.Stagger:
                    if (Clock >= (OnCampus?Attack.Delay*(Second?.69f:.82f):1)) Enter(Beast.Pursue);
                    break;
            }
        }
    }
}
