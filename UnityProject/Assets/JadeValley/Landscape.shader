Shader "JadePreview/Landscape" {
 Properties {
    _MainTex ("Pigment", 2D) = "white" {}
    _Gravel ("Trail",2D)="white" {}
    _Verge ("Verge",2D)="white" {}
    _Kind ("Surface family",Float) = 0
 }
 SubShader {
 Tags {"RenderType"="Opaque" "Queue"="Geometry"}
 Cull Off
 Pass {
 Tags { "LightMode"="ForwardBase" }
 CGPROGRAM
 #pragma vertex vert
 #pragma fragment frag
 #pragma target 3.0
 #pragma multi_compile_fwdbase nolightmap nodirlightmap nodynlightmap novertexlight
 #pragma multi_compile_instancing
 #include "UnityCG.cginc"
 #include "Lighting.cginc"
 #include "AutoLight.cginc"
 sampler2D _MainTex, _Gravel, _Verge;
 float _Kind;
 struct InputData {
    float4 vertex:POSITION;
    float3 normal:NORMAL;
    float2 uv:TEXCOORD0;
    float4 color:COLOR;
    UNITY_VERTEX_INPUT_INSTANCE_ID
 };
 struct V {
    float4 pos:SV_POSITION;
    float3 worldPos:TEXCOORD0;
    float3 n:TEXCOORD1;
    float2 uv:TEXCOORD2;
    float4 col:COLOR;
    SHADOW_COORDS(3)
 };
 float hash(float2 p) {
    float3 p3=frac(p.xyx*float3(.1031,.1030,.0973));
    p3+=dot(p3,p3.yzx+33.33); return frac((p3.x+p3.y)*p3.z);
 }
 float valueNoise(float2 p) {
    float2 i=floor(p),f=frac(p); f=f*f*(3-2*f);
    return lerp(lerp(hash(i),hash(i+float2(1,0)),f.x),lerp(hash(i+float2(0,1)),hash(i+1),f.x),f.y);
 }
 V vert(InputData v){
    UNITY_SETUP_INSTANCE_ID(v);
    V o;
    float3 p=mul(unity_ObjectToWorld,v.vertex).xyz;
    if (_Kind==2 || _Kind==3) {
        float phase=dot(p.xz,float2(1.32,.73)) + _Time.y*2.15;
        float wave=sin(phase)+.52*sin(2.19*p.z-_Time.y*3.1);
        float gust=.5+.5*sin(dot(p.xz,float2(.49,.27))-_Time.y*1.62);
        p.xz+=(wave*float2(-.046,.015)+gust*float2(-.088,.024))*v.color.a;
    }
    o.pos=UnityWorldToClipPos(p);
    o.worldPos=p; o.n=UnityObjectToWorldNormal(v.normal);o.uv=v.uv;o.col=v.color;
    TRANSFER_SHADOW(o)
    return o;
 }
 float4 frag(V i):SV_Target {
    float3 p=i.worldPos;
    float3 eye=_WorldSpaceCameraPos-p;
    float dist=length(eye);
    float3 Vdir=eye/max(.001,dist);
    float3 n=normalize(i.n+float3(.00001,0,0));
    float3 L=normalize(_WorldSpaceLightPos0.xyz);
    float3 pigment=tex2D(_MainTex,i.uv).rgb*i.col.rgb;
    float2 q=p.xz+.61*p.y;
    float broad=valueNoise(q*.32);
    float grain=.6*valueNoise(q*1.83)+.4*valueNoise(q*8.7);
    if(_Kind==1) pigment*=.55+.66*broad+.32*grain;
    if(_Kind==4) {
        float h=broad*.66+grain*.34;
        pigment=lerp(float3(.057,.155,.034),float3(.378,.548,.084),smoothstep(.19,.86,h));
    }
    // Meadow colours are baked into the walkable mesh. Use them as a path mask.
    if (_Kind==10) {
        float2 uv=p.xz*.5;
        float3 sod=tex2D(_MainTex,uv).rgb;
        float3 dirt=tex2D(_Gravel,uv*1.34).rgb;
        float3 verge=tex2D(_Verge,uv*.81).rgb;
        float path=smoothstep(.78,1.13,i.col.r/max(.01,i.col.g)+.17*(grain-.5));
        float3 grass=i.col.rgb*(.62+1.75*sod.g);
        float3 road=i.col.rgb*(.37+2.1*dirt.rgb);
        pigment=lerp(grass,road,path);
        pigment=lerp(pigment,verge*float3(1.22,1.2,.86),.52*4*path*(1-path));
        pigment*=.77+.32*broad+.18*grain;
    }
    if (_Kind==11) {
        // World projection keeps the scale consistent across separate terrace meshes.
        float3 w=pow(abs(n),4); w/=max(.001,w.x+w.y+w.z);
        float2 face=float2(dot(w.zx,p.xz),p.y);
        float3 grit=tex2D(_MainTex,p.xz*.48).rgb*w.y+
            tex2D(_MainTex,p.zy*float2(.24,.46)).rgb*w.x+
            tex2D(_MainTex,p.xy*float2(.24,.46)).rgb*w.z;
        float seams=valueNoise(float2(face.x*.67,p.y*5+.79*broad));
        float moss=smoothstep(.54,.78,broad*.43+grain*.37+.22*n.y);
        pigment=i.col.rgb*(.05+.37*seams+1.69*grit.r+.33*grain);
        pigment=lerp(pigment,float3(.118,.209,.031)*(.58+grain),moss*.86);
    }
    if (_Kind==12 || _Kind==13) {
        float3 base=tex2D(_MainTex,i.uv).rgb;
        float moss=smoothstep(.34,.72,n.y*.69+.52*broad+.36*grain-.33);
        float band=valueNoise(float2((p.x+p.z)*.5,p.y*2.1+.7*broad));
        float fracture=valueNoise(float2(q.x*4.2,p.y*6.3+grain*2));
        float3 rock=base*float3(1.07,1.05,.99)*(.31+.57*grain+.37*band+.26*fracture);
        if(_Kind==13){
            float stone=smoothstep(.015,.33,base.b);
            rock=lerp(float3(.061,.149,.077),float3(.193,.219,.234),stone)*(.46+.6*broad+.25*grain+.16*band);
        }
        pigment=lerp(rock,float3(.125,.23,.037)*(.48+grain),moss*.64);
        pigment*=lerp(float3(.42,.62,.67),1,smoothstep(-7.65,-6.65,p.y));
    }
    if (_Kind==14) pigment*=.7+1.21*tex2D(_MainTex,p.xz*.28).g;
    float diffuse=saturate((dot(n,L)+.18)/1.17);
    float ao=lerp(.76,1.0,saturate(n.y*.6+.5));
    float shadow=SHADOW_ATTENUATION(i);
    float3 ambient=lerp(float3(.24,.31,.385),float3(.51,.635,.77),saturate(.5+.56*n.y));
    float3 lit=pigment*(ambient*ao+_LightColor0.rgb*.89*diffuse*lerp(.08,1,shadow));
    if(_Kind==2 || _Kind==3) lit=lit*.82+pigment*.20;
    if(_Kind==2){
        float gust=.5+.5*sin(dot(p.xz,float2(.49,.27))-_Time.y*1.62);
        float tip=saturate(i.col.a);
        lit*=lerp(float3(.70,.84,.82),float3(1.05,1.02,.94),tip);
        lit+=float3(.096,.118,.024)*tip*gust*shadow;
    }
    if(_Kind==5) {
        float t=_Time.y;
        float foam=valueNoise(float2(p.x*1.34+t*.37,p.z*3.8)+grain*2);
        float flecks=valueNoise(p.xz*float2(4.3,11.0)-t*.62);
        lit=lerp(float3(.007,.23,.32),float3(.026,.73,.64),broad*.73+foam*.27);
        lit*=.72+.28*shadow;
        lit+=smoothstep(.72,.93,foam*.68+flecks*.32)*float3(.54,1,1.09);
        lit+=pow(1-saturate(Vdir.y),4)*float3(.17,.32,.34);
    }
    if(_Kind==6) {
        float streak=valueNoise(float2((p.x+p.z*.18)*8,p.y*1.35+_Time.y*5));
        lit=lerp(float3(.035,.47,.70),float3(1.02,1.27,1.31),streak);
    }
    if(_Kind==7) lit=pigment*1.33;
    if(_Kind==8) lit=float3(.05,.96,1.0)*(2.68+.48*sin(3.4*_Time.y+p.y*1.5));
    if(_Kind==9) lit+=pigment*.17+float3(.46,.26,.081)*pow(1-saturate(abs(dot(n,Vdir))),3)*saturate(-n.x+.1);
    float nearGlow=exp(-.18*distance(p,float3(13.5,8.4,76)));
    lit+=nearGlow*float3(.012,.52,.64);
    float mist=pow(saturate(dist*.00605),4.3)*.91;
    float cloud=valueNoise(p.xz*.14+float2(p.y*.16+_Time.y*.01,0))*.64+broad*.26+grain*.1;
    mist+=max(0,cloud*17.3-p.y-5.85)*clamp((dist-44)*.005,0,.18);
    mist+=max(0,dist-155)*.014;
    float3 sky=lerp(float3(.38,.74,.86),float3(.89,.96,.87),saturate(.6-p.y*.072)*cloud);
    lit=lerp(lit,sky,1-exp(-mist));
    lit=lit*(1+lit*.133)/(1+lit*.68);
    return float4(lit,1);
 }
 ENDCG
 }
 UsePass "Legacy Shaders/VertexLit/SHADOWCASTER"
 }
}

