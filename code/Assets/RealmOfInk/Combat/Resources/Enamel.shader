Shader "RealmOfInk/Enamel"
{
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "RenderType"="Opaque" }
        Pass
        {
            Cull Off
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.core/ShaderLibrary/Color.hlsl"
            float4 _StormFlash,_ElementFlare;
            struct V { float4 pos:SV_POSITION; float3 normal:TEXCOORD0; float3 world:TEXCOORD1; float4 color:COLOR; };
            V vert(float3 p:POSITION,float3 n:NORMAL,float4 c:COLOR)
            {
                V o;
                o.world=TransformObjectToWorld(p);
                o.pos=TransformWorldToHClip(o.world);
                o.normal=TransformObjectToWorldNormal(n);
                o.color=c;
                return o;
            }
            half4 frag(V i):SV_Target
            {
                float3 v=normalize(GetCameraPositionWS()-i.world);
                float3 n=normalize(i.normal);
                if(dot(n,v)<0.) n=-n;
                float3 albedo=SRGBToLinear(i.color.rgb);
                float3 l=normalize(float3(-.72,.83,.53));
                float3 h=normalize(v+l);
                float rim=pow(1.-saturate(dot(n,v)),3.);
                float band=smoothstep(.38,.47,reflect(-v,n).y);
                float3 tone=albedo*(.33+.89*saturate(dot(n,l))+.66*band);
                tone+=lerp(albedo,float3(1,.93,.8),.43)*pow(saturate(dot(n,h)),45.)*1.8;
                tone+=rim*lerp(float3(.04,.64,1),float3(1,.38,.1),saturate(n.z+.5));
                tone+=i.color.a*(2.4+.72*sin(i.world.y*6-_Time.y*5))*albedo;
                float3 d=_StormFlash.xyz-i.world;
                tone+=_StormFlash.w*_ElementFlare.rgb*exp(-dot(d,d)*.24);
                return half4(tone,1);
            }
            ENDHLSL
        }
    }
}
