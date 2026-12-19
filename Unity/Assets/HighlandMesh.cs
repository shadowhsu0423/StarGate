using System.Collections.Generic;
using UnityEngine;
using StarGate.World;

// Six tetrahedra share the 0-to-7 diagonal. Every adjacent cube splits shared
// faces the same way, even where its vertices belong to another chunk.
public sealed class HighlandMesh
{
    static readonly int[] Tets = {0,1,3,7, 0,3,2,7, 0,2,6,7, 0,6,4,7, 0,4,5,7, 0,5,1,7};
    readonly Vector3[] p=new Vector3[8], grad=new Vector3[8];
    readonly float[] d=new float[8];
    readonly int[] inside=new int[4], outside=new int[4];
    readonly List<Vector3> verts=new List<Vector3>(), normals=new List<Vector3>();
    readonly List<int> indices=new List<int>();
    readonly Dictionary<long,int> crossings=new Dictionary<long,int>();
    readonly long[] keys=new long[8];

    int Edge(int a,int b)
    {
        if(keys[a]>keys[b]){int tmp=b;b=a;a=tmp;}
        long edge=(keys[a]<<32)|keys[b];
        int i;
        if(crossings.TryGetValue(edge,out i))return i;
        float t=d[a]/(d[a]-d[b]);
        i=verts.Count;
        crossings.Add(edge,i);
        verts.Add(Vector3.Lerp(p[a],p[b],t));
        Vector3 n=Vector3.Lerp(grad[a],grad[b],t);
        normals.Add(n.sqrMagnitude<1e-8f ? Vector3.up : n.normalized);
        return i;
    }

    void Face(int a,int b,int c,Vector3 outward)
    {
        var normal=Vector3.Cross(verts[b]-verts[a],verts[c]-verts[a]);
        bool flip=Vector3.Dot(normal,outward)<0;
        indices.Add(a);indices.Add(flip?c:b);indices.Add(flip?b:c);
    }

    void Cut(int start)
    {
        int n=0,m=0;
        for(int j=start;j<start+4;j++)
        {
            int k=Tets[j];
            if(d[k]>0)inside[n++]=k;else outside[m++]=k;
        }
        if(n==0||m==0)return;
        int a=inside[0],b=outside[0];
        Vector3 outward=p[b]-p[a];
        int ab=Edge(a,b);
        if(n==1)Face(ab,Edge(a,outside[1]),Edge(a,outside[2]),outward);
        else if(m==1)Face(ab,Edge(inside[1],b),Edge(inside[2],b),outward);
        else
        {
            int c=inside[1],e=outside[1],ce=Edge(c,e);
            Face(ab,Edge(a,e),ce,outward);
            Face(ab,ce,Edge(c,b),outward);
        }
    }

    public Mesh Build(Highlands h,int cx,int cz)
    {
        for(int x=cx*32;x<cx*32+32;x++)
        for(int z=cz*32;z<cz*32+32;z++)
        for(int y=0;y<Highlands.Top;y++)
        {
            int mask=0;
            for(int i=0;i<8;i++)
            {
                int u=x+(i&1),v=y+((i>>1)&1),w=z+(i>>2);
                d[i]=h.Sample(u,v,w);
                if(d[i]>0)mask|=1<<i;
            }
            if(mask==0||mask==255)continue;
            for(int i=0;i<8;i++)
            {
                int u=x+(i&1),v=y+((i>>1)&1),w=z+(i>>2);
                p[i]=new Vector3(u,v,w);
                keys[i]=Highlands.Key(u,v,w);
                grad[i]=new Vector3(h.Sample(u-1,v,w)-h.Sample(u+1,v,w),
                    h.Sample(u,v-1,w)-h.Sample(u,v+1,w),h.Sample(u,v,w-1)-h.Sample(u,v,w+1));
            }
            for(int i=0;i<Tets.Length;i+=4)Cut(i);
        }
        var mesh=new Mesh { indexFormat=UnityEngine.Rendering.IndexFormat.UInt32 };
        mesh.SetVertices(verts);
        mesh.SetNormals(normals);
        mesh.SetTriangles(indices,0);
        return mesh;
    }
}
