using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace StarGate.Vault
{
    public sealed partial class VaultGame
    {
        public Shader wild;
        Material daylight;
        static readonly Vector3 valley=new Vector3(160,0,0);
        readonly List<Vector3> corners=new List<Vector3>();
        readonly List<int> faces=new List<int>();
        readonly List<Color32> colors=new List<Color32>();
        static readonly int[] indices={0,2,3,0,3,1,4,5,7,4,7,6,0,1,5,0,5,4,2,6,7,2,7,3,0,4,6,0,6,2,1,3,7,1,7,5};
        void Block(float x,float y,float z,float w,float h,float d,int rgb,byte a=255,float angle=0)
        {
            int offset=corners.Count;
            var rot=Quaternion.Euler(0,0,angle);
            var color=new Color32((byte)(rgb>>16),(byte)(rgb>>8),(byte)rgb,a);
            for(int j=0;j<8;j++)
            {
                corners.Add(new Vector3(x,y,z)+rot*new Vector3((j%2-.5f)*w,((j>>1)%2-.5f)*h,((j>>2)-.5f)*d));
                colors.Add(color);
            }
            foreach(var index in indices) faces.Add(offset+index);
        }
        Transform Bake(string title)
        {
            var root=Anchor(title,valley);
            var m=new Mesh{name=title,indexFormat=IndexFormat.UInt32};
            m.SetVertices(corners);m.SetColors(colors);m.SetTriangles(faces,0);
            root.gameObject.AddComponent<MeshFilter>().sharedMesh=m;
            root.gameObject.AddComponent<MeshRenderer>().sharedMaterial=daylight;
            corners.Clear();colors.Clear();faces.Clear();
            return root;
        }
        void Pine(float x,float y,float z,float h,int leaf)
        {
            Block(x,y+h*.26f,z,h*.12f,h*.55f,h*.12f,0x603829);
            for(int j=0;j<5;j++)
            {
                float w=h*(.51f-.083f*j);
                float top=y+h*(.4f+j*.133f);
                Block(x,top,z,w,h*.15f,w*.7f,leaf+j*0x070603);
                Block(x,top+.035f,z,w*.65f,h*.15f,w,leaf+j*0x080703);
            }
        }
        readonly Transform[] decks=new Transform[5];
        readonly Transform[] caches=new Transform[4];
        readonly Vector3[] nodes={new Vector3(-2,0,-6),new Vector3(2,0,-4),new Vector3(-3,0,6),new Vector3(2,0,7)};
        Transform dial;
        void Landscape()
        {
            daylight=new Material(wild);
            var rng=new System.Random(83);
            float Rand(float n)=>(float)rng.NextDouble()*n;
            Block(0,0,0,90,80,90,0,0);
            Block(0,-.64f,1,70,.08f,7,0x046579,100);
            for(int x=-26;x<=26;x++)
            for(int z=-23;z<=31;z++)
            {
                if(z>=-1 && z<=3)continue;
                float rim=Mathf.Max(0,Mathf.Abs(x)-6,Mathf.Abs(z-1)-12);
                float h=Mathf.Floor(rim*(.18f+Mathf.PerlinNoise(10+x*.16f,9+z*.13f))*.78f);
                int ground=Mathf.Abs(x)<1.6f && z>=-10 && z<12?0xd9ae71:Rand(1)<.5f?0x81aa4a:0x769e45;
                Block(x,h*.5f-1.15f,z,1,h+2,1,0x695549);
                Block(x,h-.09f,z,1,.18f,1,ground);
                if(Mathf.Abs(x)>6 || z>14 || z< -13)
                {
                    if(Rand(1)<.17f && !(z< -10 && Mathf.Abs(x)<7) && !(z>12 && Mathf.Abs(x)<4))Pine(x,h,z,2+Rand(5),Rand(1)<.25f?0xb64318:0x164940);
                }
                else if(Mathf.Abs(x)>1.6f)
                {
                    for(int j=0;j<7;j++)
                    {
                        float u=x+Rand(.9f)-.45f,v=z+Rand(.9f)-.45f,b=.09f+Rand(.26f);
                        Block(u,b/2,v,.065f,b,.065f,0x689032);
                        if(Rand(1)<.23f) Block(u,b,v,.12f,.1f,.12f,Rand(1)<.45f?0xffad21:0xffebe2);
                    }
                }
            }
            for(int j=0;j<19;j++)
                Block(Rand(46)-23,7+Rand(5),18+Rand(14),2+Rand(7),.4f+Rand(.6f),1.4f,0xffecd2);
            for(int side=-1;side<=1;side+=2)
            {
                Pine(side*5,0,-5,6,side==1?0xb33815:0x215341);
                Pine(side*7.55f,0,6,5,0x174537);
                for(int i=0;i<3;i++)Block(side*1.28f,.54f+i*.94f,11,1-i*.14f,.92f,1,0x485361);
                Block(side*1.28f,.88f,11,1.08f,.11f,1.08f,0xf69231);
                for(int k=0;k<2;k++)Block(side*.92f,.33f,k==0?-1.9f:3.9f,.22f,1.1f,.22f,0x603621);
            }
            for(int j=0;j<26;j++)
            {
                if(j%9==0)continue;
                float angle=j*360f/26;
                float x=-Mathf.Sin(angle*Mathf.Deg2Rad),y=Mathf.Cos(angle*Mathf.Deg2Rad);
                Block(1.85f*x,2.7f+1.85f*y,11,.415f,.54f,.7f,0x384256,255,angle);
                Block(1.53f*x,2.7f+1.53f*y,11,.36f,.1f,.74f,0x28fbe6,255,angle);
            }
            for(int k=0;k<82;k++)
            {
                float x=Rand(12)-6,z=Rand(21)-10;
                if(Mathf.Abs(x)>1 || (z>-2 && z<4))continue;
                Block(x,.009f,z,.12f+Rand(.31f),.023f,.16f+Rand(.24f),k%2==0?0xa8764d:0xefca88);
            }
            Bake("Sunfall");
            dial=Part(echoOre,16,transform);
            dial.position=valley+new Vector3(0,2.6f,11);
            for(int i=0;i<decks.Length;i++)
            {
                for(int j=0;j<4;j++) Block(0,-.085f,i-1.375f+j*.25f,1.82f,.17f,.234f,j%2==0?0xb4763f:0x955731);
                for(int s=-1;s<=1;s+=2)Block(s*.69f,-.22f,i-1,.15f,.25f,1,0x64351c);
                decks[i]=Bake("Bridge");
            }
            for(int i=0;i<4;i++)
            {
                var p=nodes[i];
                if(i<2)
                {
                    for(int k=0;k<3;k++)
                    {
                        float x=p.x+(k==2?0:k*.56f-.28f),y=k==2?.76f:.26f;
                        Block(x,y,p.z,.51f,.51f,1.4f,0x794126);
                        Block(x,y,p.z-.71f,.41f,.41f,.03f,0xefad5b);
                        Block(x,y,p.z-.735f,.23f,.23f,.03f,0xb76628);
                    }
                    caches[i]=Bake("Timber");
                }
                else
                {
                    caches[i]=Part(echoOre,16,transform);
                    caches[i].position=valley+p+Vector3.up*.68f;
                }
            }
        }
    }
}
