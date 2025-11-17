using System.Collections.Generic;
using UnityEngine;

namespace FirePillar.Combat
{
    public static class Pathfinder
    {
        public static List<Tile> FindPath(GridManager grid, Tile start, Tile goal, Unit mover)
        {
            var open = new List<PathNode>();
            var closed = new HashSet<Tile>();
            var startNode = new PathNode { Tile = start, G = 0f, H = Heuristic(start, goal) };
            open.Add(startNode);

            while (open.Count > 0)
            {
                open.Sort((a, b) => a.F.CompareTo(b.F));
                var current = open[0];
                open.RemoveAt(0);

                if (current.Tile == goal) return Reconstruct(current);

                closed.Add(current.Tile);

                foreach (var n in grid.Neighbors(current.Tile))
                {
                    if (!n.IsWalkable) continue;
                    if (n.Occupant && n != goal) continue;
                    if (closed.Contains(n)) continue;

                    float moveCost = n.BaseMoveCost + n.TemperaturePenalty(mover.IsFireImmune);
                    float tentativeG = current.G + moveCost;

                    var existing = open.Find(x => x.Tile == n);
                    if (existing == null)
                        open.Add(new PathNode { Tile = n, Parent = current, G = tentativeG, H = Heuristic(n, goal) });
                    else if (tentativeG < existing.G)
                    {
                        existing.G = tentativeG;
                        existing.Parent = current;
                    }
                }
            }
            return null;
        }

        static float Heuristic(Tile a, Tile b) =>
            Mathf.Abs(a.Coord.x - b.Coord.x) + Mathf.Abs(a.Coord.y - b.Coord.y);

        static List<Tile> Reconstruct(PathNode n)
        {
            var path = new List<Tile>();
            while (n != null) { path.Add(n.Tile); n = n.Parent; }
            path.Reverse();
            return path;
        }
    }
}
