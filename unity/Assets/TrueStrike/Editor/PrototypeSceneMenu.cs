using System.IO;
using TrueStrike.Game;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace TrueStrike.EditorTools
{
    /// <summary>Adds True Strike > Open Prototype Scene to Unity's menu bar.</summary>
    public static class PrototypeSceneMenu
    {
        const string SceneFolder = "Assets/TrueStrike/Scenes";
        const string ScenePath = SceneFolder + "/Prototype.unity";

        [MenuItem("True Strike/Open Prototype Scene")]
        public static void OpenPrototypeScene()
        {
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;

            if (File.Exists(ScenePath))
            {
                EditorSceneManager.OpenScene(ScenePath);
                return;
            }

            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            new GameObject("True Strike").AddComponent<PrototypeBootstrap>();
            Directory.CreateDirectory(SceneFolder);
            EditorSceneManager.SaveScene(scene, ScenePath);
            EditorBuildSettings.scenes = new[] { new EditorBuildSettingsScene(ScenePath, true) };
            Debug.Log("True Strike: created " + ScenePath + ". Press Play to fight.");
        }
    }
}
