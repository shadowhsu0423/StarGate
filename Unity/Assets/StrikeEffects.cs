using UnityEngine;

// Small pooled, non-colliding chips and locally generated per-material impacts.
public sealed class StrikeEffects
{
    readonly Transform[] chips=new Transform[24];
    readonly Vector3[] speed=new Vector3[24];
    readonly float[] life=new float[24];
    readonly Material[] colors;
    readonly AudioSource sound;
    readonly AudioClip[] tones=new AudioClip[5];
    readonly Material ground;
    readonly System.Random random=new System.Random(106);
    int next;
    public StrikeEffects(Camera camera,Material surface,Material[] paint)
    {
        ground=surface;
        colors=paint;
        var root=new GameObject("Chips").transform;
        for(int i=0;i<chips.Length;i++)
        {
            var chip=GameObject.CreatePrimitive(PrimitiveType.Cube);
            chip.SetActive(false);
            chip.GetComponent<Collider>().enabled=false;
            chips[i]=chip.transform;
            chips[i].SetParent(root,false);
        }
        camera.gameObject.AddComponent<AudioListener>();
        sound=camera.gameObject.AddComponent<AudioSource>();
        sound.playOnAwake=false;
        float[] hz={0,103,375,183,827};
        for(int i=1;i<5;i++)
        {
            const int rate=24000;
            var samples=new float[rate/6];
            float noise=0;
            for(int j=0;j<samples.Length;j++)
            {
                float t=(float)j/rate;
                noise=Mathf.Lerp(noise,(float)random.NextDouble()*2-1,i==1?.28f:.77f);
                float ring=Mathf.Sin(2*Mathf.PI*hz[i]*t)*Mathf.Exp(-(i==4?30:60)*t);
                samples[j]=(.35f*ring+.58f*noise*Mathf.Exp(-52*t))*Mathf.Min(1,t*900);
            }
            tones[i]=AudioClip.Create("Strike "+i,samples.Length,1,rate,false);
            tones[i].SetData(samples,0);
        }
    }
    public void Clear(){ground.SetFloat("_Fracture",0);}
    public void Crack(Vector3Int block,Vector3 point,float progress)
    {
        ground.SetVector("_BlockCenter",(Vector3)block+Vector3.one*.5f);
        ground.SetVector("_Impact",point);
        ground.SetFloat("_Fracture",progress);
    }
    public void Hit(Vector3 position,Vector3 normal,byte mat,bool broken)
    {
        sound.PlayOneShot(tones[mat],broken?.44f:.22f);
        for(int count=broken?11:3;count>0;count--)
        {
            int i=next++%chips.Length;
            var t=chips[i];
            t.GetComponent<Renderer>().sharedMaterial=colors[mat];
            t.position=position+normal*.075f;
            t.localScale=Vector3.one*(broken?.092f:.056f);
            t.gameObject.SetActive(true);
            speed[i]=normal*1.5f+Vector3.up*1.15f+
                new Vector3((float)random.NextDouble()-.5f,(float)random.NextDouble()-.5f,(float)random.NextDouble()-.5f)*2.9f;
            life[i]=broken?.33f:.20f;
        }
    }
    public void Tick(float dt)
    {
        for(int i=0;i<chips.Length;i++)
        {
            if(life[i]<=0)continue;
            life[i]-=dt;
            if(life[i]<=0){chips[i].gameObject.SetActive(false);continue;}
            speed[i]+=Vector3.down*(18*dt);
            chips[i].position+=speed[i]*dt;
            chips[i].Rotate(230*dt,480*dt,0);
            if(life[i]<.1f)chips[i].localScale*=Mathf.Max(.01f,life[i]/(life[i]+dt));
        }
    }
}
