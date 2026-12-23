Shader "JadePreview/Canopy" {
 Properties {
  _MainTex("Bark or leaves",2D)="white"{}
  _Shade("Shade",Color)=(.1,.22,.08,1)
  _Sun("Sunlit tips",Color)=(.65,.85,.18,1)
  _Cut("Cutout",Float)=.24
  _Height("Height",Float)=18
 }
 SubShader {
 Tags{"Queue"="AlphaTest" "RenderType"="TransparentCutout"}
 Cull Off
 CGINCLUDE
 #include "UnityCG.cginc"
 sampler2D _MainTex;
 float4 _Sun,_Shade;
 float _Cut,_Height;
 float3 Breeze(float3 p){
    float3 center=unity_ObjectToWorld._m03_m13_m23;
    float t=dot(center.xz,float2(.31,.17))+_Time.y*1.54;
    float h=saturate(p.y/_Height);
    // A shared bend keeps leaf cards and branches attached at every LOD.
    float seed=frac(dot(center.xz,float2(.37,.783)))-.5;
    p.xz+=float2(seed,.22*sin(center.z))*(h*h*_Height*.32);
    p.x+=h*h*_Height*.012*(sin(t)+.37*sin(2.2*t+p.z));
    return p;
 }
 ENDCG
 Pass {
 Tags{"LightMode"="ForwardBase"}
 CGPROGRAM
 #pragma target 3.0
 #pragma multi_compile_fwdbase nolightmap nodirlightmap nodynlightmap novertexlight
 #pragma multi_compile_instancing
 #pragma vertex vert
 #pragma fragment frag
 #include "Lighting.cginc"
 #include "AutoLight.cginc"
 struct In {float4 vertex:POSITION;float3 normal:NORMAL;float2 uv:TEXCOORD0;UNITY_VERTEX_INPUT_INSTANCE_ID};
 struct V {float4 pos:SV_POSITION;float2 uv:TEXCOORD0;float3 world:TEXCOORD1;float3 light:TEXCOORD2;SHADOW_COORDS(3)};
 V vert(In v){
   UNITY_SETUP_INSTANCE_ID(v);
   V o;
   v.vertex.xyz=Breeze(v.vertex.xyz);
   float3 w=mul(unity_ObjectToWorld,v.vertex).xyz;
   float3 center=unity_ObjectToWorld._m03_m13_m23;
   float3 n=UnityObjectToWorldNormal(v.normal);
   float3 radial=normalize(w-center-float3(0,.56*_Height*length(unity_ObjectToWorld._m00_m10_m20),0)+.001);
   float h=saturate(v.vertex.y/_Height);
   float hue=frac(dot(center.xz,float2(.347,.739)));
   float3 l=_WorldSpaceLightPos0.xyz;
   float clusters=sin(w.x*2.9+w.z)*sin(w.z*2.4+w.y*3.3)+.55*sin(w.y*5.4-w.x*3.2);
   float leaf=saturate(.14+.54*h+.235*dot(radial,l)+.215*dot(n,l)+.19*(hue-.5)+.145*clusters);
   o.light=float3(leaf,saturate(.35+.65*dot(n,l)),clusters);
   o.world=w;o.pos=UnityWorldToClipPos(w);o.uv=v.uv;
   TRANSFER_SHADOW(o)
   return o;
 }
 float4 frag(V i):SV_Target{
    float4 tex=tex2D(_MainTex,i.uv);
    float dist=length(i.world-_WorldSpaceCameraPos);
    // Mip filtering averages the leaf mask. Keep the far crowns from dissolving.
    float cutoff=_Cut*lerp(1,.56,smoothstep(13,58,dist));
    clip(tex.a-cutoff);
    float sh=SHADOW_ATTENUATION(i);
    float sun=i.light.x;
    float3 col=tex.rgb*lerp(_Shade.rgb,_Sun.rgb,smoothstep(.18,.92,sun));
    col*=.76+sh*(.16+sun*.29);
    col+=float3(.030,.056,.012)*(1-sun)*saturate(_Cut*6)*(.92+.48*i.light.z+.43*i.light.y);
    if(_Cut<.01)col=tex.rgb*lerp(_Shade.rgb,_Sun.rgb,i.light.y)*(.64+sh*.77);
    float mist=smoothstep(14,108,dist);
    col=lerp(col,float3(.105,.31,.345),mist*.53);
    col=lerp(col,float3(.52,.81,.85),smoothstep(76,182,dist)*.67);
    return float4(col,1);
 }
 ENDCG
 }
 Pass {
 Tags{"LightMode"="ShadowCaster"}
 CGPROGRAM
 #pragma vertex vert
 #pragma fragment frag
 #pragma multi_compile_shadowcaster
 #pragma multi_compile_instancing
 struct V {V2F_SHADOW_CASTER;float2 uv:TEXCOORD1;};
 V vert(appdata_base v){
    UNITY_SETUP_INSTANCE_ID(v);
    V o;v.vertex.xyz=Breeze(v.vertex.xyz);
    o.uv=v.texcoord.xy;
    TRANSFER_SHADOW_CASTER_NORMALOFFSET(o)
    return o;
 }
 float4 frag(V i):SV_Target{
    clip(tex2D(_MainTex,i.uv).a-_Cut);
    SHADOW_CASTER_FRAGMENT(i)
 }
 ENDCG
 }
 }
}
