using UnityEngine;
using UnityEngine.SceneManagement;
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

        [Header("Key Bindings")]
        public KeyCode AttackKey = KeyCode.Space;
        public KeyCode MoveUpKey = KeyCode.W;
        public KeyCode MoveDownKey = KeyCode.S;
        public KeyCode MoveLeftKey = KeyCode.A;
        public KeyCode MoveRightKey = KeyCode.D;
        public KeyCode RestartKey = KeyCode.R;

        private Unit cachedHero;
        private Unit cachedEnemy;
        private string statusMessage = string.Empty;
        private float statusMessageTimer;
        private float nextUnitScanTime;

        private void Start()
        {
            if (!Grid) Grid = FindObjectOfType<GridManager>();
            if (!TurnManager) TurnManager = FindObjectOfType<TurnManager>();
            mainCam = Camera.main;
            SetStatusMessage("Click a highlighted tile near the bottom rows to deploy your hero.");
            RefreshUnitReferences(true);
        }

        private void Update()
        {
            if (Input.GetKeyDown(RestartKey))
            {
                SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex);
                return;
            }

            RefreshUnitReferences();

            if (!string.IsNullOrEmpty(statusMessage) && Time.time > statusMessageTimer)
            {
                statusMessage = string.Empty;
            }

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

            HandleKeyboardMovement(unit);

            if (Input.GetKeyDown(AttackKey))
            {
                TryBasicAttack(unit);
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

        private void HandleKeyboardMovement(Unit unit)
        {
            if (!unit.CanAct() || unit.CurrentTile == null)
                return;

            Vector2Int direction = Vector2Int.zero;

            if (Input.GetKeyDown(MoveUpKey) || Input.GetKeyDown(KeyCode.UpArrow)) direction = Vector2Int.up;
            else if (Input.GetKeyDown(MoveDownKey) || Input.GetKeyDown(KeyCode.DownArrow)) direction = Vector2Int.down;
            else if (Input.GetKeyDown(MoveLeftKey) || Input.GetKeyDown(KeyCode.LeftArrow)) direction = Vector2Int.left;
            else if (Input.GetKeyDown(MoveRightKey) || Input.GetKeyDown(KeyCode.RightArrow)) direction = Vector2Int.right;

            if (direction == Vector2Int.zero)
                return;

            if (TryStep(unit, direction))
            {
                SetStatusMessage($"{unit.UnitName} moved to {unit.CurrentTile.Coord}.");
                ComputeReachableTiles(unit);
                ApplyHighlights();
            }
            else
            {
                SetStatusMessage("That tile can't be entered.");
            }
        }

        private bool TryStep(Unit unit, Vector2Int direction)
        {
            if (Grid == null || unit.CurrentTile == null)
                return false;

            var destinationCoord = unit.CurrentTile.Coord + direction;
            var destinationTile = Grid.GetTile(destinationCoord);
            if (destinationTile == null || !destinationTile.IsWalkable)
                return false;
            if (destinationTile.Occupant != null)
                return false;

            unit.PlaceAt(destinationTile);
            unit.ConsumeAP(1);
            return true;
        }

        private void TryBasicAttack(Unit unit)
        {
            if (!unit.CanAct())
            {
                SetStatusMessage("You're out of actions for this turn.");
                return;
            }

            var target = GetAttackTarget(unit);
            if (target == null)
            {
                SetStatusMessage("No enemy in range.");
                return;
            }

            target.ReceiveDamage(unit.Stats.Attack);
            unit.ConsumeAP(1);
            SetStatusMessage($"{unit.UnitName} attacked {target.UnitName}!");
            TurnManager?.EvaluateBattleState();
            RefreshUnitReferences(true);
        }

        private Unit GetAttackTarget(Unit unit)
        {
            var targetTile = RayToTile();
            if (targetTile != null && targetTile.Occupant != null && !targetTile.Occupant.IsPlayerControlled)
            {
                if (IsInAttackRange(unit, targetTile.Occupant))
                    return targetTile.Occupant;
            }

            if (cachedEnemy != null && cachedEnemy.CurrentTile != null && cachedEnemy.CurrentHP > 0)
            {
                if (IsInAttackRange(unit, cachedEnemy))
                    return cachedEnemy;
            }

            if (TurnManager != null && TurnManager.Units != null)
            {
                return TurnManager.Units
                    .Where(u => u != null && !u.IsPlayerControlled && u.CurrentHP > 0 && u.CurrentTile != null)
                    .FirstOrDefault(u => IsInAttackRange(unit, u));
            }

            return null;
        }

        private bool IsInAttackRange(Unit attacker, Unit target)
        {
            if (attacker == null || target == null) return false;
            if (attacker.CurrentTile == null || target.CurrentTile == null) return false;
            return Distance(attacker.CurrentTile, target.CurrentTile) <= attacker.Stats.Range;
        }

        private int Distance(Tile a, Tile b)
        {
            if (a == null || b == null) return int.MaxValue;
            return Mathf.Abs(a.Coord.x - b.Coord.x) + Mathf.Abs(a.Coord.y - b.Coord.y);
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

        private void RefreshUnitReferences(bool force = false)
        {
            if (!force && Time.time < nextUnitScanTime)
                return;

            nextUnitScanTime = Time.time + 1f;

            List<Unit> candidates = null;
            if (TurnManager != null && TurnManager.Units != null && TurnManager.Units.Count > 0)
            {
                candidates = TurnManager.Units.ToList();
            }
            else
            {
                candidates = FindObjectsOfType<Unit>().ToList();
            }

            cachedHero = candidates.FirstOrDefault(u => u != null && u.IsPlayerControlled);
            cachedEnemy = candidates.FirstOrDefault(u => u != null && !u.IsPlayerControlled);
        }

        private void OnGUI()
        {
            DrawStatsPanel(new Rect(10f, 10f, 260f, 150f), cachedHero, "Hero");
            DrawStatsPanel(new Rect(10f, 170f, 260f, 150f), cachedEnemy, "Enemy");
            DrawCommandsPanel();
        }

        private void DrawStatsPanel(Rect area, Unit unit, string label)
        {
            GUILayout.BeginArea(area, label, GUI.skin.window);
            if (unit == null)
            {
                GUILayout.Label("No unit available.");
            }
            else
            {
                GUILayout.Label(unit.UnitName);
                GUILayout.Label($"HP: {unit.CurrentHP}/{unit.Stats.MaxHP}");
                GUILayout.Label($"MP: {unit.CurrentMP}/{unit.Stats.MaxMP}");
                GUILayout.Label($"ATK: {unit.Stats.Attack}   DEF: {unit.Stats.Defense}");
                GUILayout.Label($"Range: {unit.Stats.Range}");
            }
            GUILayout.EndArea();
        }

        private void DrawCommandsPanel()
        {
            float width = 340f;
            var rect = new Rect(Screen.width - width - 10f, 10f, width, 260f);
            GUILayout.BeginArea(rect, "Commands", GUI.skin.window);
            GUILayout.Label("1. Place your hero on any of the highlighted spawn tiles.");
            GUILayout.Label("2. Move next to the enemy and attack.");
            GUILayout.Space(5f);
            GUILayout.Label("Controls:");
            GUILayout.Label("• WASD / Arrow Keys: step one tile");
            GUILayout.Label("• Left Click: move along highlighted path");
            GUILayout.Label($"• {AttackKey}: basic attack the tile under the cursor");
            GUILayout.Label("• Enter: end your turn");
            GUILayout.Label($"• {RestartKey}: restart the encounter");
            GUILayout.Space(5f);
            GUILayout.Label("The fight ends as soon as someone hits 0 HP.");
            GUILayout.Space(5f);
            if (!string.IsNullOrEmpty(statusMessage))
            {
                GUILayout.Label(statusMessage);
            }

            if (TurnManager != null &&
                (TurnManager.Phase == BattlePhase.Victory || TurnManager.Phase == BattlePhase.Defeat))
            {
                GUILayout.Space(5f);
                GUILayout.Label($"Game Over: {TurnManager.Phase}");
            }

            GUILayout.EndArea();
        }

        private void SetStatusMessage(string message, float duration = 4f)
        {
            statusMessage = message;
            statusMessageTimer = Time.time + duration;
        }

    }
}
