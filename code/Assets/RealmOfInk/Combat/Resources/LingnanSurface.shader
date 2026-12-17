Shader "RealmOfInk/Lingnan"
{
    Properties {
        _Mode("Mode",Float)=0
        _Brick("Brick",2D)="white"{}
        _Rock("Stone",2D)="white"{}
        _Bark("Wood",2D)="white"{}
        _Mark("School",2D)="white"{}
        _SysuEmblem("SYSU Emblem",2D)="white"{}
    }
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "RenderType"="Opaque" }
        UsePass "Universal Render Pipeline/Lit/ShadowCaster"
        Pass
        {
            Cull Off
            HLSLPROGRAM
            #pragma vertex vert
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE
            #pragma multi_compile_fragment _ _SHADOWS_SOFT
            #pragma fragment frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.core/ShaderLibrary/Color.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
            TEXTURE2D(_Brick); SAMPLER(sampler_Brick);
            TEXTURE2D(_Rock); SAMPLER(sampler_Rock);
            TEXTURE2D(_Bark); SAMPLER(sampler_Bark);
            TEXTURE2D(_Mark); SAMPLER(sampler_Mark);
            TEXTURE2D(_SysuEmblem); SAMPLER(sampler_SysuEmblem);
            float _CampusDay,_Mode,_KangyuanPencil,_CampusWash;
            float4 _StormFlash,_ElementFlare;
            struct V {float4 pos:SV_POSITION; float3 world:TEXCOORD0; float3 normal:TEXCOORD1; float4 c:COLOR; float3 obj:TEXCOORD2;};
            V vert(float3 p:POSITION,float3 normal:NORMAL,float4 c:COLOR)
            {
                V o;
                o.obj=p;
                if(abs(c.a*255-7)<.5) p.x+=sin(p.y*1.4+_Time.y*1.7+p.z)*.037;
                o.world=TransformObjectToWorld(p);
                o.pos=TransformWorldToHClip(o.world);
                o.normal=TransformObjectToWorldNormal(normal);
                o.c=c;
                return o;
            }
            float hash(float2 p)
            {
                float3 a=frac(p.xyx*float3(.1031,.11369,.13787));
                a+=dot(a,a.yzx+19.19);
                return frac((a.x+a.y)*a.z);
            }
            half4 frag(V i):SV_Target
            {
                float3 p=i.world;
                if(_Mode==2)
                {
                    float2 uv=float2((-p.z-37.375+2.71)/7.30,(p.y-7.20)/1.14)+.5;
                    clip(SAMPLE_TEXTURE2D(_Mark,sampler_Mark,uv).a-.3);
                    return half4(1.06,.98,.85,1);
                }
                int kind=(int)round(i.c.a*255);
                if(kind==12)
                {
                    float2 badgeUV=(i.obj.xy-float2(0,5.91))/.90+.5;
                    half4 badge=SAMPLE_TEXTURE2D(_SysuEmblem,sampler_SysuEmblem,badgeUV);
                    half3 enamel=lerp(half3(1,1,1),badge.rgb,badge.a);
                    return half4(enamel*lerp(half3(.26,.35,.58),half3(.91,.88,.82),_CampusDay),1);
                }
                float3 a=SRGBToLinear(i.c.rgb);
                float3 v=normalize(GetCameraPositionWS()-p);
                float3 face=normalize(cross(ddy(p),ddx(p)));
                float3 n=(kind==1 || kind==4 || kind==5 || kind==10 || kind==11 || kind==8)?face:normalize(i.normal+1e-6);
                if(dot(n,v)<0) n=-n;
                float2 wall=float2(abs(n.x)>abs(n.z)?p.z:p.x,p.y);
                float2 uv=abs(n.y)>.69?p.xz:wall;
                float day=_CampusDay;
                float hero=_Mode==1;
                if(kind==1)
                {
                    float3 brick=SAMPLE_TEXTURE2D(_Brick,sampler_Brick,uv*.89).rgb;
                    a*=.65+brick*1.43;
                }
                if(kind==11)
                {
                    float grain=dot(SAMPLE_TEXTURE2D(_Rock,sampler_Rock,uv*.83).rgb,float3(.3,.6,.1));
                    a*=.93+.21*grain+.028*sin(uv.y*8.+sin(uv.x*1.4));
                }
                if(kind==5) a*=.72+SAMPLE_TEXTURE2D(_Rock,sampler_Rock,uv*.56).rgb*.82;
                if(kind==6) a*=.46+SAMPLE_TEXTURE2D(_Bark,sampler_Bark,uv*.38).rgb*2.47;
                float3 l=normalize(float3(-.57,.87,-.39));
                float3 h=normalize(v+l);
                float rim=pow(1-saturate(dot(n,v)),3.);
                float spec=pow(saturate(dot(n,h)),kind==2?49.:22.);
                float3 lighting=lerp(float3(.16,.24,.46),float3(.52,.59,.71),day)+
                    lerp(float3(.39,.46,.74),float3(1.22,1.06,.82),day)*saturate(dot(n,l));
                float shadow=MainLightRealtimeShadow(TransformWorldToShadowCoord(p));
                lighting*=lerp(.49,1.,lerp(shadow,1.,saturate((length(GetCameraPositionWS()-p)-37.)/12.))*day+(1.-day));
                if(kind==7 && p.y<.65 && p.z>10.)
                {
                    a*=.53+.34*hash(floor(p.xz*9.))+.2*sin(p.x*1.47+p.z*.33)+.85*smoothstep(.05,.31,p.y);
                    a+=float3(.038,.036,.002);
                }
                float3 tint=lerp(float3(.025,.57,1),float3(1,.032,.22),step(-37.375,p.z));
                float3 rgb=a*(lighting+hero*.36);
                if(kind==2)
                {
                    float horizon=reflect(-v,n).y;
                    rgb+=a*(.18+.36*sin(horizon*12.)+.52*smoothstep(.28,.32,horizon))+float3(1,.79,.53)*(1.4*spec+rim*.49);
                }
                if(kind==3) rgb=a*lerp(2.5,1.12,day);
                if(kind==4)
                {
                    float2 tile=frac(wall*float2(.78,1.06));
                    float strength=step(.56,hash(floor(wall*float2(.78,1.06))));
                    rgb+=lerp(float3(.98,.49,.15)*strength*.67,float3(.12,.32,.46)*(.73+rim),day);
                    rgb+=rim*.22+.12*pow(abs(sin(wall.y*2.+wall.x*.137)),10.);
                }
                if(kind==7) rgb+=a*(.19+rim*.57)*saturate(.11*p.y);
                if(kind==8)
                {
                    float w=sin(p.x*6.+p.z*12.+_Time.y)*.17+sin(p.z*16.-_Time.y*.72+p.x)*.09;
                    rgb=lerp(float3(.018,.152,.16),float3(.49,.8,.73),saturate(rim+.1+w*.43));
                    rgb+=smoothstep(.2,.27,w)*.31;
                }
                if(kind==9) rgb*=.91+.12*sin((i.obj.y+i.obj.x)*678.);
                if(kind==10)
                {
                    float2 q=wall*float2(1.54,1.12);
                    float2 cell=step(.42,frac(q));
                    rgb+=lerp(float3(.06,.37,.7),float3(.93,.52,.21),hash(floor(q*.11)))*step(.65,hash(floor(q)))*cell.x*cell.y;
                }
                if(kind==7 && p.y>4. && p.z>9. && _CampusWash>0.)
                {
                    float cluster=sin(p.x*.82+p.z*.35)+sin(p.y*1.08-p.z*.44);
                    rgb=lerp(rgb,float3(.89,.029,.008),_CampusWash*smoothstep(.27,1.2,cluster));
                }
                float3 flash=_StormFlash.xyz-p;
                rgb+=_StormFlash.w*_ElementFlare.rgb*exp(-.29*length(flash));
                rgb+=tint*rim*(1-day)*.14;
                if(!hero)
                {
                    float dist=distance(GetCameraPositionWS(),p);
                    rgb*=.78+.22*smoothstep(0.,1.5,p.y);
                    rgb=lerp(rgb,lerp(float3(.064,.045,.155),float3(.82,.84,.75),day),smoothstep(24.,116.,dist)*.72);
                    if(day<.5 && dist>3.)
                    {
                        float2 rain=float2(atan2(v.x,v.z)*199.+v.y*10.,v.y*8.+_Time.y*8.);
                        rgb+=float3(.18,.53,.74)*step(.91,hash(floor(rain)))*step(.951,frac(rain.x))*step(.66,frac(rain.y));
                    }
                }
                if(_KangyuanPencil>.5) rgb=lerp(rgb,float3(.95,.81,.66),.17)*(1-.52*saturate(length(fwidth(n))*2.5))*(.89+.11*sin(i.pos.x+i.pos.y*.72));
                return half4(max(0,rgb),1);
            }
            ENDHLSL
        }
    }
}
