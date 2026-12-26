using UnityEngine;

namespace StarGate.Vault
{
    public sealed class VaultLens : MonoBehaviour
    {
        public Material composite;
        public float damage;
        Camera lens, reflection;
        RenderTexture pool;
        void Awake()
        {
            lens = GetComponent<Camera>();
            reflection = new GameObject("Water mirror").AddComponent<Camera>();
            reflection.enabled = false;
        }

        internal bool skipMirror;
        void OnPreCull()
        {
            if(skipMirror || lens.pixelWidth<1 || lens.pixelHeight<1) return;
            int w = Mathf.Clamp(lens.pixelWidth / 2, 320, 1280);
            int h = Mathf.Clamp(lens.pixelHeight / 2, 180, 720);
            if (!pool || w != pool.width || h != pool.height)
            {
                DropMirror();
                pool = new RenderTexture(w, h, 24, RenderTextureFormat.ARGBHalf);
                pool.wrapMode = TextureWrapMode.Clamp;
            }
            reflection.CopyFrom(lens);
            reflection.enabled = false;
            reflection.allowMSAA = false;
            reflection.targetTexture = pool;
            reflection.cullingMask = lens.cullingMask & ~(1 << 4);
            reflection.transform.position = Vector3.Scale(transform.position, new Vector3(1,-1,1));
            reflection.worldToCameraMatrix = lens.worldToCameraMatrix * Matrix4x4.Scale(new Vector3(1,-1,1));
            reflection.projectionMatrix = lens.projectionMatrix;
            bool flip = GL.invertCulling;
            try
            {
                GL.invertCulling = !flip;
                Shader.SetGlobalFloat("_PassMirror", 1);
                reflection.Render();
                Shader.SetGlobalTexture("_Mirror", pool);
            }
            finally
            {
                Shader.SetGlobalFloat("_PassMirror", 0);
                GL.invertCulling = flip;
            }
        }

        void OnRenderImage(RenderTexture src, RenderTexture dst)
        {
            if (!composite) { Graphics.Blit(src,dst); return; }
            try
            {
                for (int i=0;i<levels.Length;i++)
                {
                    int w=Mathf.Max(1,src.width>>(i+1)), h=Mathf.Max(1,src.height>>(i+1));
                    var layer=levels[i]=RenderTexture.GetTemporary(w,h,0,RenderTextureFormat.ARGBHalf);
                    layer.filterMode=FilterMode.Bilinear;
                    layer.wrapMode=TextureWrapMode.Clamp;
                    Graphics.Blit(i==0?src:levels[i-1],layer,composite,0);
                    if (i>0 && i!=3) ReturnLevel(i-1);
                }
                composite.SetTexture("_Halo",levels[2]);
                composite.SetTexture("_Wide",levels[4]);
                composite.SetFloat("_Hurt",damage);
                Graphics.Blit(src,dst,composite,1);
            }
            finally
            {
                composite.SetTexture("_Halo",null);
                composite.SetTexture("_Wide",null);
                for(int i=0;i<levels.Length;i++) ReturnLevel(i);
            }
        }
        readonly RenderTexture[] levels=new RenderTexture[5];
        internal int MirrorMask => reflection.cullingMask;
        void ReturnLevel(int i)
        {
            if (levels[i]) RenderTexture.ReleaseTemporary(levels[i]);
            levels[i]=null;
        }
        void DropMirror()
        {
            if (!pool) return;
            if (reflection) reflection.targetTexture=null;
            if (Shader.GetGlobalTexture("_Mirror")==pool) Shader.SetGlobalTexture("_Mirror",null);
            pool.Release();
            Destroy(pool);
            pool=null;
        }
        void OnDestroy()
        {
            DropMirror();
            if (composite) Destroy(composite);
            if (reflection) Destroy(reflection.gameObject);
        }
    }
}
