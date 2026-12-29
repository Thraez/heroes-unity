// Just enough of UnityEngine for the journey's data files to compile in a console program. Nothing here runs in the game.
using System;
namespace UnityEngine
{
    public class Object { public string name; public HideFlags hideFlags; }
    public class ScriptableObject : Object { public static T CreateInstance<T>() where T : new() => new T(); }
    public enum HideFlags { None, DontSave }
    public static class Resources { public static T Load<T>(string path) where T : class => null; }
    public static class Mathf { public static int Max(int a, int b) => Math.Max(a, b); }
    public static class Random { public static int Range(int a, int b) => a; }
    public class PropertyAttribute : Attribute { }
    public class HeaderAttribute : Attribute { public HeaderAttribute(string s) { } }
    public class RangeAttribute : Attribute { public RangeAttribute(float a, float b) { } }
    public class MinAttribute : Attribute { public MinAttribute(float a) { } }
    public class TooltipAttribute : Attribute { public TooltipAttribute(string s) { } }
    public class TextAreaAttribute : Attribute { public TextAreaAttribute(int a, int b) { } }
    public class CreateAssetMenuAttribute : Attribute { public string menuName, fileName; }
}
namespace Heroes.Presentation
{
    public abstract class TuningAsset : UnityEngine.ScriptableObject { }
    public enum RuleWords { Pattern }
    public class RuleWordAttribute : Attribute { public RuleWordAttribute(RuleWords w) { } }
    public static class HeroArtLibrary { public static string Slug(string n) => n.Trim().ToLowerInvariant().Replace(' ', '-'); }
}
