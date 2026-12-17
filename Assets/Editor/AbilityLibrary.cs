using UnityEditor;
using System.IO;

public static class AbilityLibrary {
    [MenuItem("Melody/Create missing card assets")]
    static void Create() {
        Directory.CreateDirectory("Assets/Resources/Cards");
        AssetDatabase.Refresh();
        foreach(var card in Ability.Build()) {
            string path="Assets/Resources/Cards/"+card.id+".asset";
            if(!File.Exists(path)) AssetDatabase.CreateAsset(card,path);
        }
        AssetDatabase.SaveAssets();
    }
}
