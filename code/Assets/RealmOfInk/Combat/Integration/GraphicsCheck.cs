using System;
using System.Collections;
using System.IO;
using System.Threading.Tasks;
using RealmOfInk.Shared;
using UnityEngine;
using Unity.Collections;
using RealmOfInk.Spatial;
using UnityEngine.SceneManagement;

namespace RealmOfInk.Combat.Integration
{
    // Opt-in standalone regression. Use normal scenes, cameras and shadow provider.
    public sealed class GraphicsCheck : MonoBehaviour
    {
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Launch()
        {
            var args=Environment.GetCommandLineArgs();
            if(Application.isEditor || (Array.IndexOf(args,"-graphicsSmoke")<0 && Array.IndexOf(args,"-stormFilm")<0 && Array.IndexOf(args,"-inkAudit")<0 && Array.IndexOf(args,"-briefingAudit")<0 && Array.IndexOf(args,"-titleAudit")<0)) return;
            Application.runInBackground=true;
            var runner=new GameObject("Graphics check");
            DontDestroyOnLoad(runner);
            runner.AddComponent<GraphicsCheck>();
        }

        static CombatJourney Ready()
        {
            var j=FindFirstObjectByType<CombatJourney>();
            return j && j.State==CombatJourney.Phase.Courtyard ? j : null;
        }

        void OnEnable()=>Application.logMessageReceived+=Abort;
        void OnDisable()=>Application.logMessageReceived-=Abort;
        void Abort(string message,string stack,LogType kind)
        {
            if(kind==LogType.Exception || kind==LogType.Error) Application.Quit(1);
        }
        float timeout=240;
        void Update()
        {
            if(Time.realtimeSinceStartup>timeout) Application.Quit(1);
        }

        readonly WaitForEndOfFrame end=new();
        RenderTexture target;

        void RenderView()
        {
            var camera=Camera.allCameras[0];
            var previous=camera.targetTexture;
            try
            {
                camera.targetTexture=target;
                camera.Render();
            }
            finally { camera.targetTexture=previous; }
        }

        IEnumerator Frame(string label)
        {
            yield return end;
            SaveFrame(label);
        }

        // Static elevations in the playable scene. Clip foreground combatants, restore the player view.
        void CampusViews()
        {
            var camera=Camera.allCameras[0];
            var rig=camera.transform;
            var sceneRoot=GameObject.Find("Falling stars").transform;
            var city=sceneRoot.Find("City projections").gameObject;
            var excluded=new System.Collections.Generic.List<Renderer>();
            foreach(string name in new[]{"Kapok","Peng","Dragon"})
                foreach(var r in sceneRoot.Find(name).GetComponentsInChildren<Renderer>())
                    if(!r.forceRenderingOff) excluded.Add(r);
            var pose=new Pose(rig.position,rig.rotation);
            float near=camera.nearClipPlane, fov=camera.fieldOfView, day=Shader.GetGlobalFloat("_CampusDay");
            void Capture(string label,Vector3 eye,Vector3 aim,float lens,float clip)
            {
                rig.SetPositionAndRotation(eye,Quaternion.LookRotation(aim-eye));
                camera.fieldOfView=lens;
                camera.nearClipPlane=clip;
                SaveFrame(label);
            }
            try
            {
                foreach(var r in excluded) r.forceRenderingOff=true;
                Capture("CollegeNight",new(-11,3,-34),new(16,8.2f,-37.375f),48,2);
                city.SetActive(false);
                Shader.SetGlobalFloat("_CampusDay",1);
                Capture("CollegeDay",new(-13,3.2f,-49),new(16,7.6f,-38),43,2);
                Capture("NorthGate",new(0,2,-16),new(0,5.48f,7),50,2);
                Capture("Inscription",new(0,9.12f,-3),new(0,9.12f,7),28,2);
                Capture("NorthGateBack",new(0,2,30),new(0,5.48f,7),50,2);
                Capture("Huaishi",new(0,3,17),new(0,9.25f,50),38,2);
                Capture("HuaishiPortal",new(0,4.45f,44),new(0,5.58f,52.8f),39,1);
                Capture("HuaishiEmblem",new(0,5.91f,49),new(0,5.91f,52.74f),24,1);
            }
            finally
            {
                camera.nearClipPlane=near;
                camera.fieldOfView=fov;
                rig.SetPositionAndRotation(pose.position,pose.rotation);
                Shader.SetGlobalFloat("_CampusDay",day);
                city.SetActive(true);
                foreach(var r in excluded) r.forceRenderingOff=false;
            }
        }

        void SaveFrame(string label)
        {
            RenderView();
            var previous=RenderTexture.active;
            var frame=new Texture2D(target.width,target.height,TextureFormat.RGB24,false);
            try
            {
                RenderTexture.active=target;
                frame.ReadPixels(new Rect(0,0,target.width,target.height),0,0,false);
                frame.Apply(false);
            }
            finally { RenderTexture.active=previous; }
            string folder=Path.Combine(Application.persistentDataPath,"Kangleyuan");
            Directory.CreateDirectory(folder);
            var file=Path.Combine(folder,label+".png");
            File.WriteAllBytes(file,frame.EncodeToPNG());
            Destroy(frame);
            Debug.Log("Graphics frame "+file);
        }

        static float MixFrame(BinaryWriter output)
        {
            int count=AudioRenderer.GetSampleCountForCaptureFrame()*2;
            using var pcm=new NativeArray<float>(count,Allocator.Temp);
            if(!AudioRenderer.Render(pcm)) throw new InvalidOperationException("Audio render failed");
            float peak=0;
            foreach(var value in pcm)
            {
                peak=Mathf.Max(peak,Mathf.Abs(value));
                output?.Write(value);
            }
            return peak;
        }

        IEnumerator Record(CombatJourney journey)
        {
            // The film advances in fixed steps, independent of JPEG encoding wall time.
            timeout=Time.realtimeSinceStartup+900;
            string folder=Path.Combine(Application.persistentDataPath,"Kangleyuan","CampusFilm",DateTime.Now.ToString("yyyyMMdd-HHmmss-fff"));
            Debug.Log("Storm film folder "+folder);
            Directory.CreateDirectory(folder);
            var rgb=new Texture2D(Screen.width,Screen.height,TextureFormat.RGB24,false);
            var width=(uint)rgb.width;
            var height=(uint)rgb.height;
            var format=rgb.graphicsFormat;
            // Reuse a bounded set of CPU buffers. Unity camera and audio access stay on the main thread.
            var pixels=new byte[3][];
            var writers=new Task[pixels.Length];
            for(int k=0;k<pixels.Length;k++) pixels[k]=new byte[rgb.GetRawTextureData<byte>().Length];
            using var file=new BinaryWriter(File.Create(Path.Combine(folder,"mix.f32")));
            float peak=0;
            try
            {
                journey.StartDemo();
                int ending=0, frames=0;
                string lastStage=null;
                for(int i=0;i<4800 && ending<CombatJourney.FilmEndingFrames;i++)
                {
                    if(journey.State==CombatJourney.Phase.Cleared) ending++;
                    if(journey.State==CombatJourney.Phase.Defeat)
                        throw new InvalidOperationException("Film ended in defeat");
                    yield return end;
                    string stage=journey.State==CombatJourney.Phase.Battle
                        ? (journey.battle.Fight.Second?"Thunder":"Breath")
                        : journey.State==CombatJourney.Phase.Courtyard
                            ? journey.Patrol.Site+(journey.Patrol.Cleared?" cleared":"")
                            : journey.State.ToString();
                    if(stage!=lastStage)
                    {
                        Debug.Log($"Storm film frame={i} stage={stage}");
                        lastStage=stage;
                    }
                    rgb.ReadPixels(new Rect(0,0,rgb.width,rgb.height),0,0,false);
                    int slot=i%pixels.Length;
                    writers[slot]?.GetAwaiter().GetResult();
                    var frame=pixels[slot];
                    rgb.GetRawTextureData<byte>().CopyTo(frame);
                    string name=Path.Combine(folder,$"{i:D4}.jpg");
                    writers[slot]=Task.Run(()=>File.WriteAllBytes(name,
                        ImageConversion.EncodeArrayToJPG(frame,format,width,height,0,93)));
                    peak=Mathf.Max(peak,MixFrame(file));
                    frames++;
                }
                foreach(var writer in writers) writer?.GetAwaiter().GetResult();
                if(ending<CombatJourney.FilmEndingFrames) throw new InvalidOperationException("Film timed out");
                Debug.Log($"Storm ending {journey.State} frames={frames}");
                Debug.Log($"Storm film samples={AudioSettings.outputSampleRate} peak={peak:F4}");
            }
            finally
            {
                AudioRenderer.Stop();
                Destroy(rgb);
            }
            Application.Quit(peak>.001f?0:1);
        }

        void ScreenFrame(string name)
        {
            string folder=Path.Combine(Application.persistentDataPath,"Kangleyuan");
            Directory.CreateDirectory(folder);
            var frame=ScreenCapture.CaptureScreenshotAsTexture();
            File.WriteAllBytes(Path.Combine(folder,name+".png"),frame.EncodeToPNG());
            Destroy(frame);
        }

        IEnumerator Briefings(CombatJourney j)
        {
            Time.captureFramerate=30;
            for(int frame=0;frame<12;frame++) yield return end;
            ScreenFrame("PracticeStroke");
            if(j.Practice!=CombatJourney.Lesson.Stroke || !j.DrawForCheck(new[]{Vector2.zero,new Vector2(300,90)}))
                throw new InvalidOperationException("Missing stroke lesson");
            for(int frame=0;frame<35;frame++) yield return end;
            ScreenFrame("PracticeLoop");
            var loop=new Vector2[33];
            for(int k=0;k<loop.Length;k++) loop[k]=new Vector2(Mathf.Cos(k*Mathf.PI/16),Mathf.Sin(k*Mathf.PI/16))*125;
            if(j.Practice!=CombatJourney.Lesson.Loop || !j.DrawForCheck(loop))
                throw new InvalidOperationException("Missing loop lesson");
            for(int frame=0;frame<22;frame++) yield return end;
            if(j.Practice!=CombatJourney.Lesson.Complete || j.Patrol.Guard<=0 || j.Patrol.Age!=0 ||
               j.Patrol.Life!=100 || j.Patrol.Health[j.Patrol.Focus]!=j.Patrol.MaxHealth || j.Impacts!=0)
                throw new InvalidOperationException("Practice affected combat");
            ScreenFrame("InkShield");
            Debug.Log("Audit practice PASS");
            for(int expected=1;expected<=4;expected++)
            {
                yield return new WaitUntil(()=>j.Briefing!=0 || j.State==CombatJourney.Phase.Defeat);
                float age=j.Patrol.Age;
                if(j.Briefing!=expected || j.Objective!=expected ||
                    (expected==1 || expected==3) && age!=0)
                    throw new InvalidOperationException($"Unexpected introduction {j.Briefing}, expected {expected}");
                for(int k=0;k<16;k++) yield return end;
                if(!j.Paused || j.Patrol.Age!=age || Time.timeScale!=0 || !AudioListener.pause ||
                    expected==4 && (j.battle.Steps!=0 || j.battle.Fight.Attack.Serial!=0))
                    throw new InvalidOperationException("Combat advanced during introduction "+expected);
                ScreenFrame("Intro"+expected);
                Debug.Log("Audit frozen introduction "+expected);
                j.ContinueBriefing();
                if(j.Paused || j.Briefing!=0 || Time.timeScale!=1 || AudioListener.pause)
                    throw new InvalidOperationException("Introduction did not release pause");
                if(expected==1) j.StartDemo();
            }
            yield return new WaitUntil(()=>j.battle.Fight.Attack.Serial>0);
            Debug.Log("Audit introductions PASS");
            Application.Quit(0);
        }

        IEnumerator Audit(CombatJourney j)
        {
            Time.captureFramerate=30;
            var trial=FindFirstObjectByType<CourtyardTrialDriver>();
            j.SkipPractice();
            yield return new WaitUntil(()=>j.Briefing==1);
            j.ContinueBriefing();
            yield return end;
            j.SetPaused(true);
            float elapsed=j.Patrol.Age;
            for(int i=0;i<8;i++) yield return end;
            if(!j.Paused || j.Patrol.Age!=elapsed || Time.timeScale!=0 || !AudioListener.pause)
                throw new InvalidOperationException("Pause failed");
            ScreenFrame("JourneyPause");
            j.SetPaused(false);
            yield return end;
            var start=trial.PlayerAnchor.position;
            float rise=0,push=0;
            int hits=0,life=100;
            bool saved=false;
            for(int k=0;k<600 && !j.Patrol.Failed;k++)
            {
                yield return end;
                if(j.Patrol.Life<life)
                {
                    life=j.Patrol.Life;
                    hits++;
                    Debug.Log($"Audit hit {hits} hp={life}");
                }
                Vector3 motion=trial.PlayerAnchor.position-start;
                rise=Mathf.Max(rise,motion.y);
                push=Mathf.Max(push,Vector3.ProjectOnPlane(motion,Vector3.up).magnitude);
                if(!saved && life<100 && rise>2.9f && push>3.4f)
                {
                    ScreenFrame("Health");
                    saved=true;
                }
            }
            if(!saved || rise<3.1f || push<4.7f || !j.Patrol.Failed || life!=0 || hits!=5)
                throw new InvalidOperationException($"Idle damage failed hit={hits} rise={rise} push={push} hp={life}");
            var fallen=trial.PlayerAnchor.position;
            var look=trial.View.transform.rotation;
            for(int k=0;k<22;k++)
            {
                yield return end;
                if(j.State!=CombatJourney.Phase.Defeat || !j.Paused || Time.timeScale!=0 || !AudioListener.pause ||
                   trial.PlayerAnchor.position!=fallen || trial.View.transform.rotation!=look ||
                   Cursor.lockState!=CursorLockMode.None || j.DrawForCheck(new[]{Vector2.zero,Vector2.up*120}))
                    throw new InvalidOperationException("Defeated player received input");
            }
            ScreenFrame("Lost");
            j.RestartJourney();
            for(int frame=0;frame<240 && j.State==CombatJourney.Phase.Loading;frame++) yield return null;
            trial=FindFirstObjectByType<CourtyardTrialDriver>();
            if(j.State!=CombatJourney.Phase.Courtyard || !trial.AwaitingAwakening || j.Patrol.Life!=100 || j.Patrol.North)
                throw new InvalidOperationException("Restart must return to the school");
            yield return end;
            if(j.Briefing!=1) throw new InvalidOperationException("Missing retry introduction");
            j.ContinueBriefing();
            yield return end;
            ScreenFrame("Retry");
            var hand=trial.View.transform.Find("First person/Brush hand");
            var idle=hand.localPosition;
            for(int k=0;k<40;k++)
            {
                float t=k/39f;
                j.StrokeSample(new Vector2((.25f+t*.48f)*Screen.width,(.42f-.16f*Mathf.Sin(t*6.1f))*Screen.height));
                yield return end;
            }
            ScreenFrame("Brush");
            var change=(idle-hand.localPosition).magnitude;
            j.EndSample();
            if(idle.x<=0 || change<.08f || j.Patrol.Life!=100) throw new InvalidOperationException("Retry or right-hand animation");
            Debug.Log($"Audit PASS hp=0->100 rise={rise:F2} push={push:F2} handDelta={change:F2}");
            Application.Quit(0);
        }

        IEnumerator Start()
        {
            if(Array.IndexOf(Environment.GetCommandLineArgs(),"-titleAudit")>=0)
            {
                var game=FindFirstObjectByType<CombatJourney>();
                for(int frame=0;frame<32;frame++) yield return end;
                if(!game.AtTitle || game.Practice!=CombatJourney.Lesson.None || game.Patrol!=null)
                    throw new InvalidOperationException("Court started under title");
                ScreenFrame("Title"+Screen.width);
                game.StartFromTitle(false);
                yield return new WaitUntil(()=>game.Practice==CombatJourney.Lesson.Stroke);
                yield return end;
                if(game.Patrol.Age!=0 || game.Automatic || game.Paused || !game.FirstPerson)
                    throw new InvalidOperationException("Title did not open manual practice");
                Debug.Log("Audit title PASS");
                Application.Quit(0);
                yield break;
            }
            target=RenderTexture.GetTemporary(1440,900,24,RenderTextureFormat.ARGB32);
            yield return new WaitUntil(()=>Ready());
            var j=Ready();
            if(!j.FirstPerson) throw new InvalidOperationException("Expected first-person entry");
            if(Array.IndexOf(Environment.GetCommandLineArgs(),"-briefingAudit")>=0)
            {
                yield return Briefings(j);
                yield break;
            }
            if(Array.IndexOf(Environment.GetCommandLineArgs(),"-inkAudit")>=0)
            {
                yield return Audit(j);
                yield break;
            }
            var bolt=new[]{new Vector2(0,0),new Vector2(-96,120),new Vector2(-12,104),new Vector2(-124,262)};
            var spark=new[]{new Vector2(-12,104),new Vector2(63,121),new Vector2(43,147)};
            if(Array.IndexOf(Environment.GetCommandLineArgs(),"-stormFilm")>=0)
            {
                Time.captureFramerate=30;
                AudioRenderer.Start();
                yield return Record(j);
                yield break;
            }
            foreach(bool reflection in new[]{true,false})
            {
                j.Reflection=reflection;
                for(int k=0;k<30;k++) { yield return end; RenderView(); }
                var samples=new float[120];
                double start=Time.realtimeSinceStartupAsDouble;
                for(int k=0;k<samples.Length;k++)
                {
                    yield return end;
                    RenderView();
                    samples[k]=Time.unscaledDeltaTime*1000;
                }
                double elapsed=Time.realtimeSinceStartupAsDouble-start;
                Array.Sort(samples);
                Debug.Log($"Graphics reflection={reflection} samples={samples.Length} meanMs={1000*elapsed/samples.Length:F2} p95Ms={samples[113]:F2}");
                yield return Frame(reflection?"RainOn":"RainOff");
            }
            CampusViews();
            j.Reflection=true;
            Time.captureFramerate=30;
            AudioRenderer.Start();
            var orbit=FindFirstObjectByType<OrbitCamera>();
            float peak=0;
            IEnumerator Wait(int count,int impacts=99)
            {
                for(int k=0;k<count && j.Impacts<impacts;k++){ yield return end; peak=Mathf.Max(peak,MixFrame(null)); }
            }
            orbit.Turn(10.94f,7.88f);
            yield return end;
            var shortStroke=new[]{Vector2.left*36,Vector2.right*36};
            if(!j.DrawForCheck(shortStroke)) throw new InvalidOperationException("Small brush");
            yield return Wait(25,1);
            yield return Frame("WallAim");
            Debug.Log($"Graphics wall aim={orbit.transform.position} {orbit.transform.forward} dt={Time.deltaTime}");
            yield return Wait(62,1);
            if(j.LastTarget!=28 || !j.Intact) throw new InvalidOperationException($"Small wall target={j.LastTarget} intact={j.Intact}");
            float small=j.Diameter;

            yield return Wait(5);
            yield return Frame("LightBurst");
            yield return Wait(25);
            orbit.Turn(-28.94f,-2.68f);
            yield return end;
            var circle=new Vector2[57];
            for(int k=0;k<circle.Length;k++)
            {
                float u=k*Mathf.PI/28;
                circle[k]=new Vector2(Mathf.Cos(u),Mathf.Sin(u))*(144+6*Mathf.Sin(9*u));
            }
            // Closed strokes form shields. Use an open arc for the wall impact.
            Array.Resize(ref circle,44);
            if(!j.DrawForCheck(circle)) throw new InvalidOperationException("Large brush");
            yield return Wait(11);
            yield return Frame("InkRing");
            yield return Wait(85,2);
            if(j.LastTarget!=28 || j.Impacts!=2 || !j.Intact || j.Diameter<=2*small)
                throw new InvalidOperationException($"Large wall target={j.LastTarget} intact={j.Intact} small={small} large={j.Diameter}");
            Debug.Log($"Graphics wall small={small:F2} large={j.Diameter:F2} intact={j.Intact}");
            yield return Wait(9);
            yield return Frame("HeavyBurst");
            yield return Wait(45);
            yield return Frame("WallAfter");
            orbit.Turn(18f,-5.2f);
            yield return end;
            if(!j.DrawForCheck(bolt,spark)) throw new InvalidOperationException("Stroke was dropped");
            yield return Wait(8);
            if(j.InkTriangles<40 || !j.Intact || j.Impacts!=2) throw new InvalidOperationException("Premature impact or invalid mesh");
            yield return Frame("Freehand");
            int meshCount=j.InkTriangles;
            yield return Wait(27,3);
            if(j.LastTarget!=2 || j.Impacts!=3 || !j.Intact) throw new InvalidOperationException($"Expected Kapok, hit {j.LastTarget}");
            orbit.Turn(-10.7f,-5.78f);
            yield return end;
            if(!j.DrawForCheck(new[]{Vector2.left*100,Vector2.right*100})) throw new InvalidOperationException("Tower stroke dropped");
            yield return Wait(42,4);
            AudioRenderer.Stop();
            if(j.Impacts!=4 || j.LastTarget<12 || j.LastTarget>=28 || !j.Intact || j.InkTriangles<48) throw new InvalidOperationException($"Expected one floor, hit {j.LastTarget} intact={j.Intact}");
            Debug.Log($"Graphics sketch triangles={meshCount} intact={j.Intact} audioPeak={peak:F4}");
            for(int k=0;k<6;k++) yield return end;
            yield return Frame("Impact");
            Time.captureFramerate=0;
            LabNavigation.Open("SpaceLab");
            yield return new WaitUntil(()=>SceneManager.GetActiveScene().name=="SpaceLab");
            yield return null;
            yield return Frame("SpaceLab");
            var nav=FindFirstObjectByType<LabNavigation>();
            nav.Go("LightingShadowLab");
            yield return new WaitUntil(()=>SceneManager.GetActiveScene().name=="LightingShadowLab");
            yield return null;
            yield return Frame("LightingShadowLab");
            bool valid=false;
            foreach(var behaviour in FindObjectsByType<MonoBehaviour>(FindObjectsSortMode.None))
            {
                if(behaviour is IShadowProvider p && p.TryGetFrame(out var shadow) && shadow.DepthTexture)
                {
                    Debug.Log($"Graphics depth {shadow.DepthTexture.width}x{shadow.DepthTexture.height} bias={shadow.DepthBias}");
                    var previous=RenderTexture.active;
                    var depth=(RenderTexture)shadow.DepthTexture;
                    var readback=new Texture2D(depth.width,depth.height,TextureFormat.RFloat,false,true);
                    try
                    {
                        RenderTexture.active=depth;
                        readback.ReadPixels(new Rect(0,0,depth.width,depth.height),0,0,false);
                        var values=readback.GetRawTextureData<float>();
                        // The 30 m ground can fill the entire 16 m light frustum.
                        // Look for depth discontinuities at the sphere and cube silhouettes.
                        float near=1,far=0;
                        int edges=0;
                        for(int i=0;i<values.Length;i++)
                        {
                            float z=values[i];
                            if(!(z>=0 && z<=1)) throw new InvalidDataException("Invalid light depth");
                            near=Mathf.Min(near,z);
                            far=Mathf.Max(far,z);
                            if(i%depth.width!=0 && Mathf.Abs(z-values[i-1])>.01f) edges++;
                        }
                        Debug.Log($"Graphics depth range {near:F4} to {far:F4} edges={edges}");
                        valid=far-near>.01f && edges>0;
                    }
                    finally { RenderTexture.active=previous; Destroy(readback); }
                }
            }
            if(!valid) throw new InvalidOperationException("Missing shadow depth");
            var exhibit=FindFirstObjectByType<CampusExhibit>();
            exhibit.Compare(true);
            yield return Frame("HallPhong");
            var light=FindFirstObjectByType<RealmOfInk.Lighting.PhongLightController>();
            light.shadingMode=RealmOfInk.Lighting.PhongLightController.ShadingMode.Gouraud;
            yield return Frame("HallGouraud");
            FindFirstObjectByType<RealmOfInk.Shadow.CustomShadowMap>().BypassSampling=true;
            yield return Frame("HallNoShadow");
            foreach(var lab in new[]{"GeometryLab","InkLab","CombatLab","LightingLab","MainGame"})
            {
                nav.Go(lab);
                yield return new WaitUntil(()=>SceneManager.GetActiveScene().name==lab);
                yield return null;
                yield return null;
                if(Camera.allCamerasCount==0) throw new InvalidOperationException("Missing camera in "+lab);
                yield return Frame(lab);
                if(lab=="GeometryLab")
                {
                    FindFirstObjectByType<RealmOfInk.Geometry.GeometryLabSwitcher>().ShowView(6);
                    yield return Frame("HallMesh");
                }
            }
            nav.Go("CombatJourney");
            yield return new WaitUntil(()=>Ready());
            yield return null;
            if(!Ready().FirstPerson || Camera.allCamerasCount!=1) throw new InvalidOperationException("Invalid return");
            RenderTexture.ReleaseTemporary(target);
            Debug.Log("Graphics smoke PASS");
            Application.Quit(0);
        }
    }
}
