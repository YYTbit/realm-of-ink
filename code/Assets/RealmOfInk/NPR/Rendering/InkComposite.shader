Shader "RealmOfInk/InkComposite"
{
    SubShader
    {
        Tags { "RenderPipeline" = "UniversalPipeline" }
        Pass
        {
            Name "InkComposite"
            ZWrite Off
            ZTest Always
            Cull Off
            Blend Off
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.core/Runtime/Utilities/Blit.hlsl"
            #include "../Shaders/InkTransition.hlsl"
            // RenderGraph owns this texture, outside the material property sheet.
            TEXTURE2D_X(_InkTexture);
            float _CampusWash;
            float Grain(float2 p)
            {
                float3 a=frac(p.xyx*float3(.1031,.11369,.13787));
                a+=dot(a,a.yzx+19.19);
                return frac((a.x+a.y)*a.z);
            }
            float Bleed(float2 p)
            {
                float2 b=floor(p),t=smoothstep(0.,1.,frac(p));
                return lerp(lerp(Grain(b),Grain(b+float2(1,0)),t.x),lerp(Grain(b+float2(0,1)),Grain(b+1.),t.x),t.y);
            }
            float Luma(float2 p)
            {
                float3 color=SAMPLE_TEXTURE2D_X(_BlitTexture,sampler_LinearClamp,p).rgb;
                return dot(color,float3(.26,.62,.12));
            }
            half4 Frag(Varyings input) : SV_Target
            {
                UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(input);
                half4 reality = SAMPLE_TEXTURE2D_X(_BlitTexture, sampler_LinearClamp, input.texcoord);
                half4 ink = SAMPLE_TEXTURE2D_X(_InkTexture, sampler_LinearClamp, input.texcoord);
                if(_CampusWash<=0.) return ROI_InkComposite(reality,ink);
                float2 uv=input.texcoord;
                float2 texel=_BlitTexture_TexelSize.xy;
                float2 pos=input.positionCS.xy;
                float grain=Grain(floor(pos));
                float pool=Bleed(pos*.037)*.5+Bleed(pos*.12)*.32+Bleed(pos*.39)*.18;
                float fiber=Bleed(pos*float2(.09,.78));
                float2 q=uv+texel*(float2(pool,grain)-.5)*2.6;
                float2 dx=float2(texel.x*1.38,0),dy=float2(0,texel.y*1.38);
                float l=Luma(q-dx),r=Luma(q+dx),t=Luma(q-dy),b=Luma(q+dy);
                float tone=.25*(l+r+t+b);
                float contour=saturate(length(float2(l-r,t-b))*1.65/(.4+tone));
                float wash=pow(saturate(tone*1.59),.49);
                wash=lerp(wash,sqrt(saturate(ink.r)),ink.a*.29);
                wash=lerp(wash,smoothstep(.25,.81,wash),.21);
                float paper=saturate(.19+.81*wash-contour*.36+(pool-.5)*.17+(grain-.5)*.093+(fiber-.5)*.053);
                float3 pigment=lerp(float3(.006,.005,.005),float3(1.22,1.09,.91),paper*paper);
                float saturation=max(reality.r,max(reality.g,reality.b))-min(reality.r,min(reality.g,reality.b));
                float3 mineral=lerp(float3(.14,.31,.42),float3(.16,.43,.29),smoothstep(-.08,.1,reality.g-reality.b));
                mineral=lerp(mineral,float3(.59,.205,.081),smoothstep(.0,.12,reality.r-reality.g));
                float chroma=saturation/max(.045,max(reality.r,max(reality.g,reality.b)));
                float colorWeight=smoothstep(.08,.63,chroma)*(.63+.19*pool);
                mineral=lerp(mineral,reality.rgb/max(.10,tone)*.34,.52);
                pigment=lerp(pigment,lerp(mineral*(.31+paper),pigment,pow(paper,5.)),colorWeight);
                float red=smoothstep(.105,.42,reality.r-max(reality.g,reality.b)*1.9);
                pigment=lerp(pigment,float3(.62,.035,.012)*(.5+paper),red*.95);
                float spread=smoothstep(.0,.33,_CampusWash*1.19-length(uv-.5)*.94+(pool-.5)*.22);
                return half4(lerp(reality.rgb,pigment,spread),reality.a);
            }
            ENDHLSL
        }
    }
}
