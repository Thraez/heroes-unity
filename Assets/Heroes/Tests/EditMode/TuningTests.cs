// Every tuning class must build a whole default with no asset on disk: the code runs on these defaults until the asset
// exists, and Unity only fills a missing nested group or string when it loads an asset, not on a bare CreateInstance.
using System;
using System.Collections;
using System.Collections.Generic;
using System.Reflection;
using Heroes.Presentation;
using NUnit.Framework;
using UnityEngine;

namespace Heroes.Tests.EditMode
{
    /// <summary>
    /// A small example in the shape the migrate workers write, so the checks below have something to run on before the
    /// first real tuning class exists. It lives in the test assembly, so the Create tuning assets menu never sees it.
    /// </summary>
    public sealed class ExampleTuning : TuningAsset
    {
        [Serializable]
        public sealed class PopLook
        {
            [Tooltip("Font size in canvas pixels.")] public float size = 58;
            [Tooltip("Seconds on screen.")] public float life = 0.9f;
            public Color colour = new Color(1f, 0.89f, 0.48f);
        }

        [Header("Example")]
        [Tooltip("Most numbers shown at once.")] public int maxShown = 6;
        [UnityEngine.Range(0f, 1f)] public float dim = 0.35f;
        public string label = "TOTAL";
        public Vector2 offset = new Vector2(0, 175);
        public PopLook big = new PopLook { size = 132, life = 1.1f };
        public PopLook small = new PopLook();
        public PopLook[] extra = { new PopLook() };
        public List<float> steps = new List<float> { 0.1f, 0.2f };
    }

    public class TuningTests
    {
        static IEnumerable<Type> AllTypes()
        {
            foreach (var t in TuningAsset.ConcreteTypes()) yield return t;
            yield return typeof(ExampleTuning);
        }

        [TearDown]
        public void TearDown()
        {
            foreach (var t in AllTypes()) Clear(t);
        }

        static object Current(Type t) => typeof(Tuning<>).MakeGenericType(t).GetProperty("I", BindingFlags.Public | BindingFlags.Static).GetValue(null);
        static void Clear(Type t) => typeof(Tuning<>).MakeGenericType(t).GetMethod("ClearCache", BindingFlags.Public | BindingFlags.Static).Invoke(null, null);

        [Test]
        public void ConcreteTypesSkipsTheTestAssembly()
        {
            Assert.IsFalse(TuningAsset.ConcreteTypes().Contains(typeof(ExampleTuning)), "only Presentation classes get assets");
        }

        [Test]
        public void TheStatusRowHasItsOwnBand()
        {
            // its pills used to lie over the boss's head and behind the side boxes
            var k = ScriptableObject.CreateInstance<BossPlateTuning>();
            float bottom = k.statusPos.y, top = bottom + k.statusSize.y;
            Assert.LessOrEqual(top, k.dazeRowY, "under the daze meter");
            foreach (float box in new[] { k.traitPos.y + k.boxSize.y, k.intentPos.y + k.boxSize.y, k.rushPos.y + k.rushSize.y })
                Assert.LessOrEqual(box, bottom, "over the trait, intent and Rush boxes");
            UnityEngine.Object.DestroyImmediate(k);
        }

        [Test]
        public void EveryPropPointIsOnAKnownFigure()
        {
            var k = ScriptableObject.CreateInstance<HeroStageTuning>();
            foreach (var p in k.props)
            {
                Assert.IsTrue(Array.Exists(k.figures, f => f.hero == p.hero), p.hero);
                Assert.IsTrue(k.PropFor(p.hero, out var at) && at.x > 0 && at.x < 1 && at.y > 0 && at.y < 1, p.hero);
            }
            Assert.IsFalse(k.PropFor("Nobody", out _));
            UnityEngine.Object.DestroyImmediate(k);
        }

        [Test]
        public void FrostLeavesTheMiddleOfAGemClear()
        {
            var k = ScriptableObject.CreateInstance<HeroesGameHudTuning>(); var f = k.iceFrostSizes;
            float s = 192 - 2 * k.iceInset, clear = 50;   // canvas px round the cell's middle that stay free
            foreach (float size in new[] { f.x, f.y, f.z, f.w }) Assert.LessOrEqual(k.iceFrostInset + size, s * 0.5f - clear * 0.5f);
            Assert.LessOrEqual(k.iceGlass.a, 0.15f, "the pane itself stays clear");
            UnityEngine.Object.DestroyImmediate(k);
        }

        [Test]
        public void EveryTuningDefaultHasNoNullFields()
        {
            var problems = new List<string>();
            foreach (var t in AllTypes())
            {
                var inst = ScriptableObject.CreateInstance(t);
                try { CheckFields(inst, t, t.Name, problems, 0); }
                finally { UnityEngine.Object.DestroyImmediate(inst); }
            }
            Assert.IsEmpty(problems, "give these fields a default in the initialiser:\n" + string.Join("\n", problems));
        }

        // Every hero has a place in the cutscene band and at least one prop point, on its picture.
        [Test]
        public void EveryHeroHasABandLookAndAProp()
        {
            var k = ScriptableObject.CreateInstance<HeroBandTuning>();
            try
            {
                foreach (var col in Heroes.Logic.Data.Heroes)
                    foreach (var h in col)
                    {
                        var l = k.Find(HeroArtLibrary.Slug(h.Name));
                        Assert.IsNotNull(l, h.Name + " has no entry in HeroBandTuning.heroes");
                        Assert.IsNotEmpty(l.props, h.Name);
                        var names = new HashSet<string> { "" };
                        foreach (var p in l.props)
                        {
                            Assert.IsTrue(p.at.x >= 0 && p.at.x <= 1 && p.at.y >= 0 && p.at.y <= 1, h.Name + " " + p.name + " is off the picture");
                            Assert.IsTrue(names.Add(p.name), h.Name + " has two props called " + p.name);
                            Assert.AreEqual(0f, LivingFigure.Weight(p.at, new[] { p.at }), 1e-4f, h.Name + " " + p.name + " sways");
                        }
                        Assert.IsTrue(names.Contains(l.trailProp) && names.Contains(l.launchInBand), h.Name + " names a prop it does not have");
                    }
                Assert.AreEqual(5, k.drift.Length, "one drift per element"); Assert.AreEqual(5, k.trail.Length, "one trail per element");
                Assert.Greater(LivingFigure.Weight(new Vector2(0, 0.5f), null), 0.9f, "the far edge should sway");
                Assert.AreEqual(0f, LivingFigure.Weight(new Vector2(0, 1), null), 1e-4f, "the feet should not");
            }
            finally { UnityEngine.Object.DestroyImmediate(k); }
        }

        [Test]
        public void TuningIWorksWithNoAsset()
        {
            Assert.IsNull(Resources.Load(TuningAsset.Folder + "/" + nameof(ExampleTuning)), "the example must have no asset");
            foreach (var t in AllTypes())
            {
                var a = Current(t);
                Assert.IsNotNull(a, t.Name);
                Assert.AreSame(a, Current(t), t.Name + " is cached");
            }
            var ex = Tuning<ExampleTuning>.I;
            Assert.AreEqual(HideFlags.DontSave, ex.hideFlags);
            Assert.AreEqual(6, ex.maxShown);
            Assert.AreEqual(132f, ex.big.size);
            TuningAsset.ClearAllCaches();
            Assert.AreNotSame(ex, Tuning<ExampleTuning>.I, "ClearAllCaches makes a fresh read");
        }

        [Test]
        public void ResetToCodeDefaultsPutsEveryFieldBack()
        {
            foreach (var t in AllTypes())
            {
                var a = (TuningAsset)ScriptableObject.CreateInstance(t);
                var fresh = ScriptableObject.CreateInstance(t);
                try
                {
                    a.name = "Kept name";
                    string want = JsonUtility.ToJson(fresh);
                    int changed = 0;
                    foreach (var f in t.GetFields(BindingFlags.Instance | BindingFlags.Public))
                    {
                        if (f.FieldType == typeof(float)) { f.SetValue(a, (float)f.GetValue(a) + 7.5f); changed++; }
                        else if (f.FieldType == typeof(int)) { f.SetValue(a, (int)f.GetValue(a) + 7); changed++; }
                        else if (f.FieldType == typeof(Color)) { f.SetValue(a, new Color(0.1f, 0.2f, 0.3f, 0.4f)); changed++; }
                        else if (f.FieldType == typeof(Vector2)) { f.SetValue(a, (Vector2)f.GetValue(a) + Vector2.one * 3); changed++; }
                    }
                    if (changed > 0) Assert.AreNotEqual(want, JsonUtility.ToJson(a), t.Name + " was changed before the reset");
                    Heroes.Editor.TuningMenu.ResetToCodeDefaults(a);
                    Assert.AreEqual(want, JsonUtility.ToJson(a), t.Name + " is back to its code defaults");
                    Assert.AreEqual("Kept name", a.name, t.Name + " keeps its own name");
                }
                finally { UnityEngine.Object.DestroyImmediate(a); UnityEngine.Object.DestroyImmediate(fresh); }
            }
        }

        // Serialized fields only (public or [SerializeField], not [NonSerialized]). UnityEngine.Object references may be
        // empty (a tuning should hold numbers, but a sprite slot left empty is a valid default).
        static void CheckFields(object obj, Type type, string path, List<string> problems, int depth)
        {
            if (depth > 8) return;
            for (var ty = type; ty != null && ty != typeof(TuningAsset) && ty != typeof(object); ty = ty.BaseType)
                foreach (var f in ty.GetFields(BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.DeclaredOnly))
                {
                    if (f.IsNotSerialized || (!f.IsPublic && f.GetCustomAttribute<SerializeField>() == null)) continue;
                    CheckValue(f.GetValue(obj), f.FieldType, path + "." + f.Name, problems, depth);
                }
        }

        static void CheckValue(object v, Type ft, string path, List<string> problems, int depth)
        {
            if (ft.IsValueType || typeof(UnityEngine.Object).IsAssignableFrom(ft)) return;
            if (v == null) { problems.Add(path); return; }
            if (ft == typeof(string)) return;
            if (v is IList list)
            {
                Type et = ft.IsArray ? ft.GetElementType() : (ft.IsGenericType ? ft.GetGenericArguments()[0] : typeof(object));
                for (int i = 0; i < list.Count; i++) CheckValue(list[i], et, path + "[" + i + "]", problems, depth + 1);
                return;
            }
            CheckFields(v, ft, path, problems, depth + 1);
        }
    }
}
