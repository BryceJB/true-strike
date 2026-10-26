using UnityEngine;

namespace TrueStrike.Game
{
    /// <summary>Placeholder materials that work with either the Universal or the built-in render pipeline.</summary>
    public static class Materials
    {
        public static Material Lit(Color color)
        {
            return Make(color, "Universal Render Pipeline/Lit", "Standard");
        }

        public static Material Unlit(Color color)
        {
            return Make(color, "Universal Render Pipeline/Unlit", "Unlit/Color");
        }

        /// <summary>Uses vertex colours with alpha, for the blade trail.</summary>
        public static Material Trail()
        {
            return Make(Color.white, "Sprites/Default", "Sprites/Default");
        }

        public static Material Checker(Color a, Color b, float tiles)
        {
            var texture = new Texture2D(2, 2) { filterMode = FilterMode.Point, wrapMode = TextureWrapMode.Repeat };
            texture.SetPixels(new[] { a, b, b, a });
            texture.Apply();
            var material = Lit(Color.white);
            material.mainTexture = texture;
            material.mainTextureScale = new Vector2(tiles, tiles);
            return material;
        }

        static Material Make(Color color, string preferred, string fallback)
        {
            var shader = Shader.Find(preferred);
            if (shader == null) shader = Shader.Find(fallback);
            return new Material(shader) { color = color };
        }
    }
}
