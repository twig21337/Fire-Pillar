using UnityEngine;
using System.Collections.Generic;
using System.Linq;


namespace FirePillar.Combat
{
    public class PlayerInputController : MonoBehaviour
    {
        public GridManager Grid;
        public TurnManager TurnManager;

        private Camera mainCam;

        private List<Tile> reachableTiles = new List<Tile>();
        private Unit lastUnit;
        private int lastAP;

        private void Start()
        {
            if (!Grid) Grid = FindObjectOfType<GridManager>();
            if (!TurnManager) TurnManager = FindObjectOfType<TurnManager>();
            mainCam = Camera.main;
        }

        private void Update()
        {
            if (TurnManager == null || Grid == null || mainCam == null) return;
            if (TurnManager.Phase != BattlePhase.PlayerTurn) return;

            var unit = TurnManager.ActiveUnit;
            if (unit == null || !unit.IsPlayerControlled || !unit.CanAct() || unit.CurrentTile == null)
                return;

            // NEW: recompute reachable tiles when unit/AP changes
            if (unit != lastUnit || unit.ActionPoints != lastAP)
            {
                ComputeReachableTiles(unit);
                ApplyHighlights();
                lastUnit = unit;
                lastAP = unit.ActionPoints;
            }

            // Left-click to move
            if (Input.GetMouseButtonDown(0))
            {
                var targetTile = RayToTile();
                if (targetTile == null) return;

                TryMoveUnitToTile(unit, targetTile);

                // After moving, recompute highlights for updated position/AP
                ComputeReachableTiles(unit);
                ApplyHighlights();
            }
        }


        private Tile RayToTile()
        {
            Ray ray = mainCam.ScreenPointToRay(Input.mousePosition);
            if (Physics.Raycast(ray, out RaycastHit hit, 2000f))
            {
                return hit.collider.GetComponent<Tile>();
            }
            return null;
        }

        private void TryMoveUnitToTile(Unit unit, Tile targetTile)
        {
            // Can't move onto other units (unless it's our own tile)
            if (targetTile.Occupant != null && targetTile.Occupant != unit)
                return;

            // Calculate a path using our existing Pathfinder
            var path = Pathfinder.FindPath(Grid, unit.CurrentTile, targetTile, unit);
            if (path == null || path.Count < 2)
                return; // no path or already on this tile

            int maxSteps = unit.Stats.Move;

            // path[0] is the current tile; path[steps] is the tile we'll move to
            int stepsWeCanTake = Mathf.Min(maxSteps, path.Count - 1);
            var destination = path[stepsWeCanTake];

            // If destination is same as current, do nothing
            if (destination == unit.CurrentTile)
                return;

            // Move instantly for now (later we can animate along path)
            unit.PlaceAt(destination);

            // Consume 1 AP per move (tweak as desired)
            unit.ConsumeAP(1);
        }

        private void ComputeReachableTiles(Unit unit)
        {
            reachableTiles.Clear();
            if (unit.CurrentTile == null) return;

            // Simple Dijkstra-ish flood-fill based on move cost
            var costSoFar = new Dictionary<Tile, float>();
            var frontier = new Queue<Tile>();

            var start = unit.CurrentTile;
            frontier.Enqueue(start);
            costSoFar[start] = 0f;

            while (frontier.Count > 0)
            {
                var current = frontier.Dequeue();

                foreach (var next in Grid.Neighbors(current))
                {
                    if (!next.IsWalkable) continue;

                    // Can’t move onto other units (except our own starting tile)
                    if (next.Occupant != null && next != unit.CurrentTile) continue;

                    float moveCost = next.BaseMoveCost + next.TemperaturePenalty(unit.IsFireImmune);
                    float newCost = costSoFar[current] + moveCost;

                    if (newCost <= unit.Stats.Move &&
                        (!costSoFar.ContainsKey(next) || newCost < costSoFar[next]))
                    {
                        costSoFar[next] = newCost;
                        frontier.Enqueue(next);
                    }
                }
            }

            // All reachable tiles (optionally exclude the starting tile)
            reachableTiles = costSoFar.Keys.ToList();
            reachableTiles.Remove(unit.CurrentTile);
        }

        private void ApplyHighlights()
        {
            // Clear highlights on all tiles first
            foreach (var t in Grid.AllTiles())
            {
                t.ClearHighlight();
            }

            // Highlight reachable tiles in green
            foreach (var t in reachableTiles)
            {
                t.SetHighlight(Color.green);
            }
        }

    }
}
