using System;
using System.Collections;
using RealmOfInk.Geometry;
using RealmOfInk.Shared;
using RealmOfInk.Space;
using RealmOfInk.Spatial;
using UnityEngine;
using UnityEngine.SceneManagement;
using V2 = System.Numerics.Vector2;

namespace RealmOfInk.Combat.Integration
{
    // The player build enters here. Opening MainGame directly keeps the standalone lab.
    [DefaultExecutionOrder(100)]
    public sealed partial class CombatJourney : MonoBehaviour
    {
        public CombatLab battle;
        public GameObject campusPrefab;
        public DrawFactory drawings;
        public SpacePickerComponent picker;
        public Shader effectShader; // Keep DrawnEffect's runtime Shader.Find in the player build.
        public enum Phase { Loading, Courtyard, Battle, Defeat, Cleared }
        public Phase State { get; private set; }
        public int Victories { get; private set; }
        public int Attempts { get; private set; }
        public float Peak { get; private set; }
        public bool Automatic { get; private set; }
        public event Action<string> Cleared;

        CourtyardTrialDriver trial;
        Scene courtyard;
        CombatRig walker;
        Studio art;
        EyeView eyes;
        Echoes sound;
        StormPack pack;
        float transit;
        int strikes,wounds;
        Transform shadow;
        float lastFov;
        Vector3 lastEye;
        Quaternion lastLook;
        public bool Intact=>sky.Storm.Intact;
        public int InkTriangles=>sky.Storm.Triangles;
        bool engaged,inspect;
        bool washed;
        float wash;
        IWorldVisual visual;
        internal void SetWash(bool active)=>washed=active;
        void UpdateWash()
        {
            wash=Mathf.MoveTowards(wash,washed?1:0,Time.deltaTime*1.28f);
            ApplyWash(wash);
        }
        void ApplyWash(float value)
        {
            Shader.SetGlobalFloat("_CampusWash",value);
            visual?.SetTransition(new WorldTransition{From=WorldKind.Reality,Target=WorldKind.Ink,Progress=value,Origin=battle.transform.position+Vector3.forward*18});
        }
        float nextInk;
        int finalInk;
        internal StormPack Patrol=>pack;
        internal void RestartJourney()
        {
            if(State==Phase.Loading) return;
            Automatic=smoke;
            StartCoroutine(EnterCourt());
        }
        internal void StrokeSample(Vector2 point)=>reader.Sample(point);
        internal void EndSample()=>reader.Reset();
        public float DemoCharge=>reader.Charge;
        int demoIndex, strokeIndex;
        float penTime, bridgeTime, admireBridge;

        // The locked mouse starts at screen centre. A small wrist drift separates
        // successive passes, with slower motion around the end of each stroke.
        public static Vector2 DemoPoint(int index,float progress,int width,int height)
        {
            float t=Mathf.SmoothStep(0,1,progress);
            float seed=index*2.43f;
            float size=Mathf.Min(height,width*.68f);
            Vector2 start=new Vector2(width,height)*.5f;
            float drift=.012f*Mathf.Sin(t*24+seed)+.007f*Mathf.Sin(t*41-seed);
            Vector2 p;
            if(index%2==0)
            {
                float sign=index%4==0?1:-1;
                p=new Vector2(sign*(.64f*t+.012f*Mathf.Sin(9*t)),
                    .21f*t*Mathf.Cos(seed)+.068f*Mathf.Sin(4.4f*t)+drift);
            }
            else
            {
                float a=t*(Mathf.PI*2-.21f)+.10f*Mathf.Sin(8*t);
                float radius=.162f+.026f*Mathf.Sin(3*a+seed)+drift;
                p=new Vector2(Mathf.Sin(a)*radius+.029f*t,
                    .15f-radius*.94f*Mathf.Cos(a)+.022f*Mathf.Sin(2*a));
            }
            return start+size*p;
        }

        bool Demonstrate(Camera view)
        {
            if(nextInk>0 && !reader.Drawing)
            {
                nextInk-=Time.deltaTime;
                return false;
            }
            bool down=!reader.Drawing;
            bool duel=recording && State==Phase.Battle;
            if(recording && down && aimError>(duel?6:10) && !(duel && dragonPens>=2 && battle.Fight.GuardRecovery<.45f))
                return false;
            if(down)
            {
                penTime=0;
                // Commit to straight strokes, then draw circles as guard recovers.
                bool gate=State==Phase.Courtyard && pack.North;
                bool dragon=State==Phase.Battle;
                bool press=gate && pack.Life>(recording?74:50) || dragon && battle.Fight.HP>battle.Fight.CampusDamage;
                bool guard=dragon ? battle.Fight.GuardRecovery<.45f : pack.Parry<.36f;
                if(duel) press=dragonPens<2;
                strokeIndex=demoIndex*2+(!press && guard && demoIndex>0?1:0);
                sound.Play("Brush",.38f);
            }
            else penTime+=Time.deltaTime;
            float duration=(strokeIndex%2==0?.34f:.46f)+.025f*(demoIndex%3);
            if(duel) duration=strokeIndex%2==0?.29f:.42f;
            else if(recording && pack.North && strokeIndex%2==0) duration=.28f;
            bool up=penTime>=duration && reader.Readiness>=1;
            var point=DemoPoint(strokeIndex,penTime/duration,Screen.width,Screen.height);
            if(duel && strokeIndex%2==0)
            {
                var center=new Vector2(Screen.width,Screen.height)*.5f;
                point=Vector2.Lerp(center,point,.61f+.085f*(dragonPens%4));
            }
            reader.ReadPointer(1,point,down,!up,up);
            if(!up) return false;
            demoIndex++;
            nextInk=demoIndex%2==0?.19f:.08f;
            if(duel)
            {
                dragonPens++;
                nextInk=.28f+.07f*(dragonPens%4);
            }
            if(!reader.Cast) return false;
            if(reader.Lines!=1) throw new InvalidOperationException("Expected a single stroke");
            return ReleaseInk(view);
        }
        bool ReleaseInk(Camera view)
        {
            if(reader.Closed)
            {
                bool guarded=State==Phase.Battle?battle.Fight.RaiseGuard():pack.RaiseGuard();
                if(guarded) sound.Play("Veil",.19f);
                return false;
            }
            sky.Storm.Draw(reader,view);
            return true;
        }
        float ghostHP=1,ghostBoss=1;
        SkyRiftView sky;
        SigilReader reader;
        SketchLandscape landscape;
        bool showGraph, pencil, captureDemo;
        readonly System.Collections.Generic.HashSet<string> captured=new();
        float savedUntil;
        CourtyardBridge crossing;
        Vector3 previous;
        bool opened, smoke, lostOnce, recording;
        float elapsed, stateTime;
        int completions;
        Font font;
        GUIStyle style;

        TrialStats stats;
        IEnumerator Start()
        {
            string[] args=Environment.GetCommandLineArgs();
            inspect=Array.IndexOf(args,"-graphicsSmoke")>=0;
            recording=Array.IndexOf(args,"-stormFilm")>=0;
            briefingAudit=Array.IndexOf(args,"-briefingAudit")>=0;
            captureDemo=Array.IndexOf(args,"-journeyFrames")>=0;
            smoke=Array.IndexOf(args,"-journeySmoke")>=0;
            Automatic=smoke || Array.IndexOf(args,"-journeyDemo")>=0;
            if(!Automatic && !inspect && !briefingAudit && !recording && Array.IndexOf(args,"-inkAudit")<0)
            {
                cover=Resources.Load<Texture2D>("RealmTitle");
                if(!cover) throw new InvalidOperationException("Missing title artwork");
                AtTitle=true;
                Cursor.lockState=CursorLockMode.None;
                Cursor.visible=true;
                Debug.Log("Journey title ready");
                while(AtTitle) yield return null;
                Resources.UnloadAsset(cover);
                cover=null;
            }
            if(Automatic)
            {
                practiceSeen=true;
                Application.runInBackground=true;
            }
            stats=new TrialStats();
            if(Automatic || inspect || briefingAudit || recording || Array.IndexOf(args,"-inkAudit")>=0) stats.Stop();
            art=new Studio(battle.pigment);
            eyes=new EyeView(art);
            sound=new Echoes(gameObject);
            battle.view.gameObject.SetActive(false);
            battle.ExternalSettlement=true;
            ((ICombatEvents)battle).BossDefeated+=OnDefeated;
            battle.DrawingAccepted+=OnDrawing;
            yield return EnterCourt();
        }

        IEnumerator EnterCourt()
        {
            SetPaused(false);
            lastBriefing=0;
            Practice=Lesson.None;
            inFlight=false;
            correction=null;
            Change(Phase.Loading);
            eyes.Hide();
            ghostHP=ghostBoss=1;
            nextInk=0;demoIndex=0;admireBridge=0;
            washed=false;wash=0;Shader.SetGlobalFloat("_CampusWash",0);
            battle.gameObject.SetActive(false);
            if(courtyard.isLoaded)
            {
                trial.GateOpened-=OnGate;
                crossing.StrokeAccepted-=landscape.Rebuild;
                landscape.Dispose();
                sky.Dispose();
                yield return SceneManager.UnloadSceneAsync(courtyard);
            }
            opened=false;
            Attempts=Victories=0;
            Peak=0;
            yield return SceneManager.LoadSceneAsync("MainGame",LoadSceneMode.Additive);
            courtyard=SceneManager.GetSceneByName("MainGame");
            var roots=courtyard.GetRootGameObjects();
            foreach(var root in roots)
                if(root.TryGetComponent(out CourtyardTrialDriver driver)) trial=driver;
            if(!trial) throw new InvalidOperationException("MainGame needs CourtyardTrialDriver.");
            trial.ShowHud=false;
            visual=trial.GetComponent<IWorldVisual>();
            trial.GateOpened+=OnGate;
            trial.PlayerAnchor.GetComponent<Renderer>().enabled=false;
            previous=trial.PlayerAnchor.position;
            crossing=trial.GetComponent<CourtyardBridge>();
            if(!crossing) throw new InvalidOperationException("MainGame needs CourtyardBridge.");
            // The battle actor gains runtime children in Awake. A new walker avoids
            // cloning its entire animated rig on each replay.
            walker=new GameObject("Courtyard guardian").AddComponent<CombatRig>();
            SceneManager.MoveGameObjectToScene(walker.gameObject,courtyard);
            walker.Build(art);
            walker.transform.rotation=Quaternion.Euler(0,90,0);
            shadow=walker.transform.Find("Pigment");
            engaged=false;
            reader=new SigilReader();
            pack=new StormPack(CampusSite.School);
            Debug.Log("Journey patrol School");
            transit=0;gateTime=0;
            sky=new SkyRiftView(art,walker.transform,sound,visual as RealmOfInk.NPR.InkWorldVisual);
            landscape=new SketchLandscape(art,courtyard);
            crossing.StrokeAccepted+=landscape.Rebuild;
            trial.AwaitingAwakening=true;
            trial.SetFirstPerson(FirstPerson);
            walker.SetFirstPerson(FirstPerson);
            // MainGame resolves the camera in CourtyardTrialDriver.Start.
            if(!trial.View) yield return null;
            if(!trial.View) throw new InvalidOperationException("Missing courtyard camera");
            // Keep the shared teaching scene and its interactive components intact.
            foreach(var item in roots)
                if(item.name=="Courtyard" || item.name.EndsWith("Stub") || item.name=="Ground")
                    foreach(var render in item.GetComponentsInChildren<MeshRenderer>(true)) render.forceRenderingOff=true;
            foreach(var item in roots)
                if(item.TryGetComponent(out Light sun) && sun.type==LightType.Directional)
                {
                    sun.shadows=LightShadows.Soft;
                    sun.transform.rotation=Quaternion.LookRotation(new Vector3(.57f,-.87f,.39f));
                }
            var river=trial.transform.Find("River");
            if(river) river.GetComponent<MeshRenderer>().forceRenderingOff=true;
            trial.View.farClipPlane=180;
            if(!trial.View.GetComponent<AudioListener>()) trial.View.gameObject.AddComponent<AudioListener>();
            battle.ConfigureDrawing(trial.View.GetComponent<SpacePickerComponent>(),drawings);
            NightLens.Install(trial.View,walker.transform.Find("Falling stars"));
            if(smoke && lostOnce && (pack.Site!=CampusSite.School || pack.Life!=100 || pack.Cleared || crossing.Built || opened || trial.AvenueOpen))
            {
                Fail("school restart");
                yield break;
            }
            Change(Phase.Courtyard);
            if(NeedBriefing(1) && !practiceSeen) BeginPractice();
        }

        public bool FirstPerson=>true;

        internal bool Reflection
        {
            get=>sky.Mirror.Enabled;
            set=>sky.Mirror.Enabled=value;
        }

        public void StartDemo()
        {
            if(State!=Phase.Courtyard || crossing.Drawing) return;
            if(Practicing) SkipPractice();
            ContinueBriefing();
            reader.Reset();
            stats.Stop();
            Automatic=true;
        }

        void OnGate(string id)
        {
            if(id!="courtyard-gate") return;
            sound.Play("Gate");
            opened=true;
            Debug.Log("Journey gate "+id);
        }

        void Change(Phase next)
        {
            State=next;
            stateTime=0;
            Debug.Log("Journey "+next);
        }

        void OnStarted(Encounter fight)
        {
            washed=true;lastSalvo=0;
            strikes=wounds=finalInk=0;nextInk=.34f;
            reader.Reset();
            battle.MultiSketch=false;
            battle.guardian.gameObject.SetActive(false);
            sky.Storm.JoinHall(battle.transform,fight.DragonHead,Attempts>0);
            sky.Storm.Models.Titan(battle.transform,fight);
            battle.SetFirstPerson(FirstPerson);
            stats.Enter(2);
            Attempts++;
            if(recording)
            {
                dragonPens=0;
                gazeSpeed=Vector2.zero;
                nextInk=.84f;
            }
            Change(Phase.Battle);
        }

        void OnDrawing(DrawKind kind)
        {
            sound.Play("Ink");
            Debug.Log("Journey bound "+kind+" step="+battle.Steps);
        }

        void OnDefeated(string id)
        {
            if(State!=Phase.Battle || id!="kapok-court" || battle.Fight.State!=Beast.Dead) return;
            sound.Play("Gate");
            stats.End(2,false);
            Victories++;
            completions++;
            washed=true;
            overlook=battle.Fight.Player+Vector3.up*1.72f;
            var pose=(Quaternion.Inverse(battle.transform.rotation)*trial.View.transform.rotation).eulerAngles;
            angles=new Vector2(pose.y,Mathf.DeltaAngle(0,pose.x));
            lastFov=trial.View.fieldOfView;
            lastEye=trial.View.transform.position;
            lastLook=trial.View.transform.rotation;
            if(recording) { gaze=angles; gazeSpeed=Vector2.zero; }
            Change(Phase.Cleared);
            Debug.Log($"Journey settlement id={id} wins={Victories} attempts={Attempts} steps={battle.Steps+1} "+
                      $"strokes={finalInk} impacts={battle.Strikes} hurts={battle.Wounds} life={battle.Fight.HP:0}");
            Cleared?.Invoke(id);
        }

        void Capture(string label)
        {
            if(string.IsNullOrEmpty(label)) return;
            string folder=System.IO.Path.Combine(Application.persistentDataPath,"Kangleyuan");
            System.IO.Directory.CreateDirectory(folder);
            string file=System.IO.Path.Combine(folder,label+".png");
            if(captureDemo)
            {
                var camera=Camera.allCameras[0];
                var previousTarget=camera.targetTexture;
                var old=RenderTexture.active;
                var texture=RenderTexture.GetTemporary(1280,800,24,RenderTextureFormat.ARGB32);
                var pixels=new Texture2D(texture.width,texture.height,TextureFormat.RGB24,false);
                try
                {
                    camera.targetTexture=texture;
                    camera.Render();
                    RenderTexture.active=texture;
                    pixels.ReadPixels(new Rect(0,0,texture.width,texture.height),0,0,false);
                    pixels.Apply(false);
                    System.IO.File.WriteAllBytes(file,pixels.EncodeToPNG());
                }
                finally
                {
                    camera.targetTexture=previousTarget;
                    RenderTexture.active=old;
                    RenderTexture.ReleaseTemporary(texture);
                    Destroy(pixels);
                }
            }
            else ScreenCapture.CaptureScreenshot(file);
            Debug.Log("Journey frame requested "+file);
        }

        void RecordDemo()
        {
            string frame=null;
            var shot=State==Phase.Battle?battle.Fight.Attack:pack?.Attack;
            if(shot!=null && shot.Serial>0 && !shot.Broken)
            {
                string label=(shot.Close?"Rush":"Volley")+shot.Shape;
                if(shot.Progress>(shot.Close?.47f:.045f) && shot.Progress<.88f && captured.Add(label)) Capture(label);
            }
            if(State==Phase.Courtyard)
            {
                if(pack!=null && pack.Age>.94f && pack.Age<1.38f) frame=pack.North?"10-Peng":"08-Flight";
                else if(pack!=null && transit>.58f && transit<.98f && trial.AwaitingAwakening) frame="09-Fracture";
                else if(!pack.North && pack.Age<.36f) frame="01-Kapok";
                else if(!pack.North && pack.Age>1.5f && pack.Age<2.2f) frame="02-Impact";
                else if(crossing.Built && Peak>.45f && trial.CurrentTrial.Position.Y<0) frame="03-Bridge";
                else if(opened && trial.CurrentTrial.Position.Y>2.3f) frame="04-Hall";
            }
            else if(State==Phase.Battle && battle.Playback && battle.Steps>12 && battle.Fight.State!=Beast.Transform)
                frame=battle.Fight.Second ? "06-PhaseTwo" : "05-Dragon";
            else if(State==Phase.Cleared && stateTime>2.64f) frame="07-Cleared";
            if(frame!=null) frame+=completions>=(State==Phase.Cleared?2:1)?"-Replay":"-First";
            if(frame!=null && captured.Add(frame)) Capture(frame);
        }

        void Update()
        {
            if(AtTitle) { TitleInput(); return; }
            // CombatLab ticks before this component. Defeat takes priority over pause and hotkeys.
            if(State==Phase.Battle && battle.Fight.Action==Move.Dead)
            {
                stats.End(2,true);
                if(smoke && (battle.Wounds<1 || Victories!=0)) Fail("invalid defeat");
                EndRun();
                return;
            }
            if(State==Phase.Defeat)
            {
                if(smoke)
                {
                    stateTime+=Time.unscaledDeltaTime;
                    if(!Paused || battle.Steps!=lastStep || Time.timeScale!=0) Fail("defeat advanced");
                    if(stateTime>.8f) { lostOnce=true; RestartJourney(); }
                }
                else if(Input.GetKeyDown(KeyCode.Return) || Input.GetKeyDown(KeyCode.KeypadEnter)) RestartJourney();
                return;
            }
            if(MenuInput()) return;
            if(Practicing) { PracticeInput(); return; }
            stateTime+=Time.deltaTime;
            sound?.Tick(State==Phase.Courtyard && transit<1);
            if(State==Phase.Battle && (battle.Strikes>strikes || battle.Wounds>wounds))
            {
                sound.Boom(0,battle.Wounds>wounds || battle.Strikes-strikes>1);
                strikes=battle.Strikes;wounds=battle.Wounds;
            }
            elapsed+=Time.unscaledDeltaTime;
            if(smoke && elapsed>250) { Fail("timeout"); return; }
            if(State==Phase.Loading) return;
            if(!smoke && LabNavigation.Requested() is string scene)
            {
                eyes.Hide();
                LabNavigation.Open(scene);
                enabled=false;
                return;
            }
            if((State==Phase.Battle || State==Phase.Cleared) && Input.GetKeyDown(KeyCode.R)) washed=!washed;
            if(captureDemo && State==Phase.Courtyard) RecordDemo();
            if(Input.GetKeyDown(KeyCode.F6))
            {
                Capture(DateTime.Now.ToString("yyyyMMdd-HHmmss-fff"));
                savedUntil=Time.unscaledTime+2;
            }
            if(State==Phase.Courtyard && trial.AwaitingAwakening && Input.GetKeyDown(KeyCode.F2))
            {
                Reflection=!Reflection;
                showGraph=true;
            }
            if(Input.GetKeyDown(KeyCode.G)) showGraph=!showGraph;
            if(Input.GetKeyDown(KeyCode.H))
            {
                pencil=!pencil;
                Shader.SetGlobalFloat("_KangyuanPencil",pencil?1:0);
            }
            if(State==Phase.Courtyard)
            {
                if(recording) CampusLook();
                if(NeedBriefing(1) || !trial.AwaitingAwakening && NeedBriefing(2)) return;
                if(crossing.Drawing)
                {
                    if(Automatic)
                    {
                        bridgeTime+=Mathf.Min(Time.deltaTime,.06f);
                        if(bridgeTime>=.32f) crossing.SampleDemoBridge((bridgeTime-.32f)/1.58f);
                        if(bridgeTime>=2.22f)
                        {
                            if(!crossing.Finish()) { Fail("bridge creation"); return; }
                            admireBridge=1.05f;
                            sound.Play("Gate",.42f);
                            Debug.Log($"Journey hand-drawn bridge samples={crossing.Samples}");
                        }
                    }
                    return;
                }
                if(admireBridge>0)
                {
                    admireBridge=Mathf.Max(0,admireBridge-Time.deltaTime);
                    return;
                }
                if(Input.GetKeyDown(KeyCode.F8)) StartDemo();
                var run=trial.CurrentTrial;
                bool autoCast=Automatic && stateTime>.65f;
                if(run!=null && !trial.AwaitingAwakening && crossing.Built && !pack.North)
                {
                    BeginPatrol(CampusSite.Gate);
                    if(NeedBriefing(3)) return;
                }
                StormUpdate(autoCast);
                if(pack.Failed)
                {
                    if(smoke) Fail("unexpected courtyard defeat");
                    EndRun();
                    return;
                }
                if(trial.AwaitingAwakening || run==null) return;
                trial.PatrolClear=pack.Cleared;
                if(pack.North && pack.Cleared && crossing.Built && !run.GateOpen) run.ClearPassage();
                if(!Automatic) return;
                if(!trial.PatrolClear)
                {
                    // Both the wing and feather volleys lock the position at launch.
                    if(pack.North && pack.Life<=50 && pack.Warning[pack.Focus]>0)
                    {
                        float along=pack.Target[pack.Focus].x>-27.8f?1:-1;
                        float stride=3.4f*Mathf.Min(.06f,Time.deltaTime);
                        if(Mathf.Abs(run.Position.X)>.01f)
                            run.Move(new V2(Mathf.Clamp(-run.Position.X,-stride,stride),0));
                        else run.Move(new V2(0,along*stride));
                    }
                    return;
                }
                if(recording && pack.North && gateTime<GateHold)
                {
                    gateTime+=Time.deltaTime;
                    return;
                }
                if(trial.Altitude>0) return;
                if(!crossing.Built)
                {
                    bridgeTime=0;
                    crossing.Begin(true);
                    sound.Play("Brush",.38f);
                    return;
                }
                float step=3.4f*Mathf.Min(.06f,Time.deltaTime);
                if(Mathf.Abs(run.Position.X)>.01f)
                    run.Move(new V2(Mathf.Clamp(-run.Position.X,-step,step),0));
                else run.Move(new V2(0,step));
                return;
            }
            if(State==Phase.Battle) sky.Storm.DragonLanding(battle.Fight);
            if(State==Phase.Battle && !battle.Comparing && !battle.Fight.Finished)
            {
                var attack=battle.Fight.Attack;
                if(attack.Serial!=lastSalvo)
                {
                    lastSalvo=attack.Serial;
                    ReportShot(attack,battle.Steps/60f,battle.Fight.Body);
                    sound.Play("Call",.32f);
                }
                if(battle.Playback)
                {
                    if(battle.Fight.State!=Beast.Transform && Demonstrate(battle.view)) finalInk++;
                }
                else
                {
                    reader.ReadInput(0);
                    battle.MultiSketch=reader.Multi;
                    if(reader.Cast) ReleaseInk(battle.view);
                }
                sky.Storm.HallStep(battle.Fight,Time.deltaTime);
            }
            else if(State==Phase.Cleared && !battle.Playback) sky.Storm.HallStep(battle.Fight,Time.deltaTime);
            if(State==Phase.Cleared && stateTime>3.2f && smoke)
            {
                if(!lostOnce || Attempts!=1 || Victories!=1 ||
                   finalInk<5 || battle.Strikes<5 || !battle.Fight.Second || battle.ProjectedStrokes!=0 || battle.BoundEntities!=0 || battle.HasDrawings ||
                   Peak<.55f || Camera.allCamerasCount!=1) { Fail("journey invariant"); return; }
                if(completions==1) { StartCoroutine(EnterCourt()); return; }
                Debug.Log("Journey smoke PASS: defeat, school restart, victory, restart, victory");
                enabled=false;
                Application.Quit(0);
            }
            if(!smoke && !battle.Comparing && stateTime>2.6f && Input.GetMouseButtonDown(1) && State==Phase.Cleared)
            {
                RestartJourney();
            }
        }

        public float Diameter=>sky.Storm.LastDiameter;

        public int Impacts=>sky.Storm.Impacts;
        public int LastTarget=>sky.Storm.LastTarget;
        public bool DrawForCheck(params Vector2[][] paths)
        {
            if(Paused || State!=Phase.Battle && (State!=Phase.Courtyard || crossing.Drawing)) return false;
            if(Practicing && !CanPractice) return false;
            if(!reader.Submit(1,paths)) return false;
            if(Practicing) LaunchPractice();
            else ReleaseInk(State==Phase.Battle?battle.view:trial.View);
            return true;
        }

        void BeginPatrol(CampusSite site)
        {
            engaged=true;ghostHP=ghostBoss=1;
            sky.Storm.ResetWaves();
            pack=new StormPack(site);
            stats.Enter(1);
            nextInk=0;
            trial.PatrolClear=false;
            reader.Reset();
            sound.Play("Call");
            Debug.Log("Journey patrol "+site);
        }

        int lastSalvo;
        static void ReportShot(Volley v,float time,Vector3 feet)
        {
            Debug.Log($"{(v.Close?"Rush":"Volley")} {v.Shape} #{v.Serial} at {time:F2}s range={Vector3.Distance(v.At(0,0),feet):F1}m");
        }

        void StormUpdate(bool autoCast)
        {
            float dt=Mathf.Min(.1f,Time.deltaTime);
            trial.DemoWalk=Automatic;
            trial.FreeSketch=reader.Multi;
            if(pack!=null && (pack.Cleared || pack.North)) transit+=dt;
            if(pack!=null && pack.Cleared && !pack.North && !trial.AvenueOpen && transit>(recording?SchoolHold:1.35f))
            {
                sound.Play("Gate",.55f);
                trial.OpenAvenue();
                Debug.Log($"Journey uplink towers={Intact} life={pack.Life}");
            }
            if(!Automatic)
            {
                if(Input.GetMouseButtonDown(0)) sound.Play("Brush",.38f);
                reader.ReadInput(1);
                if(reader.Cast && !pack.Failed) ReleaseInk(trial.View);
            }
            if(!engaged)
            {
                sky.Travel(dt,pack);
                if(!autoCast && pack.Health[2]==pack.MaxHealth && (stateTime<1.05f || inspect)) return;
                engaged=true;
                stats.Enter(0);
                Debug.Log("Journey awakening complete");
                return;
            }
            if(pack.Cleared)
            {
                sky.Travel(dt,pack);
                return;
            }

            float tempo=reader.Drawing || reader.Multi?.84f:1;
            int impacts=pack.Lost;
            int before=pack.Life;
            pack.Step(dt*tempo,trial.SchoolTravel);
            if(pack.Life<before) Debug.Log($"Impact {pack.Attack.Shape} at {pack.Age:F2}s hp={pack.Life}");
            if(pack.Life<before)
            {
                var away=pack.Attack.Close?pack.Charge.Heading:trial.SchoolTravel-pack.Position[pack.Focus];
                trial.Repel(Quaternion.Euler(0,90,0)*away,pack.Knockback,pack.Height);
            }
            if(pack.Lost>impacts) sky.Storm.Land(pack.Attack,false,pack.Life<before);
            if(pack.Warning[pack.Focus]==1)
            {
                sound.Play("Call",.26f);
                ReportShot(pack.Attack,pack.Age,trial.SchoolTravel);
            }
            sky.Travel(dt,pack);
            if(pack.Failed || pack.Cleared) stats.End(pack.North?1:0,pack.Failed);
            if(pack.Failed || pack.Cleared || pack.Age<.5f) return;
            if(autoCast) Demonstrate(trial.View);
        }

        void OnDisable() { SetPaused(false); eyes?.Hide(); }
        void OnApplicationFocus(bool focused) { if(!focused) eyes?.Release(); }

        Vector3 overlook;
        Vector2 angles;
        void AfterFlight()
        {
            if(recording) HallPanorama();
            if(stateTime>=1.6f && !smoke)
            {
                if(!recording && Cursor.lockState==CursorLockMode.Locked)
                {
                    angles.x+=Input.GetAxisRaw("Mouse X")*2;
                    angles.y=Mathf.Clamp(angles.y-Input.GetAxisRaw("Mouse Y")*2,-78,78);
                }
                const float up=0;
                var dir=recording?Vector3.zero:new Vector3(Input.GetAxisRaw("Horizontal"),up,Input.GetAxisRaw("Vertical"));
                overlook+=Quaternion.Euler(0,angles.x,0)*Vector3.ClampMagnitude(dir,1)*Time.deltaTime*11;
                overlook.x=Mathf.Clamp(overlook.x,-30,30);
                overlook.y=Mathf.Clamp(overlook.y,1.65f,34);
                overlook.z=Mathf.Clamp(overlook.z,-3,32);
            }
            float pull=Mathf.SmoothStep(0,1,stateTime/1.6f);
            var goal=battle.transform.TransformPoint(overlook);
            trial.View.fieldOfView=Mathf.Lerp(lastFov,67,pull);
            var look=battle.transform.rotation*Quaternion.Euler(angles.y,angles.x,0);
            trial.View.transform.SetPositionAndRotation(Vector3.Lerp(lastEye,goal,pull),Quaternion.Slerp(lastLook,look,pull));
        }

        void LateUpdate()
        {
            if(eyes==null || Paused || resumeFrame==Time.frameCount) return;
            eyes.MouseMotion=recording?filmMouse:Vector2.zero;
            eyes.Pen(reader,State==Phase.Courtyard && pack!=null ? pack.Guard : 0);
            if(State==Phase.Cleared)
                eyes.Draw(trial.View,trial.View.transform.position,0,null,!Automatic);
            else if(State==Phase.Battle && !battle.Comparing && battle.Mode==InputMode.Gameplay)
                eyes.Draw(battle.view,battle.transform.TransformPoint(battle.Fight.Body),sky.Storm.Recoil,battle.Fight,!battle.Playback && !reader.Multi);
            else if(State==Phase.Courtyard && trial.View)
                eyes.Draw(trial.View,trial.PlayerAnchor.position,sky.Storm.Recoil,null,
                    !crossing.Drawing && !Practicing && !Automatic && !reader.Multi,crossing.Nib);
            else eyes.Hide();
            if(State!=Phase.Loading && State!=Phase.Courtyard)
            {
                if(recording && State==Phase.Cleared)
                    washed=stateTime<10.4f || stateTime>=13.2f;
                UpdateWash();
                battle.student.Paint(reader.Drawing,reader.Nib,reader.Throw);
                sky.Storm.Models.Titan(battle.transform,battle.Fight);
                sky.Render(trial.SchoolTravel,trial.View,pack,transit,trial.Plaza);
                if(State==Phase.Cleared) AfterFlight();
                if(captureDemo) RecordDemo();
                if(captureDemo && State==Phase.Battle && battle.Playback && battle.Steps>=16 && captured.Add("comparison"))
                {
                    try
                    {
                        ApplyWash(0);
                        Capture("HallReality");
                        ApplyWash(1);
                        Capture("HallInk");
                    }
                    finally { ApplyWash(wash); }
                }
            }
            if(State!=Phase.Courtyard || trial.CurrentTrial==null) return;
            Vector3 anchor=trial.PlayerAnchor.position;
            Vector3 feet=anchor-Vector3.up*.9f;
            if(!trial.AwaitingAwakening && trial.Altitude<.1f) Peak=Mathf.Max(Peak,feet.y);
            var delta=anchor-previous;
            delta.y=0;
            bool flying=trial.Altitude>.1f;
            float lift=flying?.81f+.19f*Mathf.Sin(stateTime*6):pack.Strike*2;
            walker.Travel(feet,delta,stateTime,Time.deltaTime,lift);
            walker.Paint(reader.Drawing,reader.Nib,reader.Throw);
            if(shadow) shadow.gameObject.SetActive(!flying);
            if(!flying) sound.Walk(delta.magnitude,trial.AwaitingAwakening || feet.y<.18f);
            sky.Render(trial.SchoolTravel,trial.View,pack,transit,trial.Plaza);
            if(Automatic && !recording && !pack.Cleared && !pack.Failed && (trial.AwaitingAwakening || pack.North))
            {
                var eye=trial.View.transform;
                var direction=sky.World(pack.Position[pack.Focus])-eye.position;
                if(direction.sqrMagnitude>.01f) eye.rotation=Quaternion.LookRotation(direction);
            }
            if(!recording && admireBridge>0)
                trial.View.transform.rotation=Quaternion.Euler(Mathf.SmoothStep(0,24,admireBridge*2),0,0);
            previous=anchor;
            // Place the rigs once before freezing the view. The encounter clock is still at zero.
            if(Practicing)
            {
                trial.View.transform.rotation*=Quaternion.Euler(8,0,0);
                return;
            }
            if(NeedBriefing(1)) Introduce(1);
            else if(!trial.AwaitingAwakening && NeedBriefing(2)) Introduce(2);
            else if(pack.North && NeedBriefing(3)) Introduce(3);
            if(!opened || trial.CurrentTrial.Position.Y<3.68f) return;
            Debug.Log($"Journey exit bridgePeak={Peak:F3} playerY={feet.y:F3} life={pack.Life}");
            trial.BeginBattle();
            foreach(Transform child in walker.transform)
                if(child.name!="Falling stars") child.gameObject.SetActive(false);
            battle.JoinCampus(trial.View,feet,true);
            // Awake initializes the lab. Count only the requested fight and subsequent retries.
            battle.Started-=OnStarted;
            battle.gameObject.SetActive(true);
            battle.Started+=OnStarted;
            if(recording) battle.PlaybackMouse=DragonLook;
            battle.ResetTrial(Automatic && (!smoke || lostOnce));
            if(NeedBriefing(4))
            {
                battle.FrameEntrance();
                wash=1;
                ApplyWash(wash);
                Introduce(4);
            }
        }

        void Fail(string reason)
        {
            Debug.LogError("Journey failure: "+reason);
            enabled=false;
            Application.Quit(1);
        }

        void OnDestroy()
        {
            Shader.SetGlobalFloat("_CampusWash",0);
            Shader.SetGlobalFloat("_KangyuanPencil",0);
            if(crossing && landscape!=null) crossing.StrokeAccepted-=landscape.Rebuild;
            landscape?.Dispose();
            sky?.Dispose();
            if(trial) trial.GateOpened-=OnGate;
            if(battle)
            {
                battle.Started-=OnStarted;
                battle.BossDefeated-=OnDefeated;
                battle.DrawingAccepted-=OnDrawing;
                if(recording) battle.PlaybackMouse=null;
            }
            art?.Dispose();
            if(font) Destroy(font);
        }

        void Text(float y,string text,int size,Color color)
        {
            style.fontSize=size;
            style.normal.textColor=color;
            GUI.Label(new Rect(0,y,1280,size+14),text,style);
        }

        void Band(float x,float y,float w,float h)
        {
            GUI.color=new Color(.035f,.077f,.125f,.94f);
            GUI.DrawTexture(new Rect(x,y,w,h),Texture2D.whiteTexture);
            GUI.color=Color.white;
        }

        static void Gauge(float x,float y,float width,float value,ref float ghost,Color color)
        {
            ghost=Mathf.MoveTowards(Mathf.Max(ghost,value),value,Time.unscaledDeltaTime*.36f);
            void Fill(float ratio,Color c)
            {
                GUI.color=c;
                GUI.DrawTexture(new Rect(x,y,width*ratio,12),Texture2D.whiteTexture);
            }
            Fill(1,new Color(.15f,.12f,.12f));Fill(ghost,Color.white);Fill(value,color);GUI.color=Color.white;
        }

        void OnGUI()
        {
            if(!Paused && State!=Phase.Loading && !smoke && Event.current.isMouse)
            {
                var e=Event.current;
                if(e.type==EventType.MouseDown && e.button==0 && Cursor.lockState!=CursorLockMode.Locked &&
                   OverPause(new Vector2(e.mousePosition.x,Screen.height-e.mousePosition.y),Screen.width,Screen.height))
                {
                    SetPaused(true);
                    e.Use();
                    return;
                }
                if(Practicing) PracticePointer(e);
            }
            if(!AtTitle && !Paused && (Event.current.type!=EventType.Repaint || battle.Comparing)) return;
            if(style==null)
            {
                font=RealmOfInk.Shared.ChineseHudFont.Create(26);
                style=new GUIStyle(GUI.skin.label){font=font,alignment=TextAnchor.MiddleCenter};
            }
            if(AtTitle) { TitlePanel(); return; }
            if(Touring) return;
            if(Paused) { PausePanel(); return; }
            if((State==Phase.Courtyard && !crossing.Drawing) || State==Phase.Battle) reader.Paint();
            var matrix=GUI.matrix;
            float s=Mathf.Min(Screen.width/1280f,Screen.height/720f);
            GUI.matrix=Matrix4x4.TRS(new Vector3((Screen.width-1280*s)/2,(Screen.height-720*s)/2,0),Quaternion.identity,Vector3.one*s);
            Color gold=new Color(1,.75f,.36f), paper=new Color(1,.95f,.84f);
            if(recording && State==Phase.Cleared)
            {
                FilmCaption(gold,paper);
                GUI.matrix=matrix;
                return;
            }
            if(Practicing)
            {
                PracticePanel(gold,paper);
                JourneyStrip(gold,paper);
                GUI.matrix=matrix;
                return;
            }
            if(State==Phase.Loading)
            {
                Band(0,0,1280,720);
                Text(315,"计算机学院    ·    神笔初醒",36,gold);
            }
            else if(State==Phase.Courtyard && trial.CurrentTrial!=null)
            {
                bool pending=!engaged;
                bool cleared=!pending && pack.Cleared;
                string title=pack.North?"叁    击退大鹏    /    大鹏":"壹    打破赛博封锁    /    红棉镇灵兽";
                string hint=pending?"计算机学院    挥墨击破红棉镇灵兽":pack.Guard>0?"护体生效":pack.North?"扫翼时前冲或后撤":"击败红棉镇灵兽，打破夜幕";
                if(cleared)
                {
                    title=opened?"肆    水墨之战    /    怀士堂":pack.North?"叁    击退大鹏":"贰    挥墨架桥";
                    hint=trial.AwaitingAwakening?"沿中轴线向北，前往河岸":crossing.Drawing?"一笔连起两岸金环":
                         !crossing.Built?"右键展开画卷，连起两岸金环":opened?"穿过北门前往怀士堂":"击退大鹏，穿过北门";
                }
                if(!cleared && pack.Warning[pack.Focus]>0 && !pack.Attack.Broken)
                    hint=pack.Attack.Close?(pack.North?"大鹏扫翼    前冲或后撤":"红棉猛扑    侧移躲避"):pack.North?"鹏羽连射    挥墨拦截五道羽刃":"红棉赤潮    后撤或挥墨拦截";
                if(!cleared && pack.North && pack.Warning[pack.Focus]>0 && !pack.Attack.Broken)
                    hint=(pack.Attack.Close?"扫翼    前冲或后撤":"飞羽    挥墨拦截")+$"    {pack.Warning[pack.Focus]*pack.FlightTime:F1} 秒";
                if(!cleared && pack.Burst>0 && !pack.Attack.Broken) hint=pack.Blocked?"护体抵挡":pack.Impact>0?$"击飞    气血 −{pack.Damage}":"已避开";
                Band(393,18,494,82);
                Text(22,title,22,gold);
                Text(56,hint,17,paper);
                if(!cleared)
                {
                    float hp=(float)pack.Health[2]/pack.MaxHealth;
                    Gauge(393,94,494,hp,ref ghostBoss,gold);
                    Band(27,27,292,67);
                    Gauge(45,68,255,pack.Life/100f,ref ghostHP,new Color(.94f,.18f,.13f));
                    style.fontSize=18;
                    style.normal.textColor=paper;
                    GUI.Label(new Rect(34,30,272,30),$"气血    {pack.Life} / 100    {(pack.Guard>0?"护体":"")}",style);
                }
                if(!crossing.Drawing && !Automatic && !reader.Drawing && !reader.Multi)
                    GUI.DrawTexture(new Rect(638,358,4,4),Texture2D.whiteTexture);
            }
            else if(State==Phase.Cleared && stateTime>2.6f)
            {
                Band(278,586,724,118);
                Text(592,"博学    审问    慎思    明辨    笃行",24,gold);
                Text(631,"康乐园已复原    ·    移动鼠标环视    WASD 漫游",18,paper);
                Text(665,"R  原色与彩墨对照        右键重新游历",17,gold);
            }
            JourneyStrip(gold,paper);
            if(sky!=null && sky.Storm.ClashTime>0 && (State==Phase.Battle || State==Phase.Courtyard))
            {
                Band(514,493,252,43);
                Text(496,sky.Storm.Feedback,20,gold);
            }
            if(Time.unscaledTime<savedUntil) Text(610,"已请求留影  ·  Kangleyuan",18,gold);
            if(showGraph && crossing)
            {
                stats?.Draw();
                Band(18,287,415,202);
                style.alignment=TextAnchor.MiddleLeft;
                Text(294,"     中山大学计算机学院  ·  图形学实验",20,gold);
                if(State==Phase.Courtyard && trial.AwaitingAwakening)
                {
                    var mirror=sky.Mirror;
                    Text(330,"      F2  平面反射    "+(mirror.Enabled?$"{mirror.Width} × {mirror.Height}":"关闭"),17,paper);
                    Text(359,$"      自由笔迹 {InkTriangles} 面    墨爆直径 {Diameter:F1} m",17,paper);
                }
                else
                {
                Text(330,"      草图采样 "+crossing.Samples+" 点    →    近桥与远山",17,paper);
                Text(359,$"      桥面网格 {crossing.Vertices} 顶点   {crossing.Triangles} 三角形",17,paper);
                }
                Text(388,"      H  彩铅分层    "+(pencil?"轮廓 + 明暗 + 排线":"原色"),17,paper);
                Text(421,"      研究启发    高成英等（第一作者）",16,gold);
                Text(447,"      SketchyCOCO · CVPR 2020    PencilArt · 2018",16,paper);
                style.alignment=TextAnchor.MiddleCenter;
            }
            GUI.matrix=matrix;
        }
    }
}
