using UnityEngine;

namespace FirePillar.Combat
{
    public class Tile : MonoBehaviour
    {
        public Vector2Int Coord;
        public TerrainType Terrain;
        public float Temperature; // negative=cold, positive=hot
        public Unit Occupant;
        public bool IsWalkable = true;

        // NEW: for coloring / highlighting
        [HideInInspector] public Color DefaultColor = Color.gray;
        private MeshRenderer cachedRenderer;

        public float BaseMoveCost => Terrain switch
        {
            TerrainType.Plain => 1f,
            TerrainType.Rock => 2f,
            TerrainType.Ice => 1.25f,
            TerrainType.Lava => 1.5f,
            TerrainType.Temple => 1f,
            _ => 1f
        };

        public float TemperaturePenalty(bool isFireImmune)
        {
            if (isFireImmune) return 0f;
            return Mathf.Max(0f, Mathf.Abs(Temperature) * 0.25f);
        }

        // NEW: call once when created
        public void InitRendererColor(Color c)
        {
            if (!cachedRenderer) cachedRenderer = GetComponent<MeshRenderer>();
            DefaultColor = c;
            if (cachedRenderer) cachedRenderer.material.color = c;
        }

        // NEW: highlight helpers
        public void SetHighlight(Color c)
        {
            if (!cachedRenderer) cachedRenderer = GetComponent<MeshRenderer>();
            if (cachedRenderer) cachedRenderer.material.color = c;
        }

        public void ClearHighlight()
        {
            if (!cachedRenderer) cachedRenderer = GetComponent<MeshRenderer>();
            if (cachedRenderer) cachedRenderer.material.color = DefaultColor;
        }

        // You can remove OnDrawGizmos now if you want, since we’re using real colors.
        // private void OnDrawGizmos() { ... }
    }
}
