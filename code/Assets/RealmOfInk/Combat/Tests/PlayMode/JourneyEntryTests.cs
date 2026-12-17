using System.Collections;
using NUnit.Framework;
using RealmOfInk.Combat.Integration;
using RealmOfInk.Spatial;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace RealmOfInk.Combat.Tests
{
    public sealed class JourneyEntryTests
    {
        [TestCase(30)]
        [TestCase(60)]
        [TestCase(144)]
        public void RecordingTurnsAlongShortArcAndStopsWhileDrawing(int fps)
        {
            var pose=new Vector2(355,0);
            var velocity=Vector2.zero;
            var target=new Vector2(5,-110);
            float dt=1f/fps;
            for(int i=0;i<fps*2;i++)
            {
                var next=CombatJourney.TurnTowards(pose,target,ref velocity,dt,false,true);
                Assert.That(Vector2.Distance(next,pose),Is.LessThanOrEqualTo(192*dt+.001f));
                Assert.That(next.y,Is.InRange(-78f,78f));
                if(i==0)
                {
                    Assert.Greater(next.x,pose.x);
                    Assert.AreEqual(next,CombatJourney.TurnTowards(next,target,ref velocity,dt,true,true));
                    Assert.AreEqual(Vector2.zero,velocity);
                }
                pose=next;
            }
            Assert.AreEqual(365,pose.x,.01f);
            Assert.AreEqual(-78,pose.y,.01f);
        }

        [Test]
        public void RecordingPanDoesNotSnapOnReversal()
        {
            var velocity=new Vector2(86,0);
            var next=CombatJourney.TurnTowards(Vector2.zero,new Vector2(-100,0),ref velocity,1f/30,false,false);
            Assert.That(next.x,Is.InRange(0f,86f/30));
            Assert.AreEqual(86-345f/30,velocity.x,.001f);
        }

        [Test]
        public void RecoveryRewardsDeliberateStrokes()
        {
            float force=SigilReader.Strength(.7f,SigilReader.Recovery);
            Assert.AreEqual(.7f,force,.0001f);
            Assert.AreEqual(.25f*force,SigilReader.Strength(.7f,SigilReader.Recovery*.5f),.0001f);
            Assert.AreEqual(0,SigilReader.Strength(.7f,0));
            Assert.AreEqual(force,SigilReader.Strength(.7f,5));
        }

        [TestCase(1280,720)]
        [TestCase(1440,900)]
        [TestCase(2560,1080)]
        public void MousePauseFollowsTheHud(int width,int height)
        {
            float scale=Mathf.Min(width/1280f,height/720f);
            var center=new Vector2(width*.5f,height*.5f);
            var button=center+new Vector2(516,-313)*scale;
            Assert.IsTrue(CombatJourney.OverPause(button,width,height));
            Assert.IsFalse(CombatJourney.OverPause(center,width,height));
            Assert.IsFalse(CombatJourney.OverPause(button+Vector2.up*40*scale,width,height));
        }

        [TestCase(1280,720)]
        [TestCase(1440,900)]
        [TestCase(2560,1080)]
        public void DemoUsesOneUnevenStrokeAtATime(int width,int height)
        {
            for(int i=0;i<16;i++)
            {
                var raw=new System.Collections.Generic.List<Vector2>();
                for(int k=0;k<=16;k++)
                {
                    var p=CombatJourney.DemoPoint(i,k/16f,width,height);
                    Assert.That(p.x,Is.InRange(0f,(float)width));
                    Assert.That(p.y,Is.InRange(0f,(float)height));
                    raw.Add(p);
                }
                var fit=new System.Collections.Generic.List<Vector2>();
                BrushCurve.Fit(raw,height,new System.Collections.Generic.List<Vector2>(),fit);
                float length=BrushCurve.Length(fit);
                Assert.Greater(length,height*.5f);
                Assert.AreEqual(i%2==1,Vector2.Distance(fit[0],fit[^1])<.13f*length);
                Assert.Greater(Vector2.Distance(raw[0],raw[^1]),.002f*height);
            }
        }

        [UnityTest]
        public IEnumerator PlayerEntryBuildsOneHeroAndASketchLandscape()
        {
            Assert.AreEqual("Assets/RealmOfInk/Combat/CombatJourney.unity", SceneUtility.GetScenePathByBuildIndex(0));
            yield return SceneManager.LoadSceneAsync(0);
            var journey = Object.FindFirstObjectByType<CombatJourney>();
            Assert.IsNotNull(journey);
            float deadline = Time.realtimeSinceStartup + 145;
            yield return null;
            Assert.IsTrue(journey.AtTitle);
            Assert.AreEqual(CombatJourney.Lesson.None,journey.Practice);
            Assert.IsFalse(journey.Automatic);
            Assert.AreEqual(CursorLockMode.None,Cursor.lockState);
            journey.StartFromTitle(false);
            Assert.IsFalse(journey.AtTitle);
            while (journey.State == CombatJourney.Phase.Loading && Time.realtimeSinceStartup < deadline)
                yield return null;
            Assert.AreEqual(CombatJourney.Phase.Courtyard, journey.State);
            var trial = Object.FindFirstObjectByType<CourtyardTrialDriver>();
            var bridge = trial.GetComponent<CourtyardBridge>();
            Assert.IsTrue(trial.AwaitingAwakening);
            var rig = Object.FindFirstObjectByType<CombatRig>();
            Assert.IsNotNull(rig);
            Assert.IsNotNull(rig.transform.Find("Spine/Cloud wing"));
            Assert.IsNotNull(rig.transform.Find("Falling stars"));
            Assert.IsFalse(bridge.Built);
            Assert.IsNotNull(rig.transform.Find("Falling stars/Lingnan/College"));
            var plaza=rig.transform.Find("Falling stars");
            Assert.IsNotNull(plaza.Find("Kapok/Tail"));
            Assert.IsNotNull(plaza.Find("Peng/Wing1"));
            Assert.IsNotNull(plaza.Find("Dragon/Head"));
            Assert.IsNotNull(plaza.Find("Dragon/Scale21"));
            var entryView=trial.View;
            Assert.IsNotNull(plaza.Find("Lingnan/Canopy"));
            Assert.IsNull(plaza.Find("Lingnan/Seal"));
            Assert.IsNull(plaza.Find("Lingnan/Door"));
            Assert.AreEqual(1,journey.Objective);
            yield return null;
            Assert.AreEqual(CombatJourney.Lesson.Stroke,journey.Practice);
            Assert.IsTrue(trial.HoldForPractice);
            Assert.IsFalse(journey.DrawForCheck(new[]{Vector2.zero,Vector2.one}));
            journey.SetPaused(true);
            yield return null;
            Assert.IsFalse(journey.DrawForCheck(new[]{Vector2.zero,Vector2.right*320}));
            journey.SetPaused(false);
            yield return null;
            Assert.IsTrue(journey.DrawForCheck(new[]{Vector2.zero,Vector2.right*320}));
            yield return new WaitForSeconds(1.3f);
            Assert.AreEqual(CombatJourney.Lesson.Loop,journey.Practice);
            Assert.IsTrue(journey.DrawForCheck(new[]{Vector2.zero,Vector2.right*320}));
            yield return new WaitForSeconds(1.3f);
            Assert.AreEqual(CombatJourney.Lesson.Loop,journey.Practice);
            Assert.Zero(journey.Impacts);
            journey.SkipPractice();
            Assert.IsFalse(trial.HoldForPractice);
            yield return null;
            Assert.AreEqual(1,journey.Briefing);
            Assert.IsTrue(journey.Paused);
            Assert.AreEqual(0,Time.timeScale);
            Assert.AreEqual(CursorLockMode.None,Cursor.lockState);
            journey.ContinueBriefing();
            Assert.IsFalse(journey.Paused);
            Assert.AreEqual(0,journey.Briefing);
            float scale=Time.timeScale;
            bool audio=AudioListener.pause;
            Assert.Greater(scale,0);
            Assert.IsFalse(audio);
            yield return null;
            try
            {
                journey.SetPaused(true);
                Assert.AreEqual(0,journey.Briefing);
                float now=Time.time;
                yield return null;
                yield return null;
                Assert.AreEqual(now,Time.time,.0001f);
                Assert.IsTrue(AudioListener.pause);
                Assert.IsFalse(journey.DrawForCheck(new[]{Vector2.zero,Vector2.up*100}));
            }
            finally { journey.SetPaused(false); }
            Assert.AreEqual(scale,Time.timeScale);
            Assert.AreEqual(audio,AudioListener.pause);
            var city=plaza.Find("City projections");
            Assert.IsNotNull(city.Find("Pearl River/Neon"));
            Assert.IsTrue(city.gameObject.activeInHierarchy);
            Assert.IsFalse(plaza.Find("Lingnan/Rain reflection").GetComponent<Camera>().enabled);
            var block=new MaterialPropertyBlock();
            plaza.Find("Lingnan/Rain tiles").GetComponent<MeshRenderer>().GetPropertyBlock(block);
            Assert.IsNotNull(block.GetTexture("_Relief"));
            Assert.IsNotNull(block.GetTexture("_Occlusion"));
            Assert.Greater(rig.transform.Find("Spine/Head").GetComponent<MeshFilter>().sharedMesh.vertexCount,3500);
            var net = new SigilReader();
            Assert.AreEqual(1,net.Classify(new[]{Vector2.zero,Vector2.right*150,Vector2.up*150,Vector2.one*150}));
            Assert.AreEqual(2,net.Classify(new[]{Vector2.zero,new Vector2(75,150),Vector2.right*150}));
            var circle = new Vector2[25];
            for(int i=0;i<25;i++) circle[i]=new Vector2(Mathf.Sin(i*Mathf.PI/12),Mathf.Cos(i*Mathf.PI/12))*80;
            Assert.AreEqual(3,net.Classify(circle));
            Assert.AreEqual(0,net.Classify(new[]{Vector2.zero,Vector2.right*30,Vector2.right*90}));
            Assert.IsNotNull(plaza.Find("Lingnan/Mark"));
            // The camera and the first visible rig are posed in LateUpdate.
            yield return null;
            Assert.IsTrue(plaza.Find("Kapok").gameObject.activeInHierarchy);
            Assert.IsTrue(plaza.Find("Peng").gameObject.activeInHierarchy);
            Assert.IsTrue(plaza.Find("Dragon").gameObject.activeInHierarchy);
            Assert.AreEqual(15,Resources.LoadAll<AudioClip>("Echo").Length);
            Assert.IsFalse(net.Submit(1,new[]{Vector2.zero,Vector2.one}));
            Assert.IsTrue(net.Submit(1,new[]{Vector2.zero,Vector2.up*100},circle));
            Assert.IsTrue(net.Closed);
            Assert.AreEqual(2,net.Lines);
            Assert.IsFalse(net.Submit(1,circle),"A second release in the same frame is suppressed");
            Assert.AreEqual(1,net.Wave);
            yield return null;
            Assert.IsTrue(journey.FirstPerson);
            Assert.IsFalse(rig.transform.Find("Spine").gameObject.activeSelf);
            Assert.IsTrue(rig.transform.Find("Falling stars").gameObject.activeSelf);
            var orbit = Object.FindFirstObjectByType<OrbitCamera>();
            Assert.Less(Vector3.Distance(orbit.transform.position, trial.PlayerAnchor.position + Vector3.up*.82f),.01f);
            Assert.AreEqual(75,trial.View.fieldOfView);
            var hands=trial.View.transform.Find("First person");
            Assert.IsTrue(hands.Find("Seal hand").gameObject.activeInHierarchy);
            Assert.Greater(hands.Find("Brush hand").GetComponent<MeshFilter>().sharedMesh.vertexCount,1000);
            Vector3 initial=trial.View.transform.forward;
            orbit.Turn(9,7);
            yield return null;
            Assert.Less(trial.View.transform.forward.z,initial.z-.2f);
            Assert.That(trial.View.transform.forward.x,Is.GreaterThan(.65f));
            Assert.Greater(trial.View.transform.forward.y,initial.y+.15f);
            orbit.Turn(-9,-7);
            Assert.IsTrue(orbit.FirstPerson);
            var origin=plaza.position;
            yield return new WaitForSeconds(.4f);
            Assert.Zero(trial.Altitude,"A grounded player stays on the paving until struck.");
            Assert.Less(Vector3.Distance(origin,plaza.position),.01f);
            Vector3[] drawn=null;
            bridge.StrokeAccepted+=points=>drawn=points;
            journey.StartDemo();
            while (!bridge.Built && Time.realtimeSinceStartup < deadline) yield return null;
            Assert.IsFalse(trial.AwaitingAwakening);
            Assert.IsTrue(trial.AvenueOpen);
            Assert.IsFalse(city.gameObject.activeInHierarchy);
            Assert.AreEqual(1f,Shader.GetGlobalFloat("_CampusDay"));
            Assert.AreEqual(0,trial.Altitude);
            Assert.IsTrue(plaza.gameObject.activeInHierarchy);
            Assert.Less(Vector3.Distance(origin,plaza.position),.01f);
            Assert.Greater(trial.PlayerAnchor.position.z-origin.z,21f);
            Assert.GreaterOrEqual(journey.Impacts,5);
            Assert.IsTrue(orbit.FirstPerson);
            Assert.IsTrue(hands.gameObject.activeSelf);
            Assert.IsFalse(rig.transform.Find("Spine").gameObject.activeSelf);
            Assert.IsTrue(bridge.Built);
            Assert.Greater(bridge.Samples,12);
            Assert.IsTrue(System.Array.Exists(drawn,p=>p.x>.12f));
            Assert.IsTrue(System.Array.Exists(drawn,p=>p.x<-.12f));
            Assert.Greater(bridge.Vertices, 0);
            Assert.Greater(bridge.Triangles, 0);
            var horizon = GameObject.Find("Sketch horizon").GetComponent<MeshFilter>().sharedMesh;
            Assert.AreEqual(291, horizon.vertexCount);
            Assert.AreEqual(384, horizon.triangles.Length / 3);
            Assert.AreEqual(1, Camera.allCamerasCount);
            Assert.AreEqual(3,journey.Objective);
            Assert.IsFalse(trial.CurrentTrial.GateOpen);
            while(journey.State==CombatJourney.Phase.Courtyard && Time.realtimeSinceStartup<deadline) yield return null;
            Assert.AreEqual(CombatJourney.Phase.Battle,journey.State);
            Assert.AreEqual(4,journey.Objective);
            Assert.IsTrue(trial.CurrentTrial.GateOpen);
            Assert.IsFalse(journey.Paused);
            Assert.AreEqual(0,journey.Briefing);
            Assert.IsFalse(trial.CurrentTrial.SealActive);
            Assert.AreSame(entryView,journey.battle.view);
            Assert.IsTrue(plaza.gameObject.activeInHierarchy);
            Assert.IsTrue(trial.HoldForBattle);
            Assert.IsTrue(journey.battle.transform.Find("Dragon").gameObject.activeInHierarchy);
            journey.battle.ResetTrial(false);
            Assert.IsTrue(journey.FirstPerson);
            yield return null;
            yield return null;
            var fight=journey.battle.Fight;
            Assert.IsFalse(journey.battle.Playback);
            int step=journey.battle.Steps;
            try
            {
                journey.SetPaused(true);
                yield return null;
                yield return null;
                Assert.AreEqual(step,journey.battle.Steps);
            }
            finally { journey.SetPaused(false); }
            Assert.IsTrue(journey.DrawForCheck(new[]{Vector2.left*100,Vector2.right*100}));
            Assert.AreEqual(60,fight.Health);
            yield return new WaitForSeconds(.12f);
            Assert.AreEqual(60,fight.Health);
            yield return new WaitForSeconds(.68f);
            Assert.AreEqual(60-2*BrushCurve.DropCount(200,Screen.height,1),fight.Health);
            Assert.AreEqual(1,journey.battle.Strikes);
            yield return SceneManager.LoadSceneAsync("SpaceLab");
        }
    }
}
