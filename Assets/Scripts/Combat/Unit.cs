using UnityEngine;
using System.Collections.Generic;

namespace FirePillar.Combat
{
    public class Unit : MonoBehaviour
    {
        public string UnitName = "Unit";
        public UnitStats Stats = new UnitStats();
        public bool IsPlayerControlled = true;
        public bool IsFireImmune = false;

        public Tile CurrentTile;
        public int CurrentHP;
        public int CurrentMP;
        public int ActionPoints = 2;
        public bool HasActedThisTurn = false;

        public List<IAction> Abilities = new List<IAction>();

        private void Awake() => RefillVitals();

        public void RefillVitals()
        {
            CurrentHP = Stats.MaxHP;
            CurrentMP = Stats.MaxMP;
        }

        public void SpendMP(int amount) => CurrentMP = Mathf.Max(0, CurrentMP - amount);
        public void RestoreMP(int amount) => CurrentMP = Mathf.Min(Stats.MaxMP, CurrentMP + amount);

        public void PlaceAt(Tile tile)
        {
            if (CurrentTile) CurrentTile.Occupant = null;
            CurrentTile = tile;
            tile.Occupant = this;
            transform.position = tile.transform.position + Vector3.up * 0.5f;
        }

        public bool CanAct() => ActionPoints > 0 && CurrentHP > 0;
        public void ConsumeAP(int amount = 1) => ActionPoints = Mathf.Max(0, ActionPoints - amount);
        public void ResetTurn() { ActionPoints = 2; HasActedThisTurn = false; }

        public void ReceiveDamage(int amount)
        {
            int dmg = Mathf.Max(0, amount - Stats.Defense);
            CurrentHP = Mathf.Max(0, CurrentHP - dmg);
            if (CurrentHP <= 0) Die();
        }

        private void Die()
        {
            if (CurrentTile) CurrentTile.Occupant = null;
            Destroy(gameObject);
        }
    }
}
