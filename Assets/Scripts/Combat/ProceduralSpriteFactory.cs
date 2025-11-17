using System;
using System.Collections.Generic;
using UnityEngine;

namespace FirePillar.Combat
{
    /// <summary>
    /// Utility class that procedurally builds small pixel-art sprites from
    /// an ASCII pattern. This lets us ship lightweight sprites without
    /// storing binary texture files inside the repository.
    /// </summary>
    public static class ProceduralSpriteFactory
    {
        public static Sprite CreateSpriteFromPattern(
            string[] pattern,
            IReadOnlyDictionary<char, Color> palette,
            float pixelsPerUnit = 32f,
            FilterMode filterMode = FilterMode.Point)
        {
            if (pattern == null || pattern.Length == 0)
                throw new ArgumentException("Pattern must include at least one row.", nameof(pattern));

            int height = pattern.Length;
            int width = pattern[0].Length;
            if (width == 0)
                throw new ArgumentException("Pattern rows cannot be empty.", nameof(pattern));

            for (int i = 1; i < pattern.Length; i++)
            {
                if (pattern[i].Length != width)
                    throw new ArgumentException("All rows in the pattern must have the same length.", nameof(pattern));
            }

            var texture = new Texture2D(width, height, TextureFormat.RGBA32, false)
            {
                filterMode = filterMode,
                wrapMode = TextureWrapMode.Clamp
            };

            var pixels = new Color[width * height];
            for (int y = 0; y < height; y++)
            {
                string row = pattern[height - 1 - y]; // flip vertically so top row stays visually on top
                for (int x = 0; x < width; x++)
                {
                    char token = row[x];
                    pixels[y * width + x] = ResolveColor(token, palette);
                }
            }

            texture.SetPixels(pixels);
            texture.Apply(false, false);

            return Sprite.Create(
                texture,
                new Rect(0, 0, width, height),
                new Vector2(0.5f, 0.5f),
                pixelsPerUnit,
                0,
                SpriteMeshType.FullRect);
        }

        private static Color ResolveColor(char token, IReadOnlyDictionary<char, Color> palette)
        {
            if (palette != null && palette.TryGetValue(token, out var color))
                return color;

            if (token == '.' || token == ' ')
                return Color.clear;

            // As a last resort fall back to white.
            return Color.white;
        }
    }
}
