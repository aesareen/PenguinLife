using System.Collections.Generic;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace PenguinLife.IceFishing.EditorTools
{
    /// <summary>Menu: Penguin Life > Create Ice Fishing Scene. Makes and saves a ready-to-play scene.</summary>
    public static class IceFishingSceneBuilder
    {
        const string ScenePath = "Assets/Scenes/IceFishing.unity";

        [MenuItem("Penguin Life/Create Ice Fishing Scene")]
        public static void CreateScene()
        {
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;

            var scene = EditorSceneManager.NewScene(NewSceneSetup.DefaultGameObjects, NewSceneMode.Single);
            var go = new GameObject("IceFishingGame");
            go.AddComponent<IceFishingGame>();

            if (!AssetDatabase.IsValidFolder("Assets/Scenes")) AssetDatabase.CreateFolder("Assets", "Scenes");
            EditorSceneManager.SaveScene(scene, ScenePath);

            var scenes = new List<EditorBuildSettingsScene>(EditorBuildSettings.scenes);
            if (!scenes.Exists(s => s.path == ScenePath))
            {
                scenes.Add(new EditorBuildSettingsScene(ScenePath, true));
                EditorBuildSettings.scenes = scenes.ToArray();
            }

            Selection.activeGameObject = go;
            Debug.Log("Ice Fishing scene created at " + ScenePath + ". Press Play!");
        }
    }
}
