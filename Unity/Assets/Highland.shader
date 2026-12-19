Shader "StarGate/Highland"
{
    SubShader
    {
        Tags { "RenderType"="Opaque" }
        Pass
        {
            CGPROGRAM
            #pragma target 3.0
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_fog
            #include "UnityCG.cginc"
            float3 _BlockCenter, _Impact;
            float _Fracture;
            struct output {
                float4 rim : TEXCOORD3;
                float4 pos : SV_POSITION;
                float3 worldPos : TEXCOORD0;
                float3 normal : TEXCOORD1;
                UNITY_FOG_COORDS(2)
                float4 tint : COLOR;
            };
            output vert(appdata_full v) {
                output o;
                o.tint=v.color;
                o.rim=v.texcoord;
                o.pos=UnityObjectToClipPos(v.vertex);
                o.worldPos=mul(unity_ObjectToWorld,v.vertex).xyz;
                o.normal=UnityObjectToWorldNormal(v.normal);
                UNITY_TRANSFER_FOG(o,o.pos);
                return o;
            }
            float hash(float2 p) {
                float3 q=frac(p.xyx*.1031);
                q+=dot(q,q.yzx+33.33);
                return frac((q.x+q.y)*q.z);
            }
            float noise(float2 p) {
                float2 i=floor(p),f=frac(p);
                f=f*f*(3-2*f);
                return lerp(lerp(hash(i),hash(i+float2(1,0)),f.x),
                    lerp(hash(i+float2(0,1)),hash(i+1),f.x),f.y);
            }
            fixed4 frag(output i):SV_Target {
                float3 n=normalize(i.normal);
                float2 uv=i.worldPos.xz+i.worldPos.y*float2(.23,.33);
                float grain=noise(uv*6)*.15+noise(uv*.95)*.25+noise(uv*.19)*.6;
                float grass=smoothstep(.64,.89,n.y+grain*.18-.1)*smoothstep(4,8,i.worldPos.y);
                float3 stone=lerp(float3(.25,.25,.31),float3(.67,.52,.41),grain);
                stone*=.92+.08*sin(i.worldPos.y*5+grain*4);
                float3 meadow=lerp(float3(.105,.35,.28),float3(.83,.78,.32),smoothstep(.22,.89,grain));
                float3 color=lerp(stone,meadow,grass);
                color=lerp(color,i.tint.rgb*(.84+.26*grain),i.tint.a);
                float3 u=abs(n.y)>.5?float3(1,0,0):float3(0,1,0);
                float3 v=cross(n,u);
                float4 bevel=1-smoothstep(0,.065,i.rim);
                float3 rel=i.worldPos-_BlockCenter;
                if(_Fracture>0 && max(abs(rel.x),max(abs(rel.y),abs(rel.z)))<.501 && dot(n,rel)>.49)
                {
                    float3 off=i.worldPos-_Impact;
                    float2 local=float2(dot(off,u),dot(off,v));
                    float dist=length(local);
                    float angle=atan2(local.y,local.x+.00001);
                    float crack=abs(sin(3*angle+.45*sin(5*angle)+noise(local*22)*1.4));
                    float fissure=1-smoothstep(.003,.012,crack*dist);
                    float extent=.08+.72*_Fracture;
                    color*=1-.78*fissure*(1-smoothstep(extent*.5,extent,dist));
                }
                n=normalize(n+.86*(u*(bevel.y-bevel.x)+v*(bevel.w-bevel.z)));
                color*=float3(.53,.62,.69)+float3(.73,.59,.40)*saturate(dot(n,normalize(float3(.58,.69,-.45))));
                color*=lerp(.5,1,smoothstep(1,11,i.worldPos.y));
                fixed4 result=fixed4(color,1);
                UNITY_APPLY_FOG(i.fogCoord,result);
                return result;
            }
            ENDCG
        }
    }
}
