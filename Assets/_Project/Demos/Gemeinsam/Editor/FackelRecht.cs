#if UNITY_IOS
using UnityEditor;
using UnityEditor.Callbacks;
using UnityEditor.iOS.Xcode;

namespace ProjectBootstrap
{
    // Die VR-Fackel spricht Bluetooth LE: iOS verlangt dafür eine Erklärung in der Info.plist.
    static class FackelRecht
    {
        [PostProcessBuild(201)]
        static void Nachher(BuildTarget ziel, string pfad)
        {
            if (ziel != BuildTarget.iOS) return;
            var plistPfad = System.IO.Path.Combine(pfad, "Info.plist");
            var plist = new PlistDocument();
            plist.ReadFromFile(plistPfad);
            plist.root.SetString("NSBluetoothAlwaysUsageDescription", "Für die VR-Fackel, den Knopf in deiner Hand.");
            plist.WriteToFile(plistPfad);
        }
    }
}
#endif
