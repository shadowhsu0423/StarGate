Shader "StarGate/Prism" {
 Properties { _MainTex ("Source", 2D) = "black" {} }
 SubShader {
  Cull Off ZWrite Off ZTest Always
  CGINCLUDE
  #include "UnityCG.cginc"
  sampler2D _MainTex,_Halo,_Wide;
  float4 _MainTex_TexelSize;
  float _Hurt;
  float4 down(v2f_img i):SV_Target {
    float2 d=abs(_MainTex_TexelSize.xy)*.91;
    float3 col=tex2D(_MainTex,i.uv).rgb*4;
    col+=tex2D(_MainTex,i.uv+d).rgb+tex2D(_MainTex,i.uv-d).rgb;
    d.x=-d.x;
    col+=tex2D(_MainTex,i.uv-d).rgb+tex2D(_MainTex,i.uv+d).rgb;
    return float4(col*.125,1);
  }
  float4 composite(v2f_img i):SV_Target {
    float3 color=tex2D(_MainTex,i.uv).rgb;
    float3 a=tex2D(_Halo,i.uv).rgb, b=tex2D(_Wide,i.uv).rgb;
    float2 d=i.uv-.5;
    float radius=dot(d,d);
    color+=max(0,a-.38)*.122+max(0,b-.16)*.144;
    color*=1.02-.72*radius;
    color+=_Hurt*float3(1,.033,.005)*radius;
    float energy=max(color.r,max(color.g,color.b));
    color=lerp(color,energy.xxx,.12*saturate((energy-.9)*.24));
    float3 z=color*.52;
    float3 result=saturate((z*(2.51*z+.03))/(z*(2.43*z+.59)+.14));
    result=lerp(result,dot(result,float3(.21,.72,.07)).xxx,.081);
    return float4(pow(result,.46),1);
  }
  ENDCG
  Pass {
   CGPROGRAM
   #pragma vertex vert_img
   #pragma fragment down
   ENDCG
  }
  Pass {
   CGPROGRAM
   #pragma vertex vert_img
   #pragma fragment composite
   ENDCG
  }
 }
}
