using UnityEditor;
using UnityEngine;

public class FixLogoTexture {
    [MenuItem("Tools/Sense And Serve/Fix Logo Texture")]
    public static void Run() {
        string path = "Assets/Logo/Sense_and_Serve_Logo_Transparent.png";
        TextureImporter importer = AssetImporter.GetAtPath(path) as TextureImporter;
        if (importer != null) {
            importer.textureType = TextureImporterType.Sprite;
            importer.spriteImportMode = SpriteImportMode.Single;
            importer.alphaIsTransparency = true;
            importer.SaveAndReimport();
            Debug.Log("Successfully converted Logo to Sprite!");
        } else {
            Debug.LogError("Could not find TextureImporter for the logo.");
        }
    }
}
