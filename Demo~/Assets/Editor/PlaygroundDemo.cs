using System.Linq;
using UnityEditor;
using UnityEditor.PackageManager.UI;
using UnityEditor.SceneManagement;

internal static class PlaygroundDemo
{
    [MenuItem("Tools/Character Framework/Open Playground")]
    public static void Open()
    {
        if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())
            return;

        var sample = Sample.FindByPackageInfo("com.agos.character-controller", null)
            .Single(item => item.displayName == "Controller Playground");

        if (!sample.isImported && !sample.Import(Sample.ImportOptions.None))
            throw new System.InvalidOperationException("Could not import the controller playground.");

        AssetDatabase.Refresh();
        var scene = AssetDatabase.FindAssets("ControllerPlayground t:Scene", new[] { "Assets/Samples" }).Single();
        EditorSceneManager.OpenScene(AssetDatabase.GUIDToAssetPath(scene));
    }
}
