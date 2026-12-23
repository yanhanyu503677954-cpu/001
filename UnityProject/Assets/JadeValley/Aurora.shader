Shader "JadePreview/Aurora" {
 Properties { _MainTex ("Sky",2D) = "white" {} }
 SubShader {
 Tags { "Queue"="Background" "RenderType"="Background" "PreviewType"="Skybox" }
 Cull Off ZWrite Off
 Pass {
 CGPROGRAM
 #pragma vertex vert
 #pragma fragment frag
 #include "UnityCG.cginc"
 sampler2D _MainTex;
 struct v2f {float4 pos:SV_POSITION;float3 ray:TEXCOORD0;};
 v2f vert(float4 v:POSITION) {v2f o;o.pos=UnityObjectToClipPos(v);o.ray=v.xyz;return o;}
 float4 frag(v2f i):SV_Target{
   float3 dir=normalize(i.ray);
   float angle=atan2(dir.x,dir.z);
   float a=asin(sin(angle*2))*.5;
   float x=lerp(tan(a),sign(a)*1.18,smoothstep(.71,.792,abs(a)));
   float z=dir.y/max(.13,sqrt(1-dir.y*dir.y)*cos(a));
   float2 uv=float2(.5+x/2.44,(z+.28)/1.12);
   uv.x+=sin(z*13+_Time.y*.18)*.007;
   float3 c=tex2D(_MainTex,saturate(uv)).rgb;
   c=c*float3(.93,.94,1.01)+float3(.013,.053,.075);
   c=lerp(c,float3(.005,.042,.071),smoothstep(.52,.96,dir.y));
   c=lerp(c,float3(.43,.72,.80),smoothstep(.03,.21,-dir.y));
   return float4(c,1);
 }
 ENDCG
 }
 }
}
