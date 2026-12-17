using UnityEditor;

sealed class MobileArtImport : AssetPostprocessor {
    void OnPreprocessTexture(){
        if(!assetPath.StartsWith("Assets/Resources/",System.StringComparison.Ordinal)
           ||!assetPath.EndsWith(".png",System.StringComparison.OrdinalIgnoreCase))return;
        switch(System.IO.Path.GetFileNameWithoutExtension(assetPath)){
            case "hearts":case "sip":case "reactions":case "pour":case "farewell":case "haunt":break;
            default:return;
        }
        var texture=(TextureImporter)assetImporter;
        texture.npotScale=TextureImporterNPOTScale.None;
        texture.isReadable=false;
        texture.mipmapEnabled=true;
        texture.alphaIsTransparency=true;
        var android=texture.GetPlatformTextureSettings("Android");
        android.name="Android";
        android.overridden=true;
        android.maxTextureSize=2048;
        android.format=TextureImporterFormat.ETC2_RGBA8;
        texture.SetPlatformTextureSettings(android);
    }
}
