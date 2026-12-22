using UnityEditor;
using UnityEngine;

namespace Heroes.Editor
{
    /// <summary>
    /// Holds script reloads back while the Editor is in Play mode and lets them run once play stops. Other sessions commit
    /// to this checkout while the owner plays, and each change on disk used to reload scripts mid-fight: the reload wiped
    /// the play log's state, so the rest of that run went unrecorded (18 Dec, a run cut off 30 seconds after a commit).
    /// Same effect as the Editor preference "Recompile After Finished Playing", but for this project only and without
    /// touching anyone's preferences. Off in batchmode, where the test runner manages its own reloads.
    /// </summary>
    [InitializeOnLoad]
    static class PlayReloadLock
    {
        static bool locked;

        static PlayReloadLock() { EditorApplication.playModeStateChanged += OnPlayMode; }

        static void OnPlayMode(PlayModeStateChange s)
        {
            if (Application.isBatchMode) return;
            if (s == PlayModeStateChange.EnteredPlayMode && !locked) { EditorApplication.LockReloadAssemblies(); locked = true; }
            else if ((s == PlayModeStateChange.ExitingPlayMode || s == PlayModeStateChange.EnteredEditMode) && locked)
            {
                locked = false; EditorApplication.UnlockReloadAssemblies();
            }
        }
    }
}
