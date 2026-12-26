using System;
using System.IO;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace StarGate.Vault
{
    public sealed partial class VaultGame
    {
        public TextAsset chamber, echoShard;
        public Shader surface, prism;
        Camera eye;
        VaultLens lens;
        Transform hero, heart, leftLeg, rightLeg, leftArm, rightArm, pike;
        readonly Vector3 start = new Vector3(-1.48f,.311f,-7.27f);
        readonly Vector3 center = new Vector3(1.4f,0,6.9f);
        static readonly Quaternion Rest = Quaternion.Euler(0, .4f*Mathf.Rad2Deg, 0);
        readonly Dictionary<int, Material> surfaces = new Dictionary<int, Material>();

        static Transform Anchor(string name, Vector3 point, Transform parent = null)
        {
            var t = new GameObject(name).transform;
            t.position = point;
            if (parent) t.SetParent(parent,true);
            return t;
        }

        Material Surface(int type)
        {
            if (surfaces.TryGetValue(type,out var shared)) return shared;
            var m = new Material(surface);
            m.SetFloat("_Type",type);
            surfaces.Add(type,m);
            return m;
        }
        static Mesh ReadMesh(BinaryReader r,string name)
        {
            int nv=r.ReadInt32(), ni=r.ReadInt32();
            var mesh=new Mesh{name=name};
            mesh.SetVertexBufferParams(nv,
                new VertexAttributeDescriptor(VertexAttribute.Position,VertexAttributeFormat.Float32,3),
                new VertexAttributeDescriptor(VertexAttribute.Normal,VertexAttributeFormat.Float32,3),
                new VertexAttributeDescriptor(VertexAttribute.TexCoord0,VertexAttributeFormat.Float32,4),
                new VertexAttributeDescriptor(VertexAttribute.TexCoord1,VertexAttributeFormat.Float32,4),
                new VertexAttributeDescriptor(VertexAttribute.TexCoord2,VertexAttributeFormat.Float32,4));
            var bytes=r.ReadBytes(nv*72);
            mesh.SetVertexBufferData(bytes,0,0,bytes.Length);
            mesh.SetIndexBufferParams(ni,IndexFormat.UInt32);
            var indices=new int[ni];
            Buffer.BlockCopy(r.ReadBytes(ni*4),0,indices,0,ni*4);
            mesh.SetIndexBufferData(indices,0,0,ni);
            mesh.subMeshCount=1;
            mesh.SetSubMesh(0,new SubMeshDescriptor(0,ni,MeshTopology.Triangles));
            mesh.RecalculateBounds();
            return mesh;
        }
        void World()
        {
            QualitySettings.vSyncCount = 0;
            QualitySettings.antiAliasing = 4;
            Application.targetFrameRate = 90;
            var noise = new Texture3D(64,64,64,TextureFormat.RGBA32,false);
            var data = new byte[64*64*64*4];
            new System.Random(63).NextBytes(data);
            noise.SetPixelData(data,0);
            noise.wrapMode = TextureWrapMode.Repeat;
            noise.filterMode = FilterMode.Bilinear;
            noise.Apply(false,true);
            Shader.SetGlobalTexture("_Veins",noise);
            hero = Anchor("Traveller",start);
            heart = Anchor("Heart",center+Vector3.up*5.38f);
            leftLeg = Anchor("L hip",start+Rest*new Vector3(-.104f,.95f,0),hero);
            rightLeg = Anchor("R hip",start+Rest*new Vector3(.104f,.95f,0),hero);
            leftArm = Anchor("L shoulder",start+Rest*new Vector3(-.266f,1.42f,0),hero);
            rightArm = Anchor("R shoulder",start+Rest*new Vector3(.266f,1.42f,0),hero);
            pike = Anchor("Grip",start+Rest*new Vector3(.595f,.976f,.131f),rightArm);
            var joints = new Dictionary<string,Transform>{
                {"LeftLeg",leftLeg},{"RightLeg",rightLeg},{"LeftArm",leftArm},{"RightArm",rightArm},{"Pike",pike},
                {"Body",hero},{"Belt-1",hero},{"Belt1",hero},{"Cape",hero},{"Flags",hero},{"Pack",hero},{"Hood",hero}
            };
            using (var r = new BinaryReader(new MemoryStream(chamber.bytes)))
            {
                if (r.ReadInt32()!=202012) throw new InvalidDataException("Chamber version");
                int count=r.ReadInt32();
                for (int i=0;i<count;i++)
                {
                    string name=r.ReadString();
                    var mesh=ReadMesh(r,name);
                    bool body=joints.TryGetValue(name,out var joint);
                    var t=Anchor(name,Vector3.zero,body?joint:name=="Heart"?heart:transform);
                    var go=t.gameObject;
                    go.AddComponent<MeshFilter>().sharedMesh=mesh;
                    int type=name=="Pool"?1:name=="Flags"?4:name=="Cape"?3:name=="Motes"?5:body?2:0;
                    go.AddComponent<MeshRenderer>().sharedMaterial=Surface(type);
                    if (type==1) go.layer=4;
                    if (body) go.layer=10;
                    if (name=="01" || name=="04" || name=="Road" || name=="03" || name=="Rear" || name=="06" || name=="05")
                    {
                        go.layer=(name=="Road" || name=="03") ? 8 : 9;
                        go.AddComponent<MeshCollider>().sharedMesh=mesh;
                    }
                }
                if(r.BaseStream.Position!=r.BaseStream.Length) throw new InvalidDataException("Mesh length");
                Debug.Log("C020 geometry ready: "+count);
            }
            eye = Anchor("Camera",Vector3.zero).gameObject.AddComponent<Camera>();
            eye.gameObject.AddComponent<AudioListener>();
            eye.clearFlags = CameraClearFlags.SolidColor;
            eye.backgroundColor = new Color(.012f,.025f,.065f);
            eye.fieldOfView = 2*Mathf.Atan(36f*9/32/29)*Mathf.Rad2Deg;
            eye.nearClipPlane=.045f;
            eye.farClipPlane=78;
            eye.allowHDR=true;
            eye.allowMSAA=true;
            lens=eye.gameObject.AddComponent<VaultLens>();
            lens.composite=new Material(prism);
            Physics.SyncTransforms();
        }

        float Ground(Vector3 p)
        {
            if(Physics.Raycast(new Vector3(p.x,2.02f,p.z),Vector3.down,out var hit,2.3f,1<<8))
                return Mathf.Max(-.09f,hit.point.y);
            return -.09f;
        }

        Vector3 Constrain(Vector3 q, Vector3 origin)
        {
            q.z=Mathf.Clamp(q.z,-9.85f,5.75f);
            q.x=Mathf.Clamp(q.x,-3.14f, q.z<0?2.87f:2.87f+q.z*.37f);
            Vector3 diff=Flat(q-center);
            if(diff.sqrMagnitude<1.91f*1.91f)
            {
                if(diff.sqrMagnitude<.00001f) diff=Flat(origin-center);
                q=center+(diff.sqrMagnitude<.00001f?Vector3.back:diff.normalized)*1.91f;
                q.z=Mathf.Min(q.z,5.75f);
            }
            q.y=origin.y;
            return q;
        }
        static bool Free(Vector3 q) => !Physics.CheckCapsule(q+Vector3.up*.39f,q+Vector3.up*1.5f,.255f,1<<9,QueryTriggerInteraction.Ignore);
        Vector3 Move(Vector3 p, Vector3 delta)
        {
            // A 50 ms dash travels 59 cm, more than the full capsule diameter.
            int steps=Mathf.Max(1,Mathf.CeilToInt(delta.magnitude/.20f));
            delta/=steps;
            for(int i=0;i<steps;i++)
            {
                var q=Constrain(p+delta,p);
                if(Free(q)) { p=q; continue; }
                var side=Constrain(new Vector3(q.x,p.y,p.z),p);
                if(Free(side) && (side-p).sqrMagnitude>.000001f) { p=side; continue; }
                side=Constrain(new Vector3(p.x,p.y,q.z),p);
                if(Free(side)) p=side;
            }
            return p;
        }
    }
}
