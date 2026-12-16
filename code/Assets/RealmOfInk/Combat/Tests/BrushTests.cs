using System.Collections.Generic;
using NUnit.Framework;
using UnityEngine;

namespace RealmOfInk.Combat.Tests
{
    public sealed class BrushTests
    {
        static List<Vector2> Fit(List<Vector2> p)
        {
            var result=new List<Vector2>();
            BrushCurve.Fit(p,900,new List<Vector2>(),result);
            return result;
        }

        [Test]
        public void JitterIsFilteredWithoutInflatingInk()
        {
            var p=new List<Vector2>();
            for(int i=0;i<=100;i++) p.Add(new Vector2(i*3,i%2==1?4:0));
            var curve=Fit(p);
            Assert.That(BrushCurve.Length(curve),Is.EqualTo(300).Within(.01));
            foreach(var v in curve) Assert.That(v.y,Is.EqualTo(0).Within(.01));
            Assert.AreEqual(p[0],curve[0]);
            Assert.AreEqual(p[^1],curve[^1]);
        }

        [Test]
        public void BoltKeepsCornersAndRoughOvalCloses()
        {
            var bolt=new List<Vector2>{Vector2.zero,new(93,102),new(22,95),new(128,223)};
            var curve=Fit(bolt);
            foreach(var p in bolt) Assert.Contains(p,curve);
            var oval=new List<Vector2>();
            for(int i=0;i<48;i++)
            {
                float a=i*Mathf.PI/24;
                oval.Add(new Vector2(Mathf.Cos(a)*95,Mathf.Sin(a)*65)*(1+.04f*Mathf.Sin(13*a)));
            }
            var fitted=Fit(oval);
            Assert.AreEqual(fitted[0],fitted[^1]);
            Assert.That(BrushCurve.Length(fitted),Is.InRange(490f,540f));
        }

        [Test]
        public void WideStrokeHitsSmallFacadeBetweenItsEndpoints()
        {
            var a=new Vector3(-2,0,0); var b=-a;
            var p=new Vector3(.3f,-1,4); var q=new Vector3(.5f,1,4); var r=new Vector3(.7f,-1,4);
            Assert.IsTrue(StrokeSweep.Triangle(a,b,Vector3.forward*16,p,q,r,out float t,out var hit));
            Assert.AreEqual(.25f,t,.0001f);
            Assert.That(hit.x,Is.InRange(.399f,.601f));
            Assert.IsFalse(StrokeSweep.Triangle(a,Vector3.zero,Vector3.forward*16,r,q,p,out _,out _));
            Assert.IsFalse(StrokeSweep.Triangle(a,b,Vector3.forward*3,p,q,r,out _,out _));
        }

        [Test]
        public void SlopingRoofHitsAtFirstContactFromEitherSide()
        {
            var p=new Vector3(-1,0,2); var q=new Vector3(1,0,6); var r=new Vector3(0,2,4);
            var a=new Vector3(-1,1,0); var b=new Vector3(1,1,0);
            Assert.IsTrue(StrokeSweep.Triangle(a,b,Vector3.forward*10,p,q,r,out float t,out var hit));
            Assert.AreEqual(.3f,t,.0001f);
            Assert.AreEqual(-.5f,hit.x,.0001f);
            Assert.IsTrue(StrokeSweep.Triangle(b,a,Vector3.forward*10,r,q,p,out t,out _));
            Assert.AreEqual(.3f,t,.0001f);
        }

        [Test]
        public void BlastScalesWithInkNotResolution()
        {
            float D(float arc,float h)=>BrushCurve.Diameter(BrushCurve.Charge(arc,h));
            Assert.AreEqual(D(100,600),D(300,1800),.0001f);
            Assert.Greater(D(1024,900),D(80,900)*2.5f);
            Assert.Greater(D(400,900),D(200,900));
            Assert.LessOrEqual(D(500000,900),9);
        }
    }
}
