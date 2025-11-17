using UnityEngine;

namespace FirePillar.Combat
{
    public class FireBolt : MonoBehaviour, IAction
    {
        public string Name => "Fire Bolt";
        public int APCost => 1;
        public int MinRange => 2;
        public int MaxRange => 4;
        public int Power = 8;

        public bool CanExecute(Unit user, Tile target)
        {
            if (user == null || target == null || user.CurrentTile == null) return false;
            int dist = Mathf.Abs(user.CurrentTile.Coord.x - target.Coord.x)
                     + Mathf.Abs(user.CurrentTile.Coord.y - target.Coord.y);
            if (dist < MinRange || dist > MaxRange) return false;
            if (target.Occupant == null) return false;
            return user.CanAct();
        }

        public void Execute(Unit user, Tile target)
        {
            if (!CanExecute(user, target)) return;
            target.Occupant.ReceiveDamage(Power + user.Stats.Attack);
            user.ConsumeAP(APCost);
        }
    }
}
