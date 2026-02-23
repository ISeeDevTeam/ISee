using UnityEditor;
using UnityEngine;
using System.IO;

// Utility to create a rounded 9-slice sprite (PNG) into Assets/Textures
public static class RoundedSpriteCreator
{
    [MenuItem("Assets/Create/Rounded 9-Slice Sprite")]
    public static void CreateRoundedSprite()
    {
        int size = 128; // texture size (square)
        int radius = 24; // corner radius in pixels
        int border = radius; // sprite border for 9-slice
        // IMPORTANT: Use white RGB so the Image.color in Unity can tint the sprite.
        // If the sprite's pixels are black, tinting (multiplicative) will remain black.
        Color color = new Color(1f, 1f, 1f, 0.95f); // default panel base: white with slight alpha

        string dir = "Assets/Textures";
        if (!Directory.Exists(dir)) Directory.CreateDirectory(dir);
        string path = Path.Combine(dir, "rounded_popup.png");

        var tex = new Texture2D(size, size, TextureFormat.ARGB32, false);
        for (int y = 0; y < size; y++)
        {
            for (int x = 0; x < size; x++)
            {
                float alpha = color.a;

                // bottom-left corner
                if (x < radius && y < radius)
                {
                    float cx = radius - 0.5f;
                    float cy = radius - 0.5f;
                    float dx = x - cx;
                    float dy = y - cy;
                    float d = Mathf.Sqrt(dx * dx + dy * dy);
                    float t = Mathf.Clamp01(radius - d);
                    alpha *= t;
                }
                // bottom-right corner
                else if (x >= size - radius && y < radius)
                {
                    float cx = size - radius + 0.5f - 1f;
                    float cy = radius - 0.5f;
                    float dx = x - cx;
                    float dy = y - cy;
                    float d = Mathf.Sqrt(dx * dx + dy * dy);
                    float t = Mathf.Clamp01(radius - d);
                    alpha *= t;
                }
                // top-left corner
                else if (x < radius && y >= size - radius)
                {
                    float cx = radius - 0.5f;
                    float cy = size - radius + 0.5f - 1f;
                    float dx = x - cx;
                    float dy = y - cy;
                    float d = Mathf.Sqrt(dx * dx + dy * dy);
                    float t = Mathf.Clamp01(radius - d);
                    alpha *= t;
                }
                // top-right corner
                else if (x >= size - radius && y >= size - radius)
                {
                    float cx = size - radius + 0.5f - 1f;
                    float cy = size - radius + 0.5f - 1f;
                    float dx = x - cx;
                    float dy = y - cy;
                    float d = Mathf.Sqrt(dx * dx + dy * dy);
                    float t = Mathf.Clamp01(radius - d);
                    alpha *= t;
                }

                // For pixels near the corner edge we applied alpha scaling; other pixels keep full alpha
                Color px = new Color(color.r, color.g, color.b, alpha);
                tex.SetPixel(x, y, px);
            }
        }

        tex.Apply();

        byte[] png = tex.EncodeToPNG();
        File.WriteAllBytes(path, png);
        Object.DestroyImmediate(tex);

        AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceUpdate);

        // Configure importer as a 9-slice sprite
        var importer = AssetImporter.GetAtPath(path) as TextureImporter;
        if (importer != null)
        {
            importer.textureType = TextureImporterType.Sprite;
            importer.spriteImportMode = SpriteImportMode.Single;
            importer.alphaIsTransparency = true;
            importer.mipmapEnabled = false;
            importer.maxTextureSize = 256;
            importer.sRGBTexture = true;
            importer.isReadable = false;
            importer.spriteBorder = new Vector4(border, border, border, border);
            importer.SaveAndReimport();
        }

        AssetDatabase.Refresh();

        var sprite = AssetDatabase.LoadAssetAtPath<Sprite>(path);
        Selection.activeObject = sprite;

        Debug.Log($"Created rounded 9-slice sprite at {path}");
    }
}
