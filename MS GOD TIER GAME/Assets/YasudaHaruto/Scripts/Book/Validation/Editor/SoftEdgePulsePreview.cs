using UnityEditor;
using UnityEngine;

namespace YasudaHaruto.Editor
{
    internal static class SoftEdgePulsePreview
    {
        private const string Menu = "Tools/YasudaHaruto/Preview/Soft Edge Pulse";

        [MenuItem(Menu, true)]
        private static bool CanPlay() => Application.isPlaying && Camera.main;

        [MenuItem(Menu)]
        public static void Play()
        {
            var camera = Camera.main;
            var pulse = camera.GetComponentInChildren<SoftEdgePulse>(true);
            if (!pulse)
            {
                var host = new GameObject("Soft Edge Pulse Preview", typeof(RectTransform), typeof(Canvas));
                host.transform.SetParent(camera.transform, false);
                pulse = host.AddComponent<SoftEdgePulse>();
                pulse.Configure(camera, AssetDatabase.LoadAssetAtPath<Shader>("Assets/YasudaHaruto/Shaders/SoftEdgePulse.shader"));
            }
            pulse.Play();
        }
    }
}
