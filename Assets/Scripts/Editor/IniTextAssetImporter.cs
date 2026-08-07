using System.IO;
using UnityEditor.AssetImporters;
using UnityEngine;

[ScriptedImporter(1, "ini")]
public sealed class IniTextAssetImporter : ScriptedImporter
{
    public override void OnImportAsset(AssetImportContext context)
    {
        string text = File.Exists(context.assetPath)
            ? File.ReadAllText(context.assetPath)
            : string.Empty;
        TextAsset asset = new TextAsset(text)
        {
            name = Path.GetFileNameWithoutExtension(context.assetPath)
        };
        context.AddObjectToAsset("ini", asset);
        context.SetMainObject(asset);
    }
}
