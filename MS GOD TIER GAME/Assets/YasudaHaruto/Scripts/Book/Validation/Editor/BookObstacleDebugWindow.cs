using UnityEditor;
using UnityEngine;

namespace YasudaHaruto.BookValidation.Editor
{
    public sealed class BookObstacleDebugWindow : EditorWindow
    {
        private Vector2 m_scroll;


        [MenuItem("Tools/YasudaHaruto/Obstacle Debug Window")]
        public static void Open()
        {
            var window = GetWindow<BookObstacleDebugWindow>("お邪魔デバッグ");
            window.minSize = new Vector2(340, 260);
            window.Show();
        }


        private void OnInspectorUpdate() => Repaint();


        private void OnGUI()
        {
            m_scroll = EditorGUILayout.BeginScrollView(m_scroll);
            try
            {
                DrawWindow();
            }
            finally { EditorGUILayout.EndScrollView(); }
        }


        private void DrawWindow()
        {
            EditorGUILayout.LabelField("被弾時の垂れる汚れ", EditorStyles.boldLabel);
            using (new EditorGUI.DisabledScope(!Application.isPlaying))
                if (GUILayout.Button("Gameビューで5秒間プレビュー"))
                {
                    var ink = Object.FindFirstObjectByType<BookDrippingInk>();
                    if (!ink)
                    {
                        var encounter = Object.FindFirstObjectByType<SpiralStealthEncounter>();
                        var owner = encounter ? encounter.gameObject : new GameObject("Damage ink preview");
                        ink = owner.AddComponent<BookDrippingInk>();
                    }
                    ink.Show(5f);
                }
        }
    }
}
