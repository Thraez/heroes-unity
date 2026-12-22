using System.Linq;
using System.Xml.Linq;

namespace Heroes.Editor
{
    /// <summary>
    /// Adds android.permission.VIBRATE, and nothing else, to the manifest of a generated Android project. Unity only adds it
    /// by itself when Handheld.Vibrate is referenced, which the game does not use (Presentation/Haptics.cs calls the
    /// Android API directly). The text edit is plain code so a test can run it on a sample manifest; the build hook below it
    /// exists only while the Android module is the active target.
    /// </summary>
    public static class AndroidVibratePermission
    {
        public const string Permission = "android.permission.VIBRATE";
        static readonly XNamespace Android = "http://schemas.android.com/apk/res/android";

        /// <summary>The manifest with the permission added once. A manifest that has it already comes back unchanged.</summary>
        public static string Add(string manifestXml)
        {
            var doc = XDocument.Parse(manifestXml, LoadOptions.PreserveWhitespace);
            var root = doc.Root;
            if (root == null) return manifestXml;
            if (root.Elements("uses-permission").Any(e => (string)e.Attribute(Android + "name") == Permission)) return manifestXml;
            var el = new XElement("uses-permission", new XAttribute(Android + "name", Permission));
            var first = root.Elements().FirstOrDefault();
            if (first != null) first.AddBeforeSelf(el, new XText("\n    ")); else root.Add(new XText("\n    "), el, new XText("\n"));
            return (doc.Declaration != null ? doc.Declaration + "\n" : "") + doc.Root.ToString();
        }
    }
}

#if UNITY_ANDROID
namespace Heroes.Editor
{
    using System.IO;
    using UnityEditor.Android;

    /// <summary>Runs on every Android build, after Unity writes the Gradle project.</summary>
    public sealed class AndroidVibrateManifest : IPostGenerateGradleAndroidProject
    {
        public int callbackOrder => 100;

        public void OnPostGenerateGradleAndroidProject(string path)
        {
            var file = Path.Combine(path, "src", "main", "AndroidManifest.xml");
            if (!File.Exists(file)) { UnityEngine.Debug.LogWarning("AndroidVibrateManifest: no manifest at " + file); return; }
            string was = File.ReadAllText(file), now = AndroidVibratePermission.Add(was);
            if (now != was) File.WriteAllText(file, now);
        }
    }
}
#endif
