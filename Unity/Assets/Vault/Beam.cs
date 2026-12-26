using UnityEngine;

namespace StarGate.Vault
{
    public sealed partial class VaultGame
    {
        public TextAsset echoCrown;
        Transform beam,crown;
        Material ray;
        float beamTime,beamRest;
        Vector3 beamDir;
        const float Freeze=.75f,Fire=1.15f;
        void CreateBeam()
        {
            ray=Tint(1,.08f,.02f,1);
            beam=Piece(transform,Vector3.zero,Vector3.one,ray);
            crown=Part(echoCrown,192,guard);
            crown.localPosition=new Vector3(0,.17f,.87f);
        }
        void CancelBeam()
        {
            beamTime=0;
            beam.gameObject.SetActive(false);
            crown.gameObject.SetActive(false);
        }
        void Hurt()
        {
            if(Worn==ward && gear.Use("ring",1)){breakNotice=1.35f;Play(2,.46f);return;}
            if(shield>0){shield--;Play(2,.46f);}
            else {life--;hit=1;Play(4,.64f);}
        }
        bool UpdateBeam(float dt,Vector3 to,float distance)
        {
            beamRest-=dt;
            if(beamTime<=0)
            {
                if(challenge==0 || life==0 || beamRest>0 || charge>0 || stun>0 ||
                   stateTime<.8f || distance<3.15f || distance>8 || !ClearStrike(enemyPos))return false;
                beamDir=to.normalized;
                beam.gameObject.SetActive(true);
                crown.gameObject.SetActive(true);
                Play(6,.32f);
            }
            float prev=beamTime;
            beamTime+=dt;
            if(prev<Freeze && distance>.01f)beamDir=to.normalized;
            if(prev<Freeze && beamTime>=Freeze)Play(2,.22f);
            bool firing=beamTime>=Fire;
            float height=Ground(enemyPos)+1.05f;
            Vector3 from=enemyPos+Vector3.up*height;
            float length=Physics.Raycast(from,beamDir,out var wall,9,1<<9,QueryTriggerInteraction.Ignore)?wall.distance:9;
            float width=firing?.34f:beamTime>=Freeze?.125f:.05f;
            beam.SetPositionAndRotation(from+beamDir*(length*.5f),Quaternion.LookRotation(beamDir));
            beam.localScale=new Vector3(width,width,length);
            ray.SetVector("_Tint",firing?new Vector4(1,.64f,.17f,6):beamTime>=Freeze?
                new Vector4(1,.055f,.01f,4):new Vector4(1,.35f,.025f,2));
            crown.localScale=Vector3.one*(.41f+.4f*Mathf.Min(1,beamTime/Fire));
            crown.localRotation=Quaternion.Euler(90,0,beamTime*225);
            if(prev<Fire && firing)
            {
                float along=Vector3.Dot(to,beamDir);
                if(along>0 && along<length && (to-beamDir*along).sqrMagnitude<=.38f*.38f &&
                   height>=pos.y && height<=pos.y+1.85f && dash<=0 && life>0)Hurt();
                Play(3,.58f);
            }
            if(beamTime>=Fire+.16f)
            {
                CancelBeam();
                beamRest=4.5f;
                stun=.68f;
                return false;
            }
            return true;
        }
    }
}
