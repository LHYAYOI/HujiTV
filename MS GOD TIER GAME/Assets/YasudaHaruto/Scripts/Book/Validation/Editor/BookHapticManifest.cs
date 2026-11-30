#if UNITY_ANDROID
using System.IO;
using System.Linq;
using System.Xml.Linq;
using UnityEditor.Android;

// Direct Vibrator calls need this normal permission in the generated Unity library.
internal sealed class BookHapticManifest : IPostGenerateGradleAndroidProject
{
    public int callbackOrder => 0;

    public void OnPostGenerateGradleAndroidProject(string path)
    {
        string manifest = Path.Combine(path, "src", "main", "AndroidManifest.xml");
        var document = XDocument.Load(manifest);
        XNamespace android = "http://schemas.android.com/apk/res/android";
        const string permission = "android.permission.VIBRATE";
        if (document.Root.Elements("uses-permission").Any(node => (string)node.Attribute(android + "name") == permission))
            return;

        document.Root.AddFirst(new XElement("uses-permission", new XAttribute(android + "name", permission)));
        document.Save(manifest);
    }
}
#endif
