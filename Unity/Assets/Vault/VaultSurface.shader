Shader "StarGate/VaultSurface" {
 Properties {
  _Type ("Part", Float) = 0
  _Tint ("Tint", Vector) = (1,1,1,0)
 }
 SubShader {
  Tags {"RenderType"="Opaque"}
  Pass {
   Cull Off
   CGPROGRAM
   #pragma vertex vert
   #pragma fragment frag
   #pragma target 4.0
   #include "UnityCG.cginc"
   struct Input {
    float4 p:POSITION; float3 n:NORMAL;
    float4 pigment:TEXCOORD0; float4 lit:TEXCOORD1; float4 info:TEXCOORD2;
   };
   struct Out {
    float4 pos:SV_POSITION; float3 w:TEXCOORD0; float3 n:TEXCOORD1;
    float4 pigment:TEXCOORD2; float4 lit:TEXCOORD3; float4 info:TEXCOORD4;
    float4 sp:TEXCOORD5; float3 local:TEXCOORD6;
   };
   sampler3D _Veins;
   sampler2D _Mirror;
   float _Type, _PassMirror, _Cleared;
   float4 _Tint, _Steps, _Keeper, _Resonance;
   Out vert(Input v) {
    Out o;
    o.local=v.p.xyz;
    float time=_Time.y;
    if(_Type==3 || _Type==4){
     float t=saturate((_Type==3 ? 1.83-v.p.y : -1.52-v.p.x)*.82);
     v.p.z+=sin(time*4+v.p.x*5+v.p.y*3)*t*.106;
     v.p.y+=cos(time*3.7+v.p.x*4)*t*.072;
    }
    if(_Type==5) v.p.xyz+=float3(.09*sin(time+v.p.y),.18*sin(time*.85+v.p.x),.08*cos(time+v.p.z));
    o.pos=UnityObjectToClipPos(v.p);
    o.sp=ComputeScreenPos(o.pos);
    o.w=mul(unity_ObjectToWorld,v.p).xyz;
    o.n=UnityObjectToWorldNormal(v.n);
    o.pigment=v.pigment;o.lit=v.lit;o.info=v.info;
    return o;
   }
   float4 noise3(float3 p){return tex3D(_Veins,p/64.);}
   float3 spec(float3 L,float3 C,float3 n,float3 v,float expn) {
    float3 h=normalize(normalize(L)+v);
    return C*pow(saturate(dot(n,h)),expn);
   }
   float4 frag(Out i):SV_Target {
    float3 w=i.w;
    if(_PassMirror>0 && w.y<-.018) discard;
    float3 cam=_WorldSpaceCameraPos;
    float3 view=normalize(cam-w);
    float dst=distance(cam,w);
    float3 n=normalize(i.n);
    float time=_Time.y;
    float feet=distance(w.xz,_Steps.xz);
    float3 amber=float3(1,.34,.061);
    float3 blue=float3(.075,.57,1);
    if(_Type==1) {
     float2 p=w.xz;
     float3 rip=noise3(float3(p.x*2,p.y*9,time*.62)).xyz-.5;
     rip+=.25*(noise3(float3(p.x*6,p.y*42,time*1.1)).xyz-.5);
     float wave=sin(21*feet-time*10)*exp(-feet*1.6)*_Steps.w;
     float2 uv=i.sp.xy/i.sp.w+rip.xy*float2(.003,.023)+wave*.018;
     float3 refl=tex2D(_Mirror,uv).rgb;
     refl+=tex2D(_Mirror,uv+float2(0,.003)).rgb+tex2D(_Mirror,uv-float2(0,.003)).rgb;
     float3 water=refl*float3(.21,.25,.27)*(.24+.66*pow(1-saturate(view.y),2));
     water+=float3(.006,.032,.065)*(.84+rip.z*.45)+pow(max(0,wave),2)*blue*.5;
     return float4(water*(1-.74*exp(-feet*feet*4)),1);
    }
    float3 al=i.pigment.rgb;
    float glow=i.pigment.a;
    float4 info=i.info;
    float3 lit=i.lit.rgb;
    if(_Type==6) {
     al=_Tint.rgb;glow=_Tint.w;
     info=float4(.57,3,.31,0);lit=float3(.38,.43,.72)+saturate(dot(n,normalize(float3(-2,3,-1))))*.78;
    }
    float metal=info.x,scale=info.y, rough=info.z;
    float3 P=i.local*max(.1,scale);
    if(info.w>.5) P*=float3(3.7,1.24,3.7);
    float4 a=noise3(P);
    float4 b=noise3(P*2.43);
    float4 c=noise3(P*8.32);
    float f=dot(float3(.54,.27,.19),float3(a.x,b.y,c.z));
    float grain=noise3(P*29).y;
    if(scale>0){
     float pat=smoothstep(.22,.78,f*.84+grain*.16);
     al*=lerp(info.w>.5?.16:.37,1.55,pat);
     n=normalize(n+((b.xyz-.5)*.19+(c.xyz-.5)*.28+(grain-.5)*.095)*(info.w>.5?.24:1));
     rough+=.29*(pat-.5);
    }
    float3 core=float3(1.4,5.38,6.9)-w;
    float3 left=float3(-5,4,1.1)-w;
    float3 right=float3(5,3,-1)-w;
    float ao=i.lit.a;
    if(_Type==2 || _Type==3 || _Type==4) {
     float3 key=normalize(float3(-.4,.85,-.42));
     lit=float3(.19,.21,.38)+saturate(dot(n,key))*float3(1.08,.76,.58)
       +saturate(dot(n,normalize(core)))*float3(1.65,.81,.36)
       +saturate(n.x)*float3(.13,.47,.77);
     lit*=lerp(.56,1.1,saturate((i.local.y-.3)*.51));
    }
    float e=lerp(110.,8.,saturate(rough));
    float3 shine=spec(core,amber*1.8,n,view,e)+spec(left,blue,n,view,e)+spec(right,float3(.46,.31,1),n,view,e)
        +spec(float3(1,3,-2),float3(.65,.79,.96),n,view,e);
    float3 col=al*lit*(1-.26*metal)+shine*lerp(.055,al*.78+.06,metal)*ao;
    col+=lerp(blue,amber,saturate(dot(n,normalize(core))))*.075*pow(1-abs(clamp(dot(n,view),-1,1)),4)*ao;
    if(_Type==0) col*=lerp(.63,.89,metal);
    col+=al*glow*(info.w==2?1.06:info.w==1?.63:.84)*(1+.05*sin(time*2+i.local.y));
    col+=al*amber*(_Cleared*1.72)/(1.+dot(core,core)*.2);
    if(_Type==0){
      float causeway=saturate(-w.z*.36)*saturate(1-abs(w.y-.22)*2.0)*saturate(n.y);
      col+=causeway*(al*float3(1.16,.62,.4)+float3(.026,.017,.024));
      col+=al*blue*.17*saturate(n.x)*saturate((-w.x-1)*.4);
      col*=1-.8*exp(-feet*feet*4.)*saturate(1.1-abs(_Steps.y-w.y)*3);
      float r=distance(w.xz,_Keeper.xz);
      col+=_Keeper.w*float3(1,.095,.012)*exp(-r*r*.72);
    }
    if(_Type==2 || _Type==3 || _Type==4){
      float edge=pow(1-abs(clamp(dot(n,view),-1,1)),3.6);
      col+=edge*(float3(1,.46,.16)*.36*saturate(n.y+n.x)+.084*blue)*saturate(i.local.y-.66);
    }
    if(info.w==1) col=lerp(col,dot(col,float3(.26,.62,.12)).xxx,.10);
    float fog=1-exp(-.00049*dst*dst);
    float3 haze=float3(.019,.057,.14)+.104*blue*saturate((w.y-1)*.08);
    col=lerp(col,haze,fog*.77);
    if(_Type==0)col+=float3(.014,.029,.056)*exp(-dot(core,core)*.017);
    if(_Resonance.w>0 && (_Type==0 || _Type==2)){
      float d=length(w.xz-_Resonance.xy)-_Resonance.z;
      col+=float3(.09,1.85,2.65)*exp(-d*d*7)*_Resonance.w*saturate(2.8-w.y);
    }
    return float4(max(0,col),1);
   }
   ENDCG
  }
 }
}
