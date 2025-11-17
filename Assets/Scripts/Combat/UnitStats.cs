namespace FirePillar.Combat
{
    [System.Serializable]
    public class UnitStats
    {
        public int Level = 1;
        public int MaxHP = 20;
        public int MaxMP = 10;
        public int Attack = 5;
        public int Defense = 2;
        public int Speed = 10;  // initiative
        public int Move = 4;   // tiles per action
        public int Range = 1;   // basic attack range
    }
}
