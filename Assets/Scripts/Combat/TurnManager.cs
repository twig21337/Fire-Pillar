using UnityEngine;
using System.Collections.Generic;
using System.Linq;

namespace FirePillar.Combat
{
    public enum BattlePhase { Deployment, PlayerTurn, EnemyTurn, Cleanup, Victory, Defeat }

    public class TurnManager : MonoBehaviour
    {
        public BattlePhase Phase = BattlePhase.Deployment;
        public List<Unit> Units = new List<Unit>();
        public Unit ActiveUnit;

        private void Update()
        {
            if (Phase == BattlePhase.Victory || Phase == BattlePhase.Defeat)
                return;

            if (Phase == BattlePhase.PlayerTurn && ActiveUnit && ActiveUnit.IsPlayerControlled)
            {
                if (Input.GetKeyDown(KeyCode.Space))
                {
                    ActiveUnit.HasActedThisTurn = true;
                    NextActiveUnit();
                }

                if (Input.GetKeyDown(KeyCode.Return))
                {
                    EndPlayerTurn();
                }
            }
        }

        public void RegisterUnits()
        {
            Units = FindObjectsOfType<Unit>().ToList();
            Units = Units.OrderByDescending(u => u.Stats.Speed).ToList();
        }

        public void StartBattle()
        {
            RegisterUnits();
            foreach (var u in Units) u.ResetTurn();
            Phase = BattlePhase.PlayerTurn;
            EvaluateBattleState();
            if (Phase == BattlePhase.Victory || Phase == BattlePhase.Defeat)
                return;
            NextActiveUnit();
        }

        private void NextActiveUnit()
        {
            EvaluateBattleState();
            if (Phase == BattlePhase.Victory || Phase == BattlePhase.Defeat)
            {
                ActiveUnit = null;
                return;
            }

            var candidates = Units
                .Where(u => u.IsPlayerControlled && u.CanAct() && u.CurrentTile != null)
                .ToList();

            if (candidates.Count == 0)
            {
                EndPlayerTurn();
                return;
            }

            ActiveUnit = candidates[0];
        }

        private void EndPlayerTurn()
        {
            Phase = BattlePhase.EnemyTurn;
            EnemyAIAct();
            BeginNewRound();
        }

        private void EnemyAIAct()
        {
            Debug.Log("EnemyAIAct: starting enemy phase");

            foreach (var enemy in Units.Where(u => !u.IsPlayerControlled && u.CurrentHP > 0).ToList())
            {
                if (Phase == BattlePhase.Victory || Phase == BattlePhase.Defeat)
                    break;

                if (enemy.CurrentTile == null)
                {
                    Debug.LogWarning($"EnemyAIAct: enemy {enemy.UnitName} has no tile, skipping");
                    continue;
                }

                enemy.ResetTurn();

                var target = Units
                    .Where(u => u.IsPlayerControlled && u.CurrentHP > 0 && u.CurrentTile != null)
                    .OrderBy(u => Heuristic(enemy.CurrentTile, u.CurrentTile))
                    .FirstOrDefault();

                if (target == null)
                {
                    Debug.Log("EnemyAIAct: no valid player target found");
                    continue;
                }

                Debug.Log($"EnemyAIAct: enemy {enemy.UnitName} targeting {target.UnitName}");

                var ability = enemy.Abilities.FirstOrDefault();
                if (ability != null && ability.CanExecute(enemy, target.CurrentTile))
                {
                    Debug.Log("EnemyAIAct: casting Fire Bolt");
                    ability.Execute(enemy, target.CurrentTile);
                    continue;
                }

                Debug.Log("EnemyAIAct: moving toward target");
                StepToward(enemy, target);

                EvaluateBattleState();
                if (Phase == BattlePhase.Victory || Phase == BattlePhase.Defeat)
                    break;
            }

            EvaluateBattleState();
        }


        private void BeginNewRound()
        {
            EvaluateBattleState();
            if (Phase == BattlePhase.Victory || Phase == BattlePhase.Defeat)
                return;

            foreach (var u in Units) u.ResetTurn();
            Phase = BattlePhase.PlayerTurn;
            NextActiveUnit();
        }

        public void EvaluateBattleState()
        {
            if (Units == null) return;

            Units = Units
                .Where(u => u != null)
                .ToList();

            bool heroAlive = Units.Any(u => u.IsPlayerControlled && u.CurrentHP > 0);
            bool enemyAlive = Units.Any(u => !u.IsPlayerControlled && u.CurrentHP > 0);

            if (!heroAlive)
            {
                Phase = BattlePhase.Defeat;
                ActiveUnit = null;
            }
            else if (!enemyAlive)
            {
                Phase = BattlePhase.Victory;
                ActiveUnit = null;
            }
        }

        // <<< DEFENSIVE HEURISTIC >>>
        private int Heuristic(Tile a, Tile b)
        {
            if (a == null || b == null)
            {
                // Very large value so "bad" comparisons sort to the end
                return int.MaxValue / 2;
            }

            return Mathf.Abs(a.Coord.x - b.Coord.x) +
                   Mathf.Abs(a.Coord.y - b.Coord.y);
        }

        private void StepToward(Unit mover, Unit target)
        {
            var gm = FindObjectOfType<GridManager>();
            if (gm == null) return;
            if (mover.CurrentTile == null || target.CurrentTile == null) return;

            var path = Pathfinder.FindPath(gm, mover.CurrentTile, target.CurrentTile, mover);
            if (path == null || path.Count < 2) return;

            int steps = Mathf.Min(mover.Stats.Move, path.Count - 1);
            var dest = path[steps];

            mover.PlaceAt(dest);
            mover.ConsumeAP(1);
        }
    }
}
