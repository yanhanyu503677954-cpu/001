Shader "Azurewood/Veil" {
SubShader { Tags {"Queue"="Background" "RenderType"="Background" "PreviewType"="Skybox"} Cull Off ZWrite Off
Pass {
CGPROGRAM
#pragma vertex vert
#pragma fragment frag
#include "UnityCG.cginc"
struct v {float4 p:SV_POSITION;float3 d:TEXCOORD0;};
v vert(float4 p:POSITION){v o;o.p=UnityObjectToClipPos(p);o.d=p.xyz;return o;}
float4 frag(v i):SV_Target{
float3 d=normalize(i.d);float x=atan2(d.x,d.z),y=d.y;
float3 c=lerp(float3(.79,.94,.82),float3(.018,.19,.25),smoothstep(-.06,.41,y));
for(int k=0;k<3;k++){
float a=x*6+k*4+_Time.y*.052;
float b=y-.09-k*.103-.08*sin(a)-.029*sin(a*2.5+sin(a*3));
float r=.72+.095*sin(14*a+sin(a*7)*4)+.12*sin(36*a)+.05*sin(85*a);
c+=float3(.08,.65,.35)*r*exp(-abs(b)*lerp(95,16,smoothstep(-.02,.02,b)));
}
c+=float3(.9,.61,.19)*pow(saturate(dot(d,normalize(float3(-.88,.37,1)))),14);
return float4(pow(max(c*.88,0),2.15),1);}
ENDCG
}}}
