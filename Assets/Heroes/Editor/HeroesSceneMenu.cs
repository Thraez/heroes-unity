using System;
using System.Reflection;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using Heroes.Presentation;

namespace Heroes.Editor
{
    /// <summary>
    /// Scene and play helpers: adds the HeroesApp menu object to the Main scene (batchmode: -executeMethod
    /// Heroes.Editor.HeroesSceneMenu.AddApp), Play from Main, and a 1080 x 2400 Game view size.
    /// </summary>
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

        /// <summary>Opens Main.unity (asking to save the open scene first) and enters Play. In Play it stops instead.</summary>
        [MenuItem("Heroes/Play/Play from Main")]
        public static void PlayFromMain()
        {
            if (EditorApplication.isPlaying) { EditorApplication.isPlaying = false; return; }
            var active = SceneManager.GetActiveScene();
            if (active.path != ScenePath)
            {
                if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
                EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
            }
            SelectPhoneGameViewSize(false);
            EditorApplication.isPlaying = true;
        }

        const int PhoneW = 1080, PhoneH = 2400;
        const string PhoneLabel = "Heroes phone 1080x2400";

        [MenuItem("Heroes/Play/Game view 1080 x 2400")]
        static void GameViewMenu() { SelectPhoneGameViewSize(true); }

        /// <summary>
        /// Adds a fixed 1080 x 2400 size to the Game view list (once) and selects it. Unity has no public API for this, so it
        /// goes through the internal GameViewSizes types by reflection; when those change, it logs how to add the size by
        /// hand. loud: also log success.
        /// </summary>
        static void SelectPhoneGameViewSize(bool loud)
        {
            try
            {
                var asm = typeof(UnityEditor.Editor).Assembly;
                var sizesType = asm.GetType("UnityEditor.GameViewSizes");
                var sizeType = asm.GetType("UnityEditor.GameViewSize");
                var sizeKind = asm.GetType("UnityEditor.GameViewSizeType");
                var single = typeof(ScriptableSingleton<>).MakeGenericType(sizesType);
                var sizes = single.GetProperty("instance", BindingFlags.Public | BindingFlags.Static).GetValue(null);
                var groupType = sizesType.GetProperty("currentGroupType", BindingFlags.Public | BindingFlags.Instance).GetValue(sizes);
                var group = sizesType.GetMethod("GetGroup", BindingFlags.Public | BindingFlags.Instance).Invoke(sizes, new[] { groupType });
                var texts = (string[])group.GetType().GetMethod("GetDisplayTexts", BindingFlags.Public | BindingFlags.Instance).Invoke(group, null);
                int index = -1;
                for (int i = 0; i < texts.Length; i++) if (texts[i].StartsWith(PhoneLabel)) { index = i; break; }
                if (index < 0)
                {
                    var fixedRes = Enum.Parse(sizeKind, "FixedResolution");
                    var size = Activator.CreateInstance(sizeType, fixedRes, PhoneW, PhoneH, PhoneLabel);
                    group.GetType().GetMethod("AddCustomSize", BindingFlags.Public | BindingFlags.Instance).Invoke(group, new[] { size });
                    sizesType.GetMethod("SaveToHDD", BindingFlags.Public | BindingFlags.Instance)?.Invoke(sizes, null);
                    texts = (string[])group.GetType().GetMethod("GetDisplayTexts", BindingFlags.Public | BindingFlags.Instance).Invoke(group, null);
                    for (int i = 0; i < texts.Length; i++) if (texts[i].StartsWith(PhoneLabel)) { index = i; break; }
                }
                if (index < 0) throw new Exception("size not found after adding it");

                var gameViewType = asm.GetType("UnityEditor.GameView");
                var view = EditorWindow.GetWindow(gameViewType, false, null, false);
                var select = gameViewType.GetMethod("SizeSelectionCallback", BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance);
                if (select != null) select.Invoke(view, new object[] { index, null });
                else gameViewType.GetProperty("selectedSizeIndex", BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance)?.SetValue(view, index);
                if (loud) Debug.Log("[Heroes] Game view set to " + PhoneLabel + ".");
            }
            catch (Exception e)
            {
                Debug.LogWarning("[Heroes] Could not set the Game view size from code (" + e.GetBaseException().Message + "). Add it by hand: Game view, size menu, +, Fixed Resolution 1080 x 2400.");
            }
        }
    }
}
