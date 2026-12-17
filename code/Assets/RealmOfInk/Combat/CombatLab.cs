using System;
using System.Collections.Generic;
using RealmOfInk.Shared;
using UnityEngine;
using static RealmOfInk.Combat.Studio;

namespace RealmOfInk.Combat
{
    public sealed partial class CombatLab : MonoBehaviour, ICombatEvents, IDebugModule
    {
        public CombatRig student, guardian;
        public Shader pigment;
        public Camera view;
        public string encounterId="kapok-court";
        public event Action<string> BossDefeated;
        public Encounter Fight { get; private set; }
        public string Id => "combat";
        public string DisplayName => "红棉试炼";
        public void SetVisible(bool visible) => debug=visible;
        public bool Playback { get; private set; }
        // Optional replay input in the same mouse-axis units as manual first-person play.
        public Func<Vector2,Vector2> PlaybackMouse { get; set; }
        public bool Comparing { get; private set; }
        public InputMode Mode { get; set; }
        public int Steps { get; private set; }
        public event Action<Encounter> Started;
        public event Action<DrawKind> DrawingAccepted;
        public bool ExternalSettlement { get; set; }
        public bool MultiSketch { get; set; }
        public int Strikes { get; private set; }
        public int Wounds { get; private set; }
        public int ProjectedStrokes { get; private set; }
        public int BoundEntities { get; private set; }
        public bool HasDrawings => drawnSword || drawnShield;
        ISpacePicker space;
        IDrawFactory factory;

        public void ConfigureDrawing(ISpacePicker picker,IDrawFactory creator)
        {
            space=picker;
            factory=creator;
        }

        Studio art;
        DragonBurst burst;
        Transform surgeRing;
        Transform arena, lab, left, right, blade, bubble, vines;
        LineRenderer area, fill, playerDisc, bossDisc, melee;
        bool debug, paused, dragging, smoke;
        float yaw, pitch=19, timer, accumulator, damageTime, endTime;
        string damage="";
        Command pending;
        readonly List<Vector2> stroke=new();
        GameObject drawnSword, drawnShield;

        void Awake()
        {
            art=new Studio(pigment);
            arena=Joint(transform,"Combat");
            if(!ExternalSettlement) art.Court(arena);
            burst=new DragonBurst(art,arena);
            surgeRing=art.Circle(arena,Teal,1,.096f).transform;
            student.Build(art);
            guardian.Build(art);
            area=art.Circle(arena,Red,1,.085f);
            fill=art.Circle(arena,Gold,1,.052f);
            melee=art.Circle(arena,Gold,1,.06f);
            playerDisc=art.Circle(arena,Teal,Encounter.PlayerRadius,.04f);
            bossDisc=art.Circle(arena,Pale,Encounter.BossRadius,.04f);
            vines=Joint(arena,"Vines");
            for(int i=0;i<10;i++)
            {
                var pivot=Joint(vines,"Vine");
                pivot.localRotation=Quaternion.Euler(0,i*36,0);
                art.Part(pivot,Jade,0,.85f,1.45f,.28f,1.96f,.26f,6,.02f,0,-23);
            }
            blade=Joint(arena,"InkSword");
            art.Part(blade,Teal,0,0,.34f,.26f,1.47f,.14f,5,.01f,0,90);
            art.Part(blade,Gold,0,0,-.31f,.56f,.1f,.2f);
            bubble=Joint(arena,"Ward");
            for(int i=0;i<5;i++)
                art.Circle(bubble,Teal,1.24f,.042f).transform.localRotation=Quaternion.Euler(90,i*36,0);
            art.Circle(bubble,Gold,1.24f,.065f);
            lab=Joint(transform,"RotationLab");
            left=Pointer(-2.8f,Red);
            right=Pointer(2.8f,Jade);
            lab.gameObject.SetActive(false);
            smoke=Array.IndexOf(Environment.GetCommandLineArgs(),"-combatSmoke")>=0;
            if(smoke) Application.runInBackground=true;
            ResetTrial(smoke);
        }

        Transform Pointer(float x,string color)
        {
            var basePlate=Joint(lab,"Dial",x);
            art.Part(basePlate,Ink,0,-.11f,0,4.7f,.2f,4.7f,64);
            art.Circle(basePlate,Gold,2.14f,.025f);
            for(int i=0;i<36;i++)
            {
                var tick=Joint(basePlate,"Degree");
                tick.localRotation=Quaternion.Euler(0,10*i,0);
                art.Part(tick,i==1||i==35?Teal:Gold,0,.02f,1.92f,.042f,.04f,i%9==0?.35f:.16f);
            }
            var arrow=Joint(basePlate,"Rotation probe");
            art.Part(arrow,color,0,.18f,.55f,.23f,.22f,1.42f);
            art.Part(arrow,color,0,.18f,1.41f,.68f,.82f,.38f,4,.02f,0,90);
            art.Part(arrow,Pale,0,.27f,0,.34f,.24f,.34f,8);
            return arrow;
        }

        Vector3 entrance=Vector3.back*4;
        float entryYaw,entryPitch;
        public void JoinCampus(Camera campusView,Vector3 feet,bool eye)
        {
            view=campusView;
            transform.position=new Vector3(0,.14f,13.3f);
            entrance=transform.InverseTransformPoint(feet);
            entrance.y=0;
            entryYaw=eye?view.transform.eulerAngles.y:0;
            entryPitch=eye?Mathf.DeltaAngle(0,view.transform.eulerAngles.x):0;
        }

        public void ResetTrial(bool playback)
        {
            if(Fight!=null)
            {
                Fight.BossDefeated-=Victory;
                Fight.Damaged-=Damage;
            }
            ClearDrawing();
            Release(ref drawnSword);
            Release(ref drawnShield);
            Strikes=Wounds=ProjectedStrokes=BoundEntities=0;
            Fight=new Encounter(encounterId,entrance,Vector3.forward*(ExternalSettlement?11:4)){OnCampus=ExternalSettlement};
            Fight.BossDefeated+=Victory;
            Fight.Damaged+=Damage;
            Steps=0;
            eyePitch=ExternalSettlement && !(playback && PlaybackMouse!=null)?-14:entryPitch;
            yaw=entryYaw;
            damageTime=endTime=accumulator=0;
            pitch=19;
            pending=default;
            Playback=playback;
            debug=playback && !ExternalSettlement;
            student.transform.localRotation=Quaternion.identity;
            guardian.transform.localRotation=Quaternion.Euler(0,180,0);
            if(ExternalSettlement)
            {
                student.transform.localPosition=Fight.Body;
                guardian.transform.localPosition=Fight.Boss;
            }
            Started?.Invoke(Fight);
        }

        static void Release(ref GameObject item)
        {
            if(item)
            {
                item.SetActive(false);
                Destroy(item);
            }
            item=null;
        }

        void Victory(string id)
        {
            Debug.Log("BossDefeated "+id+" step="+Steps);
            BossDefeated?.Invoke(id);
        }

        void Damage(bool enemy,float amount,Element element)
        {
            if(enemy) Strikes++;
            else
            {
                Wounds++;
                if(ExternalSettlement) Debug.Log($"Impact Dragon at {Steps/60f:F2}s hp={Fight.HP:0}");
            }
            (enemy?guardian:student).Flash();
            damage=(enemy?(ExternalSettlement?"苍龙  −":"镇灵兽  −"):"学子  −")+Mathf.RoundToInt(amount);
            damageTime=.52f;
        }

        public bool BindDrawing(DrawEntity entity)
        {
            if(!entity.Root || Fight==null || Comparing || Mode==InputMode.Menu ||
               entity.Root==drawnSword || entity.Root==drawnShield || !Fight.Cast(entity.Kind)) return false;
            if(entity.Collider) entity.Collider.enabled=false;
            ref GameObject slot=ref (entity.Kind==DrawKind.Sword ? ref drawnSword : ref drawnShield);
            Release(ref slot);
            slot=entity.Root;
            BoundEntities++;
            DrawingAccepted?.Invoke(entity.Kind);
            return true;
        }

        bool CreateDrawing(DrawKind kind, IReadOnlyList<Vector3> points)
        {
            if(factory==null) return Fight.Cast(kind);
            if(!factory.TryCreate(kind,points,out var entity)) return false;
            if(entity.Kind==kind && BindDrawing(entity)) return true;
            if(entity.Root)
            {
                var rejected=entity.Root;
                Release(ref rejected);
            }
            return false;
        }

        public bool SubmitStroke(IReadOnlyList<Vector2> pixels)
        {
            if(Fight==null || Fight.Finished || Comparing || Mode==InputMode.Menu ||
               pixels==null || pixels.Count<2) return false;
            float length=0;
            for(int i=1;i<pixels.Count;i++) length+=Vector2.Distance(pixels[i-1],pixels[i]);
            if(!float.IsFinite(length) || length<60) return false;
            float ratio=Vector2.Distance(pixels[0],pixels[^1])/length;
            if(ratio<=.81f && ratio>=.19f) return false;
            var kind=ratio>.81f?DrawKind.Sword:DrawKind.Shield;
            if(factory==null) return Fight.Cast(kind);
            if(space==null) return false;
            var points=new Vector3[pixels.Count];
            for(int i=0;i<points.Length;i++)
                if(!space.TryDrawPoint(pixels[i],out points[i])) return false;
            if(!CreateDrawing(kind,points)) return false;
            ProjectedStrokes++;
            return true;
        }

        void CastFromCommand(ref Command input)
        {
            if(factory==null || (!input.Sword && !input.Shield)) return;
            if(!Fight.Swing && !input.Dodge && Fight.Action!=Move.Dodge && Fight.Action!=Move.Hurt)
            {
                Vector3 a=transform.TransformPoint(Fight.Player);
                Vector3 b=a+transform.TransformDirection(Fight.Facing);
                if(input.Sword && Fight.Flight<=0 && Fight.Ink>=22)
                    CreateDrawing(DrawKind.Sword,new[]{a,b});
                if(input.Shield && Fight.Ward<=0 && Fight.Ink>=30)
                    CreateDrawing(DrawKind.Shield,new[]{a,b});
            }
            input.Sword=input.Shield=false;
        }

        void ClearDrawing()
        {
            dragging=false;
            stroke.Clear();
            Mode=InputMode.Gameplay;
        }

        void DrawInput()
        {
            Vector2 p=Input.mousePosition;
            if(Input.GetMouseButtonDown(0)) { stroke.Clear(); dragging=true; }
            if(!dragging) return;
            if(stroke.Count==0 || Vector2.Distance(p,stroke[^1])>=4) stroke.Add(p);
            if(!Input.GetMouseButtonUp(0)) return;
            SubmitStroke(stroke);
            ClearDrawing();
        }

        public void Compare(bool enabled)
        {
            Comparing=enabled;
            timer=0;
            paused=false;
            ClearDrawing();
            pending=default;
            arena.gameObject.SetActive(!enabled);
            student.gameObject.SetActive(!enabled);
            guardian.gameObject.SetActive(!enabled);
            if(drawnSword) drawnSword.SetActive(!enabled);
            if(drawnShield) drawnShield.SetActive(!enabled);
            lab.gameObject.SetActive(enabled);
            view.orthographic=enabled;
        }

        // The demonstration moves at normal ground speed once the target is locked.
        Command CampusDemo()
        {
            var f=Fight;
            // Commit to the stroke early. At lethal range, react to the locked target.
            if(f.State!=Beast.Warn || f.HP>f.CampusDamage || f.Clock<.16f) return default;
            Vector3 along=f.ChargeAttack.Heading;
            Vector3 escape=f.Attack.Close?Vector3.Cross(along,Vector3.up):along;
            // Keep the chosen side through the warning, even after crossing the centre line.
            if(Vector3.Dot(escape,f.Target-Vector3.forward*15)>0) escape=-escape;
            return new Command { Direction=escape };
        }

        Command Demo()
        {
            var f=Fight;
            Vector3 dir=f.Boss-f.Player;
            f.Affinity=f.Second?Element.Fire:Element.Wood;
            // In the integrated demo use the same pixel projection as a hand-drawn stroke.
            if(factory!=null && (Steps==22 || Steps==30))
            {
                Vector2 c=view.pixelRect.center;
                // In eye view a circle at screen centre straddles the horizon.
                // Keep every projected sample below the horizon on the drawing plane.
                if(firstPerson)c.y-=view.pixelHeight*.23f;
                float r=Mathf.Max(36,view.pixelHeight*.09f);
                if(Steps==22) SubmitStroke(new[]{c-Vector2.right*r,c+Vector2.right*r});
                else
                {
                    var circle=new Vector2[25];
                    for(int i=0;i<circle.Length;i++)
                        circle[i]=c+r*new Vector2(Mathf.Cos(i*Mathf.PI/12),Mathf.Sin(i*Mathf.PI/12));
                    SubmitStroke(circle);
                }
            }
            bool attack=dir.magnitude<2.85f && f.State!=Beast.Transform;
            bool dodge=f.State==Beast.Warn && f.Clock>f.Warning-.18f && f.Ward<=0;
            return new Command
            {
                Direction=dodge?-dir.normalized:dir.magnitude>2.8f?dir.normalized:Vector3.zero,
                Light=attack && !dodge && Steps%37<8,
                Charge=attack && Steps>145 && Steps<202,
                Dodge=dodge, Sword=Steps==22 || (f.Second && f.State==Beast.Recover),
                Shield=f.State==Beast.Warn && !f.Second && Steps<200
            };
        }

        void Update()
        {
            if(Mode==InputMode.Menu || ExternalSettlement && (Time.timeScale==0 || Input.GetKeyDown(KeyCode.Escape))) return;
            if(!ExternalSettlement && Input.GetKeyDown(KeyCode.V)) Compare(!Comparing);
            if(Input.GetKeyDown(KeyCode.Escape))
            {
                if(Comparing) Compare(false);
                else if(Mode==InputMode.Drawing) ClearDrawing();
#if UNITY_STANDALONE && !UNITY_EDITOR
                else if(!firstPerson) Application.Quit();
#endif
            }
            if(Comparing)
            {
                if(Input.GetKeyDown(KeyCode.Space)) paused=!paused;
                if(!paused) timer+=Time.deltaTime*.4f;
                if(Input.GetKeyDown(KeyCode.M)) { paused=true; timer=.5f; }
                float u=Mathf.PingPong(timer,1);
                left.localRotation=Rotation.Sample(u,false);
                right.localRotation=Rotation.Sample(u,true);
                view.orthographicSize=Mathf.Max(4.1f,5.7f/view.aspect);
                PlaceCamera(Vector3.up*10,Quaternion.Euler(90,0,0));
                return;
            }
            if(!ExternalSettlement && Input.GetKeyDown(KeyCode.T)) ResetTrial(false);
            if(!ExternalSettlement && Input.GetKeyDown(KeyCode.B)) ResetTrial(true);
            if(!ExternalSettlement && Input.GetKeyDown(KeyCode.C)) debug=!debug;
            var f=Fight;
            if(!Playback && !f.Finished)
            {
                if(!ExternalSettlement && Input.GetKeyDown(KeyCode.E))
                {
                    if(Mode==InputMode.Drawing) ClearDrawing();
                    else
                    {
                        if(firstPerson)PlaceCamera(f.Player+Vector3.up*1.72f,Quaternion.Euler(31,yaw,0));
                        Mode=InputMode.Drawing; pending=default;
                    }
                }
                if(Mode==InputMode.Drawing) DrawInput();
                else
                {
                    if(!ExternalSettlement && Input.GetKeyDown(KeyCode.Q)) f.Locked=!f.Locked;
                    if(!ExternalSettlement) for(int i=0;i<5;i++)
                        if(Input.GetKeyDown((KeyCode)((int)KeyCode.Alpha1+i))) f.Affinity=(Element)i;
                    bool turning=firstPerson ? Cursor.lockState==CursorLockMode.Locked : !f.Locked && Input.GetMouseButton(ExternalSettlement?2:1);
                    if(turning && !(ExternalSettlement && (MultiSketch || Input.GetMouseButton(0) || Input.GetMouseButtonUp(0))))
                    {
                        Turn(new Vector2(Input.GetAxisRaw("Mouse X"),Input.GetAxisRaw("Mouse Y")));
                    }
                    pending.Direction=Quaternion.Euler(0,yaw,0)*new Vector3(
                        Input.GetAxisRaw("Horizontal"),0,Input.GetAxisRaw("Vertical"));
                    if(ExternalSettlement)
                    {
                        f.Affinity=f.Second?Element.Fire:Element.Wood;
                    }
                    else
                    {
                        pending.Light|=Input.GetMouseButtonDown(0) || Input.GetKey(KeyCode.J);
                        pending.Surge|=Input.GetKeyDown(KeyCode.K);
                        pending.Dragon|=Input.GetKeyDown(KeyCode.L);
                        pending.Dodge|=Input.GetKeyDown(KeyCode.Space);
                        pending.Charge=Input.GetKey(KeyCode.F);
                        pending.Sword|=Input.GetKeyDown(KeyCode.Z);
                        pending.Shield|=Input.GetKeyDown(KeyCode.X);
                    }
                }
            }
            accumulator+=Mathf.Min(.12f,Time.deltaTime);
            while(accumulator>=Encounter.Step && !f.Finished)
            {
                var command=Playback?(ExternalSettlement?CampusDemo():Demo()):pending;
                CastFromCommand(ref command);
                f.Tick(command);
                pending.Surge=pending.Dragon=pending.Light=pending.Dodge=pending.Sword=pending.Shield=false;
                Steps++;
                accumulator-=Encounter.Step;
            }
            if(f.Finished)
            {
                endTime+=Time.deltaTime;
                ClearDrawing();
                if(smoke && endTime>=1) Application.Quit(f.State==Beast.Dead?0:1);
            }
            damageTime-=Time.deltaTime;
            student.Animate(f,Time.deltaTime);
            guardian.Animate(f,Time.deltaTime);
            if(Mode!=InputMode.Drawing)
            {
                Follow(f);
            }
            burst.Show(f.Boss, f.Finished ? 0 : f.Descent);
            Show(surgeRing,f.Ascent>0 && !f.Finished,f.Player+Vector3.up*.19f);
            surgeRing.localScale=Vector3.one*(.45f+(.46f-f.Ascent)*8);
            Effects(f);
        }

        bool firstPerson;
        float eyePitch;
        public void SetFirstPerson(bool active)
        {
            firstPerson=active;
            student.SetFirstPerson(active);
        }

        public void FrameEntrance()
        {
            if(!ExternalSettlement || Fight==null) return;
            Follow(Fight);
            Effects(Fight);
        }

        void Turn(Vector2 mouse)
        {
            yaw+=mouse.x*3;
            if(firstPerson) eyePitch=Mathf.Clamp(eyePitch-mouse.y*2,-78,78);
            else pitch=Mathf.Clamp(pitch-mouse.y*2,10,53);
        }

        void Follow(Encounter f)
        {
            if(firstPerson && ExternalSettlement && Playback && PlaybackMouse!=null)
            {
                if(!f.Finished) Turn(PlaybackMouse(new Vector2(yaw,eyePitch)));
                PlaceCamera(f.Body+Vector3.up*1.72f,Quaternion.Euler(eyePitch,yaw,0));
                return;
            }
            var bearing=f.Boss-f.Player;
            if((f.Locked || ExternalSettlement && Playback) && (!firstPerson || Playback) && bearing.sqrMagnitude>.0001f)
                yaw=Quaternion.LookRotation(bearing).eulerAngles.y;
            if(firstPerson)
            {
                const float demonstration=5;
                var viewpoint=f.Body+Vector3.up*1.72f;
                var rotation=ExternalSettlement && Playback && (f.DragonHead-viewpoint).sqrMagnitude>.01f
                    ? Quaternion.LookRotation(f.DragonHead-viewpoint) : Quaternion.Euler(Playback?demonstration:eyePitch,yaw,0);
                PlaceCamera(viewpoint,rotation);
                return;
            }
            // Offset the locked camera so the player does not hide the telegraph or the boss.
            Quaternion q=Quaternion.Euler(f.Locked?25:pitch,f.Locked?yaw-32:yaw,0);
            Vector3 pivot=f.Body+Vector3.up*1.32f;
            float distance=6.95f;
            if(f.Locked)
            {
                Vector3 gap=f.Boss-f.Player;
                pivot+=(ExternalSettlement?f.DragonHead-pivot:gap)*.36f;
                distance=Mathf.Clamp(5.98f+gap.magnitude*(ExternalSettlement?.58f:.26f),5.6f,ExternalSettlement?39:12);
            }
            var eye=pivot+q*Vector3.back*distance;
            if(ExternalSettlement)
            {
                eye.z=Mathf.Clamp(eye.z,-3.58f,34.4f);
                q=Quaternion.LookRotation(Vector3.Lerp(f.Body+Vector3.up*1.3f,f.DragonHead,.55f)-eye);
            }
            PlaceCamera(eye,q);
        }

        void PlaceCamera(Vector3 local,Quaternion rotation)
        {
            view.transform.SetPositionAndRotation(transform.TransformPoint(local),transform.rotation*rotation);
        }

        static void Show(Transform t,bool visible,Vector3 p)
        {
            t.gameObject.SetActive(visible);
            if(visible) t.localPosition=p;
        }

        void Effects(Encounter f)
        {
            Vector3 up=Vector3.up;
            bool visible=!ExternalSettlement || !f.Attack.Broken;
            bool warn=visible && f.State==Beast.Warn, strike=visible && f.State==Beast.Strike;
            Show(area.transform,warn||strike,f.Mark+up*.075f);
            area.transform.localScale=Vector3.one*f.Radius;
            area.sharedMaterial=art.ColorOf(strike?Pale:Red);
            Show(fill.transform,warn||strike,f.Mark+up*.09f);
            fill.transform.localScale=Vector3.one*f.Radius*(warn?f.Clock/f.Warning:1);
            Show(vines,!ExternalSettlement && f.Second && strike,f.Target);
            Show(playerDisc.transform,debug,f.Player+up*.12f);
            Show(bossDisc.transform,debug,f.Boss+up*.13f);
            Show(melee.transform,debug && f.Swing,f.StrikePoint+up*.16f);
            melee.transform.localScale=Vector3.one*f.Reach;
            melee.sharedMaterial=art.ColorOf(f.Active?Teal:Gold);
            Show(bubble,!drawnShield && f.Ward>0,f.Body+up);
            Show(blade,!drawnSword && f.Flight>0,f.Sword+up);
            if(f.Flight>0) blade.localRotation=Quaternion.LookRotation(f.SwordHeading);
            if(drawnSword)
            {
                drawnSword.transform.SetPositionAndRotation(transform.TransformPoint(f.Sword+up),transform.rotation*blade.localRotation);
                if(f.Flight<=0) Release(ref drawnSword);
            }
            if(drawnShield)
            {
                drawnShield.transform.position=transform.TransformPoint(f.Player+up);
                if(f.Ward<=0) Release(ref drawnShield);
            }
        }

        void OnDestroy()
        {
            if(drawnSword) Destroy(drawnSword);
            if(drawnShield) Destroy(drawnShield);
            if(font) Destroy(font);
            art?.Dispose();
        }
    }
}
