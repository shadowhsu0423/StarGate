using System;
using System.IO;
namespace StarGate.World
{
    public enum HuntPhase { Idle, Aim, Open, Down }
    public enum HuntEvent { None, Strike, Miss, Hurt, Lost, Break }
    public sealed class Hunt
    {
        public int Wins {get;private set;}
        public int Xp {get;private set;}
        public int Best {get;private set;}
        public int Streak {get;private set;}
        public int Level {get{return Xp>=24?5:Xp>=15?4:Xp>=8?3:Xp>=3?2:1;}}
        public int Next {get{return Level==5?24:Level*(Level+2);}}
        public bool Sweeper {get{return Wins%2==0;}}
        public HuntPhase Phase {get;private set;}
        public int Hp {get;private set;}
        public int Lives {get;private set;}
        public int Left {get;private set;}
        public int Drop {get;private set;}
        bool first,braced;
        public bool Braced {get{return Phase==HuntPhase.Aim&&braced;}}
        // A quick hit does not postpone the incoming attack or retarget it.
        public HuntEvent QuickStrike()
        {
            if(Phase!=HuntPhase.Aim||braced)return HuntEvent.None;
            braced=true;
            Hp=Math.Max(0,Hp-1-(first&&Best>=2?1:0));first=false;
            if(Hp>0)return HuntEvent.Strike;
            Phase=HuntPhase.Down;return HuntEvent.Break;
        }
        public static int Tier(int roll,int streak)
        {
            if(roll<0||roll>99||streak<0||streak>4)throw new ArgumentOutOfRangeException();
            return streak==4?(roll<75?2:3):roll<60?1:roll<90?2:3;
        }
        internal bool Begin(int roll)
        {
            if(Phase!=HuntPhase.Idle)return false;
            Drop=Tier(roll,Streak);
            Hp=3+Math.Min(Wins,5)+(Sweeper?0:1);
            Lives=Best==3?4:3;
            first=true;Aim();
            return true;
        }
        void Aim(){braced=false;Phase=HuntPhase.Aim;Left=Sweeper?1450:1050;}
        public void Leave(){Phase=HuntPhase.Idle;Left=Hp=Lives=Drop=0;}
        public HuntEvent Tick(int ms,bool covered,float feetY,float distanceSquared)
        {
            if(ms<=0||Phase==HuntPhase.Idle||Phase==HuntPhase.Down)return HuntEvent.None;
            Left-=Math.Min(100,ms);
            if(Left>0)return HuntEvent.None;
            if(Phase==HuntPhase.Open){Aim();return HuntEvent.None;}
            bool hit=!covered&&(Sweeper?feetY>=11.7f&&feetY<12.9f:distanceSquared<=4);
            if(hit)
            {
                if(--Lives==0){Leave();return HuntEvent.Lost;}
                Aim();return HuntEvent.Hurt;
            }
            Phase=HuntPhase.Open;Left=1750;
            return HuntEvent.Miss;
        }
        public HuntEvent Strike()
        {
            if(Phase!=HuntPhase.Open)return HuntEvent.None;
            Hp=Math.Max(0,Hp-Level-(first&&Best>=2?1:0));first=false;
            if(Hp==0){Phase=HuntPhase.Down;return HuntEvent.Break;}
            Aim();return HuntEvent.Strike;
        }
        internal Hunt Reward()
        {
            if(Phase!=HuntPhase.Down)throw new InvalidOperationException();
            return new Hunt{Wins=Math.Min(1000000,Wins+1),Xp=Math.Min(24,Xp+(1<<(Drop-1))),
                Best=Math.Max(Best,Drop),Streak=Drop==1?Streak+1:0};
        }
        internal void Write(BinaryWriter w)
        {
            w.Write(Wins);w.Write((byte)Xp);w.Write((byte)Best);w.Write((byte)Streak);
        }
        internal static Hunt Read(BinaryReader r)
        {
            var h=new Hunt{Wins=r.ReadInt32(),Xp=r.ReadByte(),Best=r.ReadByte(),Streak=r.ReadByte()};
            if(h.Wins<1||h.Wins>1000000||h.Xp<Math.Min(h.Wins,24)||h.Xp>Math.Min(h.Wins*4,24)||
               h.Best<1||h.Best>3||h.Streak>Math.Min(h.Wins,4)||
               (h.Best==1&&(h.Streak!=h.Wins||h.Xp!=h.Wins))||
               (h.Best>1&&h.Streak==h.Wins))throw new InvalidDataException("Hunt progress");
            return h;
        }
    }
    public sealed partial class ValeGrid
    {
        const int HuntMagic=0x50410109;
        public Hunt Arena {get;private set;}
        public bool Challenge(int roll)
        {
            return Pack!=null&&Discovery==2&&Guard.Won&&Arena.Begin(roll);
        }
        public int BankHunt(string file)
        {
            Hunt prior=Arena;
            if(prior.Phase!=HuntPhase.Down)return 0;
            Arena=prior.Reward();
            try{Save(file);}catch{Arena=prior;throw;}
            history.Clear();packHistory.Clear();
            return prior.Drop;
        }
    }
}
