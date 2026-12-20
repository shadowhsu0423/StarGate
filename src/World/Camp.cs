using StarGate.Proposals.G049;
using StarGate.Proposals.SpawnFinder;
namespace StarGate.World
{
    // The starter bedroll is carried separately from harvested construction materials.
    public sealed class Camp : ISpawnWorld
    {
        readonly ValeGrid grid;
        readonly SpawnConfig config=new SpawnConfig{Headroom=3,MinY=0,MaxY=35,MaxRadius=10,MaxVerticalOffset=12,MaxChecks=12000};
        static readonly VoxelCoord Home=new VoxelCoord(16,12,8);
        BedClaimMachine claims;
        public bool Across {get;private set;}
        public Camp(ValeGrid world){grid=world;}
        public bool Bound {get{return claims!=null;}}
        public GridPos Center {get;private set;}
        public bool Contains(int x,int y,int z)
        {
            if(!Bound||y!=Center.Y)return false;
            return Across?z==Center.Z&&System.Math.Abs(x-Center.X)<=1:
                x==Center.X&&System.Math.Abs(z-Center.Z)<=1;
        }
        bool Fits(int x,int y,int z,bool across)
        {
            if(x< -32||x>63||z< -32||z>63||y<1||y>31)return false;
            for(int d=-1;d<=1;d++)
            {
                int a=x+(across?d:0),c=z+(across?0:d);
                byte floor=grid.Block(a,y-1,c);
                if(floor==0||floor==ValeGrid.Mixed||(grid.Pack==null&&ValeGrid.Dock(a,y-1,c)))return false;
                for(int j=0;j<3;j++)if(grid.Block(a,y+j,c)!=0)return false;
            }
            return true;
        }
        public bool Pitch(int x,int y,int z,bool across)
        {
            if(!Fits(x,y,z,across))return false;
            var next=new BedClaimMachine(new BedClaimConfig(32,6,3,new GridPos(Home.X,Home.Y,Home.Z)));
            var center=new GridPos(x,y,z);
            if(next.RegisterBed("bed.roll",center)!=ClaimError.None||
               next.ClaimBed("player.local","bed.roll")!=ClaimError.None)return false;
            Center=center;Across=across;claims=next;
            return true;
        }
        public void Fold()
        {
            if(Bound)claims.DestroyBed("bed.roll");
            claims=null;
        }
        public void CheckSupport()
        {
            if(Bound&&!Fits(Center.X,Center.Y,Center.Z,Across))Fold();
        }
        public CellKind GetCell(int x,int y,int z)
        {
            if(Contains(x,y,z))return CellKind.Hazard;
            byte b=grid.Block(x,y,z);
            return b==0?CellKind.Empty:b==ValeGrid.Mixed?CellKind.Hazard:CellKind.Solid;
        }
        public bool HasValidBed(int x,int y,int z)
        {
            BedRecord record;
            return Bound&&claims.TryGetBoundBed("player.local",out record)&&record.IsIntact&&record.Pos.SameAs(new GridPos(x,y,z));
        }
        public SpawnResult Resolve()
        {
            CheckSupport();
            VoxelCoord? bed=Bound?(VoxelCoord?)new VoxelCoord(Center.X,Center.Y,Center.Z):null;
            return SpawnFinder.Find(this,Home,bed,config);
        }
    }
}
