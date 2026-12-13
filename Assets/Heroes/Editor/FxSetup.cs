using UnityEditor;
using UnityEngine;
using Heroes.VFX;

namespace Heroes.Editor
{
    /// <summary>
    /// Makes the effect assets the runtime loads: Resources/HeroesFxAssets.asset (shader reference for player builds)
    /// and VFX/FxFeel.asset (tuning). Safe to rerun. Batchmode: -executeMethod Heroes.Editor.FxSetup.Run
    /// </summary>
    public static class FxSetup
    {
        const string AssetsPath = "Assets/Heroes/Resources/HeroesFxAssets.asset";
        const string FeelPath = "Assets/Heroes/VFX/FxFeel.asset";

        [MenuItem("Heroes/Setup/Fx Assets")]
        public static void Run()
        {
            var feel = AssetDatabase.LoadAssetAtPath<FxFeel>(FeelPath);
            if (feel == null) { feel = ScriptableObject.CreateInstance<FxFeel>(); AssetDatabase.CreateAsset(feel, FeelPath); }
            var a = AssetDatabase.LoadAssetAtPath<FxAssets>(AssetsPath);
            if (a == null) { a = ScriptableObject.CreateInstance<FxAssets>(); AssetDatabase.CreateAsset(a, AssetsPath); }
            a.fxShader = Shader.Find("Heroes/Fx");
            a.feel = feel;
            if (a.fxShader == null) Debug.LogError("[HeroesSetup] Heroes/Fx shader not found");
            EditorUtility.SetDirty(a);
            AssetDatabase.SaveAssets();
            Debug.Log("[HeroesSetup] Fx assets ready");
        }
    }
}
