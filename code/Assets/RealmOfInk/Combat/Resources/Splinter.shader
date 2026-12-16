Shader "RealmOfInk/Passage"
{
    Properties { _Plate ("Captured sky",2D)="white"{} _Age ("Time",Float)=0 _Scroll ("Scroll",Float)=0 }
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
            float _Age,_Scroll;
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
                float2 xy=_Scroll>.5?p.xy:centre+flight+part*(1.+t);
                o.pos=float4((xy*2.-1.)*float2(1,_ProjectionParams.x),.5,1);
                o.uv=p.xy;
                o.bary=bary;
                o.flight=t;
                return o;
            }
            float seed(float2 p)
            {
                float3 q=frac(p.xyx*float3(.1031,.11369,.13787));
                q+=dot(q,q.yzx+19.19);
                return frac((q.x+q.y)*q.z);
            }
            float wash(float2 p)
            {
                float2 a=floor(p), b=smoothstep(0.,1.,frac(p));
                return lerp(lerp(seed(a),seed(a+float2(1,0)),b.x),lerp(seed(a+float2(0,1)),seed(a+1.),b.x),b.y);
            }
            float ink(float2 uv)
            {
                return dot(SAMPLE_TEXTURE2D(_Plate,sampler_Plate,uv).rgb,float3(.22,.66,.12));
            }
            half4 frag(V i):SV_Target
            {
                float3 image=SAMPLE_TEXTURE2D(_Plate,sampler_Plate,i.uv).rgb;
                if(_Scroll<.5)
                {
                    float3 dist=i.bary.rgb/max(fwidth(i.bary.rgb),.0001);
                    float rim=1.-smoothstep(.15,1.25,min(dist.x,min(dist.y,dist.z)));
                    float t=i.flight;
                    float3 metal=lerp(float3(.04,.85,1.),float3(1.,.58,.09),step(.7,i.bary.a));
                    image+=metal*smoothstep(.0,.045,t)*(rim*2.5+.25*pow(abs(sin(t*13.)),8.));
                    return half4(image,1.-smoothstep(.45,.76,t));
                }
                float2 p=i.uv*float2(1.6,1.);
                float cloud=wash(p*7.)*.58+wash(p*22.)*.25+wash(p*56.)*.17;
                float grain=seed(floor(i.pos.xy));
                float2 uv=i.uv+(.0015*(grain-.5)+.005*(cloud-.5));
                float2 h=float2(_Plate_TexelSize.x,0)*1.7;
                float2 v=float2(0,_Plate_TexelSize.y)*1.7;
                float l=ink(uv-h),r=ink(uv+h),u=ink(uv+v),b=ink(uv-v);
                float tone=.25*(l+r+u+b);
                float edge=saturate(length(float2(l-r,u-b))*2.75);
                float pool=smoothstep(.01,.58,tone+.24*(cloud-.4));
                float paper=saturate(.16+pool*.83-edge*.65+(grain-.5)*.067);
                float3 pigment=lerp(float3(.009,.017,.021),float3(.97,.87,.68),paper*paper);
                float cinnabar=smoothstep(.13,.48,image.r-max(image.g,image.b));
                pigment=lerp(pigment,float3(.57,.044,.015),cinnabar*.55);
                float radius=length(p-float2(.8,.5))+.32*cloud;
                float spread=smoothstep(radius,radius+.12,_Age*1.17);
                return half4(pigment,spread);
            }
            ENDHLSL
        }
    }
}
