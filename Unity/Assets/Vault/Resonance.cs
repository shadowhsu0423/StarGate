using UnityEngine;
using System.IO;

namespace StarGate.Vault
{
    public sealed partial class VaultGame
    {
        public TextAsset echoSeal, echoCore, echoRings, echoChips;
        Transform seals, rings, chips;
        Vector3 originHit;
        float scatter;
        readonly Transform[] plates=new Transform[2];
        bool activated;
        float pulse, opening;

        Transform Part(TextAsset asset,int triangles,Transform parent)
        {
            var part=Anchor(asset.name,parent.position,parent);
            using(var reader=new BinaryReader(new MemoryStream(asset.bytes)))
            {
                var mesh=ReadMesh(reader,asset.name);
                if(reader.BaseStream.Position!=reader.BaseStream.Length || mesh.triangles.Length!=triangles*3)
                    throw new InvalidDataException(asset.name);
                part.gameObject.AddComponent<MeshFilter>().sharedMesh=mesh;
                part.gameObject.AddComponent<MeshRenderer>().sharedMaterial=Surface(2);
            }
            return part;
        }
        void TickChips(float dt)
        {
            if(scatter<=0) return;
            scatter=Mathf.Max(0,scatter-dt);
            float u=1-scatter/.4f;
            chips.gameObject.SetActive(scatter>0);
            chips.position=originHit+Vector3.up*(1.35f*u-2.55f*u*u);
            chips.localScale=Vector3.one*(.24f+1.1f*u)*Mathf.Clamp01((1-u)*4);
        }
        void CreateSeals()
        {
            var core=Part(echoCore,208,guard);
            core.localPosition=new Vector3(0,0,.465f);
            core.localScale=new Vector3(.49f,.60f,.34f);
            rings=Part(echoRings,128,guard);
            rings.localPosition=new Vector3(0,0,.45f);
            chips=Part(echoChips,128,transform);
            seals=Anchor("Altar seals",center);
            Mesh stamp;
            using(var reader=new BinaryReader(new MemoryStream(echoSeal.bytes)))
            {
                stamp=ReadMesh(reader,"SG2 plate");
                if(reader.BaseStream.Position!=reader.BaseStream.Length || stamp.triangles.Length!=1368)
                    throw new InvalidDataException("Echo seal");
            }
            var mat=Surface(2);
            for(int i=0;i<8;i++)
            {
                var angle=Quaternion.Euler(0,45*i,0);
                var tile=Anchor("Seal",center+angle*Vector3.back*2.24f,seals);
                tile.rotation=angle;
                tile.localScale=new Vector3(.36f,.35f,.34f);
                tile.gameObject.AddComponent<MeshFilter>().sharedMesh=stamp;
                tile.gameObject.AddComponent<MeshRenderer>().sharedMaterial=mat;
            }
            var iron=Tint(.105f,.17f,.31f);
            var trim=Tint(.89f,.47f,.08f,.12f);
            for(int i=0;i<2;i++)
            {
                int side=i*2-1;
                var half=plates[i]=Anchor("Cuirass",guard.position,guard);
                Piece(half,Vector3.zero,new Vector3(.335f,.78f,.135f),iron);
                Piece(half,new Vector3(-.15f*side,0,.073f),new Vector3(.035f,.79f,.024f),trim);
                Piece(half,new Vector3(0,.155f,.067f),new Vector3(.31f,.045f,.029f),trim,24*side);
                Piece(half,new Vector3(0,-.205f,.067f),new Vector3(.31f,.045f,.029f),trim,-24*side);
            }
        }
        void ResetSeals()
        {
            activated=false;
            scatter=0;
            chips.gameObject.SetActive(false);
            pulse=opening=0;
            OpenShell(0);
            seals.position=center+Vector3.up*1.163f;
            Shader.SetGlobalVector("_Resonance",Vector4.zero);
        }
        void OpenShell(float dt)
        {
            // Never restore armour during a dodge. These plates have no gameplay collider.
            opening=Mathf.MoveTowards(opening,cuts>=4?1:cuts>=2?.28f:0,dt*4);
            rings.gameObject.SetActive(opening>.7f);
            rings.localScale=Vector3.one*(.69f+.062f*Mathf.Sin(t*7));
            rings.localRotation=Quaternion.Euler(90,0,t*72);
            for(int i=0;i<plates.Length;i++)
            {
                int side=i*2-1;
                plates[i].localPosition=new Vector3(side*(.18f+.32f*opening),-.09f*opening,.737f-.35f*opening);
                plates[i].localRotation=Quaternion.Euler(0,side*43*opening,side*27*opening);
            }
        }
        void TickSeals(float dt)
        {
            if(!activated && claimed && !airborne && life>0 && Flat(pos-center).sqrMagnitude<=2.85f*2.85f)
            {
                activated=true;
                pulse=1;
                Play(5,.6f);
            }
            if(pulse<=0) return;
            pulse=Mathf.Max(0,pulse-dt/1.6f);
            float progress=1-pulse;
            seals.position=center+Vector3.up*(1.163f-.05f*Mathf.SmoothStep(0,1,progress*6));
            Shader.SetGlobalVector("_Resonance",new Vector4(center.x,center.z,1.85f+progress*8,Mathf.Min(1,pulse*3)));
        }
    }
}
