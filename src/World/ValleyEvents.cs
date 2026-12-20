namespace StarGate.World
{
    public enum TracePath { Outside, Live, Cut, Return }
    public sealed partial class ValeGrid
    {
        // Test the recorded strike position, but read the terrain when the blow lands.
        public TracePath TraceAt(double x,double z)
        {
            if(Pack==null||!(x>=9&&x<12&&z<13))return TracePath.Outside;
            bool stone=false;
            for(int row=15;row>=13;row--)
            {
                byte b=Block(10,11,row);
                if(b==0)return TracePath.Cut;
                if(b==2)stone=true;
            }
            return stone?TracePath.Return:TracePath.Live;
        }
        // The original timber pier is the sluice. The pool is a local, reversible set piece.
        // Adapted from G200. World cells own the gate state; only knowledge persists.
        public bool BellDiscovered {get;private set;}
        public bool DiscoverBell()
        {
            if(!BellExposed||BellDiscovered)return false;
            BellDiscovered=true;
            return true;
        }
        public bool Dammed {get{return Block(21,12,15)!=0;}}
        public bool BellExposed
        {
            get{return Pack!=null&&!Dammed&&Block(21,11,17)!=0&&Block(21,12,17)==0&&Block(21,13,17)==0;}
        }
    }
}
