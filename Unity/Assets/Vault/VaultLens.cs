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

        void OnPreCull()
        {
            int w = Mathf.Clamp(lens.pixelWidth / 2, 320, 1280);
            int h = Mathf.Clamp(lens.pixelHeight / 2, 180, 720);
            if (!pool || w != pool.width || h != pool.height)
            {
                if (pool) { pool.Release(); Destroy(pool); }
                pool = new RenderTexture(w, h, 24, RenderTextureFormat.ARGBHalf);
                pool.wrapMode = TextureWrapMode.Clamp;
            }
            reflection.CopyFrom(lens);
            reflection.enabled = false;
            reflection.allowMSAA = false;
            reflection.targetTexture = pool;
            reflection.cullingMask = ~(1 << 4);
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
            var prev = src;
            RenderTexture halo = null;
            for (int i = 1; i <= 5; i++)
            {
                var layer = RenderTexture.GetTemporary(Mathf.Max(1,src.width >> i), Mathf.Max(1,src.height >> i), 0, RenderTextureFormat.ARGBHalf);
                layer.filterMode = FilterMode.Bilinear;
                layer.wrapMode = TextureWrapMode.Clamp;
                Graphics.Blit(prev,layer,composite,0);
                if (i == 3) halo = layer;
                if (prev != src && prev != halo) RenderTexture.ReleaseTemporary(prev);
                prev = layer;
            }
            composite.SetTexture("_Halo",halo);
            composite.SetTexture("_Wide",prev);
            composite.SetFloat("_Hurt",damage);
            Graphics.Blit(src,dst,composite,1);
            RenderTexture.ReleaseTemporary(halo);
            RenderTexture.ReleaseTemporary(prev);
        }
        void OnDestroy()
        {
            if (pool) { pool.Release(); Destroy(pool); }
            if (reflection) Destroy(reflection.gameObject);
        }
    }
}
