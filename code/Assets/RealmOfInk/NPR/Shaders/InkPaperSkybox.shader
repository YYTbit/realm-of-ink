
Shader "RealmOfInk/NPR/InkPaperSkybox"
{
    Properties
    {
        _PaperColor ("Paper Color", Color) = (0.914, 0.875, 0.788, 1)
        _InkColor ("Ink Color", Color) = (0.839, 0.796, 0.710, 1)
        _CloudColor ("Cloud Ink Color", Color) = (0.56, 0.53, 0.48, 1)
        _PaperScale ("Paper Scale", Float) = 180
        _PaperStrength ("Paper Strength", Range(0, 1)) = 0.12
        _CloudScale ("Cloud Scale", Float) = 5
        _CloudStrength ("Cloud Strength", Range(0, 1)) = 0.16
    }

    SubShader
    {
        Tags
        {
            "Queue"="Background"
            "RenderType"="Background"
            "PreviewType"="Skybox"
        }

        Pass
        {
            ZWrite Off
            Cull Off

            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag

            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            struct Attributes
            {
                float3 positionOS : POSITION;
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float3 direction : TEXCOORD0;
            };

            CBUFFER_START(UnityPerMaterial)
                half4 _PaperColor;
                half4 _InkColor;
                half4 _CloudColor;
                float _PaperScale;
                float _PaperStrength;
                float _CloudScale;
                float _CloudStrength;
            CBUFFER_END

            float Hash21(float2 p)
            {
                p = frac(p * float2(123.34, 456.21));
                p += dot(p, p + 45.32);
                return frac(p.x * p.y);
            }

            float Noise(float2 p)
            {
                float2 i = floor(p);
                float2 f = frac(p);

                f = f * f * (3.0 - 2.0 * f);

                float a = Hash21(i);
                float b = Hash21(i + float2(1, 0));
                float c = Hash21(i + float2(0, 1));
                float d = Hash21(i + float2(1, 1));

                return lerp(
                    lerp(a, b, f.x),
                    lerp(c, d, f.x),
                    f.y
                );
            }

            float FBM(float2 p)
            {
                float value = 0;
                float amplitude = 0.5;

                for (int i = 0; i < 4; i++)
                {
                    value += Noise(p) * amplitude;
                    p *= 2.0;
                    amplitude *= 0.5;
                }

                return value;
            }

            Varyings vert(Attributes IN)
            {
                Varyings OUT;
                OUT.positionCS = TransformObjectToHClip(IN.positionOS);
                OUT.direction = IN.positionOS;
                return OUT;
            }

            half4 frag(Varyings IN) : SV_Target
            {
                float3 dir = normalize(IN.direction);

                float2 uv = float2(
                    atan2(dir.x, dir.z) * 0.15915494 + 0.5,
                    asin(clamp(dir.y, -1.0, 1.0)) * 0.31830989 + 0.5
                );

                // 宣纸颗粒
                float paperNoise = Noise(uv * _PaperScale);
                float paperGrain = (paperNoise - 0.5) * _PaperStrength;

                // 大尺度纸张墨色变化
                float paperVariation = FBM(uv * 12.0);
                half3 baseColor = lerp(
                    _InkColor.rgb,
                    _PaperColor.rgb,
                    0.75 + paperVariation * 0.25
                );

                // 淡墨云雾
                float cloudNoise = FBM(uv * _CloudScale);
                float cloudMask = smoothstep(0.48, 0.76, cloudNoise);

                float horizonMask = 1.0 - smoothstep(
                    0.05,
                    0.8,
                    abs(dir.y)
                );

                float cloud = cloudMask * horizonMask * _CloudStrength;

                half3 color = lerp(
                    baseColor,
                    _CloudColor.rgb,
                    cloud
                );

                color += paperGrain;

                return half4(saturate(color), 1.0);
            }
            ENDHLSL
        }
    }

    Fallback Off
}
