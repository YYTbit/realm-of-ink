using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace RealmOfInk.Lighting.Editor
{
    // Renders the LightingLab scene under several light directions offscreen and
    // writes PNG evidence that the dynamic light source actually drives the
    // highlight. Only _LightDir changes between shots (view, ambient and light
    // colour are fixed), so the moving highlight demonstrates the runtime light
    // adjustment in PhongLightController. Run headless via:
    //   Unity -batchmode -projectPath <code> -executeMethod
    //   RealmOfInk.Lighting.Editor.LightingDynamicScreenshot.Capture -quit
    public static class LightingDynamicScreenshot
    {
        private const string ScenePath = "Assets/RealmOfInk/Scenes/LightingLab.unity";

        public static void Capture()
        {
            if (!File.Exists(ScenePath))
                LightingLabBuilder.Create();

            EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);

            Camera cam = Camera.main;
            if (cam == null)
            {
                GameObject go = new GameObject("Main Camera");
                go.tag = "MainCamera";
                cam = go.AddComponent<Camera>();
                cam.clearFlags = CameraClearFlags.SolidColor;
                cam.backgroundColor = new Color(0.08f, 0.08f, 0.10f);
                cam.transform.position = new Vector3(0f, 2.2f, -5f);
                cam.transform.LookAt(new Vector3(0f, 1f, 0f));
                go.AddComponent<AudioListener>();
            }

            // Match PhongLightController defaults; only the light direction varies
            // between shots so the highlight is the sole moving part.
            Shader.SetGlobalColor("_LightColor", Color.white * 1.2f);
            Shader.SetGlobalColor("_AmbientColor", new Color(0.16f, 0.16f, 0.18f, 1f));

            string repoRoot = Path.GetFullPath(Path.Combine(Application.dataPath, "..", ".."));
            string outDir = Path.Combine(repoRoot, "demo", "lighting");
            Directory.CreateDirectory(outDir);

            Shader.DisableKeyword("_GOURAUD"); // per-pixel Phong shading

            // Three clearly distinct directions so the light's effect on the scene
            // is unmistakable: lit from the front (camera side), backlit (camera
            // side in shadow), and overhead.
            Render(cam, outDir, "dynamic_light_front", new Vector3(0f, 0.35f, 1f));
            Render(cam, outDir, "dynamic_light_back", new Vector3(0f, 0.35f, -1f));
            Render(cam, outDir, "dynamic_light_top", new Vector3(0f, 1f, 0.1f));

            Debug.Log("Lighting dynamic-light screenshots written to " + outDir);
        }

        private static void Render(Camera cam, string outDir, string name, Vector3 lightDir)
        {
            lightDir = lightDir.normalized;
            Shader.SetGlobalVector("_LightDir", new Vector4(lightDir.x, lightDir.y, lightDir.z, 0f));

            const int w = 1920;
            const int h = 1080;
            float oldAspect = cam.aspect;
            cam.aspect = (float)w / h;

            RenderTexture rt = new RenderTexture(w, h, 24, RenderTextureFormat.ARGB32);
            cam.targetTexture = rt;
            cam.Render();
            RenderTexture.active = rt;

            Texture2D tex = new Texture2D(w, h, TextureFormat.RGBA32, false);
            tex.ReadPixels(new Rect(0, 0, w, h), 0, 0);
            tex.Apply();
            File.WriteAllBytes(Path.Combine(outDir, name + ".png"), tex.EncodeToPNG());

            cam.targetTexture = null;
            RenderTexture.active = null;
            cam.aspect = oldAspect;
            Object.DestroyImmediate(tex);
            rt.Release();
            Object.DestroyImmediate(rt);
        }
    }
}
