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
        [UnityTest]
        public IEnumerator PlayerEntryBuildsOneHeroAndASketchLandscape()
        {
            Assert.AreEqual("Assets/RealmOfInk/Combat/CombatJourney.unity", SceneUtility.GetScenePathByBuildIndex(0));
            yield return SceneManager.LoadSceneAsync(0);
            var journey = Object.FindFirstObjectByType<CombatJourney>();
            Assert.IsNotNull(journey);
            float deadline = Time.realtimeSinceStartup + 75;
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
            Assert.AreEqual(1,net.Wave);
            journey.ToggleView();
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
            journey.ToggleView();
            Assert.IsFalse(hands.gameObject.activeSelf);
            Assert.IsTrue(rig.transform.Find("Spine").gameObject.activeSelf);
            Assert.IsFalse(orbit.FirstPerson);
            var origin=plaza.position;
            yield return new WaitForSeconds(.4f);
            Assert.Zero(trial.Altitude,"A grounded player stays on the paving until struck.");
            Assert.Less(Vector3.Distance(origin,plaza.position),.01f);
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
            Assert.GreaterOrEqual(journey.Impacts,7);
            // ToggleView snaps immediately. During autoplay the next Update moves the
            // anchor before LateUpdate places the camera for that next frame.
            journey.ToggleView();
            Assert.Less(Vector3.Distance(orbit.transform.position, trial.PlayerAnchor.position + Vector3.up*.82f),.01f);
            journey.ToggleView();
            Assert.IsTrue(bridge.Built);
            Assert.Greater(bridge.Vertices, 0);
            Assert.Greater(bridge.Triangles, 0);
            var horizon = GameObject.Find("Sketch horizon").GetComponent<MeshFilter>().sharedMesh;
            Assert.AreEqual(291, horizon.vertexCount);
            Assert.AreEqual(384, horizon.triangles.Length / 3);
            Assert.AreEqual(1, Camera.allCamerasCount);
            Assert.IsFalse(trial.Interact(),"The seal is across the river");
            while(journey.State==CombatJourney.Phase.Courtyard && Time.realtimeSinceStartup<deadline) yield return null;
            Assert.AreEqual(CombatJourney.Phase.Battle,journey.State);
            Assert.AreSame(entryView,journey.battle.view);
            Assert.IsTrue(plaza.gameObject.activeInHierarchy);
            Assert.IsTrue(trial.HoldForBattle);
            Assert.IsTrue(journey.battle.transform.Find("Dragon").gameObject.activeInHierarchy);
            journey.battle.ResetTrial(false);
            if(!journey.FirstPerson) journey.ToggleView();
            yield return null;
            yield return null;
            var fight=journey.battle.Fight;
            Assert.IsFalse(journey.battle.Playback);
            Assert.IsTrue(journey.DrawForCheck(new[]{Vector2.left*100,Vector2.right*100}));
            Assert.AreEqual(360,fight.Health);
            yield return new WaitForSeconds(.12f);
            Assert.AreEqual(360,fight.Health);
            yield return new WaitForSeconds(.68f);
            Assert.AreEqual(324,fight.Health);
            Assert.AreEqual(1,journey.battle.Strikes);
            yield return SceneManager.LoadSceneAsync("SpaceLab");
        }
    }
}
