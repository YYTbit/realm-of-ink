using UnityEngine;

namespace RealmOfInk.Combat.Integration
{
    // Called after OrbitCamera places the eye at the player anchor.
    sealed class EyeView
    {
        readonly Studio art;
        Transform root,left,right,seal;
        Camera lens;
        Vector3 last;
        float step,weight,near,fov,lean,nod;
        bool free,ownsLock;
        SigilReader ink;
        float reach;
        float guard;
        public void Pen(SigilReader reader,float remaining)
        {
            ink=reader;
            guard=remaining;
        }
        public Vector2 MouseMotion { get; set; }
        public bool Bob { get; private set; }=true;
        public EyeView(Studio studio) { art=studio; }

        public void Release()
        {
            if(!ownsLock) return;
            Cursor.lockState=CursorLockMode.None;
            Cursor.visible=true;
            ownsLock=false;
        }

        public void Hide()
        {
            Release();
            if(root && root.gameObject.activeSelf)
            {
                root.gameObject.SetActive(false);
                lens.nearClipPlane=near;
                lens.fieldOfView=fov;
            }
        }

        public void Draw(Camera view, Vector3 anchor, float flash, Encounter fight, bool manual, Vector2? bridgeNib=null)
        {
            if(!root || view!=lens)
            {
                Hide();
                if(root) Object.Destroy(root.gameObject);
                lens=view;
                root=Studio.Joint(view.transform,"First person");
                right=art.Model(root,"Brush hand",32,Vector3.zero);
                left=art.Model(root,"Seal hand",31,Vector3.zero);
                seal=art.Model(root,"Solar seal",33,Vector3.zero);
                root.gameObject.SetActive(false);
            }
            if(!root.gameObject.activeSelf)
            {
                root.gameObject.SetActive(true);
                near=view.nearClipPlane;
                fov=view.fieldOfView;
                view.nearClipPlane=.05f;
                view.fieldOfView=75;
                last=anchor;
                weight=step=lean=nod=0;
                free=false;
            }
            if(Input.GetKeyDown(KeyCode.N)) Bob=!Bob;
            if(Input.GetKeyDown(KeyCode.LeftAlt)||Input.GetKeyDown(KeyCode.RightAlt)) free=!free;
            if(Input.GetMouseButtonDown(0)) free=false;
            if(!manual || free || !Application.isFocused || Application.isBatchMode) Release();
            else if(!ownsLock || Cursor.lockState!=CursorLockMode.Locked)
            {
                Cursor.lockState=CursorLockMode.Locked;
                Cursor.visible=false;
                ownsLock=true;
            }
            Vector3 delta=anchor-last;
            last=anchor;
            delta.y=0;
            float dt=Time.deltaTime,dist=delta.magnitude,response=1-Mathf.Exp(-13*dt);
            if(dist>1) dist=0;
            step+=dist*2.36f;
            weight=Mathf.Lerp(weight,Mathf.Min(1.3f,dist/Mathf.Max(.01f,dt)/4),response);
            lean=Mathf.Lerp(lean,Mathf.Clamp((ownsLock?Input.GetAxisRaw("Mouse X"):MouseMotion.x)*.3f,-1,1),response);
            nod=Mathf.Lerp(nod,Mathf.Clamp(-(ownsLock?Input.GetAxisRaw("Mouse Y"):MouseMotion.y)*.3f,-1,1),response);
            float sway=Mathf.Sin(step)*weight,bounce=Mathf.Sin(step*2)*weight;
            if(Bob) view.transform.position+=Vector3.up*(.036f*bounce);
            float cast=ink.Throw;
            float swing=fight!=null && fight.Swing?Mathf.Sin(Mathf.PI*fight.Motion/fight.Duration):0;
            float charge=fight?.Action==Move.Charge?Mathf.Min(1,fight.Motion*2):0;
            float shield=fight?.Ward ?? guard;
            float ward=Mathf.SmoothStep(0,1,shield/.18f);
            float magic=Mathf.Max(cast,Mathf.Max(charge,ward));
            float h=.004f*Mathf.Sin(Time.time*2.35f)-.009f*bounce+.022f*nod;
            root.localScale=new Vector3(Mathf.Min(1,view.aspect/.98f),1,1);
            left.localPosition=new Vector3(-.267f+.014f*sway+.054f*magic-.03f*lean,-.217f+h+.018f*sway+.103f*magic,.475f-.026f*sway+.066f*magic);
            left.localRotation=Quaternion.Euler(-16-magic*34,30+lean*7,-14+6*sway);
            reach=Mathf.MoveTowards(reach,Input.GetMouseButton(1)?1:0,Time.deltaTime*7);
            left.localPosition+=new Vector3(.105f,.043f,.158f)*reach;
            right.localPosition=new Vector3(.314f+.013f*sway-.19f*swing-.04f*cast-.03f*lean,-.208f+h-.019f*sway+.052f*cast+.086f*swing+.04f*charge,.487f+.028f*sway+.13f*swing-.046f*charge);
            right.localRotation=Quaternion.Euler(13+26*swing+10*cast,1,12+3*sway+48*swing-17*charge-9*lean);
            if(bridgeNib.HasValue || ink.Drawing)
            {
                var nib=bridgeNib ?? ink.Nib;
                var point=view.ViewportToWorldPoint(new Vector3(nib.x,nib.y,.69f));
                var dir=ink.Tangent;
                right.localRotation=Quaternion.Euler(26+dir.y*11,9,32+dir.x*17);
                right.position=point-right.TransformVector(Vector3.up*.3976f);
            }
            else if(cast>0)
            {
                float push=Mathf.Sin(cast*Mathf.PI);
                right.localPosition+=new Vector3(-.146f,.05f,.203f)*push;
                right.localRotation*=Quaternion.Euler(49*push,0,27*push);
            }
            if(flash>0)
            {
                float recoil=Mathf.Sin((1-flash)*Mathf.PI)*flash;
                view.fieldOfView=75+recoil*19;
                left.localPosition+=new Vector3(-.06f,.17f,-.05f)*recoil;
                right.localRotation*=Quaternion.Euler(-57*recoil,0,43*recoil);
            }
            else view.fieldOfView=75;
            seal.gameObject.SetActive(magic>.01f || swing>.01f);
            seal.localPosition=Vector3.Lerp(left.localPosition+new Vector3(.041f,.148f,.13f),
                new Vector3(-.18f,-.032f,.66f),ward);
            seal.localRotation=Quaternion.Euler(0,0,Time.time*149);
            seal.localScale=Vector3.one*(.55f+.45f*Mathf.Max(magic,swing)+ward*1.65f);
        }
    }
}
