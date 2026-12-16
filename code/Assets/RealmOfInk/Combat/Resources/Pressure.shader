Shader "RealmOfInk/Pressure"
{
    Properties { _Tint("Tint",Color)=(1,.3,.1,1) }
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "Queue"="Transparent+10" "RenderType"="Transparent" }
        Pass
        {
            Blend One One
            Cull Off ZWrite Off
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            CBUFFER_START(UnityPerMaterial)
            float4 _Tint;
            CBUFFER_END
            struct V { float4 p:SV_POSITION; float3 radiance:TEXCOORD0; };
            V vert(float3 p:POSITION,float4 c:COLOR)
            {
                V o;
                o.p=TransformObjectToHClip(p);
                o.radiance=lerp(_Tint.rgb*.65,_Tint.rgb+float3(1,.86,.6),c.b*c.b)*_Tint.a;
                return o;
            }
            half4 frag(V i):SV_Target { return half4(i.radiance,0); }
            ENDHLSL
        }
    }
}
