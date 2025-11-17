using UnityEngine;
using System.Collections.Generic;

namespace FirePillar.Combat
{
    public class GridManager : MonoBehaviour
    {
        public int Width = 10, Height = 8;
        public float TileSize = 1f;
        public float GlobalTemperature = 0f;      // -5 cold .. +5 hot
        public AnimationCurve HeatGradient;       // optional shaping

        private Tile[,] tiles;

        // Called automatically by Unity
        private void Start()
        {
            EnsureInitialized();
            SpawnTestUnits();
        }

        /// <summary>
        /// Make sure the tiles array is built before anything uses GetTile().
        /// </summary>
        public void EnsureInitialized()
        {
            if (tiles == null || tiles.Length == 0)
            {
                Generate();
            }
        }

        public Tile GetTile(Vector2Int c)
        {
            // tiles can be null if not initialized; be extra safe
            if (tiles == null)
            {
                Debug.LogWarning("GridManager.GetTile called before tiles initialized. Calling EnsureInitialized now.");
                EnsureInitialized();
            }

            if (c.x < 0 || c.y < 0 || c.x >= Width || c.y >= Height)
                return null;

            return tiles[c.x, c.y];
        }

        public IEnumerable<Tile> Neighbors(Tile t)
        {
            var dirs = new[] { Vector2Int.up, Vector2Int.down, Vector2Int.left, Vector2Int.right };
            foreach (var d in dirs)
            {
                var n = GetTile(t.Coord + d);
                if (n != null) yield return n;
            }
        }

        [ContextMenu("Generate Grid")]
        public void Generate()
        {
            // Clear old tiles
            var existing = GetComponentsInChildren<Tile>();
            foreach (var e in existing)
            {
                if (Application.isPlaying) Destroy(e.gameObject);
                else DestroyImmediate(e.gameObject);
            }

            tiles = new Tile[Width, Height];

            for (int x = 0; x < Width; x++)
                for (int y = 0; y < Height; y++)
                {
                    // Create a visible cube for the tile
                    var go = GameObject.CreatePrimitive(PrimitiveType.Cube);
                    go.name = $"Tile_{x}_{y}";
                    go.transform.SetParent(transform);

                    // Shrink a bit so the gap between tiles looks like a black border (background)
                    go.transform.localScale = new Vector3(0.95f * TileSize, 0.1f, 0.95f * TileSize);
                    go.transform.position = new Vector3(x * TileSize, 0, y * TileSize);

                    var tile = go.AddComponent<Tile>();
                    tile.Coord = new Vector2Int(x, y);
                    tile.Terrain = TerrainType.Plain;

                    float tnorm = Mathf.InverseLerp(0, Width - 1, x);
                    float temp = GlobalTemperature;
                    if (HeatGradient != null) temp += HeatGradient.Evaluate(tnorm) * 2f;
                    tile.Temperature = temp;

                    // Color tile based on temperature
                    var renderer = go.GetComponent<MeshRenderer>();
                    Color c = Color.gray;
                    if (temp > 0.5f) c = Color.red;
                    else if (temp < -0.5f) c = Color.cyan;

                    if (renderer != null)
                    {
                        // NEW: let the tile remember this as its default
                        tile.InitRendererColor(c);
                    }


                    // BoxCollider already exists from CreatePrimitive, we can use it for clicking
                    var col = go.GetComponent<BoxCollider>();
                    col.isTrigger = false;

                    tiles[x, y] = tile;
                }
        }

        public System.Collections.Generic.IEnumerable<Tile> AllTiles()
        {
            if (tiles == null) yield break;

            for (int x = 0; x < Width; x++)
                for (int y = 0; y < Height; y++)
                    if (tiles[x, y] != null)
                        yield return tiles[x, y];
        }



        [ContextMenu("Spawn Test Units")]
        public void SpawnTestUnits()
        {
            EnsureInitialized();

            // --- HERO (player-controlled, NOT placed yet; PlacementController will place it) ---
            var heroGo = GameObject.CreatePrimitive(PrimitiveType.Capsule);
            heroGo.name = "Hero";
            var hero = heroGo.AddComponent<Unit>();
            hero.UnitName = "Hero";
            hero.IsPlayerControlled = true;
            hero.IsFireImmune = true;
            hero.Stats = new UnitStats
            {
                Level = 1,
                MaxHP = 35,
                MaxMP = 12,
                Attack = 7,
                Defense = 3,
                Speed = 12,
                Move = 4,
                Range = 1
            };
            hero.RefillVitals();
            // Notice: we DO NOT call PlaceAt here, so hero.CurrentTile stays null.
            // The PlacementController will let you click a spawn tile and place this unit.

            var heroBolt = heroGo.AddComponent<FireBolt>();
            hero.Abilities.Add(heroBolt);

            // --- ENEMY (AI-controlled, placed far away) ---
            var enemyGo = GameObject.CreatePrimitive(PrimitiveType.Capsule);
            enemyGo.name = "Enemy Acolyte";
            var enemy = enemyGo.AddComponent<Unit>();
            enemy.UnitName = "Enemy Acolyte";
            enemy.IsPlayerControlled = false;

            enemy.Stats = new UnitStats
            {
                Level = 1,
                MaxHP = Random.Range(18, 36),
                MaxMP = Random.Range(4, 12),
                Attack = Random.Range(4, 9),
                Defense = Random.Range(1, 4),
                Speed = Random.Range(6, 11),
                Move = Random.Range(3, 5),
                Range = 1
            };
            enemy.RefillVitals();

            // Place enemy near top-right corner
            var enemyTile = FindRandomEnemyTile();
            if (enemyTile != null)
            {
                enemy.PlaceAt(enemyTile);
            }
            else
            {
                Debug.LogWarning("SpawnTestUnits: could not find a tile for the enemy");
            }

            var enemyBolt = enemyGo.AddComponent<FireBolt>();
            enemy.Abilities.Add(enemyBolt);
        }

        private Tile FindRandomEnemyTile()
        {
            const int maxAttempts = 40;
            for (int i = 0; i < maxAttempts; i++)
            {
                int minX = Mathf.Max(0, Width / 2);
                int minY = Mathf.Max(0, Height / 2);
                var coord = new Vector2Int(Random.Range(minX, Width), Random.Range(minY, Height));
                var tile = GetTile(coord);
                if (tile != null && tile.IsWalkable && tile.Occupant == null)
                {
                    return tile;
                }
            }

            // fallback to last tile if none found
            return GetTile(new Vector2Int(Mathf.Max(0, Width - 2), Mathf.Max(0, Height - 2)));
        }

    }
}
