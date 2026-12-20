using UnityEngine;
using System.Collections.Generic;

// Decorative geometry only. Rebuild on the same chunk as the terrain.
public sealed class Landmarks
{
    readonly List<Vector3> points=new List<Vector3>();
    readonly List<int>[] faces={new List<int>(),new List<int>(),new List<int>(),new List<int>(),new List<int>()};

    void Cone(Vector3 root,float height,float radius,int tone)
    {
        for(int i=0;i<8;i++)
        {
            float a=i*Mathf.PI/4, b=(i+1)*Mathf.PI/4;
            int n=points.Count;
            points.Add(root+new Vector3(Mathf.Cos(a),0,Mathf.Sin(a))*radius);
            points.Add(root+Vector3.up*height);
            points.Add(root+new Vector3(Mathf.Cos(b),0,Mathf.Sin(b))*radius);
            faces[tone].Add(n); faces[tone].Add(n+1); faces[tone].Add(n+2);
        }
    }

    public Mesh Grove(MeshCollider ground,int cx,int cz)
    {
        var rng=new System.Random(8923+cx*17+cz*71);
        for(int i=0;i<82;i++)
        {
            float x=cx*32+(float)rng.NextDouble()*32,z=cz*32+(float)rng.NextDouble()*32;
            float size=1.7f+(float)rng.NextDouble()*4.3f;
            if(Mathf.Abs(x-16-4*Mathf.Sin((z-8)*.1f))<6)continue;
            if(x>8&&x<13&&z>10&&z<19)continue;
            // A rebuild after opening the vault must not plant conifers on the steps.
            if(x>21.5f&&x<31.6f&&z>14.4f&&z<19.6f)continue;
            // Keep the two chambers and their entrances clear, including crown overhang.
            if(x>28&&x<39&&z>12&&z<31)continue;
            if(x>10&&x<23&&z> -2&&z<9)continue;
            RaycastHit hit;
            if(!ground.Raycast(new Ray(new Vector3(x,40,z),Vector3.down),out hit,45)||hit.normal.y<.69f)continue;
            Vector3 foot=hit.point;
            Cone(foot-Vector3.up*.4f,size*.96f,size*.052f,0);
            bool gold=i%8==0;
            for(int k=0;k<3;k++)
                Cone(foot+Vector3.up*size*(.13f+.21f*k),size*(.58f-.054f*k),
                    size*(.247f-.051f*k),gold?3+k/2:1+k/2);
        }
        var mesh=new Mesh();
        mesh.SetVertices(points);
        mesh.subMeshCount=faces.Length;
        for(int i=0;i<faces.Length;i++)mesh.SetTriangles(faces[i],i);
        mesh.RecalculateNormals();
        return mesh;
    }

    // A visual orientation marker beyond the trial boundary.
    public static void Arch(Material brass,Material jade)
    {
        Vector3 center=new Vector3(17,20,68);
        for(int i=0;i<48;i++)
        {
            if(i<5||i>43)continue;
            var rot=Quaternion.Euler(0,0,i*7.5f);
            for(int j=0;j<2;j++)
            {
                var part=GameObject.CreatePrimitive(PrimitiveType.Cube);
                part.GetComponent<Collider>().enabled=false;
                part.transform.SetPositionAndRotation(center+rot*Vector3.up*(j==0?12:10.9f),rot);
                part.transform.localScale=j==0?new Vector3(1.56f,1.7f,2):new Vector3(1.41f,.43f,1.8f);
                part.GetComponent<Renderer>().sharedMaterial=j==0?brass:jade;
            }
        }
        for(int i=-1;i<=1;i++)
        {
            var shard=GameObject.CreatePrimitive(PrimitiveType.Cube);
            shard.GetComponent<Collider>().enabled=false;
            shard.transform.position=center+new Vector3(i*2.5f,14-Mathf.Abs(i),0);
            shard.transform.localScale=new Vector3(1.1f,3,1.1f);
            shard.transform.rotation=Quaternion.Euler(0,35,-i*24);
            shard.GetComponent<Renderer>().sharedMaterial=brass;
        }
    }
}
