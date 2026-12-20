using System;
using System.IO;
using System.Collections.Generic;

namespace StarGate.World
{
    public enum Rune { None, Shale, Crystal, Wind }
    public enum GaleResult { Locked, MoveBed, Open, Confirm, Single, Double, Spent }
    public sealed partial class ValeGrid
    {
        const int GaleMagic=0x50410108;
        // Store both rolls before the challenge. A save never depends on the runtime RNG version.
        public Rune Primary {get;private set;}
        public Rune Bonus {get;private set;}
        public bool GaleOpen {get;private set;}
        public int RuneCount {get;private set;}
        public bool GaleSpent {get{return RuneCount!=0;}}
        public bool GaleReady {get{return EchoPick&&Block(33,5,20)==0&&!GaleOpen;}}
        public static int VentZ(int i){return 22+2*i;}
        public bool VentSealed(int i)
        {
            int z=VentZ(i);
            return Block(30,5,z)!=0||Block(30,4,z)==0;
        }
        public int SealedVents
        {
            get
            {
                if(!GaleOpen)return 0;
                int count=0;
                for(int i=0;i<3;i++)if(VentSealed(i))count++;
                return count;
            }
        }
        // The warning, visible stream and knockback stop at the same face.
        public int WindEnd(int i)
        {
            if(!GaleOpen||GaleSpent||VentSealed(i))return 30;
            for(int x=31;x<37;x++)if(Block(x,5,VentZ(i))!=0)return x;
            return 37;
        }
        public static bool InGale(float x,float y,float z)
        {
            return x>=30&&x<37&&y>=5&&y<10&&z>=21&&z<29;
        }
        public bool InJet(int i,float x,float y,float z)
        {
            return InGale(x,y,z)&&y<5.98f&&x<WindEnd(i)&&(int)z==VentZ(i);
        }
        public bool Equipped(Rune rune)
        {
            return EchoPick&&((RuneCount>=1&&Primary==rune)||(RuneCount==2&&Bonus==rune));
        }
        public float RuneSpeed(byte material)
        {
            if(material==2&&Equipped(Rune.Shale))return 1.4f;
            if(material==4&&Equipped(Rune.Crystal))return 1.55f;
            return 1;
        }
        static Rune DrawRune(Random rng,Rune exclude)
        {
            int[] weights={0,4,3,3};
            weights[(int)exclude]=0;
            int roll=rng.Next(weights[1]+weights[2]+weights[3]);
            for(int i=1;i<=3;i++)
            {
                roll-=weights[i];
                if(roll<0)return (Rune)i;
            }
            throw new InvalidOperationException();
        }
        void RollRunes(int seed)
        {
            var rng=new Random(seed);
            Primary=DrawRune(rng,Rune.None);
            Bonus=DrawRune(rng,Primary);
        }
        static IEnumerable<int> WindRoom()
        {
            for(int z=20;z<=28;z++)
            for(int x=z==20?33:30;x<=(z==20?33:36);x++)
            for(int y=5;y<=9;y++)yield return Key(x,y,z);
        }
        public GaleResult UnsealGale()
        {
            if(!GaleReady)return GaleResult.Locked;
            foreach(int k in WindRoom())
                if(Natural(k)&&Camp.Contains(X(k),k%32+1,Z(k)))return GaleResult.MoveBed;
            foreach(int k in WindRoom())if(Natural(k))Set(k,new byte[]{0});
            GaleOpen=true;
            history.Clear();packHistory.Clear();
            return GaleResult.Open;
        }
        public GaleResult TakeRunes(string file,bool confirmSingle)
        {
            if(GaleSpent)return GaleResult.Spent;
            int count=SealedVents;
            if(count<2)return GaleResult.Locked;
            if(count==2&&!confirmSingle)return GaleResult.Confirm;
            RuneCount=count-1;
            try{Save(file);}
            catch{RuneCount=0;throw;}
            history.Clear();packHistory.Clear();
            return RuneCount==1?GaleResult.Single:GaleResult.Double;
        }
        void WriteGale(BinaryWriter writer)
        {
            writer.Write((byte)Primary);writer.Write((byte)Bonus);
            writer.Write((byte)(GaleOpen?RuneCount+1:0));
        }
        void ReadGale(BinaryReader reader)
        {
            Primary=(Rune)reader.ReadByte();Bonus=(Rune)reader.ReadByte();
            int stage=reader.ReadByte();
            if(!EchoPlan||Primary==Bonus||(int)Primary<1||(int)Primary>3||
                (int)Bonus<1||(int)Bonus>3||stage>3)throw new InvalidDataException("Invalid wind chamber");
            GaleOpen=stage>0;RuneCount=Math.Max(0,stage-1);
        }
    }
}
