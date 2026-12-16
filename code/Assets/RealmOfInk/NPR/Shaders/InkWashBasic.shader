
Shader "RealmOfInk/NPR/InkWashBasic"
{
    Properties
    {
        _BaseMap ("Base Map", 2D) = "white" {}
        _BaseColorInfluence ("Base Color Influence", Range(0, 1)) = 0.35
        _SourceColor ("Source Material Color", Color) = (1,1,1,1)
        _PaperTex ("Paper Texture", 2D) = "white" {}
        _PaperScale ("Paper Tiling", Float) = 6.0
        _PaperStrength ("Paper Strength", Range(0, 1)) = 0.18
        _InkDarkColor ("Dark Ink", Color) = (0.13, 0.12, 0.11, 1.0)
        _InkMidColor ("Mid Ink", Color) = (0.52, 0.49, 0.43, 1.0)
        _InkLightColor ("Light Wash", Color) = (0.92, 0.89, 0.82, 1.0)
        _InkContrast ("Ink Contrast", Range(0, 1)) = 0.6
        _DarkInkWeightScale ("Dark Ink Weight", Range(0, 2)) = 0.45
        _OutlineColor ("Outline Ink Color", Color) = (0.035, 0.035, 0.04, 1.0)
        _OutlinePower ("Outline Power", Range(0.5, 8.0)) = 3.2
        _OutlineStrength ("Outline Strength", Range(0, 1)) = 0.60
        _DepthEdgeThreshold ("Depth Edge Threshold", Range(0.0001, 0.02)) = 0.0025
        _DepthEdgeStrength ("Depth Edge Strength", Range(0, 1)) = 0.40
        _MidThreshold ("Mid Step Threshold", Range(0, 1)) = 0.28
        _LightThreshold ("Light Step Threshold", Range(0, 1)) = 0.58
        _StepSoftness ("Step Softness", Range(0.005, 0.15)) = 0.055
        _ShadowStrength ("Custom Shadow Strength", Range(0, 1)) = 0.65
        _InkTransition ("Ink Transition", Range(0, 1)) = 1.0
        [HideInInspector] _OverlayOnly ("Overlay Only", Float) = 0
        [HideInInspector] _ZWrite ("ZWrite", Float) = 1
        _TransitionOrigin ("Transition Origin", Vector) = (0, 0, 0, 0)
        _TransitionRadius ("Transition Radius", Float) = 14.0
        _TransitionFeather ("Transition Feather", Range(0.05, 5.0)) = 1.5
    }

    SubShader
    {
        Tags { "RenderType"="Opaque" "RenderPipeline"="UniversalPipeline" }

        Pass
        {
            Name "UniversalForward"
            Tags { "LightMode"="UniversalForward" }
            ZWrite Off
            ZTest LEqual
            Offset -1, -1

            HLSLPROGRAM
            #pragma target 3.5
            #pragma vertex vert
            #pragma fragment frag

            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/DeclareDepthTexture.hlsl"
            #include "../../Shadow/Shaders/ShadowSampling.hlsl"
            #include "InkTransition.hlsl"

            struct Attributes
            {
                float4 positionOS : POSITION;
                float3 normalOS : NORMAL;
                float2 uv : TEXCOORD0;
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float2 uv : TEXCOORD0;
                float3 normalWS : TEXCOORD1;
                float3 positionWS : TEXCOORD2;
                float4 positionNDC : TEXCOORD3;
            };

            TEXTURE2D(_BaseMap);
            SAMPLER(sampler_BaseMap);
            TEXTURE2D(_PaperTex);
            SAMPLER(sampler_PaperTex);

            CBUFFER_START(UnityPerMaterial)
                float4 _BaseMap_ST;
                float _BaseColorInfluence;
                half4 _SourceColor;
                float _PaperScale;
                float _PaperStrength;
                half4 _InkDarkColor;
                half4 _InkMidColor;
                half4 _InkLightColor;
                float _InkContrast;
                float _DarkInkWeightScale;
                half4 _OutlineColor;
                float _OutlinePower;
                float _OutlineStrength;
                float _DepthEdgeThreshold;
                float _DepthEdgeStrength;
                float _MidThreshold;
                float _LightThreshold;
                float _StepSoftness;
                float _ShadowStrength;
                float _InkTransition;
                float _OverlayOnly;
                float _ZWrite;
                float4 _TransitionOrigin;
                float _TransitionRadius;
                float _TransitionFeather;
            CBUFFER_END

            float SampleLinear01DepthSafe(float2 uv)
            {
                float2 clampedUV = saturate(uv);
                float rawDepth = SampleSceneDepth(clampedUV);
                return Linear01Depth(rawDepth, _ZBufferParams);
            }

            Varyings vert(Attributes IN)
            {
                Varyings OUT;
                VertexPositionInputs posInputs = GetVertexPositionInputs(IN.positionOS.xyz);
                VertexNormalInputs normInputs = GetVertexNormalInputs(IN.normalOS);
                OUT.positionCS = posInputs.positionCS;
                OUT.positionWS = posInputs.positionWS;
                OUT.normalWS = NormalizeNormalPerPixel(normInputs.normalWS);
                OUT.uv = TRANSFORM_TEX(IN.uv, _BaseMap);
                OUT.positionNDC = posInputs.positionNDC;
                return OUT;
            }

            half4 frag(Varyings IN) : SV_Target
            {
                Light mainLight = GetMainLight();
                float3 nWS = normalize(IN.normalWS);
                float3 lWS = normalize(mainLight.direction);
                float3 vWS = normalize(GetWorldSpaceViewDir(IN.positionWS));

                half3 baseTex = SAMPLE_TEXTURE2D(
                    _BaseMap, sampler_BaseMap, IN.uv
                ).rgb;
                half3 sourceColor = baseTex * _SourceColor.rgb;

                float rawShadow = ROI_ShadowVisibility(IN.positionWS, nWS);
                float shadowVis = lerp(1.0, rawShadow, saturate(_ShadowStrength));
                float ndotlDirect = saturate(dot(nWS, lWS));
                float shadeValue = saturate(ndotlDirect * shadowVis);

                // 墨色明暗对比
                float contrast = lerp(1.0, 2.2, saturate(_InkContrast));
                shadeValue = saturate((shadeValue - 0.5) * contrast + 0.5);

                // 连续墨色映射
                float midT = saturate(
                    (shadeValue - _MidThreshold) /
                    max(_LightThreshold - _MidThreshold, 0.001)
                );

                half3 inkColor;

                if (shadeValue < _MidThreshold)
                {
                    float darkT = saturate(
                        shadeValue / max(_MidThreshold, 0.001)
                    );

                    inkColor = lerp(
                        _InkDarkColor.rgb,
                        _InkMidColor.rgb,
                        smoothstep(0.0, 1.0, darkT)
                    );
                }
                else
                {
                    inkColor = lerp(
                        _InkMidColor.rgb,
                        _InkLightColor.rgb,
                        smoothstep(0.0, 1.0, midT)
                    );
                }

                // 墨色权重
                inkColor = lerp(
                    _InkMidColor.rgb,
                    inkColor,
                    saturate(_DarkInkWeightScale)
                );

                // 保留适量原始材质颜色
                inkColor = lerp(
                    inkColor,
                    sourceColor,
                    saturate(_BaseColorInfluence)
                );

                // 视角轮廓
                float rimRaw = pow(
                    1.0 - saturate(dot(nWS, vWS)),
                    _OutlinePower
                );
                float rimMask = smoothstep(0.15, 0.85, rimRaw)
                    * _OutlineStrength;

                // 深度轮廓
                float2 screenUV = IN.positionNDC.xy
                    / max(IN.positionNDC.w, 1e-5);
                float2 texel = ROI_DepthTexel(_ScaledScreenParams.xy);

                float dC = SampleLinear01DepthSafe(screenUV);
                float dL = SampleLinear01DepthSafe(
                    screenUV + float2(-texel.x, 0.0)
                );
                float dR = SampleLinear01DepthSafe(
                    screenUV + float2(texel.x, 0.0)
                );
                float dU = SampleLinear01DepthSafe(
                    screenUV + float2(0.0, texel.y)
                );
                float dD = SampleLinear01DepthSafe(
                    screenUV + float2(0.0, -texel.y)
                );

                float depthDiff = max(
                    max(abs(dC - dL), abs(dC - dR)),
                    max(abs(dC - dU), abs(dC - dD))
                );

                float depthEdge = smoothstep(
                    _DepthEdgeThreshold * 0.5,
                    _DepthEdgeThreshold * 2.0,
                    depthDiff
                ) * _DepthEdgeStrength;

                float edgeMask = saturate(max(rimMask, depthEdge));
                inkColor = lerp(
                    inkColor,
                    _OutlineColor.rgb,
                    (half)edgeMask
                );

                // 宣纸纹理
                half3 paperTex = SAMPLE_TEXTURE2D(
                    _PaperTex,
                    sampler_PaperTex,
                    IN.uv * _PaperScale
                ).rgb;

                half3 paperVariation = paperTex * 2.0h - 1.0h;
                half3 paperFactor = 1.0h
                    + paperVariation * (half)(_PaperStrength * 0.12);

                half3 inkWithPaper = inkColor * paperFactor;

                // 空间扩散过渡
                float distToOrigin = distance(
                    IN.positionWS,
                    _TransitionOrigin.xyz
                );

                float mask = ROI_InkMask(
                    _InkTransition,
                    distToOrigin,
                    _TransitionRadius,
                    _TransitionFeather
                );

                if (_OverlayOnly > 0.5)
                    return half4(inkWithPaper, (half)mask);

                return half4(
                    lerp(sourceColor, inkWithPaper, (half)mask),
                    1.0h
                );
            }
            ENDHLSL
        }
    }
}
