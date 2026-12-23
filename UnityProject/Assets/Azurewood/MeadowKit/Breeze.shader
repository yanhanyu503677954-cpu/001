Shader "Azurewood/Breeze" {
SubShader { Tags {"RenderType"="Opaque"} Cull Off
CGPROGRAM
#pragma surface surf Lambert vertex:vert
struct Input {float4 color:COLOR;};
void vert(inout appdata_full v){
float2 p=v.vertex.xz;
float w=sin(dot(p,float2(1.5,.72))+_Time.y*2.1)+.46*sin(p.y*3-_Time.y*3.4);
v.vertex.xz+=float2(-.048,.017)*w*v.texcoord.y;
}
void surf(Input i,inout SurfaceOutput o){o.Albedo=i.color.rgb*.78;o.Emission=i.color.rgb*.22;}
ENDCG
} Fallback "Diffuse"}
