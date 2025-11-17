namespace FirePillar.Combat
{
    public interface IAction
    {
        string Name { get; }
        int APCost { get; }
        int MinRange { get; }
        int MaxRange { get; }
        bool CanExecute(Unit user, Tile target);
        void Execute(Unit user, Tile target);
    }
}
