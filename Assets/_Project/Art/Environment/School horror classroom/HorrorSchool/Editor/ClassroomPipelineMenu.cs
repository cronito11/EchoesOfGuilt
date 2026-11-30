using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;

namespace RetroStyleGames.HorrorSchool.Editor
{
    // Opens a Classroom demo / overview scene and switches the project to the scene's render pipeline
    // (Graphics default pipeline + clears the per-quality overrides). Opening a scene file by hand does not switch pipelines.
    public static class ClassroomPipelineMenu
    {
        const string Root = "Assets/RetroStyleGames/HorrorSchool";
        const string Menu = "Tools/RetroStyleGames/HorrorSchool Classroom/";

        [MenuItem(Menu + "Open Built-in Demo")] static void BiRPDemo() => Open("BiRP", "Demo");
        [MenuItem(Menu + "Open URP Demo")] static void URPDemo() => Open("URP", "Demo");
        [MenuItem(Menu + "Open HDRP Demo")] static void HDRPDemo() => Open("HDRP", "Demo");
        [MenuItem(Menu + "Open Built-in Overview")] static void BiRPOverview() => Open("BiRP", "Overview");
        [MenuItem(Menu + "Open URP Overview")] static void URPOverview() => Open("URP", "Overview");
        [MenuItem(Menu + "Open HDRP Overview")] static void HDRPOverview() => Open("HDRP", "Overview");

        static void Open(string rp, string scene)
        {
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
            RenderPipelineAsset pipeline = null;
            if (rp != "BiRP")
            {
                pipeline = AssetDatabase.LoadAssetAtPath<RenderPipelineAsset>($"{Root}/Settings/{rp}/RP_RSG_HorrorSchool_{rp}.asset");
                if (pipeline == null)
                {
                    Debug.LogError($"HorrorSchool Classroom: install the {rp} package (Package Manager) before opening this scene.");
                    return;
                }
            }
            int current = QualitySettings.GetQualityLevel();
            for (int i = 0; i < QualitySettings.names.Length; i++)
            {
                QualitySettings.SetQualityLevel(i, false);
                QualitySettings.renderPipeline = null;
            }
            QualitySettings.SetQualityLevel(current, false);
            GraphicsSettings.defaultRenderPipeline = pipeline;
            EditorSceneManager.OpenScene($"{Root}/Scenes/HorrorSchool_Classroom_{scene}_{rp}.unity");
        }
    }
}
