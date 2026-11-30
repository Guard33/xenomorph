using UnityEditor;
using UnityEngine;

// The party room art in Assets/Resources/Party imports as pixel art: 16 pixels per tile, no blur,
// pivot in the middle (made by Tools/make_party_art.py).
public class PartyArtImporter : AssetPostprocessor
{
    void OnPreprocessTexture()
    {
        if (!assetPath.Replace('\\', '/').StartsWith("Assets/Resources/Party/")) return;
        TextureImporter ti = (TextureImporter)assetImporter;
        ti.textureType = TextureImporterType.Sprite;
        ti.spriteImportMode = SpriteImportMode.Single;
        ti.spritePixelsPerUnit = 16f;
        ti.filterMode = FilterMode.Point;
        ti.textureCompression = TextureImporterCompression.Uncompressed;
        ti.mipmapEnabled = false;
        ti.alphaIsTransparency = true;
        ti.spritePivot = new Vector2(0.5f, 0.5f);
    }
}
