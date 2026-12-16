Shader "RealmOfInk/Ink wave"
{
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "Queue"="Transparent" "RenderType"="Transparent" }
        Pass
        {
            Blend One OneMinusSrcAlpha
            ZWrite Off
            Cull Off
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            struct Varying { float4 position:SV_POSITION; float2 uv:TEXCOORD0; };
            Varying vert(float3 p:POSITION,float2 uv:TEXCOORD0)
            {
                Varying o;
                o.position=TransformObjectToHClip(p);
                o.uv=uv;
                return o;
            }
            half4 frag(Varying i):SV_Target
            {
                float d=i.uv.y;
                float s=i.uv.x;
                float phase=s*14.-_Time.y*6.;
                if(d>1.5)
                {
                    float x=d-3.;
                    float fiber=.5+.5*sin(46.*x+2.*sin(phase)+.46*sin(phase*3.));
                    float edge=abs(x)+.11*fiber+.084*sin(phase*2.+x*10.)+.051*sin(phase*7.);
                    float coverage=1.-smoothstep(.86,1.,edge);
                    float dry=smoothstep(.82,.97,fiber)*smoothstep(.28,.79,abs(x));
                    coverage*=1.-dry*.85;
                    float gilt=1.-smoothstep(.0,.077,abs(x-.75-.057*sin(phase)));
                    float3 ink=lerp(float3(.0003,.0004,.0007),float3(.046,.055,.069),fiber*pow(abs(x),3.));
                    ink+=float3(2.7,1.6,.56)*(gilt+.44*smoothstep(.84,.94,edge));
                    return half4(ink*coverage,coverage);
                }
                float ripple=.52+.26*sin(phase+d*4.)+.22*sin(phase*3.7-d*14.);
                float a=pow(saturate(1-d),.8)*saturate(ripple+.12);
                float3 color=lerp(float3(.08,.083,.09),float3(.001,.001,.003),1-d);
                return half4(color*a,a*.88);
            }
            ENDHLSL
        }
    }
}
