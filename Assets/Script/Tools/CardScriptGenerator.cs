using UnityEditor;
using UnityEngine;

public class CardScriptGenerator
{
    private const string templatePath = "Assets/Editor/CardDataTemplate.cs.txt";

    [MenuItem("Assets/Create/CardData Script", false, 80)]
    public static void CreateCardScript()
    {
        ProjectWindowUtil.CreateScriptAssetFromTemplateFile(templatePath, "NewCard.cs");
    }
}
