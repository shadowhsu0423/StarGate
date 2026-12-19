using UnityEngine;
using System.Collections.Generic;
using StarGate.World;

public sealed class SkyFerry
{
    readonly Transform drone, station, cargo;
    readonly Transform[] petals=new Transform[10];
    List<int> path=new List<int>();
    float progress;
    public int Loads {get;private set;}
    public bool Linked {get{return path.Count>0;}}
    static Transform Part(Transform parent,Vector3 p,Vector3 size,Material mat,PrimitiveType type=PrimitiveType.Sphere)
    {
        var obj=GameObject.CreatePrimitive(type);
        obj.GetComponent<Collider>().enabled=false;
        obj.transform.SetParent(parent,false);
        obj.transform.localPosition=p;
        obj.transform.localScale=size;
        obj.GetComponent<Renderer>().sharedMaterial=mat;
        return obj.transform;
    }
    public SkyFerry(Material brass,Material jade,Material coral)
    {
        drone=new GameObject("Sunskate").transform;
        Part(drone,Vector3.zero,new Vector3(.52f,.26f,.43f),brass);
        cargo=Part(drone,Vector3.up*.18f,Vector3.one*.24f,jade);
        for(int i=-1;i<=1;i+=2)
            Part(drone,new Vector3(0,.04f,.28f*i),new Vector3(.32f,.06f,.42f),jade).localRotation=Quaternion.Euler(i*25,0,0);
        station=new GameObject("Seed").transform;
        station.position=new Vector3(19.5f,14.6f,12.5f);
        Part(station,Vector3.zero,Vector3.one*.42f,brass);
        for(int i=0;i<10;i++)
        {
            petals[i]=Part(station,Vector3.zero,new Vector3(.27f,.88f,.16f),i%2==0?coral:jade);
            petals[i].localRotation=Quaternion.Euler(0,0,36*i);
        }
        Reset();
    }
    public void Reset(){Loads=0;path.Clear();progress=0;Tick(0);}
    public void Connect(List<int> next)
    {
        bool same=next.Count==path.Count;
        for(int i=0;same&&i<next.Count;i++)same=next[i]==path[i];
        if(!same)progress=0;
        path=next;Tick(0);
    }
    static Vector3 Point(int key){return new Vector3(ValeGrid.X(key)+.5f,13.42f,ValeGrid.Z(key)+.5f);}
    public void Tick(float dt)
    {
        int length=path.Count-1;
        if(Linked)
        {
            float prev=progress;
            progress+=dt*2.4f;
            if(prev<length&&progress>=length)Loads++;
            progress%=2*length;
            float at=Mathf.PingPong(progress,length);
            int n=Mathf.Min(length-1,(int)at);
            drone.position=Vector3.Lerp(Point(path[n]),Point(path[n+1]),at-n);
        }
        else drone.position=Point(ValeGrid.Key(13,12,12));
        cargo.gameObject.SetActive(!Linked||progress<length);
        for(int i=0;i<10;i++)
        {
            petals[i].gameObject.SetActive(i<Loads*2);
            petals[i].localPosition=petals[i].localRotation*Vector3.up*.6f;
        }
        if(Linked)station.Rotate(0,0,dt*12);
    }
}
