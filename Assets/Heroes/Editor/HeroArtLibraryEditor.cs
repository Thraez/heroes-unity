using System.Collections.Generic;
using Heroes.Logic;
using Heroes.Presentation;
using UnityEditor;
using UnityEngine;

namespace Heroes.Editor
{
    /// <summary>
    /// Inspector for the art library: every hero and boss from the catalog (or the rules roster when there is no catalog),
    /// each with all its slots, empty slots marked. Drag a sprite into a slot to set it; the importer keeps it. Heroes and
    /// bosses with no entry get an Add button. Entries whose slug matches no one are listed at the end.
    /// </summary>
    [CustomEditor(typeof(HeroArtLibrary))]
    public sealed class HeroArtLibraryEditor : UnityEditor.Editor
    {
        static readonly string[] HeroSlotsAll = { "bust", "bg", "char", "fx", "figure", "cutin", "splash" };
        static readonly string[] BossSlotsAll = { "bust", "bg", "figure", "broken", "cutin", "fx", "splash" };

        static bool onlyMissing, showRaw;
        static readonly Dictionary<string, bool> open = new Dictionary<string, bool>();
        GUIStyle emptyStyle;

        public override void OnInspectorGUI()
        {
            var lib = (HeroArtLibrary)target;
            if (emptyStyle == null) { emptyStyle = new GUIStyle(EditorStyles.miniLabel); emptyStyle.normal.textColor = new Color(1f, 0.45f, 0.4f); }

            EditorGUILayout.HelpBox("Drag a sprite into any slot. Heroes/Setup/Rebuild Art Library and the art inbox merge folder files in and keep sprites set here. PNGs under Assets/Heroes/Art get sprite import settings on first import.", MessageType.Info);
            onlyMissing = EditorGUILayout.ToggleLeft("Show only heroes and bosses with empty slots", onlyMissing);

            var heroNames = new List<string>(); var bossNames = new List<string>();
            var cat = HeroesCatalog.I;
            if (cat != null)
            {
                foreach (var h in cat.heroes) if (h != null) heroNames.Add(h.heroName);
                foreach (var b in cat.bosses) if (b != null) bossNames.Add(b.bossName);
            }
            else
            {
                foreach (var col in Data.Heroes) foreach (var h in col) heroNames.Add(h.Name);
                foreach (var b in Data.Bosses) bossNames.Add(b.Name);
            }
            heroNames.Sort(); bossNames.Sort();

            EditorGUILayout.Space();
            EditorGUILayout.LabelField("Heroes", EditorStyles.boldLabel);
            var heroSlugs = DrawGroup(lib, lib.heroes, heroNames, HeroSlotsAll, "h:");
            EditorGUILayout.Space();
            EditorGUILayout.LabelField("Bosses", EditorStyles.boldLabel);
            var bossSlugs = DrawGroup(lib, lib.bosses, bossNames, BossSlotsAll, "b:");

            DrawExtras(lib, lib.heroes, heroSlugs, HeroSlotsAll, "Hero entries that match no hero");
            DrawExtras(lib, lib.bosses, bossSlugs, BossSlotsAll, "Boss entries that match no boss");

            EditorGUILayout.Space();
            showRaw = EditorGUILayout.Foldout(showRaw, "Raw lists", true);
            if (showRaw) DrawDefaultInspector();
        }

        HashSet<string> DrawGroup(HeroArtLibrary lib, List<HeroArtLibrary.Entry> list, List<string> names, string[] slots, string key)
        {
            var slugs = new HashSet<string>();
            foreach (var name in names)
            {
                var slug = HeroArtLibrary.Slug(name); slugs.Add(slug);
                HeroArtLibrary.Entry e = null;
                foreach (var x in list) if (x != null && x.slug == slug) { e = x; break; }
                int filled = 0; if (e != null) foreach (var s in slots) if (e.Get(s) != null) filled++;
                if (onlyMissing && filled == slots.Length) continue;

                if (e == null)
                {
                    EditorGUILayout.BeginHorizontal();
                    EditorGUILayout.LabelField($"{name}  (no entry, 0/{slots.Length})", emptyStyle);
                    if (GUILayout.Button("Add entry", GUILayout.Width(80)))
                    {
                        Undo.RecordObject(lib, "Add art entry");
                        list.Add(new HeroArtLibrary.Entry { slug = slug });
                        EditorUtility.SetDirty(lib);
                        GUIUtility.ExitGUI();   // the layout changed; redraw next frame
                    }
                    EditorGUILayout.EndHorizontal();
                    continue;
                }
                DrawEntry(lib, e, $"{name}  ({filled}/{slots.Length})", slots, key + slug);
            }
            return slugs;
        }

        void DrawExtras(HeroArtLibrary lib, List<HeroArtLibrary.Entry> list, HashSet<string> known, string[] slots, string title)
        {
            bool header = false;
            foreach (var e in list)
            {
                if (e == null || known.Contains(e.slug)) continue;
                if (!header) { EditorGUILayout.Space(); EditorGUILayout.LabelField(title, EditorStyles.boldLabel); header = true; }
                DrawEntry(lib, e, string.IsNullOrEmpty(e.slug) ? "(no slug)" : e.slug, slots, "x:" + e.slug);
            }
        }

        void DrawEntry(HeroArtLibrary lib, HeroArtLibrary.Entry e, string title, string[] slots, string key)
        {
            open.TryGetValue(key, out bool isOpen);
            isOpen = EditorGUILayout.Foldout(isOpen, title, true);
            open[key] = isOpen;
            if (!isOpen) return;
            EditorGUI.indentLevel++;
            foreach (var slot in slots)
            {
                var cur = e.Get(slot);
                EditorGUILayout.BeginHorizontal();
                EditorGUI.BeginChangeCheck();
                var next = (Sprite)EditorGUILayout.ObjectField(slot, cur, typeof(Sprite), false);
                if (EditorGUI.EndChangeCheck())
                {
                    Undo.RecordObject(lib, "Set art slot");
                    e.Set(slot, next);
                    EditorUtility.SetDirty(lib);
                }
                if (cur == null) GUILayout.Label("empty", emptyStyle, GUILayout.Width(40));
                else GUILayout.Space(44);
                EditorGUILayout.EndHorizontal();
            }
            EditorGUI.indentLevel--;
        }
    }
}
