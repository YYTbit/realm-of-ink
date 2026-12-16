using NUnit.Framework;
using UnityEngine;

namespace RealmOfInk.Combat.Tests
{
    public sealed class FlightTests
    {
        [TestCase(Pattern.Crest)]
        [TestCase(Pattern.Quill)]
        [TestCase(Pattern.Breath)]
        [TestCase(Pattern.Thunder)]
        public void ProjectileCanBeInterceptedAtTheDrawnEdge(Pattern shape)
        {
            var roll=new Volley(2124);
            Vector3 source=new(0,4,16);
            roll.Launch(shape,source,Vector3.zero);
            float width=roll.Width,delay=roll.Delay;
            var a=roll.At(0,.42f);
            var b=roll.At(0,.56f);
            Vector3 mid=(a+b)*.5f;
            Assert.True(StrokeSweep.Contact(b+Vector3.left,b+Vector3.right,a-b,new Bounds(a,Vector3.one*.24f),b-a,out float time,out _));
            Assert.That(time,Is.InRange(.0f,1f));
            Assert.False(StrokeSweep.Contact(mid+Vector3.right*8,mid+Vector3.right*10,Vector3.zero,new Bounds(a,Vector3.one*.24f),b-a,out _,out _));
            Assert.AreEqual(Clash.InkBreaks,roll.Resolve(.01f));
            Assert.True(roll.Hits(Vector3.zero));
            Assert.AreEqual(Clash.BothBreak,roll.Resolve(roll.Power));
            Assert.False(roll.Hits(Vector3.zero));
            roll.Launch(shape,source,Vector3.zero);
            Assert.AreNotEqual(width,roll.Width);
            Assert.AreNotEqual(delay,roll.Delay);
            Assert.AreEqual(Clash.EnemyBreaks,roll.Resolve(.99f));
            Assert.False(roll.Hits(Vector3.zero));
        }

        [TestCase(CampusSite.School)]
        [TestCase(CampusSite.Gate)]
        public void LockedHeightAllowsEvasionAndWard(CampusSite site)
        {
            var p=new StormPack(site);
            var mark=new Vector3(-2,5,-1);
            for(int i=0;i<180 && p.Warning[2]<=0;i++) p.Step(Encounter.Step,mark);
            Assert.AreEqual(mark,p.Target[2]);
            Assert.True(p.InPattern(mark));
            Assert.False(p.InPattern(mark+Vector3.up*3));
            for(int i=0;i<72 && p.Lost==0;i++) p.Step(Encounter.Step,mark+Vector3.up*3);
            Assert.AreEqual(1,p.Lost);
            Assert.AreEqual(100,p.Life);
            for(int i=0;i<180 && p.Warning[2]<=0;i++) p.Step(Encounter.Step,mark);
            p.Cast(2,false,false,1,true);
            for(int i=0;i<72 && p.Lost==1;i++) p.Step(Encounter.Step,mark);
            Assert.AreEqual(2,p.Lost);
            Assert.AreEqual(100,p.Life);
            Assert.True(p.Blocked);
            for(int i=0;i<1020;i++) p.Step(Encounter.Step,mark);
            Assert.True(p.Failed);
        }

        [TestCase(CampusSite.School)]
        [TestCase(CampusSite.Gate)]
        public void LongRangeBurstsStillReachAStationaryFlier(CampusSite site)
        {
            var p=new StormPack(site);
            var feet=new Vector3(2,16,-26);
            int last=0;
            for(int frame=1;frame<=510 && !p.Failed;frame++)
            {
                p.Step(Encounter.Step,feet);
                if(p.Warning[2]!=1) continue;
                Assert.Greater(Vector3.Distance(feet,p.Origin),15);
                Assert.LessOrEqual(frame-last,100);
                Assert.AreEqual(site==CampusSite.Gate?Pattern.Quill:Pattern.Crest,p.Attack.Shape);
                last=frame;
            }
            Assert.AreEqual(site==CampusSite.School?5:4,p.Lost);
            Assert.Zero(p.Life);
        }

        [TestCase(true)]
        [TestCase(false)]
        public void DragonMaintainsPressureAtAltitude(bool lightning)
        {
            var f=new Encounter("campus",Vector3.zero,Vector3.forward*27){OnCampus=true};
            f.Lift(22);
            if(lightning) for(int i=0;i<3;i++) f.InkImpact(false);
            int last=0,count=0;
            for(int frame=1;frame<=620 && !f.Finished;frame++)
            {
                f.Tick(default);
                if(count==f.Attack.Serial) continue;
                ++count;
                if(last>0) Assert.LessOrEqual(frame-last,110);
                Assert.AreEqual(lightning?Pattern.Thunder:Pattern.Breath,f.Attack.Shape);
                last=frame;
            }
            Assert.GreaterOrEqual(count,3);
            Assert.Zero(f.HP);
        }

        [TestCase(Pattern.Crest)]
        [TestCase(Pattern.Quill)]
        [TestCase(Pattern.Breath)]
        public void ChargeLocksThenCommitsToContactAndRecovers(Pattern shape)
        {
            var start=new Vector3(0,4,12);
            var shot=new Volley(12);
            var move=new Rush();
            shot.Launch(shape,start,Vector3.zero,true);
            move.Begin(shot,start,Vector3.zero,Vector3.back);
            Assert.IsFalse(move.Evade(Vector3.forward,Vector3.left));
            Assert.AreEqual(start,move.Windup(shape,0));
            var hit=move.Windup(shape,1);
            Assert.Less(Vector3.Distance(hit,move.Exit(shape)),.001f);
            Assert.True(move.Touch(shape,Vector3.zero));
            Assert.False(move.Touch(shape,Vector3.up*4));
            Assert.False(move.Touch(shape,Vector3.right*9));
            move.Tick(.4f);
            Assert.IsFalse(move.Flying);
            Assert.True(move.Evade(Vector3.forward,Vector3.left));
            move.Tick(.25f);
            Assert.Less(move.Evasion.x,-4);
            Assert.False(move.Evade(Vector3.forward,Vector3.right));
        }

        [TestCase(4.8f,3.2f)]
        [TestCase(7.2f,4.4f)]
        [TestCase(9.6f,5.6f)]
        public void LaunchDistanceIsIndependentOfFrameRate(float distance,float apex)
        {
            foreach(int rate in new[]{30,60,144})
            {
                var motion=new RealmOfInk.Shared.LaunchArc();
                motion.Begin(new Vector3(1,2,1),distance,apex);
                var p=Vector3.zero;
                float peak=0;
                for(int frame=0;frame<rate*2;frame++)
                {
                    p+=motion.Step(1f/rate);
                    peak=Mathf.Max(peak,motion.Height);
                }
                Assert.AreEqual(distance,p.magnitude,.001f);
                Assert.AreEqual(apex,peak,.012f);
                Assert.Zero(motion.Height);
            }
        }

        [Test]
        public void DropsFollowLengthAndIgnoreOverlappingWingBounds()
        {
            foreach(int height in new[]{720,900,1080,2160})
            {
                Assert.AreEqual(1,BrushCurve.DropCount(height*.1f,height,1));
                Assert.AreEqual(3,BrushCurve.DropCount(height*.3f,height,1));
                Assert.AreEqual(6,BrushCurve.DropCount(height*.6f,height,1));
                Assert.AreEqual(6,BrushCurve.DropCount(height*2,height,1));
                Assert.AreEqual(1,BrushCurve.DropCount(height*.6f,height,.5f));
            }
            Vector3[] points=new Vector3[6];
            for(int i=0;i<6;i++) points[i]=Vector3.right*(i-2.5f);
            int HitMask(float x)=>StrokeSweep.DropMask(points,6,Vector3.back*4,Vector3.forward*8,
                new Bounds(Vector3.right*x,new Vector3(1.2f,1,1)),Vector3.zero);
            Assert.AreEqual(12,HitMask(0));
            Assert.AreEqual(14,HitMask(0)|HitMask(-1));
            Assert.AreEqual(0,HitMask(5));
            var bird=new StormPack(CampusSite.Gate);
            var lion=new StormPack(CampusSite.School);
            var f=new Encounter("campus",Vector3.zero,Vector3.forward*11){OnCampus=true};
            for(int n=1;n<=6;n++)
            {
                for(int tick=0;tick<90 && f.State==Beast.Transform;tick++) f.Tick(default);
                int prior=bird.Health[2];
                float hp=f.Health;
                lion.Cast(2,false,false,1,false,n);
                bird.Cast(2,false,false,1,false,n);
                f.InkImpact(false,n);
                Assert.AreEqual(2*n,prior-bird.Health[2]);
                Assert.AreEqual(2*n,prior-lion.Health[2]);
                Assert.AreEqual(2*n,hp-f.Health);
            }
        }

        [Test]
        public void DifficultyIncreasesAcrossThreeSites()
        {
            var lion=new StormPack(CampusSite.School);
            var bird=new StormPack(CampusSite.Gate);
            var dragon=new Encounter("campus",Vector3.zero,Vector3.forward*11){OnCampus=true};
            Assert.AreEqual(60,lion.MaxHealth);
            Assert.AreEqual(60,bird.MaxHealth);
            Assert.AreEqual(60,dragon.MaxHealth);
            Assert.Less(lion.Damage,bird.Damage);
            Assert.Greater(lion.Charge.Cooldown,bird.Charge.Cooldown);
            Assert.Greater(bird.Charge.Cooldown,dragon.ChargeAttack.Cooldown);
            Assert.Greater(lion.FlightTime,bird.FlightTime);
            Assert.Greater(bird.FlightTime,dragon.Warning);
            for(int i=0;i<120 && dragon.HP==100;i++) dragon.Tick(default);
            Assert.Greater(100-dragon.HP,bird.Damage);
            Assert.AreEqual(66,dragon.HP);
        }

        [Test]
        public void DragonThunderLeavesOneLastChanceAfterAnOpeningHit()
        {
            var dragon=new Encounter("campus",Vector3.zero,Vector3.forward*11){OnCampus=true};
            for(int i=0;i<120 && dragon.HP==100;i++) dragon.Tick(default);
            for(int i=0;i<3;i++) dragon.InkImpact(false);
            Assert.IsTrue(dragon.Second);
            for(int i=0;i<300 && dragon.HP==66;i++) dragon.Tick(default);
            Assert.AreEqual(29,dragon.HP);
            Assert.Less(dragon.HP,dragon.CampusDamage);
            Assert.IsFalse(dragon.Finished);
            for(int i=0;i<300 && dragon.HP>0;i++) dragon.Tick(default);
            Assert.Zero(dragon.HP);
            Assert.AreEqual(Move.Dead,dragon.Action);
        }

        [Test]
        public void DefensiveCircleWorksBeforeImpactWithoutHittingATarget()
        {
            var bird=new StormPack(CampusSite.Gate);
            var dragon=new Encounter("campus",Vector3.zero,Vector3.forward*11){OnCampus=true};
            for(int i=0;i<54;i++) { bird.Step(Encounter.Step,Vector3.zero); dragon.Tick(default); }
            Assert.True(bird.RaiseGuard());
            Assert.True(dragon.RaiseGuard());
            Assert.False(bird.RaiseGuard());
            Assert.False(dragon.RaiseGuard());
            for(int i=0;i<40;i++) { bird.Step(Encounter.Step,Vector3.zero); dragon.Tick(default); }
            Assert.True(bird.Blocked && dragon.Blocked);
            Assert.AreEqual(100,bird.Life);
            Assert.AreEqual(100,dragon.HP);
            Assert.AreEqual(bird.MaxHealth,bird.Health[2]);
            Assert.AreEqual(60,dragon.Health);
        }

        [Test]
        public void DodgeAfterDelayedReactionAvoidsBothCharges()
        {
            var bird=new StormPack(CampusSite.Gate);
            var dragon=new Encounter("campus",Vector3.zero,Vector3.forward*11){OnCampus=true};
            Vector3 feet=new Vector3(-21,0,0);
            for(int i=0;i<300 && bird.Attack.Serial<2;i++) bird.Step(Encounter.Step,feet);
            for(int i=0;i<300 && dragon.Attack.Serial<2;i++) dragon.Tick(default);
            Assert.True(bird.Attack.Close && dragon.Attack.Close);
            int life=bird.Life;
            float hp=dragon.HP;
            var flank=Vector3.Cross(dragon.ChargeAttack.Heading,Vector3.up);
            for(int frame=0;frame<39;frame++)
            {
                if(frame>=15) feet+=bird.Charge.Heading*(6.4f*Encounter.Step);
                bird.Step(Encounter.Step,feet);
                dragon.Tick(new Command{Direction=frame>=15?flank:Vector3.zero});
            }
            Assert.AreEqual(2,bird.Lost);
            Assert.AreEqual(2,dragon.Landed);
            Assert.AreEqual(life,bird.Life);
            Assert.AreEqual(hp,dragon.HP);
        }

        [Test]
        public void DragonScaleAndRecoveryApplyAfterTransformation()
        {
            var f=new Encounter("campus",Vector3.zero,Vector3.forward*11){OnCampus=true};
            f.InkImpact(false);
            Assert.AreEqual(48,f.Health);
            f.InkImpact(false);
            f.InkImpact(false,3);
            Assert.AreEqual(Beast.Transform,f.State);
            f.InkImpact(false);
            Assert.AreEqual(30,f.Health);
            for(int i=0;i<90 && f.State==Beast.Transform;i++) f.Tick(default);
            f.InkImpact(false);
            Assert.AreEqual(18,f.Health);
            for(int i=0;i<100 && f.State!=Beast.Recover;i++) f.Tick(default);
            Assert.AreEqual(Beast.Recover,f.State);
            f.InkImpact(false);
            Assert.AreEqual(6,f.Health);
        }

        [Test]
        public void RecoveringDragonTakesBaseDamageInBothPhases()
        {
            var f=new Encounter("campus",Vector3.zero,Vector3.forward*11){OnCampus=true};
            for(int tick=0;tick<160 && f.State!=Beast.Recover;tick++) f.Tick(default);
            Assert.AreEqual(Beast.Recover,f.State);
            f.InkImpact(false);
            Assert.AreEqual(48,f.Health);
            f.InkImpact(false);
            f.InkImpact(false,3);
            Assert.AreEqual(30,f.Health);
            Assert.IsTrue(f.Second);
            for(int tick=0;tick<200 && f.State!=Beast.Recover;tick++) f.Tick(default);
            Assert.AreEqual(Beast.Recover,f.State);
            f.InkImpact(false);
            Assert.AreEqual(18,f.Health);
            f.InkImpact(true);
            Assert.AreEqual(18,f.Health);
        }

        [Test]
        public void BriefStrokesAndRepeatedWardsAreWeaker()
        {
            var bird=new StormPack(CampusSite.Gate);
            bird.Cast(2,false,false,1,true,6);
            Assert.AreEqual(60,bird.Health[2]);
            bird.Step(.33f,Vector3.zero);
            float guard=bird.Guard;
            bird.Cast(2,false,false,1,true,1);
            Assert.AreEqual(guard,bird.Guard);
            Assert.AreEqual(60,bird.Health[2]);
            var f=new Encounter("campus",Vector3.zero,Vector3.forward*11){OnCampus=true};
            f.InkImpact(true);
            for(int i=0;i<25;i++) f.Tick(default);
            guard=f.Ward;
            f.InkImpact(true);
            Assert.AreEqual(guard,f.Ward);
            Assert.Greater(f.GuardRecovery,1.9f);
            Assert.AreEqual(60,f.Health);
        }

        [TestCase(0,48,48)]
        [TestCase(1,32,32)]
        [TestCase(2,0,0)]
        public void SixStrokesDealDamageOnlyWithOpenLines(int pattern,int birdDamage,int dragonDamage)
        {
            var bird=new StormPack(CampusSite.Gate);
            var dragon=new Encounter("campus",Vector3.zero,Vector3.forward*11){OnCampus=true};
            for(int i=0;i<6;i++)
            {
                bool loop=pattern==2 || pattern==1 && i%3==0;
                bird.Cast(2,false,false,1,loop,4);
                if(dragon.State==Beast.Transform)
                    for(int tick=0;tick<90 && dragon.State==Beast.Transform;tick++) dragon.Tick(default);
                dragon.InkImpact(loop,4);
            }
            Assert.AreEqual(birdDamage,bird.MaxHealth-bird.Health[2]);
            Assert.AreEqual(dragonDamage,dragon.MaxHealth-dragon.Health);
            Assert.AreEqual(pattern>0,bird.Guard>0);
            Assert.AreEqual(pattern>0,dragon.Ward>0);
        }

        [Test]
        public void CampusBoundsAndGroundTravel()
        {
            var f=new Encounter("campus",Vector3.zero,Vector3.forward*11){OnCampus=true};
            var west=Encounter.CampusLimit(Vector3.left*100,Encounter.PlayerRadius);
            var east=Encounter.CampusLimit(Vector3.right*100,Encounter.PlayerRadius);
            Assert.Greater(east.x-west.x,64);
            Assert.Greater(Encounter.CampusLimit(Vector3.forward*100,Encounter.PlayerRadius).z,34);
            for(int i=0;i<45;i++) f.Tick(new Command{Direction=Vector3.left});
            Assert.AreEqual(-6,f.Player.x,.001f);
            Assert.Zero(f.Body.y);
            f.Lift(60);
            Assert.AreEqual(32,f.Altitude);
        }

        [TestCase(true)]
        [TestCase(false)]
        public void DragonWarnsAtTheFlightHeightAndCanKnockBack(bool lightning)
        {
            var f=new Encounter("campus",Vector3.zero,Vector3.forward*11){OnCampus=true};
            f.Lift(13);
            if(lightning) for(int i=0;i<3;i++) f.InkImpact(false);
            for(int i=0;i<160 && f.State!=Beast.Warn;i++) f.Tick(default);
            Assert.AreEqual(Beast.Warn,f.State);
            Assert.AreEqual(13,f.MarkHeight);
            f.Lift(-4);
            // Recovery varies per volley. Check each impact before the next can land.
            for(int i=0;i<85 && f.Landed==0;i++) f.Tick(default);
            Assert.AreEqual(1,f.Landed);
            Assert.IsFalse(f.DirectHit);
            Assert.AreEqual(100,f.HP);
            for(int i=0;i<260 && f.Landed==1;i++) f.Tick(default);
            Assert.AreEqual(2,f.Landed);
            Assert.AreEqual(9,f.MarkHeight);
            Assert.IsTrue(f.DirectHit);
            Assert.Less(f.HP,100);
            for(int i=0;i<12;i++) f.Tick(default);
            Assert.Greater(f.Body.y,12);
            Assert.Greater(f.Player.magnitude,1);
        }
    }
}
