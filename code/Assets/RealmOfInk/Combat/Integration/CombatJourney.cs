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
    public sealed class CombatJourney : MonoBehaviour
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
        public int Fragments=>sky.Storm.Damage;
        public int InkTriangles=>sky.Storm.Triangles;
        SkyRift rift;
        SkyRiftView sky;
        SigilReader reader;
        SketchLandscape landscape;
        bool showGraph, pencil, captureDemo;
        readonly System.Collections.Generic.HashSet<string> captured=new();
        float savedUntil;
        CourtyardBridge crossing;
        Vector3 previous;
        bool opened, smoke, lostOnce;
        float elapsed, stateTime;
        int completions;
        Font font;
        GUIStyle style;

        IEnumerator Start()
        {
            string[] args=Environment.GetCommandLineArgs();
            captureDemo=Array.IndexOf(args,"-journeyFrames")>=0;
            smoke=Array.IndexOf(args,"-journeySmoke")>=0;
            Automatic=smoke || Array.IndexOf(args,"-journeyDemo")>=0;
            FirstPerson=!Application.isEditor && !Automatic;
            if(Automatic) Application.runInBackground=true;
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
            Change(Phase.Loading);
            battle.gameObject.SetActive(false);
            if(courtyard.isLoaded)
            {
                trial.GateOpened-=OnGate;
                crossing.StrokeAccepted-=landscape.Rebuild;
                landscape.Dispose();
                sky.Glass.Dispose();
                sky.Mirror.Dispose();
                sky.Storm.Dispose();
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
            rift=new SkyRift();
            reader=new SigilReader();
            pack=null;
            transit=0;
            sky=new SkyRiftView(art,walker.transform,sound);
            landscape=new SketchLandscape(art,courtyard);
            crossing.StrokeAccepted+=landscape.Rebuild;
            trial.AwaitingAwakening=true;
            trial.SetFirstPerson(FirstPerson);
            walker.SetFirstPerson(FirstPerson);
            // MainGame resolves the camera in CourtyardTrialDriver.Start.
            if(!trial.View) yield return null;
            if(!trial.View) throw new InvalidOperationException("Missing courtyard camera");
            trial.View.farClipPlane=155;
            if(!trial.View.GetComponent<AudioListener>()) trial.View.gameObject.AddComponent<AudioListener>();
            battle.ConfigureDrawing(trial.View.GetComponent<SpacePickerComponent>(),drawings);
            NightLens.Install(trial.View,walker.transform.Find("Falling stars"));
            Change(Phase.Courtyard);
        }

        public bool FirstPerson { get; private set; }

        internal bool Reflection
        {
            get=>sky.Mirror.Enabled;
            set=>sky.Mirror.Enabled=value;
        }

        public void ToggleView()
        {
            if(State==Phase.Loading || battle.Comparing || (State==Phase.Courtyard && crossing.Drawing)) return;
            FirstPerson=!FirstPerson;
            if(!FirstPerson) eyes.Hide();
            if(State==Phase.Courtyard)
            {
                trial.SetFirstPerson(FirstPerson);
                walker.SetFirstPerson(FirstPerson);
            }
            else battle.SetFirstPerson(FirstPerson);
        }

        public void StartDemo()
        {
            if(State==Phase.Courtyard && !crossing.Drawing) Automatic=true;
        }

        void OnGate(string id)
        {
            if(id!="courtyard-gate") return;
            sound.Play("Gate");
            opened=true;
            sky.Storm.GateOpen=true;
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
            strikes=wounds=0;
            reader.Reset();
            battle.MultiSketch=false;
            battle.guardian.gameObject.SetActive(false);
            sky.Storm.JoinHall(battle.transform,fight.Boss,Attempts>0);
            sky.Storm.Models.Titan(battle.transform,fight);
            battle.SetFirstPerson(FirstPerson);
            Attempts++;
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
            Victories++;
            completions++;
            lastFov=trial.View.fieldOfView;
            lastEye=trial.View.transform.position;
            lastLook=trial.View.transform.rotation;
            Change(Phase.Cleared);
            Debug.Log($"Journey settlement id={id} wins={Victories} attempts={Attempts} steps={battle.Steps+1} "+
                      $"strokes={battle.ProjectedStrokes} bound={battle.BoundEntities} hurts={battle.Wounds}");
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
            if(State==Phase.Courtyard)
            {
                if(pack!=null && pack.Age>.94f && pack.Age<1.38f) frame=pack.North?"10-Qilin":"08-Peng";
                else if(pack!=null && transit>.58f && transit<.98f && trial.AwaitingAwakening) frame="09-Fracture";
                else if(!rift.Clear && rift.Wave==2 && rift.Flash>.1f) frame="01-Thunder";
                else if(rift.Clear && rift.Flash>.4f && rift.Flash<.7f) frame="02-Rise";
                else if(crossing.Built && Peak>.45f && !opened) frame="03-Bridge";
                else if(opened && trial.CurrentTrial.Position.Y>2.3f) frame="04-Hall";
            }
            else if(State==Phase.Battle && battle.Playback && battle.Steps>60 && battle.Fight.State==Beast.Warn)
                frame=battle.Fight.Second ? "06-PhaseTwo" : "05-Pangu";
            else if(State==Phase.Cleared && stateTime>2.64f) frame="07-Cleared";
            if(frame!=null && FirstPerson) frame+="Eye";
            if(frame!=null && captured.Add(frame)) Capture(frame);
        }

        void Update()
        {
            stateTime+=Time.deltaTime;
            sound?.Tick(State==Phase.Courtyard && transit<1);
            if(State==Phase.Battle && (battle.Strikes>strikes || battle.Wounds>wounds))
            {
                sound.Boom(0,battle.Wounds>wounds || battle.Strikes-strikes>1);
                strikes=battle.Strikes;wounds=battle.Wounds;
            }
            elapsed+=Time.unscaledDeltaTime;
            if(smoke && elapsed>163) { Fail("timeout"); return; }
            if(State==Phase.Loading) return;
            if(Input.GetKeyDown(KeyCode.I)) ToggleView();
            if(smoke && completions==1 && !FirstPerson && State==Phase.Courtyard) ToggleView();
            if(captureDemo) RecordDemo();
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
                if(crossing.Drawing) return;
                if(!Automatic && !rift.Started && (Input.GetKeyDown(KeyCode.F3) || Input.GetKeyDown(KeyCode.F4)))
                {
                    eyes.Hide();
                    LabNavigation.Open(Input.GetKeyDown(KeyCode.F3)?"SpaceLab":"LightingShadowLab");
                    enabled=false;
                    return;
                }
                if(Input.GetKeyDown(KeyCode.F8)) StartDemo();
                var run=trial.CurrentTrial;
                bool autoCast=Automatic && stateTime>.65f;
                if(run!=null && !trial.AwaitingAwakening && crossing.Built && !pack.North)
                    BeginPatrol(CampusSite.Gate);
                StormUpdate(autoCast);
                if(trial.AwaitingAwakening || run==null) return;
                trial.PatrolClear=pack.Cleared;
                if(!Automatic || !trial.PatrolClear) return;
                if(trial.Flying) trial.ToggleFlight();
                if(trial.Altitude>.001f) return;
                if(!crossing.Built && !crossing.BuildDemoBridge())
                {
                    Fail("bridge creation");
                    return;
                }
                // Feed normal movement and interaction requests to 01, never set completion or HP.
                if(!run.GateOpen && run.Position.Y>=-2.15f && run.NearSeal) trial.Interact();
                else
                {
                    float step=3.4f*Mathf.Min(.06f,Time.deltaTime);
                    if(Mathf.Abs(run.Position.X)>.01f)
                        run.Move(new V2(Mathf.Clamp(-run.Position.X,-step,step),0));
                    else run.Move(new V2(0,step));
                }
                return;
            }
            if(State==Phase.Battle && !battle.Playback && !battle.Comparing && !battle.Fight.Finished)
            {
                reader.ReadInput(0);
                battle.MultiSketch=reader.Multi;
                if(reader.Cast) sky.Storm.Draw(reader,battle.view);
                sky.Storm.HallStep(battle.Fight,Time.deltaTime);
            }
            else if(State==Phase.Cleared && !battle.Playback) sky.Storm.HallStep(battle.Fight,Time.deltaTime);
            if(State==Phase.Battle && battle.Fight.Action==Move.Dead)
            {
                Change(Phase.Defeat);
                if(smoke && (battle.Wounds<1 || Victories!=0)) Fail("invalid defeat");
            }
            if(State==Phase.Defeat && stateTime>.8f && smoke)
            {
                lostOnce=true;
                battle.ResetTrial(true);
            }
            if(State==Phase.Cleared && stateTime>3.2f && smoke)
            {
                if(!lostOnce || Attempts!=(completions==1?2:1) || Victories!=1 ||
                   battle.ProjectedStrokes!=2 || battle.BoundEntities<2 || battle.HasDrawings ||
                   Peak<.55f || Camera.allCamerasCount!=1) { Fail("journey invariant"); return; }
                if(completions==1) { StartCoroutine(EnterCourt()); return; }
                Debug.Log("Journey smoke PASS: defeat, retry, victory, restart, victory");
                enabled=false;
                Application.Quit(0);
            }
            if(!smoke && !battle.Comparing && stateTime>.65f && Input.GetMouseButtonDown(0) && State==Phase.Defeat)
            {
                battle.ResetTrial(false);
                return;
            }
            if(!smoke && !battle.Comparing && stateTime>2.6f && Input.GetMouseButtonDown(0) && State==Phase.Cleared)
            {
                Automatic=false;
                StartCoroutine(EnterCourt());
            }
        }

        public int Impacts=>sky.Storm.Impacts;
        public int LastTarget=>sky.Storm.LastTarget;
        public bool DrawForCheck(params Vector2[][] paths)
        {
            if(State!=Phase.Battle && (State!=Phase.Courtyard || crossing.Drawing)) return false;
            if(!reader.Submit(rift.Wave,paths)) return false;
            sky.Storm.Draw(reader,State==Phase.Battle?battle.view:trial.View);
            return true;
        }

        void BeginPatrol(CampusSite site)
        {
            sky.Storm.ResetWaves();
            pack=new StormPack(site);
            if(site==CampusSite.Gate && Automatic)
                trial.View.GetComponent<OrbitCamera>().Turn(0,FirstPerson?6:5);
            trial.PatrolClear=false;
            reader.Reset();
            sound.Play("Call");
            Debug.Log("Journey patrol "+site);
        }

        void StormUpdate(bool autoCast)
        {
            float dt=Mathf.Min(.1f,Time.deltaTime);
            trial.DemoFlight=Automatic;
            trial.FreeSketch=reader.Multi;
            if(pack!=null && (pack.Cleared || pack.North)) transit+=dt;
            if(pack!=null && pack.Cleared && !pack.North && !trial.AvenueOpen && transit>1.35f)
            {
                sound.Play("Gate",.55f);
                trial.OpenAvenue();
                if(Automatic && !trial.Flying) trial.ToggleFlight();
                Debug.Log($"Journey uplink towers={Fragments} life={pack.Life}");
            }
            if(Input.GetMouseButtonDown(1)) sound.Play("Brush",.38f);
            reader.ReadInput(rift.Wave);
            if(reader.Cast && (pack==null || !pack.Failed)) sky.Storm.Draw(reader,trial.View);
            if(!rift.Clear || rift.Flash>0)
            {
                bool gold=rift.Gold;
                if(rift.Advance(dt,autoCast,autoCast,autoCast))
                {
                    sky.Storm.DrawnHit=false;
                    sky.Storm.BreakTower(rift.Last,rift.Last==0 || gold || rift.Clear);
                    if(rift.Clear)
                    {
                        sky.Storm.BreakTower(5,true);
                        Debug.Log("Journey awakening complete");
                    }
                }
                sky.Travel(dt,rift,null);
                return;
            }

            if(pack==null) BeginPatrol(CampusSite.School);
            if(pack.Failed)
            {
                if(Input.GetMouseButtonDown(0) || autoCast) BeginPatrol(pack.Site);
                return;
            }
            if(pack.Cleared)
            {
                sky.Travel(dt,rift,pack);
                return;
            }
            if(autoCast && !pack.North && pack.Age<.15f && !trial.Flying) trial.ToggleFlight();
            float tempo=reader.Drawing || reader.Multi?.42f:1;
            int impacts=pack.Lost;
            pack.Step(dt*tempo,trial.SchoolTravel);
            if(pack.Lost>impacts) sound.Boom(0,pack.Impact>0);
            for(int i=0;i<5;i++) if(pack.Warning[i]==1) sound.Play("Call",.26f,(i-2)*.3f);
            sky.Travel(dt,rift,pack);
            if(pack.Failed || pack.Cleared || pack.Age<.5f) return;
            bool demo=autoCast && pack.Age>1.4f;
            if(!demo && (reader.Multi || !Input.GetMouseButton(0))) return;
            int index=pack.Aim(sky.Eye(trial.View),sky.LocalDirection(trial.View));
            bool pulse=demo && pack.Pulse<=0;
            if(!demo && (index<0 || Vector3.Distance(pack.Position[index],trial.SchoolTravel+Vector3.up*1.5f)>3.4f)) return;
            if(!pack.Cast(index,pulse,demo && pack.Parry<=0)) return;
            sky.Storm.Detonate(pack.Position[index],pulse || pack.Health[index]==0);
            if(!pack.North && pulse && Fragments<96) sky.Storm.BreakTower(Fragments<90?0:5,false);
        }

        void OnDisable() => eyes?.Hide();
        void OnApplicationFocus(bool focused) { if(!focused) eyes?.Release(); }

        void LateUpdate()
        {
            if(eyes==null) return;
            if(FirstPerson && State==Phase.Battle && !battle.Comparing && battle.Mode==InputMode.Gameplay)
                eyes.Draw(battle.view,battle.transform.TransformPoint(battle.Fight.Body),0,battle.Fight,!battle.Playback && !reader.Multi);
            else if(FirstPerson && State==Phase.Courtyard && trial.View && !crossing.Drawing)
                eyes.Draw(trial.View,trial.PlayerAnchor.position,pack?.Strike??rift.Flash,null,!Automatic && !reader.Multi);
            else eyes.Hide();
            if(State!=Phase.Loading && State!=Phase.Courtyard)
            {
                sky.Storm.Models.Titan(battle.transform,battle.Fight);
                sky.Render(rift,Time.time,trial.SchoolTravel,trial.View,pack,transit,trial.Plaza,false);
                if(State==Phase.Cleared)
                {
                    float pull=Mathf.SmoothStep(0,1,stateTime/1.2f);
                    // Keep the lens north of the gate lintel as the view opens up.
                    var goal=battle.transform.position+new Vector3(0,6,-4.75f);
                    trial.View.fieldOfView=Mathf.Lerp(lastFov,80,pull);
                    trial.View.transform.SetPositionAndRotation(Vector3.Lerp(lastEye,goal,pull),
                        Quaternion.Slerp(lastLook,Quaternion.Euler(-5,0,0),pull));
                    if(stateTime>=1.2f) sky.Glass.Show(trial.View,stateTime-1.2f,true);
                }
            }
            if(State!=Phase.Courtyard || trial.CurrentTrial==null) return;
            Vector3 anchor=trial.PlayerAnchor.position;
            Vector3 feet=anchor-Vector3.up*.9f;
            if(!trial.AwaitingAwakening && trial.Altitude<.1f) Peak=Mathf.Max(Peak,feet.y);
            var delta=anchor-previous;
            delta.y=0;
            bool flying=trial.Altitude>.1f;
            float lift=flying?.81f+.19f*Mathf.Sin(stateTime*6):Mathf.Clamp01(rift.Flash*5);
            walker.Travel(feet,delta,stateTime,Time.deltaTime,lift);
            if(shadow) shadow.gameObject.SetActive(!flying);
            if(!flying) sound.Walk(delta.magnitude,trial.AwaitingAwakening || feet.y<.18f);
            sky.Render(rift,stateTime,trial.SchoolTravel,trial.View,pack,transit,trial.Plaza,trial.AwaitingAwakening);
            previous=anchor;
            if(!opened || trial.CurrentTrial.Position.Y<3.68f) return;
            Debug.Log($"Journey exit bridgePeak={Peak:F3} playerY={feet.y:F3}");
            trial.BeginBattle();
            foreach(Transform child in walker.transform)
                if(child.name!="Falling stars") child.gameObject.SetActive(false);
            battle.JoinCampus(trial.View,feet,FirstPerson && !Automatic);
            // Awake initializes the lab. Count only the requested fight and subsequent retries.
            battle.Started-=OnStarted;
            battle.gameObject.SetActive(true);
            battle.Started+=OnStarted;
            battle.ResetTrial(Automatic && (!smoke || lostOnce));
        }

        void Fail(string reason)
        {
            Debug.LogError("Journey failure: "+reason);
            enabled=false;
            Application.Quit(1);
        }

        void OnDestroy()
        {
            Shader.SetGlobalFloat("_KangyuanPencil",0);
            if(crossing && landscape!=null) crossing.StrokeAccepted-=landscape.Rebuild;
            landscape?.Dispose();
            sky?.Glass.Dispose();
            sky?.Mirror.Dispose();
            if(trial) trial.GateOpened-=OnGate;
            if(battle)
            {
                battle.Started-=OnStarted;
                battle.BossDefeated-=OnDefeated;
                battle.DrawingAccepted-=OnDrawing;
            }
            art?.Dispose();
            if(font) Destroy(font);
            sky?.Storm.Dispose();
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

        void OnGUI()
        {
            if(Event.current.type!=EventType.Repaint || battle.Comparing) return;
            if(style==null)
            {
                font=RealmOfInk.Shared.ChineseHudFont.Create(26);
                style=new GUIStyle(GUI.skin.label){font=font,alignment=TextAnchor.MiddleCenter};
            }
            if((State==Phase.Courtyard && !crossing.Drawing) || State==Phase.Battle) reader.Paint();
            var matrix=GUI.matrix;
            float s=Mathf.Min(Screen.width/1280f,Screen.height/720f);
            GUI.matrix=Matrix4x4.TRS(new Vector3((Screen.width-1280*s)/2,(Screen.height-720*s)/2,0),Quaternion.identity,Vector3.one*s);
            Color gold=new Color(1,.75f,.36f), paper=new Color(1,.95f,.84f);
            if(State==Phase.Loading)
            {
                Band(0,0,1280,720);
                Text(315,"山河入墨    /    墨起康园",36,gold);
            }
            else if(State==Phase.Courtyard && trial.CurrentTrial!=null)
            {
                var run=trial.CurrentTrial;
                bool pending=pack==null;
                bool cleared=!pending && pack.Cleared;
                string title=pending?"计算机学院   /   北冥 · 鲲":pack.North?"红楼雨庭   /   雷霆麒麟":"计算机学院   /   鲲鹏";
                string hint=pending?"右键画出任意形状，松开发射":pack.Guard>0?"护体生效":"闭环命中护体，离开红圈躲避冲击";
                if(cleared)
                {
                    title=opened?"怀士堂   /   开天":"康乐园";
                    hint=trial.AwaitingAwakening?"沿中轴线向北，飞往河岸":crossing.Drawing?"右键连接两岸金环":
                         !crossing.Built?"左键展开画卷，右键连接两岸":opened?"穿过院门前往怀士堂":"过桥靠近石印，左键开门";
                }
                if(!pending && pack.Failed) hint="左键重新挑战";
                Band(393,18,494,82);
                Text(22,title,22,gold);
                Text(56,hint,17,paper);
                if(!cleared)
                {
                    float hp=pending?Mathf.Clamp01((4-rift.Wave)/3f):(float)pack.Health[2]/pack.MaxHealth;
                    GUI.color=gold;
                    GUI.DrawTexture(new Rect(393,96,494*hp,4),Texture2D.whiteTexture);
                    GUI.color=Color.white;
                }
                if(!crossing.Drawing)
                {
                    Band(363,658,554,43);
                    Text(663,reader.Multi?reader.Feedback:"WASD 移动    空格 / C 升降    左键交互    右键绘制",16,paper);
                    if(!pending && !cleared) Text(620,$"气血  {pack.Life}     左键近战",18,gold);
                    if(!Automatic && !reader.Drawing && !reader.Multi)
                        GUI.DrawTexture(new Rect(638,358,4,4),Texture2D.whiteTexture);
                }
            }
            else if(State==Phase.Cleared && stateTime>2.6f)
            {
                Band(327,595,626,95);
                Text(601,"山河入墨    ·    现在，轮到你了。",24,gold);
                Text(646,"博学  ·  审问  ·  慎思  ·  明辨  ·  笃行        左键重新游历",18,paper);
            }
            else if(State==Phase.Defeat && stateTime>.52f)
            {
                Band(330,227,620,250);
                Text(248,"试炼未竟",38,gold);
                Text(318,battle.Fight.Second?"离开红圈，画闭环击中盘古可以护体":"空格升起避开地震，右键画出冲击波",21,paper);
                Text(369,$"战斗 {battle.Steps/60f:F1} 秒     命中 {battle.Strikes} 次     受击 {battle.Wounds} 次     挑战 {Attempts} 次",18,gold);
                Text(418,"左键重试",19,paper);
            }
            if(Time.unscaledTime<savedUntil) Text(610,"已请求留影  ·  Kangleyuan",18,gold);
            if(showGraph && crossing)
            {
                Band(18,287,415,202);
                style.alignment=TextAnchor.MiddleLeft;
                Text(294,"     中山大学计算机学院  ·  图形学实验",20,gold);
                if(State==Phase.Courtyard && trial.AwaitingAwakening)
                {
                    var mirror=sky.Mirror;
                    Text(330,"      F2  平面反射    "+(mirror.Enabled?$"{mirror.Width} × {mirror.Height}":"关闭"),17,paper);
                    Text(359,$"      自由笔迹 {InkTriangles} 面    塔体破损 {Fragments}/96",17,paper);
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
