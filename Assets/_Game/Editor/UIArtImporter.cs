using UnityEditor;
using UnityEngine;

// Import settings for the UI art in Assets/_Game/Resources/UI (cut from Design/Mockups):
// single sprites, no mipmaps, high-quality compression, and 9-slice borders on the rounded rectangle.
public class UIArtImporter : AssetPostprocessor
{
    const string Folder = "Assets/_Game/Resources/UI/";

    void OnPreprocessTexture()
    {
        if (!assetPath.StartsWith(Folder)) return;
        TextureImporter importer = (TextureImporter)assetImporter;
        importer.textureType = TextureImporterType.Sprite;
        importer.spriteImportMode = SpriteImportMode.Single;
        importer.mipmapEnabled = false;
        importer.alphaIsTransparency = true;
        importer.maxTextureSize = 2048;
        importer.textureCompression = TextureImporterCompression.CompressedHQ;
        importer.filterMode = FilterMode.Bilinear;
        importer.spritePixelsPerUnit = 100f;
        if (assetPath.EndsWith("/round_rect.png")) importer.spriteBorder = new Vector4(40f, 40f, 40f, 40f);
    }
}

// Art copied in before UIArtImporter existed was imported as plain textures; reimport it once as sprites.
[InitializeOnLoad]
static class UIArtReimport
{
    static UIArtReimport()
    {
        EditorApplication.delayCall += () =>
        {
            foreach (string guid in AssetDatabase.FindAssets("t:Texture2D", new[] { "Assets/_Game/Resources/UI" }))
            {
                string path = AssetDatabase.GUIDToAssetPath(guid);
                TextureImporter importer = AssetImporter.GetAtPath(path) as TextureImporter;
                bool needsBorder = path.EndsWith("/round_rect.png") && importer != null && importer.spriteBorder == Vector4.zero;
                if (importer != null && (importer.textureType != TextureImporterType.Sprite || needsBorder))
                    AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceUpdate);
            }
        };
    }
}
