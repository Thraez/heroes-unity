using UnityEngine;

namespace Heroes.VFX
{
    /// <summary>
    /// Asset references the effect code needs in a player build, where Shader.Find cannot see unreferenced shaders.
    /// Lives at Assets/Heroes/Resources/HeroesFxAssets.asset (made by the editor setup script).
    /// </summary>
    [CreateAssetMenu(menuName = "Heroes/Fx Assets", fileName = "HeroesFxAssets")]
    public sealed class FxAssets : ScriptableObject
    {
        public Shader fxShader;
        public FxFeel feel;
    }
}
