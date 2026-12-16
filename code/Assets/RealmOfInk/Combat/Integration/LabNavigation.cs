using UnityEngine;
using UnityEngine.SceneManagement;

namespace RealmOfInk.Combat.Integration
{
    public sealed class LabNavigation : MonoBehaviour
    {
        public static void Open(string scene)
        {
            var nav=new GameObject("Lab navigation").AddComponent<LabNavigation>();
            DontDestroyOnLoad(nav.gameObject);
            nav.Go(scene);
        }

        bool loading;
        float ink=1;
        RealmOfInk.Shared.IWorldVisual visual;
        internal static string Requested()
        {
            if(Input.GetKeyDown(KeyCode.F3)) return "SpaceLab";
            if(Input.GetKeyDown(KeyCode.F4)) return "LightingShadowLab";
            if(Input.GetKeyDown(KeyCode.F5)) return "GeometryLab";
            if(Input.GetKeyDown(KeyCode.F7)) return "InkLab";
            if(Input.GetKeyDown(KeyCode.F9)) return "CombatLab";
            if(Input.GetKeyDown(KeyCode.F10)) return "LightingLab";
            if(Input.GetKeyDown(KeyCode.F11)) return "MainGame";
            return null;
        }
        internal void Go(string scene)
        {
            if(loading) return;
            loading=true;
            visual=null;
            Cursor.lockState=CursorLockMode.None;
            Cursor.visible=true;
            SceneManager.LoadSceneAsync(scene).completed+=_=>{
                loading=false;
                if(scene=="GeometryLab" || scene=="LightingShadowLab" || scene=="LightingLab")
                    new GameObject("Campus mesh comparison").AddComponent<CampusExhibit>().Bind(scene);
                if(scene=="InkLab")
                    foreach(var root in SceneManager.GetActiveScene().GetRootGameObjects())
                        if(root.GetComponent<RealmOfInk.Shared.IWorldVisual>() is { } v) visual=v;
                if(scene=="CombatJourney") Destroy(gameObject);
            };
        }

        void Update()
        {
            if(Input.GetKeyDown(KeyCode.F1)) Go("CombatJourney");
            else if(Requested() is string scene) Go(scene);
        }

        void LateUpdate()
        {
            if(!loading && visual!=null)
                visual.SetTransition(new RealmOfInk.Shared.WorldTransition{
                    From=RealmOfInk.Shared.WorldKind.Reality,Target=RealmOfInk.Shared.WorldKind.Ink,
                    Progress=ink,Origin=Vector3.zero});
        }

        void OnGUI()
        {
            if(!loading && visual!=null)
            {
                GUI.Box(new Rect(18,18,300,74),"04    Texture mapping   /   Ink wash");
                ink=GUI.HorizontalSlider(new Rect(35,58,266,28),ink,0,1);
            }
            if(!loading && GUI.Button(new Rect(Screen.width-194,Screen.height-42,178,32),"F1   /   Realm of Ink"))
                Go("CombatJourney");
        }
    }
}
