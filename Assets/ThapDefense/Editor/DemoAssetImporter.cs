using UnityEditor;
public class DemoAssetImporter : AssetPostprocessor {
    void OnPreprocessTexture() {
        if(!assetPath.Contains("/Resources/DemoAssets/")) return;
        var importer=(TextureImporter)assetImporter;
        importer.textureType=TextureImporterType.Sprite; importer.spriteImportMode=SpriteImportMode.Single;
        importer.spritePixelsPerUnit=512; importer.alphaIsTransparency=true;
        importer.textureCompression=TextureImporterCompression.Uncompressed;
    }
}
