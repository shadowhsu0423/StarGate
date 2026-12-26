using UnityEngine;

namespace StarGate.Vault
{
    public sealed partial class VaultGame
    {
        public Shader impactShader;
        MeshRenderer burst;
        Material impactMaterial;
        Texture2D impactSheet;
        Mesh impactQuad;
        float sparkTime;
        const int Tile=96, Frames=8;
        const float SparkDuration=.19f;

        // Generate one premultiplied sheet at startup. No render targets or allocations on hit.
        static Texture2D CreateSheet()
        {
            int width=Tile*4;
            var sheet=new Texture2D(width,Tile*2,TextureFormat.RGBA32,false);
            var pixels=new Color32[width*Tile*2];
            for(int f=0;f<Frames;f++)
            {
                float progress=(f+.5f)/Frames;
                int x0=f%4*Tile, y0=(1-f/4)*Tile;
                for(int ray=0;ray<11;ray++)
                {
                    float angle=ray*2.4f+.53f;
                    float dx=Mathf.Cos(angle), dy=Mathf.Sin(angle);
                    float len=(ray%3==0?40:22+ray%5*3)*(1-(1-progress)*(1-progress));
                    float span=(ray%3==0?18:10)*(1-progress)+2;
                    Color tint=ray%3==0?new Color(1,.69f,.28f):new Color(.43f,.96f,1);
                    for(int k=0;k<=(int)(span*2);k++)
                    {
                        float u=k*.5f/span, dist=len-span*u;
                        if(dist<0) break;
                        float weight=(1-progress)*(1-u*u);
                        int x=Mathf.RoundToInt(48+dist*dx), y=Mathf.RoundToInt(48+dist*dy);
                        for(int j=-2;j<=2;j++) for(int i=-2;i<=2;i++)
                        {
                            float alpha=weight/(1+(i*i+j*j)*1.75f);
                            int at=(y0+y+j)*width+x0+x+i;
                            if(alpha*255>pixels[at].a) pixels[at]=tint*alpha;
                        }
                    }
                }
            }
            sheet.SetPixels32(pixels);
            sheet.wrapMode=TextureWrapMode.Clamp;
            sheet.Apply(false,true);
            return sheet;
        }
        void MakeBurst()
        {
            impactSheet=CreateSheet();
            impactMaterial=new Material(impactShader){mainTexture=impactSheet};
            impactMaterial.SetVector("_Grid",new Vector4(4,2,0,0));
            impactMaterial.SetFloat("_Brightness",2.7f);
            impactMaterial.SetFloat("_Pull",0);
            impactQuad=new Mesh{
                vertices=new[]{new Vector3(-1,-1),new Vector3(1,-1),new Vector3(1,1),new Vector3(-1,1)},
                uv=new[]{Vector2.zero,Vector2.right,Vector2.one,Vector2.up},
                triangles=new[]{0,2,1,0,3,2}
            };
            var fx=Anchor("Impact",Vector3.zero,transform).gameObject;
            fx.AddComponent<MeshFilter>().sharedMesh=impactQuad;
            burst=fx.AddComponent<MeshRenderer>();
            burst.sharedMaterial=impactMaterial;
            burst.shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;
            burst.enabled=false;
        }
        void TriggerBurst(Vector3 toward)
        {
            // The upper edge of the chest faces the camera, above the hood at melee range.
            burst.transform.position=enemyPos+Vector3.up*(Ground(enemyPos)+1.91f-.15f*charge)
                -toward*.77f+Vector3.Cross(Vector3.up,toward)*.22f;
            sparkTime=SparkDuration;
        }
        void TickBurst(float dt)
        {
            burst.enabled=sparkTime>0;
            if(!burst.enabled) return;
            burst.transform.rotation=eye.transform.rotation;
            impactMaterial.SetFloat("_Frame",Mathf.Clamp((int)((1-sparkTime/SparkDuration)*Frames),0,Frames-1));
            sparkTime=Mathf.Max(0,sparkTime-dt);
        }
        void OnDestroy()
        {
            if(impactMaterial) Destroy(impactMaterial);
            if(impactQuad) Destroy(impactQuad);
            if(impactSheet) Destroy(impactSheet);
        }
    }
}
