Shader "StarGate/Wild"
{
 SubShader {
 Pass {
 Cull Off
 CGPROGRAM
 #pragma vertex vert
 #pragma fragment frag
 #include "UnityCG.cginc"
 float4 _WalkShadow;
 struct In {float4 p:POSITION; float4 c:COLOR;};
 struct V {float4 p:SV_POSITION; float3 w:TEXCOORD0; float4 c:COLOR;};
 V vert(In v){
  V o;o.w=mul(unity_ObjectToWorld,v.p).xyz;
  o.p=UnityObjectToClipPos(v.p);o.c=v.c;return o;
 }
 float4 frag(V i):SV_Target {
  float3 d=i.w-_WorldSpaceCameraPos;
  float3 r=normalize(d);
  float3 haze=float3(.87,.62,.43);
  if(i.c.a<.1){
   float3 sky=lerp(haze,float3(.035,.29,.67),saturate(r.y*3.2));
   float s=saturate(dot(r,normalize(float3(-.36,.22,1))));
   return float4(sky+float3(1,.66,.27)*(pow(s,64)*1.3+step(.998,s)*3),1);
  }
  float3 c=pow(i.c.rgb,1.85);
  if(i.c.a<.6){
   float wave=sin(i.w.x*4+sin(i.w.z*6+_Time.y)+_Time.y*2)+sin(i.w.z*11+_Time.y);
   c=lerp(c,float3(.32,.93,.93),.13*wave+.24)+step(1.88,wave)*.7;
  }else{
   float3 n=normalize(cross(ddy(i.w),ddx(i.w)));
   n*=dot(n,d)>0?-1:1;
   float light=saturate(dot(n,float3(-.54,.77,.31)));
   float grain=frac(sin(dot(floor(i.w*9),float3(7.1,31.9,11.3)))*173.42);
   c=c*(float3(.26,.31,.47)+float3(1.25,1.03,.67)*light)*(.88+.22*grain);
   if(i.w.y<.46){
    float2 p=i.w.xz-float2(160,0);
    float2 h=i.w.xz-_WalkShadow.xy;
    float occlusion=1-smoothstep(.16,.74,length(h*float2(1.15,1)));
    occlusion=max(occlusion,.65*(1-smoothstep(.05,.37,length(h-float2(.67,-.43)*saturate(dot(h,float2(1,-.7)))))));
    float2 tree=float2(abs(p.x-.82)-5,min(abs(p.y+5.5),abs(p.y-5.5)));
    float shade=1-smoothstep(1.1,2.3,length(tree)+grain*.42);
    c*=1-.69*occlusion/(1+_WalkShadow.z)-.23*shade;
   }
  }
  return float4(lerp(c,haze,1-exp(-.00035*pow(max(0,length(d)-7),2))),1);
 }
 ENDCG
 }
 }
}
