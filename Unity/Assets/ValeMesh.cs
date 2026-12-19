using UnityEngine;
using System.Collections.Generic;
using StarGate.World;

public sealed class ValeMesh
{
    readonly List<Vector3> points=new List<Vector3>();
    readonly List<Color32> colors=new List<Color32>();
    readonly List<Vector4> bevel=new List<Vector4>();
    readonly List<int> faces=new List<int>();
    static readonly Color32[] palette={default,default,new Color32(225,168,89,255),new Color32(141,66,39,255),new Color32(40,222,203,255)};
    static readonly Vector3Int[] dirs={Vector3Int.up,Vector3Int.down,Vector3Int.left,Vector3Int.right,Vector3Int.forward,Vector3Int.back};
    ValeGrid grid;
    bool soften;
    float Edge(Vector3 p)
    {
        return soften&&grid.Block((int)p.x,(int)p.y,(int)p.z)==0?0f:1f;
    }
    void Face(Vector3 origin,Vector3 normal,float size,byte mat)
    {
        Vector3 u=(normal.y==0?Vector3.up:Vector3.right)*(.5f*size);
        Vector3 v=Vector3.Cross(normal,u);
        Vector3 mid=origin+(Vector3.one+normal)*(.5f*size);
        int n=points.Count;
        points.Add(mid-u-v);
        points.Add(mid+u-v);
        points.Add(mid+u+v);
        points.Add(mid-u+v);
        // Interpolated distances only to exposed edges. Joined blocks have no seam.
        float a=size==1?Edge(origin-u*2):1,b=size==1?Edge(origin+u*2):1;
        float c=size==1?Edge(origin-v*2):1,d=size==1?Edge(origin+v*2):1;
        bevel.Add(new Vector4(a,1,c,1));
        bevel.Add(new Vector4(1,b,c,1));
        bevel.Add(new Vector4(1,b,1,d));
        bevel.Add(new Vector4(a,1,1,d));
        for(int i=0;i<4;i++)colors.Add(palette[mat]);
        faces.Add(n);faces.Add(n+1);faces.Add(n+2);
        faces.Add(n);faces.Add(n+2);faces.Add(n+3);
    }
    public Mesh Build(ValeGrid world,int cx,int cz,bool natural)
    {
        grid=world;soften=natural;
        for(int x=cx*32;x<cx*32+32;x++)
        for(int z=cz*32;z<cz*32+32;z++)
        for(int y=0;y<32;y++)
        {
            byte b=world.Block(x,y,z);
            if(b==0)continue;
            var pos=new Vector3Int(x,y,z);
            foreach(var d in dirs)
            {
                var other=pos+d;
                byte neighbor=world.Block(other.x,other.y,other.z);
                if(b!=ValeGrid.Mixed&&neighbor!=ValeGrid.Mixed)
                {
                    if(neighbor==0)Face(pos,d,1,b);
                    continue;
                }
                for(int i=0;i<512;i++)
                {
                    var offset=new Vector3Int(i&7,i>>6,(i>>3)&7);
                    if(b!=ValeGrid.Mixed&&Vector3Int.Min(offset+d,Vector3Int.one*7)==offset+d&&Vector3Int.Max(offset+d,Vector3Int.zero)==offset+d)continue;
                    var a=pos*8+offset;
                    byte mat=grid.Read(a.x,a.y,a.z);
                    var t=a+d;
                    if(mat!=0&&grid.Read(t.x,t.y,t.z)==0)Face((Vector3)a/8,d,.125f,mat);
                }
            }
        }
        var mesh=new Mesh{indexFormat=UnityEngine.Rendering.IndexFormat.UInt32};
        mesh.SetVertices(points);mesh.SetUVs(0,bevel);mesh.SetColors(colors);mesh.SetTriangles(faces,0);mesh.RecalculateNormals();
        return mesh;
    }
}
