using UnityEngine;
using System.Collections.Generic;
using System.Linq;

namespace FirePillar.Combat
{
    public class PlacementController : MonoBehaviour
    {
        public GridManager Grid;
        public TurnManager TurnManager;
        public int PlayerSpawnRows = 2;

        private List<Tile> spawnTiles = new List<Tile>();
        private List<Unit> playerUnits = new List<Unit>();
        private int currentIndex = 0;

        private void Start()
        {
            // Auto-wire references if not assigned in Inspector
            if (Grid == null) Grid = FindObjectOfType<GridManager>();
            if (TurnManager == null) TurnManager = FindObjectOfType<TurnManager>();

            if (Grid == null)
            {
                Debug.LogError("PlacementController: GridManager not found in scene!");
                enabled = false;
                return;
            }

            // <<< THIS IS THE IMPORTANT LINE >>>
            Grid.EnsureInitialized();

            CollectSpawnTiles();

            // Collect player units (those flagged as IsPlayerControlled)
            playerUnits = FindObjectsOfType<Unit>()
                .Where(u => u.IsPlayerControlled)
                .ToList();
        }

        private void Update()
        {
            if (TurnManager == null || TurnManager.Phase != BattlePhase.Deployment)
                return;

            if (playerUnits == null || playerUnits.Count == 0)
                return;

            if (Input.GetMouseButtonDown(0))
            {
                var tile = RayToTile();
                if (tile != null && spawnTiles.Contains(tile) && tile.Occupant == null)
                {
                    playerUnits[currentIndex].PlaceAt(tile);
                    currentIndex++;

                    if (currentIndex >= playerUnits.Count)
                    {
                        TurnManager.StartBattle();
                    }
                }
            }
        }

        private void CollectSpawnTiles()
        {
            spawnTiles.Clear();

            for (int x = 0; x < Grid.Width; x++)
            {
                for (int y = 0; y < PlayerSpawnRows; y++)
                {
                    var t = Grid.GetTile(new Vector2Int(x, y));
                    if (t != null)
                    {
                        spawnTiles.Add(t);
                    }
                    else
                    {
                        Debug.LogWarning($"PlacementController: GetTile returned null at ({x},{y})");
                    }
                }
            }
        }

        private Tile RayToTile()
        {
            if (Camera.main == null) return null;

            Ray ray = Camera.main.ScreenPointToRay(Input.mousePosition);
            if (Physics.Raycast(ray, out RaycastHit hit, 1000f))
            {
                return hit.collider.GetComponent<Tile>();
            }
            return null;
        }
    }
}
