using RealmOfInk.Geometry;
using RealmOfInk.Lighting;
using RealmOfInk.Shadow;
using UnityEngine;

namespace RealmOfInk.Combat.Integration
{
    [DefaultExecutionOrder(200)]
    sealed class CampusExhibit : MonoBehaviour
    {
        BlenderSet set;
        Transform hall;
        Material finish;
        PhongLightController lighting;
        CustomShadowMap shadows;
        GameObject cube,sphere;
        Vector4 study;
        public void Bind(string scene)
        {
            set=new BlenderSet();
            if(scene=="GeometryLab")
            {
                FindFirstObjectByType<GeometryLabSwitcher>().MakeBuilding=parent=>set.Place(parent,"Hall");
                return;
            }
            lighting=FindFirstObjectByType<PhongLightController>();
            shadows=FindFirstObjectByType<CustomShadowMap>();
            cube=GameObject.Find("PhongCube");
            sphere=GameObject.Find("PhongSphere");
            var pivot=new GameObject("Facade").transform;
            pivot.SetParent(transform,false);
            hall=set.Place(pivot,"Hall");
            var renderer=hall.GetComponent<MeshRenderer>();
            var bounds=renderer.bounds;
            hall.localPosition=-new Vector3(bounds.center.x,bounds.min.y,bounds.center.z);
            pivot.localScale=Vector3.one*(5.52f/bounds.size.x);
            pivot.localRotation=Quaternion.Euler(0,-18,0);
            finish=new Material(Shader.Find("RealmOfInk/Phong"));
            finish.SetColor("_BaseColor",Color.white);
            finish.SetColor("_SpecularColor",Color.gray);
            finish.SetFloat("_Paint",1);
            renderer.sharedMaterial=finish;
            if(shadows) shadows.RegisterCaster(renderer);
            Compare(false);
        }

        public void Compare(bool detailed)
        {
            hall.gameObject.SetActive(detailed);
            if(cube) cube.SetActive(!detailed);
            if(sphere) sphere.SetActive(!detailed);
        }

        void LateUpdate()
        {
            if(!lighting) return;
            if(Input.GetKeyDown(KeyCode.Y)) Compare(!hall.gameObject.activeSelf);
            if(shadows && shadows.Source)
            {
                if(Input.GetKeyDown(KeyCode.P)) shadows.FilterRadius=(shadows.FilterRadius+1)%3;
                if(Input.GetKeyDown(KeyCode.O)) shadows.BypassSampling=!shadows.BypassSampling;
                float rate=(Input.GetKey(KeyCode.RightBracket)?1:0)-(Input.GetKey(KeyCode.LeftBracket)?1:0);
                shadows.Bias+=rate*.004f*Time.deltaTime;
            }
            for(int i=0;i<4;i++)
                if(Input.GetKeyDown((KeyCode)((int)KeyCode.Alpha1+i))) study[i]=1-study[i];
            Shader.SetGlobalVector("_Study",study);
        }

        void OnGUI()
        {
            if(!lighting)
            {
                GUI.Box(new Rect(Screen.width-243,12,231,32),"6   /   Huaishi Hall mesh");
                return;
            }
            string model=hall.gameObject.activeSelf?"Hall":"Primitives";
            string mode=study.w>.5f?"Phong":"Blinn-Phong";
            string line=$"Y   {model}       T   {lighting.shadingMode}       4   {mode}";
            line+=$"\n1   Ambient {1-study.x}        2   Diffuse {1-study.y}        3   Specular {1-study.z}";
            if(shadows) line+=$"\nO   Shadow {!shadows.BypassSampling}      P   PCF {1+shadows.FilterRadius*2}      [ ]   Bias {shadows.Bias:F5}";
            GUI.Box(new Rect(shadows?Screen.width-432:12,12,420,shadows?75:56),line);
        }

        void OnDestroy()
        {
            Shader.SetGlobalVector("_Study",Vector4.zero);
            Shader.DisableKeyword("_GOURAUD");
            if(finish) Destroy(finish);
            set?.Dispose();
        }
    }
}
