Shader "Azurewood/SoftField" {
Properties { _Color("Tint",Color)=(1,1,1,1) _Water("Water",Float)=0 }
SubShader {
Tags {"RenderType"="Opaque"}
CGPROGRAM
#pragma surface surf Lambert
struct Input {float3 worldPos;};
float4 _Color;float _Water;
float hash(float2 p){return frac(sin(dot(p,float2(41.37,73.21)))*4375.1);}
float noise(float2 p){float2 f=frac(p);f=f*f*(3-2*f);float2 a=floor(p);return lerp(lerp(hash(a),hash(a+float2(1,0)),f.x),lerp(hash(a+float2(0,1)),hash(a+1),f.x),f.y);}
void surf(Input i,inout SurfaceOutput o){
float2 p=i.worldPos.xz;
float t=noise(p*.65)*.44+noise(p*3.5)*.22+noise(p*23)*.24+noise(p*7)*.1;
o.Albedo=lerp(float3(.105,.25,.044),float3(.48,.68,.16),smoothstep(.05,1.02,t));
if(_Water>.5){
float a=noise(p*float2(.7,3)+_Time.y*.36+t*.6);
o.Albedo=lerp(float3(.015,.31,.42),float3(.09,.72,.62),t);
o.Emission=float3(.45,.8,.85)*smoothstep(.72,.96,a);}
}
ENDCG
} FallBack "Diffuse"}


