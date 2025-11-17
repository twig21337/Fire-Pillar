namespace FirePillar.Combat
{
    public class PathNode
    {
        public Tile Tile;
        public PathNode Parent;
        public float G;
        public float H;
        public float F => G + H;
    }
}
