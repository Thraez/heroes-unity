using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using Heroes.Presentation;

namespace Heroes.Editor
{
    /// <summary>Adds the HeroesApp menu object to the Main scene. Batchmode: -executeMethod Heroes.Editor.HeroesSceneMenu.AddApp</summary>
    public static class HeroesSceneMenu
    {
        const string ScenePath = "Assets/Heroes/Scenes/Main.unity";

        [MenuItem("Heroes/Scene/Add app to Main scene")]
        public static void AddApp()
        {
            var scene = SceneManager.GetSceneByPath(ScenePath);
            if (!scene.IsValid() || !scene.isLoaded)
            {
                if (!Application.isBatchMode && !EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
                scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
            }
            foreach (var root in scene.GetRootGameObjects())
                if (root.GetComponentInChildren<HeroesApp>(true) != null) { Debug.Log("HeroesApp is already in " + ScenePath); return; }

            var go = new GameObject("HeroesApp");
            SceneManager.MoveGameObjectToScene(go, scene);
            var app = go.AddComponent<HeroesApp>();
            foreach (var root in scene.GetRootGameObjects())
            {
                var g = root.GetComponentInChildren<HeroesGame>(true);
                if (g != null) { app.game = g; break; }
            }
            Undo.RegisterCreatedObjectUndo(go, "Add HeroesApp");
            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
            Debug.Log("Added HeroesApp to " + ScenePath);
        }
    }
}
