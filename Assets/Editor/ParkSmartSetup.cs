using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace ParkSmart
{
    public static class ParkSmartSetup
    {
        [MenuItem("ParkSmart/Create Editable Game Scene")]
        public static void CreateEditableScene()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode)
            {
                EditorUtility.DisplayDialog("ParkSmart", "Stop Play mode before creating the editable scene.", "OK");
                return;
            }
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
            PlayerSettings.runInBackground = true;
            PlayerSettings.companyName = "StudentProjects";
            PlayerSettings.productName = "ParkSmart";
            PlayerSettings.defaultScreenWidth = 1280;
            PlayerSettings.defaultScreenHeight = 720;
            Directory.CreateDirectory("Assets/Scenes");
            AssetDatabase.Refresh();
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            var controller = new GameObject("ParkSmart - Game Controller");
            var game = controller.AddComponent<ParkGame>();
            game.BuildEditableScene();
            string path = AssetDatabase.GenerateUniqueAssetPath("Assets/Scenes/ParkSmart_Editable.unity");
            AssetDatabase.SaveAssets();
            if (!EditorSceneManager.SaveScene(scene, path))
            {
                Debug.LogError("ParkSmart: could not save the editable scene.");
                return;
            }
            EditorBuildSettings.scenes = new[] { new EditorBuildSettingsScene(path, true) };
            AssetDatabase.SaveAssets();
            Selection.activeGameObject = controller;
            if (SceneView.lastActiveSceneView != null)
                SceneView.lastActiveSceneView.LookAt(new Vector3(0, 0, 2), Quaternion.Euler(55, 0, 0), 35f);
            Debug.Log("Editable ParkSmart scene saved: " + path + "\nThe environment is visible outside Play mode.");
        }
    }
}