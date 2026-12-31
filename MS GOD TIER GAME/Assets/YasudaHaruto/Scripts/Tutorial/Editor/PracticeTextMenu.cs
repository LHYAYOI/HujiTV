using System;
using System.Reflection;
using UnityEditor;
using UnityEngine;

namespace YasudaHaruto.Tutorial.Editor
{
    /// <summary>標準のシリアライズとUndoを使い、表示文のグループだけ日本語で展開する。</summary>
    [CustomEditor(typeof(PracticeLesson))]
    internal sealed class PracticeLessonEditor : UnityEditor.Editor
    {
        [MenuItem("Tools/YasudaHaruto/チュートリアルの表示文")]
        private static void SelectLesson()
        {
            var lesson = PracticeLesson.Load();
            if (!lesson)
            {
                Debug.LogError("Resources/PracticeLesson.asset が見つかりません。");
                return;
            }
            Selection.activeObject = lesson;
            EditorGUIUtility.PingObject(lesson);
        }

        public override void OnInspectorGUI()
        {
            serializedObject.Update();
            EditorGUILayout.HelpBox("空欄にした案内は非表示になります。本側の案内は「本・操作案内」を開いてください。", MessageType.Info);
            var property = serializedObject.GetIterator();
            if (property.NextVisible(true))
            {
                do
                {
                    if (property.propertyPath != "m_Script")
                        DrawField(property, typeof(PracticeLesson));
                }
                while (property.NextVisible(false));
            }
            serializedObject.ApplyModifiedProperties();
        }

        // InspectorName は通常の文字列では自動で適用されないため、フィールドの指定を読む。
        internal static string Label(FieldInfo field, string fallback)
        {
            return field?.GetCustomAttribute<InspectorNameAttribute>()?.displayName ?? fallback;
        }

        private static void DrawField(SerializedProperty property, Type owner)
        {
            var field = owner.GetField(property.name, BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
            var label = new GUIContent(Label(field, property.displayName), property.tooltip);
            if (field == null || property.propertyType != SerializedPropertyType.Generic || property.isArray)
            {
                EditorGUILayout.PropertyField(property, label, true);
                return;
            }

            property.isExpanded = EditorGUILayout.Foldout(property.isExpanded, label, true);
            if (!property.isExpanded) return;
            using (new EditorGUI.IndentLevelScope())
            {
                var child = property.Copy();
                if (!child.NextVisible(true)) return;
                while (child.depth > property.depth)
                {
                    DrawField(child, field.FieldType);
                    if (!child.NextVisible(false)) break;
                }
            }
        }
    }
}
