using System;
using System.Collections.Generic;
using UnityEngine;

namespace Heroes.Presentation
{
    /// <summary>
    /// Base for every tuning asset: the look and feel numbers of one source file (positions, sizes, timings, colours,
    /// counts), moved out of the code so a designer can change them in the Inspector. Each subclass lives in
    /// Presentation/Tuning/&lt;Source&gt;Tuning.cs and its field initialisers hold the code defaults. Read it with
    /// <see cref="Tuning{T}.I"/>. Heroes, Data, Create tuning assets writes the asset files. The recipe is in
    /// docs/part8/tuning-pattern.md.
    /// </summary>
    public abstract class TuningAsset : ScriptableObject
    {
        /// <summary>Resources folder the assets load from, under Assets/Heroes/Resources.</summary>
        public const string Folder = "Tuning";

        /// <summary>Bumped by <see cref="ClearAllCaches"/>; each <see cref="Tuning{T}"/> reloads when it changes.</summary>
        internal static int Generation;

        /// <summary>Makes every <see cref="Tuning{T}.I"/> look for its asset again on next use (after the editor made new assets).</summary>
        public static void ClearAllCaches() { Generation++; }

        /// <summary>Every concrete tuning class in the Presentation assembly, the set that gets an asset on disk.</summary>
        public static List<Type> ConcreteTypes()
        {
            var list = new List<Type>();
            Type[] types;
            try { types = typeof(TuningAsset).Assembly.GetTypes(); }
            catch (System.Reflection.ReflectionTypeLoadException e) { types = e.Types; }
            foreach (var t in types)
                if (t != null && !t.IsAbstract && !t.IsGenericTypeDefinition && typeof(TuningAsset).IsAssignableFrom(t)) list.Add(t);
            list.Sort((a, b) => string.CompareOrdinal(a.Name, b.Name));
            return list;
        }
    }

    /// <summary>
    /// The tuning of type T: the asset Resources/Tuning/&lt;T name&gt; when one exists, else one instance built from the
    /// code defaults and never saved. Code runs the same with or without the asset. Treat the result as read only: in the
    /// editor it can be the asset on disk, and Play mode must not change assets.
    /// Read it once into a local at the top of a method, not per field per frame.
    /// </summary>
    public static class Tuning<T> where T : TuningAsset
    {
        static T cached; static bool tried, owned; static int generation;

        public static T I
        {
            get
            {
                if (generation != TuningAsset.Generation) { generation = TuningAsset.Generation; ClearCache(); }
                if (cached == null && !tried) { tried = true; cached = Resources.Load<T>(TuningAsset.Folder + "/" + typeof(T).Name); owned = false; }
                if (cached == null) { cached = ScriptableObject.CreateInstance<T>(); cached.hideFlags = HideFlags.DontSave; owned = true; }
                return cached;
            }
        }

        /// <summary>Forgets the cached instance so the next read loads again. Destroys only an instance made here, never an asset.</summary>
        public static void ClearCache()
        {
            if (owned && cached != null)
            {
                if (Application.isPlaying) UnityEngine.Object.Destroy(cached); else UnityEngine.Object.DestroyImmediate(cached);
            }
            cached = null; tried = false; owned = false;
        }
    }
}
