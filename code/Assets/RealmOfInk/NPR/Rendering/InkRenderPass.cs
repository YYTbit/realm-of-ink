
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.RenderGraphModule;
using UnityEngine.Rendering.RenderGraphModule.Util;
using UnityEngine.Rendering.Universal;
using RealmOfInk.NPR;

namespace RealmOfInk.NPR.Rendering
{
    public sealed class InkRenderPass : ScriptableRenderPass
    {
        private static readonly int InkTextureId = Shader.PropertyToID("_InkTexture");
        private static readonly int BaseMapId = Shader.PropertyToID("_BaseMap");
        private static readonly int BaseMapSTId = Shader.PropertyToID("_BaseMap_ST");
        private static readonly int SourceColorId = Shader.PropertyToID("_SourceColor");

        private InkRenderSettings settings;
        private Material inkMaterial, compositeMaterial;
        private readonly Dictionary<(Material source, InkProfile profile), Material> rendererMaterials = new();

        public InkRenderPass()
        {
            ConfigureInput(ScriptableRenderPassInput.Depth);
        }

        public void Setup(InkRenderSettings value)
        {
            settings = value;
        }

        private static void CopyMaterial(ref Material runtime, Material source)
        {
            if (runtime == null || runtime.shader != source.shader)
            {
                CoreUtils.Destroy(runtime);
                runtime = CoreUtils.CreateEngineMaterial(source.shader);
            }

            runtime.CopyPropertiesFromMaterial(source);
        }

        private Material GetRendererMaterial(Material source, InkProfile profile)
        {
            var key = (source, profile);

            if (!rendererMaterials.TryGetValue(key, out Material runtime))
            {
                runtime = new Material(inkMaterial)
                {
                    name = "ROI Ink Runtime - " + (source != null ? source.name : "Default"),
                    hideFlags = HideFlags.HideAndDontSave
                };

                rendererMaterials.Add(key, runtime);
            }

            runtime.CopyPropertiesFromMaterial(inkMaterial);

            Texture baseMap = null;
            Vector2 scale = Vector2.one;
            Vector2 offset = Vector2.zero;
            Color sourceColor = Color.white;

            if (source != null)
            {
                if (source.HasProperty("_BaseMap"))
                {
                    baseMap = source.GetTexture("_BaseMap");
                    scale = source.GetTextureScale("_BaseMap");
                    offset = source.GetTextureOffset("_BaseMap");
                }
                else if (source.HasProperty("_MainTex"))
                {
                    baseMap = source.GetTexture("_MainTex");
                    scale = source.GetTextureScale("_MainTex");
                    offset = source.GetTextureOffset("_MainTex");
                }

                if (source.HasProperty("_BaseColor"))
                    sourceColor = source.GetColor("_BaseColor");
                else if (source.HasProperty("_Color"))
                    sourceColor = source.GetColor("_Color");
            }

            runtime.SetTexture(BaseMapId, baseMap != null ? baseMap : Texture2D.whiteTexture);
            runtime.SetVector(BaseMapSTId,
                new Vector4(scale.x, scale.y, offset.x, offset.y));
            runtime.SetColor(SourceColorId, sourceColor);

            if (profile != null)
            {
                runtime.SetColor("_InkLightColor", profile.lightColor);
                runtime.SetColor("_InkMidColor", profile.midColor);
                runtime.SetColor("_InkDarkColor", profile.darkColor);
                runtime.SetFloat("_BaseColorInfluence", profile.originalColorInfluence);
                runtime.SetFloat("_ShadowStrength", profile.shadowStrength);
                runtime.SetFloat("_InkContrast", profile.inkContrast);
                runtime.SetFloat("_OutlineStrength", profile.outlineStrength);
                runtime.SetColor("_OutlineColor", profile.outlineColor);
            }

            return runtime;
        }

        public override void RecordRenderGraph(RenderGraph graph, ContextContainer frameData)
        {
            if (settings == null || settings.inkMaterial == null ||
                settings.compositeMaterial == null || settings.inkTransition <= 0)
                return;

            var resources = frameData.Get<UniversalResourceData>();
            var cameraData = frameData.Get<UniversalCameraData>();

            if (resources.isActiveTargetBackBuffer ||
                !resources.activeColorTexture.IsValid() ||
                !resources.activeDepthTexture.IsValid() ||
                !resources.cameraDepthTexture.IsValid())
                return;

            if (inkMaterial != null && inkMaterial.shader != settings.inkMaterial.shader)
                ClearMaterials();
            CopyMaterial(ref inkMaterial, settings.inkMaterial);
            CopyMaterial(ref compositeMaterial, settings.compositeMaterial);

            inkMaterial.SetFloat("_InkTransition", Mathf.Clamp01(settings.inkTransition));
            inkMaterial.SetVector("_TransitionOrigin", settings.transitionOrigin);
            inkMaterial.SetFloat("_TransitionRadius", settings.transitionRadius);
            inkMaterial.SetFloat("_TransitionFeather", settings.transitionFeather);
            inkMaterial.SetFloat("_OverlayOnly", 1);
            inkMaterial.SetFloat("_ZWrite", 0);

            var renderers = new List<Renderer>();
            var drawMaterials = new List<Material[]>();

            var planes = GeometryUtility.CalculateFrustumPlanes(cameraData.camera);
            int mask = settings.inkLayerMask.value & cameraData.camera.cullingMask;

            foreach (var renderer in Object.FindObjectsByType<Renderer>(
                FindObjectsSortMode.None))
            {
                if (renderer == null || !renderer.enabled ||
                    renderer.forceRenderingOff ||
                    !renderer.gameObject.activeInHierarchy ||
                    (mask & (1 << renderer.gameObject.layer)) == 0 ||
                    !GeometryUtility.TestPlanesAABB(planes, renderer.bounds))
                    continue;

                Mesh mesh = renderer is SkinnedMeshRenderer skin
                    ? skin.sharedMesh
                    : renderer is MeshRenderer
                        ? renderer.GetComponent<MeshFilter>()?.sharedMesh
                        : null;

                if (mesh == null) continue;

                var assignment = renderer.GetComponent<InkProfileAssignment>();
                InkProfile profile = settings.profileLibrary != null
                    ? settings.profileLibrary.GetProfile(
                        assignment != null ? assignment.Profile : null)
                    : null;

                Material[] sourceMaterials = renderer.sharedMaterials;
                Material[] materials = new Material[mesh.subMeshCount];

                for (int i = 0; i < mesh.subMeshCount; i++)
                {
                    Material source = i < sourceMaterials.Length
                        ? sourceMaterials[i]
                        : null;

                    materials[i] = GetRendererMaterial(source, profile);
                }

                renderers.Add(renderer);
                drawMaterials.Add(materials);
            }

            if (renderers.Count == 0) return;

            var desc = graph.GetTextureDesc(resources.activeColorTexture);
            desc.name = "_ROI_InkColor";
            desc.colorFormat =
                UnityEngine.Experimental.Rendering.GraphicsFormat.R8G8B8A8_UNorm;
            desc.clearBuffer = true;
            desc.clearColor = Color.clear;

            var inkTexture = graph.CreateTexture(desc);

            using (var builder = graph.AddRasterRenderPass<InkPassData>(
                "ROI Ink NPR", out var inkData))
            {
                inkData.renderers = renderers.ToArray();
                inkData.materials = drawMaterials.ToArray();

                builder.SetRenderAttachment(inkTexture, 0);
                builder.SetRenderAttachmentDepth(
                    resources.activeDepthTexture, AccessFlags.Read);
                builder.UseTexture(resources.cameraDepthTexture, AccessFlags.Read);
                builder.SetGlobalTextureAfterPass(inkTexture, InkTextureId);

                builder.SetRenderFunc((InkPassData pass, RasterGraphContext context) =>
                {
                    for (int r = 0; r < pass.renderers.Length; r++)
                    {
                        Renderer renderer = pass.renderers[r];
                        if (renderer == null) continue;

                        Material[] materials = pass.materials[r];

                        for (int i = 0; i < materials.Length; i++)
                        {
                            if (materials[i] == null) continue;

                            context.cmd.DrawRenderer(
                                renderer, materials[i], i, 0);
                        }
                    }
                });
            }

            desc = graph.GetTextureDesc(resources.activeColorTexture);
            desc.name = "_ROI_Composite";
            desc.clearBuffer = false;

            var output = graph.CreateTexture(desc);

            using (var builder = graph.AddRasterRenderPass<CompositeData>(
                "ROI Ink Composite", out var compositeData))
            {
                compositeData.source = resources.activeColorTexture;
                compositeData.material = compositeMaterial;

                builder.UseTexture(compositeData.source, AccessFlags.Read);
                builder.UseGlobalTexture(InkTextureId, AccessFlags.Read);
                builder.SetRenderAttachment(output, 0);

                builder.SetRenderFunc((CompositeData pass, RasterGraphContext context) =>
                    Blitter.BlitTexture(
                        context.cmd,
                        pass.source,
                        new Vector4(1, 1, 0, 0),
                        pass.material,
                        0));
            }

            graph.AddCopyPass(
                output,
                resources.activeColorTexture,
                passName: "ROI Composite To Camera");
        }

        public void Dispose()
        {
            CoreUtils.Destroy(inkMaterial);
            CoreUtils.Destroy(compositeMaterial);
            inkMaterial = compositeMaterial = null;

            ClearMaterials();
        }

        private void ClearMaterials()
        {
            foreach (var material in rendererMaterials.Values)
                CoreUtils.Destroy(material);

            rendererMaterials.Clear();
        }

        private sealed class InkPassData
        {
            public Renderer[] renderers;
            public Material[][] materials;
        }

        private sealed class CompositeData
        {
            public TextureHandle source;
            public Material material;
        }
    }
}
