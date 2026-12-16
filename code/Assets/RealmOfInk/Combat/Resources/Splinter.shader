Shader "RealmOfInk/Passage"
{
    Properties { _Plate ("Captured sky",2D)="white"{} _Age ("Time",Float)=0 }
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "Queue"="Transparent+480" "RenderType"="Transparent" }
        Pass
        {
            Cull Off ZWrite Off ZTest Always
            Blend SrcAlpha OneMinusSrcAlpha
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            TEXTURE2D(_Plate); SAMPLER(sampler_Plate);
            float4 _Plate_TexelSize;
            float _Age;
            struct V { float4 pos:SV_POSITION; float2 uv:TEXCOORD0; float4 bary:COLOR; float flight:TEXCOORD1; };
            V vert(float3 p:POSITION,float2 centre:TEXCOORD0,float4 bary:COLOR)
            {
                V o;
                float2 d=centre-.5;
                float t=max(0.,_Age-length(d)*.7-bary.a*.16);
                float2 part=p.xy-centre;
                float a=t*(bary.a-.52)*18.;
                part.x*=cos(t*(4.+bary.a*9.));
                part=mul(float2x2(cos(a),sin(a),-sin(a),cos(a)),part);
                float2 flight=d*t*(.6+2.*bary.a)+float2(sin(123.*bary.a)*t*.27,t*(.44-1.68*t));
                float2 xy=centre+flight+part*(1.+t);
                o.pos=float4((xy*2.-1.)*float2(1,_ProjectionParams.x),.5,1);
                o.uv=p.xy;
                o.bary=bary;
                o.flight=t;
                return o;
            }
            half4 frag(V i):SV_Target
            {
                float3 image=SAMPLE_TEXTURE2D(_Plate,sampler_Plate,i.uv).rgb;
                float3 dist=i.bary.rgb/max(fwidth(i.bary.rgb),.0001);
                float rim=1.-smoothstep(.15,1.25,min(dist.x,min(dist.y,dist.z)));
                float t=i.flight;
                float3 metal=lerp(float3(.04,.85,1.),float3(1.,.58,.09),step(.7,i.bary.a));
                image+=metal*smoothstep(.0,.045,t)*(rim*2.5+.25*pow(abs(sin(t*13.)),8.));
                return half4(image,1.-smoothstep(.45,.76,t));
            }
            ENDHLSL
        }
    }
}
