using System.Collections.Generic;
using UnityEngine;

namespace FirePillar.Combat
{
    /// <summary>
    /// Lazy-builds procedural sprites for the hero and the enemy acolyte.
    /// Keeping them in code means we do not have to store binary textures
    /// in the repository while still getting distinct visuals in-game.
    /// </summary>
    public static class UnitSpriteLibrary
    {
        private static Sprite heroSprite;
        private static Sprite enemyAcolyteSprite;

        public static Sprite HeroSprite => heroSprite ??= BuildHeroSprite();
        public static Sprite EnemyAcolyteSprite => enemyAcolyteSprite ??= BuildEnemySprite();

        private static Sprite BuildHeroSprite()
        {
            var palette = new Dictionary<char, Color>
            {
                ['.'] = Color.clear,
                ['o'] = new Color(0.15f, 0.16f, 0.23f), // outline
                ['c'] = new Color(0.84f, 0.32f, 0.14f), // cloak
                ['f'] = new Color(1.0f, 0.88f, 0.62f),   // fabric trim
                ['s'] = new Color(0.95f, 0.81f, 0.68f), // skin
                ['g'] = new Color(1.0f, 0.58f, 0.18f)    // flame pendant
            };

            string[] pattern =
            {
                "............",
                "....oooo....",
                "...oCCCCo...",
                "..oCCCCCCo..",
                "..oCCgfCCo..",
                "..oCgssCoo..",
                "..oCgssCoo..",
                "..oCCgfCCo..",
                "...oCCCCo...",
                "...oCCCCo...",
                "..oCooooCo..",
                "..oC....Co..",
                "..oC....Co..",
                "...oC..Co...",
                "....oCCo....",
                ".....oo....."
            };

            pattern = ReplaceToken(pattern, 'C', 'c');
            return ProceduralSpriteFactory.CreateSpriteFromPattern(pattern, palette, 24f);
        }

        private static Sprite BuildEnemySprite()
        {
            var palette = new Dictionary<char, Color>
            {
                ['.'] = Color.clear,
                ['o'] = new Color(0.12f, 0.08f, 0.1f),  // outline
                ['r'] = new Color(0.68f, 0.08f, 0.18f), // robes
                ['b'] = new Color(0.32f, 0.02f, 0.05f), // deep shadows
                ['s'] = new Color(0.86f, 0.72f, 0.62f), // skin
                ['e'] = new Color(0.98f, 0.84f, 0.2f)   // ember gem
            };

            string[] pattern =
            {
                "............",
                "....oooo....",
                "...oRRRRo...",
                "..oRbbbbbRo.",
                "..oRbsbsbRo.",
                "..oRbbbbbRo.",
                "..oRRRRRRRo.",
                "..oRRReRRo..",
                "...oRRRRRo..",
                "...oRRRRRo..",
                "..oRo..oRo..",
                "..oRo..oRo..",
                "..oR....Ro..",
                "...oR..Ro...",
                "....oooo....",
                ".....oo....."
            };

            pattern = ReplaceToken(pattern, 'R', 'r');
            return ProceduralSpriteFactory.CreateSpriteFromPattern(pattern, palette, 24f);
        }

        private static string[] ReplaceToken(IReadOnlyList<string> source, char oldToken, char newToken)
        {
            var output = new string[source.Count];
            for (int i = 0; i < source.Count; i++)
            {
                output[i] = source[i].Replace(oldToken, newToken);
            }
            return output;
        }
    }
}
