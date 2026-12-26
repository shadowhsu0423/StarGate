using UnityEngine;
namespace StarGate.Vault
{
    public sealed partial class VaultGame
    {
        Transform guard, warning, arc, prize;
        readonly Transform[] fists = new Transform[2];
        Material ember, shell, flash;
        float stateTime, enemyFlash, charge, stun, dropAge, revealTime;
        int health;
        bool awake, won, claimed;
        Vector3 enemyPos;
        const float Impact=2.34f;

        Material Tint(float r,float g,float b,float glow=0)
        {
            Material m=new Material(Surface(6));
            m.SetVector("_Tint",new Vector4(r,g,b,glow));
            return m;
        }
        Transform Piece(Transform parent,Vector3 at,Vector3 extent,Material mat,float angle=0,bool gem=false)
        {
            var tr=Anchor("Shard",Vector3.zero);
            tr.SetParent(parent,false);tr.localPosition=at;
            tr.localRotation=Quaternion.Euler(0,gem?35:0,angle);
            tr.localScale=extent;
            var mesh=new Mesh();
            if(gem)
            {
                var verts=new Vector3[24];
                var indices=new int[24];
                for(int j=0;j<8;j++)
                {
                    float a=j*Mathf.PI*.5f,b=a+Mathf.PI*.5f;
                    verts[j*3]=Vector3.up*(j<4?.6f:-.6f);
                    verts[j*3+1]=new Vector3(Mathf.Cos(a),0,Mathf.Sin(a))*.55f;
                    verts[j*3+2]=new Vector3(Mathf.Cos(b),0,Mathf.Sin(b))*.55f;
                    for(int l=0;l<3;l++) indices[j*3+l]=j*3+(j>=4?l:(3-l)%3);
                }
                mesh.vertices=verts;mesh.triangles=indices;mesh.RecalculateNormals();
                tr.gameObject.AddComponent<MeshFilter>().sharedMesh=mesh;
                tr.gameObject.AddComponent<MeshRenderer>().sharedMaterial=mat;
            }
            else
            {
                var box=GameObject.CreatePrimitive(PrimitiveType.Cube);
                Destroy(box.GetComponent<Collider>());
                box.transform.SetParent(tr,false);
                box.GetComponent<MeshRenderer>().sharedMaterial=mat;
            }
            return tr;
        }
        Transform Ring(Transform parent,float span,Material mat)
        {
            var ring=Anchor("Echo",Vector3.zero,parent);
            for(int j=0;j<48;j++)
            {
                float a=j*Mathf.PI*2/48;
                var part=Piece(ring,new Vector3(Mathf.Sin(a),0,Mathf.Cos(a)),new Vector3(.108f,.021f,.021f),mat);
                part.localRotation=Quaternion.Euler(0,a*Mathf.Rad2Deg,0);
            }
            ring.localScale=new Vector3(span,1,span);
            return ring;
        }
        void CreateGuardian()
        {
            MakeBurst();
            guard=Anchor("Rift warden",Vector3.zero);
            shell=Tint(.073f,.089f,.16f);
            ember=Tint(1,.12f,.014f,3);
            flash=Tint(.07f,.83f,1,4);
            CreateSeals();
            CreateBeam();
            var gold=Tint(.79f,.35f,.084f);
            var steel=Tint(.19f,.23f,.36f);
            Piece(guard,Vector3.zero,new Vector3(1.09f,1.63f,.84f),shell,0,true);
            Piece(guard,new Vector3(0,0,.34f),new Vector3(.7f,1,.5f),gold,0,true);
            Piece(guard,new Vector3(0,.73f,.12f),new Vector3(.62f,.46f,.51f),shell);
            Piece(guard,new Vector3(0,.74f,.39f),new Vector3(.47f,.053f,.065f),ember);
            for(int i=0;i<2;i++)
            {
                int s=i==0?-1:1;
                Piece(guard,new Vector3(.38f*s,.94f,.12f),new Vector3(.18f,.66f,.21f),gold,-32*s,true);
                Piece(guard,new Vector3(.47f*s,.25f,0),new Vector3(.36f,.69f,.73f),steel,-28*s);
                var arm=fists[i]=Anchor("Fist",Vector3.zero,guard);
                Piece(arm,Vector3.zero,new Vector3(.54f,.65f,.53f),shell,12*s);
                Piece(arm,new Vector3(0,.13f,0),new Vector3(.57f,.067f,.59f),gold,12*s);
                Piece(arm,new Vector3(0,.02f,.31f),new Vector3(.23f,.4f,.19f),ember,0,true);
                for(int j=-1;j<=1;j++) Piece(arm,new Vector3(j*.18f,-.38f,.09f),new Vector3(.19f,.49f,.23f),steel,-9*s,true);
            }
            warning=Ring(transform,Impact,ember);
            prize=Anchor("Echo shard",Vector3.zero);
            using(var r=new System.IO.BinaryReader(new System.IO.MemoryStream(echoShard.bytes)))
            {
                var jewel=ReadMesh(r,"SG2 Echo shard");
                if(r.BaseStream.Position!=r.BaseStream.Length || jewel.triangles.Length!=408)
                    throw new System.IO.InvalidDataException("Echo shard");
                prize.gameObject.AddComponent<MeshFilter>().sharedMesh=jewel;
                prize.gameObject.AddComponent<MeshRenderer>().sharedMaterial=Surface(2);
            }
            arc=Anchor("Spear trail",Vector3.zero);
            for(int j=-9;j<=9;j++)
            {
                float a=j*.107f;
                var shard=Piece(arc,new Vector3(Mathf.Sin(a)*1.72f,-a*.32f,Mathf.Cos(a)*1.72f),new Vector3(.32f,.055f,.09f),flash,0,true);
                shard.localRotation=Quaternion.Euler(0,a*Mathf.Rad2Deg,-11);
            }
        }
        void ResetEnemy()
        {
            ResetSeals();
            CancelBeam();
            beamRest=0;
            sparkTime=0;
            burst.enabled=false;
            awake=won=claimed=false;
            health=7; stateTime=charge=enemyFlash=stun=dropAge=revealTime=0;
            enemyPos=new Vector3(1.2f,0,2.6f);
            guard.gameObject.SetActive(false);arc.gameObject.SetActive(false);
            warning.gameObject.SetActive(false);prize.gameObject.SetActive(false);
            Shader.SetGlobalFloat("_Cleared",0);
            Shader.SetGlobalVector("_Keeper",Vector4.zero);
        }
        bool ClearStrike(Vector3 target)
        {
            return !Physics.Linecast(pos+Vector3.up,target+Vector3.up*(Ground(target)+1f),1<<9,QueryTriggerInteraction.Ignore);
        }
        void Swing()
        {
            Vector3 to=Flat(enemyPos-pos);
            bool reach=awake && health>0 && to.magnitude<2.95f &&
                Vector3.Dot(to.normalized,Quaternion.Euler(0,yaw,0)*Vector3.forward)>.25f && ClearStrike(enemyPos);
            heading=reach?Angle(to):yaw;
            Play(0,.28f);
            if(hunting){StrikeScout();return;}
            if(!reach) return;
            TriggerBurst(to.normalized);
            health--;cuts++;enemyFlash=.17f;
            if(cuts==4)
            {
                Play(6,.32f);
                scatter=.4f;
                originHit=guard.position+guard.forward*.62f;
                chips.rotation=guard.rotation;
            }
            Play(2,.34f);
            if(health==0)
            {
                won=true;charge=0;
                CancelBeam();
                RollDrop();
                guard.gameObject.SetActive(false);
                prize.gameObject.SetActive(true);
                Play(5,.42f);
            }
        }
        void Enemy(float dt)
        {
            arc.gameObject.SetActive(attack>.27f);
            arc.SetPositionAndRotation(pos+Vector3.up,Quaternion.Euler(0,heading+(attack-.35f)*180,0));
            if(!awake && pos.z>-3.82f)
            {
                awake=true;
                guard.gameObject.SetActive(true);
                Play(6,.41f);
            }
            TickChips(dt);
            if(!awake) return;
            stateTime+=dt;
            enemyFlash=Mathf.Max(0,enemyFlash-dt);
            stun-=dt;
            Vector3 to=Flat(pos-enemyPos);
            float dist=to.magnitude;
            if(won)
            {
                warning.gameObject.SetActive(false);
                dropAge+=dt;
                revealTime=Mathf.Max(0,revealTime-dt);
                // Let the stone clear the silhouette before settling within pickup reach.
                float lift=Mathf.SmoothStep(0,1,Mathf.Clamp01(dropAge/.32f))*
                    (1-Mathf.SmoothStep(0,1,Mathf.Clamp01((dropAge-.55f)/.48f)));
                prize.position=enemyPos+Vector3.up*(Ground(enemyPos)+1.02f+1.45f*lift+.09f*Mathf.Sin(t*3));
                prize.rotation=Quaternion.Euler(0,t*110,0);
                prize.localScale=Vector3.one*Mathf.SmoothStep(.15f,1,Mathf.Clamp01(dropAge*4));
                if(!claimed && dropAge>=.72f && life>0 && dist<1.31f &&
                    Mathf.Abs(pos.y-Ground(enemyPos))<1.5f && ClearStrike(enemyPos) && CollectOnce())
                {
                    claimed=true;
                    revealTime=1.7f;
                    Play(5,.39f);
                    prize.gameObject.SetActive(false);
                }
                Shader.SetGlobalFloat("_Cleared",claimed?1:.2f);
                Shader.SetGlobalVector("_Keeper",Vector4.zero);
                return;
            }
            bool casting=UpdateBeam(dt,to,dist);
            if(!casting && life>0 && stun<=0 && stateTime>.76f)
            {
                if(charge>0)
                {
                    charge+=dt;
                    if(charge>=1)
                    {
                        if(dist<Impact && dash<=0 && pos.y-Ground(pos)<.66f && ClearStrike(enemyPos))
                        {
                            Hurt();
                        }
                        Play(3,.6f);
                        charge=0;stun=challenge>0?.84f:1.1f;
                    }
                }
                else if(dist<1.83f && ClearStrike(enemyPos)) {charge=.001f;Play(6,.33f);}
                else
                {
                    var from=enemyPos+Vector3.up*Ground(enemyPos);
                    enemyPos=Flat(Move(from,to.normalized*Mathf.Min(dist,dt*(challenge>0?2.62f:2.16f))));
                }
            }
            float rise=Mathf.SmoothStep(-2,0,Mathf.Clamp01(stateTime*1.5f));
            float ground=Ground(enemyPos);
            guard.position=enemyPos+Vector3.up*(ground+1.52f+rise+.1f*Mathf.Sin(t*3)-.15f*charge- .29f*Mathf.Max(0,stun));
            guard.rotation=Quaternion.Euler(0,Angle(casting?beamDir:to),0);
            OpenShell(dt);
            for(int i=0;i<2;i++) fists[i].localPosition=new Vector3((i==0?-1:1)*(.86f-charge*.33f),.06f+charge*.98f-Mathf.Clamp01(stun)*.49f,.14f+charge*.45f);
            shell.SetVector("_Tint",enemyFlash>.052f?new Vector4(.14f,.33f,.49f,.52f):new Vector4(.073f,.089f,.16f,0));
            ember.SetVector("_Tint",new Vector4(1,.081f,.008f,2+charge*5));
            warning.gameObject.SetActive(charge>0 || stun>.83f);
            warning.position=enemyPos+Vector3.up*(Mathf.Max(0,ground)+.1f+.23f*(1-charge));
            Shader.SetGlobalVector("_Keeper",new Vector4(enemyPos.x,1,enemyPos.z,charge+.055f));
        }
    }
}
